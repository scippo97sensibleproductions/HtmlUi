import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
import path from 'node:path';

// Relative base: the build works both locally and under the
// GitHub Pages project path (/HtmlUi/). Routing is hash-based.
// server.fs.strict=false: the site lives in "Documentation~" and Vite
// unconditionally denies any served path containing "~" on Windows
// (isFileLoadingAllowed) — no allowlist entry can override that check,
// so the dev-server fs guard is disabled for this folder. Production
// builds (vite build) are unaffected; the guard only applies to `vite`.
export default defineConfig({
  base: './',
  plugins: [react(), tailwindcss()],
  // One React instance, always. Without dedupe, the prebundled
  // @tanstack/react-router chunk imports its own React copy
  // (react-<hash>.js) while app code imports react.js — context and
  // store subscriptions then run against a different React than the
  // renderer, and routed pages pile up instead of replacing.
  resolve: {
    alias: { '@': path.resolve(__dirname, './src') },
    dedupe: ['react', 'react-dom', 'react/jsx-runtime', 'react/jsx-dev-runtime'],
  },
  optimizeDeps: {
    include: ['react', 'react-dom', '@tanstack/react-router'],
  },
  server: { fs: { strict: false } },
});
