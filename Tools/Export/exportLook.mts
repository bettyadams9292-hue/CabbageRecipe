/**
 * Everything the Unity character builder needs, taken from the web game's own files and code:
 *   Resources/Look/Human/*.bytes    the MakeHuman body pack, its lighter body, every fitted item (public/models/human)
 *   Resources/Look/look.json        items, skins (with each texture's measured mean colour), appearance options, district
 *                                   looks, archetype and boss looks, companions, what each wearable item puts on you,
 *                                   jewellery, weapon models' lengths
 *   Resources/Look/Tex/*.png        skins, clothes, hair, fabrics (webp in the game: Unity can't read it)
 *   Resources/Look/Ink/*.png        each tattoo design drawn by the game's own drawDesign, as a mask, per place on the body
 *   Resources/Look/Links/*.png      chain link patterns, taken off the game's own necklaces
 *   Resources/Look/Weapons/*.glb    weapon models; Resources/Look/Bags/*.glb the worn bags
 *
 * Run (from the web game's folder; it needs its node_modules):
 *   npx tsx <HardGraft>/Tools/Export/exportLook.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Look
 * Pictures and models are made in headless Chrome (CHROME to say where it is) from the game's code served by Vite.
 * The web game's folder is only read.
 */
import { spawn } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { tmpdir } from 'node:os';
import { dirname, join, resolve, sep } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcArg, outArg] = process.argv.slice(2);
if (!srcArg || !outArg) {
  console.error('usage: exportLook.mts <street-fight-uk folder> <Resources/Look folder>');
  process.exit(1);
}
const src = resolve(srcArg);
const out = resolve(outArg);
const mod = (p: string) => import(pathToFileURL(join(src, 'src', p)).href);
const HUMAN = join(src, 'public/models/human');
const chrome = process.env.CHROME ?? 'C:/Program Files/Google/Chrome/Application/chrome.exe';
const json = (f: string) => JSON.parse(readFileSync(f, 'utf8'));
for (const d of ['Human', 'Tex', 'Ink', 'Links', 'Weapons', 'Bags']) mkdirSync(join(out, d), { recursive: true });

// ---------------------------------------------------------------- packs, as they are
copyFileSync(join(HUMAN, 'body.bin'), join(out, 'Human/body.bytes'));
copyFileSync(join(HUMAN, 'body_lod.bin'), join(out, 'Human/body_lod.bytes'));
copyFileSync(join(HUMAN, 'body.json'), join(out, 'Human/body_meta.json'));
const catalogue = json(join(HUMAN, 'proxies/catalogue.json'));
for (const id of Object.keys(catalogue)) copyFileSync(join(HUMAN, `proxies/${id}.bin`), join(out, `Human/${id}.bytes`));
const weapons: Record<string, string> = {};
for (const f of readdirSync(join(src, 'public/models/weapons')).filter((f) => f.endsWith('.glb'))) {
  const id = f.slice(0, -4).replace(/-/g, '_');
  copyFileSync(join(src, 'public/models/weapons', f), join(out, `Weapons/${id}.glb`));
  weapons[id] = f;
}

// ---------------------------------------------------------------- tables
const A = await mod('character/Appearance.ts');
const N = await mod('characters/npcs.ts');
const { ARCHETYPES } = await mod('ai/archetypes.ts');
const { BOSSES } = await mod('ai/bosses.ts');
const { COMPANION_LIST } = await mod('companions/companions.ts');
const { ITEMS } = await mod('items/items.ts');
const J = await mod('items/jewellery.ts');
const G = await mod('characters/human/garments.ts');
const { WEAPONS } = await mod('combat/Weapons.ts');

/** Looks that roll dice are told apart by whether they ask for a number: those are ported in code (Looks.cs). */
const archetypes: Record<string, unknown> = {};
for (const a of Object.values(ARCHETYPES) as { id: string; look: (r: () => number) => object }[]) {
  let rolled = 0;
  const look = a.look(() => (rolled++, 0));
  archetypes[a.id] = { look, rolls: rolled };
}
const wear: Record<string, unknown> = {};
for (const [id, d] of Object.entries(ITEMS) as [string, { wear?: object }][]) {
  if (!d.wear) continue;
  const jewel = J.jewelOfItem?.(id);
  wear[id] = { ...d.wear, ...(jewel ? { jewel } : {}) };
}
const look: Record<string, unknown> = {
  catalogue, skins: json(join(HUMAN, 'skins.json')), garments: G.GARMENTS,
  options: {
    hair: A.HAIR_STYLES, facialHair: A.FACIAL_HAIR, tops: A.TOP_STYLES, bottoms: A.BOTTOM_STYLES, shoes: A.SHOE_STYLES,
    tattooSlots: A.TATTOO_SLOTS, tattooDesigns: A.TATTOO_DESIGNS, faceScars: A.FACE_SCARS, armScars: A.ARM_SCARS, accessories: A.ACCESSORIES,
    starterTops: A.STARTER_TOPS, starterBottoms: A.STARTER_BOTTOMS, starterShoes: A.STARTER_SHOES, starterAccessories: A.STARTER_ACCESSORIES,
    skinTones: A.SKIN_TONES, hairColours: A.HAIR_COLOURS, clothingColours: A.CLOTHING_COLOURS, inkColours: A.INK_COLOURS,
    detailFace: A.DETAIL_SLIDERS.face, detailBody: A.DETAIL_SLIDERS.body, labels: A.LABELS,
  },
  defaults: { male: A.defaultAppearance('male'), female: A.defaultAppearance('female'), sparring: A.sparringPartnerAppearance() },
  // Weighted picks go in the order they're written: kept as pairs so no reader can reorder them.
  districts: Object.fromEntries(Object.entries({ ...N.DISTRICT_LOOKS, _street: N.DISTRICT_LOOKS.high_street }).map(([k, d]: [string, any]) => [k, {
    ...d, tops: Object.entries(d.tops), bottoms: Object.entries(d.bottoms), shoes: Object.entries(d.shoes), extras: Object.entries(d.extras),
  }])),
  archetypes,
  bosses: Object.fromEntries(Object.entries(BOSSES).map(([k, b]: [string, any]) => [k, b.appearance])),
  companions: Object.fromEntries(COMPANION_LIST.map((c: any) => [c.id, { name: c.name, nickname: c.nickname, seed: c.seed, body: c.body, look: c.look }])),
  wear, jewels: J.JEWELS, finishes: J.FINISHES, stones: J.STONES, jewelSlots: J.JEWEL_SLOT,
  weapons: Object.fromEntries(Object.entries(WEAPONS).filter(([k]) => weapons[k]).map(([k, w]: [string, any]) => [k, { length: w.length }])),
};

// ---------------------------------------------------------------- pictures and models, in the browser
const PAGE = '\0look-page';
const page = `
import * as THREE from 'three';
import { GLTFExporter } from 'three/examples/jsm/exporters/GLTFExporter.js';
import { drawDesign } from '/src/render/skinPainter.ts';
import { SLOT_UV } from '/src/render/human/tattooSkin.ts';
import { TATTOO_DESIGNS } from '/src/character/Appearance.ts';
import { WORN_BAGS, wornBag } from '/src/render/props/wornBags.ts';
import { fitJewellery } from '/src/render/jewellery.ts';
import { buildHuman, preloadAllHumans } from '/src/render/human/HumanBuilder.ts';
import { humanSpecFor } from '/src/render/human/HumanRig.ts';
import { defaultAppearance } from '/src/character/Appearance.ts';
import { JEWELS } from '/src/items/jewellery.ts';
const save = async (path, body) => { const r = await fetch('/__look/save?path=' + encodeURIComponent(path), { method: 'POST', body }); if (!r.ok) throw new Error(path + ' ' + r.status); };
const png = (c) => new Promise((r) => c.toBlob(r, 'image/png'));
const canvas = (w, h) => { const c = document.createElement('canvas'); c.width = w; c.height = h; return [c, c.getContext('2d', { willReadFrequently: true })]; };
const load = async (url) => { const i = new Image(); i.src = url; await i.decode(); return i; };
// Straight from the file's own pixels: drawing to a canvas would lose the colour under see-through hair edges.
async function convert(url) {
  const bmp = await createImageBitmap(await (await fetch(url)).blob(), { premultiplyAlpha: 'none', colorSpaceConversion: 'none' });
  const c = document.createElement('canvas'); c.width = bmp.width; c.height = bmp.height;
  const gl = c.getContext('webgl2', { premultipliedAlpha: false, preserveDrawingBuffer: true });
  const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t);
  gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, bmp);
  const fb = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, fb);
  gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
  const px = new Uint8Array(bmp.width * bmp.height * 4); gl.readPixels(0, 0, bmp.width, bmp.height, gl.RGBA, gl.UNSIGNED_BYTE, px);
  gl.getExtension('WEBGL_lose_context')?.loseContext();
  return { w: bmp.width, h: bmp.height, px };
}
// HumanBuilder.measure(), as it is: the mean the dye and the skin tint divide by.
function measure(img) {
  const [c, x] = canvas(32, 32); x.drawImage(img, 0, 0, 32, 32);
  const d = x.getImageData(0, 0, 32, 32).data; const lin = (v) => Math.pow(v / 255, 2.2);
  let r = 0, g = 0, b = 0, n = 0;
  for (let i = 0; i < d.length; i += 4) { if (d[i + 3] < 128) continue; r += lin(d[i]); g += lin(d[i + 1]); b += lin(d[i + 2]); n++; }
  if (!n) return { lum: 0.5, rgb: [0.5, 0.5, 0.5] };
  const rgb = [r / n, g / n, b / n];
  return { lum: Math.max(0.02, 0.2126 * rgb[0] + 0.7152 * rgb[1] + 0.0722 * rgb[2]), rgb };
}
(async () => {
  const jobs = await (await fetch('/__look/jobs')).json();
  const means = {};
  for (const [url, name, srgb] of jobs) {
    const { w, h, px } = await convert(url);
    await fetch('/__look/raw?path=' + encodeURIComponent('Tex/' + name + '.png') + '&w=' + w + '&h=' + h, { method: 'POST', body: px });
    if (srgb) means[name] = measure(await load(url));
  }
  // Tattoos: each design on its own canvas the size its place takes on a 1024 skin (tattooSkin.slotCanvas), white ink.
  for (const slot of ['leftUpperArm', 'leftForearm', 'chest', 'neck']) for (const design of TATTOO_DESIGNS) {
    if (design === 'none') continue;
    const at = SLOT_UV[slot];
    const [c, g] = canvas(Math.max(8, Math.round(at.across * 1024)), Math.max(8, Math.round(at.along * 1024)));
    if (design === 'sleeve') drawDesign(g, 'sleeve', 0, 0, c.width, c.height, '#ffffff');
    else drawDesign(g, design, c.width / 2, c.height / 2, c.width, (Math.min(c.width, c.height) / 92) * 128, '#ffffff');
    await save('Ink/' + slot.replace('left', '').toLowerCase() + '_' + design + '.png', await png(c));
  }
  // Chain links: the pictures the game paints on its own necklaces.
  await preloadAllHumans();
  const seen = new Set();
  for (const d of Object.values(JEWELS)) {
    if (d.cat !== 'necklace' && d.cat !== 'bracelet') continue;
    const a = { ...defaultAppearance('male'), jewellery: { [d.cat]: { id: d.id, finish: d.finishes?.[0] ?? 'gold9' } } };
    const h = buildHuman(humanSpecFor(a)); h.root.updateMatrixWorld(true);
    const before = new Set(); h.root.traverse((o) => before.add(o));
    fitJewellery(a, h.root, h.skeleton, h.bones, 'L');
    let map = null; h.root.traverse((o) => { if (!before.has(o) && o.isMesh && o.material.map) map = o.material.map; });
    const key = (d.shape.link ?? 'none') + (d.shape.iced ? '_iced' : '');
    if (map && !seen.has(key)) { seen.add(key); await save('Links/' + key + '.png', await png(map.image)); }
  }
  for (const id of WORN_BAGS) {
    let bag = wornBag(id);
    await new Promise((r) => setTimeout(r, 1500)); // the library's cloth textures arrive a moment later
    for (const part of ['upper', 'lower']) {
      if (!bag[part].children.length) continue;
      const g = await new GLTFExporter().parseAsync(bag[part], { binary: true, maxTextureSize: 512 });
      await save('Bags/' + id + '_' + part + '.glb', g);
    }
  }
  await save('means', JSON.stringify(means));
})().catch((e) => save('error', String(e?.stack ?? e)));
`;
const names = new Set<string>();
for (const m of Object.values(catalogue) as any[]) for (const t of [m.material.diffuse, m.material.normal]) if (t) names.add(t);
for (const s of look.skins as any[]) for (const t of [s.diffuse, s.normal]) if (t) names.add(t);
const jobs: [string, string, boolean][] = [...names].map((t) => [`/models/human/tex/${t}`, t.replace('.webp', ''), !t.endsWith('_n.webp')]);
for (const f of readdirSync(join(src, 'public/textures/character')).filter((f) => f.endsWith('.webp'))) jobs.push([`/textures/character/${f}`, f.slice(0, -5), false]);
for (const s of ['Fabric082A', 'Fabric026', 'Fabric081A', 'Fabric022', 'Leather037', 'Fabric064', 'Fabric049']) for (const k of ['n', 'orm']) jobs.push([`/textures/lib/${s}_${k}.webp`, `${s}_${k}`, false]);

/** A PNG from raw RGBA rows (bottom row first is how WebGL reads a texture uploaded top first: so already top first). */
const { deflateSync, crc32 } = await import('node:zlib');
function pngOf(w: number, h: number, px: Buffer): Buffer {
  let opaque = true;
  for (let i = 3; i < px.length; i += 4) if (px[i] !== 255) { opaque = false; break; }
  const n = opaque ? 3 : 4;
  const raw = Buffer.alloc(h * (1 + w * n));
  for (let y = 0; y < h; y++) {
    const row = y * (1 + w * n);
    raw[row] = 1; // each byte as its difference from the pixel to the left: compresses far better
    for (let x = 0; x < w; x++) for (let c = 0; c < n; c++) {
      const v = px[(y * w + x) * 4 + c];
      raw[row + 1 + x * n + c] = (v - (x ? px[(y * w + x - 1) * 4 + c] : 0)) & 255;
    }
  }
  const chunk = (type: string, data: Buffer) => {
    const b = Buffer.alloc(12 + data.length);
    b.writeUInt32BE(data.length, 0);
    b.write(type, 4, 'latin1');
    data.copy(b, 8);
    b.writeUInt32BE(crc32(b.subarray(4, 8 + data.length)), 8 + data.length);
    return b;
  };
  const head = Buffer.alloc(13);
  head.writeUInt32BE(w, 0); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = opaque ? 2 : 6;
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

const { createServer } = await import(pathToFileURL(join(dirname(createRequire(join(src, 'package.json')).resolve('vite/package.json')), 'dist/node/index.js')).href);
let finish: (means: string) => void, fail: (e: Error) => void;
const done = new Promise<string>((r, j) => { finish = r; fail = j; });
const tmp = mkdtempSync(join(tmpdir(), 'hg-look-'));
const server = await createServer({
  root: src, configFile: false, logLevel: 'error', cacheDir: join(tmp, 'vite'),
  server: { host: '127.0.0.1', port: 5211, strictPort: true, hmr: false, watch: null },
  plugins: [{
    name: 'look',
    resolveId: (id: string) => (id === '/__look_page.js' ? PAGE : null),
    load: (id: string) => (id === PAGE ? page : null),
    configureServer(s: any) {
      s.middlewares.use((req: any, res: any, next: () => void) => {
        const url = new URL(req.url, 'http://x');
        if (url.pathname === '/__look') { res.setHeader('content-type', 'text/html'); return res.end('<!doctype html><script type="module" src="/__look_page.js"></script>'); }
        if (url.pathname === '/__look/jobs') return res.end(JSON.stringify(jobs));
        if (url.pathname !== '/__look/save' && url.pathname !== '/__look/raw') return next();
        const chunks: Buffer[] = [];
        req.on('data', (c: Buffer) => chunks.push(c));
        req.on('end', () => {
          const rel = url.searchParams.get('path')!;
          let body = Buffer.concat(chunks);
          res.end('ok');
          if (rel === 'means') return finish(body.toString());
          if (rel === 'error') return fail(new Error(body.toString()));
          const target = resolve(out, rel);
          if (!target.startsWith(out + sep)) return;
          if (url.pathname.endsWith('raw')) body = pngOf(+url.searchParams.get('w')!, +url.searchParams.get('h')!, body);
          writeFileSync(target, body);
        });
      });
    },
  }],
});
await server.listen();
const browser = spawn(chrome, ['--headless=new', '--enable-unsafe-swiftshader', '--no-first-run', `--user-data-dir=${join(tmp, 'chrome')}`, 'http://127.0.0.1:5211/__look'], { stdio: 'ignore' });
const timer = setTimeout(() => fail(new Error('timed out')), 400000);
try {
  look.means = JSON.parse(await done);
} finally {
  clearTimeout(timer);
  browser.kill();
  await server.close();
}
writeFileSync(join(out, 'look.json'), JSON.stringify(look));
console.log(`look: ${jobs.length} textures, ${Object.keys(catalogue).length} items, ${Object.keys(weapons).length} weapons, ${Object.keys(wear).length} things to wear`);
process.exit(0);
