# 02 — Patrones de diseño GoF

> Verificado contra el código. Referencia previa del equipo: `docs/ARQUITECTURA_PATRONES.md`
> y `docs/decisions/ADR-002-state-pattern-turnphase.md`.
> **Hilo conductor para defender:** casi todos los patrones existen para **mantener el
> `GameEngine` puro** (sin Spring/JPA/WebSocket) y testeable de forma aislada.

## Tabla resumen

| Patrón | Tipo GoF | Dónde (Hecho) | Estado |
|---|---|---|---|
| Facade | Estructural | `engine/GameEngine.java` | Estricto |
| Command | Comportamiento | `engine/actions/ActionDispatcher.java` + `actions/commands/*Command.java` | Estricto |
| Chain of Responsibility | Comportamiento | `engine/attack/AttackPipeline.java` + `attack/handlers/*` | Estricto |
| Strategy | Comportamiento | `engine/effects/*` (`AttackEffect`, `TrainerEffectStrategy`, `AbilityStrategy`, `PassiveEffect`) + `EffectRegistry` | Estricto |
| State | Comportamiento | `engine/turn/TurnPhaseState.java` + `DrawPhase/MainPhase/AttackPhase/BetweenTurnsPhase` | Estricto |
| Observer | Comportamiento | `engine/events/GameEventPublisher` → `websocket/WebSocketGameEventPublisher` | Estricto |
| Repository (DAO/Spring Data) | Arquitectónico (no GoF puro) | `repositories/*Repository` | Estándar Spring |
| Factory (Method/Simple) | Creacional | `EffectRegistryFactory.build()`, `TurnPhase.toState()` | Aproximado/Simple |
| Composite | Estructural | `websocket/CompositeGameEventPublisher` | Aproximado |

---

## 1. Facade — `GameEngine`

- **Dónde:** `engine/GameEngine.java`.
- **Cómo:** expone una API mínima: `createGame(...)` y `applyAction(state, action, pub)`.
  Detrás coordina `GameSetup`, `TurnManager` y `ActionDispatcher`, y estos a su vez ocultan
  `RuleValidator`, `AttackPipeline`, `EffectRegistry`, `DamageCalculator`,
  `StatusEffectManager`, `VictoryConditionChecker`, etc. El constructor sin args
  (`GameEngine()`) arma todo el grafo de dependencias internamente; hay un segundo
  constructor con dependencias explícitas para testing (líneas 42–77).
- **Por qué es Facade:** la capa de servicios Spring (`GameCommandServiceImpl`) necesita una
  única puerta de entrada al motor sin conocer su complejidad interna.
- **Problema que resuelve:** desacopla la orquestación de reglas de la capa de transporte/persistencia.
- **Alternativa más simple:** que el service llamara directamente a dispatcher/turnManager/etc.
  (más acoplamiento, fuga de detalles internos hacia Spring).
- **Ventajas:** bajo acoplamiento, testeabilidad, una sola costura engine↔Spring.
- **Desventajas:** una clase central que puede crecer; si se mete lógica ahí, se convierte en god-object.

## 2. Command — despacho de acciones del jugador

- **Dónde:** `engine/actions/ActionDispatcher.java`; comandos concretos en
  `engine/actions/commands/` (`DrawCommand`, `AttackCommand`, `PlayTrainerCommand`,
  `AttachEnergyCommand`, `RetreatCommand`, `EvolveCommand`, `UseStadiumCommand`,
  `UseAbilityCommand`, `PlayBasicCommand`, `EndTurnCommand`, `ResolveSelectionCommand`).
- **Cómo:** el dispatcher mantiene `Map<Class<? extends PlayerAction>, ActionCommand>`
  (líneas 60–71) y en `dispatch(action, state, pub)` busca el comando por la clase de la acción
  y lo ejecuta. Cada acción (`PlayerAction`) tiene su comando correspondiente.
- **Por qué es Command:** cada operación del jugador se encapsula como un objeto con una
  interfaz común (`ActionCommand`), separada del invocador (`ActionDispatcher`).
- **Problema que resuelve:** evita un `switch` gigante por tipo de acción; agregar una acción
  nueva es registrar un comando.
- **Alternativa simple:** un `if/switch` por `action.getType()`. Funciona, pero mezcla todas
  las acciones en un método y es más frágil.
- **Ventajas:** extensible, cada comando testeable por separado, mapa explícito.
- **Desventajas:** muchas clases pequeñas; indirección extra para leer el flujo.
- **Nota:** es Command "clásico" en el routing; no implementa undo/redo (no hace falta acá).

## 3. Chain of Responsibility — pipeline de ataque (RF-01c)

- **Dónde:** `engine/attack/AttackPipeline.java`, interfaz `AttackHandler`
  (`boolean handle(AttackContext)`), handlers en `engine/attack/handlers/`.
- **Cómo:** 7 pasos en orden fijo:
  `EnergyRequirement → ConfusionCheck → TargetSelection → AttackPrerequisite →
  AttackModifier → DamageCalculation → PostDamageEffect`. Si un handler devuelve `false`,
  la cadena se corta (p. ej. ataque fallado por confusión).
- **Por qué es CoR:** RF-01c define la resolución de ataque como pasos secuenciales; cada paso
  es una clase aislada y la cadena puede interrumpirse.
- **Problema que resuelve:** reemplaza un método monolítico con condicionales anidados.
- **Alternativa simple:** un único método `resolveAttack()` con ifs. Intesteable y frágil.
- **Ventajas:** cada paso testeable, orden explícito, corte temprano.
- **Desventajas:** hay que entender el orden global para razonar el efecto total.

## 4. Strategy — efectos de carta

- **Dónde:** interfaces en `engine/effects/` (`AttackEffect`, `TrainerEffectStrategy`,
  `AbilityStrategy`, `PassiveEffect`) y el `engine/effects/registry/EffectRegistry.java`
  (mapea `cardId → efecto` en mapas separados). Los efectos concretos están en módulos
  `effects/registry/Batch*Module`, `CoreAttacksModule`, etc.
- **Cómo:** cada carta declara su comportamiento detrás de una interfaz común; el registry
  resuelve la estrategia por `cardId` en runtime. `EffectRegistryFactory.build()` arma el registry.
- **Por qué es Strategy:** "qué hace esta carta" varía de forma independiente y se intercambia.
- **Problema que resuelve:** evita el anti-patrón `switch(cardName)` de cientos de ramas;
  agregar carta = registrar su efecto.
- **Alternativa simple:** un gran switch por nombre de carta (inmantenible con 461 cartas).
- **Ventajas:** escalable a cientos de cartas, cada efecto aislado y testeable.
- **Desventajas:** muchísimas clases/módulos; la organización por "batches" requiere convención.

## 5. State — fases del turno

- **Dónde:** `engine/turn/TurnPhaseState.java` + `DrawPhase`, `MainPhase`, `AttackPhase`,
  `BetweenTurnsPhase`. El enum `engine/enums/TurnPhase.java` se conserva y expone
  `toState()` como factory.
- **Cómo:** cada fase encapsula qué acciones permite ese momento del turno y la transición `next()`.
- **Por qué es State:** el comportamiento depende genuinamente de la fase
  (lo permitido cambia entre DRAW/MAIN/ATTACK).
- **Decisión documentada (ADR-002):** `GameStatus` (`WAITING/SETUP/ACTIVE/FINISHED`) se deja
  como **enum** y NO como State, porque es un status de ciclo de vida **persistido** en
  `GameEntity` (columna en BD), no un objeto con comportamiento por estado. Distinción
  defendible: *State para comportamiento por estado; enum para etiqueta persistida.*
- **Alternativa simple:** condicionales `if (phase == ...)` dispersos por el engine.
- **Ventajas:** reglas de cada fase localizadas; transición explícita.
- **Desventajas:** más clases; hay que mantener enum + estado en sincronía.

## 6. Observer — eventos del juego → WebSocket

- **Dónde:** interfaz `engine/events/GameEventPublisher` (`void publish(GameEvent)`),
  ~15 eventos de dominio (`AttackedEvent`, `DamageDealtEvent`, `KnockoutEvent`,
  `PrizeTakenEvent`, `TurnEndedEvent`, `GameFinishedEvent`, …). Observers concretos en la capa
  Spring: `websocket/WebSocketGameEventPublisher` y `websocket/GameStateBroadcaster`.
- **Cómo:** el engine emite eventos sin saber quién escucha; Spring los observa y retransmite
  por STOMP. `WebhookGameEventListener` también escucha (efectos secundarios externos).
- **Por qué es Observer:** sostiene el aislamiento del engine y la sincronización en tiempo real.
- **Alternativa simple:** que el engine llamara directamente al broadcaster (acoplamiento total).
- **Ventajas:** desacople total transporte↔lógica; el engine se testea sin WebSocket.
- **Desventajas:** el flujo es indirecto (cuesta seguir quién reacciona a qué).

## 7. Repository — persistencia

- **Dónde:** `repositories/*Repository.java` (Spring Data JPA): cartas, mazos, partidas,
  jugadores, logs, sesiones (`UserSessionRepository`), etc.
- **Por qué:** abstrae el acceso a datos y sostiene "PostgreSQL es la única fuente de verdad".
- **Nota honesta:** Repository de Spring Data es un patrón **arquitectónico/DAO**, no un patrón
  GoF estricto. Defenderlo como "patrón de acceso a datos", no como GoF puro.

## 8. Usos aproximados / inspirados en GoF

- **Factory:** `EffectRegistryFactory.build()` y `TurnPhase.toState()` son *factory methods*
  simples (creación encapsulada), no una jerarquía Abstract Factory completa → **"uso aproximado"**.
- **Composite:** `websocket/CompositeGameEventPublisher` agrupa varios `GameEventPublisher`
  y los trata como uno solo → **inspirado en Composite** (composición de publishers).
- **DTO + Mapper:** `dtos/*` + `mappers/*` + ModelMapper. No es GoF, pero es patrón
  arquitectónico relevante para separar entidades JPA de la API pública.

## Cómo defenderlo en 30 segundos

> "El motor de juego es puro Java sin frameworks. Para mantenerlo así usamos **Facade**
> (`GameEngine`) como única puerta de entrada, **Command** para rutear las acciones del
> jugador, **Chain of Responsibility** para resolver un ataque en 7 pasos, **Strategy** +
> un **registry** para los efectos de 461 cartas, **State** para las fases del turno y
> **Observer** para emitir eventos hacia la capa Spring/WebSocket sin acoplar el engine al
> transporte. La persistencia va por **Repository** de Spring Data."
