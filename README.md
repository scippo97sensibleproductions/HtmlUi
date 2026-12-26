# HtmlUi

HtmlUi lets you write Unity user interfaces (UI) in regular HTML and CSS. It reads, lays out, animates and draws your pages itself, without a
webview, JavaScript, uGUI widgets or UI Toolkit. Where a browser page would use a script, you use C#.

This page is for Unity developers who want to try HtmlUi. It shows what you need, how to install it and how to put a first button on screen.

## Built with AI assistance

HtmlUi and this repository are AI-assisted. Local AI models were used heavily to build them.

## What it looks like

The command-line renderer of HtmlUi drew these pictures from the pages in [Documentation~/examples](Documentation~/examples):

![A main menu with the Play button focused](Documentation~/images/menu.png)

| Settings | HUD |
|---|---|
| ![A settings panel with sliders, a checkbox and a text field](Documentation~/images/settings.png) | ![A game HUD with a health bar, score and item slots](Documentation~/images/hud.png) |

## Requirements

You need:

- **Unity 7**, with .NET 10 and C# 14. Unity 7 is still a prerelease. HtmlUi was developed on version 7000.0.0b2 on Windows.
- The **Input System** package.

HtmlUi was developed with the Universal Render Pipeline. Other platforms and IL2CPP are not verified. HtmlUi does not work on Unity 6 or
older.

## Install

Choose one of these ways:

- In the Package Manager, choose **Add package from git URL** and enter the URL of this repository.
- Copy this folder to `Packages/com.htmlui` in your project.

## Show your first page

Start with HtmlUi installed and a scene open.

1. Create the file `Assets/StreamingAssets/ui/hello.html` with this page, which shows one button in the middle of the screen:

```html
<!doctype html>
<html>
<head><style>
  body { display: flex; align-items: center; justify-content: center; }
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

Useful scripts in `Tools~`: `htmlui.ps1` runs the command-line tool (check/render a page without Unity, collect its texts, regenerate the CSS reference — see section 12 of the
[guide](Documentation~/guide.md)); `test.ps1 -Layer <name>` runs one part of the suite; `capture-layout.ps1` refreshes the browser captures used by the conformance tests.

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

- [Guide](Documentation~/guide.md): how to write a screen, with complete examples.
- [CSS reference](Documentation~/css-reference.md): every property and value that works.
- [Architecture](Documentation~/architecture.md): how the package is built, if you want to change it.
- [Changelog](CHANGELOG.md): what each version contains.
- [Contributing](CONTRIBUTING.md): read this before you send a change.
