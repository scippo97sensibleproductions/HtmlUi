import { Outlet } from '@tanstack/react-router';
import { VERSION } from '@/config/site';
import { Badge } from '@/components/ui/badge';
import { SiteHeader } from './SiteHeader';
import { NavList } from './NavList';
import { SiteFooter } from './SiteFooter';
import { MobileDrawer, DrawerToggleButton } from './MobileDrawer';
import { RoutedPageHeader, RoutedPageFooter } from './RoutedPage';

/** Root route layout: the app shell around the routed page outlet. */
export function RootLayout() {
  return (
    <div className="min-h-screen bg-metro-bg">
      <MobileDrawer renderToggle={({ open, onToggle }) => (
        <SiteHeader drawerToggle={<DrawerToggleButton open={open} onToggle={onToggle} />} />
      )} />

      <aside className="fixed bottom-0 left-0 top-12 z-30 hidden w-64 overflow-y-auto border-r border-metro-border bg-metro-sidebar lg:block">
        <NavList />
        <div className="border-t border-metro-border-subtle p-4">
          <p className="text-[11px] leading-relaxed text-metro-text-disabled">
            HtmlUi requires Unity 7, .NET 10 and the Input System package. The engine draws each page itself. It does not embed a browser, run JavaScript in the game, or use uGUI widgets or UI Toolkit.
          </p>
          <div className="mt-3 flex items-center gap-2">
            <Badge variant="green">Connected</Badge>
            <span className="font-mono text-[11px] text-metro-text-secondary">v{VERSION} · stable</span>
          </div>
        </div>
      </aside>

      <main className="pb-16 pt-12 lg:pl-64">
        <div className="mx-auto w-full max-w-4xl px-4 py-8 sm:px-6">
          <RoutedPageHeader />
          <Outlet />
          <RoutedPageFooter />
        </div>
        <SiteFooter />
      </main>
    </div>
  );
}
