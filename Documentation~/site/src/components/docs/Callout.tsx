import type { ReactNode } from 'react';
import { Check, Info, TriangleAlert } from 'lucide-react';

export type CalloutTone = 'orange' | 'blue' | 'red' | 'green';

export interface CalloutProps {
  title?: string;
  children: ReactNode;
  tone?: CalloutTone;
}

const TONE_COLORS: Record<CalloutTone, string> = {
  orange: '#D83B01',
  blue: '#0078D7',
  red: '#E81123',
  green: '#107C10',
};

const TONE_ICONS: Record<CalloutTone, typeof TriangleAlert> = {
  orange: TriangleAlert,
  red: TriangleAlert,
  blue: Info,
  green: Check,
};

export function Callout({ title, children, tone = 'orange' }: CalloutProps) {
  const color = TONE_COLORS[tone];
  const Icon = TONE_ICONS[tone];
  return (
    <div className="my-4 flex gap-3 border border-metro-border border-l-4 bg-metro-card p-4" style={{ borderLeftColor: color }}>
      <Icon size={16} strokeWidth={1.5} style={{ color }} className="mt-0.5 shrink-0" />
      <div className="text-[13px] leading-relaxed text-metro-text-secondary">
        {title && <p className="mb-1 font-bold uppercase tracking-wider text-metro-text" style={{ fontSize: 11 }}>{title}</p>}
        {children}
      </div>
    </div>
  );
}
