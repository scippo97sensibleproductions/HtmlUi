# Changelog

This file lists what each version of HtmlUi contains.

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
