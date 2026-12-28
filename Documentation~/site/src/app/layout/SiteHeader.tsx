import type { ReactNode } from 'react';
import { Gauge, GitFork } from 'lucide-react';
import { GITHUB, VERSION } from '@/config/site';
import { SiteSearch } from '@/features/search/SiteSearch';
import { ThemeToggle } from './ThemeToggle';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';

export interface SiteHeaderProps {
  /** Mobile drawer toggle, supplied by MobileDrawer (render prop). The
   *  header itself holds no drawer state. */
  drawerToggle?: ReactNode;
}

/** Fixed top bar. Stateless: search state lives in SiteSearch, theme
 *  state in ThemeToggle, drawer state in MobileDrawer. */
export function SiteHeader({ drawerToggle }: SiteHeaderProps) {
  return (
    <header className="fixed inset-x-0 top-0 z-40 flex h-12 items-center gap-3 border-b border-metro-border bg-metro-sidebar px-4">
      {drawerToggle}
      <a href="#/home" className="flex items-center gap-3">
        <span className="flex size-8 items-center justify-center bg-[#0078D7] text-white">
          <Gauge size={18} strokeWidth={1.5} />
        </span>
        <span className="text-[13px] font-extrabold uppercase tracking-wider text-metro-text">HtmlUi</span>
        <Badge variant="blue">v{VERSION}</Badge>
      </a>
      <span className="ml-2 hidden text-[11px] text-metro-text-secondary xl:block">Documentation and playgrounds for HTML and CSS in Unity</span>
      <div className="ml-auto flex items-center gap-2">
        <SiteSearch />
        <Button asChild variant="secondary" size="sm" className="hidden sm:inline-flex">
          <a href="#/getting-started">Get started</a>
        </Button>
        <ThemeToggle />
        <Button asChild variant="ghost" size="icon" aria-label="HtmlUi on GitHub">
          <a href={GITHUB} target="_blank" rel="noreferrer"><GitFork size={18} strokeWidth={1.5} /></a>
        </Button>
      </div>
    </header>
  );
}
