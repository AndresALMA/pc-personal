# Proposal: Didáctica Angular FE

## Intent

Build a didactic Angular SPA to teach the PROG3 UTN 2026 Frontend curriculum. Each topic is a navigable section with explanatory text, PlantUML diagrams, and code snippets — deployed as a static site via GitHub Pages.

## Scope

### In Scope
- Angular 20 SPA scaffolded via CLI, static output mode
- 6 didactic sections: SPA intro, Angular overview, Standalone Components, Routing, Services/DI, Reactive Forms
- Navigation via Angular Router (lazy-loaded per section)
- Tailwind CSS, Signals for local state, Zod at trust boundary
- PlantUML inline rendering (plantuml-encoder CDN, matching existing repo pattern)
- Vitest + testing harness

### Out of Scope
- Directivas, Pipes, Binding patterns, RxJS deep, HttpClient, Template-Driven Forms
- Any backend or API integration
- Deployment workflow (handled outside SDD)

## Capabilities

### New Capabilities
- `didactic-content`: Topic pages with text + PlantUML diagrams + code blocks
- `site-navigation`: Angular Router with lazy-loaded sections
- `reactive-forms-demo`: Interactive FormControl/FormGroup/FormArray examples
- `tailwind-theme`: Project-wide design system via Tailwind CSS

### Modified Capabilities
None — first SDD cycle.

## Approach

Scaffold with `ng new didactica-angular-fe` (Angular 20, standalone, Tailwind). Lazy-loaded routes, one per topic. Shared layout with sidebar nav. PlantUML integration reuses `plantuml-encoder` CDN from the repo's existing `index.html`.

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `didactica-angular-fe/` | New | Standalone Angular CLI project |
| Existing `.puml` files | Reference | Diagrams may be reused/adapted for FE content |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| Zod adds friction for fully-static content | Medium | Validate only route params/query; internal content skips Zod |
| Vitest config in Angular 20 needs custom setup | Medium | Scaffold with `@analogjs/vite-plugin-angular` or equivalent |
| Static deploy can't use SSR features | Low | `output: 'static'` + `provideClientHydration` for partial hydration |
| GitHub Pages path rewrites | Low | Set `--base-href` and deploy URL in build config |

## Rollback Plan

Delete `didactica-angular-fe/` directory and revert any openspec changes. No other files affected.

## Dependencies

- Node.js 22+, Angular CLI 20, target repo for GitHub Pages

## Success Criteria

- [ ] `ng build` produces deployable static output in `dist/`
- [ ] All 6 sections render with navigation between them
- [ ] PlantUML diagrams display inline per section
- [ ] Tests pass (`vitest run`)
- [ ] Zod validation active on route params
