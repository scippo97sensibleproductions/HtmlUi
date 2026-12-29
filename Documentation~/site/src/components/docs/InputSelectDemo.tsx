import * as React from 'react';
import { ChevronDown } from 'lucide-react';
import { cn } from '@/lib/utils';

interface Choice { value: string; label: string; disabled?: boolean }

const CHOICES: readonly Choice[] = [
  { value: '1280x720', label: '1280 × 720' },
  { value: '1920x1080', label: '1920 × 1080' },
  { value: '2560x1440', label: '2560 × 1440' },
  { value: '3840x2160', label: '3840 × 2160', disabled: true },
  { value: '5120x1440', label: '5120 × 1440' },
];

/**
 * A browser simulation of how HtmlUi drives a <select>: Enter opens and
 * chooses, up and down skip disabled options and stop at the ends, Escape
 * closes without a choice, and input + change arrive once per new choice.
 * (The engine moves real focus to the option; here aria-activedescendant
 * plays that part, which is the accessible pattern on the web.)
 */
export function InputSelectDemo() {
  const id = React.useId();
  const [open, setOpen] = React.useState(false);
  const [chosen, setChosen] = React.useState(1);
  const [active, setActive] = React.useState(1);
  const [log, setLog] = React.useState('Open the list with a click or Enter. The event log appears here.');

  const show = () => { setActive(chosen); setOpen(true); setLog(':open matches the select. The chosen option has the focus.'); };
  const close = (why: string) => { setOpen(false); setLog(why); };
  const choose = (index: number) => {
    if (CHOICES[index].disabled) return;
    setOpen(false);
    if (index === chosen) { setLog('Same option chosen again: the list closes and no event is sent.'); return; }
    setChosen(index);
    setLog(`input, then change → SelectControl.ValueOf(select) == "${CHOICES[index].value}"`);
  };
  const step = (direction: 1 | -1) => {
    let next = active + direction;
    while (CHOICES[next]?.disabled) next += direction;
    if (CHOICES[next]) setActive(next);
  };

  const onKeyDown = (e: React.KeyboardEvent) => {
    if (!open) return; // Enter and Space reach the button as a click, which opens the list.
    if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); step(e.key === 'ArrowDown' ? 1 : -1); }
    else if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); choose(active); }
    else if (e.key === 'Escape') { e.preventDefault(); close('Escape or gamepad B: closed without a choice, no event.'); }
  };

  return (
    <div className="my-4 border border-metro-border bg-metro-card">
      <div className="flex flex-wrap items-center justify-between gap-2 border-b border-metro-border bg-metro-surface px-4 py-2">
        <span className="text-[12px] font-bold uppercase tracking-wider text-metro-text">Dropdown</span>
        <span className="font-mono text-[11px] text-metro-text-secondary">browser simulation of the engine&apos;s behaviour</span>
      </div>
      <div className="min-h-72 bg-[#1B1F3B] p-5 text-white">
        <div className="flex flex-wrap items-center gap-x-8 gap-y-2">
          <span id={`${id}-label`} className="text-[15px]">Resolution</span>
          <div className="relative w-60" onBlur={(e) => { if (open && !e.currentTarget.contains(e.relatedTarget)) close('Focus left the list: closed without a choice.'); }}>
            <button
              type="button"
              role="combobox"
              aria-labelledby={`${id}-label ${id}-value`}
              aria-haspopup="listbox"
              aria-expanded={open}
              aria-controls={`${id}-list`}
              aria-activedescendant={open ? `${id}-${active}` : undefined}
              onClick={() => (open ? close('Clicked the select again: closed.') : show())}
              onKeyDown={onKeyDown}
              className={cn('flex w-full items-center justify-between border-2 bg-[#3A3E5C] px-3 py-2 text-left text-[15px] focus:border-[#3FD0C9] focus:outline-none', open ? 'border-[#3FD0C9]' : 'border-[#7F83A0]')}
            >
              <span id={`${id}-value`}>{CHOICES[chosen].label}</span>
              <ChevronDown size={16} className="text-[#3FD0C9]" aria-hidden />
            </button>
            {open && (
              <div id={`${id}-list`} role="listbox" aria-labelledby={`${id}-label`} className="absolute inset-x-0 top-full z-10 mt-2 border-2 border-[#3FD0C9] bg-[#241C46] p-2">
                {CHOICES.map((choice, i) => (
                  // The keyboard path is on the combobox button, which keeps the DOM focus.
                  // eslint-disable-next-line jsx-a11y/click-events-have-key-events
                  <div
                    key={choice.value}
                    id={`${id}-${i}`}
                    role="option"
                    tabIndex={-1}
                    aria-selected={i === chosen}
                    aria-disabled={choice.disabled}
                    onMouseDown={(e) => e.preventDefault()}
                    onMouseEnter={() => { if (!choice.disabled) setActive(i); }}
                    onClick={() => choose(i)}
                    className={cn('px-3 py-1.5 text-[15px]',
                      choice.disabled ? 'text-[#9A97B0]' : 'cursor-default',
                      i === chosen && 'font-bold',
                      i === active ? 'bg-[#3FD0C9] text-[#10122A]' : i === chosen && 'text-[#3FD0C9]')}
                  >
                    {choice.label}
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
      <p aria-live="polite" className="border-t border-metro-border px-4 py-3 font-mono text-[11px] text-metro-text-secondary">{log}</p>
    </div>
  );
}
