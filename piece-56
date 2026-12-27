/**
 * Measures how sensibly pedestrians move, so changes to their brains can be
 * compared by number: time spent stalled, pointless about-turns, and people
 * walking through each other.   tsx tools/npc_metrics.ts
 */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { World } from '../src/world/World';
import { emptyCommand } from '../src/input/Commands';
import { LEVELS } from '../src/world/levels';

export interface NpcMetrics {
  civMinutes: number;
  /** Seconds per pedestrian-minute spent meaning to walk but going nowhere. */
  stallPerMin: number;
  /** About-turns per pedestrian-minute. */
  turnsPerMin: number;
  /** Seconds per pedestrian-minute spent overlapping someone (closer than 0.3 m). */
  overlapPerMin: number;
  /** Metres walked per pedestrian-minute. */
  metresPerMin: number;
  /** Brushes per pedestrian-minute: two walkers closer than 0.5 m (people at the same chat or group aside). */
  bumpsPerMin: number;
  /** Seconds per pedestrian-minute pressed against scenery (within 0.18 m of something solid). */
  sceneryPerMin: number;
  /** Times per pedestrian-minute a walker comes to a dead stop (not at a hotspot). */
  stopsPerMin: number;
  /** Weaving: sideways direction reversed within a second of the last sideways step, per pedestrian-minute. */
  weavesPerMin: number;
  /** How different walkers' paces are: the spread (standard deviation, m/s) of average walking speed. */
  paceSpread: number;
}

export function measure(areas: readonly string[], seeds: readonly number[], seconds = 60): NpcMetrics {
  let civFrames = 0;
  let stall = 0;
  let turns = 0;
  let overlap = 0;
  let metres = 0;
  let bumps = 0;
  let scenery = 0;
  let stops = 0;
  let weaves = 0;
  const paces: number[] = [];
  for (const area of areas) {
    for (const seed of seeds) {
      const c = createCharacter({ name: 'T', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() });
      const p = new Progress(newSave(c));
      const lvl = (LEVELS as Record<string, (typeof LEVELS)[keyof typeof LEVELS]>)[area];
      const b = lvl.bounds;
      const w = new World(lvl, p, { entry: lvl.entries[0].id, at: { x: (b.minX + b.maxX) / 2, z: b.maxZ - 0.3 }, seed, keepCleared: (lvl.encounters ?? []).map((e) => e.id) });
      const hist = new Map<number, { x: number[]; dir: number; lastX: number; moving: boolean; zs: number; zsAt: number; dist: number; frames: number }>();
      const touching = new Set<string>();
      for (let i = 0; i < seconds * 60; i++) {
        w.step(emptyCommand());
        const list = w.civilians;
        for (const { f, brain } of list) {
          civFrames++;
          let h = hist.get(f.id);
          if (!h) hist.set(f.id, (h = { x: [], dir: brain.dir, lastX: f.pos.x, moving: false, zs: 0, zsAt: -999, dist: 0, frames: 0 }));
          metres += Math.abs(f.pos.x - h.lastX);
          const walkingNow = brain.activity === 'walk' && !brain.standAt;
          const speed = Math.hypot(f.vel.x, f.vel.z);
          if (walkingNow) {
            h.dist += speed / 60;
            h.frames++;
            if (h.moving && speed < 0.08) stops++;
            h.moving = speed > 0.25 ? true : speed < 0.08 ? false : h.moving;
            const zs = Math.abs(f.vel.z) > 0.15 ? Math.sign(f.vel.z) : 0;
            if (zs && h.zs && zs !== h.zs && i - h.zsAt < 60) weaves++;
            if (zs) (h.zs = zs), (h.zsAt = i);
            if (w.arena.blocked(f.pos.x, f.pos.z, 0.18)) scenery++;
          } else h.moving = false;
          h.lastX = f.pos.x;
          if (brain.dir !== h.dir) {
            turns++;
            h.dir = brain.dir;
          }
          h.x.push(f.pos.x);
          if (h.x.length > 90) h.x.shift();
          const walking = brain.activity === 'walk' && !brain.standAt;
          if (walking && h.x.length === 90 && Math.abs(h.x[89] - h.x[0]) < 0.15) stall++;
        }
        for (let a = 0; a < list.length; a++) for (let d = a + 1; d < list.length; d++) {
          const A = list[a].f.pos;
          const B = list[d].f.pos;
          const dd = Math.hypot(A.x - B.x, A.z - B.z);
          if (dd < 0.3) overlap += 2;
          const key = `${list[a].f.id}:${list[d].f.id}`;
          const together = list[a].brain.spot && list[a].brain.spot === list[d].brain.spot;
          if (dd < 0.5 && !together) {
            if (!touching.has(key)) (bumps += 2), touching.add(key);
          } else if (dd > 0.7) touching.delete(key);
        }
      }
      for (const h of hist.values()) if (h.frames > 600) paces.push(h.dist / (h.frames / 60));
    }
  }
  const mins = civFrames / 3600;
  const mean = paces.reduce((a, b) => a + b, 0) / Math.max(1, paces.length);
  const spread = Math.sqrt(paces.reduce((a, b) => a + (b - mean) ** 2, 0) / Math.max(1, paces.length));
  return {
    civMinutes: mins, stallPerMin: stall / 60 / mins, turnsPerMin: turns / mins, overlapPerMin: overlap / 60 / mins, metresPerMin: metres / mins,
    bumpsPerMin: bumps / mins, sceneryPerMin: scenery / 60 / mins, stopsPerMin: stops / mins, weavesPerMin: weaves / mins, paceSpread: spread,
  };
}

if (process.argv[1]?.endsWith('npc_metrics.ts')) {
  const m = measure(['high_street', 'city', 'market', 'estate', 'mall'], [1, 2, 3, 4]);
  console.log(Object.entries(m).map(([k, v]) => `${k}=${v.toFixed(2)}`).join('  '));
}
