/**
 * Time and distance agree (world/clock.ts): the map's scale against the street you walk, walking and running paces
 * in game time, rides faster than legs, and the things that take time (a haircut, a tattoo, a Metro ride) moving
 * the clock on.
 */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { BASE_WALK, CLOCK_RATE, TOWN_METRES_A_METRE, WALK_KMH, clockOf, rideMinutes, townKmh } from '../src/world/clock';
import { STRIP, stripOffsets } from '../src/world/strip';
import { LEVELS } from '../src/world/levels';
import { MAP_PER_MILE, cabMiles, placePoint } from '../src/map/worldMap';
import { metroMinutes } from '../src/travel/subway';
import { cutOf, getCut } from '../src/barber/barber';
import { getInk, inkOf } from '../src/tattoo/tattoo';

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

const fresh = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.cash.pocket = 5000;
  return p;
};
const METRES_A_MILE = 1609;
/** Game minutes to cover `townMetres` at `metresASecond` on screen. */
const minutesFor = (townMetres: number, metresASecond: number) => (townMetres / TOWN_METRES_A_METRE / metresASecond) * CLOCK_RATE;

test('the map and the street agree on the scale (neighbouring districts)', () => {
  const off = stripOffsets(LEVELS);
  const ratios: number[] = [];
  for (let i = 0; i + 1 < STRIP.length; i++) {
    const a = STRIP[i];
    const b = STRIP[i + 1];
    const walked = (off[b] ?? 0) - (off[a] ?? 0);
    const pa = placePoint(a);
    const pb = placePoint(b);
    const mapped = (Math.hypot(pb.x - pa.x, pb.y - pa.y) / MAP_PER_MILE) * METRES_A_MILE;
    if (walked > 0 && mapped < 3000) ratios.push(mapped / walked); // the long jumps between towns are skipped
  }
  ratios.sort((x, y) => x - y);
  const median = ratios[ratios.length >> 1];
  assert(Math.abs(median - TOWN_METRES_A_METRE) / TOWN_METRES_A_METRE < 0.25, `map is ${median.toFixed(1)}× the street, clock assumes ${TOWN_METRES_A_METRE}×`);
});

test('walking is a walking pace and running a run, in game time', () => {
  const walk = townKmh(BASE_WALK);
  assert(Math.abs(walk - WALK_KMH) < 0.01, `walk is ${walk.toFixed(2)} km/h`);
  const sprint = townKmh(BASE_WALK * 2.1);
  assert(sprint > 8 && sprint < 14, `a run is ${sprint.toFixed(1)} km/h`);
  // The complaint: ten minutes on the clock should get you a fair way, not a couple of metres of street.
  const tenMinWalk = (10 / CLOCK_RATE) * BASE_WALK;
  assert(tenMinWalk > 60 && tenMinWalk < 120, `ten minutes' walk is ${tenMinWalk.toFixed(0)} m of street (a district is ~85 m)`);
});

test('a mile on foot takes about twenty minutes, a cab mile about three', () => {
  const walkMile = minutesFor(METRES_A_MILE, BASE_WALK);
  assert(walkMile > 15 && walkMile < 25, `a mile on foot is ${walkMile.toFixed(0)} min`);
  const runMile = minutesFor(METRES_A_MILE, BASE_WALK * 2.1);
  assert(runMile > 6 && runMile < 12, `a mile running is ${runMile.toFixed(0)} min`);
  assert(rideMinutes(1) < runMile && rideMinutes(5) < minutesFor(5 * METRES_A_MILE, BASE_WALK * 2.1), 'a cab is no faster than running');
});

test('a cab across town beats walking there', () => {
  const miles = cabMiles('estate', 'city');
  const off = stripOffsets(LEVELS);
  const walked = Math.abs((off.city ?? 0) - (off.estate ?? 0));
  const onFoot = (walked / BASE_WALK) * CLOCK_RATE;
  assert(rideMinutes(miles) < onFoot, `cab ${rideMinutes(miles)} min against ${onFoot.toFixed(0)} min on foot`);
});

test('the Metro is a couple of minutes a stop, quicker than legs', () => {
  assert(metroMinutes(1) >= 2 && metroMinutes(1) <= 5, `one stop is ${metroMinutes(1)} min`);
  assert(metroMinutes(4) < minutesFor(4 * 1100, BASE_WALK * 2.1), 'four stops slower than running them');
});

test('a haircut and a tattoo take their time on the clock', () => {
  const p = fresh();
  const before = clockOf(p);
  const now = cutOf(p.save.character.appearance);
  const r = getCut(p, { ...now, hair: now.hair === 'buzz' ? 'crop' : 'buzz' });
  assert(r.ok && r.minutes >= 15 && r.minutes <= 60, `a cut took ${r.ok ? r.minutes : '-'} min`);
  assert(Math.abs(clockOf(p) - before - (r.ok ? r.minutes : 0)) < 1e-6, 'the clock didn’t move with the cut');
  const t0 = clockOf(p);
  const ink = inkOf(p.save.character.appearance);
  const slot = Object.keys(ink.tattoos).find((s) => ink.tattoos[s as keyof typeof ink.tattoos] === 'none') as keyof typeof ink.tattoos;
  const want = { ...ink, tattoos: { ...ink.tattoos, [slot]: 'star' } };
  const t = getInk(p, want as typeof ink);
  if (t.ok) {
    assert(t.minutes >= 30 && t.minutes <= 240, `a tattoo took ${t.minutes} min`);
    assert(clockOf(p) - t0 === t.minutes, 'the clock didn’t move with the ink');
  } else assert(false, `couldn’t get inked: ${t.reason}`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
