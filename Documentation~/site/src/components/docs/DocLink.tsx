import type { ReactNode } from 'react';
import { Link, type LinkProps } from '@tanstack/react-router';
import { findRoute, type RouteId } from '@/app/routing/routes';
import { cn } from '@/lib/utils';

export interface DocLinkProps extends Omit<LinkProps, 'to' | 'children'> {
  /** Route id — must exist in the catalog (compile-time checked). */
  to: RouteId;
  children?: ReactNode;
  className?: string;
}

/**
 * Typed internal link to a documentation page (TanStack Router).
 *
 * Pages never hardcode `#/route` strings: the target is a `RouteId`,
 * so renaming a route is a compile error at every link site instead of
 * a silent dead link. Label defaults to the catalog label.
 */
export function DocLink({ to, children, className, ...rest }: DocLinkProps) {
  const path = (to === 'home' ? '/' : `/${to}`) as LinkProps['to'];
  return (
    <Link to={path} className={cn('text-metro-link underline underline-offset-4', className)} {...rest}>
      {children ?? findRoute(to).label}
    </Link>
  );
}
