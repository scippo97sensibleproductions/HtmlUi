import * as React from 'react';
import { Search, TerminalSquare } from 'lucide-react';
import { Input } from '@/components/ui/input';
import { Badge } from '@/components/ui/badge';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { ToggleField } from '@/components/playground';

interface Diag { code: string; meaning: string; fix: string; family: string }

const DIAGS: Diag[] = [
  ['HTML001', 'End tag without start tag', 'Remove it'],
  ['HTML002', 'Element is not closed', 'Add the end tag'],
  ['HTML003', '<div/> — only void tags can self-close', 'Write <div></div>'],
  ['HTML004', 'Tag unknown or not supported', 'Supported list: CSS support page §Tags'],
  ['HTML005', 'The same id twice', 'Rename one; use a class for several'],
  ['HTML006', 'Script content', 'C# (scripts are reported and ignored)'],
  ['HTML007', 'onclick attribute', 'C# via OnClick / AddEventListener'],
  ['HTML008', 'for / commandfor / data-nav-* / data-cancel names a missing id', 'Message names the nearest id'],
  ['HTML009', 'Comment or tag never ends — rest of file dropped', 'Add --> , > or the closing quote'],
  ['HTML010', 'Focus/hover listener changes the page every run (never rests)', 'Change something only when it differs'],
  ['CSS001', 'CSS cannot be read here', 'Look for a missing ; : or }'],
  ['CSS002', 'At-rule does not exist', 'Only @media, @keyframes, @font-face'],
  ['CSS003', 'Selector wrong or not supported', 'Supported selectors list'],
  ['CSS004', 'At-rule not supported', 'Only @media, @keyframes, @font-face'],
  ['CSS010', 'Property does not exist / not supported', 'Take the suggestion (nearest supported property)'],
  ['CSS011', 'Value does not fit the property', 'The message lists what fits'],
  ['CSS012', 'var() of an undefined variable', 'Define on :root or give a fallback'],
  ['CSS013', 'animation names no @keyframes', 'Add the keyframes or fix the name'],
  ['CSS014', 'Value works only in part', 'Message says which part is not shown (e.g. text-shadow blur)'],
  ['LOAD001', 'Page or stylesheet not found', 'Paths: relative to the page, or / from the ui folder'],
  ['LOAD002', 'Font or picture cannot be read', 'Fonts .ttf; pictures PNG/JPEG (IHDR checked, pixel-capped)'],
  ['LOAD003', 'Stylesheet/picture from the web', 'Save the file next to the page'],
  ['LOAD004', 'media attribute on <link>/<style>', 'Use @media inside the stylesheet'],
  ['LOAD005', 'File longer than 10M characters', 'Split it'],
  ['TEXT001', 'Too many letters/font sizes at once — some glyphs missing', 'Fewer or smaller font sizes'],
  ['TEXT002', 'Font file damaged — letters/spacing missing', 'Replace the file'],
].map(([code, meaning, fix]) => ({ code, meaning, fix, family: code.replace(/\d+$/, '') }));

const TROUBLE: [string, string][] = [
  ['Nothing at all on screen', 'Path wrong (console says so) — or a parent without height: set height: 100vh on body'],
  ['% height has no effect', 'The parent has no fixed height; % resolves against it'],
  ['Element is somewhere else', 'absolute counts from the next positioned ancestor — add position: relative to the intended parent'],
  ['Element a little too wide', 'Padding + border come on top of width: * { box-sizing: border-box; }'],
  ['A gap around the page', 'body { margin: 0; }'],
  ['A rule has no effect', 'Specificity: #id > .class > tag; equal — the last wins'],
  ['Buttons look like Windows 95', 'Reset: button { border: 0; background: none; color: inherit; font: inherit; }'],
  ['Picture/card sits low in a button', 'Buttons centre content vertically: display:flex; flex-direction:column; justify-content:flex-start'],
  ['Gamepad cannot reach something', 'It is no control, is disabled, hidden, or a dialog is open (modal scope)'],
  ['Clicks go through / get stuck', 'Something transparent lies on top: pointer-events: none on it'],
  ['C# has no effect after saving', 'The page reloaded — reconnect everything in Loaded'],
  ['Get() throws', 'Id missing in the HTML; the message names the nearest one'],
  ['List will not scroll (pushes page)', 'flex: 1 needs min-height: 0 on the scrolling child'],
  ['Focus ring in two places', 'data-focus-on-hover AND :hover styling both on - pick one model; nothing should look focused before focus lands'],
  ['Colours look washed out', 'Overlays with opacity multiply into children (no group opacity) — paint rgba() backgrounds instead'],
];

function FilterBox({ children }: { children: React.ReactNode }) {
  return <div className="relative my-4 max-w-md">{children}</div>;
}

export default function Diagnostics() {
  const [q, setQ] = React.useState('');
  const [onlyErrors, setOnlyErrors] = React.useState(false);
  const needle = q.trim().toLowerCase();
  const match = (s: string) => !needle || s.toLowerCase().includes(needle);
  const diags = DIAGS.filter((d) => match(`${d.code} ${d.meaning} ${d.fix}`));
  const trouble = TROUBLE.filter(([a, b]) => match(`${a} ${b}`));

  return (
    <div>
      <PageHeader
        eyebrow="Reference · Diagnostics & CLI"
        title="Messages, fixes and the command line"
        lead="HtmlUi reports every unknown tag, property, value and selector as a coded diagnostic. Each message carries a file, line, column and a hint. Search the table for your code, fix the page, and rerun check until it prints nothing."
        accent="#E81123"
      />

      <SectionHeader accent="#E81123" icon={<Search size={16} strokeWidth={1.5} />}>Diagnostic decoder</SectionHeader>
      <div className="flex flex-wrap items-end gap-4">
        <FilterBox>
          <span className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Filter by code or words</span>
          <Input value={q} onChange={(e) => setQ(e.target.value)} placeholder="e.g. CSS010, var, font…" />
          <Search size={16} strokeWidth={1.5} className="pointer-events-none absolute bottom-2.5 right-3 text-metro-text-disabled" />
        </FilterBox>
        <ToggleField label="errors only (families HTML/CSS/LOAD)" checked={onlyErrors} onChange={setOnlyErrors} />
        <span className="pb-1 font-mono text-[11px] text-metro-text-secondary">{diags.length} of {DIAGS.length} codes</span>
      </div>
      <DataTable
        head={['Code', 'Meaning', 'Fix']}
        rows={diags.filter((d) => !onlyErrors || ['HTML', 'CSS', 'LOAD'].includes(d.family)).map((d) => [d.code, d.meaning, d.fix])}
      />
      {diags.length === 0 && <p className="font-mono text-[12px] text-metro-text-secondary">No code matches “{q}”.</p>}

      <SectionHeader accent="#D83B01" icon={<TerminalSquare size={16} strokeWidth={1.5} />}>Fix a page from the command line, step by step</SectionHeader>
      <Procedure
        title="take a page from messages to a clean render"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check page.html</InlineCode>. Search each returned code in the table above.</>,
          <>Fix one reported problem at a time, then rerun check. Each message names the line and usually the replacement.</>,
          <>Render the finished states you need: <InlineCode>--input "right submit"</InlineCode>, <InlineCode>--open dialog-id</InlineCode>, or <InlineCode>--class target:state</InlineCode>.</>,
          <>Inspect the PNG at the design size and at a second size. Then press Play in Unity.</>,
        ]}
        verify="check prints nothing, the rendered PNG matches the intended state, and Unity shows the same screen without new console messages."
      />

      <SectionHeader accent="#D83B01" icon={<TerminalSquare size={16} strokeWidth={1.5} />}>The CLI: check, render, texts, reference</SectionHeader>
      <CodeBlock language="text" code={`htmlui.ps1 check  <page.html> [--strict]
htmlui.ps1 render <page.html> -o out.png [--size 1920x1080] [--time 0.5] [--language it.txt]
                  [--input "right submit | click:X,Y | type:some_text | wait:1"]
                  (check and render) [--show id,...] [--class target:name,...]
                                     [--open id,...] [--check id,...]
htmlui.ps1 texts  <folder> -o <language>.txt [--code <C# folder>]
htmlui.ps1 reference                 # regenerate css-reference.md from the property definitions`} />
      <DataTable
        head={['Flag', 'What it previews', 'Use it to verify']}
        rows={[
          ['--strict', 'Warnings become errors', 'CI gates; “check prints nothing” made literal'],
          ['--time 0.5', 'Page after 0.5s of animation', 'Keyframes/transition end states'],
          ['--input "right submit"', 'Arrow moves focus, submit presses', 'Keyboard/gamepad reachability without Unity'],
          ['--input "submit cancel"', 'Activate, then Escape/B', 'Cancel paths (data-cancel)'],
          ['--show id', 'hidden removed', 'States C# would reveal at runtime'],
          ['--class body:low', 'Class added (by id, else by tag)', 'State styles like .health.low'],
          ['--open id', 'Dialog opened', 'Modal layout + autofocus'],
          ['--check id', 'Checkbox/radio checked', ':checked skins, tabs pattern'],
          ['--language it.txt', 'Translation applied before render', 'Longest-text fit in every language'],
        ]}
      />
      <P>
        <InlineCode>--input</InlineCode> steps: <InlineCode>left right up down submit cancel</InlineCode>,{' '}
        <InlineCode>click:X,Y</InlineCode>, <InlineCode>hover:X,Y</InlineCode>, <InlineCode>press:X,Y</InlineCode>,{' '}
        <InlineCode>release</InlineCode>, <InlineCode>wheel:PX</InlineCode>, <InlineCode>type:some_text</InlineCode> (underscore = space),{' '}
        <InlineCode>key:Backspace</InlineCode>, <InlineCode>wait:SECONDS</InlineCode>. <InlineCode>--root</InlineCode> names the folder that
        paths starting with <InlineCode>/</InlineCode> refer to. <InlineCode>check</InlineCode> evaluates <InlineCode>@media</InlineCode> at
        the default viewport.
      </P>

      <SectionHeader accent="#00A5A5">Find the fix by symptom</SectionHeader>
      <P>The filter above also narrows this list. {trouble.length} symptoms match.</P>
      <DataTable head={['You see', 'Reason & fix']} rows={trouble} />
      <Callout tone="orange" title="Pre-flight checks, in order">
        <p>
          Stop at the first failure. First, <InlineCode>check</InlineCode> must print nothing. Second, render every state at 1920×1080,
          1280×800 and 2560×1080. Third, reach every control with the arrow keys alone and confirm Escape does what a player expects.
          Fourth, check the longest texts: long names and big numbers must still fit.
        </p>
      </Callout>
      <div className="flex flex-wrap gap-2">
        <Badge variant="red">TEXT002 = damaged font file</Badge>
        <Badge variant="yellow">CSS014 = partially-applied value (read the hint)</Badge>
        <Badge variant="green">check prints nothing: page passes</Badge>
      </div>

      <WrongRight
        pairs={[
          {
            title: 'Trusting the browser',
            wrong: <>“It works in my browser, so it works” — the browser accepts properties HtmlUi reports (CSS010) and cannot prove pad reachability, cancel paths or translation fit.</>,
            right: <><InlineCode>check</InlineCode> + <InlineCode>render --input</InlineCode> outside Unity, then Play. The browser is the reference for layout questions; the CLI is the proof for behaviour.</>,
          },
          {
            title: 'Reading one message at a time — slowly',
            wrong: <>Fixing all messages by eye in one pass — an early parse error (CSS001, HTML009) manufactures later ones, and the list churns.</>,
            right: <>Fix the first message, rerun <InlineCode>check</InlineCode>. Each message names file, line, column and usually the replacement (often “did you mean…”).</>,
          },
          {
            title: 'Partially applied values',
            wrong: <>Treating CSS014 as noise — part of your value silently does not draw (e.g. text-shadow blur, accepted but not drawn).</>,
            right: <>Read which part is missing, then choose the supported substitute (sharp layered shadows; px or 999px corners; polygon clip-path).</>,
          },
        ]}
      />

      <SectionHeader accent="#D83B01" icon={<TerminalSquare size={16} strokeWidth={1.5} />}>Worked example — decode, fix, pre-flight</SectionHeader>
      <Procedure
        title="one broken page to a clean render"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check pause.html</InlineCode>. Example output: <InlineCode>pause.html(12,4): warning CSS010: property "colr" is not supported. Did you mean "color"?</InlineCode> — file, line, column, code, hint.</>,
          <>Look CSS010 up in the decoder above: property does not exist — take the suggested replacement. Rename, rerun <InlineCode>check</InlineCode> until it prints nothing.</>,
          <>Render the shipped states: <InlineCode>--input "right submit"</InlineCode>, <InlineCode>--input "submit cancel"</InlineCode>, plus <InlineCode>--open</InlineCode>/<InlineCode>--class</InlineCode>/<InlineCode>--show</InlineCode>/<InlineCode>--check</InlineCode> for runtime-only states. Inspect at 1920×1080, 1280×800, 2560×1080.</>,
          <>Press Play. Drive with arrows alone; confirm Escape lands where a player expects and the longest texts still fit.</>,
        ]}
        verify="check silent, renders matching at all three sizes, pad-only reachability, longest texts fitting. Stop at the first failure — an early failure invalidates every later check."
      />
      <CodeBlock language="powershell" code={`# The full pre-flight for one screen (guide §11):
./Tools~/htmlui.ps1 check Assets/StreamingAssets/ui/pause.html --strict
./Tools~/htmlui.ps1 render Assets/StreamingAssets/ui/pause.html -o out.png --input "right submit"
./Tools~/htmlui.ps1 render Assets/StreamingAssets/ui/pause.html -o out.png --input "submit cancel" --language it.txt
./Tools~/htmlui.ps1 render Assets/StreamingAssets/ui/settings.html -o out.png --check shake`} />
    </div>
  );
}
