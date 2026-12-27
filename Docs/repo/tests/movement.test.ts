/** How you move: walk and jog in step and blended, turns on a spring, a little weight getting about. */
import { readFileSync } from 'node:fs';
import { gaitPhase, registerMocap } from '../src/render/anim/araPose';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { emptyCommand } from '../src/input/Commands';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }

console.log('Movement');
test('walk and run cycles are matched by the legs, so they can be blended in step', () => {
  registerMocap(JSON.parse(readFileSync('public/anim/ara_mocap.json', 'utf8')));
  for (const id of ['walk', 'walk_slouch', 'run']) {
    const g = gaitPhase(id);
    assert(g >= 0 && g < 1, `${id}: ${g}`);
  }
  // The walk and the run differ by a little: playing them from the same raw time would put the legs out of step.
  assert(Math.abs(gaitPhase('walk') - gaitPhase('run')) > 0.03, 'walk and run need lining up');
});
test('getting about has a touch more weight than a fight, and you still reach walking pace in a quarter of a second', () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  const street = LEVELS.high_street;
  const w = new World(street, p, { entry: street.entries[0].id, seed: 2, civilians: false });
  const cmd = { ...emptyCommand(), moveX: 1 };
  const speeds: number[] = [];
  for (let i = 0; i < 20; i++) {
    w.step(cmd);
    speeds.push(w.player.vel.x);
  }
  assert(speeds[0] > 0 && speeds[0] < speeds[4], `builds up: ${speeds.slice(0, 5).map((s) => s.toFixed(2))}`);
  const top = speeds[speeds.length - 1];
  assert(top > 2, `walking pace ${top}`);
  assert(speeds[14] >= top - 0.01, 'there within a quarter of a second');
  assert(speeds[3] < top * 0.9, 'not instant');
});
test('wired in: the stroll blends walk and jog, the body turns on a spring', () => {
  const a = readFileSync('src/render/anim/animator.ts', 'utf8');
  assert(a.includes('gaitPhase(id)') && a.includes('lerpPose(walk, run, this.runW)'), 'walk and jog blended in step');
  assert(a.includes('private turnTo('), 'spring turn');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
