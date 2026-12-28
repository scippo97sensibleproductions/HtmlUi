import { describe, expect, it } from 'vitest';
import { renderMarkdown, slugify, tocFromMarkdown } from './markdown';

describe('slugify', () => {
  it('lowercases and hyphenates', () => {
    expect(slugify('Hello World')).toBe('hello-world');
    expect(slugify('  §1–12: Layout & Flex! ')).toBe('1-12-layout-flex');
  });
});

describe('tocFromMarkdown', () => {
  it('extracts h2–h4 headings and skips fenced code', () => {
    const toc = tocFromMarkdown('# Title\n\n## Alpha\n\n```\n## Not a heading\n```\n\n### Beta Two\n');
    expect(toc).toEqual([
      { depth: 2, text: 'Alpha', id: 'alpha' },
      { depth: 3, text: 'Beta Two', id: 'beta-two' },
    ]);
  });
});

describe('renderMarkdown', () => {
  it('assigns heading ids', () => {
    const html = renderMarkdown('## Hello World\n\ntext');
    expect(html).toContain('<h2 id="hello-world">');
  });

  it('deduplicates duplicate heading slugs', () => {
    const html = renderMarkdown('## Example\n\n## Example\n\n## Example');
    expect(html).toContain('<h2 id="example">');
    expect(html).toContain('<h2 id="example-1">');
    expect(html).toContain('<h2 id="example-2">');
    const toc = tocFromMarkdown('## Example\n\n## Example\n\n## Example');
    expect(toc.map((h) => h.id)).toEqual(['example', 'example-1', 'example-2']);
  });

  it('rewrites relative .md links to site routes', () => {
    const html = renderMarkdown('See [guide](guide.md) and [css](css-reference.md).');
    expect(html).toContain('href="#/full-guide"');
    expect(html).toContain('href="#/css-reference"');
  });

  it('opens external links in a new tab', () => {
    const html = renderMarkdown('[x](https://example.com/page)');
    expect(html).toContain('target="_blank"');
    expect(html).toContain('rel="noreferrer"');
  });

  it('rewrites example screenshot paths', () => {
    const html = renderMarkdown('![menu](../images/menu.png)');
    expect(html).toContain('src="images/menu.png"');
  });
});
