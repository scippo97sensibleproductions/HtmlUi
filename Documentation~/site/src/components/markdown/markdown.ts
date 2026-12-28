import { marked, Renderer, type Tokens } from 'marked';

/**
 * Pure markdown helpers — no React, no DOM. Rendering (MarkdownDoc) and
 * table-of-contents extraction (Toc) both consume these, so the string
 * transforms are testable in isolation.
 *
 * Heading ids, route-rewritten links and image paths are produced by a
 * custom `marked` Renderer at parse time (not by regex post-processing
 * of HTML). Duplicate heading texts get deduplicated slugs
 * (`example`, `example-1`, …), matching what `tocFromMarkdown` produces,
 * so TOC buttons always scroll to the right heading.
 *
 * The synced documents are trusted repository content; if external
 * markdown is ever rendered, sanitize the output first (see README).
 */

export interface Heading {
  depth: number;
  text: string;
  id: string;
}

export function slugify(text: string): string {
  return text.toLowerCase().trim().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '');
}

/** Deduplicating slug allocator shared by the renderer and the TOC scan. */
export class SlugAllocator {
  private seen = new Map<string, number>();

  allocate(text: string): string {
    const base = slugify(text);
    const count = this.seen.get(base) ?? 0;
    this.seen.set(base, count + 1);
    return count === 0 ? base : `${base}-${count}`;
  }
}

/** Headings (## and deeper) of a markdown source, for an in-page table of contents. */
export function tocFromMarkdown(raw: string): Heading[] {
  const out: Heading[] = [];
  const slugs = new SlugAllocator();
  let inFence = false;
  for (const line of raw.split('\n')) {
    if (line.trimStart().startsWith('```')) { inFence = !inFence; continue; }
    if (inFence) continue;
    const m = /^(#{2,4})\s+(.+?)\s*#*$/.exec(line);
    if (m) {
      const text = m[2].replace(/[`*_]/g, '').trim();
      out.push({ depth: m[1].length, text, id: slugs.allocate(text) });
    }
  }
  return out;
}

const LINK_ROUTES: [RegExp, string][] = [
  [/guide\.md/, '#/full-guide'],
  [/architecture\.md/, '#/architecture'],
  [/css-reference\.md/, '#/css-reference'],
  [/changelog\.md/i, '#/changelog'],
  [/readme\.md/i, '#/getting-started'],
];

function isExternalHref(href: string): boolean {
  return /^https?:\/\//.test(href);
}

/** README example screenshots point at the copied renderer output. */
function rewriteImageSrc(src: string): string {
  const m = /(menu|settings|hud)\.png/.exec(src);
  return m ? `images/${m[1]}.png` : src;
}

function headingText(innerHtml: string): string {
  return innerHtml.replace(/<[^>]+>/g, '');
}

/** Markdown source → HTML with heading ids, rewritten links and image paths. */
export function renderMarkdown(raw: string): string {
  const slugs = new SlugAllocator();
  const renderer = new Renderer();
  const baseHeading = renderer.heading.bind(renderer);
  const baseLink = renderer.link.bind(renderer);
  const baseImage = renderer.image.bind(renderer);

  renderer.heading = function heading(this: Renderer, token: Tokens.Heading): string {
    const inner = this.parser.parseInline(token.tokens);
    const id = slugs.allocate(headingText(inner));
    return `<h${token.depth} id="${id}">${inner}</h${token.depth}>\n`;
  };
  renderer.link = function link(this: Renderer, token: Tokens.Link): string {
    const href = token.href ?? '';
    for (const [re, route] of LINK_ROUTES) {
      if (re.test(href)) {
        const inner = this.parser.parseInline(token.tokens);
        return `<a href="${route}">${inner}</a>`;
      }
    }
    if (isExternalHref(href)) {
      const inner = this.parser.parseInline(token.tokens);
      return `<a href="${href}" target="_blank" rel="noreferrer">${inner}</a>`;
    }
    return baseLink.call(this, token);
  };
  renderer.image = function image(this: Renderer, token: Tokens.Image): string {
    return baseImage.call(this, { ...token, href: rewriteImageSrc(token.href ?? '') });
  };

  void baseHeading;
  return marked.parse(raw, { gfm: true, breaks: false, renderer }) as string;
}
