import * as React from 'react';
import { Layers, Workflow } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { Playground, Segmented, ToggleField } from '@/components/playground';
import { Toc, tocFromMarkdown, MarkdownDoc } from '@/components/markdown';
import architectureRaw from '@/content/architecture.md?raw';

const LAYERS: { name: string; deps: string; owns: string; color: string }[] = [
  { name: 'Dom', deps: 'nothing', owns: 'Nodes, attributes, events, HTML parser, diagnostics', color: '#E81123' },
  { name: 'Css', deps: 'Dom', owns: 'Tokenizer, stylesheet parser, selectors, property registry, cascade, computed style, animations', color: '#D83B01' },
  { name: 'Text', deps: 'nothing', owns: 'TrueType reading, shaping, glyph rasterising, glyph atlas', color: '#00A5A5' },
  { name: 'Layout', deps: 'Dom · Css · Text', owns: 'Box tree; block, inline, flex, positioned layout', color: '#6B2C91' },
  { name: 'Paint', deps: 'Dom · Css · Text · Layout', owns: 'Display list; gradients and masks baked to textures', color: '#107C10' },
  { name: 'Engine', deps: 'all above', owns: 'UiPage: loading, invalidation, input, focus, scrolling, hit testing', color: '#0078D7' },
  { name: 'Raster', deps: 'Css · Paint · Text', owns: 'Software renderer (tests + CLI PNG only — never shipped)', color: '#FFB900' },
  { name: 'Unity', deps: 'all but Raster', owns: 'Render texture, meshes, shader, canvas quad, Input System bridge, hot reload', color: '#333333' },
  { name: 'Editor', deps: 'Unity', owns: 'Menu items', color: '#666666' },
];

function ScaleCalc() {
  const [w, setW] = React.useState('1920');
  const [h, setH] = React.useState('1080');
  const dw = Math.max(1, Number(w) || 1);
  const dh = Math.max(1, Number(h) || 1);
  const scale = Math.min(dw / 1920, dh / 1080);
  const lw = Math.round(dw / scale);
  const lh = Math.round(dh / scale);
  return (
    <Playground
      title="Scale formula — type a device size"
      code={`scale = min(deviceW / 1920, deviceH / 1080)\n      = min(${dw}/1920, ${dh}/1080) = ${scale.toFixed(4)}\nlayout viewport = (${lw}, ${lh}) CSS px`}
      controls={
        <>
          {([['device width', w, setW], ['device height', h, setH]] as const).map(([label, val, set]) => (
            <label key={label} className="block">
              <span className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">{label}</span>
              <input value={val} onChange={(e) => set(e.target.value)} inputMode="numeric" className="h-8 w-28 border border-metro-input-border bg-metro-input-bg px-2 font-mono text-[12px] text-metro-text focus:border-[#0078D7] focus:outline-none" />
            </label>
          ))}
        </>
      }
    >
      <div className="relative mx-auto w-full border border-[#444]" style={{ aspectRatio: `${dw}/${dh}`, maxHeight: 240 }}>
        <div className="absolute inset-3 flex items-center justify-center border border-dashed border-[#0078D7] bg-[#0078D7]/15 px-3 text-center font-mono text-[11px] text-metro-text">
          design 1920 × 1080 at scale {scale.toFixed(3)} — layout viewport {lw} × {lh}
        </div>
      </div>
      <p className="mt-3 font-mono text-[11px] text-metro-text-secondary">Paint multiplies by scale and glyphs rasterise at final device size — text is always sharp. Colours are sRGB, not premultiplied, up to the vertex; blending happens in gamma space.</p>
    </Playground>
  );
}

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
    None: 'Nothing changed — the static page costs one textured quad, and no work runs.',
    Paint: 'Colour/transform/opacity/background change: paint only. No layout. (0.1.3: DisplayList.Version, not vertex counts, decides the mesh upload.)',
    Layout: 'A box can move: layout + paint. Style is kept.',
    Style: 'A style input changed: cascade re-runs, then layout + paint as needed.',
    Structure: 'DOM tree changed: everything runs.',
  };
  return (
    <Playground
      title="Dirty flags — what re-runs per change"
      code={`Document.Dirty decides how much of the pipeline runs.\nStructure | Style → everything · Layout → layout+paint · Paint → paint only`}
      controls={<Segmented label="Document.Dirty" value={flag} onChange={setFlag} options={['None', 'Paint', 'Layout', 'Style', 'Structure'] as const} />}
    >
      <div className="flex flex-wrap items-center gap-2">
        {['StyleEngine', 'LayoutEngine', 'DisplayListBuilder', 'Unity quad upload'].map((s, i) => {
          const active = runs[flag].some((r) => r.startsWith(s.slice(0, 6))) || (s.startsWith('Unity') && flag !== 'None');
          return (
            <React.Fragment key={s}>
              {i > 0 && <span className="text-metro-text-disabled">→</span>}
              <span className={`px-3 py-2 font-mono text-[11px] font-bold uppercase ${active ? 'bg-[#0078D7] text-white' : 'bg-[#333333] text-metro-text-disabled'}`}>{s}</span>
            </React.Fragment>
          );
        })}
      </div>
      <p className="mt-3 text-[13px] leading-relaxed text-metro-text-secondary">{labels[flag]}</p>
    </Playground>
  );
}

const TOC = tocFromMarkdown(architectureRaw);

export default function Architecture() {
  const toc = TOC;
  const [showFull, setShowFull] = React.useState(true);
  return (
    <div>
      <PageHeader
        eyebrow="Project · Inside the engine"
        title="Architecture"
        lead="HtmlUi is plain C# in layers. Each layer owns one job, and the engine reports every unsupported input as a diagnostic. For layout and paint questions, match the browser: a page must look the same in a browser and in Unity."
        accent="#6B2C91"
      />

      <SectionHeader accent="#6B2C91" icon={<Layers size={16} strokeWidth={1.5} />}>Layers: who may depend on whom</SectionHeader>
      <P>One folder is one assembly and one namespace (<InlineCode>HtmlUi.&lt;Layer&gt;</InlineCode>). Everything except Unity and Editor compiles with <InlineCode>noEngineReferences</InlineCode>. The same code runs in Unity, in tests and in the command-line tool.</P>
      <div className="my-4 space-y-px border border-metro-border">
        {LAYERS.map((l) => (
          <div key={l.name} className="flex flex-wrap items-stretch gap-0 bg-metro-card">
            <span className="flex w-28 shrink-0 items-center px-3 py-2 font-mono text-[12px] font-bold text-white" style={{ background: l.color }}>{l.name}</span>
            <span className="flex w-48 shrink-0 items-center px-3 py-2 font-mono text-[11px] text-metro-text-secondary">← {l.deps}</span>
            <span className="min-w-48 flex-1 px-3 py-2 text-[12px] leading-relaxed text-metro-text-body">{l.owns}</span>
          </div>
        ))}
      </div>
      <P>
        Add new features through <strong className="text-metro-text">registries</strong>, which map names to handlers in one list. Do not spread
        switch statements across layers. Keep files under about 500 lines. The Tools projects warn above 600 lines and error above 1200.
        Types say when data may be missing, because every file opts into <InlineCode>#nullable enable</InlineCode>. The engine reports
        partially applied values as CSS014 instead of dropping them silently.
      </P>

      <SectionHeader accent="#0078D7" icon={<Workflow size={16} strokeWidth={1.5} />}>Frame pipeline</SectionHeader>
      <CodeBlock language="text" code={`HTML → HtmlParser → Document ──┐
CSS  → CssParser → Stylesheet ─┴→ StyleEngine → ComputedStyle per element/pseudo
                                     → LayoutEngine → LayoutBox tree (CSS px)
                                        → DisplayListBuilder → DisplayList (device px + batches)
                                           → Unity: CommandBuffer → gamma RenderTexture → one canvas quad
                                           → Raster: PNG`} />
      <DirtyDemo />
      <P>
        Change the shading model in both implementations or in neither. <InlineCode>Raster/PixelShader.cs</InlineCode> and{' '}
        <InlineCode>Unity/Resources/HtmlUi/HtmlUiCore.hlsl</InlineCode> implement the same functions for six paint modes. Quads inflate by
        1 device px, and shadows by 3σ, so the edge ramp has room. Transforms apply to vertices on the CPU. The innermost rounded clip goes
        to the shader. Outer clips cut polygons on the CPU. <InlineCode>opacity</InlineCode> multiplies into descendants. HtmlUi has no
        offscreen group, which differs from browsers. The architecture document records this as a known difference.
      </P>

      <SectionHeader accent="#00A5A5">Units, coordinates, scale</SectionHeader>
      <ScaleCalc />
      <DataTable
        head={['Fact', 'Value']}
        rows={[
          ['Axes', 'y down, origin top-left — everywhere in the core'],
          ['Layout unit', 'CSS px, scaled by min(deviceW/width, deviceH/height); no letterboxing'],
          ['Paint', 'coordinates × scale; glyphs at final device size (always sharp)'],
          ['Colours', 'sRGB floats 0..1, not premultiplied, up to the vertex; gamma-space blending'],
          ['Static page cost', 'one textured quad; no per-frame allocation when nothing changed'],
        ]}
      />

      <SectionHeader accent="#D83B01">The 0.1.2 lesson: test the second frame</SectionHeader>
      <Callout tone="orange" title="Key caches on content or version, not counts">
        <p>
          Version 0.1.2 skipped mesh uploads when vertex, index and batch counts matched. A hover colour change keeps those counts, so the
          screen kept the old picture. Version 0.1.3 fixes this by keying the upload on <InlineCode>DisplayList.Version</InlineCode>. The
          clip-path cache that shared shapes between same-sized polygons was removed for the same reason. For every cache you add, compare
          the full content or a version that every change raises. Test the second frame. Also test that the skip itself does no work.
        </p>
      </Callout>

      <SectionHeader accent="#107C10">Extending the engine</SectionHeader>
      <DataTable
        head={['To add…', 'Touch']}
        rows={[
          ['CSS property', 'one Longhand<T> (or ShorthandHandler) in Css/Properties/, a ComputedStyle field, then the reading layer'],
          ['Pseudo-class', 'Css/Selectors/PseudoClasses.cs registry'],
          ['Layout mode (grid)', 'a Display value + one IFormattingContext'],
          ['Image / gradient kind', 'a CssImage record, its parser, one baker (GradientSampler.For line)'],
          ['Transform function', 'one TransformFunction record + its parser line'],
          ['Paint effect', 'a PaintMode in PixelShader.cs AND HtmlUiCore.hlsl + HtmlUi.shader'],
          ['Platform without files', 'one IResourceLoader in HtmlUiView.Services'],
        ]}
      />
      <WrongRight
        pairs={[
          {
            title: 'Where a feature lives',
            wrong: <>A <InlineCode>switch</InlineCode> on the property name in Css, again in Layout, again in Paint — three places to disagree.</>,
            right: <>One registry entry (<InlineCode>PropertyRegistry</InlineCode>) plus one <InlineCode>ComputedStyle</InlineCode> field. Layers read the field; they never re-parse the name.</>,
          },
          {
            title: 'Keying a cache or a skip',
            wrong: <>Keying on vertex/index/batch counts (the 0.1.2 bug: same counts, stale picture) or on sizes and first elements.</>,
            right: <>Key on full content or a version every change raises (<InlineCode>DisplayList.Version</InlineCode>). Test the second frame, and test that the skip itself does no work.</>,
          },
          {
            title: 'Failing without a message',
            wrong: <>Catching a parse failure and continuing silently, or dropping a partially applied value with no trace.</>,
            right: <>A <InlineCode>Diagnostic</InlineCode> with file, line, column and a “did you mean” hint; partial values are CSS014 naming the missing part. The engine never throws on page content.</>,
          },
        ]}
      />
      <Procedure
        title="add a CSS property, end to end"
        steps={[
          <>Add one <InlineCode>Longhand&lt;T&gt;</InlineCode> (or a <InlineCode>ShorthandHandler</InlineCode>) in <InlineCode>Css/Properties/</InlineCode>. Declare syntax, initial value, inherited and animatable flags — these generate <InlineCode>css-reference.md</InlineCode>, so reference and engine cannot disagree.</>,
          <>Add the field to <InlineCode>ComputedStyle</InlineCode> and mark which <InlineCode>DirtyFlags</InlineCode> a change returns (<InlineCode>Paint</InlineCode> for colour/transform/opacity/background; <InlineCode>Layout</InlineCode> for anything that can move a box).</>,
          <>Wire the reading layer to the field. Unknown values report CSS011 listing what fits; partial values report CSS014 naming the missing part.</>,
          <>Run <InlineCode>htmlui.ps1 reference</InlineCode> to regenerate the reference (change the definition, never the generated file), then <InlineCode>Tools~/test.ps1</InlineCode> and <InlineCode>check</InlineCode> on a page using it.</>,
        ]}
        verify="the property appears in the generated reference with syntax and example; check is silent on a correct page and coded (CSS010/CSS011/CSS014) on a wrong one; tests green — including a second-frame test if a cache is touched."
      />
      <Procedure
        title="trace one frame"
        steps={[
          <><InlineCode>HtmlParser.Parse</InlineCode> builds the <InlineCode>Document</InlineCode>; <InlineCode>CssParser.Parse</InlineCode> builds the <InlineCode>Stylesheet</InlineCode>. Both collect diagnostics instead of failing.</>,
          <><InlineCode>StyleEngine.Update(document, time)</InlineCode> runs the cascade (RuleIndex → CascadedValues → StyleResolver) and returns the dirty flags to redo. Style slots skip recomputation when their context is unchanged; animations overlay without touching slots.</>,
          <><InlineCode>LayoutEngine.Layout</InlineCode> builds boxes, then the post-flow passes (relative offsets, positioned top-down, scroll extents bottom-up).</>,
          <><InlineCode>DisplayListBuilder.Build</InlineCode> emits batches; Unity uploads only when <InlineCode>Update</InlineCode> returned true and <InlineCode>DisplayList.Version</InlineCode> changed.</>,
        ]}
        verify="a colour-only hover repaints with no layout; a text change lays out only its ancestors; a viewport change does not recompile rules. Document.Dirty is the receipt for each claim."
      />

      <div className="mb-4 flex items-center gap-3">
        <Badge variant="purple">extend through registries</Badge>
        <ToggleField label="show full architecture.md below" checked={showFull} onChange={setShowFull} />
      </div>
      {showFull && (
        <>
          <Toc headings={toc} />
          <MarkdownDoc raw={architectureRaw} />
        </>
      )}
    </div>
  );
}
