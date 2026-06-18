# Specs — Didáctica Angular FE

> Phase: **Specification**  
> Change: `didactica-angular-fe`  
> Status: Draft

---

## 1. Functional Requirements

Each of the 6 didactic sections MUST include all of the following elements:

| Element | Description |
|---------|-------------|
| **Explanation text** | Didactic paragraph (or paragraphs) in Spanish, written for PROG 3 students. Assumes HTML/CSS/JS/TS foundations from U1-U3. |
| **Visual diagram** | PlantUML diagram rendered inline via the `plantuml-encoder` CDN pattern (fetch `.puml` → encode → `https://www.plantuml.com/plantuml/svg/...`). Each section gets its own `.puml` file. |
| **Code example** | Real Angular 20 standalone component/service code, syntax-highlighted in a code block. Each example MUST compile and follow the project's technical standards. |
| **Interactive demo** | A live, runnable example embedded directly in the page (not an external sandbox). For sections where interactivity is not meaningful (e.g. Angular overview), a static reference demo is acceptable but must include a working Angular construct. |

### 1.1. Section: ¿Qué es SPA?

| Requirement | Detail |
|-------------|--------|
| **Explanation** | Define SPA vs MPA. Explain that a single HTML page is loaded once, and subsequent navigation rewrites the DOM via JavaScript (no full page reloads). Mention pros (fast transitions, offline-capable) and cons (SEO, initial load). Relate to Angular as a framework built for SPAs. |
| **Diagram** | `spa-vs-mpa.puml` — Side-by-side comparison: SPA flow (initial request → app shell → dynamic content swaps) vs MPA flow (request → full page → request → full page). Include browser history, server roundtrips. |
| **Code example** | A minimal standalone Angular component (`AppComponent`) with `standalone: true`, `template` showing a `<h1>`, and a `<p>` explaining the bootstrap process. Show `main.ts` with `bootstrapApplication`. |
| **Interactive demo** | A toggleable comparison: click "SPA" vs "MPA" and see a simulated navigation timeline (bar chart or step sequence built with Angular `@if`/`@for`). |

### 1.2. Section: Angular Overview

| Requirement | Detail |
|-------------|--------|
| **Explanation** | Angular's history: AngularJS (2010, MVC), rewrite as Angular 2+ (2016, component-based), modern Angular (17+ standalone, signals, esbuild). Architecture blocks: Components, Templates, DI, Router, Forms, HttpClient. Mention Angular CLI, build pipeline, and the ecosystem (RxJS, TypeScript). |
| **Diagram** | `angular-architecture.puml` — High-level blocks: Component tree, DI Container, Router, Forms, HttpClient, each connected with arrows showing data flow. Use a layered architecture style similar to the existing `diagrama-arquitectura-BE-FE-v1.puml`. |
| **Code example** | A `VersionHistoryComponent` that uses `@for` to render a timeline of Angular versions (2, 4, 5, 6, 8, 9, 10, 11, 13, 14, 15, 16, 17, 18, 19, 20) from a `signal<Version[]>` with `standalone: true`. |
| **Interactive demo** | A clickable timeline where each version card expands to show what was introduced (e.g. "Signals → v17"). Data from a local `signal`. |

### 1.3. Section: Standalone Components + Lifecycle

| Requirement | Detail |
|-------------|--------|
| **Explanation** | Explain how NgModules were the pre-17 way to organize code. Standalone components (`standalone: true`) eliminate NgModule boilerplate. Cover lifecycle hooks: `ngOnInit` (initialization), `ngOnDestroy` (cleanup). Introduce the new `@if`/`@for`/`@switch` control flow syntax. |
| **Diagram** | `standalone-lifecycle.puml` — Sequence diagram: Angular creates component → `constructor` (DI) → `ngOnInit` → change detection → `ngOnDestroy`. Show standalone component without NgModule wrapper. |
| **Code example** | A `LifecycleDemoComponent` with `standalone: true`, using `signal()`, `inject()`, `ngOnInit`, `ngOnDestroy` with a `clearInterval`. Template uses `@if` for loading state and `@for` to render a list. |
| **Interactive demo** | A component that starts a timer on init, displays tick count, and cleans up on destroy. User can mount/unmount it with an `@if` toggle button — visually demonstrating `ngOnInit` ↔ `ngOnDestroy`. |

### 1.4. Section: Routing

| Requirement | Detail |
|-------------|--------|
| **Explanation** | How Angular Router enables SPA navigation. `provideRouter(routes)` at bootstrap. `router-outlet` as the viewport. `routerLink` directive for navigation. Lazy loading via `loadComponent`. Route guards (`canActivate`). `withComponentInputBinding` to pass route data as `@Input`. |
| **Diagram** | `angular-routing.puml` — Flow diagram: browser URL → Router matches route config → lazy-loads chunk → renders component in `<router-outlet>`. Show guard decision point. Show link clicks skipping server roundtrip. |
| **Code example** | Route config array in `app.routes.ts` with `provideRouter`, a lazy-loaded section route, a `canActivate` guard function, and a component using `withComponentInputBinding` to receive a route param as `@Input`. |
| **Interactive demo** | A simulated router playground: buttons representing different section links; clicking them swaps the displayed content (without actual lazy loading — use a simpler `@switch` or a lightweight router simulation to illustrate the concept). The real app's actual router IS the interactive demo since each section is a route. |

### 1.5. Section: Servicios + DI

| Requirement | Detail |
|-------------|--------|
| **Explanation** | Dependency Injection is Angular's core pattern for sharing logic. `@Injectable({ providedIn: 'root' })` for singletons. The `inject()` function (preferred over constructor injection). Services as the place for state, computation, and side effects. |
| **Diagram** | `services-di.puml` — Structural diagram: Component A → injects → Service (singleton) ← injects ← Component B. Show `inject()` function calls, the DI container, and tree-shakeable `providedIn: 'root'`. |
| **Code example** | A `CounterService` with `providedIn: 'root'` exposing a `signal<number>` and methods `increment()`, `decrement()`, `reset()`. Two sibling components inject the same service and display the shared counter. |
| **Interactive demo** | Two components side by side, each with +/- buttons. Both read the same `CounterService` signal, proving singletons share state. Show `inject()` in both components. |

### 1.6. Section: Formularios Reactivos

| Requirement | Detail |
|-------------|--------|
| **Explanation** | Reactive Forms are the Angular way to handle form state reactively. `FormControl` for single fields, `FormGroup` for groups, `FormArray` for dynamic lists. `Validators` for validation. `valueChanges` observable for reactive streams. Contrast with Template-Driven Forms (deferred to a future cycle). |
| **Diagram** | `reactive-forms.puml` — Flow diagram: Template `<input [formControl]="name">` ↔ `FormControl` ↔ `valueChanges` Observable ↔ validation pipeline ↔ UI update. Show `FormGroup` nesting and `FormArray` dynamic rows. |
| **Code example** | A complete `RegistroFormComponent` with `FormGroup`, a `FormControl` with `Validators.required` and `Validators.email`, a `FormArray` for dynamic phone numbers, and a `valueChanges` subscription that validates in real time. Template uses `@if` for error messages. |
| **Interactive demo** | A fully working registration form with: text inputs, email validation (red/green border), a dynamic list of phone fields (add/remove via `FormArray`), a submit button that shows the JSON payload on success. All validation messages appear inline. |

---

## 2. Non-functional Requirements

| ID | Requirement | Acceptable |
|----|-------------|------------|
| NFR-1 | **Responsive** — Mobile-first design using Tailwind responsive prefixes (`sm:`, `md:`, `lg:`). All diagrams must be horizontally scrollable on small screens. | Layout tested at 320px, 768px, 1280px widths. No horizontal overflow on content text. |
| NFR-2 | **Offline-capable** — App loads and functions without network for previously visited pages (service worker cache-first strategy). PWA manifest optional but service worker registration is required. | `ng build` produces service worker. `lighthouse` audit shows "registred service worker". |
| NFR-3 | **Performance** — Each lazy-loaded section chunk must be < 50 KB (gzipped). Page load (initial route) < 3s on simulated 3G (Fast 3G preset). | Measured via `lighthouse` or `webpagetest`. |
| NFR-4 | **Lazy loading** — Each of the 6 sections is a separate lazy-loaded route via `loadComponent`. The initial bundle only includes the shell (layout, nav, router). | `ng build` produces 6 distinct chunk files in `dist/`. |
| NFR-5 | **Accessibility** — Semantic HTML5 (`<header>`, `<nav>`, `<main>`, `<section>`, `<footer>`). All interactive elements have `aria-label` if visual label is absent. Keyboard navigation works (Tab, Enter, Escape). Diagram images have descriptive `alt` text. Color contrast ratio ≥ 4.5:1 for body text. | Passes `axe-core` scan with 0 critical/serious violations. |
| NFR-6 | **SEO basics** — Each route has a unique `<title>` and `<meta name="description">`. Angular `Title` service used in each component's `ngOnInit`. | Manually verified per route. |
| NFR-7 | **Error resilience** — If a PlantUML diagram fails to load, show a human-readable error message with a fallback download link for the `.puml` file (matching the pattern from the existing `index.html`). | Error state shown; no broken images. |
| NFR-8 | **No flash of unstyled content (FOUC)** — Critical CSS may be extracted. App shell renders without layout shifts. | Lighthouse "Cumulative Layout Shift" < 0.1. |

---

## 3. User Stories

### US-1: Explorador visual
> *"Como estudiante de PROG 3, quiero navegar entre los temas del frontend desde una barra lateral, para elegir qué contenido leer sin recargar la página."*

**Acceptance Criteria:**
- Sidebar nav has links to all 6 sections
- Clicking a link updates the content area without page reload
- The active section is highlighted in the sidebar
- Navigation works with browser back/forward buttons

### US-2: Aprendiz visual
> *"Como estudiante visual, quiero ver diagramas PlantUML integrados en cada tema, para entender la arquitectura sin leer solo texto."*

**Acceptance Criteria:**
- Each section shows at least one PlantUML diagram
- Diagrams load from the `.puml` file via the plantuml-encoder CDN
- Hover text or footnote explains what the diagram shows
- Diagrams are horizontally scrollable on mobile
- If a diagram fails, a download link for the `.puml` file appears

### US-3: Manos a la obra
> *"Como alumno práctico, quiero ver código Angular funcionando en vivo dentro de la misma página, para ver cómo se comportan los conceptos al ejecutarlos."*

**Acceptance Criteria:**
- Each section includes a live interactive demo
- Demos use real Angular standalone components (Signals, @if/@for, etc.)
- The reactive forms section has a working form with validation
- The services section has two components sharing a singleton counter

### US-4: Ritmo propio
> *"Como estudiante que estudia desde el celular en el bondi, quiero que la página cargue rápido y funcione offline, para poder repasar aunque no tenga internet."*

**Acceptance Criteria:**
- Service worker registered and caches previously visited pages
- Mobile layout is readable without zooming
- Touch targets are ≥ 44×44 px
- Lazy loading ensures fast initial load even on 3G

### US-5: Código que funciona
> *"Como docente de PROG 3, quiero que todos los ejemplos de código compilen y estén alineados con los estándares 2026 (standalone, Signals, inject), para mostrarles a los alumnos una referencia correcta."*

**Acceptance Criteria:**
- `ng build --configuration production` succeeds with no errors
- `vitest run` passes all tests
- No `*ngIf`, `*ngFor`, `NgModule`, or constructor injection in the codebase
- All external data (route params) validated with Zod schemas

---

## 4. Definition of Done (per section)

Each section MUST independently satisfy this checklist before the section is considered complete:

- [ ] **Standalone component**: The section's route component has `standalone: true`
- [ ] **Injection**: All dependencies injected with `inject()`, not constructor DI
- [ ] **Signals**: Local state uses `signal()` / `computed()`. No mutable class properties for state
- [ ] **Control flow**: Template uses `@if` / `@for` with `track`. Zero `*ngIf` / `*ngFor`
- [ ] **States covered**: Component renders correctly for `loading`, `error`, and `success`/`empty` states (where applicable)
- [ ] **No `any`**: No `any` type used. Use `unknown` where concrete type is unavailable
- [ ] **Zod boundary**: Route params and query params (if any) validated with a Zod schema — at minimum a check that the section ID is valid
- [ ] **A11y**: Diagram images have `alt` text. Interactive elements have `aria-label`. Keyboard navigation works
- [ ] **PlantUML diagram**: `.puml` file exists, renders via CDN, loads without error
- [ ] **Code example**: A real, compilable Angular standalone code snippet is displayed in the section
- [ ] **Interactive demo**: A live Angular construct (component, form, or simulation) runs on the page
- [ ] **Chunk isolation**: The section is lazy-loaded. `ng build` produces a separate chunk for it
- [ ] **Page title**: `Title` service sets a unique, descriptive `<title>` on `ngOnInit`
- [ ] **Tailwind responsive**: Section renders without breakage at 320px, 768px, 1280px
- [ ] **Tests pass**: `vitest run` passes for all section-related tests (at minimum: component renders, states work)

---

## 5. Technical Constraints

### 5.1. Framework & Scaffolding

| Constraint | Value |
|------------|-------|
| Angular version | 20.x LTS |
| Component model | Standalone only (`standalone: true`). No `NgModule` anywhere. |
| CLI project | Scaffolded via `ng new didactica-angular-fe` |
| Build output | `"output": { "mode": "static" }` or `outputMode: 'static'` — fully static deploy to GitHub Pages |
| Base href | `--base-href="/didactica-angular-fe/"` (matching GitHub Pages repo path) |

### 5.2. Reactivity Model

| Constraint | Rule |
|------------|------|
| **Local state** | `signal()` / `computed()` / `effect()` — Angular Signals only. Do not use zone.js for local state management. |
| **Async streams** | RxJS `Observable` + `| async` pipe (or `toSignal()` to bridge to signals). |
| **Component communication** | `@Input()` signal-based (`input()` function) for parent→child. `@Output()` with `output()` for child→parent. |
| **Injection** | `inject()` function only. No constructor parameter injection. |

### 5.3. Styling

| Constraint | Rule |
|------------|------|
| Framework | Tailwind CSS (utility-first). Configured via Angular CLI's Tailwind integration (`@tailwind` directives in `styles.css`). |
| Responsive | Mobile-first. Use Tailwind `sm:`, `md:`, `lg:` prefixes for breakpoints. |
| Custom CSS | Minimal. Only for animations, diagrams scroll, or unavoidable overrides. Use `@apply` sparingly. |

### 5.4. Router

| Constraint | Rule |
|------------|------|
| Provider | `provideRouter(routes, withComponentInputBinding())` in `app.config.ts` |
| Lazy loading | Each section: `{ path: 'spa', loadComponent: () => import('./sections/spa/spa.component') }` |
| Route params | Optional route param per section for deep-linking. Zod schema validates the param at the route guard or component boundary. |
| Navigation | `[routerLink]` in sidebar + programmatic `router.navigate()` where needed. |
| Guards | At least one `canActivate` guard demonstrating the concept (e.g., a simple "are you ready?" check). |

### 5.5. Validation (Zod)

| Constraint | Rule |
|------------|------|
| Scope | Route params and query params ONLY for Phase 1. Internal static content does NOT need Zod validation. |
| Pattern | Define a Zod schema per param/query and parse it in the component (or guard) before use. On parse failure, show a user-friendly error. |
| Example | `const SectionParam = z.object({ id: z.enum(['spa','overview','standalone','routing','services','forms']) })` |

### 5.6. PlantUML Diagrams

| Constraint | Rule |
|------------|------|
| Encoding library | Loaded from CDN: `https://cdn.jsdelivr.net/npm/plantuml-encoder@1.4.0/dist/plantuml-encoder.min.js` (matching the existing pattern in `index.html`). |
| Rendering | Fetch `.puml` file as text → `plantumlEncoder.encode(text)` → set `<img src="https://www.plantuml.com/plantuml/svg/..." />`. |
| Storage | Each `.puml` file lives at the project root (e.g., `spa-vs-mpa.puml`) or in a dedicated `diagrams/` folder at the root. Fetch path must match. |
| Error handling | On fetch failure or image load failure, show an error box with a download link for the `.puml` file (like the existing `index.html` does). |
| Naming | Lowercase kebab-case: `spa-vs-mpa.puml`, `angular-architecture.puml`, `standalone-lifecycle.puml`, `angular-routing.puml`, `services-di.puml`, `reactive-forms.puml`. |

### 5.7. Testing

| Constraint | Rule |
|------------|------|
| Test runner | Vitest, configured via `@analogjs/vite-plugin-angular` |
| Config | `vite.config.ts` with `pluginAngular()` |
| Test framework | `@angular/core/testing` (`TestBed`) for component tests. Vitest globals enabled (`describe`, `it`, `expect`). |
| Coverage threshold | Line coverage ≥ 80% for components, ≥ 90% for services. |
| What to test | Component renders with `@if/@for` states, service signal updates, form validation logic. |

### 5.8. Service Worker & PWA

| Constraint | Rule |
|------------|------|
| Service worker | `@angular/service-worker` — register in `app.config.ts` via `provideServiceWorker('ngsw-worker.js')`. |
| Caching strategy | Cache-first for static assets and previously visited API responses. |
| Manifest | Not required for Phase 1. Can be added in a future cycle. |
| Build | `ng build` must produce service worker files (`ngsw.json`, `ngsw-worker.js`). |

### 5.9. Code Quality

| Constraint | Rule |
|------------|------|
| TypeScript | `strict: true` in `tsconfig.json`. |
| Linting | `angular-eslint` with recommended rules. |
| Formatting | Prettier with standard config (optional for Phase 1). |
| `any` | Banned. Use `unknown` when type is dynamic and narrow with Zod at the boundary. |
| Commit message | Conventional commits (feat:, fix:, docs:, refactor:, test:, chore:). |

---

## 6. Directory Structure (target)

```
didactica-angular-fe/
├── src/
│   ├── app/
│   │   ├── app.component.ts              # Shell: sidebar + <router-outlet>
│   │   ├── app.component.html
│   │   ├── app.config.ts                 # provideRouter, service worker, etc.
│   │   ├── app.routes.ts                 # 6 lazy-loaded routes
│   │   ├── shared/
│   │   │   ├── diagram-loader.service.ts # PlantUML fetch + encode logic
│   │   │   └── metadata.service.ts       # Title + meta updates per route
│   │   ├── sections/
│   │   │   ├── spa/                      # Section 1: ¿Qué es SPA?
│   │   │   │   ├── spa.component.ts
│   │   │   │   └── spa.component.spec.ts
│   │   │   ├── overview/                 # Section 2: Angular Overview
│   │   │   │   ├── overview.component.ts
│   │   │   │   └── overview.component.spec.ts
│   │   │   ├── standalone/               # Section 3: Standalone Components
│   │   │   │   ├── standalone.component.ts
│   │   │   │   └── standalone.component.spec.ts
│   │   │   ├── routing/                  # Section 4: Routing
│   │   │   │   ├── routing.component.ts
│   │   │   │   └── routing.component.spec.ts
│   │   │   ├── services/                 # Section 5: Servicios + DI
│   │   │   │   ├── services.component.ts
│   │   │   │   └── services.component.spec.ts
│   │   │   └── forms/                    # Section 6: Formularios Reactivos
│   │   │       ├── forms.component.ts
│   │   │       └── forms.component.spec.ts
│   │   └── demo/
│   │       ├── counter.service.ts        # Shared singleton for Services section
│   │       ├── counter-a.component.ts
│   │       └── counter-b.component.ts
│   ├── main.ts                           # bootstrapApplication
│   └── styles.css                        # Tailwind directives
├── spa-vs-mpa.puml
├── angular-architecture.puml
├── standalone-lifecycle.puml
├── angular-routing.puml
├── services-di.puml
├── reactive-forms.puml
├── angular.json
├── package.json
├── tsconfig.json
├── vite.config.ts
└── README.md
```

---

## 7. Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|------------|
| `@analogjs/vite-plugin-angular` incompatibility with Angular 20.x | Medium | High | Pin to version aligned with Angular 20. Fall back to `@angular/build` with Vite builder if Analog plugin is outdated. |
| PlantUML CDN unavailable in some regions | Low | Medium | Add a fallback to `plantuml.com` PNG endpoint. Show error box with `.puml` download link (the existing pattern from `index.html`). |
| Service worker caching stale content | Low | Low | Use versioned cache keys. Increment `ngsw-config` version on each deploy. |
| `FormArray` demo complexity in a static site | Low | Low | No backend needed — `FormArray` can add/remove controls client-side. `valueChanges` emits to a local signal. |
| GitHub Pages doesn't rewrite paths for SPA | Low | High | Configure `--base-href` and use a `404.html` redirect script (or deploy via `angular-cli-ghpages` which handles this). |

---

## 8. Future Considerations (Phase 2+)

These topics are explicitly deferred and should NOT be implemented in Phase 1:

- Directivas estructurales custom (`*appPermission`, etc.)
- Pipes (custom and built-in) — `DatePipe`, `CurrencyPipe`, etc.
- Binding patterns (property, event, two-way, class, style)
- RxJS deep: `combineLatest`, `forkJoin`, higher-order mapping
- `HttpClient` + interceptors + API integration
- Template-Driven Forms
- PWA manifest + install prompt
- i18n

---

*End of specs. Next phase: **sdd-design**.*
