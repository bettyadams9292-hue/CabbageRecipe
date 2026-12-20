/**
 * Exports Hard Graft's combat data from the TypeScript game into JSON for the Unity port, so every
 * move, weapon, archetype and boss keeps exactly the numbers the web game uses.
 *
 * Run from the web game's folder (it needs that folder's node_modules for tsx):
 *   cd <street-fight-uk>
 *   npx tsx <HardGraft>/Tools/Export/exportCombatData.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 *
 * Re-run whenever the web game's styles, weapons, archetypes or bosses change.
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportCombatData.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

/** JSON with functions and undefined dropped, and Sets turned into arrays. */
function clean(v: unknown): unknown {
  return JSON.parse(
    JSON.stringify(v, (_k, x) => {
      if (typeof x === 'function') return undefined;
      if (x instanceof Set) return [...x];
      return x;
    }),
  );
}

const { STYLES } = await mod('data/styles/index.ts');
const { WEAPONS } = await mod('combat/Weapons.ts');
const { ARCHETYPES } = await mod('ai/archetypes.ts');
const { BOSSES } = await mod('ai/bosses.ts');
const constants = await mod('core/constants.ts');

mkdirSync(outDir, { recursive: true });
const write = (name: string, data: unknown) => {
  writeFileSync(join(outDir, name), JSON.stringify(clean(data), null, 1));
  console.log(`wrote ${name}`);
};
write('styles.json', STYLES);
write('weapons.json', WEAPONS);
write('archetypes.json', ARCHETYPES);
write('bosses.json', BOSSES);
write('constants.json', constants);
