import { createHighlighterCore } from 'shiki/core';
import { createOnigurumaEngine } from 'shiki/engine/oniguruma';
import css from 'shiki/langs/css.mjs';
import csharp from 'shiki/langs/csharp.mjs';
import html from 'shiki/langs/html.mjs';
import powershell from 'shiki/langs/powershell.mjs';
import githubDarkDimmed from 'shiki/themes/github-dark-dimmed.mjs';
import githubLight from 'shiki/themes/github-light.mjs';
import type { HighlighterCore } from 'shiki/types';

let highlighterPromise: Promise<HighlighterCore> | undefined;

export function highlightCode(code: string, language: string): Promise<string> {
  highlighterPromise ??= createHighlighterCore({
    themes: [githubLight, githubDarkDimmed],
    langs: [html, css, csharp, powershell],
    engine: createOnigurumaEngine(() => import('shiki/wasm')),
  }).catch((error) => {
    // A failed WASM load must not poison every future call for the session.
    highlighterPromise = undefined;
    throw error;
  });
  return highlighterPromise.then((highlighter) => highlighter.codeToHtml(code, {
    lang: language,
    themes: { light: 'github-light', dark: 'github-dark-dimmed' },
    defaultColor: false,
  }));
}
