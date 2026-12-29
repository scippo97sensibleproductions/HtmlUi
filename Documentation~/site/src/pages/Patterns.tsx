import * as React from 'react';
import { Film, Languages, ListOrdered, MessageSquareQuote, PanelTop, Rows3, Type } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, Procedure, QuitDialog, SectionHeader, WrongRight } from '@/components/docs';
import { InputKeyedListDemo, InputVirtualListDemo } from '@/components/docs/InputListDemos';
import { Playground, ToggleField } from '@/components/playground';

const DIALOG_HTML = `<!doctype html>
<html lang="en">
<head><title>Quit</title><meta name="viewport" content="width=1920, height=1080">
<style>
  body { color: #fff; background: #112; font: 32px sans-serif; }
  button { padding: 12px 40px; font: inherit; }
  dialog { position: fixed; inset: 0; width: 100%; height: 100%; max-width: none; max-height: none;
           margin: 0; padding: 0; border: 0; background: rgba(0, 0, 0, .8); color: #fff; }
  .box { position: absolute; left: 50%; top: 50%; width: 800px; padding: 48px;
         transform: translate(-50%, -50%); background: #222; }
  dialog[open] .box { animation: pop .15s ease-out; }
  @keyframes pop { from { opacity: 0; transform: translate(-50%, -40%); } }
</style></head>
<body>
  <button commandfor="sure" command="show-modal">Quit</button>
  <dialog id="sure" data-cancel="stay">
    <div class="box">
      <p>Really quit?</p>
      <button id="stay" commandfor="sure" command="close" autofocus>Stay</button>
      <button id="leave">Quit</button>
    </div>
  </dialog>
</body>
</html>`;

const TABS_HTML = `<!doctype html>
<html lang="en">
<head><title>Tabs</title><meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; padding: 40px; color: #fff; background: #112; font: 28px sans-serif; }
  .tabs { display: flex; gap: 8px; }
  .tab { position: relative; padding: 16px 40px; background: #334; }
  .tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0;
               border: 0; border-radius: 0; background: none; }
  .tab input::before { content: none; }
  .tab:has(:checked) { background: #ffb000; color: #000; }
  .tab:focus-within { box-shadow: 0 0 0 4px #fff; }
  .panel { padding: 40px; background: #223; }
  body:not(:has(#tab-video:checked)) #video { display: none; }
  body:not(:has(#tab-audio:checked)) #audio { display: none; }
</style></head>
<body>
  <div class="tabs">
    <label class="tab"><input type="radio" name="tab" id="tab-video" checked autofocus>Video</label>
    <label class="tab"><input type="radio" name="tab" id="tab-audio">Audio</label>
  </div>
  <div class="panel" id="video">Everything about the picture</div>
  <div class="panel" id="audio">Everything about the sound</div>
</body>
</html>`;

const LIST_HTML = `<!doctype html>
<html lang="en">
<head><title>Players</title><meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; color: #fff; background: #112; font: 28px sans-serif; }
  #players { width: 700px; height: 480px; overflow-y: auto; }
  .player { display: flex; align-items: center; gap: 20px; box-sizing: border-box;
            height: 60px; padding: 0 20px; }
  .player:nth-child(odd) { background: rgba(255, 255, 255, .06); }
  .name { flex: 1; }
  .state { color: #aab; }
  .player.ready .state { color: #46d369; }
  .kick { border: 2px solid #778; background: none; color: inherit; font: inherit; }
  .kick:focus { border-color: #ffb000; outline: none; }
</style></head>
<body data-focus-on-hover>
  <div id="players"></div>
  <template id="player">
    <div class="player">
      <span class="name">Name</span><span class="state">Waiting</span><button class="kick">Kick</button>
    </div>
  </template>
</body>
</html>`;

const LIST_CS = `using System.Collections.Generic;
using HtmlUi.Css;      // QuerySelector
using HtmlUi.Dom;      // Element
using HtmlUi.Engine;   // Get, AddList, PageList
using HtmlUi.Unity;    // HtmlUiView
using UnityEngine;

public sealed class Player
{
    public int Id;
    public string Name;
    public bool IsReady;
}

[RequireComponent(typeof(HtmlUiView))]
public sealed class LobbyScreen : MonoBehaviour
{
    private readonly List<Player> players = new();
    private PageList<Player, int> list;

    private void Awake() => GetComponent<HtmlUiView>().Loaded += OnLoaded;

    // The page is new after every load, so the list is attached again here.
    private void OnLoaded(HtmlUiView view)
    {
        UiPage page = view.Current;
        list = page.AddList("player", page.Get("players"), (Player p) => p.Id, FillRow);
        list.OnClick(".kick", player => Kick(player));
        list.Update(players);
    }

    // Runs for every row with every Update: set everything that can change.
    private static void FillRow(Element row, Player player)
    {
        row.QuerySelector(".name").TextContent = player.Name;
        row.QuerySelector(".state").TextContent = player.IsReady ? "Ready" : "Waiting";
        row.ClassList.Set("ready", player.IsReady);
    }

    private void Kick(Player player)
    {
        players.Remove(player);
        list.Update(players);
    }
}`;

const VIRTUAL_CS = `// The number is the distance from one row to the next, in CSS px.
list = page.AddVirtualList("player", page.Get("players"), 60, (Player p) => p.Id, FillRow);
list.OnClick(".kick", player => Kick(player));
list.Update(players);

list.ScrollTo(myId);    // shows an item, wherever it is
list.Focus(myId);       // gives the focus to the first control in its row`;

function DialogDemo() {
  const [open, setOpen] = React.useState(false);
  const [log, setLog] = React.useState('Browser simulation. Open it, then press Escape.');
  return (
    <div className="my-4 flex flex-wrap items-center gap-3 border border-metro-border bg-metro-card p-5">
      <Button variant="danger" onClick={() => { setOpen(true); setLog('Open. The focus is on Stay.'); }}>Quit</Button>
      <span aria-live="polite" className="font-mono text-[11px] text-metro-text-secondary">{log}</span>
      <QuitDialog open={open} onClose={(how) => { setOpen(false); setLog(how); }} />
    </div>
  );
}

function TabsDemo() {
  const [tab, setTab] = React.useState<'video' | 'audio'>('video');
  return (
    <div className="my-4 border border-metro-border bg-[#112] p-5 text-white">
      <fieldset className="flex gap-2">
        <legend className="sr-only">Settings section</legend>
        {(['video', 'audio'] as const).map((t) => (
          <label key={t} className={`relative px-6 py-3 text-[14px] font-bold focus-within:outline focus-within:outline-[3px] focus-within:outline-white sm:px-10 ${tab === t ? 'bg-[#FFB000] text-black' : 'bg-[#333344] text-white'}`}>
            <input type="radio" name="demo-tabs" checked={tab === t} onChange={() => setTab(t)} className="absolute inset-0 size-full cursor-pointer opacity-0" />
            {t === 'video' ? 'Video' : 'Audio'}
          </label>
        ))}
      </fieldset>
      <p className="bg-[#222233] p-5 text-[15px] text-white">
        {tab === 'video' ? 'Everything about the picture' : 'Everything about the sound'}
      </p>
    </div>
  );
}

function FontDemo() {
  const [isShipped, setShipped] = React.useState(true);
  return (
    <Playground
      title="A font that ships with the game"
      code={`@font-face { font-family: "Race"; src: url(fonts/race.ttf); }
@font-face { font-family: "Race"; src: url(fonts/race-bold.ttf); font-weight: bold; }
body { font-family: "Race", sans-serif; }`}
      controls={<ToggleField label="use the shipped font" checked={isShipped} onChange={setShipped} />}
    >
      <p className={`text-2xl text-metro-text ${isShipped ? 'font-demo' : ''}`}>STAR GARDEN: 12,480 points</p>
      <p className={`mt-2 text-[14px] text-metro-text-secondary ${isShipped ? 'font-demo' : ''}`}>
        {isShipped ? 'Roboto Condensed from a file. Every player sees these widths.' : 'A font of this computer. Another computer has other widths, and lines break at other places.'}
      </p>
    </Playground>
  );
}

export default function Patterns() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Patterns"
        title="Dialogs, tabs, lists, media and languages"
        lead="Recipes for the parts that most game screens need. Each one is complete: copy the page, then add the C# if there is any. Dialogs and tabs need none."
        accent="#D83B01"
      />

      <SectionHeader accent="#E81123" icon={<MessageSquareQuote size={16} strokeWidth={1.5} />}>A dialog without C#</SectionHeader>
      <DialogDemo />
      <CodeBlock language="html" code={DIALOG_HTML} />
      <P>
        <InlineCode>commandfor</InlineCode> names the dialog, and <InlineCode>command</InlineCode> says what the button does to it:{' '}
        <InlineCode>show-modal</InlineCode>, <InlineCode>close</InlineCode>, or <InlineCode>request-close</InlineCode>, which a{' '}
        <InlineCode>cancel</InlineCode> listener can prevent. The open dialog takes the focus and blocks the page behind it. Escape and
        gamepad B click the button that <InlineCode>data-cancel</InlineCode> names. Afterwards the focus goes back to the button that opened
        it.
      </P>
      <P>Connect only what the game must do. When C# has to fill the dialog first, let C# open it too:</P>
      <CodeBlock language="csharp" code={`page.Get("leave").OnClick(Application.Quit);     // a button can have a command and an OnClick

page.Get("item-name").TextContent = item.Name;
page.Get("sure").SetAttribute("open", "");       // RemoveAttribute("open") closes it`} />

      <SectionHeader accent="#FFB900" icon={<PanelTop size={16} strokeWidth={1.5} />}>Tabs without C#</SectionHeader>
      <TabsDemo />
      <P>
        Each tab is a radio button inside its label. The radio button covers the whole label and is invisible, so it takes the clicks and
        the focus. <InlineCode>:has(:checked)</InlineCode> finds the chosen tab. Left and right move between tabs, and Enter chooses.
      </P>
      <CodeBlock language="html" code={TABS_HTML} />
      <P>Every panel needs one rule that hides it while its tab is not chosen. When C# must react, listen for <InlineCode>change</InlineCode> on the radio button.</P>

      <SectionHeader accent="#00A5A5" icon={<ListOrdered size={16} strokeWidth={1.5} />}>Lists from game data</SectionHeader>
      <P>
        Players join, prices change, scores move up. A <em>keyed list</em> keeps the page in step with such data. You write one row as a{' '}
        <InlineCode>&lt;template&gt;</InlineCode> and say which value identifies an item, its <em>key</em>. After that, one call does
        everything: <InlineCode>Update(items)</InlineCode> adds, removes, moves and fills the rows.
      </P>
      <DataTable
        head={['You have', 'Use']}
        rows={[
          ['A list that changes, up to a few hundred rows', 'AddList'],
          ['Hundreds or thousands of rows, all of the same height', 'AddVirtualList'],
          ['Slots in several columns', 'AddList in a container with display: grid'],
          ['One row now and then that never changes, such as a chat line', 'AddFromTemplate'],
        ]}
      />
      <InputKeyedListDemo />
      <Procedure
        title="show a list"
        steps={[
          <>Put an empty container and a <InlineCode>&lt;template&gt;</InlineCode> with exactly one element into the page. Name the parts of the row with classes. An <InlineCode>id</InlineCode> can occur only once in a page.</>,
          <>In <InlineCode>Loaded</InlineCode>, call <InlineCode>AddList</InlineCode> with the template, the container, the key and the method that fills a row.</>,
          <>Connect the buttons once with <InlineCode>list.OnClick(selector, item =&gt; …)</InlineCode>.</>,
          <>Call <InlineCode>Update</InlineCode> now, and again whenever the data changes.</>,
        ]}
        verify="the rows follow the data. While you update, the button with the focus keeps it, also when its row moves to another place."
      />
      <CodeBlock language="html" code={LIST_HTML} />
      <CodeBlock language="csharp" code={LIST_CS} />

      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">Rules for lists</h3>
      <DataTable
        head={['Part', 'Rule']}
        rows={[
          ['Attach', 'In Loaded, once for each load. A reload makes a new page, so the old list object is of no use. A container can have one list'],
          ['Key', 'Different for each item and never changes, such as an id. Two equal keys are reported as LIST001'],
          ['Fill method', 'Set everything that can change, also what is off now: ClassList.Set, ToggleAttribute. Add no listeners here; they would pile up with each Update'],
          ['Other events', 'Listen once on the container and ask list.TryGetItem(e.Target, out var item)'],
          ['Removed row', 'If it had the focus, the next row gets it, or the previous one at the end'],
          ['Data', 'What must last belongs to your item, not to the row'],
        ]}
      />
      <Callout tone="red" title="Text from players goes into TextContent">
        <p>
          <InlineCode>InnerHtml</InlineCode> reads markup. A player with the name <InlineCode>&lt;img src=…&gt;</InlineCode> could put
          elements into your page. <InlineCode>TextContent</InlineCode> shows every character as it is.
        </p>
      </Callout>

      <SectionHeader accent="#107C10" icon={<Rows3 size={16} strokeWidth={1.5} />}>Very long lists</SectionHeader>
      <P>
        <InlineCode>AddVirtualList</InlineCode> builds only the rows near the visible part and leaves empty space for the others. The
        scrollbar, the wheel, the arrow keys and Tab work as if all rows were there.
      </P>
      <InputVirtualListDemo />
      <P>The page and the fill method stay as above. Only the call that attaches the list changes:</P>
      <CodeBlock language="csharp" code={VIRTUAL_CS} />
      <DataTable
        head={['It needs', 'Otherwise']}
        rows={[
          ['Rows of equal height, one below the other. Set height on the row, so that a long text cannot make it higher', 'LIST002'],
          ['The right distance: the height plus margin-bottom, or plus the gap of a flex column', 'LIST002'],
          ['A container that scrolls: a height, and overflow-y: auto', 'LIST003, and most rows are never built'],
          ['At most 10,000,000 px in total, about 166,000 rows of 60px', 'LIST004'],
        ]}
      />
      <P>
        <InlineCode>RowOf(key)</InlineCode> returns null for a row that is not built. <InlineCode>:nth-child(odd)</InlineCode> and{' '}
        <InlineCode>:nth-child(even)</InlineCode> work as in a complete list. For another pattern, such as{' '}
        <InlineCode>:nth-child(3n)</InlineCode>, set a class in the fill method.
      </P>

      <SectionHeader accent="#6B2C91" icon={<Film size={16} strokeWidth={1.5} />}>Pictures, live textures and video</SectionHeader>
      <P>
        PNG and JPEG files next to the page need no C#: <InlineCode>&lt;img src="car.png"&gt;</InlineCode> or{' '}
        <InlineCode>background-image: url(car.png)</InlineCode>. Pictures from the web are not loaded (LOAD003). A texture of the game gets a
        name:
      </P>
      <CodeBlock language="csharp" code={`view.RegisterTexture("minimap", renderTexture, everyFrame: true);   // drawn again every frame
view.RegisterTexture("portrait", portrait);                         // changes now and then:
view.MarkTextureChanged("portrait");                                // say so after a change
view.UnregisterTexture("minimap");`} />
      <CodeBlock language="html" code={`<img src="runtime:minimap" alt="">
<div style="background-image: url(runtime:portrait)"></div>`} />
      <P>
        The names belong to the view and survive a reload. For video, register the texture of a <InlineCode>VideoPlayer</InlineCode>; the{' '}
        <DocLink to="main-menu">main-menu blueprint</DocLink> has the complete code. Buttons with pictures are on{' '}
        <DocLink to="styling">Buttons &amp; textures</DocLink>.
      </P>

      <SectionHeader accent="#107C10" icon={<Type size={16} strokeWidth={1.5} />}>Fonts</SectionHeader>
      <FontDemo />
      <P>
        Only TrueType files (<InlineCode>.ttf</InlineCode>) work. A missing file is reported as LOAD002, a damaged one as TEXT002.
      </P>

      <SectionHeader accent="#0078D7" icon={<Languages size={16} strokeWidth={1.5} />}>Several languages</SectionHeader>
      <P>Write the page in one language. A text file holds the translation, one text per line:</P>
      <CodeBlock language="text" code={`# Italiano
PLAY = GIOCA
{0} players = {0} giocatori`} />
      <Procedure
        title="translate a page"
        steps={[
          <>Collect the texts: <InlineCode>./Tools~/htmlui.ps1 texts Assets/StreamingAssets/ui -o it.txt --code Assets/Scripts</InlineCode>. It reads the pages, and the texts in <InlineCode>T("…")</InlineCode> and <InlineCode>N("…")</InlineCode> calls in your C#. Run it again after a change; it keeps the translations.</>,
          <>Translate the lines. A text without a translation stays as it is in the page.</>,
          <>Load it: <InlineCode>view.Translation = TranslationTable.Parse(File.ReadAllText(path));</InlineCode>. The page loads again and <InlineCode>Loaded</InlineCode> is raised. <InlineCode>null</InlineCode> brings the original texts back.</>,
          <>Look at the result: <InlineCode>./Tools~/htmlui.ps1 render page.html -o it.png --language it.txt</InlineCode>.</>,
        ]}
        verify="all texts of the page are translated, also placeholder, title, alt and templates, and the longest ones still fit."
      />
      <P>
        Put <InlineCode>data-keep-text</InlineCode> on names that must not change. Texts that you set from C# are not translated for you:
        write <InlineCode>e.TextContent = table.Translate("PLAY")</InlineCode>.
      </P>

      <WrongRight
        pairs={[
          {
            title: 'Opening a dialog from C#',
            wrong: <><InlineCode>page.Get("sure").Hidden = false</InlineCode>. A dialog without <InlineCode>open</InlineCode> stays closed.</>,
            right: <><InlineCode>page.Get("sure").SetAttribute("open", "")</InlineCode></>,
          },
          {
            title: 'Updating a list',
            wrong: <>Clearing the container and calling <InlineCode>AddFromTemplate</InlineCode> for all items again. The focus, the scroll position and the text being typed are lost each time.</>,
            right: <><InlineCode>AddList</InlineCode> once, then <InlineCode>Update(items)</InlineCode>.</>,
          },
          {
            title: 'Buttons in rows',
            wrong: <><InlineCode>row.QuerySelector("button").OnClick(…)</InlineCode> in the fill method. After ten updates, one click buys ten times.</>,
            right: <><InlineCode>list.OnClick("button", item =&gt; Buy(item))</InlineCode> once, next to <InlineCode>AddList</InlineCode>.</>,
          },
        ]}
      />

      <SectionHeader accent="#D83B01">Look at the recipes without Unity</SectionHeader>
      <CodeBlock language="powershell" code={`./Tools~/htmlui.ps1 render quit.html -o dialog.png --open sure --time 0.3
./Tools~/htmlui.ps1 render tabs.html -o audio.png --check tab-audio`} />
      <P>
        <InlineCode>--time 0.3</InlineCode> lets the opening animation finish; at 0 seconds the box is still invisible. The command line runs
        no C#, so a list is empty there. To see how a row looks, put a few rows into the container; the list removes
        them when it is attached.
      </P>
    </div>
  );
}
