import * as React from 'react';
import { Code2, Search } from 'lucide-react';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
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

const SELECTORS = ['active', 'checked', 'disabled', 'empty', 'enabled', 'first-child', 'first-of-type', 'focus', 'focus-visible', 'focus-within', 'has', 'hover', 'is', 'last-child', 'last-of-type', 'link', 'not', 'nth-child', 'nth-last-child', 'nth-last-of-type', 'nth-of-type', 'only-child', 'only-of-type', 'placeholder-shown', 'root', 'where'];

export default function CssReference() {
  const [q, setQ] = React.useState('');
  const [group, setGroup] = React.useState('All groups');
  const [animOnly, setAnimOnly] = React.useState(false);
  const [showFull, setShowFull] = React.useState(false);
  const toc = TOC;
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
        lead={`The table below lists every property the engine supports. It parses ${ALL.length} entries live from the generated css-reference.md. Each entry gives syntax, initial value, animatable and inherited flags, and an example. A property that is not listed here is reported as unknown (CSS010) and has no effect.`}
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
        <span className="pb-1 font-mono text-[11px] text-metro-text-secondary">{rows.length} / {ALL.length} properties</span>
      </div>

      <div className="my-4 overflow-x-auto border border-metro-border">
        <table className="w-full border-collapse text-left text-[12.5px]">
          <thead>
            <tr className="bg-metro-sidebar">
              <th className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Property</th>
              <th className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Syntax</th>
              <th className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Initial</th>
              <th className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">What it does</th>
              <th className="px-3 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">Flags</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((e) => (
              <tr key={e.name} className="border-t border-metro-border-subtle bg-metro-card align-top">
                <td className="px-3 py-2">
                  <code className="font-mono text-[12px] font-bold text-metro-text">{e.name}</code>
                  <span className="mt-1 block font-mono text-[10px] uppercase text-metro-text-disabled">{e.group}</span>
                  {e.example && <span className="mt-1 block font-mono text-[10.5px] text-[#46d369]">{e.example}</span>}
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

      <SectionHeader accent="#0078D7" icon={<Code2 size={16} strokeWidth={1.5} />}>Check a property before you use it</SectionHeader>
      <Procedure
        title="verify syntax, fallback and cost"
        steps={[
          <>Search the property name above. Confirm that it appears in the parsed reference and note its initial value.</>,
          <>Check whether the property is marked animatable. If it is not, do not put it in a transition or keyframe and expect smooth interpolation.</>,
          <>Copy the entry’s syntax into your rule. Keep custom properties and lengths in the units shown by the syntax.</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode>. CSS010 means the name is unknown. CSS011 means the value does not fit the property.</>,
        ]}
        verify="check accepts the declaration, and the rendered control changes in the way the property description states."
      />
      <CodeBlock language="css" code={`/* The reference separates these three questions:
   1. Does the property exist?        -> listed here, otherwise CSS010
   2. Does this value fit it?          -> syntax column, otherwise CSS011
   3. Can it animate without layout?   -> animatable flag                  */`} />

      <SectionHeader accent="#0078D7" icon={<Code2 size={16} strokeWidth={1.5} />}>Selectors</SectionHeader>
      <P>Supported pseudo-classes ({SELECTORS.length}), plus tag / .class / #id / [attribute], combinators <InlineCode>a b · a &gt; b · a + b · a ~ b</InlineCode> and pseudo-elements <InlineCode>::before ::after</InlineCode>:</P>
      <div className="my-3 flex flex-wrap gap-1.5">
        {SELECTORS.map((s) => <code key={s} className="bg-metro-card px-2 py-1 font-mono text-[11.5px] text-metro-text">:{s}</code>)}
      </div>

      <SectionHeader accent="#D83B01">Unsupported features and their replacements</SectionHeader>
      <DataTable
        head={['Missing', 'Instead']}
        rows={[
          ['display: grid', 'flex with flex-wrap: wrap and gap'],
          ['float, position: sticky', 'flex; a fixed box outside the scrolling one'],
          ['filter, backdrop-filter, mix-blend-mode', 'half-transparent background, prepared picture'],
          ['mask-image with a picture / several masks', 'one gradient, or a picture with transparent parts'],
          ['elliptical or % border-radius corners', 'px, or 999px for a pill'],
          ['blurred text-shadow', 'sharp shadows, several with different offsets'],
          ['clip-path circle/inset/url', 'polygon() / none only (0.1.1+)'],
          ['3D transforms', 'scale(), skew()'],
          ['<select> <textarea> <table> <svg> <video>', 'buttons in a dialog; one input per line; flex rows; a picture; runtime: texture'],
          ['::placeholder', ':placeholder-shown'],
          ['JavaScript', 'C#'],
        ]}
      />
      <Callout tone="blue" title="Units & browser differences">
        <p>
          Units: <InlineCode>px % em rem vw vh vmin vmax</InlineCode>, <InlineCode>calc()</InlineCode>, <InlineCode>var()</InlineCode>.
          <InlineCode> opacity</InlineCode> applies per-child (no group picture), ligatures are unused, a reversed transition takes its full
          time, and of nested <InlineCode>overflow: hidden</InlineCode> boxes only the innermost rounds its corners.
        </p>
      </Callout>

      <WrongRight
        pairs={[
          {
            title: 'Grid thinking',
            wrong: <><InlineCode>display: grid; grid-template-columns: 1fr 2fr;</InlineCode> — reported (CSS010), no effect. HtmlUi has no grid layout.</>,
            right: <><InlineCode>display: flex; flex-wrap: wrap; gap: 12px;</InlineCode> with children <InlineCode>flex: 1 1 200px;</InlineCode> — as many columns as fit, minimum 200px wide.</>,
          },
          {
            title: 'Sticky / float headers',
            wrong: <><InlineCode>position: sticky</InlineCode> or floats for a pinned header — both reported, no effect.</>,
            right: <>A fixed box <em>outside</em> the scrolling one: the scroller gets <InlineCode>flex: 1; min-height: 0; overflow-y: auto;</InlineCode>, the header stays put.</>,
          },
          {
            title: 'Blurred text shadow',
            wrong: <><InlineCode>text-shadow: 2px 2px 8px red;</InlineCode> expecting blur — the radius is accepted but not drawn (CSS014 names the missing part).</>,
            right: <>Sharp shadows only; layer several at different offsets for a stepped edge.</>,
          },
          {
            title: 'Elliptical corners',
            wrong: <><InlineCode>border-radius: 50% / 20%;</InlineCode> or %-corner syntax — reported, not drawn.</>,
            right: <>Px per corner (<InlineCode>border-radius: 6px 12px;</InlineCode>), or <InlineCode>999px</InlineCode> for a pill.</>,
          },
          {
            title: 'Placeholder styling',
            wrong: <><InlineCode>::placeholder</InlineCode> — that pseudo-element does not exist here.</>,
            right: <><InlineCode>:placeholder-shown</InlineCode> on the input itself.</>,
          },
        ]}
      />

      <SectionHeader accent="#0078D7" icon={<Code2 size={16} strokeWidth={1.5} />}>Worked checks — three questions, answered live</SectionHeader>
      <P>Search each property above, then run its check. The three questions separate every failure mode:</P>
      <Procedure
        title="verify a property end to end"
        steps={[
          <>Existence: search <InlineCode>gap</InlineCode> above — listed under “Other” with syntax <InlineCode>{'<row-gap> <column-gap>?'}</InlineCode> and initial empty. An unlisted name is CSS010; take the suggested replacement.</>,
          <>Fit: write <InlineCode>gap: 8px 16px;</InlineCode> (row then column). A value outside the syntax is CSS011 and the message lists what fits.</>,
          <>Cost: the animatable flag says whether it interpolates. <InlineCode>gap</InlineCode> is animatable; animating it still re-runs layout, so prefer <InlineCode>transform</InlineCode>/<InlineCode>opacity</InlineCode> for motion (see <InlineCode>Animation</InlineCode>).</>,
          <>Units: <InlineCode>px % em rem vw vh vmin vmax</InlineCode>, plus <InlineCode>calc()</InlineCode> and <InlineCode>var()</InlineCode>. Percentages resolve against the containing block — a dead % height means the parent has no definite height (<InlineCode>Layout</InlineCode> page).</>,
        ]}
        verify="check accepts the declaration, and the rendered control changes as the entry describes. If check stays silent and nothing moves, re-read the syntax column before blaming the engine."
      />
      <CodeBlock language="css" code={`/* The three questions, with a worked declaration each:
   1. Exists?   gap — listed ("Other"), initial empty. Unlisted → CSS010.
   2. Fits?     gap: 8px 16px; → row-gap 8px, column-gap 16px. Wrong shape → CSS011.
   3. Animates? animatable flag — gap is. But layout-affecting motion still
      costs layout every frame; paint-only properties (transform, opacity,
      colour, background-position) do not.                              */`} />

      <div className="my-4 flex items-center gap-3">
        <SectionHeader accent="#6B2C91" className="mb-0 mt-0">The generated page, in full</SectionHeader>
        <ToggleField label="render css-reference.md" checked={showFull} onChange={setShowFull} />
      </div>
      {showFull && (
        <>
          <Toc headings={toc} />
          <MarkdownDoc raw={cssRaw} />
        </>
      )}
    </div>
  );
}
