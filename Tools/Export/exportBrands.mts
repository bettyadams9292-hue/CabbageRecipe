/**
 * Exports the high street's brand book (city/brands.ts) as the game resolves it for every named frontage, so the
 * Unity street builder (Scripts/Game/Streets) letters each fascia exactly as the web game does: for each label on
 * any street (and the far sides' high-street chains and WEATHERSPOONS, exporter.js farSideOf), the brand the game
 * would use (brandFor(label, interiorFor(kind, label), colour)) and the sign's text (brandName), plus each interior
 * kind's own look for anything not listed.
 *
 * Run from the web game's folder:
 *   npx tsx <HardGraft>/Tools/Export/exportBrands.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportBrands.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
/** The 3D game's last boss is Micky W, not Victor Hale: his names are all in Resources/Data/micky.json. */
const MICKY = JSON.parse(readFileSync(new URL('../../Assets/HardGraft/Resources/Data/micky.json', import.meta.url), 'utf8')) as { name: string; house: string; firm: string };
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

const { LEVELS } = await mod('world/levels.ts');
const { brandFor, brandName, ownBrand } = await mod('city/brands.ts');
const { interiorFor } = await mod('city/street.ts');

/** The far sides' chains (Tools/Bridge/exporter.js CHAINS). */
const CHAINS = ['LADSBROKE', 'POUNDTOWN', 'BOOZE BROTHERS', 'PUFF & CONNECT', 'ABRA KEBABRA', 'DONER DYNASTY', 'THE CODFATHER', 'CLUCKIN’ HELL', 'THE MUNCH BOX', 'NAILED IT', 'PEAKY BARBERS', 'CASH DEGENERATOR', 'DEBT365', 'PRIMEARK', 'CARPETWRONG', 'CURRUPTYS', 'WRONGMOVE', 'JD STREETS'];
const KINDS = ['pub', 'club', 'takeaway', 'cafe', 'bookies', 'gadgets', 'clothes', 'furniture', 'pawn', 'jeweller', 'casino', 'office', 'gym', 'offlicence', 'bikes', 'cars', 'plants', 'salon', 'general'];

const entry = (label: string, facadeKind: string, colour?: string) => {
  const kind = interiorFor(facadeKind, label);
  const b = brandFor(label, kind, ownBrand(label) ? undefined : colour);
  return { label, text: brandName(label), interior: kind, own: !!ownBrand(label), ...b };
};

const byLabel: Record<string, unknown> = {};
for (const lv of Object.values(LEVELS) as { facades?: { kind: string; label?: string; colour?: string }[] }[]) {
  for (const f of lv.facades ?? []) {
    if (!f.label || f.label === 'back') continue;
    const key = `${f.kind}|${f.label}`;
    if (!byLabel[key]) byLabel[key] = entry(f.label, f.kind, f.colour);
  }
}
for (const c of CHAINS) byLabel[`shop|${c}`] = entry(c, 'shop');
byLabel['pub|WEATHERSPOONS'] = entry('WEATHERSPOONS', 'pub');

const kinds: Record<string, unknown> = {};
for (const k of KINDS) kinds[k] = { ...brandFor('', k), interior: k };

mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, 'brands.json'), JSON.stringify({ byLabel, kinds, chains: CHAINS }, null, 1).replaceAll('HALE HOLDINGS', MICKY.firm));
console.log(`brands.json: ${Object.keys(byLabel).length} labels`);
