import * as React from 'react';
import { Image as ImageIcon, ListChecks, Search, TerminalSquare, Wrench } from 'lucide-react';
import { Input } from '@/components/ui/input';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { Segmented } from '@/components/playground';

type Severity = 'Error' | 'Warning' | 'Info';
type Filter = 'all' | 'errors' | 'warnings';

interface Code { code: string; severity: Severity; meaning: string; fix: string }

const row = (code: string, severity: Severity, meaning: string, fix: string): Code => ({ code, severity, meaning, fix });

const CODES: readonly Code[] = [
  row('HTML001', 'Warning', 'An end tag without a start tag', 'Remove it'),
  row('HTML002', 'Warning', 'An element is not closed', 'Add the end tag'),
  row('HTML003', 'Warning', '<div/>: only void tags such as <br> can be written like that', 'Write <div></div>'),
  row('HTML004', 'Warning', 'A tag that is unknown or not supported; also multiple, size and <optgroup> of a <select>', 'Take a supported tag, see the CSS reference'),
  row('HTML005', 'Warning', 'The same id twice', 'Rename one. Use a class for several elements'),
  row('HTML006', 'Info', 'A <script>. HtmlUi does not run it', 'Write the behaviour in C#'),
  row('HTML007', 'Info', 'An attribute such as onclick. HtmlUi does not run it', 'OnClick or AddEventListener in C#'),
  row('HTML008', 'Warning', 'for, commandfor, data-nav-* or data-cancel names an id that is missing or of the wrong kind', 'The message names the nearest id'),
  row('HTML009', 'Error', 'A comment, a tag or a quote never ends, so the rest of the page is missing', 'Add -->, > or the closing quote'),
  row('HTML010', 'Warning', 'A listener re-enters the page (dispatches, submits, moves focus or rewrites a field) every time it runs, so the page never rests; the nested step is refused', 'Change something only when it is different from before, and never write back into a field from its own change handler'),
  row('HTML011', 'Warning', 'A listener or list fill threw; the rest of the event still ran and the page keeps working', 'Fix the throwing listener; the exception type and message are in the diagnostic'),
  row('CSS001', 'Error', 'The CSS cannot be read here', 'Look for a missing ; or : or }'),
  row('CSS002', 'Error', 'This at-rule does not exist', 'Only @media, @keyframes and @font-face work'),
  row('CSS003', 'Error', 'The selector is wrong or not supported. A warning when the rule still applies', 'See the selectors in the CSS reference'),
  row('CSS004', 'Warning', 'This at-rule is not supported', 'Only @media, @keyframes and @font-face work'),
  row('CSS010', 'Error', 'The property does not exist or is not supported', 'Take the suggested property'),
  row('CSS011', 'Error', 'The value does not fit the property. Also an empty url()', 'The message shows what fits'),
  row('CSS012', 'Warning', 'var() of a variable that is not defined', 'Define it on :root, or write a fallback: var(--x, 0)'),
  row('CSS013', 'Warning', 'animation names no @keyframes', 'Add the keyframes or correct the name'),
  row('CSS014', 'Warning', 'The value works only in part. A value with var() is judged after the variable is filled in', 'The message says which part has no effect'),
  row('LIST001', 'Warning', 'Several items of a list have the same key, so their rows can be mixed up', 'Use a key that is different for every item, such as an id'),
  row('LIST002', 'Warning', 'The rows of a virtual list are not as far apart as rowHeight says, or not one below the other', 'Set a fixed height in the CSS and the same distance in C#'),
  row('LIST003', 'Warning', 'A virtual list does not scroll by itself, so most of its rows are never built', 'Give the container a height and overflow-y: auto'),
  row('LIST004', 'Warning', 'A virtual list is higher than 10,000,000 px, so its last rows cannot be reached', 'Show fewer items, for example in pages'),
  row('LOAD001', 'Error', 'A page or stylesheet was not found', 'Paths start at the page, or with / at the ui folder'),
  row('LOAD002', 'Warning', 'A font or picture is missing or cannot be read. An error when no font is found at all', 'Fonts: .ttf. Pictures: PNG and JPEG'),
  row('LOAD003', 'Warning', 'A stylesheet or picture from the web', 'Save the file next to the page'),
  row('LOAD004', 'Warning', 'media on <link> or <style>', 'Write @media inside the stylesheet'),
  row('LOAD005', 'Error', 'The file is longer than 10 million characters', 'Split it'),
  row('TEXT001', 'Warning', 'Too many different letters and font sizes at once, so some are missing', 'Use fewer or smaller font sizes'),
  row('TEXT002', 'Warning', 'A font file is damaged, so letters or their spacing are missing', 'Replace the file'),
];

const SYMPTOMS: readonly (readonly [string, string])[] = [
  ['Nothing at all', 'The path is wrong (the Console says so), or a parent has no height: set height: 100vh on body'],
  ['Nothing at all, on Android or the web', 'StreamingAssets are not files there. Give the view a MemoryResourceLoader'],
  ['A height in % has no effect', 'The parent has no fixed height'],
  ['An element is somewhere else', 'position: absolute counts from the next parent that has a position. Add position: relative to the right one'],
  ['An element is a little too wide', 'Padding and border come on top of width: * { box-sizing: border-box; }'],
  ['A gap around the page', 'body { margin: 0; }'],
  ['A rule has no effect', 'A more specific rule wins: #id beats .class beats tag. Of equal ones, the last wins'],
  ['Buttons look like in Windows 95', 'button { border: 0; background: none; color: inherit; font: inherit; }'],
  ['A text field or checkbox has a border that it did not have before 0.1.4', 'overflow: hidden no longer cuts the border of the box itself. Write border: 0'],
  ['The content of a card button sits too low', 'A button centres its content: display: flex; flex-direction: column; justify-content: flex-start'],
  ['A list does not scroll but pushes the page', 'flex: 1 also needs min-height: 0, and overflow-y: auto'],
  ['The border-image is missing', 'border comes after border-image and removes it'],
  ['Two buttons are highlighted', 'Both :hover and :focus are styled. Use data-focus-on-hover and style only :focus'],
  ['The gamepad cannot reach something', 'It is not a control, it is disabled, or a dialog is open'],
  ['Clicks do nothing', 'Something transparent lies on top. Give it pointer-events: none'],
  ['An item cannot be dropped anywhere', 'No dragover listener calls PreventDefault()'],
  ['The gamepad picks an item up but cannot move it', 'The slots have no tabindex. Give them tabindex="-1"'],
  ['One click in a list acts several times', 'The fill method adds a listener. Use list.OnClick once instead'],
  ['C# has no effect after saving the page', 'The page was loaded again. Connect everything in Loaded'],
  ['page.Get throws', 'The id is missing in the HTML. The message names the nearest one'],
  ['Unity does not find the class RadioGroup', 'Its .meta file was missing before 0.1.4. Update the package'],
];

const INPUT_STEPS = [
  ['left right up down', 'Arrow keys. They only move the focus, or a slider'],
  ['submit, cancel', 'Enter and Escape, or gamepad A and B'],
  ['grab', 'G or gamepad X: picks up the draggable with the focus, or puts it down'],
  ['hover:X,Y and click:X,Y', 'The pointer, in px of the picture'],
  ['press:X,Y and release', 'A click in two steps'],
  ['drag:X,Y,TOX,TOY', 'Drags from one point to another and holds there. release drops'],
  ['type:some_text and key:Backspace', 'Writes in the text field with the focus. An underscore is a space'],
  ['wheel:N', 'Scrolls N px down at the pointer'],
  ['wait:SECONDS', 'Lets animations run'],
];

const STATE_OPTIONS = [
  ['--open sure', 'Opens the dialog with this id'],
  ['--class health:low', 'Adds the class low to #health. Without such an id: to every element with that tag, as in body:lesson'],
  ['--show notice', 'Removes hidden'],
  ['--check shake', 'Checks a checkbox or radio button'],
];

export default function Diagnostics() {
  const [query, setQuery] = React.useState('');
  const [filter, setFilter] = React.useState<Filter>('all');
  const needle = query.trim().toLowerCase();
  const matches = (text: string) => text.toLowerCase().includes(needle);
  const codes = CODES.filter((c) => matches(`${c.code} ${c.meaning} ${c.fix}`)
    && (filter === 'all' || c.severity === (filter === 'errors' ? 'Error' : 'Warning')));
  const symptoms = SYMPTOMS.filter(([see, reason]) => matches(`${see} ${reason}`));

  return (
    <div>
      <PageHeader
        eyebrow="Reference · Diagnostics & CLI"
        title="Messages, fixes and the command line"
        lead="HtmlUi does not ignore a mistake silently. It writes a message with a code, the place and a hint. Look the code up here, or search for what you see on the screen."
        accent="#E81123"
      />
      <CodeBlock language="text" code={`pause.html(12,4): error CSS010: unknown property 'colr' Hint: did you mean 'color'?`} />
      <P>
        That is file, line, column, severity, code, problem and hint. Unity writes these messages to the Console, and the command line prints
        them. Fix them from the top: one missing bracket can cause several messages after it.
      </P>

      <SectionHeader accent="#E81123" icon={<Search size={16} strokeWidth={1.5} />}>Search codes and symptoms</SectionHeader>
      <div className="my-4 flex flex-wrap items-end gap-x-6 gap-y-3">
        <div className="w-full max-w-md">
          <label htmlFor="diag-search" className="mb-1 block text-[11px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Code or words</label>
          <Input id="diag-search" value={query} onChange={(e) => setQuery(e.target.value)} placeholder="CSS010, font, gamepad…" />
        </div>
        <Segmented label="severity" value={filter} onChange={setFilter} options={['all', 'errors', 'warnings'] as const} />
        <span role="status" className="pb-1 font-mono text-[11px] text-metro-text-secondary">{codes.length} of {CODES.length} codes, {symptoms.length} of {SYMPTOMS.length} symptoms</span>
      </div>
      {codes.length > 0
        ? <DataTable head={['Code', 'Severity', 'Meaning', 'Fix']} rows={codes.map((c) => [c.code, c.severity, c.meaning, c.fix])} />
        : <P>No code matches.</P>}
      <P>
        The LIST messages need the list of your game, so only Unity shows them. The same is true for messages about pictures: the command
        line leaves a missing picture out without a word.
      </P>

      <SectionHeader accent="#00A5A5" icon={<Wrench size={16} strokeWidth={1.5} />}>What you see, and why</SectionHeader>
      {symptoms.length > 0
        ? <DataTable head={['You see', 'Reason and fix']} rows={symptoms.map(([see, reason]) => [see, reason])} />
        : <P>No symptom matches.</P>}

      <SectionHeader accent="#D83B01" icon={<TerminalSquare size={16} strokeWidth={1.5} />}>The command line</SectionHeader>
      <P>
        The command-line tool uses the same code for HTML, CSS, layout and drawing as Unity, but needs only the .NET 10 SDK. Run it from
        the folder of the package.
      </P>
      <CodeBlock language="powershell" code={`./Tools~/htmlui.ps1 check  <page.html> [--strict]
./Tools~/htmlui.ps1 render <page.html> -o out.png [--size 1920x1080] [--time 0.5] [--input "down submit"] [--language it.txt]
./Tools~/htmlui.ps1 texts  <folder> -o <language>.txt [--code <C# folder>]
./Tools~/htmlui.ps1 reference -o <file>.md

# check and render also take:  [--root folder] [--show id,...] [--class target:name,...] [--open id,...] [--check id,...]`} />
      <DataTable
        head={['Command', 'Does']}
        rows={[
          ['check', 'Prints the messages of a page. Exit code 0 without errors, 1 with errors; with --strict, 2 for warnings'],
          ['render', 'Draws the page to a PNG file and prints the messages. The exit code is 0 also when there are some'],
          ['texts', 'Collects all texts of a folder into a translation file'],
          ['reference', 'Writes the list of all CSS properties to a file'],
        ]}
      />

      <h3 className="mb-2 mt-6 flex items-center gap-2 text-[15px] font-bold text-metro-text"><ImageIcon size={16} strokeWidth={1.5} aria-hidden /> Play input before the picture</h3>
      <DataTable head={['Step of --input', 'Does']} rows={INPUT_STEPS} />
      <P>
        Steps are separated by spaces and run in order: <InlineCode>--input "down submit wait:0.2"</InlineCode>.{' '}
        <InlineCode>--time</InlineCode> lets the page run for that many seconds after the last step. Without either, transitions and
        animations are drawn at their first moment, so a box that fades in is still invisible.
      </P>

      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">Show a state that C# would set</h3>
      <DataTable head={['Option', 'Does']} rows={STATE_OPTIONS} />
      <P>
        The command line runs no C#. Lists are empty, nothing accepts a drop, and <InlineCode>runtime:</InlineCode> textures are a grey
        checkerboard. It draws PNG pictures only.
      </P>

      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">Pages that share files</h3>
      <P>
        The root is the folder that paths with <InlineCode>/</InlineCode> start from and that no path can leave. Without{' '}
        <InlineCode>--root</InlineCode>, it is the nearest folder with the name <InlineCode>ui</InlineCode> around the page. So{' '}
        <InlineCode>ui/shop/shop.html</InlineCode> can use <InlineCode>../shared/base.css</InlineCode> as in the game. A page that is in no{' '}
        <InlineCode>ui</InlineCode> folder has its own folder as the root.
      </P>

      <SectionHeader accent="#107C10" icon={<ListChecks size={16} strokeWidth={1.5} />}>Before you ship a screen</SectionHeader>
      <Procedure
        title="check one screen"
        steps={[
          <>Run <InlineCode>check --strict</InlineCode>. Also run it with <InlineCode>--open</InlineCode>, <InlineCode>--show</InlineCode> and <InlineCode>--class</InlineCode> for hidden parts: it sees only the state that is shown.</>,
          <>Render every state that players can see, at 1920x1080, 1280x800 and 2560x1080.</>,
          <>Try the longest names, the biggest numbers and the longest language.</>,
          <>In Unity, reach every control with the arrow keys alone, and press Escape on every screen.</>,
        ]}
        verify="check prints nothing, no text leaves its box, the focus is always visible, and Escape does what a player expects."
      />
      <CodeBlock language="powershell" code={`$page = "Assets/StreamingAssets/ui/pause.html"
./Tools~/htmlui.ps1 check $page --strict
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }      # stops a build script

./Tools~/htmlui.ps1 render $page -o quit.png --input "down submit" --time 0.3
./Tools~/htmlui.ps1 render $page -o wide.png --size 2560x1080 --language it.txt`} />

      <WrongRight
        pairs={[
          {
            title: 'It works in the browser',
            wrong: <>Testing only there. A browser knows more CSS than HtmlUi, and shows neither the gamepad focus nor <InlineCode>data-cancel</InlineCode>.</>,
            right: <>Use the browser to design, and <InlineCode>check</InlineCode> and <InlineCode>render</InlineCode> to see what the game shows.</>,
          },
          {
            title: 'Testing a menu with keys',
            wrong: <><InlineCode>--input "right submit"</InlineCode> on buttons that stand below each other. Nothing is on the right, so the first button is clicked.</>,
            right: <><InlineCode>--input "down submit"</InlineCode>. The arrows go where the next control is.</>,
          },
        ]}
      />
      <Callout tone="blue" title="Messages in the game">
        <p>
          <InlineCode>view.Current.Diagnostics.Items</InlineCode> has the same messages in C#, for example for a test. See the{' '}
          <DocLink to="api-reference">C# API reference</DocLink>. All properties and selectors are in the{' '}
          <DocLink to="css-reference">CSS reference</DocLink>.
        </p>
      </Callout>
    </div>
  );
}
