import { CodeBlock, DocLink, InlineCode, P, PageHeader, Procedure, SectionHeader } from '@/components/docs';
import { IntroExample } from '@/components/docs/IntroExample';
import { DRAG_CS, GRID_CS, SELECT_CS } from '@/components/docs/IntroSnippets';
import inventoryGridHtml from '@/content/examples/inventory-grid.html?raw';
import dragInventoryHtml from '@/content/examples/drag-inventory.html?raw';
import selectHtml from '@/content/examples/select.html?raw';
import panelFramesHtml from '@/content/examples/panel-frames.html?raw';
import menuHtml from '@/content/examples/menu.html?raw';
import settingsHtml from '@/content/examples/settings.html?raw';
import hudHtml from '@/content/examples/hud.html?raw';

/* The seven pages of Documentation~/examples. Pictures come from the
   command-line renderer and sources from the repository (sync-docs.mjs),
   so nothing here is a copy that can go stale. */

const FONTS = <>the <InlineCode>fonts</InlineCode> folder</>;

const OVERVIEW = [
  { name: 'inventory-grid', label: 'Inventory grid', use: 'Slots, big items, details panel' },
  { name: 'drag-inventory', label: 'Drag and drop', use: 'Move items between places' },
  { name: 'select', label: 'Dropdowns', use: 'One choice out of many' },
  { name: 'panel-frames', label: 'Picture frames', use: 'One picture around any box' },
  { name: 'menu', label: 'Main menu', use: 'Buttons in a centred column' },
  { name: 'settings', label: 'Settings', use: 'Sliders, checkbox, text field' },
  { name: 'hud', label: 'HUD', use: 'Bars and slots over the game' },
] as const;

const FRAME_CSS = `.frame {
  border: 32px solid #96622a;                              /* the space for the frame, and what shows without the picture */
  border-image: url(panel-frame.png) 32 fill round;        /* after border, because border removes it */
}
.thick { border-width: 64px; }                             /* same picture, drawn at twice the size */`;

function Overview() {
  return (
    <nav aria-label="Examples on this page" className="my-6 grid grid-cols-2 gap-px border border-metro-border bg-metro-border sm:grid-cols-3">
      {OVERVIEW.map((e) => (
        <button
          key={e.name}
          type="button"
          onClick={() => document.getElementById(`example-${e.name}`)?.scrollIntoView({ block: 'start' })}
          className="bg-metro-card text-left transition-colors duration-150 hover:bg-metro-card-hover focus-visible:shadow-[inset_0_0_0_2px_#0078D7] focus-visible:outline-none"
        >
          <span className="block p-1"><img src={`images/${e.name}.png`} alt="" width={1920} height={1080} className="block h-auto w-full" /></span>
          <span className="block px-3 pt-1 text-[12px] font-bold uppercase tracking-wider text-metro-text">{e.label}</span>
          <span className="block px-3 pb-3 text-[12px] leading-snug text-metro-text-secondary">{e.use}</span>
        </button>
      ))}
    </nav>
  );
}

export default function Showcase() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Examples"
        title="Examples gallery"
        lead="Seven complete pages to copy. Each has the picture that HtmlUi draws, what you can learn from it, the C# that connects it, and the full source."
        accent="#0078D7"
      />
      <P>
        The command-line renderer of HtmlUi drew every picture here; no browser was involved. The pages are in{' '}
        <InlineCode>Documentation~/examples</InlineCode>, and the tests load each of them and fail when one gives a message.
      </P>
      <Overview />

      <IntroExample
        name="inventory-grid" title="Inventory grid" accent="#0078D7" since="0.1.4" source={inventoryGridHtml}
        alt="An inventory: a grid of square slots where the shield covers two by two cells, next to a panel with details about the rope"
        purpose={<>A whole screen made of CSS grids: one for the page, one for the slots and one for the details.</>}
        teaches={[
          <><InlineCode>repeat(auto-fill, minmax(130px, 1fr))</InlineCode> makes as many equal columns as fit. You never count them.</>,
          <><InlineCode>grid-column: span 2; grid-row: span 2</InlineCode> gives the shield four cells. The other slots flow around it.</>,
          <><InlineCode>grid-template-rows: auto 1fr auto</InlineCode> keeps the title and the key hints at their own height and gives the rest to the slots.</>,
          <><InlineCode>grid-column: 1 / -1</InlineCode> stretches a heading over all columns of the details.</>,
          <><InlineCode>min-height: 0; overflow-y: auto</InlineCode> lets the slots scroll when there are more than fit.</>,
        ]}
        needs={FONTS}
      >
        <P>
          To show the items of your game, give the <InlineCode>.slots</InlineCode> box the id <InlineCode>slots</InlineCode>, and move one
          slot, with a <InlineCode>.name</InlineCode> and a <InlineCode>.count</InlineCode> inside, into{' '}
          <InlineCode>&lt;template id="slot"&gt;</InlineCode>. Then <InlineCode>AddList</InlineCode> keeps the slots in step with your items:
        </P>
        <CodeBlock code={GRID_CS} language="csharp" />
        <P>Read on: <DocLink to="layout">Layout</DocLink> explains grids, <DocLink to="patterns">Patterns</DocLink> explains lists.</P>
      </IntroExample>

      <IntroExample
        name="drag-inventory" title="Drag and drop" accent="#107C10" since="0.1.4" source={dragInventoryHtml}
        alt="A backpack and two equipment slots. The sword is on its way to the hand slot, and a faded copy stays in the backpack"
        purpose={<>Items that move between a backpack and the equipment, by mouse, keyboard or gamepad.</>}
        teaches={[
          <><InlineCode>draggable="true"</InlineCode> makes an element movable. <InlineCode>tabindex="0"</InlineCode> lets the gamepad reach it.</>,
          <>Every slot has <InlineCode>tabindex="-1"</InlineCode>: it is a place to go during a drag, and no stop otherwise.</>,
          <><InlineCode>:dragging</InlineCode> styles the item that stays behind, <InlineCode>:drag-image</InlineCode> the copy at the pointer, and <InlineCode>:drag-over</InlineCode> the slot that would take it.</>,
          <>G or gamepad X picks up, the arrows choose a slot, Enter or A puts down, and Escape or B cancels.</>,
        ]}
        needs={FONTS}
        renderOptions='--input "drag:466,457,1200,487"'
      >
        <P>
          The page does not know what fits where. Your code accepts a place in <InlineCode>dragover</InlineCode> and moves the item in{' '}
          <InlineCode>drop</InlineCode>. The picture has no such code behind it, so no slot lights up there.
        </P>
        <CodeBlock code={DRAG_CS} language="csharp" />
        <P>Read on, and try it in the browser: <DocLink to="input-focus">Input &amp; focus</DocLink>.</P>
      </IntroExample>

      <IntroExample
        name="select" title="Dropdowns" accent="#6B2C91" since="0.1.4" source={selectHtml}
        alt="Display settings with the resolution list open. The chosen 1920 by 1080 is highlighted, and the list reaches over the edge of the panel"
        purpose={<>Display settings with four <InlineCode>&lt;select&gt;</InlineCode> controls that look like the rest of the game.</>}
        teaches={[
          <><InlineCode>::picker(select)</InlineCode> is the open list, <InlineCode>::picker-icon</InlineCode> the arrow, and <InlineCode>:open</InlineCode> the select while its list is open.</>,
          <><InlineCode>option:focus</InlineCode> is the highlight and <InlineCode>option:checked</InlineCode> the present choice. Style both, because they can be different rows.</>,
          <>The list lies above the page: the <InlineCode>overflow: hidden</InlineCode> of the panel does not cut it.</>,
          <><InlineCode>max-height</InlineCode> on the list makes a long one scroll. Disabled options are skipped.</>,
          <><InlineCode>appearance: base-select</InlineCode> is for browsers, so that the page looks alike there.</>,
        ]}
        needs={FONTS}
        renderOptions="--input submit"
      >
        <CodeBlock code={SELECT_CS} language="csharp" />
        <P>Read on, and try it in the browser: <DocLink to="forms">Forms &amp; controls</DocLink>.</P>
      </IntroExample>

      <IntroExample
        name="panel-frames" title="Picture frames" accent="#D83B01" since="0.1.4" source={panelFramesHtml}
        alt="A quest panel, two buttons, four slots and three wide panels, all with the same golden frame, and one box with a rainbow gradient as its frame"
        purpose={<>One picture of 96 × 96 pixels frames a quest log, buttons and item slots of any size.</>}
        teaches={[
          <>The <InlineCode>32</InlineCode> in <InlineCode>border-image</InlineCode> says how far from each edge the picture is cut. The corners keep their shape, and the sides fill the space between.</>,
          <><InlineCode>border-width</InlineCode> alone makes the frame thinner or thicker.</>,
          <><InlineCode>round</InlineCode> repeats whole tiles, <InlineCode>stretch</InlineCode> pulls one tile long, and <InlineCode>fill</InlineCode> also draws the middle.</>,
          <><InlineCode>border-image-outset</InlineCode> draws the frame outside the box without moving anything.</>,
          <>A gradient works in place of a picture.</>,
        ]}
        needs={<><InlineCode>panel-frame.png</InlineCode> and {FONTS}</>}
      >
        <CodeBlock code={FRAME_CSS} language="css" />
        <P>Read on: <DocLink to="styling">Buttons &amp; textures</DocLink>.</P>
      </IntroExample>

      <IntroExample
        name="menu" title="Main menu" accent="#0078D7" source={menuHtml}
        alt="The title Star Garden over three buttons. Play has the focus: it is larger, pink and has a shadow"
        purpose={<>The smallest useful screen: a title and three buttons.</>}
        teaches={[
          <>A flex column with <InlineCode>align-items</InlineCode> and <InlineCode>justify-content</InlineCode> set to <InlineCode>center</InlineCode>, on a body that is as high as the screen.</>,
          <><InlineCode>button:focus</InlineCode> is the only highlight. <InlineCode>scale</InlineCode> makes the button larger without moving the others.</>,
          <><InlineCode>autofocus</InlineCode> gives the gamepad a place to start.</>,
        ]}
        needs={FONTS}
      >
        <P>
          Give each button an <InlineCode>id</InlineCode> and connect it with <InlineCode>OnClick</InlineCode>, as in{' '}
          <DocLink to="tutorials">screen 1 of the tutorial</DocLink>. For a larger menu with a splash screen and a quit dialog, see
          the <DocLink to="main-menu">Main-menu blueprint</DocLink>.
        </P>
      </IntroExample>

      <IntroExample
        name="settings" title="Settings" accent="#6B2C91" source={settingsHtml}
        alt="A settings panel with two sliders, a checked checkbox and a text field that contains Robin"
        purpose={<>A slider, a checkbox and a text field, all with a look of their own.</>}
        teaches={[
          <>The slider itself is the track, <InlineCode>::before</InlineCode> the filled part and <InlineCode>::after</InlineCode> the thumb.</>,
          <><InlineCode>:checked</InlineCode> styles the box that is on.</>,
          <><InlineCode>&lt;label for="…"&gt;</InlineCode> lets a click on the text reach the control.</>,
        ]}
        needs={FONTS}
      >
        <P><DocLink to="tutorials">Screen 3 of the tutorial</DocLink> connects controls like these to C# and saves them.</P>
      </IntroExample>

      <IntroExample
        name="hud" title="HUD" accent="#107C10" source={hudHtml}
        alt="A health bar at the top left, a score at the top right and four item slots at the bottom, over a bright background"
        purpose={<>Bars and item slots at the edges of the screen, with the middle left free for the game.</>}
        teaches={[
          <><InlineCode>justify-content: space-between</InlineCode> pushes one bar to the top and one to the bottom.</>,
          <><InlineCode>progress::before</InlineCode> is the filled part of the health bar.</>,
          <>A class marks the chosen slot. C# moves it with <InlineCode>ClassList</InlineCode>.</>,
        ]}
        needs={FONTS}
      >
        <P>
          The background is there only for the picture. Over a game, remove it and add <InlineCode>pointer-events: none</InlineCode> to the
          body, so that clicks reach the game. <DocLink to="tutorials">Screen 2 of the tutorial</DocLink> builds a HUD that way.
        </P>
      </IntroExample>

      <SectionHeader accent="#107C10">Take an example into your game</SectionHeader>
      <Procedure
        title="copy, check, connect"
        steps={[
          <>Copy the page into <InlineCode>Assets/StreamingAssets/ui/</InlineCode>, together with the files listed under “Copy with it”.</>,
          <>Set <strong className="text-metro-text">Page</strong> on your <InlineCode>HtmlUiView</InlineCode> to the name of the file, and press Play.</>,
          <>Change the page while the game runs. It reloads each time you save.</>,
          <>Add the C# in a <InlineCode>Loaded</InlineCode> listener, as in <DocLink to="getting-started">Getting started</DocLink>.</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode> on the page. It prints nothing when all is well.</>,
        ]}
        verify="the screen looks like its picture, and you can use all of it without a mouse."
      />
    </div>
  );
}
