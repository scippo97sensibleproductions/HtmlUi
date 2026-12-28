import * as React from 'react';
import { useNavigate } from '@tanstack/react-router';
import { Search } from 'lucide-react';
import { ROUTES } from '@/app/routing/routes';
import { searchRoutes } from './search';

/**
 * Header search. Query state is local (moving state down); filtering
 * runs on a deferred copy so typing stays urgent while the list updates
 * in the background (useDeferredValue, not a debounce timer).
 *
 * The dropdown closes on outside click (Ref + document listener),
 * Escape, blur leaving the widget, and selection. List keyboard
 * navigation: ArrowUp/Down move through results, Enter opens.
 */
export function SiteSearch() {
  const [query, setQuery] = React.useState('');
  const [open, setOpen] = React.useState(false);
  const [activeIndex, setActiveIndex] = React.useState(-1);
  const rootRef = React.useRef<HTMLDivElement>(null);
  const navigate = useNavigate();
  const deferredQuery = React.useDeferredValue(query);
  const results = searchRoutes(ROUTES, deferredQuery);
  const showResults = open && deferredQuery.trim().length > 0;

  React.useEffect(() => {
    if (!open) return;
    const onPointerDown = (e: PointerEvent) => {
      if (rootRef.current && !rootRef.current.contains(e.target as Node)) setOpen(false);
    };
    document.addEventListener('pointerdown', onPointerDown);
    return () => document.removeEventListener('pointerdown', onPointerDown);
  }, [open]);

  const close = () => { setOpen(false); setActiveIndex(-1); };
  const reset = () => { setQuery(''); close(); };

  const onKeyDown = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Escape') { reset(); return; }
    if (e.key === 'ArrowDown') { e.preventDefault(); setOpen(true); setActiveIndex((i) => Math.min(i + 1, results.length - 1)); }
    if (e.key === 'ArrowUp') { e.preventDefault(); setActiveIndex((i) => Math.max(i - 1, -1)); }
    if (e.key === 'Enter' && activeIndex >= 0 && results[activeIndex]) {
      e.preventDefault();
      const target = results[activeIndex];
      void navigate({ to: target.id === 'home' ? '/' : `/${target.id}` });
      reset();
    }
  };

  return (
    <div ref={rootRef} className="relative hidden md:block"
      onBlur={(e) => { if (!e.currentTarget.contains(e.relatedTarget as Node)) close(); }}>
      <Search size={14} strokeWidth={1.5} className="pointer-events-none absolute left-2.5 top-2.5 text-metro-text-disabled" />
      <input
        value={query}
        onChange={(e) => { setQuery(e.target.value); setOpen(true); setActiveIndex(-1); }}
        onFocus={() => setOpen(true)}
        onKeyDown={onKeyDown}
        placeholder="Search docs… (try “texture”)"
        aria-label="Search documentation"
        aria-expanded={showResults}
        role="combobox"
        aria-controls="site-search-results"
        aria-activedescendant={activeIndex >= 0 && results[activeIndex] ? `site-search-${results[activeIndex].id}` : undefined}
        autoComplete="off"
        className="h-8 w-56 rounded-[2px] border border-metro-input-border bg-metro-input-bg pl-8 pr-2 font-mono text-[12px] text-metro-text placeholder:text-metro-text-disabled focus:border-[#0078D7] focus:outline-none lg:w-72"
      />
      {showResults && (
        <div id="site-search-results" role="listbox" aria-label="Search results"
          className="absolute right-0 top-10 z-50 w-80 border border-metro-border bg-metro-card shadow-none">
          {results.length === 0
            ? <p className="px-3 py-2 font-mono text-[11px] text-metro-text-secondary">No page matches “{deferredQuery}”.</p>
            : results.map((r, i) => (
              <button key={r.id} id={`site-search-${r.id}`} role="option" aria-selected={i === activeIndex} type="button"
                onClick={() => { void navigate({ to: r.id === 'home' ? '/' : `/${r.id}` }); reset(); }}
                onMouseEnter={() => setActiveIndex(i)}
                className={`flex w-full items-center gap-2.5 px-3 py-2 text-left text-[12.5px] transition-colors duration-150 ${i === activeIndex ? 'bg-[#0078D7] text-white' : 'text-metro-text hover:bg-[#0078D7] hover:text-white'}`}>
                <span className="size-2 shrink-0" style={{ background: r.accent }} />
                <span className="min-w-0"><span className="block truncate font-semibold">{r.label}</span>
                  <span className="block truncate text-[11px] text-metro-text-secondary">{r.blurb}</span></span>
              </button>
            ))}
        </div>
      )}
    </div>
  );
}
