import * as React from 'react';
import { FileCode2, Film, Gauge, MonitorPlay, Play as PlayIcon, Wrench } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Slider } from '@/components/ui/slider';
import {Callout, CodeBlock, DataTable, InlineCode, P, PageHeader, Procedure, QuitDialog, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, Segmented, Tranchenote } from '@/components/playground';
import { cn } from '@/lib/utils';
import sampleHtml from '@/content/examples/main-menu-sample.html?raw';

/* Original sample built for this guide, with its own names, copy, colours and
   code. The page itself is public/examples/main-menu-sample.html; sync-docs
   copies it here, so the shown code is the file that the reader opens. */

const CSS_TILES = `/* The button owns the box and the focus. Two spans own the paint. */
.tile { position: relative; min-width: 0; padding: 0; border: 0; background: none;
        color: #fff; font: inherit; text-align: left; }
.tile .fill, .tile .frame { position: absolute; inset: 0; transform: skewX(-8deg); }
.tile .frame { left: 10px; top: 10px; right: -10px; bottom: -10px; background: #000; }  /* shadow plate */
.tile .fill  { background: #2b3245; }
.tile.hero .fill { background: #c2274b; }                  /* variants change the fill only */
.tile .over  { position: absolute; left: 24px; top: 16px; font-size: 15px; }
.tile .label { position: absolute; left: 22px; bottom: 14px; font-size: 38px; }

.tile:focus { transform: translate(6px, -10px); outline: none; }   /* paint only, no new layout */
.tile:focus .fill { outline: 3px solid #ffd23f; outline-offset: 2px; }`;

const SPLASH_HTML = `<dialog id="splash" open data-cancel="start">
  <button id="start" autofocus commandfor="splash" command="close">
    <span class="title">ARENA</span><span class="press">PRESS ANY BUTTON</span>
  </button>
</dialog>`;

const CS_CONTROLLER = `using HtmlUi.Dom;
using HtmlUi.Engine;
using HtmlUi.Unity;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(HtmlUiView))]
public sealed class SampleMainMenu : MonoBehaviour
{
    [SerializeField] private string raceScene = "RaceTrack";
    [SerializeField] private HtmlUiView settingsView;   // another page, drawn in front
    private HtmlUiView view;
    private bool started;                               // splash dismissed?

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.Loaded += OnLoaded;
    }

    // Every visible view gets input, so the menu rests while settings cover it.
    private void Update() => view.InputEnabled = !settingsView.Visible;

    private void OnLoaded(HtmlUiView loaded)
    {
        UiPage page = loaded.Current;
        page.Get("version").TextContent = "v" + Application.version;
        page.Get("play").OnClick(() => SceneManager.LoadSceneAsync(raceScene));
        page.Get("settings").OnClick(() => settingsView.Visible = true);
        page.Get("quit-confirm").OnClick(Application.Quit);

        // The page closes the splash by itself. C# only remembers it and moves the focus.
        Element splash = page.Get("splash");
        splash.AddEventListener("close", _ =>
        {
            started = true;
            page.Focus(page.Get("play"));
        });
        if (started) splash.RemoveAttribute("open");    // no splash again after a hot reload
    }

    /// <summary>Call this when the connection changes.</summary>
    public void ShowConnection(bool isOnline)
    {
        if (!view.IsLoaded) return;
        view.Current.Get("link-state").TextContent = isOnline ? "Connected" : "Offline";
        view.Current.Get("notice").Hidden = isOnline;
    }
}`;

const CS_BACKGROUND = `using HtmlUi.Css;
using HtmlUi.Unity;
using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(HtmlUiView))]
public sealed class MenuBackdrop : MonoBehaviour
{
    private HtmlUiView view;
    private VideoPlayer player;

    private void Awake()
    {
        view = GetComponent<HtmlUiView>();
        view.Loaded += _ => ShowBackdrop();
        player = gameObject.AddComponent<VideoPlayer>();
        player.source = VideoSource.Url;
        player.url = Application.streamingAssetsPath + "/ui/main-menu/background.mp4";
        player.renderMode = VideoRenderMode.APIOnly;            // a texture, no mesh
        player.audioOutputMode = VideoAudioOutputMode.None;
        player.isLooping = true;
        player.errorReceived += (_, message) => Debug.LogWarning(message, this);
        player.prepareCompleted += OnPrepared;
        player.Prepare();
    }

    private void OnPrepared(VideoPlayer prepared)
    {
        prepared.Play();
        view.RegisterTexture("backdrop", prepared.texture, everyFrame: true);
        ShowBackdrop();
    }

    // The film and the page are ready in either order, so both events end here.
    private void ShowBackdrop()
    {
        if (view.IsLoaded && player.isPrepared)
            view.Current.Get("backdrop").SetStyle("background-image", "url(runtime:backdrop)");
    }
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
  const playRef = React.useRef<HTMLButtonElement>(null);
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  // Nullable until the splash is dismissed and PLAY is focused for real.
  const [focused, setFocused] = React.useState<string | null>(null);
  const [link, setLink] = React.useState<'Connecting…' | 'Connected' | 'Offline'>('Connecting…');
  const [log, setLog] = React.useState('The splash is showing. Click it, or focus it and press Enter. The menu behind it takes no input.');

  // The tiles exist only after the splash; then PLAY gets the focus, as the controller does.
  React.useEffect(() => { if (started) playRef.current?.focus(); }, [started]);

  const bgStyle: React.CSSProperties =
    bg === 'colour' ? { background: '#141126' }
    : bg === 'image file' ? { background: 'linear-gradient(160deg,#26324e 0%,#10182a 55%,#0a0d18 100%)' }
    : { background: 'repeating-linear-gradient(115deg,#1b2340 0 26px,#141b31 26px 52px)' };

  const dismiss = () => {
    if (started) return;
    setStarted(true);
    setLog('Splash closed. The dialog sent "close", and the controller moved the focus to PLAY.');
  };

  return (
    <div>
      <div className="mm-demo-stage relative h-[430px] select-none overflow-hidden border border-metro-border bg-[#141126]" style={bgStyle}>
        {/* backdrop film shimmer for the runtime-video choice */}
        {bg === 'runtime video' && <div className="mm-shimmer absolute inset-0 opacity-30" />}
        <style>{`@keyframes mmShift { to { background-position-x: 52px; } } .mm-shimmer { background: repeating-linear-gradient(115deg, transparent 0 26px, rgba(120,180,255,.18) 26px 52px); animation: mmShift 3s linear infinite; } @keyframes mmPress { 60% { opacity: 0; } } .mm-press { animation: mmPress 1.2s steps(1) infinite; }`}</style>

        {!started ? (
          <button type="button" onClick={dismiss} className="absolute inset-0 flex flex-col items-center justify-center gap-3 bg-black/45 text-white focus:outline-none">
            <span className="font-mono text-[13px] font-bold uppercase tracking-[0.55em] text-white/70">Starfall</span>
            <span className="text-6xl font-extrabold uppercase italic tracking-tight" style={{ textShadow: '5px 5px 0 #000' }}>Arena</span>
            <span className="mm-press mt-6 text-xl font-bold uppercase tracking-widest" style={{ textShadow: '3px 3px 0 #000' }}>Press any button</span>
            <span className="absolute bottom-4 font-mono text-[11px] text-white/60">an open dialog: nothing behind it takes input</span>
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
                <button type="button" onClick={() => { const next = link === 'Connecting…' ? 'Connected' : link === 'Connected' ? 'Offline' : 'Connecting…'; setLink(next); if (next === 'Offline') setNotice(true); setLog(`Link state is now "${next}". ShowConnection writes it to #link-state and shows the notice when offline.`); }}
                  className="block font-mono text-[10px] uppercase text-white/60 hover:text-white" title="Simulate a change of the connection">
                  {link} · click to change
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
                <Button size="sm" className="w-full" onClick={() => { setCovered(false); setLog('Settings closed. The menu gets input again.'); }}>Close settings</Button>
              </div>
            )}

            <nav className={cn('absolute inset-x-8 bottom-16 flex items-end gap-4 transition-opacity duration-200', covered && 'pointer-events-none opacity-40')} aria-label="Sample main menu">
              {TILES.map((t) => (
                <button key={t.id} ref={t.id === 'play' ? playRef : undefined} type="button" disabled={covered}
                  onFocus={() => setFocused(t.label)}
                  onMouseEnter={(e) => e.currentTarget.focus()}
                  onClick={() => {
                    if (t.id === 'quit') setQuitOpen(true);
                    else if (t.id === 'settings') { setCovered(true); setLog('Settings opened over the menu. The menu has InputEnabled = false while they are open.'); }
                    else setLog(`"${t.label}" clicked. OnLoaded connects this id to your code.`);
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

        <QuitDialog open={quitOpen} onClose={(how) => { setQuitOpen(false); setLog(how); }} />
      </div>

      <div className="mt-3 flex flex-wrap items-end gap-x-6 gap-y-3">
        <Segmented label="backdrop source" value={bg} onChange={setBg} options={['colour', 'image file', 'runtime video'] as const} />
        <span className="max-w-md pb-1 font-mono text-[11px] leading-relaxed text-metro-text-secondary">{log}</span>
      </div>
      <p className="mm-demo-caption mt-2 font-mono text-[11px] text-metro-text-disabled">
        {bg === 'colour' && 'Backdrop: the page colour only. No texture is registered.'}
        {bg === 'image file' && 'Backdrop: a picture next to the page, named in the CSS. No C# is needed.'}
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
        <Tranchenote color="#FFD23F">:focus outline on the fill</Tranchenote>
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

// C#, in OnLoaded:
rooms = page.AddList("room", page.Get("rooms"), (Room r) => r.Id, (row, room) =>
{
    row.QuerySelector(".name").TextContent = room.Name;
    row.QuerySelector(".count").TextContent = room.Count + "/8";
    row.QuerySelector(".join").TextContent = room.IsJoined ? "LEAVE" : "JOIN";
});
rooms.OnClick(".join", room => ToggleJoin(room.Id));
rooms.Update(lobby.Rooms);

// each time the server sends a new list:
rooms.Update(lobby.Rooms);`}
      controls={<span className="pb-1 font-mono text-[11px] text-metro-text-secondary">Click JOIN: the game data changes, then Update fills the rows again.</span>}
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
        lead="Build a complete main menu: a press-any-button splash, a row of skewed tiles, a profile chip, footer key hints, a film behind it and a quit dialog. Try the screen first, then read how each layer works."
        accent="#0078D7"
      />

      <SectionHeader accent="#0078D7" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>Try the screen</SectionHeader>
      <MainMenuDemo />
      <P>
        This demo is a browser simulation. The page below is the real one: it is a single HTML file, and most of what you just used
        (splash, focus, quit dialog, Escape) is in it without any C#.
      </P>

      <SectionHeader accent="#00A5A5" icon={<FileCode2 size={16} strokeWidth={1.5} />}>The page</SectionHeader>
      <Procedure title="put the page into your project"
        steps={[
          <>Save the page below as <InlineCode>Assets/StreamingAssets/ui/main-menu/main-menu.html</InlineCode>.</>,
          <>Add an <InlineCode>HtmlUiView</InlineCode> to the scene and set <InlineCode>Page</InlineCode> to <InlineCode>main-menu/main-menu.html</InlineCode>.</>,
          <>Press Play. The splash, the focus and the quit dialog work already. The C# further down connects PLAY, SETTINGS and QUIT.</>,
        ]}
        verify="Enter, a click or gamepad A closes the splash. The arrows then move along the tiles, and Escape opens the quit dialog with the focus on STAY."
      />
      <CodeBlock code={sampleHtml} language="html" className="max-h-[36rem] overflow-y-auto" />
      <div className="mt-3 flex flex-wrap gap-2">
        <Button asChild variant="secondary"><a href="examples/main-menu-sample.html" target="_blank" rel="noreferrer"><FileCode2 size={16} strokeWidth={1.5} /> Open this page in the browser</a></Button>
      </div>

      <SectionHeader accent="#6B2C91" icon={<PlayIcon size={16} strokeWidth={1.5} />}>Layer 1: the splash is a dialog</SectionHeader>
      <P>
        An open dialog blocks everything behind it and holds the focus. That is all a splash needs. The dialog starts with{' '}
        <InlineCode>open</InlineCode>, one button fills it, and that button closes it. <InlineCode>data-cancel="start"</InlineCode> lets
        Escape and gamepad B close it too.
      </P>
      <CodeBlock code={SPLASH_HTML} language="html" />
      <P>
        When it closes, the dialog sends <InlineCode>close</InlineCode>. The controller uses that event to put the focus on PLAY.
        Without it nothing has the focus until the player presses an arrow key. For buttons that HtmlUi does not use itself, let your
        own Input System action call <InlineCode>page.Submit()</InlineCode> while the splash is open: it clicks the focused button.
      </P>
      <CodeBlock code={CS_CONTROLLER} language="csharp" />

      <SectionHeader accent="#D83B01" icon={<Gauge size={16} strokeWidth={1.5} />}>Layer 2: place the zones</SectionHeader>
      <P>
        Each zone is positioned absolutely, so a long name in the chip cannot push the tiles. The viewport line scales the whole
        1920×1080 design to the real screen.
      </P>
      <DataTable head={['Zone', 'Position', 'Why']} rows={[
        ['Brand', 'left and top', 'Fixed size, never moves'],
        ['Profile chip', 'right and top; a flex row inside', 'Grows to the left when the name is long'],
        ['Notice', 'right, below the chip; starts hidden', 'C# shows it with Hidden = false'],
        ['Tile row', 'left, right and bottom; flex with align-items: flex-end', 'Tiles share the width and stand on one line'],
        ['Hazard rule', 'full width; repeating-linear-gradient', 'Needs no picture'],
        ['Footer', 'full width at the bottom; the version has margin-left: auto', 'Key hints left, version right'],
      ]} />
      <P>
        The <InlineCode>flex</InlineCode> value sets the share of each tile: <InlineCode>1.7 1 0</InlineCode> for PLAY,{' '}
        <InlineCode>1.1 1 0</InlineCode> for the middle ones, <InlineCode>.6 1 0</InlineCode> for QUIT. The hero tile is also taller.
      </P>

      <SectionHeader accent="#107C10" icon={<Film size={16} strokeWidth={1.5} />}>Layer 3: one skewed tile</SectionHeader>
      <TileAnatomy />
      <CodeBlock code={CSS_TILES} language="css" />
      <Callout tone="blue" title="Why the skew is on the spans">
        <p>
          A skew on the button would also slant its text. With the skew on the spans, the text stays straight and one{' '}
          <InlineCode>:focus</InlineCode> rule serves every variant. A <InlineCode>clip-path</InlineCode> would cut off the shadow plate
          and the outline.
        </p>
      </Callout>

      <SectionHeader accent="#6B2C91" icon={<Film size={16} strokeWidth={1.5} />}>Layer 4: a film or a picture behind it</SectionHeader>
      <P>
        The gradient on <InlineCode>body</InlineCode> is what players see until a picture is ready. For a still, write{' '}
        <InlineCode>background-image: url(background.png)</InlineCode> on <InlineCode>#backdrop</InlineCode>; no C# is needed. For a film,
        play it with a VideoPlayer and register its texture:
      </P>
      <CodeBlock code={CS_BACKGROUND} language="csharp" />

      <SectionHeader accent="#E81123" icon={<Wrench size={16} strokeWidth={1.5} />}>Layer 5: the quit dialog</SectionHeader>
      <P>
        The QUIT tile has <InlineCode>commandfor="quit-dialog" command="show-modal"</InlineCode>, and STAY has{' '}
        <InlineCode>command="close"</InlineCode>. The body has <InlineCode>data-cancel="quit"</InlineCode>, so Escape in the menu clicks
        QUIT and opens the dialog. The dialog has <InlineCode>data-cancel="quit-stay"</InlineCode>, so a second Escape clicks STAY. Only{' '}
        <InlineCode>quit-confirm</InlineCode> needs C#. A first-run offer is one more dialog: C# opens it with{' '}
        <InlineCode>SetAttribute("open", "")</InlineCode> and writes a PlayerPrefs flag so that it appears once.
      </P>

      <SectionHeader accent="#00A5A5">The next screen: a lobby</SectionHeader>
      <P>
        A lobby keeps the backdrop and the footer and has a list in the middle. The server changes that list all the time, so use{' '}
        <InlineCode>AddList</InlineCode>: rows keep the focus and the scroll position when the data changes. The{' '}
        <DocLink to="patterns">Patterns page</DocLink> explains it.
      </P>
      <LobbyExample />

      <SectionHeader accent="#107C10">Check the whole menu</SectionHeader>
      <CodeBlock language="powershell" code={`$page = "Assets/StreamingAssets/ui/main-menu/main-menu.html"
./Tools~/htmlui.ps1 check $page --strict
./Tools~/htmlui.ps1 render $page -o splash.png
./Tools~/htmlui.ps1 render $page -o tile.png   --input "submit right right"
./Tools~/htmlui.ps1 render $page -o quit.png   --input "submit cancel"
./Tools~/htmlui.ps1 render $page -o notice.png --input "submit" --show notice --size 1280x800`} />
      <P>
        The command line runs no C#, so nothing has the focus after the splash and the first <InlineCode>right</InlineCode> goes to PLAY.
        In the game the controller has put it there already.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'A screen in front of the menu',
            wrong: <>Settings open in a second view while the menu still has <InlineCode>InputEnabled</InlineCode>. Both views react to the same key.</>,
            right: <>Set <InlineCode>InputEnabled = false</InlineCode> on the view behind, or make the settings a dialog in the same page.</>,
          },
          {
            title: 'The backdrop texture',
            wrong: <><InlineCode>url(https://…)</InlineCode> for the film or the picture. HtmlUi loads nothing from the web and reports LOAD003.</>,
            right: <>Ship the file with the game. A film becomes a texture that you register as <InlineCode>runtime:backdrop</InlineCode>.</>,
          },
        ]}
      />
      <P>
        Next: build the smaller screens in the <DocLink to="tutorials">tutorial</DocLink>, or make tiles with pictures in{' '}
        <DocLink to="styling">Buttons &amp; textures</DocLink>.
      </P>
    </div>
  );
}
