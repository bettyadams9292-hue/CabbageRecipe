/** Shifts: work by the hour (activities/shifts.ts). */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { DAY_LIMIT, hoursLeft, shiftRefusal, SHIFTS, workedToday, workShift } from '../src/activities/shifts';
import { clockOf } from '../src/world/clock';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const at = (day: number, hour: number) => (day - 1) * 1440 + hour * 60;
const fresh = (clock: number) => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.clock = clock;
  p.save.needs.energy = 100;
  p.save.needs.hunger = 100;
  p.save.cash.pocket = 0;
  return p;
};

console.log('Shifts');
test('hours: bar 8 till midnight, door 20 till 4 over midnight', () => {
  assert(hoursLeft(SHIFTS.bar, at(1, 7)) === 0 && hoursLeft(SHIFTS.bar, at(1, 20)) === 4, 'bar');
  assert(hoursLeft(SHIFTS.door, at(1, 22)) === 6 && hoursLeft(SHIFTS.door, at(2, 2)) === 2 && hoursLeft(SHIFTS.door, at(2, 12)) === 0, 'door');
});
test('a shift pays cash, moves the clock, tires you', () => {
  const p = fresh(at(1, 10));
  const r = workShift(p, 'vans', 4, () => 0.99);
  assert(typeof r === 'object' && r.pay === 48, `pay ${JSON.stringify(r)}`);
  assert(p.save.cash.pocket === 48, 'cash in hand');
  assert(clockOf(p) === at(1, 14), 'four hours on');
  assert(p.save.needs.energy === 64 && p.save.needs.hunger === 64, 'tired and hungry');
  assert(workedToday(p) === 4, 'counted');
});
test('no more than the day allows, or the shift has left, or you have in you', () => {
  const p = fresh(at(1, 9));
  assert(typeof workShift(p, 'bar', 6) === 'object', 'first six');
  assert(shiftRefusal(p, SHIFTS.bar, 4)?.includes(`${DAY_LIMIT}`), 'day limit');
  assert(shiftRefusal(p, SHIFTS.bar, 2) === null, 'two more is fine');
  assert(shiftRefusal(fresh(at(1, 22)), SHIFTS.bar, 4)?.startsWith('Only 2'), 'only 2 left');
  const tired = fresh(at(1, 9));
  tired.save.needs.energy = 20;
  assert(shiftRefusal(tired, SHIFTS.vans, 4)?.includes('knackered'), 'too tired');
  assert(shiftRefusal(fresh(at(1, 3)), SHIFTS.vans, 2)?.startsWith('No work'), 'closed');
});
test('a new day, a new eight hours', () => {
  const p = fresh(at(1, 9));
  workShift(p, 'bar', 6);
  p.save.clock = at(2, 9);
  assert(workedToday(p) === 0 && shiftRefusal(p, SHIFTS.bar, 6) === null, 'reset');
});
test('door work: trouble some nights, a bonus and XP for it', () => {
  const p = fresh(at(1, 20));
  const xp0 = p.save.character.xp ?? 0;
  const r = workShift(p, 'door', 6, () => 0);
  assert(typeof r === 'object' && r.trouble && r.pay === 15 * 6 + 25 && r.xp > 0, JSON.stringify(r));
  const q = workShift(fresh(at(1, 20)), 'door', 2, () => 0.99);
  assert(typeof q === 'object' && !q.trouble && q.pay === 30, 'quiet night');
  void xp0;
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
