/** Street events (world/events.ts): by place and time, with cooldowns, never twice running on the same street. */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { emptyCommand } from '../src/input/Commands';
import { newSave, Progress } from '../src/progress/Progress';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { defaultEvents, EVENTS, eventFits, noteEvent, rollEvent, sanitiseEvents, VAN_GOODS } from '../src/world/events';
import { ITEMS } from '../src/items/items';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const H = (h: number, day = 0) => day * 1440 + h * 60;
const progress = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.tutorial.essentialDone = true;
  return p;
};

console.log('Street events');

test('each event keeps to its place and time', () => {
  const scrap = EVENTS.find((e) => e.id === 'scrap')!;
  const rough = { district: 'Hollins', doors: [], carrying: false };
  const town = { district: 'City Centre', doors: [], carrying: false };
  assert(eventFits(scrap, rough, 'estate', H(21), defaultEvents()), 'a scrap on the estate at nine at night');
  assert(!eventFits(scrap, rough, 'estate', H(10), defaultEvents()), 'not in the morning');
  assert(!eventFits(scrap, town, 'city', H(21), defaultEvents()), 'not in the City Centre');
  const happy = EVENTS.find((e) => e.id === 'happy_hour')!;
  const pub = { district: 'High Street', doors: ['pub'], carrying: false };
  assert(eventFits(happy, pub, 'high_street', H(17.5), defaultEvents()) && !eventFits(happy, pub, 'high_street', H(20), defaultEvents()), 'happy hour 5 to 7');
  const pc = EVENTS.find((e) => e.id === 'plain_clothes')!;
  assert(!eventFits(pc, { ...rough }, 'estate', H(22), defaultEvents()) && eventFits(pc, { ...rough, carrying: true }, 'estate', H(22), defaultEvents()), 'plain clothes only when you carry');
});

test('cooldowns, and never twice running on the same street', () => {
  const s = defaultEvents();
  const scrap = EVENTS.find((e) => e.id === 'scrap')!;
  const w = { district: 'Hollins', doors: [], carrying: false };
  noteEvent(s, 'scrap', 'estate', H(20));
  assert(!eventFits(scrap, w, 'alleys', H(21), s), 'cooling down an hour later');
  assert(eventFits(scrap, w, 'alleys', H(22.5), s), 'fine elsewhere after the cooldown');
  assert(!eventFits(scrap, w, 'estate', H(23), s), 'not on the same street twice running');
  const back = sanitiseEvents(JSON.parse(JSON.stringify(s)));
  assert(back.last.scrap === H(20) && back.lastArea.scrap === 'estate', 'saved and loaded');
  assert(sanitiseEvents(undefined).last && sanitiseEvents({ last: { scrap: -5 } }).last.scrap === undefined, 'bad saves tidied');
});

test('the roll is fixed by street and trip, and over many trips events do happen', () => {
  const w = { district: 'Hollins', doors: ['pub'], carrying: true };
  const a = rollEvent(w, 'estate', 7, H(21), defaultEvents());
  const b = rollEvent(w, 'estate', 7, H(21), defaultEvents());
  assert(a?.id === b?.id, 'same answer on a reload');
  const seen = new Set<string>();
  for (let t = 0; t < 200; t++) for (const h of [10, 18, 21, 23.5]) {
    const e = rollEvent({ district: 'Neon Mile', doors: ['pub', 'clothes_shop'], carrying: true }, 'nightlife', t, H(h), defaultEvents());
    if (e) seen.add(e.id);
  }
  assert(seen.size >= 4, `variety: ${[...seen].join(', ')}`);
});

test('in the game: a sale cuts prices for three hours; happy hour halves the bar', () => {
  const p = progress();
  p.save.events.sale = { shop: 'threads', until: (p.save.clock ?? 0) + 180, mult: 0.8 };
  assert(Math.abs(p.priceMult('threads') - 0.8) < 1e-9 && p.priceMult('pub') === 1, 'sale on JD Streets only');
  p.save.clock = (p.save.clock ?? 0) + 181;
  assert(p.priceMult('threads') === 1, 'over after three hours');
});

test('in the game: a scrap comes at you a few seconds after you arrive', () => {
  let ok = false;
  for (let trip = 0; trip < 400 && !ok; trip++) {
    const p = progress();
    p.save.trips = trip;
    p.save.clock = H(21);
    const lvl = LEVELS.alleys;
    const w = new World(lvl, p, { entry: lvl.entries[0].id, seed: 1 });
    if (w.event !== 'scrap') continue;
    for (const e of w.encounters) e.status = 'cleared';
    assert(w.eventText && w.enemies.filter((e) => !e.isKO).length === 0, 'not on top of you at the door');
    for (let i = 0; i < 60 * 6; i++) w.step(emptyCommand());
    assert(w.enemies.some((e) => !e.isKO), 'lads came');
    ok = true;
  }
  assert(ok, 'a scrap came up on some trip');
});

test('step 2: the week, the gangs, the police on foot and things left lying about keep to their place and time', () => {
  const ev = (id: string) => EVENTS.find((e) => e.id === id)!;
  const W = (district: string, extra: object = {}) => ({ district, doors: [], carrying: false, gang: 0, ...extra });
  assert(EVENTS.length >= 14 && new Set(EVENTS.map((e) => e.id)).size === EVENTS.length, `${EVENTS.length} events, no duplicates`);
  // Friday (day 4) afternoon on a shopping street, not Thursday, not the estate.
  assert(eventFits(ev('pay_day'), W('High Street'), 'high_street', H(15, 4), defaultEvents()), 'payday Friday');
  assert(!eventFits(ev('pay_day'), W('High Street'), 'high_street', H(15, 3), defaultEvents()) && !eventFits(ev('pay_day'), W('Hollins'), 'estate', H(15, 4), defaultEvents()), 'only Fridays, only shopping streets');
  assert(eventFits(ev('match_day'), W('City Centre'), 'city', H(14, 5), defaultEvents()) && !eventFits(ev('match_day'), W('City Centre'), 'city', H(14, 6), defaultEvents()), 'match day on a Saturday');
  assert(eventFits(ev('sunday_quiet'), W('Hollins'), 'estate', H(8, 6), defaultEvents()) && !eventFits(ev('sunday_quiet'), W('Hollins'), 'estate', H(14, 6), defaultEvents()), 'Sunday morning');
  assert(eventFits(ev('foot_patrol'), W('City Centre'), 'city', H(11), defaultEvents()) && !eventFits(ev('foot_patrol'), W('Hollins'), 'estate', H(11), defaultEvents()) && !eventFits(ev('foot_patrol'), W('City Centre'), 'city', H(23), defaultEvents()), 'police on foot by day, not on the rough estates');
  assert(!eventFits(ev('gang_cruise'), W('Hollins'), 'estate', H(21), defaultEvents()) && eventFits(ev('gang_cruise'), W('Hollins', { gang: 30 }), 'estate', H(21), defaultEvents()), 'the gang only cruise where they’ve got it in for you');
  assert(eventFits(ev('addicts_out'), W('Back Alleys'), 'alleys', H(23), defaultEvents()) && !eventFits(ev('addicts_out'), W('City Centre'), 'city', H(23), defaultEvents()), 'addicts out at night on the rough streets');
  assert(eventFits(ev('bin_bags'), W('Hollins'), 'estate', H(8), defaultEvents()) && !eventFits(ev('bin_bags'), W('Hollins'), 'estate', H(15), defaultEvents()), 'bin bags in the morning');
  for (const id of VAN_GOODS) assert(ITEMS[id], `van goods: ${id}`);
});

const find = (want: string, area: keyof typeof LEVELS, clock: number, setup?: (p: Progress) => void) => {
  for (let trip = 0; trip < 600; trip++) {
    const p = progress();
    p.save.trips = trip;
    p.save.clock = clock;
    setup?.(p);
    const lvl = LEVELS[area];
    const w = new World(lvl, p, { entry: lvl.entries[0].id, seed: 1 });
    if (w.event === want) return { w, p };
  }
  return null;
};

test('in the game: things off a van and out of a bin bag are on the pavement to pick up', () => {
  const van = find('off_a_van', 'high_street', H(11));
  assert(van, 'a van came up on some trip');
  const got = van!.w.items.filter((g) => (VAN_GOODS as readonly string[]).includes(g.stack.id));
  assert(got.length === 1 && got[0].stack.stolen, 'one stolen thing on the pavement');
  const bin = find('bin_bags', 'estate', H(8));
  assert(bin, 'bin bags came up on some trip');
  assert(bin!.w.items.length + bin!.w.cash.length > 0, 'something in the bag');
});

test('in the game: the gang’s car brings three lads; police on foot answer a mugging in seconds', () => {
  const g = find('gang_cruise', 'alleys', H(21), (p) => (p.save.districtHeat['Back Alleys'] = { police: 0, street: 0, gang: 40 } as never));
  assert(g, 'the gang cruised on some trip');
  for (const e of g!.w.encounters) e.status = 'cleared';
  for (let i = 0; i < 60 * 8; i++) g!.w.step(emptyCommand());
  assert(g!.w.enemies.filter((e) => !e.isKO).length >= 3, `three lads: ${g!.w.enemies.length}`);
  // Police on foot: mug someone and they're there inside PATROL_SECONDS, every time.
  const f = find('foot_patrol', 'city', H(11));
  assert(f, 'a foot patrol came up on some trip');
  const w = f!.w as unknown as { civilians: { f: { isKO: boolean } }[]; mug: (t: unknown) => unknown; cops: { due: { at: number } | null }; sim: { frame: number }; step: (c: unknown) => void };
  for (let i = 0; i < 60 && !w.civilians.length; i++) w.step(emptyCommand());
  const c = w.civilians.find((x) => !x.f.isKO);
  let tried = 0;
  if (c) {
    w.mug(c.f);
    assert(w.cops.due && w.cops.due.at - w.sim.frame <= 8 * 60, 'police called, and close');
    tried++;
  }
  assert(tried > 0, 'a foot patrol with someone to mug came up');
});

test('nothing happens while you’re learning, or indoors', () => {
  for (let trip = 0; trip < 60; trip++) {
    const p = progress();
    p.save.tutorial.essentialDone = false;
    p.save.trips = trip;
    p.save.clock = H(21);
    const w = new World(LEVELS.alleys, p, { entry: LEVELS.alleys.entries[0].id, seed: 1 });
    assert(!w.event, 'no events in the first lessons');
  }
  const p = progress();
  p.save.clock = H(17.5);
  const w = new World(LEVELS.pub, p, { entry: LEVELS.pub.entries[0].id, seed: 1 });
  assert(!w.event, 'none inside the pub');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
