import type { Heading } from './markdown';

export interface TocProps {
  headings: Heading[];
}

/** Clickable section list rendered above a MarkdownDoc. */
export function Toc({ headings }: TocProps) {
  if (headings.length === 0) return null;
  return (
    <nav aria-label="On this page" className="mb-6 border border-metro-border bg-metro-card p-4">
      <p className="mb-2 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-secondary">On this page</p>
      <div className="flex flex-wrap gap-1">
        {headings.map((h, i) => (
          <button
            key={`${h.id}-${i}`}
            type="button"
            onClick={() => document.getElementById(h.id)?.scrollIntoView({ behavior: 'smooth', block: 'start' })}
            className="bg-metro-surface px-2 py-1 text-[11px] font-semibold text-metro-text-secondary transition-colors duration-150 hover:bg-[#0078D7] hover:text-white"
            style={{ marginLeft: (h.depth - 2) * 10 }}
          >
            {h.text}
          </button>
        ))}
      </div>
    </nav>
  );
}
