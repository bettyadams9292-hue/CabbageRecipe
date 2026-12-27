/** Running off from a fight isn't blocked by anyone, and passers-by get out of a fight's way. */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { emptyCommand } from '../src/input/Commands';
import { newSave, Progress } from '../src/progress/Progress';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const progress = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.tutorial.essentialDone = true;
  p.save.cash.pocket = 60;
  return p;
};

console.log('Bailing and passers-by');

test('bail with a lad on the side you run to: you get away, through him', () => {
  const lvl = LEVELS.high_street;
  const w = new World(lvl, progress(), { entry: lvl.entries[0].id, seed: 3, civilians: false });
  for (const e of w.encounters) e.status = 'cleared';
  const x = 30;
  w.player.pos.x = x;
  w.player.pos.z = 0;
  const behind = w.spawnEnemy('thug', x - 1.2, 0);
  const ahead = w.spawnEnemy('thug', x + 1.0, 0);
  behind.pos.x = x - 1.2; ahead.pos.x = x + 1.0; behind.pos.z = ahead.pos.z = 0;
  for (let i = 0; i < 20; i++) w.step(emptyCommand());
  const r = w.bailOut();
  assert(r.ok, `could bail: ${JSON.stringify(r)}`);
  const dir = w['bail'].dir as number;
  const x0 = w.player.pos.x;
  for (let i = 0; i < 60 * 2.6; i++) w.step(emptyCommand());
  assert((w.player.pos.x - x0) * dir > 6, `ran ${((w.player.pos.x - x0) * dir).toFixed(1)} m`);
  for (let i = 0; i < 60 * 6; i++) w.step(emptyCommand());
  assert(!w.player.ghost, 'solid again afterwards');
});

test('passers-by between fighters get out of the fight', () => {
  let tried = 0, stuck = 0;
  for (const seed of [1, 2, 3, 4, 5]) {
    const lvl = LEVELS.high_street;
    const w = new World(lvl, progress(), { entry: lvl.entries[0].id, seed });
    for (const e of w.encounters) e.status = 'cleared';
    for (let i = 0; i < 300; i++) w.step(emptyCommand());
    const c = w.civilians[0];
    if (!c) continue;
    tried++;
    const x = c.f.pos.x;
    w.player.pos.x = x - 2;
    w.player.pos.z = c.f.pos.z;
    const e = w.spawnEnemy('thug', x + 2, c.f.pos.z);
    e.pos.x = x + 2; e.pos.z = c.f.pos.z;
    for (let i = 0; i < 60 * 4; i++) {
      w.player.vitals.health = w.player.vitals.maxHealth;
      w.step(emptyCommand());
    }
    if (!w.civilians.includes(c)) continue;
    const lo = Math.min(w.player.pos.x, e.pos.x), hi = Math.max(w.player.pos.x, e.pos.x);
    if (c.f.pos.x > lo - 0.5 && c.f.pos.x < hi + 0.5) stuck++;
  }
  assert(tried >= 3, 'ran');
  assert(stuck === 0, `${stuck} of ${tried} still stood in the fight`);
});

test('nothing to use while you are running off from a fight', () => {
  const lvl = LEVELS.high_street;
  const w = new World(lvl, progress(), { entry: lvl.entries[0].id, seed: 3, civilians: false });
  for (const e of w.encounters) e.status = 'cleared';
  w.player.pos.x = 30; w.player.pos.z = 0;
  const a = w.spawnEnemy('thug', 31, 0); a.pos.x = 31; a.pos.z = 0;
  for (let i = 0; i < 20; i++) w.step(emptyCommand());
  assert(w.bailOut().ok, 'bailed');
  for (let i = 0; i < 60; i++) { w.step(emptyCommand()); assert(w.interactable === null, `USE showed: ${w.interactable?.kind}`); }
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
