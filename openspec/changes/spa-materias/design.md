# Design: spa-materias

## Technical Approach

Extend existing `index.html` with a hash router and view system. All new code in the same file — no new files, no build step. The existing diagram viewer, modal, error handling, and touch support remain untouched. New code is additive, wrapped in a router controller.

## Architecture

```
index.html
├── <head> (unchanged)
├── <body>
│   ├── <div class="container">
│   │   ├── <header> (subtitle changes per view)
│   │   ├── <main>
│   │   │   ├── <!-- VIEW: Landing --> (hash #/)
│   │   │   │   └── 3 subject cards
│   │   │   ├── <!-- VIEW: Subject --> (hash #/be, #/fe, #/befe)
│   │   │   │   ├── Content section (rendered from JS data)
│   │   │   │   └── Diagram section (filtered versions)
│   │   │   └── <!-- Diagram card (shared, reused) -->
│   │   └── <footer> (unchanged)
│   └── <!-- Modal (unchanged) -->
└── <script>
    ├── CONTENT_DATA (new — subject text content)
    ├── FALLBACK_VERSIONS (modified — add subject field)
    ├── hashRouter (new)
    │   ├── routes: { '/': landing, '/be': be, '/fe': fe, '/befe': befe }
    │   ├── init(): read hash → navigate()
    │   ├── navigate(hash): show/hide views, update header/nav
    │   └── on hashchange: navigate()
    ├── renderLanding() (new)
    ├── renderSubject(subject) (new)
    │   ├── renderContent(sectionId)
    │   └── renderDiagramSelector(subject)
    ├── loadVersions() (modified — pass subject filter)
    └── loadDiagram, modal, zoom (all unchanged)
```

## Data Structures

### Updated versions.json
```json
[
  { "id": "v1", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "befe" },
  { "id": "v2", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "befe" },
  { "id": "be-arch", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "be" },
  { "id": "be-bean", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "be" },
  { "id": "fe-pipa-1", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "fe" },
  { "id": "fe-pipa-2", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "fe" },
  { "id": "fe-pipa-3", "label": "...", "file": "...", "date": "...", "description": "...", "subject": "fe" }
]
```

### Subject info
```javascript
const SUBJECTS = {
  be:  { title: 'Backend',   icon: '💻', color: 'blue',   desc: '...', topics: [...] },
  fe:  { title: 'Frontend',  icon: '🌐', color: 'orange', desc: '...', topics: [...] },
  befe:{ title: 'BE + FE',   icon: '🔗', color: 'purple', desc: '...', topics: [...] }
};
```

### Content data
```javascript
const CONTENT = {
  be: [
    { topic: 'Java 21 + POO',     text: '...' },
    { topic: 'SOLID',             text: '...' },
    ...
  ],
  fe: [
    { topic: 'HTML5 + CSS3',      text: '...' },
    ...
  ],
  befe: [
    { topic: 'REST APIs',         text: '...' },
    ...
  ]
};
```

## Route Table

| Hash | View | Description |
|------|------|-------------|
| `#/` | landing | 3 subject cards |
| `#/be` | subject | Content + BE diagrams |
| `#/fe` | subject | Content + FE diagrams |
| `#/befe` | subject | Content + BE+FE diagrams |
| `#/*` | — | Redirect to `#/` |

## View Rendering Strategy

**Landing view**: Render cards into a new `<section id="view-landing">`. Hidden by default. Shown when active.

**Subject view**: Render into `<section id="view-subject">`. Contains content section + diagram section. Shown when active.

**Toggle**: Router hides all views then shows the active one. No animation for simplicity.

## Content Organization

Content is organized as an expandable/accordion list per subject. Each topic is a collapsible section with a heading and text body. Default: all collapsed, click to expand. This keeps the page from being overwhelming.

## CSS Additions

- `.view` base class: `display: none` (all views hidden by default)
- `.view.active`: `display: block`
- `.subject-card`: card styling for landing (extend existing `.card` pattern)
- `.content-section`: text content area
- `.topic-accordion`: collapsible topic blocks
- Minor responsive adjustments for 3-column card grid

## File Changes

| File | Action | Description |
|------|--------|-------------|
| `index.html` | Modify | Add router, views, content, subject info, CSS additions |
| `versions.json` | Modify | Add `subject` field to all 7 entries |

## Testing Strategy

No test framework exists (vanilla HTML/CSS/JS). Manual verification checklist:
- [ ] Load `index.html` → landing page shows 3 cards
- [ ] Click BE card → hash `#/be`, BE page with content + 2 diagrams
- [ ] Click FE card → hash `#/fe`, FE page with content + 3 diagrams
- [ ] Click BE+FE card → hash `#/befe`, BE+FE page with content + 2 diagrams
- [ ] Browser back → returns to previous subject
- [ ] Browser back → returns to landing
- [ ] Diagram selector shows only subject-filtered options
- [ ] Diagram renders, modal zoom works, error handling works
- [ ] Direct URL `index.html#/be` in browser → BE page loads directly
- [ ] Direct URL `index.html#/unknown` → redirects to landing
- [ ] Test 320px: cards stack, content readable
- [ ] Test 768px: 2-column cards
- [ ] Test 1280px: 3-column cards

## Delivery Forecast

| Field | Value |
|-------|-------|
| Estimated changed lines | ~350 (250 new JS/CSS + 50 versions.json + 50 HTML structure) |
| 400-line budget risk | Low |
| Chained PRs recommended | No |
| Delivery strategy | Single PR |

Single PR is safe — all changes are in 2 files, tightly coupled, well under 400 lines.

## Open Questions

None — requirements are clear.
