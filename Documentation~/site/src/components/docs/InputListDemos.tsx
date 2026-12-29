import * as React from 'react';
import { Button } from '@/components/ui/button';
import { Playground, ToggleField } from '@/components/playground';

interface Player { id: number; name: string; score: number }

const START: readonly Player[] = [
  { id: 1, name: 'Robin', score: 40 },
  { id: 2, name: 'Ada', score: 75 },
  { id: 3, name: 'Moss', score: 20 },
  { id: 4, name: 'Juno', score: 60 },
];

const byScore = (players: readonly Player[]) => [...players].sort((a, b) => b.score - a.score);

/**
 * What a key does for a list: rows move, and the focus and the text being
 * typed move with them. React's keyed children behave like PageList here,
 * so the demo shows the effect without a second implementation.
 */
export function InputKeyedListDemo() {
  const [players, setPlayers] = React.useState<readonly Player[]>(() => byScore(START));
  const [isRunning, setRunning] = React.useState(false);
  const nextId = React.useRef(START.length + 1);

  React.useEffect(() => {
    if (!isRunning) return;
    const timer = window.setInterval(() => {
      setPlayers((old) => byScore(old.map((p) => ({ ...p, score: Math.floor(Math.random() * 100) }))));
    }, 1500);
    return () => window.clearInterval(timer);
  }, [isRunning]);

  const add = () => {
    const id = nextId.current++;
    setPlayers((old) => byScore([...old, { id, name: `Guest ${id}`, score: Math.floor(Math.random() * 100) }]));
  };

  return (
    <Playground
      title="Keyed rows (browser simulation of AddList)"
      controls={
        <>
          <ToggleField label="Update(players) every 1.5 s" checked={isRunning} onChange={setRunning} />
          <Button size="sm" variant="secondary" onClick={add}>Add a player</Button>
        </>
      }
    >
      <p className="mb-3 text-[13px] leading-relaxed text-metro-text-secondary">
        Start the updates, then type a note. The rows are sorted by score and change places, but your row keeps the focus and the text.
      </p>
      <ul className="mx-auto max-w-lg border border-metro-border">
        {players.map((p) => (
          <li key={p.id} className="flex items-center gap-3 border-b border-metro-border-subtle bg-metro-surface px-3 py-2 last:border-b-0">
            <span className="w-8 text-right font-mono text-[13px] text-metro-text">{p.score}</span>
            <span className="w-20 truncate text-[13px] text-metro-text">{p.name}</span>
            <input aria-label={`Note about ${p.name}`} placeholder="note"
              className="h-8 min-w-0 flex-1 border border-metro-input-border bg-metro-input-bg px-2 font-mono text-[12px] text-metro-text placeholder:text-metro-text-disabled focus:border-[#0078D7] focus:outline-none" />
            <Button size="sm" variant="secondary" aria-label={`Kick ${p.name}`} onClick={() => setPlayers((old) => old.filter((o) => o.id !== p.id))}>Kick</Button>
          </li>
        ))}
        {players.length === 0 && <li className="px-3 py-4 text-center font-mono text-[12px] text-metro-text-secondary">empty list</li>}
      </ul>
    </Playground>
  );
}

const COUNT = 10_000;
const ROW = 40;
const VIEW = 280;
const SPARE = 4;

/** Only the rows near the visible part exist, plus the first and the last, as in RowWindow. */
export function InputVirtualListDemo() {
  const scroller = React.useRef<HTMLDivElement>(null);
  const [top, setTop] = React.useState(0);
  const first = Math.max(Math.floor(top / ROW) - SPARE, 0);
  const end = Math.min(Math.ceil((top + VIEW) / ROW) + SPARE, COUNT);
  const built = [...new Set([0, ...Array.from({ length: end - first }, (_, i) => first + i), COUNT - 1])];
  const scrollTo = (index: number) => scroller.current?.scrollTo({ top: index * ROW });

  return (
    <Playground
      title="10,000 rows (browser simulation of AddVirtualList)"
      controls={
        <>
          <Button size="sm" variant="secondary" onClick={() => scrollTo(0)}>First</Button>
          <Button size="sm" variant="secondary" onClick={() => scrollTo(5000)}>ScrollTo(item 5001)</Button>
          <Button size="sm" variant="secondary" onClick={() => scrollTo(COUNT)}>Last</Button>
          <span className="pb-1 font-mono text-[11px] text-metro-text-secondary">{built.length} rows built of {COUNT.toLocaleString('en-US')}</span>
        </>
      }
    >
      <div ref={scroller} onScroll={(e) => setTop(e.currentTarget.scrollTop)} className="mx-auto max-w-lg overflow-y-auto border border-metro-border bg-metro-surface" style={{ height: VIEW }}>
        <div className="relative" style={{ height: COUNT * ROW }}>
          {built.map((i) => (
            <button key={i} type="button" style={{ top: i * ROW, height: ROW }}
              className="absolute inset-x-0 flex items-center justify-between border-b border-metro-border-subtle px-4 text-left text-[13px] text-metro-text focus:bg-[#0078D7] focus:text-white focus:outline-none">
              <span>Item {i + 1}</span><span className="font-mono text-[11px]">key {i}</span>
            </button>
          ))}
        </div>
      </div>
    </Playground>
  );
}
