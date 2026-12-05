import { defineConfig } from 'vite';

// Vite bundles the popup (popup.html and its script) and the service worker (src/background.ts)
// into dist/, and copies public/ (manifest.json, icons) as is. Load dist/ as an unpacked extension.
export default defineConfig({
  // Relative paths, because the extension is served from chrome-extension://<id>/.
  base: './',
  build: {
    outDir: 'dist',
    emptyOutDir: true,
    rollupOptions: {
      input: {
        popup: 'popup.html',
        background: 'src/background.ts',
      },
      output: {
        // The manifest names the service worker file, so it keeps a fixed name at the root.
        entryFileNames: (chunk) =>
          chunk.name === 'background' ? 'background.js' : 'assets/[name]-[hash].js',
      },
    },
  },
});
