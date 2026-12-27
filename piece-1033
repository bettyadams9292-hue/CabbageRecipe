/**
 * Opening hours (world/hours.ts): which places keep them, open and shut through the day and past midnight, what
 * a shut door says, the essentials always open, and cabs and drives that won't drop you inside a shut place.
 */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, type AreaId } from '../src/progress/Progress';
import { MINUTES_A_DAY } from '../src/world/clock';
import { HOURS, hoursText, isOpenAt, minutesToClose, minutesToOpen, shutText } from '../src/world/hours';
import { LEVELS } from '../src/world/levels';
import { travelOptions } from '../src/map/worldMap';
import { SHOP_STOPS } from '../src/ui/hub';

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

test('every place with hours is a real place behind a door, and the essentials keep none', () => {
  const doors = new Set<string>();
  for (const l of Object.values(LEVELS)) for (const e of l.exits) if (e.kind === 'door') doors.add(e.to);
  for (const a of Object.keys(HOURS)) assert(doors.has(a), `${a} keeps hours but no door leads there`);
  for (const a of ['home', 'basement', 'property', 'police_station', 'high_street', 'estate', 'metro_high_street', 'mill_lane', 'ashcombe'])
    assert(!HOURS[a as AreaId] && isOpenAt(a, at(3)), `${a} shuts`);
});

test('a shop: open 08:00–20:00, any day', () => {
  assert(!isOpenAt('clothes_shop', at(7, 59)) && isOpenAt('clothes_shop', at(8)) && isOpenAt('clothes_shop', at(19, 59)) && !isOpenAt('clothes_shop', at(20)), 'shop hours wrong');
  assert(isOpenAt('clothes_shop', at(12, 0, 6)) && !isOpenAt('clothes_shop', at(23, 0, 6)), 'another day differs');
  assert(hoursText('clothes_shop') === '08:00–20:00' && hoursText('high_street') === null, hoursText('clothes_shop') ?? '');
});

test('late licences run past midnight', () => {
  assert(isOpenAt('pub', at(23, 30)) && !isOpenAt('pub', at(0, 30)) && !isOpenAt('pub', at(7)) && isOpenAt('pub', at(8)), 'the pub’s hours');
  assert(isOpenAt('fight_club', at(22)) && isOpenAt('fight_club', at(3, 59, 2)) && !isOpenAt('fight_club', at(4, 0, 2)) && !isOpenAt('fight_club', at(15)), 'the Scrap Yard’s hours');
  assert(isOpenAt('casino', at(2)) && !isOpenAt('casino', at(9)), 'the casino’s hours');
});

test('what a shut door says, and how long till it opens or shuts', () => {
  assert(shutText('clothes_shop', at(22)) === 'Shut. Opens at 08:00', shutText('clothes_shop', at(22)) ?? 'open');
  assert(shutText('clothes_shop', at(12)) === null && shutText('home', at(3)) === null, 'open place said shut');
  assert(minutesToOpen('clothes_shop', at(22)) === 600 && minutesToOpen('clothes_shop', at(9)) === 0, 'minutes to open');
  assert(minutesToClose('clothes_shop', at(19)) === 60 && minutesToClose('home', at(19)) === Infinity, 'minutes to close');
});

test('the morning after a night’s sleep, the shops are open or about to be', () => {
  for (const [a, h] of Object.entries(HOURS)) if (a !== 'fight_club' && a !== 'casino' && a !== 'tattoo_studio') assert(h![0] <= 9, `${a} opens at ${h![0]}`);
});

test('no cab or drive drops you inside a shut place', () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.cash.pocket = 500;
  for (const f of ['boss_gaffer', 'boss_sully', 'boss_ratcatcher', 'boss_lenny', 'boss_dean']) p.set(f);
  p.save.clock = at(23);
  const cab = travelOptions(p, 'estate', 'clothes_shop', true).find((o) => o.kind === 'cab');
  assert(cab && !cab.ok && /Shut/.test(cab.why ?? ''), `cab to a shut shop: ${cab?.why}`);
  p.save.clock = at(12);
  const day = travelOptions(p, 'estate', 'clothes_shop', true).find((o) => o.kind === 'cab');
  assert(day && day.ok, `no cab at noon: ${day?.why}`);
  // A stop for every place with hours, so the rule covers them all.
  for (const a of Object.keys(HOURS)) assert(SHOP_STOPS.some((s) => s.area === a), `${a} has no cab stop`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
