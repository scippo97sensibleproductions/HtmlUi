import type { ReactNode } from 'react';

export interface PlaygroundProps {
  title: string;
  controls: ReactNode;
  children: ReactNode;
  code?: string;
  codeLabel?: string;
}

/* Shared playground chrome: a labelled preview area, a control strip, and
   generated code underneath. Every tutorial playground uses these.
   `children` is the live preview, `controls` the inputs bound to it — the
   page owns the state, this component only composes them. */
export function Playground({
  title,
  controls,
  children,
  code,
  codeLabel = 'Generated HtmlUi code',
}: PlaygroundProps) {
  return (
    <section className="my-4 border border-metro-border bg-metro-card">
      <header className="flex items-center gap-2 border-b border-metro-border bg-metro-surface px-3 py-2">
        <span className="size-2 bg-[#0078D7]" />
        <span className="text-[11px] font-bold uppercase tracking-wider text-metro-text">{title}</span>
        <span className="ml-auto font-mono text-[10px] uppercase text-metro-text-disabled">Live demo. Change a control.</span>
      </header>
      <div className="p-4">{children}</div>
      {controls && <div className="flex flex-wrap items-end gap-x-6 gap-y-3 border-t border-metro-border-subtle px-4 py-3">{controls}</div>}
      {code && (
        <div className="border-t border-metro-border">
          <p className="px-4 pt-3 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-disabled">{codeLabel}</p>
          <pre className="whitespace-pre-wrap p-4 font-mono text-[12px] leading-relaxed text-metro-text-body [overflow-wrap:anywhere]">{code}</pre>
        </div>
      )}
    </section>
  );
}
