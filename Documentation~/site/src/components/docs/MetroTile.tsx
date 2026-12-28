import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

export interface MetroTileProps {
  color: string;
  icon: ReactNode;
  title: string;
  children: ReactNode;
  className?: string;
}

/* Solid accent tile (style guide §4.4). One accent per tile, never mixed. */
export function MetroTile({ color, icon, title, children, className }: MetroTileProps) {
  return (
    <div className={cn('p-4 text-white', className)} style={{ background: color }}>
      <div className="mb-2 flex items-center gap-2 text-[12px] font-bold uppercase tracking-wider">
        {icon} {title}
      </div>
      <div className="border-t border-white/20 pt-2 text-[13px] leading-relaxed text-white/80">{children}</div>
    </div>
  );
}
