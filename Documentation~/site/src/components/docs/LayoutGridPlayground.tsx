import * as React from 'react';
import { Playground, Segmented, SliderField, ToggleField } from '@/components/playground';

type Columns = 'repeat(4, 1fr)' | '1fr 2fr 1fr' | '160px 1fr' | 'auto-fill' | 'auto-fit';
type Place = 'stretch' | 'center' | 'end';

const COLUMN_OPTIONS: readonly { value: Columns; label: string }[] = [
  { value: 'repeat(4, 1fr)', label: 'repeat(4, 1fr)' },
  { value: '1fr 2fr 1fr', label: '1fr 2fr 1fr' },
  { value: '160px 1fr', label: '160px 1fr' },
  { value: 'auto-fill', label: 'auto-fill' },
  { value: 'auto-fit', label: 'auto-fit' },
];
const PLACES = ['stretch', 'center', 'end'] as const;

/** Sizes of the columns the browser made, read again whenever the grid or its rules change. */
function useColumnSizes(columns: string, gap: number, count: number) {
  const ref = React.useRef<HTMLDivElement>(null);
  const [sizes, setSizes] = React.useState<number[]>([]);
  React.useEffect(() => {
    const grid = ref.current;
    if (!grid) return;
    // An observer reports once when it starts, then on every new size.
    const observer = new ResizeObserver(() => {
      setSizes(getComputedStyle(grid).gridTemplateColumns.split(' ').map((s) => Math.round(parseFloat(s))));
    });
    observer.observe(grid);
    return () => observer.disconnect();
  }, [columns, gap, count]);
  return { ref, sizes };
}

/** Tracks, fr, minmax(), auto-fill and spanning on one live grid. Every rule it writes also works in HtmlUi. */
export function LayoutGridPlayground() {
  const [kind, setKind] = React.useState<Columns>('auto-fill');
  const [min, setMin] = React.useState(96);
  const [gap, setGap] = React.useState(12);
  const [width, setWidth] = React.useState(100);
  const [count, setCount] = React.useState(7);
  const [big, setBig] = React.useState(true);
  const [dense, setDense] = React.useState(false);
  const [place, setPlace] = React.useState<Place>('stretch');
  const repeats = kind === 'auto-fill' || kind === 'auto-fit';
  const columns = repeats ? `repeat(${kind}, minmax(${min}px, 1fr))` : kind;
  const { ref, sizes } = useColumnSizes(columns, gap, count);
  const used = sizes.filter((s) => s > 0);

  const code = `.slots {
  display: grid;
  grid-template-columns: ${columns};
  grid-auto-rows: 64px;${dense ? '\n  grid-auto-flow: row dense;' : ''}
  gap: ${gap}px;${place === 'stretch' ? '' : `\n  place-items: ${place};`}
}${big ? '\n.big { grid-column: span 2; grid-row: span 2; }' : ''}`;

  return (
    <Playground
      title="Grid playground"
      code={code}
      controls={
        <>
          <Segmented label="grid-template-columns" value={kind} onChange={setKind} options={COLUMN_OPTIONS} />
          <Segmented label="place-items" value={place} onChange={setPlace} options={PLACES} />
          {repeats && <SliderField label="minmax minimum" value={min} min={60} max={200} step={4} unit="px" onChange={setMin} />}
          <SliderField label="grid width" value={width} min={40} max={100} unit="%" onChange={setWidth} />
          <SliderField label="gap" value={gap} min={0} max={32} unit="px" onChange={setGap} />
          <SliderField label="items" value={count} min={2} max={14} onChange={setCount} />
          <ToggleField label="item 3 spans 2 × 2" checked={big} onChange={setBig} />
          <ToggleField label="dense" checked={dense} onChange={setDense} />
        </>
      }
    >
      <div
        ref={ref}
        className="border border-dashed border-metro-input-border"
        style={{
          display: 'grid', width: `${width}%`, gap, gridTemplateColumns: columns, gridAutoRows: 64,
          gridAutoFlow: dense ? 'row dense' : 'row', placeItems: place,
        }}
      >
        {Array.from({ length: count }, (_, i) => (
          <div
            key={i}
            className="flex min-w-8 items-center justify-center p-2 font-mono text-[13px] font-bold text-white"
            style={{
              background: i === 2 && big ? '#6B2C91' : '#0078D7',
              gridColumn: i === 2 && big ? 'span 2' : undefined,
              gridRow: i === 2 && big ? 'span 2' : undefined,
            }}
          >
            {i + 1}
          </div>
        ))}
      </div>
      <p className="mt-3 font-mono text-[11px] leading-relaxed text-metro-text-secondary">
        {used.length} columns: {used.map((s) => `${s}px`).join(' · ')}
        {sizes.length > used.length && ` (auto-fit closed ${sizes.length - used.length} empty)`}
      </p>
    </Playground>
  );
}
