// Copies the authoritative docs from Documentation~/ into src/content/
// so the site renders the real guide / CSS reference / architecture /
// changelog / README and the three example pages — never hand-copied text.
// Runs automatically before `npm run build` (prebuild).
import { copyFileSync, existsSync, mkdirSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const site = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const docs = resolve(site, '..'); // Documentation~
const root = resolve(docs, '..'); // repo root

const files = [
  [resolve(docs, 'guide.md'), 'src/content/guide.md'],
  [resolve(docs, 'css-reference.md'), 'src/content/css-reference.md'],
  [resolve(docs, 'architecture.md'), 'src/content/architecture.md'],
  [resolve(docs, 'examples/menu.html'), 'src/content/examples/menu.html'],
  [resolve(docs, 'examples/settings.html'), 'src/content/examples/settings.html'],
  [resolve(docs, 'examples/hud.html'), 'src/content/examples/hud.html'],
  [resolve(root, 'CHANGELOG.md'), 'src/content/changelog.md'],
  [resolve(root, 'README.md'), 'src/content/readme.md'],
];

for (const [src, rel] of files) {
  if (!existsSync(src)) throw new Error(`sync-docs: missing ${src}`);
  const dst = resolve(site, rel);
  mkdirSync(dirname(dst), { recursive: true });
  copyFileSync(src, dst);
}
console.log(`sync-docs: copied ${files.length} files into src/content/`);
