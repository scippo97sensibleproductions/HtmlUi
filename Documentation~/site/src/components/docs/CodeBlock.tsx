import * as React from 'react';
import { Check, Copy } from 'lucide-react';
const loadHighlightCode = () => import('./highlight').then((module) => module.highlightCode);
import { cn } from '@/lib/utils';

export interface CodeBlockProps {
  code: string;
  language?: string;
  className?: string;
}

/** Copy-to-clipboard state, with the reset timer cleaned up on unmount
 *  (effect cleanup — no setState on an unmounted component). */
function useCopyFeedback(timeoutMs: number) {
  const [copied, setCopied] = React.useState(false);
  const timer = React.useRef<number | undefined>(undefined);

  React.useEffect(() => () => window.clearTimeout(timer.current), []);

  const copy = async (text: string) => {
    try {
      await navigator.clipboard.writeText(text);
      setCopied(true);
      window.clearTimeout(timer.current);
      timer.current = window.setTimeout(() => setCopied(false), timeoutMs);
    } catch { /* clipboard unavailable */ }
  };

  return { copied, copy };
}

const LANGUAGE_ALIASES: Record<string, string> = {
  html: 'html',
  css: 'css',
  csharp: 'csharp',
  cs: 'csharp',
  powershell: 'powershell',
  ps1: 'powershell',
  text: 'text',
};

function normalizeLanguage(language?: string): string {
  if (!language) return 'text';
  const key = language.trim().toLowerCase();
  return LANGUAGE_ALIASES[key] ?? (key || 'text');
}

export function CodeBlock({ code, language, className }: CodeBlockProps) {
  const { copied, copy } = useCopyFeedback(2000);
  const [html, setHtml] = React.useState<string | null>(null);
  const trimmedCode = code.trim();
  const normalizedLanguage = normalizeLanguage(language);

  React.useEffect(() => {
    if (normalizedLanguage === 'text') return; // plain blocks never load WASM
    let cancelled = false;
    void loadHighlightCode()
      .then((highlightCode) => highlightCode(trimmedCode, normalizedLanguage))
      .then((result) => {
      if (!cancelled) setHtml(result);
    }).catch(() => {
      if (!cancelled) setHtml(null);
    });
    return () => { cancelled = true; };
  }, [normalizedLanguage, trimmedCode]);
  return (
    <figure className={cn('group relative my-4 border border-metro-border bg-metro-surface', className)}>
      {language && (
        <span className="absolute left-0 top-0 bg-metro-border px-2 py-1 text-[9px] font-bold uppercase tracking-wider text-metro-text-secondary">
          {language}
        </span>
      )}
      <div className="flex items-start">
        {html ? (
          <div
            className="htmlui-shiki min-w-0 flex-1 overflow-x-auto p-4 pt-8 font-mono text-[12.5px] leading-relaxed [&>pre]:!bg-transparent [&>pre]:!p-0"
            dangerouslySetInnerHTML={{ __html: html }}
          />
        ) : (
          <pre className="min-w-0 flex-1 whitespace-pre-wrap p-4 pt-8 font-mono text-[12.5px] leading-relaxed text-metro-text-body [overflow-wrap:anywhere]">
            <code>{trimmedCode}</code>
          </pre>
        )}
        <button
          type="button"
          onClick={() => void copy(code)}
          aria-label="Copy code"
          className="m-2 flex size-8 shrink-0 items-center justify-center text-metro-text-secondary transition-colors duration-150 hover:bg-metro-card-hover hover:text-metro-text"
        >
          {copied ? <Check size={16} className="text-metro-green" strokeWidth={1.5} /> : <Copy size={16} strokeWidth={1.5} />}
        </button>
      </div>
    </figure>
  );
}
