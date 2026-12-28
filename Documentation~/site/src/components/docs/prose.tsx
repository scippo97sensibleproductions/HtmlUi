import type { ReactNode } from 'react';
import { cn } from '@/lib/utils';

export interface PProps {
  children: ReactNode;
  className?: string;
}

export function P({ children, className }: PProps) {
  return <p className={cn('my-3 text-[14px] leading-relaxed text-metro-text-body', className)}>{children}</p>;
}

export interface InlineCodeProps {
  children: ReactNode;
}

export function InlineCode({ children }: InlineCodeProps) {
  return <code className="bg-metro-card px-1.5 py-0.5 font-mono text-[12.5px] text-metro-text">{children}</code>;
}
