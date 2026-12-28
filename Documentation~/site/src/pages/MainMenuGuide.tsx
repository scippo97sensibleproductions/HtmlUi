import * as React from 'react';
import { ArrowRight, Eye, FileCode2, Film, Gauge, MonitorPlay, Play as PlayIcon, Wrench } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Slider } from '@/components/ui/slider';
import {Callout, CodeBlock, DataTable, InlineCode, P, PageHeader, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, Segmented, ToggleField, Tranchenote } from '@/components/playground';
import { cn } from '@/lib/utils';

/* Original sample built for this guide. It recreates the *technique* of a
   production main menu (splash layer, skewed tile row, profile chip, footer
   hints, quit dialog, background video texture) with original names, copy,
   colours and code. No assets or text come from any other project. */

const HTML_SAMPLE = `<body data-focus-on-hover data-cancel="quit">
  <div id="backdrop"></div>

  <main id="splash">
    <p class="kicker">STARFALL</p>
    <h1 class="brand">ARENA</h1>
    <p class="press">PRESS ANY BUTTON</p>
  </main>

  <main id="menu" hidden>
    <p class="kicker">STARFALL</p>
    <h1 class="brand small">ARENA</h1>

    <section class="chip">
      <div class="avatar">V</div>
      <div><div id="pilot-name">PILOT</div><div id="link-state">Connecting…</div></div>
    </section>

    <section id="notice" hidden>
      <div><b>OFFLINE</b><p id="notice-text">Saved progress only.</p></div>
      <button id="notice-ok" class="tile small">OK</button>
    </section>

    <nav class="tiles">
      <button id="play" class="tile hero" data-nav-left="none">
        <span class="over">Quick race or private lobby</span><span class="label">PLAY</span>
      </button>
      <button id="hangar" class="tile">
        <span class="over">Tune your machine</span><span class="label">HANGAR</span>
      </button>
      <button id="briefing" class="tile">
        <span class="over">Lessons and rules</span><span class="label">BRIEFING</span>
      </button>
      <button id="settings" class="tile">
        <span class="over">Display, sound, keys</span><span class="label">SETTINGS</span>
      </button>
      <button id="quit" class="tile danger" data-nav-right="none"
              commandfor="quit-dialog" command="show-modal">
        <span class="label">QUIT</span>
      </button>
    </nav>

    <div class="rule"></div>
    <footer>
      <span><b>◄ ►</b> Move</span><span><b>ENTER</b> Select</span>
      <span><b>ESC</b> Quit</span><span id="version">v0.1.0</span>
    </footer>
  </main>

  <dialog id="quit-dialog" data-cancel="quit-stay">
    <div class="panel">
      <h2>Quit to desktop?</h2>
      <button id="quit-stay" autofocus commandfor="quit-dialog" command="close">STAY</button>
      <button id="quit-confirm">QUIT</button>
    </div>
  </dialog>
</body>`;

const CSS_TILES = `/* One tile, three layers. The button owns layout and focus.
   Spans own the paint, so :focus can move the whole tile by transform. */
.tile {
  position: relative; min-width: 0; padding: 0;
  border: 0; background: none; color: #fff; font: inherit;
}
.tile .fill, .tile .frame {
  position: absolute; inset: 0; transform: skewX(-8deg);
}
.tile .frame { left: 10px; top: 10px; background: #000; }      /* hard offset shadow plate */
.tile .fill  { background: #2b3245; }                          /* variant classes recolour this */
.tile.hero .fill { background: #c2274b; }
.tile.danger .fill { background: #3a3a3a; }
.tile .over  { position: absolute; left: 24px; top: 18px; font-size: 13px; letter-spacing: 2px; }
.tile .label { position: absolute; left: 22px; bottom: 16px; font-size: 30px; font-weight: 700; }
.tile.hero .label { font-size: 64px; }

/* Focus lifts the tile and outlines the plate. Animating transform
   keeps layout still, so this costs paint only. */
.tile:focus { transform: translate(6px, -10px); }
.tile:focus .frame { outline: 3px solid #ffd23f; outline-offset: 2px; }
.tile:focus .fill::after {
  content: ""; position: absolute; left: 0; right: 0; bottom: 0; height: 10px;
  background: repeating-linear-gradient(90deg, #ffd23f 0 10px, #111 10px 20px);
  animation: march .5s steps(2) infinite;   /* steps() gives the mechanical tick */
}
@keyframes march { to { background-position-x: 20px; } }`;

const CS_CONTROLLER = `using HtmlUi.Engine;
using HtmlUi.Unity;
using UnityEngine;

[RequireComponent(typeof(HtmlUiView))]
public sealed class SampleMainMenu : MonoBehaviour
{
    public string RaceScene = "RaceTrack";     // PLAY loads this, asynchronously
    private HtmlUiView view;
    private bool started;                       // splash dismissed?
    private bool settingsOpen;                  // a covering screen is open?

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.InputEnabled = false;              // splash takes no menu input
        view.Loaded += v => Bind(v.Current);
    }

    private void Update()
    {
        // Any confirmed action dismisses the splash (mouse click counts too:
        // route your Input System "confirm" action here).
        if (!started && view.IsLoaded && AnyButtonPressed()) DismissSplash();
        // While a covering screen is open, the menu must not react.
        view.InputEnabled = started && !settingsOpen;
    }

    private void Bind(UiPage page)
    {
        page.Get("version").TextContent = "v" + Application.version;
        page.Get("play").OnClick(() => LoadScene(RaceScene));
        page.Get("hangar").OnClick(OpenHangar);
        page.Get("settings").OnClick(() => { settingsOpen = true; OpenSettings(); });
        page.Get("quit-confirm").OnClick(Application.Quit);
        ShowMenu(page);
    }

    private void DismissSplash()
    {
        started = true;
        ShowMenu(view.Current);
    }

    private void ShowMenu(UiPage page)
    {
        page.Get("splash").Hidden = started;
        page.Get("menu").Hidden = !started;
        if (started) page.Focus(page.Get("play"));   // land on PLAY for pad users
    }
    // LoadScene/OpenHangar/OpenSettings/AnyButtonPressed are your game code.
}`;

const CS_BACKGROUND = `// Optional: a looping film or still behind the menu.
// Ship background.mp4 (or .png) next to the page. Registration is the only
// C# the background needs; the page keeps its own colour fallback.
private void Awake()
{
    view.Loaded += ApplyBackdrop;
    var player = gameObject.AddComponent<VideoPlayer>();
    player.source = VideoSource.Url;
    player.url = Path.Combine(Application.streamingAssetsPath,
                              "ui/main-menu/background.mp4");
    player.renderMode = VideoRenderMode.APIOnly;   // no mesh, texture only
    player.isLooping = true;
    player.audioOutputMode = VideoAudioOutputMode.None;
    player.prepareCompleted += _ =>
    {
        player.Play();
        view.RegisterTexture("backdrop", player.texture, everyFrame: true);
        if (view.IsLoaded) ApplyBackdrop(view);
    };
    player.Prepare();
}

private void ApplyBackdrop(HtmlUiView v)
{
    v.Current.Get("backdrop")
        .SetStyle("background-image", "url(runtime:backdrop)");
    // A still image needs no registration:
    //   .SetStyle("background-image", "url(background.png)");
}`;

type BgSource = 'colour' | 'image file' | 'runtime video';

interface DemoTile { id: string; label: string; over?: string; grow: number; h: string; fill: string; font: string }

const TILES: DemoTile[] = [
  { id: 'play', label: 'PLAY', over: 'Quick race or private lobby', grow: 1.7, h: 'h-36', fill: '#C2274B', font: 'text-4xl' },
  { id: 'hangar', label: 'HANGAR', over: 'Tune your machine', grow: 1.15, h: 'h-24', fill: '#2B3245', font: 'text-lg sm:text-xl' },
  { id: 'briefing', label: 'BRIEFING', over: 'Lessons and rules', grow: 1, h: 'h-24', fill: '#2B3245', font: 'text-lg sm:text-xl' },
  { id: 'crew', label: 'CREW', over: 'Tune your pilot', grow: 1.3, h: 'h-24', fill: '#2B3245', font: 'text-xl' },
  { id: 'settings', label: 'SETTINGS', over: 'Display, sound, keys', grow: 1.15, h: 'h-24', fill: '#2B3245', font: 'text-lg sm:text-xl' },
  { id: 'quit', label: 'QUIT', grow: 0.6, h: 'h-16', fill: '#3A3A3A', font: 'text-base sm:text-lg' },
];

function MainMenuDemo() {
  const [started, setStarted] = React.useState(false);
  const [bg, setBg] = React.useState<BgSource>('runtime video');
  const [notice, setNotice] = React.useState(false);
  const [covered, setCovered] = React.useState(false);
  const [quitOpen, setQuitOpen] = React.useState(false);
  const [offerOpen, setOfferOpen] = React.useState(false);
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  // Nullable until the splash is dismissed and PLAY is focused for real.
  const [focused, setFocused] = React.useState<string | null>(null);
  const [link, setLink] = React.useState<'Connecting…' | 'Connected' | 'Offline'>('Connecting…');
  const [log, setLog] = React.useState('The splash is showing. Click it, or focus it and press Enter. Menu input stays off until the splash is dismissed.');

  const bgStyle: React.CSSProperties =
    bg === 'colour' ? { background: '#141126' }
    : bg === 'image file' ? { background: 'linear-gradient(160deg,#26324e 0%,#10182a 55%,#0a0d18 100%)' }
    : { background: 'repeating-linear-gradient(115deg,#1b2340 0 26px,#141b31 26px 52px)' };

  const dismiss = () => {
    if (started) return;
    setStarted(true);
    setFocused('PLAY');
    setLog('Splash dismissed. The controller hides it, shows the menu, and focuses PLAY. Notice the same sequence in the C# below.');
  };

  return (
    <div>
      <div className="mm-demo-stage relative h-[430px] select-none overflow-hidden border border-metro-border" style={bgStyle}>
        {/* backdrop film shimmer for the runtime-video choice */}
        {bg === 'runtime video' && <div className="mm-shimmer absolute inset-0 opacity-30" />}
        <style>{`@keyframes mmShift { to { background-position-x: 52px; } } .mm-shimmer { background: repeating-linear-gradient(115deg, transparent 0 26px, rgba(120,180,255,.18) 26px 52px); animation: mmShift 3s linear infinite; } @keyframes mmPress { 60% { opacity: 0; } } .mm-press { animation: mmPress 1.2s steps(1) infinite; }`}</style>

        {!started ? (
          <button type="button" onClick={dismiss} className="absolute inset-0 flex flex-col items-center justify-center gap-3 bg-black/45 text-white focus:outline-none">
            <span className="font-mono text-[13px] font-bold uppercase tracking-[0.55em] text-white/70">Starfall</span>
            <span className="text-6xl font-extrabold uppercase italic tracking-tight" style={{ textShadow: '5px 5px 0 #000' }}>Arena</span>
            <span className="mm-press mt-6 text-xl font-bold uppercase tracking-widest" style={{ textShadow: '3px 3px 0 #000' }}>Press any button</span>
            <span className="absolute bottom-4 font-mono text-[11px] text-white/60">InputEnabled = false while this layer is up</span>
          </button>
        ) : (
          <>
            <div className="absolute left-8 top-6">
              <p className="font-mono text-[11px] font-bold uppercase tracking-[0.5em] text-white/60">Starfall</p>
              <p className="text-4xl font-extrabold uppercase italic leading-none text-white" style={{ textShadow: '4px 4px 0 #000' }}>Arena</p>
            </div>

            <div className="absolute right-8 top-6 flex items-center gap-3 bg-[#101828] py-2 pl-2 pr-5" style={{ boxShadow: '6px 6px 0 #000' }}>
              <span className="flex size-10 items-center justify-center bg-[#C2274B] text-lg font-extrabold italic text-white">V</span>
              <span>
                <span className="block text-[14px] font-bold leading-tight text-white">PILOT</span>
                <button type="button" onClick={() => { const next = link === 'Connecting…' ? 'Connected' : link === 'Connected' ? 'Offline' : 'Connecting…'; setLink(next); if (next === 'Offline') setNotice(true); setLog(`Link state is now "${next}". C# writes it to #link-state; the notice appears on disconnect.`); }}
                  className="block font-mono text-[10px] uppercase text-white/60 hover:text-white" title="Simulate the profile tick rewriting this line">
                  {link} · tap to simulate
                </button>
              </span>
            </div>

            {notice && (
              <div className="absolute right-8 top-28 flex w-80 items-center gap-4 border-l-8 border-[#C2274B] bg-[#101828] p-4" style={{ boxShadow: '6px 6px 0 #000' }}>
                <div className="flex-1">
                  <p className="text-[13px] font-bold uppercase tracking-widest text-white">Offline</p>
                  <p className="text-[12px] text-white/70">Saved progress only. Racing needs a connection.</p>
                </div>
                <Button size="sm" onClick={() => setNotice(false)}>OK</Button>
              </div>
            )}

            {covered && (
              <div className="absolute right-8 top-28 w-72 border border-[#444] bg-[#101828] p-4 text-white" style={{ boxShadow: '6px 6px 0 #000' }}>
                <p className="mb-3 text-[12px] font-bold uppercase tracking-widest">Settings (covering screen)</p>
                <label htmlFor="mm-volume" className="mb-3 flex items-center justify-between text-[13px]">Volume</label>
                <Slider id="mm-volume" defaultValue={[70]} max={100} className="mb-3 w-32" />
                <label htmlFor="mm-blur" className="mb-4 flex items-center justify-between text-[13px]">Motion blur</label>
                <Checkbox id="mm-blur" defaultChecked className="mb-4" />
                <Button size="sm" className="w-full" onClick={() => { setCovered(false); setLog('Settings closed. The menu sets InputEnabled back to true in its Update loop.'); }}>Close settings</Button>
              </div>
            )}

            <nav className={cn('absolute inset-x-8 bottom-16 flex items-end gap-4 transition-opacity duration-200', covered && 'pointer-events-none opacity-40')} aria-label="Sample main menu">
              {TILES.map((t) => (
                <button key={t.id} type="button" disabled={covered}
                  onFocus={() => setFocused(t.label)}
                  onMouseEnter={(e) => e.currentTarget.focus()}
                  onClick={() => {
                    if (t.id === 'quit') setQuitOpen(true);
                    else if (t.id === 'settings') { setCovered(true); setLog('Settings opened over the menu. The controller gates InputEnabled while a covering screen is open.'); }
                    else setLog(`"${t.label}" clicked. In the sample controller, Bind() routes this id to a scene load or a screen open.`);
                  }}
                  className={cn('group relative min-w-0 text-left focus:outline-none', t.h)}
                  style={{ flex: `${t.grow} 1 0`, transform: focused === t.label && !covered ? 'translate(6px,-10px)' : undefined, transition: 'transform 150ms ease' }}
                >
                  <span className="absolute inset-0 translate-x-2 translate-y-2 bg-black" style={{ transform: 'skewX(-8deg) translate(8px,8px)' }} />
                  <span className="absolute inset-0 flex flex-col justify-between overflow-hidden p-3" style={{ background: t.fill, transform: 'skewX(-8deg)' }}>
                    {t.over && <span title={t.over} className="truncate pl-2 font-mono text-[9px] uppercase tracking-widest whitespace-nowrap text-white/70">{t.over}</span>}
                    <span title={t.label} className={cn('truncate pl-2 font-extrabold uppercase italic whitespace-nowrap text-white', t.font)} style={{ textShadow: '3px 3px 0 #000' }}>{t.label}</span>
                  </span>
                  {focused === t.label && !covered && <span className="absolute -inset-1 border-[3px] border-[#FFD23F]" style={{ transform: 'skewX(-8deg)' }} />}
                </button>
              ))}
            </nav>

            <div className="absolute inset-x-0 bottom-10 h-2.5" style={{ background: 'repeating-linear-gradient(90deg,#FFD23F 0 14px,#111 14px 28px)' }} />
            <footer className="absolute inset-x-0 bottom-0 flex h-10 items-center gap-6 bg-black/70 px-8 font-mono text-[11px] text-white/80">
              <span><b className="text-white">◄ ►</b> Move</span>
              <span><b className="text-white">ENTER</b> Select</span>
              <span><b className="text-white">ESC</b> Quit</span>
              <span className="ml-auto uppercase tracking-widest text-white/50">Sample build 0.1.0</span>
            </footer>
          </>
        )}

        {quitOpen && (
          <div className="absolute inset-0 z-10 flex items-center justify-center bg-black/80 p-4" role="dialog" aria-modal="true" aria-label="Quit to desktop?">
            <div className="mm-demo-dialog w-full max-w-sm border border-[#444] bg-[#1A1A1A] p-5 text-white">
              <p className="mb-4 text-[15px] font-bold uppercase tracking-widest">Quit to desktop?</p>
              <div className="flex gap-2">
                <Button className="flex-1" onClick={() => { setQuitOpen(false); setLog('Stay clicked. This button also carries command="close" in the sample page, so the dialog closes even without this handler.'); }}>Stay</Button>
                <Button variant="danger" className="flex-1" onClick={() => { setQuitOpen(false); setLog('Quit clicked. The sample controller calls Application.Quit.'); }}>Quit</Button>
              </div>
              <p className="mm-demo-muted mt-3 font-mono text-[10px] text-white/50">Escape clicks Stay, because the dialog sets data-cancel="quit-stay".</p>
            </div>
          </div>
        )}

        {offerOpen && (
          <div className="absolute inset-0 z-10 flex items-center justify-center bg-black/80 p-4" role="dialog" aria-modal="true" aria-label="New here?">
            <div className="mm-demo-dialog w-full max-w-sm border border-[#444] bg-[#1A1A1A] p-5 text-white">
              <p className="mb-2 text-[15px] font-bold uppercase tracking-widest">New here?</p>
              <p className="mm-demo-muted mb-4 text-[13px] text-white/75">Three short lessons cover racing, tuning and crew basics.</p>
              <div className="flex gap-2">
                <Button className="flex-1" onClick={() => { setOfferOpen(false); setLog('Briefing clicked. The sample writes the offered flag first, so this dialog shows once per install.'); }}>Show me</Button>
                <Button variant="secondary" className="flex-1" onClick={() => setOfferOpen(false)}>Later</Button>
              </div>
            </div>
          </div>
        )}
      </div>

      <div className="mt-3 flex flex-wrap items-end gap-x-6 gap-y-3">
        <Segmented label="backdrop source" value={bg} onChange={setBg} options={['colour', 'image file', 'runtime video'] as const} />
        <ToggleField label="first run: show the offer" checked={offerOpen} onChange={(v) => { setOfferOpen(v); if (v) setStarted(true); }} />
        <span className="max-w-md pb-1 font-mono text-[11px] leading-relaxed text-metro-text-secondary">{log}</span>
      </div>
      <p className="mm-demo-caption mt-2 font-mono text-[11px] text-metro-text-disabled">
        {bg === 'colour' && 'Backdrop: the page colour only. No texture is registered.'}
        {bg === 'image file' && 'Backdrop: background.png next to the page. No C# registration is required.'}
        {bg === 'runtime video' && 'Backdrop: a VideoPlayer texture registered as runtime:backdrop with everyFrame: true. The shimmer stands in for the film.'}
      </p>
    </div>
  );
}

function TileAnatomy() {
  return (
    <div className="my-4 border border-metro-border bg-metro-card p-5">
      <div className="mx-auto max-w-md">
        <div className="relative h-28">
          <span className="absolute inset-0 translate-x-3 translate-y-3 bg-black" style={{ transform: 'skewX(-8deg) translate(12px,12px)' }} />
          <span className="absolute inset-0 bg-[#C2274B]" style={{ transform: 'skewX(-8deg)' }} />
          <span className="absolute left-5 top-3 font-mono text-[10px] uppercase tracking-widest text-white/70">over</span>
          <span className="absolute bottom-3 left-5 text-3xl font-extrabold italic text-white" style={{ textShadow: '3px 3px 0 #000' }}>PLAY <span className="align-middle font-mono text-[11px] not-italic text-white/60">label</span></span>
          <span className="absolute -inset-1 border-[3px] border-[#FFD23F]" style={{ transform: 'skewX(-8deg)' }} />
        </div>
      </div>
      <div className="mt-4 flex flex-wrap gap-2">
        <Tranchenote color="#2B3245">button: layout + focus only</Tranchenote>
        <Tranchenote color="#000000">frame: offset black plate</Tranchenote>
        <Tranchenote color="#C2274B">fill: variant colour</Tranchenote>
        <Tranchenote color="#FFD23F">:focus outline on the frame</Tranchenote>
      </div>
      <P>
        The button itself carries no background. Two absolutely positioned spans draw the skewed plate and its black offset. The label and
        the small over-line sit above them as ordinary positioned text. Because the button owns focus, one transform moves the whole tile, and
        variant classes only recolour the fill span.
      </P>
    </div>
  );
}

function LobbyExample() {
  const [rows, setRows] = React.useState([
    { name: 'Dock 7 Sprint', players: '3/8', ping: '42 ms', joined: false },
    { name: 'Rookie Yard', players: '5/8', ping: '67 ms', joined: false },
    { name: 'Night Circuit', players: '2/8', ping: '31 ms', joined: true },
  ]);
  return (
    <Playground title="Lobby list: template rows with a join state"
      code={`<div id="rooms"></div>
<template id="room">
  <div class="row">
    <span class="name">Room</span><span class="count">0/8</span>
    <button class="join">JOIN</button>
  </div>
</template>

// C# Bind():
foreach (var room in rooms)
{
    var row = page.AddFromTemplate("room", list);
    row.QuerySelector(".name").TextContent = room.Name;
    row.QuerySelector(".count").TextContent = room.Players;
    row.QuerySelector(".join").OnClick(() => Join(room.Id));
}`}
      controls={<span className="pb-1 font-mono text-[11px] text-metro-text-secondary">Click JOIN. C# rewires every cloned row in Loaded.</span>}
    >
      <div className="mm-demo-lobby mx-auto max-w-lg border border-metro-border">
        {rows.map((r, i) => (
          <div key={r.name} className="flex items-center gap-3 border-b border-metro-border-subtle bg-metro-surface px-4 py-3 last:border-0">
            <span className="mm-demo-lobby-name flex-1 text-[14px] font-semibold text-metro-text">{r.name}</span>
            <span className="mm-demo-lobby-meta font-mono text-[12px] text-metro-text-secondary">{r.players} · {r.ping}</span>
            <Button size="sm" variant={r.joined ? 'secondary' : 'primary'} onClick={() => setRows((ps) => ps.map((x, j) => j === i ? { ...x, joined: !x.joined } : x))}>
              {r.joined ? 'LEAVE' : 'JOIN'}
            </Button>
          </div>
        ))}
      </div>
    </Playground>
  );
}

export default function MainMenuGuide() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Step-by-step example"
        title="Recreate a main menu screen"
        lead="Build this shop-style main menu from an empty folder: a press-any-button splash, a skewed tile row, a profile chip, footer key hints and a quit dialog. The sample below is original work created for this guide. You can drive every state before you read the code."
        accent="#0078D7"
      />
      <div className="mb-2 flex flex-wrap gap-2">
        <Badge variant="blue">original sample</Badge>
        <Badge variant="green">splash → menu</Badge>
        <Badge variant="orange">runtime video backdrop</Badge>
        <Badge variant="purple">pad-first focus</Badge>
      </div>

      <SectionHeader accent="#0078D7" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>Drive the sample first</SectionHeader>
      <p className="mb-3 text-[13px] leading-relaxed text-metro-text-secondary">
        What you are looking at: a splash layer over a backdrop. Click it to dismiss the splash. The menu then shows a logo, a profile chip
        at the top right, a row of skewed tiles along the bottom, a hazard rule and a footer. Tab through the tiles, open Settings, open
        Quit, and switch the backdrop source. Each control below the stage tells you which mechanism it simulates.
      </p>
      <MainMenuDemo />

      <SectionHeader accent="#00A5A5" icon={<FileCode2 size={16} strokeWidth={1.5} />}>Set up the files</SectionHeader>
      <Procedure title="create the sample page"
        steps={[
          <>Create <InlineCode>StreamingAssets/ui/main-menu/main-menu.html</InlineCode> and <InlineCode>main-menu.css</InlineCode> in the same folder.</>,
          <>Add the viewport meta tag with <InlineCode>width=1920, height=1080</InlineCode>.</>,
          <>Put two fullscreen layers in the body: <InlineCode>#splash</InlineCode> and <InlineCode>#menu</InlineCode>. Hide <InlineCode>#menu</InlineCode> with the <InlineCode>hidden</InlineCode> attribute.</>,
          <>Add the backdrop layer behind both, then the quit dialog after the menu.</>,
        ]}
        verify="the page renders in a browser with the splash covering the hidden menu, and check prints nothing."
      />
      <CodeBlock code={HTML_SAMPLE} language="html" />
      <p className="text-[12px] leading-relaxed text-metro-text-secondary">The full structure is above. Read it in order: backdrop, splash, menu, dialog. The next steps explain each layer.</p>

      <SectionHeader accent="#6B2C91" icon={<PlayIcon size={16} strokeWidth={1.5} />}>Layer 1: the splash and its dismissal</SectionHeader>
      <Procedure title="dismiss the splash on any button"
        steps={[
          <>Show the splash on top. Set <InlineCode>view.InputEnabled = false</InlineCode> in Awake, so menu buttons cannot take focus yet.</>,
          <>Poll your Input System confirm action (South/Cross, Enter, or a click routed through your input source).</>,
          <>On that action, set <InlineCode>started = true</InlineCode>, hide <InlineCode>#splash</InlineCode> and show <InlineCode>#menu</InlineCode>.</>,
          <>Call <InlineCode>page.Focus(page.Get("play"))</InlineCode> at once. Pad and keyboard players land on the primary action.</>,
          <>Each frame afterwards, keep <InlineCode>view.InputEnabled = started && !covered</InlineCode>, where covered means a settings, lobby or character screen is open.</>,
        ]}
        verify="pressing any confirmed button swaps the layers once, focus lands on PLAY, and re-pressing does nothing. The C# sample below shows the sequence."
      />
      <CodeBlock code={CS_CONTROLLER} language="csharp" />

      <SectionHeader accent="#D83B01" icon={<Gauge size={16} strokeWidth={1.5} />}>Layer 2: compose the menu</SectionHeader>
      <P>
        Position the brand at the top left and the profile chip at the top right. Put the tile navigation along the bottom, then add the
        hazard rule and the footer. Absolute positioning keeps each zone independent, so a narrow screen scales zones instead of reflowing them.
      </P>
      <DataTable head={['Zone', 'Positioning', 'Why']} rows={[
        ['Brand (top left)', 'absolute, left/top offsets', 'text never pushes the tile row'],
        ['Profile chip (top right)', 'absolute, right/top; flex row inside', 'avatar, name and link state update on their own schedule'],
        ['Notice banner', 'absolute, below the chip; hidden attribute', 'C# shows it on disconnect with Hidden = false'],
        ['Tile row', 'absolute bottom; flex with per-tile flex-grow', 'one row holds a hero tile and small tiles at any width'],
        ['Hazard rule', 'absolute, full width, repeating gradient', 'a 10px divider that needs no image asset'],
        ['Footer', 'absolute bottom bar; version has margin-left: auto', 'key hints left, version right, forever'],
      ]} />
      <Procedure title="size the tile row"
        steps={[
          <>Give the navigation <InlineCode>display: flex; align-items: flex-end; gap: 16px</InlineCode>, anchored to the bottom.</>,
          <>Set PLAY to <InlineCode>flex: 1.7 1 0</InlineCode> and a taller height. Set the middle tiles near <InlineCode>flex: 1.1 1 0</InlineCode>.</>,
          <>Set QUIT to about <InlineCode>flex: 0.6 1 0</InlineCode> and a shorter height. Destructive actions stay visually minor.</>,
          <>Put <InlineCode>data-nav-left="none"</InlineCode> on PLAY and <InlineCode>data-nav-right="none"</InlineCode> on QUIT, so focus stops at the row ends.</>,
        ]}
        verify="resizing the stage keeps one row. Focus stops at PLAY on the left and QUIT on the right. Nothing wraps."
      />

      <SectionHeader accent="#107C10" icon={<Film size={16} strokeWidth={1.5} />}>Layer 3: build one tile button</SectionHeader>
      <TileAnatomy />
      <CodeBlock code={CSS_TILES} language="css" />
      <Procedure title="build the skewed tile"
        steps={[
          <>Reset the button: no border, no background, inherited font and colour.</>,
          <>Add a <InlineCode>.fill</InlineCode> span and a <InlineCode>.frame</InlineCode> span. Position both absolutely and skew both by the same angle.</>,
          <>Offset the black frame by a few pixels. It reads as a hard shadow plate under the coloured fill.</>,
          <>Place the <InlineCode>.over</InlineCode> line at the top and the <InlineCode>.label</InlineCode> at the bottom, both absolutely positioned inside the button.</>,
          <>Recolour variants by changing only <InlineCode>.fill</InlineCode> background. Keep one <InlineCode>:focus</InlineCode> rule for every variant.</>,
        ]}
        verify="Tab moves across the row. The focused tile lifts by transform, its frame gains the yellow outline, and the bottom stripe ticks. The page does not re-layout."
      />
      <Callout tone="blue" title="Why spans instead of a ClipPath or border-radius">
        <p>
          The skew lives on the spans, not on the button. The button keeps a rectangular box, so layout, hit-testing and focus stay simple.
          The painted plates skew inside that box. A clip-path polygon would also cut the label, which you do not want here.
        </p>
      </Callout>

      <SectionHeader accent="#6B2C91" icon={<Film size={16} strokeWidth={1.5} />}>Layer 4: the backdrop film or still</SectionHeader>
      <P>
        The backdrop layer starts with the page colour. That colour is the fallback, so the menu still looks right before any texture loads
        and on machines without the film. Ship <InlineCode>background.mp4</InlineCode> or <InlineCode>background.png</InlineCode> next to the
        page. For a film, play it through a VideoPlayer in API-only mode, register its texture by name, and set it as a background image in
        Loaded. For a still, set the file URL directly. No registration is required.
      </P>
      <CodeBlock code={CS_BACKGROUND} language="csharp" />
      <Procedure title="register the backdrop texture"
        steps={[
          <>Create the VideoPlayer in Awake. Set its source URL and API-only render mode. Keep audio off for a menu loop.</>,
          <>On prepareCompleted, start playback and call <InlineCode>view.RegisterTexture("backdrop", player.texture, everyFrame: true)</InlineCode>.</>,
          <>In Loaded, set <InlineCode>background-image</InlineCode> on <InlineCode>#backdrop</InlineCode> to <InlineCode>url(runtime:backdrop)</InlineCode>.</>,
          <>Handle prepare errors with a warning log. The colour fallback underneath keeps the menu readable.</>,
        ]}
        verify="changing the backdrop source control above swaps colour, still and film without touching the menu. The menu never freezes while the film prepares."
      />

      <SectionHeader accent="#E81123" icon={<Wrench size={16} strokeWidth={1.5} />}>Layer 5: dialogs and the first-run offer</SectionHeader>
      <P>
        The QUIT tile carries <InlineCode>commandfor="quit-dialog" command="show-modal"</InlineCode>, so the confirm dialog opens with no
        C#. The dialog sets <InlineCode>data-cancel</InlineCode> to its safe button and autofocuses that button. Escape therefore clicks Stay.
        The QUIT confirm button needs C# only, because it calls <InlineCode>Application.Quit</InlineCode>. For a first-run offer, check a
        PlayerPrefs flag once, write it before you show the dialog, and focus the lesson button. Turn on the first-run switch in the demo to
        rehearse that dialog.
      </P>
      <CodeBlock language="html" code={`<button id="quit" commandfor="quit-dialog" command="show-modal">QUIT</button>

<dialog id="quit-dialog" data-cancel="quit-stay">
  <button id="quit-stay" autofocus
          commandfor="quit-dialog" command="close">STAY</button>
  <button id="quit-confirm">QUIT</button>
</dialog>`} />

      <SectionHeader accent="#00A5A5">Second example: a lobby list screen</SectionHeader>
      <P>
        A lobby reuses the same layers with one difference. The centre holds a scrolling list instead of a tile row. Build each row from a
        template, wire its JOIN button when you clone it, and update counts by class. The menu backdrop and footer stay unchanged.
      </P>
      <LobbyExample />
      <Procedure title="build the lobby list"
        steps={[
          <>Place an empty <InlineCode>#rooms</InlineCode> container and one <InlineCode>&lt;template&gt;</InlineCode> row under it.</>,
          <>Style the row as a flex row: name left, count and ping in the middle, JOIN button right.</>,
          <>In Loaded, clear the list and clone one row per room with <InlineCode>AddFromTemplate</InlineCode>.</>,
          <>Write the room name and player count with <InlineCode>TextContent</InlineCode>, then hook JOIN with <InlineCode>OnClick</InlineCode> in the same loop.</>,
        ]}
        verify="clicking JOIN flips only that row. Reloading the page rebuilds the list from C#, because Bind runs in Loaded."
      />

      <SectionHeader accent="#107C10">Verify the whole menu</SectionHeader>
      <Procedure title="pre-flight the main menu"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> on the page and fix every message.</>,
          <>Render the splash, the menu and the open quit dialog with <InlineCode>--open quit-dialog</InlineCode>.</>,
          <>Drive it with <InlineCode>--input "submit"</InlineCode> to dismiss the splash, then <InlineCode>"right submit"</InlineCode> to choose.</>,
          <>Check the longest pilot name and the offline notice at 1920×1080, 1280×800 and 2560×1080.</>,
        ]}
        verify="the splash dismisses into a focused PLAY tile, Escape opens Quit and lands on Stay, and no text overflows at any tested size."
      />
      <p className="text-[14px] leading-relaxed text-metro-text-body">
        Next step: open the standalone sample file in a browser to compare its static layout with the live demo above, then take the
        procedure to your own menu. Change the names, colours and actions. Keep the layering, the flex ratios and the focus rules.
      </p>
      <div className="mt-3 flex flex-wrap gap-2">
        <Button asChild><a href="examples/main-menu-sample.html" target="_blank" rel="noreferrer"><FileCode2 size={16} strokeWidth={1.5} /> Open the standalone HTML sample</a></Button>
        <Button asChild variant="secondary"><DocLink to="tutorials" className="no-underline">Build the pause menu next</DocLink></Button>
      </div>
      <WrongRight
        pairs={[
          {
            title: 'Covering screens',
            wrong: <>Leaving the menu view interactive while Settings or a lobby covers it — every visible view receives input, so pad presses leak through.</>,
            right: <>Gate <InlineCode>view.InputEnabled = started &amp;&amp; !settingsOpen</InlineCode> in the controller&apos;s Update loop (splash included), and focus PLAY on dismiss for pad users.</>,
          },
          {
            title: 'Skewed tiles',
            wrong: <>Skewing the button itself — its hit area, focus ring and children warp with it, and animating the skew re-runs layout.</>,
            right: <>The button owns layout and focus; absolute <InlineCode>.fill</InlineCode>/<InlineCode>.frame</InlineCode> spans own the paint. <InlineCode>:focus</InlineCode> lifts the tile by <InlineCode>transform</InlineCode> (paint only).</>,
          },
          {
            title: 'Backdrop video',
            wrong: <>A remote <InlineCode>url(https://…)</InlineCode> background (LOAD003) or an unregistered <InlineCode>runtime:</InlineCode> name — nothing draws.</>,
            right: <>Ship the film/still next to the page; register the <InlineCode>VideoPlayer</InlineCode> texture once (<InlineCode>everyFrame: true</InlineCode>) and keep a colour fallback in the page.</>,
          },
        ]}
      />

      <p className="mt-6 flex items-center gap-2 text-[12px] text-metro-text-secondary">
        <ArrowRight size={14} strokeWidth={1.5} /> The sample names, copy, colours and code on this page were created for this guide. They do not come from any game project.
        <Eye size={14} strokeWidth={1.5} className="shrink-0" /> Screenshots in this guide are generated demos, not captures of another game.
      </p>
      <Badge variant="outline" className="mt-2">Original sample · Starfall Arena</Badge>
    </div>
  );
}
