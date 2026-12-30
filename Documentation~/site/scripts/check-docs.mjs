// Fails the site build when the docs drift from the product:
//  - every diagnostic code used in Runtime/ must appear on the Diagnostics page, and
//  - the site package version must match the root package version.
// Runs from `prebuild` (after sync-docs). Pure node: no dependencies.
import { existsSync, readFileSync, readdirSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const site = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const docs = resolve(site, '..'); // Documentation~
const root = resolve(docs, '..'); // repo root
const runtime = resolve(root, 'Runtime');

function* walk(dir) {
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const full = join(dir, entry.name);
    if (entry.isDirectory()) yield* walk(full);
    else if (entry.isFile() && entry.name.endsWith('.cs')) yield full;
  }
}

const codes = new Set();
for (const file of walk(runtime)) {
  const text = readFileSync(file, 'utf8');
  for (const match of text.matchAll(/"([A-Z]{3,5}\d{3})"/g)) codes.add(match[1]);
}

const diagnosticsPath = resolve(site, 'src/pages/Diagnostics.tsx');
if (!existsSync(diagnosticsPath)) throw new Error(`check-docs: missing ${diagnosticsPath}`);
const diagnostics = readFileSync(diagnosticsPath, 'utf8');
const missing = [...codes].filter((code) => !diagnostics.includes(`'${code}'`));
if (missing.length > 0) {
  throw new Error(
    `check-docs: diagnostic codes missing from src/pages/Diagnostics.tsx: ${missing.join(', ')}\n` +
    `Add a row() for each in Documentation~/site/src/pages/Diagnostics.tsx.`);
}

const versionOf = (path) => {
  const match = readFileSync(path, 'utf8').match(/"version"\s*:\s*"([^"]+)"/);
  if (!match) throw new Error(`check-docs: no version found in ${path}`);
  return match[1];
};
const rootVersion = versionOf(resolve(root, 'package.json'));
const siteVersion = versionOf(resolve(site, 'package.json'));
if (rootVersion !== siteVersion) {
  throw new Error(
    `check-docs: site version ${siteVersion} does not match product version ${rootVersion}.\n` +
    `Bump Documentation~/site/package.json to ${rootVersion}.`);
}

console.log(`check-docs: ${codes.size} diagnostic codes present, version ${rootVersion} matches.`);
