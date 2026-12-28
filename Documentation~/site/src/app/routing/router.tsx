import {
  createHashHistory,
  createRootRoute,
  createRoute,
  createRouter,
} from '@tanstack/react-router';
import { ROUTES } from './routes';
import { RootLayout } from '../layout/RootLayout';
import { PageError } from '../layout/PageError';
import { PageFallback } from '../layout/PageFallback';

/**
 * TanStack Router setup (hash history — the site deploys to GitHub Pages
 * under /HtmlUi/, so URLs stay `#/route`).
 *
 * One root layout route renders the shell (see layout/RootLayout.tsx);
 * each catalog entry becomes a child route whose component is the lazy
 * page from the catalog. The route catalog remains the single source of
 * truth — this file only translates it.
 *
 * Navigation state (scroll-to-top, document.title) lives in RoutedPageHeader,
 * driven by the router's location — one subscription total.
 */

const rootRoute = createRootRoute({ component: RootLayout });

const pageRoutes = ROUTES.map((route) =>
  createRoute({
    getParentRoute: () => rootRoute,
    path: route.id === 'home' ? '/' : route.id,
    // Catalog components are React.lazy() wrappers (ComponentType);
    // RouteComponent accepts any component returning ReactNode.
    component: route.component,
    // Router-native boundaries: pendingComponent renders while the lazy
    // chunk loads, errorComponent on load/render failure. TanStack wraps
    // each match in its own CatchBoundary/Suspense keyed by match, so
    // these replace cleanly per navigation — unlike a hand-rolled
    // boundary wrapped around the <Outlet/> element.
    pendingComponent: PageFallback,
    errorComponent: PageError,
  }),
);

const routeTree = rootRoute.addChildren(pageRoutes);

export const router = createRouter({
  routeTree,
  history: createHashHistory(),
  defaultPreload: 'intent',
  scrollRestoration: false,
});

declare module '@tanstack/react-router' {
  interface Register {
    router: typeof router;
  }
}
