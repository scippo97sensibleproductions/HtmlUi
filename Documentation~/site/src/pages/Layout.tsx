import * as React from 'react';
import { Box, Grid3x3, Layers, LayoutDashboard, MonitorPlay, Scroll } from 'lucide-react';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { LayoutGridPlayground } from '@/components/docs/LayoutGridPlayground';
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
        className="flex border border-dashed border-metro-input-border p-3"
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
              background: ['#0078D7', '#005A9E', '#6B2C91', '#B83200', '#107C10'][n - 1],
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
        <p><span className="font-bold text-metro-text">margin</span>: space outside the border. <InlineCode>auto</InlineCode> absorbs free space and centres the box.</p>
        <p><span className="font-bold text-metro-text">border</span>: the drawn box edge. Give it a style such as <InlineCode>solid</InlineCode> or nothing draws.</p>
        <p><span className="font-bold text-metro-text">padding</span>: space inside the border, around the content.</p>
        <p><span className="font-bold text-metro-text">content</span>: what <InlineCode>width</InlineCode> measures, unless <InlineCode>box-sizing: border-box</InlineCode> includes padding and border.</p>
      </div>
    </div>
  );
}

function PositionDemo() {
  const [mode, setMode] = React.useState<'static' | 'relative' | 'absolute' | 'fixed'>('absolute');
  const code = {
    static: `/* normal flow decides the place; top/right/bottom/left do nothing */`,
    relative: `position: relative; top: 16px; left: 24px;   /* offset from its flow place */`,
    absolute: `position: absolute; right: 40px; bottom: 40px;   /* from the nearest positioned ancestor */`,
    fixed: `position: fixed; right: 40px; bottom: 40px;   /* from the viewport */`,
  }[mode];
  return (
    <Playground
      title="Positioning demo"
      code={`.corner {\n  ${code}\n}`}
      controls={<Segmented label="position" value={mode} onChange={setMode} options={['static', 'relative', 'absolute', 'fixed'] as const} />}
    >
      <div className="relative h-44 overflow-hidden border border-dashed border-metro-input-border bg-metro-surface">
        <span className="absolute left-2 top-2 font-mono text-[10px] uppercase text-metro-text-disabled">{mode === 'fixed' ? 'this box stands for the whole screen' : 'containing block (position: relative parent)'}</span>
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
        {mode === 'static' && <p className="absolute bottom-2 right-3 font-mono text-[11px] text-metro-text-secondary">This box stays in normal flow. Offsets do not move it.</p>}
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
      <div className="relative mx-auto w-full border border-metro-input-border" style={{ aspectRatio: `${dw}/${dh}`, maxHeight: 260 }}>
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
        title="Layout: boxes, flex, grid, positioning"
        lead="Lay out any screen with four tools: the box model, flex for one row or column, grid for rows and columns together, and absolute positioning for corners. The demos are live, and the code under each one works unchanged in HtmlUi."
        accent="#0078D7"
      />

      <SectionHeader accent="#0078D7" icon={<LayoutDashboard size={16} strokeWidth={1.5} />}>Pick the right tool</SectionHeader>
      <DataTable
        head={['You are building', 'Use', 'Because']}
        rows={[
          ['A button row, a toolbar, a menu column', 'display: flex', 'One line of things. Each keeps its own size, or grows into free space.'],
          ['Inventory slots, a level picker, cards of equal width', 'display: grid', 'Columns stay aligned from row to row, also in the last, half-empty row.'],
          ['A table of names and values', 'display: grid; grid-template-columns: 1fr auto', 'The widest value sets the column for all rows.'],
          ['A page with header, side panel and footer', 'display: grid with rows and columns', 'One rule describes the whole screen; the parts need no wrapper boxes.'],
          ['Tags or chips of different widths', 'display: flex; flex-wrap: wrap', 'Each line fits as many as it can. Nothing should line up vertically.'],
          ['HUD corners, badges, close buttons', 'position: absolute', 'They lie on top and take no space.'],
        ]}
      />
      <P>
        They mix freely: a grid for the page, flex inside each panel, one absolute badge on a slot. HtmlUi has no <InlineCode>float</InlineCode>,{' '}
        <InlineCode>position: sticky</InlineCode> or <InlineCode>&lt;table&gt;</InlineCode>.
      </P>

      <SectionHeader accent="#0078D7" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>One design size, every screen</SectionHeader>
      <P>
        Every page starts with <InlineCode>&lt;meta name="viewport" content="width=1920, height=1080"&gt;</InlineCode>. That is the design
        size in CSS px, and also the default without the line. The engine scales it to the real screen, so you design once, in px. On another
        aspect ratio the extra space becomes layout space: nothing is letterboxed, and <InlineCode>100vh</InlineCode> or a{' '}
        <InlineCode>right: 40px</InlineCode> follows the real edge.
      </P>
      <ScaleDemo />

      <SectionHeader accent="#00A5A5" icon={<Box size={16} strokeWidth={1.5} />}>The box model</SectionHeader>
      <P>
        By default, <InlineCode>width</InlineCode> covers only the content; padding and border come on top. That is the usual reason for a box
        that is “a little too wide”. Start every page with <InlineCode>{'* { box-sizing: border-box; }'}</InlineCode> and the width you write is
        the width you get.
      </P>
      <BoxModelDiagram />
      <DataTable
        head={['Property', 'Values', 'Notes']}
        rows={[
          ['width / height', 'px · % · auto · min-content · max-content · fit-content', 'A % height needs a parent with a height of its own'],
          ['min- / max-width, min- / max-height', 'length · % · none (max only)', 'In a flex or grid container, the automatic minimum is the content; write min-width: 0 or min-height: 0 to allow less'],
          ['aspect-ratio', 'auto · 1 · 16 / 9', 'Works out the side you did not set; 1 makes square slots'],
          ['margin', '1–4 values, auto', 'auto takes the free space: margin-inline: auto centres a block that has a width'],
          ['padding', '1–4 values', 'Space inside the border'],
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<LayoutDashboard size={16} strokeWidth={1.5} />}>Flex: one row or one column</SectionHeader>
      <P>
        <InlineCode>flex-direction</InlineCode> sets the main direction. <InlineCode>justify-content</InlineCode> distributes along it and{' '}
        <InlineCode>align-items</InlineCode> across it. Use <InlineCode>gap</InlineCode> for the space between children instead of margins.
      </P>
      <FlexPlayground />
      <DataTable
        head={['Property', 'Rule of thumb']}
        rows={[
          ['flex: 1', 'Takes a share of the free space. flex: 1 1 200px starts at 200px, then grows or shrinks'],
          ['flex-shrink: 0', 'Keeps an icon or a button at its size when space runs out'],
          ['align-self', 'align-items for one child only'],
          ['align-content', 'Places the lines of a wrapping container; needs spare height'],
          ['order', 'Changes the place on screen only. Tab still follows the document, so do not reorder controls'],
        ]}
      />

      <SectionHeader accent="#107C10" icon={<Grid3x3 size={16} strokeWidth={1.5} />}>Grid: rows and columns together</SectionHeader>
      <P>
        A grid is made of <strong className="text-metro-text">tracks</strong>: columns and rows. You write the columns, the children fill the
        cells in order, and rows are added as they are needed. Grid is new in 0.1.4.
      </P>
      <LayoutGridPlayground />
      <P>
        Try this: choose <InlineCode>auto-fill</InlineCode> and drag the grid width. The number of columns changes by itself, and no media query is
        involved. Then set two items and switch to <InlineCode>auto-fit</InlineCode>: the empty columns close and the two items share the row.
      </P>
      <DataTable
        head={['Column size', 'Means']}
        rows={[
          ['200px, 25%', 'A fixed size, or a part of the grid width'],
          ['auto', 'As wide as the content; takes free space if no fr column does'],
          ['1fr, 2fr', 'A share of what is left after fixed columns and gaps. 2fr gets twice as much as 1fr'],
          ['minmax(120px, 1fr)', 'At least 120px, then a share'],
          ['minmax(0, 1fr)', 'Equal columns even with long texts. A plain 1fr never gets narrower than its content'],
          ['repeat(6, 1fr)', 'Six equal columns'],
          ['repeat(auto-fill, minmax(120px, 1fr))', 'As many columns as fit. Needs a length inside: repeat(auto-fill, 1fr) is reported as CSS011'],
        ]}
      />
      <P>
        <strong className="text-metro-text">Place children by line number.</strong> Lines are counted from 1, and{' '}
        <InlineCode>-1</InlineCode> is the last line of the written tracks. Children without a place fill the free cells around them.
      </P>
      <CodeBlock language="css" code={`.page {
  display: grid;
  grid-template-columns: 1fr 460px;     /* list | details */
  grid-template-rows: auto 1fr auto;    /* header, content, key hints */
  gap: 30px;
  height: 100vh;
}
.header, .keys { grid-column: 1 / -1; }          /* over all columns */

.slots { display: grid; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); gap: 12px; }
.slot  { aspect-ratio: 1; }                      /* square cells */
.large { grid-column: span 2; grid-row: span 2; }

.stats { display: grid; grid-template-columns: 1fr auto; gap: 8px 24px; }   /* name | value */
.stats > :nth-child(even) { justify-self: end; }`} />
      <DataTable
        head={['Property', 'Use it for']}
        rows={[
          ['grid-auto-rows: 96px', 'The height of rows you did not write; without it a row is as high as its content'],
          ['grid-auto-flow: column', 'Fill column by column. row dense also goes back to fill holes that wide items left'],
          ['place-items: center', 'Centre children in their cells (align-items and justify-items in one). By default they fill the cell'],
          ['justify-self, align-self, place-self', 'The same for one child'],
          ['justify-content, align-content', 'Place the tracks themselves when they are smaller than the grid'],
          ['position: absolute inside a grid', 'Takes no cell. With place-self: end it sits in the corner of its slot, for example a stack count'],
        ]}
      />
      <Callout tone="blue" title="What browsers have and HtmlUi does not">
        <p>
          Named lines, <InlineCode>grid-template-areas</InlineCode>, <InlineCode>grid-area</InlineCode>, the <InlineCode>grid</InlineCode> shorthand,{' '}
          <InlineCode>subgrid</InlineCode> and <InlineCode>fit-content()</InlineCode> as a track are reported as errors. Use line numbers, a second grid
          inside, and <InlineCode>minmax()</InlineCode>. Track sizes do not animate, and <InlineCode>dense</InlineCode> changes the picture but not the Tab order.
        </p>
      </Callout>

      <SectionHeader accent="#D83B01" icon={<Layers size={16} strokeWidth={1.5} />}>Positioning and what lies on top</SectionHeader>
      <P>
        <InlineCode>absolute</InlineCode> is measured from the nearest ancestor with a position (or a transform), <InlineCode>fixed</InlineCode> from the screen.{' '}
        <InlineCode>relative</InlineCode> keeps the place in the flow and makes the box that ancestor for the ones inside it.
      </P>
      <PositionDemo />
      <P>
        Later elements cover earlier ones, positioned boxes cover the rest, and <InlineCode>z-index</InlineCode> changes the order among siblings.
        A <InlineCode>transform</InlineCode>, an <InlineCode>opacity</InlineCode> below 1, a <InlineCode>z-index</InlineCode> or{' '}
        <InlineCode>position: fixed</InlineCode> keeps everything inside the box together, so a child cannot rise above a neighbour of its parent.
        The open list of a <InlineCode>&lt;select&gt;</InlineCode> is the exception: it lies above the whole page. The exact order is in{' '}
        <DocLink to="architecture">Architecture</DocLink>.
      </P>

      <SectionHeader accent="#107C10" icon={<Scroll size={16} strokeWidth={1.5} />}>Scrolling, clipping and hiding</SectionHeader>
      <P>
        A list that fills the rest of a flex column and scrolls inside its own box needs three declarations together. Without{' '}
        <InlineCode>min-height: 0</InlineCode> it refuses to become smaller than its content and pushes the page instead. In a grid, put the list in a{' '}
        <InlineCode>1fr</InlineCode> row and give it <InlineCode>overflow-y: auto</InlineCode>.
      </P>
      <CodeBlock language="css" code={`.scroller { flex: 1; min-height: 0; overflow-y: auto; }`} />
      <DataTable
        head={['Property', 'Values', 'Notes']}
        rows={[
          ['overflow, overflow-x, overflow-y', 'visible · hidden · auto · scroll · clip', 'Cuts what is inside the box, along its rounded corners. Since 0.1.4 the border, shadow and outline of the box itself stay whole'],
          ['visibility: hidden', 'visible · hidden', 'Not drawn, but keeps its place'],
          ['display: none', '', 'Gone from the layout, with everything inside'],
          ['pointer-events', 'auto · none', 'none lets clicks through: use it on a HUD root or a transparent overlay'],
        ]}
      />
      <P>
        Of several clipping boxes inside each other, only the innermost one cuts with round corners. For lists of hundreds of rows, see{' '}
        <DocLink to="patterns">Patterns</DocLink>.
      </P>

      <SectionHeader accent="#0078D7" icon={<Grid3x3 size={16} strokeWidth={1.5} />}>Worked example: a complete inventory screen</SectionHeader>
      <P>
        One page grid, one slot grid, one grid of values, flex for the key hints and an absolute count on a slot. Save it, run{' '}
        <InlineCode>check</InlineCode>, and change one declaration at a time.
      </P>
      <CodeBlock language="html" code={`<!doctype html>
<html lang="en">
<head>
<title>Inventory</title>
<meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; padding: 70px 90px; color: #fff; background: #14213d; font: 28px sans-serif;
         display: grid; grid-template-columns: 1fr 460px; grid-template-rows: auto 1fr auto; gap: 30px; }
  h1, .keys { grid-column: 1 / -1; margin: 0; }

  .slots { display: grid; grid-template-columns: repeat(auto-fill, minmax(140px, 1fr)); align-content: start;
           gap: 14px; padding: 24px; background: #00000055; border-radius: 22px; overflow-y: auto; }
  .slot { position: relative; aspect-ratio: 1; padding: 0; font: inherit; color: inherit;
          background: #ffffff14; border: 3px solid #ffffff26; border-radius: 14px; }
  .slot:hover { background: #ffffff2b; }
  .slot:focus { border-color: #ffd23f; background: #ffd23f33; }
  .large { grid-column: span 2; grid-row: span 2; }
  .count { position: absolute; right: 9px; bottom: 5px; font-size: 20px; color: #ffd23f; }

  .info { display: grid; grid-template-columns: 1fr auto; align-content: start; gap: 16px 24px;
          padding: 34px; background: #00000055; border-radius: 22px; }
  .info h2 { grid-column: 1 / -1; margin: 0; }
  .keys { display: flex; justify-content: flex-end; gap: 40px; color: #ffffffb0; }
</style>
</head>
<body data-focus-on-hover>
  <h1>Inventory</h1>
  <div class="slots">
    <button class="slot" autofocus>Rope</button>
    <button class="slot">Torch<span class="count">12</span></button>
    <button class="slot large">Shield</button>
    <button class="slot">Map</button>
    <button class="slot">Lamp</button>
    <button class="slot">Key</button>
  </div>
  <div class="info">
    <h2>Oak shield</h2>
    <span>Armor</span><span>42</span>
    <span>Weight</span><span>6.5 kg</span>
    <span>Value</span><span>310 gold</span>
  </div>
  <div class="keys"><span>Enter: use</span><span>Esc: back</span></div>
</body>
</html>`} />
      <Procedure
        title="check a layout"
        steps={[
          <>Run <InlineCode>render</InlineCode> with <InlineCode>--size</InlineCode> 1920x1080, 1280x800 and 2560x1080. On the wide screen the slot grid gets more columns.</>,
          <>Add slots until the panel is full. The panel scrolls, and the page keeps its size.</>,
          <>Put in the longest name and the largest number the game can show.</>,
          <>Go through all slots with the arrow keys.</>,
        ]}
        verify="the title, the slots and the details stay aligned at every size, and nothing leaves its panel."
      />

      <SectionHeader accent="#E81123">When a layout looks wrong</SectionHeader>
      <WrongRight
        pairs={[
          {
            title: '% height has no effect',
            wrong: <><InlineCode>height: 100%</InlineCode> inside a parent that takes its height from its content.</>,
            right: <>Give the parent a height: <InlineCode>height: 100vh</InlineCode> on <InlineCode>body</InlineCode>, a flex child with <InlineCode>flex: 1</InlineCode>, or a <InlineCode>1fr</InlineCode> row.</>,
          },
          {
            title: 'Equal columns are not equal',
            wrong: <><InlineCode>grid-template-columns: 1fr 1fr</InlineCode> with a long word or a <InlineCode>nowrap</InlineCode> text. The column grows with it.</>,
            right: <><InlineCode>minmax(0, 1fr)</InlineCode> for each column, and <InlineCode>overflow: hidden; text-overflow: ellipsis</InlineCode> on the text.</>,
          },
          {
            title: 'The corner is somewhere else',
            wrong: <><InlineCode>position: absolute; right: 40px</InlineCode> in a card without a position. It goes to the corner of the next positioned ancestor, often the screen.</>,
            right: <><InlineCode>position: relative</InlineCode> on the card.</>,
          },
          {
            title: 'Centring one box',
            wrong: <>Pixel margins that fit one resolution.</>,
            right: <><InlineCode>display: grid; place-items: center</InlineCode> on a parent with a height, or a flex container with both alignments at <InlineCode>center</InlineCode>.</>,
          },
        ]}
      />
      <P>
        More symptoms are in <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink>, and the exact syntax of every property is in the{' '}
        <DocLink to="css-reference">CSS reference</DocLink>.
      </P>
    </div>
  );
}
