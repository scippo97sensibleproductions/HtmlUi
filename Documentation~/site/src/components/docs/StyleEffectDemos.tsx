import * as React from 'react';
import { Playground, Segmented, SliderField, ToggleField } from '@/components/playground';
import frameUrl from '../../../../examples/panel-frame.png';

/* Live demos of the effects that arrived in 0.1.4. Each one uses plain CSS that HtmlUi draws the same way. */

const REPEATS = ['stretch', 'round', 'repeat', 'space'] as const;

/** One small picture as the frame of a box of any size. */
export function StyleFrameDemo() {
  const [repeat, setRepeat] = React.useState<(typeof REPEATS)[number]>('round');
  const [width, setWidth] = React.useState(360);
  const [border, setBorder] = React.useState(32);
  const [fill, setFill] = React.useState(true);
  const [outset, setOutset] = React.useState(0);
  const slice = `32${fill ? ' fill' : ''}`;
  const code = `.frame {
  width: ${width}px;
  border: ${border}px solid #96622a;   /* makes the room; drawn if the picture is missing */
  border-image: url(panel-frame.png) ${slice}${outset ? ` / 1 / ${outset}px` : ''} ${repeat};
}`;
  return (
    <Playground
      title="9-slice frame"
      code={code}
      controls={
        <>
          <Segmented label="border-image-repeat" value={repeat} onChange={setRepeat} options={REPEATS} />
          <SliderField label="box width" value={width} min={180} max={560} unit="px" onChange={setWidth} />
          <SliderField label="border width" value={border} min={8} max={64} unit="px" onChange={setBorder} />
          <SliderField label="outset" value={outset} min={0} max={20} unit="px" onChange={setOutset} />
          <ToggleField label="fill the middle" checked={fill} onChange={setFill} />
        </>
      }
    >
      <div className="flex flex-wrap items-center gap-8 overflow-hidden bg-[#14202B] p-6 text-white">
        <figure>
          <img src={frameUrl} alt="The source picture: a square wooden frame with decorated corners" width={96} height={96} />
          <figcaption className="mt-2 font-mono text-[11px]">96 × 96 source</figcaption>
        </figure>
        <div
          className="box-border max-w-full p-3 text-[15px]"
          style={{
            width, borderWidth: border, borderStyle: 'solid', borderColor: '#96622a',
            borderImageSource: `url("${frameUrl}")`, borderImageSlice: slice, borderImageWidth: 1,
            borderImageOutset: `${outset}px`, borderImageRepeat: repeat,
          }}
        >
          <strong className="block">The Lost Lantern</strong>
          Find the lantern keeper in the old harbour.
        </div>
      </div>
    </Playground>
  );
}

/** Blurred text shadows: a glow without an offset, a soft shadow with one. */
export function StyleGlowDemo() {
  const [blur, setBlur] = React.useState(12);
  const [offset, setOffset] = React.useState(0);
  const [double, setDouble] = React.useState(true);
  const shadow = `0 ${offset ? `${offset}px` : 0} ${blur}px #44ccff${double ? `, 0 ${offset ? `${offset}px` : 0} ${blur * 2}px #0078d7` : ''}`;
  return (
    <Playground
      title="Glowing text"
      code={`h1 { text-shadow: ${shadow}; }`}
      controls={
        <>
          <SliderField label="blur" value={blur} min={0} max={40} unit="px" onChange={setBlur} />
          <SliderField label="vertical offset" value={offset} min={0} max={16} unit="px" onChange={setOffset} />
          <ToggleField label="second, wider shadow" checked={double} onChange={setDouble} />
        </>
      }
    >
      <div className="flex h-32 items-center justify-center bg-[#0B1220]">
        <span className="font-demo text-4xl font-bold uppercase text-white sm:text-5xl" style={{ textShadow: shadow }}>Level up</span>
      </div>
    </Playground>
  );
}

function OverlappingCard({ style, childOpacity = 1 }: { style?: React.CSSProperties; childOpacity?: number }) {
  return (
    <div className="relative h-28 w-44" style={style}>
      <div className="absolute left-0 top-0 h-20 w-28 bg-[#D83B01]" style={{ opacity: childOpacity }} />
      <div className="absolute bottom-0 right-0 flex h-20 w-28 items-center justify-center bg-[#0078D7] text-[13px] font-bold text-white" style={{ opacity: childOpacity }}>Quest</div>
    </div>
  );
}

/** Opacity on the parent fades one picture; opacity on each child lets them show through each other. */
export function StyleGroupFadeDemo() {
  const [percent, setPercent] = React.useState(50);
  const opacity = percent / 100;
  const cards = [
    { label: 'opacity on the panel', style: { opacity }, childOpacity: 1 },
    { label: 'opacity on each child', style: undefined, childOpacity: opacity },
  ];
  return (
    <Playground
      title="Fade a group"
      code={`.panel   { opacity: ${opacity}; }   /* left: one picture */\n.panel * { opacity: ${opacity}; }   /* right: every part on its own */`}
      controls={<SliderField label="opacity" value={percent} min={0} max={100} unit="%" onChange={setPercent} />}
    >
      <div className="grid gap-4 sm:grid-cols-2">
        {cards.map((card) => (
          <figure key={card.label} className="flex flex-col items-center gap-3 bg-[#0B1220] p-4 text-white">
            <OverlappingCard style={card.style} childOpacity={card.childOpacity} />
            <figcaption className="font-mono text-[11px]">{card.label}</figcaption>
          </figure>
        ))}
      </div>
    </Playground>
  );
}
