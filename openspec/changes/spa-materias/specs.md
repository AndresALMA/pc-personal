# Specs — spa-materias

> Phase: **Specification**
> Change: `spa-materias`
> Status: Draft

---

## 1. Functional Requirements

### 1.1. Hash Router

| ID | Requirement |
|----|-------------|
| R-01 | Listen to `window.location.hash` changes via `hashchange` event |
| R-02 | On page load, read current hash and render corresponding view |
| R-03 | Default hash `#/` renders the landing page |
| R-04 | Hash `#/be` renders Backend subject page |
| R-05 | Hash `#/fe` renders Frontend subject page |
| R-06 | Hash `#/befe` renders BE+FE (Integral) subject page |
| R-07 | Unknown hash redirects to `#/` |
| R-08 | Browser back/forward buttons navigate correctly via hash history |
| R-09 | Update nav links highlight based on current hash |

### 1.2. Landing Page (`#/`)

| ID | Requirement |
|----|-------------|
| R-10 | Show header: "Arquitectura Integral — PROG 3 2026" |
| R-11 | Show subtitle/description |
| R-12 | Show 3 subject cards in a responsive grid (1 col mobile, 2 col tablet, 3 col desktop) |
| R-13 | Each card has: icon, subject name, brief description, key topics list, "Explorar" link/C2A |
| R-14 | Backend card: icon 💻, description "Java, Spring Boot, Testing, Microservicios", topics: Java 21, POO/SOLID, Spring Boot + JPA, Testing (JUnit/Mockito), Microservicios |
| R-15 | Frontend card: icon 🌐, description "HTML, CSS, TypeScript, Angular, RxJS", topics: HTML5 + CSS3, JavaScript DOM/Fetch, TypeScript, Angular + RxJS, Signals + Standalone |
| R-16 | BE+FE card: icon 🔗, description "Arquitectura integral y comunicación entre capas", topics: REST APIs, Capas Web/Service/Repository, Spring IoC, Comunicación FE↔BE, Diagramas de secuencia |
| R-17 | Clicking a card navigates via `window.location.hash` to the corresponding subject |

### 1.3. Subject Page (`#/be`, `#/fe`, `#/befe`)

Each subject page has two main sections:

| ID | Requirement |
|----|-------------|
| R-18 | Each subject page has a consistent layout: header (back link + subject title + description), content section, diagram section |
| R-19 | Content section shows "Colecciones de contenido" with text blocks organized by topic |
| R-20 | Content text is formatted with headings, paragraphs, and optional code snippets (no PDFs — rendered inline text) |
| R-21 | Diagram section shows a version selector filtered to diagrams tagged for that subject |
| R-22 | Diagram section reuses the existing viewer: loading, error, modal zoom, touch support |

#### 1.3.1. BE Content Topics

| Topic | Content |
|-------|---------|
| Java 21 + POO | Clases, objetos, herencia, polimorfismo, interfaces, records, pattern matching, sealed classes |
| SOLID | SRP, OCP, LSP, ISP, DIP con ejemplos |
| Colecciones y Genéricos | List, Set, Map, Stream API, Optional, type erasure |
| Spring Boot + JPA | Inyección de dependencias, Stereotypes, Spring Data JPA, REST controllers |
| Testing | JUnit 5, Mockito, TDD, cobertura |

#### 1.3.2. FE Content Topics

| Topic | Content |
|-------|---------|
| HTML5 + CSS3 | Semántica, Flexbox, Grid, responsive design, accesibilidad |
| JavaScript DOM + Fetch | DOM manipulation, eventos, async/await, promises, Event Loop, CORS |
| TypeScript | Tipos, interfaces, utility types, genéricos, tsconfig |
| Angular + RxJS | Standalone components, signals, router, servicios, DI, reactive forms |
| Pipes y Directivas | Built-in pipes, custom pipes, estructurales, atributo |

#### 1.3.3. BE+FE Content Topics

| Topic | Content |
|-------|---------|
| REST APIs | Verbos HTTP, status codes, diseño de endpoints, JSON |
| Arquitectura por capas | Web/Service/Repository, cross-cutting concerns |
| Spring IoC | Component scan, bean lifecycle, DI, AOP |
| Comunicación FE↔BE | HTTP requests, autenticación, CORS, DTOs |
| Diagramas de secuencia | Flujo request completo: cliente → servidor → DB |

### 1.4. Diagram Filtering

| ID | Requirement |
|----|-------------|
| R-23 | `versions.json` gets a new `subject` field per entry: `"be"`, `"fe"`, `"befe"` |
| R-24 | Subject page's version selector only shows diagrams where `subject` matches |
| R-25 | Existing FALLBACK_VERSIONS in JS also gets `subject` field |

### 1.5. Content Persistence

| ID | Requirement |
|----|-------------|
| R-26 | All subject content (text for each topic) lives in a JS `contentData` object in `index.html` |
| R-27 | Content data is organized by subject, then by topic |
| R-28 | Content renders as styled HTML in the content section of each subject page |

---

## 2. Non-functional Requirements

| ID | Requirement | Acceptable |
|----|-------------|------------|
| NFR-1 | **Load time** — No external deps beyond plantuml-encoder CDN. Zero additional network requests for routing/content. | Content + routing work without any extra HTTP request |
| NFR-2 | **Responsive** — Mobile-first. Cards 1-col on mobile, 2-col tablet, 3-col desktop. Content section readable at 320px. | Tested at 320px, 768px, 1280px |
| NFR-3 | **GitHub Pages** — Hash routing requires zero server config. No 404.html needed. | Navigate to `#/be` directly in browser — works |
| NFR-4 | **Backward compatible** — Existing diagram rendering, modal zoom, error handling, touch drag/zoom all preserved unchanged | All existing `index.html` features work exactly as before |
| NFR-5 | **No JS errors** — Router handles unknown hashes gracefully. Content data complete per subject. | Console shows 0 errors on all views |
| NFR-6 | **Accessible** — Cards are `<a>` or `<button>` elements. Subject pages have heading hierarchy. Diagram alt text preserved. | Keyboard navigable, screenreader-friendly |

---

## 3. User Stories

### US-1: Navegación por materias
> *"Como estudiante, quiero ver las 3 materias en la página principal y elegir una para ver su contenido."*

**Acceptance:**
- Landing shows 3 cards prominently
- Clicking a card navigates smoothly to the subject page
- Back button returns to landing

### US-2: Contenido por materia
> *"Como estudiante, quiero leer el contenido teórico organizado por temas dentro de cada materia."*

**Acceptance:**
- Each subject page has a content section with organized text blocks
- Content is readable, formatted with headings and paragraphs
- Scrolling works naturally

### US-3: Diagramas filtrados
> *"Como estudiante, quiero ver solo los diagramas relevantes a la materia que estoy estudiando."*

**Acceptance:**
- BE page shows only BE diagrams (be-arch, be-bean)
- FE page shows only FE diagrams (fe-pipa-1, fe-pipa-2, fe-pipa-3)
- BE+FE page shows only integral diagrams (v1, v2)
- Version selector is filtered per subject

### US-4: Sin regresión
> *"Como usuario existente, quiero que el viewer de diagramas funcione exactamente igual que antes."*

**Acceptance:**
- Modal zoom works
- Error handling with download link works
- Touch drag/scroll works
- Loading spinner shows during fetch

---

## 4. Definition of Done

- [ ] Hash router implemented with 4 routes (`/`, `/be`, `/fe`, `/befe`)
- [ ] Landing page with 3 responsive cards
- [ ] BE subject page with content + diagram sections
- [ ] FE subject page with content + diagram sections
- [ ] BE+FE subject page with content + diagram sections
- [ ] `versions.json` updated with `subject` field per entry
- [ ] Diagram version selector filtered by subject
- [ ] All existing viewer features preserved (modal, zoom, error, touch)
- [ ] Browser back/forward works
- [ ] Unknown hash redirects to `/`
- [ ] Tested at 320px, 768px, 1280px — no layout breakage
- [ ] 0 console errors on all views

---

## 5. Technical Constraints

| Constraint | Rule |
|------------|------|
| Framework | None. Pure HTML/CSS/JS |
| Encoding | `plantuml-encoder` CDN (existing pattern) |
| Routing | Hash-based (`window.location.hash`) — no History API |
| State | URL hash is the only state container (bookmarkable) |
| Content | All text inline in JS, no external files |
| Diagram files | Stay at root (`diagrama-*.puml`) — not moved |
| Styling | Same CSS approach as existing — no Tailwind, no build |

---

*End of specs. Next phase: **sdd-design**.*
