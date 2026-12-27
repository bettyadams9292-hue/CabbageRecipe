/**
 * The time of day on the street (world/daylight.ts): daylight, golden hour, lamps and lit windows across the day,
 * and how busy the pavements are by the part of the day.
 */
import { MINUTES_A_DAY } from '../src/world/clock';
import { crowdShare, daylight } from '../src/world/daylight';
import { CIVILIAN_DENSITY } from '../src/world/civilians';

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
const at = (h: number, m = 0, day = 1) => (day - 1) * MINUTES_A_DAY + h * 60 + m;

test('full daylight by day, none at night, and the same on any day', () => {
  for (const h of [9, 12, 15, 16]) assert(daylight(at(h)).sun === 1, `${h}:00 isn’t full daylight`);
  for (const h of [0, 3, 5, 20, 23]) assert(daylight(at(h)).sun === 0, `${h}:00 has daylight`);
  assert(daylight(at(12, 0, 5)).sun === 1 && daylight(at(23, 0, 9)).sun === 0, 'another day differs');
});

test('dawn and dusk come in gradually, warm and low', () => {
  let last = -1;
  for (let m = 6 * 60; m <= 7.5 * 60; m += 10) {
    const s = daylight(at(0, m)).sun;
    assert(s >= last, `dawn went darker at ${m}`);
    last = s;
  }
  last = 2;
  for (let m = 17 * 60; m <= 19 * 60; m += 10) {
    const s = daylight(at(0, m)).sun;
    assert(s <= last, `dusk got lighter at ${m}`);
    last = s;
  }
  assert(daylight(at(6, 50)).golden > 0.5 && daylight(at(17, 50)).golden > 0.5, 'no golden hour');
  assert(daylight(at(12)).golden === 0 && daylight(at(2)).golden === 0, 'golden at noon or in the night');
});

test('lamps on at night and off by day; windows lit at night, the odd one by day', () => {
  assert(daylight(at(12)).lamps === 0 && daylight(at(22)).lamps === 1 && daylight(at(3)).lamps === 1, 'lamps wrong');
  assert(daylight(at(18, 45)).lamps > 0.5, 'lamps not on by dusk');
  assert(daylight(at(22)).windows === 1, 'not every lit room on in the evening');
  assert(daylight(at(3)).windows < daylight(at(23)).windows, 'small hours as lit as late evening');
  const noon = daylight(at(12)).windows;
  assert(noon > 0 && noon < 0.3, `by day ${noon} of rooms lit`);
});

test('pavements by the time of day: busy by day, quiet late, the bars busier at night', () => {
  assert(crowdShare(at(8), 'high_street') === 1 && crowdShare(at(15), 'high_street') === 1, 'daytime not at its usual');
  assert(crowdShare(at(19), 'high_street') < 1 && crowdShare(at(2), 'high_street') < crowdShare(at(19), 'high_street'), 'late not quieter');
  assert(crowdShare(at(23), 'nightlife') >= 1 && crowdShare(at(20), 'nightlife') > 1, 'the Neon Mile not busy at night');
  // Somebody's still about on any street that has passers-by at all.
  for (const [area, n] of Object.entries(CIVILIAN_DENSITY)) assert(Math.max(1, Math.round(n! * crowdShare(at(3), area))) >= 1, `${area} empty at night`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
