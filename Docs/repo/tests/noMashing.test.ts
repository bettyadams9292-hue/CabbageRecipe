/**
 * No button mashing (Fighter FLAIL_PRESSES): pressing faster than any string links drops the string and leaves
 * you open; one press in time per hit keeps the combo going. Timed beats mashed, against the same man.
 */
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { emptyCommand, type CommandFrame } from '../src/input/Commands';
import { FLAIL_RECOVERY } from '../src/core/constants';
import { cancelFrame } from '../src/combat/MoveData';
import type { Fighter } from '../src/fighter/Fighter';

let passed = 0;
let failed = 0;
function test(name: string, fn: () => void): void {
  try {
    fn();
    passed++;
    console.log(`  ok   ${name}`);
  } catch (e) {
    failed++;
    console.log(`  FAIL ${name}\n       ${(e as Error).message}`);
  }
}
function assert(c: unknown, msg: string): asserts c {
  if (!c) throw new Error(msg);
}

/** You and a man who just stands there, in reach. */
function bout(): { w: World; me: Fighter; foe: Fighter; flails: number } {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.flags['tutorial:done'] = true;
  const w = new World(LEVELS.high_street, p, { entry: 'start', seed: 9 });
  const me = w.player;
  const foe = w.spawnEnemy('thug', me.pos.x + 0.8, me.pos.z);
  w.brains.delete(foe);
  me.vitals.stamina = me.stats.maxStamina;
  const box = { w, me, foe, flails: 0 };
  w.sim.bus.on('fighter:flail', () => box.flails++);
  return box;
}

const press = (b: 'lp' | 'hp'): CommandFrame => {
  const c = emptyCommand();
  c.pressed[b] = true;
  return c;
};

/** Hold the foe in place and keep everyone fresh, so only the pressing differs. */
function hold(b: ReturnType<typeof bout>): void {
  b.foe.pos.x = b.me.pos.x + 0.8;
  b.foe.pos.z = b.me.pos.z;
  b.foe.vitals.health = b.foe.stats.maxHealth;
  b.me.vitals.stamina = b.me.stats.maxStamina;
}

test('pressing in time (once as each shot lands) chains the string and never flails', () => {
  const b = bout();
  let chained = 0;
  let last = -1;
  for (let i = 0; i < 60 * 6; i++) {
    hold(b);
    const m = b.me.state === 'attack' ? b.me.move : null;
    // One press once the move can be cancelled, none otherwise.
    const want = !m ? b.me.isFree : m.frame === cancelFrame(m) - 1;
    if (m && m !== (b as unknown as { lastM?: unknown }).lastM) {
      (b as unknown as { lastM?: unknown }).lastM = m;
      if (last >= 0) chained++;
    }
    last = m ? 1 : -1;
    b.w.step(want ? press('lp') : emptyCommand());
  }
  assert(b.flails === 0, `flailed ${b.flails} times`);
  assert(chained > 10, `only ${chained} strings chained`);
});

test('mashing flails: the string drops, you’re held with no guard, and it lands less than pressing in time', () => {
  const timed = bout();
  const mash = bout();
  const hitsOf = (b: ReturnType<typeof bout>) => {
    let n = 0;
    b.w.sim.bus.on('hit:landed', (h) => (h.attacker === b.me ? n++ : 0));
    return () => n;
  };
  const tHits = hitsOf(timed);
  const mHits = hitsOf(mash);
  let held = 0;
  for (let i = 0; i < 60 * 8; i++) {
    hold(timed);
    hold(mash);
    const m = timed.me.state === 'attack' ? timed.me.move : null;
    timed.w.step((!m ? timed.me.isFree : m.frame === cancelFrame(m) - 1) ? press(i % 120 < 60 ? 'lp' : 'hp') : emptyCommand());
    // A press every fourth frame, both punches: fifteen a second.
    mash.w.step(i % 4 === 0 ? press(i % 8 === 0 ? 'lp' : 'hp') : emptyCommand());
    if (mash.me.holdFrames > 0) held = Math.max(held, mash.me.holdFrames);
  }
  assert(mash.flails > 3, `only flailed ${mash.flails} times`);
  assert(held >= FLAIL_RECOVERY - 1, `never held (${held})`);
  assert(mHits() < tHits(), `mashing landed ${mHits()} vs timed ${tHits()}`);
});

test('a single early press still comes out (no penalty for being keen)', () => {
  const b = bout();
  b.w.step(press('lp'));
  for (let i = 0; i < 3; i++) b.w.step(emptyCommand());
  // One more press during the jab, well before it can chain: buffered, not flailing.
  b.w.step(press('lp'));
  let chained = false;
  const first = b.me.move;
  for (let i = 0; i < 40; i++) {
    hold(b);
    b.w.step(emptyCommand());
    if (b.me.move && b.me.move !== first) chained = true;
  }
  assert(chained && b.flails === 0, `chained ${chained}, flails ${b.flails}`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
