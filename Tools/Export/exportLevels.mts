/**
 * Exports every area the web game defines (world/levels.ts LEVELS: the long street's districts, the side streets,
 * the other towns, and every interior), as the game itself holds them, for the Unity port to build and run them
 * from: facades, props, exits and doors, entries, encounters, pickups, containers, breakables, stations, NPCs,
 * lights. Also each outdoor district's street profile (city/street.ts DISTRICTS: ground, tints, lamp, trees, back
 * lane) and the size of every prop kind (world/LevelTypes.ts PROP_SIZE), so what is drawn is what collides, as in
 * the game.
 *
 * Run from the web game's folder:
 *   npx tsx <HardGraft>/Tools/Export/exportLevels.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportLevels.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

const { LEVELS } = await mod('world/levels.ts');
const { STRIP, SEAM_LOCKS } = await mod('world/strip.ts');
const { SIDE_STREETS } = await mod('world/sideStreets.ts');
const { DISTRICTS, KERB_Z, LAMP_Z, STREET_EXTENT } = await mod('city/street.ts');
const { PROP_SIZE } = await mod('world/LevelTypes.ts');

/** JSON with functions and undefined dropped, Sets and Maps as plain values, cycles cut. */
function clean(v: unknown): unknown {
  const seen = new WeakSet();
  return JSON.parse(JSON.stringify(v, (_k, x) => {
    if (typeof x === 'function') return undefined;
    if (x instanceof Set) return [...x];
    if (x instanceof Map) return Object.fromEntries(x);
    if (x && typeof x === 'object') { if (seen.has(x)) return undefined; seen.add(x); }
    return x;
  }));
}

const levels = clean(LEVELS) as Record<string, unknown>;
const out = {
  strip: [...STRIP],
  seamLocks: clean(SEAM_LOCKS),
  sideStreets: clean(Object.fromEntries(Object.entries(SIDE_STREETS).map(([id, s]) => [id, { kind: (s as { kind: string }).kind, left: (s as { left: unknown }).left, right: (s as { right: unknown }).right }]))),
  districts: clean(DISTRICTS),
  street: { kerbZ: KERB_Z, lampZ: LAMP_Z, extent: STREET_EXTENT },
  propSize: clean(PROP_SIZE),
  levels,
};
mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, 'levels.json'), JSON.stringify(out));
const ids = Object.keys(levels);
console.log(`levels.json: ${ids.length} areas (${out.strip.length} on the long street, ${Object.keys(out.sideStreets).length} side streets), ${Object.keys(out.districts as object).length} street profiles`);
