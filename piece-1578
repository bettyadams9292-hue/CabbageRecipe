/** Up and down stairs (world/upstairs.ts): the pub's cellar and spare room, the car park's roof. */
import { LEVELS } from '../src/world/levels';
import { CELLAR_CHANCE, CELLAR_REP, ROOF_CHANCE, ROOM_PRICE, ROOM_REP, UP_AND_DOWN } from '../src/world/upstairs';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { addRep } from '../src/progress/reputation';
import { exitLocked } from '../src/world/World';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }

console.log('Up and down');
test('each is reached by stairs from where it belongs, and its stairs go back to them', () => {
  const pairs: [string, string, string][] = [['pub', 'cellar_stairs', 'pub_cellar'], ['pub', 'upstairs_stairs', 'pub_room'], ['car_park', 'roof_stairs', 'car_park_roof']];
  for (const [from, exit, to] of pairs) {
    const ex = LEVELS[from as keyof typeof LEVELS].exits.find((e) => e.id === exit);
    assert(ex && ex.to === to && /stairs/i.test(ex.label ?? ''), `${from} → ${to}`);
    const back = LEVELS[to as keyof typeof LEVELS].exits[0];
    assert(back.to === from, `${to} goes back to ${from}`);
    const at = LEVELS[from as keyof typeof LEVELS].entries.find((e) => e.id === back.toEntry)!;
    assert(Math.abs(at.x - ex!.x) < 1.2, `${to}: back at the stairs (${at.x} vs ${ex!.x})`);
  }
});
test('the roof is open to the sky; the cellar and room are indoors', () => {
  assert(UP_AND_DOWN.car_park_roof.theme === 'rooftop' && UP_AND_DOWN.car_park_roof.weather === 'clear', 'roof');
  assert(UP_AND_DOWN.pub_cellar.weather === 'indoors' && UP_AND_DOWN.pub_room.weather === 'indoors', 'rooms');
});
test('something to find and a fight some nights, a bed for a price', () => {
  for (const id of ['pub_cellar', 'car_park_roof'] as const) {
    const l = UP_AND_DOWN[id];
    assert(l.pickups.some((p) => p.kind === 'secret'), `${id} stash`);
    assert(l.encounters.every((e) => e.optional && e.chance && e.chance < 1), `${id} fight is a chance`);
  }
  assert(CELLAR_CHANCE < ROOF_CHANCE, 'the roof sees more trouble');
  assert(UP_AND_DOWN.pub_room.stations.some((s) => s.id === 'pub_room' && s.label.includes(`£${ROOM_PRICE}`)), 'room');
});

test('Ray lets you upstairs once he knows you, and down the cellar once he trusts you', () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  const room = LEVELS.pub.exits.find((e) => e.id === 'upstairs_stairs')!;
  const cellar = LEVELS.pub.exits.find((e) => e.id === 'cellar_stairs')!;
  assert(exitLocked(room, p) && exitLocked(cellar, p), 'a stranger gets neither');
  assert(/High Street/.test(room.lockedText ?? '') && /High Street/.test(cellar.lockedText ?? ''), 'says where to get known');
  addRep(p, ROOM_REP, 'High Street');
  assert(!exitLocked(room, p) && exitLocked(cellar, p), 'known: the room');
  addRep(p, CELLAR_REP - ROOM_REP, 'High Street');
  assert(!exitLocked(cellar, p), 'respected: the cellar');
  assert(!exitLocked(LEVELS.car_park.exits.find((e) => e.id === 'roof_stairs')!, p), 'the roof is anyone’s');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
