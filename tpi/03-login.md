# 03 — Login / Autenticación

> **Hecho** = verificado en código. **Interpretación** = lectura de diseño.
> **IMPORTANTE para la defensa:** aunque el FE tiene un archivo `jwt.interceptor.ts` y comentarios
> que dicen "JWT", el sistema **NO usa JWT**. Usa **OTP por email + sesión por cookie httpOnly**
> respaldada por una tabla en PostgreSQL. El nombre `jwt` es legacy/engañoso (ver abajo).

## Mecanismo real (Hecho)

1. **OTP (One-Time Password)**: el usuario pide un código de 6 dígitos a su email.
2. **Cookie de sesión httpOnly** (`pokemon_session`): tras verificar el OTP, el backend crea una
   sesión server-side y la entrega en una cookie httpOnly.
3. **Sesión persistida**: el `sessionId` (UUID) se guarda en la tabla `user_sessions`
   (`UserSessionEntity` + `UserSessionRepository`).

No hay password tradicional. No hay JWT. La identidad se resuelve por cookie en cada request.

## Archivos que participan

### Backend (Hecho)
- `controllers/AuthController.java` — endpoints `/auth/*`.
- `services/OtpService.java` + `services/OtpServiceImpl.java` — generación/verificación del OTP.
- `services/SessionStore.java` — crea/lee/borra sesiones server-side.
- `entities/UserSessionEntity.java` + `repositories/UserSessionRepository` — persistencia de sesión.
- `security/SessionAuthFilter.java` — filtro que resuelve la cookie → `authPlayerId` por request.
- `services/EmailService.java` (`SmtpEmailServiceImpl` / `ConsoleEmailServiceImpl`) — envío del código.
- `dtos/auth/*` — `OtpRequestDto`, `OtpVerifyDto`, `CheckEmailRequest`, `AuthResponse`.
- `websocket/PlayerHandshakeHandler.java` + `SubscriptionAuthInterceptor.java` — auth del canal WS.

### Frontend (Hecho)
- `features/auth/pages/auth-page/` (y `login-page`, `register-page`, `verify-page`).
- `core/services/auth.service.ts` — llama a los endpoints `/auth/*`.
- `core/services/session.service.ts` — guarda el `Player` actual (signal + localStorage).
- `core/services/external-auth.service.ts` — login desde sitio externo (integración).
- `core/guards/auth.guard.ts` — protege rutas privadas.
- `core/guards/guest.guard.ts` — impide entrar a `/auth` ya logueado.
- `core/interceptors/jwt.interceptor.ts` — **solo agrega `withCredentials: true`** a cada request.

## Endpoints (Hecho — `AuthController` + `FE/core/constants/api.ts`)

| Método | Endpoint | Body | Devuelve | Uso |
|---|---|---|---|---|
| POST | `/auth/check-email` | `{ email }` | `{ exists: boolean }` | Saber si el email ya tiene cuenta |
| POST | `/auth/otp/request` | `{ email }` | `200 OK` (vacío) | Genera y envía OTP por email |
| POST | `/auth/otp/verify` | `{ email, code }` | `AuthResponse { player }` + **Set-Cookie** | Verifica OTP, abre sesión |
| POST | `/auth/logout` | `{}` | `200 OK` | Invalida sesión y limpia cookie |
| GET | `/auth/me` | — (cookie) | `AuthResponse { player }` o 401 | Resuelve el player de la cookie |
| POST | `/players` | datos de registro | `Player` | Alta de jugador (registro) |

> **`GET /auth/me` — CONFIRMADO (etapa 3): es código muerto en el FE y no existe en el BE.**
> - En el FE está **definido pero nunca invocado**: aparece en `api.ts` (`me: ${API_BASE}/auth/me`)
>   y en `auth.service.ts` (`me(): Observable<AuthResponse>`), pero `grep -rn "\.me(" FE/src/app`
>   no devuelve **ningún llamador** (descontando specs).
> - En el BE **no existe**: `AuthController` solo mapea `check-email`, `otp/request`, `otp/verify`,
>   `logout`. Ningún controller expone `/auth/me`. → "Confirmado: no encontrado en el código".
> - La validación de sesión al iniciar la app NO usa `/auth/me`, usa `GET /players/{id}` dentro de
>   `SessionService.validateSession()`.
> - **Consecuencia en ejecución:** ninguna. Como nadie llama a `me()`, no hay request real ni 404.
>   Sería un mismatch FE↔BE solo si algún día se invocara (devolvería 404 vía el handler global).
> - **Respuesta oral:** "Quedó un método cliente preparado para un endpoint `/auth/me` que nunca
>   implementamos en el backend ni llegamos a usar; la sesión se valida contra `/players/{id}`. Es
>   código muerto a limpiar, no afecta el funcionamiento."

## Flujo completo del usuario (Hecho + Interpretación)

```
1. Usuario entra a /auth/login (AuthPage). guestGuard lo deja pasar si NO hay sesión.
2. Ingresa email → FE POST /auth/check-email (opcional, UX).
3. FE POST /auth/otp/request { email }
     → OtpServiceImpl.generate(): valida que el player exista, genera código 6 dígitos,
       lo guarda en memoria (ConcurrentHashMap, expira a 10 min) y lo manda por email.
4. Usuario ingresa el código → FE POST /auth/otp/verify { email, code }
     → OtpServiceImpl.verify(): valida código y expiración, borra el OTP usado,
       devuelve el Player.
     → AuthController crea sessionId vía SessionStore.create(playerId) (UUID, guardado en BD),
       setea cookie httpOnly "pokemon_session" (path "/", maxAge 7 días),
       responde AuthResponse { player }.
5. FE guarda el Player en SessionService (signal currentPlayer + localStorage "pokemon_tcg_player").
6. En cada request siguiente, jwtInterceptor agrega withCredentials:true → la cookie viaja sola.
7. En el BE, SessionAuthFilter lee la cookie, resuelve playerId vía SessionStore y lo expone
   como request.attribute "authPlayerId". Endpoints sensibles llaman requirePlayer()/assertPlayer().
```

## Validaciones (Hecho)

- **Existencia de cuenta:** `OtpServiceImpl.generate()` lanza `ResourceNotFoundException` si el
  email no tiene player → no se puede pedir OTP de un email inexistente.
- **OTP nulo/expirado:** `verify()` lanza `BadRequestException("OTP inválido o expirado")`
  (expiración 10 minutos, `EXPIRY_MINUTES`).
- **Código incorrecto:** `BadRequestException("Código incorrecto")`.
- **OTP de un solo uso:** se borra del store tras verificar (`store.remove(email)`).
- **DTOs validados:** `@Valid` en `@RequestBody` (bean validation en `dtos/auth/*`).
- **Autorización por request:** `SessionAuthFilter.requirePlayer()` lanza `UnauthorizedException`
  si no hay sesión; `assertPlayer()` lanza `ForbiddenException` si el player de la sesión no
  coincide con el `playerId` reclamado en el payload (evita actuar en nombre de otro).

## Cómo se mantiene la sesión iniciada (Hecho)

- **Servidor:** cookie httpOnly `pokemon_session` con UUID; el UUID está en la tabla
  `user_sessions`. `maxAge = 7 días`. La cookie es httpOnly → no accesible desde JS (anti-XSS).
- **Cliente:** `SessionService` guarda una copia del `Player` en `localStorage`
  (`pokemon_tcg_player`) y en un signal `currentPlayer`, solo para UX (mostrar nombre, etc.).
- **Validación al iniciar la app:** `SessionService.validateSession()` hace `GET /players/{id}`;
  si falla (401), limpia la sesión local. (El comentario menciona "JWT", pero el mecanismo es cookie.)

## Cómo se cierra sesión (Hecho)

- FE `SessionService.logout()` → `AuthService.logout()` → `POST /auth/logout`.
- BE: `AuthController.logout()` busca la cookie, llama `SessionStore.remove(sessionId)`
  (borra la fila en BD) y setea una cookie `pokemon_session` vacía con `maxAge=0` (la expira).
- FE: tras la llamada (incluso si falla, por `catchError`), ejecuta `clearPlayer()`
  (borra signal + localStorage).

## WebSocket: autenticación del canal (Hecho)

- El handshake del WS lo maneja `PlayerHandshakeHandler` (resuelve identidad del player).
- `SubscriptionAuthInterceptor` valida los `SUBSCRIBE`: un jugador **no** puede suscribirse al
  topic filtrado de otro (RNF-05: el estado oculto —mano, premios— no debe ser espiable).
- El FE se suscribe a `/topic/game/{id}/state/{playerId}` (su vista filtrada), nunca a la del rival.

## Por qué está hecho así (Interpretación)

- **OTP por email** evita guardar/gestionar contraseñas (menos superficie de ataque, sin hashing
  de passwords, sin "olvidé mi contraseña"). Apropiado para un TPI académico.
- **Sesión server-side + cookie httpOnly** en vez de JWT: permite **revocación inmediata**
  (borrar la fila invalida la sesión) y evita exponer tokens a JS. Trade-off: requiere estado en BD.

## Riesgos / limitaciones (Interpretación — defendible)

1. **OTP en memoria (`ConcurrentHashMap`)**: se pierde si el server reinicia y **no escala
   horizontalmente** (cada instancia tendría su propio store). La sesión sí persiste en BD, pero
   el OTP no.
2. **Sin rate limiting en `/auth/otp/request`**: posible spam de emails / enumeración. (Sí hay
   `RedeemCodeRateLimiter` para otra cosa, no para OTP.)
3. **Cookie sin `Secure` ni `SameSite` — CONFIRMADO (etapa 3).** Se crea con la API
   `jakarta.servlet.http.Cookie` en `AuthController.verifyOtp` y solo se setea
   `setHttpOnly(true)`, `setPath("/")`, `setMaxAge(7 días)`. **No** hay `setSecure(...)` ni
   atributo `SameSite` (la API `Cookie` usada no lo expone; haría falta `ResponseCookie` o un header).
   No hay Spring Security en el proyecto (no está `spring-boot-starter-security` en el `pom.xml`),
   así que **no existe** configuración global que endurezca la cookie. En dev (http://localhost)
   funciona; en prod HTTPS faltaría `Secure` + `SameSite`. (Los navegadores modernos aplican
   `SameSite=Lax` por defecto, lo que mitiga CSRF parcialmente.)
4. **`/auth/check-email`** expone si un email existe → enumeración de usuarios.
5. **Nombres engañosos** (`jwt.interceptor`, comentarios "JWT", "authToken" en WS): deuda de
   naming, no de seguridad, pero hay que saber explicarlo en la defensa.
6. **OTP visible por consola — CONFIRMADO (etapa 3).** El proveedor se elige con la property
   `app.email.provider` (env `EMAIL_PROVIDER`), **default `console`** (`ConsoleEmailServiceImpl`,
   `@ConditionalOnProperty(..., matchIfMissing = true)` → imprime el OTP en el log del servidor).
   Para enviar mail real hay que setear `EMAIL_PROVIDER=smtp` (activa `SmtpEmailServiceImpl` vía Gmail).
   Riesgo: si en prod no se setea `EMAIL_PROVIDER=smtp`, el OTP queda visible en los logs.

## Mejoras proponibles (para sumar en la defensa)

- Persistir OTP en BD/Redis con TTL para escalar y sobrevivir reinicios.
- Rate limiting + lockout en request/verify de OTP.
- Cookie `Secure` + `SameSite=Lax/Strict` en prod.
- **Limpieza/expiración de sesiones — CONFIRMADO (etapa 3): NO hay limpieza, y la sesión
  server-side NO expira.** Hechos verificados:
  - `UserSessionEntity` tiene solo `sessionId`, `playerId`, `createdAt` — **no hay campo
    `expiresAt`** (`entities/UserSessionEntity.java`).
  - `SessionStore.getPlayerId()` hace `findById` sin chequear vencimiento alguno.
  - `UserSessionRepository` es un `JpaRepository` plano, sin `deleteExpired`/queries de purga.
  - No hay `@Scheduled` ni `@EnableScheduling` en todo el backend.
  - La fila en `user_sessions` solo se borra en **logout** (`SessionStore.remove`).
  - **Consecuencia:** el `maxAge=7 días` es solo del navegador. Del lado del servidor el UUID de
    sesión es **válido para siempre**: si alguien conservara el valor de la cookie, seguiría
    autenticando aunque hayan pasado meses. Mejora: agregar `expiresAt` + validación al leer +
    job de purga (`@Scheduled`).
- Renombrar `jwt.interceptor` → `credentials.interceptor` y quitar referencias a "JWT".
