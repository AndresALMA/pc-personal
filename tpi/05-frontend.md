# 05 — Frontend (páginas + arquitectura)

> **Hecho** = verificado (rutas, servicios, package.json). **Interpretación** = lectura de diseño.
> Cubre lo pedido en el punto 4 (páginas) y el punto 7 (arquitectura FE).

## Arquitectura general (Hecho)

- **Lenguaje:** TypeScript. **Framework:** Angular `^21.1.0`.
- **Estilo de app:** SPA con **componentes standalone** (no NgModules) y **routing con lazy load**
  (`loadComponent`) para la mayoría de las páginas (`FE/src/app/app.routes.ts`).
- **Detección de cambios:** `provideZoneChangeDetection({ eventCoalescing: true })` (`app.config.ts`).
- **Reactividad:** mezcla de **Angular signals** (estado local/observado, p. ej.
  `WebSocketService.state`, `SessionService.currentPlayer`) y **RxJS** (HTTP, streams de eventos WS).
- **Estilos:** TailwindCSS `^3.4.19` (utility-first) + estilos por componente.
- **Validación de datos del backend:** **Zod** (`shared/models/zod-schemas`): las respuestas se
  parsean con `Schema.parse(...)` antes de usarse → fallo temprano ante contrato roto.

### Estructura de carpetas (Hecho — `FE/src/app/`)

| Carpeta | Responsabilidad |
|---|---|
| `core/` | Servicios singleton, guards, interceptors, constantes. Lo transversal de la app. |
| `core/services/` | Comunicación con el backend (17 servicios: `auth`, `session`, `game`, `websocket`, `deck`, `card`, `player`, `pet`, `cosmetics`, `battle-pass`, `booster-shop`, `dictionary`, `external-auth`, `action-log`, `toast`, `pet-display-preference`). |
| `core/guards/` | `auth.guard` (rutas privadas), `guest.guard` (rutas de auth). |
| `core/interceptors/` | `jwt.interceptor` (agrega `withCredentials`), `server-error.interceptor` (errores 5xx). |
| `core/constants/` | `api.ts` (URLs centralizadas de todos los endpoints). |
| `features/` | Una carpeta por dominio funcional (auth, game, lobby, deck-builder, pokedex, ranking, profile, shop, battle-pass, community, splash, not-found, server-error). Patrón **feature-based / screaming architecture**. |
| `shared/` | Componentes reutilizables (`navbar`, `toast`, `loading-overlay`, `pack-opening-modal`, avatares, mascotas), `layouts/`, `models/`, `directives/`. |
| `environments/` | `apiBase` por entorno. |

> **Interpretación:** la organización es **por feature** (cada pantalla con sus `pages/` y
> `components/`), no por tipo técnico. Es coherente con "screaming architecture": la estructura
> grita el dominio (game, deck-builder, pokedex), no el framework.

### Patrón de comunicación (Hecho)

Toda llamada al backend pasa por un servicio en `core/services/` que usa `HttpClient` y las URLs
de `core/constants/api.ts`. Los componentes **no** arman URLs ni llaman `HttpClient` directo.
El estado de partida en vivo llega por `WebSocketService` (signal `state`).

## Páginas / vistas principales

> Datos: ruta de `app.routes.ts`; servicios de `core/services/`; endpoints de `api.ts`.
> Guards: `authGuard` salvo que se indique. **Interpretación** marcada como tal.

### Splash — `features/splash/pages/splash-page`
- **Ruta:** `''` (raíz). Sin guard.
- **Responsabilidad:** pantalla inicial; "calienta" la API (`GET /ping`, `API.ping`) y redirige.
- **Datos/eventos:** ping de salud al backend.

### Auth — `features/auth/pages/auth-page` (+ login/register/verify)
- **Ruta:** `/auth/login` (lazy), bajo `AuthLayout`, con `guestGuard`. `register`/`verify`
  redirigen a `login` (flujo unificado en `auth-page`).
- **Responsabilidad:** login por OTP (pedir código, verificar) y registro.
- **Servicios:** `AuthService` (`/auth/check-email`, `/auth/otp/request`, `/auth/otp/verify`),
  `SessionService` (guarda el `Player`). Detalle completo en `03-login.md`.
- **Estado local:** email ingresado, código, paso del wizard (Interpretación).

### Lobby — `features/lobby/pages/lobby-page`
- **Ruta:** `/lobby` (authGuard).
- **Responsabilidad:** listar/crear partidas, matchmaking, unirse por código.
- **Servicios/endpoints:** `GameService` → `GET/POST /games`, `POST /games/matchmaking`,
  `POST /games/join-by-code`, `GET /games/active-for-player`.
- **Subpáginas:** `waiting-room-page` (`/lobby/waiting/:gameId`), `aprender-page` (`/info/aprender`).
- **Componentes:** `match-found`.

### Game — `features/game/pages/game-page`
- **Ruta:** `/game/:id` (authGuard). Es **la pantalla central**.
- **Responsabilidad:** jugar la partida en tiempo real.
- **Datos:** `GameStateView` que llega por **WebSocket** (`WebSocketService.state`, signal) y por
  REST al entrar (`GET /games/{id}` con `viewerId`).
- **Acciones:** `POST /games/{id}/actions` vía `GameService.executeAction`.
- **Otros endpoints:** `GET /games/{id}/log`, `GET /games/{id}/chat`, `GET /games/{id}/reconnect`.
- **WS:** suscripción a `/topic/game/{id}/state/{playerId}`, `/events`, `/chat`, `/emote`,
  y `/user/queue/errors`. Chat y emotes salen por `/app/game/{id}/chat` y `/app/game/{id}/emote`.
- **Componentes:** `ptcgl-board` (tablero estilo PTCG Live), `setup-wizard` (mulligan/setup interactivo).
- **Páginas hermanas (sin lógica):** `board-preview` (`/board-preview`), `partida-test`
  (`/partida-test`) — **maquetas visuales**, sin guard, sin engine.

#### Estado interno de `game-page` — CONFIRMADO (etapa 3)
Archivo `game-page.ts` (~1100 líneas, OnPush). Es de lejos el componente más complejo del FE.

- **Servicios inyectados:** `GameService`, `CardService`, `PetService`, `PetDisplayPreferenceService`,
  `ActionLogService`, `Title`, `ToastService`, `SessionService`, `WebSocketService`,
  `BoosterShopService`, `ActivatedRoute`, `Router`, `DestroyRef`.
- **Señales de estado:** `gameId`, `state` (el `GameStateView`), `loading`, `error`,
  `selectedHandIndex`, `selectedAction` (`PLAY|ENERGY|ATTACK|EVOLVE|ABILITY|TOOL_TARGET`),
  `actionMessage`, `retreatPendingBenchIndex`, `abilitySourceBenchIndex`, `highlightedTargets`,
  `confirmingConcede`, `pendingAction` (debounce), `gameOverReason`, `feedOpen`, `unreadChat`,
  `opponentEmote`, `coinFlipAnimating/Done`, `selectedPreviewCard`, `debugMenuOpen`.
- **Computed:** `myView` / `opponentView` (resuelven cuál `PlayerView` soy yo según `currentPlayer`),
  `myPendingDecision`, `setupDecision`, `setupCards`, `mulliganDrawOptions`, `promotionOptions`,
  `benchIsFull`, `didIWin`, `winnerName`, `attackBlockReasons`, `betweenTurnsActive`.
- **Cómo recibe actualizaciones:** `toObservable(ws.state)` → `state.set(...)`. Además
  `ws.events$` (toasts + action log), `ws.errors$` (toast de error), `ws.emotes$` (emote del rival),
  `ws.chat$` (badge de no leídos). **Fallback de polling:** `interval(4000)` llama `loadState()`
  (`GET /games/{id}` con `viewerId`) si el WS no está `CONNECTED`.
- **Cómo envía acciones:** `sendAction(GameAction)` → `gameService.executeAction` → `POST /games/{id}/actions`.
  Tiene **debounce** (`pendingAction`, timeout 8s) para evitar doble envío. Acciones: `PLAY_BASIC`,
  `ATTACH_ENERGY`, `PLAY_TRAINER`, `EVOLVE`, `RETREAT`, `ATTACK`, `USE_ABILITY`, `END_TURN`,
  `RESOLVE_SELECTION`.
- **Conexión engine/backend:** `ws.connect(gameId, playerId)` al iniciar; el estado real lo decide
  siempre el BE (el FE solo refleja). Hay validaciones de UX que **espejan** reglas del BE
  (`attackBlockReason`, `retreatBlockReason`, `effectiveRetreatCost`) pero la regla autoritativa
  vive en el engine.
- **Errores/carga:** `loading`, `error` + `toast`; si el WS cae durante partida activa avisa por toast.
- **Rendición:** `concede()` → `DELETE /games/{id}`; además en `pagehide` hace un `fetch` con
  `keepalive` para abandonar si cerrás la pestaña.
- **Componentes hijos reales:** `ptcgl-board`, `setup-wizard`, `chat`, `turn-banner`, `action-log`,
  `decision-modal`, directiva `card-tilt`.
- **Posible inconsistencia detectada (ver doc 08 / hallazgos):** al ganar, el FE llama
  `shopService.earnCredits(200)` (créditos locales en localStorage) además de los créditos que
  otorga el BE (`CREDITS_WIN = 50`). Son dos sistemas de créditos distintos.

### Deck Builder — `features/deck-builder/pages/deck-builder-page`
- **Rutas:** `/deck-builder`, `/deck-builder/new`, `/deck-builder/:id`,
  `/deck-builder/customize/:id`, `/deck-builder/styles-legacy/:id` (legacy, candidata a borrar).
- **Responsabilidad:** crear/editar/clonar/personalizar mazos.
- **Servicios/endpoints:** `DeckService` → `GET/POST/PUT/DELETE /decks`, `/decks/random`,
  `/decks/public`, `/decks/{id}/visibility`, `/decks/{id}/customization`, `/decks/player/{id}`.
  Catálogo de cartas vía `CardService` (`/cards`).
- **Nota (memoria del proyecto):** "Duplicar" reusa el endpoint de creación y copia overrides de
  estilo/customización guardados en localStorage por id de mazo.

### Pokédex — `features/pokedex/pages/pokedex-page`
- **Ruta:** `/pokedex` (authGuard).
- **Responsabilidad:** explorar el catálogo de cartas.
- **Servicios/endpoints:** `CardService` (`GET /cards`, `GET /cards/{id}`),
  `DictionaryService` (`/dictionaries/types|subtypes|rarities`), `SupportedSetService` (`/sets/supported`).
- **Componentes:** `battle-scene`, modelos de dominio en `pokedex/domain/models`.

### Ranking — `features/ranking/pages/ranking-page`
- **Ruta:** `/ranking` (authGuard).
- **Responsabilidad:** mostrar ranking/historial.
- **Datos:** **no tiene endpoint propio**; se deriva de `GET /games/history` (`GameService.getHistory`).
  Deuda conocida (`docs/fe-be-connection-map.md` §3): si crece (ELO/temporadas) → `GET /ranking`.

### Profile — `features/profile/pages/profile-page`
- **Ruta:** `/profile` (lazy, authGuard).
- **Responsabilidad:** perfil del jugador (avatar, mascotas, logros, stats, badges).
- **Servicios/endpoints:** `PlayerService` (`GET/PUT /players/{id}`, avatar),
  `PetService` (`/pets/catalog`, `/players/{id}/pets`, `/active`), `/players/{id}/credits`,
  `/players/{id}/achievements`, `CosmeticsService`.
- **Componentes:** `avatar-builder`, `trainer-card`, `gym-badges`, `stats-panel`,
  `challenges-panel`, `particle-background`, `profile-customization-modal`, `favorite-card`.
- **Deuda:** XP/niveles, desafíos/badges/título viven hoy en **localStorage** (no en BD).

### Shop — `features/shop/pages/shop-page`
- **Ruta:** `/shop` (authGuard).
- **Responsabilidad:** comprar sobres/boosters.
- **Servicios:** `BoosterShopService` (estado en **localStorage**: `tcg_credits`, `tcg_owned_cards`,
  `tcg_claimed_milestones`), `PackService` (`POST /packs/open`).
- **Deuda conocida:** parte viola "PostgreSQL es la única fuente de verdad" (decisión pendiente:
  persistir o declarar cosmético del TPI).

### Battle Pass — `features/battle-pass/pages/battle-pass-page`
- **Ruta:** `/battle-pass` (lazy, authGuard).
- **Servicios/endpoints:** `BattlePassService` (`GET /battle-pass?playerId=`,
  `POST /battle-pass/rewards/{level}/claim`).

### Community — `features/community/pages/community-page` (CONFIRMADO etapa 3)
- **Archivo:** `community-page.ts` (componente standalone, OnPush, template inline).
- **Ruta:** `/community` (lazy, authGuard).
- **Qué muestra:** grilla de **mazos públicos** compartidos por la comunidad (nombre, jugador,
  cantidad de cartas, cartas únicas, badge "Público"). Estados de loading (skeletons) y vacío.
- **Datos:** **internos** (no externos). Inyecta `DeckService`, `Title`, `DestroyRef`.
- **Endpoint:** `this.deckService.getPublic()` → `GET /decks/public`.
- **Estado local:** `decks = signal<Deck[]>([])`, `loading = signal(true)`.
- **Acciones del usuario:** navegar a `/deck-builder` ("Compartir mazo" / "Crear mazo") vía `routerLink`.
- **Helper:** `uniqueCards(deck)` = `new Set(deck.cards.map(c => c.id)).size`.
- **Estado de completitud:** la página está **completa**; lo que en etapa 2 quedó como
  "Requiere confirmación" era solo no haberla leído. No tiene features incompletas detectables.

### Errores — `server-error` (`/error`) y `not-found` (`**`)
- Páginas de error 5xx y 404 (lazy). `serverErrorInterceptor` redirige a `/error` ante fallos.

## Manejo de estado (Hecho + Interpretación)

- **Sesión:** `SessionService` (signal `currentPlayer` + localStorage `pokemon_tcg_player`).
- **Partida en vivo:** `WebSocketService.state` (signal) actualizado por STOMP.
- **Estado de conexión WS:** signal `connectionState` (`CONNECTED|RECONNECTING|DISCONNECTED`).
- **Local por feature:** señales/propiedades dentro de cada page component.
- **No hay NgRx/store global:** estado distribuido en servicios singleton + signals (Interpretación).

## Manejo de eventos (Hecho)

- **HTTP:** Observables de RxJS desde los servicios; los componentes se suscriben.
- **WebSocket:** `events$`, `chat$`, `emotes$`, `errors$` (Subjects RxJS) + signal `state`.
- **Errores HTTP:** `server-error.interceptor` para 5xx; `catchError` por servicio (p. ej.
  `getActiveGameForPlayer` mapea 404 → `null`).

## Consumo de datos externos (Hecho)

- **Integración con sitio externo:** `external-auth.service.ts` + `IntegrationController`/
  `WebhookController` en BE (`docs/INTEGRACION_SITIO_EXTERNO_CONTRATO.md`). Webhook
  `/api/webhooks/pet-acquired` otorga mascotas desde una compra externa.
- **Imágenes de cartas:** URLs servidas por el catálogo (set xy1/bw10/sv3pt5).
- El catálogo de cartas **no** se consume de una API pública en runtime: se siembra por Flyway
  (ver `07`). Las páginas de datos (pokedex, deck-builder, ranking, profile) consumen endpoints
  **internos** del BE.
- *Nota de alcance:* el detalle fino del contrato de integración externa
  (`INTEGRACION_SITIO_EXTERNO_CONTRATO.md`) no se profundizó en estas guías; el resto del consumo
  de datos del FE está verificado.

## Nivel de optimización / complejidad (Interpretación)

- **Optimización:** lazy loading de rutas, `eventCoalescing`, signals (re-render granular),
  parseo Zod defensivo, reconexión WS con backoff exponencial (`calculateReconnectDelay`).
- **Complejidad:** alta en `game-page` + `ptcgl-board` (estado en vivo, decisiones pendientes,
  chat/emotes, reconexión). El resto de páginas son CRUD/listado más simples.

## Decisiones técnicas defendibles (Interpretación)

- **Standalone + lazy:** menos boilerplate que NgModules, mejor first load.
- **Signals + RxJS:** signals para estado de UI, RxJS para streams/HTTP — usar cada uno donde brilla.
- **Zod en el borde:** el FE no confía ciegamente en el backend; valida el contrato en runtime.
- **API centralizada (`api.ts`):** un solo lugar para cambiar URLs.
- **Feature-based:** escala mejor que organizar por tipo técnico.

## Posibles mejoras (Interpretación)

- Migrar a BD lo que hoy vive en localStorage (shop, XP, desafíos) para cumplir la regla del proyecto.
- Endpoint propio de ranking si crece la feature.
- Eliminar rutas/legacy (`deck-builder/styles-legacy`).
- Renombrar `jwt.interceptor` (no usa JWT).
- Tests E2E de los flujos críticos ya existen (Playwright); ampliar cobertura de `game-page`.
