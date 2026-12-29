import * as React from 'react';
import { ArrowRight, Check, Download, FileCode2, Play, Smartphone, TerminalSquare } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, P, PageHeader, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { HELLO_HTML, MEMORY_CS, PAUSE_CS, PAUSE_HTML } from '@/components/docs/IntroSnippets';
import { GITHUB, VERSION } from '@/config/site';

/* Install, one button, a pause menu, and pages on Android and the web.
   The pages and C# are in IntroSnippets.ts; the tutorial shares them. */

const HELLO_CS = `// view is your HtmlUiView component
view.Loaded += v => v.Current.Get("hello").OnClick(() => Debug.Log("Hello"));`;

const CHECKPOINTS = [
  ['HtmlUi is installed', 'The Package Manager lists HtmlUi and shows no error.'],
  ['The button answers', 'A click on HELLO writes Hello in the Console.'],
  ['The page reloads', 'You change hello.html while the game runs, and the screen follows.'],
  ['The pause menu works without a mouse', 'The arrow keys move the highlight, and Escape hides the menu.'],
  ['The page checks clean', 'htmlui.ps1 check prints nothing for pause.html.'],
] as const;

function Checkpoints() {
  const [checked, setChecked] = React.useState<readonly boolean[]>(() => CHECKPOINTS.map(() => false));
  const done = checked.filter(Boolean).length;
  const toggle = (index: number, isOn: boolean) => setChecked((old) => old.map((x, i) => (i === index ? isOn : x)));
  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      {CHECKPOINTS.map(([label, detail], i) => (
        <div key={label} className="flex items-start gap-3 border-b border-metro-border-subtle px-4 py-3">
          <input id={`gs-check-${i}`} type="checkbox" checked={checked[i]} onChange={(e) => toggle(i, e.target.checked)} className="mt-0.5 size-4 shrink-0 accent-[#0078D7]" />
          <label htmlFor={`gs-check-${i}`} className="cursor-pointer">
            <span className="block text-[13px] font-bold text-metro-text">{label}</span>
            <span className="block text-[12.5px] leading-relaxed text-metro-text-secondary">{detail}</span>
          </label>
        </div>
      ))}
      <p aria-live="polite" className="px-4 py-3 font-mono text-[11px] text-metro-text-secondary">
        {done} of {CHECKPOINTS.length} done.{done === CHECKPOINTS.length && ' You are ready for the tutorial.'}
      </p>
    </div>
  );
}

export default function GettingStarted() {
  return (
    <div>
      <PageHeader
        eyebrow="Start · First screen"
        title="Getting started"
        lead="Install HtmlUi in a Unity 7 project, show one button, then build a pause menu that works with mouse, keyboard and gamepad."
        accent="#00A5A5"
      />

      <SectionHeader accent="#0078D7" icon={<Check size={16} strokeWidth={1.5} />}>What you need</SectionHeader>
      <DataTable
        head={['You need', 'Note']}
        rows={[
          ['Unity 7', 'With .NET 10 and C# 14. Unity 7 is still a prerelease; HtmlUi was developed on 7000.0.0b2 on Windows. Unity 6 and older do not work.'],
          ['The Input System package', 'The only package that HtmlUi depends on.'],
          ['The release tarball', 'com.htmlui-<version>.tgz from the GitHub Release: the normal way to install, with no Git settings change.'],
          ['The .NET 10 SDK', 'Only for the command-line tool, which checks and draws pages without Unity.'],
        ]}
      />
      <P>
        HtmlUi was developed with the Universal Render Pipeline. Other platforms and IL2CPP are not verified. Android and the web
        need one more step, at the end of this page.
      </P>

      <SectionHeader accent="#D83B01" icon={<Download size={16} strokeWidth={1.5} />}>Install the package</SectionHeader>
      <Procedure
        title="install from the release tarball"
        steps={[
          <>Download <InlineCode>{`com.htmlui-${VERSION}.tgz`}</InlineCode> from the <a href="https://github.com/scippo97sensibleproductions/HtmlUi/releases" target="_blank" rel="noreferrer">GitHub Release</a> for your version.</>,
          <>In Unity, open <strong className="text-metro-text">Window → Package Manager</strong>, choose <strong className="text-metro-text">+ → Add package from tarball</strong>, and pick the file.</>,
          <>Wait for the import. Unity prints one notice that the tarball has no signature; that is expected.</>,
        ]}
        verify="the Package Manager lists HtmlUi, and the Console shows no error."
      />
      <P>
        This route changes nothing in your Git configuration. The Git URL route needs one setting: the repository uses SHA-256, Unity
        fetches into an empty repository that defaults to SHA-1, and the fetch then fails with{' '}
        <InlineCode>fatal: mismatched algorithms: client sha1; server sha256</InlineCode>.
      </P>
      <CodeBlock language="powershell" code="git config --global init.defaultObjectFormat sha256" />
      <CodeBlock language="text" code={`https://github.com/scippo97sensibleproductions/HtmlUi.git#v${VERSION}`} />
      <Procedure
        title="or install from the Git URL"
        steps={[
          <>Run the first line above in a terminal.</>,
          <>In Unity, choose <strong className="text-metro-text">+ → Add package from git URL</strong>, and enter the second line.</>,
          <>Wait for the import. If the SHA-256 error stays, restart Unity Hub and the Editor, and try again.</>,
        ]}
        verify="the Package Manager lists HtmlUi, and the Console shows no error."
      />
      <P>
        The setting applies to your user, not only to this package. Every new <InlineCode>git init</InlineCode> then makes a SHA-256
        repository, and Git packages from SHA-1 repositories can fail with the reverse error. To undo it, run{' '}
        <InlineCode>git config --global --unset init.defaultObjectFormat</InlineCode>. Unity needs the setting again whenever it fetches
        the package, for example after you delete the <InlineCode>Library</InlineCode> folder. So does every other person and build machine.
      </P>
      <Callout tone="blue" title="Or copy the folder">
        <p>
          Clone the repository. A normal <InlineCode>git clone</InlineCode> detects SHA-256 by itself. Then copy the folder to{' '}
          <InlineCode>Packages/com.htmlui</InlineCode> in your project, without its <InlineCode>.git</InlineCode> folder if your project
          is under version control.
        </p>
      </Callout>

      <SectionHeader accent="#107C10" icon={<FileCode2 size={16} strokeWidth={1.5} />}>Show your first page</SectionHeader>
      <P>This page shows one button in the middle of the screen:</P>
      <CodeBlock code={HELLO_HTML} language="html" />
      <Procedure
        title="one button on the screen"
        steps={[
          <>Save the page as <InlineCode>Assets/StreamingAssets/ui/hello.html</InlineCode>.</>,
          <>Add the <strong className="text-metro-text">HtmlUiView</strong> component to an object in the scene, and set its <strong className="text-metro-text">Page</strong> to <InlineCode>hello.html</InlineCode>.</>,
          <>Add the line below to a script of yours. It runs code when the button is clicked.</>,
          <>Press Play and click the button.</>,
          <>While the game runs, change <InlineCode>HELLO</InlineCode> to another word and save the file.</>,
        ]}
        verify="the Console shows Hello after the click, and the button shows the new word as soon as you save."
      />
      <CodeBlock code={HELLO_CS} language="csharp" />
      <WrongRight
        pairs={[
          {
            title: 'Where the page is',
            wrong: <>The page is somewhere else in <InlineCode>Assets</InlineCode>. HtmlUi reads from <InlineCode>StreamingAssets/ui</InlineCode> by default, so the screen stays empty, and the Console says that the page is missing.</>,
            right: <>The page is in <InlineCode>Assets/StreamingAssets/ui</InlineCode>, and <strong>Page</strong> is its path from there: <InlineCode>hello.html</InlineCode>. To read from another place, give the view a loader of your own, as at the end of this page.</>,
          },
          {
            title: 'Where the behaviour is',
            wrong: <>A <InlineCode>{'<script>'}</InlineCode> or an <InlineCode>onclick</InlineCode> in the page. It is reported (HTML006, HTML007) and does nothing.</>,
            right: <><InlineCode>OnClick</InlineCode> in C#, inside a <InlineCode>Loaded</InlineCode> listener. A reload makes a new page, and <InlineCode>Loaded</InlineCode> connects it again.</>,
          },
        ]}
      />

      <SectionHeader accent="#6B2C91" icon={<Play size={16} strokeWidth={1.5} />}>Build a pause menu</SectionHeader>
      <P>
        A real menu needs a highlight that the gamepad can move and a way back to the game. Save this page as{' '}
        <InlineCode>pause.html</InlineCode>, next to the first one:
      </P>
      <CodeBlock code={PAUSE_HTML} language="html" />
      <P>Put this component on a GameObject that has an <InlineCode>HtmlUiView</InlineCode> with <InlineCode>pause.html</InlineCode> as its Page:</P>
      <CodeBlock code={PAUSE_CS} language="csharp" />
      <P>
        Press Play. Resume is highlighted because of <InlineCode>autofocus</InlineCode>. Arrow keys, WASD, the stick and the mouse move the
        highlight, and Enter, Space or gamepad A presses the button. Escape or gamepad B clicks Resume, because{' '}
        <InlineCode>data-cancel</InlineCode> names it. None of that needs code.
      </P>
      <P>
        <InlineCode>view.Visible = false</InlineCode> hides the page and keeps it loaded, so it opens again at once.{' '}
        <InlineCode>view.enabled = false</InlineCode> unloads it; enabling the view loads it again and raises{' '}
        <InlineCode>Loaded</InlineCode>. The <DocLink to="tutorials">tutorial</DocLink> explains the parts of this page.
      </P>

      <SectionHeader accent="#00A5A5" icon={<TerminalSquare size={16} strokeWidth={1.5} />}>Check a page without Unity</SectionHeader>
      <P>
        The command-line tool is in the <InlineCode>Tools~</InlineCode> folder of HtmlUi. <InlineCode>check</InlineCode> prints what is
        wrong with a page, and <InlineCode>render</InlineCode> draws it to a picture. Run both from the folder of the package, with the
        path of your page:
      </P>
      <CodeBlock language="powershell" code={`./Tools~/htmlui.ps1 check C:/MyGame/Assets/StreamingAssets/ui/pause.html
./Tools~/htmlui.ps1 render C:/MyGame/Assets/StreamingAssets/ui/pause.html -o out.png --input "down wait:0.2"`} />
      <P>
        <InlineCode>--input</InlineCode> plays steps before the picture is taken. Here, <InlineCode>down</InlineCode> moves the highlight
        to Quit, and <InlineCode>wait:0.2</InlineCode> lets its transition finish. Without the wait, the picture shows the first moment
        of the movement. See <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink> for all options and messages.
      </P>

      <SectionHeader accent="#D83B01" icon={<Smartphone size={16} strokeWidth={1.5} />}>Load pages on Android and the web</SectionHeader>
      <P>
        On these platforms, <InlineCode>StreamingAssets</InlineCode> are not files, so the view cannot open a page by itself.
        Download the files first, put them into a <InlineCode>MemoryResourceLoader</InlineCode>, and give it to the view:
      </P>
      <CodeBlock code={MEMORY_CS} language="csharp" />
      <Procedure
        title="show a page from memory"
        steps={[
          <>In the scene, disable the <InlineCode>HtmlUiView</InlineCode> component, so that it does not look for files too early.</>,
          <>Put <InlineCode>PagesFromMemory</InlineCode> on an object, and drag the view into its field.</>,
          <>List every file that your pages use, also stylesheets, fonts and pictures, with its path inside the <InlineCode>ui</InlineCode> folder, such as <InlineCode>fonts/race.ttf</InlineCode>.</>,
          <>Build and run.</>,
        ]}
        verify="the same screen as in the Editor. If a download fails, the log names the file."
      />
      <ul className="my-3 list-disc space-y-1.5 pl-5 text-[14px] leading-relaxed text-metro-text-body">
        <li>The files can come from anywhere: a server, an archive or a bundle. <InlineCode>Add</InlineCode> takes text or bytes, and you can call it from another thread.</li>
        <li>Paths work as in the folder, with one difference to Windows: <InlineCode>Shop.html</InlineCode> and <InlineCode>shop.html</InlineCode> are two files.</li>
        <li>Nothing watches these files. After you add new ones, call <InlineCode>view.Reload()</InlineCode>. In the Editor, keep the default loader, so that a page reloads when you save it.</li>
      </ul>

      <SectionHeader accent="#107C10" icon={<Check size={16} strokeWidth={1.5} />}>Did it all work?</SectionHeader>
      <Checkpoints />
      <P>If something is different on your screen, look it up in the symptom table of <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink>.</P>

      <div className="mt-6 flex flex-wrap gap-2">
        <Button asChild><DocLink to="tutorials" className="no-underline">Build three screens <ArrowRight size={16} strokeWidth={1.5} /></DocLink></Button>
        <Button asChild variant="secondary"><DocLink to="showcase" className="no-underline">Copy an example</DocLink></Button>
        <Button asChild variant="secondary"><a href={GITHUB} target="_blank" rel="noreferrer">README on GitHub</a></Button>
      </div>
    </div>
  );
}
