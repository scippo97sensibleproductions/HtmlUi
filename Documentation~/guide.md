# HtmlUi guide

This guide is for a developer who wants to add a screen to a Unity game and has not used HtmlUi before. After this guide, you can write a page, check it, and connect its controls to C# code.

The engine is described in `architecture.md`. Every CSS property is described in `css-reference.md`.

A *page* is an HTML file. A *screen* is what the player sees. An *element* is one part of a page, such as a button or a heading. A *message* is a diagnostic that HtmlUi writes when something is wrong. *HtmlUi* is the library that shows the page. *The Editor* is the Unity Editor.

HtmlUi shows ordinary HTML and CSS files as native Unity UI. No browser or JavaScript runs inside the game. **HTML says what is on the screen, CSS says how it looks and moves, C# says what happens.** A page also opens in a normal browser and looks the same there.

## 1. Follow the work loop

Start from an empty folder. A page is one HTML file and, if you want, one or more CSS files.

1. Write `StreamingAssets/ui/<name>.html` and, if you use them, the `.css` files.
2. Check the page: `Tools~/htmlui.ps1 check <file>`.
3. Fix every message. Each message says what to write instead.
4. Look at the page: `Tools~/htmlui.ps1 render <file> -o out.png`, or open the file in a browser.
5. Write the C# controller. See section 7.
6. Press Play. While the game runs in the Editor, saving a file reloads the page.

The page is correct when `check` prints nothing and the rendered image shows the screen you expect.

**You should see:** `check` prints nothing (step 2). The render (step 4) shows every element at its intended size and place. Press Play (step 6) and the same screen appears in the game, driven by the mouse, keyboard and gamepad with no extra code.

Two habits prevent most first-day confusion:

| Wrong (reported, ignored) | Right |
|---|---|
| `<script>...</script>` or `onclick="Resume()"` — HtmlUi reports HTML006/HTML007 and throws the script away | `page.Get("resume").OnClick(...)` in C# (section 7). CSS never carries behaviour; a `<div>` click handler cannot take focus, so keyboard and gamepad players can never reach it |
| Positions computed in C# (`transform.position = ...`) or sizes picked per resolution | Sizes in the page at 1920x1080 px; the engine scales to the real screen. Anchor corners with `position: absolute` and `right`/`bottom`/`left`/`top` |

If nothing shows at all, stop here: the console (or `check`) names the missing path, and the parent box usually has no height — set `height: 100vh` on `body` (section 10).

## 2. Build a complete screen

This section shows a working pause menu. Use it as the pattern for your first screen.

Save this page as `StreamingAssets/ui/pause.html`:

```html
<!doctype html>
<html lang="en">
<head>
<title>Pause</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  :root { --accent: #ffb000; }
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center; background: rgba(0, 0, 0, .7); color: #fff; font: 32px sans-serif; }
  .menu { display: flex; flex-direction: column; gap: 16px; width: 480px; }
  h1 { margin: 0 0 24px; font-size: 72px; }
  button { height: 80px; padding: 0 32px; border: 0; background: #222; color: #fff; font: inherit; text-align: left; transition: transform .12s; }
  button:focus { background: var(--accent); color: #000; transform: translateX(16px); }
</style>
</head>
<body data-focus-on-hover data-cancel="resume">
  <div class="menu">
    <h1 id="title">Paused</h1>
    <button id="resume" autofocus>Resume</button>
    <button id="quit">Quit</button>
  </div>
</body>
</html>
```

Put the controller `PauseScreen.cs` on the same GameObject as an `HtmlUiView` whose Page is `pause.html`. It connects the page elements to C# actions:

```csharp
using HtmlUi.Engine;
using HtmlUi.Unity;
using UnityEngine;

[RequireComponent(typeof(HtmlUiView))]
public sealed class PauseScreen : MonoBehaviour
{
    private HtmlUiView view;

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.Loaded += OnLoaded;
    }

    // Runs after the first load and after every reload: the page is new, so connect everything again here.
    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;
        page.Get("resume").OnClick(() => view.Visible = false);
        page.Get("quit").OnClick(Application.Quit);
    }
}
```

You can also put the CSS in its own file next to the page. Add this element to the `<head>`: `<link rel="stylesheet" href="pause.css">`. Several CSS files can work together. Several pages can share one CSS file.

Mouse, touch, keyboard, and gamepad work without further code. Keyboard input includes arrows, WASD, Enter, Space, and Escape.

To hide a page but keep it loaded, set `view.Visible = false`. Use this for menus that open and close. To unload the page, set `view.enabled = false`. When you enable the view again, HtmlUi loads the page again and raises `Loaded`.

**Build it, step by step:**

1. Save the page above as `StreamingAssets/ui/pause.html`. The viewport line (`width=1920, height=1080`) fixes the design size; without it the default is also 1920x1080.
2. Add an `HtmlUiView` component to a GameObject in the scene and set its `Page` to `pause.html`.
3. Put `PauseScreen.cs` on the same GameObject. `Awake` subscribes once: `view.Loaded += OnLoaded`.
4. Wire every control inside `OnLoaded` — Resume hides the page, Quit calls `Application.Quit`.
5. Run `htmlui.ps1 check pause.html`, then `render pause.html -o out.png`.
6. Press Play. Arrows/WASD/stick move focus, Enter/Space and gamepad A activate, Escape clicks Resume through `data-cancel`.

**You should see:** the amber block on `Resume` at load (`autofocus`); arrows move it; Escape hides the menu with the page still loaded. Reconnecting in `Loaded` is what makes this survive hot reload — every reload builds a new page, so handlers wired in `Awake` alone vanish (section 10: "C# has no effect after saving a file").

**Wrong vs right — hide vs unload:**

| Wrong | Right |
|---|---|
| `view.enabled = false` to "close" a menu: the page unloads, and re-enabling reloads it and re-raises `Loaded` | `view.Visible = false` to hide a menu that opens and closes; the page stays loaded and `Loaded` does not fire |

**Wrong vs right — external CSS:**

| Wrong | Right |
|---|---|
| `<link rel="stylesheet" href="pause.css" media="screen">` — the `media` attribute reports LOAD004 | Put `@media` inside the stylesheet (section 8). Several CSS files can work together, and several pages can share one file |

## 3. Apply the rules

Follow these rules for every page:

| Do | Do not |
|---|---|
| start with `<!doctype html>`, a `<title>` and the viewport line of section 2 | leave out the viewport line and guess sizes |
| design for 1920x1080 in `px`; the page is scaled to the real screen | write different sizes per resolution |
| lay out with `display: flex` and `gap` | use `float`, `grid`, tables, `position: sticky` |
| anchor HUD parts with `position: absolute` and `right`/`bottom`/`left`/`top` | calculate positions in C# |
| use `button`, `input`, `a href` for everything that reacts | put click handlers on a `div` (it cannot get the focus) |
| style `:focus` as clearly as `:hover` | forget the gamepad: without `:focus` its user is blind |
| give elements an `id` for C#, a `class` for CSS | style by `id` or search by tag |
| change looks by switching a class or attribute from C# | build styles from strings in C# |
| animate `transform`, `opacity` and colours | animate `width`, `left`, `margin` (layout runs every frame) |
| define colours and sizes once as variables on `:root` | repeat the same colour in many rules |
| write behaviour in C# | write `<script>` or `onclick=""` (reported and ignored) |

## 4. Copy a recipe

Each recipe below is a complete pattern. Copy the page first. Then add the C# code that uses it.

### Build a HUD in the corners

To show speed and health during play, put elements in the corners of the screen:

```html
<!doctype html>
<html lang="en">
<head>
<title>HUD</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; color: #fff; font: 28px sans-serif; pointer-events: none; }
  .corner { position: absolute; padding: 16px 24px; background: rgba(0, 0, 0, .5); }
  .speed { right: 40px; bottom: 40px; font-size: 64px; }
  .health { left: 40px; bottom: 40px; width: 360px; }
  progress { width: 100%; height: 20px; margin: 8px 0 0; background: rgba(255, 255, 255, .2); }
  progress::before { background: #46d369; }
  .health.low progress::before { background: #ff4040; }
  .health.low { animation: warn .5s infinite alternate; }
  @keyframes warn { to { background: rgba(120, 0, 0, .7); } }
</style>
</head>
<body>
  <div class="corner speed"><span id="speed">0</span> km/h</div>
  <div id="health" class="corner health">Health<br><progress id="health-bar" value="1"></progress></div>
</body>
</html>
```

Update the values from C#:

```csharp
page.Get("speed").TextContent = speed.ToString();
page.Get("health-bar").SetAttribute("value", health.ToString(CultureInfo.InvariantCulture)); // 0..1
page.Get("health").ClassList.Set("low", health < 0.25f);
```

Setting the same text, class, or attribute again costs nothing. Changing a text causes a new layout. Round numbers before you show them.

**Build it, step by step:**

1. Give `body` `pointer-events: none` so clicks and pad presses fall through to the game everywhere except the cards themselves.
2. Pin each card with `position: absolute` to its corner (`right: 40px; bottom: 40px` for speed, `left: 40px; bottom: 40px` for health). Need a parent with `position: relative` only when the anchor must be that parent, not the screen.
3. Paint the bar with `progress::before`; the track is the element's own background. Style `.health.low progress::before` for the low state.
4. From C#, update by `id`: `TextContent` for the number, the `value` attribute (0-1) for the bar, `ClassList.Set("low", ...)` for the state.
5. Drive it with arrows alone. A HUD control that needs focus must be a real `button`/`input`; a passive readout needs none.

**You should see:** health under 25% flips the `.low` class, the bar turns red and the warning animation runs; clicks reach the game everywhere except directly on a card.

**Wrong vs right — sizing a HUD value:**

| Wrong | Right |
|---|---|
| `page.Get("health-bar").SetAttribute("width", "200")` or a per-frame pixel read | `SetAttribute("value", health.ToString(CultureInfo.InvariantCulture))` with 0-1; `::before` paints it. Never measure pixels to work out a bar |

### Build a dialog that needs no code

A dialog can open and close from its buttons without C# code:

```html
<!doctype html>
<html lang="en">
<head>
<title>Dialog</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; font: 32px sans-serif; }
  dialog { position: fixed; inset: 0; width: 100%; height: 100%; margin: 0; padding: 0; border: 0; max-width: none; max-height: none; background: rgba(0, 0, 0, .8); color: #fff; }
  .box { position: absolute; left: 50%; top: 50%; width: 800px; padding: 48px; transform: translate(-50%, -50%); background: #222; }
  dialog[open] .box { animation: pop .15s ease-out; }
  @keyframes pop { from { opacity: 0; transform: translate(-50%, -40%); } }
</style>
</head>
<body>
  <button commandfor="sure" command="show-modal">Quit</button>
  <dialog id="sure" data-cancel="stay">
    <div class="box">
      <p>Really quit?</p>
      <button id="stay" commandfor="sure" command="close" autofocus>Stay</button>
      <button id="leave">Quit</button>
    </div>
  </dialog>
</body>
</html>
```

An open dialog blocks everything behind it. It gets the focus. It gives the focus back when it closes.

From C#, set or remove its `open` attribute: `page.Get("sure").SetAttribute("open", "")`. Do this when C# must fill in the dialog first. For example, C# can insert the name of the thing to buy.

A button can have both `command="close"` and an `OnClick`. Both actions happen. Escape clicks the button that `data-cancel` names. Its `OnClick` runs too.

**Build it, step by step:**

1. Put the trigger and the dialog in the same page. Give the dialog an `id` (`sure`).
2. On the trigger set `commandfor="sure"` and `command="show-modal"`. No C# runs.
3. Put `autofocus` on the safe action (`stay`) and `command="close"` on the button that closes it. Point the dialog's `data-cancel` at that same button.
4. Size the open dialog to the viewport (`position: fixed; inset: 0; width: 100%; height: 100%; margin: 0; border: 0; max-width: none; max-height: none`) and centre `.box` with `left: 50%; top: 50%; transform: translate(-50%, -50%)`.
5. Connect only destructive or data-bearing actions in C# (`leave` → `Application.Quit`). To fill the dialog from code first, set its `open` attribute from C#: `page.Get("sure").SetAttribute("open", "")`.

**You should see:** the dialog opens over everything, focus lands on Stay, everything behind it is inert, and Escape clicks Stay. When it closes, focus returns to the Quit trigger.

**Wrong vs right — opening from C#:**

| Wrong | Right |
|---|---|
| `page.Get("sure").Hidden = false` — `hidden` is not the dialog open state | `SetAttribute("open", "")` / `RemoveAttribute("open")` — the `open` attribute drives modal scope, focus trap and Escape handling |

### Build tabs that need no code

Each tab is a radio button inside its label. The selector `:has(:checked)` finds the chosen tab.

```html
<!doctype html>
<html lang="en">
<head>
<title>Tabs</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; padding: 60px; display: flex; flex-direction: column; gap: 24px; color: #fff; background: #112; font: 28px sans-serif; }
  .tabs { display: flex; gap: 12px; }
  .tab { position: relative; padding: 16px 40px; background: #334; }
  .tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0; border: 0; border-radius: 0; background: none; }
  .tab input::before { content: none; }
  .tab:has(:checked) { background: #ffb000; color: #000; }
  .tab:focus-within { box-shadow: 0 0 0 4px #fff; }
  .panel { flex: 1; min-height: 0; overflow-y: auto; }
  body:not(:has(#tab-video:checked)) #video { display: none; }
  body:not(:has(#tab-audio:checked)) #audio { display: none; }
</style>
</head>
<body>
  <div class="tabs">
    <label class="tab"><input type="radio" name="tab" id="tab-video" checked autofocus>Video</label>
    <label class="tab"><input type="radio" name="tab" id="tab-audio">Audio</label>
  </div>
  <div class="panel" id="video">Everything about the picture</div>
  <div class="panel" id="audio">Everything about the sound</div>
</body>
</html>
```

The input covers its label and has no look of its own. The round button is not shown, but the focus still works.

Left and right move the focus. Enter chooses. For C#, a radio button sends a `change` event.

Use `flex: 1; min-height: 0; overflow-y: auto` when a list must fill the rest of the screen and scroll inside it.

**Build it, step by step:**

1. Put one `label.tab` per tab, each holding a radio `input` with the same `name` (`tab`) and a distinct `id` (`tab-video`, `tab-audio`). Give the first radio `checked` and `autofocus`.
2. Stretch the input invisibly over its label (`.tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0; border: 0; border-radius: 0; background: none; }`) and hide its own chrome (`.tab input::before { content: none; }`). The label needs `position: relative`.
3. Paint the chosen tab with `.tab:has(:checked) { background: #ffb000; color: #000; }` and show focus with `.tab:focus-within { box-shadow: 0 0 0 4px #fff; }`.
4. Show exactly one panel: `body:not(:has(#tab-video:checked)) #video { display: none; }` and the same for each other tab. Panels that scroll use `.panel { flex: 1; min-height: 0; overflow-y: auto; }`.
5. Left/right move focus between tabs, Enter chooses. No C# is required; when C# must react, the radio sends a `change` event.

**You should see:** clicking a tab (or arrow + Enter) paints it amber, hides every other panel, and the white focus ring stays on the label. Radios scope to their form in both the engine and the CLI preview, so name groups per form.

**Wrong vs right — the invisible radio:**

| Wrong | Right |
|---|---|
| `.tab input { display: none; }` to hide the round button — the control leaves the focus order and the pad cannot reach the tab | Keep the input in layout, stretched over the label with `background: none` and `::before { content: none }`. Invisible, but still focusable |

### Build settings controls: slider, checkbox, and text

Start your settings screen from this slider, checkbox and text field:

```html
<!doctype html>
<html lang="en">
<head>
<title>Settings</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; padding: 80px; color: #fff; background: #112; font: 28px sans-serif; }
  .row { display: flex; align-items: center; width: 900px; height: 72px; }
  .row:focus-within { background: rgba(255, 255, 255, .1); }
  .row label { flex: 1; }
  input[type=range] { width: 400px; height: 12px; background: #445; }
  input[type=range]::before { background: #ffb000; }
  input[type=range]::after { width: 24px; height: 24px; margin-top: -12px; left: calc(var(--value) * (100% - 24px)); background: #fff; }
  input[type=checkbox] { width: 36px; height: 36px; border: 4px solid #fff; background: transparent; }
  input[type=checkbox]:checked { background: #ffb000; }
  .text { width: 400px; height: 48px; padding: 0 12px; font: inherit; }
  .text:placeholder-shown { color: #888; }
</style>
</head>
<body>
  <div class="row"><label for="volume">Volume</label><input id="volume" type="range" min="0" max="100" value="80"></div>
  <div class="row"><label for="shake">Camera shake</label><input id="shake" type="checkbox" checked></div>
  <div class="row"><label for="name">Name</label><input id="name" class="text" maxlength="20" placeholder="Your name"></div>
</body>
</html>
```

To react while a slider moves and when a value is finished, read the controls from C#:

```csharp
var volume = page.Get("volume");
volume.AddEventListener("input", _ => SetVolume(RangeValue.Of(volume).Fraction));   // while it moves
volume.AddEventListener("change", _ => Save());                                      // when it is released
page.Get("shake").AddEventListener("change", e => SetShake(e.Target.HasAttribute("checked")));
page.Get("name").AddEventListener("change", e => SetName(e.Target.GetAttribute("value")));
```

For a slider or a `<progress>` element, `::before` is its filled part. For a slider, `::after` is the thumb. `var(--value)` is the position from 0 to 1. You can use it in any rule for that element.

`RangeValue`, with `using HtmlUi.Dom;`, reads a slider. `Fraction` is 0 to 1. `Value` is the number between `min` and `max`. Both are `double`.

For an amount from 1 to 99, write `<input type="range" min="1" max="99" step="1" value="1">`. In C#, read the amount with `int amount = (int)RangeValue.Of(slider).Value;`.

**Build it, step by step:**

1. Give the control an `id` (for C#) and a `label` with `for=` that id. Clicking the label forwards a real click to the control.
2. Skin it: track on the element, fill on `::before`, thumb on `::after`. Position the thumb with `left: calc(var(--value) * (100% - 24px))` — `var(--value)` is 0-1, set by the engine from `value`. Subtract the thumb width so it never overflows the track.
3. Subscribe in `Loaded`: `input` for live preview (while the slider moves, while text is typed), `change` for commit (released, blurred, Enter).
4. Read the position with `RangeValue.Of(el).Fraction` (0-1) or `.Value` (min-max `double`). For a checkbox read `HasAttribute("checked")` on `change`; for text read `GetAttribute("value")`.

**You should see:** dragging previews continuously through `input`; releasing fires `change` exactly once and saves. If you swap the two events, settings apply while the player still drags — that is the bug this order prevents.

**Wrong vs right — reading a slider:**

| Wrong | Right |
|---|---|
| Measuring the thumb's pixel position in C# to work out the value | `RangeValue.Of(slider).Fraction` / `.Value`. The engine owns the mapping; pixels are a paint detail |

### Fill a list from C#

When C# must build a list while the game runs, give the page an empty list and a template for one row:

```html
<!doctype html>
<html lang="en">
<head>
<title>Players</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; color: #fff; background: #112; font: 28px sans-serif; }
  #players { width: 600px; height: 400px; overflow-y: auto; }
  .player { display: flex; justify-content: space-between; padding: 12px 20px; }
  .player:nth-child(odd) { background: rgba(255, 255, 255, .06); }
  .player.ready .state { color: #46d369; }
</style>
</head>
<body>
  <div id="players"></div>
  <template id="player">
    <div class="player"><span class="name">Name</span><span class="state">Waiting</span></div>
  </template>
</body>
</html>
```

Then clear the list and add one row for each player:

```csharp
var list = page.Get("players");
list.InnerHtml = "";
foreach (var player in players)
{
    var row = page.AddFromTemplate("player", list);
    row.QuerySelector(".name").TextContent = player.Name;   // using HtmlUi.Css;
    row.ClassList.Set("ready", player.IsReady);
}
```

`AddFromTemplate` returns the new `Element`. A button in the template gets its action in the same way: `row.QuerySelector("button").OnClick(() => Buy(item));`. Find such parts by class. An `id` can exist only once in a page.

**Warning:** Always put text from players into `TextContent`. Never put it into `InnerHtml`.

**Build it, step by step:**

1. Put an empty container with an `id` (`players`) and one `<template>` holding a single row. The row's parts are found by class (`.name`, `.state`) — an `id` can occur only once in a page, so cloned rows must not carry ids.
2. In `Loaded`, clear the container (`InnerHtml = ""`), then call `AddFromTemplate("player", list)` once per item. It returns the new row `Element`.
3. Fill each row through `QuerySelector` on the row: `TextContent` for player text, `ClassList.Set` for state (`.ready`). Set the same value again freely — unchanged sets cost nothing.
4. Wire a button in the row the same way as a static one: `row.QuerySelector("button").OnClick(() => Buy(item));` — each row acts on its own item only.

**You should see:** the list rebuilds after a hot reload, each row shows its own values, and a row button never touches its neighbours.

**Wrong vs right — player text:**

| Wrong | Right |
|---|---|
| `row.QuerySelector(".name").InnerHtml = player.Name;` — `InnerHtml` parses markup, so player text can inject structure into your page | `TextContent = player.Name`. Plain text only; the one safe sink for player-supplied strings |

### Show pictures and video

`<img src="car.png">` and `background-image: url(car.png)` load files next to the page. For a Texture, RenderTexture, or video from the game, register it first. Then use its name in the page.

Register the texture from C#:

```csharp
view.RegisterTexture("minimap", renderTexture, everyFrame: true);   // then <img src="runtime:minimap">
```

**Build it, step by step:**

1. Ship the picture next to the page (PNG or JPEG, pixel-capped, IHDR-checked) and refer to it page-relative: `<img src="car.png">` or `background-image: url(car.png)`. Paths starting with `/` resolve from the `ui` folder; any colon in a page-relative path is refused (schemes and alternate data streams), the `runtime:` scheme excepted.
2. For live art, register it once: `view.RegisterTexture("minimap", renderTexture, everyFrame: true)`. A video registers its `VideoPlayer` texture the same way; frames follow the player.
3. Use the name in the page: `<img src="runtime:minimap">` or `background-image: url(runtime:minimap)`.
4. Size it once (`background-size: cover; background-position: center; background-repeat: no-repeat;`) and run `check`. A remote picture reports LOAD003 — ship the file instead.

**You should see:** the shipped art inside the button you skinned (section 4, settings), and a minimap or video frame that updates without a page reload. Moving a gradient background changes UVs only — it never rebakes; resizing the box does.

**Wrong vs right — texture sources:**

| Wrong | Right |
|---|---|
| `url(https://example.com/button.png)` — reported LOAD003, never fetched | A file next to the page, or `runtime:name` registered from C#. The only non-file source is the one you registered yourself |

### Use a font

To make the page look the same on every computer, load a font file:

```css
@font-face { font-family: "Race"; src: url(fonts/race.ttf); }
body { font-family: "Race", sans-serif; }
```

TrueType files work (`.ttf`). Without a font file, HtmlUi uses fonts installed on the player's computer. Those fonts differ between computers. Ship your fonts with the game.

**Build it, step by step:**

1. Ship a `.ttf` file next to the page (for example `fonts/race.ttf`) and declare it: `@font-face { font-family: "Race"; src: url(fonts/race.ttf); }`.
2. Use it like any family, with a fallback: `body { font-family: "Race", sans-serif; }`. Ship a bold face under the same family with `font-weight: bold` when you need one.
3. Run `check`. A damaged file reports TEXT002 (letters or spacing missing); system font reads are size-capped.

**You should see:** the same glyphs on every machine. Fonts also move layout — a wider loaded font fits fewer words per line — so render the longest texts and confirm wrap and fit.

**Wrong vs right — fonts:**

| Wrong | Right |
|---|---|
| Relying on the player's installed fonts for a shipped layout | `@font-face` with a font file shipped next to the page. One font, every machine |

### Translate a page into several languages

Write the page in one language. A translation file has one text per line. Its first line names the language:

```
# Italiano
PLAY = GIOCA
{0} players = {0} giocatori
```

To change the language of the view, load a translation table:

```csharp
view.Translation = TranslationTable.Parse(File.ReadAllText(file));   // null: the texts as they are in the page
```

Setting `Translation` loads the page again and raises `Loaded`. It changes texts, `placeholder`, `title`, and `alt`. It also changes texts inside templates. A text without a translation stays as it is.

Put `data-keep-text` on elements that must not change. Names are one example. An element inside a sentence splits the sentence into several texts. For texts that you set from C#, you must call `table.Translate("PLAY")` yourself.

The command `htmlui.ps1 texts <folder> -o it.txt --code <C# folder>` collects the texts of all pages. It also collects texts in `T("...")` and `N("...")` calls. It keeps translations that are already in the file.

The command `htmlui.ps1 render <page.html> --language it.txt` shows whether the longer translated texts fit.

**Build it, step by step:**

1. Write the page in one language. Mark proper names that must not change with `data-keep-text`. An element inside a sentence splits the sentence into several texts — expect that when you translate.
2. Collect the texts: `htmlui.ps1 texts <folder> -o it.txt --code <C# folder>`. It gathers page texts plus `T("...")` / `N("...")` literals from C#, and keeps translations already in the file across re-runs.
3. Translate the file: first line names the language (`# Italiano`), then one `"source = translation"` per line, `{0}` placeholders preserved.
4. Load it: `view.Translation = TranslationTable.Parse(File.ReadAllText(file));`. This reloads the page and raises `Loaded` (reconnect everything there); it also translates `placeholder`, `title`, `alt` and texts inside templates. For texts you set from C#, call `table.Translate("...")` yourself. Setting `Translation = null` restores the page texts.
5. Check the fit: `htmlui.ps1 render <page.html> --language it.txt` — longer texts are where layouts break. A text without a translation stays as written.

**You should see:** every page text swapped (including templates), names untouched, and no overflow in the longest language.

**Wrong vs right — translated strings set from C#:**

| Wrong | Right |
|---|---|
| `e.TextContent = "PLAY";` after loading a translation — C# strings are your responsibility | `e.TextContent = table.Translate("PLAY");` — the table is the only thing that knows the current language |

## 5. Animate elements

Choose the animation type that matches the change you want:

- Change of state: put `transition: transform .15s ease-out;` on the element. Then use a different value under `:focus`, a class, or an attribute.
- Movement that runs by itself: use `@keyframes` and `animation: name 2s linear infinite;`.
- Plays once when something appears: put the animation on the class or on `[open]` that makes it appear. To play it again, remove the class. Add it again after the next frame.
- A row of things one after the other: use the same animation for each element. Set a different `animation-delay` for each `:nth-child()`.
- Stepped movement: use `steps(4)` as the timing function.

Animating `transform`, `opacity`, colours, and `background-position` is cheap. Anything that changes a size makes the page do its layout every frame. Resizing a box with a gradient paints that gradient again.

**Build it, step by step (transition):**

1. Put the `transition` on the base rule: `transition: transform .15s ease-out, background-color .15s;`.
2. Change only paint properties in the state rule: `button:focus { transform: translateX(16px); background-color: #ffb000; }`.
3. Verify outside Unity: `render --time 0.1` and `--time 0.3` show the halfway and finished states.

**You should see:** focus settles in about 150 ms with no layout jump. Reversing the state takes the full duration again — a documented browser difference, not a shortcut.

**Build it, step by step (keyframes):**

1. Declare the keyframes once: `@keyframes warn { to { background: rgba(120, 0, 0, .7); } }`.
2. Put the animation on the class that shows the state: `.health.low { animation: warn .5s infinite alternate; }`.
3. For a row, reuse one animation and delay each child: `.row > *:nth-child(1) { animation-delay: 0s; }`, `2 → .12s`, `3 → .24s`.
4. To play an appear-once animation again, remove the class, wait one update frame, then add it back — you removed and recreated its start condition.

**You should see:** the warning pulses while `.low` is present; the row pops one tile after another; replaying restarts from `from`.

**Wrong vs right — what may animate:**

| Wrong | Right |
|---|---|
| `transition: width .3s;` or animating `left`/`margin` — layout runs every frame; resizing a gradient box also rebakes it | Animate `transform` (prefer `scale`/`translate` over resizing), `opacity`, colour, `background-position` (UVs move, no rebake). One exception: a transform that appears or disappears still re-places absolute/fixed descendants, because it creates their containing block |

When an animation and a transition target one property, the animation wins. Keyframes can animate custom properties such as `--x`; properties that reference the variable follow it. Wrap non-essential motion in `@media (prefers-reduced-motion: reduce)`, or set `page.ReducedMotion = true` from C# for the same environment without the media query. Keep motion functional: 150-200 ms with ease timing, no bounce, spring or elastic.

## 6. Handle input and focus

The *focus* is the element that keyboard and gamepad input goes to. The table below lists the attributes that control focus and activation.

| Write | Effect |
|---|---|
| `autofocus` | has the focus when the page or dialog opens |
| `data-focus-on-hover` on `<body>` or a `<dialog>` | the mouse moves the focus, so there is only one highlight. Leave it out when the focus itself chooses something, and style `:hover` instead |
| `data-nav-up="id"`, `-down`, `-left`, `-right` | where the focus goes in that direction; `none` for nowhere. Without it the nearest control is chosen |
| `data-cancel="id"` on `<body>` or `<dialog>` | Escape or gamepad B clicks that button |
| `commandfor="id" command="show-modal"` or `"close"` on a button | opens or closes a dialog |
| `<form>` around a text field and a button | Enter in the field clicks the button; other buttons in it need `type="button"` |
| `disabled` | no clicks, no focus |
| `hidden` | not there at all |
| `tabindex="0"` | makes any element focusable; `-1`: only by a click or from C#, not by arrows or Tab |
| `<label for="id">` | a click on it goes to that control |

Arrows and the stick move the focus to the nearest control. Tab and Shift+Tab move through controls in the order of the page.

All events use `AddEventListener(name, e => ...)`. The table below lists each event and when it happens:

| Event | When |
|---|---|
| `click` | pointer, Enter or gamepad A on a control |
| `input` | the value of a control changes; while a slider moves or somebody types |
| `change` | the change is finished: slider released, text field left or Enter pressed |
| `focus`, `blur` | the element gets or loses the focus (they do not bubble) |
| `cancel` | Escape or gamepad B, on the open dialog or `<body>` |
| `close` | a dialog was closed |
| `scroll` | a box was scrolled |
| `pointerdown`, `pointerup`, `pointerenter`, `pointerleave` | raw pointer |

Call `e.PreventDefault()` to stop what the page would do next. Call `e.StopPropagation()` to keep the event from the parents.

While a text field is being edited, letters and left/right belong to that field. `page.EditedField` is not null then. Ignore your own game keys while it is not null.

**Build it, step by step (make a control pad-proof):**

1. Use a real `button`, `input` or `a href`. A click handler on a `div` cannot take focus, so keyboard and gamepad players cannot reach it.
2. Style `:focus` as clearly as `:hover` — a background change, a `scale`/`translate` transform, or an outline. Pick one highlight model (next paragraph) and do not mix them.
3. Put one `autofocus` where the player should land; add `data-nav-*` only where the nearest-control guess is wrong. Escape/B should land where a player expects (`data-cancel`).
4. Check every stop with arrows alone, then run `render --input "right submit"` outside Unity.

**You should see:** every control reachable by arrows/WASD/stick, the focused one always visible, and Escape doing the expected thing. The engine only considers controls that are visible, enabled and inside the modal scope; detached, disabled, hidden or covered elements cannot take focus.

**Pick one highlight model:**

| Model | Write | Do not |
|---|---|---|
| Focus follows mouse (the HtmlUi demo model) | `data-focus-on-hover` on `body` or the `dialog`; style `:focus` strongly | Also style `:hover` differently — the player sees two highlights at once. Nothing should look focused before focus lands there |
| Separate hover (web-style, opt-in) | Style `:hover` for the mouse, `:focus-visible` for keyboard/gamepad; leave out `data-focus-on-hover` | Painting `:focus` like `:hover` on top of it — two highlights again |

**Wrong vs right — game keys while typing:**

| Wrong | Right |
|---|---|
| `if (wasdPressed) MovePlayer();` unconditionally — WASD typed into a name field also walks the character | `if (page.EditedField == null && wasdPressed) MovePlayer();` — held keys also cannot yank focus out of a text field (0.1.2) |

`input` previews, `change` commits: `input` fires while a slider moves or text is typed (live previews, meters); `change` fires when the value is finished — slider released, field blurred, Enter pressed (apply, save, submit). If you swap the two, settings apply while the player still drags.

## 7. Use the C# reference

Look up the exact member names of a view or a page here:

```csharp
using HtmlUi.Css;                     // QuerySelector, QuerySelectorAll, SetStyle
using HtmlUi.Dom;                     // Element, OnClick, RangeValue
using HtmlUi.Engine;                  // UiPage, Get, AddFromTemplate
using HtmlUi.Unity;                   // HtmlUiView

view.Page = "shop.html";              // show another page
view.SortingOrder = 10;               // higher is in front
view.Visible = false;                 // off the screen but still loaded: for menus that open over the game
view.Translation = table;             // another language, see "Several languages"
view.InputEnabled = false;            // visible, but does not react (another view is in front)
view.InputSource = mySource;          // your own IHtmlUiInputSource instead of the raw devices
view.Services = new HtmlUiServices { Keyboard = myKeyboard };  // also Loader, Fonts, Clipboard; the page starts again in the next frame
view.Loaded += loaded => { };         // after every load and reload
UiPage page = view.Current;           // null before the first load

Element e = page.Get("id");           // throws and suggests the right id when it is missing
page.Document.GetElementById("id");   // null when it is missing
page.Document.QuerySelectorAll(".x"); // any CSS selector
e.QuerySelector(".x");                // the first match inside e, or null
e.GetAttribute("value");              // text of an attribute, or null
Element row = page.AddFromTemplate("row", list);  // copy of a <template>, added to the end of list
page.Get("sure").SetAttribute("open", "");        // opens a dialog; RemoveAttribute("open") closes it
e.TextContent = "text";
e.ClassList.Add("x"); e.ClassList.Remove("x"); e.ClassList.Set("x", condition);
e.SetAttribute("disabled", ""); e.RemoveAttribute("disabled"); e.ToggleAttribute("disabled", condition);
e.Hidden = true;
e.SetStyle("--progress", "0.4");      // one inline style; best for a variable that the CSS uses
e.OnClick(() => { }); e.AddEventListener("change", ev => { });
page.Focus(e);
page.FocusChanged += element => { };  // for a sound
page.HoverChanged += element => { };  // the mouse came over a control, or null; for a sound
page.Activated += element => { };     // any control was clicked, for a sound
page.ReducedMotion = true;            // @media (prefers-reduced-motion: reduce) applies
page.Cursor;                          // cursor property under the mouse, e.g. "pointer"; showing it is up to the game
page.IsDragging;                      // a slider, scrollbar or selection follows the mouse
```

Several views can be visible at once. The view with the higher `SortingOrder` is drawn in front. All visible views receive input. Set `InputEnabled = false` on views behind the front view to stop this.

On Android and the web, `StreamingAssets` are not files. For those platforms, your pages need your own `IResourceLoader`. The loader must already have the files in memory. Set it with `new HtmlUiServices { Loader = myLoader }`.

**Connect a screen, step by step:**

1. Declare the usings you need: `HtmlUi.Css` (QuerySelector, SetStyle), `HtmlUi.Dom` (Element, OnClick, RangeValue), `HtmlUi.Engine` (UiPage, Get, AddFromTemplate), `HtmlUi.Unity` (HtmlUiView).
2. Keep a reference to your `HtmlUiView`. Subscribe to `Loaded` once in `Awake`; connect every handler inside the handler. `Loaded` fires after the first load and after every reload and `Translation` change, because each time the page is new.
3. Reach elements by `id` with `page.Get("id")` — it throws and suggests the nearest id when missing. Use `GetElementById` (null when missing) only when absence is expected.
4. Change looks by class or attribute (`ClassList.Set`, `SetAttribute("open", "")`, `ToggleAttribute`), never by building a style string. Reserve `SetStyle` for one CSS variable the stylesheet reads (for example `--progress`). Setting the current value again is free.
5. Hook reactions with `OnClick` or `AddEventListener`. Call `PreventDefault()` inside any handler to stop the page's next action, `StopPropagation()` to keep it from parents.

**You should see:** clicks reach C# after every hot reload, sounds wired through `FocusChanged`/`HoverChanged`/`Activated` fire once, and a missing id fails loudly with a nearest-id suggestion instead of a silent no-op.

**Wrong vs right — wiring after a reload:**

| Wrong | Right |
|---|---|
| Handlers connected once in `Awake`/`Start` — after the first save the page is new and the old handlers point at a dead page | Everything connected inside `OnLoaded(HtmlUiView loaded)`. If "C# has no effect after saving" (section 10), this is why |

**Wrong vs right — finding an element:**

| Wrong | Right |
|---|---|
| `page.Document.QuerySelectorAll("button")[0]` — order-dependent and breaks when the page changes | `page.Get("resume")` by `id`; by class (`QuerySelector(".name")`) inside template rows, where ids cannot repeat |

## 8. Check which HTML and CSS you can use

**Tags:** `div span p h1-h6 a button img input label progress ul ol li section header footer main nav article aside strong b em i u s
small br hr dialog template`. Input types: `text` (default), `password`, `number`, `range`, `checkbox`, `radio`, `button`, `hidden`.

**Selectors:** tag, `.class`, `#id`, `[attribute]`, `a b`, `a > b`, `a + b`, `a ~ b`, `:hover :active :focus :focus-visible :focus-within
:checked :disabled :enabled :placeholder-shown :empty :first-child :last-child :nth-child() :not() :is() :has()` and more in
`css-reference.md`, `::before ::after`.

**Units:** `px % em rem vw vh vmin vmax`, `calc()`, `var()`.

**Not supported, and what to use instead:**

| Missing | Instead |
|---|---|
| `display: grid` | flex with `flex-wrap: wrap` and `gap` |
| `float`, `position: sticky` | flex; an own box outside the scrolling one |
| `filter`, `backdrop-filter`, `mix-blend-mode` | a half transparent background, a prepared picture |
| `mask-image` with a picture or several masks | one gradient, or a picture with transparent parts |
| `mask-image` on a background picture | a picture with transparent parts |
| elliptical or `%` corners in `border-radius` | px, or `999px` for a pill |
| blur of `text-shadow` | sharp shadows; several with different offsets |
| `clip-path` shapes other than `polygon()` / `none` (circle, inset, url) | `polygon()`; edges are not anti-aliased and `clip-path` does not animate |
| 3D transforms | `scale()`, `skew()` |
| `<select>`, `<textarea>`, `<table>`, `<svg>`, `<video>` | buttons in a dialog; one `input` per line; flex rows; a picture; `runtime:` texture |
| `::placeholder` | `:placeholder-shown` |
| JavaScript | C# |

**Differences from browsers:** `opacity` applies to each child. It does not apply to the group as one picture. Ligatures are not used. A transition that is reversed halfway takes its full time. Of several boxes with `overflow: hidden` inside each other, only the innermost one cuts with round corners.

**Check a property before you use it:**

1. Search the property name in `css-reference.md`. If it is not listed there, it is reported as CSS010 and has no effect — take the suggested replacement the message names.
2. Confirm your value fits the listed syntax. CSS011 means the value does not fit the property; the message lists what does.
3. Check the animatable flag. A property that is not animatable will not interpolate smoothly in a transition or keyframe; pick a paint-only property instead (section 5).
4. Run `htmlui.ps1 check`. `check` prints nothing when the declaration is accepted.

**You should see:** the property listed with syntax, initial value and example; `check` silent; the rendered control changing as described. Units are `px % em rem vw vh vmin vmax` plus `calc()` and `var()`.

**Wrong vs right — grid thinking:**

| Wrong | Right |
|---|---|
| `display: grid; grid-template-columns: 1fr 2fr;` — reported, no effect | `display: flex; flex-wrap: wrap; gap: 12px;` with children `flex: 1 1 200px;` — as many columns as fit, minimum 180-200px wide |

## 9. Fix messages by code

The `check` command prints these messages. Unity also writes them to the console. Find the code for your problem. Then apply the fix.

| Code | Meaning | Fix |
|---|---|---|
| HTML001 | end tag without start tag | remove it |
| HTML002 | element is not closed | add the end tag |
| HTML003 | `<div/>`: only void tags can be written like that | write `<div></div>` |
| HTML004 | tag unknown or not supported | section 8 |
| HTML005 | the same `id` twice | rename one; use a class for several |
| HTML006, HTML007 | script or `onclick` | C# |
| HTML008 | `for`, `commandfor`, `data-nav-*` or `data-cancel` names an `id` that does not exist | the message names the nearest one |
| HTML009 | a comment or a tag never ends, so the rest is missing | add `-->`, `>` or the closing quote |
| HTML010 | a listener for focus or hover changes the page every time it runs | change something only when it is different from before |
| CSS001 | the CSS cannot be read here | look for a missing `;`, `:` or `}` |
| CSS002, CSS004 | an at-rule that does not exist or is not supported | only `@media`, `@keyframes` and `@font-face` work |
| CSS003 | the selector is wrong or not supported | section 8 |
| CSS010 | the property does not exist or is not supported | take the suggested one |
| CSS011 | the value does not fit the property | the message lists what does |
| CSS012 | `var()` of a variable that is not defined | define it on `:root` or write a fallback |
| CSS013 | `animation` names no `@keyframes` | add it or fix the name |
| CSS014 | the value works only in part | the message says which part is not shown |
| LOAD001 | a page or stylesheet was not found | paths start at the page, or with `/` at the `ui` folder |
| LOAD002 | a font or picture cannot be read | fonts: `.ttf`; pictures: PNG and JPEG |
| LOAD003 | a stylesheet from the web | save the file next to the page |
| LOAD004 | `media` on `<link>` or `<style>` | `@media` inside the stylesheet |
| LOAD005 | the file is longer than 10 million characters | split it |
| TEXT001 | too many different letters and font sizes at once, so some are missing | fewer or smaller font sizes |
| TEXT002 | a font file is damaged, so letters or their spacing are missing | replace the file |

## 10. Fix a screen that looks wrong

Find what you see in the first column. The second column gives the reason and the fix.

| You see | Reason |
|---|---|
| nothing at all | path wrong (console says so), or a parent without height: set `height: 100vh` on `body` |
| `%` height has no effect | the parent has no fixed height |
| the element is somewhere else | `position: absolute` counts from the next parent that has a `position`: add `position: relative` to it |
| the element is a little too wide | padding and border come on top of `width`: use `* { box-sizing: border-box; }` |
| a gap around the page | `body { margin: 0; }` |
| a rule has no effect | a more specific one wins (`#id` beats `.class` beats tag); equal ones: the last wins |
| buttons look like in Windows 95 | reset them: `button { border: 0; background: none; color: inherit; font: inherit; }` |
| a picture or card content sits lower in a `button` | a button centres its content vertically, as in a browser: `display: flex; flex-direction: column; justify-content: flex-start` |
| gamepad cannot reach something | it is no control, is `disabled`, or a dialog is open |
| clicks go through or get stuck | something transparent lies on top: `pointer-events: none` on it |
| C# has no effect after saving a file | the page was reloaded: connect everything in `Loaded` |
| `Get` throws | the id is missing in the HTML; the message names the nearest one |

**Worked example — decoding one line end to end.** `check` prints:

```
pause.html(12,4): warning CSS010: property "colr" is not supported. Did you mean "color"?
```

1. Read the code: `CSS010` = property does not exist or is not supported (section 9 table).
2. Read the location: file `pause.html`, line 12, column 4 — open there.
3. Take the hint: rename `colr` to `color`. The message already names the nearest supported property.
4. Rerun `check`. It prints nothing, so the declaration is accepted.

**You should see:** each message carries file, line, column, code and a hint that usually starts "did you mean". `CSS014` is the partial case: the value works only in part and the message says which part is not shown (for example the blur of `text-shadow`). Fix one problem at a time and rerun — later messages often clear once an earlier parse error is gone.

**Wrong vs right — reacting to a message:**

| Wrong | Right |
|---|---|
| Searching the web for the property and keeping it because a browser accepts it | Search `css-reference.md` (listed = supported), apply the message's suggestion, rerun `check` until it prints nothing |

## 11. Check the page before you finish

Do these checks in order. Stop and fix the page if a check fails.

1. Run `check`. It must print nothing.
2. Render the page and look at it. Check every state with `--input "right submit"` and `--input "submit cancel"`. Arrows only move the focus. `submit` presses the focused control. Check at 1920x1080, 1280x800, and 2560x1080.
3. Reach every control with arrow keys alone. The focused control must be visible. Press Escape. It must do what a player expects.
4. Check the longest texts. Use long names and big numbers. All text must fit.

**Run the pre-flight, step by step:**

1. `htmlui.ps1 check <page.html>` — must print nothing. With `--strict`, warnings become errors (CI gate).
2. `htmlui.ps1 render <page.html> -o out.png --input "right submit"` and `--input "submit cancel"` — look at every state you ship, at 1920x1080, 1280x800 and 2560x1080. Preview runtime states with `--show id`, `--class target:name`, `--open id`, `--check id` instead of guessing.
3. In Unity, drive the screen with arrows alone. Every control must be reachable, the focused one visible, and Escape must land where a player expects.
4. Swap in the longest texts (long names, big numbers, longest translation with `--language`) and confirm nothing overflows its box.

**You should see:** `check` silent, renders matching the intended states at all three sizes, pad-only reachability, and longest texts fitting. Stop at the first failure and fix it before continuing — an early failure (a message, a dead `%` height) invalidates every later check.

**Wrong vs right — "it works in my browser":**

| Wrong | Right |
|---|---|
| Opening the file in a browser and calling it done | `check` + `render` with the CLI flags above. The browser is the reference for layout questions, but only the CLI proves focus reachability, cancel paths and translation fit |

## 12. Use the command-line tool

The tool checks pages, renders them and collects their texts:

```
htmlui.ps1 check  <page.html> [--strict]
htmlui.ps1 render <page.html> -o out.png [--size 1920x1080] [--time 0.5] [--input "right submit"] [--language it.txt]
                  (check and render) [--show id,...] [--class target:name,...] [--open id,...] [--check id,...]
htmlui.ps1 texts  <folder> -o <language>.txt [--code <C# folder>]
```

`--time` shows the page after that many seconds. Use it for animations.

`--input` plays steps before the render. The steps are: `left right up down submit cancel`, `click:X,Y`, `hover:X,Y`, `press:X,Y`, `release`, `wheel:PX`, `type:some_text`, `key:Backspace`, and `wait:SECONDS`. In `type:some_text`, an underscore is a space.

`--show`, `--class`, `--open` and `--check` preview a state that C# or a click would set: they remove `hidden`, add a class (to an id, or else to every element with that tag: `body:lesson`), open a dialog, and check a checkbox or radio button.

`--strict` treats warnings as errors. `--root` names the folder that paths starting with `/` refer to.

### The other commands

- `texts <folder> -o <language>.txt [--code <C# folder>]`: collects every readable text in the pages (and, with `--code`, in C# string literals) into one text file, one text per line — the file section 4's translation recipe loads back. Texts already listed in the output file are kept, so re-running after editing pages appends only the new ones.
- `reference`: rewrites `css-reference.md` from the property definitions (syntax, examples and the code that reports unsupported values). Run it after changing a property definition; the generated file carries a "do not edit" header — change the definition instead and regenerate.

The test suite (`Tools~\test.ps1`) also loads every example page in `Documentation~/examples` (menu, settings, HUD), so a broken example fails the tests before it misleads a reader. Render them with `htmlui.ps1 render` to see the pictures from the README.

Next steps: build your first page from section 2. Read `architecture.md` for the engine. Read `css-reference.md` for every CSS property.
