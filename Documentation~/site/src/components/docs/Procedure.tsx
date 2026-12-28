import type { ReactNode } from 'react';
import { Check } from 'lucide-react';

export interface ProcedureProps {
  title: string;
  steps: ReactNode[];
  verify: string;
}

/**
 * Numbered procedure: one action per step, in the order the reader performs
 * it, ending with an observable verification — the doc's unit test.
 */
export function Procedure({ title, steps, verify }: ProcedureProps) {
  return (
    <div className="my-5 border border-metro-border bg-metro-card">
      <p className="border-b border-metro-border bg-metro-surface px-4 py-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">
        Procedure: {title}
      </p>
      <ol className="list-none space-y-0 p-4">
        {steps.map((s, i) => (
          <li key={i} className="flex gap-3 border-b border-metro-border-subtle py-2.5 text-[13.5px] leading-relaxed text-metro-text-body last:border-0">
            <span className="flex size-6 shrink-0 items-center justify-center bg-[#0078D7] font-mono text-[12px] font-bold text-white">{i + 1}</span>
            <span>{s}</span>
          </li>
        ))}
      </ol>
      <p className="flex items-start gap-2 border-t border-metro-border bg-metro-surface px-4 py-3 text-[13px] leading-relaxed text-metro-text">
        <Check size={16} strokeWidth={2} className="mt-0.5 shrink-0 text-metro-green" />
        <span><strong className="uppercase tracking-wider" style={{ fontSize: 11 }}>You should see: </strong>{verify}</span>
      </p>
    </div>
  );
}
