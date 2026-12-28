import { describe, expect, it } from 'vitest';
import { findRoute, isRouteId, ROUTES, ROUTE_IDS } from './routes';

describe('route catalog', () => {
  it('covers every declared route id exactly once', () => {
    const ids = ROUTES.map((r) => r.id);
    expect([...ids].sort()).toEqual([...ROUTE_IDS].sort());
    expect(new Set(ids).size).toBe(ids.length);
  });

  it('gives every non-home route orientation metadata', () => {
    for (const route of ROUTES) {
      if (route.id === 'home') continue;
      expect(route.meta, route.id).toBeDefined();
      expect(route.meta!.outcome.length).toBeGreaterThan(0);
      expect(route.meta!.next.length).toBeGreaterThan(0);
    }
  });

  it('points every next-step href at a real route', () => {
    for (const route of ROUTES) {
      for (const step of route.meta?.next ?? []) {
        expect(isRouteId(step.href.replace('#/', '')), `${route.id} → ${step.href}`).toBe(true);
      }
    }
  });

  it('findRoute falls back to home', () => {
    expect(findRoute('layout').id).toBe('layout');
    expect(findRoute('bogus').id).toBe('home');
  });
});
