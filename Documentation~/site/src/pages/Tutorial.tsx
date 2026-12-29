import * as React from 'react';
import { ArrowRight, Check } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Checkbox } from '@/components/ui/checkbox';
import { Slider } from '@/components/ui/slider';
import { Callout, CodeBlock, DocLink, InlineCode, P, PageHeader, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { HUD_CS, HUD_HTML, PAUSE_CS, PAUSE_HTML, SETTINGS_CS, SETTINGS_HTML } from '@/components/docs/IntroSnippets';
import { cn } from '@/lib/utils';

/* Three screens in rising order: focus, then data from the game, then
   controls and a dialog. Each has a browser replica to try, the whole page
   and C# (IntroSnippets.ts), what the parts do, and a way to check it. */

const STAGE = 'my-4 border border-metro-border';
const NOTE = 'border-t border-metro-border bg-metro-card px-4 py-3 font-mono text-[11px] leading-relaxed text-metro-text-secondary';

function PauseDemo() {
  const [focused, setFocused] = React.useState<string | null>(null);
  const [isVisible, setVisible] = React.useState(true);
  return (
    <div className={STAGE}>
      <div className="flex h-60 items-center justify-center" style={{ background: 'linear-gradient(135deg,#1b1f3b,#3a1c5c)' }}>
        {isVisible ? (
          <div className="w-64">
            <p className="mb-4 text-3xl font-bold text-white">Paused</p>
            <div className="flex flex-col gap-2">
              {(['Resume', 'Quit'] as const).map((item) => (
                <button key={item} type="button"
                  onFocus={() => setFocused(item)}
                  onMouseEnter={(e) => e.currentTarget.focus()}
                  onClick={() => { if (item === 'Resume') setVisible(false); }}
                  className={cn('h-12 px-5 text-left text-[15px] transition-transform duration-100 focus:outline-none',
                    focused === item ? 'translate-x-2 bg-[#FFB000] text-black' : 'bg-[#222222] text-white')}>
                  {item}
                </button>
              ))}
            </div>
          </div>
        ) : (
          <Button onClick={() => { setFocused(null); setVisible(true); }}>Pause again</Button>
        )}
      </div>
      <p aria-live="polite" className={NOTE}>
        {isVisible ? 'Browser replica. Point at a button or press Tab: there is only one highlight.' : 'view.Visible = false: the page is hidden but still loaded.'}
      </p>
    </div>
  );
}

const GOALS = ['Find the harbour', 'Light the lantern'];

function HudDemo() {
  const id = React.useId();
  const [health, setHealth] = React.useState([72]);
  const [done, setDone] = React.useState<readonly string[]>([]);
  const isLow = health[0] < 25;
  return (
    <div className={STAGE}>
      <div className="flex h-60 flex-col justify-between bg-[#151A24] p-4 text-white">
        <div className="w-52 bg-black/50 p-3 text-[13px]">
          Goals
          {GOALS.map((goal) => <p key={goal} className={cn('mt-1', done.includes(goal) && 'line-through opacity-50')}>{goal}</p>)}
        </div>
        <div className="flex items-end justify-between gap-4">
          <div className={cn('w-44 p-3 text-[13px] transition-colors duration-300', isLow ? 'bg-[rgba(120,0,0,0.75)]' : 'bg-black/50')}>
            Health
            <div className="mt-2 h-3 bg-white/20"><div className={cn('h-full', isLow ? 'bg-[#FF4040]' : 'bg-[#46D369]')} style={{ width: `${health[0]}%` }} /></div>
          </div>
          <div className="bg-black/50 px-4 py-2 text-xl">128 km/h</div>
        </div>
      </div>
      <div className="flex flex-wrap items-end gap-x-8 gap-y-3 border-t border-metro-border bg-metro-card p-4">
        <div className="w-52">
          <span id={`${id}-health`} className="mb-2 block text-[12px] text-metro-text">Health: {health[0]}{isLow && ' (class low is set)'}</span>
          <Slider aria-labelledby={`${id}-health`} value={health} onValueChange={setHealth} max={100} step={1} />
        </div>
        {GOALS.map((goal) => (
          <label key={goal} htmlFor={`${id}-${goal}`} className="flex items-center gap-2 text-[12px] text-metro-text">
            <Checkbox id={`${id}-${goal}`} checked={done.includes(goal)}
              onCheckedChange={(on) => setDone((old) => (on === true ? [...old, goal] : old.filter((g) => g !== goal)))} />
            {goal}
          </label>
        ))}
      </div>
    </div>
  );
}

const DEFAULTS = { volume: 80, shake: true, quality: 'high' };

function SettingsDemo() {
  const id = React.useId();
  const dialog = React.useRef<HTMLDialogElement>(null);
  const [settings, setSettings] = React.useState(DEFAULTS);
  const [log, setLog] = React.useState('Browser replica. Move the slider and let go: input arrives many times, change once.');
  const row = 'grid min-h-14 grid-cols-[1fr_minmax(0,200px)] items-center gap-4 px-4 focus-within:bg-white/10';
  return (
    <div className={STAGE}>
      <div className="bg-[#111122] py-4 text-[14px] text-white">
        <div className={row}>
          <span id={`${id}-volume`}>Volume</span>
          <Slider aria-labelledby={`${id}-volume`} value={[settings.volume]} max={100} step={1}
            onValueChange={([volume]) => { setSettings((s) => ({ ...s, volume })); setLog(`input: the volume is ${volume} now`); }}
            onValueCommit={([volume]) => setLog(`change: ${volume} is saved`)} />
        </div>
        <div className={row}>
          <label htmlFor={`${id}-shake`}>Camera shake</label>
          <Checkbox id={`${id}-shake`} checked={settings.shake}
            onCheckedChange={(on) => { setSettings((s) => ({ ...s, shake: on === true })); setLog(`change: shake is ${on === true ? 'on' : 'off'}`); }} />
        </div>
        <div className={row}>
          <label htmlFor={`${id}-quality`}>Quality</label>
          <select id={`${id}-quality`} value={settings.quality}
            onChange={(e) => { setSettings((s) => ({ ...s, quality: e.target.value })); setLog(`change: quality is "${e.target.value}"`); }}
            className="h-9 w-full border-2 border-[#777788] bg-[#333344] px-2 text-white focus:border-[#FFB000] focus:outline-none">
            <option value="low">Low</option><option value="medium">Medium</option><option value="high">High</option>
          </select>
        </div>
        <button type="button" onClick={() => dialog.current?.showModal()} className="ml-4 mt-3 h-10 bg-[#333344] px-4 text-white focus:bg-[#FFB000] focus:text-black focus:outline-none">
          Reset to defaults
        </button>
      </div>
      <p aria-live="polite" className={NOTE}>{log}</p>
      <dialog ref={dialog} aria-labelledby={`${id}-ask`} className="m-auto w-full max-w-md bg-[#222222] p-6 text-white backdrop:bg-black/80">
        <p id={`${id}-ask`} className="mb-4">Reset all settings?</p>
        <div className="flex flex-wrap gap-2">
          <Button onClick={() => dialog.current?.close()}>Keep them</Button>
          <Button variant="danger" onClick={() => { dialog.current?.close(); setSettings(DEFAULTS); setLog('reset: the page is loaded again with the defaults'); }}>Reset</Button>
        </div>
      </dialog>
    </div>
  );
}

/** What the parts of a page do: a term and its explanation, one under the other on a narrow screen. */
function Parts({ items }: { items: readonly (readonly [string, React.ReactNode])[] }) {
  return (
    <dl className="my-4 border border-metro-border bg-metro-card">
      {items.map(([part, text]) => (
        <div key={part} className="grid gap-x-4 gap-y-1 border-b border-metro-border-subtle px-4 py-2.5 last:border-b-0 sm:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]">
          <dt className="font-mono text-[12.5px] leading-relaxed text-metro-text [overflow-wrap:anywhere]">{part}</dt>
          <dd className="text-[13.5px] leading-relaxed text-metro-text-body">{text}</dd>
        </div>
      ))}
    </dl>
  );
}

export default function Tutorial() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Tutorial"
        title="Build three screens"
        lead="A pause menu, a HUD and a settings screen. Each one adds a few new ideas to the one before, and each works with mouse, keyboard and gamepad."
        accent="#0078D7"
      />
      <P>
        First install HtmlUi and show one button, as in <DocLink to="getting-started">Getting started</DocLink>. For each screen:
        save the page in <InlineCode>Assets/StreamingAssets/ui</InlineCode>, add the C# to a GameObject with an{' '}
        <InlineCode>HtmlUiView</InlineCode>, and set the <strong className="text-metro-text">Page</strong> of the view to the file.
      </P>
      <ol className="my-4 grid gap-px border border-metro-border bg-metro-border sm:grid-cols-3">
        {[
          ['1 · Pause menu', 'Focus, one highlight, a way back'],
          ['2 · HUD', 'Values and a list from your game'],
          ['3 · Settings', 'Grid, slider, dropdown, dialog'],
        ].map(([title, text]) => (
          <li key={title} className="bg-metro-card p-4">
            <span className="block text-[12px] font-bold uppercase tracking-wider text-metro-text">{title}</span>
            <span className="block text-[13px] text-metro-text-secondary">{text}</span>
          </li>
        ))}
      </ol>

      <SectionHeader accent="#0078D7">Screen 1: pause menu</SectionHeader>
      <P>Two buttons, one highlight, and Escape goes back to the game. If you built it in Getting started, read on from “What the parts do”.</P>
      <PauseDemo />
      <CodeBlock code={PAUSE_HTML} language="html" />
      <CodeBlock code={PAUSE_CS} language="csharp" />
      <h3 className="mt-6 text-[13px] font-bold text-metro-text">What the parts do</h3>
      <Parts items={[
        ['<meta name="viewport" …>', <>You design for 1920 × 1080. HtmlUi scales the page to every other screen.</>],
        ['height: 100vh; display: flex', <>The body is as high as the screen, so that it can centre the menu.</>],
        ['button:focus', <>The one rule for the chosen button. The keyboard, the gamepad and the mouse all move the focus.</>],
        ['data-focus-on-hover', <>The mouse moves the focus too. Without it, the player could see two highlights.</>],
        ['autofocus', <>Resume has the focus when the page opens.</>],
        ['data-cancel="resume"', <>Escape and gamepad B click Resume.</>],
        ['view.Loaded += OnLoaded', <>Runs after every load. When you save the page, a new one is loaded, and its buttons must be connected again.</>],
      ]} />
      <P>
        <strong className="text-metro-text">Try it:</strong> add a Restart button between the two. Write the button with an{' '}
        <InlineCode>id</InlineCode>, and connect it in <InlineCode>OnLoaded</InlineCode>. The keys find it without any change.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'Closing the menu',
            wrong: <><InlineCode>view.enabled = false</InlineCode> unloads the page. The next pause loads it again.</>,
            right: <><InlineCode>view.Visible = false</InlineCode> hides it and keeps it ready. To open the menu, set it to <InlineCode>true</InlineCode>.</>,
          },
        ]}
      />

      <SectionHeader accent="#107C10">Screen 2: HUD</SectionHeader>
      <P>A HUD shows what your game knows: a speed, the health and a list of goals. The player never clicks it.</P>
      <HudDemo />
      <CodeBlock code={HUD_HTML} language="html" />
      <CodeBlock code={HUD_CS} language="csharp" />
      <h3 className="mt-6 text-[13px] font-bold text-metro-text">What the parts do</h3>
      <Parts items={[
        ['pointer-events: none', <>Clicks go through the HUD to the game.</>],
        ['position: absolute', <>Puts each box into its corner.</>],
        ['progress::before', <>The filled part of the bar. It follows the <InlineCode>value</InlineCode> attribute, from 0 to 1.</>],
        ['ClassList.Set("low", …)', <>C# only says that the health is low. The CSS decides that this means red and blinking.</>],
        ['<template id="goal">', <>One row of the list. It is not shown itself.</>],
        ['AddList("goal", …, g => g.Id, FillRow)', <>Makes one row for each goal. The id tells which row belongs to which goal.</>],
        ['list.Update(goals)', <>Call it whenever the goals change. It adds, moves, fills and removes only the rows that need it.</>],
      ]} />
      <P>
        Call <InlineCode>Show</InlineCode> and <InlineCode>Finish</InlineCode> from your game. Setting the same text or class again costs
        nothing, so <InlineCode>Show</InlineCode> can run in every frame.
      </P>
      <WrongRight
        pairs={[
          {
            title: 'Changing a list',
            wrong: <>Clear the box and build all rows again for each change. In a list with buttons or text fields, the player loses the focus and what was typed.</>,
            right: <>Keep the list that <InlineCode>AddList</InlineCode> returns, and call <InlineCode>Update</InlineCode>. Rows whose item is still there stay.</>,
          },
        ]}
      />

      <SectionHeader accent="#6B2C91">Screen 3: settings</SectionHeader>
      <P>Now the player changes values: a slider, a checkbox and a dropdown. A dialog asks before everything is reset.</P>
      <SettingsDemo />
      <CodeBlock code={SETTINGS_HTML} language="html" />
      <CodeBlock code={SETTINGS_CS} language="csharp" />
      <h3 className="mt-6 text-[13px] font-bold text-metro-text">What the parts do</h3>
      <Parts items={[
        ['grid-template-columns: 1fr 400px', <>Each row is a grid with two columns. All controls start at the same place, however long the label is.</>],
        ['.row:focus-within', <>Lights up the row whose control has the focus.</>],
        ['::before, ::after', <>The filled part and the thumb of the slider. <InlineCode>var(--value)</InlineCode> is its position from 0 to 1.</>],
        ['select, option', <>A dropdown. Enter or gamepad A opens the list and chooses; Escape or B closes it without a choice. <InlineCode>::picker(select)</InlineCode> is the open list.</>],
        ['input and change', <><InlineCode>input</InlineCode> arrives while the slider moves, so the player hears the volume. <InlineCode>change</InlineCode> arrives once, when it is time to save.</>],
        ['commandfor, command', <>Open and close the dialog with no C#.</>],
        ['data-cancel="keep"', <>In the dialog, Escape means the safe answer.</>],
      ]} />
      <WrongRight
        pairs={[
          {
            title: 'One of a few values',
            wrong: <>A slider from 0 to 2 for Low, Medium and High. The player has to guess what each position means.</>,
            right: <>A <InlineCode>&lt;select&gt;</InlineCode>, or radio buttons when there is room to show all choices.</>,
          },
          {
            title: 'Saving',
            wrong: <>Save in <InlineCode>input</InlineCode>. One pull at the slider then saves many times.</>,
            right: <>Preview in <InlineCode>input</InlineCode>, save in <InlineCode>change</InlineCode>.</>,
          },
        ]}
      />

      <SectionHeader accent="#0078D7" icon={<Check size={16} strokeWidth={1.5} />}>Check your screens</SectionHeader>
      <P>
        The command-line tool finds mistakes and shows each state without a click in Unity. Run it from the folder of the HtmlUi package:
      </P>
      <CodeBlock language="powershell" code={`$ui = "C:/MyGame/Assets/StreamingAssets/ui"

./Tools~/htmlui.ps1 check $ui/settings.html

# The pause menu with Quit chosen
./Tools~/htmlui.ps1 render $ui/pause.html -o pause.png --input "down wait:0.2"

# The HUD with low health
./Tools~/htmlui.ps1 render $ui/hud.html -o hud.png --class health:low --time 0.3

# The settings with the open dropdown, and with the dialog
./Tools~/htmlui.ps1 render $ui/settings.html -o quality.png --input "down down submit"
./Tools~/htmlui.ps1 render $ui/settings.html -o dialog.png --open sure`} />
      <P>
        A picture is taken at once, so a transition would show its first moment. <InlineCode>wait:0.2</InlineCode> as a step,
        or <InlineCode>--time 0.3</InlineCode> at the end, lets it run. The list of goals stays empty in the picture, because your
        C# does not run there.
      </P>
      <Procedure
        title="before you call a screen finished"
        steps={[
          <>Run <InlineCode>check</InlineCode> and fix each message.</>,
          <>Draw every state, also at <InlineCode>--size 1280x800</InlineCode> and <InlineCode>--size 2560x1080</InlineCode>.</>,
          <>Try the longest names, the largest numbers and the longest language.</>,
          <>In Unity, reach every control with the arrow keys alone.</>,
        ]}
        verify="no messages, no text that leaves its box, and always one visible highlight."
      />
      <Callout tone="blue" title="Something looks different?">
        <p>The symptom table in <DocLink to="diagnostics">Diagnostics &amp; CLI</DocLink> starts from what you see and names the cause.</p>
      </Callout>

      <SectionHeader accent="#00A5A5">
        <span className="flex flex-wrap items-center gap-2">Go on from here <Badge variant="green">three screens done</Badge></span>
      </SectionHeader>
      <ul className="my-3 list-disc space-y-1.5 pl-5 text-[14px] leading-relaxed text-metro-text-body">
        <li>Let the player move items: drag and drop in <DocLink to="input-focus">Input &amp; focus</DocLink>.</li>
        <li>Give panels and buttons a picture frame: <DocLink to="styling">Buttons &amp; textures</DocLink>.</li>
        <li>Show thousands of rows, tabs or another language: <DocLink to="patterns">Patterns</DocLink>.</li>
        <li>Lay out an inventory: <DocLink to="layout">Layout</DocLink>.</li>
      </ul>
      <div className="mt-4 flex flex-wrap gap-2">
        <Button asChild><DocLink to="showcase" className="no-underline">Copy a complete example <ArrowRight size={16} strokeWidth={1.5} /></DocLink></Button>
        <Button asChild variant="secondary"><DocLink to="full-guide" className="no-underline">Read the guide</DocLink></Button>
      </div>
    </div>
  );
}
