/**
 * The web game's people, as data, for Assets/HardGraft/Resources/Data/people.json: every constant the ported people
 * systems read (who's on the street and what they say, crowd sizes, opening hours, jobs and contacts, shifts, crew,
 * events, rumours, reputation), taken from the modules themselves, never retyped.
 *
 * Run from the web repo: npx tsx <unity project>/Tools/Export/exportPeople.mts
 */
import { writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const web = process.cwd();
const mod = (p: string) => import(pathToFileURL(resolve(web, 'src', p)).href) as Promise<Record<string, unknown>>;

/** What JSON can hold: sets become lists, maps objects, functions go. */
function plain(v: unknown): unknown {
  if (v instanceof Set) return [...v].map(plain);
  if (v instanceof Map) return Object.fromEntries([...v].map(([k, x]) => [String(k), plain(x)]));
  if (typeof v === 'number') return Number.isFinite(v) ? v : null;
  if (Array.isArray(v)) return v.map(plain);
  if (v && typeof v === 'object') return Object.fromEntries(Object.entries(v).filter(([, x]) => typeof x !== 'function').map(([k, x]) => [k, plain(x)]));
  return v;
}

const FILES = [
  'world/streetFolk.ts', 'world/civilians.ts', 'world/Mugging.ts', 'world/events.ts', 'world/rumours.ts',
  'jobs/contacts.ts', 'jobs/jobs.ts', 'jobs/save.ts', 'activities/shifts.ts',
  'companions/companions.ts', 'companions/personality.ts', 'companions/brain.ts',
  'progress/reputation.ts', 'progress/heat.ts',
];
const out: Record<string, Record<string, unknown>> = {};
for (const f of FILES) {
  const m = await mod(f);
  const o: Record<string, unknown> = {};
  for (const [k, v] of Object.entries(m)) if (typeof v !== 'function') o[k] = plain(v);
  out[f.replace(/^.*\/|\.ts$/g, '')] = o;
}
const { GRUNT_NAMES } = await mod('ai/archetypes.ts');
const { ROUGH_DISTRICTS } = await mod('progress/cops.ts');
const { LEVELS } = (await mod('world/levels.ts')) as { LEVELS: Record<string, never> };
const { kerbFor } = (await mod('city/street.ts')) as unknown as { kerbFor: (l: never) => number | null };
out.misc = { GRUNT_NAMES: plain(GRUNT_NAMES), ROUGH_DISTRICTS: plain(ROUGH_DISTRICTS), KERB: Object.fromEntries(Object.entries(LEVELS).map(([id, l]) => [id, kerbFor(l)])) };

const to = resolve(dirname(fileURLToPath(import.meta.url)), '../../Assets/HardGraft/Resources/Data/people.json');
writeFileSync(to, JSON.stringify(out, null, 1));
for (const [k, o] of Object.entries(out)) console.log(k, Object.entries(o).map(([n, v]) => `${n}(${JSON.stringify(v)?.length})`).join(' '));
