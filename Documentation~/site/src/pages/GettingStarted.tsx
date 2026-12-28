import * as React from 'react';
import { ArrowRight, Check, Download, FileCode2, Play } from 'lucide-react';
import { Button } from '@/components/ui/button';
import {Callout, CodeBlock, DataTable, InlineCode, P, PageHeader, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { GITHUB, VERSION } from '@/config/site';

/* Getting started rebuilt as a friction-logged walkthrough: install is a
   numbered procedure with a verify, the first button and the pause menu each
   carry full code, and the failure each step prevents is shown beside it.
   Sources: README.md (install, first page) + guide.md §1-2, kept in sync. */

const HELLO_HTML = `<!doctype html>
<html>
<head><style>
  body { display: flex; align-items: center; justify-content: center; }
  button { padding: 20px 60px; font-size: 40px; transition: scale .1s; }
  button:focus { scale: 1.1; }
</style></head>
<body data-focus-on-hover><button id="hello" autofocus>HELLO</button></body>
</html>`;

const HELLO_CS = `// view is your HtmlUiView component
view.Loaded += v => v.Current.Get("hello").OnClick(() => Debug.Log("Hello"));`;

const PAUSE_HTML = `<!doctype html>
<html lang="en">
<head>
<title>Pause</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  :root { --accent: #ffb000; }
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center;
         background: rgba(0, 0, 0, .7); color: #fff; font: 32px sans-serif; }
  .menu { display: flex; flex-direction: column; gap: 16px; width: 480px; }
  h1 { margin: 0 0 24px; font-size: 72px; }
  button { height: 80px; padding: 0 32px; border: 0; background: #222; color: #fff;
           font: inherit; text-align: left; transition: transform .12s; }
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
</html>`;

const PAUSE_CS = `using HtmlUi.Engine;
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

    // Runs after the first load and after every reload: the page is new,
    // so connect everything again here.
    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;
        page.Get("resume").OnClick(() => view.Visible = false);
        page.Get("quit").OnClick(Application.Quit);
    }
}`;

function HelloDemo() {
  const [clicked, setClicked] = React.useState(false);
  return (
    <div className="flex h-40 items-center justify-center border border-metro-border bg-metro-surface">
      <button type="button" onClick={() => setClicked(true)}
        className="bg-[#222222] px-14 py-5 text-[22px] font-bold text-white transition-transform duration-100 focus:outline-none focus:scale-110">
        HELLO
      </button>
      <span className="ml-4 font-mono text-[11px] text-metro-text-secondary">
        {clicked ? 'Console: Hello (what C# would print)' : 'Click the button — in Unity this prints “Hello”.'}
      </span>
    </div>
  );
}

export default function GettingStarted() {
  const [checked, setChecked] = React.useState<boolean[]>([false, false, false, false, false]);
  const done = checked.filter(Boolean).length;
  const toggle = (i: number, v: boolean) => setChecked((c) => c.map((x, j) => (j === i ? v : x)));

  return (
    <div>
      <PageHeader
        eyebrow="Start · First screen"
        title="Getting started"
        lead="Install HtmlUi into a Unity 7 project, show one button, then build a pause menu that mouse, keyboard and gamepad all drive. Each step ends with what you should see; if a step fails, the fix is beside it."
        accent="#00A5A5"
      />

      <SectionHeader accent="#0078D7" icon={<Download size={16} strokeWidth={1.5} />}>Requirements — check before you install</SectionHeader>
      <DataTable
        head={['You need', 'Why']}
        rows={[
          ['Unity 7 (7000.0.0b2 tested on Windows)', 'Targets .NET 10 / C# 14. Unity 7 is still a prerelease; HtmlUi does not work on Unity 6 or older.'],
          ['Input System package', 'The only package dependency (com.unity.inputsystem 1.0.0).'],
          ['URP (as developed)', 'Developed with the Universal Render Pipeline. Other pipelines, platforms and IL2CPP are not verified.'],
          ['Git with SHA-256 support (tested 2.54)', 'Required for the git-URL install below; without it the Package Manager fails (see Install).'],
          ['.NET 10 SDK (for the CLI and tests)', 'Optional for playing in Unity; required for htmlui.ps1 check/render and Tools~/test.ps1.'],
        ]}
      />
      <P>
        <strong className="text-metro-text">Escape hatch:</strong> not on Unity 7 yet? You can still read every page, run{' '}
        <InlineCode>htmlui.ps1 check</InlineCode> on your files, and render them to PNG with the .NET SDK alone — no Editor needed.
        Start at <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink>.
      </P>

      <SectionHeader accent="#D83B01" icon={<Download size={16} strokeWidth={1.5} />}>Install, step by step</SectionHeader>
      <Callout tone="orange" title="Read this first: this repository uses SHA-256">
        <p>
          Without one Git setting, the Package Manager fails with{' '}
          <code className="mx-1 bg-metro-surface px-1.5 py-0.5 font-mono text-[12px] text-metro-text">fatal: mismatched algorithms: client sha1; server sha256</code>.
          Unity fetches into an empty repository that uses your Git default (SHA-1), so change the default before adding the package.
          You need a Git version that supports SHA-256 (tested with 2.54).
        </p>
      </Callout>
      <Procedure
        title="install from the git URL"
        steps={[
          <>Run <InlineCode>git config --global init.defaultObjectFormat sha256</InlineCode> in a terminal.</>,
          <>In Unity: <strong className="text-metro-text">Window → Package Manager → + → Add package from git URL</strong>, and enter the URL below.</>,
          <>Wait for the import. If the SHA-256 error stays, restart Unity Hub and the Editor, then retry.</>,
        ]}
        verify="the Package Manager lists HtmlUi (com.htmlui) with no error, and the Console shows no mismatched-algorithms message."
      />
      <CodeBlock language="powershell" code={`git config --global init.defaultObjectFormat sha256`} />
      <CodeBlock language="text" code={`https://github.com/scippo97sensibleproductions/HtmlUi.git#v${VERSION}`} />
      <P>
        The setting applies to your user, not only to this package: every new <InlineCode>git init</InlineCode> becomes SHA-256
        (use <InlineCode>git init --object-format=sha1</InlineCode> for a SHA-1 repo), and other SHA-1 Git packages can fail the other way.
        Undo it with <InlineCode>git config --global --unset init.defaultObjectFormat</InlineCode>. Unity can fetch the package again only
        while the setting stays on — for example after you delete <InlineCode>Library</InlineCode>. Every person and build machine that
        resolves your project needs the same setting.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'Install path',
            wrong: <>Adding the package <em>before</em> the git setting — Unity fetches into an empty SHA-1 repo and fails with the mismatched-algorithms error every time.</>,
            right: <>Set <InlineCode>init.defaultObjectFormat sha256</InlineCode> first, then add the URL. Restart Hub/Editor only if the error stays.</>,
          },
          {
            title: 'No git changes wanted?',
            wrong: <>Hand-editing <InlineCode>manifest.json</InlineCode> with a guessed URL or version.</>,
            right: <>Clone the repo (a normal <InlineCode>git clone</InlineCode> detects SHA-256 by itself) and copy the folder to <InlineCode>Packages/com.htmlui</InlineCode>. Leave out <InlineCode>.git</InlineCode> if your project is under version control.</>,
          },
        ]}
      />
      <Callout tone="blue" title="Install without changing Git settings">
        <p>
          Clone this repository and copy the folder to <InlineCode>Packages/com.htmlui</InlineCode> in your project.
          Leave out the <InlineCode>.git</InlineCode> folder if your project is under version control.
        </p>
      </Callout>

      <SectionHeader accent="#107C10" icon={<FileCode2 size={16} strokeWidth={1.5} />}>Show your first page</SectionHeader>
      <Procedure
        title="one button on screen"
        steps={[
          <>Create <InlineCode>Assets/StreamingAssets/ui/hello.html</InlineCode> with the page below. It shows one centred button.</>,
          <>Add the <strong className="text-metro-text">HtmlUiView</strong> component to an object in the scene.</>,
          <>Set <strong className="text-metro-text">Page</strong> on the component to <InlineCode>hello.html</InlineCode>.</>,
          <>In your script, use the line below (<InlineCode>view</InlineCode> is your HtmlUiView) to run code on click.</>,
          <>Press Play, then click the button.</>,
        ]}
        verify="the Console shows Hello. Editing the file while the game runs reloads it in place — save and watch the button update without stopping Play."
      />
      <HelloDemo />
      <CodeBlock code={HELLO_HTML} language="html" />
      <CodeBlock code={HELLO_CS} language="csharp" />
      <WrongRight
        pairs={[
          {
            title: 'Where the page lives',
            wrong: <>A page in <InlineCode>Assets/</InlineCode> or loose on disk — the loader reads from <InlineCode>StreamingAssets/ui</InlineCode>, so the view finds nothing and the screen stays empty (the console says so).</>,
            right: <><InlineCode>Assets/StreamingAssets/ui/hello.html</InlineCode>, with <InlineCode>Page = "hello.html"</InlineCode> (page-relative; <InlineCode>/</InlineCode> resolves from the ui folder).</>,
          },
          {
            title: 'Behaviour in the page or in C#?',
            wrong: <><InlineCode>{'<script>'}</InlineCode> or <InlineCode>onclick=""</InlineCode> — reported (HTML006/HTML007) and ignored. No JavaScript runs in the game.</>,
            right: <><InlineCode>page.Get("hello").OnClick(...)</InlineCode> in C#, connected inside <InlineCode>Loaded</InlineCode> so it survives hot reload.</>,
          },
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<Play size={16} strokeWidth={1.5} />}>Build a complete pause menu</SectionHeader>
      <P>
        Save this as <InlineCode>StreamingAssets/ui/pause.html</InlineCode> and put <InlineCode>PauseScreen.cs</InlineCode> on the same
        GameObject as an HtmlUiView whose Page is <InlineCode>pause.html</InlineCode>. Mouse, touch, keyboard and gamepad work without
        further code (arrows, WASD, Enter, Space, Escape).
      </P>
      <Procedure
        title="pause menu, end to end"
        steps={[
          <>Save the pause page below. Note the three lines that make it work: <InlineCode>autofocus</InlineCode> on Resume, <InlineCode>data-cancel="resume"</InlineCode> on <InlineCode>&lt;body&gt;</InlineCode>, and <InlineCode>data-focus-on-hover</InlineCode> for one highlight.</>,
          <>Put <InlineCode>PauseScreen.cs</InlineCode> on the same GameObject; it subscribes to <InlineCode>Loaded</InlineCode> once in <InlineCode>Awake</InlineCode>.</>,
          <>Wire Resume → <InlineCode>view.Visible = false</InlineCode> and Quit → <InlineCode>Application.Quit</InlineCode> inside <InlineCode>OnLoaded</InlineCode>.</>,
          <>Run <InlineCode>htmlui.ps1 check pause.html</InlineCode>, then render with <InlineCode>--input "right submit"</InlineCode> and <InlineCode>--input "submit cancel"</InlineCode>.</>,
        ]}
        verify="check prints nothing; arrows move the amber block; Escape hides the menu with the page still loaded; saving the file mid-game keeps the menu working because handlers reconnect in Loaded."
      />
      <CodeBlock code={PAUSE_HTML} language="html" />
      <CodeBlock code={PAUSE_CS} language="csharp" />
      <P>
        Hide with <InlineCode>view.Visible = false</InlineCode> to keep the page loaded (menus over gameplay);{' '}
        <InlineCode>view.enabled = false</InlineCode> unloads it, and enabling again reloads and raises <InlineCode>Loaded</InlineCode>.
        CSS can also live in its own file: add <InlineCode>&lt;link rel="stylesheet" href="pause.css"&gt;</InlineCode> to the{' '}
        <InlineCode>&lt;head&gt;</InlineCode> — several CSS files can work together, and several pages can share one.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'External CSS',
            wrong: <><InlineCode>&lt;link rel="stylesheet" href="pause.css" media="screen"&gt;</InlineCode> — the <InlineCode>media</InlineCode> attribute reports LOAD004.</>,
            right: <>Put <InlineCode>@media</InlineCode> inside the stylesheet. Only <InlineCode>@media</InlineCode>, <InlineCode>@keyframes</InlineCode> and <InlineCode>@font-face</InlineCode> at-rules exist.</>,
          },
          {
            title: 'Closing a menu',
            wrong: <><InlineCode>view.enabled = false</InlineCode> — unloads the page; re-enabling reloads it and every handler must reconnect.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> — hidden but still loaded; no reload, <InlineCode>Loaded</InlineCode> does not fire.</>,
          },
        ]}
      />

      <SectionHeader accent="#107C10" icon={<Check size={16} strokeWidth={1.5} />}>First-day friction log — tick each step as you pass it</SectionHeader>
      <P>Work through this page top to bottom, ticking each checkpoint. Stop at the first unchecked item and fix it — later steps assume it.</P>
      <div className="my-4 border border-metro-border bg-metro-card">
        {[
          ['Package imported', 'Package Manager shows com.htmlui, no SHA-256 error.'],
          ['First button clicked', 'Console shows Hello from hello.html in StreamingAssets/ui.'],
          ['Pause menu driven by arrows', 'Amber block moves; Escape hides the menu (still loaded).'],
          ['Hot reload survived', 'Save pause.html during Play; menu still works (handlers in Loaded).'],
          ['Outside-Unity proof', 'htmlui.ps1 check prints nothing; render --input states look right.'],
        ].map(([label, detail], i) => (
          <div key={label} className="flex items-start gap-3 border-b border-metro-border-subtle px-4 py-3 last:border-b-0">
            <input id={`gs-check-${i}`} type="checkbox" checked={checked[i]} onChange={(e) => toggle(i, e.target.checked)} className="mt-0.5 size-4 shrink-0 accent-[#0078D7]" />
            <label htmlFor={`gs-check-${i}`} className="cursor-pointer">
              <span className={checked[i] ? 'block text-[13px] font-bold text-metro-text line-through opacity-70' : 'block text-[13px] font-bold text-metro-text'}>{label}</span>
              <span className="block text-[12px] leading-relaxed text-metro-text-secondary">{detail}</span>
            </label>
          </div>
        ))}
        <div className="border-t border-metro-border-subtle px-4 py-3">
          <div className="h-2.5 w-full bg-metro-card-hover"><div className="h-full bg-[#107C10] transition-all duration-300" style={{ width: `${(done / 5) * 100}%` }} /></div>
          <p className="mt-1.5 font-mono text-[11px] text-metro-text-secondary">{done} of 5 checkpoints. {done === 5 ? 'All passed — build the three screens next.' : 'Stop and fix the first unchecked item.'}</p>
        </div>
      </div>

      <div className="mt-6 flex flex-wrap gap-2">
        <Button asChild><a href="#/tutorials" className="no-underline">Build the three screens <ArrowRight size={16} strokeWidth={1.5} /></a></Button>
        <Button asChild variant="secondary"><a href="#/full-guide" className="no-underline">Continue to the complete guide</a></Button>
        <Button asChild variant="secondary"><a href={GITHUB} target="_blank" rel="noreferrer">Full README on GitHub</a></Button>
      </div>
    </div>
  );
}
