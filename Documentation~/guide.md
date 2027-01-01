# HtmlUi guide

This guide is for a developer who wants to add a screen to a Unity game and has not used HtmlUi before. After it, you can write a page, check it, and connect its controls to C# code.

HtmlUi shows ordinary HTML and CSS files as native Unity UI. No browser and no JavaScript runs inside the game. **HTML says what is on the screen, CSS says how it looks and moves, C# says what happens.** A page also opens in a normal browser and looks the same there, except for the differences in section 8.

A *page* is an HTML file. A *screen* is what the player sees. An *element* is one part of a page, such as a button or a heading. A *message* is what HtmlUi writes when something in a page is wrong. *The Editor* is the Unity Editor.

| You want to | Read |
|---|---|
| make a first screen | sections 1 to 3 |
| build a certain thing: HUD, inventory, dialog, tabs, settings, dropdown, list, frame | section 4 |
| animate, or make text glow | section 5 |
| handle focus, events, or drag and drop | section 6 |
| look up a C# member | section 7 |
| know whether a tag or a CSS feature works | section 8 and [`css-reference.md`](css-reference.md) |
| understand a message, or a screen that looks wrong | sections 9 and 10 |
| use the command-line tool | section 12 |

[`architecture.md`](architecture.md) describes the engine itself. You do not need it to write pages.

## 1. Follow the work loop

A page is one HTML file and, if you want, one or more CSS files. Paths to the tool in this guide start at the folder of the HtmlUi package. The tool needs the .NET 10 SDK, but not Unity.

1. Write `Assets/StreamingAssets/ui/<name>.html`. The default loader reads this folder; section 7 covers others. The menu **Tools > HtmlUi > Open UI Folder** opens it.
2. Draw the page: `Tools~/htmlui.ps1 render <file> -o out.png`. This also prints every message about the HTML, the CSS and the fonts.
3. Fix every message. Most of them say what to write instead.
4. Look at the picture. You can also open the file in a browser.
5. Write the C# controller (section 7).
6. Press Play. While the game runs in the Editor or in a development build, saving a file loads the page again.

The page is ready when `render` prints only the line with the name of the picture, and the picture shows the screen you expect.

`Tools~/htmlui.ps1 check <file>` draws nothing, and its exit code says whether there are errors. It prints the same messages as `render`, which makes it the right command for a build.

## 2. Build a complete screen

This is a working pause menu. Use it as the pattern for your first screen. Save the page as `StreamingAssets/ui/pause.html`:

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

Put this controller on a GameObject that has an `HtmlUiView` whose **Page** is `pause.html`:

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

Press Play. Resume has the focus because of `autofocus`. The arrow keys, WASD, the stick and the mouse move the focus. Enter, Space and gamepad A press the button. Escape and gamepad B click Resume, because `data-cancel` names it. None of this needs code.

**Connect everything in `Loaded`.** Each load makes a new page with new elements. A handler that is connected once in `Start` belongs to the old page and stops working when you save a file.

**Hide or unload.** `view.Visible = false` takes the page off the screen but keeps it loaded. Use it for menus that open and close. `view.enabled = false` unloads the page; enabling the view loads it again and raises `Loaded`.

**CSS in its own file.** Write `<link rel="stylesheet" href="pause.css">` in the `<head>`. A page can use several CSS files, and several pages can share one. A `media` attribute on the link is reported as LOAD004; write `@media` inside the stylesheet instead.

## 3. Apply the rules

| Do | Do not |
|---|---|
| start with `<!doctype html>`, a `<title>` and the viewport line of section 2 | write different sizes for each resolution |
| design for 1920x1080 in `px`; the page is scaled to the real screen | calculate positions in C# |
| lay out with `display: flex` or `display: grid`, and `gap` | use `float`, tables or `position: sticky` |
| anchor HUD parts with `position: absolute` and `right`, `bottom`, `left`, `top` | |
| use `button`, `input`, `select` or `a href` for everything that reacts | put click handlers on a `div`: it cannot get the focus, so a gamepad never reaches it |
| style `:focus` as clearly as `:hover` | forget the gamepad: without `:focus` its user is blind |
| give elements an `id` for C# and a `class` for CSS | style by `id`, or search by tag |
| change looks by switching a class or an attribute from C# | build styles from strings in C# |
| animate `transform`, `opacity` and colours | animate `width`, `left` or `margin`: that is a new layout in every frame |
| define colours and sizes once as variables on `:root` | repeat a colour in many rules |
| write behaviour in C# | write `<script>` or `onclick=""`: both are reported and ignored |

Without the viewport line the design size is also 1920x1080. On a screen of another shape the page gets more room in one direction. There are no black bars.

### Choose the right tool

| For | Use | Because |
|---|---|---|
| one row or one column: a menu, a toolbar, a list | `display: flex` | the children decide their own size |
| rows and columns that line up: slots, a table of values, a whole screen | `display: grid` | the columns decide the size, also in a last row that is not full |
| one element that code adds now and then | `page.AddFromTemplate` | nothing to keep in step |
| rows that follow data of the game | `page.AddList` | it adds, moves and removes rows, and keeps the focus and typed text |
| hundreds of rows or more, all equally high | `page.AddVirtualList` | it builds only the rows near the visible part |
| on or off | a checkbox | |
| one of two to four values | radio buttons | all choices are visible, and one press chooses |
| one of many values, or little room | `<select>` | closed, it takes one line |
| an amount | `<input type="range">` | |
| a frame from a picture | `border-image` | the corners keep their shape at every size |

Do not use a wrapping flex box with `flex: 1 1 200px` for item slots. The slots of a last row that is not full grow wider than the others.

## 4. Copy a recipe

Each recipe is a complete page. Copy the page first, then add the C# code. The folder [`examples`](examples) has larger pages: a menu, a HUD, settings, dropdowns, picture frames and two inventories.

### Build a HUD in the corners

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

```csharp
page.Get("speed").TextContent = speed.ToString();
page.Get("health-bar").SetAttribute("value", health.ToString(CultureInfo.InvariantCulture)); // 0..1
page.Get("health").ClassList.Set("low", health < 0.25f);
```

- `progress` is the track and `progress::before` the filled part. HtmlUi sets its width from `value`.
- An element with `position: absolute` is placed in the nearest parent that has a `position` of its own, or else on the screen.
- Setting the same text, class or attribute again costs nothing. A new text causes a new layout, so round numbers before you show them.
- `pointer-events: none` on `body` counts for everything inside. Give a part that the player can click `pointer-events: auto`.

HtmlUi does not keep clicks from the game, because the game reads the mouse itself. Ask the page before you use a click:

```csharp
Vector2 mouse = Mouse.current.position.ReadValue();
bool isOnPage = page.HitTest(mouse.x, Screen.height - mouse.y) != null;
```

### Build an inventory grid

```html
<!doctype html>
<html lang="en">
<head>
<title>Inventory</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; padding: 80px; color: #fff; background: #112; font: 28px sans-serif; }
  .slots { display: grid; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); gap: 12px; width: 800px; }
  .slot { aspect-ratio: 1; font: inherit; color: inherit; background: #223; border: 3px solid #446; }
  .slot:hover, .slot:focus { border-color: #ffd23f; }
  .large { grid-column: span 2; grid-row: span 2; }
</style>
</head>
<body>
  <div class="slots">
    <button class="slot" autofocus>Rope</button>
    <button class="slot large">Shield</button>
    <button class="slot">Lamp</button>
    <button class="slot">Key</button>
    <button class="slot"></button>
  </div>
</body>
</html>
```

The slots form six columns of the same width, and the shield covers two columns and two rows.

- `repeat(auto-fill, minmax(120px, 1fr))` makes as many columns as fit, each at least 120px wide. `repeat(6, 1fr)` makes exactly six.
- `aspect-ratio: 1` makes the slots square. For rows of a fixed height, set `grid-auto-rows: 96px` on the grid instead.
- For a table of names and values, such as key bindings, use `grid-template-columns: 1fr auto` and write the cells one after another.
- `grid-column: 2 / 4` puts a child between two lines, and `grid-column: 1 / -1` over all written columns. Children without a place fill the free cells in order.
- `place-items: center` centres the children in their cells. By default they fill them.
- Lines have numbers, not names. Named areas and `subgrid` do not work; section 8 says what to use.

[`examples/inventory-grid.html`](examples/inventory-grid.html) uses a grid for the page, the slots and the details. To let the player move items, see [Drag and drop](#drag-and-drop-build-an-inventory).

### Build a dialog that needs no code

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

- `command="show-modal"` opens the dialog that `commandfor` names, and `command="close"` closes it. A button can have a command and an `OnClick`; both happen.
- An open dialog gets the focus and blocks everything behind it. When it closes, the focus goes back to where it was.
- Escape clicks the button that `data-cancel` names, and its `OnClick` runs too. Without `data-cancel`, Escape closes the dialog.
- Put `autofocus` on the safe answer.

Connect only what the game must do: `page.Get("leave").OnClick(Application.Quit);`. When C# must fill in the dialog first, open it from C# with `page.Get("sure").SetAttribute("open", "")`, and close it with `RemoveAttribute("open")`. The `hidden` attribute does not open or close a dialog.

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

- The input covers its label and has no look of its own. Do not hide it with `display: none`: then the keyboard and the gamepad cannot reach the tab.
- Left and right move the focus, and Enter chooses. Radio buttons with the same `name` exclude each other inside one `<form>`, or on the page outside all forms.
- Each panel needs one rule that hides it while its tab is not chosen.
- `flex: 1; min-height: 0; overflow-y: auto` lets a panel fill the rest of the screen and scroll inside it.
- When C# must react, listen for `change` on the radio button.

### Build settings controls: slider, checkbox, and text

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

```csharp
var volume = page.Get("volume");
volume.AddEventListener("input", _ => SetVolume(RangeValue.Of(volume).Fraction));   // while it moves
volume.AddEventListener("change", _ => Save());                                      // when it is released
page.Get("shake").AddEventListener("change", e => SetShake(e.Target.HasAttribute("checked")));
page.Get("name").AddEventListener("change", e => SetName(e.Target.GetAttribute("value")));
```

- Use `input` for a preview and `change` to apply or save. With `change` alone, the player hears no difference while the slider moves. With `input` alone, you save many times during one drag.
- The slider itself is the track, `::before` the filled part and `::after` the thumb. `var(--value)` is the position from 0 to 1, and you can use it in any rule for that element. Subtract the width of the thumb, as above, so that it stays on the track.
- `RangeValue` (`using HtmlUi.Dom;`) reads a slider. `Fraction` is 0 to 1, and `Value` is the number between `min` and `max`. Both are `double`. For a whole number from 1 to 99, write `min="1" max="99" step="1"` and read `(int)RangeValue.Of(slider).Value`.
- `type="number"` accepts only digits, a point and a minus. When the player leaves the field, the number is moved inside `min` and `max`.
- Setting a value from C# sends no event.

### Offer a choice in a dropdown

```html
<!doctype html>
<html lang="en">
<head>
<title>Language</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; padding: 80px; color: #fff; background: #112; font: 28px sans-serif; }
  select { width: 400px; padding: 10px 16px; font: inherit; color: #fff; background: #334; border: 2px solid #778; }
  select:focus, select:open { border-color: #ffb000; outline: 0; }
  select::picker-icon { color: #ffb000; }
  select::picker(select) { margin: 8px 0; max-height: 400px; color: #fff; background: #223; }
  option { padding: 8px 16px; }
  option:checked { font-weight: bold; }
  option:focus { color: #000; background: #ffb000; outline: 0; }
</style>
</head>
<body>
  <label for="language">Language</label>
  <select id="language">
    <option value="en" selected>English</option>
    <option value="it">Italiano</option>
    <option value="ja" disabled>Japanese</option>
  </select>
</body>
</html>
```

```csharp
var language = page.Get("language");
language.AddEventListener("change", _ => SetLanguage(SelectControl.ValueOf(language)));   // using HtmlUi.Dom;
language.SetAttribute("value", "it");                                                     // choose from C#; sends no events
```

- `::picker(select)` is the open list, `::picker-icon` the arrow and `:open` the select while its list is open. `option:focus` is the highlight, `option:checked` the present choice.
- Enter or gamepad A opens the list and chooses. Up and down move. Escape, gamepad B or a click outside closes the list without a choice; a dialog around it stays open.
- `input` and `change` are sent once each, when the player chooses another option.
- The list lies above the whole page, and no `overflow: hidden` cuts it. It opens below the select, or above it when there is more room. A long list scrolls. The `margin` of the list is the gap to the select.
- Options can be added and removed from C# at any time, also while the list is open.
- A select has one choice, and an option shows text. `multiple`, `size` above 1 and `<optgroup>` are reported as HTML004. Use checkboxes for several choices, and a disabled `<option>` as a heading.

To see the open list, run `Tools~/htmlui.ps1 render Documentation~/examples/select.html -o out.png --input submit`.

### Fill a list from C#

Give the page an empty container, and a template with exactly one element for one row:

```html
<!doctype html>
<html lang="en">
<head>
<title>Players</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; color: #fff; background: #112; font: 28px sans-serif; }
  #players { width: 600px; height: 400px; overflow-y: auto; }
  .player { display: flex; justify-content: space-between; align-items: center; box-sizing: border-box; height: 60px; padding: 0 20px; }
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

Connect the list in `Loaded`, and call `Update` whenever the players change:

```csharp
using HtmlUi.Css;      // QuerySelector
using HtmlUi.Dom;      // Element
using HtmlUi.Engine;   // Get, AddList, PageList

private PageList<Player, int> list;

private void OnLoaded(HtmlUiView view)          // view.Loaded += OnLoaded; in Awake
{
    var page = view.Current;
    list = page.AddList("player", page.Get("players"), (Player p) => p.Id, FillRow);
    list.OnClick(".kick", player => Kick(player));   // for a button with class="kick" in the template
    list.Update(players);
}

private static void FillRow(Element row, Player player)
{
    row.QuerySelector(".name").TextContent = player.Name;
    row.ClassList.Set("ready", player.IsReady);
}

private void OnPlayersChanged() => list?.Update(players);
```

`Update` compares the keys. It adds rows for new items, removes rows of items that are gone, moves rows that changed their place, and fills the others again. An item keeps its row, and with it the focus and the text that is being typed. The scroll position stays as well. When the row with the focus is removed, the next row gets the focus, or the previous one at the end of the list.

- **The key** is different for every item and never changes, such as an id. When two items share a key, both are shown, but LIST001 is reported, because their rows can be mixed up.
- **The fill code** runs for every row with each `Update`. Set everything that can change, also what is off now (`ClassList.Set`, `ToggleAttribute`). It must not update the same list.
- **The parts of a row** have a class, not an `id`. An `id` can occur only once in a page.
- **Clicks** go through `list.OnClick(selector, item => ...)`, once, next to `AddList`. A listener that the fill code adds is added again with each update, and one click then buys several times. For other events, listen on the container and ask `list.TryGetItem(e.Target, out var player)`.
- **The container** belongs to the list. What was in it is removed, and it can have only one list.
- **Text from players** always goes into `TextContent`, never into `InnerHtml`. `InnerHtml` reads markup, so a player could put elements into your page.
- **A text field** that is being edited keeps its text during `Update`. Take the text over in a `change` listener.

If your items are records or structs that never change themselves, `list.IsUnchanged = (before, now) => before == now;` skips the fill code for equal items. Do not use it for objects that you change in place: such an object is always equal to itself.

### Show a very long list

A list of hundreds or thousands of items needs `AddVirtualList`. It builds only the rows near the visible part, and empty space in place of the others. The scrollbar, the wheel, the arrow keys, the gamepad and Tab work as with a complete list. The page and the fill code of the recipe before stay the same:

```csharp
list = page.AddVirtualList("player", page.Get("players"), 60, (Player p) => p.Id, FillRow);   // one row every 60px
list.Update(players);
list.ScrollTo(myId);    // shows an item, wherever it is
list.Focus(myId);       // gives the focus to the first control in its row; false when there is none
```

- The container scrolls by itself: it has a height and `overflow-y: auto`. Otherwise LIST003 is reported.
- All rows have the same height. The number is the distance from one row to the next in CSS px. It includes a `margin-bottom`, or the `gap` of a flex column. Set `height` on the row in the CSS, so that a long text cannot make it higher.
- Rows of different heights, several columns, and rows with a margin above and below do not work. LIST002 reports them. For slots in several columns, use a grid with `AddList`, or make each row of the list one row of slots.
- `RowOf(key)` returns null for a row that is not built. Everything that must last belongs to the item, not to the row.
- `:nth-child(odd)`, `:nth-child(even)`, `:first-child` and `:last-child` find the same rows as in a complete list. Other formulas, such as `:nth-child(3n)`, and `:nth-of-type()` count only what is built. For those, set a class in the fill code.
- The whole list can be 10 million px high. That is about 166,000 rows of 60px. LIST004 reports a higher one.

### Show pictures and video

`<img src="car.png">` and `background-image: url(car.png)` load a PNG or JPEG file. The path starts at the page, or at the `ui` folder when it begins with `/`. It cannot leave that folder. Pictures from the web are not loaded (LOAD003).

For a Texture, a RenderTexture or a video of the game, register the texture and use its name:

```csharp
view.RegisterTexture("minimap", renderTexture, everyFrame: true);   // then <img src="runtime:minimap">
```

- `everyFrame: true` draws the page again in each frame. For a texture that changes now and then, leave it out and call `view.MarkTextureChanged("minimap")`.
- The registration belongs to the view, so it survives a reload. `view.UnregisterTexture("minimap")` ends it.
- To fill a box, use `background-size: cover; background-position: center; background-repeat: no-repeat;`.
- The command-line tool draws only PNG files. It shows a grey checkerboard for `runtime:` textures and leaves out missing pictures and JPEG files without a message. Unity reports missing pictures as LOAD002.

### Draw a picture frame around a panel

One picture can frame panels of any size. `border-image` cuts it into nine slices: the corners keep their shape, and the sides fill the space between them.

```html
<!doctype html>
<html>
<head><title>Frame</title><meta name="viewport" content="width=1920, height=1080"><style>
  .frame { box-sizing: border-box; width: 600px; padding: 16px; color: #fff; background: #181e34;
    border: 32px solid #96622a; border-image: url(frame.png) 32 fill round; }
</style></head>
<body><div class="frame">Quest log</div></body>
</html>
```

1. Draw a small picture with the corners, one tile of each side, and the middle. `32` says how far from each edge it is cut, in pixels of the picture. Write it without `px`.
2. Set the thickness with `border`. It makes the space for the frame, and it is drawn while the picture is missing. Write `border-image` after `border`, because `border` removes it.
3. Choose how the sides fill their place: `stretch` (default), `round` (whole tiles), `repeat` (cut tiles) or `space` (gaps between tiles). `fill` also draws the middle, on top of the background.
4. To let the frame reach outside the box, add `border-image-width: 32px; border-image-outset: 16px;`. This moves nothing in the layout.

`border-radius` does not cut the frame, but it still cuts the background. Use it when the background shows behind transparent corners. For pixel art, add `image-rendering: pixelated`. A gradient and a `runtime:` texture work too. A side has at most 512 tiles and the middle 2048; a finer pattern is drawn with larger tiles. [`examples/panel-frames.html`](examples/panel-frames.html) shows each variant.

### Use a font

Ship your fonts with the game. Without a font file, HtmlUi uses a font of the player's computer, and those differ:

```css
@font-face { font-family: "Race"; src: url(fonts/race.ttf); }
@font-face { font-family: "Race"; src: url(fonts/race-bold.ttf); font-weight: bold; }
body { font-family: "Race", sans-serif; }
```

Only TrueType files (`.ttf`) work. A file that is missing or cannot be read is LOAD002, and a damaged one TEXT002. Another font can break lines at other places, so look at your longest texts after a change.

### Translate a page into several languages

Write the page in one language. A translation file has one text per line. The first line is a comment with the name of the language:

```
# Italiano
PLAY = GIOCA
{0} players = {0} giocatori
```

1. Collect the texts: `htmlui.ps1 texts <folder> -o it.txt --code <C# folder>`. This reads all pages, and the texts in `T("...")` and `N("...")` calls of your C# files. Run it again after a change. It keeps the translations, and moves texts that nobody uses any more to the end as comments.
2. Translate the file. A text without a translation stays as it is in the page.
3. Load it: `view.Translation = TranslationTable.Parse(File.ReadAllText(file));`. This loads the page again and raises `Loaded`. `null` brings back the texts of the page.
4. See whether the longer texts fit: `htmlui.ps1 render <page.html> -o out.png --language it.txt`.

The translation changes texts, `placeholder`, `title` and `alt`, also inside templates. Put `data-keep-text` on elements that must not change, such as names. An element inside a sentence splits the sentence into several texts.

Texts that you set from C# are not translated for you. Write `e.TextContent = table.Translate("PLAY");`. The usual way is a short method of your own called `T`, which the `texts` command then finds.

## 5. Animate elements

| Movement | Write |
|---|---|
| a change of state, such as the focus | `transition: transform .15s ease-out;` on the element, and another value under `:focus`, a class or an attribute |
| runs by itself | `@keyframes` and `animation: name 2s linear infinite;` |
| plays once when something appears | an animation on the class or on `[open]` that makes it appear. To play it again, remove the class, and add it again after the next frame |
| a row of things, one after the other | the same animation for all, and another `animation-delay` for each `:nth-child()` |
| in steps | `steps(4)` as the timing function |

**What is cheap.** `transform`, `opacity`, colours and `background-position` change without a new layout. `width`, `height`, `left` and `margin` cause a layout in every frame. A box with a gradient also paints the gradient again when its size changes. Prefer `scale` and `translate`.

**Opacity.** A box with `opacity` below 1 fades as one picture with everything inside it. When parts of it overlap, such as text on a background, it is first drawn into a temporary texture of the size of the screen. Many such boxes share one texture.

**Glow.** The third length of `text-shadow` is the blur. Without an offset, the text glows: `text-shadow: 0 0 12px #4cf;`. Moving, recolouring and fading the shadow is cheap. Animating the blur, or the font size, blurs the text again in every frame, so do that only for a short text.

**Details:**

- When an animation and a transition change the same property, the animation wins.
- Keyframes can change variables such as `--x`. Properties that use the variable follow it.
- A transition that is turned back halfway takes its full time again. Browsers shorten it.
- Put movement that a player can do without into `@media (prefers-reduced-motion: no-preference)`. The game switches it off with `page.ReducedMotion = true`. Set this in `Loaded`, because it belongs to the page.
- `render --time 0.1` shows a page after 0.1 seconds. To see a transition, start it with an input step: `--input right --time 0.1`.

## 6. Handle input and focus

The *focus* is on the element that gets the keyboard and gamepad input. These attributes control it:

| Write | Effect |
|---|---|
| `autofocus` | has the focus when the page or dialog opens |
| `data-focus-on-hover` on `<body>` or a `<dialog>` | the mouse moves the focus |
| `data-nav-up="id"`, `-down`, `-left`, `-right` | where the focus goes in that direction; `none` for nowhere. Without it, the nearest control is chosen |
| `data-cancel="id"` on `<body>` or `<dialog>` | Escape or gamepad B clicks that button |
| `commandfor="id"` with `command="show-modal"`, `"close"` or `"request-close"` | the button opens or closes a dialog. `request-close` first sends `cancel`, which a listener can prevent |
| `<form>` around a text field and a button | Enter in the field clicks the first button; other buttons in it need `type="button"` |
| `disabled` | no clicks, no focus, no drag |
| `hidden` | not there at all |
| `draggable="true"` | can be dragged, see [below](#drag-and-drop-build-an-inventory) |
| `tabindex="0"` | makes any element focusable. With `-1` it gets the focus only by a click, from C#, or as a place to drop on |
| `<label for="id">` | a click on it clicks that control |

Buttons, inputs, textareas, selects, summaries and links with an `href` can have the focus. A `<summary>` is focusable, and pressing it toggles its `<details>`. Arrows, WASD, the d-pad and the stick move it to the nearest control. At the edge nothing happens. In a list made with `AddList`, up and down go through all rows before they leave the list. Tab and Shift+Tab follow the order of the page.

**Choose one highlight.** With `data-focus-on-hover`, the mouse moves the focus, and you style only `:focus`. Without it, style `:hover` for the mouse and `:focus-visible` for keys and gamepad. Do not mix the two, because the player then sees two highlights. Leave `data-focus-on-hover` out when the focus itself chooses something.

### Events

All events use `AddEventListener(name, e => ...)`:

| Event | When |
|---|---|
| `click` | pointer, Enter, Space or gamepad A on a control |
| `input` | the value of a control changes: while a slider moves or somebody types, or an option is chosen |
| `change` | the change is finished: slider released, text field left or Enter pressed, box or option chosen |
| `focus`, `blur` | the element gets or loses the focus |
| `cancel` | Escape or gamepad B, on the open dialog or `<body>` |
| `close` | a dialog was closed |
| `scroll` | a box was scrolled |
| `pointerdown`, `pointerup`, `pointerenter`, `pointerleave` | raw pointer |
| `pointermove` | the pointer moved; not while something is dragged |
| `dblclick` | the pointer was pressed twice quickly on the same element |
| `contextmenu` | the secondary button was pressed (`e.Button` is 1) |
| `animationend`, `transitionend` | an animation or transition finished. `e.AnimationName` resp. `e.PropertyName` names it |
| `toggle` | a `<details>` opened or closed (on the `<details>` element) |
| `dragstart`, `dragenter`, `dragover`, `dragleave`, `drop`, `dragend` | an element with `draggable="true"` is moved |

- `e.X` and `e.Y` are the position of pointer and drag events, in CSS px from the top left corner of the page.
- `e.PreventDefault()` stops what the page would do next. `e.StopPropagation()` keeps the event from the parents.
- `focus`, `blur`, `scroll`, `close`, `toggle`, `animationend` and `transitionend` do not go to the parents. Listen on the element itself.

In a text field, a double-click selects the word under the pointer, and Ctrl+Z / Ctrl+Y undo and redo typing (also in a `<textarea>`). From C#, `page.ScrollTo(element, x, y)` scrolls a box to a position (clamped to its range) and `page.ScrollIntoView(element)` shows an outermost element by scrolling its ancestors; both are false when nothing needs to move.

**Game keys while typing.** While a text field is edited, letters belong to the field, and WASD must not move the player: `if (page.EditedField == null && isMovePressed) MovePlayer();`.

### Drag and drop: build an inventory

Write `draggable="true"` on what can be moved. Listen to `dragover` on each place where it can go, and call `PreventDefault()` there to accept it. `drop` then does the move. This is the smallest version; [`examples/drag-inventory.html`](examples/drag-inventory.html) is a full screen for the same code.

```html
<!doctype html>
<html lang="en">
<head>
<title>Drag and drop</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 40px; display: flex; gap: 16px; background: #112; font: 28px sans-serif; }
  .slot { width: 120px; height: 120px; box-sizing: border-box; border: 3px solid #456; }
  .slot:focus { outline: none; border-color: #fff; }
  .slot:drag-over { border-color: #3fd0c9; background: #1f4a55; }
  .item { height: 100%; color: #fff; background: #39406b; }
  .item:focus { outline: 4px solid #ffd23f; }
  .item:dragging { opacity: .3; }
  .item:drag-image { box-shadow: 0 12px 24px #000; }
</style>
</head>
<body>
  <div class="slot" tabindex="-1"><div class="item" data-kind="weapon" draggable="true" tabindex="0" autofocus>Sword</div></div>
  <div class="slot" tabindex="-1"></div>
  <div class="slot" data-accepts="armor" tabindex="-1"></div>
</body>
</html>
```

```csharp
foreach (var slot in page.Document.QuerySelectorAll(".slot"))   // using HtmlUi.Css;
{
    slot.AddEventListener("dragover", e =>
    {
        bool isFree = slot.QuerySelector(".item") == null;
        bool fits = slot.GetAttribute("data-accepts") is not { } kind || kind == e.Dragged.GetAttribute("data-kind");
        if (isFree && fits) e.PreventDefault();                 // accept: a drop is welcome here
    });
    slot.AddEventListener("drop", e => slot.AppendChild(e.Dragged));
}
```

Change the inventory of the game in `drop` too. `e.Dragged` is the element that is being dragged, in all of these events:

| Event | On | When |
|---|---|---|
| `dragstart` | the draggable | the press moved 4 px, or the player picked it up with a key. `PreventDefault()` forbids the drag |
| `dragenter`, `dragleave` | what is under it | the drag comes to an element or leaves it |
| `dragover` | what is under it | after `dragenter` and on every move. `PreventDefault()` accepts a drop |
| `drop` | what is under it | it was let go at a place that accepts |
| `dragend` | the draggable | always the last one. `e.Dropped` is false when the drag was cancelled or refused |

Style the feedback with three states. They exist only in HtmlUi. Give each its own rule, because a browser ignores a whole rule when it does not know one of its selectors.

| State | Is |
|---|---|
| `:dragging` | the element that stays at its place while it is dragged |
| `:drag-over` | what would take a drop now: the element that accepts, and those between it and the pointer. One listener on a parent of all slots therefore still marks the one slot |
| `:drag-image` | the copy that follows the pointer. It lies above everything and is never clipped. All other rules of the element apply to it as well |

**Keyboard and gamepad** send the same events:

| Key | Does |
|---|---|
| G, gamepad X | picks up the focused draggable, or the first one inside the focused element. Pressed again, it puts it down |
| arrows, stick, Tab | go to the next place: a focusable element with a `dragover` listener on it or around it. Nothing else can be reached during a drag |
| Enter, Space, gamepad A | puts it down. Without a drag they click as always, also on a `<button draggable="true">` |
| Escape, gamepad B | gives up the drag. An open dialog stays open |

- Give every place `tabindex="-1"`: it can be reached during a drag and is no stop otherwise. Use `0` when the player should also reach empty places.
- Give every item `tabindex="0"`, or use a `button`. After a drop, the focus goes to the item.
- Put `dragover` listeners only on the places or on the box around them. With one on `<body>`, every control of the page becomes a stop.
- An `IHtmlUiInputSource` of your own needs `GrabPressed`. Without it, only the pointer can drag.
- `page.DraggedElement` is the element on its way, or null. `page.CancelDrag()` ends a drag from code.
- A drag ends by itself when the element is removed or gets `disabled`, or when a dialog opens in front of it. Nothing inside a `disabled` element can be dragged or dropped on.
- Listeners for `pointerup` and `click` hear nothing of a press that became a drag.
- A press inside an open dropdown list never starts a drag.

## 7. Use the C# reference

```csharp
using HtmlUi.Css;      // QuerySelector, QuerySelectorAll, SetStyle
using HtmlUi.Dom;      // Element, OnClick, RangeValue, SelectControl
using HtmlUi.Engine;   // UiPage, Get, AddFromTemplate, AddList, AddVirtualList, TranslationTable, MemoryResourceLoader
using HtmlUi.Unity;    // HtmlUiView, HtmlUiServices, IHtmlUiInputSource
```

**The view** is the component in the scene:

```csharp
view.Page = "shop.html";              // show another page
view.Loaded += loaded => { };         // after every load and reload
UiPage page = view.Current;           // null before the first load
view.IsLoaded;                        // for code that comes too late for the first Loaded
view.Visible = false;                 // off the screen but still loaded
view.InputEnabled = false;            // visible, but does not react
view.SortingOrder = 10;               // higher is in front
view.Reload();                        // load the page again now
view.Translation = table;             // another language, see section 4
view.RegisterTexture("map", texture); // for runtime:map; also MarkTextureChanged and UnregisterTexture
view.InputSource = mySource;          // your own IHtmlUiInputSource instead of the raw devices; null goes back
view.Services = new HtmlUiServices { Keyboard = myKeyboard };  // also Loader, Fonts, Clipboard; the page starts again in the next frame
```

**Find and change elements:**

```csharp
Element e = page.Get("id");           // throws and suggests the right id when it is missing
page.Document.GetElementById("id");   // null when it is missing
page.Document.QuerySelectorAll(".x"); // any CSS selector
e.QuerySelector(".x");                // the first match inside e, or null
e.TextContent = "text";
e.GetAttribute("value");              // text of an attribute, or null
e.SetAttribute("disabled", ""); e.RemoveAttribute("disabled"); e.ToggleAttribute("disabled", condition);
e.ClassList.Add("x"); e.ClassList.Remove("x"); e.ClassList.Set("x", condition);
e.Hidden = true;
e.SetStyle("--progress", "0.4");      // one inline style; best for a variable that the CSS uses
e.OnClick(() => { }); e.AddEventListener("change", ev => { });
```

**Controls:**

```csharp
RangeValue.Of(slider).Fraction;       // 0 to 1; Value is the number between min and max
SelectControl.ValueOf(select);        // value of the chosen option, or null
SelectControl.ChosenOf(select);       // the chosen option; OptionsOf(select) lists all
RadioGroup.Choose(radio);             // checks it and unchecks the others of its group; sends no events
page.Get("sure").SetAttribute("open", "");  // opens a dialog; RemoveAttribute("open") closes it
```

**Lists and templates:**

```csharp
Element row = page.AddFromTemplate("row", parent);  // one copy of a <template>, added to the end of parent
PageList<Item, int> list = page.AddList("row", parent, (Item i) => i.Id, (element, i) => { });
// or, for very long lists: page.AddVirtualList("row", parent, 60, (Item i) => i.Id, (element, i) => { });
list.Update(items);                   // adds, removes, moves and fills rows
list.OnClick(".buy", item => { });    // a click on something in a row, with its item
list.TryGetItem(e, out var item);     // the item an element belongs to
list.RowOf(key);                      // null without such an item, or when its row is not built
list.ScrollTo(key); list.Focus(key);  // false when that is not possible
list.Count;                           // all items, also those without a built row
list.IsUnchanged = (before, now) => before == now;  // only for items that never change themselves
```

**Focus, drag and state of the page:**

```csharp
page.Focus(e); page.Blur(); page.FocusedElement;
page.EditedField;                     // the text field that is being edited, or null
page.ModalRoot;                       // the open dialog, or null
page.DraggedElement;                  // the draggable on its way, by mouse or by keys, or null
page.Grab(); page.CancelDrag();       // what G and gamepad X do; ends a drag
page.IsDragging;                      // a slider, scrollbar, selection or draggable follows the mouse
page.HitTest(x, y);                   // the element at a point in px of the screen, from the top left; or null
page.Cursor;                          // cursor property under the mouse, e.g. "pointer"; showing it is up to the game
page.ReducedMotion = true;            // @media (prefers-reduced-motion: reduce) applies
page.FocusChanged += (_, e) => { };  // e.Element is the new focus, or null; for a sound
page.HoverChanged += (_, e) => { };  // e.Element is the control under the mouse, or null; for a sound
page.Activated += (_, e) => { };     // e.Element was clicked, for a sound
```

**Several views.** The view with the higher `SortingOrder` is drawn in front. All visible views get input. Set `InputEnabled = false` on the views behind the front one.

**Your own input.** `IHtmlUiInputSource` tells the view where the pointer is and which actions were pressed. `GrabPressed`, `NextPressed` and `PreviousPressed` have defaults. Without them, the keyboard and the gamepad cannot drag, and Tab does nothing.

### Load pages from memory

On Android and the web, `StreamingAssets` are not files, so the default loader finds nothing there. Pages can also come from a downloaded bundle or an archive. For both, fill a `MemoryResourceLoader`. Keep the view disabled in the scene until the files are there:

```csharp
var loader = new MemoryResourceLoader();
loader.Add("shop.html", shopHtml);                // text or bytes, under the path that a page uses
loader.Add("fonts/race.ttf", fontBytes);
view.Services = new HtmlUiServices { Loader = loader };
view.enabled = true;
```

- How the bytes arrive is up to you, for example with `UnityWebRequest`. `Add` can be called from another thread.
- The path rules are those of the folder, so a page that works with the command-line tool also works in memory. One thing is stricter than on Windows: `Shop.html` and `shop.html` are two files.
- Nothing watches these files. After you add new ones, call `view.Reload()`.

For any other place, write your own `IResourceLoader`. It must answer at once, so have the files in memory first.

## 8. Check which HTML and CSS you can use

**Tags:** `div span p h1-h6 a button img input label select option progress ul ol li section header footer main nav article aside form dialog template strong b em i u s small br hr`, and `html head title meta link style body`.

**Input types:** `text` (default), `password`, `number`, `range`, `checkbox`, `radio`, `button`, `submit`, `hidden`. Other types work as `text`, without a message.

**Selectors:** tag, `*`, `.class`, `#id`, `[attribute]`, `a b`, `a > b`, `a + b`, `a ~ b`; the states `:hover :active :focus :focus-visible :focus-within :checked :disabled :enabled :open :placeholder-shown :dragging :drag-over :drag-image`; the places `:first-child :last-child :only-child :nth-child() :nth-last-child()`, the same with `-of-type`, `:empty :root :link`; and `:is() :where() :not() :has()`. Pseudo-elements: `::before ::after`, and for a dropdown `::picker(select) ::picker-icon`.

**Units:** `px % em rem vw vh vmin vmax fr`, `calc()`, `var()`. `fr` works only in grid columns and rows.

**At-rules:** `@media`, `@keyframes`, `@font-face`. `@media` knows `width` and `height` with `min-` and `max-`, `orientation`, `prefers-reduced-motion`, `hover` and `pointer`.

[`css-reference.md`](css-reference.md) lists every property with its values. What is not there is reported as CSS010 and has no effect. Properties that change nothing in a game, such as `user-select` and `will-change`, are ignored without a message.

**Not supported, and what to use instead:**

| Missing | Instead |
|---|---|
| JavaScript | C# |
| `<video>` | a `runtime:` texture |
| `multiple` and `size` on `<select>` | checkboxes |
| `float` | flex or grid |
| the shorthands `grid` and `grid-template`, named lines, `subgrid`, `fit-content()` | `grid-template-columns`, `grid-template-rows` and `grid-template-areas`; line numbers in `grid-column` and `grid-row`; an own `display: grid` inside; `minmax()` |
| `backdrop-filter`, `mix-blend-mode` | `filter` applies to the box itself; a half transparent background, a prepared picture |
| elliptical corners, `10px / 5px` in `border-radius` | one radius per corner. `%` counts from the width of the box, so `50%` is a circle only on a square; use `999px` for a pill |
| `mask-image` with a picture or several masks | one gradient, or a picture with transparent parts. The mask cuts the background colour and gradients, not background pictures |
| `clip-path` shapes `rect()`, `xywh()`, `path()`, `url()` | `polygon()`, `circle()`, `ellipse()` or `inset()`. Edges are not smooth, and shapes cannot be animated |
| 3D transforms | `scale()`, `skew()` |
| `line-clamp` | one line with `white-space: nowrap; overflow: hidden; text-overflow: ellipsis` |
| `@import`, `@supports`, `@layer`, `@container` | another `<link>`; plain rules |
| `.woff`, `.woff2` and `.otf` fonts | `.ttf` |

**Differences from browsers:**

- Ligatures are not used.
- A transition that is turned back halfway takes its full time.
- Of several boxes with `overflow: hidden` inside each other, only the innermost one cuts with round corners.
- A page has room for four full-screen layers of fading boxes. When more large boxes with `opacity` lie on or inside each other, overlapping parts show through in the rest.

## 9. Fix messages by code

`render` prints the messages of a page, and Unity writes them to the Console. A message looks like this:

```
pause.html(12,4): error CSS010: unknown property 'colr' Hint: did you mean 'color'?
```

It names the file, the line and column, the code, the problem and a hint. Fix one problem at a time, from the top. One missing bracket can cause several messages after it.

| Code | Meaning | Fix |
|---|---|---|
| HTML001 | end tag without start tag | remove it |
| HTML002 | element is not closed | add the end tag |
| HTML003 | `<div/>`: only void tags can be written like that | write `<div></div>` |
| HTML004 | tag, or attribute of a `<select>`, unknown or not supported | section 8 |
| HTML005 | the same `id` twice | rename one; use a class for several |
| HTML006, HTML007 | script or `onclick` | C# |
| HTML008 | `for`, `commandfor`, `data-nav-*` or `data-cancel` names an `id` that does not exist, or an element of the wrong kind | the message names the nearest one |
| HTML009 | a comment or a tag never ends, so the rest is missing | add `-->`, `>`, the closing quote or the end tag |
| HTML010 | a listener re-enters the page (dispatches, submits, moves focus or rewrites a field) every time it runs, so the page never rests; since 0.1.5 the nested step is refused and the page keeps working | change something only when it is different from before, and never write back into a field from its own `change` handler |
| HTML011 | a listener or list fill threw; the rest of the event still ran and the page keeps working | fix the throwing listener; the exception type and message are in the diagnostic |
| CSS001 | the CSS cannot be read here | look for a missing `;`, `:` or `}` |
| CSS002, CSS004 | an at-rule that does not exist or is not supported | only `@media`, `@keyframes` and `@font-face` work |
| CSS003 | the selector is wrong or not supported | section 8 |
| CSS010 | the property does not exist or is not supported | take the suggested one |
| CSS011 | the value does not fit the property | the message lists what does |
| CSS012 | `var()` of a variable that is not defined | define it on `:root` or write a fallback |
| CSS013 | `animation` names no `@keyframes` | add it or fix the name |
| CSS014 | the value works only in part, such as `font-display` | the message says which part has no effect |
| LIST001 | several items of a list have the same key | a key that is different for every item, such as an id |
| LIST002 | the rows of a virtual list are not as far apart as `rowHeight` says, or not below each other | a fixed `height` in the CSS and the same number in C# |
| LIST003 | a virtual list does not scroll by itself | give it a height and `overflow-y: auto` |
| LIST004 | a virtual list is higher than 10 million px | fewer items, for example in pages |
| LOAD001 | a page or stylesheet was not found | paths start at the page, or with `/` at the `ui` folder |
| LOAD002 | a font or picture is missing or cannot be read | fonts: `.ttf`; pictures: PNG and JPEG |
| LOAD003 | a stylesheet or picture from the web | save the file next to the page |
| LOAD004 | `media` on `<link>` or `<style>` | `@media` inside the stylesheet |
| LOAD005 | the file is longer than 10 million characters | split it |
| TEXT001 | too many different letters and font sizes at once, so some are missing | fewer or smaller font sizes |
| TEXT002 | a font file is damaged, so letters or their spacing are missing | replace the file |
| LINT001 | check --lint clip: content overflows its box with `overflow: visible`, so it spills instead of scrolling | give the box `overflow: auto` (or room) |
| LINT002 | check --lint contrast: text colour is too close to the colours behind it | darken the text or the background |
| LINT003 | check --lint glyph: no font in the chain can draw a character, so it shows as a box | add a font that has it, or remove the character |
| LINT004 | check --lint thrash: an animation or transition moves a layout property every frame | animate `transform` or `opacity` instead |
| LINT005 | check --lint reachability: a control exists but Tab and directional navigation cannot reach it | remove `disabled`/negative `tabindex`, or show it |

The LIST messages need the list of your game, so they appear only in Unity. So do the messages about pictures.

## 10. Fix a screen that looks wrong

| You see | Reason and fix |
|---|---|
| nothing at all | the path is wrong (the Console says so), or a parent has no height: set `height: 100vh` on `body` |
| `%` height has no effect | the parent has no fixed height |
| the element is somewhere else | `position: absolute` counts from the next parent that has a `position`: add `position: relative` to it |
| the element is a little too wide | padding and border come on top of `width`: use `* { box-sizing: border-box; }` |
| a gap around the page | `body { margin: 0; }` |
| a rule has no effect | a more specific one wins (`#id` beats `.class` beats tag); of equal ones, the last wins |
| buttons look like in Windows 95 | reset them: `button { border: 0; background: none; color: inherit; font: inherit; }` |
| a text field or checkbox has a grey border that it did not have before 0.1.4 | `overflow: hidden` no longer cuts the border of the box itself: write `border: 0` |
| a picture or card content sits lower in a `button` | a button centres its content vertically, as in a browser: `display: flex; flex-direction: column; justify-content: flex-start` |
| the picture frame is missing | `border` comes after `border-image` and removes it |
| the gamepad cannot reach something | it is no control, is `disabled`, or a dialog is open |
| an item cannot be dropped anywhere | no `dragover` listener calls `PreventDefault()` |
| the gamepad picks an item up but cannot move it | the places have no `tabindex` |
| clicks get stuck | something transparent lies on top: `pointer-events: none` on it |
| one click in a list acts several times | the fill code adds a listener: use `list.OnClick` |
| C# has no effect after saving a file | the page was loaded again: connect everything in `Loaded` |
| `Get` throws | the id is missing in the HTML; the message names the nearest one |

## 11. Check the page before you finish

Do these checks in order, and fix the page before you go on:

1. **Messages.** `render` prints none.
2. **States.** Render every state that you ship. Use `--input "down submit"` for what a player does, and `--show`, `--class`, `--open` and `--check` for what C# does.
3. **Sizes.** Render at 1920x1080, 1280x800 and 2560x1080.
4. **Texts.** Try long names, big numbers and the longest language. All text must fit.
5. **Keys.** In Unity, reach every control with the arrow keys alone. The focus must always be visible, and Escape must do what a player expects.

A browser is a good reference for layout. It does not show the focus of a gamepad, `data-cancel` or your translations.

## 12. Use the command-line tool

```
htmlui.ps1 render <page.html> -o out.png [--size 1920x1080] [--time 0.5] [--input "down submit"] [--language it.txt] [--overlay box|focus|all]
htmlui.ps1 check  <page.html> [--strict] [--format text|json|sarif] [--lint clip|contrast|glyph|thrash|reachability|all]
htmlui.ps1 diff <expected.png> <actual.png> [-o diff.png] [--tolerance 2] [--fail-above 0.5]
htmlui.ps1 inspect <page.html> [--selector css] [--at x,y] [--format text|json]
htmlui.ps1 watch <page.html> -o out.png
htmlui.ps1 texts  <folder> -o <language>.txt [--code <C# folder>]
htmlui.ps1 reference -o Documentation~/css-reference.md

render, check and inspect also take: [--root folder] [--show id,...] [--class target:name,...] [--open id,...] [--check id,...]
```

The same tool also ships as a .NET tool: `dotnet tool install -g HtmlUi.Cli`, then run `htmlui`. The core layers are NuGet packages (`HtmlUi.Dom`, `HtmlUi.Css`, `HtmlUi.Text`, `HtmlUi.Layout`, `HtmlUi.Paint`, `HtmlUi.Engine`, `HtmlUi.Raster`) for Unity-free hosts.

### Draw a page: render

`render` draws the page to a PNG file and prints all messages. It ends with exit code 0 also when there are messages.

`--input` plays these steps, separated by spaces, before the picture is taken:

| Step | Does |
|---|---|
| `left right up down submit cancel` | the keys or the gamepad. The arrows only move the focus; `submit` presses the control |
| `grab` | picks up the focused draggable, or puts it down |
| `hover:X,Y`, `click:X,Y` | the pointer, in px of the picture |
| `press:X,Y`, `release` | a click in two steps |
| `drag:X,Y,TOX,TOY` | drags from one point to another and holds there; `release` drops |
| `wheel:PX` | scrolls down what is under the pointer |
| `type:some_text`, `key:Backspace` | write in the focused text field; an underscore is a space |
| `wait:SECONDS` | lets animations run |

`--time` lets the page run for that many seconds after the last step. Listeners of your game do not exist here, so nothing accepts a drop, and lists stay empty.

These options show a state that C# or a click would set. They can be repeated:

| Option | Does |
|---|---|
| `--show id` | removes `hidden` |
| `--class target:name` | adds a class to the element with that `id`, or else to every element with that tag, as in `body:lesson` |
| `--open id` | opens a dialog |
| `--check id` | checks a checkbox or radio button |

`--root` names the folder that paths starting with `/` refer to, and that no path can leave. Without it, this is the nearest folder called `ui` around the page, so that `ui/shop/shop.html` can use `../shared/base.css`. A page that is in no `ui` folder has its own folder as the root.

`--overlay box|focus|all` draws the layout over the picture: cyan border boxes, magenta padding boxes, and a yellow frame on the focused control. Use it to see why a box sits where it does, or which control has the focus.

### Compare pictures: diff

`diff` scores two same-size PNGs (percent of different pixels, mean and max error), optionally writes a visualisation with `-o` (magenta where they differ), and fails (exit 1) when the percent is above `--fail-above` (default 0). `--tolerance` (per channel, 0–255, default 2) ignores small differences. In CI:

```powershell
htmlui.ps1 render menu.html -o menu.png
htmlui.ps1 diff expected-menu.png menu.png --fail-above 0.5
```

### Ask why: inspect

`inspect` loads a page with a cascade trace on and describes one element: its box, its computed style, the rules that matched it (specificity, order, origin), the winning declarations, and its custom properties. Ask by `--selector "#play"` or by point `--at 960,540` (the element a click there would hit). `--format json` gives the same as JSON for scripts.

### Watch a page: watch

`watch` renders once, then renders again after every burst of saves under the page's root folder (debounced, 300 ms), until Ctrl-C. Works with any image viewer that reloads changed files; no Unity needed.

### Test a page in a build: check

`check` prints messages and sets the exit code: 0 without errors, 1 with errors, 64 for a wrong command line. With `--strict`, warnings give exit code 2.

`check` shows the page at 1920x1080 and reads the HTML, the CSS, the links and the fonts. It sees only the state that is shown, and a rule that matches no element is not tested: use the state options for dialogs, hidden parts and classes that C# adds. For a build:

```powershell
htmlui.ps1 check pause.html --strict
```

`--format json` and `--format sarif` write the messages as JSON or SARIF instead of lines, so editors and CI step summaries can annotate them; the exit codes stay the same.

`--lint` adds opt-in warnings for things that render but behave badly (see [section 9](#9-fix-messages-by-code) for the codes):

| Lint | Warns when |
|---|---|
| `clip` | content overflows its box with `overflow: visible`, so it spills instead of scrolling |
| `contrast` | text colour is too close to the solid colours behind it (WCAG ratio, 4.5 or 3 for large text) |
| `glyph` | no font in the chain can draw a character, so it shows as a box |
| `thrash` | an animation or transition moves a layout property every frame |
| `reachability` | a focusable control cannot be reached by Tab or directional navigation |

`--lint all` runs every lint. Lints never fail a build by themselves; use `--strict` for that.

### Collect texts and write the reference

`texts` writes or updates a translation file; see [Translate a page](#translate-a-page-into-several-languages).

`reference` writes `css-reference.md` from the property definitions. You need it only when you change HtmlUi itself.

The tests of HtmlUi load every page in [`examples`](examples) and every page of this guide, and fail when one of them gives a message.
