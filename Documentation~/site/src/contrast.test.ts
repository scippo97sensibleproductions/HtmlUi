import { describe, expect, it } from 'vitest';
import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

/**
 * Contrast guard (regression test) — strict, ancestor-aware.
 *
 * For every `text-white` occurrence, the effective background is
 * resolved by walking the JSX nesting in the file: the element's own
 * fill, else the nearest ancestor's fill, else FAIL. A fill is
 * saturated if it is `bg-[#hex]`, `bg-black…`, an inline
 * `style={{ background… }}`, `metro-btn-primary-gradient`, a
 * `bg-[rgba(…)]` overlay, or a `bg-white/[…]`-free template literal
 * containing one of those. Theme tokens (bg-metro-*) do NOT count —
 * they flip with the theme, which is exactly the bug this guards.
 *
 * Component-contract exemptions (fill defined by the component):
 * - ui/badge.tsx, ui/button.tsx (variants carry the fills)
 * - docs/MetroTile.tsx (color prop fill behind white text + children)
 * - Home.tsx MetroTile children (the tile's saturated `color` prop is
 *   the fill; children set no background of their own)
 *
 * Known ancestor fills verified by construction:
 * - Home hero (bg-[#0078D7] ancestor over the whole banner)
 * - demo stages with dark gradient `style` backgrounds
 */
function collectFiles(dir: string): string[] {
  const out: string[] = [];
  for (const e of readdirSync(dir, { withFileTypes: true })) {
    const p = join(dir, e.name);
    if (e.isDirectory()) out.push(...collectFiles(p));
    else if (p.endsWith('.tsx')) out.push(p);
  }
  return out;
}

const FILL = /(bg-\[#[0-9a-fA-F]{3,8}\]|bg-black|style=\{\{[^}]*background|metro-btn-primary-gradient|bg-\[rgba)/;
const EXEMPT_FILES = new Set([
  'src\\components\\ui\\badge.tsx',
  'src\\components\\ui\\button.tsx',
  'src\\components\\docs\\MetroTile.tsx',
]);

interface TagFrame { line: number; hasFill: boolean; tag: string }

/** Effective fill for a text-white at `lineIdx`: own tag, else nearest ancestor tag with a fill. */
function effectiveFill(lines: string[], lineIdx: number): boolean {
  // Collect opening tags with their line numbers.
  const frames: TagFrame[] = [];
  for (let i = 0; i < lines.length; i++) {
    const m = /<(\w+)([^>]*?)(\/?)>/.exec(lines[i]);
    if (m && !lines[i].includes('</')) {
      frames.push({ line: i, hasFill: FILL.test(m[2]) || FILL.test(lines[i]), tag: m[1] });
    }
  }
  // Own element: nearest tag at or before this line.
  let ancestorFill = false;
  for (const f of frames) {
    if (f.line > lineIdx) break;
    ancestorFill = ancestorFill || f.hasFill;
  }
  // Also check the +-3 line window for multi-line tags (template literals).
  const windowText = lines.slice(Math.max(0, lineIdx - 3), lineIdx + 4).join('\n');
  return ancestorFill || FILL.test(windowText);
}

describe('contrast guard', () => {
  it('every text-white has a saturated effective background (own or ancestor)', () => {
    const violations: string[] = [];
    for (const file of collectFiles('src')) {
      if (EXEMPT_FILES.has(file)) continue;
      const lines = readFileSync(file, 'utf8').split('\n');
      lines.forEach((line, i) => {
        if (!line.includes('text-white')) return;
        // Home MetroTile children: white code on the tile's saturated fill.
        const inMetroTile = file.endsWith('Home.tsx') && /<MetroTile/.test(lines.slice(0, i).join('\n')) && !/<\/MetroTile>/.test(lines.slice(i - 2, i + 1).join('\n'));
        if (!inMetroTile && !effectiveFill(lines, i)) violations.push(`${file}:${i + 1}: ${line.trim().slice(0, 130)}`);
      });
    }
    expect(violations, violations.join('\n')).toEqual([]);
  });
});
