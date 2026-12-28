import * as React from 'react';
import { Search } from 'lucide-react';
import { Input } from '@/components/ui/input';
import { InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';

interface Term { term: string; def: string; see?: string }

const TERMS: Term[] = [
  { term: 'Page', def: 'An HTML file (plus any CSS files it links). The unit you author and the unit that hot-reloads.', see: 'Screen' },
  { term: 'Screen', def: 'What the player sees when a page is shown. Several views (screens) can be visible at once; SortingOrder decides the front one.' },
  { term: 'Element', def: 'One part of a page — a button, heading, field. Addressed from C# by id, styled by class, never styled by id.' },
  { term: 'Message (diagnostic)', def: 'A coded note HtmlUi writes when something is wrong: file, line, column, code such as CSS010, and a hint. Unity’s console carries them too.' },
  { term: 'Design size', def: 'The CSS-pixel size in the viewport meta tag (default 1920×1080). You design at this size; the engine scales it.', see: 'Scale' },
  { term: 'Scale', def: 'min(deviceW/designW, deviceH/designH). Paint multiplies by it; glyphs rasterise at device size, so text stays sharp.' },
  { term: 'Dirty (Document.Dirty)', def: 'Which pipeline stages must re-run: Paint (colour), Layout (boxes move), Style/Structure (cascade/layout again). A static page costs one quad.' },
  { term: 'Focus', def: 'The element keyboard/gamepad input goes to. Styled with :focus; moved by arrows (nearest control), Tab (document order), autofocus, data-nav-* hints.' },
  { term: 'Edited field', def: 'The text field currently being edited (page.EditedField). Keys belong to it — guard your own game keys while it is non-null.' },
  { term: 'Modal scope', def: 'An open <dialog>’s region: input behind it is blocked, focus stays inside, Escape/B clicks its data-cancel button.' },
  { term: 'Runtime texture', def: 'A Texture, RenderTexture or video frame registered from C# and referenced in a page as runtime:name. The only non-file image source.', see: 'RegisterTexture' },
  { term: 'RegisterTexture', def: 'view.RegisterTexture(name, texture, everyFrame) — after this, <img src="runtime:name"> and background-image: url(runtime:name) work.' },
  { term: 'Hot reload', def: 'Saving a page file while the game runs reloads it in the Editor (and development builds). Loaded fires again — reconnect handlers there.' },
  { term: 'Loaded', def: 'HtmlUiView.Loaded event: after first load and after every reload/Translation change. The page is new each time, so wire everything inside it.' },
  { term: '--value', def: 'CSS variable the engine sets on range inputs and <progress> (0–1). Drives ::before fill width and ::after thumb position.', see: 'RangeValue' },
  { term: 'RangeValue', def: 'C# reader for slider/progress position: .Fraction (0–1) for previews, .Value (min–max) for commits.' },
  { term: 'Template', def: 'A <template> holding one row of a C#-filled list. page.AddFromTemplate(templateId, parent) clones it; find parts by class.' },
  { term: 'TextContent vs InnerHtml', def: 'TextContent sets plain text (safe for player text). InnerHtml parses markup — never feed it player-supplied strings.' },
  { term: 'User-agent stylesheet', def: 'Browser-like default styles baked into the engine (Css/Cascade/UserAgentStylesheet.cs) — including the button chrome you reset, and slider ::before/::after drawing.' },
  { term: 'Display list', def: 'Device-pixel vertices + batches produced by paint. Version (not vertex count) decides mesh re-upload since 0.1.3.' },
  { term: 'Glyph atlas', def: 'Cached rasterised glyphs on 2048px pages. Glyphs draw at final device size; full pages refuse once instead of re-rasterising.' },
  { term: 'Baked texture', def: 'A gradient/mask rasterised to a texture at device size (or one repeating tile). Moving a background changes UVs only — it never rebakes. Cache: 16 MB/page (0.1.3).' },
  { term: 'Registry', def: 'The engine’s extension pattern: one named list mapping names to handlers (properties, pseudo-classes, paint modes). New features register; they do not scatter switches.' },
  { term: 'Conformance capture', def: 'Browser-captured positions/colours for 66 small pages that the test suite compares the engine against (plus every guide example).' },
  { term: 'CLI preview flags', def: '--show / --class / --open / --check render states C# would create (unhide, class, open dialog, check a box) without running Unity.', see: 'Diagnostics & CLI' },
  { term: 'Loaded (HtmlUiView.Loaded)', def: 'Fires after the first load and after every hot reload and Translation change. The page is new each time, so connect every handler inside it — wiring in Awake alone dies on the first save.', see: 'Hot reload' },
  { term: 'data-cancel', def: 'On <body> or a <dialog>: names the button Escape / gamepad B clicks. Its OnClick runs too; cancel on the dialog is cancelable with PreventDefault().', see: 'Modal scope' },
  { term: 'commandfor / command', def: 'show-modal / close a dialog from its buttons with no C# at all. Commands run through ElementCommands before/after your handlers.', see: 'Modal scope' },
  { term: 'Paint-only property', def: 'Transform, opacity, colour, background-position: animating them never re-runs layout (background moves UVs, never rebakes). Width/height/margin/left do — layout every frame.', see: 'Dirty (Document.Dirty)' },
  { term: 'Containing block', def: 'The box an absolutely positioned element anchors to: the nearest positioned ancestor (relative/absolute/fixed, or a transform). No positioned ancestor → the viewport.', see: 'Scale' },
  { term: 'EditedField (page.EditedField)', def: 'Non-null while a text field is being edited. Letters and left/right belong to the field; guard your own game keys with page.EditedField == null.', see: 'Focus' },
  { term: 'DiagnosticBag / Diagnostics', def: 'The collected messages a page produced (page.Diagnostics.Items), each with severity, code, file, line, column and hint. check prints the same list.', see: 'Message (diagnostic)' },
  { term: 'Visible vs enabled (view)', def: 'Visible = false hides but keeps the page loaded; enabled = false unloads it (re-enabling reloads and re-raises Loaded). InputEnabled = false leaves a view visible but inert.', see: 'Screen' },
  { term: 'SortingOrder', def: 'Higher draws in front when several views are visible. All visible views receive input unless InputEnabled = false.', see: 'Screen' },
];

export default function Glossary() {
  const [q, setQ] = React.useState('');
  const needle = q.trim().toLowerCase();
  const rows = TERMS.filter((t) => !needle || `${t.term} ${t.def}`.toLowerCase().includes(needle));
  return (
    <div>
      <PageHeader
        eyebrow="Reference · Vocabulary"
        title="Glossary"
        lead="Each term below has one meaning. The docs use that meaning on every page and do not substitute synonyms for the same concept."
        accent="#00A5A5"
      />
      <div className="relative my-4 max-w-sm">
        <Input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Filter terms — try focus, scale, runtime…" />
        <Search size={16} strokeWidth={1.5} className="pointer-events-none absolute bottom-2.5 right-3 text-metro-text-disabled" />
      </div>
      <p className="mb-3 font-mono text-[11px] text-metro-text-secondary">{rows.length} of {TERMS.length} terms</p>
      <div className="grid gap-px border border-metro-border bg-metro-border">
        {rows.map((t) => (
          <div key={t.term} className="grid gap-1 bg-metro-card px-4 py-3 sm:grid-cols-[220px_1fr] sm:gap-4">
            <p className="text-[13px] font-bold text-metro-text">{t.term}{t.see && <span className="ml-2 font-mono text-[10px] font-normal uppercase text-metro-text-secondary">→ {t.see}</span>}</p>
            <p className="text-[13px] leading-relaxed text-metro-text-body">{t.def}</p>
          </div>
        ))}
        {rows.length === 0 && <p className="bg-metro-card px-4 py-6 font-mono text-[12px] text-metro-text-secondary">No term matches “{q}”. Try the word as written in a message, e.g. “dirty”.</p>}
      </div>
      <WrongRight
        pairs={[
          {
            title: 'Page vs screen',
            wrong: <>Using them interchangeably — “the screen” reloads, “the page” is drawn. One is a file, the other is what the player sees.</>,
            right: <><strong className="text-metro-text">Page = file</strong> (authors, hot-reloads). <strong className="text-metro-text">Screen = what the player sees</strong> when a view shows that page.</>,
          },
          {
            title: 'Hide vs unload',
            wrong: <><InlineCode>view.enabled = false</InlineCode> to “close” a menu — unloads the page; re-enabling reloads and re-raises <InlineCode>Loaded</InlineCode>.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> — off screen but still loaded. <InlineCode>InputEnabled = false</InlineCode> for visible-but-inert.</>,
          },
          {
            title: 'Loaded vs Awake',
            wrong: <>Wiring handlers once in <InlineCode>Awake</InlineCode> — they point at a dead page after the first save (guide §10).</>,
            right: <>Wire everything inside <InlineCode>Loaded</InlineCode>: after first load, every reload, every <InlineCode>Translation</InlineCode> change.</>,
          },
        ]}
      />

      <SectionHeader accent="#00A5A5">Use a term correctly — the 30-second check</SectionHeader>
      <Procedure
        title="pin a drifting word"
        steps={[
          <>Search the word above. Read its one meaning — the docs do not substitute synonyms for the same concept.</>,
          <>Follow its <InlineCode>→ see</InlineCode> pointer if the sentence still feels loose (Page → Screen, Scale → Design size, RangeValue → --value).</>,
          <>Restate your sentence with the pinned term. If it now reads wrong, you meant the neighbouring term — that is the drift this page exists to catch.</>,
        ]}
        verify="you can use page/screen/element/message, hide/unload, and Loaded/Awake in one sentence each without notes. Where guide.md or architecture.md uses a word differently, their meaning wins — report conflicts via the feedback strip."
      />
      <P>
        These definitions come from <InlineCode>architecture.md</InlineCode> and <InlineCode>guide.md</InlineCode>. Where those documents use a
        word differently, their meaning wins. Tell us about any conflict through the feedback strip at the bottom of any page.
        New to the model? Start at <DocLink to="concepts">How HtmlUi works</DocLink>, then <DocLink to="layout">Layout</DocLink>.
      </P>
    </div>
  );
}
