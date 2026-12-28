import * as React from 'react';
import { ArrowRight, Braces, Eye, FileCode2, MonitorPlay, Wrench } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import {Callout, CodeBlock, DataTable, InlineCode, P, PageHeader, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Segmented, Tranchenote } from '@/components/playground';

/* Concepts rebuilt with one concept per section, each ending in an observable
   check ("explain it back" / tell-me-which-lane). Keep the swimlane table in
   sync with guide.md §3 rules and architecture.md §2. */

function Swimlanes() {
  const lanes = [
    { who: 'You write', color: '#0078D7', boxes: ['HTML — what is on screen', 'CSS — how it looks & moves'] },
    { who: 'C# writes', color: '#107C10', boxes: ['OnClick / AddEventListener', 'TextContent, classes, attributes'] },
    { who: 'Engine does', color: '#6B2C91', boxes: ['Parse → cascade → layout → paint', 'Input, focus, scrolling, hit-test'] },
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
  { q: '“The focused button turns amber.” Which lane owns this?', a: 'CSS — the :focus rule paints it. C# never sees a style change.', why: 'Lane check: appearance is CSS. If C# must react to the change, it listens to FocusChanged — it does not paint.' },
  { q: '“Clicking Resume hides the menu.” Which lane?', a: 'C# — page.Get("resume").OnClick(...) sets view.Visible = false.', why: 'Behaviour is C#. HTML only names the element (id); CSS only styles the states it passes through.' },
  { q: '“The menu is centred without letterboxing on an ultrawide.” Which lane?', a: 'Engine — scale = min(deviceW/designW, deviceH/designH); extra space is real layout space.', why: 'Scaling is the engine. You design once at 1920×1080 px and the engine lays out the remainder.' },
  { q: '“colr is highlighted as a typo with a did-you-mean hint.” Which lane?', a: 'Engine — CSS010 with file, line, column and the nearest property.', why: 'Nothing fails silently. Every unknown is a diagnostic you fix, in check and in Unity alike.' },
] as const;

function LaneQuiz() {
  const [picked, setPicked] = React.useState<number | null>(null);
  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      <div className="border-b border-metro-border-subtle bg-metro-surface px-4 py-2">
        <span className="text-[11px] font-bold uppercase tracking-wider text-metro-text">Explain it back — which lane owns it?</span>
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
    colour: 'Colour-only change (hover, focus paint): Style returns Paint — paint only, no layout. This is why :focus repaints are cheap.',
    text: 'Text change (HUD value): Layout for the changed subtree and its ancestors only. Box reuse keeps siblings untouched.',
    viewport: 'Viewport change: layout viewport = (deviceW/scale, deviceH/scale). Rules are NOT recompiled; only layout + paint rerun.',
  }[frame];

  return (
    <div>
      <PageHeader
        eyebrow="Learn · Concepts"
        title="How HtmlUi works"
        lead="HtmlUi is a browser-shaped engine inside Unity: HTML says what is on the screen, CSS says how it looks and moves, C# says what happens. This page gives you that one mental model — one concept per section, each ending in a check you can run without notes."
        accent="#0078D7"
      />

      <SectionHeader accent="#0078D7" icon={<Eye size={16} strokeWidth={1.5} />}>Concept 1 — A page is drawn by an engine</SectionHeader>
      <P>
        A <strong className="text-metro-text">page</strong> is an HTML file. A <strong className="text-metro-text">screen</strong> is what the player
        sees when HtmlUi shows that page. An <strong className="text-metro-text">element</strong> is one part of a page (a button, a heading).
        A <strong className="text-metro-text">message</strong> is a diagnostic HtmlUi writes when something in the file is wrong.
        HtmlUi parses the page, computes styles, lays it out and paints it. Unity, the tests and the command-line renderer run the same
        code path — a page that renders in the CLI renders in your game, and the same file opens unchanged in a desktop browser.
      </P>
      <AnnotatedPage />
      <P>
        Where a browser page would use a script, you use C#. Scripts are reported (HTML006) and ignored; behaviour lives in your controller,
        reachable only through elements by <InlineCode>id</InlineCode>.
      </P>
      <Procedure
        title="explain page vs screen (30-second check)"
        steps={[
          <>Name the file (<InlineCode>pause.html</InlineCode>) — that is the <em>page</em>.</>,
          <>Name what the player sees when it is shown — that is the <em>screen</em>.</>,
          <>Point at the button: one <em>element</em>, reached by <InlineCode>id="resume"</InlineCode> from C#, styled by tag/class from CSS.</>,
        ]}
        verify="you can say, without notes, which of the four words (page, screen, element, message) each thing in the annotated pair is. The Glossary pins every term to one meaning."
      />

      <SectionHeader accent="#107C10" icon={<Braces size={16} strokeWidth={1.5} />}>Concept 2 — Who does what (the four lanes)</SectionHeader>
      <P>Each lane has one author. C# reaches elements by <InlineCode>id</InlineCode>. Attributes carry state back to CSS. Those are the only two connections between lanes — everything else is a lane violation you will feel as a bug.</P>
      <Swimlanes />
      <DataTable
        head={['Lane', 'Owns', 'Never']}
        rows={[
          ['HTML', 'structure, ids, state attributes (value, checked, open)', 'styling by id; script tags; onclick'],
          ['CSS', 'layout, paint, motion, :focus/:checked states', 'behaviour; layout-affecting animation'],
          ['C#', 'clicks, values, classes, templates, textures', 'style strings; pixel positions'],
          ['Engine', 'parse, cascade, layout, paint, input, diagnostics', 'guessing silently — every unknown is a message'],
        ]}
      />
      <LaneQuiz />
      <WrongRight
        pairs={[
          {
            title: 'Reaching an element',
            wrong: <>Styling by <InlineCode>id</InlineCode> (<InlineCode>#resume {'{'} ... {'}'}</InlineCode>) or searching by tag — ids repeat in template rows and tags break when markup changes.</>,
            right: <><InlineCode>id</InlineCode> for C#, <InlineCode>class</InlineCode> for CSS. Inside template rows, find parts by class (an id occurs once per page).</>,
          },
          {
            title: 'Changing looks from C#',
            wrong: <>Building a style string in C# (<InlineCode>e.SetStyle("background", ...)</InlineCode> per state) — the stylesheet stops being the single home for appearance.</>,
            right: <>Switch a class or attribute (<InlineCode>ClassList.Set("low", …)</InlineCode>, <InlineCode>SetAttribute("open", "")</InlineCode>). Reserve <InlineCode>SetStyle</InlineCode> for one CSS variable the stylesheet reads.</>,
          },
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<MonitorPlay size={16} strokeWidth={1.5} />}>Concept 3 — From file to pixels, and what re-runs</SectionHeader>
      <P>
        The viewport line (<InlineCode>width=1920, height=1080</InlineCode>) sets the design size. The engine scales that size to the real
        screen with <InlineCode>scale = min(deviceW/designW, deviceH/designH)</InlineCode>. On another aspect ratio, extra space becomes
        layout space — the engine does not letterbox the page. It then re-runs only the pipeline stages the change invalidated, recorded in{' '}
        <InlineCode>Document.Dirty</InlineCode>: <InlineCode>Paint</InlineCode> (colour) → <InlineCode>Layout</InlineCode> (boxes move) →{' '}
        <InlineCode>Style/Structure</InlineCode> (everything). A static page costs one textured quad.
      </P>
      <CodeBlock language="text" code={`HTML → parse → Document ┐
CSS  → parse → Stylesheet ┴→ cascade → layout → paint → one quad
dirty:  Paint (colour) ← Layout (boxes move) ← Style/Structure (all)`} />
      <div className="my-4 border border-metro-border bg-metro-card p-4">
        <Segmented label="change this, watch what re-runs" value={frame} onChange={setFrame} options={[
          { value: 'colour', label: 'Colour / transform / opacity' },
          { value: 'text', label: 'Text / value change' },
          { value: 'viewport', label: 'Device size change' },
        ]} />
        <p className="mt-3 text-[13px] leading-relaxed text-metro-text-body">{frameText}</p>
      </div>
      <P>
        Colour, transform, opacity and background-position changes are paint-only. Anything that can move a box returns Layout. Most
        performance advice in these docs follows from that cost distinction — see <DocLink to="animation">Animation</DocLink> for the
        property list and <DocLink to="architecture">Architecture</DocLink> §3 for the frame trace.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'Designing for resolutions',
            wrong: <>Different sizes per resolution, or position math in C# — every new screen size is a new bug hunt.</>,
            right: <>Design once at 1920×1080 px; the scale formula maps it to each screen. Anchor HUD corners with <InlineCode>position: absolute</InlineCode>.</>,
          },
          {
            title: 'What “no letterbox” buys you',
            wrong: <>Expecting black bars on an ultrawide and padding the design to hide them.</>,
            right: <>Extra width/height is real layout space: centre with flex, pin corners absolutely, and let <InlineCode>100vh</InlineCode> track the taller viewport.</>,
          },
        ]}
      />

      <SectionHeader accent="#D83B01" icon={<Wrench size={16} strokeWidth={1.5} />}>Concept 4 — Report every problem as a diagnostic</SectionHeader>
      <P>
        An unknown tag, property, value or selector produces a <strong className="text-metro-text">diagnostic</strong>. It carries a file, line,
        column, a code such as HTML001 or CSS010, a message and a hint. The hint often starts “did you mean…”. Partially applied values
        report CSS014 and say which part is missing. Run <InlineCode>check</InlineCode> until it prints nothing. Read the Unity console as
        part of your UI workflow, because it carries the same messages.
      </P>
      <Procedure
        title="decode one message end to end"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check pause.html</InlineCode> and read the first line: file, line, column, code, hint.</>,
          <>Look the code up in the <DocLink to="diagnostics">diagnostic decoder</DocLink> (or guide §9). CSS010 = unknown property — take the suggested replacement.</>,
          <>Apply the hint’s fix, rerun <InlineCode>check</InlineCode>. One problem at a time: later messages often clear once an earlier parse error is gone.</>,
        ]}
        verify="check prints nothing, and the same page shows no new console messages in Unity. A message you cannot decode is a docs bug — file it via the feedback strip."
      />
      <CodeBlock language="text" code={`pause.html(12,4): warning CSS010: property "colr" is not supported. Did you mean "color"?`} />
      <WrongRight
        pairs={[
          {
            title: 'Trusting the browser',
            wrong: <>“It works in my browser, so it works” — the browser accepts properties HtmlUi reports and ignores (CSS010), and cannot prove pad reachability or translation fit.</>,
            right: <><InlineCode>check</InlineCode> + <InlineCode>render --input</InlineCode> outside Unity, then Play. The browser is the reference for layout questions; the CLI is the proof for behaviour.</>,
          },
        ]}
      />

      <SectionHeader accent="#00A5A5" icon={<FileCode2 size={16} strokeWidth={1.5} />}>Start here, then build</SectionHeader>
      <P>
        If this is your first hour: <DocLink to="getting-started">Getting started</DocLink> gets
        a button on screen; the <DocLink to="tutorials">Tutorial</DocLink> builds three real
        screens end to end; the <DocLink to="full-guide">Visual guide</DocLink> demonstrates every
        mechanism. Returning players: this page&apos;s swimlanes plus the{' '}
        <DocLink to="css-reference">CSS reference</DocLink> cover most questions.
      </P>
      <Callout tone="blue" title="Related concepts, in reading order">
        <p>
          Layout &amp; scale → <DocLink to="layout">Layout</DocLink> ·
          focus model → <DocLink to="input-focus">Input &amp; focus</DocLink> ·
          engine layers → <DocLink to="architecture">Architecture</DocLink> ·
          vocabulary → <DocLink to="glossary">Glossary</DocLink>
        </p>
      </Callout>
      <div className="flex flex-wrap gap-2">
        <Badge variant="blue">page = file</Badge>
        <Badge variant="green">screen = what the player sees</Badge>
        <Badge variant="purple">element = one part</Badge>
        <Badge variant="red">message = diagnostic with a code</Badge>
      </div>
    </div>
  );
}
