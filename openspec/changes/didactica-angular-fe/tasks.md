# Tasks: Didáctica Angular FE

## Review Workload Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | ~1300 |
| 400-line budget risk | Medium |
| Chained PRs recommended | Yes |
| Suggested split | 4 PRs |
| Delivery strategy | auto-chain |
| Chain strategy | stacked-to-main |

Decision needed before apply: No
Chained PRs recommended: Yes
Chain strategy: stacked-to-main
400-line budget risk: Medium

### Suggested Work Units

| Unit | Goal | PR |
|------|------|----|
| 1 | Scaffold + layout + routing + models | PR 1 |
| 2 | Sections 1-3 + PlantUML + CodeBlock | PR 2 |
| 3 | Sections 4-6 + forms + DI demo | PR 3 |
| 4 | Tests + SW + polish | PR 4 |

## PR 1 — `feat(didactica): scaffold Angular 20 project with layout and routing`

- [ ] T-001 `ng new` scaffold (Angular 20, standalone, Tailwind, static output, base-href). `angular.json`, `package.json`, `tsconfig.json`, `vite.config.ts`, `tailwind.config.js`, `index.html`, `main.ts`, `styles.css`
- [ ] T-002 `models/content.models.ts` — SectionContent, CodeExample, SectionId, SectionParamSchema (Zod)
- [ ] T-003 `shared/content.service.ts` — returns section data from local TS objects
- [ ] T-004 `shared/metadata.service.ts` — sets `<title>` and `<meta>` per route
- [ ] T-005 `layouts/layout.component.ts` — sidebar nav + router-outlet + mobile hamburger
- [ ] T-006 `app.config.ts` — provideRouter, withComponentInputBinding, provideServiceWorker
- [ ] T-007 `app.routes.ts` — 6 lazy-loaded routes + redirect + canActivate guard
- [ ] T-008 `app.component.ts` — shell with `<app-layout>` + `<router-outlet>`

**DoD:** `ng build` succeeds; 6 chunks in `dist/`; nav links change routes; Zod validates section IDs

## PR 2 — `feat(didactica): implement sections 1-3 with PlantUML rendering`

- [ ] T-009 `shared/plant-uml.service.ts` — fetch .puml → encode → SVG URL (loading/error/success)
- [ ] T-010 `shared/diagram-viewer/diagram-viewer.component.ts` — reusable diagram with error fallback
- [ ] T-011 `shared/code-block/code-block.component.ts` — syntax-highlighted code snippets
- [ ] T-012 `sections/spa/` — SpaComponent + SPAvsMPA toggle + `spa-vs-mpa.puml`
- [ ] T-013 `sections/overview/` — OverviewComponent + version timeline + `angular-architecture.puml`
- [ ] T-014 `sections/standalone/` — StandaloneComponent + lifecycle timer + `standalone-lifecycle.puml`

**DoD:** 3 sections render with text, diagram, code example, interactive demo; 3 new chunks; timer cleans up on destroy

## PR 3 — `feat(didactica): implement sections 4-6 with forms and DI demos`

- [ ] T-015 `sections/routing/` — RoutingComponent + router simulation + `angular-routing.puml`
- [ ] T-016 `sections/services/` — CounterService + CounterA/B components + `services-di.puml`
- [ ] T-017 `sections/forms/` — FormsComponent with FormGroup + FormArray + `reactive-forms.puml`

**DoD:** 3 sections render; counter demo shares state; forms demo validates + shows JSON; no NgModules

## PR 4 — `test(didactica): add tests, service worker, and polish`

- [ ] T-018 Vitest config + ContentService tests (Zod validation, 6 sections)
- [ ] T-019 PlantUmlService tests (fetch success, fetch error, fallback)
- [ ] T-020 CounterService tests (increment, decrement, reset)
- [ ] T-021 Smoke tests for all 6 section components (render, loading/error states)
- [ ] T-022 @angular/service-worker + ngsw-config.json
- [ ] T-023 404.html for SPA fallback, a11y audit, responsive check (320/768/1280)

**DoD:** `vitest run` passes; `ng build` produces SW files; lighthouse CLS < 0.1; 0 critical a11y violations

## Dependency Graph

```
T-001→T-002→T-003→T-005→T-006→T-007→T-008
                     ↓
T-009→T-010→T-012→T-013→T-014 (PR 2, needs PR 1)
T-011──────────↑
                     ↓
T-015→T-016→T-017 (PR 3, needs PR 1)
                     ↓
T-018→T-019→T-020→T-021→T-022→T-023 (PR 4, needs all)
```

## Review Checklist

**PR 1:** `ng build` succeeds? 6 chunks? Nav works? Zod validates? Routes lazy-load?
**PR 2:** Diagrams render? Error fallback shown? Code blocks display? Timer cleans up on destroy?
**PR 3:** CounterA/B share same signal? FormArray add/remove works? Validation messages appear? JSON on submit?
**PR 4:** `vitest run` passes? Coverage ≥ 80% (comp), ≥ 90% (services)? SW registered? 404 redirects? Responsive layout?
