/**
 * The police scale with you and your heat, and full heat is a manhunt till you're caught (progress/policeForce.ts).
 */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, sanitiseSave } from '../src/progress/Progress';
import { ARCHETYPES } from '../src/ai/archetypes';
import { ATTRIBUTE_CAP, ATTRIBUTE_NAMES, Stats } from '../src/stats/Stats';
import {
  AFTER_MANHUNT,
  heatStep,
  MANHUNT_HEAT,
  MANHUNT_ON_SCENE,
  manhuntRefusal,
  officerCount,
  officerMods,
  scaledOfficer,
} from '../src/progress/policeForce';
import { book } from '../src/world/custody';
import { World } from '../src/world/World';
import { emptyCommand } from '../src/input/Commands';
import { LEVELS } from '../src/world/levels';
import { resolveLevel } from '../src/property/levels';
import { rideRefusal } from '../src/travel/metro';
import { SIM_HZ } from '../src/core/constants';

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

const fresh = (): Progress => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.enterDistrict('High Street');
  return p;
};
const strong = (n: number, level: number): Stats => {
  const base = Object.fromEntries(ATTRIBUTE_NAMES.map((a) => [a, n])) as Record<(typeof ATTRIBUTE_NAMES)[number], number>;
  return new Stats(base, level);
};

test('officers are always a step above you, however strong you get, and more so the hotter you are', () => {
  for (const n of [5, 20, 40, 49]) {
    for (const heat of [0, 40, 80]) {
      const you = strong(n, n);
      const cop = scaledOfficer(ARCHETYPES.police, heat, you, false);
      for (const a of ATTRIBUTE_NAMES) assert(cop.attributes[a] >= Math.min(ATTRIBUTE_CAP, n + 1), `${a} ${cop.attributes[a]} vs you ${n}`);
      assert(cop.level >= n, `level ${cop.level} vs ${n}`);
    }
  }
  const cool = scaledOfficer(ARCHETYPES.police, 10, strong(20, 20), false);
  const hot = scaledOfficer(ARCHETYPES.police, 90, strong(20, 20), false);
  assert(hot.attributes.strength > cool.attributes.strength && hot.reactionFrames < cool.reactionFrames && hot.blockChance > cool.blockChance, 'heat makes no difference');
  // Never weaker than their own card, even against a beginner.
  const weak = scaledOfficer(ARCHETYPES.police, 0, strong(1, 1), false);
  for (const a of ATTRIBUTE_NAMES) assert(weak.attributes[a] >= ARCHETYPES.police.attributes[a], `${a} below the card`);
});

test('at the attribute cap, your gear is matched: what you add to hitting and toughness, they add too', () => {
  const you = strong(ATTRIBUTE_CAP, 60);
  you.addModifier({ id: 'gear_hit', source: 'gear', stat: 'damageMult', mul: 1.5 });
  you.addModifier({ id: 'gear_tough', source: 'gear', stat: 'damageTakenMult', mul: 0.6 });
  const mods = officerMods(0, you, false);
  const dealt = mods.find((m) => m.stat === 'damageMult')!.mul!;
  const taken = mods.find((m) => m.stat === 'damageTakenMult')!.mul!;
  // Your 1.5× hitting is cancelled by their toughness, your 0.6× taken by their hitting.
  assert(Math.abs(1.5 * taken - 1) < 1e-9, `your hits on them ×${1.5 * taken}`);
  assert(Math.abs(dealt * 0.6 - 1) < 1e-9, `their hits on you ×${dealt * 0.6}`);
  const hunted = officerMods(100, you, true);
  assert(hunted.find((m) => m.stat === 'damageMult')!.mul! > dealt, 'a manhunt is no harder');
});

test('more of them the hotter you are, most in a manhunt', () => {
  assert(officerCount(40, false) === 2 && officerCount(80, false) === 3 && officerCount(80, true) === MANHUNT_ON_SCENE, 'counts');
  assert(heatStep(100, false) === 3 && heatStep(0, true) === 4, 'steps');
});

test('full police heat anywhere starts a manhunt; it follows you and the heat never cools', () => {
  const p = fresh();
  p.addHeatOf({ police: 99 }, 'Hollins Estate');
  assert(!p.manhunt, 'started early');
  p.addHeatOf({ police: 5 }, 'Hollins Estate');
  assert(p.manhunt && p.heatIn('Hollins Estate').police === MANHUNT_HEAT, 'no manhunt at full heat');
  p.enterDistrict('Market Square');
  assert(p.save.heat === MANHUNT_HEAT && p.heatIn('Market Square').police === MANHUNT_HEAT, 'didn’t follow you');
  for (let i = 0; i < 20; i++) p.save.trips++, p.enterDistrict(i % 2 ? 'High Street' : 'Market Square');
  assert(p.heatIn('Hollins Estate').police === MANHUNT_HEAT, `cooled to ${p.heatIn('Hollins Estate').police}`);
  // Kept across a save and load.
  const back = new Progress(sanitiseSave(JSON.parse(JSON.stringify(p.save))));
  assert(back.manhunt, 'lost on load');
});

test('no getting away: no cab, car, train, bung, wait or sleep in a manhunt', () => {
  assert(manhuntRefusal(true, 'ride') && manhuntRefusal(true, 'rest') && !manhuntRefusal(false, 'ride'), 'refusals');
  const p = fresh();
  p.save.flags.boss_gaffer = true;
  p.save.flags.boss_ratcatcher = true;
  p.addHeatOf({ police: 100 });
  const why = rideRefusal(p, 'high_street' as never, 'market_square' as never, null);
  assert(why === manhuntRefusal(true, 'ride'), `metro said ${why}`);
});

test('only being caught ends it: booked in, the manhunt is over and the heat drops everywhere', () => {
  const p = fresh();
  p.addHeatOf({ police: 100 }, 'Hollins Estate');
  p.enterDistrict('High Street');
  book(p);
  assert(!p.manhunt, 'still on');
  assert(p.heatIn('Hollins Estate').police <= AFTER_MANHUNT && p.heatIn('High Street').police <= AFTER_MANHUNT, 'heat still maxed');
});

function hunted(level: Parameters<typeof resolveLevel>[0] | null): { p: Progress; w: World; arrivals: { count: number; more?: boolean }[] } {
  const p = fresh();
  p.addHeatOf({ police: 100 });
  const def = level ? resolveLevel(level, p.save) : LEVELS.high_street;
  const w = new World(def, p, { entry: 'start', seed: 3 });
  const arrivals: { count: number; more?: boolean }[] = [];
  w.events.on('police:arrive', (e) => arrivals.push(e));
  return { p, w, arrivals };
}

test('in a manhunt they find you within seconds, indoors at home too, built against you', () => {
  for (const where of [null, 'home'] as const) {
    const { w, arrivals } = hunted(where);
    for (let i = 0; i < SIM_HZ * 4; i++) w.step(emptyCommand());
    assert(arrivals.length === 1 && arrivals[0].count === MANHUNT_ON_SCENE, `${where ?? 'street'}: ${JSON.stringify(arrivals)}`);
    assert(w.police.length === MANHUNT_ON_SCENE, `${w.police.length} officers`);
    for (const f of w.police) assert(f.stats.level >= w.player.stats.level + 4 && f.stats.hasModifier('force_taken'), 'not scaled');
  }
});

test('put them down and more keep coming, without end', () => {
  const { w, arrivals } = hunted(null);
  for (let i = 0; i < SIM_HZ * 4; i++) w.step(emptyCommand());
  for (let round = 0; round < 3; round++) {
    for (const f of w.police) if (!f.isKO) f.knockOut();
    for (let i = 0; i < SIM_HZ * 6; i++) w.step(emptyCommand());
  }
  assert(arrivals.length >= 3 && arrivals.slice(1).every((a) => a.more), `arrivals ${JSON.stringify(arrivals)}`);
});

test('outside a manhunt they still come once a visit', () => {
  const p = fresh();
  p.setHeat('police', 50, 'High Street');
  const w = new World(LEVELS.high_street, p, { entry: 'start', seed: 5 });
  let n = 0;
  w.events.on('police:arrive', () => n++);
  w.raiseAlarm('test', 1, 2);
  for (let i = 0; i < SIM_HZ * 20; i++) w.step(emptyCommand());
  assert(n === 1, `${n} arrivals`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
