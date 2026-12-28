import * as React from 'react';
import { Gamepad2, Keyboard } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';

const GRID = ['Resume', 'Restart', 'Options', 'Quit'] as const;

function FocusGridDemo() {
  const refs = React.useRef<(HTMLButtonElement | null)[]>([]);
  const [log, setLog] = React.useState('Hover a tile (focus follows the mouse), then use ← ↑ → ↓ and Enter. This is the same spatial rule HtmlUi applies to pad/keyboard.');
  // One highlight, like data-focus-on-hover: hovering moves real focus.
  const [focused, setFocused] = React.useState<number | null>(null);

  const move = (from: number, key: string) => {
    const col = 2;
    const rowCount = Math.ceil(GRID.length / col);
    const row = Math.floor(from / col);
    const c = from % col;
    let next = from;
    // Directional moves stop at row/column edges (no wrap).
    if (key === 'ArrowRight' || key === 'KeyD') next = c < col - 1 && from + 1 < GRID.length ? from + 1 : from;
    if (key === 'ArrowLeft' || key === 'KeyA') next = c > 0 ? from - 1 : from;
    if (key === 'ArrowDown' || key === 'KeyS') next = row < rowCount - 1 ? Math.min(from + col, GRID.length - 1) : from;
    if (key === 'ArrowUp' || key === 'KeyW') next = row > 0 ? from - col : from;
    if (next !== from) {
      refs.current[next]?.focus();
      setLog(`focus → "${GRID[next]}" (no wrap, nearest control in that direction)`);
    }
  };

  return (
    <div className="my-4 border border-metro-border bg-metro-card p-5">
      <div className="grid max-w-sm grid-cols-2 gap-px border border-metro-border bg-metro-border">
        {GRID.map((label, i) => (
          <button
            key={label}
            ref={(el) => { refs.current[i] = el; }}
            type="button"
            onFocus={() => setFocused(i)}
            onMouseEnter={(e) => e.currentTarget.focus()}
            onClick={() => setLog(`"${label}" activated — click / Enter / gamepad A all land here`)}
            onKeyDown={(e) => { if (e.key.startsWith('Arrow')) { e.preventDefault(); move(i, e.key); } if (['KeyW', 'KeyA', 'KeyS', 'KeyD'].includes(e.code)) { e.preventDefault(); move(i, e.code); } }}
            className={`flex h-20 flex-col items-start justify-between p-3 text-left transition-colors duration-150 focus:outline-none ${focused === i ? 'bg-[#FFB900] text-black' : 'bg-[#222222] text-white'}`}
          >
            <span className="text-[14px] font-bold uppercase tracking-wider">{label}</span>
            <span className={`font-mono text-[10px] ${focused === i ? 'text-black/60' : 'text-metro-text-disabled'}`}>{i === 0 ? 'autofocus' : `cell ${i}`}</span>
          </button>
        ))}
      </div>
      <p className="mt-3 font-mono text-[11px] text-metro-text-secondary">{log}</p>
    </div>
  );
}

export default function InputFocus() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Input & focus"
        title="Input, focus and navigation"
        lead="Make every control reachable with the keyboard and gamepad. Style :focus as clearly as :hover, or a gamepad player cannot see the current control. Try the grid below with the arrow keys."
        accent="#107C10"
      />

      <SectionHeader accent="#107C10" icon={<Gamepad2 size={16} strokeWidth={1.5} />}>Make a control reachable, step by step</SectionHeader>
      <Procedure
        title="pad-proof a button"
        steps={[
          <>Use a real <InlineCode>button</InlineCode>, input or link. A click handler on a <InlineCode>div</InlineCode> cannot take focus, so keyboard and gamepad players cannot reach it.</>,
          <>Style <InlineCode>:focus</InlineCode> as clearly as <InlineCode>:hover</InlineCode>. Use a background change, a scale transform, or an outline.</>,
          <>Put one <InlineCode>autofocus</InlineCode> where the player should land; add <InlineCode>data-nav-*</InlineCode> only where the nearest-control guess is wrong.</>,
          <>Check every stop with arrows alone, then run <InlineCode>render --input "right submit"</InlineCode> outside Unity.</>,
        ]}
        verify="every control is reachable by arrows/WASD/stick, the focused one is always visible, and Escape lands where a player expects."
      />

      <SectionHeader accent="#107C10" icon={<Gamepad2 size={16} strokeWidth={1.5} />}>Spatial navigation, live</SectionHeader>
      <FocusGridDemo />
      <P>
        The arrow keys and the stick move focus to the nearest control in that direction. Focus does not wrap at the edge. Tab and
        Shift+Tab follow document order. Enter, Space and gamepad A activate the focused control. Escape and gamepad B cancel. The engine
        only considers controls that are visible, enabled and inside the modal scope. Detached, disabled, hidden or covered elements cannot
        take focus.
      </P>

      <SectionHeader accent="#0078D7" icon={<Keyboard size={16} strokeWidth={1.5} />}>Attributes that control focus</SectionHeader>
      <DataTable
        head={['Write', 'Effect', 'Notes']}
        rows={[
          ['autofocus', 'Focus on page/dialog open', 'One per scope; dialogs autofocus into themselves'],
          ['data-focus-on-hover (body/dialog)', 'Mouse moves focus — one highlight', 'Leave out when focus itself selects; then style :hover instead'],
          ['data-nav-up/down/left/right="id"', 'Explicit neighbour; "none" = nowhere', 'Hints are validated (0.1.2); without them, nearest control wins'],
          ['data-cancel="id" (body/dialog)', 'Escape/B clicks that button', 'request-close is cancelable; the button’s OnClick still runs'],
          ['commandfor + command', 'show-modal / close without code', 'Commands run through ElementCommands before/after your handlers'],
          ['tabindex="0" / "-1"', 'Make focusable / click-or-C#-only', '-1 drops out of Tab and arrow order entirely'],
          ['<label for="id">', 'Click forwards to the control', 'Respects modal scope, shown and disabled state; dispatches a real click'],
          ['<form> + button', 'Enter in a field clicks the button', 'Other buttons in the form need type="button"'],
        ]}
      />
      <CodeBlock language="html" code={`<body data-focus-on-hover data-cancel="resume">
  <button id="resume" autofocus>Resume</button>
  <button id="video" data-nav-right="none">Video</button>
  <button id="quit" data-nav-up="resume">Quit</button>
</body>`} />

      <SectionHeader accent="#6B2C91">Mouse vs focus: one highlight, the HtmlUi way</SectionHeader>
      <P>
        HtmlUi demos (and the pages they teach) use <strong className="text-metro-text">focus-follows-mouse</strong>:{' '}
        <InlineCode>data-focus-on-hover</InlineCode> moves real focus under the pointer, so hover and focus are the same ring and menus behave
        exactly like gamepad navigation. Style <InlineCode>:focus</InlineCode> strongly; do not add a separate <InlineCode>:hover</InlineCode> paint on top —
        if hover paints a background while focus only draws an outline, the player sees two highlights at once. Every interactive demo on this
        site follows the same rule: hover a tile and focus (and its highlight) moves with you.
      </P>

      <SectionHeader accent="#D83B01">Events you can hook</SectionHeader>
      <DataTable
        head={['Event', 'When', 'Bubbles']}
        rows={[
          ['click', 'Pointer, Enter/Space, gamepad A', 'yes'],
          ['input', 'Value changing (slider drag, typing)', 'yes'],
          ['change', 'Value finished (release, blur, Enter)', 'yes'],
          ['focus / blur', 'Element gains/loses focus', 'no'],
          ['cancel', 'Escape/B on dialog or body', '—'],
          ['close', 'Dialog closed', '—'],
          ['scroll', 'A box scrolled', 'yes'],
          ['pointerdown/up/enter/leave', 'Raw pointer', 'enter/leave: no'],
        ]}
      />
      <CodeBlock language="csharp" code={`page.FocusChanged  += el => PlayFocusSound();
page.HoverChanged  += el => { /* el == null when the mouse leaves */ };
page.Activated     += el => PlayConfirmSound();
e.AddEventListener("click", ev => { ev.PreventDefault(); ev.StopPropagation(); });`} />

      <SectionHeader accent="#E81123">Modal scope and the back key</SectionHeader>
      <P>
        An open dialog blocks everything behind it. Focus stays inside, Tab and the arrows cycle within the dialog, and clicks behind it do
        not land. Escape and gamepad B click the <InlineCode>data-cancel</InlineCode> button and fire <InlineCode>cancel</InlineCode> on the
        dialog. You can cancel that action with <InlineCode>PreventDefault()</InlineCode>. Since 0.1.2, a dialog under{' '}
        <InlineCode>display: none</InlineCode> no longer blocks input. Do not rely on that behaviour. Keep an open dialog in the open state.
      </P>
      <Callout tone="orange" title="While typing, the field receives keyboard input">
        <p>
          Letters and the left and right arrow keys go to the <InlineCode>EditedField</InlineCode>. Arrows stop moving focus. Check{' '}
          <InlineCode>page.EditedField != null</InlineCode> before you act on your own game keys. Since 0.1.2, held keys cannot pull focus
          out of a text field.
        </p>
      </Callout>
      <div className="my-4 flex flex-wrap gap-2 items-center">
        <Badge variant="green">arrows/WASD/stick — move</Badge>
        <Badge variant="blue">Tab — document order</Badge>
        <Badge variant="purple">Enter/A — activate</Badge>
        <Badge variant="red">Esc/B — cancel</Badge>
        <Badge variant="neutral">no wrap at edges</Badge>
      </div>

      <WrongRight
        pairs={[
          {
            title: 'Reachable control',
            wrong: <>A click handler on a <InlineCode>div</InlineCode> — it cannot take focus, so keyboard and gamepad players can never reach it.</>,
            right: <>A real <InlineCode>button</InlineCode>, <InlineCode>input</InlineCode> or link, with <InlineCode>:focus</InlineCode> styled as clearly as <InlineCode>:hover</InlineCode>.</>,
          },
          {
            title: 'One highlight, not two',
            wrong: <>Hover paints a background <em>and</em> focus draws an outline (or <InlineCode>data-focus-on-hover</InlineCode> plus separate <InlineCode>:hover</InlineCode> styling) — the player sees two highlights at once, and a demo whose “focused” item is painted before anything is focused teaches the wrong model.</>,
            right: <>Focus-follows-mouse (<InlineCode>data-focus-on-hover</InlineCode>, style <InlineCode>:focus</InlineCode>): hovering moves real focus, one highlight only. Nothing looks focused until focus actually lands there.</>,
          },
          {
            title: 'Game keys while typing',
            wrong: <><InlineCode>if (wasdPressed) MovePlayer();</InlineCode> — letters typed into a field also walk the character; held keys can yank focus out.</>,
            right: <><InlineCode>if (page.EditedField == null &amp;&amp; wasdPressed) MovePlayer();</InlineCode> Held keys cannot pull focus out of a text field (0.1.2).</>,
          },
          {
            title: 'Navigation hints',
            wrong: <>Hand-rolling focus order in C# (next/prev indices) or trusting nearest-control where the layout is a deliberate graph.</>,
            right: <>Nearest control by default; <InlineCode>data-nav-*</InlineCode> only where the guess is wrong (<InlineCode>"none"</InlineCode> = nowhere; hints are validated since 0.1.2).</>,
          },
        ]}
      />

      <SectionHeader accent="#107C10">Worked example — a pad-proof screen, whole</SectionHeader>
      <P>Every attribute from the table above, in one page. Copy it, then remove one attribute at a time and feel what breaks.</P>
      <CodeBlock language="html" code={`<!doctype html>
<html lang="en">
<head><title>Pause</title><meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center;
         background: rgba(0,0,0,.7); color: #fff; font: 32px sans-serif; }
  .menu { display: flex; flex-direction: column; gap: 16px; width: 480px; }
  button { border: 0; background: none; color: inherit; font: inherit;
           height: 80px; padding: 0 32px; background: #222222; text-align: left;
           transition: transform .12s, background-color .12s; }
  button:focus { background: #ffb000; color: #000; transform: translateX(16px); }
</style></head>
<body data-focus-on-hover data-cancel="resume">
  <form class="menu">
    <h1>Paused</h1>
    <button id="resume" autofocus>Resume</button>
    <button id="video" type="button" data-nav-right="none">Video</button>
    <button id="quit" type="button" data-nav-up="resume">Quit</button>
  </form>
</body>
</html>`} />
      <Procedure
        title="verify pad reachability"
        steps={[
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> — silent. Then <InlineCode>render --input "right submit"</InlineCode> and <InlineCode>--input "submit cancel"</InlineCode> from the CLI.</>,
          <>In Unity, put the pad down: arrows/WASD/stick only. Every control must be reachable, the focused one always visible, Escape must click Resume.</>,
          <>Confirm the edge rules: focus stops at row boundaries (no wrap); Tab follows document order; Enter/Space/gamepad A activate.</>,
          <>Open a dialog over the screen and confirm nothing behind it takes input until it closes (focus returns to the trigger).</>,
        ]}
        verify="arrows alone reach everything, one highlight at a time, Escape lands on Resume, and the dialog traps focus until closed."
      />
      <CodeBlock language="csharp" code={`// Sound hooks — events fire after all state has changed, so handlers may re-enter the page:
page.FocusChanged  += el => PlayFocusSound();
page.HoverChanged  += el => { /* el == null when the mouse leaves */ };
page.Activated     += el => PlayConfirmSound();

// Stop the page's next action, or keep it from the parents:
e.AddEventListener("click", ev => { ev.PreventDefault(); ev.StopPropagation(); });`} />
    </div>
  );
}
