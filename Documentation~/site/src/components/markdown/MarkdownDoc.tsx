import * as React from 'react';
import { cn } from '@/lib/utils';
import { renderMarkdown } from './markdown';

export interface MarkdownDocProps {
  raw: string;
  className?: string;
}

/**
 * Renders one synced repository document (guide, CSS reference,
 * architecture, changelog, README). Parsing is memoized: these documents
 * are large and the raw text is a module-level constant, so re-parsing on
 * every render would repeat real work for an identical result.
 */
export function MarkdownDoc({ raw, className }: MarkdownDocProps) {
  const html = React.useMemo(() => renderMarkdown(raw), [raw]);
  return (
    <div
      className={cn('md-body', className)}
      dangerouslySetInnerHTML={{ __html: html }}
    />
  );
}
