import * as React from 'react';
import { Code2, Search } from 'lucide-react';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { Callout, DataTable, DocLink, InlineCode, PageHeader, P, SectionHeader } from '@/components/docs';
import { ToggleField } from '@/components/playground';
import { MarkdownDoc, Toc, tocFromMarkdown } from '@/components/markdown';
import cssRaw from '@/content/css-reference.md?raw';

interface PropEntry {
  name: string; group: string; syntax: string; initial: string;
  animatable: boolean; inherited: boolean; description: string; example: string;
}

function parseCssReference(raw: string): PropEntry[] {
  const entries: PropEntry[] = [];
  let group = 'Other';
  // Single linear pass: a "## Group" heading sets the group for every
  // property that follows it until the next heading. (The previous
  // two-pass indexOf approach recomputed positions from scratch.)
  const lines = raw.split('\n');
  let blockLines: string[] = [];
  let inFence = false;

  const flush = () => {
    if (blockLines.length === 0) return;
    const block = blockLines.join('\n');
    blockLines = [];
    const head = /^###\s+`([^`]+)`/m.exec(block);
    if (!head) return;
    const syntax = /Syntax:\s*`([^`]*)`/.exec(block)?.[1] ?? '';
    const initial = /Initial:\s*`([^`]*)`/.exec(block)?.[1] ?? '';
    const example = /```css\n([\s\S]*?)```/.exec(block)?.[1]?.trim() ?? '';
    const descLines: string[] = [];
    let fence = false;
    for (const l of block.split('\n')) {
      if (l.trimStart().startsWith('```')) { fence = !fence; continue; }
      if (fence || !l || l.startsWith('#') || l.startsWith('- ')) continue;
      descLines.push(l);
    }
    entries.push({
      name: head[1], group, syntax, initial,
      animatable: /^- Animatable$/m.test(block),
      inherited: /^- Inherited$/m.test(block),
      description: descLines.join(' ').trim(), example,
    });
  };

  for (const line of lines) {
    const heading = /^###\s+`([^`]+)`/.test(line);
    const groupHeading = /^##\s+(.+)$/.exec(line);
    if (heading || groupHeading) {
      flush();
      if (groupHeading) group = groupHeading[1].trim();
      // fall through: the heading line itself starts the next block
    }
    if (line.trimStart().startsWith('```')) inFence = !inFence;
    blockLines.push(line);
  }
  flush();
  return entries;
}

const ALL = parseCssReference(cssRaw);
const GROUPS = [...new Set(ALL.map((e) => e.group))];
const TOC = tocFromMarkdown(cssRaw);

/** Pseudo-classes come from the generated file too: the plain list under "## Selectors". */
const SELECTORS = [...(cssRaw.split(/^## Selectors\s*$/m)[1] ?? '').matchAll(/^- `([a-z-]+)`/gm)].map((m) => m[1]);

const NEEDS_ARGUMENT = new Set(['has', 'is', 'not', 'where', 'nth-child', 'nth-last-child', 'nth-of-type', 'nth-last-of-type']);

const SPECIAL_SELECTORS: string[][] = [
  ['select:open', 'A dropdown while its list is open; also an open <dialog>', 'recent versions'],
  ['select::picker(select)', 'The open list of a dropdown. Its margin is the gap to the select', 'only with appearance: base-select'],
  ['select::picker-icon', 'The arrow of a dropdown', 'only with appearance: base-select'],
  ['option:checked, option:focus', 'The present choice; the highlighted option', 'yes; :focus only with appearance: base-select'],
  [':dragging', 'The element that stays at its place while it is dragged', 'no'],
  [':drag-over', 'What would take a drop now', 'no'],
  [':drag-image', 'The copy that follows the pointer', 'no'],
];
export default function CssReference() {
  const [q, setQ] = React.useState('');
  const [group, setGroup] = React.useState('All groups');
  const [animOnly, setAnimOnly] = React.useState(false);
  const [showFull, setShowFull] = React.useState(false);
  const needle = q.trim().toLowerCase();
  const rows = ALL.filter((e) =>
    (group === 'All groups' || e.group === group) &&
    (!animOnly || e.animatable) &&
    (!needle || `${e.name} ${e.syntax} ${e.description} ${e.group}`.toLowerCase().includes(needle)),
  );

  return (
    <div>
      <PageHeader
        eyebrow="Reference · Generated"
        title="CSS reference"
        lead={`All ${ALL.length} properties the engine supports, from the reference that is generated out of its source code. What is not listed here is reported as CSS010 and has no effect.`}
        accent="#107C10"
      />

      <div className="flex flex-wrap items-end gap-4">
        <label className="relative block w-full max-w-sm" htmlFor="css-search">
          <span className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Search properties</span>
          <Input id="css-search" value={q} onChange={(e) => setQ(e.target.value)} placeholder="e.g. gap, shadow, grid…" />
          <Search size={16} strokeWidth={1.5} className="pointer-events-none absolute bottom-2.5 right-3 text-metro-text-disabled" />
        </label>
        <fieldset className="block">
          <legend className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Group</legend>
          <span className="inline-flex flex-wrap gap-px bg-metro-border-subtle" role="group" aria-label="Property group">
            {['All groups', ...GROUPS].map((g) => (
              <button key={g} type="button" onClick={() => setGroup(g)} aria-pressed={group === g}
                className={`px-2.5 py-1.5 text-[11px] font-semibold transition-colors duration-150 ${group === g ? 'bg-[#107C10] text-white' : 'bg-metro-card-hover text-metro-text-secondary hover:text-metro-text'}`}>
                {g}
              </button>
            ))}
          </span>
        </fieldset>
        <ToggleField label="animatable only" checked={animOnly} onChange={setAnimOnly} />
        <span className="pb-1 font-mono text-[11px] text-metro-text-secondary" aria-live="polite">{rows.length} / {ALL.length} properties</span>
      </div>

      <div className="my-4 overflow-x-auto border border-metro-border">
        <table className="w-full border-collapse text-left text-[12.5px]">
          <thead>
            <tr className="bg-metro-sidebar">
              <th scope="col" className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Property</th>
              <th scope="col" className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Syntax</th>
              <th scope="col" className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Initial</th>
              <th scope="col" className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">What it does</th>
              <th scope="col" className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Flags</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((e) => (
              <tr key={e.name} className="border-t border-metro-border-subtle bg-metro-card align-top">
                <td className="px-3 py-2">
                  <code className="font-mono text-[12px] font-bold text-metro-text">{e.name}</code>
                  <span className="mt-1 block font-mono text-[10px] uppercase text-metro-text-disabled">{e.group}</span>
                  {e.example && <span className="mt-1 block font-mono text-[10.5px] text-metro-success-text">{e.example}</span>}
                </td>
                <td className="max-w-56 px-3 py-2 font-mono text-[11px] leading-relaxed text-metro-text-body">{e.syntax}</td>
                <td className="px-3 py-2 font-mono text-[11px] text-metro-text-secondary">{e.initial || '—'}</td>
                <td className="min-w-52 px-3 py-2 text-metro-text-body">{e.description}</td>
                <td className="whitespace-nowrap px-3 py-2">
                  {e.animatable && <Badge variant="green">animatable</Badge>}{' '}
                  {e.inherited && <Badge variant="teal">inherited</Badge>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        {rows.length === 0 && <p className="bg-metro-card px-4 py-6 font-mono text-[12px] text-metro-text-secondary">No property matches. Unlisted properties are reported as CSS010. The engine never applies them silently.</p>}
      </div>

      <SectionHeader accent="#0078D7" icon={<Code2 size={16} strokeWidth={1.5} />}>Read an entry</SectionHeader>
      <DataTable
        head={['Question', 'Where to look', 'If the answer is no']}
        rows={[
          ['Does the property exist?', 'It is in the table', 'CSS010, often with the property you meant or a replacement'],
          ['Does my value fit?', 'Syntax column', 'CSS011 with the full syntax and an example. The declaration is ignored'],
          ['Does the value work completely?', 'Description', 'CSS014 says which part is not shown'],
          ['Can it change smoothly?', 'Flag “animatable”', 'The value changes at once'],
          ['Do children get it too?', 'Flag “inherited”', 'Set it on each element, or write inherit'],
        ]}
      />
      <P>
        “Animatable” does not mean cheap: <InlineCode>gap</InlineCode> and <InlineCode>width</InlineCode> run the layout on every frame.{' '}
        <DocLink to="animation">Animation</DocLink> lists the cost. A property is checked when a rule matches an element, so give{' '}
        <InlineCode>check</InlineCode> the states of the page too, with <InlineCode>--show</InlineCode>, <InlineCode>--class</InlineCode> and{' '}
        <InlineCode>--open</InlineCode>.
      </P>

      <SectionHeader accent="#0078D7" icon={<Code2 size={16} strokeWidth={1.5} />}>Selectors</SectionHeader>
      <P>
        A tag, <InlineCode>.class</InlineCode>, <InlineCode>#id</InlineCode> and <InlineCode>[attribute]</InlineCode>, joined with{' '}
        <InlineCode>a b</InlineCode>, <InlineCode>a &gt; b</InlineCode>, <InlineCode>a + b</InlineCode> and <InlineCode>a ~ b</InlineCode>.
        Pseudo-elements: <InlineCode>::before</InlineCode>, <InlineCode>::after</InlineCode>, <InlineCode>::picker(select)</InlineCode> and{' '}
        <InlineCode>::picker-icon</InlineCode>. These {SELECTORS.length} pseudo-classes work:
      </P>
      <ul className="my-3 flex list-none flex-wrap gap-1.5 p-0">
        {SELECTORS.map((s) => <li key={s}><code className="block bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">:{s}{NEEDS_ARGUMENT.has(s) && '()'}</code></li>)}
      </ul>
      <DataTable head={['New in 0.1.4', 'Finds', 'In a browser']} rows={SPECIAL_SELECTORS} />
      <Callout tone="orange" title="Give the drag states their own rules">
        <p>
          A browser drops a whole rule when it does not know one of its selectors. Write <InlineCode>{'.slot:drag-over { … }'}</InlineCode> on its own and
          not in a list with <InlineCode>.slot:hover</InlineCode>. HtmlUi reports an unknown selector as CSS003.
        </p>
      </Callout>

      <SectionHeader accent="#0078D7">Units and functions</SectionHeader>
      <P>
        <InlineCode>px</InlineCode> <InlineCode>%</InlineCode> <InlineCode>em</InlineCode> <InlineCode>rem</InlineCode> <InlineCode>vw</InlineCode>{' '}
        <InlineCode>vh</InlineCode> <InlineCode>vmin</InlineCode> <InlineCode>vmax</InlineCode>, <InlineCode>calc()</InlineCode> and{' '}
        <InlineCode>var()</InlineCode> work everywhere. <InlineCode>fr</InlineCode>, <InlineCode>minmax()</InlineCode> and <InlineCode>repeat()</InlineCode>{' '}
        belong to grid tracks. <InlineCode>min()</InlineCode>, <InlineCode>max()</InlineCode>, <InlineCode>clamp()</InlineCode> and{' '}
        <InlineCode>ch</InlineCode> do not exist; use <InlineCode>min-width</InlineCode> and <InlineCode>max-width</InlineCode>.
      </P>

      <SectionHeader accent="#D83B01">Not supported, and what to use instead</SectionHeader>
      <DataTable
        head={['Missing', 'Instead']}
        rows={[
          ['grid-template-areas, grid-area, named lines, the grid shorthand', 'Line numbers in grid-column and grid-row'],
          ['subgrid', 'A second display: grid inside'],
          ['fit-content() as a track', 'minmax()'],
          ['float, position: sticky', 'flex or grid; a box outside the scrolling one'],
          ['border-style other than solid', 'border-image, or a gradient in the background'],
          ['Elliptical corners: border-radius: 50% / 20%', 'One radius per corner; 999px for a pill'],
          ['filter, backdrop-filter, mix-blend-mode', 'text-shadow and box-shadow for a glow, a half-transparent background, a prepared picture'],
          ['mask-image with a picture or several masks', 'One gradient, or a picture with transparent parts'],
          ['clip-path other than polygon()', 'polygon() with more points'],
          ['3D transforms', 'scale(), skew()'],
          ['::placeholder', ':placeholder-shown on the input'],
          ['<textarea>, <table>, <svg>, <video>', 'One input per line; a grid; a picture; a runtime: texture'],
          ['multiple and size on <select>, <optgroup>', 'Checkboxes; a disabled option as a heading'],
          ['JavaScript', 'C#'],
        ]}
      />
      <P>
        <strong className="text-metro-text">Small differences from browsers:</strong> no ligatures; a transition reversed halfway takes its full time;
        of several clipping boxes inside each other only the innermost cuts with round corners; a <InlineCode>%</InlineCode> radius is measured
        from the width only; <InlineCode>mask-image</InlineCode> leaves the children alone; beyond four large overlapping{' '}
        <InlineCode>opacity</InlineCode> layers, the parts of the rest fade one by one.
      </P>

      <div className="my-4 flex items-center gap-3">
        <SectionHeader accent="#6B2C91" className="mb-0 mt-0">The generated page, in full</SectionHeader>
        <ToggleField label="render css-reference.md" checked={showFull} onChange={setShowFull} />
      </div>
      {showFull && (
        <>
          <Toc headings={TOC} />
          <MarkdownDoc raw={cssRaw} />
        </>
      )}
    </div>
  );
}
