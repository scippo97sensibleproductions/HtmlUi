import * as React from 'react';
import { Gauge, MonitorPlay, Settings2 } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { CodeBlock, InlineCode, PageHeader, P, Procedure, QuitDialog, SectionHeader, WrongRight } from '@/components/docs';
import { VERSION } from '@/config/site';
import menuHtml from '@/content/examples/menu.html?raw';
import settingsHtml from '@/content/examples/settings.html?raw';
import hudHtml from '@/content/examples/hud.html?raw';

/* Live recreations of the HtmlUi example patterns, in React. Each block pairs
   the working control with the HtmlUi HTML/CSS/C# that produces it in Unity. */

const MENU_HTML = `<body data-focus-on-hover data-cancel="resume">
  <div class="menu">
    <h1 id="title">Paused</h1>
    <button id="resume" autofocus>Resume</button>
    <button id="restart">Restart</button>
    <button id="quit">Quit</button>
  </div>
</body>
<style>
  button { height: 80px; padding: 0 32px; border: 0; background: #222; color: #fff;
           font: inherit; text-align: left; transition: transform .12s; }
  button:focus { background: var(--accent); color: #000; transform: translateX(16px); }
</style>`;

const SETTINGS_CS = `var volume = page.Get("volume");
volume.AddEventListener("input", _ => SetVolume(RangeValue.Of(volume).Fraction));
volume.AddEventListener("change", _ => Save());
page.Get("shake").AddEventListener("change",
    e => SetShake(e.Target.HasAttribute("checked")));`;

const HUD_CS = `page.Get("speed").TextContent = speed.ToString();
page.Get("health-bar").SetAttribute("value",
    health.ToString(CultureInfo.InvariantCulture));        // 0..1
page.Get("health").ClassList.Set("low", health < 0.25f);`;

function MenuDemo() {
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  const [focused, setFocused] = React.useState<string | null>(null);
  const [log, setLog] = React.useState('Hover or Tab to a button — focus follows the mouse, one highlight only — then press Enter.');
  const items = ['Resume', 'Restart', 'Quit'];
  return (
    <div className="border border-metro-border bg-metro-card p-6">
      <p className="mb-6 text-4xl font-extrabold text-metro-text">Paused</p>
      <div className="flex max-w-sm flex-col gap-2">
        {items.map((item) => (
          <button
            key={item}
            type="button"
            onFocus={() => setFocused(item)}
            onMouseEnter={(e) => e.currentTarget.focus()}
            onClick={() => setLog(`"${item}" clicked — in Unity: page.Get("${item.toLowerCase()}").OnClick(…)`)}
            className={`h-14 border px-6 text-left text-lg font-bold transition-all duration-150 focus:outline-none ${
              focused === item ? 'translate-x-4 border-[#FFB900] bg-[#FFB900] text-black' : 'border-[#444444] bg-[#333333] text-white'
            }`}
          >
            {item}
          </button>
        ))}
      </div>
      <p className="mt-6 font-mono text-[11px] text-metro-text-secondary">{log}</p>
      <p className="mt-1 font-mono text-[11px] text-metro-text-disabled">focused: {focused ?? '— none yet'} · :focus shifts the block, exactly like the HtmlUi page</p>
    </div>
  );
}

function SettingsDemo() {
  const [volume, setVolume] = React.useState([80]);
  const [shake, setShake] = React.useState(true);
  const [name, setName] = React.useState('');
  const [saved, setSaved] = React.useState('');
  return (
    <div className="border border-metro-border bg-metro-card p-6">
      <div className="flex h-14 items-center gap-4 border-b border-metro-border-subtle">
        <label className="w-36 shrink-0 text-[13px] text-metro-text" htmlFor="demo-volume">Volume</label>
        <Slider id="demo-volume" value={volume} onValueChange={setVolume} max={100} step={1} className="flex-1" />
        <span className="w-10 text-right font-mono text-[13px] text-metro-text">{volume[0]}</span>
      </div>
      <div className="flex h-14 items-center gap-4 border-b border-metro-border-subtle">
        <label className="w-36 shrink-0 text-[13px] text-metro-text" htmlFor="demo-shake">Camera shake</label>
        <Checkbox id="demo-shake" checked={shake} onCheckedChange={(v) => setShake(v === true)} />
        <span className="font-mono text-[11px] text-metro-text-secondary">{shake ? 'checked' : 'unchecked'}</span>
      </div>
      <div className="flex h-14 items-center gap-4">
        <label className="w-36 shrink-0 text-[13px] text-metro-text" htmlFor="demo-name">Name</label>
        <Input id="demo-name" value={name} onChange={(e) => setName(e.target.value)} placeholder="Your name" maxLength={20} className="max-w-xs" />
      </div>
      <div className="mt-4 flex items-center gap-3">
        <Button size="sm" onClick={() => setSaved(`Saved — volume ${volume[0]}, shake ${shake ? 'on' : 'off'}, name "${name || '…'}"`)}>
          Save (change event)
        </Button>
        {saved && <span className="font-mono text-[11px] text-metro-text-secondary">{saved}</span>}
      </div>
    </div>
  );
}

function HudDemo() {
  const [health, setHealth] = React.useState([72]);
  const low = health[0] < 25;
  return (
    <div className="relative h-52 border border-metro-border bg-[#151A24] p-6">
      <div className={`absolute bottom-6 left-6 w-64 p-4 text-white transition-colors duration-300 ${low ? 'bg-[rgba(120,0,0,0.7)]' : 'bg-black/50'}`}>
        <span className="text-[13px] uppercase tracking-wider">Health</span>
        <div className="mt-2 h-4 w-full bg-white/20">
          <div className={`h-full transition-all duration-150 ${low ? 'bg-[#FF4040]' : 'bg-[#46D369]'}`} style={{ width: `${health[0]}%` }} />
        </div>
        <span className="mt-1 block font-mono text-[11px] text-white/70">{health[0]} / 100{low ? ' — .low class applied' : ''}</span>
      </div>
      <div className="absolute bottom-6 right-6 bg-black/50 px-4 py-3 font-mono text-2xl text-white">
        128 <span className="text-[12px] text-white/60">km/h</span>
      </div>
      <div className="absolute left-6 top-6 flex w-64 items-center gap-3">
        <span className="text-[11px] uppercase tracking-wider text-white/70">Try health</span>
        <Slider value={health} onValueChange={setHealth} max={100} step={1} />
      </div>
    </div>
  );
}

function DialogDemo() {
  const [open, setOpen] = React.useState(false);
  const [result, setResult] = React.useState('');
  return (
    <div className="border border-metro-border bg-metro-card p-6">
      <Button variant="danger" onClick={() => { setOpen(true); setResult(''); }}>Quit</Button>
      {result && <span className="ml-3 font-mono text-[11px] text-metro-text-secondary">{result}</span>}
      <QuitDialog open={open} onClose={(how) => { setOpen(false); setResult(how); }} />
    </div>
  );
}

export default function Showcase() {
  return (
    <div>
      <PageHeader
        eyebrow="Documentation · Showcase"
        title="Components & examples"
        lead="Every block below runs live. The code beside each block is the HtmlUi page and C# that produce the same screen inside Unity. Copy the code, check it with the CLI, and press Play."
        accent="#D83B01"
      />

      <SectionHeader accent="#0078D7" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>Drive the pause menu with :focus</SectionHeader>
      <P>No C# navigation code is required. Tab and the arrow keys move focus, and the <InlineCode>:focus</InlineCode> rule restyles the focused button.</P>
      <MenuDemo />
      <CodeBlock code={MENU_HTML} language="html" />

      <SectionHeader accent="#6B2C91" icon={<Settings2 size={16} strokeWidth={1.5} />}>Try the settings controls</SectionHeader>
      <P>
        Drag the slider (<InlineCode>input</InlineCode> fires while it moves), toggle the box, type a name, then Save (<InlineCode>change</InlineCode> fires on release).
      </P>
      <SettingsDemo />
      <CodeBlock code={SETTINGS_CS} language="csharp" />

      <SectionHeader accent="#107C10" icon={<Gauge size={16} strokeWidth={1.5} />}>Update HUD values live</SectionHeader>
      <P>Lower health below 25 and C# adds the <InlineCode>.low</InlineCode> class. This demo tracks that class in React state.</P>
      <HudDemo />
      <CodeBlock code={HUD_CS} language="csharp" />

      <SectionHeader accent="#E81123">Open a dialog with no code</SectionHeader>
      <P>
        <InlineCode>commandfor / command</InlineCode> opens and closes it; an open dialog blocks input behind it, takes focus and returns it.
        The red header bar and flat <InlineCode>rgba(0,0,0,.8)</InlineCode> backdrop follow the Metro modal pattern.
      </P>
      <DialogDemo />

      <SectionHeader accent="#00A5A5">Components this site uses</SectionHeader>
      <P>
        This documentation site is built with React and shadcn/ui components on Radix. The site flattens those components to the Metro style
        guide: a 2px radius, no shadows, and an inset border on focus instead of an outline ring. The controls below mirror the HtmlUi
        patterns above, restyled for the web.
      </P>
      <div className="space-y-4 border border-metro-border bg-metro-card p-6">
        <div className="flex flex-wrap items-center gap-2">
          <Button>Primary</Button>
          <Button variant="secondary">Secondary</Button>
          <Button variant="danger">Danger</Button>
          <Button disabled>Disabled</Button>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Badge variant="green">Connected</Badge>
          <Badge variant="red">Error</Badge>
          <Badge variant="yellow">Pending</Badge>
          <Badge variant="neutral">Ready</Badge>
          <Badge variant="outline">v{VERSION}</Badge>
        </div>
        <Input placeholder="Monospace data input. Try typing 0123." className="max-w-sm" inputMode="numeric" />
      </div>
      <CodeBlock language="html" code={`<!-- The same controls, as an HtmlUi page -->
<button id="resume" autofocus>Resume</button>
<input id="volume" type="range" min="0" max="100" value="80">
<input id="shake" type="checkbox" checked>
<span class="badge connected">Connected</span>`} />

      <SectionHeader accent="#D83B01" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>Pages rendered by the HtmlUi CLI</SectionHeader>
      <P>The HtmlUi CLI renderer drew these three example pages. No browser produced these pictures.</P>
      <Tabs defaultValue="menu" className="border border-metro-border bg-metro-card">
        <TabsList className="flex w-full">
          <TabsTrigger value="menu" className="flex-1">Menu</TabsTrigger>
          <TabsTrigger value="settings" className="flex-1">Settings</TabsTrigger>
          <TabsTrigger value="hud" className="flex-1">HUD</TabsTrigger>
        </TabsList>
        {(['menu', 'settings', 'hud'] as const).map((id) => (
          <TabsContent key={id} value={id}>
            <img src={`images/${id}.png`} alt={`${id} example rendered by HtmlUi`} className="block w-full" />
          </TabsContent>
        ))}
      </Tabs>
      <P>
        Source pages live in <InlineCode>Documentation~/examples</InlineCode> and are loaded by the test suite, so a broken example
        fails the tests before it misleads a reader. The tabs below show each file verbatim. The site syncs each file from the repository at
        build time, including its fonts:
      </P>
      <Tabs defaultValue="menu-src" className="border border-metro-border bg-metro-card">
        <TabsList className="flex w-full">
          <TabsTrigger value="menu-src" className="flex-1">menu.html</TabsTrigger>
          <TabsTrigger value="settings-src" className="flex-1">settings.html</TabsTrigger>
          <TabsTrigger value="hud-src" className="flex-1">hud.html</TabsTrigger>
        </TabsList>
        <TabsContent value="menu-src"><CodeBlock code={menuHtml} language="html" className="m-0 border-0" /></TabsContent>
        <TabsContent value="settings-src"><CodeBlock code={settingsHtml} language="html" className="m-0 border-0" /></TabsContent>
        <TabsContent value="hud-src"><CodeBlock code={hudHtml} language="html" className="m-0 border-0" /></TabsContent>
      </Tabs>

      <WrongRight
        pairs={[
          {
            title: 'Copying a screenshot instead of the page',
            wrong: <>Recreating a screen from a picture — sizes, states and focus order are guesses that drift from the engine on the first edit.</>,
            right: <>Copy the synced page beside each tab (<InlineCode>Documentation~/examples</InlineCode>), run <InlineCode>htmlui.ps1 check</InlineCode>, render it, and compare your PNG with the CLI picture above.</>,
          },
          {
            title: 'Driving the replica with the mouse only',
            wrong: <>Clicking through the live demo and calling it verified — hover and focus are different models, and the pad path stays unproven.</>,
            right: <>Tab/arrows to move, Enter to activate, Escape to cancel — then the same sequence from the CLI (<InlineCode>--input "right submit"</InlineCode>).</>,
          },
        ]}
      />

      <SectionHeader accent="#107C10">Take a demo into your game, step by step</SectionHeader>
      <Procedure
        title="copy, check, drive, ship"
        steps={[
          <>Copy the source tab&apos;s file into <InlineCode>Assets/StreamingAssets/ui/</InlineCode> (keep its fonts folder). Set the view&apos;s <InlineCode>Page</InlineCode> to its name.</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> on the copied file. It must print nothing; fix any message at the named line before continuing.</>,
          <>Render each shipped state (<InlineCode>--input "right submit"</InlineCode>, <InlineCode>--class health:low</InlineCode>, <InlineCode>--open sure</InlineCode>) and compare with the CLI pictures above.</>,
          <>Add the C# beside the demo (the pause <InlineCode>OnLoaded</InlineCode>, the settings <InlineCode>input</InlineCode>/<InlineCode>change</InlineCode> split, the HUD <InlineCode>TextContent</InlineCode>/<InlineCode>value</InlineCode> updates) and drive it with arrows alone in Unity.</>,
        ]}
        verify="your copied page checks clean, renders match the gallery pictures, and the screen works on the pad with no mouse."
      />
    </div>
  );
}
