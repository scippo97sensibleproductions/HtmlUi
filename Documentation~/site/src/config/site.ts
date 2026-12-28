/** Site-wide constants. Kept out of lib/utils (which is only class-name
 *  merging) so configuration has exactly one home. */
export const GITHUB = 'https://github.com/scippo97sensibleproductions/HtmlUi';
export const VERSION = '0.1.3';

/** Prefilled GitHub issue for per-page feedback (see PageFeedback). */
export function pageFeedbackUrl(routeId: string, label: string): string {
  const title = encodeURIComponent(`Docs feedback: ${label}`);
  const body = encodeURIComponent(`Page: #/${routeId}\n\nWhat was wrong or missing?\n\n`);
  return `${GITHUB}/issues/new?title=${title}&body=${body}`;
}
