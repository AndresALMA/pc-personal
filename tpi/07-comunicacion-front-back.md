# 07 — Comunicación Frontend ↔ Backend

> **Hecho** = verificado (`controllers/*`, `FE/core/constants/api.ts`, servicios FE).
> Etapa 3: DTOs de auth y games **confirmados** leyendo `dtos/requests/*` y `dtos/auth/*`.
> Referencia previa del equipo: `docs/fe-be-connection-map.md`.

## Tecnologías por capa (Hecho)

| | Frontend | Backend |
|---|---|---|
| Lenguaje | TypeScript | Java |
| Framework | Angular `^21.1.0` | Spring Boot |
| Cliente/servidor HTTP | `HttpClient` (RxJS) | Spring MVC (`@RestController`) |
| Tiempo real | `@stomp/stompjs` + `sockjs-client` | spring-websocket (STOMP) |
| Serialización | JSON (+ validación Zod) | JSON (Jackson) + DTO/ModelMapper |

## Dos canales de comunicación (Hecho)

1. **REST/JSON** — operaciones request/response (auth, lobby, decks, cartas, perfil, acciones).
2. **WebSocket/STOMP sobre SockJS** — estado de partida en vivo, eventos, chat, emotes, errores.

Base URL: `environment.apiBase` (FE). Endpoint WS: `/ws` (SockJS).

## Cómo viaja la identidad (Hecho)
- REST: cookie httpOnly `pokemon_session`; el `jwt.interceptor` agrega `withCredentials: true`
  a todas las requests para que la cookie viaje. El BE la resuelve en `SessionAuthFilter`.
- WS: `PlayerHandshakeHandler` resuelve el player en el handshake; query `?gameId&playerId`.

---

## Endpoints REST (Hecho)

Método y ruta verificados. DTOs de **Auth** y **Games** confirmados (etapa 3) leyendo
`dtos/requests/*`, `dtos/auth/*` y `dtos/responses/*`. En Decks/Players/Pets se listan rutas y
servicio consumidor (DTOs internos no detallados uno por uno).

### Auth — `AuthController` (`/auth`) — DTOs CONFIRMADOS (etapa 3)
| Método | Ruta | Body (DTO real) | Devuelve | Consumido por |
|---|---|---|---|---|
| POST | `/auth/check-email` | `CheckEmailRequest { email }` | `{ exists: boolean }` | `auth-page` |
| POST | `/auth/otp/request` | `OtpRequestDto { email }` | `200` vacío | `auth-page` |
| POST | `/auth/otp/verify` | `OtpVerifyDto { email, code:6díg }` | `AuthResponse { player }` + Set-Cookie | `auth-page` |
| POST | `/auth/logout` | — (cookie) | `200` | navbar / `session.service` |
| GET | `/auth/me` | — | **NO EXISTE en el BE** | **nadie** (código muerto en FE) |

> **`/auth/me` — CONFIRMADO: no implementado en el BE y sin llamadores en el FE.** Definido en
> `api.ts` y `auth.service.ts.me()`, pero `grep "\.me("` no encuentra usos. `AuthController` no lo
> mapea. No genera request real. Detalle en `03-login.md`.

### Games — `GameController` (`/games`) — DTOs CONFIRMADOS (etapa 3)
| Método | Ruta | Body / Params (DTO real) | Devuelve | Consumido por |
|---|---|---|---|---|
| POST | `/games` | `CreateGameRequest { player1Id, deckId1, isPrivate }` | `GameSummaryResponse` | lobby |
| GET | `/games` | `?status` | `GameSummaryResponse[]` | lobby |
| GET | `/games/{id}` | `?viewerId` (validado, no confiado) | `GameStateView` | game-page |
| POST | `/games/{id}/join` | `JoinGameRequest { player2Id, deckId2 }` | `GameStateView` | lobby/waiting |
| POST | `/games/matchmaking` | `QuickMatchRequest { playerId, deckId }` | `GameStateView` | lobby |
| POST | `/games/join-by-code` | `JoinByCodeRequest { roomCode, player2Id, deckId2 }` | `GameStateView` | lobby |
| POST | `/games/{id}/actions` | `ActionRequest { type, playerId(String), handIndex, attackIndex, … }` | `GameStateView` | game-page |
| GET | `/games/{id}/log` | — | `ActionLogEntryResponse[]` | game-page |
| GET | `/games/{id}/chat` | — | `ChatMessage[]` | game-page |
| GET | `/games/{id}/reconnect` | `?playerId&lastSequence` | `ReconnectResponse` | game-page |
| GET | `/games/history` | `?playerId` | `GameHistoryResponse[]` | ranking |
| GET | `/games/active-for-player` | `?playerId` | `GameSummaryResponse` (404→null en FE) | lobby |
| DELETE | `/games/{id}` | `?playerId` | `204/200` | game-page (abandonar) |

### Decks — `DeckController` (`/decks`) *(métodos por `api.ts`/`deck.service`)*
| Método | Ruta | Consumido por |
|---|---|---|
| GET/POST | `/decks` | deck-builder |
| GET | `/decks/random` | deck-builder |
| GET | `/decks/public` | deck-builder |
| GET/PUT/DELETE | `/decks/{id}` | deck-builder |
| GET | `/decks/player/{id}` | deck-builder / lobby |
| PATCH | `/decks/{id}/visibility` | deck-builder |
| PUT/GET | `/decks/{id}/customization` | deck-customization |

### Cards / Dictionaries / Sets
| Método | Ruta | Consumido por |
|---|---|---|
| GET | `/cards`, `/cards/{id}` | pokedex, deck-builder |
| GET | `/dictionaries/types|subtypes|rarities` | pokedex |
| GET | `/sets/supported` *(SupportedSetController)* | pokedex |

### Players / Pets / Cosmetics / Battle Pass / Packs
| Método | Ruta | Consumido por |
|---|---|---|
| GET/PUT | `/players/{id}` | profile, session.validate |
| POST | `/players` | registro |
| GET/POST | `/players/{id}/cosmetics`, `/cosmetics/unlock` | profile |
| POST | `/players/{id}/cards` (grant) | shop/integración |
| GET | `/pets/catalog`, `/players/{id}/pets`, `/players/{id}/pets/active` | profile |
| PATCH/POST | `/players/{id}/pets/active`, `/pets/purchase`, `/pets/redeem` | profile |
| GET | `/players/{id}/credits`, `/players/{id}/achievements` | profile |
| GET | `/battle-pass?playerId=` | battle-pass |
| POST | `/battle-pass/rewards/{level}/claim?playerId=` | battle-pass |
| POST | `/packs/open` | shop |
| GET | `/ping` | splash |

### Integración externa
- `IntegrationController` + `WebhookController` (`/api/webhooks/pet-acquired`): compra en sitio
  externo → otorga mascota. Ver `docs/INTEGRACION_SITIO_EXTERNO_CONTRATO.md`. Sin UI propia.

---

## WebSocket / STOMP (Hecho)

### Configuración (BE — `WebSocketConfig`)
- Endpoint: `/ws` con SockJS y `PlayerHandshakeHandler`.
- Broker simple en memoria: prefijos `/topic` y `/queue`.
- Destinos de app: prefijo `/app`. Destinos de usuario: prefijo `/user`.
- `SubscriptionAuthInterceptor` valida cada `SUBSCRIBE` (no espiar topic ajeno).

### Topics y destinos (Hecho)
| Dirección | Destino | Contenido |
|---|---|---|
| Servidor→cliente | `/topic/game/{id}/state` | Vista de **espectador** (sin manos) |
| Servidor→cliente | `/topic/game/{id}/state/{playerId}` | Vista **filtrada** del jugador |
| Servidor→cliente | `/topic/game/{id}/events` | Eventos de dominio (`GameEvent`) |
| Servidor→cliente | `/topic/game/{id}/chat` | Mensajes de chat |
| Servidor→cliente | `/topic/game/{id}/emote` | Emotes (cosmético) |
| Servidor→cliente | `/user/queue/errors` | Errores privados al jugador |
| Cliente→servidor | `/app/game/{id}/chat` | Enviar chat (`ChatController`) |
| Cliente→servidor | `/app/game/{id}/emote` | Enviar emote (`EmoteController`) |

### Flujo de una acción en vivo (Hecho)
```
1. FE: POST /games/{id}/actions  (REST)
2. BE: GameCommandServiceImpl.applyAction → engine.applyAction(...)
3. engine emite GameEvent → WebSocketGameEventPublisher (/events)
4. broadcaster.broadcastState(state):
     - /topic/game/{id}/state            (espectador)
     - /topic/game/{id}/state/{playerId} (cada jugador, filtrado)
5. FE: WebSocketService recibe, valida con Zod, actualiza signal `state`
6. game-page re-renderiza desde el signal
```

## Manejo de errores (Hecho)
- **REST FE:** `server-error.interceptor` (5xx → `/error`); `catchError` por servicio
  (p. ej. `active-for-player` 404 → `null`).
- **REST BE — CONFIRMADO (etapa 3):** handler global `exceptions/GlobalExceptionHandler`
  (`@ControllerAdvice`). Devuelve `ErrorApi { timestamp, status, error, message }` (o
  `ValidationErrorResponse` con `FieldError[]`). Mapeos: 400 (BadRequest/validación/JSON malformado),
  401 (Unauthorized), 403 (Forbidden), 404 (ResourceNotFound), 409 (InvalidTurn/Conflict/
  DataIntegrity/OptimisticLock), 422 (RuleViolation), 429 (TooManyRequests), 503 (API externa),
  500 (genérica). Tabla completa en `06-backend.md`.
- **WS:** errores de acción se envían a `/user/queue/errors`
  (`broadcaster.sendError(playerId, gameId, msg)`); el FE los emite en `errors$`.
- **WS reconexión:** `calculateReconnectDelay` (backoff exponencial, máx 30 s, 5 reintentos);
  estados `CONNECTED|RECONNECTING|DISCONNECTED`.

## Estados de carga / éxito / fallo (Hecho + Interpretación)
- Carga: `loading-overlay` / `skeleton` (componentes shared); flag local por page.
- Éxito: actualización de signal/estado; `toast.service` para feedback.
- Fallo: toast de error + interceptor; en partida, `errors$` muestra el motivo.

## Datos externos (Hecho)
- Integración con sitio externo vía webhook (mascotas). Imágenes de cartas por URL del catálogo.
- **No** se consumen APIs públicas de Pokémon en runtime: el catálogo se **siembra por Flyway**
  (p. ej. `V6__seed_bw10_complete_set.sql` entre las 68 migraciones), no por API externa en vivo.
