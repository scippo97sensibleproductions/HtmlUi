import * as React from 'react';
import { Play, Timer } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, Segmented, SliderField } from '@/components/playground';

type Mode = 'transition' | 'keyframes';
type Prop = 'transform' | 'opacity' | 'colour' | 'text glow' | 'background-position' | 'width';

const EASINGS = ['ease', 'linear', 'ease-in-out', 'ease-out', 'steps(6)'] as const;
const MODES = ['transition', 'keyframes'] as const;

/** Both ends of the change, per property; the same table writes the preview and the code. */
const CHANGES: Record<Prop, { css: string; from: string; to: string; cost: string }> = {
  transform: { css: 'transform', from: 'none', to: 'translateX(56px) scale(1.15)', cost: 'Paint only. The first choice for movement.' },
  opacity: { css: 'opacity', from: '1', to: '.25', cost: 'Paint only. A group whose parts overlap goes through a temporary texture while it fades.' },
  colour: { css: 'background-color', from: '#0078d7', to: '#b83200', cost: 'Paint only.' },
  'text glow': { css: 'text-shadow', from: '0 0 12px #44ccff00', to: '0 0 12px #44ccff', cost: 'Cheap, because only the colour of the shadow changes. Animating its blur paints the glow again for every step.' },
  'background-position': { css: 'background-position', from: '0 0', to: '100% 0', cost: 'Paint only. The gradient is not painted again; it only moves.' },
  width: { css: 'width', from: '140px', to: '240px', cost: 'Runs the layout on every frame. Shown for comparison; use transform instead.' },
};
const PROPS = Object.keys(CHANGES) as Prop[];

const KEYFRAMES = PROPS.map((p, i) => `@keyframes motion-demo-${i} { from { ${CHANGES[p].css}: ${CHANGES[p].from}; } to { ${CHANGES[p].css}: ${CHANGES[p].to}; } }`).join('\n')
  + '\n@media (prefers-reduced-motion: reduce) { .motion-demo { animation: none !important; transition: none !important; } }';

function AnimPlayground() {
  const [mode, setMode] = React.useState<Mode>('transition');
  const [prop, setProp] = React.useState<Prop>('transform');
  const [dur, setDur] = React.useState(0.6);
  const [easing, setEasing] = React.useState<(typeof EASINGS)[number]>('ease-out');
  const [on, setOn] = React.useState(false);
  const { css, from, to, cost } = CHANGES[prop];
  const isLoop = mode === 'keyframes';
  const decoration = prop === 'background-position' ? 'background: linear-gradient(90deg, #0078d7 50%, #6b2c91 50%) 0 0 / 200% 100%;\n  ' : '';

  const code = isLoop
    ? `.box {\n  ${decoration}animation: change ${dur}s ${easing} infinite alternate;\n}\n@keyframes change {\n  from { ${css}: ${from}; }\n  to   { ${css}: ${to}; }\n}`
    : `.box {\n  ${decoration}${css}: ${from};\n  transition: ${css} ${dur}s ${easing};\n}\n.box.on { ${css}: ${to}; }`;

  const style: React.CSSProperties = {
    width: 140,
    backgroundColor: '#0078d7',
    ...(prop === 'background-position' && { backgroundImage: 'linear-gradient(90deg, #0078d7 50%, #6b2c91 50%)', backgroundSize: '200% 100%' }),
    ...(isLoop
      ? { animation: `motion-demo-${PROPS.indexOf(prop)} ${dur}s ${easing} infinite alternate` }
      : { [css.replace(/-(.)/g, (_, c: string) => c.toUpperCase())]: on ? to : from, transition: `${css} ${dur}s ${easing}` }),
  };

  return (
    <Playground
      title="Animation playground: choose a property, check its cost"
      code={code}
      controls={
        <>
          <Segmented label="mechanism" value={mode} onChange={setMode} options={MODES} />
          <Segmented label="property" value={prop} onChange={setProp} options={PROPS} />
          <Segmented label="easing" value={easing} onChange={setEasing} options={EASINGS} />
          <SliderField label="duration" value={dur} min={0.1} max={3} step={0.1} unit="s" onChange={setDur} />
          {!isLoop && <Button size="sm" onClick={() => setOn((v) => !v)}><Play size={14} strokeWidth={1.5} /> {on ? 'Remove .on' : 'Add .on'}</Button>}
        </>
      }
    >
      <style>{KEYFRAMES}</style>
      <div className="flex h-28 items-center overflow-hidden bg-[#0B1220] px-4">
        <div key={`${mode} ${prop}`} className="motion-demo flex h-16 shrink-0 items-center justify-center px-2 text-center font-mono text-[12px] font-bold text-white" style={style}>
          {prop}
        </div>
      </div>
      <p className="mt-3 text-[13px] leading-relaxed text-metro-text-secondary" aria-live="polite">{cost}</p>
    </Playground>
  );
}

function StaggerDemo() {
  const [play, setPlay] = React.useState(0);
  return (
    <Playground
      title="One after another"
      code={`.row > * { animation: pop .35s ease-out both; }
.row > :nth-child(2) { animation-delay: .12s; }
.row > :nth-child(3) { animation-delay: .24s; }
@keyframes pop { from { opacity: 0; transform: translateY(14px); } }`}
      controls={<Button size="sm" onClick={() => setPlay((v) => v + 1)}><Play size={14} strokeWidth={1.5} /> Replay</Button>}
    >
      <div key={play} className="flex flex-wrap gap-3">
        {[0, 1, 2, 3, 4].map((i) => (
          <div
            key={i}
            className="motion-demo flex size-14 items-center justify-center bg-[#0078D7] font-mono text-[13px] font-bold text-white"
            style={{ animation: `demoPop .35s ease-out ${i * 0.12}s both` }}
          >
            {i + 1}
          </div>
        ))}
      </div>
    </Playground>
  );
}

export default function Animation() {
  return (
    <div>
      <PageHeader
        eyebrow="Learn · Motion"
        title="Animating elements"
        lead="Use a transition when a state changes and keyframes when something moves by itself. Animate transform, opacity and colours: they never run the layout, so they stay cheap on a full screen."
        accent="#FFB900"
      />

      <SectionHeader accent="#FFB900" icon={<Timer size={16} strokeWidth={1.5} />}>Choose the mechanism</SectionHeader>
      <DataTable
        head={['You want', 'Write']}
        rows={[
          ['A smooth change on :hover, :focus or a class', 'transition on the element, the new value in the state rule'],
          ['Movement that runs by itself', '@keyframes, and animation: name 2s linear infinite'],
          ['Something that plays once when it appears', 'An animation on the class or on [open] that shows it'],
          ['A row, one after another', 'The same animation with another animation-delay per :nth-child()'],
          ['Visible steps, such as a ticking clock', 'steps(4) as the timing function'],
          ['Back and forth', 'infinite alternate'],
        ]}
      />
      <AnimPlayground />

      <SectionHeader accent="#107C10">What each property costs</SectionHeader>
      <DataTable
        head={['Animated', 'Work per frame']}
        rows={[
          ['transform, translate, scale, rotate', 'Paint only'],
          ['Colours, box-shadow, outline', 'Paint only'],
          ['background-position', 'Paint only; pictures and gradients just move'],
          ['opacity', 'Paint only. If the parts of the box overlap, such as text on a background, it is drawn into a temporary texture first; many boxes share one'],
          ['text-shadow: colour and offset', 'Paint only. Changing the blur, the text or its size (also with scale) can paint the glow again'],
          ['Colours inside a gradient, or the size of its box', 'The gradient is painted again'],
          ['width, height, margin, left, gap, font-size', 'Layout and paint. Avoid it for motion'],
          ['display, grid-template-columns, clip-path', 'No animation: the value changes at once'],
        ]}
      />
      <P>
        To let a focused button grow, use <InlineCode>scale: 1.08</InlineCode> and not a larger <InlineCode>width</InlineCode>: the neighbours stay where
        they are and no layout runs. One detail: a transform that appears or disappears runs the layout once, because it decides where absolute boxes
        inside it are placed. The <DocLink to="css-reference">CSS reference</DocLink> can list only the animatable properties.
      </P>

      <SectionHeader accent="#0078D7">Transitions: from one state to another</SectionHeader>
      <CodeBlock language="css" code={`button {
  transition: transform .12s ease-out, background-color .12s;   /* on the base rule: works in both directions */
}
button:focus { transform: translateX(16px); background-color: #ffb000; color: #000; }`} />
      <P>
        A transition that is reversed halfway takes its full time again; browsers shorten it. With short times of 100 to 200 ms nobody notices.
      </P>

      <SectionHeader accent="#0078D7">Keyframes: motion that runs by itself</SectionHeader>
      <CodeBlock language="css" code={`/* A warning while the class is there */
.health.low { animation: warn .5s infinite alternate; }
@keyframes warn { to { background: rgba(120, 0, 0, .7); } }

/* A title that pulses: only the colour of the glow changes */
h1 { animation: glow 1.2s ease-in-out infinite alternate; }
@keyframes glow {
  from { text-shadow: 0 0 16px #44ccff33; }
  to   { text-shadow: 0 0 16px #44ccff; }
}

/* Plays once, each time the dialog opens; the panel fades as one picture */
dialog[open] .box { animation: open .15s ease-out; }
@keyframes open { from { opacity: 0; transform: translateY(12px); } }`} />
      <P>
        A missing <InlineCode>from</InlineCode> or <InlineCode>to</InlineCode> means “the normal style”.{' '}
        <InlineCode>animation-fill-mode: both</InlineCode> shows the first keyframe during the delay and keeps the last one at the end. A negative{' '}
        <InlineCode>animation-delay</InlineCode> starts partway through, and <InlineCode>animation-play-state: paused</InlineCode> holds the present
        picture. Keyframes can also change a variable such as <InlineCode>--x</InlineCode>; everything that uses it follows. If a transition and an
        animation change the same property, the animation wins.
      </P>
      <StaggerDemo />
      <P>To play an animation again from C#, remove its class and add it after the next frame. Removing and adding it in the same frame changes nothing.</P>
      <CodeBlock language="csharp" code={`IEnumerator Replay(Element element)
{
    element.ClassList.Remove("pop");
    yield return null;                // one frame without the class
    element.ClassList.Add("pop");
}`} />

      <SectionHeader accent="#E81123">Respect reduced motion</SectionHeader>
      <Callout tone="red" title="Some players get sick from motion">
        <p>
          Offer a setting and pass it on with <InlineCode>page.ReducedMotion = true</InlineCode>. The rules inside{' '}
          <InlineCode>@media (prefers-reduced-motion: reduce)</InlineCode> then apply. The engine stops nothing by itself: what still moves is your choice.
          Set it again in <InlineCode>Loaded</InlineCode>, because every reload makes a new page.
        </p>
      </Callout>
      <CodeBlock language="css" code={`@media (prefers-reduced-motion: reduce) {
  h1, .health.low { animation: none; }
  button { transition: none; }
}`} />

      <SectionHeader accent="#E81123">Common mistakes</SectionHeader>
      <WrongRight
        pairs={[
          {
            title: 'Fading in a panel',
            wrong: <>Animating <InlineCode>opacity</InlineCode> on every child. The parts show through each other, and each one costs work.</>,
            right: <>One animation on the panel. Since 0.1.4 it fades as one picture; see <DocLink to="styling">Styling</DocLink>.</>,
          },
          {
            title: 'Transition from display: none',
            wrong: <>A <InlineCode>transition</InlineCode> on something that is just being shown. There is no earlier style to start from.</>,
            right: <>An <InlineCode>animation</InlineCode> on the class or on <InlineCode>[open]</InlineCode>. It starts when the element appears.</>,
          },
        ]}
      />
      <Procedure
        title="check motion without Unity"
        steps={[
          <>For keyframes, run <InlineCode>render</InlineCode> with <InlineCode>--time 0.1</InlineCode> and <InlineCode>--time 0.3</InlineCode> and compare the pictures.</>,
          <>For a transition, change the state first: <InlineCode>--input "down wait:0.05"</InlineCode> shows it shortly after the focus moved.</>,
          <>Look at the neighbours. If they move too, the animation changes the layout.</>,
        ]}
        verify="the pictures differ only in the element that moves."
      />
    </div>
  );
}
