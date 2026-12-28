import * as React from 'react';
import { Menu, X } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { NavList } from './NavList';

export interface MobileDrawerProps {
  /** render-prop so the toggle button can live in the header slot while
   *  the open state stays here (moving state down). */
  renderToggle: (args: { open: boolean; onToggle: () => void }) => React.ReactNode;
}

/**
 * Owns the mobile-drawer open state — the only place it exists.
 *
 * Because the toggle and the drawer subtree are created here, toggling
 * re-renders only this component (and, through the render prop, the
 * button slot). The routed page and the desktop sidebar are siblings
 * rendered by `App` and are never re-created by a drawer toggle.
 */
export function MobileDrawer({ renderToggle }: MobileDrawerProps) {
  const [open, setOpen] = React.useState(false);

  React.useEffect(() => {
    if (!open) return;
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') setOpen(false); };
    document.addEventListener('keydown', onKey);
    return () => document.removeEventListener('keydown', onKey);
  }, [open]);

  return (
    <>
      {renderToggle({ open, onToggle: () => setOpen((v) => !v) })}
      {open && (
        <aside className="fixed bottom-0 left-0 top-12 z-30 w-64 overflow-y-auto border-r border-metro-border bg-metro-sidebar lg:hidden">
          <NavList onNavigate={() => setOpen(false)} />
        </aside>
      )}
    </>
  );
}

/** The header toggle button (icon swaps with drawer state). */
export function DrawerToggleButton({ open, onToggle }: { open: boolean; onToggle: () => void }) {
  return (
    <Button variant="ghost" size="icon" className="lg:hidden" onClick={onToggle}
      aria-expanded={open} aria-label={open ? 'Close navigation' : 'Open navigation'}>
      {open ? <X size={20} strokeWidth={1.5} /> : <Menu size={20} strokeWidth={1.5} />}
    </Button>
  );
}
