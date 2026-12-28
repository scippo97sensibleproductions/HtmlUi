import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

export interface SectionHeaderProps {
  children: ReactNode;
  accent?: string;
  icon?: ReactNode;
  className?: string;
}

/* Metro section header (style guide §5.4): 4px domain border + uppercase. */
export function SectionHeader({ children, accent = '#0078D7', icon, className }: SectionHeaderProps) {
  return (
    <div className={cn('mb-4 mt-10 flex items-center gap-3 border-l-4 pl-3 first:mt-0', className)} style={{ borderColor: accent }}>
      {icon && <span style={{ color: accent }} className="flex items-center">{icon}</span>}
      <h2 className="text-[13px] font-extrabold uppercase tracking-wider text-metro-text">{children}</h2>
    </div>
  );
}

export interface PageHeaderProps {
  eyebrow: string;
  title: string;
  lead: string;
  accent?: string;
}

export function PageHeader({ eyebrow, title, lead, accent = '#0078D7' }: PageHeaderProps) {
  return (
    <header className="mb-8">
      <div className="mb-2 flex items-center gap-2">
        <span className="size-2" style={{ background: accent }} />
        <span className="text-[10px] font-semibold uppercase tracking-[0.5px] text-metro-text-secondary">{eyebrow}</span>
      </div>
      <h1 className="text-2xl font-extrabold uppercase leading-[1.1] tracking-[-0.5px] text-metro-text sm:text-3xl">{title}</h1>
      <p className="mt-3 max-w-2xl text-[14px] leading-relaxed text-metro-text-secondary">{lead}</p>
    </header>
  );
}
