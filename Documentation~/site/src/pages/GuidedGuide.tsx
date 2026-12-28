import * as React from 'react';
import {
  ArrowRight, Blocks, Check, Code2, Eye, EyeOff, FileCode2, Film,
  Languages, MonitorPlay, Play, Power, Search, TerminalSquare,
  TriangleAlert, Type, Wrench, X,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import {Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, QuitDialog, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, Segmented, SliderField, ToggleField, Tranchenote } from '@/components/playground';
import { MarkdownDoc, Toc, tocFromMarkdown } from '@/components/markdown';
import guideRaw from '@/content/guide.md?raw';
import { cn } from '@/lib/utils';

/* The Complete Guide, rebuilt as visual chapters. Each chapter pairs a live
   demo/diagram with the exact code from guide.md. The verbatim document sits
   in a collapsed appendix at the bottom — accuracy without the wall of text. */

function Chapter({ n, title, accent, goal, children }: {
  n: string; title: string; accent: string; goal: string; children: React.ReactNode;
}) {
  return (
    <section className="mt-14 first:mt-0">
      <header className="mb-4 flex items-start gap-4">
        <span className="flex size-12 shrink-0 items-center justify-center font-mono text-[15px] font-bold text-white" style={{ background: accent }}>{n}</span>
        <div>
          <h2 className="text-[17px] font-extrabold uppercase leading-tight tracking-wider text-metro-text">{title}</h2>
          <p className="mt-1 max-w-2xl text-[13px] leading-relaxed text-metro-text-secondary">{goal}</p>
        </div>
      </header>
      {children}
    </section>
  );
}

function FlowRow({ steps }: { steps: { icon: React.ReactNode; title: string; detail: string; color: string }[] }) {
  return (
    <div className="my-4 flex flex-wrap items-stretch gap-2">
      {steps.map((s, i) => (
        <React.Fragment key={s.title}>
          {i > 0 && <span className="flex items-center text-metro-text-disabled"><ArrowRight size={16} strokeWidth={1.5} /></span>}
          <div className="min-w-36 flex-1 border border-metro-border bg-metro-card p-3">
            <span className="mb-2 flex size-8 items-center justify-center text-white" style={{ background: s.color }}>{s.icon}</span>
            <p className="text-[12px] font-bold uppercase tracking-wider text-metro-text">{s.title}</p>
            <p className="mt-1 font-mono text-[11px] leading-relaxed text-metro-text-secondary">{s.detail}</p>
          </div>
        </React.Fragment>
      ))}
    </div>
  );
}

/* ───────────────────────────── 1 · Work loop ───────────────────────────── */
function WorkLoop() {
  const steps = [
    { icon: <FileCode2 size={16} strokeWidth={1.5} />, title: 'Write', detail: 'ui/<name>.html (+ .css)', color: '#0078D7', cmd: 'code StreamingAssets/ui/pause.html' },
    { icon: <TerminalSquare size={16} strokeWidth={1.5} />, title: 'Check', detail: 'htmlui.ps1 check <file>', color: '#D83B01', cmd: '> htmlui.ps1 check pause.html\n(no output — every message fixed)' },
    { icon: <MonitorPlay size={16} strokeWidth={1.5} />, title: 'Look', detail: 'render to PNG, or open in a browser', color: '#6B2C91', cmd: '> htmlui.ps1 render pause.html -o out.png' },
    { icon: <Wrench size={16} strokeWidth={1.5} />, title: 'Wire', detail: 'C# controller connects the controls', color: '#107C10', cmd: '// PauseScreen.cs — OnLoaded hooks Resume/Quit' },
    { icon: <Play size={16} strokeWidth={1.5} />, title: 'Play', detail: 'saving a file reloads it live', color: '#00A5A5', cmd: '▶ Play — edit pause.html, watch it reload' },
  ];
  const [active, setActive] = React.useState(1);
  return (
    <div>
      <div className="my-4 flex flex-wrap items-stretch gap-2">
        {steps.map((s, i) => (
          <React.Fragment key={s.title}>
            {i > 0 && <span className="flex items-center text-metro-text-disabled"><ArrowRight size={16} strokeWidth={1.5} /></span>}
            <button type="button" onClick={() => setActive(i)} aria-pressed={active === i}
              className={cn('min-w-32 flex-1 border p-3 text-left transition-colors duration-150', active === i ? 'border-white bg-metro-card-hover' : 'border-metro-border bg-metro-card hover:border-[#555]')}>
              <span className="mb-2 flex size-8 items-center justify-center text-white" style={{ background: s.color }}>{s.icon}</span>
              <span className="block text-[12px] font-bold uppercase tracking-wider text-metro-text">{i + 1}. {s.title}</span>
              <span className="mt-1 block font-mono text-[10.5px] leading-relaxed text-metro-text-secondary">{s.detail}</span>
            </button>
          </React.Fragment>
        ))}
      </div>
      <pre className="border border-metro-border bg-metro-surface p-4 font-mono text-[12px] leading-relaxed text-metro-text-body">{steps[active].cmd}</pre>
      <P>A page is correct when <InlineCode>check</InlineCode> prints nothing <em>and</em> the rendered image shows the screen you expect. Click each stage.</P>
    </div>
  );
}

/* ─────────────────────────── 2 · Complete screen ───────────────────────── */
function PauseMenuLive() {
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  const [focused, setFocused] = React.useState<string | null>(null);
  const [visible, setVisible] = React.useState(true);
  const [enabled, setEnabled] = React.useState(true);
  const [log, setLog] = React.useState('Hover or Tab to a button — focus follows the mouse. The :focus rule shifts it. Escape clicks Resume through data-cancel.');
  const items = ['Resume', 'Restart', 'Quit'];
  return (
    <div>
      <div className="relative h-72 overflow-hidden border border-metro-border" style={{ background: 'linear-gradient(135deg,#1b1f3b,#3a1c5c)' }}>
        {!enabled ? (
          <div className="flex h-full flex-col items-center justify-center gap-2 text-metro-text-secondary">
            <Power size={28} strokeWidth={1.5} />
            <p className="font-mono text-[12px]">view.enabled = false: the page is unloaded</p>
            <p className="text-[12px]">Re-enabling reloads the page and raises Loaded.</p>
          </div>
        ) : (
          <>
            <div className={cn('absolute left-1/2 top-1/2 w-72 -translate-x-1/2 -translate-y-1/2 transition-opacity duration-200', visible ? 'opacity-100' : 'pointer-events-none opacity-0')}>
              <p className="mb-4 text-4xl font-bold text-white">Paused</p>
              <div className="flex flex-col gap-2">
                {items.map((item) => (
                  <button key={item} type="button"
                    onFocus={() => setFocused(item)}
                    onMouseEnter={(e) => e.currentTarget.focus()}
                    onClick={() => setLog(`"${item}" clicked. In Unity, page.Get("${item.toLowerCase()}").OnClick(…) receives it.`)}
                    onKeyDown={(e) => { if (e.key === 'Escape') { setVisible(false); setLog('Escape → data-cancel="resume" clicked → view.Visible = false.'); } }}
                    className={cn('h-12 px-5 text-left text-[16px] font-bold transition-all duration-150 focus:outline-none',
                      focused === item ? 'translate-x-3 bg-[#FFB000] text-black' : 'border border-white/20 bg-[#222222]/80 text-white')}>
                    {item}
                  </button>
                ))}
              </div>
            </div>
            {!visible && (
              <div className="absolute inset-x-0 bottom-0 flex items-center justify-center gap-2 bg-black/60 py-2 font-mono text-[11px] text-white">
                <EyeOff size={14} strokeWidth={1.5} /> Hidden but still loaded. The game keeps running behind it.
              </div>
            )}
          </>
        )}
      </div>
      <div className="mt-3 flex flex-wrap items-center gap-2">
        <Button size="sm" variant={visible ? 'danger' : 'primary'} onClick={() => { setVisible((v) => !v); setLog(visible ? 'view.Visible = false. The page is off screen but still loaded. Menus can cover live gameplay.' : 'view.Visible = true. The page is back on screen. No reload happens.'); }}>
          {visible ? <EyeOff size={14} strokeWidth={1.5} /> : <Eye size={14} strokeWidth={1.5} />} Visible = {String(visible)}
        </Button>
        <Button size="sm" variant="secondary" onClick={() => { setEnabled((v) => !v); setLog(enabled ? 'view.enabled = false. The page is unloaded. Loaded fires again when you re-enable it.' : 'view.enabled = true. The page reloaded and raised Loaded. Reconnect your handlers in OnLoaded.'); }}>
          <Power size={14} strokeWidth={1.5} /> enabled = {String(enabled)}
        </Button>
        <span className="font-mono text-[11px] text-metro-text-secondary">{log}</span>
      </div>
    </div>
  );
}

const PAUSE_STEPS = [
  { title: '1 · The page', body: 'pause.html sets the viewport line and centres a flex column. The :focus rule paints the chosen button amber and shifts it. data-cancel routes Escape to Resume.', code: `<body data-focus-on-hover data-cancel="resume">
  <div class="menu">
    <h1 id="title">Paused</h1>
    <button id="resume" autofocus>Resume</button>
    <button id="quit">Quit</button>
  </div>
</body>` },
  { title: '2 · The view', body: 'Put one HtmlUiView component on one GameObject. Page is a path. Several views can show at once. SortingOrder decides which view is in front.', code: `// Inspector: HtmlUiView.Page = "pause.html"` },
  { title: '3 · The hook', body: 'Loaded fires after the first load and after every hot reload. Each reload creates a new page, so connect everything inside Loaded.', code: `private void Awake()
{
    view = GetComponent<HtmlUiView>();
    view.Loaded += OnLoaded;
}` },
  { title: '4 · The wiring', body: 'Elements by id, behaviour in C#. Hide with Visible (still loaded), unload with enabled = false.', code: `private void OnLoaded(HtmlUiView loaded)
{
    UiPage page = loaded.Current;
    page.Get("resume").OnClick(() => view.Visible = false);
    page.Get("quit").OnClick(Application.Quit);
}` },
];

function CompleteScreen() {
  const [step, setStep] = React.useState(0);
  return (
    <div>
      <div className="my-4 flex flex-wrap gap-px bg-metro-border-subtle">
        {PAUSE_STEPS.map((s, i) => (
          <button key={s.title} type="button" onClick={() => setStep(i)} aria-pressed={step === i}
            className={cn('flex-1 px-3 py-2 text-[11px] font-bold uppercase tracking-wider transition-colors duration-150', step === i ? 'bg-[#0078D7] text-white' : 'bg-[#333333] text-metro-text-secondary hover:text-white')}>
            {s.title}
          </button>
        ))}
      </div>
      <div className="grid gap-4 lg:grid-cols-[1fr_1.4fr]">
        <p className="text-[14px] leading-relaxed text-metro-text-body">{PAUSE_STEPS[step].body}</p>
        <pre className="self-start overflow-x-auto border border-metro-border bg-metro-surface p-4 font-mono text-[12px] leading-relaxed text-metro-text-body">{PAUSE_STEPS[step].code}</pre>
      </div>
      <PauseMenuLive />
      <P>You can put CSS in its own file with <InlineCode>&lt;link rel="stylesheet" href="pause.css"&gt;</InlineCode>. Several CSS files can work together, and several pages can share one file. Mouse, touch, keyboard and gamepad input work with the code above. No extra input code is required.</P>
    </div>
  );
}

/* ─────────────────────────────── 3 · Rules ─────────────────────────────── */
const RULES: [string, string, string][] = [
  ['Viewport line first', '<meta name="viewport" content="width=1920, height=1080">', '#0078D7'],
  ['Design once at 1920×1080 px', 'the engine scales to the real screen', '#0078D7'],
  ['flex + gap lays out', 'no float, no grid, no sticky, no tables', '#00A5A5'],
  ['absolute anchors HUD corners', 'right/bottom/left/top. Do not calculate positions in C#.', '#00A5A5'],
  ['button/input/a react', 'a div click handler cannot take focus', '#6B2C91'],
  [':focus styled like :hover', 'without it the gamepad user is blind', '#6B2C91'],
  ['id for C#, class for CSS', 'never style by id, search by tag', '#D83B01'],
  ['classes/attributes change looks', 'never build styles from C# strings', '#D83B01'],
  ['animate transform/opacity/colour', 'never width/left/margin (layout/frame)', '#107C10'],
  [':root variables once', 'colours & sizes defined a single time', '#107C10'],
  ['behaviour in C#', '<script>/onclick are reported & ignored', '#E81123'],
];

function RulesGrid() {
  const [only, setOnly] = React.useState(false);
  return (
    <div>
      <div className="mb-3 flex flex-wrap gap-2">
        <Badge variant="green">Do: the ten habits</Badge>
        <Badge variant="red">Do not: the failure each habit prevents</Badge>
        <ToggleField label="show violations only" checked={only} onChange={setOnly} />
      </div>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {RULES.map(([rule, detail]) => (
          <div key={rule} className="flex gap-3 bg-metro-card p-3">
            <span className={cn('flex size-6 shrink-0 items-center justify-center text-white', only ? 'bg-[#E81123]' : 'bg-[#107C10]')}>
              {only ? <X size={14} strokeWidth={2} /> : <Check size={14} strokeWidth={2} />}
            </span>
            <span>
              <span className="block text-[13px] font-bold text-metro-text">{rule}</span>
              <span className="block font-mono text-[11px] text-metro-text-secondary">{detail}</span>
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}

/* ────────────────────────────── 4 · Recipes ────────────────────────────── */
function HudRecipe() {
  const [health, setHealth] = React.useState([72]);
  const [speed, setSpeed] = React.useState([128]);
  const low = health[0] < 25;
  return (
    <div>
      <div className="relative h-56 border border-metro-border bg-[#151A24]">
        <span className="absolute left-3 top-3"><Tranchenote color="#0078D7">absolute corner</Tranchenote></span>
        <div className={cn('absolute bottom-4 left-4 w-60 p-4 text-white transition-colors duration-300', low ? 'bg-[rgba(120,0,0,0.75)]' : 'bg-black/50')}>
          <span className="text-[11px] font-bold uppercase tracking-wider">Health</span>
          <div className="mt-2 h-4 w-full bg-white/20"><div className={cn('h-full transition-all duration-150', low ? 'bg-[#FF4040]' : 'bg-[#46D369]')} style={{ width: `${health[0]}%` }} /></div>
          <span className="mt-1 block font-mono text-[11px] text-white/70">{health[0]} — {low ? '.low class on → warn animation' : 'no class'}</span>
        </div>
        <div className="absolute bottom-4 right-4 bg-black/50 px-4 py-3 font-mono text-xl text-white">{speed[0]} <span className="text-[11px] text-white/60">km/h</span></div>
        <span className="absolute right-3 top-3"><Tranchenote color="#107C10">TextContent</Tranchenote></span>
      </div>
      <div className="mt-3 flex flex-wrap gap-6">
        <SliderField label="health (drives .low < 25)" value={health[0]} min={0} max={100} onChange={(v) => setHealth([v])} />
        <SliderField label="speed (TextContent)" value={speed[0]} min={0} max={320} unit=" km/h" onChange={(v) => setSpeed([v])} />
      </div>
      <CodeBlock language="csharp" code={`page.Get("speed").TextContent = speed.ToString();
page.Get("health-bar").SetAttribute("value", health.ToString(CultureInfo.InvariantCulture)); // 0..1
page.Get("health").ClassList.Set("low", health < 0.25f);`} />
      <P>The body carries <InlineCode>pointer-events: none</InlineCode>, so clicks fall through to the game. Setting the same text, class or attribute twice costs nothing because the engine ignores unchanged values. Changing text triggers layout. Round numbers before you display them.</P>
    </div>
  );
}

function DialogRecipe() {
  const [open, setOpen] = React.useState(false);
  const [log, setLog] = React.useState('Closed. The button below opens it with commandfor and command. No C# is required.');
  const close = (m: string) => { setOpen(false); setLog(m); };
  return (
    <div>
      <div className="flex flex-wrap items-center gap-3">
        <Button variant="danger" onClick={() => { setOpen(true); setLog('Open: input behind is blocked, focus inside (autofocus).'); }}>Quit</Button>
        <span className="font-mono text-[11px] text-metro-text-secondary">{log}</span>
      </div>
      <QuitDialog open={open} onClose={close} />
      <CodeBlock language="html" code={`<button commandfor="sure" command="show-modal">Quit</button>
<dialog id="sure" data-cancel="stay">
  <div class="box">
    <p>Really quit?</p>
    <button id="stay" commandfor="sure" command="close" autofocus>Stay</button>
    <button id="leave">Quit</button>
  </div>
</dialog>
<style> dialog[open] .box { animation: pop .15s ease-out; } </style>`} />
      <P>From C#, <InlineCode>SetAttribute("open", "")</InlineCode> opens it when code must fill it first (e.g. the item name in a buy confirmation).</P>
    </div>
  );
}

function TabsRecipe() {
  const [tab, setTab] = React.useState<'video' | 'audio'>('video');
  return (
    <div>
      <div className="inline-flex gap-px bg-[#1A1A1A]" role="tablist" aria-label="Tabs recipe demo">
        {(['video', 'audio'] as const).map((t) => (
          <label key={t} className={cn('relative cursor-pointer px-10 py-4 text-[14px] font-bold uppercase tracking-wider transition-colors duration-150', tab === t ? 'bg-[#FFB900] text-black' : 'bg-[#333333] text-metro-text-secondary hover:text-white')}>
            <input type="radio" name="guide-tabs" checked={tab === t} onChange={() => setTab(t)} className="absolute inset-0 size-full cursor-pointer opacity-0" />
            {t}<span className="ml-2 font-mono text-[9px] opacity-60">radio</span>
          </label>
        ))}
      </div>
      <div className="min-h-20 border border-metro-border bg-[#112] p-5 text-[15px] text-white">
        {tab === 'video' ? 'Everything about the picture.' : 'Everything about the sound.'}
        <span className="mt-1 block font-mono text-[11px] text-white/60">panel visibility = body:not(:has(#tab-{tab}:checked)) rules</span>
      </div>
      <CodeBlock language="css" code={`.tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0; background: none; }
.tab input::before { content: none; }
.tab:has(:checked) { background: #ffb000; color: #000; }
body:not(:has(#tab-video:checked)) #video { display: none; }`} />
      <P>Arrows move focus, Enter chooses, <InlineCode>change</InlineCode> reaches C#. Scrolling panels: <InlineCode>flex: 1; min-height: 0; overflow-y: auto</InlineCode>.</P>
    </div>
  );
}

function ControlsRecipe() {
  const [vol, setVol] = React.useState([80]);
  const [shake, setShake] = React.useState(true);
  const [log, setLog] = React.useState('Drag the slider. The input event fires while it moves. The change event fires on release.');
  return (
    <div>
      <div className="border border-metro-border bg-metro-card px-5 py-3">
        <div className="flex h-14 items-center gap-4 border-b border-metro-border-subtle">
          <span className="w-28 text-[13px] text-metro-text">Volume</span>
          <Slider value={vol} onValueChange={(v) => { setVol(v); setLog(`input → SetVolume(${(v[0] / 100).toFixed(2)})`); }} onValueCommit={() => setLog('change → Save()')} max={100} className="flex-1" />
          <span className="w-16 text-right font-mono text-[11px] text-metro-text-secondary">--value {(vol[0] / 100).toFixed(2)}</span>
        </div>
        <div className="flex h-14 items-center gap-4">
          <span className="w-28 text-[13px] text-metro-text">Camera shake</span>
          <Checkbox checked={shake} onCheckedChange={(v) => { setShake(v === true); setLog(`change → SetShake(${v === true})`); }} />
          <span className="font-mono text-[11px] text-metro-text-secondary">checked attribute</span>
        </div>
      </div>
      <p className="mb-3 mt-2 font-mono text-[11px] text-metro-text-secondary">{log}</p>
      <CodeBlock language="csharp" code={`volume.AddEventListener("input",  _ => SetVolume(RangeValue.Of(volume).Fraction));
volume.AddEventListener("change", _ => Save());
page.Get("shake").AddEventListener("change", e => SetShake(e.Target.HasAttribute("checked")));`} />
      <P>Slider/progress: <InlineCode>::before</InlineCode> is the fill, <InlineCode>::after</InlineCode> the thumb, positioned by <InlineCode>var(--value)</InlineCode> (0–1). For 1–99 use min/max/step and cast <InlineCode>Value</InlineCode> to int.</P>
    </div>
  );
}

function ListRecipe() {
  const [players, setPlayers] = React.useState<{ id: string; name: string; ready: boolean }[]>([
    { id: 'robin', name: 'Robin', ready: true }, { id: 'ada', name: 'Ada', ready: false },
  ]);
  return (
    <Playground title="Template rows: AddFromTemplate, simulated"
      code={`<template id="player">
  <div class="player"><span class="name">Name</span><span class="state">Waiting</span></div>
</template>
// C#:  list.InnerHtml = "";
//      row = page.AddFromTemplate("player", list);
//      row.QuerySelector(".name").TextContent = player.Name;   // never InnerHtml for player text`}
      controls={<>
        <Button size="sm" onClick={() => setPlayers((p) => [...p, { id: `guest-${Date.now()}`, name: `Guest${p.length - 1}`, ready: false }])}>AddFromTemplate</Button>
        <Button size="sm" variant="secondary" onClick={() => setPlayers([])}>clear list</Button>
      </>}
    >
      <div className="mx-auto max-w-sm border border-metro-border">
        {players.length === 0 && <p className="bg-[#112] px-4 py-5 text-center font-mono text-[12px] text-metro-text-secondary">(The list is empty. AddFromTemplate fills it.)</p>}
        {players.map((p) => (
          <button key={p.id} type="button" onClick={() => setPlayers((ps) => ps.map((x) => x.id === p.id ? { ...x, ready: !x.ready } : x))}
            className="flex w-full items-center justify-between bg-metro-surface px-4 py-3 text-left text-[14px] text-metro-text transition-colors duration-150 hover:bg-metro-card-hover focus:outline-none">
            <span>{p.name}</span><span className={p.ready ? 'text-[#46D369]' : 'text-metro-text-secondary'}>{p.ready ? 'Ready' : 'Waiting'}</span>
          </button>
        ))}
      </div>
      <p className="mt-3 flex items-center gap-2 font-mono text-[11px] text-[#FF6B6B]"><TriangleAlert size={14} strokeWidth={1.5} /> player text → TextContent only. InnerHtml parses markup.</p>
    </Playground>
  );
}

function MediaRecipe() {
  const [src, setSrc] = React.useState<'file' | 'runtime' | 'video'>('runtime');
  const code = {
    file: `<img src="car.png">\n// or: background-image: url(car.png);  — files next to the page`,
    runtime: `<img src="runtime:minimap">\n// C#: view.RegisterTexture("minimap", renderTexture, everyFrame: true);`,
    video: `<img src="runtime:intro">\n// C#: register the VideoPlayer texture the same way; frames follow the player`,
  }[src];
  return (
    <div>
      <FlowRow steps={[
        { icon: <Film size={16} strokeWidth={1.5} />, title: 'Source', detail: src === 'file' ? 'PNG/JPEG next to the page' : src === 'runtime' ? 'Texture / RenderTexture' : 'VideoPlayer texture', color: '#6B2C91' },
        { icon: <Code2 size={16} strokeWidth={1.5} />, title: 'Name it', detail: src === 'file' ? 'path only — nothing to register' : 'RegisterTexture("minimap", …)', color: '#0078D7' },
        { icon: <MonitorPlay size={16} strokeWidth={1.5} />, title: 'In the page', detail: src === 'file' ? 'url(car.png)' : src === 'runtime' ? 'runtime:minimap' : 'runtime:intro', color: '#107C10' },
      ]} />
      <Segmented label="texture source" value={src} onChange={setSrc} options={['file', 'runtime', 'video'] as const} />
      <CodeBlock code={code} language={src === 'file' ? 'html' : 'csharp'} />
      <P>The engine reports remote images as LOAD003, the same code it uses for remote stylesheets. Ship the file with the game instead. Pictures must be PNG or JPEG, and the engine caps their pixel count and checks the PNG IHDR header.</P>
    </div>
  );
}

function FontRecipe() {
  const [on, setOn] = React.useState(true);
  return (
    <div>
      <div className="border border-metro-border bg-metro-card p-5">
        <p className={cn('text-3xl text-metro-text', on && 'font-demo font-bold')}>STAR GARDEN</p>
        <p className={cn('mt-2 text-[14px] text-metro-text-secondary', on && 'font-demo')}>
          {on ? 'The page loads Roboto Condensed from @font-face. It looks the same on every machine. This site loads it the same way.' : 'The page uses a system font. Each player’s computer substitutes a different font, so layouts drift. Ship your fonts with the game.'}
        </p>
        <div className="mt-3"><ToggleField label="@font-face loaded" checked={on} onChange={setOn} /></div>
      </div>
      <CodeBlock language="css" code={`@font-face { font-family: "Race"; src: url(fonts/race.ttf); }
body { font-family: "Race", sans-serif; }
/* .ttf only · damaged file → TEXT002 · ship fonts with the game */`} />
    </div>
  );
}

function I18nRecipe() {
  const [lang, setLang] = React.useState<'en' | 'it'>('en');
  const labels = lang === 'en' ? ['PLAY', 'Settings', 'Quit', '3 players'] : ['GIOCA', 'Impostazioni', 'Esci', '3 giocatori'];
  return (
    <div>
      <FlowRow steps={[
        { icon: <FileCode2 size={16} strokeWidth={1.5} />, title: 'Collect', detail: 'htmlui.ps1 texts <folder> -o it.txt --code <C#>', color: '#0078D7' },
        { icon: <Languages size={16} strokeWidth={1.5} />, title: 'Translate', detail: 'one "src = dst" per line', color: '#6B2C91' },
        { icon: <Code2 size={16} strokeWidth={1.5} />, title: 'Load', detail: 'view.Translation = Parse(…)', color: '#107C10' },
        { icon: <Check size={16} strokeWidth={1.5} />, title: 'Render', detail: '--language it.txt — check fit', color: '#D83B01' },
      ]} />
      <div className="flex items-center gap-3 border border-metro-border bg-metro-card p-5">
        <Segmented label="language" value={lang} onChange={setLang} options={['en', 'it'] as const} />
        <div className="flex flex-1 flex-wrap gap-2">
          {labels.map((l) => <span key={l} className="bg-metro-card-hover px-4 py-2 text-[13px] font-bold uppercase tracking-wider text-metro-text">{l}</span>)}
        </div>
      </div>
      <CodeBlock language="text" code={`# Italiano
PLAY = GIOCA
{0} players = {0} giocatori`} />
      <P>A text without a translation stays as written. Mark names with <InlineCode>data-keep-text</InlineCode> so they do not change. For strings that C# sets at runtime, call <InlineCode>table.Translate(…)</InlineCode> yourself. Longer translations break layouts most often. Render the page with the translation applied to check the fit.</P>
    </div>
  );
}

/* ──────────────────────────── 5 · Animation ───────────────────────────── */
function AnimationRecipe() {
  const [mode, setMode] = React.useState<'transition' | 'keyframes'>('transition');
  const [on, setOn] = React.useState(false);
  return (
    <div>
      <Playground title="State change vs self-running motion"
        code={mode === 'transition'
          ? `button { transition: transform .15s ease-out; }\nbutton:focus { transform: translateX(16px); }`
          : `.health.low { animation: warn .5s infinite alternate; }\n@keyframes warn { to { background: rgba(120,0,0,.7); } }`}
        controls={<>
          <Segmented label="mechanism" value={mode} onChange={setMode} options={['transition', 'keyframes'] as const} />
          {mode === 'transition' && <ToggleField label="run state" checked={on} onChange={setOn} />}
        </>}
      >
        <div className="flex h-24 items-center justify-center border border-dashed border-[#444]">
          <div className={cn('flex h-14 w-40 items-center justify-center font-mono text-[12px] font-bold text-white', mode === 'keyframes' && 'guide-warn')}
            style={{ background: '#0078D7', transform: mode === 'transition' && on ? 'translateX(20px) scale(1.08)' : undefined, transition: mode === 'transition' ? 'transform .15s ease-out' : undefined }}>
            {mode === 'transition' ? 'hover / focus me' : 'low health'}
          </div>
        </div>
        <style>{`@keyframes guideWarn { to { background: rgba(120,0,0,.7); } } .guide-warn { animation: guideWarn .5s infinite alternate; }`}</style>
      </Playground>
      <DataTable head={['Pattern', 'Write']} rows={[
        ['change of state', 'transition on the element, new value at :focus/class'],
        ['runs by itself', '@keyframes + infinite/alternate as needed'],
        ['plays once on appear', 'animation on the showing class/[open]; remove + re-add next frame to replay'],
        ['one after another', 'same animation, animation-delay per :nth-child()'],
        ['stepped', 'steps(4) timing function'],
      ]} />
      <Callout tone="blue" title="Cheap vs expensive">
        <p>Animati­ng transform, opacity, colours, background-position is cheap. Anything changing size re-runs layout every frame; resizing a gradient box re-bakes it.</p>
      </Callout>
    </div>
  );
}

/* ───────────────────────────── 6 · Input ──────────────────────────────── */
function InputRecipe() {
  const cells = ['Resume', 'Restart', 'Options', 'Quit'] as const;
  const refs = React.useRef<(HTMLButtonElement | null)[]>([]);
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  const [focusIdx, setFocusIdx] = React.useState<number | null>(null);
  const [log, setLog] = React.useState('Hover a tile (focus follows the mouse), then ← ↑ → ↓ / WASD. Enter activates.');
  const move = (from: number, key: string) => {
    let next = from;
    if (key === 'ArrowRight' || key === 'KeyD') next = Math.min(from + 1, 3);
    if (key === 'ArrowLeft' || key === 'KeyA') next = Math.max(from - 1, 0);
    if (key === 'ArrowDown' || key === 'KeyS') next = Math.min(from + 2, 3);
    if (key === 'ArrowUp' || key === 'KeyW') next = Math.max(from - 2, 0);
    refs.current[next]?.focus();
    setLog(`${key} → "${cells[next]}" (nearest control, no wrap)`);
  };
  return (
    <div>
      <div className="my-4 grid max-w-md grid-cols-2 gap-px border border-metro-border bg-metro-border">
        {cells.map((c, i) => (
          <button key={c} ref={(el) => { refs.current[i] = el; }} type="button"
            onFocus={() => setFocusIdx(i)}
            onMouseEnter={(e) => e.currentTarget.focus()}
            onClick={() => setLog(`"${c}" activated by click, Enter, or gamepad A.`)}
            onKeyDown={(e) => { if (e.key.startsWith('Arrow') || (e.code.startsWith('Key') && 'WASD'.includes(e.code[3]))) { e.preventDefault(); move(i, e.code.startsWith('Key') ? e.code : e.key); } }}
            className={cn('flex h-20 flex-col items-start justify-between p-3 text-left transition-colors duration-150 focus:outline-none', focusIdx === i ? 'bg-[#FFB900] text-black' : 'bg-[#222222] text-white')}>
            <span className="text-[13px] font-bold uppercase tracking-wider">{c}</span>
            <span className="font-mono text-[10px] opacity-60">{i === 0 ? 'autofocus' : `tabindex default`}</span>
          </button>
        ))}
      </div>
      <p className="font-mono text-[11px] text-metro-text-secondary">{log}</p>
      <DataTable head={['Write', 'Effect']} rows={[
        ['autofocus', 'focus when page/dialog opens'],
        ['data-focus-on-hover', 'mouse moves focus — one highlight'],
        ['data-nav-up/down/left/right="id"', 'explicit neighbour; "none" stops'],
        ['data-cancel="id"', 'Escape/B clicks that button'],
        ['commandfor/command', 'open/close dialogs with no code'],
        ['<form>…', 'Enter in a field clicks its button'],
        ['disabled / hidden / tabindex="-1"', 'no clicks+focus / gone / click-or-C# only'],
      ]} />
      <P>Events: <InlineCode>click · input · change · focus/blur (no bubble) · cancel · close · scroll · pointer*</InlineCode>. Guard game keys while <InlineCode>page.EditedField != null</InlineCode>.</P>
    </div>
  );
}

/* ────────────────────────────── 7 · C# API ────────────────────────────── */
function ApiRecipe() {
  const tabs = {
    View: `view.Page = "shop.html";            // show another page
view.SortingOrder = 10;           // higher is in front
view.Visible = false;             // hidden, still loaded
view.Translation = table;         // another language
view.InputEnabled = false;        // visible, inert
view.Loaded += loaded => { };     // after EVERY load/reload`,
    Page: `UiPage page = view.Current;       // null before first load
Element e = page.Get("id");       // throws, suggests nearest id
page.Document.GetElementById("id");   // null instead
Element row = page.AddFromTemplate("row", list);`,
    Element: `e.TextContent = "text";
e.ClassList.Set("ready", condition);
e.SetAttribute("value", "0.7");  e.RemoveAttribute("disabled");
e.SetStyle("--progress", "0.4");
e.OnClick(() => { });
e.AddEventListener("change", ev => { });`,
    Events: `page.FocusChanged  += el => { };  // focus sound
page.HoverChanged  += el => { };  // mouse over control / null
page.Activated     += el => { };  // any click
page.Focus(e);  page.ReducedMotion = true;
page.Cursor;      // "pointer" etc. — the game shows it
page.IsDragging;  // slider/scroll pulling`,
  } as const;
  const [tab, setTab] = React.useState<keyof typeof tabs>('View');
  return (
    <div>
      <Segmented label="surface" value={tab} onChange={setTab} options={Object.keys(tabs) as (keyof typeof tabs)[]} />
      <CodeBlock code={tabs[tab]} language="csharp" />
      <P>Several views may be visible at once. The view with the higher <InlineCode>SortingOrder</InlineCode> draws in front. Every visible view receives input, so disable input on the views behind the front one. On Android and the web, StreamingAssets are not files. Supply your own <InlineCode>IResourceLoader</InlineCode> with the pages already in memory, and set it through <InlineCode>HtmlUiServices</InlineCode>.</P>
    </div>
  );
}

/* ─────────────────────────── 8 · Supported CSS ────────────────────────── */
function CssVisual() {
  const swaps: [string, string][] = [
    ['display: grid', 'flex-wrap + gap'],
    ['float / sticky', 'flex; fixed box outside the scroller'],
    ['backdrop-filter', 'rgba() background / prepared picture'],
    ['<video> tag', 'runtime: texture from the player'],
    ['<table>', 'flex rows'],
    ['::placeholder', ':placeholder-shown'],
    ['3D transforms', 'scale() / skew()'],
    ['film-grain filter', 'baked picture'],
  ];
  return (
    <div>
      <div className="my-4 space-y-3">
        <div><p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Tags that exist</p>
          <div className="flex flex-wrap gap-1">{['div', 'span', 'p', 'h1–h6', 'a', 'button', 'img', 'input', 'label', 'progress', 'ul/ol/li', 'section…nav', 'dialog', 'template'].map((t) => <code key={t} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">&lt;{t}&gt;</code>)}</div></div>
        <div><p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Selectors</p>
          <div className="flex flex-wrap gap-1">{[':hover', ':focus', ':focus-visible', ':focus-within', ':checked', ':disabled', ':placeholder-shown', ':has()', ':not()', ':is()', ':nth-child()', '::before', '::after'].map((t) => <code key={t} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">{t}</code>)}</div></div>
        <div><p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Units</p>
          <div className="flex flex-wrap gap-1">{['px', '%', 'em', 'rem', 'vw', 'vh', 'vmin', 'vmax', 'calc()', 'var()'].map((t) => <code key={t} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">{t}</code>)}</div></div>
      </div>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {swaps.map(([no, instead]) => (
          <div key={no} className="flex items-center gap-3 bg-metro-card px-3 py-2.5">
            <span className="font-mono text-[12px] text-[#FF6B6B] line-through decoration-[#FF6B6B]">{no}</span>
            <ArrowRight size={14} strokeWidth={1.5} className="shrink-0 text-metro-text-disabled" />
            <span className="font-mono text-[12px] text-[#46D369]">{instead}</span>
          </div>
        ))}
      </div>
      <P className="mt-3">Browser differences: <InlineCode>opacity</InlineCode> is per-child (no group picture), no ligatures, reversed transitions take full time, only the innermost nested <InlineCode>overflow:hidden</InlineCode> rounds corners. Full searchable list: <DocLink to="css-reference">CSS reference</DocLink>.</P>
    </div>
  );
}

/* ─────────────────────────── 9 · Diagnostics ──────────────────────────── */
const MINI_CODES: [string, string][] = [
  ['HTML005', 'same id twice → class for many'], ['HTML010', 'listener never rests → change only on diff'],
  ['CSS010', 'unknown property → take the suggestion'], ['CSS012', 'var() undefined → define on :root'],
  ['CSS014', 'partially applied → read which part is missing'], ['LOAD003', 'remote stylesheet → ship it next to the page'],
  ['TEXT002', 'damaged font → replace the .ttf'],
];
function DiagRecipe() {
  const [q, setQ] = React.useState('');
  const rows = MINI_CODES.filter(([c, m]) => !q || `${c} ${m}`.toLowerCase().includes(q.toLowerCase()));
  return (
    <div>
      <div className="relative my-3 max-w-sm">
        <Input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Filter codes. Try CSS." />
        <Search size={16} strokeWidth={1.5} className="pointer-events-none absolute bottom-2.5 right-3 text-metro-text-disabled" />
      </div>
      <pre className="border border-metro-border bg-metro-surface p-4 font-mono text-[12px] leading-relaxed text-metro-text-body">
        {`pause.html(12,4): warning CSS010: property "colr" is not supported. Did you mean "color"?`}
      </pre>
      <div className="mt-3 grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {rows.map(([c, m]) => (
          <div key={c} className="flex gap-3 bg-metro-card px-3 py-2"><Badge variant={c.startsWith('HTML') ? 'orange' : c.startsWith('CSS') ? 'blue' : c.startsWith('LOAD') ? 'yellow' : 'red'}>{c}</Badge><span className="text-[12.5px] text-metro-text-body">{m}</span></div>
        ))}
      </div>
      <P>All 26 codes with fixes: <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink>.</P>
    </div>
  );
}

/* ───────────────────────── 10 · Looks wrong ───────────────────────────── */
const SYMPTOMS = [
  { id: 'height', label: '% height dead', broken: 'height: 100% — parent has no height', fixed: 'body { height: 100vh }', render: (fixed: boolean) => (
    <div className={cn('mx-auto w-40 border border-dashed border-[#444]', fixed ? 'h-36 flex flex-col' : 'h-10')}>
      <div className={cn('bg-[#0078D7]', fixed ? 'flex-1' : 'h-36')} />
    </div>) },
  { id: 'wide', label: 'a bit too wide', broken: 'width + padding + border stack up', fixed: '* { box-sizing: border-box }', render: (fixed: boolean) => (
    <div className="mx-auto w-52 border-4 border-[#FFB900] bg-[#333] p-3" style={{ width: fixed ? 208 : 264 }}>
      <div className="bg-[#107C10] py-2 text-center font-mono text-[11px] text-white">{fixed ? '208 incl. padding' : '208 + padding + border'}</div>
    </div>) },
  { id: 'position', label: 'wrong place', broken: 'absolute anchors to the wrong ancestor', fixed: 'position: relative on the intended parent', render: (fixed: boolean) => (
    <div className="relative mx-auto h-28 w-56 border border-dashed border-[#444]">
      <div className={cn('absolute bg-[#D83B01] px-3 py-2 font-mono text-[11px] font-bold text-white', fixed ? 'bottom-2 right-2' : 'left-2 top-2')}>corner</div>
      <span className="absolute bottom-1 left-2 font-mono text-[10px] text-metro-text-disabled">{fixed ? 'parent is the containing block' : 'viewport is the containing block'}</span>
    </div>) },
  { id: 'reset', label: 'Windows 95 buttons', broken: 'UA chrome: raised box, default font', fixed: 'button { border:0; background:none; color:inherit; font:inherit }', render: (fixed: boolean) => (
    <div className="flex justify-center"><button type="button" className={fixed ? 'bg-[#0078D7] px-6 py-3 font-bold text-white' : 'border-2 border-outset bg-[#c0c0c0] px-6 py-2 text-black'}>Resume</button></div>) },
] as const;

function LooksWrong() {
  const [sel, setSel] = React.useState<(typeof SYMPTOMS)[number]['id']>('height');
  const [fixed, setFixed] = React.useState(false);
  const s = SYMPTOMS.find((x) => x.id === sel)!;
  return (
    <div>
      <div className="my-3 flex flex-wrap gap-1">
        {SYMPTOMS.map((x) => (
          <button key={x.id} type="button" onClick={() => { setSel(x.id); setFixed(false); }} aria-pressed={sel === x.id}
            className={cn('px-3 py-1.5 text-[11px] font-bold uppercase tracking-wider transition-colors duration-150', sel === x.id ? 'bg-[#E81123] text-white' : 'bg-[#333333] text-metro-text-secondary hover:text-white')}>{x.label}</button>
        ))}
      </div>
      <div className="grid items-start gap-4 sm:grid-cols-2">
        <div className="border border-metro-border bg-metro-card p-4">
          <p className="mb-3 font-mono text-[11px] text-[#FF6B6B]">BROKEN — {s.broken}</p>
          {s.render(false)}
        </div>
        <div className={cn('border p-4 transition-colors duration-150', fixed ? 'border-[#107C10] bg-metro-card' : 'border-dashed border-[#444] bg-metro-card')}>
          <p className="mb-3 font-mono text-[11px] text-[#46D369]">FIXED — {s.fixed}</p>
          {s.render(true)}
          <div className="mt-3"><ToggleField label="apply fix" checked={fixed} onChange={setFixed} /></div>
        </div>
      </div>
      {fixed && <pre className="mt-3 border border-[#107C10] bg-metro-surface p-3 font-mono text-[12px] text-[#46D369]">✓ {s.fixed}</pre>}
    </div>
  );
}

/* ──────────────────────────── 11 · Preflight ──────────────────────────── */
function Preflight() {
  const checks = [
    'check prints nothing',
    'rendered at 1920×1080, 1280×800, 2560×1080',
    'every control reachable by arrows alone',
    'focused control always visible',
    'Escape does what a player expects',
    'longest names & biggest numbers still fit',
  ];
  const [done, setDone] = React.useState<boolean[]>(checks.map(() => false));
  const pct = Math.round((done.filter(Boolean).length / checks.length) * 100);
  const widths = [['1920×1080', 1920], ['1280×800', 1280], ['2560×1080', 2560]] as const;
  return (
    <div>
      <div className="grid gap-4 sm:grid-cols-2">
        <div className="border border-metro-border bg-metro-card p-4">
          {checks.map((c, i) => (
            <label key={c} className="flex cursor-pointer items-center gap-3 border-b border-metro-border-subtle py-2.5 last:border-0">
              <Checkbox checked={done[i]} onCheckedChange={(v) => setDone((d) => d.map((x, j) => j === i ? v === true : x))} />
              <span className={cn('text-[13px]', done[i] ? 'text-metro-text-secondary line-through' : 'text-metro-text')}>{c}</span>
            </label>
          ))}
          <div className="mt-3 h-3 w-full bg-[#333333]"><div className="h-full bg-[#107C10] transition-all duration-300" style={{ width: `${pct}%` }} /></div>
          <p className="mt-1 font-mono text-[11px] text-metro-text-secondary">{pct}% complete. Stop and fix the first unchecked item.</p>
        </div>
        <div className="space-y-3">
          {widths.map(([label, w]) => (
            <div key={label}>
              <p className="mb-1 font-mono text-[11px] text-metro-text-secondary">{label}</p>
              <div className="border border-[#444] p-1.5" style={{ width: `${Math.min(100, (w / 2560) * 100)}%` }}>
                <div className="flex h-10 items-center gap-1 bg-[#222]">
                  <span className="bg-[#0078D7] px-2 py-1 text-[9px] font-bold text-white">PLAY</span>
                  <span className="bg-[#333] px-2 py-1 text-[9px] font-bold text-white">SETTINGS</span>
                </div>
              </div>
            </div>
          ))}
          <p className="text-[12px] leading-relaxed text-metro-text-secondary">The same page at three real sizes. The design scales to each screen. Extra width becomes layout space.</p>
        </div>
      </div>
    </div>
  );
}

/* ────────────────────────────── 12 · CLI ──────────────────────────────── */
function CliRecipe() {
  const [cmd, setCmd] = React.useState<'check' | 'render' | 'texts'>('render');
  const out = {
    check: `$ htmlui.ps1 check pause.html --strict\n(no output — page is correct)`,
    render: `$ htmlui.ps1 render menu.html -o out.png --input "right submit"\nwrote out.png (1920×1080)`,
    texts: `$ htmlui.ps1 texts StreamingAssets/ui -o it.txt --code Assets/Scripts\ncollected 42 texts → it.txt (existing translations kept)`,
  }[cmd];
  return (
    <div>
      <div className="flex flex-wrap gap-1">
        {(['check', 'render', 'texts'] as const).map((c) => (
          <button key={c} type="button" onClick={() => setCmd(c)} aria-pressed={cmd === c}
            className={cn('px-3 py-1.5 font-mono text-[11px] font-bold uppercase transition-colors duration-150', cmd === c ? 'bg-[#0078D7] text-white' : 'bg-[#333333] text-metro-text-secondary hover:text-white')}>{c}</button>
        ))}
      </div>
      <div className="mt-3 grid items-start gap-4 sm:grid-cols-2">
        <pre className="overflow-x-auto border border-metro-border bg-metro-surface p-4 font-mono text-[12px] leading-relaxed text-metro-text-body">{out}</pre>
        {cmd === 'render'
          ? <img src="images/menu.png" alt="menu.html rendered by the CLI" className="w-full border border-metro-border" />
          : <div className="flex h-40 items-center justify-center border border-dashed border-[#444] bg-metro-card font-mono text-[11px] text-metro-text-secondary">{cmd === 'check' ? '✓ nothing to show — that is success' : 'it.txt — one text per line, ready to translate'}</div>}
      </div>
      <P>Preview hidden states without C#: <InlineCode>--show id</InlineCode> unhides, <InlineCode>--class body:low</InlineCode> adds a class, <InlineCode>--open id</InlineCode> opens a dialog, <InlineCode>--check id</InlineCode> checks a box; <InlineCode>--time</InlineCode> for animations, <InlineCode>--language</InlineCode> for fit.</P>
    </div>
  );
}

/* ─────────────────────────────── Page ─────────────────────────────────── */
const TOC = tocFromMarkdown(guideRaw);

export default function GuidedGuide() {
  const toc = TOC;
  const [showRaw, setShowRaw] = React.useState(false);
  return (
    <div>
      <PageHeader
        eyebrow="Visual guide · guide.md §1–12 as a walkthrough"
        title="The complete guide, visually"
        lead="This page rebuilds guide.md as a walkthrough. Each chapter below demonstrates one mechanism, lets you change its controls, and shows the exact code beside the result. The verbatim guide.md text is in the appendix at the bottom of this page."
        accent="#6B2C91"
      />
      <div className="mb-2 flex flex-wrap items-center gap-2">
        <Badge variant="purple">17 visual steps</Badge><Badge variant="blue">live demos</Badge><Badge variant="green">before / after</Badge><Badge variant="orange">verbatim source below</Badge>
        <span className="font-mono text-[11px] text-metro-text-secondary">parts: loop · screen · rules · recipes · motion · input · C# · CSS · fixes · preflight · CLI</span>
      </div>

      <Chapter n="01" title="Follow the work loop" accent="#0078D7" goal="Write, check, look, wire, play. Follow the stages in this order, and click a stage to see its command. A page is done when check prints nothing and the render shows the screen you intended.">
        <WorkLoop />
      </Chapter>

      <Chapter n="02" title="Build a complete screen" accent="#0078D7" goal="Build the pause menu from page to wiring, then drive it. Compare Visible (hidden but still loaded) with enabled (unloaded).">
        <CompleteScreen />
      </Chapter>

      <Chapter n="03" title="Apply the rules" accent="#6B2C91" goal="Follow ten habits to keep a page working in a browser, in the CLI renderer and in Unity. Turn on the toggle to see the violation each habit prevents.">
        <RulesGrid />
      </Chapter>

      <Chapter n="04" title="Copy the HUD recipe" accent="#107C10" goal="Pin HUD cards to the corners with absolute positioning. Update values by id from C#. Drag health below 25 and watch C# add the .low class.">
        <HudRecipe />
      </Chapter>

      <Chapter n="05" title="Copy the dialog recipe (no C# required)" accent="#E81123" goal="Open and close this dialog with commandfor and command. No C# is required. Escape clicks the data-cancel button, and autofocus moves focus inside when the dialog opens.">
        <DialogRecipe />
      </Chapter>

      <Chapter n="06" title="Copy the tabs recipe (no C# required)" accent="#FFB900" goal="Put one radio input inside each tab label. The input covers the label and stays invisible. The :has(:checked) selector shows the selected panel. Click the tabs to see the radios change state.">
        <TabsRecipe />
      </Chapter>

      <Chapter n="07" title="Copy the settings controls recipe" accent="#6B2C91" goal="Paint a slider fill with ::before and its thumb with ::after. The engine sets var(--value) from 0 to 1. Use input for live preview and change for the commit.">
        <ControlsRecipe />
      </Chapter>

      <Chapter n="08" title="Copy the list recipe" accent="#00A5A5" goal="Fill a list from C# with an empty container and one template row. Call AddFromTemplate for each item. Write player text with TextContent only.">
        <ListRecipe />
      </Chapter>

      <Chapter n="09" title="Copy the media, font and translation recipes" accent="#6B2C91" goal="Load a picture from a file, a runtime texture or a video player. Load a font with @font-face. Translate a page from one text file. Switch each demo source to see the wiring change.">
        <SectionHeader accent="#6B2C91" icon={<Film size={16} strokeWidth={1.5} />}>Pictures & runtime video</SectionHeader>
        <MediaRecipe />
        <SectionHeader accent="#107C10" icon={<Type size={16} strokeWidth={1.5} />}>Use a font</SectionHeader>
        <FontRecipe />
        <SectionHeader accent="#0078D7" icon={<Languages size={16} strokeWidth={1.5} />}>Translate the page</SectionHeader>
        <I18nRecipe />
      </Chapter>

      <Chapter n="10" title="Animate elements" accent="#FFB900" goal="Use a transition for a state change. Use keyframes for motion that runs on its own. Put an appear-once animation on the class that shows the element. Delay each child with nth-child for a staggered row. Use steps() for stepped movement.">
        <AnimationRecipe />
      </Chapter>

      <Chapter n="11" title="Input and focus" accent="#107C10" goal="Mouse, keyboard and gamepad share one focus model. Drive the grid below with the arrow keys. Focus moves to the nearest control and does not wrap. Enter activates. Escape cancels.">
        <InputRecipe />
      </Chapter>

      <Chapter n="12" title="The C# reference, by surface" accent="#6B2C91" goal="Use HtmlUiView to set up the page. Use UiPage and Element to reach controls. Use events to respond to input. Switch tabs to compare the three groups.">
        <ApiRecipe />
      </Chapter>

      <Chapter n="13" title="What HTML and CSS you can use" accent="#0078D7" goal="See which tags, selectors and units HtmlUi supports. For each missing feature, the table names the supported substitute.">
        <CssVisual />
      </Chapter>

      <Chapter n="14" title="Fix messages by code" accent="#E81123" goal="Every diagnostic carries a code, a file location and a hint. Filter the codes below to find the fix for your message. The Diagnostics page lists all 26 codes.">
        <DiagRecipe />
      </Chapter>

      <Chapter n="15" title="Fix a screen that looks wrong" accent="#D83B01" goal="Broken on the left, fixed on the right. Choose a symptom, then turn on the fix and compare the two renders.">
        <LooksWrong />
      </Chapter>

      <Chapter n="16" title="Check before you finish" accent="#107C10" goal="Tick each pre-flight check in order. Stop at the first failure and fix it before you continue. Verify screen sizes and longest texts last.">
        <Preflight />
      </Chapter>

      <Chapter n="17" title="Use the command-line tool" accent="#6B2C91" goal="Use check, render and texts from the command line. Preview hidden states that C# would create at runtime. The render below is the real CLI drawing the menu example.">
        <CliRecipe />
      </Chapter>

      <WrongRight
        pairs={[
          {
            title: 'Work loop order',
            wrong: <>Wiring C# first and checking last — every message then arrives after the behaviour is built around the wrong markup.</>,
            right: <>Write → check (silent) → render → wire → Play. Hot reload means the page file stays the source of truth; handlers live in <InlineCode>Loaded</InlineCode>.</>,
          },
          {
            title: 'Hide vs unload',
            wrong: <><InlineCode>view.enabled = false</InlineCode> to close a menu — unloads the page; re-enabling reloads and re-raises <InlineCode>Loaded</InlineCode>.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> — off screen, still loaded. <InlineCode>InputEnabled = false</InlineCode> for visible-but-inert.</>,
          },
          {
            title: 'Player text sink',
            wrong: <><InlineCode>InnerHtml = playerName</InlineCode> — parses markup; player text can inject structure into your page.</>,
            right: <><InlineCode>TextContent</InlineCode> only. (<InlineCode>InnerHtml = ""</InlineCode> to clear a list is the one safe use.)</>,
          },
          {
            title: 'Preview vs commit',
            wrong: <>Saving on <InlineCode>input</InlineCode> — settings apply while the slider still moves.</>,
            right: <><InlineCode>input</InlineCode> previews; <InlineCode>change</InlineCode> commits on release/blur/Enter. Saves fire exactly once.</>,
          },
        ]}
      />

      <Procedure
        title="walk the guide once, in order"
        steps={[
          <>Chapters 01–03: write the pause page, check it silent, render it, wire it in <InlineCode>Loaded</InlineCode>. Drive it with arrows alone.</>,
          <>Chapters 04–09: copy each recipe whole (HUD, dialog, tabs, settings, list, media/font/translation), then add only its C#.</>,
          <>Chapters 10–13: animate paint-only properties, pad-proof every control, look each C# member up by surface, confirm the CSS you used exists in the reference.</>,
          <>Chapters 14–17: decode any message by code, fix the symptom, run the CLI pre-flight at three sizes with the longest texts.</>,
        ]}
        verify="every chapter ends check-silent and pad-drivable. If a demo above disagrees with the verbatim guide.md in the appendix, guide.md wins — file an issue."
      />

      <section className="mt-16 border border-metro-border bg-metro-card p-5">
        <div className="flex flex-wrap items-center gap-3">
          <BookOpenIcon />
          <div className="flex-1">
            <h2 className="text-[13px] font-extrabold uppercase tracking-wider text-metro-text">Appendix: the complete guide.md text</h2>
            <p className="text-[12px] text-metro-text-secondary">This appendix renders the source document exactly as written in the repository. The site syncs it at build time. If a demo above disagrees with this text, this text wins. File an issue when you find a disagreement.</p>
          </div>
          <ToggleField label="show verbatim source" checked={showRaw} onChange={setShowRaw} />
        </div>
        {showRaw && (
          <div className="mt-5">
            <Toc headings={toc} />
            <MarkdownDoc raw={guideRaw} />
          </div>
        )}
      </section>
    </div>
  );
}

function BookOpenIcon() {
  return (
    <span className="flex size-10 items-center justify-center bg-[#6B2C91] text-white">
      <Blocks size={18} strokeWidth={1.5} />
    </span>
  );
}


