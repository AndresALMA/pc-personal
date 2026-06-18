# Design: Didáctica Angular FE

## Technical Approach

Static Angular 20 SPA with 6 lazy-loaded didactic sections, standalone components, Signals-only state, and PlantUML inline rendering via `plantuml-encoder` CDN (matching `index.html` pattern). Zero HTTP calls — all content is local TS objects. Layout shell loaded eagerly, section chunks loaded on navigation.

## Architecture Decisions

| Option | Tradeoffs | Decision |
|--------|-----------|----------|
| **Content source** | Local TS objects vs HTTP JSON | **Local TS** — no backend exists; simpler, type-safe, zero network latency |
| **Layout loading** | Eager in bootstrap vs lazy chunk | **Eager** — layout + nav must render instantly; bundle cost trivial (~2 KB) |
| **State management** | Signals only vs Signals + RxJS | **Signals only** — no async streams (no HTTP); RxJS only if `valueChanges` needed in forms section |
| **Diagram rendering** | Service wrapping CDN vs inline per component | **PlantUmlService** — reusable, testable, single point for error/fallback logic |
| **Zod scope** | All data vs route params only | **Route params only** — internal TS objects are compile-time safe; Zod at trust boundary per NFR-5 |
| **Service Worker** | `@angular/service-worker` vs none | **`@angular/service-worker`** — required by NFR-2 (offline-capable) |
| **PlantUML file location** | Root `/*.puml` vs `src/assets/diagrams/*.puml` | **`src/assets/diagrams/`** — cleaner separation; `assets/` is served verbatim by Angular CLI |

## Data Flow

```
Browser URL ──→ Router ──→ Lazy-load section chunk ──→ SectionComponent
                                                              │
                ┌─────────────────────────────────────────────┤
                ▼                          ▼                  ▼
        ContentService          PlantUmlService        MetadataService
        (local TS data)         (fetch .puml →          (Title service)
                                 encode → <img>)
```

All data flows **synchronously** from local typed objects. The only async operation is `.puml` fetch → encode → SVG URL, handled by `PlantUmlService` with loading/error/success states.

```
AppComponent (eager)
 └── LayoutComponent (eager)
      ├── <app-sidebar>  ← routerLink to each section
      └── <router-outlet>
           ├── SpaComponent (lazy chunk)
           ├── OverviewComponent (lazy chunk)
           ├── StandaloneComponent (lazy chunk)
           ├── RoutingComponent (lazy chunk)
           ├── ServicesComponent (lazy chunk)
           │    ├── CounterAComponent (presentational)
           │    └── CounterBComponent (presentational)
           └── FormsComponent (lazy chunk)
```

## File Changes

| File | Action | Description |
|------|--------|-------------|
| `didactica-angular-fe/angular.json` | Create | CLI config, output path, static mode |
| `didactica-angular-fe/package.json` | Create | Angular 20 deps + @analogjs/vite-plugin-angular |
| `didactica-angular-fe/tsconfig.json` | Create | Strict TS, ES2025 target |
| `didactica-angular-fe/vite.config.ts` | Create | Vitest config with pluginAngular() |
| `didactica-angular-fe/tailwind.config.js` | Create | Content paths, design tokens |
| `didactica-angular-fe/src/index.html` | Create | Root HTML (minimal, no CDN scripts — plantuml-encoder loaded via service) |
| `didactica-angular-fe/src/main.ts` | Create | `bootstrapApplication(App, appConfig)` |
| `didactica-angular-fe/src/styles.css` | Create | `@tailwind` directives |
| `didactica-angular-fe/src/app/app.component.ts` | Create | Shell: LayoutComponent + router-outlet |
| `didactica-angular-fe/src/app/app.config.ts` | Create | provideRouter, provideServiceWorker, provideClientHydration |
| `didactica-angular-fe/src/app/app.routes.ts` | Create | 6 lazy-loaded routes + canActivate guard demo |
| `didactica-angular-fe/src/app/layouts/layout.component.ts` | Create | Sidebar nav + outlet, mobile hamburger |
| `didactica-angular-fe/src/app/shared/content.service.ts` | Create | Provides section data from local TS objects |
| `didactica-angular-fe/src/app/shared/plant-uml.service.ts` | Create | Fetch .puml → plantumlEncoder.encode → SVG URL |
| `didactica-angular-fe/src/app/shared/metadata.service.ts` | Create | Title + meta description per route |
| `didactica-angular-fe/src/app/shared/diagram-viewer/diagram-viewer.component.ts` | Create | Reusable diagram component (loading/error/success) |
| `didactica-angular-fe/src/app/shared/code-block/code-block.component.ts` | Create | Syntax-highlighted code snippet component |
| `didactica-angular-fe/src/app/models/content.models.ts` | Create | SectionContent, CodeExample, Diagram types |
| `didactica-angular-fe/src/app/sections/spa/spa.component.ts` | Create | SPA section + SPAvsMPA toggle demo |
| `didactica-angular-fe/src/app/sections/overview/overview.component.ts` | Create | Angular timeline + version cards |
| `didactica-angular-fe/src/app/sections/standalone/standalone.component.ts` | Create | Lifecycle demo with mount/unmount timer |
| `didactica-angular-fe/src/app/sections/routing/routing.component.ts` | Create | Router playground simulation |
| `didactica-angular-fe/src/app/sections/services/services.component.ts` | Create | Shared counter demo container |
| `didactica-angular-fe/src/app/sections/services/counter.service.ts` | Create | Singleton signal counter |
| `didactica-angular-fe/src/app/sections/services/counter-a.component.ts` | Create | Counter UI A |
| `didactica-angular-fe/src/app/sections/services/counter-b.component.ts` | Create | Counter UI B |
| `didactica-angular-fe/src/app/sections/forms/forms.component.ts` | Create | Reactive forms demo with FormArray |
| `didactica-angular-fe/src/assets/diagrams/spa-vs-mpa.puml` | Create | SPA vs MPA comparison diagram |
| `didactica-angular-fe/src/assets/diagrams/angular-architecture.puml` | Create | Angular architecture blocks |
| `didactica-angular-fe/src/assets/diagrams/standalone-lifecycle.puml` | Create | Lifecycle sequence diagram |
| `didactica-angular-fe/src/assets/diagrams/angular-routing.puml` | Create | Router flow diagram |
| `didactica-angular-fe/src/assets/diagrams/services-di.puml` | Create | DI container + service injection |
| `didactica-angular-fe/src/assets/diagrams/reactive-forms.puml` | Create | FormControl/Group/Array flow |
| `didactica-angular-fe/src/app/**/*.spec.ts` | Create | Vitest tests per component/service |

## Interfaces / Contracts

```typescript
// src/app/models/content.models.ts
export interface SectionContent {
  id: SectionId;
  title: string;
  description: string;
  explanation: string[];       // didactic paragraphs
  diagramFile: string;         // e.g. 'spa-vs-mpa.puml'
  codeExample: CodeExample;
  interactiveDemo: boolean;
}

export interface CodeExample {
  language: string;            // 'typescript'
  code: string;                // raw code string
  caption: string;             // what this example shows
}

export type SectionId = 'spa' | 'overview' | 'standalone' | 'routing' | 'services' | 'forms';

// Zod schema at trust boundary
import { z } from 'zod';
export const SectionParamSchema = z.object({
  id: z.enum(['spa', 'overview', 'standalone', 'routing', 'services', 'forms'])
});
```

`PlantUmlService` contract:
```typescript
@Injectable({ providedIn: 'root' })
export class PlantUmlService {
  getDiagramUrl(pumlFile: string): Observable<DiagramState>;
  // DiagramState = signal<'loading' | { svgUrl: string } | { error: string }>
}
```

## Route Tree

| Path | Component | Lazy | Guard |
|------|-----------|------|-------|
| `/` | redirect to `/spa` | — | — |
| `/spa` | `SpaComponent` | ✅ | — |
| `/overview` | `OverviewComponent` | ✅ | — |
| `/standalone` | `StandaloneComponent` | ✅ | `canActivate` (demo readiness check) |
| `/routing` | `RoutingComponent` | ✅ | — |
| `/services` | `ServicesComponent` | ✅ | — |
| `/forms` | `FormsComponent` | ✅ | — |

## Testing Strategy

| Layer | What | Approach |
|-------|------|----------|
| Unit | `ContentService` | Returns correct section by ID; Zod validation of route params |
| Unit | `PlantUmlService` | .puml fetch → encoded URL; error state on fetch failure |
| Unit | `CounterService` | increment/decrement/reset update signal correctly |
| Smoke | Each section component | Renders without error; loading/error states visible |
| Smoke | CounterA, CounterB | Display shared counter value |
| Smoke | `FormsComponent` | FormGroup initializes, validation messages show |
| Integration | Layout + routing | Click sidebar link → correct component renders |
| E2E | — | Deferred (static site, no backend to E2E against) |

## Migration / Rollout

No migration required — greenfield project.

## Delivery Forecast

**400-line budget risk**: High (~35 files, estimated 1200+ lines). Recommend chained PRs:
1. **PR #1**: Scaffold + layout shell + routing + ContentService + models
2. **PR #2**: Sections 1-3 (SPA, Overview, Standalone) + PlantUmlService + DiagramViewer
3. **PR #3**: Sections 4-6 (Routing, Services, Forms) + CodeBlock + remaining services
4. **PR #4**: Tests + service worker config + polish

## Open Questions

- [ ] Resolve Tailwind integration: CDN (as proposal.md says) vs `@tailwind` directives in `styles.css` (as spec 5.3 says). **Recommend: spec 5.3 — Angular CLI's built-in Tailwind integration** for proper build-time purging.
- [ ] Confirm `@analogjs/vite-plugin-angular` version compatibility with Angular 20.x before scaffolding.
