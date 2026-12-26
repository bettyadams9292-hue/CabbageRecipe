// Serves the web game unchanged, with bosses.js added, and saves what that sends into Bosses/Resources/Bosses only.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { tmpdir } from 'node:os';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const out = resolve(here, '..', 'Resources', 'Bosses');
const webRoot = resolve(process.env.HARD_GRAFT_WEB ?? 'C:/Users/Derek/Desktop/HardGraft/street-fight-uk');
const ID = 'virtual:hardgraft-bosses';
export default {
  root: webRoot, configFile: false, cacheDir: join(tmpdir(), 'hardgraft-bosses-vite'),
  plugins: [{
    name: 'hardgraft-bosses',
    resolveId: (id) => (id === ID ? '\0' + ID : null),
    load: (id) => (id === '\0' + ID ? readFileSync(join(here, 'bosses.js'), 'utf8') : null),
    transformIndexHtml: () => [{ tag: 'script', attrs: { type: 'module', src: '/@id/__x00__' + ID }, injectTo: 'body' }],
    configureServer(server) {
      server.middlewares.use('/__bosses/data', (_q, res) => res.end(readFileSync(resolve(here, '../../Resources/Data/bosses.json'))));
      server.middlewares.use('/__bosses/save', (req, res) => {
        const name = new URL(req.url ?? '', 'http://x').searchParams.get('name') ?? '';
        if (req.method !== 'POST' || !/^[a-z0-9_]+\.(glb|json)$/.test(name)) { res.statusCode = 400; return res.end('no'); }
        const chunks = [];
        req.on('data', (c) => chunks.push(c));
        req.on('end', () => { mkdirSync(out, { recursive: true }); writeFileSync(join(out, name), Buffer.concat(chunks)); res.end('ok'); });
      });
    },
  }],
  server: { host: '127.0.0.1', port: 5198, strictPort: true, fs: { allow: [webRoot, here] } },
};
