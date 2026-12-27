/** Waiting on a bench or at home (world/waiting.ts): the choices, the clock, the needs, and what refuses. */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { clockOf, hourOf, minuteOfDay } from '../src/world/clock';
import { WAIT_MAX, previewWait, waitChoices, waitFor } from '../src/world/waiting';

let passed = 0;
let failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, msg: string): asserts c { if (!c) throw new Error(msg); }
const fresh = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() })));
const at = (h: number) => (2 * 24 + h) * 60;

test('the choices: an hour, then each time of day within 16 hours, soonest first', () => {
  const c = waitChoices(at(9));
  assert(c[0].id === 'hour' && c[0].minutes === 60, 'an hour first');
  assert(c.map((x) => x.id).join() === 'hour,midday,evening,night', `from 09:00: ${c.map((x) => x.id)}`);
  const late = waitChoices(at(23));
  assert(late.some((x) => x.id === 'morning' && x.minutes === 9 * 60), 'from 23:00 the morning is nine hours off');
  for (const t of [0, 5, 13, 21]) for (const x of waitChoices(at(t))) assert(x.minutes > 0 && x.minutes <= WAIT_MAX, `${t}: ${x.id} ${x.minutes}`);
});

test('waiting moves the clock to the time picked', () => {
  const p = fresh();
  p.save.clock = at(15) + 20;
  const evening = waitChoices(clockOf(p)).find((x) => x.id === 'evening')!;
  const r = waitFor(p, evening.minutes, false);
  assert(r.ok && hourOf(clockOf(p)) === 18 && minuteOfDay(clockOf(p)) === 18 * 60, `woke at ${clockOf(p)}`);
});

test('the time costs what it would: hungrier, a little rested, slower at home', () => {
  const out = fresh();
  const home = fresh();
  for (const p of [out, home]) {
    p.save.needs.hunger = 90;
    p.save.needs.energy = 40;
    p.save.needs.bladder = 0;
  }
  assert(waitFor(out, 6 * 60, false).ok && waitFor(home, 6 * 60, true).ok, 'waited');
  assert(out.save.needs.hunger < 90 && home.save.needs.hunger > out.save.needs.hunger, `hunger out ${out.save.needs.hunger.toFixed(0)} home ${home.save.needs.hunger.toFixed(0)}`);
  assert(out.save.needs.energy > 40, 'rested a bit');
  assert(out.save.playTime === 0, 'the businesses’ play clock is untouched');
});

test('too hungry or bursting: refused, nothing moves', () => {
  const p = fresh();
  const before = clockOf(p);
  p.save.needs.hunger = 5;
  { const r = waitFor(p, 120, false); assert(!r.ok && r.reason === 'You need to eat.' && clockOf(p) === before, 'waited starving'); }
  p.save.needs.hunger = 80;
  p.save.needs.bladder = 95;
  { const r = waitFor(p, 120, false); assert(!r.ok && r.reason === 'You need the toilet.' && clockOf(p) === before, 'waited bursting'); }
});

test('the longer you sit, the faster the needs go', () => {
  const a = fresh();
  a.save.needs.bladder = 0;
  a.save.needs.hunger = 100;
  waitFor(a, 4 * 60, true);
  const firstFour = 100 - a.save.needs.hunger;
  const b = fresh();
  b.save.needs.bladder = 0;
  b.save.needs.hunger = 100;
  waitFor(b, 8 * 60, true);
  const eight = 100 - b.save.needs.hunger;
  assert(eight > firstFour * 2.1, `four hours cost ${firstFour.toFixed(1)}, eight ${eight.toFixed(1)}`);
});

test('a need getting too bad cuts the wait short and says why', () => {
  const p = fresh();
  p.save.needs.hunger = 95;
  p.save.needs.hygiene = 95;
  p.save.needs.bladder = 50;
  const before = clockOf(p);
  const r = waitFor(p, 12 * 60, false);
  assert(r.ok && r.stopped === 'bladder', `stopped: ${r.ok && r.stopped}`);
  assert(r.ok && r.minutes < 12 * 60 && clockOf(p) - before === r.minutes, 'the time sat has gone, no more');
  assert(r.ok && r.text.startsWith('You need the toilet.'), r.ok ? r.text : '');
  const q = fresh();
  q.save.needs.hunger = 30;
  q.save.needs.bladder = 0;
  const h = waitFor(q, 12 * 60, false);
  assert(h.ok && h.stopped === 'hunger' && h.text.startsWith('You need to eat.'), h.ok ? h.text : h.reason);
});

test('the screen can tell you beforehand, without moving anything', () => {
  const p = fresh();
  p.save.needs.bladder = 50;
  const clock = clockOf(p);
  const needs = { ...p.save.needs };
  const pre = previewWait(p, 12 * 60, false);
  assert(pre.stopped === 'bladder' && pre.minutes > 0 && pre.minutes < 12 * 60, JSON.stringify(pre));
  assert(clockOf(p) === clock && JSON.stringify(p.save.needs) === JSON.stringify(needs), 'the preview changed the save');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
