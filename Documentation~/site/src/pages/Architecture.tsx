import * as React from 'react';
import { Blend, Grid3x3, Layers, PanelTop, Workflow } from 'lucide-react';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { Playground, Segmented, ToggleField } from '@/components/playground';
import { Toc, tocFromMarkdown, MarkdownDoc } from '@/components/markdown';
import architectureRaw from '@/content/architecture.md?raw';

const LAYERS: { name: string; deps: string; owns: string; color: string }[] = [
  { name: 'Dom', deps: 'nothing', owns: 'Nodes, attributes, events, HTML parser, diagnostics', color: '#E81123' },
  { name: 'Css', deps: 'Dom', owns: 'Tokenizer, stylesheet parser, selectors, property registry, cascade, computed style, animations', color: '#D83B01' },
  { name: 'Text', deps: 'nothing', owns: 'TrueType reading, shaping, glyph rasterising, glyph atlas', color: '#00A5A5' },
  { name: 'Layout', deps: 'Dom · Css · Text', owns: 'Box tree; block, inline, flex, grid and positioned layout; the top layer', color: '#6B2C91' },
  { name: 'Paint', deps: 'Dom · Css · Text · Layout', owns: 'Paint order, hit testing, display list; gradients, masks and blurred text shadows baked to textures', color: '#107C10' },
  { name: 'Engine', deps: 'all above', owns: 'UiPage: loading, frames, input, focus, scrolling, forms, dragging, lists that follow game data', color: '#0078D7' },
  { name: 'Raster', deps: 'Css · Paint · Text', owns: 'Software renderer for the tests and the command-line tool; not shipped', color: '#005A9E' },
  { name: 'Unity', deps: 'all but Raster', owns: 'Render texture, meshes, shader, canvas quad, Input System bridge, hot reload', color: '#333333' },
  { name: 'Editor', deps: 'Unity', owns: 'Menu items', color: '#666666' },
];

function DirtyDemo() {
  const [flag, setFlag] = React.useState<'Structure' | 'Style' | 'Layout' | 'Paint' | 'None'>('Paint');
  const runs: Record<string, string[]> = {
    None: [],
    Paint: ['DisplayListBuilder (paint only)'],
    Layout: ['LayoutEngine', 'DisplayListBuilder'],
    Style: ['StyleEngine (cascade)', 'LayoutEngine', 'DisplayListBuilder'],
    Structure: ['StyleEngine (cascade)', 'LayoutEngine', 'DisplayListBuilder'],
  };
  const labels: Record<string, string> = {
    None: 'Nothing changed. No stage runs, and the page costs one textured quad.',
    Paint: 'A colour, transform, opacity, shadow or border-image changed. No layout.',
    Layout: 'A box can move. The computed styles are kept.',
    Style: 'A class, an attribute or a state changed. The cascade says what has to follow; often that is only painting.',
    Structure: 'Elements were added, moved or removed. Everything runs, but unchanged boxes are kept.',
  };
  return (
    <Playground
      title="Dirty flags: what a change runs again"
      code={`Document.Dirty decides how much of the pipeline runs.\nStructure | Style → everything · Layout → layout+paint · Paint → paint only`}
      controls={<Segmented label="Document.Dirty" value={flag} onChange={setFlag} options={['None', 'Paint', 'Layout', 'Style', 'Structure'] as const} />}
    >
      <div className="flex flex-wrap items-center gap-2">
        {['StyleEngine', 'LayoutEngine', 'DisplayListBuilder', 'Unity quad upload'].map((s, i) => {
          const active = runs[flag].some((r) => r.startsWith(s.slice(0, 6))) || (s.startsWith('Unity') && flag !== 'None');
          return (
            <React.Fragment key={s}>
              {i > 0 && <span className="text-metro-text-disabled">→</span>}
              <span className={`px-3 py-2 font-mono text-[11px] font-bold uppercase ${active ? 'bg-[#0078D7] text-white' : 'bg-metro-card-hover text-metro-text-disabled'}`}>{s}</span>
            </React.Fragment>
          );
        })}
      </div>
      <p className="mt-3 text-[13px] leading-relaxed text-metro-text-secondary">{labels[flag]}</p>
    </Playground>
  );
}

const GROUP_CASES = {
  apart: { label: 'parts beside each other', way: 'Opacity goes into the vertex colours', cost: 'No extra draw call. The picture is the same as with a layer.' },
  overlapping: { label: 'parts overlap', way: 'Group is drawn into a layer', cost: 'One quad with PaintMode.Layer shows the layer with the opacity. Groups beside each other share a layer.' },
  nested: { label: 'a layered group inside another', way: 'Each level needs a later layer', cost: 'Layers are drawn in order 1, 2, … and then the page, so no render target is left and loaded again.' },
  full: { label: 'no room in 4 layers', way: 'Falls back to the vertex colours', cost: 'Overlapping parts show through each other. This is the one difference from a browser.' },
} as const;
type GroupCase = keyof typeof GROUP_CASES;

function OpacityGroupDemo() {
  const [pick, setPick] = React.useState<GroupCase>('overlapping');
  const { way, cost } = GROUP_CASES[pick];
  const options = (Object.keys(GROUP_CASES) as GroupCase[]).map((value) => ({ value, label: GROUP_CASES[value].label }));
  return (
    <div className="my-4 border border-metro-border bg-metro-card p-4">
      <Segmented label="A box with opacity below 1 whose…" value={pick} onChange={setPick} options={options} />
      <div aria-live="polite">
        <p className="mt-3 text-[14px] font-bold text-metro-text">{way}</p>
        <p className="mt-1 text-[13px] leading-relaxed text-metro-text-body">{cost}</p>
      </div>
    </div>
  );
}

const TOC = tocFromMarkdown(architectureRaw);

export default function Architecture() {
  const [showFull, setShowFull] = React.useState(false);
  return (
    <div>
      <PageHeader
        eyebrow="Project · Inside the engine"
        title="Architecture"
        lead="For people who change the package itself: which layer owns what, how a page becomes a picture, and where a new feature goes. The browser is the reference for every question about layout and paint."
        accent="#6B2C91"
      />

      <SectionHeader accent="#6B2C91" icon={<Layers size={16} strokeWidth={1.5} />}>Layers: who may depend on whom</SectionHeader>
      <P>
        One folder under <InlineCode>Runtime/</InlineCode> is one assembly and one namespace. Everything except Unity and Editor is plain C# without
        engine references, so the same code runs in the game, in the tests and in the command-line tool.
      </P>
      <div className="my-4 space-y-px border border-metro-border">
        {LAYERS.map((l) => (
          <div key={l.name} className="flex flex-wrap items-stretch gap-0 bg-metro-card">
            <span className="flex w-20 shrink-0 items-center px-3 py-2 font-mono text-[12px] font-bold text-white" style={{ background: l.color }}>{l.name}</span>
            <span className="flex w-52 shrink-0 items-center px-3 py-2 font-mono text-[11px] text-metro-text-secondary">uses {l.deps}</span>
            <span className="min-w-48 flex-1 px-3 py-2 text-[12px] leading-relaxed text-metro-text-body">{l.owns}</span>
          </div>
        ))}
      </div>

      <SectionHeader accent="#0078D7" icon={<Workflow size={16} strokeWidth={1.5} />}>From a page to a picture</SectionHeader>
      <CodeBlock language="text" code={`HTML → HtmlParser → Document ──┐
CSS  → CssParser → Stylesheet ─┴→ StyleEngine → ComputedStyle per element and pseudo-element
                                     → LayoutEngine → LayoutBox tree (CSS px) + top layer
                                        → PaintOrder → DisplayListBuilder → DisplayList (device px + batches)
                                           → Unity: layers, then a gamma RenderTexture → one canvas quad
                                           → Raster: PNG`} />
      <P>
        Layout works in CSS px, with the origin at the top left and y pointing down. Painting multiplies by the scale of the page
        (<DocLink to="layout">Layout</DocLink> has the formula). Colours are sRGB and not premultiplied up to the vertex, and they are blended in
        gamma space, as in a browser.
      </P>
      <DirtyDemo />
      <Procedure
        title="follow one frame"
        steps={[
          <><InlineCode>StyleEngine.Update</InlineCode> finds the matching rules, computes the styles that can have changed, writes running animations over them, and returns what has to follow.</>,
          <><InlineCode>LayoutEngine.Layout</InlineCode> reuses the boxes of elements whose content did not change, arranges the rest, and then runs its passes: relative offsets, positioned boxes, scroll extents, top layer.</>,
          <><InlineCode>PaintOrder</InlineCode> decides what is on top of what. Painting and hit testing share it, so a click always lands on what the player sees.</>,
          <><InlineCode>DisplayListBuilder.Build</InlineCode> writes vertices and batches. Unity draws only when <InlineCode>UiPage.Update</InlineCode> returned true, and uploads the mesh only when <InlineCode>DisplayList.Version</InlineCode> changed.</>,
        ]}
        verify="a hover colour does not run the layout, and a new number in a HUD lays out only its own element and the boxes around it."
      />

      <SectionHeader accent="#107C10" icon={<Grid3x3 size={16} strokeWidth={1.5} />}>Layout: one class per kind of container</SectionHeader>
      <P>
        <InlineCode>BoxLayout</InlineCode> knows everything about a box itself: edges, width, height, limits, aspect ratio. An{' '}
        <InlineCode>IFormattingContext</InlineCode> only arranges the children in a given size, and reaches them through{' '}
        <InlineCode>IBoxLayout</InlineCode> alone. There are four: <InlineCode>BlockFormatting</InlineCode>, <InlineCode>InlineFormatting</InlineCode>,{' '}
        <InlineCode>FlexFormatting</InlineCode> and <InlineCode>GridFormatting</InlineCode>. <InlineCode>FormattingContexts</InlineCode> picks one by{' '}
        <InlineCode>display</InlineCode>.
      </P>
      <P>The grid lives in <InlineCode>Layout/Grid</InlineCode> and runs in stages:</P>
      <DataTable
        head={['Stage', 'Decides']}
        rows={[
          ['WrittenTracks', 'How many tracks the CSS writes, with auto-fill and auto-fit worked out for the present size'],
          ['GridPlacement', 'The cells of each child: first those with both places, then those with a fixed line, then the rest in order'],
          ['GridTrackSizing, for columns', 'The widths, from the needs of the children (GridContributions) and the free space for fr'],
          ['GridTrackSizing, for rows', 'The heights. They come second, because the height of a text depends on its width'],
          ['GridItemPlacement', 'The place and size of each child in its area'],
          ['GridOutOfFlow', 'The area for absolutely positioned children, which take no cell'],
        ]}
      />
      <P>
        Rows with percentages in a grid without a height of its own are sized twice: such a percentage has a meaning only when the height of the
        content is known.
      </P>

      <SectionHeader accent="#D83B01" icon={<PanelTop size={16} strokeWidth={1.5} />}>The top layer: open lists above the page</SectionHeader>
      <P>
        The open list of a <InlineCode>&lt;select&gt;</InlineCode> must not be cut by a scrolling panel or fade with it. So its box is no child of any
        page box. <InlineCode>TopLayer</InlineCode> lays it out after the page and stores it with its anchor, the select, in{' '}
        <InlineCode>LayoutBox.TopLayer</InlineCode> of the root.
      </P>
      <P>
        Its place is decided later, in <InlineCode>PaintOrder</InlineCode>, because scrolling and transforms move the select without a new layout.{' '}
        <InlineCode>PopupPlacement</InlineCode> puts the list below the select, or above it when it does not fit below and there is more room above. It never leaves
        the page; a list that is too high gets lower and scrolls. It is painted last, with no clip, transform or opacity around it. If the select is
        not painted, neither is its list.
      </P>
      <P>
        The input side is separate: <InlineCode>SelectInput</InlineCode> opens the list, moves in it and chooses, and{' '}
        <InlineCode>Popup</InlineCode> closes what is open and gives the focus back, without knowing about selects. The copy that follows a drag does not use
        this layer; it is a clone in a <InlineCode>&lt;drag-image&gt;</InlineCode> element at the end of <InlineCode>&lt;html&gt;</InlineCode>.
      </P>

      <SectionHeader accent="#00A5A5" icon={<Blend size={16} strokeWidth={1.5} />}>Opacity groups</SectionHeader>
      <P>
        A box with an <InlineCode>opacity</InlineCode> below 1 fades with everything in it as one picture. The traversal marks its steps as an{' '}
        <InlineCode>OpacityGroup</InlineCode>. Its shapes are written as if they were opaque, and when the group ends,{' '}
        <InlineCode>GroupOpacity</InlineCode> looks at what was really drawn:
      </P>
      <OpacityGroupDemo />
      <P>
        A layer is a transparent texture as large as the page, 8 MB at 1920 × 1080. <InlineCode>LayerPacker</InlineCode> keeps a group at its own place
        when that is free and moves it to a free one otherwise. A group with more than 256 shapes always gets a layer, because comparing them all would cost
        more. In Unity the layers are temporary render textures; a page that is not redrawn holds none.
      </P>

      <SectionHeader accent="#6B2C91">Shapes, textures and clips</SectionHeader>
      <DataTable
        head={['Part', 'How it is drawn']}
        rows={[
          ['Backgrounds, borders, box shadows, letters', 'Quads that a shader fills. The seven kinds are in PaintMode'],
          ['Gradients and masks', 'Baked into a texture once. Moving them changes only texture coordinates'],
          ['Blurred text shadows', 'TextShadowBaker blurs the letters of one text fragment into a white mask. Its colour, opacity and place are not part of the cache key'],
          ['border-image', 'BorderImagePainter draws the nine slices as textured quads that share their edges exactly, so no seam shows'],
          ['overflow', 'Cuts the content and the children, not the border, shadow and outline of the box itself'],
          ['Clips inside each other', 'The innermost rounded clip goes to the shader. The outer ones cut the polygons on the CPU, as rectangles'],
          ['clip-path', 'Its triangles cut the polygons on the CPU, decoration included'],
        ]}
      />
      <Callout tone="orange" title="Two renderers, one result">
        <p>
          <InlineCode>Raster/PixelShader.cs</InlineCode> and <InlineCode>Unity/Resources/HtmlUi/HtmlUiCore.hlsl</InlineCode> implement the same functions.
          Change both or neither. <InlineCode>GpuMatchesRasterTests</InlineCode> compares them; it runs only in the Unity Test Runner.
        </p>
      </Callout>

      <SectionHeader accent="#107C10">Extending the engine</SectionHeader>
      <P>
        A new feature is an entry in an existing <strong className="text-metro-text">registry</strong>, a list that maps names to handlers. The layers read the
        result and never the name again.
      </P>
      <DataTable
        head={['To add', 'Touch']}
        rows={[
          ['A CSS property', 'One Longhand<T> or shorthand in Css/Properties, a field in ComputedStyle, then the layer that reads it'],
          ['A pseudo-class', 'One row in Css/Selectors/PseudoClasses.cs'],
          ['A layout mode', 'A Display value, one IFormattingContext, one entry in FormattingContexts. Grid is the example to follow'],
          ['A kind of image or gradient', 'A CssImage record, its parser, one baker or GradientSampler'],
          ['A transform function', 'One TransformFunction record and its line in the parser'],
          ['A paint effect', 'A PaintMode in PixelShader.cs, HtmlUiCore.hlsl and HtmlUi.shader'],
          ['A platform without files', 'Fill a MemoryResourceLoader, or write an IResourceLoader, and set it in HtmlUiView.Services'],
        ]}
      />
      <Procedure
        title="add a CSS property"
        steps={[
          <>Add the <InlineCode>Longhand&lt;T&gt;</InlineCode> with its syntax, initial value, description and example. The <DocLink to="css-reference">CSS reference</DocLink> is generated from them.</>,
          <>Add the field to <InlineCode>ComputedStyle</InlineCode> and set <InlineCode>Affects</InlineCode>: <InlineCode>Paint</InlineCode>, or <InlineCode>Layout</InlineCode> if a box can move.</>,
          <>Read the field in layout or paint. If a value works only in part, declare the limit, so that CSS014 names it.</>,
          <>Run <InlineCode>htmlui.ps1 reference</InlineCode>, then <InlineCode>Tools~/test.ps1</InlineCode>.</>,
        ]}
        verify="the property is in css-reference.md, a wrong value reports CSS011, and the tests pass."
      />
      <WrongRight
        pairs={[
          {
            title: 'Caches and skipped work',
            wrong: <>Comparing counts or sizes. Version 0.1.2 did this for the mesh, and a new hover colour, which changes no count, stayed invisible.</>,
            right: <>Compare the full content, or a version that every change raises. Test the second frame, with a change that keeps every cheap property.</>,
          },
          {
            title: 'Bad page content',
            wrong: <>An exception, or a value that is dropped without a trace.</>,
            right: <>A <InlineCode>Diagnostic</InlineCode> with file, line, column and a hint. The engine never throws because of a page.</>,
          },
        ]}
      />
      <P>
        Files stay under about 500 lines: the tools warn above 600 and fail above 1200. The tests also compare small pages with positions and colours
        that were recorded in a browser.
      </P>

      <div className="mb-4 mt-10 border-t border-metro-border pt-4">
        <P>The complete document has the public types of every layer, the shader functions and the tests.</P>
        <ToggleField label="show architecture.md" checked={showFull} onChange={setShowFull} />
      </div>
      {showFull && (
        <>
          <Toc headings={TOC} />
          <MarkdownDoc raw={architectureRaw} />
        </>
      )}
    </div>
  );
}
