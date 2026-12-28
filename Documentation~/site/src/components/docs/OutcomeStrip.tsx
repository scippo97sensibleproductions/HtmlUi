import { ArrowRight, Check } from 'lucide-react';

/** One "next step" link of the orientation strip. */
export interface NextStep {
  label: string;
  href: string;
}

export interface OutcomeStripProps {
  outcome: string;
  prereqs: readonly string[];
  next: readonly NextStep[];
  accent?: string;
}

/**
 * Page-level orientation strip: state the goal and prerequisites first, in
 * the first screenful. Rendered centrally by RoutedPageHeader from the route
 * catalog so every page opens the same way — escape hatch included.
 */
export function OutcomeStrip({ outcome, prereqs, next, accent = '#0078D7' }: OutcomeStripProps) {
  return (
    <div className="mb-8 grid gap-px border border-metro-border bg-metro-border sm:grid-cols-3">
      <div className="bg-metro-card p-4">
        <p className="mb-1.5 flex items-center gap-2 text-[10px] font-bold uppercase tracking-[0.5px]" style={{ color: accent }}>
          <span className="size-2" style={{ background: accent }} /> By the end you will
        </p>
        <p className="text-[13px] font-semibold leading-relaxed text-metro-text">{outcome}</p>
      </div>
      <div className="bg-metro-card p-4">
        <p className="mb-1.5 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Before you start</p>
        <ul className="space-y-1">
          {prereqs.map((p) => <li key={p} className="flex gap-2 text-[12.5px] leading-snug text-metro-text-body"><Check size={13} strokeWidth={2} className="mt-0.5 shrink-0 text-metro-green" />{p}</li>)}
        </ul>
      </div>
      <div className="bg-metro-card p-4">
        <p className="mb-1.5 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">Next steps</p>
        <div className="flex flex-col gap-1.5">
          {next.map((n) => (
            <a key={n.href} href={n.href} className="group flex items-center gap-1.5 text-[12.5px] font-semibold text-metro-text">
              {n.label}
              <ArrowRight size={13} strokeWidth={1.5} className="text-metro-text-secondary transition-transform duration-150 group-hover:translate-x-0.5" />
            </a>
          ))}
        </div>
      </div>
    </div>
  );
}
