/** Suspense fallback while a lazy page chunk loads. */
export function PageFallback() {
  return (
    <div className="flex items-center gap-3 border border-metro-border bg-metro-card p-6 font-mono text-[12px] text-metro-text-secondary">
      <span className="size-3 animate-pulse bg-[#0078D7]" /> Loading document…
    </div>
  );
}
