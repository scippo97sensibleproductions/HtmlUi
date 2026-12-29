import * as React from 'react';
import { Frame, ImageIcon, Paintbrush, Palette, Shapes, Sparkles } from 'lucide-react';
import { Callout, CodeBlock, DataTable, DocLink, InlineCode, PageHeader, P, SectionHeader, WrongRight } from '@/components/docs';
import { StyleFrameDemo, StyleGlowDemo, StyleGroupFadeDemo } from '@/components/docs/StyleEffectDemos';
import { Playground, Segmented, SliderField, ToggleField } from '@/components/playground';

type Fill = 'colour' | 'file image' | 'runtime texture' | 'gradient' | 'none';
type Size = 'cover' | 'contain' | 'auto' | '200px 100px';

function ButtonPlayground() {
  const [fill, setFill] = React.useState<Fill>('file image');
  const [size, setSize] = React.useState<Size>('cover');
  const [repeat, setRepeat] = React.useState(false);
  const [radius, setRadius] = React.useState(12);
  const [border, setBorder] = React.useState(3);
  const [text, setText] = React.useState('PLAY');
  const [focusFx, setFocusFx] = React.useState<'scale' | 'background' | 'outline'>('scale');
  const [isFocused, setIsFocused] = React.useState(false);

  const previewBg =
    fill === 'none' ? 'transparent'
    : fill === 'colour' ? '#222222'
    : fill === 'gradient' ? 'linear-gradient(135deg,#0078D7,#6B2C91)'
    : 'repeating-linear-gradient(45deg,#0078D7 0 18px,#00A5A5 18px 36px)'; // stands in for the image texture

  const cssFill =
    fill === 'none' ? 'background: none;'
    : fill === 'colour' ? 'background: #222;'
    : fill === 'gradient' ? 'background: linear-gradient(135deg, #0078D7, #6B2C91);'
    : fill === 'file image'
      ? `background-image: url(buttons/play.png);\n  background-size: ${size};\n  background-repeat: ${repeat ? 'repeat' : 'no-repeat'};\n  background-position: center;`
      : `background-image: url(runtime:playButton);\n  background-size: ${size};\n  background-repeat: ${repeat ? 'repeat' : 'no-repeat'};\n  background-position: center;`;

  const css = `button {
  color: inherit; font: inherit;
  border: ${border}px solid #ffffff44;
  ${cssFill}
  border-radius: ${radius}px;
  padding: 18px 48px;
}
button:focus {
  ${focusFx === 'scale' ? 'scale: 1.08;' : focusFx === 'background' ? 'background-color: #ffb000; color: #000;' : 'outline: 3px solid #fff; outline-offset: 4px;'}
}`;

  const cs = fill === 'runtime texture'
    ? `// C#: a live Texture / RenderTexture / video frame behind the button
view.RegisterTexture("playButton", renderTexture, everyFrame: true);
// Unity shows it wherever the page says runtime:playButton`
    : undefined;

  return (
    <Playground
      title="Textured button playground"
      code={cs ? `${css}\n\n${cs}` : css}
      controls={
        <>
          <Segmented label="fill" value={fill} onChange={setFill} options={['none', 'colour', 'file image', 'runtime texture', 'gradient'] as const} />
          {(fill === 'file image' || fill === 'runtime texture') && (
            <>
              <Segmented label="background-size" value={size} onChange={setSize} options={['cover', 'contain', 'auto', '200px 100px'] as const} />
              <ToggleField label="repeat" checked={repeat} onChange={setRepeat} />
            </>
          )}
          <Segmented label=":focus effect" value={focusFx} onChange={setFocusFx} options={['scale', 'background', 'outline'] as const} />
          <SliderField label="border-radius" value={radius} min={0} max={40} unit="px" onChange={setRadius} />
          <SliderField label="border width" value={border} min={0} max={8} unit="px" onChange={setBorder} />
          <label className="block">
            <span className="mb-1 block text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">label</span>
            <input value={text} onChange={(e) => setText(e.target.value.slice(0, 18))} className="h-8 w-36 border border-metro-input-border bg-metro-input-bg px-2 font-mono text-[12px] text-metro-text focus:border-[#0078D7] focus:outline-none" />
          </label>
        </>
      }
    >
      <div className="flex flex-wrap items-center gap-4">
        <button
          type="button"
          className="font-bold text-white transition-all duration-150 focus:outline-none"
          style={{
            background: isFocused && focusFx === 'background' ? '#FFB900' : previewBg,
            backgroundSize: size === 'auto' ? 'auto' : size,
            backgroundRepeat: repeat ? 'repeat' : 'no-repeat', backgroundPosition: 'center',
            borderRadius: radius, border: `${border}px solid #ffffff44`, padding: '18px 48px',
            color: isFocused && focusFx === 'background' ? '#000' : fill === 'none' ? '#ffffff' : undefined, font: 'inherit',
            scale: isFocused && focusFx === 'scale' ? '1.08' : undefined,
            outline: isFocused && focusFx === 'outline' ? '3px solid #fff' : undefined,
            outlineOffset: isFocused && focusFx === 'outline' ? 4 : undefined,
          }}
          onFocus={() => setIsFocused(true)}
          onBlur={() => setIsFocused(false)}
        >
          {text || 'PLAY'}
        </button>
        <span className="font-mono text-[11px] text-metro-text-secondary">
          Press Tab to focus the button, and the <InlineCode>:focus</InlineCode> rule applies.
          {(fill === 'file image' || fill === 'runtime texture') && ' The stripes stand in for your texture.'}
        </span>
      </div>
    </Playground>
  );
}

function PitfallDemo() {
  const [fixed, setFixed] = React.useState(false);
  return (
    <Playground
      title="Pitfall: content sits low inside a button"
      code={fixed
        ? `button { display: flex; flex-direction: column; justify-content: flex-start; }`
        : `/* default: a button centres its content vertically (as in browsers) — pictures/cards sit low */`}
      controls={<ToggleField label="apply the fix" checked={fixed} onChange={setFixed} />}
    >
      <div className="border border-dashed border-metro-input-border p-3">
        <span className="font-mono text-[10px] uppercase text-metro-text-disabled">button box</span>
        <button
          type="button"
          className="mt-1 flex h-28 w-full items-start justify-center bg-[#222222] text-white focus:outline-none"
          style={fixed ? { flexDirection: 'column', justifyContent: 'flex-start' } : { alignItems: 'center' }}
        >
          <span className="flex size-14 items-center justify-center bg-[#0078D7]"><ImageIcon size={24} strokeWidth={1.5} /></span>
          <span className="ml-2 text-[13px]">Item card</span>
        </button>
      </div>
    </Playground>
  );
}

function ClipDemo() {
  const [shape, setShape] = React.useState<'rect' | 'tag' | 'chevron'>('tag');
  const clip = { rect: 'none', tag: 'polygon(0 0, calc(100% - 18px) 0, 100% 50%, calc(100% - 18px) 100%, 0 100%)', chevron: 'polygon(0 0, 78% 0, 100% 50%, 78% 100%, 0 100%, 22% 50%)' }[shape];
  return (
    <Playground
      title="clip-path polygon shapes"
      code={`button {\n  clip-path: ${clip};\n}`}
      controls={<Segmented label="shape" value={shape} onChange={setShape} options={['rect', 'tag', 'chevron'] as const} />}
    >
      <button type="button" className="bg-[#D83B01] px-10 py-4 text-[14px] font-bold uppercase tracking-wider text-white transition-colors duration-150 hover:bg-[#107C10] focus:outline-none" style={{ clipPath: clip }}>
        Options
      </button>
      <p className="mt-3 font-mono text-[11px] text-metro-text-secondary">
        Clips the element <em>and its subtree</em>, hit-testing included. Edges are not anti-aliased and clip-path does not animate.
        Other shapes (circle, inset, url) are reported, not drawn.
      </p>
    </Playground>
  );
}

export default function Styling() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Styling"
        title="Buttons, frames, textures & effects"
        lead="Give controls and panels the look of your game: skins for every state, pictures and live textures, 9-slice frames, glowing text, and panels that fade as one picture."
        accent="#00A5A5"
      />

      <SectionHeader accent="#0078D7" icon={<Paintbrush size={16} strokeWidth={1.5} />}>Skin a button</SectionHeader>
      <P>
        Buttons start with the grey look of a browser. Reset it once for the whole page, then write your own skin and one rule per state.{' '}
        <InlineCode>:focus</InlineCode> matters most: it is all that a keyboard or gamepad player sees.
      </P>
      <CodeBlock language="css" code={`button { border: 0; background: none; color: inherit; font: inherit; }   /* reset */

.play {
  padding: 18px 48px;
  background: #222;
  border: 3px solid #ffffff44;
  border-radius: 14px;
  transition: scale .1s, background-color .1s;
}
.play:hover    { background: #2a2a2a; }
.play:focus    { background: #ff5d8f; border-color: #fff; scale: 1.08; }
.play:active   { scale: .97; }
.play:disabled { opacity: .45; }`} />
      <ButtonPlayground />
      <P>
        Dropdowns have parts of their own: <InlineCode>select:open</InlineCode>, <InlineCode>::picker-icon</InlineCode> for the arrow and{' '}
        <InlineCode>::picker(select)</InlineCode> for the open list. See <DocLink to="forms">Forms &amp; controls</DocLink>, also for sliders and checkboxes.
      </P>

      <SectionHeader accent="#00A5A5" icon={<ImageIcon size={16} strokeWidth={1.5} />}>Pictures and live textures</SectionHeader>
      <P>
        Every place that takes a picture accepts the same three sources: <InlineCode>&lt;img src&gt;</InlineCode> (without gradients),{' '}
        <InlineCode>background-image</InlineCode> and <InlineCode>border-image</InlineCode>.
      </P>
      <DataTable
        head={['Source', 'Write', 'Notes']}
        rows={[
          ['A file', 'url(buttons/play.png)', 'PNG or JPEG. The path starts at the page, or with / at the ui folder'],
          ['A texture from C#', 'url(runtime:minimap)', 'view.RegisterTexture("minimap", texture, everyFrame: true) for a Texture, RenderTexture or video'],
          ['A gradient', 'linear-gradient(135deg, #0078d7, #6b2c91)', 'Painted once into a texture. Moving it is cheap, resizing the box paints it again'],
        ]}
      />
      <CodeBlock language="css" code={`.tile {
  background-image: linear-gradient(transparent 50%, #000c), url(buttons/play.png);   /* first is on top */
  background-size: cover;
  background-position: center;
  background-repeat: no-repeat;
}
.pixel-art { image-rendering: pixelated; }`} />
      <Callout tone="red" title="Nothing is loaded from the web">
        <p>
          An address with <InlineCode>https:</InlineCode> is reported as LOAD003. Put the file next to the page. A path may not contain a colon at all;{' '}
          <InlineCode>runtime:</InlineCode> is the one exception.
        </p>
      </Callout>
      <PitfallDemo />

      <SectionHeader accent="#D83B01" icon={<Frame size={16} strokeWidth={1.5} />}>Draw a picture frame around any box</SectionHeader>
      <P>
        One small picture can frame a tooltip and a full-screen panel. <InlineCode>border-image</InlineCode> cuts it into nine slices: the
        corners keep their shape, and the sides fill the space between them. It is new in 0.1.4.
      </P>
      <StyleFrameDemo />
      <ol className="my-3 list-decimal space-y-2 pl-5 text-[14px] leading-relaxed text-metro-text-body">
        <li><strong className="text-metro-text">Cut.</strong> <InlineCode>32</InlineCode> is the distance of each cut from the edge, in pixels of the picture, written without <InlineCode>px</InlineCode>. <InlineCode>fill</InlineCode> also draws the middle, on top of the background.</li>
        <li><strong className="text-metro-text">Make room.</strong> <InlineCode>border</InlineCode> sets the thickness and stays visible while the picture is missing. Write <InlineCode>border-image</InlineCode> after it, because <InlineCode>border</InlineCode> removes the picture.</li>
        <li><strong className="text-metro-text">Fill the sides.</strong> <InlineCode>stretch</InlineCode> pulls one tile, <InlineCode>round</InlineCode> shows whole tiles, <InlineCode>repeat</InlineCode> cuts them, <InlineCode>space</InlineCode> leaves gaps.</li>
        <li><strong className="text-metro-text">Reach outside.</strong> An outset draws the frame around the box without moving anything in the layout.</li>
      </ol>
      <P>
        <InlineCode>border-radius</InlineCode> does not cut the frame, only the background behind it, so use both when the corners of the picture
        are transparent. HtmlUi draws at most 512 tiles per side and 2048 in the middle; a finer pattern gets larger tiles. The complete page is{' '}
        <InlineCode>Documentation~/examples/panel-frames.html</InlineCode>.
      </P>

      <SectionHeader accent="#6B2C91" icon={<Sparkles size={16} strokeWidth={1.5} />}>Glowing text and soft shadows</SectionHeader>
      <P>
        The third length of <InlineCode>text-shadow</InlineCode> blurs it. Without an offset the text glows; with one it lifts off the background.
        List two shadows, one tight and one wide, for a stronger glow.
      </P>
      <StyleGlowDemo />
      <P>
        Moving, fading or recolouring a glow is cheap. Changing the blur, the text or the font size paints it again, so pulse the colour and not the
        blur. Each blurred shadow is one draw call: give it to titles, not to every row of a list. Boxes have <InlineCode>box-shadow</InlineCode>, with
        a spread and <InlineCode>inset</InlineCode>.
      </P>

      <SectionHeader accent="#107C10" icon={<Shapes size={16} strokeWidth={1.5} />}>Fade a panel as one picture</SectionHeader>
      <P>
        <InlineCode>opacity</InlineCode> on a box fades everything in it together. Put it on the panel, not on its children. To make only the
        background see-through, use a colour with alpha such as <InlineCode>#000000aa</InlineCode>.
      </P>
      <StyleGroupFadeDemo />
      <P>
        This also works like in a browser when a faded panel lies in another one. The one difference: HtmlUi has room for four large layers. If more
        boxes than that lie on or inside each other, all with overlapping children and an <InlineCode>opacity</InlineCode> below 1, the rest fade
        part by part, as on the right. <DocLink to="animation">Animation</DocLink> has the cost of a fade, and{' '}
        <DocLink to="architecture">Architecture</DocLink> how it works.
      </P>

      <SectionHeader accent="#6B2C91" icon={<Shapes size={16} strokeWidth={1.5} />}>Borders, corners, masks and shapes</SectionHeader>
      <DataTable
        head={['Effect', 'Write', 'Good to know']}
        rows={[
          ['Border', 'border: 3px solid #fff', 'solid is the only style; each side can have its own width and colour'],
          ['Round corners', 'border-radius: 14px', '999px makes a pill. Corners are always parts of a circle: 50% / 20% is refused, and 50% of a wide box gives a pill, not an ellipse'],
          ['Outline', 'outline: 3px solid #fff; outline-offset: 4px', 'Takes no space; a negative offset moves it inside'],
          ['Glow around a box', 'box-shadow: 0 0 24px #4cf', 'Not cut by the overflow of the box itself, only by a clipping parent'],
          ['Fading background', 'mask-image: linear-gradient(#000, transparent)', 'One gradient. It cuts the background colour and gradients, not background pictures and not the children'],
          ['Angled shape', 'clip-path: polygon(…)', 'Cuts the box and everything in it, shadows too'],
        ]}
      />
      <Callout tone="orange" title="Changed in 0.1.4">
        <p>
          <InlineCode>overflow: hidden</InlineCode> and <InlineCode>auto</InlineCode> no longer cut the border, shadow and outline of the box itself. Text
          fields, checkboxes and scrolling panels can show a frame or a shadow that was hidden before. Remove it from the rule if you do not want it.
        </p>
      </Callout>
      <ClipDemo />

      <SectionHeader accent="#D83B01" icon={<Palette size={16} strokeWidth={1.5} />}>Colours in one place</SectionHeader>
      <P>
        Define the palette once as variables on <InlineCode>:root</InlineCode>. A class can change them for a part of the page, and everything that
        uses them follows.
      </P>
      <CodeBlock language="css" code={`:root      { --accent: #ffb000; --panel: #222; }
.enemy     { --accent: #ff4040; }                  /* the same panel in red */

.panel        { background: var(--panel); border: 3px solid var(--accent); }
.panel h2     { text-shadow: 0 0 12px var(--accent); }
button:focus  { background: var(--accent, #fff); }  /* the value after the comma is for a missing variable */`} />
      <P>
        If a rule has no effect, a more specific one usually wins: <InlineCode>#id</InlineCode> beats <InlineCode>.class</InlineCode>, and that beats a tag.
        Between equal rules the last one wins.
      </P>

      <SectionHeader accent="#E81123">Common mistakes</SectionHeader>
      <WrongRight
        pairs={[
          {
            title: 'The frame does not show',
            wrong: <><InlineCode>border-image: url(frame.png) 32px;</InlineCode> is refused because of the <InlineCode>px</InlineCode>. Without any <InlineCode>border</InlineCode>, the frame has no thickness.</>,
            right: <><InlineCode>border: 32px solid #96622a; border-image: url(frame.png) 32 fill round;</InlineCode> in this order.</>,
          },
          {
            title: 'The picture sits low in the button',
            wrong: <>A button centres its content vertically, as in a browser.</>,
            right: <><InlineCode>display: flex; flex-direction: column; justify-content: flex-start;</InlineCode> on the button.</>,
          },
          {
            title: 'Parts of a faded panel show through each other',
            wrong: <>The same <InlineCode>opacity</InlineCode> on every child.</>,
            right: <>One <InlineCode>opacity</InlineCode> on their parent.</>,
          },
        ]}
      />
    </div>
  );
}
