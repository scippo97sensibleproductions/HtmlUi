import * as React from 'react';
import { Play, Timer } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import {Callout, CodeBlock, DataTable, InlineCode, PageHeader, P, Procedure, SectionHeader, WrongRight, DocLink } from '@/components/docs';
import { Playground, Segmented, SliderField } from '@/components/playground';

type Mode = 'transition' | 'keyframes' | 'steps';
type Prop = 'transform' | 'opacity' | 'colour' | 'background-position' | 'width';

const EASINGS = ['ease', 'linear', 'ease-in-out', 'ease-out'] as const;

function AnimPlayground() {
  const [mode, setMode] = React.useState<Mode>('transition');
  const [prop, setProp] = React.useState<Prop>('transform');
  const [dur, setDur] = React.useState(0.6);
  const [easing, setEasing] = React.useState<(typeof EASINGS)[number]>('ease-out');
  const [on, setOn] = React.useState(false);
  const [runId, setRunId] = React.useState(0);
  const expensive = prop === 'width';

  const previewStyle: React.CSSProperties = {};
  if (prop === 'transform') previewStyle.transform = on ? 'translateX(56px) scale(1.15)' : 'translateX(0) scale(1)';
  if (prop === 'opacity') previewStyle.opacity = on ? 0.25 : 1;
  if (prop === 'colour') previewStyle.backgroundColor = on ? '#E81123' : '#0078D7';
  if (prop === 'background-position') { previewStyle.backgroundImage = 'linear-gradient(90deg,#0078D7 50%,#00A5A5 50%)'; previewStyle.backgroundSize = '200% 100%'; previewStyle.backgroundPosition = on ? '100% 0' : '0 0'; }
  if (prop === 'width') previewStyle.width = on ? 320 : 140;
  const transition = mode === 'transition'
    ? `transition: ${prop === 'colour' ? 'background-color' : prop} ${dur}s ${easing};`
    : mode === 'steps'
      ? `transition: ${prop === 'colour' ? 'background-color' : prop} ${dur}s steps(6);`
      : `animation: pulse ${dur}s ${easing} infinite alternate;`;

  const code = `.box {\n  ${transition}\n}\n.box.${on ? 'on' : 'active'} {\n  ${prop === 'transform' ? 'transform: translateX(56px) scale(1.15);' : prop === 'colour' ? 'background-color: #E81123;' : prop === 'opacity' ? 'opacity: .25;' : prop === 'width' ? 'width: 320px;' : 'background-position: 100% 0;'}\n}${mode === 'keyframes' ? `\n@keyframes pulse {\n  from { opacity: .45; transform: scale(1); }\n  to   { opacity: 1; transform: scale(1.2); }\n}` : ''}${expensive ? '\n/* ⚠ width animates layout every frame — included to show the cost, not as advice */' : ''}`;

  return (
    <Playground
      title="Animation playground: choose a property, check its cost"
      code={code}
      controls={
        <>
          <Segmented label="mechanism" value={mode} onChange={setMode} options={['transition', 'keyframes', 'steps'] as const} />
          <Segmented label="property" value={prop} onChange={setProp} options={['transform', 'opacity', 'colour', 'background-position', 'width'] as const} />
          <Segmented label="easing" value={easing} onChange={setEasing} options={EASINGS} />
          <SliderField label="duration" value={dur} min={0.1} max={3} step={0.1} unit="s" onChange={setDur} />
          <Button size="sm" onClick={() => { setOn((v) => !v); setRunId((v) => v + 1); }}>
            <Play size={14} strokeWidth={1.5} /> {on ? 'Reverse' : 'Run'} (×{runId})
          </Button>
        </>
      }
    >
      <div className="flex h-24 items-center border border-dashed border-metro-input-border px-4">
        <div
          key={mode === 'keyframes' ? runId : 'stable'}
          className="flex h-16 w-[140px] shrink-0 items-center justify-center font-mono text-[12px] font-bold text-white"
          style={{
            backgroundColor: '#0078D7',
            ...previewStyle,
            transition: mode === 'keyframes'
              ? 'none'
              : `${prop === 'colour' ? 'background-color' : prop} ${dur}s ${mode === 'steps' ? 'steps(6)' : easing}`,
            animation: mode === 'keyframes' ? `demoPulse ${dur}s ${easing} infinite alternate` : undefined,
          }}
        >
          {prop}
        </div>
      </div>
      <p className="mt-3 font-mono text-[11px] text-metro-text-secondary">
        {expensive
          ? 'width: layout runs every frame while this animates. Colour/transform/opacity/background-position never touch layout.'
          : mode === 'keyframes'
            ? 'Keyframes run by themselves (infinite alternate here). Transitions need a state change to run between.'
            : 'A transition reverses over its full duration when the state flips back — no shortcut (a documented browser difference).'}
      </p>
    </Playground>
  );
}

function StaggerDemo() {
  const [play, setPlay] = React.useState(0);
  return (
    <Playground
      title="Stagger: one animation, per-child delay"
      code={`.row > * { animation: pop .35s ease-out both; }
.row > *:nth-child(1) { animation-delay: 0s; }
.row > *:nth-child(2) { animation-delay: .12s; }
.row > *:nth-child(3) { animation-delay: .24s; }
@keyframes pop { from { opacity: 0; transform: translateY(14px); } }`}
      controls={<Button size="sm" onClick={() => setPlay((v) => v + 1)}><Play size={14} strokeWidth={1.5} /> Replay</Button>}
    >
      <div key={play} className="flex gap-3">
        {[0, 1, 2, 3, 4].map((i) => (
          <div
            key={i}
            className="flex size-14 items-center justify-center font-mono text-[13px] font-bold text-white"
            style={{ background: ['#0078D7', '#6B2C91', '#D83B01', '#107C10', '#00A5A5'][i], animation: `demoPop .35s ease-out ${i * 0.12}s both` }}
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
        lead="Animate a state change with a transition or with keyframes. Transform, opacity, colour and background-position do not trigger layout. Animating width or height does trigger layout, on every frame. Every duration and easing below is live."
        accent="#FFB900"
      />

      <SectionHeader accent="#FFB900" icon={<Timer size={16} strokeWidth={1.5} />}>Animate a state change, step by step</SectionHeader>
      <Procedure
        title="animate :focus"
        steps={[
          <>Put the <InlineCode>transition</InlineCode> on the base rule. For example, <InlineCode>transition: transform .15s ease-out, background-color .15s;</InlineCode></>,
          <>Change only paint properties in the state rule: <InlineCode>button:focus {'{'} transform: translateX(16px); background-color: #ffb000; {'}'}</InlineCode></>,
          <>Do not animate width, height, margin or left. Each of those properties re-runs layout on every frame.</>,
          <>Render with <InlineCode>--time 0.1</InlineCode> and <InlineCode>--time 0.3</InlineCode> to see the halfway and finished states.</>,
        ]}
        verify="focus moves over about 150 ms. Reversing the state takes the full duration. The CLI frames show no layout jump."
      />

      <SectionHeader accent="#FFB900" icon={<Timer size={16} strokeWidth={1.5} />}>Choose the mechanism</SectionHeader>
      <DataTable
        head={['You want', 'Mechanism', 'Write']}
        rows={[
          ['State change (hover/focus/class)', 'transition', 'transition: transform .15s ease-out; then a different value under :focus'],
          ['Movement that runs by itself', '@keyframes', 'animation: name 2s linear infinite;'],
          ['Plays once when something appears', 'animation on the showing class/[open]', 'Remove the class, re-add it after the next frame to replay'],
          ['A row, one after another', 'same animation + :nth-child delays', 'animation-delay differs per child (demo below)'],
          ['Stepped movement', 'steps() timing', 'transition: transform 1s steps(4);'],
          ['Loops that alternate direction', 'alternate, with reverse if needed', 'animation: warn .5s infinite alternate;'],
        ]}
      />
      <AnimPlayground />

      <SectionHeader accent="#107C10">Paint-only properties and layout properties</SectionHeader>
      <div className="my-4 flex flex-wrap gap-2">
        <Badge variant="green">transform — paint only</Badge>
        <Badge variant="green">opacity — paint only</Badge>
        <Badge variant="green">colour — paint only</Badge>
        <Badge variant="green">background-position — paint only (UVs move, no rebake)</Badge>
        <Badge variant="red">width/height/margin — layout every frame</Badge>
        <Badge variant="red">resizing a gradient box — layout + rebake</Badge>
      </div>
      <P>
        Prefer <InlineCode>scale</InlineCode>/<InlineCode>translate</InlineCode> over resizing the box: the menu example scales the focused
        button (<InlineCode>button:focus {'{'} scale: 1.08 {'}'}</InlineCode>) and the HUD slot (<InlineCode>.on {'{'} scale: 1.12 {'}'}</InlineCode>)
        instead of changing width. A transform that appears or disappears is the one exception. It re-places absolute and fixed descendants
        at once because the transform creates their containing block.
      </P>
      <StaggerDemo />

      <SectionHeader accent="#0078D7">Keyframes, fill modes and delays</SectionHeader>
      <CodeBlock language="css" code={`@keyframes warn { to { background: rgba(120, 0, 0, .7); } }
.health.low { animation: warn .5s infinite alternate; }

dialog[open] .box { animation: pop .15s ease-out; }
@keyframes pop {
  from { opacity: 0; transform: translate(-50%, -40%); }
  to   { opacity: 1; transform: translate(-50%, -50%); }
}

/* longhands when one animation needs its own pace */
animation-duration: 2s;
animation-delay: -0.5s;            /* negative = start part-way through */
animation-fill-mode: both;         /* first/last keyframe shows while waiting/finished */
animation-play-state: paused;      /* hold place (e.g. while a dialog is behind) */`} />
      <P>
        When an animation and a transition both target one property, the animation wins. Keyframes can animate custom properties such as{' '}
        <InlineCode>--x</InlineCode>. Properties that reference the variable then follow the animated value. Since 0.1.2,{' '}
        <InlineCode>!important</InlineCode> inside keyframes no longer overrides the easing function. A negative duration or delay starts the
        effect part-way through. The <DocLink to="css-reference">CSS reference</DocLink> lists
        every <InlineCode>animation-*</InlineCode> and <InlineCode>transition-*</InlineCode> longhand and marks each property animatable or not.
      </P>

      <SectionHeader accent="#E81123">Reduced motion & replay</SectionHeader>
      <Callout tone="red" title="prefers-reduced-motion">
        <p>
          Wrap non-essential motion in <InlineCode>@media (prefers-reduced-motion: reduce)</InlineCode>, or set{' '}
          <InlineCode>page.ReducedMotion = true</InlineCode> from C# for the same environment without the media query. The engine honours it;
          your game still decides what “reduced” plays.
        </p>
      </Callout>
      <CodeBlock language="csharp" code={`// Replay an appear-once animation: remove the class, add it back next frame.
element.ClassList.Remove("pop");
// Wait one update frame (e.g. via your game loop), then re-add:
element.ClassList.Add("pop");`} />
      <P>
        In C#, remove the class, wait one update frame, then add it again. The animation restarts because you removed and recreated its start
        condition. Keep motion functional: show orientation or a state change, and stop there. Use 150–200 ms with ease timing. Do not use
        bounce, spring or elastic easing (style guide §7).
      </P>

      <WrongRight
        pairs={[
          {
            title: 'Animating size vs paint',
            wrong: <><InlineCode>transition: width .3s;</InlineCode> (or <InlineCode>left</InlineCode>/<InlineCode>margin</InlineCode>) — layout runs every frame; resizing a gradient box also rebakes it.</>,
            right: <>Animate <InlineCode>transform</InlineCode> (prefer <InlineCode>scale</InlineCode>/<InlineCode>translate</InlineCode>), <InlineCode>opacity</InlineCode>, colour, <InlineCode>background-position</InlineCode> (UVs move, no rebake).</>,
          },
          {
            title: 'Replaying an appear-once animation',
            wrong: <>Re-adding a class that never left — nothing restarts, because the start condition never changed.</>,
            right: <>Remove the class, wait one update frame, add it again. You recreated the start condition, so the animation replays.</>,
          },
          {
            title: 'Transition vs keyframes',
            wrong: <>A transition for motion that must run by itself (nothing changes to trigger it), or keyframes for a plain hover/focus state change.</>,
            right: <>State change → <InlineCode>transition</InlineCode> on the base rule. Self-running loop → <InlineCode>@keyframes</InlineCode> + <InlineCode>infinite alternate</InlineCode> as needed.</>,
          },
          {
            title: 'Reversing mid-flight',
            wrong: <>Expecting a reversed transition to finish early — it takes its full duration again (documented browser difference).</>,
            right: <>Budget the full duration both ways, or use keyframes with <InlineCode>animation-play-state: paused</InlineCode> to hold a place.</>,
          },
        ]}
      />

      <SectionHeader accent="#FFB900" icon={<Timer size={16} strokeWidth={1.5} />}>Worked examples — three complete patterns</SectionHeader>
      <P>Copy each block whole. Together they cover every row of the mechanism table above.</P>
      <CodeBlock language="css" code={`/* A · state change (transition) — the pause-menu focus shift */
button { transition: transform .12s ease-out, background-color .12s; }
button:focus { transform: translateX(16px); background-color: #ffb000; color: #000; }

/* B · self-running warning (keyframes) — the HUD low-health pulse */
@keyframes warn { to { background: rgba(120, 0, 0, .7); } }
.health.low { animation: warn .5s infinite alternate; }

/* C · appear-once (animation on the showing state) — the dialog pop */
dialog[open] .box { animation: pop .15s ease-out; }
@keyframes pop {
  from { opacity: 0; transform: translate(-50%, -40%); }
  to   { opacity: 1; transform: translate(-50%, -50%); }
}
/* Replay from C#: remove the class, wait one frame, re-add it (above). */

/* D · staggered row — one animation, per-child delay */
.row > * { animation: pop-in .35s ease-out both; }
.row > *:nth-child(2) { animation-delay: .12s; }
.row > *:nth-child(3) { animation-delay: .24s; }
@keyframes pop-in { from { opacity: 0; transform: translateY(14px); } }

/* E · stepped tick (steps timing) — the marching border */
.tile:focus .fill::after { animation: march .5s steps(2) infinite; }
@keyframes march { to { background-position-x: 20px; } }`} />
      <Procedure
        title="verify motion without Unity"
        steps={[
          <>Render the state change at <InlineCode>--time 0.1</InlineCode> and <InlineCode>--time 0.3</InlineCode>. The halfway frame shows interpolation; the finished frame shows the end state, with no layout jump.</>,
          <>For keyframes, render at two times inside one loop. The alternate direction must visibly reverse.</>,
          <>Toggle reduced motion (<InlineCode>page.ReducedMotion = true</InlineCode> or the media query) and confirm only essential motion remains.</>,
        ]}
        verify="halfway and finished frames differ smoothly; reversing takes the full duration; reduced motion kills the decorative loops."
      />
    </div>
  );
}
