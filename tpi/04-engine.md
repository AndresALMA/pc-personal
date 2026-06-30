# 04 — Engine del juego (motor de reglas)

> **Hecho** = verificado en código. **Interpretación** = lectura de diseño.
> Referencias: `docs/PLAN_MAESTRO_PROYECTO_v2.md` §4, `docs/ARQUITECTURA_PATRONES.md`, `GAME_FLOW.md`.

## Principio rector (Interpretación, sostenido por el código)

El `GameEngine` es **Java puro**: el paquete `engine.*` **no importa Spring, JPA ni WebSocket**
(regla del proyecto en `CLAUDE.md`). Recibe el estado, aplica reglas, devuelve un nuevo estado
y emite eventos de dominio. La capa Spring orquesta, persiste y transmite.

## Archivos / subpaquetes del engine (Hecho)

Raíz: `BE/src/main/java/ar/edu/utn/frc/tup/piii/engine/`

| Subpaquete | Responsabilidad |
|---|---|
| `GameEngine.java` | **Facade**: `createGame()` y `applyAction()`. Punto de entrada único. |
| `actions/` | Acciones del jugador (`PlayerAction` y subtipos) + `ActionDispatcher` |
| `actions/commands/` | **Command** por acción (`AttackCommand`, `DrawCommand`, …) |
| `setup/` | `GameSetup`, `CoinFlipper`, `DeckShuffler` (setup inicial, mulligan, premios) |
| `turn/` | `TurnManager` + **State** de fases (`DrawPhase`, `MainPhase`, `AttackPhase`, `BetweenTurnsPhase`) |
| `rules/` | `RuleValidator` + `ValidationResult` (validación de movimientos) |
| `attack/` | `AttackPipeline` + handlers (**Chain of Responsibility**, RF-01c) |
| `damage/` | `DamageCalculator` (debilidad/resistencia/daño) |
| `effects/` | **Strategy** de efectos (`AttackEffect`, `TrainerEffectStrategy`, `AbilityStrategy`, `PassiveEffect`) |
| `effects/registry/` | `EffectRegistry` + `EffectRegistryFactory` + módulos de cartas (`Batch*Module`, `CoreAttacksModule`) |
| `effects/primitives/` | Operaciones reutilizables (`DamagePrimitives`, `DeckPrimitives`, `EnergyPrimitives`, `StatusPrimitives`, …) |
| `energy/` | `EnergyCostMatcher` (matching de costos de energía) |
| `status/` | `StatusEffectManager` (dormido, paralizado, envenenado, confundido, quemado) |
| `state/` | `GameState`, `PokemonInPlay`, `PendingDecision`, `StatusEffectSet` |
| `events/` | `GameEvent` + ~15 eventos + `GameEventPublisher` (**Observer**) |
| `victory/` | `VictoryConditionChecker`, `KnockoutResolver`, `VictoryResult` |
| `enums/` | `GameStatus`, `TurnPhase`, `EnergyType`, `CardStage`, `TrainerType`, `ExclusiveStatusCondition` |

## Cómo se representa el estado (Hecho — `engine/state/GameState.java`)

`GameState` es el objeto central. Campos principales:

- Identidad/control: `gameId`, `status` (`GameStatus`), `turnPhase` (`TurnPhase`), `turn`,
  `currentPlayerId`, `gameOver`, `winnerId`, `rngSeed`.
- Jugadores: `player1`, `player2` (clase interna `PlayerState`).
- Compartido: `stadium`, `actionLog`, `pendingDecision`, `interactiveSetup`,
  `suddenDeathRestarted`, índices de premios revelados/espiados.

`PlayerState` (clase interna) contiene las zonas del jugador:
`hand`, `deck`, `discardPile`, `prizeCards`, `activePokemon` (`PokemonInPlay`), `bench`,
y flags por turno (`usedSupporterThisTurn`, `attachedEnergyThisTurn`, `retreatUsedThisTurn`,
`playedStadiumThisTurn`, `isFirstPlayer`, `hasPlayedFirstTurn`, etc.), más modificadores de
efectos (`bonusDamagePerOpponentPrizeTaken`, `coinFlipsAreForcedTails`, `cannotPlay*NextTurn`).

> **Interpretación:** el estado es un POJO serializable y mutable que se pasa por las capas.
> Esto permite snapshot/persistencia (`GameStateSerializer`) y enviar vistas filtradas al FE.

### Dónde vive el estado en vivo — CONFIRMADO (etapa 3)

**Hecho verificado.** El estado **no vive en memoria** entre acciones: se persiste como un
**snapshot JSON (columna JSONB)** y se reconstruye en cada acción.

- `entities/GameEntity.java`: columna `state_snapshot` con
  `@Column(columnDefinition = "jsonb")` + `@JdbcTypeCode(SqlTypes.JSON)` y un `@Version` (lock optimista).
- `services/support/GameStateSerializer.java`: `serialize()`/`deserialize()` con Jackson
  `ObjectMapper` ("Serializes/deserializes the engine GameState to/from the JSONB snapshot column").
- `services/impl/GameCommandServiceImpl.applyAction()` hace, en cada acción:
  1. `gameRepository.findByGameIdForUpdate(gameId)` → **SELECT ... FOR UPDATE** (lock pesimista de fila).
  2. `serializer.deserialize(entity.getStateSnapshot())` → reconstruye el `GameState`.
  3. `engine.applyAction(state, action, pub)` → aplica reglas (engine puro, sin estado propio).
  4. `entity.setStateSnapshot(serializer.serialize(state))` + `entity.setStatus(...)` + `gameRepository.save`.
  5. Registra la acción en `GameActionLogEntity` (sequence, payload, result summary) y hace `broadcaster.broadcastState`.

**Flujo entre dos acciones:** el motor es *stateless* por llamada — cada acción carga el snapshot
de BD, lo muta y lo vuelve a guardar.

**Si se reinicia el backend:** el estado **sobrevive**, porque está en PostgreSQL (`games.state_snapshot`),
no en memoria.

**Reparto engine ↔ persistencia:**
- *Engine puro:* el objeto `GameState` y la lógica de `applyAction` (no sabe de BD).
- *Persistencia:* `GameEntity` + `GameStateSerializer` + `GameRepository` (capa Spring).

**Concurrencia:** doble protección — lock pesimista (`findByGameIdForUpdate`) + lock optimista
(`@Version` en `GameEntity`, que el handler global traduce a 409 ante modificación concurrente).

## Cómo se inicializa una partida (Hecho — `GameEngine.createGame`)

```
createGame(gameId, p1Id, p2Id, deck1, deck2, pub[, interactive]):
  1. buildInitialState(): crea GameState con status WAITING, turn=1,
     rngSeed = gameId.hashCode(), y dos PlayerState con sus mazos.
  2a. interactive == false (automático):
        setup.execute(state, pub)        → mulligan, mano inicial, premios, etc.
        turnManager.startTurn(state, pub) → arranca el primer turno
  2b. interactive == true:
        state.setInteractiveSetup(true)
        setup.startInteractiveSetup(state, pub) → el setup se resuelve con decisiones del jugador
```

- `rngSeed` derivado del `gameId` → **determinismo**: misma partida, misma semilla,
  resultados reproducibles (clave para testear coin flips y barajado, `DeckShuffler`/`CoinFlipper`).

## Cómo avanza el flujo del juego (Hecho + Interpretación)

- `TurnManager` (`engine/turn/`) coordina las fases del turno mediante el patrón **State**
  (`TurnPhaseState` → `DrawPhase` → `MainPhase` → `AttackPhase` → `BetweenTurnsPhase`).
  Cada fase sabe qué acciones permite y cómo transicionar (`next()`).
- `BetweenTurnsPhase` aplica efectos entre turnos (estados especiales: veneno, quemadura, etc.,
  vía `StatusEffectManager`).

## Cómo se procesan las acciones del jugador (Hecho — `GameEngine.applyAction`)

```
applyAction(state, action, pub):
  1. Si el juego terminó (gameOver || status==FINISHED) → InvalidTurnException.
  2. Control de turno:
     - Caso especial G20: una PendingDecision puede pertenecer al jugador "fuera de turno"
       (ej. un rider de ataque). Si la acción es ResolveSelectionAction y el dueño de la
       decisión coincide → se permite aunque no sea su turno (offTurnResolution).
     - Si no, la acción debe ser del currentPlayerId, sino InvalidTurnException.
  3. Si hay PendingDecision y la acción NO es ResolveSelectionAction → RuleViolationException
     ("Resolve pending decision before taking another action").
  4. dispatcher.dispatch(action, state, pub):
     - ActionDispatcher busca el ActionCommand por la clase de la acción (Command pattern)
       y lo ejecuta. El comando valida (RuleValidator), muta el estado y emite eventos.
  5. Devuelve el nuevo GameState.
```

### PendingDecision (Hecho — clave del diseño interactivo)

`PendingDecision` (`engine/state/`) modela decisiones que el motor necesita del jugador:
elegir activo inicial, descartar, elegir premio, buscar carta, etc.
(ver handlers en `actions/`: `ChoosePrizeCardHandler`, `SearchPokemonHandler`,
`ChooseInitialActiveHandler`, …). El motor **se detiene** y espera un
`ResolveSelectionAction` que resuelve la decisión. `PendingDecisionType` enumera los tipos.

> **Interpretación:** este mecanismo es lo que permite ataques/efectos/setup interactivos sin
> bloquear el hilo: el estado guarda "qué se está esperando" y el FE muestra el panel de selección.

## Cómo se procesan acciones de la máquina/sistema (Hecho)

- El engine **no tiene IA de oponente**: es **PvP** entre dos jugadores reales. Las acciones
  "del sistema" son automáticas dentro del flujo: barajado (`DeckShuffler`), coin flips
  (`CoinFlipper`), efectos entre turnos (`StatusEffectManager` en `BetweenTurnsPhase`),
  resolución de KO y premios (`KnockoutResolver`).
- **CONFIRMADO (etapa 3): no hay modo contra bot.** Las páginas `board-preview` y `partida-test`
  son maquetas visuales **sin lógica de juego** (`app.routes.ts`, sin guard, sin engine). No se
  encontró ningún agente/IA que genere `PlayerAction`s.

## Cómo se validan reglas (Hecho)

- `rules/RuleValidator` (con `EnergyCostMatcher` + `EffectRegistry`) valida cada movimiento y
  devuelve `ValidationResult`. Cada `ActionCommand` valida antes de mutar.
- El ataque tiene su propia cadena de validación dentro de `AttackPipeline`
  (`EnergyRequirementHandler`, `AttackPrerequisiteHandler`, etc.).
- Excepciones de dominio: `InvalidTurnException`, `RuleViolationException` (en `exceptions/`).

## Cómo se detecta el resultado (KO / turno / partida) (Hecho)

- `victory/KnockoutResolver` resuelve los nocauts (un Pokémon llega a 0 HP) y el reparto de premios.
- `victory/VictoryConditionChecker` evalúa condiciones de victoria del TCG:
  tomar todos los premios, dejar al rival sin Pokémon en juego, o sin cartas para robar.
  Devuelve `VictoryResult`; al ganar, marca `gameOver` / `winnerId` y emite `GameFinishedEvent`.
- Hay soporte de **muerte súbita** (`suddenDeathRestarted`, `SuddenDeathStartedEvent`).

## Cómo se comunica el engine con el frontend (Hecho)

El engine **no conoce** el FE. La comunicación es indirecta:

```
GameEngine ──emite──► GameEvent ──(GameEventPublisher, Observer)──► capa Spring
  capa Spring: WebSocketGameEventPublisher + GameStateBroadcaster
  GameStateBroadcaster.broadcastState(state):
     - /topic/game/{id}/state           → vista de espectador (sin manos)
     - /topic/game/{id}/state/{playerId} → vista filtrada de cada jugador
     - /topic/game/{id}/events           → eventos de dominio
  → STOMP/WebSocket → Angular WebSocketService → signal state
```

Además, las acciones llegan por REST: `POST /games/{id}/actions` →
`GameCommandServiceImpl.applyAction()` → `engine.applyAction(...)` → broadcast del nuevo estado.

## Por qué la lógica está organizada así (Interpretación)

- **Aislamiento (pureza del engine):** testeable sin levantar Spring/WebSocket/BD (~440 tests).
- **Patrones por separación de responsabilidades:** Command (routing), CoR (ataque),
  Strategy+registry (efectos de 461 cartas), State (fases), Observer (eventos).
- **Estado como dato:** `GameState` serializable → persistencia, reconexión y vistas filtradas.

## Ventajas de esta separación (Interpretación)

- Reglas complejas del TCG encapsuladas y testeables unitariamente.
- Agregar cartas/efectos no toca el core (solo se registra el efecto).
- Seguridad de información: el broadcaster filtra la vista por jugador (no se filtra la mano rival).

## Posibles problemas / mejoras (Interpretación — defendible)

- **`GameState` mutable y grande:** muchas flags por turno; riesgo de estado inconsistente si un
  comando olvida resetear una flag. Mejora: estado inmutable / value objects por zona.
- **Snapshot JSONB por acción (CONFIRMADO etapa 3):** cada acción serializa/deserializa el estado
  completo a la columna `games.state_snapshot`. Es simple y sobrevive reinicios, pero tiene costo por
  acción; con muchas partidas concurrentes podría pesar (mitigado por el lock por fila). Mejora:
  caché en memoria con persistencia diferida.
- **`rngSeed = gameId.hashCode()`:** determinista pero **predecible** (hashCode de String es
  conocido) → un cliente podría anticipar barajado/flips. Mejora: seed aleatoria persistida.
- **Mapas de efectos por `cardId`:** escalable pero la organización por "batches" exige disciplina.
- **Sin IA:** si se pidiera un modo single-player, habría que construir un agente que genere
  `PlayerAction`s — la fachada lo permite sin tocar el core.
