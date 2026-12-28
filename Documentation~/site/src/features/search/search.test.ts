import { describe, expect, it } from 'vitest';
import { searchRoutes } from './search';
import { ROUTES } from '@/app/routing/routes';

describe('searchRoutes', () => {
  it('returns nothing for an empty query', () => {
    expect(searchRoutes(ROUTES, '')).toEqual([]);
    expect(searchRoutes(ROUTES, '   ')).toEqual([]);
  });

  it('matches labels case-insensitively', () => {
    expect(searchRoutes(ROUTES, 'LAYOUT').map((r) => r.id)).toContain('layout');
  });

  it('matches curated search terms', () => {
    expect(searchRoutes(ROUTES, 'texture').map((r) => r.id)).toContain('styling');
    expect(searchRoutes(ROUTES, 'css010').map((r) => r.id)).toContain('css-reference');
  });

  it('returns nothing when nothing matches', () => {
    expect(searchRoutes(ROUTES, 'zzz-no-such-term')).toEqual([]);
  });
});
