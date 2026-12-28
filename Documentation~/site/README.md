# HtmlUi documentation site

React + Vite + TypeScript SPA, using shadcn/ui components flattened to the
Metro style in `../../ui-style-guide.md` (2px radius, no shadows, solid Metro
tokens, no focus rings). Hash routing, relative asset base — so it works
locally and under the GitHub Pages project path (`/HtmlUi/`).

It lives in `Documentation~/site/` so Unity ignores it, like the rest of
`Documentation~`.

## Develop

```powershell
npm install
npm run dev      # local dev server
npm run build    # type-check + production build into dist/
npm run preview  # preview the production build
npm run test     # unit tests (Vitest, node environment)
```

## Deploy

Pushing changes under this folder (or running the workflow manually) builds
and deploys via `.github/workflows/site.yml`. One-time setup:
**Settings → Pages → Source: GitHub Actions**.

## Architecture

Feature-sliced, single-responsibility layout. Dependencies point inward:
`pages` → `features`/`components` → `lib`/`config`, with `app/` (the shell)
composing all of them. The one deliberate inward edge is the route catalog
(`app/routing/routes.ts`): features and pages import its *data* (route ids,
labels) but never render shell internals. Pages link via the typed
`<DocLink to="…">` component — no hardcoded `#/…` URLs in page content.

```
src/
  main.tsx              bootstrap only (StrictMode + root)
  app/                  application shell
    App.tsx             pure composition (no state at all)
    routing/
      routes.ts         ROUTE CATALOG — single source of truth: nav groups,
                        page orientation metadata, search terms, lazy loaders.
                        Icons are component refs, not elements.
      routerStore.ts    one external store + one hashchange listener
                        (useSyncExternalStore); parseHashRoute lives here
      useHashRoute.ts   subscription hook over the store
    layout/             SiteHeader (+ ThemeToggle), SiteFooter, NavList,
                        MobileDrawer (owns drawer state), RoutedPage
                        (owns scroll-to-top + document.title),
                        ErrorBoundary (class boundary, keyed by route),
                        PageFallback (Suspense fallback)
  features/             stateful features, state kept at the leaf
    search/             SiteSearch + pure searchRoutes()
    feedback/           PageFeedback (per-page helpful/report strip)
  components/
    ui/                 shadcn primitives (Metro-flattened)
    docs/               one-file documentation primitives: CodeBlock,
                        SectionHeader, PageHeader, Callout, DataTable,
                        OutcomeStrip, Procedure, MetroTile, QuitDialog
                        (native <dialog>), DocLink (typed route links), prose
    markdown/           markdown.ts (marked custom Renderer: heading ids,
                        link/image rewriting, slug dedup) + MarkdownDoc / Toc
    playground/         Playground chrome + controlled controls
                        (Segmented, SliderField, ToggleField, Tranchenote)
  pages/                routed pages (19) — content only
  config/site.ts        GITHUB, VERSION, feedback URL builder
  lib/utils.ts          cn() only
  styles/               tokens.css / base.css / markdown.css → index.css
  content/              synced docs (generated — do not edit, see below)
scripts/sync-docs.mjs   copies the authoritative docs from Documentation~/
                        into src/content/ before dev, build and test
                        (predev / prebuild / pretest). src/content/ is
                        git-ignored — never hand-edit it.
```

### Principles applied

- **Moving state down / composition over memoization.** The app shell owns
  no state. The route lives in one external store, read by leaf components
  (`RoutedPage`, `NavList`), so navigating re-renders only the outlet and
  the nav highlight. The mobile-drawer flag lives in `MobileDrawer` and
  reaches the header through a render prop, so toggling the drawer cannot
  cascade into the routed page. No `React.memo` anywhere.
- **Elements as props.** `Playground` receives `children` (preview) and
  `controls` (elements) from the page, which owns the demo state.
  `SiteHeader` receives the drawer toggle as an element; `MobileDrawer`'s
  render prop is the one place a function returns UI (state stays below).
- **Code-splitting over premature memoization.** Home (the landing page)
  is eager; every other page is a lazy chunk. The main bundle is ~336 kB
  (106 kB gzip); each page loads on navigation.
- **Single source of truth.** The route catalog drives the sidebar,
  breadcrumbs, orientation strip, search and the home browse grid. Adding
  a page = one catalog entry (id, icon ref, meta, lazy import); tests
  assert every id has metadata and every next-href resolves.
- **`useDeferredValue` for derived lists.** Search filters a deferred
  query instead of debouncing input events.
- **Error boundary with key reset.** `RoutedPage` renders
  `<ErrorBoundary key={routeId}>`, so a failed chunk shows a fallback and
  navigating away resets it — no reset callback threaded through props.
- **Cleanup over leaks.** `CodeBlock`'s copy timer is cleared in an
  effect cleanup (no setState on an unmounted component); its Shiki
  highlighter promise resets on failure instead of staying rejected.
- **Theming by tokens only.** Components use semantic token utilities
  (`text-metro-text-body`, `text-metro-link`, …); `text-white` is reserved
  for text on saturated accent fills and stays white in both themes.
  There are no per-class light-mode override hacks.

### Security note

`MarkdownDoc` and `CodeBlock` render HTML via `dangerouslySetInnerHTML`.
That is safe **only** because the input is trusted: synced repository
docs and Shiki's own output. If external markdown is ever rendered,
sanitize it first (e.g. DOMPurify). `vite.config.ts` also sets
`server.fs.strict: false` — dev-server only, required because Vite
unconditionally denies served paths containing `~` on Windows and this
site lives in `Documentation~`.

### Testing

`npm run test` runs Vitest unit tests for the pure logic: hash parsing,
the catalog invariants, search, and markdown rendering (25 tests).
Component tests (jsdom + Testing Library) cover the stateful widgets:
`SiteSearch` (outside-click/Esc close, keyboard navigation) and
`CodeBlock` (copy feedback + timer cleanup). `npm run lint` runs ESLint
(typescript-eslint + react-hooks + jsx-a11y).

## Layout

- `src/App.tsx` — no longer exists; see `src/app/` above. The sidebar
  header, nav, breadcrumbs + outcome strip, search and feedback now live
  in `src/app/layout/` and `src/features/`.
- `src/pages/` — grouped as Start / Learn / Reference / Project:
  Overview, Getting started, Tutorial (three screens), How HtmlUi works
  (concepts), Layout, Buttons & textures, Animation, Forms & controls,
  Input & focus, Patterns, Main-menu blueprint, Examples gallery,
  **Visual guide** (guide.md §1–12 as 17 interactive chapters with live
  demos, diagrams and before/after fixes; the verbatim document is a
  collapsed appendix), CSS reference (136 properties parsed live from the
  generated reference), Diagnostics & CLI, C# API reference, Glossary,
  Architecture, Style guide, Changelog
- `scripts/sync-docs.mjs` — copies `../guide.md`, `../css-reference.md`,
  `../architecture.md`, `../examples/*.html`, `../../CHANGELOG.md` and
  `../../README.md` into `src/content/` at build time (`prebuild`), so
  reference pages never drift from the repository documents
- `src/components/ui/` — shadcn primitives (button, badge, input, checkbox,
  slider, tabs), restyled to Metro tokens
- `src/components/docs/` — code blocks, section headers, callouts, tables, tiles
- `src/components/playground/` / `markdown/` — playground chrome
  (segmented controls, sliders, generated-code panels) and the markdown
  renderer with TOC + route-rewritten links
- `public/images/` — renderer output copied from `../images/`
- `src/styles/` — `--metro-*` tokens from the style guide §2/§10, plus
  rendered-markdown styles and the example `@font-face` demo font
