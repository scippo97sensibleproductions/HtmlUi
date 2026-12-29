# HtmlUi documentation site

The site at <https://scippo97sensibleproductions.github.io/HtmlUi/>: React, Vite, TypeScript and Tailwind. It is in
`Documentation~/site`, so Unity ignores it.

## Develop

You need Node.js 24, the version that the deployment uses. Run these in this folder:

| Command | Does |
|---|---|
| `npm install` | installs the packages |
| `npm run dev` | starts a local server that follows your changes |
| `npm run build` | checks the types and builds into `dist/` |
| `npm run preview` | serves the built site |
| `npm test` | runs the tests (Vitest) |
| `npm run typecheck` | checks the types only |
| `npm run lint` | runs ESLint; a warning fails too |

`dev`, `build` and `test` first run `scripts/sync-docs.mjs`. After a fresh clone, run `npm run sync` before `typecheck` or your editor
will miss the files in `src/content`.

## Deploy

A push to `main` that changes this folder or `.github/workflows/site.yml` builds and deploys the site. You can also start the workflow by
hand. It needs one setting in the repository: **Settings > Pages > Source: GitHub Actions**.

A change of `guide.md`, `CHANGELOG.md` or an example alone does not start it. Start the workflow by hand after such a change.

## Where things are

```
scripts/sync-docs.mjs   copies the documents and examples of the repository into src/content/
public/images/          pictures of the examples, drawn by the command-line tool
public/examples/        the page of the main-menu blueprint
src/
  main.tsx              starts the app
  app/
    routing/routes.ts   the list of all pages; see below
    routing/router.tsx  makes the routes from that list (TanStack Router, #/ addresses)
    layout/             header, sidebar, drawer, footer and what surrounds each page
  pages/                one file for each page
  components/
    docs/               blocks for pages: CodeBlock, Callout, Procedure, WrongRight, DataTable, DocLink ...
    playground/         frame and controls for demos
    markdown/           shows a Markdown document, with its table of contents
    ui/                 buttons, tabs, sliders and other controls (Radix, in the Metro style)
  features/             search, and the feedback strip under each page
  config/site.ts        VERSION and the address of the repository
  content/              written by sync-docs.mjs; ignored by Git, never edit it
  styles/               tokens.css has the colours of both themes
```

`components/docs/index.ts` exports the blocks that many pages use. Demos and other parts of a few pages are imported by their own path,
such as `@/components/docs/InputDragDemo`. Their names start with the area they belong to: `Input`, `Layout`, `Style`, `Api` or `Intro`.

## Common changes

**Add a page.** Write `src/pages/<Name>.tsx`. Add its id to `ROUTE_IDS` and an entry to `ROUTES` in `src/app/routing/routes.ts`. The
sidebar, the search, the strip at the top of the page and the grid on the home page all read that list.

**Link to a page.** Use `<DocLink to="layout">`. A wrong id is a type error. Addresses are `#/page`, so there is no room for a second `#`:
to jump inside a page, call `scrollIntoView`, as `Toc.tsx` does.

**Add an example.** Put the page into `Documentation~/examples`, add its name to `EXAMPLES` in `sync-docs.mjs`, draw its picture into
`public/images/<name>.png`, and add it to `src/pages/Showcase.tsx`. From the repository folder:

```powershell
./Tools~/htmlui.ps1 render Documentation~/examples/menu.html -o Documentation~/site/public/images/menu.png
```

The gallery shows under each picture which options made it.

**Change a page or C# in the introduction.** The code of Home, Getting started, the tutorial and the gallery is in
`src/components/docs/IntroSnippets.ts`. Run every page you change through `htmlui.ps1 check` and `htmlui.ps1 render`.

**Release a version.** Change `VERSION` in `src/config/site.ts` and `version` in `package.json`. Write the summary and the upgrade notes in
`src/pages/Changelog.tsx`, and the list of new features in `src/pages/Home.tsx`. The full changelog comes from `CHANGELOG.md`.

## Rules

- **Accuracy.** The source, the tests and `Documentation~/guide.md` are the truth. Show only HTML and CSS that the tool accepts without a
  message.
- **Colours.** Use the tokens, such as `text-metro-text-body` and `bg-metro-card`, so that both themes work. White text needs a dark or
  saturated fill of its own; `contrast.test.ts` fails without one.
- **Keyboard and screen readers.** Every demo works with the keyboard, every control has a name, and changing text that matters is in an
  `aria-live` element.
- **Narrow screens.** Grids start with one or two columns and get more at `sm:` and `lg:`. Wide tables and code scroll by themselves.
- **State.** Keep it in the component that uses it. Pages other than the home page load when they are opened.

`MarkdownDoc` and `CodeBlock` insert HTML directly. This is safe because it comes from the documents of this repository. Clean any other
Markdown before you show it.

`server.fs.strict` is off in `vite.config.ts`, for the development server only: on Windows, Vite refuses every path with a `~`, and this
folder is inside `Documentation~`.
