/** Your crew mate and you are both solid in a fight: he never stands inside you, and he comes at the man from his own lane. */
import { emptyCommand } from '../src/input/Commands';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { COMPANIONS, hireCompanion } from '../src/companions/companions';
import { newSave, Progress } from '../src/progress/Progress';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';

let passed = 0, failed = 0;
function test(name: string, fn: () => void) {
  try { fn(); console.log(`  ok   ${name}`); passed++; } catch (e) { console.log(`  FAIL ${name}\n       ${(e as Error).message}`); failed++; }
}
function assert(c: unknown, m: string) { if (!c) throw new Error(m); }

test('in a fight your crew mate keeps out of your body, whichever way you push', () => {
  for (const id of ['tank', 'mia', 'jonno']) {
    for (const seed of [1, 2, 3]) {
      const p = new Progress(newSave(createCharacter({ name: 'Tester', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
      hireCompanion(p, id);
      const lvl = LEVELS.residential;
      const enc = lvl.encounters.find((e) => !e.optional)!;
      const w = new World(lvl, p, { entry: lvl.entries[0].id, at: { x: enc.triggerX - 1.5, z: 0 }, seed, companions: [COMPANIONS[id]], civilians: false });
      const mate = w.crew[0].f;
      let inside = 0, fightFrames = 0;
      for (let i = 0; i < 60 * 25; i++) {
        w.player.vitals.health = w.player.vitals.maxHealth;
        mate.vitals.health = Math.max(mate.vitals.health, mate.vitals.maxHealth * 0.5);
        const c = emptyCommand();
        // Walk at the fight, then into your mate's back, as a player trying to get at his man would.
        c.moveX = i < 60 ? 1 : Math.sign(mate.pos.x - w.player.pos.x) || 1;
        w.step(c);
        if (!w.enemies.some((e) => !e.isKO) || mate.isKO || mate.state === 'knockdown' || w.player.grapple || mate.grapple) continue;
        fightFrames++;
        if (Math.hypot(mate.pos.x - w.player.pos.x, mate.pos.z - w.player.pos.z) < 0.4) inside++;
      }
      assert(fightFrames > 300, `${id}/${seed}: a fight happened (${fightFrames})`);
      assert(inside / fightFrames < 0.02, `${id}/${seed}: inside each other ${(100 * inside / fightFrames).toFixed(1)}% of the fight`);
    }
  }
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
