/** Who's who on the street (world/streetFolk.ts): decent folk, hard lads and addicts after money or gear. */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { emptyCommand } from '../src/input/Commands';
import { newSave, Progress } from '../src/progress/Progress';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { ADDICT_WALLET_MAX, folkKind, folkMix, GIFT_STREET_HEAT, resistShift } from '../src/world/streetFolk';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const progress = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.tutorial.essentialDone = true;
  return p;
};
const use = () => ({ ...emptyCommand(), use: true, pressed: { ...emptyCommand().pressed, use: true } }) as never;

console.log('Street folk');

test('rough districts have more addicts and hard lads, the town more decent folk', () => {
  const count = (d: string) => {
    const n = { ordinary: 0, decent: 0, rough: 0, addict: 0 };
    for (let i = 0; i < 1000; i++) n[folkKind(d, (i + 0.5) / 1000)]++;
    return n;
  };
  const rough = count('Hollins'), town = count('City Centre');
  assert(rough.addict > town.addict * 2 && rough.rough > town.rough && town.decent > rough.decent, JSON.stringify({ rough, town }));
  assert(town.ordinary > 600 && rough.ordinary > 450, 'most people are just people');
  assert(folkMix('Hollins').addict > 0.1, 'addicts on the estates');
  assert(resistShift('rough') > 0 && resistShift('addict') < 0, 'hard lads fight back, addicts don’t');
});

/** A street with an addict near you. */
function withAddict(seed: number) {
  const street = LEVELS.estate;
  const p = progress();
  const w = new World(street, p, { entry: street.entries[0].id, seed });
  for (const e of w.encounters) e.status = 'cleared';
  for (let i = 0; i < 120 && !w.civilians.length; i++) w.step(emptyCommand());
  const c = w.civilians[0];
  if (!c) return null;
  c.brain.kind = 'addict';
  w.player.pos.x = c.f.pos.x - 4;
  w.player.pos.z = c.f.pos.z;
  return { p, w, c };
}

test('an addict who sees you comes over, asks, and you can answer them', () => {
  let ok = false;
  for (let seed = 1; seed < 20 && !ok; seed++) {
    const s = withAddict(seed);
    if (!s) continue;
    const { p, w, c } = s;
    const said: string[] = [];
    w.events.on('enemy:say', (e) => { if (e.fighter === c.f) said.push(e.text); });
    let asked: string | null = null;
    w.events.on('addict:ask', (e) => (asked = e.name));
    for (let i = 0; i < 60 * 6 && w.interactable?.kind !== 'addict'; i++) w.step(emptyCommand());
    if (w.interactable?.kind !== 'addict') continue;
    assert(Math.hypot(c.f.pos.x - w.player.pos.x, c.f.pos.z - w.player.pos.z) < 1.6, 'came right up to you');
    for (let i = 0; i < 60 * 3; i++) w.step(emptyCommand());
    assert(said.length > 0, 'asked for something');
    w.step(use());
    assert(asked, 'USE answers them');
    p.save.cash.pocket = 20;
    const street0 = p.heatIn().street;
    p.addHeatOf({ street: 10 });
    assert(w.addictGive(5) && p.save.cash.pocket === 15, 'gave a fiver');
    assert(p.heatIn().street === Math.max(0, street0 + 10 + GIFT_STREET_HEAT), 'the street thinks a bit better of you');
    assert(!c.brain.seek, 'and they leave you be');
    for (let i = 0; i < 60 * 4; i++) w.step(emptyCommand());
    assert(w.interactable?.kind !== 'addict', 'not asked again');
    ok = true;
  }
  assert(ok, 'an addict came over on some seed');
});

test('tell them to jog on and they go; mug one and there’s next to nothing on them', () => {
  let ok = false;
  for (let seed = 1; seed < 20 && !ok; seed++) {
    const s = withAddict(seed);
    if (!s) continue;
    const { w, c } = s;
    for (let i = 0; i < 60 * 6 && w.interactable?.kind !== 'addict'; i++) w.step(emptyCommand());
    if (w.interactable?.kind !== 'addict') continue;
    w.step(use());
    w.addictRefuse();
    assert(!c.brain.seek && !w.addictTalking, 'gone');
    const r = w.mug(c.f);
    assert(r && r.items.length === 0 && r.cash <= ADDICT_WALLET_MAX, `nothing worth having: ${JSON.stringify(r)}`);
    ok = true;
  }
  assert(ok, 'ran on some seed');
});

test('a new game’s first lessons have only ordinary people about', () => {
  const p = progress();
  p.save.tutorial.essentialDone = false;
  const w = new World(LEVELS.estate, p, { entry: LEVELS.estate.entries[0].id, seed: 4 });
  for (let i = 0; i < 600; i++) w.step(emptyCommand());
  assert(w.civilians.every((c) => c.brain.kind === 'ordinary'), w.civilians.map((c) => c.brain.kind).join());
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
