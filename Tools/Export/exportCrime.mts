/**
 * Exports the web game's police and crime tables and numbers for the Unity port (Scripts/Game/Crime): every constant
 * the rules modules export (progress/heat.ts, cops.ts, policeForce.ts, record.ts, world/custody.ts, Bail.ts,
 * robbery.ts, Mugging.ts), the officers' surnames (read out of cops.ts, where they're private), what can be grabbed
 * in each shop, the holding cell, and the crew's nicknames.
 *
 * Run from the web game's folder:
 *   npx tsx <HardGraft>/Tools/Export/exportCrime.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportCrime.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

const out: Record<string, unknown> = {};
for (const f of ['progress/heat.ts', 'progress/cops.ts', 'progress/policeForce.ts', 'progress/record.ts', 'world/custody.ts', 'world/Bail.ts', 'world/robbery.ts', 'world/Mugging.ts']) {
  const m = await mod(f);
  for (const [k, v] of Object.entries(m)) {
    if (typeof v === 'function' || v === undefined) continue;
    out[k] = v instanceof Set ? [...v] : v;
  }
}
out.MUG_MEMORY = (await mod('progress/Progress.ts')).MUG_MEMORY;
const surnames = readFileSync(resolve(srcRoot, 'src/progress/cops.ts'), 'utf8').match(/const SURNAMES = \[([\s\S]*?)\];/)!;
out.SURNAMES = [...surnames[1].matchAll(/'([^']+)'/g)].map((m) => m[1]);
out.CELL = (await mod('world/interiors.ts')).CELL;
const { COMPANIONS } = await mod('companions/companions.ts');
out.CREW = Object.fromEntries(Object.entries(COMPANIONS as Record<string, { nickname: string }>).map(([k, c]) => [k, c.nickname]));

mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, 'crime.json'), JSON.stringify(out, null, 1));
console.log(`crime.json: ${Object.keys(out).length} entries: ${Object.keys(out).join(' ')}`);
