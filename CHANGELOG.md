# Changelog

This file lists what each version of HtmlUi contains.

## 0.1.8

- Install: every release now attaches `com.htmlui-<version>.tgz`. **Add package from tarball** in the Package Manager installs it with no Git URL and no `init.defaultObjectFormat` change. The tarball is unsigned, so Unity prints one notice that the package has no signature. Build one locally with `sh Tools~/pack.sh dist`.
- Performance: tree walks read the live child list instead of copying it per node (`HtmlSerializer` was quadratic on wide parents); animated styles track a separate inherited version, so paint-only parent changes no longer restyle every child; inline text is shaped once per layout instead of up to four times; clip-path polygons are triangulated once and cached by shape; selector queries parse once and accept compiled `SelectorList`s; the software rasterizer steps edge functions incrementally and bins triangles into bands.
- Input: double-click selects a word in a text field (`dblclick` event too), Ctrl+Z/Y undo and redo, `contextmenu` on the secondary button, public `UiPage.ScrollTo`/`ScrollIntoView`, and `animationend`/`transitionend` events with `PropertyName`/`AnimationName`.
- CSS: `min()`/`max()`/`clamp()`, `color-mix()`, `font-variant-numeric: tabular-nums`, `overflow-wrap`/`word-break`, `clip-path` `circle()`/`ellipse()`/`inset()`, dashed/dotted/double borders, `position: sticky`, `::placeholder`/`::selection`, form validation (`required`, `minlength`, `pattern`, `:valid`/`:invalid`/`:required`/`:optional`), `grid-template-areas`/`grid-area`, `direction: rtl` (also the `dir` attribute), `filter` (`brightness`, `contrast`, `grayscale`, `saturate`, `invert`, `opacity`, `sepia`, `blur`), and `<include src="…">` partials in `PageLoader`.
- Elements: `<textarea>`, `<details>`/`<summary>` (click toggles `open`, fires `toggle`), `<optgroup>`, `<meter>`, `<table>` layout (captions, row groups, colspan/rowspan, `border-spacing`/`border-collapse`), and inline `<svg>` shapes (`rect`, `circle`, `ellipse`, `line`, `polyline`, `polygon`, `path`).
- CLI (`htmlui`): new `diff` (tolerance + fail threshold + visualisation), `inspect` (cascade trace, box geometry, hit point), `watch`, `--format json|sarif`, `--lint clip|contrast|glyph|thrash|reachability`, and `render --overlay box|focus|all`. Opt-in `UiPage.FrameStatsEnabled`/`FrameStats` and `CascadeTrace` for tools. The CLI ships as a `dotnet tool` (`HtmlUi.Cli`) and the core layers as NuGet packages; a stdio LSP (`Tools~/build/Lsp`) serves diagnostics, completion and hover from the engine's own registries.
- Cleanup: one shared ASCII-fold helper (`HtmlTags.ToLowerAscii`) replaces 12 copies; keyframe variable matching no longer matches `--a` inside `--accent`; `StyleSlot`'s parent version is now the inherited-only version.

## 0.1.7

Analyzer-clean release: the Tools~ build now runs the full .NET analyzer ruleset (`AnalysisLevel=latest-all`, 1631 warnings at adoption) and every warning is fixed in code — nullability validated with `ArgumentNullException.ThrowIfNull`, culture made explicit (`StringComparison`/`CultureInfo.InvariantCulture`, ASCII folding for canonical CSS/DOM keys), and design/perf rules addressed properly. No warning is disabled or suppressed. The only config exceptions are reflection-fixture rules scoped to suggestion under `Tests~/**` (NUnit instantiates by reflection, invisible to analyzers) and `CA1515` under `Runtime/Unity/**` (public host-facing input API).

Breaking API changes from the analyzer pass:

- `UiPage.FocusChanged/HoverChanged/Activated` now use `EventHandler<TEventArgs>` (`FocusChangedEventArgs`, `HoverChangedEventArgs`, `ActivatedEventArgs`) instead of `Action<Element?>`/`Action<Element>`.
- Renames: `DirtyFlags` → `DirtyKind`, `FontStack` → `FontChain`, `StyleAttribute` → `StyleText`, `UrlImage.Url`/`TextureRef.Url` → `Address`, `FontSource.Url` → `Path`, `IHtmlUiKeyboard.Stop()` → `Halt()`, `RasterTexture.Single` → `Coverage`, `SoftwareRasterizer` is now static.
- `DisplayList.Vertices/Indices` are `IReadOnlyList<T>`; direct buffer access is `VertexAt`/`SetVertexAt`/`VertexRefAt`/`VertexSpan` and `IndexAt`/`SetIndexAt`/`IndexSpan`. Array properties across Css/Text/Raster became `IReadOnlyList<T>`.
- `ElementData<T>` indexer replaced by `Get`/`Set`. `GlyphPoint`/`ShapedGlyph` public fields became get-only properties.

## 0.1.6

Hardening release for hostile downloaded UIs: a page, its loader, its fonts, its image metrics and its own listeners are all treated as untrusted. Driven by 45 new adversarial tests (batch 5/6) on top of the 170 from 0.1.5.

- Listeners: a handler that throws is now reported once as HTML011 (exception type and message included) and skipped — the remaining handlers and the engine's default action still run. A throwing click handler no longer half-applies its click, a throwing focus handler no longer desyncs editing, and a throwing change handler no longer loses a deferred external write. `OnClick(null)` is ignored instead of throwing on every click.
- Lists: a fill/IsUnchanged that throws during `Update` or during scroll-follow is reported as HTML011 instead of crashing `UiPage.Update` every frame; the list stays usable once the callback stops throwing.
- Loading: collaborators throwing *any* exception type (not just IO) degrade to diagnostics — `IResourceLoader.Resolve` throwing, `TryReadText/TryReadBytes` throwing `InvalidOperationException`/`NullReferenceException`, and font parsing hitting `IndexOutOfRange`/`Overflow` all become missing-page/missing-face warnings instead of unnamed crashes. A throwing `FolderLoader` warn callback no longer escapes a read. `FolderLoader.Resolve(null, null)` no longer NREs.
- Images: a foreign `IImageMetrics` returning huge finite sizes (e.g. `1e38`, `float.MaxValue`) is clamped to the layout limit so aspect-ratio math cannot overflow to infinite geometry.
- Numbers/overflow: `RangeValue` fraction/stepping stays finite and in-range at `±1e308` bounds; `steps()` at `int.MaxValue` no longer saturates to a negative count; number commit rejects non-finite text; a negative `maxlength` is malformed (unlimited) instead of trapping the editor.
- Grid: placed tracks are capped (2002 per axis) and `GridSpan.End` can no longer wrap negative, so `grid-column:1000 / span 1000` repeated by many items cannot allocate unbounded cells or hang layout.
- Raster: `FrameBuffer` now rejects non-positive sizes by name and uses a checked allocation like `RasterImage`, instead of silently wrapping to an undersized buffer.
- Unity input: a custom `IHtmlUiInputSource`, keyboard or clipboard that throws no longer aborts the frame mid-poll — each forwarded section is contained and the next frame retries cleanly.

## 0.1.5

Hardening release: a listener that re-enters the page from inside itself (the classic "refresh every field from the change handler" panel) can no longer freeze the game or overflow the stack. Driven by 170 adversarial tests that misuse the API the way generated code actually does.

- Input: event dispatch is bounded — a listener that dispatches its own event from inside itself is cut off after 16 nested dispatches, reported once as HTML010, and the page stays alive. Depth unwinds even when a listener throws.
- Input: a text field's commit cannot re-enter itself, and an external `value` rewrite while editing no longer resets the committed baseline (which swallowed the `change` event) or loops. The first rewrite is taken over; later ones wait until the field is left and are reported as HTML010 naming the field. `input` handlers may still reformat the value without losing the pending `change`.
- Input: `Activated` handlers that submit, click or cancel again are dropped while a click is being processed, instead of recursing through the submit path until the stack overflows. Focus/blur/FocusChanged handlers that keep moving the focus back and forth are bounded the same way (HTML010 once, focus settles). Drag event handlers that grab/drop/cancel re-entrantly no longer desync the drag state into a phantom drag.
- Input: a slider drag whose control was removed mid-drag no longer fires `change` on a detached element. Number fields clamp into normalized bounds (a max below the min counts as the min), matching `RangeValue`.
- DOM: `Node.Children` returns a snapshot; casting it no longer hands out the live child list to corrupt parent/index/id bookkeeping.
- Focus: elements from another page cannot take focus, and a focused element moved to another document loses focus on the old page instead of ghosting.
- Loading: a loader or local-fonts provider that throws, or claims success with null content, degrades to the missing-page/missing-face diagnostics instead of crashing the load. A foreign `IImageMetrics` that throws or returns non-finite/negative sizes is treated as "unknown size".
- Threading: a `UiPage` must be used from the thread that loaded it. Foreign-thread `Update`/input calls are refused with a named `InvalidOperationException` instead of tearing hover/focus/editing state into unnamed crashes. `MemoryResourceLoader` stays safe to fill from a download thread.
- Lists: a key function returning null now throws a named error saying so, instead of silently merging rows.

## 0.1.4

- Added: `display: grid` and `inline-grid` with `grid-template-columns/rows` (`fr`, `minmax()`, `repeat()`, `auto-fill`, `auto-fit`), `grid-auto-rows/columns/flow`, `grid-column`, `grid-row`, `justify-items`, `justify-self`, `place-items` and `place-self`.
- Added: `<select>` and `<option>`, a dropdown with one choice for mouse, keyboard and gamepad. `:open`, `::picker(select)` and `::picker-icon` style it.
- Added: `page.AddList` keeps rows in step with game data by key; focus, edited text and scroll position survive an update.
- Added: `page.AddVirtualList` builds only the rows near the visible part, for lists of thousands of items with equal row heights.
- Added: messages LIST001 to LIST004 for repeated keys and virtual lists that cannot work.
- Added: drag and drop with `draggable="true"`, the browser's drag events, and `:dragging`, `:drag-over` and `:drag-image`.
- Added: keyboard and gamepad dragging (G or gamepad X); `UiPage.Grab`, `CancelDrag`, `DraggedElement`; `IHtmlUiInputSource.GrabPressed`.
- Added: the `pointermove` event; `pointerenter` and `pointerleave` now carry a position.
- Added: `border-image` (source, slice, width, outset, repeat and shorthand) draws one picture or gradient as a 9-slice frame around a box of any size.
- Added: `text-shadow` draws its blur, so text can glow, and it can be animated.
- Added: `grab` and `drag:` steps for `htmlui render --input`, and the examples `inventory-grid.html`, `drag-inventory.html`, `select.html` and `panel-frames.html`.
- Added: `MemoryResourceLoader` — pages already in memory (downloaded bundles, packed archives, Android and web) with the same path rules as files, so no hand-written loader is needed.
- Changed: `opacity` fades a box and its children as one picture; overlapping children no longer show through each other.
- Changed: `overflow: hidden` and `auto` no longer cut the border, shadow and outline of the box itself. Text fields, checkboxes and scrolling panels now show them, so existing pages can look different.
- Changed: `border` now also resets `border-image`, as in browsers.
- Changed: up and down go through all rows of an `AddList` or `AddVirtualList` list before they leave it.
- Fixed: an absolutely positioned box kept its old alignment after its parent stopped being a flex container.
- Fixed: arrow keys work from a focused element with `tabindex="-1"`.
- Fixed: `RadioGroup.cs` shipped without its `.meta` file, so Unity ignored the public `RadioGroup` class in package installs.
- Fixed: `text-shadow` with a `var()` value always warned CSS014 "only partly drawn". Drawing limits are now checked after substitution, once per declaration.
- Fixed: an empty `url()` resolved to the page itself and was read as an image (LOAD002 "only PNG and JPEG images work: <page>.html"). Empty addresses stay empty and are refused as invalid values; a text or HTML file read as an image now says so.
- Fixed: `htmlui check` said nothing about CSS mistakes (CSS010 and later) unless a state flag such as `--class` was given.
- CLI: without `--root`, a page under a `ui` folder now resolves against that folder, so `check` and `render` work on the StreamingAssets/ui layout (pages in subfolders sharing `../shared` files) with no flag.
- Docs: the guide, the README and the documentation site are rewritten around the new features, with live demos for the grid, dropdowns, lists, picture frames and drag and drop.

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
