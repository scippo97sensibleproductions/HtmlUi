import * as React from 'react';
import {
  ArrowRight, Blocks, Check, Code2, Eye, EyeOff, FileCode2, Film,
  Frame, Languages, MonitorPlay, Play, Power, Search, TerminalSquare,
  Type, Wrench,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import { CodeBlock, DataTable, InlineCode, PageHeader, P, QuitDialog, SectionHeader, DocLink } from '@/components/docs';
import { InputDragDemo } from '@/components/docs/InputDragDemo';
import { InputKeyedListDemo } from '@/components/docs/InputListDemos';
import { InputSelectDemo } from '@/components/docs/InputSelectDemo';
import { Segmented, SliderField, ToggleField, Tranchenote } from '@/components/playground';
import { MarkdownDoc, Toc, tocFromMarkdown } from '@/components/markdown';
import guideRaw from '@/content/guide.md?raw';
import { cn } from '@/lib/utils';

/* guide.md as short chapters: a live demo and the code that matters. Depth
   belongs to the topic pages, which each chapter links. The whole document is
   in the appendix at the bottom. */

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
    { icon: <TerminalSquare size={16} strokeWidth={1.5} />, title: 'Check', detail: 'htmlui.ps1 check <file>', color: '#D83B01', cmd: '> htmlui.ps1 check pause.html\n(no output: the page is fine)' },
    { icon: <MonitorPlay size={16} strokeWidth={1.5} />, title: 'Look', detail: 'render to PNG, or open in a browser', color: '#6B2C91', cmd: '> htmlui.ps1 render pause.html -o out.png\nout.png 1920x1080, 90 ms' },
    { icon: <Wrench size={16} strokeWidth={1.5} />, title: 'Wire', detail: 'C# controller connects the controls', color: '#107C10', cmd: '// PauseScreen.cs: OnLoaded connects Resume and Quit' },
    { icon: <Play size={16} strokeWidth={1.5} />, title: 'Play', detail: 'saving a file reloads it live', color: '#00A5A5', cmd: '▶ Play, edit pause.html, watch it reload' },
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
  const [log, setLog] = React.useState('Hover or Tab to a button. The focus follows the mouse. The :focus rule shifts it. Escape clicks Resume through data-cancel.');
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
            className={cn('flex-1 px-3 py-2 text-[11px] font-bold uppercase tracking-wider transition-colors duration-150', step === i ? 'bg-[#0078D7] text-white' : 'bg-metro-card-hover text-metro-text-secondary hover:text-metro-text')}>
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
const RULES: string[][] = [
  ['Start with <!doctype html>, a <title> and the viewport line', 'Guess sizes'],
  ['Design for 1920×1080 in px; the engine scales it', 'Write other sizes for each resolution'],
  ['Lay out with flex or grid, and gap', 'float, tables, position: sticky'],
  ['Pin HUD parts with position: absolute', 'Calculate positions in C#'],
  ['Use button, input, select and a for what reacts', 'A click handler on a div; it cannot get the focus'],
  ['Style :focus as clearly as :hover', 'Forget the gamepad'],
  ['id for C#, class for CSS', 'Style by id, search by tag'],
  ['Switch a class or attribute to change the look', 'Build styles from strings in C#'],
  ['Animate transform, opacity and colours', 'Animate width, left or margin'],
  ['Colours and sizes once, as variables on :root', 'The same colour in many rules'],
  ['Behaviour in C#', '<script> and onclick; they are reported and ignored'],
];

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
          <span className="mt-1 block font-mono text-[11px] text-white/70">{health[0]}: {low ? '.low class on → warn animation' : 'no class'}</span>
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

const SLOTS = ['Rope', 'Shield', 'Lamp', 'Key', 'Map', '', '', ''];

function InventoryRecipe() {
  return (
    <div>
      <div className="border border-metro-border bg-[#111122] p-4">
        <div className="grid gap-3" style={{ gridTemplateColumns: 'repeat(auto-fill, minmax(84px, 1fr))' }}>
          {SLOTS.map((name, i) => (
            <button key={i} type="button" aria-label={name || 'Empty slot'}
              className="aspect-square border-[3px] border-[#444466] bg-[#222233] text-[13px] font-bold text-white transition-colors duration-150 hover:border-[#FFD23F] focus:border-[#FFD23F] focus:outline-none"
              style={name === 'Shield' ? { gridColumn: 'span 2', gridRow: 'span 2' } : undefined}>
              {name}
            </button>
          ))}
        </div>
      </div>
      <CodeBlock language="css" code={`.slots { display: grid; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); gap: 12px; }
.slot  { aspect-ratio: 1; border: 3px solid #446; }
.slot:hover, .slot:focus { border-color: #ffd23f; }
.large { grid-column: span 2; grid-row: span 2; }`} />
      <P><DocLink to="layout">Layout</DocLink> explains tracks, <InlineCode>fr</InlineCode> and <InlineCode>minmax()</InlineCode>, and when flex is the better choice.</P>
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
      <P>If C# has to fill in the dialog first, for example with the name of an item, open it with <InlineCode>SetAttribute("open", "")</InlineCode>.</P>
    </div>
  );
}

function TabsRecipe() {
  const [tab, setTab] = React.useState<'video' | 'audio'>('video');
  return (
    <div>
      <div className="inline-flex gap-px bg-[#1A1A1A]" role="tablist" aria-label="Tabs recipe demo">
        {(['video', 'audio'] as const).map((t) => (
          <label key={t} className={cn('relative cursor-pointer px-10 py-4 text-[14px] font-bold uppercase tracking-wider transition-colors duration-150', tab === t ? 'bg-[#FFB900] text-black' : 'bg-metro-card-hover text-metro-text-secondary hover:text-metro-text')}>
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
      <P>Arrows move the focus, Enter chooses, and C# hears <InlineCode>change</InlineCode>. The radio stays in the layout, only without a look: with <InlineCode>display: none</InlineCode> the gamepad could not reach it.</P>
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

function SelectRecipe() {
  return (
    <div>
      <InputSelectDemo />
      <CodeBlock language="css" code={`select { width: 400px; padding: 10px 16px; font: inherit; color: #fff; background: #334; border: 2px solid #778; }
select:focus, select:open { border-color: #ffb000; outline: 0; }
select::picker-icon    { color: #ffb000; }                                     /* the arrow */
select::picker(select) { margin: 8px 0; max-height: 400px; background: #223; }  /* the open list */
option:focus           { color: #000; background: #ffb000; }                   /* the highlight */`} />
      <CodeBlock language="csharp" code={`var language = page.Get("language");
language.AddEventListener("change", _ => SetLanguage(SelectControl.ValueOf(language)));`} />
      <P>The open list lies above the whole page, so no scrolling panel cuts it, and your CSS styles all of it. A gamepad works the same way. One choice per select; <InlineCode>multiple</InlineCode> and <InlineCode>&lt;optgroup&gt;</InlineCode> are not supported. More in <DocLink to="forms">Forms &amp; controls</DocLink>.</P>
    </div>
  );
}

function ListRecipe() {
  return (
    <div>
      <InputKeyedListDemo />
      <CodeBlock language="csharp" code={`// in Loaded; "player" is the id of a <template> with one row
list = page.AddList("player", page.Get("players"), (Player p) => p.Id,
    (row, p) => row.QuerySelector(".name").TextContent = p.Name);
list.OnClick(".kick", p => Kick(p));   // a button in the row
list.Update(players);                  // again whenever the players change`} />
      <P>The fill code runs for every row on each <InlineCode>Update</InlineCode>, so set everything in it that can change, and connect buttons once with <InlineCode>list.OnClick</InlineCode>. Put names from players into <InlineCode>TextContent</InlineCode>, never into <InlineCode>InnerHtml</InlineCode>.</P>
      <P>For hundreds or thousands of items, <InlineCode>AddVirtualList</InlineCode> takes the row height as well and builds only the rows near the visible part. The container needs a height and <InlineCode>overflow-y: auto</InlineCode>, and all rows the same height. <DocLink to="patterns">Patterns</DocLink> has the details.</P>
      <CodeBlock language="csharp" code={`list = page.AddVirtualList("player", page.Get("players"), 60, (Player p) => p.Id, FillRow);   // one row every 60px`} />
    </div>
  );
}

function FrameRecipe() {
  return (
    <div>
      <CodeBlock language="css" code={`.frame {
  border: 32px solid #96622a;                          /* thickness, and the look without the picture */
  border-image: url(frame.png) 32 fill round;          /* after border; 32 = pixels of the picture */
}`} />
      <P>The corners keep their shape at any size of the panel. Try the repeat modes and the outset on <DocLink to="styling">Styling</DocLink>.</P>
    </div>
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
        { icon: <Code2 size={16} strokeWidth={1.5} />, title: 'Name it', detail: src === 'file' ? 'the path is enough, nothing to register' : 'RegisterTexture("minimap", …)', color: '#0078D7' },
        { icon: <MonitorPlay size={16} strokeWidth={1.5} />, title: 'In the page', detail: src === 'file' ? 'url(car.png)' : src === 'runtime' ? 'runtime:minimap' : 'runtime:intro', color: '#107C10' },
      ]} />
      <Segmented label="texture source" value={src} onChange={setSrc} options={['file', 'runtime', 'video'] as const} />
      <CodeBlock code={code} language={src === 'file' ? 'html' : 'csharp'} />
      <P>Pictures are PNG or JPEG files that ship with the game. An address on the web is reported as LOAD003.</P>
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
  return (
    <div>
      <DataTable head={['Pattern', 'Write']} rows={[
        ['A change of state', 'transition on the element, the new value in :focus or a class'],
        ['Runs by itself', '@keyframes with infinite, and alternate for back and forth'],
        ['Plays once', 'An animation on the class or on [open] that shows the element'],
        ['One after another', 'The same animation, another animation-delay per :nth-child()'],
      ]} />
      <CodeBlock language="css" code={`button { transition: transform .15s ease-out; }
button:focus { transform: translateX(16px); }

.health.low { animation: warn .5s infinite alternate; }
@keyframes warn { to { background: rgba(120, 0, 0, .7); } }`} />
      <P><DocLink to="animation">Animation</DocLink> has a playground for every property and shows what each one costs.</P>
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
        ['disabled', 'no clicks, no focus, no drag'],
        ['hidden', 'not there at all'],
        ['tabindex="0" / "-1"', 'can have the focus / only by a click, from C# or as a place in a drag'],
      ]} />
      <P>Ignore your own game keys while <InlineCode>page.EditedField</InlineCode> is not null: the player is typing. Events and focus rules are on <DocLink to="input-focus">Input &amp; focus</DocLink>.</P>
    </div>
  );
}

/* ─────────────────────────── Drag and drop ────────────────────────────── */
function DragRecipe() {
  return (
    <div>
      <InputDragDemo />
      <CodeBlock language="csharp" code={`slot.AddEventListener("dragover", e => { if (Fits(slot, e.Dragged)) e.PreventDefault(); });   // accept
slot.AddEventListener("drop", e => slot.AppendChild(e.Dragged));                              // move it`} />
      <CodeBlock language="css" code={`.item:dragging   { opacity: .3; }                    /* what stays behind */
.slot:drag-over  { border-color: #3fd0c9; }          /* what would take it now */
.item:drag-image { box-shadow: 0 12px 24px #000; }   /* what follows the pointer */`} />
      <P>Write <InlineCode>draggable="true"</InlineCode> on the items. In HtmlUi, G or gamepad X picks up and Enter or gamepad A puts down, with the same events as the mouse. The three states exist only in HtmlUi, so give each its own rule. The full rules are on <DocLink to="input-focus">Input &amp; focus</DocLink>.</P>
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
Element row = page.AddFromTemplate("row", parent);   // one row
var list = page.AddList("row", parent, (Item i) => i.Id, FillRow);
list.Update(items);               // rows follow the data
list.ScrollTo(key);  list.Focus(key);`,
    Element: `e.TextContent = "text";
e.ClassList.Set("ready", condition);
e.SetAttribute("value", "0.7");  e.RemoveAttribute("disabled");
e.SetStyle("--progress", "0.4");
e.OnClick(() => { });
e.AddEventListener("change", ev => { });`,
    Events: `page.FocusChanged  += (_, e) => { };  // e.Element: new focus / null, focus sound
page.HoverChanged  += (_, e) => { };  // e.Element: mouse over control / null
page.Activated     += (_, e) => { };  // e.Element was clicked
page.Focus(e);  page.ReducedMotion = true;
page.Cursor;      // "pointer" etc. — the game shows it
page.IsDragging;      // a slider, scrollbar or draggable follows the mouse
page.DraggedElement;  // the draggable on its way, or null`,
  } as const;
  const [tab, setTab] = React.useState<keyof typeof tabs>('View');
  return (
    <div>
      <Segmented label="surface" value={tab} onChange={setTab} options={Object.keys(tabs) as (keyof typeof tabs)[]} />
      <CodeBlock code={tabs[tab]} language="csharp" />
      <P>Several views may be visible at once. The view with the higher <InlineCode>SortingOrder</InlineCode> draws in front. Every visible view receives input, so disable input on the views behind the front one. On Android and the web, StreamingAssets are not files. Download the pages, put them into a <InlineCode>MemoryResourceLoader</InlineCode> and set it in <InlineCode>view.Services</InlineCode>. All members are in the <DocLink to="api-reference">C# API reference</DocLink>.</P>
    </div>
  );
}

/* ─────────────────────────── 8 · Supported CSS ────────────────────────── */
function CssVisual() {
  return (
    <div>
      <div className="my-4 space-y-3">
        <div><p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Tags that exist</p>
          <div className="flex flex-wrap gap-1">{['div', 'span', 'p', 'h1–h6', 'a', 'button', 'img', 'input', 'select', 'option', 'label', 'progress', 'form', 'ul', 'ol', 'li', 'header', 'main', 'section', 'nav', 'footer', 'article', 'aside', 'strong', 'b', 'em', 'i', 'u', 's', 'small', 'br', 'hr', 'dialog', 'template'].map((t) => <code key={t} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">&lt;{t}&gt;</code>)}</div></div>
        <div><p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Selectors</p>
          <div className="flex flex-wrap gap-1">{[':hover', ':focus', ':focus-visible', ':focus-within', ':checked', ':disabled', ':open', ':dragging', ':drag-over', ':drag-image', ':placeholder-shown', ':has()', ':not()', ':is()', ':nth-child()', '::before', '::after', '::picker(select)', '::picker-icon'].map((t) => <code key={t} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">{t}</code>)}</div></div>
        <div><p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Units</p>
          <div className="flex flex-wrap gap-1">{['px', '%', 'em', 'rem', 'vw', 'vh', 'vmin', 'vmax', 'fr', 'calc()', 'var()'].map((t) => <code key={t} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">{t}</code>)}</div></div>
      </div>
      <P className="mt-3">The <DocLink to="css-reference">CSS reference</DocLink> has every property and selector, what is missing and what to use instead.</P>
    </div>
  );
}

/* ─────────────────────────── 9 · Diagnostics ──────────────────────────── */
const MINI_CODES: [string, string][] = [
  ['HTML005', 'same id twice → class for many'], ['HTML010', 'listener never rests → change only on diff'],
  ['CSS010', 'unknown property → take the suggestion'], ['CSS012', 'var() undefined → define on :root'],
  ['CSS014', 'partially applied → read which part is missing'], ['LOAD003', 'remote stylesheet → ship it next to the page'],
  ['LIST001', 'two items with the same key → use an id'], ['LIST003', 'virtual list does not scroll → height and overflow-y: auto'],
  ['TEXT002', 'damaged font → replace the .ttf'],
];
function DiagRecipe() {
  const [q, setQ] = React.useState('');
  const rows = MINI_CODES.filter(([c, m]) => !q || `${c} ${m}`.toLowerCase().includes(q.toLowerCase()));
  return (
    <div>
      <div className="relative my-3 max-w-sm">
        <Input aria-label="Filter codes" value={q} onChange={(e) => setQ(e.target.value)} placeholder="Filter codes. Try CSS." />
        <Search size={16} strokeWidth={1.5} className="pointer-events-none absolute bottom-2.5 right-3 text-metro-text-disabled" />
      </div>
      <pre className="border border-metro-border bg-metro-surface p-4 font-mono text-[12px] leading-relaxed text-metro-text-body">
        {`pause.html(12,4): error CSS010: unknown property 'colr' Hint: did you mean 'color'?`}
      </pre>
      <div className="mt-3 grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {rows.map(([c, m]) => (
          <div key={c} className="flex gap-3 bg-metro-card px-3 py-2"><Badge variant={c.startsWith('HTML') ? 'orange' : c.startsWith('CSS') ? 'blue' : c.startsWith('LOAD') ? 'yellow' : c.startsWith('LIST') ? 'teal' : 'red'}>{c}</Badge><span className="text-[12.5px] text-metro-text-body">{m}</span></div>
        ))}
      </div>
      <P>All codes with their fixes: <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink>.</P>
    </div>
  );
}

/* ───────────────────────── 10 · Looks wrong ───────────────────────────── */
const SYMPTOMS = [
  { id: 'height', label: '% height dead', broken: 'height: 100% — parent has no height', fixed: 'body { height: 100vh }', render: (fixed: boolean) => (
    <div className={cn('mx-auto w-40 border border-dashed border-metro-input-border', fixed ? 'h-36 flex flex-col' : 'h-10')}>
      <div className={cn('bg-[#0078D7]', fixed ? 'flex-1' : 'h-36')} />
    </div>) },
  { id: 'wide', label: 'a bit too wide', broken: 'width + padding + border stack up', fixed: '* { box-sizing: border-box }', render: (fixed: boolean) => (
    <div className="mx-auto w-52 border-4 border-[#FFB900] bg-metro-card-hover p-3" style={{ width: fixed ? 208 : 264 }}>
      <div className="bg-[#107C10] py-2 text-center font-mono text-[11px] text-white">{fixed ? '208 incl. padding' : '208 + padding + border'}</div>
    </div>) },
  { id: 'position', label: 'wrong place', broken: 'absolute anchors to the wrong ancestor', fixed: 'position: relative on the intended parent', render: (fixed: boolean) => (
    <div className="relative mx-auto h-28 w-56 border border-dashed border-metro-input-border">
      <div className={cn('absolute bg-[#D83B01] px-3 py-2 font-mono text-[11px] font-bold text-white', fixed ? 'bottom-2 right-2' : 'left-2 top-2')}>corner</div>
      <span className="absolute bottom-1 left-2 font-mono text-[10px] text-metro-text-disabled">{fixed ? 'parent is the containing block' : 'viewport is the containing block'}</span>
    </div>) },
  { id: 'reset', label: 'Windows 95 buttons', broken: 'UA chrome: raised box, default font', fixed: 'button { border:0; background:none; color:inherit; font:inherit }', render: (fixed: boolean) => (
    <div className="flex justify-center"><button type="button" className={fixed ? 'bg-[#0078D7] px-6 py-3 font-bold text-white' : 'border-2 border-outset bg-[#c0c0c0] px-6 py-2 text-black'}>Resume</button></div>) },
] as const;

function LooksWrong() {
  const [sel, setSel] = React.useState<(typeof SYMPTOMS)[number]['id']>('height');
  const s = SYMPTOMS.find((x) => x.id === sel)!;
  return (
    <div>
      <div className="my-3 flex flex-wrap gap-1">
        {SYMPTOMS.map((x) => (
          <button key={x.id} type="button" onClick={() => setSel(x.id)} aria-pressed={sel === x.id}
            className={cn('px-3 py-1.5 text-[11px] font-bold uppercase tracking-wider transition-colors duration-150', sel === x.id ? 'bg-[#E81123] text-white' : 'bg-metro-card-hover text-metro-text-secondary hover:text-metro-text')}>{x.label}</button>
        ))}
      </div>
      <div className="grid items-start gap-4 sm:grid-cols-2">
        <div className="border border-metro-border bg-metro-card p-4">
          <p className="mb-3 font-mono text-[11px] text-metro-error-text">Broken: {s.broken}</p>
          {s.render(false)}
        </div>
        <div className="border border-[#107C10] bg-metro-card p-4">
          <p className="mb-3 font-mono text-[11px] text-metro-success-text">Fixed: {s.fixed}</p>
          {s.render(true)}
        </div>
      </div>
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
          <div className="mt-3 h-3 w-full bg-metro-border"><div className="h-full bg-[#107C10] transition-all duration-300" style={{ width: `${pct}%` }} /></div>
          <p className="mt-1 font-mono text-[11px] text-metro-text-secondary">{pct}% complete. Stop and fix the first unchecked item.</p>
        </div>
        <div className="space-y-3">
          {widths.map(([label, w]) => (
            <div key={label}>
              <p className="mb-1 font-mono text-[11px] text-metro-text-secondary">{label}</p>
              <div className="border border-metro-input-border p-1.5" style={{ width: `${Math.min(100, (w / 2560) * 100)}%` }}>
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
    check: `$ htmlui.ps1 check pause.html --strict\n(no output: the page is fine)`,
    render: `$ htmlui.ps1 render menu.html -o out.png --input "down submit"\nout.png 1920x1080, 90 ms`,
    texts: `$ htmlui.ps1 texts StreamingAssets/ui -o it.txt --code Assets/Scripts\ncollected 42 texts → it.txt (existing translations kept)`,
  }[cmd];
  return (
    <div>
      <div className="flex flex-wrap gap-1">
        {(['check', 'render', 'texts'] as const).map((c) => (
          <button key={c} type="button" onClick={() => setCmd(c)} aria-pressed={cmd === c}
            className={cn('px-3 py-1.5 font-mono text-[11px] font-bold uppercase transition-colors duration-150', cmd === c ? 'bg-[#0078D7] text-white' : 'bg-metro-card-hover text-metro-text-secondary hover:text-metro-text')}>{c}</button>
        ))}
      </div>
      <div className="mt-3 grid items-start gap-4 sm:grid-cols-2">
        <pre className="overflow-x-auto border border-metro-border bg-metro-surface p-4 font-mono text-[12px] leading-relaxed text-metro-text-body">{out}</pre>
        {cmd === 'render'
          ? <img src="images/menu.png" alt="menu.html rendered by the CLI" className="w-full border border-metro-border" />
          : <div className="flex h-40 items-center justify-center border border-dashed border-metro-input-border bg-metro-card font-mono text-[11px] text-metro-text-secondary">{cmd === 'check' ? '✓ nothing to show — that is success' : 'it.txt — one text per line, ready to translate'}</div>}
      </div>
      <P>Preview hidden states without C#: <InlineCode>--show id</InlineCode> unhides, <InlineCode>--class body:low</InlineCode> adds a class, <InlineCode>--open id</InlineCode> opens a dialog, <InlineCode>--check id</InlineCode> checks a box. <InlineCode>--time</InlineCode> shows an animation at a moment, <InlineCode>--language</InlineCode> a translation, and <InlineCode>--input</InlineCode> plays steps such as <InlineCode>right submit</InlineCode>, <InlineCode>grab</InlineCode> or <InlineCode>drag:100,100,400,100</InlineCode>. <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink> lists all options.</P>
    </div>
  );
}

/* ─────────────────────────────── Page ─────────────────────────────────── */
const TOC = tocFromMarkdown(guideRaw);

export default function GuidedGuide() {
  const [showRaw, setShowRaw] = React.useState(false);
  return (
    <div>
      <PageHeader
        eyebrow="Visual guide"
        title="The guide, visually"
        lead="Twenty short chapters, from the first page to the last check. Each one shows a mechanism live, with the code that matters. The complete guide.md, with whole pages to copy, is at the bottom."
        accent="#6B2C91"
      />

      <Chapter n="01" title="Follow the work loop" accent="#0078D7" goal="Write, check, look, wire, play. Click a step to see its command.">
        <WorkLoop />
      </Chapter>

      <Chapter n="02" title="Build a complete screen" accent="#0078D7" goal="A pause menu from the HTML to the C#, and the difference between hiding a page and unloading it.">
        <CompleteScreen />
      </Chapter>

      <Chapter n="03" title="Apply the rules" accent="#6B2C91" goal="These habits keep a page working on every screen and with every input device.">
        <DataTable head={['Do', 'Do not']} rows={RULES} />
      </Chapter>

      <Chapter n="04" title="Build a HUD" accent="#107C10" goal="Pin cards to the corners and update them by id. Drag the health below 25 and watch C# add the .low class.">
        <HudRecipe />
      </Chapter>

      <Chapter n="05" title="Build an inventory grid" accent="#107C10" goal="Columns of the same width, as many as fit, and one item that covers two by two cells.">
        <InventoryRecipe />
      </Chapter>

      <Chapter n="06" title="Open a dialog without C#" accent="#E81123" goal="Two attributes open and close it. Escape clicks the button that data-cancel names.">
        <DialogRecipe />
      </Chapter>

      <Chapter n="07" title="Switch tabs without C#" accent="#D83B01" goal="One radio button inside each label. The selector :has(:checked) finds the chosen tab.">
        <TabsRecipe />
      </Chapter>

      <Chapter n="08" title="Build settings controls" accent="#6B2C91" goal="::before is the filled part of a slider and ::after the thumb. input is for a preview, change for saving.">
        <ControlsRecipe />
      </Chapter>

      <Chapter n="09" title="Offer a choice in a dropdown" accent="#6B2C91" goal="A select with one option per value, for mouse, keyboard and gamepad.">
        <SelectRecipe />
      </Chapter>

      <Chapter n="10" title="Fill a list from C#" accent="#00A5A5" goal="One template and one key per item. Rows keep their focus and their text when the data changes.">
        <ListRecipe />
      </Chapter>

      <Chapter n="11" title="Add pictures, frames, fonts and languages" accent="#6B2C91" goal="What a page can load, and how to show it in another language.">
        <SectionHeader accent="#6B2C91" icon={<Film size={16} strokeWidth={1.5} />}>Pictures and video</SectionHeader>
        <MediaRecipe />
        <SectionHeader accent="#D83B01" icon={<Frame size={16} strokeWidth={1.5} />}>A frame around a panel</SectionHeader>
        <FrameRecipe />
        <SectionHeader accent="#107C10" icon={<Type size={16} strokeWidth={1.5} />}>Fonts</SectionHeader>
        <FontRecipe />
        <SectionHeader accent="#0078D7" icon={<Languages size={16} strokeWidth={1.5} />}>Languages</SectionHeader>
        <I18nRecipe />
      </Chapter>

      <Chapter n="12" title="Animate elements" accent="#D83B01" goal="A transition for a change of state, keyframes for motion that runs by itself.">
        <AnimationRecipe />
      </Chapter>

      <Chapter n="13" title="Handle input and focus" accent="#107C10" goal="Mouse, keyboard and gamepad share one focus. Move it with the arrow keys; Enter activates.">
        <InputRecipe />
      </Chapter>

      <Chapter n="14" title="Drag and drop" accent="#107C10" goal="Items and slots, for the mouse and for the gamepad. The equipment slots take only one kind.">
        <DragRecipe />
      </Chapter>

      <Chapter n="15" title="Look up the C# members" accent="#6B2C91" goal="The view, the page, its elements and the events.">
        <ApiRecipe />
      </Chapter>

      <Chapter n="16" title="Check which HTML and CSS you can use" accent="#0078D7" goal="The supported tags, the most common selectors, and all units.">
        <CssVisual />
      </Chapter>

      <Chapter n="17" title="Fix messages by code" accent="#E81123" goal="Every message has a code, a place in the file and a hint.">
        <DiagRecipe />
      </Chapter>

      <Chapter n="18" title="Fix a screen that looks wrong" accent="#D83B01" goal="Choose what you see. The broken version is on the left, the fixed one on the right.">
        <LooksWrong />
      </Chapter>

      <Chapter n="19" title="Check the page before you finish" accent="#107C10" goal="Go through the list in order, and fix the first problem before you go on.">
        <Preflight />
      </Chapter>

      <Chapter n="20" title="Use the command-line tool" accent="#6B2C91" goal="Check, draw and translate pages without Unity. The picture was drawn by the tool.">
        <CliRecipe />
      </Chapter>

      <section className="mt-16 border border-metro-border bg-metro-card p-5">
        <div className="flex flex-wrap items-center gap-3">
          <BookOpenIcon />
          <div className="flex-1">
            <h2 className="text-[13px] font-extrabold uppercase tracking-wider text-metro-text">Appendix: the complete guide.md</h2>
            <p className="text-[12px] text-metro-text-secondary">The document from the repository, with every recipe as a whole page to copy.</p>
          </div>
          <ToggleField label="show guide.md" checked={showRaw} onChange={setShowRaw} />
        </div>
        {showRaw && (
          <div className="mt-5">
            <Toc headings={TOC} />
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


