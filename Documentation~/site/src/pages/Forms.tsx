import * as React from 'react';
import { SlidersHorizontal } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Input } from '@/components/ui/input';
import { Slider } from '@/components/ui/slider';
import {Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Tranchenote } from '@/components/playground';

const RANGE_CSS = `input[type=range] { width: 400px; height: 12px; background: #445; }
input[type=range]::before { background: #ffb000; }              /* the filled track */
/* thumb position: var(--value) is 0..1, set by the engine from the value */
input[type=range]::after {
  width: 24px; height: 24px; margin-top: -12px;
  left: calc(var(--value) * (100% - 24px));
  background: #fff;
}`;

const EVENTS_CS = `var volume = page.Get("volume");
volume.AddEventListener("input",  _ => SetVolume(RangeValue.Of(volume).Fraction)); // while it moves
volume.AddEventListener("change", _ => Save());                                     // released / finished

page.Get("shake").AddEventListener("change", e => SetShake(e.Target.HasAttribute("checked")));
page.Get("name").AddEventListener("change",  e => SetName(e.Target.GetAttribute("value")));`;

function RangeAnatomy() {
  const [v, setV] = React.useState([80]);
  const pct = v[0];
  return (
    <div className="my-4 border border-metro-border bg-metro-card p-5">
      <div className="mb-1 flex flex-wrap items-center gap-2">
        <Tranchenote color="#0078D7">input element</Tranchenote>
        <Tranchenote color="#107C10">::before = fill (painted to --value)</Tranchenote>
        <Tranchenote color="#D83B01">::after = thumb</Tranchenote>
        <span className="ml-auto font-mono text-[11px] text-metro-text-secondary">--value: {(pct / 100).toFixed(2)}</span>
      </div>
      <div className="flex items-center gap-4 py-3">
        <Slider value={v} onValueChange={setV} max={100} step={1} className="flex-1" />
        <span className="w-12 text-right font-mono text-[13px] text-metro-text">{pct}</span>
      </div>
      <div className="flex flex-wrap gap-2">
        <Badge variant="outline">Fraction → 0..1</Badge>
        <Badge variant="outline">Value → min..max (double)</Badge>
        <Badge variant="outline">int amount = (int)RangeValue.Of(s).Value</Badge>
      </div>
    </div>
  );
}

function SettingsReplica() {
  const [volume, setVolume] = React.useState([80]);
  const [music, setMusic] = React.useState([45]);
  const [shake, setShake] = React.useState(true);
  const [name, setName] = React.useState('Robin');
  const [log, setLog] = React.useState<{ id: number; text: string }[]>([]);
  let logSeq = 0;
  const push = (s: string) => setLog((l) => [{ id: ++logSeq, text: s }, ...l].slice(0, 4));
  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      <div className="border-b border-metro-border bg-metro-surface px-4 py-2">
        <span className="text-[12px] font-bold uppercase tracking-wider text-metro-text">Settings: live replica of examples/settings.html</span>
      </div>
      <div className="grid gap-0 sm:grid-cols-[220px_1fr]">
        <div className="space-y-0 px-4 py-2">
          {[
            ['Volume', <Slider key="v" value={volume} onValueChange={(nv) => { setVolume(nv); push(`input → volume ${nv[0]}`); }} onValueCommit={() => push(`change → Save()`)}  max={100} />],
            ['Music', <Slider key="m" value={music} onValueChange={setMusic} max={100} />],
          ].map(([label, control]) => (
            <div key={label as string} className="flex h-14 items-center justify-between gap-4 border-b border-metro-border-subtle">
              <span className="text-[13px] text-metro-text">{label}</span>
              <div className="w-44">{control}</div>
            </div>
          ))}
          <div className="flex h-14 items-center justify-between gap-4 border-b border-metro-border-subtle">
            <span className="text-[13px] text-metro-text">Camera shake</span>
            <Checkbox checked={shake} onCheckedChange={(nv) => { setShake(nv === true); push(`change → shake=${nv === true}`); }} />
          </div>
          <div className="flex h-14 items-center justify-between gap-4">
            <span className="text-[13px] text-metro-text">Name</span>
            <Input value={name} maxLength={20} onChange={(e) => setName(e.target.value)} onBlur={() => push(`change → name="${name}"`)} className="w-44" />
          </div>
        </div>
        <div className="border-t border-metro-border-subtle px-4 py-3 sm:border-l sm:border-t-0">
          <p className="mb-2 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-disabled">event log (what C# would receive)</p>
          {log.length === 0
            ? <p className="font-mono text-[11px] text-metro-text-secondary">Drag Volume, flip the checkbox, edit the name…</p>
            : log.map((entry) => <p key={entry.id} className="font-mono text-[11px] leading-relaxed text-metro-text-body">{entry.text}</p>)}
          <Button size="sm" className="mt-3" onClick={() => push(`Save() — volume ${volume[0]}, music ${music[0]}, shake ${shake}, name "${name}"`)}>Save</Button>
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
        title="Forms & controls: slider, checkbox, radio, text, progress"
        lead="Connect a slider, checkbox, radio button, text field or progress bar to C#. The engine stores control state in attributes. Read values back with RangeValue. Do not measure pixels to work out a slider position."
        accent="#6B2C91"
      />

      <SectionHeader accent="#0078D7" icon={<SlidersHorizontal size={16} strokeWidth={1.5} />}>Wire a control, step by step</SectionHeader>
      <Procedure
        title="connect a slider to C#"
        steps={[
          <>Give the control an <InlineCode>id</InlineCode> (for C#) and a <InlineCode>label</InlineCode> with <InlineCode>for=</InlineCode> that id.</>,
          <>Skin it: track on the element, fill on <InlineCode>::before</InlineCode>, thumb on <InlineCode>::after</InlineCode> via <InlineCode>var(--value)</InlineCode>.</>,
          <>Subscribe in <InlineCode>Loaded</InlineCode>: <InlineCode>input</InlineCode> for live preview, <InlineCode>change</InlineCode> for commit.</>,
          <>Read the position with <InlineCode>RangeValue.Of(el).Fraction</InlineCode> (0–1) or <InlineCode>.Value</InlineCode> (min–max). Do not calculate it from pixels.</>,
        ]}
        verify="dragging updates your preview continuously; releasing fires change exactly once and saves."
      />

      <SectionHeader accent="#0078D7" icon={<SlidersHorizontal size={16} strokeWidth={1.5} />}>Range & progress: ::before fills, ::after thumbs</SectionHeader>
      <P>
        The engine sets <InlineCode>--value</InlineCode> (0–1) on <InlineCode>input[type=range]</InlineCode> and{' '}
        <InlineCode>&lt;progress&gt;</InlineCode> from their value. The user-agent stylesheet draws the fill and thumb from that variable. No
        special drawing code exists. <InlineCode>::before</InlineCode> is the filled part, and <InlineCode>::after</InlineCode> is the thumb. You can use{' '}
        <InlineCode>var(--value)</InlineCode> in any rule for that element.
      </P>
      <RangeAnatomy />
      <CodeBlock code={RANGE_CSS} language="css" />
      <DataTable
        head={['Control', 'State lives in', 'Read it in C#']}
        rows={[
          ['input[type=range]', 'value attribute; --value for CSS', 'RangeValue.Of(el).Fraction (0..1) · .Value (min..max, double)'],
          ['<progress value="0.7">', 'value attribute; --value for CSS', 'Same RangeValue; ::before is the bar — colour it, and a .low class repaints it'],
          ['input[type=checkbox]', 'checked attribute', 'el.HasAttribute("checked") on change'],
          ['input[type=radio] (name=group)', 'checked within its form/group', 'change event on the chosen radio; RadioGroup.Choose(label) from C# (0.1.2)'],
          ['input[type=text/password/number]', 'value attribute; placeholder-shown state', 'e.Target.GetAttribute("value"); edited field ⇒ page.EditedField != null'],
        ]}
      />

      <SectionHeader accent="#107C10">The settings screen, end to end</SectionHeader>
      <SettingsReplica />
      <CodeBlock code={EVENTS_CS} language="csharp" />
      <Callout tone="blue" title="input previews, change commits">
        <p>
          <InlineCode>input</InlineCode> fires while a slider moves or while text is typed. Use it for live previews, such as a volume meter.{' '}
          <InlineCode>change</InlineCode> fires when the value is finished: the slider is released, a text field loses focus, or the player
          presses Enter. Use it to apply, save or submit. If you swap the two events, settings apply while the player still drags the slider.
        </p>
      </Callout>

      <SectionHeader accent="#D83B01">Checkbox, radio and tabs built with radios</SectionHeader>
      <P>
        A checkbox is a square box whose <InlineCode>:checked</InlineCode> state you paint solid. For tabs/settings pages, each tab is a
        radio inside its label with the input stretched invisibly over the label; <InlineCode>:has(:checked)</InlineCode> finds the chosen
        tab and <InlineCode>body:not(:has(#tab-video:checked)) #video {'{'} display: none {'}'}</InlineCode> hides the other panels. No C# is required.
        Radios scope to their form in both engine and CLI preview. Full pattern with code is on the{' '}
        <DocLink to="patterns">Patterns page</DocLink>.
      </P>
      <CodeBlock language="css" code={`.tab { position: relative; padding: 16px 40px; background: #334; }
.tab input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0;
             border: 0; border-radius: 0; background: none; }
.tab input::before { content: none; }
.tab:has(:checked) { background: #ffb000; color: #000; }
.tab:focus-within { box-shadow: 0 0 0 4px #fff; }`} />

      <SectionHeader accent="#00A5A5">Text fields</SectionHeader>
      <P>
        <InlineCode>:placeholder-shown</InlineCode> (not <InlineCode>::placeholder</InlineCode>, which does not exist here) styles empty
        fields. While the player edits a field, letters and the left and right arrow keys belong to that field. Guard your game keys with{' '}
        <InlineCode>page.EditedField</InlineCode>. Held keys cannot yank focus out of a text field (0.1.2); Enter in a field inside a{' '}
        <InlineCode>&lt;form&gt;</InlineCode> clicks the form’s button and fires <InlineCode>change</InlineCode>.
      </P>
      <CodeBlock language="html" code={`<div class="row"><label for="name">Name</label>
  <input id="name" class="text" maxlength="20" placeholder="Your name"></div>

<style>
  .text:placeholder-shown { color: #888; }
</style>`} />
      <CodeBlock language="csharp" code={`// While a field is edited, game keys must stand down:
if (page.EditedField == null && wasdPressed) MovePlayer();`} />

      <WrongRight
        pairs={[
          {
            title: 'Preview vs commit',
            wrong: <>Saving on <InlineCode>input</InlineCode> — settings apply while the player still drags.</>,
            right: <><InlineCode>input</InlineCode> previews (volume meter); <InlineCode>change</InlineCode> commits on release/blur/Enter. Saves fire exactly once.</>,
          },
          {
            title: 'Slider position',
            wrong: <>Measuring the thumb&apos;s pixel position in C# to compute the value.</>,
            right: <><InlineCode>RangeValue.Of(el).Fraction</InlineCode> (0–1) / <InlineCode>.Value</InlineCode> (min–max). CSS paints it with <InlineCode>var(--value)</InlineCode>.</>,
          },
          {
            title: 'Invisible tab radio',
            wrong: <><InlineCode>.tab input {'{'} display: none; {'}'}</InlineCode> — the control leaves the focus order and the pad cannot reach the tab.</>,
            right: <>Stretch the input over its label with <InlineCode>background: none</InlineCode> and <InlineCode>::before {'{'} content: none {'}'}</InlineCode>. Invisible, still focusable; <InlineCode>:has(:checked)</InlineCode> paints the tab.</>,
          },
          {
            title: 'Game keys while typing',
            wrong: <><InlineCode>if (wasdPressed) MovePlayer();</InlineCode> — typing WASD into a name field also walks the character.</>,
            right: <><InlineCode>if (page.EditedField == null &amp;&amp; wasdPressed) MovePlayer();</InlineCode> Held keys cannot yank focus out of a text field (0.1.2).</>,
          },
          {
            title: 'Empty-field styling',
            wrong: <><InlineCode>::placeholder</InlineCode> — that pseudo-element does not exist here (reported, no effect).</>,
            right: <><InlineCode>:placeholder-shown</InlineCode> on the input itself.</>,
          },
        ]}
      />

      <SectionHeader accent="#107C10">Worked example — the complete settings screen</SectionHeader>
      <P>The replica above is this page, live. Copy the file whole, then read the wiring note by note.</P>
      <CodeBlock language="html" code={`<!doctype html>
<html lang="en">
<head><title>Settings</title><meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 0; padding: 80px; color: #fff; background: #112; font: 28px sans-serif; }
  .row { display: flex; align-items: center; width: 900px; height: 72px; }
  .row:focus-within { background: rgba(255, 255, 255, .1); }
  .row label { flex: 1; }
  input[type=range] { width: 400px; height: 12px; background: #445; }
  input[type=range]::before { background: #ffb000; }        /* fill  */
  input[type=range]::after {                                /* thumb */
    width: 24px; height: 24px; margin-top: -12px;
    left: calc(var(--value) * (100% - 24px)); background: #fff; }
  input[type=checkbox] { width: 36px; height: 36px; border: 4px solid #fff; background: transparent; }
  input[type=checkbox]:checked { background: #ffb000; }
  .text { width: 400px; height: 48px; padding: 0 12px; font: inherit; }
  .text:placeholder-shown { color: #888; }
</style></head>
<body>
  <div class="row"><label for="volume">Volume</label>
    <input id="volume" type="range" min="0" max="100" value="80"></div>
  <div class="row"><label for="shake">Camera shake</label>
    <input id="shake" type="checkbox" checked></div>
  <div class="row"><label for="name">Name</label>
    <input id="name" class="text" maxlength="20" placeholder="Your name"></div>
</body>
</html>`} />
      <CodeBlock language="csharp" code={`// Connect in Loaded — input previews, change commits (see the replica's log):
var volume = page.Get("volume");
volume.AddEventListener("input",  _ => SetVolume(RangeValue.Of(volume).Fraction));
volume.AddEventListener("change", _ => Save());
page.Get("shake").AddEventListener("change",
    e => SetShake(e.Target.HasAttribute("checked")));
page.Get("name").AddEventListener("change",
    e => SetName(e.Target.GetAttribute("value")));

// An amount 1..99:  <input type="range" min="1" max="99" step="1" value="1">
int amount = (int)RangeValue.Of(slider).Value;`} />
      <Procedure
        title="verify the settings screen"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check</InlineCode>. It must print nothing.</>,
          <>Render with <InlineCode>--input "right right submit"</InlineCode>: arrows move, submit commits. The thumb must sit at <InlineCode>var(--value)</InlineCode>, not at a measured pixel.</>,
          <>Drive it with arrows alone in Unity. Each row paints its <InlineCode>:focus-within</InlineCode> background; Enter in the name field fires <InlineCode>change</InlineCode>.</>,
          <>Preview the checked skin from the CLI with <InlineCode>--check shake</InlineCode>.</>,
        ]}
        verify="dragging previews through input, releasing saves once through change; the checkbox state reads from the checked attribute."
      />
    </div>
  );
}
