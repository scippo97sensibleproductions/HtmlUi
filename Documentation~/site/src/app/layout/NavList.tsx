import { Link, useLocation } from '@tanstack/react-router';
import { NAV_GROUPS } from '@/app/routing/routes';
import { cn } from '@/lib/utils';

export interface NavListProps {
  /** Called after a link is clicked (closes the mobile drawer). */
  onNavigate?: () => void;
}

/**
 * Sidebar navigation, derived from the route catalog. The active route
 * comes from the router location, so this re-renders only on navigation.
 */
export function NavList({ onNavigate }: NavListProps) {
  const { pathname } = useLocation();
  const currentId = pathname.replace(/^\//, '') || 'home';
  return (
    <nav className="flex flex-col pb-2">
      {NAV_GROUPS.map((group) => (
        <div key={group.title}>
          <p className="px-4 pb-1 pt-4 text-[10px] font-bold uppercase tracking-[0.5px] text-metro-text-disabled">{group.title}</p>
          <div className="flex flex-col gap-px px-2">
            {group.routes.map((r) => {
              const active = r.id === currentId;
              const Icon = r.icon;
              const path = r.id === 'home' ? '/' : `/${r.id}`;
              return (
                <Link
                  key={r.id}
                  to={path}
                  onClick={onNavigate}
                  className={cn(
                    'flex items-center gap-3 border-l-4 px-3 py-2 text-[13px] font-semibold transition-colors duration-150',
                    active ? 'border-transparent bg-[#0078D7] text-white' : 'border-transparent text-metro-text-secondary hover:bg-metro-card-hover hover:text-metro-text',
                  )}
                  style={active ? { borderLeftColor: r.accent } : undefined}
                  aria-current={active ? 'page' : undefined}
                >
                  <span className="flex shrink-0 items-center"><Icon size={20} strokeWidth={1.5} /></span>
                  <span className="min-w-0">
                    <span className="block truncate">{r.label}</span>
                    <span className={cn('block truncate text-[11px] font-normal', active ? 'bg-[#0078D7] text-white/80' : 'text-metro-text-disabled')}>{r.blurb}</span>
                  </span>
                </Link>
              );
            })}
          </div>
        </div>
      ))}
    </nav>
  );
}

