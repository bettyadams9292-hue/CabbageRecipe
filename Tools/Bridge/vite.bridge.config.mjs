// The Hard Graft asset bridge: serves the web game (unchanged, from its own folder) with an exporter added, and saves
// what the exporter sends into this Unity project. Development only, on this machine only.
//
// Start it with Node from the web game's node_modules (see Tools/Bridge/README.md):
//   node <street-fight-uk>/node_modules/vite/bin/vite.js --config <HardGraft>/Tools/Bridge/vite.bridge.config.mjs
//
// HARD_GRAFT_WEB (optional) is the web game's folder; it defaults to the clone on the Desktop.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { doubleSideGlb } from './doubleSided.mjs';

const here = dirname(fileURLToPath(import.meta.url));
const unityRoot = resolve(here, '..', '..');
const outRoot = join(unityRoot, 'Assets', 'HardGraft', 'Imported');
const webRoot = resolve(process.env.HARD_GRAFT_WEB ?? 'C:/Users/Derek/Desktop/HardGraft/street-fight-uk');
const VIRTUAL = 'virtual:hardgraft-bridge';

function bridge() {
  return {
    name: 'hardgraft-bridge',
    resolveId(id) {
      if (id === VIRTUAL) return '\0' + VIRTUAL;
      return null;
    },
    load(id) {
      // The exporter's source, loaded as if it lived in the game's folder, so its imports resolve there.
      if (id === '\0' + VIRTUAL) return readFileSync(join(here, 'exporter.js'), 'utf8');
      return null;
    },
    transformIndexHtml() {
      // Vite serves a \0-prefixed virtual module at /@id/__x00__<id>.
      return [{ tag: 'script', attrs: { type: 'module', src: '/@id/__x00__' + VIRTUAL }, injectTo: 'body' }];
    },
    configureServer(server) {
      server.middlewares.use('/__bridge/save', (req, res) => {
        if (req.method !== 'POST') {
          res.statusCode = 405;
          return res.end();
        }
        const url = new URL(req.url ?? '', 'http://localhost');
        const rel = (url.searchParams.get('path') ?? '').replace(/\\/g, '/');
        const target = resolve(outRoot, rel);
        // Only ever inside Assets/HardGraft/Imported.
        if (!rel || !target.startsWith(outRoot + sep)) {
          res.statusCode = 400;
          return res.end('bad path');
        }
        const chunks = [];
        req.on('data', (c) => chunks.push(c));
        req.on('end', () => {
          mkdirSync(dirname(target), { recursive: true });
          let body = Buffer.concat(chunks);
          // Streets are seen from every side in the open world: no one-sided faces (see doubleSided.mjs).
          if (rel.startsWith('Areas/') && rel.endsWith('.glb')) body = doubleSideGlb(body) ?? body;
          writeFileSync(target, body);
          res.end(JSON.stringify({ saved: rel, bytes: body.length }));
          console.log(`[bridge] saved ${rel}`);
        });
      });
    },
  };
}

export default {
  root: webRoot,
  configFile: false,
  plugins: [bridge()],
  server: {
    host: '127.0.0.1',
    port: 5199,
    strictPort: true,
    fs: { allow: [webRoot, here] },
  },
};
