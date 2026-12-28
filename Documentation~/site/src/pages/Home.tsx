import { ArrowRight, Braces, Code2, Gamepad2, ImageIcon, Languages, MonitorPlay, RefreshCw, TerminalSquare, Wrench, Zap } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import {CodeBlock, InlineCode, MetroTile, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { GITHUB, VERSION } from '@/config/site';
import { ROUTES } from '@/app/routing/routes';

const HELLO = `<!doctype html>
<html>
<head><style>
  body { display: flex; align-items: center; justify-content: center; }
  button { padding: 20px 60px; font-size: 40px; transition: scale .1s; }
  button:focus { scale: 1.1; }
</style></head>
<body data-focus-on-hover><button id="hello" autofocus>HELLO</button></body>
</html>`;

const SCREENSHOTS = [
  { id: 'menu', label: 'Main menu', src: 'images/menu.png', alt: 'A main menu with the Play button focused, drawn by the HtmlUi command-line renderer', accent: '#0078D7' },
  { id: 'settings', label: 'Settings', src: 'images/settings.png', alt: 'A settings panel with sliders, a checkbox and a text field', accent: '#6B2C91' },
  { id: 'hud', label: 'HUD', src: 'images/hud.png', alt: 'A game HUD with a health bar, score and item slots', accent: '#107C10' },
] as const;

export default function Home() {
  return (
    <div>
      {/* Hero */}
      <header className="border border-metro-border bg-metro-surface">
        <div className="bg-[#0078D7] p-6 text-white sm:p-8">
          <div className="mb-3 flex flex-wrap items-center gap-2">
            <Badge variant="neutral" className="bg-black/25 text-white">Unity package</Badge>
            <span className="font-mono text-[11px] text-white/80">v{VERSION}</span>
          </div>
          <h1 className="text-3xl font-extrabold uppercase leading-[1.05] tracking-[-0.5px] sm:text-4xl">
            HtmlUi
          </h1>
          <p className="mt-3 max-w-xl text-[15px] leading-relaxed text-white/85">
            HtmlUi renders regular HTML and CSS files as Unity UI. The engine parses each page, computes its layout,
            animates transitions and draws the result to a texture. It does not embed a browser, and it does not run
            JavaScript in the game. It also does not use uGUI widgets or UI Toolkit. Behaviour that a web page would
            implement in a script, you implement in C#.
          </p>
          <div className="mt-5 flex flex-wrap gap-2">
            <Button asChild variant="secondary" className="border-white/60 text-white hover:bg-white/10 hover:text-white">
              <DocLink to="getting-started" className="text-white no-underline">Get started <ArrowRight size={16} strokeWidth={1.5} /></DocLink>
            </Button>
            <Button asChild variant="secondary" className="border-white/60 text-white hover:bg-white/10 hover:text-white">
              <DocLink to="showcase" className="text-white no-underline">See it working</DocLink>
            </Button>
            <Button asChild variant="ghost" className="text-white hover:bg-white/10 hover:text-white">
              <a href={GITHUB} target="_blank" rel="noreferrer">GitHub</a>
            </Button>
          </div>
        </div>
        <div className="grid grid-cols-2 divide-x divide-metro-border-subtle font-mono text-[11px] uppercase tracking-wider text-metro-text-secondary sm:grid-cols-4">
          {[['Unity', '7'], ['Runtime', '.NET 10 · C# 14'], ['Inputs', 'Mouse · keys · pad'], ['JavaScript', 'None — C# instead']].map(([k, v]) => (
            <div key={k} className="px-4 py-3">
              <span className="block text-metro-text-disabled">{k}</span>
              <span className="text-metro-text">{v}</span>
            </div>
          ))}
        </div>
      </header>

      {/* What it draws — real renderer output from Documentation~/examples */}
      <SectionHeader accent="#D83B01" icon={<MonitorPlay size={18} strokeWidth={1.5} />}>Drawn by HtmlUi itself</SectionHeader>
      <p className="mb-4 text-[14px] leading-relaxed text-metro-text-body">
        The command-line renderer drew these pictures from the example pages in
        <code className="mx-1 bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">Documentation~/examples</code>.
        The renderer runs the same parsing, layout and paint code as Unity. A page that renders here renders in your
        game, and the same file opens unchanged in a desktop browser.
      </p>
      <Tabs defaultValue="menu" className="border border-metro-border bg-metro-card">
        <TabsList className="flex w-full">
          {SCREENSHOTS.map((s) => <TabsTrigger key={s.id} value={s.id} className="flex-1">{s.label}</TabsTrigger>)}
        </TabsList>
        {SCREENSHOTS.map((s) => (
          <TabsContent key={s.id} value={s.id}>
            <img src={s.src} alt={s.alt} className="block w-full" />
            <p className="border-t border-metro-border px-4 py-2 font-mono text-[11px] text-metro-text-secondary">
              examples/{s.id}.html — rendered at 1920×1080, no browser involved
            </p>
          </TabsContent>
        ))}
      </Tabs>

      {/* Feature tiles, one accent per domain (style guide §11) */}
      <SectionHeader accent="#0078D7" icon={<Zap size={18} strokeWidth={1.5} />}>What the engine does</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2 lg:grid-cols-3">
        <MetroTile color="#0078D7" icon={<Braces size={16} strokeWidth={1.5} />} title="Real HTML & CSS">
          HtmlUi parses HTML, applies the CSS cascade, and performs block, inline, flex and positioned layout, with transitions and keyframes. For layout and paint questions, the browser is the reference.
        </MetroTile>
        <MetroTile color="#00A5A5" icon={<Gamepad2 size={16} strokeWidth={1.5} />} title="One input model">
          Mouse, touch, keyboard and gamepad input works through one focus model. Dialogs, sliders, text fields and forms need no extra setup code.
        </MetroTile>
        <MetroTile color="#6B2C91" icon={<Wrench size={16} strokeWidth={1.5} />} title="C# does the behaviour">
          <code className="font-mono text-white">page.Get("resume").OnClick(…)</code> connects a click to your code. CSS controls appearance; C# controls behaviour.
        </MetroTile>
        <MetroTile color="#D83B01" icon={<Code2 size={16} strokeWidth={1.5} />} title="Coded diagnostics">
          Unknown tags, properties and values produce coded messages (HTML001…, CSS010…) with a hint saying what to write instead. HtmlUi does not ignore unsupported input silently.
        </MetroTile>
        <MetroTile color="#107C10" icon={<ImageIcon size={16} strokeWidth={1.5} />} title="Pictures & video">
          Files next to the page, plus runtime textures (including video) registered from C# and shown as <code className="font-mono text-white">runtime:name</code>.
        </MetroTile>
        <MetroTile color="#E81123" icon={<RefreshCw size={16} strokeWidth={1.5} />} title="Hot reload">
          Save a page while the game runs in the Editor and it reloads in place. A static page costs one textured quad.
        </MetroTile>
      </div>

      <SectionHeader accent="#107C10" icon={<TerminalSquare size={16} strokeWidth={1.5} />}>Show your first page in one file</SectionHeader>
      <CodeBlock code={HELLO} language="html" />
      <div className="flex flex-wrap gap-2">
        <Button asChild><DocLink to="getting-started" className="no-underline">Install &amp; run it <ArrowRight size={16} strokeWidth={1.5} /></DocLink></Button>
        <Button asChild variant="secondary"><DocLink to="full-guide" className="no-underline">Read the complete guide</DocLink></Button>
      </div>

      <SectionHeader accent="#0078D7" icon={<Braces size={18} strokeWidth={1.5} />}>Browse the documentation</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {/* Derived from the route catalog — the same data as the sidebar,
            so the grid can never link to a dead or missing page. */}
        {ROUTES.filter((r) => r.id !== 'home').map((r) => (
          <a key={r.id} href={`#/${r.id}`} className="group bg-metro-card p-4 transition-colors duration-150 hover:bg-metro-card-hover">
            <span className="mb-1 flex items-center gap-2 text-[12px] font-bold uppercase tracking-wider text-metro-text">
              <span className="size-2" style={{ background: r.accent }} />{r.label}
              <ArrowRight size={14} strokeWidth={1.5} className="ml-auto text-metro-text-secondary transition-transform duration-150 group-hover:translate-x-0.5 group-hover:text-white" />
            </span>
            <span className="block text-[13px] leading-relaxed text-metro-text-secondary">{r.blurb}</span>
          </a>
        ))}
      </div>

      <SectionHeader accent="#0078D7" icon={<Zap size={18} strokeWidth={1.5} />}>Your first screen in five steps</SectionHeader>
      <Procedure
        title="show one button, then a pause menu"
        steps={[
          <>Install HtmlUi (SHA-256 git setting first — <DocLink to="getting-started">Getting started</DocLink> walks it with verifies).</>,
          <>Create <InlineCode>Assets/StreamingAssets/ui/hello.html</InlineCode> with the one-file page above; add <InlineCode>HtmlUiView</InlineCode>, set <InlineCode>Page</InlineCode>.</>,
          <>Wire inside <InlineCode>Loaded</InlineCode>: <InlineCode>page.Get("hello").OnClick(...)</InlineCode>. Press Play — the Console shows the click.</>,
          <>Grow it into the pause menu (flex column, <InlineCode>:focus</InlineCode> shift, <InlineCode>data-cancel</InlineCode>) and drive it with arrows alone.</>,
          <>Prove it outside Unity: <InlineCode>htmlui.ps1 check</InlineCode> silent, then <InlineCode>render --input "right submit"</InlineCode>.</>,
        ]}
        verify="one button on screen in Unity, a pause menu the pad can drive end to end, and a clean CLI check — the loop every later page assumes."
      />
      <WrongRight
        pairs={[
          {
            title: 'Scripts in the page',
            wrong: <><InlineCode>{'<script>'}</InlineCode> / <InlineCode>onclick=""</InlineCode> — reported (HTML006/HTML007) and ignored. No JavaScript runs in the game.</>,
            right: <>Behaviour in C# via <InlineCode>OnClick</InlineCode>/<InlineCode>AddEventListener</InlineCode>, connected in <InlineCode>Loaded</InlineCode> so hot reload keeps working.</>,
          },
          {
            title: 'Sizes per resolution',
            wrong: <>Different layouts per screen size, or positions computed in C# — every new resolution is a new bug hunt.</>,
            right: <>Design once at 1920×1080 px; the engine scales (<InlineCode>min(deviceW/designW, deviceH/designH)</InlineCode>) with no letterbox bars.</>,
          },
          {
            title: 'Trusting the browser only',
            wrong: <>Opening the file in a browser and calling it done — it cannot prove pad reachability, cancel paths or translation fit.</>,
            right: <><InlineCode>check</InlineCode> + <InlineCode>render --input</InlineCode> from the CLI, then Play. Same code path in both.</>,
          },
        ]}
      />
      <P>
        New here? Start at <DocLink to="getting-started">Getting started</DocLink>, build the{' '}
        <DocLink to="tutorials">three screens</DocLink>, then read the{' '}
        <DocLink to="full-guide">Visual guide</DocLink> chapter by chapter. Returning? The{' '}
        <DocLink to="css-reference">CSS reference</DocLink> and the{' '}
        <DocLink to="diagnostics">diagnostic decoder</DocLink> answer most questions in seconds.
      </P>

      <SectionHeader accent="#00A5A5" icon={<Languages size={18} strokeWidth={1.5} />}>Also in the box</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-3">
        {[
          ['CLI tool', 'Check a page and render it to PNG without Unity. See guide §12.'],
          ['Translation', 'Whole-page translation from one text file; a command collects the texts.'],
          ['Templates', 'Fill lists from C# with <template> copies, player text only via TextContent.'],
        ].map(([t, d], i) => (
          <div key={t} className="bg-metro-card p-4">
            <div className="mb-1 flex items-center gap-2 text-[12px] font-bold uppercase tracking-wider text-metro-text">
              <span className="size-2" style={{ background: ['#00A5A5', '#6B2C91', '#D83B01'][i] }} />{t}
            </div>
            <p className="text-[13px] leading-relaxed text-metro-text-secondary">{d}</p>
          </div>
        ))}
      </div>
    </div>
  );
}
