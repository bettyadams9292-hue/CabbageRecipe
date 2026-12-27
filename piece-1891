/** Reputation and rumours (progress/reputation.ts, world/rumours.ts). */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, sanitiseSave } from '../src/progress/Progress';
import { addRep, greeting, repIn, repPrice, tierOf } from '../src/progress/reputation';
import { newRumours, openRumours, RUMOUR_AT, stashes } from '../src/world/rumours';
import { markers } from '../src/map/worldMap';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const fresh = () => {
  const p = new Progress(newSave(createCharacter({ name: 'Danny Boy', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.enterDistrict('Hollins');
  return p;
};

console.log('Reputation and rumours');
test('your name moves by district, held between -100 and 100', () => {
  const p = fresh();
  addRep(p, 20);
  addRep(p, -7, 'High Street');
  assert(repIn(p) === 20 && repIn(p, 'High Street') === -7 && repIn(p, 'Kingsway') === 0, 'per district');
  addRep(p, 500);
  assert(repIn(p) === 100, 'capped');
});
test('tiers, prices and greetings follow it', () => {
  assert(tierOf(0) === 'unknown' && tierOf(20) === 'known' && tierOf(50) === 'respected' && tierOf(80) === 'legend' && tierOf(-20) === 'disliked' && tierOf(-60) === 'hated', 'tiers');
  assert(repPrice(80) < repPrice(50) && repPrice(50) < 1 && repPrice(0) === 1 && repPrice(-60) > repPrice(-20) && repPrice(-20) > 1, 'prices');
  assert(greeting(0, 'Danny Boy', 0.1) === null, 'strangers get nothing special');
  assert(greeting(80, 'Danny Boy', 0.1)?.includes('Danny'), 'a legend is named');
  const p = fresh();
  const base = p.priceMult('threads');
  addRep(p, 80);
  assert(Math.abs(p.priceMult('threads') - base * 0.9) < 1e-9, 'shops here charge less');
});
test('a better name brings rumours about stashes you have not found, once each', () => {
  const p = fresh();
  const here = stashes().filter((s) => s.district === 'Hollins');
  assert(here.length >= 1, 'Hollins has stashes');
  assert(newRumours(p).length === 0, 'nothing for a stranger');
  addRep(p, RUMOUR_AT[0]);
  const first = newRumours(p);
  assert(first.length === 1 && first[0].district === 'Hollins', 'one at the first step');
  assert(newRumours(p).length === 0, 'not again');
  assert(openRumours(p).length === 1, 'open');
  assert(markers(p).some((m) => m.key === `rumour:${first[0].key}`), 'on the map');
  p.set(`pickup:${first[0].area}:${first[0].id}`);
  assert(openRumours(p).length === 0 && !markers(p).some((m) => m.key.startsWith('rumour:')), 'found: gone');
});
test('saved and loaded', () => {
  const p = fresh();
  addRep(p, 31);
  newRumours(p);
  const s = sanitiseSave(JSON.parse(JSON.stringify(p.save)))!;
  assert(s.rep?.Hollins === 31 && (s.rumours?.heard.length ?? 0) >= 1 && s.rumours?.told.Hollins === 2, JSON.stringify([s.rep, s.rumours]));
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
