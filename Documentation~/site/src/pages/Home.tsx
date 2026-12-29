import type { ReactNode } from 'react';
import {
  ArrowRight, Braces, Frame, Gamepad2, Grid3x3, Hand, ImageIcon, ListOrdered, ListTree, MonitorPlay,
  RefreshCw, Rocket, Smartphone, Sparkles, TerminalSquare, Wrench, Zap,
} from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { CodeBlock, DocLink, InlineCode, MetroTile, P, SectionHeader } from '@/components/docs';
import { HELLO_HTML } from '@/components/docs/IntroSnippets';
import { GITHUB, VERSION } from '@/config/site';
import { ROUTES, type RouteId } from '@/app/routing/routes';

const PICTURES = [
  { name: 'inventory-grid', label: 'Inventory', alt: 'An inventory with a grid of slots, a shield that covers four cells and a panel with details' },
  { name: 'drag-inventory', label: 'Drag & drop', alt: 'A sword on its way from the backpack to the hand slot' },
  { name: 'select', label: 'Dropdown', alt: 'Display settings with an open list of resolutions' },
  { name: 'panel-frames', label: 'Frames', alt: 'Panels, buttons and slots of many sizes with the same golden picture frame' },
  { name: 'menu', label: 'Menu', alt: 'A main menu with the Play button focused' },
  { name: 'hud', label: 'HUD', alt: 'A game HUD with a health bar, a score and item slots' },
] as const;

interface NewFeature { title: string; to: RouteId; icon: ReactNode; text: ReactNode }

const NEW: readonly NewFeature[] = [
  { title: 'CSS grid', to: 'layout', icon: <Grid3x3 size={16} strokeWidth={1.5} />, text: 'Item slots, tables and whole pages in rows and columns, with as many columns as fit.' },
  { title: 'Dropdowns', to: 'forms', icon: <ListTree size={16} strokeWidth={1.5} />, text: 'A <select> that you can style, list included, and that works with a gamepad.' },
  { title: 'Lists that follow your data', to: 'patterns', icon: <ListOrdered size={16} strokeWidth={1.5} />, text: 'AddList keeps rows, focus and typed text in place while the data changes. AddVirtualList does it for thousands of rows.' },
  { title: 'Drag and drop', to: 'input-focus', icon: <Hand size={16} strokeWidth={1.5} />, text: 'Move items with the mouse, the keyboard or the gamepad. The same few lines of C# serve all three.' },
  { title: 'Frames, glow and fading', to: 'styling', icon: <Frame size={16} strokeWidth={1.5} />, text: 'border-image puts one picture around any box, text can glow, and a panel fades as one picture.' },
  { title: 'Pages from memory', to: 'getting-started', icon: <Smartphone size={16} strokeWidth={1.5} />, text: 'MemoryResourceLoader shows pages where StreamingAssets are not files: Android, the web and downloaded bundles.' },
];

const FACTS = [
  ['Unity', '7'],
  ['Runtime', '.NET 10 · C# 14'],
  ['Input', 'Mouse · touch · keys · pad'],
  ['JavaScript', 'None. You use C#'],
] as const;

export default function Home() {
  return (
    <div>
      <header className="border border-metro-border bg-metro-surface">
        <div className="bg-[#0078D7] p-6 text-white sm:p-8">
          <div className="mb-3 flex flex-wrap items-center gap-2">
            <Badge variant="neutral" className="bg-black/25 text-white">Unity package</Badge>
            <span className="font-mono text-[11px] text-white">v{VERSION}</span>
          </div>
          <h1 className="text-3xl font-extrabold uppercase leading-[1.05] tracking-[-0.5px] sm:text-4xl">HtmlUi</h1>
          <p className="mt-3 max-w-xl text-[17px] font-semibold leading-snug text-white">
            Build your game&apos;s menus, HUDs and inventories in HTML and CSS.
          </p>
          <p className="mt-2 max-w-xl text-[15px] leading-relaxed text-white">
            HtmlUi reads, lays out, animates and draws the pages itself, inside Unity. There is no browser in your game and
            no JavaScript: where a web page would use a script, you use C#.
          </p>
          <div className="mt-5 flex flex-wrap gap-2">
            <Button asChild variant="secondary" className="border-white/60 text-white hover:bg-white/10 hover:text-white">
              <DocLink to="getting-started" className="text-white no-underline">Get started <ArrowRight size={16} strokeWidth={1.5} /></DocLink>
            </Button>
            <Button asChild variant="secondary" className="border-white/60 text-white hover:bg-white/10 hover:text-white">
              <DocLink to="showcase" className="text-white no-underline">See the examples</DocLink>
            </Button>
            <Button asChild variant="ghost" className="text-white hover:bg-white/10 hover:text-white">
              <a href={GITHUB} target="_blank" rel="noreferrer">GitHub</a>
            </Button>
          </div>
        </div>
        <dl className="grid grid-cols-2 gap-px bg-metro-border-subtle font-mono text-[11px] uppercase tracking-wider sm:grid-cols-4">
          {FACTS.map(([k, v]) => (
            <div key={k} className="bg-metro-surface px-4 py-3">
              <dt className="text-metro-text-disabled">{k}</dt>
              <dd className="text-metro-text">{v}</dd>
            </div>
          ))}
        </dl>
      </header>

      <SectionHeader accent="#D83B01" icon={<MonitorPlay size={18} strokeWidth={1.5} />}>Drawn by HtmlUi</SectionHeader>
      <Tabs defaultValue="inventory-grid" className="border border-metro-border bg-metro-card">
        <TabsList aria-label="Example screens" className="grid w-full grid-cols-2 sm:grid-cols-3 lg:grid-cols-6">
          {PICTURES.map((p) => <TabsTrigger key={p.name} value={p.name} className="px-2">{p.label}</TabsTrigger>)}
        </TabsList>
        {PICTURES.map((p) => (
          <TabsContent key={p.name} value={p.name}>
            <img src={`images/${p.name}.png`} alt={p.alt} width={1920} height={1080} className="block h-auto w-full" />
          </TabsContent>
        ))}
      </Tabs>
      <P>
        Each picture is one HTML file, drawn by the command-line tool with the same layout and paint code that runs in Unity.
        Copy the pages from the <DocLink to="showcase">Examples gallery</DocLink>.
      </P>

      <SectionHeader accent="#107C10" icon={<Sparkles size={18} strokeWidth={1.5} />}>New in {VERSION}</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2 lg:grid-cols-3">
        {NEW.map((f) => (
          <DocLink key={f.title} to={f.to} className="group block bg-metro-card p-4 no-underline transition-colors duration-150 hover:bg-metro-card-hover">
            <span className="mb-1.5 flex items-center gap-2 text-[12px] font-bold uppercase tracking-wider text-metro-text">
              <span className="text-metro-link">{f.icon}</span>{f.title}
              <ArrowRight size={14} strokeWidth={1.5} aria-hidden className="ml-auto shrink-0 text-metro-text-secondary transition-transform duration-150 group-hover:translate-x-0.5" />
            </span>
            <span className="block text-[13px] leading-relaxed text-metro-text-secondary">{f.text}</span>
          </DocLink>
        ))}
      </div>
      <P>Do you use an older version? Read <DocLink to="changelog">what to look at when you upgrade</DocLink>.</P>

      <SectionHeader accent="#0078D7" icon={<Zap size={18} strokeWidth={1.5} />}>What you can count on</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2 lg:grid-cols-3">
        <MetroTile color="#0078D7" icon={<Braces size={16} strokeWidth={1.5} />} title="CSS as you know it">
          Flexbox, grid, transitions and keyframes work as in a browser. You design at one size, and the page scales to every screen.
        </MetroTile>
        <MetroTile color="#107C10" icon={<Gamepad2 size={16} strokeWidth={1.5} />} title="Gamepad included">
          Buttons, sliders, dropdowns, text fields and dialogs work with mouse, touch, keyboard and gamepad, with no code for it.
        </MetroTile>
        <MetroTile color="#6B2C91" icon={<Wrench size={16} strokeWidth={1.5} />} title="C# for behaviour">
          <code className="font-mono text-white">page.Get("resume").OnClick(…)</code> connects a button to your game.
        </MetroTile>
        <MetroTile color="#D83B01" icon={<TerminalSquare size={16} strokeWidth={1.5} />} title="Clear messages">
          What HtmlUi does not know is reported with file, line and a hint. A command-line tool checks and draws pages without Unity.
        </MetroTile>
        <MetroTile color="#6B2C91" icon={<ImageIcon size={16} strokeWidth={1.5} />} title="Pictures, video, languages">
          Show pictures, render textures and video. Translate whole pages from one text file.
        </MetroTile>
        <MetroTile color="#E81123" icon={<RefreshCw size={16} strokeWidth={1.5} />} title="Changes at once">
          Save a page while the game runs in the Editor, and it reloads in place.
        </MetroTile>
      </div>

      <SectionHeader accent="#107C10" icon={<Rocket size={18} strokeWidth={1.5} />}>A page is one file</SectionHeader>
      <P>
        This page shows one button in the middle of the screen. Save it as{' '}
        <InlineCode>Assets/StreamingAssets/ui/hello.html</InlineCode>, and an <InlineCode>HtmlUiView</InlineCode> component shows it.
      </P>
      <CodeBlock code={HELLO_HTML} language="html" />
      <div className="flex flex-wrap gap-2">
        <Button asChild><DocLink to="getting-started" className="no-underline">Install and run it <ArrowRight size={16} strokeWidth={1.5} /></DocLink></Button>
        <Button asChild variant="secondary"><DocLink to="tutorials" className="no-underline">Build three screens</DocLink></Button>
      </div>

      <SectionHeader accent="#0078D7" icon={<Braces size={18} strokeWidth={1.5} />}>Browse the documentation</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {/* Derived from the route catalog, the same data as the sidebar, so it cannot link to a missing page. */}
        {ROUTES.filter((r) => r.id !== 'home').map((r) => (
          <a key={r.id} href={`#/${r.id}`} className="group bg-metro-card p-4 transition-colors duration-150 hover:bg-metro-card-hover">
            <span className="mb-1 flex items-center gap-2 text-[12px] font-bold uppercase tracking-wider text-metro-text">
              <span className="size-2" style={{ background: r.accent }} />{r.label}
              <ArrowRight size={14} strokeWidth={1.5} aria-hidden className="ml-auto text-metro-text-secondary transition-transform duration-150 group-hover:translate-x-0.5" />
            </span>
            <span className="block text-[13px] leading-relaxed text-metro-text-secondary">{r.blurb}</span>
          </a>
        ))}
      </div>
    </div>
  );
}
