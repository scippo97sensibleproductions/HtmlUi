import * as React from 'react';
import { ArrowRight, Braces, Eye, FileCode2, MonitorPlay, Wrench } from 'lucide-react';
import { CodeBlock, DataTable, InlineCode, P, PageHeader, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Segmented, Tranchenote } from '@/components/playground';

/* One idea per section. Details live on the pages this one links to. */

function Swimlanes() {
  const lanes = [
    { who: 'You write', color: '#0078D7', boxes: ['HTML — what is on screen', 'CSS — how it looks & moves'] },
    { who: 'C# writes', color: '#107C10', boxes: ['OnClick / AddEventListener', 'TextContent, classes, attributes'] },
    { who: 'Engine does', color: '#6B2C91', boxes: ['Parse → cascade → layout → paint', 'Input, focus, scrolling, dragging'] },
    { who: 'Player sees', color: '#D83B01', boxes: ['One textured quad', 'Same page in a browser'] },
  ];
  return (
    <div className="my-4 border border-metro-border">
      {lanes.map((lane, i) => (
        <div key={lane.who} className="flex flex-wrap items-stretch border-b border-metro-border-subtle bg-metro-card last:border-0">
          <span className="flex w-32 shrink-0 items-center px-3 py-3 text-[11px] font-bold uppercase tracking-wider text-white" style={{ background: lane.color }}>{lane.who}</span>
          <span className="flex flex-1 flex-wrap items-center gap-2 px-3 py-2">
            {lane.boxes.map((b, j) => (
              <span key={b} className="flex items-center gap-2">
                {j > 0 && <ArrowRight size={14} strokeWidth={1.5} className="text-metro-text-disabled" />}
                <span className="bg-metro-surface px-2.5 py-1.5 font-mono text-[11.5px] text-metro-text">{b}</span>
              </span>
            ))}
          </span>
          {i < lanes.length - 1 && <span className="flex items-center pr-2 text-metro-text-disabled"><ArrowRight size={14} strokeWidth={1.5} className="rotate-90" /></span>}
        </div>
      ))}
    </div>
  );
}

function AnnotatedPage() {
  return (
    <div className="my-4 grid items-start gap-4 sm:grid-cols-2">
      <div className="border border-metro-border bg-metro-card p-4">
        <p className="mb-3 flex items-center gap-2"><Tranchenote color="#0078D7">the page (file)</Tranchenote><span className="font-mono text-[11px] text-metro-text-secondary">pause.html</span></p>
        <pre className="whitespace-pre-wrap font-mono text-[11.5px] leading-relaxed text-metro-text-body [overflow-wrap:anywhere]">{`<!doctype html>
<html><head><style>
  button:focus { background: #ffb000; }
</style></head>
<body data-cancel="resume">
  <h1>Paused</h1>
  <button id="resume" autofocus>Resume</button>
</body></html>`}</pre>
      </div>
      <div className="border border-metro-border bg-metro-card p-4">
        <p className="mb-3 flex items-center gap-2"><Tranchenote color="#107C10">the screen (what the player sees)</Tranchenote></p>
        <div className="flex h-40 flex-col items-center justify-center gap-3 bg-[#112] p-4">
          <span className="text-2xl font-bold text-white">Paused</span>
          <span className="bg-[#FFB000] px-8 py-2.5 font-bold text-black">Resume</span>
          <span className="font-mono text-[10px] text-white/60">element focused — state lives in attributes</span>
        </div>
        <p className="mt-3 text-[12.5px] leading-relaxed text-metro-text-secondary">
          One file becomes one screen. An <strong className="text-metro-text">element</strong> is one part of it, such as the button above. C# reaches
          that button by <InlineCode>id="resume"</InlineCode>. CSS controls its appearance by tag and by the <InlineCode>:focus</InlineCode> rule. A{' '}
          <strong className="text-metro-text">message</strong> (diagnostic) is what HtmlUi writes when something in the file is wrong.
        </p>
      </div>
    </div>
  );
}

const QUIZ = [
  { q: '“The focused button turns amber.” Who does it?', a: 'CSS: the :focus rule paints it.', why: 'The look belongs to CSS. If C# has to react, for example with a sound, it listens to FocusChanged.' },
  { q: '“Clicking Resume hides the menu.” Who does it?', a: 'C#: page.Get("resume").OnClick(...) sets view.Visible = false.', why: 'What happens belongs to C#. HTML only gives the button its id.' },
  { q: '“The menu is centred without letterboxing on an ultrawide.” Who does it?', a: 'The engine: it scales the design size, and the extra width becomes layout space.', why: 'You design once at 1920×1080 px.' },
  { q: '“colr is reported, with a hint to color.” Who does it?', a: 'The engine: CSS010 with file, line, column and the nearest property.', why: 'Nothing is ignored without a message.' },
] as const;

function LaneQuiz() {
  const [picked, setPicked] = React.useState<number | null>(null);
  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      <div className="border-b border-metro-border-subtle bg-metro-surface px-4 py-2">
        <span className="text-[11px] font-bold uppercase tracking-wider text-metro-text">Try it: who does this?</span>
      </div>
      <div className="px-4 py-3">
        {QUIZ.map((item, i) => (
          <div key={i} className="border-b border-metro-border-subtle py-2.5 last:border-b-0">
            <button type="button" onClick={() => setPicked(picked === i ? null : i)} aria-expanded={picked === i}
              className="flex w-full items-center gap-2 text-left text-[13px] font-bold text-metro-text">
              <span className="flex size-5 shrink-0 items-center justify-center bg-[#0078D7] font-mono text-[10px] font-bold text-white">{i + 1}</span>
              {item.q}
            </button>
            {picked === i && (
              <div className="mt-2 pl-7 text-[12.5px] leading-relaxed text-metro-text-body">
                <p><strong className="text-metro-text">{item.a}</strong></p>
                <p className="mt-1 text-metro-text-secondary">{item.why}</p>
              </div>
            )}
          </div>
        ))}
      </div>
    </div>
  );
}

export default function Concepts() {
  const [frame, setFrame] = React.useState<'colour' | 'text' | 'viewport'>('colour');
  const frameText = {
    colour: 'A colour, a transform, an opacity or a glow: only painting runs, no layout. This is why a :focus style is cheap.',
    text: 'A new number in the HUD: layout for the changed element and the boxes around it, then painting. The boxes beside it are kept.',
    viewport: 'Another window size: the page gets a new layout and is painted again. The CSS files are not read again.',
  }[frame];

  return (
    <div>
      <PageHeader
        eyebrow="Learn · Concepts"
        title="How HtmlUi works"
        lead="HtmlUi is a browser-shaped engine inside Unity: HTML says what is on the screen, CSS says how it looks and moves, C# says what happens. Four short sections explain the idea behind everything else in these docs."
        accent="#0078D7"
      />

      <SectionHeader accent="#0078D7" icon={<Eye size={16} strokeWidth={1.5} />}>1. A page is drawn by an engine</SectionHeader>
      <P>
        A <strong className="text-metro-text">page</strong> is an HTML file. A <strong className="text-metro-text">screen</strong> is what the player
        sees when HtmlUi shows that page. An <strong className="text-metro-text">element</strong> is one part of a page (a button, a heading).
        A <strong className="text-metro-text">message</strong> is a diagnostic HtmlUi writes when something in the file is wrong.
        HtmlUi parses the page, computes styles, lays it out and paints it. Unity, the tests and the command-line renderer run the same
        same code, and the file also opens unchanged in a desktop browser.
      </P>
      <AnnotatedPage />
      <P>
        Where a browser page would use a script, you use C#. Scripts are reported (HTML006) and ignored; behaviour lives in your controller,
        reachable only through elements by <InlineCode>id</InlineCode>.
      </P>
      <SectionHeader accent="#107C10" icon={<Braces size={16} strokeWidth={1.5} />}>2. Who does what</SectionHeader>
      <P>C# finds elements by <InlineCode>id</InlineCode> and changes their text, classes and attributes. CSS reacts to those classes and attributes. Keep to these two connections, and you can change the look without touching the code.</P>
      <Swimlanes />
      <DataTable
        head={['Lane', 'Owns', 'Never']}
        rows={[
          ['HTML', 'structure, ids, state attributes (value, checked, open, selected)', 'scripts and onclick'],
          ['CSS', 'flex and grid, colours, frames, motion, states such as :focus and :checked', 'behaviour'],
          ['C#', 'what a click or a drop does, values, classes, lists, textures', 'style strings and pixel positions'],
          ['Engine', 'layout, painting, focus, dropdowns, dragging, scrolling, messages', 'ignoring a mistake without a message'],
        ]}
      />
      <LaneQuiz />
      <WrongRight
        pairs={[
          {
            title: 'Reaching an element',
            wrong: <>Styling by <InlineCode>id</InlineCode>, or searching by tag in C#. An id occurs once per page, and tags change with the markup.</>,
            right: <><InlineCode>id</InlineCode> for C#, <InlineCode>class</InlineCode> for CSS. Inside template rows, find parts by class (an id occurs once per page).</>,
          },
          {
            title: 'Changing looks from C#',
            wrong: <>Building a style string in C# (<InlineCode>e.SetStyle("background", ...)</InlineCode> per state) — the stylesheet stops being the single home for appearance.</>,
            right: <>Switch a class or attribute (<InlineCode>ClassList.Set("low", …)</InlineCode>, <InlineCode>SetAttribute("open", "")</InlineCode>). Reserve <InlineCode>SetStyle</InlineCode> for one CSS variable the stylesheet reads.</>,
          },
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>3. From file to pixels</SectionHeader>
      <P>
        A page has a design size, 1920 × 1080 by default, and the engine scales it to the real screen
        (<DocLink to="layout">Layout</DocLink> has a calculator). Then it does only the work that a change needs. A page on which nothing changes
        costs one textured rectangle per frame.
      </P>
      <CodeBlock language="text" code={`HTML → parse → Document ┐
CSS  → parse → Stylesheet ┴→ cascade → layout → paint → one quad
colour, transform, opacity → paint          text, size → layout + paint`} />
      <div className="my-4 border border-metro-border bg-metro-card p-4">
        <Segmented label="change this, watch what re-runs" value={frame} onChange={setFrame} options={[
          { value: 'colour', label: 'Colour / transform / opacity' },
          { value: 'text', label: 'Text / value change' },
          { value: 'viewport', label: 'Device size change' },
        ]} />
        <p className="mt-3 text-[13px] leading-relaxed text-metro-text-body">{frameText}</p>
      </div>
      <P>
        This difference is behind most performance advice here: animate what is only painted. <DocLink to="animation">Animation</DocLink> has the
        cost of each property, and <DocLink to="architecture">Architecture</DocLink> follows one frame through the engine.
      </P>
      <SectionHeader accent="#D83B01" icon={<Wrench size={16} strokeWidth={1.5} />}>4. Every problem gets a message</SectionHeader>
      <P>
        An unknown tag, property, value or selector produces a <strong className="text-metro-text">message</strong> with the file, line, column, a code
        and a hint. The Unity console shows the same messages as the <InlineCode>check</InlineCode> command.
      </P>
      <CodeBlock language="text" code={`pause.html(12,4): error CSS010: unknown property 'colr' Hint: did you mean 'color'?`} />
      <P>
        Fix the first message, then check again: later ones are often caused by it. The{' '}
        <DocLink to="diagnostics">list of codes</DocLink> explains each one.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'Trusting the browser',
            wrong: <>“It works in my browser.” A browser also accepts what HtmlUi does not support, and it knows nothing of a gamepad.</>,
            right: <><InlineCode>check</InlineCode> until it prints nothing, then <InlineCode>render --input</InlineCode> or Play. The browser is a good place to try out layout.</>,
          },
        ]}
      />

      <SectionHeader accent="#00A5A5" icon={<FileCode2 size={16} strokeWidth={1.5} />}>Start here, then build</SectionHeader>
      <P>
        <DocLink to="getting-started">Getting started</DocLink> puts a button on the screen, and the <DocLink to="tutorials">Tutorial</DocLink>{' '}
        builds three real screens. After that, take what you need: <DocLink to="layout">Layout</DocLink> for flex and grid,{' '}
        <DocLink to="styling">Styling</DocLink> for frames and effects, <DocLink to="input-focus">Input &amp; focus</DocLink> for the gamepad and
        dragging, <DocLink to="patterns">Patterns</DocLink> for lists and dialogs. The <DocLink to="glossary">Glossary</DocLink> has every word.
      </P>
    </div>
  );
}
