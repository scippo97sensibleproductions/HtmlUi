import * as React from 'react';
import { Film, Languages, ListOrdered, MessageSquareQuote, Type } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import {Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, QuitDialog, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, ToggleField } from '@/components/playground';

function DialogPattern() {
  const [open, setOpen] = React.useState(false);
  const [log, setLog] = React.useState('Closed. The button below opens it. No C# is required.');
  const close = (how: string) => { setOpen(false); setLog(how); };
  return (
    <div>
      <div className="flex flex-wrap items-center gap-3">
        <Button variant="danger" onClick={() => { setOpen(true); setLog('Opened via command="show-modal". Focus moved inside (autofocus).'); }}>Quit</Button>
        <span className="font-mono text-[11px] text-metro-text-secondary">{log}</span>
      </div>
      <QuitDialog open={open} onClose={close} />
      <CodeBlock language="html" code={`<button commandfor="sure" command="show-modal">Quit</button>
<dialog id="sure" data-cancel="stay">
  <div class="box">
    <p>Really quit?</p>
    <button id="stay" commandfor="sure" command="close" autofocus>Stay</button>
    <button id="leave">Quit</button>
  </div>
</dialog>`} />
    </div>
  );
}

function TabsPattern() {
  const [tab, setTab] = React.useState<'video' | 'audio'>('video');
  return (
    <div>
      <div className="inline-flex gap-px bg-[#1A1A1A]" role="tablist" aria-label="No-code tabs demo">
        {(['video', 'audio'] as const).map((t) => (
          <label
            key={t}
            className={`relative cursor-pointer px-10 py-4 text-[14px] font-bold uppercase tracking-wider transition-colors duration-150 ${tab === t ? 'bg-[#FFB900] text-black' : 'bg-[#333333] text-metro-text-secondary hover:text-white'}`}
          >
            <input type="radio" name="demo-tabs" checked={tab === t} onChange={() => setTab(t)} className="absolute inset-0 size-full cursor-pointer opacity-0" />
            {t}
          </label>
        ))}
      </div>
      <div className="min-h-24 border border-metro-border bg-[#112] p-5 text-[15px] text-white">
        {tab === 'video' ? 'Everything about the picture — brightness, fullscreen, motion blur.' : 'Everything about the sound — volume, master mute, subtitles.'}
      </div>
      <CodeBlock language="css" code={`.tab:has(:checked) { background: #ffb000; color: #000; }
body:not(:has(#tab-video:checked)) #video { display: none; }
body:not(:has(#tab-audio:checked)) #audio { display: none; }
/* HTML: a radio inside each label (see the guide's Tabs recipe) */`} />
    </div>
  );
}

interface Player { id: string; name: string; ready: boolean }

function TemplateDemo() {
  const [players, setPlayers] = React.useState<Player[]>([
    { id: 'robin', name: 'Robin', ready: true },
    { id: 'ada', name: 'Ada', ready: false },
    { id: 'moss', name: 'Moss', ready: true },
  ]);
  const add = () => setPlayers((p) => [...p, { id: `guest-${Date.now()}`, name: `Guest${p.length - 2}`, ready: false }]);
  const toggle = (id: string) => setPlayers((p) => p.map((pl) => (pl.id === id ? { ...pl, ready: !pl.ready } : pl)));
  const clear = () => setPlayers([]);
  return (
    <Playground
      title="Template list — simulated AddFromTemplate"
      code={`<div id="players"></div>
<template id="player">
  <div class="player"><span class="name">Name</span><span class="state">Waiting</span></div>
</template>

// C#:
var list = page.Get("players");
list.InnerHtml = "";                       // clear
foreach (var player in players) {
    var row = page.AddFromTemplate("player", list);
    row.QuerySelector(".name").TextContent = player.Name;   // player text: TextContent ONLY
    row.ClassList.Set("ready", player.IsReady);
}`}
      controls={
        <>
          <Button size="sm" onClick={add}>AddFromTemplate</Button>
          <Button size="sm" variant="secondary" onClick={clear}>InnerHtml = "" (clear)</Button>
          <span className="font-mono text-[11px] text-metro-text-secondary">click a row to flip .ready</span>
        </>
      }
    >
      <div className="mx-auto w-full max-w-sm border border-metro-border">
        {players.length === 0 && <p className="bg-[#112] px-4 py-6 text-center font-mono text-[12px] text-metro-text-secondary">(empty list)</p>}
        {players.map((p, i) => (
          <button key={p.id} type="button" onClick={() => toggle(p.id)} className={`flex w-full items-center justify-between px-4 py-3 text-left text-[14px] text-metro-text transition-colors duration-150 hover:bg-metro-card-hover focus:outline-none focus:bg-metro-card-hover ${i % 2 ? 'bg-metro-card-hover/50' : 'bg-transparent'}`}>
            <span>{p.name}</span>
            <span className={p.ready ? 'text-[#46d369]' : 'text-metro-text-secondary'}>{p.ready ? 'Ready' : 'Waiting'}</span>
          </button>
        ))}
      </div>
    </Playground>
  );
}

function FontDemo() {
  const [demo, setDemo] = React.useState(true);
  return (
    <Playground
      title="@font-face — the shipped example font"
      code={`@font-face { font-family: "Race"; src: url(fonts/race.ttf); }
body { font-family: "Race", sans-serif; }
/* TrueType (.ttf) only. This page loads Roboto Condensed the same way
   (Documentation~/examples/fonts) — try the toggle. */`}
      controls={<ToggleField label="use @font-face font" checked={demo} onChange={setDemo} />}
    >
      <p className={demo ? 'font-demo text-2xl text-metro-text' : 'text-2xl text-metro-text'}>STAR GARDEN — 12,480 pts</p>
      <p className={`mt-2 text-[14px] text-metro-text-secondary ${demo ? 'font-demo' : ''}`}>
        {demo ? 'The page loads Roboto Condensed from @font-face, as in examples/menu.html.' : 'The page uses a system font. Font widths differ between computers, so layouts drift. Ship your fonts with the game.'}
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
        lead="Copy these recipes into real screens. Each recipe runs live on this page with its exact code beside it. Dialogs and tabs need no C#. Lists and textures need one C# call each."
        accent="#D83B01"
      />

      <SectionHeader accent="#E81123" icon={<MessageSquareQuote size={16} strokeWidth={1.5} />}>Build a confirm dialog, step by step</SectionHeader>
      <Procedure
        title="open and close a dialog from CSS"
        steps={[
          <>Put the trigger and the dialog in the same page. Give the dialog an <InlineCode>id</InlineCode>.</>,
          <>On the trigger, set <InlineCode>commandfor="the-dialog"</InlineCode> and <InlineCode>command="show-modal"</InlineCode>.</>,
          <>Give the safe action <InlineCode>autofocus</InlineCode> and <InlineCode>command="close"</InlineCode>. Point the dialog’s <InlineCode>data-cancel</InlineCode> at that same button.</>,
          <>Connect only destructive or data-bearing actions in C#. The dialog opens, traps focus, and closes without that wiring.</>,
        ]}
        verify="Escape and gamepad B click the safe button. Focus returns to the trigger when the dialog closes."
      />

      <SectionHeader accent="#E81123" icon={<MessageSquareQuote size={16} strokeWidth={1.5} />}>Dialogs that need no code</SectionHeader>
      <P>
        An open dialog blocks input behind it, takes focus, and returns it on close. From C#, set the <InlineCode>open</InlineCode>{' '}
        attribute when code must fill the dialog first. Escape clicks the <InlineCode>data-cancel</InlineCode> button. Its{' '}
        <InlineCode>OnClick</InlineCode> handler runs too.
      </P>
      <DialogPattern />

      <SectionHeader accent="#FFB900">Tabs that need no code</SectionHeader>
      <P>Each tab is a radio inside its label; the invisible input covers the whole label, so focus and clicks are the label’s.</P>
      <TabsPattern />

      <SectionHeader accent="#00A5A5" icon={<ListOrdered size={16} strokeWidth={1.5} />}>Fill a list from C#, step by step</SectionHeader>
      <Procedure
        title="clone one template row per item"
        steps={[
          <>Put an empty container and one <InlineCode>&lt;template&gt;</InlineCode> row in the page. Give the container an <InlineCode>id</InlineCode>.</>,
          <>In <InlineCode>Loaded</InlineCode>, clear the container, then call <InlineCode>AddFromTemplate</InlineCode> once for each item.</>,
          <>Find row parts by class. An <InlineCode>id</InlineCode> value can occur only once in a page, so cloned rows must not carry ids.</>,
          <>Write player-supplied text with <InlineCode>TextContent</InlineCode>. Never assign player text to <InlineCode>InnerHtml</InlineCode>.</>,
        ]}
        verify="the list rebuilds after a hot reload, each row shows its own values, and a row button acts on its own item only."
      />

      <SectionHeader accent="#00A5A5" icon={<ListOrdered size={16} strokeWidth={1.5} />}>Lists filled from C#</SectionHeader>
      <P>
        Give the page an empty container and a <InlineCode>&lt;template&gt;</InlineCode> for one row. <InlineCode>AddFromTemplate</InlineCode>{' '}
        returns the new element; find parts by class (an id exists only once per page) and wire buttons the same way as static ones.
      </P>
      <TemplateDemo />
      <Callout tone="red" title="Never player text in InnerHtml">
        <p>Always put text from players into <InlineCode>TextContent</InlineCode>. <InlineCode>InnerHtml</InlineCode> parses markup, so player text there can inject markup into your page. Use <InlineCode>TextContent</InlineCode> for player text.</p>
      </Callout>

      <SectionHeader accent="#6B2C91" icon={<Film size={16} strokeWidth={1.5} />}>Pictures, runtime textures and video</SectionHeader>
      <CodeBlock language="csharp" code={`view.RegisterTexture("minimap", renderTexture, everyFrame: true);
// page:  <img src="runtime:minimap">   or   background-image: url(runtime:minimap)
// video: register the VideoPlayer's texture the same way; frames follow the player.`} />
      <P>
        Files next to the page (PNG/JPEG, pixel-capped, IHDR-checked) load without any registration. Remote images report LOAD003 like
        remote stylesheets. Registering a texture is also how a button can show a live image. See the{' '}
        <DocLink to="styling">Buttons &amp; textures playground</DocLink>.
      </P>

      <SectionHeader accent="#107C10" icon={<Type size={16} strokeWidth={1.5} />}>Fonts</SectionHeader>
      <P>
        Without a font file, HtmlUi uses fonts installed on each player’s computer. Those fonts differ between machines, so layouts differ
        too. Ship a <InlineCode>.ttf</InlineCode> file with the game. Damaged files report TEXT002. System font reads are size-capped. Since
        0.1.2, a truncated cmap format 12 falls back to format 4 instead of failing.
      </P>
      <FontDemo />

      <SectionHeader accent="#0078D7" icon={<Languages size={16} strokeWidth={1.5} />}>Translation</SectionHeader>
      <DataTable
        head={['Step', 'How']}
        rows={[
          ['1 · Write in one language', 'Ordinary page text; mark proper names data-keep-text (they must not change)'],
          ['2 · Collect texts', 'htmlui.ps1 texts <folder> -o it.txt --code <C# folder> — pages plus T("…") / N("…") literals; existing translations survive re-runs'],
          ['3 · Translate the file', 'First line names the language (# Italiano); one "source = translation" per line; {0} placeholders preserved'],
          ['4 · Load it', 'view.Translation = TranslationTable.Parse(File.ReadAllText(file)); — reloads the page, raises Loaded; also translates placeholder/title/alt and template texts'],
          ['5 · Check fit', 'htmlui.ps1 render page.html --language it.txt — longer texts are where layouts break'],
        ]}
      />
      <CodeBlock language="text" code={`# Italiano
PLAY = GIOCA
{0} players = {0} giocatori`} />
      <P>
        A text without a translation stays as written. Texts you set from C# are your responsibility:{' '}
        <InlineCode>table.Translate("PLAY")</InlineCode>. Setting <InlineCode>view.Translation = null</InlineCode> restores the page texts.
      </P>

      <SectionHeader accent="#00A5A5">Build menus and HUDs</SectionHeader>
      <P>
        A menu is a centred flex column. The <InlineCode>:focus</InlineCode> rule scales and paints the chosen item. See the pause menu in{' '}
        <DocLink to="getting-started">Getting started</DocLink>. A HUD uses absolute corners
        over <InlineCode>pointer-events: none</InlineCode>. C# updates its values by id and class. See{' '}
        <DocLink to="showcase">Components &amp; examples</DocLink> for the health bar, speed
        readout and slot row. Both patterns use flex, absolute corners and focus styling.
      </P>
      <div className="flex gap-2"><Badge variant="blue">menu = flex column + :focus</Badge><Badge variant="green">HUD = corners + pointer-events:none</Badge><Badge variant="orange">dialog = commandfor/command</Badge></div>

      <WrongRight
        pairs={[
          {
            title: 'Opening a dialog from C#',
            wrong: <><InlineCode>page.Get("sure").Hidden = false</InlineCode> — <InlineCode>hidden</InlineCode> is not the dialog open state; modal scope, focus trap and Escape handling all key on <InlineCode>open</InlineCode>.</>,
            right: <><InlineCode>SetAttribute("open", "")</InlineCode> / <InlineCode>RemoveAttribute("open")</InlineCode> when C# must fill the dialog first.</>,
          },
          {
            title: 'Invisible tab radio',
            wrong: <><InlineCode>.tab input {'{'} display: none; {'}'}</InlineCode> — the control leaves the focus order; the pad cannot reach the tab.</>,
            right: <>Stretch it over the label, <InlineCode>background: none</InlineCode>, <InlineCode>::before {'{'} content: none {'}'}</InlineCode>. <InlineCode>:has(:checked)</InlineCode> paints the tab; Enter chooses; <InlineCode>change</InlineCode> reaches C#.</>,
          },
          {
            title: 'Player text in a list row',
            wrong: <><InlineCode>row.QuerySelector(".name").InnerHtml = player.Name;</InlineCode> — <InlineCode>InnerHtml</InlineCode> parses markup, so player text can inject structure.</>,
            right: <><InlineCode>TextContent = player.Name</InlineCode> — the only safe sink for player-supplied strings. (<InlineCode>InnerHtml = ""</InlineCode> to clear is fine.)</>,
          },
          {
            title: 'Translated strings set from C#',
            wrong: <><InlineCode>e.TextContent = "PLAY";</InlineCode> after loading a translation — C# strings are your responsibility and never auto-translate.</>,
            right: <><InlineCode>e.TextContent = table.Translate("PLAY");</InlineCode> Page texts, <InlineCode>placeholder</InlineCode>/<InlineCode>title</InlineCode>/<InlineCode>alt</InlineCode> and template texts translate automatically.</>,
          },
          {
            title: 'Fonts on every machine',
            wrong: <>Relying on fonts installed on each player&apos;s computer — widths differ, layouts drift.</>,
            right: <>Ship a <InlineCode>.ttf</InlineCode> with the game and load it with <InlineCode>@font-face</InlineCode>. A damaged file reports TEXT002; a truncated cmap falls back instead of failing (0.1.2).</>,
          },
        ]}
      />

      <SectionHeader accent="#D83B01">Worked examples — the recipes, whole</SectionHeader>
      <P>Each live demo above mirrors one block here. Copy the page first, then add the C# that uses it.</P>
      <CodeBlock language="html" code={`<!-- A · dialog that needs no code (guide §4) -->
<button commandfor="sure" command="show-modal">Quit</button>
<dialog id="sure" data-cancel="stay">
  <div class="box">
    <p>Really quit?</p>
    <button id="stay" commandfor="sure" command="close" autofocus>Stay</button>
    <button id="leave">Quit</button>
  </div>
</dialog>

<!-- B · tabs that need no code -->
<div class="tabs">
  <label class="tab"><input type="radio" name="tab" id="tab-video" checked autofocus>Video</label>
  <label class="tab"><input type="radio" name="tab" id="tab-audio">Audio</label>
</div>
<div class="panel" id="video">Everything about the picture</div>
<div class="panel" id="audio">Everything about the sound</div>
<style>
  dialog[open] .box { animation: pop .15s ease-out; }
  .tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0;
               border: 0; border-radius: 0; background: none; }
  .tab input::before { content: none; }
  .tab:has(:checked) { background: #ffb000; color: #000; }
  body:not(:has(#tab-video:checked)) #video { display: none; }
  body:not(:has(#tab-audio:checked)) #audio { display: none; }
</style>`} />
      <CodeBlock language="csharp" code={`// C · fill a list from C# (template row per item)
var list = page.Get("players");
list.InnerHtml = "";                       // clear
foreach (var player in players)
{
    var row = page.AddFromTemplate("player", list);
    row.QuerySelector(".name").TextContent = player.Name;   // HtmlUi.Css — TextContent ONLY
    row.ClassList.Set("ready", player.IsReady);
    row.QuerySelector("button").OnClick(() => Buy(player)); // row acts on its own item
}

// D · pictures & video: files next to the page need nothing;
//     live textures register once, then runtime:name works in the page.
view.RegisterTexture("minimap", renderTexture, everyFrame: true);
// <img src="runtime:minimap">   or   background-image: url(runtime:minimap)
// video: register the VideoPlayer texture the same way; frames follow the player.

// E · fonts: ship a .ttf next to the page and load it in CSS:
// @font-face { font-family: "Race"; src: url(fonts/race.ttf); }
// body { font-family: "Race", sans-serif; }`} />
      <Procedure
        title="verify each recipe"
        steps={[
          <>Dialog: <InlineCode>render --open sure</InlineCode> shows the modal layout; in Unity, Escape clicks Stay and focus returns to the trigger.</>,
          <>Tabs: <InlineCode>render --check tab-audio</InlineCode> previews the other panel; Left/Right + Enter chooses in Unity with no C#.</>,
          <>List: rebuild after a hot reload; each row shows its own values and its button acts on its own item only.</>,
          <>Translation: <InlineCode>render --language it.txt</InlineCode> — longest texts fit; names marked <InlineCode>data-keep-text</InlineCode> never change.</>,
        ]}
        verify="each recipe renders its shipped state from the CLI alone, and behaves identically in Unity with the pad."
      />
    </div>
  );
}
