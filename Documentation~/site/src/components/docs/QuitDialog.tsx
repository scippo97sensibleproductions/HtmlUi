import * as React from 'react';
import { X } from 'lucide-react';
import { Button } from '@/components/ui/button';

export interface QuitDialogProps {
  open: boolean;
  onClose: (how: string) => void;
}

/**
 * The no-code "Really quit?" confirm dialog demo, shared by Patterns,
 * Showcase and GuidedGuide (it was copy-pasted three times).
 *
 * Uses a native <dialog> with showModal(): Escape dismissal, focus
 * trapping, inert background and focus restoration come from the
 * platform — the same behaviors the pages teach about HtmlUi dialogs.
 */
export function QuitDialog({ open, onClose }: QuitDialogProps) {
  const dialogRef = React.useRef<HTMLDialogElement>(null);

  React.useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  // Native cancel event (Escape) → close through the same path as buttons.
  const onCancel = (e: React.SyntheticEvent<HTMLDialogElement>) => {
    e.preventDefault();
    onClose('Closed through Escape. Escape and gamepad B click the data-cancel button and do the same.');
  };

  return (
    <dialog
      ref={dialogRef}
      aria-label="Really quit?"
      onCancel={onCancel}
      onClose={() => { if (open) onClose('Closed.'); }}
      className="m-auto w-full max-w-md border border-metro-input-border bg-metro-card p-0 text-metro-text backdrop:bg-black/80"
    >
      <div className="flex h-12 items-center justify-between bg-[#E81123] px-4 text-white">
        <span className="text-[13px] font-extrabold uppercase tracking-wider">Really quit?</span>
        <button type="button" aria-label="Close (clicks the data-cancel button)"
          onClick={() => onClose('Closed through the × button. Escape and gamepad B click the data-cancel button and do the same.')}
          className="flex size-8 items-center justify-center hover:bg-black/20"><X size={16} strokeWidth={1.5} /></button>
      </div>
      <div className="flex gap-2 p-4">
        <Button className="flex-1" onClick={() => onClose('Stay clicked. The close command runs, and any OnClick handler on this button also runs.')}>Stay</Button>
        <Button variant="secondary" className="flex-1" onClick={() => onClose('Quit clicked. When a button has both an OnClick handler and a close command, HtmlUi runs both.')}>Quit</Button>
      </div>
    </dialog>
  );
}
