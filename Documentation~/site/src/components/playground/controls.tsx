import * as React from 'react';
import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';
import { Slider } from '@/components/ui/slider';
import { Checkbox } from '@/components/ui/checkbox';

/* Playground controls: controlled inputs (value + onChange) shared by every
   tutorial demo. State lives in the page; these only render it. */

/** One selectable option: a stable value plus the label shown to the reader. */
export interface SegmentedOption<T extends string = string> {
  value: T;
  label: string;
}

export interface SegmentedProps<T extends string> {
  label: string;
  value: T;
  onChange: (v: T) => void;
  options: readonly (T | SegmentedOption<T>)[];
}

export function Segmented<T extends string>({ label, value, onChange, options }: SegmentedProps<T>) {
  const legendId = React.useId();
  return (
    <fieldset className="block">
      <legend id={legendId} className="mb-1 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">{label}</legend>
      <span className="inline-flex flex-wrap gap-px bg-metro-border-subtle" role="group" aria-labelledby={legendId}>
        {options.map((o) => {
          const opt: SegmentedOption<T> = typeof o === 'string' ? { value: o, label: o } : o;
          return (
            <button
              key={opt.value}
              type="button"
              aria-pressed={value === opt.value}
              onClick={() => onChange(opt.value)}
              className={cn(
                'px-2.5 py-1.5 font-mono text-[11px] transition-colors duration-150',
                value === opt.value ? 'bg-[#0078D7] text-white' : 'bg-metro-card-hover text-metro-text-secondary hover:text-metro-text',
              )}
            >
              {opt.label}
            </button>
          );
        })}
      </span>
    </fieldset>
  );
}

export interface SliderFieldProps {
  label: string;
  value: number;
  min: number;
  max: number;
  step?: number;
  unit?: string;
  onChange: (v: number) => void;
}

export function SliderField({ label, value, min, max, step = 1, unit = '', onChange }: SliderFieldProps) {
  const id = React.useId();
  return (
    <div className="block w-44">
      <span className="mb-1 flex items-baseline justify-between">
        <label htmlFor={id} className="text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">{label}</label>
        <span className="font-mono text-[11px] text-metro-text">{value}{unit}</span>
      </span>
      <Slider id={id} value={[value]} onValueChange={([v]) => onChange(v)} min={min} max={max} step={step} />
    </div>
  );
}

export interface ToggleFieldProps {
  label: string;
  checked: boolean;
  onChange: (v: boolean) => void;
}

export function ToggleField({ label, checked, onChange }: ToggleFieldProps) {
  const id = React.useId();
  return (
    <label htmlFor={id} className="flex cursor-pointer items-center gap-2 pb-1">
      <Checkbox id={id} checked={checked} onCheckedChange={(v) => onChange(v === true)} />
      <span className="text-[11px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">{label}</span>
    </label>
  );
}

export interface TranchenoteProps {
  children: ReactNode;
  color?: string;
}

/** Annotation chip used to label parts of a control anatomy diagram. */
export function Tranchenote({ children, color = '#0078D7' }: TranchenoteProps) {
  return (
    <span
      className="inline-flex items-center gap-1 px-1.5 py-0.5 font-mono text-[10px] font-bold uppercase tracking-wider text-white"
      style={{ background: color }}
    >
      {children}
    </span>
  );
}
