// The web game's CivilianBrain on a stub street, traced: people.jsonl for Check.cs. npx tsx trace.mts <web repo> <out>
import { writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';
const [web, out] = process.argv.slice(2);
const at = (p: string) => import(pathToFileURL(join(web, 'src', p)).href);
const { CivilianBrain } = await at('world/civilians.ts');
const { Rng } = await at('core/Rng.ts');
const { folkKind } = await at('world/streetFolk.ts');
const { hash01 } = await at('realty/catalogue.ts');
const DT = 1 / 60;
const approach = (v: number, to: number, s: number) => (Math.abs(to - v) <= s ? to : v + Math.sign(to - v) * s);
const posts = [[6, -0.2, 0.2], [14, 0.2, 0.3], [22, -0.6, 0.4], [30, 0, 0.25]];
const b = { minX: 0, maxX: 40, minZ: -1.2, maxZ: 3 };
const arena = { bounds: b, blocked: (x: number, z: number, r: number) => posts.some(([px, pz, pr]) => Math.hypot(x - px, z - pz) < pr + r) };
const lines: string[] = [];
for (let seed = 1; seed <= 6; seed++) {
  const people: any[] = [], brains: any[] = [];
  const bench = { kind: 'sit', x: 18, z: -0.9, facing: 1, slots: 1, taken: 0 }, chat = { kind: 'chat', x: 26, z: -0.7, slots: 2, taken: 0 };
  for (let i = 0; i < 12; i++) {
    const mods = new Map<string, number>();
    const f: any = { id: 100 + i, pos: { x: 2 + i * 3, y: 0, z: -0.8 + (i % 4) * 0.4 }, vel: { x: 0, y: 0, z: 0 }, facing: 1, isKO: false, ghost: false, stats: { addModifier: (m: any) => mods.set(m.id, m.mul), removeModifier: (id: string) => mods.delete(id), hasModifier: (id: string) => mods.has(id) }, mods, stroll: 0.5 + (i % 5) * 0.06 };
    people.push(f);
    brains.push(new CivilianBrain(f, arena, new Rng(seed * 1000 + i), [-0.7, -0.2, 0.3], 'walk', () => people, 0.55));
  }
  brains[1].claim(bench, 0, 0); brains[2].claim(chat, 0, 0); brains[3].claim(chat, 1, 0);
  brains[5].follow = brains[4]; brains[5].followSide = 1; brains[5].friend = people[4]; brains[4].friend = people[5];
  for (let frame = 1; frame <= 3600; frame++) {
    if (frame === 900) for (const br of brains) br.react(20, frame);
    if (frame === 1000) for (const br of brains) br.clearOf(19, 23, frame);
    if (frame > 1200) for (const br of brains) br.calm(frame);
    if (frame === 2000) brains[7].bolt(people[7].pos.x + 1, frame);
    if (frame === 2700) brains[8].goal = { x: people[8].pos.x + brains[8].dir * 4, z: -0.95 };
    const cmds = brains.map((br) => br.think(frame));
    people.forEach((f, i) => {
      let hurry = 1; for (const m of f.mods.values()) hurry *= m;
      const wx = cmds[i].moveX * 2.6 * 1.04 * f.stroll * hurry, wz = cmds[i].moveZ * 2.0 * 1.08 * f.stroll * hurry;
      f.vel.x = approach(f.vel.x, wx, (Math.abs(wx) > Math.abs(f.vel.x) || wx * f.vel.x < 0 ? 28 : 36) * DT);
      f.vel.z = approach(f.vel.z, wz, (Math.abs(wz) > Math.abs(f.vel.z) || wz * f.vel.z < 0 ? 28 : 36) * DT);
      f.pos.x = Math.max(b.minX, Math.min(b.maxX, f.pos.x + f.vel.x * DT));
      f.pos.z = Math.max(b.minZ, Math.min(b.maxZ, f.pos.z + f.vel.z * DT));
      if ((f.pos.x <= b.minX && brains[i].dir < 0) || (f.pos.x >= b.maxX && brains[i].dir > 0)) brains[i].dir *= -1;
    });
    if (frame % 20 === 0) lines.push(JSON.stringify({ seed, frame, p: people.map((f, i) => [f.pos.x, f.pos.z, brains[i].dir, brains[i].activity, brains[i].temper, brains[i].pose ?? '']) }));
  }
}
const kinds: any[] = [];
for (const d of ['High Street', 'Home Estate', 'Docks', 'City Centre', 'Nightlife', 'Market', 'Tanner Road Estate', 'Riverside'])
  for (let i = 0; i < 200; i++) { const r = hash01('folk:' + i * 977); kinds.push([d, 'folk:' + i * 977, r, folkKind(d, r)]); }
lines.push(JSON.stringify({ kinds }));
writeFileSync(join(out, 'people.jsonl'), lines.join('\n'));
console.log(lines.length + ' lines');
