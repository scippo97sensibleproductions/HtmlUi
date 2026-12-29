import { Palette } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, SectionHeader, WrongRight } from '@/components/docs';

const SURFACES = [
  ['--metro-bg', '#0a0a0a', '#f5f5f5', 'Behind everything'],
  ['--metro-surface', '#1a1a1a', '#ffffff', 'Page content, code'],
  ['--metro-sidebar', '#1f2937', '#f3f2f1', 'Sidebar, header, table heads'],
  ['--metro-card', '#222222', '#ffffff', 'Cards and panels'],
  ['--metro-card-hover', '#2a2a2a', '#f5f5f5', 'Card under the mouse'],
  ['--metro-border', '#333333', '#d2d0ce', 'Visible borders'],
  ['--metro-border-subtle', '#1f1f1f', '#edebe9', 'Lines inside a card'],
] as const;

const TEXT = [
  ['--metro-text', '#ffffff', '#1b1a19', 'Headings, values'],
  ['--metro-text-body', '#d9d9d9', '#323130', 'Paragraphs'],
  ['--metro-text-secondary', '#a0a0a0', '#605e5c', 'Captions, hints'],
  ['--metro-link', '#4db2ff', '#005a9e', 'Links'],
  ['--metro-success-text', '#46d369', '#107c10', 'Good results'],
  ['--metro-error-text', '#ff6b6b', '#e81123', 'Errors'],
] as const;

const ACCENTS = [
  ['Blue', '#0078D7', 'Primary actions, layout'],
  ['Teal', '#00A5A5', 'Pictures, lists'],
  ['Purple', '#6B2C91', 'Inside the engine'],
  ['Orange', '#D83B01', 'Warnings'],
  ['Green', '#107C10', 'Success, input'],
  ['Red', '#E81123', 'Errors, mistakes'],
  ['Yellow', '#FFB900', 'Motion; black text only'],
] as const;

function TokenTable({ rows }: { rows: readonly (readonly [string, string, string, string])[] }) {
  return (
    <div className="my-4 grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
      {rows.map(([token, dark, light, usage]) => (
        <div key={token} className="flex items-stretch bg-metro-card">
          <span className="w-8 shrink-0" style={{ background: dark }} />
          <span className="w-8 shrink-0" style={{ background: light }} />
          <div className="min-w-0 px-3 py-2">
            <p className="break-words font-mono text-[12px] font-bold text-metro-text">{token}</p>
            <p className="font-mono text-[11px] text-metro-text-secondary">{dark} dark · {light} light</p>
            <p className="text-[12px] text-metro-text-body">{usage}</p>
          </div>
        </div>
      ))}
    </div>
  );
}

export default function StyleGuide() {
  return (
    <div>
      <PageHeader
        eyebrow="Project · Design language"
        title="Style guide of this site"
        lead="The colours, type and rules behind these pages, for people who change the site or like its look. HtmlUi itself asks for none of this: your pages can look any way you want."
        accent="#0078D7"
      />
      <P>
        The style is Metro: flat tiles, solid colours, thin borders, and type that carries the hierarchy. All tokens live in{' '}
        <InlineCode>Documentation~/site/src/styles/tokens.css</InlineCode>. Change a value there and every component follows.
      </P>

      <SectionHeader accent="#0078D7" icon={<Palette size={16} strokeWidth={1.5} />}>Surface and text colours</SectionHeader>
      <P>Each token has a value for the dark and for the light theme. Components use the token and never the value, so both themes stay readable.</P>
      <TokenTable rows={SURFACES} />
      <TokenTable rows={TEXT} />

      <SectionHeader accent="#00A5A5">Accents</SectionHeader>
      <P>Accents are the same in both themes. A component uses one. White text goes on accents only, never on a surface token, which turns white in the light theme.</P>
      <div className="grid gap-px border border-metro-border bg-metro-border sm:grid-cols-2">
        {ACCENTS.map(([name, hex, usage]) => (
          <div key={name} className="flex items-stretch bg-metro-card">
            <span className="w-12 shrink-0" style={{ background: hex }} />
            <div className="px-3 py-2">
              <p className="text-[12px] font-bold uppercase tracking-wider text-metro-text">{name} <span className="ml-1 font-mono font-normal text-metro-text-secondary">{hex}</span></p>
              <p className="text-[12px] text-metro-text-body">{usage}</p>
            </div>
          </div>
        ))}
      </div>
      <div className="my-4 flex flex-wrap gap-2">
        <Badge variant="blue">Blue</Badge>
        <Badge variant="teal">Teal</Badge>
        <Badge variant="purple">Purple</Badge>
        <Badge variant="orange">Orange</Badge>
        <Badge variant="green">Green</Badge>
        <Badge variant="red">Red</Badge>
        <Badge variant="yellow">Yellow</Badge>
        <Badge variant="neutral">Neutral</Badge>
      </div>

      <SectionHeader accent="#D83B01">Type</SectionHeader>
      <DataTable
        head={['Role', 'Size', 'Weight', 'Form']}
        rows={[
          ['Page title', '24px, 30px on wide screens', '800', 'Capitals'],
          ['Section header', '13px', '800', 'Capitals, 4px accent line on the left'],
          ['Body', '14px', '400', 'Normal'],
          ['Tables and lists', '13px', '400', 'Normal'],
          ['Labels', '10–11px', '700', 'Capitals'],
          ['Code and numbers', '11–12.5px', '400', 'Monospace; columns of numbers right-aligned'],
        ]}
      />

      <SectionHeader accent="#107C10">Shape, spacing, motion</SectionHeader>
      <DataTable
        head={['Rule', 'Value']}
        rows={[
          ['Corners', '2px, 4px at most'],
          ['Cards', '1px border, no shadow, no gradient'],
          ['Primary button', 'The one gradient: a single hue that gets darker'],
          ['Spacing', '4 · 8 · 12 · 16 · 24 · 32px'],
          ['Focus', 'A solid colour change or a 2px inset border'],
          ['Motion', '150–200ms, ease; no bounce'],
          ['Dialogs', 'rgba(0, 0, 0, .8) behind them, no blur'],
          ['Icons', 'Lucide, 16–20px, stroke 1.5, next to a text or with a label'],
        ]}
      />

      <SectionHeader accent="#6B2C91">Use the same idea in a game</SectionHeader>
      <P>
        Tokens on <InlineCode>:root</InlineCode> work in HtmlUi too: one edit changes a whole screen. This is the look of this site as an HtmlUi
        stylesheet. More about variables is in <DocLink to="styling">Styling</DocLink>.
      </P>
      <CodeBlock language="css" code={`:root {
  --surface: #1a1a1a;
  --card: #222222;
  --border: #333333;
  --accent: #0078d7;            /* one per screen */
}
* { box-sizing: border-box; }
.card { padding: 16px; background: var(--card); border: 1px solid var(--border); border-radius: 2px; }
.section { padding-left: 12px; border-left: 4px solid var(--accent); font-weight: 800; text-transform: uppercase; }
.value { font-family: monospace; text-align: right; }
button { border: 0; background: var(--border); color: #fff; font: inherit; transition: background-color .15s; }
button:focus { background: var(--accent); }`} />
      <WrongRight
        pairs={[
          {
            title: 'Two themes',
            wrong: <>A fixed light green for a success text. It is readable on black and invisible on white.</>,
            right: <><InlineCode>text-metro-success-text</InlineCode>, which has a value for each theme.</>,
          },
          {
            title: 'Accents',
            wrong: <>A blue border, an orange fill and a green label in one component.</>,
            right: <>One accent. Size and weight show what is more important.</>,
          },
        ]}
      />
    </div>
  );
}
