import { Check, X } from 'lucide-react';
import type { ReactNode } from 'react';

export interface WrongRightPair {
  title?: string;
  wrong: ReactNode;
  right: ReactNode;
}

export interface WrongRightProps {
  pairs: WrongRightPair[];
  /** Column headers; defaults to Wrong / Right with the failure each prevents. */
  wrongLabel?: string;
  rightLabel?: string;
}

/**
 * Wrong-vs-right contrast grid. Each pair shows the failing approach in
 * red and the working one in green, with the reason the right side works.
 * This is the pattern the guide's troubleshooting sections use; rendering
 * it as a component keeps every page's contrasts consistent.
 */
export function WrongRight({ pairs, wrongLabel = 'Wrong — what fails', rightLabel = 'Right — what works' }: WrongRightProps) {
  return (
    <div className="my-4 border border-metro-border">
      {pairs.map((pair, i) => (
        <div key={i} className="border-b border-metro-border-subtle last:border-b-0">
          {pair.title && (
            <p className="border-b border-metro-border-subtle bg-metro-surface px-4 py-1.5 text-[11px] font-bold uppercase tracking-wider text-metro-text">
              {pair.title}
            </p>
          )}
          <div className="grid sm:grid-cols-2">
            <div className="border-b border-metro-border-subtle px-4 py-3 sm:border-b-0 sm:border-r">
              <p className="mb-1.5 flex items-center gap-1.5 text-[10px] font-bold uppercase tracking-[0.5px] text-[#FF6B6B]">
                <X size={13} strokeWidth={2} /> {wrongLabel}
              </p>
              <div className="text-[13px] leading-relaxed text-metro-text-body">{pair.wrong}</div>
            </div>
            <div className="px-4 py-3">
              <p className="mb-1.5 flex items-center gap-1.5 text-[10px] font-bold uppercase tracking-[0.5px] text-[#46D369]">
                <Check size={13} strokeWidth={2} /> {rightLabel}
              </p>
              <div className="text-[13px] leading-relaxed text-metro-text-body">{pair.right}</div>
            </div>
          </div>
        </div>
      ))}
    </div>
  );
}
