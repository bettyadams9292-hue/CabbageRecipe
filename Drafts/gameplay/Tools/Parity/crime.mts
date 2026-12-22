/**
 * Crime parity, web game side: the police rules' pure parts (progress/cops.ts, policeForce.ts, world/Mugging.ts) over a
 * grid of inputs, one line each. Scripts/Game/Crime/CrimeChecks.cs prints the same lines from the C# port.
 *   cd <street-fight-uk> && npx tsx <HardGraft>/Tools/Parity/crime.mts . > expected.txt
 */
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';
const root = process.argv[2] ?? '.';
const mod = (p: string) => import(pathToFileURL(resolve(root, 'src', p)).href);
const cops = await mod('progress/cops.ts');
const force = await mod('progress/policeForce.ts');
const mug = await mod('world/Mugging.ts');
const { ARCHETYPES } = await mod('ai/archetypes.ts');
const { Stats } = await mod('stats/Stats.ts');
const out: string[] = [];
const f4 = (n: number) => n.toFixed(4);
const put = (k: string, v: string) => out.push(`${k}=${v}`);
const districts = ['Home Estate', 'High Street', 'Back Alleys', 'City Centre', 'Hollins', 'Canal Docks', 'Ashcombe Park', 'Neon Mile'];
for (const d of districts) {
  put(`bent ${d}`, f4(cops.bentChance(d)));
  put(`roster ${d}`, cops.roster(d).map((c: any) => `${c.name}:${c.bent}`).join(','));
  put(`copFor ${d}`, [-1, 0, 5, 13].map((n) => cops.copFor(d, n).name).join(','));
}
for (const h of [0, 10, 24, 25, 49, 50, 74, 75, 99, 100]) for (const o of [1, 2, 3, 5]) put(`bung ${h} ${o}`, String(cops.bungPrice(h, o)));
for (let t = 0; t < 30; t += 3) for (const a of [0, 1, 4]) put(`sarge ${t} ${a}`, `${cops.sargeOnDuty(t, a, false)}|${cops.sargeOnDuty(t, a, true)}`);
for (const b of [0, 37, 100, 355, 1200]) put(`prices ${b}`, [cops.paperworkPrice(b), cops.coolPrice(Math.floor(b / 10)), cops.gearBackPrice(b), cops.owedFor(b)].join('|'));
for (const h of [0, 24, 25, 60, 75, 100]) for (const m of [false, true]) put(`force ${h} ${m}`, `${force.heatStep(h, m)}|${force.officerCount(h, m)}`);
for (const lv of [1, 4, 9]) for (const h of [0, 50, 100]) for (const m of [false, true]) {
  const you = new Stats({ strength: 4 + lv, speed: 6, endurance: 5 + lv / 2, agility: 7, defence: 3 + lv, technique: 8 }, lv);
  you.addModifier({ id: 'x', source: 'gear', stat: 'damageMult', mul: 1.1 + lv / 50 });
  you.addModifier({ id: 'y', source: 'gear', stat: 'damageTakenMult', mul: 0.9 });
  const c = force.scaledOfficer(ARCHETYPES.police, h, you, m);
  put(`officer ${lv} ${h} ${m}`, [c.attributes.strength, c.attributes.speed, c.attributes.endurance, c.attributes.agility, c.attributes.defence, c.attributes.technique, c.level, c.reactionFrames, f4(c.blockChance), f4(c.parryChance), f4(c.aggression), f4(c.grabChance), c.comboLength].join('|')
    + '|' + force.officerMods(h, you, m).map((x: any) => `${x.id}:${f4(x.mul)}`).join(','));
}
put('refuse', [force.manhuntRefusal(false, 'ride'), force.manhuntRefusal(true, 'ride'), force.manhuntRefusal(true, 'rest')].join('|'));
for (const w of [0, 1, 3]) for (const s of [0, 40, 100]) for (const p of [0, 30, 100]) put(`call ${w} ${s} ${p}`, f4(mug.policeCallChance(w, s, p)));
for (const s of [0, 50, 100, 200]) put(`hero ${s}`, f4(mug.heroChance(s)));
for (const t of ['nervy', 'nosy', 'steady']) for (const m of [false, true]) for (const v of [0, 300, 2000]) for (const l of [1, 5, 15]) put(`resist ${t} ${m} ${v} ${l}`, f4(mug.mugResistChance(t, m, v, l)));
let seed = 99;
const rng = () => { seed = (Math.imul(seed, 1103515245) + 12345) >>> 0; return seed / 4294967296; };
for (const streak of [0, 1, 3]) for (let i = 0; i < 8; i++) { const h = mug.mugHaul(rng, { accessories: [] }, streak); put(`haul ${streak} ${i}`, `${h.cash}|${h.items.join(',')}`); }
console.log(out.join('\n'));
