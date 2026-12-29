import * as React from 'react';
import { cn } from '@/lib/utils';

type ItemId = 'sword' | 'shield' | 'potion';
type Kind = 'weapon' | 'armor' | 'potion';

const COLUMNS = 4;
const ITEMS: Record<ItemId, { label: string; kind: Kind }> = {
  sword: { label: 'Sword', kind: 'weapon' },
  shield: { label: 'Shield', kind: 'armor' },
  potion: { label: 'Potion', kind: 'potion' },
};
const ITEM_IDS = Object.keys(ITEMS) as ItemId[];

/** Two rows of four: three bag slots and one equipment slot each. */
const SLOTS: readonly { name: string; accepts?: Kind }[] = [
  { name: 'Bag 1' }, { name: 'Bag 2' }, { name: 'Bag 3' }, { name: 'Hand', accepts: 'weapon' },
  { name: 'Bag 4' }, { name: 'Bag 5' }, { name: 'Bag 6' }, { name: 'Body', accepts: 'armor' },
];

interface Carry { item: ItemId; over: number; byKeys: boolean }

/**
 * A browser simulation of HtmlUi drag and drop. The mouse path uses the
 * browser's own drag events; the G / arrows / Enter / Escape path, which
 * browsers do not have, is written here by hand to act like the engine.
 */
export function InputDragDemo() {
  const [places, setPlaces] = React.useState<Record<ItemId, number>>({ sword: 0, shield: 1, potion: 4 });
  const [carry, setCarry] = React.useState<Carry | null>(null);
  const [log, setLog] = React.useState<readonly string[]>(['Drag an item, or focus one and press G.']);
  const itemRefs = React.useRef<Partial<Record<ItemId, HTMLDivElement | null>>>({});
  const refocus = React.useRef<ItemId | null>(null);

  // A drop builds the item in another slot; the focus goes with it, as in the engine.
  React.useEffect(() => {
    if (!refocus.current) return;
    itemRefs.current[refocus.current]?.focus();
    refocus.current = null;
  }, [places]);

  const say = (...lines: string[]) => setLog((old) => [...lines, ...old].slice(0, 5));
  const itemAt = (slot: number) => ITEM_IDS.find((id) => places[id] === slot);
  const isWelcome = (item: ItemId, slot: number) => {
    const { accepts } = SLOTS[slot];
    return itemAt(slot) === undefined && (accepts === undefined || accepts === ITEMS[item].kind);
  };

  const moveOver = (item: ItemId, slot: number, byKeys: boolean) => {
    if (carry?.over === slot) return;
    setCarry({ item, over: slot, byKeys });
    say(`dragover on ${SLOTS[slot].name} → ${isWelcome(item, slot) ? 'PreventDefault(): accepted' : 'not accepted'}`);
  };
  const drop = (item: ItemId, slot: number) => {
    setCarry(null);
    if (!isWelcome(item, slot)) { say('dragend, e.Dropped == false'); return; }
    refocus.current = item;
    setPlaces((old) => ({ ...old, [item]: slot }));
    say(`dragend, e.Dropped == true`, `drop on ${SLOTS[slot].name}`);
  };
  const cancel = () => { setCarry(null); say('dragend, e.Dropped == false'); };

  const onKeyDown = (e: React.KeyboardEvent, item: ItemId) => {
    const carrying = carry?.byKeys && carry.item === item ? carry : null;
    if (e.key.toLowerCase() === 'g' && !e.ctrlKey && !e.metaKey && !e.altKey) {
      e.preventDefault();
      if (carrying) drop(item, carrying.over);
      else { setCarry({ item, over: places[item], byKeys: true }); say(`dragstart on ${ITEMS[item].label} (picked up by key)`); }
      return;
    }
    if (!carrying) return;
    if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); drop(item, carrying.over); return; }
    if (e.key === 'Escape') { e.preventDefault(); cancel(); return; }
    const column = carrying.over % COLUMNS;
    const next = e.key === 'ArrowRight' && column < COLUMNS - 1 ? carrying.over + 1
      : e.key === 'ArrowLeft' && column > 0 ? carrying.over - 1
      : e.key === 'ArrowDown' && carrying.over + COLUMNS < SLOTS.length ? carrying.over + COLUMNS
      : e.key === 'ArrowUp' && carrying.over >= COLUMNS ? carrying.over - COLUMNS : null;
    if (e.key.startsWith('Arrow')) e.preventDefault();
    if (next !== null) moveOver(item, next, true);
  };

  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-metro-border bg-metro-surface px-4 py-2">
        <span className="text-[12px] font-bold uppercase tracking-wider text-metro-text">Backpack and equipment</span>
        <span className="font-mono text-[11px] text-metro-text-secondary">browser simulation: G picks up, arrows, Enter, Escape</span>
      </div>
      <div className="grid grid-cols-4 gap-2 bg-[#1B1F3B] p-3 text-white sm:gap-3 sm:p-5">
        {SLOTS.map((slot, i) => {
          const item = itemAt(i);
          const isOver = carry?.over === i;
          const accepted = isOver && isWelcome(carry.item, i);
          return (
            <div
              key={slot.name}
              role="group"
              aria-label={slot.accepts ? `${slot.name}, takes ${slot.accepts}` : slot.name}
              onDragOver={(e) => {
                if (!carry) return;
                if (isWelcome(carry.item, i)) e.preventDefault();
                moveOver(carry.item, i, false);
              }}
              onDrop={(e) => { if (carry) { e.preventDefault(); drop(carry.item, i); } }}
              className={cn('relative flex h-24 flex-col border-2 p-1 sm:h-28',
                accepted ? 'border-[#3FD0C9] bg-[#1F4A55]' : isOver && carry.byKeys ? 'border-white bg-[#2A2E4C]' : 'border-[#565B80] bg-[#2A2E4C]')}
            >
              <span className="px-1 font-mono text-[10px] text-[#C5C8DE]">{slot.name}{slot.accepts ? `: ${slot.accepts}` : ''}</span>
              {item && (
                <div
                  ref={(el) => { itemRefs.current[item] = el; }}
                  role="button"
                  tabIndex={0}
                  draggable
                  aria-label={`${ITEMS[item].label}. Press G to pick up.`}
                  onKeyDown={(e) => onKeyDown(e, item)}
                  onBlur={() => { if (carry?.byKeys && carry.item === item) cancel(); }}
                  onDragStart={(e) => {
                    e.dataTransfer.setData('text/plain', item);
                    e.dataTransfer.effectAllowed = 'move';
                    setCarry({ item, over: i, byKeys: false });
                    say(`dragstart on ${ITEMS[item].label}`);
                  }}
                  onDragEnd={() => { if (carry) cancel(); }}
                  className={cn('flex flex-1 cursor-grab items-center justify-center bg-[#4A5288] text-[13px] font-bold focus:outline focus:outline-[3px] focus:outline-[#FFD23F] sm:text-[15px]',
                    carry?.item === item && 'opacity-40')}
                >
                  {ITEMS[item].label}
                </div>
              )}
              {isOver && carry.byKeys && carry.item !== item && (
                <span className="pointer-events-none absolute inset-x-2 bottom-2 top-7 flex -translate-y-1.5 translate-x-1.5 items-center justify-center bg-[#5A64A3] text-[13px] font-bold shadow-[0_8px_16px_#000]" aria-hidden>
                  {ITEMS[carry.item].label}
                </span>
              )}
            </div>
          );
        })}
      </div>
      <div className="border-t border-metro-border px-4 py-3">
        <p className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Events, newest first</p>
        <div aria-live="polite" className="min-h-24">
          {log.map((line, i) => <p key={`${log.length - i}-${line}`} className="font-mono text-[11px] leading-relaxed text-metro-text-body">{line}</p>)}
        </div>
      </div>
    </div>
  );
}
