# 08 — Banco de preguntas posibles para la defensa

> Cada pregunta trae una **respuesta breve / dónde mirar**. No desarrolladas a propósito:
> sirven para repasar. Profundizar en el doc indicado.

## ⭐ Hallazgos confirmados en la etapa 3 (verificación de código)

Preguntas finas que el profe podría hacer y que ahora tenemos **confirmadas contra el código**:

- **¿Dónde vive el estado de la partida mientras se juega?** En la columna **JSONB
  `games.state_snapshot`** (`GameEntity`). En cada acción se deserializa, el engine lo procesa y se
  vuelve a serializar; **no vive en memoria** y **sobrevive a reinicios**. Concurrencia con lock
  pesimista (`findByGameIdForUpdate`) + optimista (`@Version`). → `04`, `06`.
- **¿Hay un handler global de excepciones?** Sí: `GlobalExceptionHandler` (`@ControllerAdvice`),
  devuelve `ErrorApi`/`ValidationErrorResponse` con mapeos 400/401/403/404/409/422/429/503/500. → `06`.
- **¿La cookie tiene `Secure`/`SameSite`?** No, solo `httpOnly`/`path`/`maxAge` (no hay Spring
  Security). Mejora para prod. → `03`.
- **¿Las sesiones expiran/se limpian?** No. `UserSessionEntity` no tiene `expiresAt`, no hay
  `@Scheduled` ni purga; solo se borran en logout. El UUID server-side no caduca. → `03`.
- **¿Y `/auth/me`?** No existe en el backend y nadie lo llama en el FE: código muerto. → `03`, `07`.
- **¿Qué hace la página Comunidad?** Lista mazos públicos vía `GET /decks/public`. → `05`.

> Estado final de las confirmaciones de la etapa 2: **todas resueltas**, salvo el detalle de DTOs
> internos de Decks/Players/Pets (no críticos) y el alcance exacto de la integración externa, que
> quedan como "no profundizado", no como incierto.

## Arquitectura general
- **¿Cómo está dividido el proyecto?** FE Angular + BE Spring Boot + PostgreSQL. → `01`.
- **¿Cuál es la idea rectora de la arquitectura?** Mantener el `GameEngine` puro (sin Spring/JPA/WS). → `02`, `04`.
- **¿Por qué separar engine de la capa Spring?** Testeabilidad y desacople del transporte. → `04`.
- **¿Cómo se comunican FE y BE?** REST/JSON + WebSocket/STOMP. → `07`.
- **¿Cómo aísla el engine del resto?** Facade (`GameEngine`) + Observer (`GameEventPublisher`). → `02`.

## Frontend
- **¿Qué framework y versión?** Angular ^21, standalone + signals. → `05`.
- **¿Cómo organizás el código?** Feature-based (`core/features/shared`). → `05`.
- **¿Cómo manejás el estado?** Signals + servicios singleton; sin NgRx. → `05`.
- **¿Cómo consumís el backend?** Servicios en `core/services` con `HttpClient` + `api.ts`. → `05`, `07`.
- **¿Para qué usás Zod?** Validar el contrato de las respuestas en runtime. → `05`.
- **¿Cómo recibís el estado de partida?** Signal `state` en `WebSocketService` (STOMP). → `05`, `07`.
- **¿Qué es lazy loading y dónde lo usás?** `loadComponent` en rutas. → `app.routes.ts`.

## Backend
- **¿Qué capas tenés?** Controller → Service(+impl) → Repository → BD; engine aparte. → `06`.
- **¿Cómo inyectás dependencias?** Por constructor (Lombok `@RequiredArgsConstructor`). → `06`.
- **¿Por qué interfaz + impl en servicios?** Inversión de dependencias / testeo. → `06`.
- **¿Cómo conectás el engine con Spring?** `GameCommandServiceImpl` llama `engine.applyAction`. → `06`, `04`.
- **¿Cómo exponés datos sin filtrar entidades?** DTO + Mapper (ModelMapper). → `06`.
- **¿Qué hace `GameStateBroadcaster`?** Manda vista filtrada por jugador + espectador. → `04`, `07`.

## Login / Autenticación
- **¿Usás JWT?** No. OTP por email + cookie de sesión httpOnly server-side. → `03`.
- **(Trampa) ¿Y el `jwt.interceptor`?** Solo agrega `withCredentials`; nombre legacy, no usa JWT. → `03`.
- **¿Dónde se guarda la sesión?** Tabla `user_sessions` (`UserSessionEntity`) + cookie UUID. → `03`.
- **¿Cómo se valida la identidad por request?** `SessionAuthFilter` resuelve la cookie → `authPlayerId`. → `03`.
- **¿Cómo evitás que un jugador actúe por otro?** `assertPlayer()` (Forbidden si no coincide). → `03`.
- **¿Cómo cerrás sesión?** `POST /auth/logout` borra la fila y expira la cookie. → `03`.
- **¿Riesgos?** OTP en memoria, sin rate limit, cookie sin Secure/SameSite explícito. → `03`.

## Engine
- **¿Cómo representás el estado?** `GameState` (POJO) con dos `PlayerState`. → `04`.
- **¿Cómo se aplica una acción?** `applyAction` valida turno/decisión y despacha (Command). → `04`.
- **¿Qué es una `PendingDecision`?** Decisión que el motor espera del jugador. → `04`.
- **¿Cómo resolvés un ataque?** `AttackPipeline` de 7 pasos (Chain of Responsibility). → `02`, `04`.
- **¿Cómo manejás 461 cartas distintas?** Strategy + `EffectRegistry` por `cardId`. → `02`, `04`.
- **¿Cómo detectás la victoria?** `VictoryConditionChecker` + `KnockoutResolver`. → `04`.
- **¿Hay IA del oponente?** No, es PvP; las maquetas `partida-test`/`board-preview` no tienen lógica. → `04`.
- **¿Es determinista?** Sí, `rngSeed` deriva del `gameId` (predecible — ver mejora). → `04`.

## Base de datos
- **¿Qué motor y por qué?** PostgreSQL: dominio relacional, integridad, transacciones. → `06`.
- **¿Cómo gestionás el esquema?** Flyway (68 migraciones) + `ddl-auto=validate`. → `06`.
- **¿Por qué `validate` y no `update`?** El esquema lo controla Flyway, no Hibernate. → `06`.
- **¿Cómo modelás las cartas?** Herencia (Pokémon/Trainer/Energy). → `06`.
- **¿H2 en algún lado?** Solo tests; integración con Testcontainers (PostgreSQL real). → `06`.

## Patrones GoF
- **¿Qué patrones usás y dónde?** Facade, Command, CoR, Strategy, State, Observer (+Repository). → `02`.
- **¿Por qué State para las fases pero enum para `GameStatus`?** ADR-002: State para comportamiento,
  enum para etiqueta persistida. → `02`.
- **¿Repository es GoF?** Es patrón DAO/arquitectónico (Spring Data), no GoF puro. → `02`.
- **¿Algún patrón "aproximado"?** Factory (`EffectRegistryFactory`), Composite (`CompositeGameEventPublisher`). → `02`.
- **¿Qué alternativa más simple había a Strategy?** Un `switch(cardName)` gigante (inmantenible). → `02`.

## Optimización
- **¿Qué optimizaciones en FE?** Lazy load, signals, eventCoalescing, backoff WS. → `05`.
- **¿Y en BD?** Índices por migración (`V7`). → `06`.
- **¿Cuellos de botella?** OTP en memoria, broker WS en memoria, catálogo sin paginar. → `06`, `03`.
- **¿Cómo escalarías el WS?** Broker externo (RabbitMQ), OTP/sesión en Redis. → `06`.

## Decisiones técnicas
- **¿Por qué cookie y no JWT?** Revocación inmediata + httpOnly (anti-XSS). → `03`.
- **¿Por qué OTP y no password?** Menos superficie de ataque, sin gestión de contraseñas. → `03`.
- **¿Por qué engine puro?** Testeable, portable, desacoplado del framework. → `04`.
- **¿Por qué signals + RxJS?** Cada uno donde brilla (UI vs streams). → `05`.
- **¿Por qué Zod en el FE?** No confiar ciegamente en el contrato del backend. → `05`.

## Posibles mejoras (para cerrar fuerte)
- Persistir en BD lo que hoy está en localStorage (shop, XP, desafíos). → `05`, `07`.
- OTP/sesión en Redis + rate limiting + cookie Secure/SameSite. → `03`.
- Endpoint propio de ranking (ELO/temporadas). → `05`.
- Seed RNG aleatoria persistida (no derivada del `gameId`). → `04`.
- Renombrar `jwt.interceptor` y limpiar referencias a "JWT". → `03`.
- Broker STOMP externo para escalar tiempo real. → `06`.

## Preguntas "trampa" frecuentes
- **"¿Esto usa JWT?"** No, aunque el nombre lo sugiera. Saber explicarlo. → `03`.
- **"Mostrame el patrón X en el código."** Tener a mano archivo+clase de la tabla en `02`.
- **"¿Dónde está la lógica de negocio?"** En BE (engine + services); el FE no decide reglas. → `04`, `06`.
- **"¿Qué pasa si dos jugadores juegan a la vez?"** Control de turno en `applyAction` + topics
  filtrados por jugador. → `04`, `07`.
- **"¿Cómo se reconecta un jugador que se cae?"** `GET /games/{id}/reconnect` + reconexión WS
  con backoff. → `05`, `07`.
