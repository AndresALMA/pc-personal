# 06 — Backend (arquitectura)

> **Hecho** = verificado (código, `pom.xml`, `application.properties`). **Interpretación** = diseño.

## Lenguaje y framework (Hecho)

- **Lenguaje:** Java. **Framework:** Spring Boot (spring-boot-starter-parent).
- **Build:** Maven (`BE/pom.xml`, `mvnw`).
- **Paquete raíz:** `ar.edu.utn.frc.tup.piii` (`BE/src/main/java/...`). 359 archivos `.java`.

## Dependencias clave (Hecho — `BE/pom.xml`)

- `spring-boot-starter-web` — REST.
- `spring-boot-starter-data-jpa` + `postgresql` — persistencia (Hibernate sobre PostgreSQL).
- `spring-boot-starter-validation` — bean validation (`@Valid`).
- `spring-boot-starter-websocket` — STOMP/WebSocket.
- `spring-boot-starter-mail` — envío de OTP por email.
- `flyway` + `flyway-database-postgresql` — migraciones versionadas.
- `modelmapper` — mapeo entity ↔ DTO.
- `springdoc-openapi-starter-webmvc-ui` — Swagger UI.
- `spring-boot-starter-actuator` — health/metrics.
- `lombok` — boilerplate (getters/builders).
- Test: `spring-boot-starter-test`, `testcontainers` (PostgreSQL), `h2` (tests), JUnit Jupiter.
- Calidad: Checkstyle, PMD, JaCoCo (cobertura ≥ 80%), Javadoc.

## Estructura de paquetes (Hecho) y responsabilidad

| Paquete | Responsabilidad |
|---|---|
| `controllers/` | Endpoints REST (capa web). 16 controllers. |
| `services/` (+`impl/`, `support/`) | Lógica de aplicación/orquestación. Interfaz + impl. |
| `repositories/` | Acceso a datos (Spring Data JPA). **Repository pattern**. |
| `entities/` (+`enums/`) | Entidades JPA (mapeo a tablas). |
| `models/` | Modelos de dominio (POJOs usados por engine/servicios, p. ej. `Card`, `Player`). |
| `dtos/` | Objetos de transferencia (request/response/views) por subdominio. |
| `mappers/` | Conversión entity ↔ dto ↔ model (ModelMapper + mappers a medida). |
| `engine/` | **Motor de reglas puro** (ver `04-engine.md`). Sin Spring/JPA/WS. |
| `websocket/` | STOMP: broadcaster, publishers (Observer), handshake, auth de suscripción, chat/emote. |
| `security/` | `SessionAuthFilter` (resuelve cookie de sesión → playerId). |
| `configs/` | Configuración (WebSocket, CORS, Swagger, ModelMapper, SPA, Flyway repair, sets soportados). |
| `clients/` | Clientes a servicios externos (integración). |
| `certification/` | Certificación de cartas (proceso de validación del catálogo). |
| `exceptions/` | Excepciones de dominio + handler global (`GlobalExceptionHandler`). |

### Handler global de excepciones — CONFIRMADO (etapa 3)

**Hecho.** `exceptions/GlobalExceptionHandler.java`, anotado con **`@ControllerAdvice`** y un
**`@ExceptionHandler`** por tipo. Devuelve `dtos/common/ErrorApi`
(`timestamp`, `status`, `error`, `message`) o `dtos/common/ValidationErrorResponse`
(con lista de `FieldError`) para errores de validación. Mapeo a HTTP:

| Excepción | HTTP |
|---|---|
| `BadRequestException`, `IllegalArgumentException`, `HttpMessageNotReadableException`, `MethodArgumentTypeMismatchException`, `MethodArgumentNotValidException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `ResourceNotFoundException` | 404 |
| `InvalidTurnException`, `ConflictException`, `DataIntegrityViolationException`, `ObjectOptimisticLockingFailureException` | 409 |
| `RuleViolationException` | 422 |
| `TooManyRequestsException` | 429 |
| `HttpClientErrorException` / `HttpServerErrorException` (API externa) | 503 |
| `Exception` (genérica, se loguea) | 500 |

## Controladores / endpoints (Hecho — `controllers/`)

16 controllers:
`AuthController`, `GameController`, `DeckController`, `CardController`, `PlayerController`,
`PetController`, `AdminPetController`, `PackController`, `BattlePassController`,
`CosmeticsController`, `DictionaryController`, `SupportedSetController`,
`CardCertificationController`, `IntegrationController`, `WebhookController`, `PingController`.

`GameController` (`/games`) es el central: crear/listar/obtener partida, join, join-by-code,
matchmaking, actions, log, chat, reconnect, history, active-for-player, abandon (DELETE).
Tabla completa de endpoints en `07-comunicacion-front-back.md`.

## Capas y clases principales (Hecho)

```
Controller (REST/validación)
   → Service (interfaz) / ServiceImpl (lógica, @Transactional)
      → Repository (JPA)  →  PostgreSQL
      → GameEngine (motor puro)  →  GameEventPublisher (Observer) → WebSocket
      → Mapper (entity↔dto↔model)
```

Servicios destacados:
- `GameSessionService` / `GameSessionServiceImpl` — ciclo de vida de la partida (crear, join, listar).
- `GameCommandService` / `GameCommandServiceImpl` — aplica acciones: carga estado, llama
  `engine.applyAction(...)`, captura errores (los manda al jugador por WS) y hace
  `broadcaster.broadcastState(state)`. **Es la costura Spring↔engine.**
- `MatchmakingService` — emparejamiento rápido.
- `OtpService` / `SessionStore` — autenticación (ver `03-login.md`).
- `DeckService`, `CardService`, `PlayerService`, `PetService`, `BattlePassService`,
  `CosmeticsService`, `CreditService`, `AchievementService`, `PackService`.
- `support/GameStateSerializer` (serializa `GameState` para persistir/reconectar),
  `support/ActionRequestConverter` (DTO de acción → `PlayerAction` del engine).
- `WebhookOutboundService` + `impl/WebhookGameEventListener` — integración externa (Observer del juego).

## Modelos / entidades (Hecho — `entities/`)

~25 entidades JPA, entre ellas:
`PlayerEntity`, `UserSessionEntity`, `CardEntity` (+ `PokemonCardEntity`, `TrainerCardEntity`,
`EnergyCardEntity`, `AttackEntity`, `AbilityEntity`, `WeaknessResistanceEntity`),
`DeckEntity`, `GameEntity`, `GamePlayerEntity`, `GameActionLogEntity`, `GameChatMessageEntity`,
`PlayerCardEntity`, `PlayerInventoryItemEntity`, `PetCatalogEntity`, `PlayerPetEntity`,
`PetRedeemCodeEntity`, `AchievementEntity`, `PlayerAchievementEntity`,
`BattlePassProgressEntity`/`QuestEntity`/`RewardClaimEntity`/`ActionEventEntity`,
`PurchaseWebhookEventEntity`.

> Nota de diseño: las cartas usan **herencia** (Pokémon/Trainer/Energy) — patrón típico de TCG.

## Base de datos (Hecho)

- **PostgreSQL** es la BD de producción (`application.properties`:
  `jdbc:postgresql://localhost:5432/pokemon_tcg`, dialecto `PostgreSQLDialect`).
- **H2** solo para tests; **Testcontainers** levanta PostgreSQL real en tests de integración.
- **Conexión:** Spring Data JPA / Hibernate; credenciales por variables de entorno
  (`DB_URL`, `DB_USERNAME`, `DB_PASSWORD`).
- **`spring.jpa.hibernate.ddl-auto=validate`** → Hibernate **no** crea/modifica el esquema;
  solo valida que coincida con las entidades. El esquema lo controla **Flyway**.
- **Migraciones:** Flyway, 68 archivos en `db/migration` (V1 … V71), `out-of-order=true`.
- `docker-compose.yml` levanta PostgreSQL local.

### Por qué PostgreSQL (Interpretación — defendible)
- Relacional: el dominio es altamente relacional (jugadores, mazos, cartas, partidas, logs).
- Integridad referencial y transacciones (consistencia del estado de juego/economía).
- Regla del proyecto: **"PostgreSQL es la única fuente de verdad"** (`CLAUDE.md`).
- Flyway + `ddl-auto=validate` → esquema versionado y reproducible (no "magia" de Hibernate).

## Organización de dependencias (Hecho + Interpretación)

- **Inyección por constructor** (visible en `AuthController`, `WebSocketConfig`,
  `GameCommandServiceImpl`) → favorece inmutabilidad y testeo; Lombok `@RequiredArgsConstructor`
  en varias clases (`SessionStore`).
- **Interfaz + impl** en servicios → permite mockear y respetar inversión de dependencias.
- **`GameEngine` se instancia como bean** y arma su grafo interno (constructor por defecto);
  el `engine` no depende de Spring (la inyección la hace la capa Spring alrededor).

## CORS / seguridad web (Hecho)
- `configs/CorsConfig` + `cors.allowed-origins` (default `http://localhost:4200`).
- `SessionAuthFilter` (`OncePerRequestFilter`) resuelve la cookie en cada request sin rechazar
  por sí mismo; los endpoints sensibles llaman `requirePlayer()`/`assertPlayer()`.
- WS: `SubscriptionAuthInterceptor` impide suscribirse al topic de otro jugador (RNF-05).

## Nivel de optimización actual (Interpretación + Hecho)
- Índices en BD agregados por migración (`V7__add_indexes...`).
- `@Transactional` en servicios; lectura/escritura separada donde aplica.
- Broadcast filtrado por jugador (evita mandar estado completo a todos).
- **CONFIRMADO (etapa 3):** `GET /cards` no usa paginación (devuelve el catálogo completo). No se
  encontró caché explícita del catálogo. Aceptable para 461 cartas, pero a vigilar si crece.

## Posibles cuellos de botella (Interpretación — defendible)
1. **OTP en memoria** (`ConcurrentHashMap`) → no escala horizontalmente (ver `03-login.md`).
2. **Estado de partida — CONFIRMADO (etapa 3):** vive en la **columna JSONB `games.state_snapshot`**
   (`GameEntity`, `@JdbcTypeCode(SqlTypes.JSON)`), no en memoria. `GameCommandServiceImpl.applyAction`
   hace `findByGameIdForUpdate` (SELECT FOR UPDATE) → `serializer.deserialize` → `engine.applyAction`
   → `serializer.serialize` → `save`. Se serializa/deserializa el estado completo **en cada acción**:
   robusto y sobrevive reinicios, pero con costo por acción y muchas partidas concurrentes puede
   pesar (mitigado por el lock por fila + `@Version`). Detalle en `04-engine.md`.
3. **`GET /cards`** sin paginación devolvería 461 cartas (aceptable, pero a vigilar).
4. **Broadcast** a topics: con muchas partidas, el broker simple en memoria es el límite
   (Spring `enableSimpleBroker`, no un broker externo tipo RabbitMQ).

## Posibles mejoras (Interpretación)
- Broker STOMP externo (RabbitMQ/ActiveMQ) para escalar WS.
- OTP/cache en Redis.
- Paginación/cache en catálogo.
- Mover a BD lo que el FE guarda en localStorage (shop, XP).

## Decisiones técnicas defendibles oralmente
- **Engine puro fuera de Spring** → testeable y portable (el diferencial del proyecto).
- **Flyway + `ddl-auto=validate`** → esquema bajo control, no autogenerado.
- **Interfaz/impl + DI por constructor** → SOLID, testeable.
- **DTO/Mapper** → no se exponen entidades JPA en la API (separación dominio/transporte).
- **Cookie de sesión server-side** en vez de JWT → revocación inmediata (ver `03-login.md`).
