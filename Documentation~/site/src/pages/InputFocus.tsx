import * as React from 'react';
import { Gamepad2, Hand, Keyboard, MessageSquareQuote, MousePointer2, Zap } from 'lucide-react';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
import { InputDragDemo } from '@/components/docs/InputDragDemo';

const GRID = ['Resume', 'Restart', 'Options', 'Quit'] as const;
const COLUMNS = 2;

/** Which cell an arrow or WASD key leads to; the same cell at an edge. */
function neighbour(from: number, code: string): number {
  const column = from % COLUMNS;
  if ((code === 'ArrowRight' || code === 'KeyD') && column < COLUMNS - 1) return from + 1;
  if ((code === 'ArrowLeft' || code === 'KeyA') && column > 0) return from - 1;
  if ((code === 'ArrowDown' || code === 'KeyS') && from + COLUMNS < GRID.length) return from + COLUMNS;
  if ((code === 'ArrowUp' || code === 'KeyW') && from >= COLUMNS) return from - COLUMNS;
  return from;
}

function FocusGridDemo() {
  const refs = React.useRef<(HTMLButtonElement | null)[]>([]);
  const [focused, setFocused] = React.useState<number | null>(null);
  const [log, setLog] = React.useState('Point at a tile, then use the arrow keys or WASD, and Enter.');

  const onKeyDown = (e: React.KeyboardEvent, from: number) => {
    if (e.ctrlKey || e.metaKey || e.altKey || !/^(Arrow(Up|Down|Left|Right)|Key[WASD])$/.test(e.code)) return;
    e.preventDefault();
    const next = neighbour(from, e.code);
    refs.current[next]?.focus();
    setLog(next === from ? 'Nothing in that direction: the focus stays.' : `The focus is on "${GRID[next]}".`);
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
            onBlur={() => setFocused(null)}
            onMouseEnter={(e) => e.currentTarget.focus()}
            onClick={() => setLog(`click on "${label}". Enter and gamepad A send the same event.`)}
            onKeyDown={(e) => onKeyDown(e, i)}
            className={`flex h-20 items-end p-3 text-left text-[14px] font-bold uppercase tracking-wider transition-colors duration-150 focus:outline-none ${focused === i ? 'bg-[#FFB900] text-black' : 'bg-[#222222] text-white'}`}
          >
            {label}
          </button>
        ))}
      </div>
      <p aria-live="polite" className="mt-3 font-mono text-[11px] text-metro-text-secondary">{log}</p>
    </div>
  );
}

const SCREEN_HTML = `<!doctype html>
<html lang="en">
<head><title>Pause</title><meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center;
         background: rgba(0, 0, 0, .7); color: #fff; font: 32px sans-serif; }
  .menu { display: flex; flex-direction: column; gap: 16px; width: 480px; }
  button { height: 80px; padding: 0 32px; border: 0; background: #222; color: inherit;
           font: inherit; text-align: left; transition: transform .12s, background-color .12s; }
  button:focus { background: #ffb000; color: #000; transform: translateX(16px); outline: none; }
</style></head>
<body data-focus-on-hover data-cancel="resume">
  <div class="menu">
    <h1>Paused</h1>
    <button id="resume" autofocus data-nav-up="quit">Resume</button>
    <button id="options">Options</button>
    <button id="quit" data-nav-down="resume">Quit</button>
  </div>
</body>
</html>`;

const DRAG_HTML = `<!doctype html>
<html lang="en">
<head><title>Backpack</title><meta name="viewport" content="width=1920, height=1080">
<style>
  body { margin: 40px; display: flex; gap: 16px; background: #112; font: 28px sans-serif; }
  .slot { width: 120px; height: 120px; box-sizing: border-box; border: 3px solid #456; }
  .slot:focus { outline: none; border-color: #fff; }
  .item { height: 100%; color: #fff; background: #39406b; }
  .item:focus { outline: 4px solid #ffd23f; }

  .slot:drag-over  { border-color: #3fd0c9; background: #1f4a55; }   /* would take the drop */
  .item:dragging   { opacity: .3; }                                 /* stays at its place */
  .item:drag-image { box-shadow: 0 12px 24px #000; rotate: 4deg; }   /* follows the pointer */
</style></head>
<body>
  <div class="slot" tabindex="-1">
    <div class="item" data-kind="weapon" draggable="true" tabindex="0" autofocus>Sword</div>
  </div>
  <div class="slot" tabindex="-1"></div>
  <div class="slot" tabindex="-1" data-accepts="armor"></div>
</body>
</html>`;

const DRAG_CS = `using HtmlUi.Css;      // QuerySelector, QuerySelectorAll
using HtmlUi.Dom;      // Element

// In OnLoaded:
foreach (Element slot in page.Document.QuerySelectorAll(".slot"))
{
    slot.AddEventListener("dragover", e =>
    {
        bool isFree = slot.QuerySelector(".item") == null;
        bool fits = slot.GetAttribute("data-accepts") is not { } kind
                    || kind == e.Dragged.GetAttribute("data-kind");
        if (isFree && fits) e.PreventDefault();      // accept: a drop is welcome here
    });
    slot.AddEventListener("drop", e =>
    {
        slot.AppendChild(e.Dragged);                 // move the element
        // change the inventory of your game here too
    });
}`;

export default function InputFocus() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Input & focus"
        title="Input, focus and drag & drop"
        lead="Mouse, touch, keyboard and gamepad all work on every page without setup code. This page shows how the focus moves, how you steer it from HTML, which events reach C#, and how players drag things."
        accent="#107C10"
      />

      <SectionHeader accent="#107C10" icon={<Gamepad2 size={16} strokeWidth={1.5} />}>How the focus moves</SectionHeader>
      <P>
        One element at a time has the <em>focus</em>. It gets the keyboard and gamepad input. The arrow keys move the focus to the nearest
        control in that direction, and stop when there is none.
      </P>
      <FocusGridDemo />
      <DataTable
        head={['Player presses', 'What happens']}
        rows={[
          ['Arrows, WASD, d-pad, left stick', 'The focus goes to the nearest control; it does not wrap. When nothing has the focus, the first control gets it'],
          ['Tab, Shift+Tab', 'Next or previous control in the order of the page; wraps at the ends. A positive tabindex comes first'],
          ['Enter, Space, gamepad A', 'Clicks the control with the focus'],
          ['Escape, gamepad B', 'Clicks the button that data-cancel names'],
          ['G, gamepad X', 'Picks up something draggable'],
        ]}
      />
      <P>
        Buttons, inputs, selects and links with an <InlineCode>href</InlineCode> can have the focus. Controls that are hidden, disabled or
        behind an open dialog cannot. In a list made with <InlineCode>AddList</InlineCode> or <InlineCode>AddVirtualList</InlineCode>, up
        and down go through all rows before they leave the list.
      </P>
      <P>
        Two controls use some of these keys themselves. A slider moves with left and right, so up and down leave it. A text field keeps
        letters and left and right while it is edited; see <DocLink to="forms">Forms &amp; controls</DocLink> for game keys during typing.
      </P>

      <SectionHeader accent="#0078D7" icon={<Keyboard size={16} strokeWidth={1.5} />}>Steer the focus from HTML</SectionHeader>
      <DataTable
        head={['Write', 'Effect']}
        rows={[
          ['autofocus', 'Has the focus when the page or the dialog opens'],
          ['data-focus-on-hover on <body> or <dialog>', 'The mouse moves the focus, so there is one highlight'],
          ['data-nav-up="id", also -down, -left, -right', 'Where the focus goes in that direction. "none" stops it. If the id cannot take the focus, the nearest control is used'],
          ['data-cancel="id" on <body> or <dialog>', 'Escape and gamepad B click that button'],
          ['tabindex="0"', 'Any element can have the focus'],
          ['tabindex="-1"', 'Only a click, C# or a drag brings the focus here'],
          ['<label for="id">', 'A click on the label clicks the control'],
          ['disabled', 'No focus, no clicks, no drag'],
        ]}
      />
      <CodeBlock language="html" code={SCREEN_HTML} />
      <P>
        Here <InlineCode>data-nav-up</InlineCode> and <InlineCode>data-nav-down</InlineCode> make the menu wrap from the last button to the
        first. Leave these attributes out where the nearest control is already the right one.
      </P>

      <SectionHeader accent="#6B2C91" icon={<MousePointer2 size={16} strokeWidth={1.5} />}>Show one highlight, not two</SectionHeader>
      <P>
        When you style <InlineCode>:hover</InlineCode> and <InlineCode>:focus</InlineCode> separately, the mouse can rest on one button
        while the focus is on another. The player then sees two highlights. Choose one of these:
      </P>
      <DataTable
        head={['Screen', 'Write', 'Style']}
        rows={[
          ['Menus and most screens', 'data-focus-on-hover on <body>', ':focus only'],
          ['The focus itself chooses something, for example it shows a preview', 'no data-focus-on-hover', ':hover for the mouse, :focus-visible for keys and gamepad'],
        ]}
      />

      <SectionHeader accent="#E81123" icon={<MessageSquareQuote size={16} strokeWidth={1.5} />}>Dialogs and the back key</SectionHeader>
      <P>
        An open <InlineCode>&lt;dialog&gt;</InlineCode> takes the focus and blocks everything behind it. When it closes, the focus goes back
        to where it was. Escape and gamepad B first send <InlineCode>cancel</InlineCode> to the open dialog, or to{' '}
        <InlineCode>&lt;body&gt;</InlineCode> when none is open. Unless a listener calls <InlineCode>PreventDefault()</InlineCode>, they
        then click the button that <InlineCode>data-cancel</InlineCode> names. A dialog without <InlineCode>data-cancel</InlineCode> just
        closes. The recipe is on the <DocLink to="patterns">Patterns page</DocLink>.
      </P>
      <Callout tone="orange" title="Several views at once">
        <p>
          A dialog blocks only its own page. Every visible <InlineCode>HtmlUiView</InlineCode> gets input. Set{' '}
          <InlineCode>InputEnabled = false</InlineCode> on the views behind the front one.
        </p>
      </Callout>

      <SectionHeader accent="#D83B01" icon={<Zap size={16} strokeWidth={1.5} />}>Events</SectionHeader>
      <DataTable
        head={['Event', 'When', 'Reaches the parents']}
        rows={[
          ['click', 'Pointer, Enter, Space or gamepad A on a control', 'yes'],
          ['input', 'A value changes: slider moves, text is typed, option or box is chosen', 'yes'],
          ['change', 'The change is finished', 'yes'],
          ['cancel', 'Escape or gamepad B, on the open dialog or <body>', 'yes'],
          ['close', 'The dialog was closed by a button or the back key', 'no'],
          ['focus, blur', 'The element gets or loses the focus', 'no'],
          ['scroll', 'The box was scrolled', 'no'],
          ['pointerdown, pointerup, pointermove', 'Raw pointer. No pointermove while something is dragged', 'yes'],
          ['pointerenter, pointerleave', 'The pointer comes to the element or leaves it', 'no'],
          ['dragstart, dragenter, dragover, dragleave, drop, dragend', 'Something draggable is moved, see below', 'yes'],
        ]}
      />
      <CodeBlock language="csharp" code={`page.Get("buy").OnClick(() => Buy());                 // short form for click

page.Get("map").AddEventListener("pointerdown", e =>
{
    if (e.Button == 0) PlaceMarker(e.X, e.Y);         // CSS px from the top left corner of the page
});

// One listener for many children: the event comes up from the button.
page.Get("toolbar").AddEventListener("click", e => Use(e.Target.Id));

// For sounds, on the whole page:
page.FocusChanged += _ => PlayFocusSound();
page.Activated += _ => PlayConfirmSound();`} />
      <P>
        <InlineCode>e.PreventDefault()</InlineCode> stops what the page would do next. In <InlineCode>click</InlineCode> that is the command
        of a button, in <InlineCode>pointerdown</InlineCode> the click, the focus and the drag.{' '}
        <InlineCode>e.StopPropagation()</InlineCode> keeps the event from the parents. A <InlineCode>value</InlineCode> or{' '}
        <InlineCode>open</InlineCode> attribute that you set from C# sends no event.
      </P>

      <SectionHeader accent="#00A5A5" icon={<Hand size={16} strokeWidth={1.5} />}>Drag and drop</SectionHeader>
      <P>
        Try it: drag an item with the mouse. Then do the same with the keyboard. Focus an item, press G, move with the arrows, and drop
        with Enter. Hand takes only weapons and Body only armor.
      </P>
      <InputDragDemo />
      <P>
        The browser demo imitates the keyboard and gamepad part, which browsers do not have. In HtmlUi both ways send the same events, so
        your code handles them once.
      </P>
      <Procedure
        title="let the player move items between slots"
        steps={[
          <>Write <InlineCode>draggable="true"</InlineCode> and <InlineCode>tabindex="0"</InlineCode> on each item, and <InlineCode>tabindex="-1"</InlineCode> on each slot. A slot is then a stop during a drag and not otherwise.</>,
          <>Listen to <InlineCode>dragover</InlineCode> on each slot. Call <InlineCode>PreventDefault()</InlineCode> when the slot can take <InlineCode>e.Dragged</InlineCode>. Without that call, nothing can be dropped there.</>,
          <>Move the element in <InlineCode>drop</InlineCode>, and change the inventory of your game too.</>,
          <>Style <InlineCode>:dragging</InlineCode>, <InlineCode>:drag-over</InlineCode> and <InlineCode>:drag-image</InlineCode>.</>,
        ]}
        verify="the item fades at its old place, a copy follows the pointer, and only a slot that accepts lights up. After the drop, the item has the focus."
      />
      <CodeBlock language="html" code={DRAG_HTML} />
      <CodeBlock language="csharp" code={DRAG_CS} />

      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">The events of a drag</h3>
      <DataTable
        head={['Event', 'Sent to', 'When']}
        rows={[
          ['dragstart', 'the item', 'The press moved 4 px, or a key picked it up. PreventDefault() forbids the drag'],
          ['dragenter, dragleave', 'what is under it', 'The drag comes to an element or leaves it'],
          ['dragover', 'what is under it', 'After dragenter and on every move. PreventDefault() accepts a drop'],
          ['drop', 'what is under it', 'It was let go at a place that accepts'],
          ['dragend', 'the item', 'Always the last one. e.Dropped is false when the drag was cancelled or refused'],
        ]}
      />
      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">The three states</h3>
      <DataTable
        head={['State', 'Is']}
        rows={[
          [':dragging', 'The item that stays at its place while it is dragged'],
          [':drag-over', 'What would take a drop now: the element that accepts, and those between it and the pointer'],
          [':drag-image', 'The copy that follows the pointer. It lies above everything and is never cut off'],
        ]}
      />
      <P>
        These states exist only in HtmlUi. Give each one its own rule, as above: a browser ignores a whole rule when it does not know one of
        its selectors.
      </P>
      <h3 className="mb-2 mt-6 text-[15px] font-bold text-metro-text">With keyboard and gamepad</h3>
      <DataTable
        head={['Key', 'During a drag']}
        rows={[
          ['G, gamepad X', 'Picks up the item with the focus, or the first one inside it. Pressed again, puts it down'],
          ['Arrows, stick, Tab', 'Go to the next place: a focusable element with a dragover listener on it or around it. Nothing else can be reached'],
          ['Enter, Space, gamepad A', 'Puts the item down'],
          ['Escape, gamepad B', 'Gives up the drag. An open dialog stays open'],
        ]}
      />
      <P>
        From C#, <InlineCode>page.DraggedElement</InlineCode> is the item on its way, or null, and <InlineCode>page.CancelDrag()</InlineCode>{' '}
        ends the drag. A drag also ends when the item is removed or disabled, or when a dialog opens. If you wrote your own{' '}
        <InlineCode>IHtmlUiInputSource</InlineCode>, implement <InlineCode>GrabPressed</InlineCode>; without it only the pointer can drag.
      </P>

      <SectionHeader accent="#107C10">Test it without Unity</SectionHeader>
      <CodeBlock language="powershell" code={`./Tools~/htmlui.ps1 render pause.html -o focus.png --input "down wait:0.2"
./Tools~/htmlui.ps1 render pause.html -o wrap.png --input "up wait:0.2"
./Tools~/htmlui.ps1 render backpack.html -o drag.png --input "drag:100,100,260,130"`} />
      <P>
        The first picture shows Options with the highlight, the second shows Quit.{' '}
        <InlineCode>wait:0.2</InlineCode> lets the transition finish. The third holds the sword over the second slot. The
        command line runs no C#, so no slot accepts the drop there and <InlineCode>:drag-over</InlineCode> does not show.
      </P>

      <WrongRight
        pairs={[
          {
            title: 'A clickable div',
            wrong: <><InlineCode>OnClick</InlineCode> on a <InlineCode>div</InlineCode>. The mouse can use it, the gamepad cannot.</>,
            right: <>A <InlineCode>button</InlineCode>. When it must be another element, add <InlineCode>tabindex="0"</InlineCode> and a <InlineCode>:focus</InlineCode> style.</>,
          },
          {
            title: 'Nothing can be dropped',
            wrong: <>Only a <InlineCode>drop</InlineCode> listener on the slot. It is never called.</>,
            right: <>A <InlineCode>dragover</InlineCode> listener that calls <InlineCode>PreventDefault()</InlineCode>, and then <InlineCode>drop</InlineCode>.</>,
          },
          {
            title: 'dragover on the whole page',
            wrong: <>One <InlineCode>dragover</InlineCode> listener on <InlineCode>&lt;body&gt;</InlineCode>. Every control of the page becomes a stop for the arrow keys.</>,
            right: <>Listeners on the slots, or one on the box around them.</>,
          },
        ]}
      />
      <P>
        The gallery has a <DocLink to="showcase">complete inventory with drag and drop</DocLink>. All events and members are in the{' '}
        <DocLink to="api-reference">C# API reference</DocLink>.
      </P>
    </div>
  );
}
