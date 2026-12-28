import { Palette } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';

const SURFACES = [
  ['--metro-bg', '#0A0A0A', 'App root background'],
  ['--metro-surface', '#1A1A1A', 'Page content area'],
  ['--metro-sidebar', '#1F2937', 'Sidebar / header / bottom nav'],
  ['--metro-card', '#222222', 'Card / panel background'],
  ['--metro-card-hover', '#2A2A2A', 'Card hover state'],
  ['--metro-border', '#333333', 'Default visible borders'],
  ['--metro-border-subtle', '#1F1F1F', 'Separators within cards'],
] as const;

const ACCENTS = [
  ['Metro Blue', '#0078D7', 'Primary brand, connection, primary actions'],
  ['Metro Teal', '#00A5A5', 'Secondary info, read-only data'],
  ['Metro Purple', '#6B2C91', 'Education, config, advanced features'],
  ['Metro Orange', '#D83B01', 'Warnings, section headers'],
  ['Metro Green', '#107C10', 'Success, live data streaming'],
  ['Metro Red', '#E81123', 'Danger, errors, critical limits'],
  ['Metro Yellow', '#FFB900', 'Caution, pending states'],
] as const;

function Swatch({ hex, name, usage }: { hex: string; name: string; usage: string }) {
  return (
    <div className="flex items-stretch gap-0 border border-metro-border bg-metro-card">
      <span className="w-12 shrink-0" style={{ background: hex }} />
      <div className="min-w-0 px-3 py-2">
        <p className="truncate text-[12px] font-bold uppercase tracking-wider text-metro-text">{name}</p>
        <p className="font-mono text-[11px] text-metro-text-secondary">{hex}</p>
        <p className="truncate text-[11px] text-metro-text-disabled">{usage}</p>
      </div>
    </div>
  );
}

export default function StyleGuide() {
  return (
    <div>
      <PageHeader
        eyebrow="Documentation · Design language"
        title="Metro style guide"
        lead="This site follows the ME221 Metro style guide in ui-style-guide.md. The guide adapts Windows 8 Metro for a dark, data-dense dashboard. Surfaces stay flat and solid. Typography carries the hierarchy."
        accent="#0078D7"
      />

      <SectionHeader accent="#0078D7" icon={<Palette size={16} strokeWidth={1.5} />}>Surfaces</SectionHeader>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {SURFACES.map(([token, hex, usage]) => <Swatch key={token} hex={hex} name={token} usage={usage} />)}
      </div>
      <P>
        Do not put gradients on surfaces. Do not use skeuomorphic decoration. Do not put drop shadows on content cards. Reserve shadows for
        elevation layers such as modals. The one exception is the primary-action button. Use a monochromatic gradient that darkens a single
        hue. Do not blend across hues.
      </P>
      <div className="my-4 flex h-9 w-full max-w-xs items-center justify-center text-[13px] font-bold uppercase tracking-wider text-white metro-btn-primary-gradient">
        Primary action
      </div>

      <SectionHeader accent="#00A5A5">Accent palette</SectionHeader>
      <P>Each domain gets one accent. <strong className="text-metro-text">Never mix accents within a single component.</strong></P>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {ACCENTS.map(([name, hex, usage]) => <Swatch key={name} hex={hex} name={name} usage={usage} />)}
      </div>

      <SectionHeader accent="#D83B01">Typography</SectionHeader>
      <DataTable
        head={['Role', 'Size', 'Weight', 'Case']}
        rows={[
          ['Page title', '24px (30px on sm+)', '800', 'Uppercase'],
          ['Section header', '13px', '800', 'Uppercase, 4px left accent border'],
          ['Card title', '12px', '700', 'Uppercase'],
          ['Body / caption / micro', '13px / 11px / 10px', '400 / 500 / 600', 'Normal / normal / uppercase'],
          ['Data value', '14px', '700', 'Monospace'],
          ['Badge / pill', '9px', '700', 'Uppercase'],
        ]}
        numericCols={[1]}
      />
      <P>
        Stack: <code className="bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">'Segoe UI', 'Inter', system-ui, sans-serif</code>;
        data in <code className="bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">Cascadia Code / JetBrains Mono</code>.
        Section headers are always uppercase. Numbers in data views are always monospace. HtmlUi style uses no italic text anywhere. Weight and colour show emphasis instead.
      </P>

      <SectionHeader accent="#107C10">Layout & components</SectionHeader>
      <DataTable
        head={['Rule', 'Value']}
        rows={[
          ['Card radius', '0–4px max (this site: 2px)'],
          ['Card border', '1px solid #333333, shadow: none'],
          ['Spacing scale', '4 · 8 · 12 · 16 · 24 · 32px (strict multiples of 4)'],
          ['Focus', 'Solid background change or 2px inset border — never an outline ring'],
          ['Motion', '150–200ms ease; no bounce, no spring, no elastic easing'],
          ['Modal', 'rgba(0,0,0,0.8) backdrop (no blur), solid domain header bar'],
          ['Icons', 'Tabler in product, Lucide here — 16–20px, stroke 1.5, always paired with text'],
        ]}
      />

      <SectionHeader accent="#6B2C91">Live tokens</SectionHeader>
      <div className="flex flex-wrap gap-2">
        <Badge variant="blue">Blue · brand</Badge>
        <Badge variant="teal">Teal · live data</Badge>
        <Badge variant="purple">Purple · config</Badge>
        <Badge variant="orange">Orange · tables</Badge>
        <Badge variant="green">Green · success</Badge>
        <Badge variant="red">Red · danger</Badge>
        <Badge variant="yellow">Yellow · caution</Badge>
        <Badge variant="neutral">Neutral · idle</Badge>
      </div>
      <P>
        To retheme the site, change the values in <code className="bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">src/styles/index.css</code>.
        Every component follows because each one reads the same token. In an ME221 dashboard, the same tokens live in{' '}
        <code className="bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">app.css</code> as{' '}
        <code className="bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">--metro-*</code> custom properties.
      </P>

      <WrongRight
        pairs={[
          {
            title: 'Surfaces',
            wrong: <>Gradients on cards, drop shadows, skeuomorphic chrome — the surface stops being a flat tile and starts competing with the data.</>,
            right: <>Flat solid tokens (<InlineCode>--metro-card</InlineCode>, <InlineCode>--metro-surface</InlineCode>), 1px borders, no shadow. One exception: the primary-action button, a monochromatic gradient darkening a single hue.</>,
          },
          {
            title: 'Accents',
            wrong: <>Mixing two domain accents inside one component (blue border, orange fill, green badge).</>,
            right: <>One accent per domain, never mixed within a component. Typography and weight carry the rest of the hierarchy.</>,
          },
          {
            title: 'Numbers',
            wrong: <>Proportional figures in data views — columns jitter and misalign as digits change.</>,
            right: <>Monospace, right-aligned data values (14px/700). Numbers are always monospace; emphasis is weight and colour, never italic.</>,
          },
          {
            title: 'Focus and motion',
            wrong: <>An outline ring, or bounce/spring/elastic easing — the ring fights the flat tiles and the easing fights the player.</>,
            right: <>Solid background change or a 2px inset border; 150–200ms ease, no bounce/spring/elastic. Modals use a flat <InlineCode>rgba(0,0,0,0.8)</InlineCode> backdrop (no blur) with a solid domain header bar.</>,
          },
        ]}
      />

      <SectionHeader accent="#0078D7" icon={<Palette size={16} strokeWidth={1.5} />}>Retheme a page, step by step</SectionHeader>
      <Procedure
        title="tokenise a new screen"
        steps={[
          <>Define the palette once on <InlineCode>:root</InlineCode> (<InlineCode>--metro-*</InlineCode> names above). Every rule references the variables; no rule repeats a hex.</>,
          <>Pick one accent for the domain and keep every component of the screen inside it. Section headers get the 4px left accent border, uppercase, 13px/800.</>,
          <>Lay out on the spacing scale (4 · 8 · 12 · 16 · 24 · 32px, strict multiples of 4), cards at 0–4px radius with a 1px <InlineCode>#333333</InlineCode> border and no shadow.</>,
          <>Style <InlineCode>:focus</InlineCode> as a solid background change or inset border, and motion at 150–200ms ease — paint-only properties only (see <InlineCode>Animation</InlineCode>).</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> and render at 1920×1080, 1280×800, 2560×1080 before styling states.</>,
        ]}
        verify="one token edit rethemes the whole screen; focus is visible on the pad; numbers align; check prints nothing."
      />
      <CodeBlock language="css" code={`:root {
  --metro-bg: #0a0a0a;
  --metro-surface: #1a1a1a;
  --metro-card: #222222;
  --metro-border: #333333;
  --accent: #0078d7;            /* one domain accent per screen */
}
.card { background: var(--metro-card); border: 1px solid var(--metro-border); border-radius: 2px; }
.section { border-left: 4px solid var(--accent); font-size: 13px; font-weight: 800; text-transform: uppercase; }
.value { font-family: monospace; text-align: right; }
button:focus { background: var(--accent); }   /* solid change, never an outline ring */`} />
    </div>
  );
}
