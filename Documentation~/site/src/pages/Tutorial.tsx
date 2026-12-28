import * as React from 'react';
import { ArrowRight, Check } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import {Callout, CodeBlock, DataTable, InlineCode, P, PageHeader, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { cn } from '@/lib/utils';

/* The three-screen tutorial rebuilt as build-along projects: each project is
   a live replica, the full HTML + C# that produces it in Unity, a step-by-step
   procedure with a verify line, and a wrong-vs-right contrast. Code strings
   mirror guide.md §4 verbatim; keep them in sync when the guide changes. */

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

const HUD_HTML = `<!doctype html>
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
</html>`;

const HUD_CS = `page.Get("speed").TextContent = speed.ToString();
page.Get("health-bar").SetAttribute("value",
    health.ToString(CultureInfo.InvariantCulture));        // 0..1
page.Get("health").ClassList.Set("low", health < 0.25f);`;

const SETTINGS_HTML = `<!doctype html>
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
  input[type=range]::after { width: 24px; height: 24px; margin-top: -12px;
                             left: calc(var(--value) * (100% - 24px)); background: #fff; }
  input[type=checkbox] { width: 36px; height: 36px; border: 4px solid #fff; background: transparent; }
  input[type=checkbox]:checked { background: #ffb000; }
  .text { width: 400px; height: 48px; padding: 0 12px; font: inherit; }
  .text:placeholder-shown { color: #888; }
</style>
</head>
<body>
  <div class="row"><label for="volume">Volume</label>
    <input id="volume" type="range" min="0" max="100" value="80"></div>
  <div class="row"><label for="shake">Camera shake</label>
    <input id="shake" type="checkbox" checked></div>
  <div class="row"><label for="name">Name</label>
    <input id="name" class="text" maxlength="20" placeholder="Your name"></div>
</body>
</html>`;

const SETTINGS_CS = `var volume = page.Get("volume");
volume.AddEventListener("input",  _ => SetVolume(RangeValue.Of(volume).Fraction)); // while it moves
volume.AddEventListener("change", _ => Save());                                     // when released
page.Get("shake").AddEventListener("change",
    e => SetShake(e.Target.HasAttribute("checked")));
page.Get("name").AddEventListener("change",
    e => SetName(e.Target.GetAttribute("value")));`;

function PauseDemo() {
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  // Nullable state — nothing looks focused until focus actually lands.
  const [focused, setFocused] = React.useState<string | null>(null);
  const [visible, setVisible] = React.useState(true);
  return (
    <div className="relative h-64 overflow-hidden border border-metro-border" style={{ background: 'linear-gradient(135deg,#1b1f3b,#3a1c5c)' }}>
      <div className={cn('absolute left-1/2 top-1/2 w-64 -translate-x-1/2 -translate-y-1/2 transition-opacity duration-200', visible ? 'opacity-100' : 'pointer-events-none opacity-0')}>
        <p className="mb-4 text-3xl font-bold text-white">Paused</p>
        <div className="flex flex-col gap-2">
          {(['Resume', 'Restart', 'Quit'] as const).map((item) => (
            <button key={item} type="button"
              onFocus={() => setFocused(item)}
              onMouseEnter={(e) => e.currentTarget.focus()}
              onClick={() => { if (item === 'Resume') setVisible(false); }}
              className={cn('h-12 px-5 text-left text-[15px] font-bold transition-all duration-150 focus:outline-none',
                focused === item ? 'translate-x-3 bg-[#FFB000] text-black' : 'border border-white/20 bg-[#222222]/80 text-white')}>
              {item}
            </button>
          ))}
        </div>
      </div>
      {!visible && (
        <button type="button" onClick={() => setVisible(true)} className="absolute inset-x-0 bottom-0 bg-black/60 py-2 font-mono text-[11px] text-white">
          Hidden but still loaded (Visible = false). Click to show again — no reload.
        </button>
      )}
    </div>
  );
}

function HudDemo() {
  const [health, setHealth] = React.useState([72]);
  const [speed, setSpeed] = React.useState([128]);
  const low = health[0] < 25;
  return (
    <div>
      <div className="relative h-52 border border-metro-border bg-[#151A24]">
        <div className={cn('absolute bottom-4 left-4 w-60 p-4 text-white transition-colors duration-300', low ? 'bg-[rgba(120,0,0,0.75)]' : 'bg-black/50')}>
          <span className="text-[11px] font-bold uppercase tracking-wider">Health</span>
          <div className="mt-2 h-4 w-full bg-white/20">
            <div className={cn('h-full transition-all duration-150', low ? 'bg-[#FF4040]' : 'bg-[#46D369]')} style={{ width: `${health[0]}%` }} />
          </div>
          <span className="mt-1 block font-mono text-[11px] text-white/70">{health[0]} / 100{low ? ' — .low class applied, warn running' : ''}</span>
        </div>
        <div className="absolute bottom-4 right-4 bg-black/50 px-4 py-3 font-mono text-xl text-white">
          {speed[0]} <span className="text-[11px] text-white/60">km/h</span>
        </div>
      </div>
      <div className="mt-3 flex flex-wrap gap-6">
        <div className="block w-52">
          <span id="hud-health-label" className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">health (drives .low &lt; 25)</span>
          <Slider aria-labelledby="hud-health-label" value={health} onValueChange={setHealth} max={100} step={1} />
        </div>
        <div className="block w-52">
          <span id="hud-speed-label" className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">speed (TextContent)</span>
          <Slider aria-labelledby="hud-speed-label" value={speed} onValueChange={setSpeed} max={320} step={1} />
        </div>
      </div>
    </div>
  );
}

function SettingsReplica() {
  const [volume, setVolume] = React.useState([80]);
  const [shake, setShake] = React.useState(true);
  const [name, setName] = React.useState('Robin');
  const [log, setLog] = React.useState('Drag Volume, flip the checkbox, edit the name. The log shows what C# receives.');
  return (
    <div className="border border-metro-border bg-metro-card">
      <div className="grid gap-0 sm:grid-cols-[1fr_220px]">
        <div className="px-5 py-2">
          <div className="flex h-14 items-center gap-4 border-b border-metro-border-subtle">
            <span className="w-28 text-[13px] text-metro-text">Volume</span>
            <Slider value={volume} onValueChange={(v) => { setVolume(v); setLog(`input → SetVolume(${(v[0] / 100).toFixed(2)}) — live preview`); }} onValueCommit={() => setLog('change → Save() — released, fires once')} max={100} step={1} className="flex-1" />
            <span className="w-12 text-right font-mono text-[12px] text-metro-text">{volume[0]}</span>
          </div>
          <div className="flex h-14 items-center gap-4 border-b border-metro-border-subtle">
            <span className="w-28 text-[13px] text-metro-text">Camera shake</span>
            <Checkbox checked={shake} onCheckedChange={(v) => { setShake(v === true); setLog(`change → SetShake(${v === true})`); }} />
            <span className="font-mono text-[11px] text-metro-text-secondary">{shake ? 'checked' : 'unchecked'}</span>
          </div>
          <div className="flex h-14 items-center gap-4">
            <span className="w-28 text-[13px] text-metro-text">Name</span>
            <Input value={name} maxLength={20} onChange={(e) => setName(e.target.value)} placeholder="Your name" className="max-w-56" />
          </div>
        </div>
        <div className="border-t border-metro-border-subtle px-4 py-3 sm:border-l sm:border-t-0">
          <p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-disabled">event log (what C# receives)</p>
          <p className="font-mono text-[11px] leading-relaxed text-metro-text-body">{log}</p>
        </div>
      </div>
    </div>
  );
}

export default function Tutorial() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · End-to-end tutorial"
        title="Build three screens, in order"
        lead="Build three screens in one sitting: a pause menu, a HUD, and settings with a confirm dialog. Each project gives you a live replica, the complete page and C# that produce it in Unity, numbered build steps, and the failure each step prevents. If a verification line fails, stop there — fix that step before you move on."
        accent="#0078D7"
      />
      <div className="mb-2 flex flex-wrap gap-2">
        <Badge variant="blue">≈ 30 minutes</Badge>
        <Badge variant="green">checkpoints included</Badge>
        <Badge variant="orange">no prior HtmlUi needed</Badge>
      </div>
      <P>
        Prerequisites: <DocLink to="getting-started">Getting started</DocLink> done (package installed, one button shown),
        and a scene with an <InlineCode>HtmlUiView</InlineCode>. Each project below is self-contained — copy the page
        first, then add the C# — and each ends with the same outside-Unity proof the guide uses: <InlineCode>check</InlineCode> silent,
        then a render driven with arrows.
      </P>

      {/* ------------------------------------------------------------------ */}
      <SectionHeader accent="#0078D7">
        <span className="flex items-center gap-2">Project 1 — Pause menu
          <a href="#/full-guide" className="ml-2 inline-flex items-center gap-1 text-[10px] normal-case tracking-normal text-metro-link underline underline-offset-4">open the guide chapter <ArrowRight size={12} strokeWidth={1.5} /></a>
        </span>
      </SectionHeader>
      <P><strong className="text-metro-text">Outcome:</strong> a centred flex column where <InlineCode>:focus</InlineCode> alone moves the player&apos;s choice, and Escape returns to Resume.</P>
      <PauseDemo />
      <P>Drive it: Tab or click to focus, arrows to move, Enter to activate, Escape to resume. Resume hides the page with <InlineCode>Visible = false</InlineCode> — still loaded, no reload (the bar at the bottom brings it back).</P>
      <Procedure
        title="build the pause menu"
        steps={[
          <>Save <InlineCode>pause.html</InlineCode> with the viewport line. Reset the buttons first (<InlineCode>border: 0; background: none; color: inherit; font: inherit;</InlineCode>), then skin them; put <InlineCode>autofocus</InlineCode> on Resume.</>,
          <>Style <InlineCode>button:focus</InlineCode> (amber fill + <InlineCode>translateX</InlineCode>) and put <InlineCode>data-cancel="resume"</InlineCode> on <InlineCode>&lt;body&gt;</InlineCode> so Escape clicks Resume.</>,
          <>Add <InlineCode>HtmlUiView</InlineCode>, set <InlineCode>Page</InlineCode> to <InlineCode>pause.html</InlineCode>, subscribe to <InlineCode>Loaded</InlineCode> in <InlineCode>Awake</InlineCode>.</>,
          <>Wire inside <InlineCode>OnLoaded</InlineCode> only: Resume → <InlineCode>view.Visible = false</InlineCode>; Quit → <InlineCode>Application.Quit</InlineCode>.</>,
          <>Run <InlineCode>htmlui.ps1 check pause.html</InlineCode>, then <InlineCode>render … --input "right submit"</InlineCode>.</>,
        ]}
        verify="arrows and the pad move the amber block; Escape hides the menu (still loaded); after saving the file mid-game the menu still works because handlers reconnect in Loaded. Console: no messages."
      />
      <CodeBlock code={PAUSE_HTML} language="html" />
      <CodeBlock code={PAUSE_CS} language="csharp" />
      <WrongRight
        pairs={[
          {
            title: 'Hiding a menu',
            wrong: <><InlineCode>view.enabled = false</InlineCode> to “close” the menu — the page unloads, and re-enabling reloads it and re-raises <InlineCode>Loaded</InlineCode>.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> — off screen but still loaded. Use this for menus that open and close over live gameplay.</>,
          },
          {
            title: 'Reconnecting after a hot reload',
            wrong: <>Handlers connected once in <InlineCode>Awake</InlineCode> alone — after the first save the page is new and the old handlers point at a dead page (guide §10: “C# has no effect after saving”).</>,
            right: <>Everything connected inside <InlineCode>OnLoaded</InlineCode>. <InlineCode>Loaded</InlineCode> fires after the first load and after every reload.</>,
          },
        ]}
      />

      {/* ------------------------------------------------------------------ */}
      <SectionHeader accent="#107C10">
        <span className="flex items-center gap-2">Project 2 — HUD
          <a href="#/patterns" className="ml-2 inline-flex items-center gap-1 text-[10px] normal-case tracking-normal text-metro-link underline underline-offset-4">open the patterns <ArrowRight size={12} strokeWidth={1.5} /></a>
        </span>
      </SectionHeader>
      <P><strong className="text-metro-text">Outcome:</strong> corners that never steal clicks, values updated by <InlineCode>id</InlineCode>, a <InlineCode>.low</InlineCode> state at low health.</P>
      <HudDemo />
      <P>Drag health below 25: C# adds <InlineCode>.low</InlineCode>, the bar repaints red and the warning animation runs. The whole HUD sits over <InlineCode>pointer-events: none</InlineCode>, so clicks fall through to the game.</P>
      <Procedure
        title="build the HUD"
        steps={[
          <>Give <InlineCode>body</InlineCode> <InlineCode>pointer-events: none</InlineCode>; pin each card with <InlineCode>position: absolute</InlineCode> to its corner.</>,
          <>Paint the bar with <InlineCode>progress::before</InlineCode> (the track is the element&apos;s own background); colour it by the <InlineCode>.low</InlineCode> class and animate the warning with <InlineCode>@keyframes</InlineCode>.</>,
          <>From C#, set speed via <InlineCode>TextContent</InlineCode>, the bar via the <InlineCode>value</InlineCode> attribute (0–1, invariant culture), state via <InlineCode>ClassList.Set("low", …)</InlineCode>.</>,
          <>Scale the selected slot with <InlineCode>scale</InlineCode>. Never change its width — that re-runs layout every frame.</>,
          <>Drive it with arrows alone. A passive readout needs no focus; a control that needs focus must be a real <InlineCode>button</InlineCode>/<InlineCode>input</InlineCode>.</>,
        ]}
        verify="health under 25% flips the class and bar colour; clicks reach the game everywhere except directly on a card; setting the same text/class twice costs nothing."
      />
      <CodeBlock code={HUD_HTML} language="html" />
      <CodeBlock code={HUD_CS} language="csharp" />
      <WrongRight
        pairs={[
          {
            title: 'Reading a bar position',
            wrong: <>Measuring the fill&apos;s pixel width in C# to work out health.</>,
            right: <>Set the <InlineCode>value</InlineCode> attribute (0–1) and let <InlineCode>::before</InlineCode> paint it. The engine owns the mapping.</>,
          },
          {
            title: 'Stealing clicks',
            wrong: <>A transparent full-screen HUD root without <InlineCode>pointer-events: none</InlineCode> — clicks land on the HUD, not the game.</>,
            right: <><InlineCode>pointer-events: none</InlineCode> on the HUD root (and on any transparent overlay).</>,
          },
        ]}
      />

      {/* ------------------------------------------------------------------ */}
      <SectionHeader accent="#6B2C91">
        <span className="flex items-center gap-2">Project 3 — Settings + confirm dialog
          <a href="#/forms" className="ml-2 inline-flex items-center gap-1 text-[10px] normal-case tracking-normal text-metro-link underline underline-offset-4">open the controls chapter <ArrowRight size={12} strokeWidth={1.5} /></a>
        </span>
      </SectionHeader>
      <P><strong className="text-metro-text">Outcome:</strong> live-preview controls that commit on <InlineCode>change</InlineCode>, plus a no-code confirm dialog for destructive actions.</P>
      <SettingsReplica />
      <P>The log shows the split that matters: <InlineCode>input</InlineCode> while the slider moves (preview), <InlineCode>change</InlineCode> on release (save once).</P>
      <Procedure
        title="build settings, then wire them"
        steps={[
          <>Rows of label + control in flex; skin range with <InlineCode>::before</InlineCode> (fill) and <InlineCode>::after</InlineCode> (thumb), positioned by <InlineCode>var(--value)</InlineCode> (0–1). Skin the checkbox with <InlineCode>:checked</InlineCode>.</>,
          <>Wire <InlineCode>input</InlineCode> for preview, <InlineCode>change</InlineCode> for save; read values with <InlineCode>RangeValue.Of(el).Fraction</InlineCode> / <InlineCode>.Value</InlineCode> — never pixel math.</>,
          <>Add the confirm dialog with <InlineCode>commandfor</InlineCode>/<InlineCode>command</InlineCode> and <InlineCode>data-cancel</InlineCode> on the safe button (full recipe: <DocLink to="patterns">Patterns</DocLink>).</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode>, then drive the screen with arrows alone and confirm Escape picks the safe button.</>,
        ]}
        verify="dragging previews live; releasing saves once; the dialog traps focus and Escape picks the safe button; focus returns to the trigger on close."
      />
      <CodeBlock code={SETTINGS_HTML} language="html" />
      <CodeBlock code={SETTINGS_CS} language="csharp" />
      <WrongRight
        pairs={[
          {
            title: 'Preview vs commit',
            wrong: <>Saving on <InlineCode>input</InlineCode> — settings apply while the player still drags the slider.</>,
            right: <><InlineCode>input</InlineCode> previews (meter, volume); <InlineCode>change</InlineCode> commits (release, blur, Enter). Checkbox/text commit on <InlineCode>change</InlineCode>.</>,
          },
          {
            title: 'Reading slider position',
            wrong: <>Computing the value from the thumb&apos;s pixel position in C#.</>,
            right: <><InlineCode>RangeValue.Of(slider).Fraction</InlineCode> (0–1) or <InlineCode>.Value</InlineCode> (min–max). For 1–99: <InlineCode>min="1" max="99"</InlineCode> and cast to <InlineCode>int</InlineCode>.</>,
          },
        ]}
      />

      {/* ------------------------------------------------------------------ */}
      <SectionHeader accent="#0078D7" icon={<Check size={16} strokeWidth={1.5} />}>After the tutorial — prove each screen outside Unity</SectionHeader>
      <P>Every project passes the same pre-flight (guide §11). Run it for all three before you style states:</P>
      <Procedure
        title="pre-flight checklist"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> on each page. It must print nothing; with <InlineCode>--strict</InlineCode> warnings become errors.</>,
          <>Render every state with <InlineCode>--input "right submit"</InlineCode> and <InlineCode>--input "submit cancel"</InlineCode>, at 1920×1080, 1280×800 and 2560×1080. Preview runtime states with <InlineCode>--show</InlineCode>, <InlineCode>--class</InlineCode>, <InlineCode>--open</InlineCode>, <InlineCode>--check</InlineCode>.</>,
          <>Reach every control with arrows alone in Unity; confirm the focused control is visible and Escape lands where a player expects.</>,
          <>Swap in the longest texts (long names, big numbers, longest translation) and confirm nothing overflows its box.</>,
        ]}
        verify="check silent, renders matching at all three sizes, pad-only reachability, longest texts fitting. Stop at the first failure — an early failure invalidates every later check."
      />
      <CodeBlock language="powershell" code={`# Prove each screen outside Unity, at the sizes players use:
./Tools~/htmlui.ps1 check Assets/StreamingAssets/ui/pause.html
./Tools~/htmlui.ps1 render Assets/StreamingAssets/ui/pause.html -o out.png --input "right submit"
./Tools~/htmlui.ps1 render Assets/StreamingAssets/ui/settings.html -o out.png --input "right submit cancel" --language it.txt`} />
      <DataTable
        head={['Screen', 'Prove this state', 'Command shape']}
        rows={[
          ['Pause menu', 'Focus moved, submit taken, Escape resumes', '--input "right submit" / --input "submit cancel"'],
          ['HUD', '.low bar colour + warning at low health', '--class health:low'],
          ['Settings', 'Slider fill from --value; checked box skinned', '--input "right right submit" / --check shake'],
          ['Confirm dialog', 'Modal layout + autofocus on the safe button', '--open sure'],
        ]}
      />
      <P>
        Next, follow your curiosity: texture a button (<DocLink to="styling">Buttons &amp; textures</DocLink>),
        translate a page (<DocLink to="patterns">Patterns</DocLink>), animate a state change
        (<DocLink to="animation">Animation</DocLink>), or read the <DocLink to="full-guide">Visual guide</DocLink> chapter by chapter.
      </P>
      <div className="mt-4 flex flex-wrap gap-2">
        <Button asChild><a href="#/full-guide" className="no-underline">Continue to the complete guide</a></Button>
        <Button asChild variant="secondary"><a href="#/patterns" className="no-underline">Copy the patterns</a></Button>
      </div>
      <Callout tone="blue" title="If a step fails, stop there">
        <p>
          Each project ends on a <strong className="text-metro-text">You should see</strong> line. If yours differs, fix that step before moving on —
          later steps assume it. The common first-day failures are all in the <DocLink to="diagnostics">symptom table</DocLink> (dead <InlineCode>%</InlineCode> height,
          a box a little too wide, Windows-95 buttons); the <DocLink to="full-guide">Visual guide §15</DocLink> shows each broken/fixed pair live.
        </p>
      </Callout>
    </div>
  );
}
