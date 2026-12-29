import * as React from 'react';
import { ChevronRight } from 'lucide-react';
import { Badge } from '@/components/ui/badge';
import { CodeBlock } from './CodeBlock';
import { SectionHeader } from './headings';
import { InlineCode, P } from './prose';

export interface IntroExampleProps {
  /** File name without the ending; also the name of the picture. */
  name: string;
  title: string;
  accent: string;
  alt: string;
  /** The whole page, as it is in the repository. */
  source: string;
  /** Version that added the example, when that is worth a badge. */
  since?: string;
  purpose: React.ReactNode;
  teaches: readonly React.ReactNode[];
  /** Files the page loads; they must be copied with it. */
  needs: React.ReactNode;
  /** Extra render options that make exactly this picture. */
  renderOptions?: string;
  /** What to add in C#, and links to read on. */
  children?: React.ReactNode;
}

/** One entry of the examples gallery: picture, lessons, code to connect it, and the full source on request. */
export function IntroExample({ name, title, accent, alt, source, since, purpose, teaches, needs, renderOptions, children }: IntroExampleProps) {
  const [isOpen, setOpen] = React.useState(false);
  const file = `${name}.html`;
  return (
    <section id={`example-${name}`} aria-label={title} className="mt-12 scroll-mt-16">
      <SectionHeader accent={accent}>
        <span className="flex flex-wrap items-center gap-2">{title}{since && <Badge variant="blue">new in {since}</Badge>}</span>
      </SectionHeader>
      <P>{purpose}</P>
      <figure className="my-4 border border-metro-border bg-metro-card">
        <a href={`images/${name}.png`} target="_blank" rel="noreferrer" aria-label={`Open the picture of ${file} in full size`} className="block">
          <img src={`images/${name}.png`} alt={alt} width={1920} height={1080} loading="lazy" className="block h-auto w-full" />
        </a>
        <figcaption className="border-t border-metro-border px-4 py-2 font-mono text-[11px] leading-relaxed text-metro-text-secondary [overflow-wrap:anywhere]">
          htmlui.ps1 render {file} -o out.png{renderOptions && ` ${renderOptions}`}
        </figcaption>
      </figure>
      <div className="my-4 border border-metro-border bg-metro-card p-4">
        <h3 className="mb-2 text-[11px] font-bold uppercase tracking-wider text-metro-text">What it teaches</h3>
        <ul className="list-disc space-y-1.5 pl-5 text-[13.5px] leading-relaxed text-metro-text-body">
          {teaches.map((lesson, i) => <li key={i}>{lesson}</li>)}
        </ul>
        <p className="mt-3 border-t border-metro-border-subtle pt-3 text-[13px] leading-relaxed text-metro-text-secondary">
          <strong className="text-metro-text">Copy with it:</strong> {needs}
        </p>
      </div>
      {children}
      {/* The source is long, so it is built and highlighted only when asked for. */}
      <details className="group/source my-4" onToggle={(e) => setOpen(e.currentTarget.open)}>
        <summary className="flex cursor-pointer list-none items-center gap-2 border border-metro-border bg-metro-card px-4 py-3 text-[13px] text-metro-text hover:bg-metro-card-hover focus-visible:shadow-[inset_0_0_0_2px_#0078D7] focus-visible:outline-none [&::-webkit-details-marker]:hidden">
          <ChevronRight size={16} strokeWidth={1.5} aria-hidden className="shrink-0 transition-transform duration-150 group-open/source:rotate-90" />
          <span>Full source of <InlineCode>{file}</InlineCode></span>
        </summary>
        {isOpen && <CodeBlock code={source} language="html" className="mt-0 border-t-0" />}
      </details>
    </section>
  );
}
