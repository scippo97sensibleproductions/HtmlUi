import * as React from 'react';
import { useLocation } from '@tanstack/react-router';
import { VERSION } from '@/config/site';
import { findRoute, type RouteDef, type RouteId } from '@/app/routing/routes';
import { OutcomeStrip } from '@/components/docs';
import { PageFeedback } from '@/features/feedback/PageFeedback';

function routeIdFromPath(pathname: string): RouteId {
  const id = pathname.replace(/^\//, '');
  return (findRoute(id).id) as RouteId;
}

/** Shared route lookup for the chrome pieces below. */
function useRoute(): RouteDef {
  const { pathname } = useLocation();
  return findRoute(routeIdFromPath(pathname));
}

/**
 * Page chrome above the routed page: breadcrumb + orientation strip.
 * The page itself renders through the router's <Outlet/> in the root
 * layout — a direct child of the root route component, so the outlet's
 * match context and element identity stay exactly where the router
 * expects them (wrapping it in our own keyed boundary breaks
 * replacement). This component provides the per-route framing by
 * reading the current location (one subscription, via TanStack Router).
 * Scroll-to-top and document.title live here, in exactly one place.
 */
export function RoutedPageHeader() {
  const route = useRoute();

  React.useEffect(() => {
    window.scrollTo({ top: 0 });
    document.title = `${route.label} · HtmlUi docs`;
  }, [route.id, route.label]);

  return (
    <>
      <nav aria-label="Breadcrumb" className="mb-4 flex items-center gap-1.5 font-mono text-[11px] uppercase tracking-wider text-metro-text-disabled">
        <a href="#/" className="hover:text-metro-text">Docs</a>
        <span>/</span><span>{route.group}</span>
        <span>/</span><span style={{ color: route.accent }}>{route.label}</span>
        <span className="ml-auto normal-case tracking-normal text-metro-text-disabled">applies to v{VERSION}</span>
      </nav>

      {route.meta && (
        <OutcomeStrip outcome={route.meta.outcome} prereqs={route.meta.prereqs} next={route.meta.next} accent={route.accent} />
      )}
    </>
  );
}

/** Page chrome below the routed page: the helpful/report strip. */
export function RoutedPageFooter() {
  const route = useRoute();
  // Keyed by route so the vote state resets per page (leaf widget —
  // safe to key; only keying around the Outlet was harmful).
  return <PageFeedback key={route.id} route={route} />;
}
