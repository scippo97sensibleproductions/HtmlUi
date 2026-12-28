import { GITHUB, VERSION } from '@/config/site';
import { Badge } from '@/components/ui/badge';

/** Site footer: source links and the licence note. Static content. */
export function SiteFooter() {
  return (
    <footer className="border-t border-metro-border bg-metro-surface">
      <div className="mx-auto flex w-full max-w-4xl flex-col gap-2 px-4 py-6 text-[12px] text-metro-text-secondary sm:px-6">
        <div className="flex flex-wrap items-center gap-3">
          <span className="font-extrabold uppercase tracking-wider text-metro-text">HtmlUi</span>
          <Badge variant="blue">v{VERSION}</Badge>
          <a className="hover:text-metro-text" href={GITHUB} target="_blank" rel="noreferrer">GitHub</a>
          <a className="hover:text-metro-text" href={`${GITHUB}/blob/main/Documentation~/guide.md`} target="_blank" rel="noreferrer">Guide (source)</a>
          <a className="hover:text-metro-text" href={`${GITHUB}/blob/main/Documentation~/css-reference.md`} target="_blank" rel="noreferrer">CSS reference (source)</a>
          <a className="hover:text-metro-text" href={`${GITHUB}/blob/main/Documentation~/architecture.md`} target="_blank" rel="noreferrer">Architecture (source)</a>
        </div>
        <p>
          HtmlUi is source-available under the HtmlUi Community License. Non-commercial use is free. Commercial use is free
          below USD 1M revenue with credit, and needs a separate licence at or above USD 1M. The guide, CSS reference,
          architecture and changelog pages on this site sync from the repository documents at build time
          (Documentation~/site/scripts/sync-docs.mjs). The tutorials and playgrounds are original to this site.
        </p>
      </div>
    </footer>
  );
}
