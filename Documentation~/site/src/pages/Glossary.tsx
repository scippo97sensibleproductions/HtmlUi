import * as React from 'react';
import { Search } from 'lucide-react';
import { Input } from '@/components/ui/input';
import { InlineCode, PageHeader, P, SectionHeader, WrongRight, DocLink } from '@/components/docs';

interface Term { term: string; def: string; see?: string }

/** Every `see` names another term exactly: it becomes a button that searches for it. */
const GROUPS: { title: string; accent: string; terms: Term[] }[] = [
  {
    title: 'Pages and views', accent: '#0078D7', terms: [
      { term: 'Page', def: 'An HTML file with the CSS files it links. It is what you write, and what is loaded again when you save.', see: 'Screen' },
      { term: 'Screen', def: 'What the player sees when a page is shown.' },
      { term: 'View', def: 'The HtmlUiView component that shows one page. Several views can be visible at once; the higher SortingOrder is in front. All of them react to input unless InputEnabled is false.' },
      { term: 'Element', def: 'One part of a page, such as a button or a heading. C# finds it by id, CSS styles it by class.' },
      { term: 'Message', def: 'A note that HtmlUi writes when something in a page is wrong, also called a diagnostic: file, line, column, a code such as CSS010, and a hint. The check command, the Unity console and page.Diagnostics show the same ones.' },
      { term: 'Loaded', def: 'The event of a view after the first load, after every hot reload and after a change of Translation. The page is new each time, so connect all handlers inside it.', see: 'Hot reload' },
      { term: 'Hot reload', def: 'Saving a page file while the game runs loads the page again, in the Editor and in development builds.' },
      { term: 'Visible and enabled', def: 'Visible = false hides a page and keeps it loaded. enabled = false unloads it; enabling it again loads a new page and raises Loaded.' },
      { term: 'Runtime texture', def: 'A Texture, RenderTexture or video frame that C# registered with RegisterTexture. The page uses it as runtime:name.' },
      { term: 'Resource loader', def: 'Where pages are read from. The default reads the ui folder; MemoryResourceLoader (0.1.4) holds pages that are already in memory, for Android and the web.' },
    ],
  },
  {
    title: 'Layout', accent: '#107C10', terms: [
      { term: 'Design size', def: 'The size in CSS px in the viewport line of a page, 1920 × 1080 by default. You design for it; the engine scales the result.', see: 'Scale' },
      { term: 'Scale', def: 'min(device width / design width, device height / design height). Letters are drawn at their final size, so text stays sharp.' },
      { term: 'Containing block', def: 'The box from which an absolute element is measured: the nearest ancestor with a position or a transform, else the screen.' },
      { term: 'Track', def: 'A column or a row of a grid.', see: 'fr' },
      { term: 'fr', def: 'A share of the space that is left in a grid after fixed tracks and gaps. 2fr gets twice as much as 1fr.' },
      { term: 'Grid line', def: 'The edge between two tracks, counted from 1. -1 is the last line of the written tracks. grid-column: 2 / 4 reaches from line 2 to line 4.' },
      { term: 'Span', def: 'How many tracks a child of a grid covers: grid-column: span 2.' },
      { term: 'Stacking context', def: 'A box whose content stays together when it is decided what is on top. transform, opacity below 1, z-index and position: fixed make one.' },
      { term: 'Top layer', def: 'What lies above the whole page and is cut by nothing: the open list of a select.', see: 'Picker' },
    ],
  },
  {
    title: 'Look and motion', accent: '#6B2C91', terms: [
      { term: '9-slice frame', def: 'A picture cut into four corners, four sides and a middle, so that it frames a box of any size. In CSS: border-image.' },
      { term: 'Opacity group', def: 'A box with an opacity below 1 and everything in it. It fades as one picture.', see: 'Layer' },
      { term: 'Layer', def: 'A temporary texture as large as the page. An opacity group whose parts overlap is drawn into it first. There are at most four.' },
      { term: 'Paint-only change', def: 'A change that moves no box: transform, opacity, colours, shadows, background-position. It never runs the layout, so it is cheap to animate.', see: 'Dirty flags' },
      { term: 'User-agent stylesheet', def: 'The built-in default styles, close to those of a browser. They give buttons the grey look that you reset.' },
      { term: '--value', def: 'A CSS variable from 0 to 1 that the engine sets on sliders and <progress>. The fill (::before) and the thumb (::after) follow it.', see: 'RangeValue' },
    ],
  },
  {
    title: 'Input', accent: '#D83B01', terms: [
      { term: 'Focus', def: 'The element that gets keyboard and gamepad input. Arrows move it to the nearest control, Tab in the order of the page.' },
      { term: 'Edited field', def: 'The text field in which the player is typing, page.EditedField. Letters belong to it; ignore your own game keys while it is not null.' },
      { term: 'Modal', def: 'An open <dialog>. Everything behind it is blocked, and the focus stays inside.', see: 'data-cancel' },
      { term: 'data-cancel', def: 'Names the button that Escape or gamepad B clicks, on <body> or on a <dialog>.' },
      { term: 'command, commandfor', def: 'Attributes of a button that open or close a dialog without C#.' },
      { term: 'Picker', def: 'The open list of a <select>. CSS reaches it with ::picker(select).', see: 'Top layer' },
      { term: 'Draggable', def: 'An element with draggable="true". The mouse drags it; G or gamepad X picks it up.', see: 'Place' },
      { term: 'Place', def: 'In a drag, an element that can take the drop: it accepts by calling PreventDefault() in dragover. The arrow keys go from place to place when it can have the focus.' },
      { term: 'Drag image', def: 'The copy of a draggable that follows the pointer. CSS reaches it with :drag-image; the original matches :dragging.' },
    ],
  },
  {
    title: 'C# and data', accent: '#00A5A5', terms: [
      { term: 'Template', def: 'A <template> element that holds one row of a list. It is never shown itself; C# makes copies. Find the parts of a copy by class.', see: 'List' },
      { term: 'List', def: 'What page.AddList returns. Update compares your items with the rows and adds, removes, moves and fills them.', see: 'Key' },
      { term: 'Key', def: 'What tells the items of a list apart, such as an id. The row of a key stays the same element, so it keeps its focus and its text.' },
      { term: 'Virtual list', def: 'A list that builds only the rows near the visible part, made with page.AddVirtualList. For hundreds or thousands of rows of the same height.' },
      { term: 'RangeValue', def: 'Reads a slider or progress bar in C#: Fraction from 0 to 1, Value from min to max.' },
      { term: 'TextContent and InnerHtml', def: 'TextContent sets plain text and is safe for names that players typed. InnerHtml reads its text as HTML; never give it text from players.' },
    ],
  },
  {
    title: 'Inside the engine', accent: '#6B2C91', terms: [
      { term: 'Dirty flags', def: 'Document.Dirty: which stages have to run again. Paint, Layout, Style or Structure. A page that does not change runs none.' },
      { term: 'Formatting context', def: 'The class that arranges the children of a box: block, inline, flex or grid.' },
      { term: 'Display list', def: 'The result of painting: triangles and batches in device px. Its Version says whether Unity has to upload them again.' },
      { term: 'Baked texture', def: 'A gradient, a mask or a blurred text shadow that was painted into a texture once and is used again.' },
      { term: 'Glyph atlas', def: 'Textures that hold the letters in the sizes in use.' },
      { term: 'Registry', def: 'One list that maps names to handlers, for example all CSS properties. New features are added there.' },
      { term: 'Conformance page', def: 'A small page whose positions and colours were recorded in a browser. The tests compare the engine with it.' },
    ],
  },
];

const TOTAL = GROUPS.reduce((n, g) => n + g.terms.length, 0);

export default function Glossary() {
  const [q, setQ] = React.useState('');
  const input = React.useRef<HTMLInputElement>(null);
  const needle = q.trim().toLowerCase();
  const groups = GROUPS
    .map((g) => ({ ...g, terms: g.terms.filter((t) => !needle || `${t.term} ${t.def}`.toLowerCase().includes(needle)) }))
    .filter((g) => g.terms.length > 0);
  const shown = groups.reduce((n, g) => n + g.terms.length, 0);

  const follow = (term: string) => {
    setQ(term);
    input.current?.focus();
  };

  return (
    <div>
      <PageHeader
        eyebrow="Reference · Vocabulary"
        title="Glossary"
        lead="One meaning for each word. All pages of this documentation use the words this way."
        accent="#00A5A5"
      />
      <label htmlFor="glossary-filter" className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Find a term</label>
      <div className="relative mb-2 max-w-sm">
        <Input ref={input} id="glossary-filter" value={q} onChange={(e) => setQ(e.target.value)} placeholder="For example track, focus, layer" />
        <Search size={16} strokeWidth={1.5} className="pointer-events-none absolute bottom-2.5 right-3 text-metro-text-disabled" />
      </div>
      <p className="mb-3 font-mono text-[11px] text-metro-text-secondary" aria-live="polite">{shown} of {TOTAL} terms</p>

      {groups.map((g) => (
        <section key={g.title}>
          <SectionHeader accent={g.accent} className="mt-8">{g.title}</SectionHeader>
          <dl className="grid gap-px border border-metro-border bg-metro-border">
            {g.terms.map((t) => (
              <div key={t.term} className="grid gap-1 bg-metro-card px-4 py-3 sm:grid-cols-[180px_1fr] sm:gap-4">
                <dt className="text-[13px] font-bold text-metro-text">{t.term}</dt>
                <dd className="text-[13px] leading-relaxed text-metro-text-body">
                  {t.def}
                  {t.see && (
                    <> See <button type="button" onClick={() => follow(t.see!)} className="text-metro-link underline underline-offset-4">{t.see}</button>.</>
                  )}
                </dd>
              </div>
            ))}
          </dl>
        </section>
      ))}
      {shown === 0 && <p className="border border-metro-border bg-metro-card px-4 py-6 font-mono text-[12px] text-metro-text-secondary">No term contains “{q}”.</p>}

      <SectionHeader accent="#E81123">Words that are easy to mix up</SectionHeader>
      <WrongRight
        wrongLabel="Mixed up"
        rightLabel="Kept apart"
        pairs={[
          {
            title: 'Hide and unload',
            wrong: <><InlineCode>view.enabled = false</InlineCode> to close a menu. The page is gone, and opening it again loads a new one.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> hides it. For a page that stays visible but does not react, use <InlineCode>InputEnabled = false</InlineCode>.</>,
          },
          {
            title: 'auto-fill and auto-fit',
            wrong: <>Expecting two items to fill a wide row with <InlineCode>auto-fill</InlineCode>. It keeps room for the columns that are empty.</>,
            right: <><InlineCode>auto-fit</InlineCode> closes the empty columns. Try both on the <DocLink to="layout">Layout</DocLink> page.</>,
          },
        ]}
      />
      <P>
        New here? <DocLink to="concepts">How HtmlUi works</DocLink> introduces the first of these words one by one.
      </P>
    </div>
  );
}
