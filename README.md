# HtmlUi

HtmlUi lets you write Unity user interfaces (UI) in regular HTML and CSS. It reads, lays out, animates and draws your pages itself, without a
webview, JavaScript, uGUI widgets or UI Toolkit. Where a browser page would use a script, you use C#.

This page is for Unity developers who want to try HtmlUi. It shows what you need, how to install it and how to put a first button on screen.

## Built with AI assistance

HtmlUi and this repository are AI-assisted. Local AI models were used heavily to build them. To aid ourselves in the development of this package,
we used, in this order:

1. Qwen 3.8 Flash Next (Q4 quantization)
2. Qwen 4.0 35B (Q8)
3. Mistral Nemochonk Nano 5 Preview (MXFP4)

The architecture was reviewed by the author and by peers. It was also guided by reading and strictly following all of these .NET architecture
e-books:

- *Software Architecture with C# 12 and .NET 8* (fourth edition), Gabriel Baptista and Francesco Abbruzzese
- *Ultimate C# for Cross Platform App Development*, Anderson Meneses
- *Clean Architecture with .NET*, Dino Esposito

## What you get

- **Layout:** block, inline, flexbox and CSS grid, designed at one size and scaled to every screen.
- **Looks:** gradients, shadows, glowing text, picture frames with `border-image`, group opacity, transitions and keyframe animations.
- **Controls:** buttons, sliders, checkboxes, text fields, dropdowns, tabs and dialogs. All of them work with mouse, keyboard and gamepad.
- **Lists:** rows that follow your game data by key, and virtual lists for thousands of items.
- **Drag and drop:** with the mouse, the keyboard and the gamepad.
- **Work on pages:** reload while the game runs, messages with file and line, translation files, and a command-line tool that draws a page without Unity.

HtmlUi supports a part of HTML and CSS, not all of it. It reports what it does not know. The [guide](Documentation~/guide.md#8-check-which-html-and-css-you-can-use)
lists what is missing and what to use instead.

## What it looks like

The command-line renderer of HtmlUi drew these pictures from the pages in [Documentation~/examples](Documentation~/examples):

![A main menu with the Play button focused](Documentation~/images/menu.png)

| Settings | HUD |
|---|---|
| ![A settings panel with sliders, a checkbox and a text field](Documentation~/images/settings.png) | ![A game HUD with a health bar, score and item slots](Documentation~/images/hud.png) |

| Drag and drop | Picture frames |
|---|---|
| ![An inventory where the sword is dragged to the hand slot](Documentation~/images/drag-inventory.png) | ![Panels and buttons of many sizes framed by one picture](Documentation~/images/panel-frames.png) |

## Requirements

You need:

- **Unity 7**, with .NET 10 and C# 14. Unity 7 is still a prerelease. HtmlUi was developed on version 7000.0.0b2 on Windows.
- The **Input System** package.

HtmlUi was developed with the Universal Render Pipeline. Other platforms and IL2CPP are not verified. On
Android and the web, pages must be [loaded from memory](Documentation~/guide.md#load-pages-from-memory). HtmlUi does not work on Unity 6 or older.

## Install

### Install from the tarball (no Git settings)

1. Download `com.htmlui-<version>.tgz` from the [GitHub Release](https://github.com/scippo97sensibleproductions/HtmlUi/releases) for your version, for example `com.htmlui-0.1.4.tgz`.
2. In the Package Manager, choose **Add package from tarball** and pick the file.
3. Wait for the import. The Package Manager lists HtmlUi; the Console shows one notice that the tarball has no signature. That is expected.

This route changes nothing in your Git configuration. It is verified on Unity 7000.0.0b2.

> **Only the Git URL route needs this: this repository uses SHA-256.**
> Without one Git setting, the Package Manager fails with
> `fatal: mismatched algorithms: client sha1; server sha256`.

### Why SHA-256

The author prefers the extra security where it is available. SHA-1, the default in Git, has known practical collisions. SHA-256 gives a much
larger margin, also with future quantum and AI-assisted computing in mind. It protects the integrity of the Git history. It does not sign the
package or prove who wrote it.

### Install from the Git URL

Unity fetches into an empty repository that uses your Git default, which is SHA-1. Change the default before you add the package. You need a
Git version that supports SHA-256; this was tested with 2.54.

1. Run:

```powershell
git config --global init.defaultObjectFormat sha256
```

2. In the Package Manager, choose **Add package from git URL** and enter `https://github.com/scippo97sensibleproductions/HtmlUi.git#v0.1.4`.
3. If the error stays, restart Unity Hub and the Editor.

The setting applies to your user, not only to this package:

- Every new `git init` creates a SHA-256 repository. For a SHA-1 one, use `git init --object-format=sha1`.
- Other Git packages from SHA-1 repositories can then fail with the reverse error.

To undo it:

```powershell
git config --global --unset init.defaultObjectFormat
```

Unity can fetch the package again only while the setting is on, for example after you delete the `Library` folder or change the version. Every
person and build machine that resolves your project needs it too.

### Install by copying the folder

Clone this repository (a normal `git clone` detects SHA-256 by itself) and copy the folder to `Packages/com.htmlui` in your project.
Leave out the `.git` folder if your project is under version control.

## Show your first page

Start with HtmlUi installed and a scene open.

1. Create the file `Assets/StreamingAssets/ui/hello.html` with this page, which shows one button in the middle of the screen:

```html
<!doctype html>
<html>
<head><style>
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center; }
  button { padding: 20px 60px; font-size: 40px; transition: scale .1s; }
  button:focus { scale: 1.1; }
</style></head>
<body data-focus-on-hover><button id="hello" autofocus>HELLO</button></body>
</html>
```

2. Add the component **HtmlUiView** to an object in the scene.
3. Set **Page** on the component to `hello.html`.
4. In your script, use this line to run code when the button is clicked. Here `view` is your `HtmlUiView`:

```csharp
view.Loaded += v => v.Current.Get("hello").OnClick(() => Debug.Log("Hello"));
```

5. Press Play, then click the button. The Console shows `Hello`.

You can change the page while the game runs. HtmlUi reloads it when you save.

## Run the tests

The tests run outside the Editor. You need the .NET 10 SDK. Run them from the repository folder:

```powershell
.\Tools~\test.ps1
```

The `Unity` and `UnityEditor` projects in `Tools~/build` also need an installed Editor and a project with the Input System. Pass
`-p:UnityManaged=...` and `-p:ScriptAssemblies=...` to point them at yours.

Other scripts in `Tools~`:

| Script | Does |
|---|---|
| `htmlui.ps1` | draws and checks pages without Unity; see [section 12 of the guide](Documentation~/guide.md#12-use-the-command-line-tool) |
| `test.ps1 -Layer <name>` | runs the tests of one layer; `-Filter <text>` runs those whose name contains a text |
| `bench.ps1` | runs the benchmarks |
| `capture-layout.ps1` | captures the browser layouts again that the conformance tests compare with |

## License

HtmlUi uses the [HtmlUi Community License](LICENSE.md). It is source-available, not open source. This table is a summary, and the license
text is what counts:

| Your use | What you need |
|---|---|
| Non-commercial | Nothing more. It is free. |
| Commercial, revenue under USD 1 million | Free, if you show the credit "Uses HtmlUi by Scippo97 Sensible Productions". |
| Commercial, revenue of USD 1 million or more | A separate license. Ask for it first. |

Some files have their own licenses. See [NOTICE.md](NOTICE.md).

## Next steps

- [Documentation site](https://scippo97sensibleproductions.github.io/HtmlUi/): the guide with live demos, a searchable CSS reference and the messages.
- [Guide](Documentation~/guide.md): how to write a screen, with complete examples.
- [CSS reference](Documentation~/css-reference.md): every property and value that works.
- [Architecture](Documentation~/architecture.md): how the package is built, if you want to change it.
- [Changelog](CHANGELOG.md): what each version contains.
- [Contributing](CONTRIBUTING.md): read this before you send a change.
