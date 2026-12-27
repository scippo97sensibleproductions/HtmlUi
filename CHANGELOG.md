# Changelog

This file lists what each version of HtmlUi contains.

## 0.1.3

- Fixed: changes that keep the number of vertices (hover colours, transitions, scrolling, moving bars) stayed invisible until something else changed. Since 0.1.2 the mesh upload was skipped by comparing counts; it now goes by the new `DisplayList.Version`.
- Fixed: `clip-path` polygons on boxes of one size that start at the same point took each other's shape. The triangulation cache of 0.1.2 is gone.
- Fixed: every border allocated memory on every repaint.
- Faster: gradients that were shown a moment ago are kept (up to 16 MB for each page), so moving the focus between controls with a pattern does not bake it again each time.
- Faster: restyling does less work for each element.
- Docs: how to test caches and skipped work.

## 0.1.2

Hardening release: correctness, security, memory and allocation fixes from two full-tree reviews. No public API removals; `FormInput.Choose` moves behind the new public `RadioGroup.Choose`, and `DrawBatch` becomes a readonly struct.

- Cascade/paint: animations win over transitions; `:empty` sees emptied text nodes; keyframe `--var` tracks animate referencing properties; `!important` in keyframes no longer overrides easing; `var()` values get their CSS014 limit note; multi-colour borders keep rounded inner corners; `clip-path` keeps inner rounded clips; collinear clip-path vertices no longer vanish the element; outer shadows no longer leak with negative spread (painter, rasteriser and HLSL contract fixed together); `--*` custom property names keep their case in `SetStyle`.
- Parsing: unclosed `<style>`/`<script>` and end tags report HTML009; self-closing `<script/>`/`<style/>` stay in the tree; stray `</body>` no longer pops `<html>`; unclosed `(` in a value no longer eats the rest of the stylesheet; `@media` features skip nested `calc()`; `@font-face` reports bad `font-style`, extra families and `font-display`, and `tech(...)` commas no longer drop following `src` items.
- Input/focus: held keys can no longer yank focus out of a text field; `Focus` rechecks after `blur` and `focus`; detached elements cannot take focus; hinted navigation validates its target (`none` still stops); labels respect modal scope, shown state, disabled state and dispatch a real `click` on the control; `request-close` is cancelable; dialogs under `display: none` no longer deadlock input; scrollbar drags forget detached/covered boxes; radios scope to their form in both engine and CLI preview.
- Loading/security: any colon is refused in page-relative paths (schemes and alternate data streams at any depth); path-boundary checks match the filesystem case rule on every platform; images are pixel-capped and clamped; remote images report LOAD003 like remote stylesheets; PNG headers must say IHDR; system font reads are size-capped; hot reload retries a locked page instead of dropping it.
- Memory/performance: bounded LRU inline-style cache and bounded CSS012 reporting; baked textures free their CPU copy and respect a byte budget without evicting the current frame; composed background/animation lists build lazily; mesh uploads skip when geometry is unchanged; clip-path triangulations are cached across scrolls; CRC is table-driven; triangle invariants hoisted; `InnerHtml`/`TextContent` clears are linear; CSS014/HTML009 and other diagnostics unchanged in code.
- Text/fonts: truncated cmap format 12 falls back to format 4; damaged GPOS/kern tables degrade to no kerning instead of failing the font; justify counts `&nbsp;` like word spacing; `pre-line` whitespace runs survive; full glyph pages refuse once instead of re-rasterising.
- Build/tools: the CLI project builds standalone again and `test.ps1` builds it before running tests; a Tools-only Roslyn analyzer enforces file sizes (warning over 600 lines, error over 1200 — Unity never loads it); CLI input steps reject non-finite numbers; `check` evaluates `@media` at the default viewport.
- Docs: architecture §5.2/§5.4/§5.5/§5.6/§8/§9 corrected; guide §8 names the `clip-path` limits; examples carry the viewport line and single `body` rules.

## 0.1.1

- `clip-path: polygon()` and `none`: clips an element and its subtree, hit testing included. Edges are not anti-aliased, and it does not animate.
- Command-line tool: `--show`, `--class`, `--open` and `--check` preview hidden page states with `render` and `check`.
- Guide: why a picture inside a `button` sits low.

## 0.1.0

The first public version.

### Features

- HTML parser, CSS cascade, block, inline, flex and positioned layout, transitions and keyframe animations.
- Text with several fonts, line breaking and fallback fonts.
- Mouse, keyboard and gamepad input with focus navigation, dialogs, sliders, text fields and forms.
- Templates and runtime textures from C#. Runtime textures can also show video.
- Translation of whole pages from a plain text file, and a command that collects the texts.
- Reload while the game runs.
- A command-line tool that checks a page and draws it to a picture without Unity.

### Changed during development, before this version

Layout and drawing:

- `mask-image` takes one gradient. Pictures and lists were accepted and then not shown. Now they give a message.
- Every corner of an `overflow: hidden` box clips with its own radius. The shadow of a box with round corners no longer shows inside them.
- `width: min-content`, `max-content` and `fit-content` work. Values that are accepted but only partly shown are reported.
- A change lays out only what it can move. Boxes are kept between frames, and rules are compiled once.
- An element that gets or loses a transform places the absolute and fixed boxes inside it at once.

Input and loading:

- A page stays on the screen if its file is missing for a moment while it is saved.
- Disabled controls get no click from the keyboard, the gamepad or the back key.
- Tab and Shift+Tab move the focus. `tabindex="-1"` takes an element out of keyboard and gamepad navigation.

Messages:

- Broken references to an `id`, unfinished comments and tags, and files that are too long are reported.
- Damaged fonts (TEXT002) and listeners that never let the page rest (HTML010) are reported.

C# API:

- `HtmlUiView.Services` replaces the file loader, fonts, keyboard and clipboard. `FolderLoader` reads pages everywhere.
- Styles, stylesheets and messages cannot be changed after they were made.
- `SetStyle` is an extension in `HtmlUi.Css`. Computed styles, boxes and draw lists are read-only for callers.
- `HitTester`, `BoxBounds` and `DisplayListBuilder` take a `PaintOrder`, which is built once per frame.
