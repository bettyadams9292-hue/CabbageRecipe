/** Darts and pool at Weatherspoons (activities/pubGames.ts). */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { dartScore, payOut, playedToday, potted, REGULARS, regularDart, regularVisit, stakeUp, POTS_TO_WIN } from '../src/activities/pubGames';
import { LEVELS } from '../src/world/levels';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
let seed = 3;
const rng = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);

console.log('Pub games');
test('the board: bull in the middle, treble 20 round it, off the edge', () => {
  assert(dartScore(0).score === 50 && dartScore(0.15).score === 60 && dartScore(-0.3).score === 20 && dartScore(0.9).score === 0, 'scores');
});
test('better regulars throw better and pot more', () => {
  const avg = (i: number) => { let t = 0; for (let k = 0; k < 3000; k++) t += dartScore(regularDart(REGULARS[i], rng)).score; return t / 3000; };
  assert(avg(2) > avg(0) + 3, `${avg(0).toFixed(1)} vs ${avg(2).toFixed(1)}`);
  const pots = (i: number) => { let t = 0; for (let k = 0; k < 3000; k++) t += regularVisit(REGULARS[i], 0, rng); return t / 3000; };
  assert(pots(2) > pots(0), 'Deb pots more than Pete');
  for (let k = 0; k < 500; k++) assert(regularVisit(REGULARS[2], 6, rng) <= POTS_TO_WIN - 6, 'never past the black');
  assert(potted(0.1, false) && !potted(0.15, true), 'the black wants it closer');
});
test('stakes: paid from your pocket, doubled when you win, each regular once a day', () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.cash.pocket = 30;
  const r = REGULARS[1];
  assert(stakeUp(p, r) && p.save.cash.pocket === 20, 'staked £10');
  assert(payOut(p, r) === 20 && p.save.cash.pocket === 40, 'won £20');
  assert(playedToday(p, r) && !stakeUp(p, r), 'not twice in a day');
  p.save.clock = (p.save.clock ?? 0) + 1440;
  assert(!playedToday(p, r) && stakeUp(p, r), 'again tomorrow');
});
test('the pub has the three games', () => {
  const ids = LEVELS.pub.stations.map((s) => s.id);
  for (const id of ['pub_darts', 'pub_pool', 'pub_fruit']) assert(ids.includes(id as never), id);
});
console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
