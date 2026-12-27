import { CivilianBrain } from './src/world/civilians';
import { Simulation } from './src/core/Simulation';
import { Arena } from './src/world/Arena';
import { Fighter } from './src/fighter/Fighter';
import { defaultAttributes } from './src/stats/Stats';
import { getStyle } from './src/data/styles';
import { Rng } from './src/core/Rng';
const BOUNDS = { minX: -20, maxX: 20, minZ: -2, maxZ: 2 };
const arena = new Arena(BOUNDS, 'test', [{ minX: -0.8, maxX: 0.8, minZ: -2, maxZ: 0.2 }]); const sim = new Simulation(arena, 1);
function walker(x: number, z: number, dir: 1|-1, seed: number, pace = 0.55) {
  const f = new Fighter({ id: seed, name: 'w', team: 'neutral', attributes: defaultAttributes(4), style: getStyle('street'), x, z });
  f.stats.addModifier({ id: 'stroll', source: 'civilian', stat: 'moveSpeedMult', mul: pace }); sim.add(f);
  const brain = new CivilianBrain(f, arena, new Rng(seed), [z], 'walk', () => sim.fighters);
  brain.dir = dir; brain.laneZ = z; return { f, brain };
}
const slow = walker(0, 0.75, 1, 11), quick = walker(-4, 0.75, 1, 12);
{ const b: any = quick.brain; console.log('freeSide', b.freeSide(slow.f, 1), b.freeSide(slow.f, -1), 'space', b.space, 'zMax', b.zMax); }
for (let i = 0; i < 2; i++) { const cmds = new Map(); for (const w of [quick]) { const b: any = w.brain; const of = b.freeSide.bind(b); b.freeSide = (o: any, p: any) => { const r = of(o, p); console.log('fs', o.id, p, r); return r; }; const oc = b.clearLane.bind(b); b.clearLane = (o: any) => { const r = oc(o); console.log('cl', r); return r; }; cmds.set(w.f.id, w.brain.think(sim.frame)); console.log('after think pass', JSON.stringify(b.pass), 'threat', JSON.stringify(b.threat() && b.threat().o.id)); } sim.step(cmds as any); slow.f.pos.x = 0; slow.f.pos.z = 0.75; if (i % 15 === 0) { const b: any = quick.brain; console.log(i, quick.f.pos.x.toFixed(2), quick.f.pos.z.toFixed(2), quick.f.vel.z.toFixed(2), 'pass', b.pass?.z?.toFixed(2) ?? '-', 'det', JSON.stringify(b.detour), 'dir', b.dir, 'wait', b.waitUntil, 'blk', b.blockedFrames, 'lane', b.laneZ.toFixed(2), 'slow', slow.f.pos.x.toFixed(2), slow.f.pos.z.toFixed(2)); } }
