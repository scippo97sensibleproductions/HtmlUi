import type { ErrorComponentProps } from '@tanstack/react-router';

/**
 * Per-route error component (TanStack Router `errorComponent`): shown when
 * a lazy page chunk fails to load or the page throws during render. The
 * router resets it automatically when the match changes, so no manual
 * reset wiring is needed. Deliberately does not surface the raw error —
 * the message is only useful to developers (and logged by the router).
 */
function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

export function PageError({ error }: ErrorComponentProps) {
  return (
    <div className="border border-metro-border bg-metro-card p-6">
      <p className="text-[13px] font-bold uppercase tracking-wider text-metro-text">This page failed to load</p>
      <p className="mt-2 font-mono text-[12px] leading-relaxed text-metro-text-secondary">
        Try reloading, or open it on GitHub. Pick another page in the sidebar to continue.
      </p>
      <p className="mt-3 hidden font-mono text-[11px] text-metro-text-disabled">{errorMessage(error)}</p>
    </div>
  );
}
