# Agent rules for this repository

## Commit messages

Match the existing history. Do not invent a new format.

- **Title:** one line, imperative or a short noun phrase, naming the area and the change.
  - Releases: `HtmlUi 0.1.7` or `HtmlUi 0.1.4: grid, lists, drag and drop` — version first, then a short theme (a few items max, comma-separated).
  - Scoped work: `Benchmarks: fix BenchTextures for IReadOnlyList Rgba/Pixels`, `CI: set git SHA-256 before checkout`, `README: name the AI models used`. Conventional-prefix style (`ci(site):`, `fix(site):`, `docs(site):`) is also used.
  - Keep the title under ~70 characters. No feature dumps in the title.
- **Body:** usually absent (most commits in history are title-only). When present, one short paragraph (2–4 sentences) saying *why*, not *what* — the diff already shows what. Never enumerate every change, every file, or test counts. Example from history: `Hardening release.` under `HtmlUi 0.1.7`.
- **Never** add a `Co-Authored-By` trailer naming an AI model or tool, and never a "Generated with" footer. Authorship is the human's alone.
- If a release has dozens of changes, the CHANGELOG carries the details — the commit stays short.

## Pushes

Never bypass the local push review gate: no `--no-verify`, no `HTMLUI_PUSH_REVIEW=off`, no editing or disabling hooks. If the push is rejected at review, stop and report; the push happens when the user accepts it in the window.
