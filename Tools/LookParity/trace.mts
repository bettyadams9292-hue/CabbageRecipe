/** The web game's side of the look check: people by every rule, each with the arrays computeHuman makes. See run.sh. */
import { readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
const src = resolve(process.argv[2]), out = resolve(process.argv[3]);
const mod = (p: string) => import(pathToFileURL(join(src, 'src', p)).href);
const H = join(src, 'public/models/human');
const { BodyData } = await mod('characters/human/body.ts');
const { ProxyData } = await mod('characters/human/proxy.ts');
const { computeHuman } = await mod('characters/human/compute.ts');
const { appearanceToHuman } = await mod('characters/human/fromAppearance.ts');
const A = await mod('character/Appearance.ts');
const { npc, DISTRICT_LOOKS } = await mod('characters/npcs.ts');
const { ARCHETYPES, archetypeAppearance } = await mod('ai/archetypes.ts');
const { BOSSES } = await mod('ai/bosses.ts');
const { COMPANION_LIST, companionLook } = await mod('companions/companions.ts');
const { Rng } = await mod('core/Rng.ts');
const { Progress } = await mod('progress/Progress.ts');
const { ITEMS } = await mod('items/items.ts');
const ab = (f: string) => { const b = readFileSync(f); return b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength) as ArrayBuffer; };
const js = (f: string) => JSON.parse(readFileSync(f, 'utf8'));
const body = new BodyData(js(join(H, 'body.json')), ab(join(H, 'body.bin')));
const lite = body.withIndex(new Uint32Array(new Uint16Array(ab(join(H, 'body_lod.bin')))));
const cat = js(join(H, 'proxies/catalogue.json')), skins = js(join(H, 'skins.json'));
const px = new Map<string, unknown>();
const proxy = (id: string) => { if (!px.has(id)) px.set(id, cat[id] ? new ProxyData(id, cat[id], ab(join(H, `proxies/${id}.bin`))) : undefined); return px.get(id); };

const cases: { how: unknown[]; a: any; lite?: boolean }[] = [];
for (const d of [...Object.keys(DISTRICT_LOOKS), 'nowhere']) for (let i = 0; i < 28; i++) cases.push({ how: ['passer', d, i], a: npc(d, i).appearance, lite: true });
let n = 1;
for (const id of Object.keys(ARCHETYPES)) for (let k = 0; k < 4; k++) { const seed = (n++) * 7919 + 6; cases.push({ how: ['archetype', id, seed], a: archetypeAppearance(ARCHETYPES[id], seed) }); }
for (const [id, b] of Object.entries(BOSSES) as [string, any][]) cases.push({ how: ['boss', id], a: { ...A.sparringPartnerAppearance(), accessories: [], ...b.appearance } });
for (const c of COMPANION_LIST) cases.push({ how: ['companion', c.id], a: companionLook(c) });
for (let i = 1; i <= 60; i++) { const r = new Rng(i * 101); cases.push({ how: ['random', i * 101], a: A.randomAppearance(() => r.next()) }); }
// Dressed: every item with a wear slot, on one after another, as Progress.appearance() dresses you.
const fake = { save: { character: { appearance: A.defaultAppearance('male') }, worn: {} as any } };
for (const [id, d] of Object.entries(ITEMS) as [string, any][]) {
  if (!d.wear) continue;
  fake.save.worn[d.wear.slot] = { id, qty: 1, uid: id };
  cases.push({ how: ['dressed', JSON.stringify(fake.save.worn)], a: Progress.prototype.appearance.call(fake) });
}
// Meshes for some of each (they're big): the rest check the look and the spec only.
const count: Record<string, number> = {};
const chunks: Buffer[] = [];
const lines: string[] = [];
let at = 0;
for (const c of cases) {
  const spec: any = { ...appearanceToHuman(c.a, skins, !c.lite), lite: !!c.lite };
  const kind = String(c.how[0]);
  count[kind] = (count[kind] ?? 0) + 1;
  const every = kind === 'passer' ? 9 : kind === 'dressed' ? 12 : kind === 'random' ? 1 : kind === 'archetype' ? 4 : 1;
  const row: any = { how: c.how, a: c.a, spec };
  if (count[kind] % every === 0) {
    const h = computeHuman(spec, { body, lite, proxy });
    row.height = h.height;
    row.placed = h.placed.map((b: any) => [...b.head]);
    row.parts = h.parts.map((p: any) => {
      const q: any = { name: p.name, kind: p.kind, at };
      for (const [k, v] of Object.entries({ ...p.attrs, index: p.index }) as [string, any][]) {
        if (!v) continue;
        const f = Float32Array.from(v);
        chunks.push(Buffer.from(f.buffer)); q[k] = [at, f.length]; at += f.length;
      }
      return q;
    });
  }
  lines.push(JSON.stringify(row));
}
writeFileSync(join(out, 'looks.jsonl'), lines.join('\n'));
writeFileSync(join(out, 'looks.bin'), Buffer.concat(chunks));
console.log(`${cases.length} looks, ${lines.filter((l) => l.includes('"parts"')).length} built, ${(at * 4 / 1e6).toFixed(0)} MB`);
process.exit(0);
