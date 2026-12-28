import * as React from 'react';
import { ImageIcon, Paintbrush, Shapes } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight } from '@/components/docs';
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
  /* reset first — browsers/engine UA styles draw a raised box otherwise */
  border: ${border}px solid #ffffff44;
  background: none; color: inherit; font: inherit;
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
// then in the page:  <img src="runtime:playButton">  or  background-image: url(runtime:playButton) above`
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
          Press Tab to focus the button, then move with the arrow keys. The <InlineCode>:focus</InlineCode> rule above applies.
          {fill === 'runtime texture' && ' The stripes stand in for your registered texture.'}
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
      <div className="border border-dashed border-[#444] p-3">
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
        Clips the element <em>and its subtree</em>, hit-testing included. Edges are not anti-aliased and clip-path does not animate (0.1.1+).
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
        title="Buttons, backgrounds & textures"
        lead="Apply a texture to a button in four steps: reset the button, choose a file or runtime texture, size it, and style its states. The playground below generates the CSS and C# for each choice."
        accent="#00A5A5"
      />

      <SectionHeader accent="#0078D7" icon={<Paintbrush size={16} strokeWidth={1.5} />}>Texture a button, step by step</SectionHeader>
      <Procedure
        title="put a picture behind a button"
        steps={[
          <>Reset the button first: <InlineCode>border: 0; background: none; color: inherit; font: inherit;</InlineCode> Without this reset, the default button border and background draw over your texture.</>,
          <>Choose the source. Shipped art: <InlineCode>background-image: url(buttons/play.png)</InlineCode>. Live texture/video: register it, then <InlineCode>url(runtime:playButton)</InlineCode>.</>,
          <>Size and place it once: <InlineCode>background-size: cover; background-position: center; background-repeat: no-repeat;</InlineCode></>,
          <>Style each state: <InlineCode>:hover</InlineCode>, <InlineCode>:focus</InlineCode> for keyboard and gamepad, <InlineCode>:active</InlineCode>, and <InlineCode>:disabled</InlineCode>.</>,
          <>Run <InlineCode>htmlui.ps1 check</InlineCode>, then render and drive it with arrows.</>,
        ]}
        verify="the render shows your texture inside the reset button, :focus visibly scales or repaints it, and check prints nothing. If the picture sits low in the button, apply the flex-column fix in the pitfall demo below."
      />

      <SectionHeader accent="#0078D7" icon={<Paintbrush size={16} strokeWidth={1.5} />}>Reset and skin the button</SectionHeader>
      <P>
        Buttons start with user-agent styles: a raised box and centred content. Reset those styles in the first rule on the page. Your CSS
        then controls the full appearance, including a picture behind the label.
      </P>
      <CodeBlock language="css" code={`/* 1 · reset — without this, buttons look like Windows 95 (guide §10) */
button { border: 0; background: none; color: inherit; font: inherit; }

/* 2 · skin it */
button {
  padding: 18px 48px;
  background: #222222;
  border: 3px solid #ffffff44;
  border-radius: 14px;
  font-size: 34px; font-weight: bold; color: #fff;
  transition: scale .1s, background-color .1s;
}

/* 3 · state is the whole interaction model — style :focus like :hover */
button:hover { background: #2a2a2a; }
button:focus { scale: 1.08; background: #ff5d8f; border-color: #fff; }
button:active { scale: 0.97; }
button:disabled { opacity: .45; }`} />
      <ButtonPlayground />

      <SectionHeader accent="#00A5A5" icon={<ImageIcon size={16} strokeWidth={1.5} />}>Textures: three sources, one property</SectionHeader>
      <P>
        <InlineCode>background-image</InlineCode> and <InlineCode>&lt;img src&gt;</InlineCode> accept three sources. A file sits next to the
        page in PNG or JPEG form, within the pixel cap. A gradient bakes to a texture at device size. Moving that background changes its UV
        coordinates only, so the engine does not rebake it. A runtime texture comes from C#. Register a Texture, RenderTexture or video
        frame, then refer to it as <InlineCode>runtime:name</InlineCode>.
      </P>
      <DataTable
        head={['Need', 'Write', 'C# side']}
        rows={[
          ['Art shipped with the game', 'background-image: url(buttons/play.png)', '— file sits next to the page; paths are page-relative (or / from the ui folder)'],
          ['Live minimap / video behind a button', 'background-image: url(runtime:minimap)', 'view.RegisterTexture("minimap", rt, everyFrame: true)'],
          ['Gradient skin, no asset', 'background: linear-gradient(135deg, #0078D7, #6B2C91)', '— baked once, cached (16 MB/page since 0.1.3)'],
          ['Crisp pixel art', 'image-rendering: pixelated;', '— inherited; inherited by descendants'],
          ['Sized / tiled art', 'background-size: cover; background-repeat: no-repeat;', 'size modes: auto · cover · contain · explicit px/%'],
          ['Fade a background out', 'mask-image: linear-gradient(black, transparent);', 'One gradient only. The engine reports picture masks instead of drawing them.'],
        ]}
      />
      <Callout tone="red" title="Remote files are refused">
        <p>
          A stylesheet or picture from the web reports LOAD003. Save the file next to the page instead. The engine also refuses any colon in
          a page-relative path, at any depth, because colons indicate schemes and alternate data streams. The <InlineCode>runtime:</InlineCode>{' '}
          scheme is the one exception, because you registered that name yourself.
        </p>
      </Callout>
      <PitfallDemo />

      <SectionHeader accent="#6B2C91" icon={<Shapes size={16} strokeWidth={1.5} />}>Borders, shadows and clip shapes</SectionHeader>
      <DataTable
        head={['Effect', 'Declaration', 'Engine truth']}
        rows={[
          ['Rounded corners', 'border-radius: 14px (all) or per-corner longhands', 'px or % per corner; elliptical/%-corner syntax is not supported — px, or 999px for a pill'],
          ['Box shadow', 'box-shadow: 0 10px 30px #00000088', 'Soft shadows drawn outside/inside; negative spread no longer leaks (fixed 0.1.2)'],
          ['Text shadow', 'text-shadow: 2px 2px 0 red', 'Sharp edges only. The engine accepts a blur radius but does not draw it. Layer several sharp shadows at different offsets.'],
          ['Outline ring', 'outline: 3px solid #fff; outline-offset: 4px;', 'Takes no layout space. A negative offset moves the outline inside the box.'],
          ['Multi-colour border', 'border-color: blue lime;', 'Per-side colours/widths/styles independently; rounded inner corners preserved (0.1.2)'],
          ['Mask fade', 'mask-image: linear-gradient(...) / -webkit-mask-image:', 'Gradient only; cuts background colour + gradient layers, repeated tiles included — not background pictures'],
        ]}
      />
      <ClipDemo />

      <WrongRight
        pairs={[
          {
            title: 'Windows-95 buttons',
            wrong: <>Skipping the reset — the user-agent raised box, border and font draw over your texture (guide §10).</>,
            right: <><InlineCode>button {'{'} border: 0; background: none; color: inherit; font: inherit; {'}'}</InlineCode> as the first rule, then skin.</>,
          },
          {
            title: 'Picture sits low in the button',
            wrong: <>Default button content is centred vertically, so a picture/card rides low inside a tall button (pitfall demo above).</>,
            right: <><InlineCode>display: flex; flex-direction: column; justify-content: flex-start;</InlineCode> on the button — content pins to the top.</>,
          },
          {
            title: 'Texture source',
            wrong: <><InlineCode>url(https://…)</InlineCode> — LOAD003, never fetched; or a colon anywhere in a page-relative path (schemes / alternate data streams are refused).</>,
            right: <>A file next to the page (page-relative, or <InlineCode>/</InlineCode> from the ui folder), or <InlineCode>runtime:name</InlineCode> registered from C# — the one allowed exception.</>,
          },
          {
            title: 'Soft text shadow',
            wrong: <><InlineCode>text-shadow: 2px 2px 8px red;</InlineCode> expecting blur — the radius is accepted but not drawn (CSS014 names the missing part).</>,
            right: <>Sharp shadows only; layer several at different offsets for a stepped edge.</>,
          },
        ]}
      />

      <SectionHeader accent="#00A5A5">Worked example — a textured, skinned button in a complete page</SectionHeader>
      <P>
        The playground above generates the same values this page ships: reset, shipped-art fill, sized once, states styled, picture pinned to the top of the button.
      </P>
      <CodeBlock language="html" code={`<!doctype html>
<html lang="en">
<head><title>Menu</title><meta name="viewport" content="width=1920, height=1080">
<style>
  * { box-sizing: border-box; }
  body { margin: 0; height: 100vh; display: flex; align-items: center; justify-content: center;
         background: linear-gradient(135deg, #1b1f3b, #3a1c5c); color: #fff; font: 32px sans-serif; }
  /* 1 · reset first */
  button { border: 0; background: none; color: inherit; font: inherit; }
  /* 2 · skin: shipped art behind the label, picture pinned to the top */
  .tile { width: 420px; height: 260px; padding: 28px; text-align: left;
          display: flex; flex-direction: column; justify-content: flex-start;
          border: 3px solid #ffffff44; border-radius: 14px;
          background-image: url(buttons/play.png);
          background-size: cover; background-position: center; background-repeat: no-repeat;
          transition: scale .1s, background-color .1s; }
  /* 3 · states: :focus is the pad/keyboard contract */
  .tile:hover { background-color: rgba(255,255,255,.08); }
  .tile:focus { scale: 1.05; border-color: #fff; }
  .tile:active { scale: .98; }
  .tile:disabled { opacity: .45; }
</style></head>
<body data-focus-on-hover>
  <button class="tile" id="play" autofocus>
    <span>Quick race</span><span>PLAY</span>
  </button>
</body>
</html>`} />
      <Procedure
        title="verify the textured button"
        steps={[
          <>Save the page with <InlineCode>buttons/play.png</InlineCode> next to it; run <InlineCode>htmlui.ps1 check</InlineCode>. It must print nothing (a remote URL would report LOAD003).</>,
          <>Render it. The picture must fill the reset button edge-to-edge, label pinned top-left — if it rides low, the flex-column fix is missing.</>,
          <>Drive it with arrows. <InlineCode>:focus</InlineCode> scales it and paints the border; the transition runs in ~100 ms with no layout jump.</>,
          <>For a live fill (minimap/video), register once in C# and swap the URL to <InlineCode>runtime:name</InlineCode> — no other declaration changes.</>,
        ]}
        verify="texture inside the reset button, :focus visibly scales it, check silent. Moving a gradient background never rebakes; resizing the box does."
      />
      <CodeBlock language="csharp" code={`// Live fill instead of shipped art (minimap / video behind the same button):
view.RegisterTexture("playButton", renderTexture, everyFrame: true);
// then in the page:  background-image: url(runtime:playButton);

// A still image needs no registration at all — the file sits next to the page.`} />

      <SectionHeader accent="#D83B01">Colour, variables and the cascade</SectionHeader>
      <P>
        Define the palette once as custom properties on <InlineCode>:root</InlineCode>, then reference those variables in every rule. You
        retheme the page by editing that one block. Keyframe animations can animate the variables themselves, and properties that reference a
        variable follow it. This tracking is fixed in 0.1.2. When a rule has no effect, specificity usually explains it: <InlineCode>#id</InlineCode>{' '}
        beats <InlineCode>.class</InlineCode>, which beats a tag selector. At equal specificity, the later rule wins. Since 0.1.2,{' '}
        <InlineCode>!important</InlineCode> inside keyframes no longer overrides the easing function.
      </P>
      <CodeBlock language="css" code={`:root {
  --accent: #ffb000;
  --skin: #222222;
  --skin-focus: #ff5d8f;
}
button { background: var(--skin); }
button:focus { background: var(--skin-focus); }
.panel { border: 3px solid var(--accent); }`} />
      <div className="my-4 flex flex-wrap gap-2">
        <Badge variant="blue">:root tokens</Badge>
        <Badge variant="orange">specificity: #id &gt; .class &gt; tag</Badge>
        <Badge variant="neutral">last rule wins ties</Badge>
        <Badge variant="green">var() fallback: var(--x, red)</Badge>
      </div>
      <P>
        Text uses the same property list: the <InlineCode>font</InlineCode> shorthand, <InlineCode>letter-spacing</InlineCode> (the engine adds
        it after every character, including the last one), sharp-only <InlineCode>text-shadow</InlineCode>,{' '}
        <InlineCode>text-overflow: ellipsis</InlineCode> and <InlineCode>white-space</InlineCode>. Since 0.1.2, runs of spaces under{' '}
        <InlineCode>pre-line</InlineCode> survive layout. In data views, set numbers in monospace and right-align them so columns line up.
      </P>
    </div>
  );
}
