import * as React from 'react';
import { Box, LayoutDashboard } from 'lucide-react';
import {Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, Segmented, SliderField, ToggleField } from '@/components/playground';

const DIRECTIONS = ['row', 'row-reverse', 'column', 'column-reverse'] as const;
const JUSTIFY = ['flex-start', 'flex-end', 'center', 'space-between', 'space-around', 'space-evenly'] as const;
const ALIGN = ['stretch', 'flex-start', 'center', 'flex-end'] as const;

function FlexPlayground() {
  const [dir, setDir] = React.useState<(typeof DIRECTIONS)[number]>('row');
  const [justify, setJustify] = React.useState<(typeof JUSTIFY)[number]>('space-between');
  const [align, setAlign] = React.useState<(typeof ALIGN)[number]>('center');
  const [gap, setGap] = React.useState(12);
  const [wrap, setWrap] = React.useState(true);
  const [growFirst, setGrowFirst] = React.useState(false);
  const vertical = dir.startsWith('column');
  const items = [1, 2, 3, 4, 5];
  const code = `.container {
  display: flex;
  flex-direction: ${dir};
  justify-content: ${justify};
  align-items: ${align};
  gap: ${gap}px;
  flex-wrap: ${wrap ? 'wrap' : 'nowrap'};
}
.item-a { ${growFirst ? 'flex: 1 1 auto; /* takes the free space */' : '/* flex: 0 1 auto (default) */'} }`;
  return (
    <Playground
      title="Flex playground"
      code={code}
      controls={
        <>
          <Segmented label="flex-direction" value={dir} onChange={setDir} options={DIRECTIONS} />
          <Segmented label="justify-content (along)" value={justify} onChange={setJustify} options={JUSTIFY} />
          <Segmented label="align-items (across)" value={align} onChange={setAlign} options={ALIGN} />
          <SliderField label="gap" value={gap} min={0} max={48} unit="px" onChange={setGap} />
          <ToggleField label="flex-wrap: wrap" checked={wrap} onChange={setWrap} />
          <ToggleField label="item A flex: 1" checked={growFirst} onChange={setGrowFirst} />
        </>
      }
    >
      <div
        className="flex border border-dashed border-[#444] p-3"
        style={{
          flexDirection: dir, justifyContent: justify, alignItems: align, gap,
          flexWrap: wrap ? 'wrap' : 'nowrap', minHeight: vertical ? 220 : 120,
        }}
      >
        {items.map((n) => (
          <div
            key={n}
            className="flex items-center justify-center px-4 py-3 font-mono text-[13px] font-bold text-white"
            style={{
              background: ['#0078D7', '#00A5A5', '#6B2C91', '#D83B01', '#107C10'][n - 1],
              flex: growFirst && n === 1 ? '1 1 auto' : '0 1 auto',
              minWidth: vertical ? undefined : 64,
            }}
          >
            {n === 1 ? 'A' : n}
          </div>
        ))}
      </div>
      <p className="mt-3 font-mono text-[11px] leading-relaxed text-metro-text-secondary">
        justify-content distributes along the {vertical ? 'vertical' : 'horizontal'} axis ({dir}); align-items is the other axis.
        HtmlUi has no grid layout. Rows and columns use this flex container.
      </p>
    </Playground>
  );
}

function BoxModelDiagram() {
  return (
    <div className="my-4 border border-metro-border bg-metro-card p-4">
      <div className="mx-auto max-w-md" style={{ background: 'repeating-linear-gradient(45deg,#3a2c00,#3a2c00 8px,#332600 8px,#332600 16px)', padding: 18 }}>
        <div style={{ border: '3px solid #ffb900', padding: 18, background: '#14304d' }}>
          <div style={{ border: '2px dashed #4db2ff', padding: 18, background: '#222222' }}>
            <div className="flex h-16 items-center justify-center bg-[#107C10] font-mono text-[12px] font-bold text-white">content</div>
          </div>
        </div>
      </div>
      <div className="mt-4 grid gap-2 font-mono text-[11px] sm:grid-cols-2">
        <p><span className="text-[#ffb900]">margin</span>: space outside the border. <InlineCode>auto</InlineCode> absorbs free space and centres the box.</p>
        <p><span className="text-[#ffb900]">border</span>: the drawn box edge. Give it a style such as <InlineCode>solid</InlineCode> or nothing draws.</p>
        <p><span className="text-metro-link">padding</span>: space inside the border, around the content.</p>
        <p><span className="text-[#46d369]">content</span>: what <InlineCode>width</InlineCode> measures, unless <InlineCode>box-sizing: border-box</InlineCode> includes padding and border.</p>
      </div>
      <CodeBlock language="css" code={`* { box-sizing: border-box; }  /* width now includes padding + border — do this once per page */`} />
    </div>
  );
}

function PositionDemo() {
  const [mode, setMode] = React.useState<'static' | 'relative' | 'absolute' | 'fixed'>('absolute');
  const code = {
    static: `/* normal flow decides the place; top/right/bottom/left do nothing */`,
    relative: `.hud-corner { position: relative; top: 16px; left: 24px; /* offset from its flow place */ }`,
    absolute: `.hud-corner { position: absolute; right: 40px; bottom: 40px; /* from the nearest positioned ancestor */ }`,
    fixed: `.hud-corner { position: fixed; right: 40px; bottom: 40px; /* from the viewport */ }`,
  }[mode];
  return (
    <Playground
      title="Positioning demo"
      code={`.corner {\n  ${code}\n}`}
      controls={<Segmented label="position" value={mode} onChange={setMode} options={['static', 'relative', 'absolute', 'fixed'] as const} />}
    >
      <div className="relative h-44 overflow-hidden border border-dashed border-[#444] bg-metro-surface">
        <span className="absolute left-2 top-2 font-mono text-[10px] uppercase text-metro-text-disabled">containing block (position: relative parent)</span>
        <div
          className="flex items-center justify-center bg-[#D83B01] px-4 py-3 font-mono text-[12px] font-bold text-white transition-all duration-200"
          style={mode === 'absolute' || mode === 'fixed'
            ? { position: 'absolute', right: 24, bottom: 20 }
            : mode === 'relative'
              ? { position: 'relative', top: 56, left: 32 }
              : { position: 'static', margin: 56 }}
        >
          speed · 128 km/h
        </div>
        {mode === 'static' && <p className="absolute bottom-2 right-3 font-mono text-[11px] text-[#ffb900]">This box stays in normal flow. Offsets do not move it.</p>}
      </div>
    </Playground>
  );
}

function ScaleDemo() {
  const devices = [
    ['1920 × 1080 (design size)', 1920, 1080],
    ['2560 × 1080 ultrawide', 2560, 1080],
    ['1280 × 800', 1280, 800],
    ['1080 × 1920 portrait phone', 1080, 1920],
  ] as const;
  const [sel, setSel] = React.useState(1);
  const [, dw, dh] = devices[sel];
  const scale = Math.min(dw / 1920, dh / 1080);
  const lw = Math.round(dw / scale);
  const lh = Math.round(dh / scale);
  return (
    <Playground
      title="Viewport & scale calculator"
      code={`<meta name="viewport" content="width=1920, height=1080">
scale = min(${dw}/1920, ${dh}/1080) = ${scale.toFixed(3)}
layout viewport = ${lw} × ${lh} CSS px   /* extra space is real layout space — nothing letterboxed */`}
      controls={<Segmented label="device" value={String(sel)} onChange={(v) => setSel(Number(v))} options={devices.map((d, i) => ({ value: String(i), label: d[0] }))} />}
    >
      <p className="mb-3 font-mono text-[13px] text-metro-text">{devices[sel][0]} → scale <strong>{scale.toFixed(3)}</strong>, layout viewport <strong>{lw} × {lh}</strong></p>
      <div className="relative mx-auto w-full border border-[#444]" style={{ aspectRatio: `${dw}/${dh}`, maxHeight: 260 }}>
        <div className="absolute inset-3 flex items-center justify-center border border-dashed border-[#0078D7] bg-[#0078D7]/15 font-mono text-[11px] text-metro-text">
          1920 × 1080 design area ({Math.round((1920 * scale) / dw * 100)}% × {Math.round((1080 * scale) / dh * 100)}% of the screen)
        </div>
        <span className="absolute bottom-1 right-2 font-mono text-[10px] text-metro-text-disabled">dashed = where your 1920×1080 layout lands; the rest is still layout space</span>
      </div>
    </Playground>
  );
}

export default function Layout() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Layout"
        title="Layout: box model, flex, positioning, scale"
        lead="Lay out any screen with the box model, flex and absolute positioning. HtmlUi has no grid, float or sticky positioning. Every example below is live, and the generated HtmlUi code beside it uses the same values you set."
        accent="#0078D7"
      />

      <SectionHeader accent="#0078D7" icon={<Box size={16} strokeWidth={1.5} />}>The viewport comes first</SectionHeader>
      <P>
        Every page starts with <InlineCode>&lt;meta name="viewport" content="width=1920, height=1080"&gt;</InlineCode>. That is the design
        size in CSS px. The engine scales it to the real screen. Without the meta tag, the design size defaults to 1920×1080.
        Design once, in px, and let the scale formula handle each screen.
      </P>
      <ScaleDemo />

      <SectionHeader accent="#00A5A5" icon={<Box size={16} strokeWidth={1.5} />}>Box model</SectionHeader>
      <P>
        By default, <InlineCode>width</InlineCode> covers only the content. Padding and border add to that width, which causes the
        common “a little too wide” bug. One reset fixes it for the whole page:
      </P>
      <BoxModelDiagram />
      <DataTable
        head={['Property', 'Values that matter', 'Notes']}
        rows={[
          ['width / height', 'px · % · auto · min-content · max-content · fit-content', '% needs a parent with a definite size — the #1 “height has no effect” cause'],
          ['min-/max-width, min-/max-height', 'length · % · none (max only)', 'min-height: auto lets content overflow rather than shrink the box'],
          ['aspect-ratio', 'auto · 16 / 9 · <number>', 'Keeps the ratio when only one dimension is set'],
          ['margin / padding', '1–4 values, auto (margin only)', 'auto margins absorb free space: parent width + margin-inline: auto centres a block'],
          ['box-sizing', 'content-box · border-box', 'Set border-box globally (above); per-component when you mean it'],
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<LayoutDashboard size={16} strokeWidth={1.5} />}>Build a centred column, step by step</SectionHeader>
      <Procedure
        title="centre a HUD column"
        steps={[
          <>Set every box to border-box once: <InlineCode>* {'{'} box-sizing: border-box {'}'}</InlineCode> Padding and borders then stay inside the declared width.</>,
          <>Make the page a flex column, centre its children horizontally, and set <InlineCode>height: 100vh</InlineCode> on the body.</>,
          <>Give groups of controls a fixed width when the design requires one, and use <InlineCode>gap</InlineCode> instead of margins between siblings.</>,
          <>For a list that fills the remaining space, add <InlineCode>flex: 1; min-height: 0; overflow-y: auto</InlineCode> to the scrolling child.</>,
          <>Render at 1920×1080, 1280×800 and a portrait size before you style states.</>,
        ]}
        verify="the column stays centred at every tested size, and the inner list scrolls inside its own box instead of pushing the page taller."
      />
      <CodeBlock language="css" code={`* { box-sizing: border-box; }

body {
  margin: 0;
  height: 100vh;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 16px;
}

.scroller {
  flex: 1;
  min-height: 0;      /* lets the flex item shrink below its content */
  overflow-y: auto;   /* scroll the list, not the page */
}`} />

      <SectionHeader accent="#6B2C91" icon={<LayoutDashboard size={16} strokeWidth={1.5} />}>Lay out rows and columns with flex</SectionHeader>
      <P>
        Containers opt in with <InlineCode>display: flex</InlineCode>. Direction decides the main axis; <InlineCode>justify-content</InlineCode>{' '}
        distributes along it, and <InlineCode>align-items</InlineCode> across it. Use <InlineCode>gap</InlineCode> for space between items instead of per-item margins.
      </P>
      <FlexPlayground />
      <DataTable
        head={['Property', 'Values', 'Rule of thumb']}
        rows={[
          ['flex (shorthand)', 'none · auto · grow shrink basis', 'flex: 1 shares free space equally; flex: 1 1 200px grows but starts at 200px'],
          ['flex-grow / shrink / basis', 'number · number · length/%/auto', 'shrink: 0 keeps a fixed size under pressure; basis auto uses width/height'],
          ['order', 'integer, lower first', 'Visual order only — Tab order stays document order; do not reorder for keyboards'],
          ['align-self', 'like align-items, per child', 'One tall item in a centred row: align-self: stretch on that child only'],
          ['align-content / place-content', 'line distribution when wrapping', 'Only visible with flex-wrap and extra cross space'],
          ['gap / row-gap / column-gap', 'length · %', 'gap: 8px 16px = row then column; % resolves against the container size'],
        ]}
      />
      <Callout tone="blue" title="The scrolling-list pattern">
        <p>
          A list that fills the rest of the screen and scrolls inside its own box needs three declarations together:{' '}
          <InlineCode>flex: 1; min-height: 0; overflow-y: auto</InlineCode> on the scrolling child. Without <InlineCode>min-height: 0</InlineCode>{' '}
          the flex item refuses to shrink below its content and pushes the page instead of scrolling.
        </p>
      </Callout>
      <CodeBlock language="css" code={`/* Replace grid thinking with flex-wrap + gap (guide §8) */
.inventory { display: flex; flex-wrap: wrap; gap: 12px; }
.inventory > * { flex: 1 1 180px; }  /* as many columns as fit, min 180px wide */`} />

      <SectionHeader accent="#D83B01" icon={<LayoutDashboard size={16} strokeWidth={1.5} />}>Positioning & stacking</SectionHeader>
      <P>
        <InlineCode>relative</InlineCode> keeps the flow place and offsets from it (and makes the box the containing block for absolutes).
        <InlineCode> absolute</InlineCode> anchors to the nearest positioned ancestor; <InlineCode>fixed</InlineCode> to the viewport.
        <InlineCode> z-index</InlineCode> orders positioned siblings. Transform, opacity below 1, z-index and fixed positioning each create
        a stacking context. Paint order inside a stacking context is: background, negative z-index, in-flow blocks, inline content and text,
        positioned boxes with z-index auto or 0 in document order, then positive z-index.
      </P>
      <PositionDemo />

      <WrongRight
        pairs={[
          {
            title: 'Grid thinking',
            wrong: <><InlineCode>display: grid; grid-template-columns: 1fr 2fr;</InlineCode> — reported, no effect. HtmlUi has no grid layout.</>,
            right: <><InlineCode>display: flex; flex-wrap: wrap; gap: 12px;</InlineCode> with children <InlineCode>flex: 1 1 180px;</InlineCode> — as many columns as fit, minimum 180px wide.</>,
          },
          {
            title: 'A little too wide',
            wrong: <><InlineCode>width</InlineCode> covers only the content; padding and border stack on top, so the box overflows its parent.</>,
            right: <><InlineCode>* {'{'} box-sizing: border-box {'}'}</InlineCode> once per page — width then includes padding and border.</>,
          },
          {
            title: '% height has no effect',
            wrong: <><InlineCode>height: 100%</InlineCode> on a child whose parent sizes to its content — % resolves against a parent with no definite height and collapses.</>,
            right: <>Give the parent a definite height (<InlineCode>height: 100vh</InlineCode> on <InlineCode>body</InlineCode>, or a flex column with <InlineCode>flex: 1</InlineCode> children).</>,
          },
          {
            title: 'Scrolling list pushes the page',
            wrong: <><InlineCode>flex: 1; overflow-y: auto</InlineCode> alone — the flex item refuses to shrink below its content and grows the page instead.</>,
            right: <><InlineCode>flex: 1; min-height: 0; overflow-y: auto;</InlineCode> — all three together, on the scrolling child.</>,
          },
        ]}
      />

      <SectionHeader accent="#107C10">Overflow, visibility and pointer reach</SectionHeader>
      <DataTable
        head={['Property', 'Values', 'Watch out']}
        rows={[
          ['overflow-x / overflow-y', 'visible · hidden · auto · scroll · clip', 'hidden + border-radius clips with the corner radius; nested hidden boxes: only the innermost rounds'],
          ['visibility', 'visible · hidden', 'hidden still takes space and layout — display: none removes the box entirely'],
          ['pointer-events', 'auto · none', 'A transparent overlay eating clicks? pointer-events: none on the overlay (HUD roots do this)'],
          ['display: none', 'removes box + children', 'Dialogs under display:none must not deadlock input — the engine handles it, but do not park open dialogs there'],
        ]}
      />
      <P>
        The <DocLink to="css-reference">CSS reference</DocLink> lists syntax, initial values and
        animatability for every property. You can search it, including each longhand border and edge property that a shorthand expands into.
      </P>

      <SectionHeader accent="#0078D7" icon={<LayoutDashboard size={16} strokeWidth={1.5} />}>Worked example — a complete settings screen, laid out</SectionHeader>
      <P>
        One full page that uses every mechanism above: viewport line, border-box reset, a centred flex column, rows of label + control,
        a tab strip, and a scrolling panel. Copy it, then change one declaration at a time and watch the playgrounds above predict the result.
      </P>
      <CodeBlock language="html" code={`<!doctype html>
<html lang="en">
<head>
<title>Settings</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }              /* width includes padding + border */
  body { margin: 0; height: 100vh; display: flex; flex-direction: column;
         align-items: center; color: #fff; background: #112; font: 28px sans-serif; }
  .panel { width: 900px; margin-top: 120px; padding: 40px 50px;
           display: flex; flex-direction: column; gap: 24px; background: #00000066; border-radius: 22px; }
  .tabs { display: flex; gap: 12px; }         /* row: flex defaults to row */
  .tab { position: relative; padding: 16px 40px; background: #334; }
  .row { display: flex; align-items: center; height: 72px; }
  .row label { flex: 1; }                     /* label takes the free space */
  .scroller { flex: 1; min-height: 0; overflow-y: auto; width: 100%; }
  .hint { position: absolute; right: 40px; bottom: 40px; }  /* HUD corner */
</style></head>
<body>
  <div class="panel">
    <div class="tabs">
      <label class="tab"><input type="radio" name="tab" id="tab-video" checked autofocus>Video</label>
      <label class="tab"><input type="radio" name="tab" id="tab-audio">Audio</label>
    </div>
    <div class="scroller">
      <div class="row"><label for="volume">Volume</label>
        <input id="volume" type="range" min="0" max="100" value="80"></div>
      <div class="row"><label for="shake">Camera shake</label>
        <input id="shake" type="checkbox" checked></div>
    </div>
  </div>
  <div class="hint">ESC — back</div>
</body>
</html>`} />
      <Procedure
        title="verify this layout"
        steps={[
          <>Render at 1920×1080, 1280×800 and 2560×1080 (<InlineCode>render --size</InlineCode>). The panel stays centred; extra height becomes layout space, never letterbox bars.</>,
          <>Drive it with arrows alone. Tab order follows document order; the tab radios take Left/Right and Enter chooses.</>,
          <>Add rows until the scroller overflows. The panel (not the page) scrolls — <InlineCode>min-height: 0</InlineCode> is doing the work.</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode>. It must print nothing.</>,
        ]}
        verify="the panel is centred at every size, the inner list scrolls inside its own box, and the hint stays pinned to the bottom-right corner."
      />
      <WrongRight
        pairs={[
          {
            title: 'Centring a block',
            wrong: <>Guessing pixel margins per resolution, or <InlineCode>position: absolute; left: 50%</InlineCode> without the translate — the box sits half a width right of centre.</>,
            right: <>Flex column + <InlineCode>align-items: center</InlineCode> on the body (or <InlineCode>width</InlineCode> + <InlineCode>margin-inline: auto</InlineCode> for a block).</>,
          },
          {
            title: 'Anchoring a corner',
            wrong: <><InlineCode>position: absolute; right: 40px</InlineCode> inside an unpositioned parent — it anchors to the nearest positioned ancestor, often the viewport, not the card you meant.</>,
            right: <>Give the intended parent <InlineCode>position: relative</InlineCode> (the containing block), then anchor inside it.</>,
          },
        ]}
      />
    </div>
  );
}
