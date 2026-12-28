import type { RouteDef } from '@/app/routing/routes';

/**
 * Pure search over the route catalog. Matching is over label, blurb and
 * the route's curated search terms — the same fields a reader would type.
 */
export function searchRoutes(routes: readonly RouteDef[], rawQuery: string): RouteDef[] {
  const needle = rawQuery.trim().toLowerCase();
  if (!needle) return [];
  return routes.filter((r) =>
    `${r.label} ${r.blurb} ${r.searchTerms}`.toLowerCase().includes(needle),
  );
}
