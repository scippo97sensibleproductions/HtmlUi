// Copies the authoritative docs from Documentation~/ into src/content/
// so the site renders the real guide / CSS reference / architecture /
// changelog / README and the example pages — never hand-copied text.
// Runs automatically before `npm run build` (prebuild).
import { copyFileSync, existsSync, mkdirSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const site = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const docs = resolve(site, '..'); // Documentation~
const root = resolve(docs, '..'); // repo root

/** Every page the gallery shows. Its picture is public/images/<name>.png. */
const EXAMPLES = ['menu', 'settings', 'hud', 'inventory-grid', 'drag-inventory', 'select', 'panel-frames'];

const files = [
  [resolve(docs, 'guide.md'), 'src/content/guide.md'],
  [resolve(docs, 'css-reference.md'), 'src/content/css-reference.md'],
  [resolve(docs, 'architecture.md'), 'src/content/architecture.md'],
  ...EXAMPLES.map((name) => [resolve(docs, `examples/${name}.html`), `src/content/examples/${name}.html`]),
  [resolve(site, 'public/examples/main-menu-sample.html'), 'src/content/examples/main-menu-sample.html'],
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
