# 01 — Resumen general del proyecto

> Material de defensa oral. Todo lo marcado como **Hecho** está verificado contra el código.
> Lo marcado como **Interpretación** es lectura de diseño, no afirmación literal del código.

## Qué es el proyecto

**Hecho.** Es un juego de cartas Pokémon TCG (Trading Card Game) implementado como
aplicación web full-stack para la materia (TPI 2w1-04). Tiene:

- Un **backend Spring Boot** (Java) que expone API REST + WebSocket y contiene el motor de reglas.
- Un **frontend Angular** (TypeScript) tipo SPA que consume esa API.
- Una base de datos **PostgreSQL** como única fuente de verdad.

Documento maestro del proyecto: `docs/PLAN_MAESTRO_PROYECTO_v2.md`.
Checkpoints C0 → C8, todos entregados (ver `CLAUDE.md` cabecera y `docs/reaudit_2026-06-01.md`).

## Stack tecnológico (Hecho — verificado en `BE/pom.xml` y `FE/package.json`)

| Capa | Tecnología | Versión / detalle |
|---|---|---|
| Frontend | Angular | `^21.1.0` (standalone components, signals) |
| Frontend lenguaje | TypeScript | — |
| Estilos | TailwindCSS | `^3.4.19` |
| WS cliente | `@stomp/stompjs` `^7.3.0` + `sockjs-client` `^1.6.1` | STOMP sobre SockJS |
| Reactividad | RxJS `~7.8.0` + Angular signals | — |
| Validación de payloads FE | Zod (`zod-schemas`) | parseo defensivo de respuestas |
| Tests FE | Jasmine + Karma (unit), Playwright `^1.60` (E2E) | — |
| Backend | Spring Boot (starter-parent) | Java |
| Persistencia | Spring Data JPA + Hibernate | dialecto PostgreSQL |
| Migraciones | Flyway | 68 migraciones (V1 … V71, ver `BE/src/main/resources/db/migration`) |
| BD | PostgreSQL (H2 solo en tests) | `application.properties` |
| Mapeo DTO | ModelMapper | `MappersConfig` |
| API docs | springdoc-openapi (Swagger UI) | — |
| WS servidor | spring-boot-starter-websocket | STOMP broker simple |
| Mail | spring-boot-starter-mail | OTP por email |
| Calidad | Checkstyle, PMD, JaCoCo (≥80%) | configurado en `pom.xml` |

## Arquitectura en una frase

**Interpretación (alineada con `docs/ARQUITECTURA_PATRONES.md`).**
El eje rector es **mantener el `GameEngine` puro**: no importa Spring, JPA ni WebSocket.
Toda la lógica de reglas vive en el paquete `engine.*` y se comunica con el exterior solo
mediante una **fachada** (`GameEngine`) y **eventos** (`GameEventPublisher`). La capa Spring
(controllers, services, websocket, repositories) orquesta, persiste y transmite.

```
Angular SPA ──REST(JSON)──► Spring Controllers ──► Services ──► GameEngine (motor puro)
     ▲                                                │              │
     └──────WebSocket/STOMP◄── GameStateBroadcaster ◄─┘     emite GameEvent (Observer)
                                                     PostgreSQL (JPA/Flyway)
```

## Estructura de carpetas de alto nivel (Hecho)

- `BE/` — backend Spring Boot (Maven). Código en `BE/src/main/java/ar/edu/utn/frc/tup/piii/`.
- `FE/` — frontend Angular. Código en `FE/src/app/` (`core/`, `features/`, `shared/`).
- `docs/` — documentación (plan maestro, ADRs, auditorías, este material de defensa).
- `openspec/` — artefactos de SDD (planificación spec-driven).
- `scripts/`, `utils/`, `assets/` — utilidades y recursos.
- `docker-compose.yml` — orquestación local (PostgreSQL).

## Funcionalidades principales (Hecho — derivado de rutas FE y controllers BE)

- Autenticación por **OTP enviado por email** + sesión por cookie httpOnly.
- **Lobby / matchmaking** (crear partida, unirse por código, quick match).
- **Partida en tiempo real** con motor de reglas TCG completo (setup, mulligan, turnos,
  ataques, efectos de carta, condiciones especiales, premios, condiciones de victoria).
- **Deck builder** (crear, editar, clonar, personalizar mazos).
- **Pokédex** (catálogo de cartas, diccionarios de tipos/rarezas).
- **Ranking** (historial de partidas).
- **Perfil** (avatar, mascotas, logros, battle pass, créditos).
- **Shop / packs** (apertura de sobres; parte vive en localStorage — ver deuda en doc 07).

## Estado de calidad (Hecho — según docs del repo)

- Engine: ~440 tests; 11/11 escenarios del §4.8 del plan maestro.
- 461 cartas certificadas (xy1, bw10, sv3pt5) según `docs/fe-be-connection-map.md`.
- E2E con Playwright; JaCoCo ≥ 80%; ADRs en `docs/decisions/`.

## Documentos de defensa relacionados

- `02-patrones-gof.md` — patrones de diseño.
- `03-login.md` — autenticación.
- `04-engine.md` — motor del juego.
- `05-frontend.md` / `07-frontend (arquitectura)` — ojo: ver índice abajo.
- `06-backend.md` — backend.
- `07-comunicacion-front-back.md` — endpoints y WS.
- `08-preguntas-posibles.md` — banco de preguntas.

> Nota sobre numeración: el enunciado pidió `05-frontend.md` (páginas/vistas) y un análisis de
> arquitectura frontend. Ambos están cubiertos: `05-frontend.md` (páginas + arquitectura FE) y
> `07-comunicacion-front-back.md` (comunicación). El backend está en `06-backend.md`.
