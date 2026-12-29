import * as React from 'react';
import { ListOrdered, SlidersHorizontal, SquareCheck, TextCursorInput } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { InputSelectDemo } from '@/components/docs/InputSelectDemo';
import { Tranchenote } from '@/components/playground';

const SETTINGS_HTML = `<!doctype html>
<html lang="en">
<head><title>Settings</title><meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; padding: 80px; color: #fff; background: #112; font: 28px sans-serif; }
  .row { display: flex; align-items: center; width: 900px; height: 72px; padding: 0 16px; }
  .row:focus-within { background: rgba(255, 255, 255, .1); }
  .row label { flex: 1; }

  input[type=range] { width: 400px; height: 12px; background: #445; }
  input[type=range]::before { background: #ffb000; }                 /* the filled part */
  input[type=range]::after { width: 24px; height: 24px; margin-top: -12px;
    left: calc(var(--value) * (100% - 24px)); background: #fff; }    /* the thumb */

  input[type=checkbox] { width: 36px; height: 36px; border: 4px solid #fff; background: transparent; }
  input[type=checkbox]:checked { background: #ffb000; }

  .text, select { width: 400px; height: 48px; padding: 0 12px; font: inherit; }
  .text:placeholder-shown { color: #888; }

  select { color: #fff; background: #334; border: 2px solid #778; }
  select:focus, select:open { border-color: #ffb000; outline: 0; }
  ::picker(select) { margin: 8px 0; max-height: 320px; color: #fff; background: #223; border: 2px solid #ffb000; }
  option { padding: 8px 12px; }
  option:focus { color: #000; background: #ffb000; outline: 0; }
</style></head>
<body>
  <div class="row"><label for="volume">Volume</label>
    <input id="volume" type="range" min="0" max="100" value="80" autofocus></div>
  <div class="row"><label for="shake">Camera shake</label>
    <input id="shake" type="checkbox" checked></div>
  <div class="row"><label for="language">Language</label>
    <select id="language">
      <option value="en">English</option>
      <option value="it" selected>Italiano</option>
      <option value="fr">Français</option>
    </select></div>
  <div class="row"><label for="name">Name</label>
    <input id="name" class="text" maxlength="20" placeholder="Your name"></div>
</body>
</html>`;

const SETTINGS_CS = `using HtmlUi.Dom;      // RangeValue, SelectControl
using HtmlUi.Engine;   // UiPage, Get
using HtmlUi.Unity;    // HtmlUiView

private void OnLoaded(HtmlUiView view)          // view.Loaded += OnLoaded; in Awake
{
    UiPage page = view.Current;

    Element volume = page.Get("volume");
    volume.AddEventListener("input",  _ => SetVolume(RangeValue.Of(volume).Fraction)); // while it moves
    volume.AddEventListener("change", _ => Save());                                    // when it is let go

    page.Get("shake").AddEventListener("change", e => SetShake(e.Target.HasAttribute("checked")));
    page.Get("language").AddEventListener("change", e => SetLanguage(SelectControl.ValueOf(e.Target)));
    page.Get("name").AddEventListener("change", e => SetName(e.Target.GetAttribute("value")));
}`;

const SELECT_CSS = `select { width: 320px; padding: 10px 16px; font: inherit; color: #fff;
         background: #3a3e5c; border: 2px solid #7f83a0; border-radius: 8px; }
select:focus, select:open { border-color: #3fd0c9; outline: 0; }     /* :open while the list shows */
select::picker-icon { color: #3fd0c9; }                             /* the arrow */

select::picker(select) {                                             /* the list */
  margin: 8px 0;                /* the gap between the select and its list */
  padding: 8px; max-height: 340px;             /* a longer list scrolls */
  color: #fff; background: #241c46; border: 2px solid #3fd0c9; border-radius: 8px;
}
option { padding: 8px 12px; border-radius: 5px; }
option:checked  { color: #3fd0c9; font-weight: bold; }               /* the present choice */
option:focus    { color: #10122a; background: #3fd0c9; outline: 0; } /* the highlight */
option:disabled { color: #ffffff55; }

/* Only for browsers: lets them use the rules above. HtmlUi accepts it and needs no switch. */
select, ::picker(select) { appearance: base-select; }`;

const SELECT_CS = `using HtmlUi.Dom;

Element select = page.Get("resolution");

// Fill it from the game. Options can be added and removed at any time.
foreach (Resolution r in Screen.resolutions)
{
    Element option = page.Document.CreateElement("option");
    option.SetAttribute("value", $"{r.width}x{r.height}");
    option.TextContent = $"{r.width} × {r.height}";
    select.AppendChild(option);
}

select.SetAttribute("value", "1920x1080");        // choose from C#: sends no event
string now = SelectControl.ValueOf(select);       // null when there is no option to choose

select.AddEventListener("change", _ => Apply(SelectControl.ValueOf(select)));`;

const TABS_CSS = `.tab { position: relative; padding: 16px 40px; background: #334; }
.tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0;
             border: 0; border-radius: 0; background: none; }
.tab input::before { content: none; }
.tab:has(:checked) { background: #ffb000; color: #000; }
.tab:focus-within { box-shadow: 0 0 0 4px #fff; }`;

function RangeAnatomy() {
  const [value, setValue] = React.useState([80]);
  return (
    <div className="my-4 border border-metro-border bg-metro-card p-5">
      <div className="mb-1 flex flex-wrap items-center gap-2">
        <Tranchenote color="#0078D7">the input: the track</Tranchenote>
        <Tranchenote color="#107C10">::before: the filled part</Tranchenote>
        <Tranchenote color="#D83B01">::after: the thumb</Tranchenote>
      </div>
      <div className="flex items-center gap-4 py-3">
        <Slider aria-label="Example slider" value={value} onValueChange={setValue} max={100} step={1} className="flex-1" />
        <span className="w-12 text-right font-mono text-[13px] text-metro-text">{value[0]}</span>
      </div>
      <div className="flex flex-wrap gap-2">
        <Badge variant="outline">CSS var(--value) = {(value[0] / 100).toFixed(2)}</Badge>
        <Badge variant="outline">Fraction = {(value[0] / 100).toFixed(2)}</Badge>
        <Badge variant="outline">Value = {value[0]}</Badge>
      </div>
    </div>
  );
}

/** The slider, checkbox and text field of the page below, with the events that C# receives. */
function SettingsReplica() {
  const [volume, setVolume] = React.useState([80]);
  const [shake, setShake] = React.useState(true);
  const [name, setName] = React.useState('');
  const committedName = React.useRef('');
  const sequence = React.useRef(0);
  const [log, setLog] = React.useState<readonly { id: number; text: string }[]>([]);
  const push = (...texts: string[]) => setLog((old) => [...texts.map((text) => ({ id: ++sequence.current, text })).reverse(), ...old].slice(0, 6));
  const commitName = () => {
    if (committedName.current === name) return;
    committedName.current = name;
    push(`change on name: "${name}"`);
  };

  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-metro-border bg-metro-surface px-4 py-2">
        <span className="text-[12px] font-bold uppercase tracking-wider text-metro-text">input and change</span>
        <span className="font-mono text-[11px] text-metro-text-secondary">browser simulation</span>
      </div>
      <div className="grid sm:grid-cols-[1fr_1fr]">
        <div className="px-4 py-2">
          <div className="flex h-14 items-center justify-between gap-4 border-b border-metro-border-subtle">
            <span className="text-[13px] text-metro-text">Volume</span>
            <Slider aria-label="Volume" value={volume} max={100} className="w-44"
              onValueChange={(v) => { setVolume(v); push(`input on volume: ${(v[0] / 100).toFixed(2)}`); }}
              onValueCommit={() => push('change on volume')} />
          </div>
          <div className="flex h-14 items-center justify-between gap-4 border-b border-metro-border-subtle">
            <label htmlFor="forms-shake" className="text-[13px] text-metro-text">Camera shake</label>
            <Checkbox id="forms-shake" checked={shake} onCheckedChange={(v) => { setShake(v === true); push('input on shake', `change on shake: ${v === true ? 'checked' : 'not checked'}`); }} />
          </div>
          <div className="flex h-14 items-center justify-between gap-4">
            <label htmlFor="forms-name" className="text-[13px] text-metro-text">Name</label>
            <Input id="forms-name" value={name} maxLength={20} placeholder="Your name" className="w-44"
              onChange={(e) => { setName(e.target.value); push(`input on name: "${e.target.value}"`); }}
              onBlur={commitName} onKeyDown={(e) => { if (e.key === 'Enter') commitName(); }} />
          </div>
        </div>
        <div className="min-h-40 border-t border-metro-border-subtle px-4 py-3 sm:border-l sm:border-t-0">
          <p className="mb-2 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Events, newest first</p>
          {log.length === 0
            ? <p className="font-mono text-[11px] text-metro-text-secondary">Move the slider, click the box, type a name.</p>
            : log.map((entry) => <p key={entry.id} className="font-mono text-[11px] leading-relaxed text-metro-text-body">{entry.text}</p>)}
        </div>
      </div>
    </div>
  );
}

export default function Forms() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Controls"
        title="Forms & controls"
        lead="Sliders, checkboxes, radio buttons, dropdowns, text fields and progress bars work without setup code. You style them in CSS, listen to two events, and read their state in C#."
        accent="#6B2C91"
      />

      <SectionHeader accent="#0078D7">Every control on one page</SectionHeader>
      <DataTable
        head={['Write', 'Read it in C#', 'Style it with']}
        rows={[
          ['<input type="range" min max step value>', 'RangeValue.Of(e).Fraction (0 to 1) or .Value (min to max)', '::before is the filled part, ::after the thumb, var(--value) the position'],
          ['<progress value="0.7">', 'You set it: SetAttribute("value", "0.7")', '::before is the bar'],
          ['<input type="checkbox">', 'e.HasAttribute("checked")', ':checked, and ::before for the mark'],
          ['<input type="radio" name="group">', 'e.HasAttribute("checked"); a change event on the chosen one', ':checked, and ::before for the mark'],
          ['<select> with <option>', 'SelectControl.ValueOf(e)', ':open, ::picker(select), ::picker-icon, option:focus, option:checked'],
          ['<input> of type text, password or number', 'e.GetAttribute("value")', ':placeholder-shown while it is empty'],
        ]}
      />
      <P>
        Give each control an <InlineCode>id</InlineCode> and a <InlineCode>&lt;label for="id"&gt;</InlineCode>. A click on the label then
        works like a click on the control. <InlineCode>disabled</InlineCode> takes any of them out of use.
      </P>

      <SectionHeader accent="#107C10">input or change?</SectionHeader>
      <P>
        <InlineCode>input</InlineCode> is sent while a value changes. <InlineCode>change</InlineCode> is sent when the player has finished:
        the slider is let go, the text field is left, or Enter is pressed. Use <InlineCode>input</InlineCode> for a preview and{' '}
        <InlineCode>change</InlineCode> to apply and save. A checkbox, a radio button and a dropdown are finished at once, so they send both.
      </P>
      <SettingsReplica />
      <P>A slider that is moved with the left and right keys sends both events for each step.</P>

      <SectionHeader accent="#0078D7" icon={<SlidersHorizontal size={16} strokeWidth={1.5} />}>Sliders and progress bars</SectionHeader>
      <P>
        HtmlUi keeps the position in the CSS variable <InlineCode>--value</InlineCode>, from 0 to 1. Any rule for the control can use it.
      </P>
      <RangeAnatomy />
      <CodeBlock language="css" code={`input[type=range] { width: 400px; height: 12px; background: #445; }
input[type=range]::before { background: #ffb000; }
input[type=range]::after { width: 24px; height: 24px; margin-top: -12px;
  left: calc(var(--value) * (100% - 24px)); background: #fff; }

progress { width: 400px; height: 20px; background: #ffffff33; }
progress::before { background: #46d369; }
.low progress::before { background: #ff4040; }`} />
      <CodeBlock language="csharp" code={`float volume = (float)RangeValue.Of(slider).Fraction;   // 0 to 1
int amount = (int)RangeValue.Of(slider).Value;          // <input type="range" min="1" max="99" value="1">

bar.SetAttribute("value", health.ToString(CultureInfo.InvariantCulture));   // "0.7", never "0,7"`} />

      <SectionHeader accent="#6B2C91" icon={<ListOrdered size={16} strokeWidth={1.5} />}>Dropdowns</SectionHeader>
      <P>
        A <InlineCode>&lt;select&gt;</InlineCode> with <InlineCode>&lt;option&gt;</InlineCode> elements is a complete dropdown for mouse,
        keyboard and gamepad. Try it with the keys: Enter opens the list and chooses, up and down move, Escape closes it without a choice.
      </P>
      <InputSelectDemo />
      <CodeBlock language="html" code={`<label for="resolution">Resolution</label>
<select id="resolution">
  <option value="1280x720">1280 × 720</option>
  <option value="1920x1080" selected>1920 × 1080</option>
  <option value="3840x2160" disabled>3840 × 2160</option>
</select>`} />

      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">Style the list</h3>
      <P>
        The select, its arrow, its list and its options are separate boxes, and each takes ordinary CSS. The highlight that moves with the
        arrow keys and the mouse is <InlineCode>option:focus</InlineCode>. The present choice is <InlineCode>option:checked</InlineCode>.
      </P>
      <CodeBlock code={SELECT_CSS} language="css" />
      <P>
        The list lies above the whole page. No <InlineCode>overflow</InlineCode> of a panel around it cuts it off. It opens below the
        select, or above it when there is more space.
      </P>

      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">Fill it and read it from C#</h3>
      <CodeBlock code={SELECT_CS} language="csharp" />
      <DataTable
        head={['Key', 'List closed', 'List open']}
        rows={[
          ['Enter, Space, gamepad A', 'Opens the list', 'Chooses the option and closes'],
          ['Up, down, stick', 'Move the focus to another control', 'Next option that is not disabled; stops at the ends'],
          ['Left, right', 'Move the focus to another control', 'Nothing'],
          ['Escape, gamepad B', 'Back key of the page', 'Closes without a choice; a dialog around it stays open'],
          ['Tab', 'Next control', 'Closes the list'],
        ]}
      />
      <P>
        <InlineCode>input</InlineCode> and <InlineCode>change</InlineCode> are sent once, and only when the player chooses another option.
        A value that you set before its option exists waits for that option. <InlineCode>multiple</InlineCode>,{' '}
        <InlineCode>size</InlineCode> and <InlineCode>&lt;optgroup&gt;</InlineCode> are not supported (HTML004). The gallery has a{' '}
        <DocLink to="showcase">complete display settings page</DocLink>.
      </P>

      <SectionHeader accent="#D83B01" icon={<SquareCheck size={16} strokeWidth={1.5} />}>Checkboxes and radio buttons</SectionHeader>
      <P>
        Paint the chosen state with <InlineCode>:checked</InlineCode>. Radio buttons with the same <InlineCode>name</InlineCode> in the
        same form are one group: choosing one clears the others. To choose one from C#, call{' '}
        <InlineCode>RadioGroup.Choose(radio)</InlineCode>. It sends no events.
      </P>
      <P>
        Radio buttons also make tabs. Put each one inside its label and stretch it over the whole label. It is invisible but still takes
        the focus and the click:
      </P>
      <CodeBlock language="css" code={TABS_CSS} />
      <P>The <DocLink to="patterns">Patterns page</DocLink> has the complete tabs, with panels and without C#.</P>

      <SectionHeader accent="#00A5A5" icon={<TextCursorInput size={16} strokeWidth={1.5} />}>Text fields</SectionHeader>
      <P>
        While a player edits a field, letters and the left and right keys belong to it. <InlineCode>page.EditedField</InlineCode> is then
        not null, so your own game keys can wait:
      </P>
      <CodeBlock language="csharp" code={`bool isTyping = view.Current?.EditedField != null;
if (!isTyping && jumpAction.WasPressedThisFrame()) Jump();`} />
      <P>
        Enter sends <InlineCode>change</InlineCode>. Inside a <InlineCode>&lt;form&gt;</InlineCode> it also clicks the first button of the
        form that is not <InlineCode>type="button"</InlineCode>. A number field takes only numbers and moves them between{' '}
        <InlineCode>min</InlineCode> and <InlineCode>max</InlineCode> when it is left. For the empty state, style{' '}
        <InlineCode>:placeholder-shown</InlineCode> on the field; <InlineCode>::placeholder</InlineCode> does not exist here.
      </P>

      <SectionHeader accent="#107C10">A complete settings page</SectionHeader>
      <CodeBlock language="html" code={SETTINGS_HTML} />
      <CodeBlock language="csharp" code={SETTINGS_CS} />
      <Procedure
        title="check the settings page"
        steps={[
          <>Run <InlineCode>./Tools~/htmlui.ps1 check settings.html</InlineCode>.</>,
          <>Render it with <InlineCode>--input "right right"</InlineCode>. Volume has the focus, so its slider moves two steps, from 80 to 82.</>,
          <>Render it with <InlineCode>--input "down down submit"</InlineCode> to see the open language list.</>,
          <>In Unity, reach every row with the arrow keys alone.</>,
        ]}
        verify="check prints nothing. The row with the focus has a lighter background, and the list opens over the rows below it."
      />

      <WrongRight
        pairs={[
          {
            title: 'Saving a slider',
            wrong: <>Saving in <InlineCode>input</InlineCode>. The file is written many times during one drag.</>,
            right: <>Preview in <InlineCode>input</InlineCode>, save in <InlineCode>change</InlineCode>.</>,
          },
          {
            title: 'Reading a dropdown',
            wrong: <><InlineCode>select.GetAttribute("value")</InlineCode>. It can be null, because the choice may come from an option with <InlineCode>selected</InlineCode>.</>,
            right: <><InlineCode>SelectControl.ValueOf(select)</InlineCode> follows the same rules as the screen.</>,
          },
          {
            title: 'Hiding the radio button of a tab',
            wrong: <><InlineCode>display: none</InlineCode> on the input. Keyboard and gamepad can no longer reach the tab.</>,
            right: <>Stretch it over the label with <InlineCode>background: none</InlineCode> and <InlineCode>::before {'{'} content: none {'}'}</InlineCode>.</>,
          },
        ]}
      />
      <Callout tone="blue" title="Next">
        <p>How the focus moves between these controls, and how to let players drag things, is on <DocLink to="input-focus">Input &amp; focus</DocLink>.</p>
      </Callout>
    </div>
  );
}
