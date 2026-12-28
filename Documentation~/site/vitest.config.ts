import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';
import path from 'node:path';

// Unit tests (node env) for pure logic + component tests (jsdom) for the
// few genuinely stateful widgets (SiteSearch, CodeBlock). Per-file
// environment via `// @vitest-environment jsdom` docblocks.
export default defineConfig({
  plugins: [react()],
  resolve: { alias: { '@': path.resolve(__dirname, './src') } },
  // Explicit root: the folder name contains "~", which confuses some
  // root-inference heuristics (same class of bug as Vite's fs guard).
  root: path.resolve(__dirname),
  test: {
    environment: 'node',
    include: ['src/**/*.test.{ts,tsx}'],
    setupFiles: [path.resolve(__dirname, './vitest.setup.tsx')],
    globals: true,
  },
  environments: {
    ssr: { server: { fs: { strict: false } } },
    client: { server: { fs: { strict: false } } },
  },
  server: { fs: { strict: false } },
});
