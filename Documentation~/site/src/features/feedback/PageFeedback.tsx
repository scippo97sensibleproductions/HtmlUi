import * as React from 'react';
import { ThumbsDown, ThumbsUp } from 'lucide-react';
import { pageFeedbackUrl } from '@/config/site';
import type { RouteDef } from '@/app/routing/routes';
import { Button } from '@/components/ui/button';

/**
 * Per-page helpful/report strip. The vote is local, presentational state
 * (no backend): it confirms the click and offers the prefilled issue.
 * RoutedPageFooter keys this by route, so the vote resets per page.
 */
export function PageFeedback({ route }: { route: RouteDef }) {
  const [vote, setVote] = React.useState<'yes' | 'no' | null>(null);
  const issueUrl = pageFeedbackUrl(route.id, route.label);
  return (
    <div className="mt-12 flex flex-wrap items-center gap-3 border border-metro-border bg-metro-card px-4 py-3">
      <p className="text-[12px] font-bold uppercase tracking-wider text-metro-text">Was this page helpful?</p>
      {vote ? (
        <p className="font-mono text-[11.5px] text-metro-text-secondary">
          Thanks — noted for “{route.label}”. Still stuck?{' '}
          <a className="text-metro-link underline underline-offset-4" href={issueUrl} target="_blank" rel="noreferrer">open a docs issue</a>.
        </p>
      ) : (
        <>
          <Button size="sm" variant="secondary" onClick={() => setVote('yes')}><ThumbsUp size={14} strokeWidth={1.5} /> Yes</Button>
          <Button size="sm" variant="secondary" onClick={() => setVote('no')}><ThumbsDown size={14} strokeWidth={1.5} /> No</Button>
          <a className="text-[12px] text-metro-link underline underline-offset-4" href={issueUrl} target="_blank" rel="noreferrer">Report a problem with this page</a>
        </>
      )}
    </div>
  );
}
