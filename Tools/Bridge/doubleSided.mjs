// Marks every material in a .glb as double-sided, so glTFast imports it with culling off.
//
// The web game's streets are built for a side-on camera that never sees behind a facade, a kerb or a sign, so most of
// their faces are one-sided. In the open world the camera goes round the back of everything, and one-sided faces
// vanish. The bridge server runs this on every area it saves; run it by hand to fix areas already exported:
//   node Tools/Bridge/doubleSided.mjs [folder]      (default: Assets/HardGraft/Imported/Areas)
import { readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const JSON_CHUNK = 0x4e4f534a;

// Returns the patched buffer, or null when every material is already double-sided (or the file isn't a glb).
export function doubleSideGlb(buf) {
  if (buf.length < 20 || buf.readUInt32LE(0) !== 0x46546c67) return null;
  const jsonLen = buf.readUInt32LE(12);
  if (buf.readUInt32LE(16) !== JSON_CHUNK) return null;
  const gltf = JSON.parse(buf.subarray(20, 20 + jsonLen).toString('utf8'));
  let changed = 0;
  for (const m of gltf.materials ?? []) {
    if (m.doubleSided !== true) {
      m.doubleSided = true;
      changed++;
    }
  }
  if (!changed) return null;
  let json = Buffer.from(JSON.stringify(gltf), 'utf8');
  const pad = (4 - (json.length % 4)) % 4;
  if (pad) json = Buffer.concat([json, Buffer.alloc(pad, 0x20)]);
  const rest = buf.subarray(20 + jsonLen); // the BIN chunk, untouched
  const header = Buffer.alloc(20);
  header.writeUInt32LE(0x46546c67, 0);
  header.writeUInt32LE(2, 4);
  header.writeUInt32LE(20 + json.length + rest.length, 8);
  header.writeUInt32LE(json.length, 12);
  header.writeUInt32LE(JSON_CHUNK, 16);
  return Buffer.concat([header, json, rest]);
}

function* glbs(dir) {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) yield* glbs(p);
    else if (name.toLowerCase().endsWith('.glb')) yield p;
  }
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const here = dirname(fileURLToPath(import.meta.url));
  const root = resolve(process.argv[2] ?? join(here, '..', '..', 'Assets', 'HardGraft', 'Imported', 'Areas'));
  let patched = 0;
  let total = 0;
  for (const p of glbs(root)) {
    total++;
    const out = doubleSideGlb(readFileSync(p));
    if (out) {
      writeFileSync(p, out);
      patched++;
    }
  }
  console.log(`double-sided: patched ${patched} of ${total} glb files under ${root}`);
}
