# Proposal: spa-materias

## Intent

Convert the existing single-page diagram viewer into a full SPA with hash routing: landing page with 3 subject cards (BE, FE, BE+FE), each leading to a dedicated page with content/text sections and corresponding diagram viewer.

## Scope

### In Scope
- Hash routing (`#/`, `#/be`, `#/fe`, `#/befe`) — no server config needed for GitHub Pages
- Landing page with 3 subject cards (Backend, Frontend, BE+FE)
- Per-subject page: content section (text/PDFs) + diagram section with version selector
- Subject-specific diagram filtering (diagrams tagged by subject in `versions.json`)
- Content/PDF section per subject (colecciones de texto)
- Preserve all existing diagram rendering, modal zoom, error handling, touch support
- Mobile-first responsive layout (already exists, extend)
- 404 handling via hash routing (already solved by hash approach)

### Out of Scope
- Real PDF files — content will be markdown/text rendered in-page
- Backend or authentication
- Angular or any framework (stays vanilla HTML/CSS/JS)
- Search functionality
- User accounts or progress tracking

## Capabilities

### New Capabilities
- `hash-router`: Client-side hash routing rendering different views based on `window.location.hash`
- `subject-landing`: 3-card homepage with subject descriptions
- `subject-page`: Per-subject page with sections: content + diagrams
- `subject-diagram-filter`: Filter diagrams by subject tag in `versions.json`

### Modified Capabilities
- `diagram-viewer`: Enhanced to work per-subject with filtered version list

## Approach

1. Reorganize `versions.json` to include `subject: "be" | "fe" | "befe"` per diagram entry
2. Implement hash router in vanilla JS — listen to `hashchange` event, render view based on hash
3. Build landing view (hash `#/`) with 3 cards
4. Build subject view (hash `#/be`, `#/fe`, `#/befe`) with content section + filtered diagram viewer
5. Keep all existing CSS, modal zoom, error handling, touch support intact

## Affected Areas

| Area | Impact | Description |
|------|--------|-------------|
| `index.html` | Modify | Add hash router, views, subject content sections |
| `versions.json` | Modify | Add `subject` field to each diagram entry |
| Existing `.puml` files | None | Unchanged — only filtered by subject |

## Risks

| Risk | Likelihood | Mitigation |
|------|------------|------------|
| Hash routing breaks existing diagram sharing (URLs like `?version=v1` don't work with hash) | Medium | Use hash for route only; keep version selector as dropdown state, not URL param |
| Content section with lots of text feels cluttered | Low | Accordion or tab layout per subject page |
| User expects real PDFs, gets text | Low | Text content formatted clearly with section headers — "colecciones" implies organized content, not necessarily PDFs |

## Rollback Plan

Revert `index.html` and `versions.json` via git. `git checkout -- index.html versions.json`

## Dependencies

None. Pure HTML/CSS/JS — no build tools, no npm, no backend.

## Success Criteria

- [ ] `/` shows 3 subject cards, clicking navigates to subject page
- [ ] `#/be`, `#/fe`, `#/befe` each show correct subject page
- [ ] Each subject page has a content/text section AND a diagram section
- [ ] Diagram section only shows diagrams tagged for that subject
- [ ] Diagram viewer works exactly as before (modal zoom, error handling, touch)
- [ ] Hash routing works on GitHub Pages without 404 workarounds
- [ ] Browser back/forward navigates between views
