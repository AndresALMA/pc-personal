# Tasks: spa-materias

## Review Workload Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | ~350 |
| 400-line budget risk | Low |
| Chained PRs recommended | No |
| Delivery strategy | single-pr — safe under 400 lines, tightly coupled in 2 files |

Decision needed before apply: No (under 400 lines, exception-ok)

## Task List

### T-001: Update versions.json with subject field
- Add `"subject": "befe"` to `v1` and `v2`
- Add `"subject": "be"` to `be-arch` and `be-bean`
- Add `"subject": "fe"` to `fe-pipa-1`, `fe-pipa-2`, `fe-pipa-3`

### T-002: Add CSS for new views
- `.view` base class (`display: none`)
- `.view.active` (`display: block`)
- `.subject-card` — card variant with hover effect and icon
- `.subject-grid` — responsive grid (1/2/3 cols)
- `.content-section` — padding, typography for text content
- `.topic-accordion` — collapsible topic blocks
- `.topic-header` + `.topic-body` — toggle visibility
- `.back-link` — styled back navigation
- `.subject-header` — colored header per subject (blue/orange/purple)
- `.landing-subtitle` — centered subtitle on landing

### T-003: Add SUBJECTS metadata object
- `SUBJECTS` object with `be`, `fe`, `befe` entries
- Each entry: `title`, `icon`, `color`, `desc`, `topics[]`, `keywords`

### T-004: Add CONTENT_DATA for all 3 subjects
- `CONTENT` object with `be`, `fe`, `befe` keys
- Each key: array of `{ topic, text }` objects
- BE topics: Java 21 + POO, SOLID, Colecciones, Spring Boot + JPA, Testing
- FE topics: HTML5 + CSS3, JS DOM + Fetch, TypeScript, Angular + RxJS, Pipes/Directivas
- BE+FE topics: REST APIs, Arquitectura capas, Spring IoC, Comunicación FE↔BE, Diagramas secuencia
- Text content in Spanish, didactic style, ~3-5 paragraphs per topic

### T-005: Update FALLBACK_VERSIONS with subject field
- Same structure change as T-001 but in the JS fallback constant

### T-006: Implement hashRouter
- `routes` object mapping hashes to handler functions
- `init()` function — read `location.hash`, call `navigate()`
- `navigate(hash)` — hide all views, show matching view, update header
- `window.addEventListener('hashchange', ...)`
- Unknown hash → `navigate('/')`
- Set initial hash to `#/` if no hash on load

### T-007: Implement renderLanding()
- Create or show `<section id="view-landing">`
- Render 3 subject cards with icon, title, desc, topics, "Explorar" link
- Each card links to `#/{subject}`
- Use `SUBJECTS` data

### T-008: Implement renderSubject(subject)
- Create or show `<section id="view-subject">`
- Show back link (`← Volver al inicio`)
- Show subject header with icon, title, description
- Render content section: accordion list of topics from `CONTENT[subject]`
- Render diagram section: filtered version selector + diagram viewer
- Filter `versions` (or `FALLBACK_VERSIONS`) by `entry.subject === subject`

### T-009: Update loadVersions() to accept subject filter
- Accept optional `subject` parameter
- When provided, filter the loaded versions array
- Store filtered list for the version selector
- Pass the first filtered version to `selectVersion()`

### T-010: Update existing diagram viewer integration
- Diagram card reused for all subject views
- Version selector, loading, error, modal all work unchanged
- Existing feature: `display: none` for landing view, show for diagram

### T-011: Update loadDiagram() to be subject-aware
- When loading a diagram from a subject view, use the subject-filtered version list
- Otherwise unchanged

## Dependency Graph

```
T-001 ──┐
         ├──→ T-005 (same change, versions + fallback)
T-002 ──┐
         ├──→ T-006 (CSS + router)
T-003 ──┐
         ├──→ T-007 (data + landing)
T-004 ──┐
         ├──→ T-008 (content + subject page)
T-009 ──┤
         ├──→ T-010 (diagram filtering)
T-011 ──┘
```

All tasks are independent enough to implement in one pass (single PR).

## Review Checklist

- [ ] Landing shows 3 cards at all breakpoints
- [ ] Each card navigates to correct subject
- [ ] Each subject shows correct content
- [ ] Version selector shows only subject-relevant diagrams
- [ ] Diagram renders correctly with modal zoom
- [ ] Browser back/forward works
- [ ] Unknown hash redirects to landing
- [ ] No console errors
- [ ] Existing viewer features unchanged (error, loading, touch, zoom)
