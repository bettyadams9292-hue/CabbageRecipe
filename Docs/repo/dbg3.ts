import { CivilianBrain } from './src/world/civilians';
import { Simulation } from './src/core/Simulation';
import { Arena } from './src/world/Arena';
import { Fighter } from './src/fighter/Fighter';
import { defaultAttributes } from './src/stats/Stats';
import { getStyle } from './src/data/styles';
import { Rng } from './src/core/Rng';
const BOUNDS = { minX: -20, maxX: 20, minZ: -2, maxZ: 2 };
const arena = new Arena(BOUNDS, 'test', []); const sim = new Simulation(arena, 1);
function walker(x: number, z: number, dir: 1|-1, seed: number, pace = 0.55) {
  const f = new Fighter({ id: seed, name: 'w', team: 'neutral', attributes: defaultAttributes(4), style: getStyle('street'), x, z });
  f.stats.addModifier({ id: 'stroll', source: 'civilian', stat: 'moveSpeedMult', mul: pace }); sim.add(f);
  const brain = new CivilianBrain(f, arena, new Rng(seed), [z], 'walk', () => sim.fighters);
  brain.dir = dir; brain.laneZ = z; return { f, brain };
}
const slow = walker(0, 0, 1, 3, 0.35), quick = walker(-3, 0, 1, 4, 0.75);
for (let i = 0; i < 60*16; i++) { const cmds = new Map(); for (const w of [slow, quick]) cmds.set(w.f.id, w.brain.think(sim.frame)); sim.step(cmds as any); if (i % 15 === 0) { const b: any = quick.brain; console.log(i, quick.f.pos.x.toFixed(2), quick.f.pos.z.toFixed(2), quick.f.vel.z.toFixed(2), 'pass', b.pass?.z?.toFixed(2) ?? '-', 'lane', b.laneZ.toFixed(2), 'slow', slow.f.pos.x.toFixed(2), slow.f.pos.z.toFixed(2)); } }
