/** Street trouble scaled to your stage (world/encounterScale.ts): how often, how hard, and money kept. */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { emptyCommand } from '../src/input/Commands';
import { ARCHETYPES } from '../src/ai/archetypes';
import { BOSSES } from '../src/ai/bosses';
import { LEVELS } from '../src/world/levels';
import { World, fightIsOn } from '../src/world/World';
import { ambushChance } from '../src/travel/onFoot';
import { OPTIONAL_CHANCE, levelCap, optionalChance, payScale, scaledWave, storyStage, waveCap } from '../src/world/encounterScale';
import type { LevelDef } from '../src/world/LevelTypes';

let passed = 0;
let failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, msg: string): asserts c { if (!c) throw new Error(msg); }
const fresh = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.tutorial.essentialDone = true;
  return p;
};
const beat = (p: Progress, n: number) => Object.values(BOSSES).slice(0, n).forEach((b) => p.set(b.flag));

test('your stage is the bosses you have put down', () => {
  const p = fresh();
  assert(storyStage(p) === 0, 'new game is stage 0');
  beat(p, 3);
  assert(storyStage(p) === 3, `three bosses: ${storyStage(p)}`);
});

test('optional fights come round more often as you go on', () => {
  for (let i = 1; i < OPTIONAL_CHANCE.length; i++) assert(OPTIONAL_CHANCE[i] >= OPTIONAL_CHANCE[i - 1], 'chance goes down a stage');
  const def = (LEVELS as Record<string, LevelDef>).residential.encounters.find((e) => e.id === 'garages')!;
  const count = (stage: number) => { let n = 0; for (let t = 0; t < 400; t++) if (fightIsOn(def, 'residential', t, stage)) n++; return n / 400; };
  const early = count(0);
  const late = count(9);
  assert(early > 0.15 && early < 0.35, `stage 0: on ${Math.round(early * 100)}% of visits`);
  assert(late === 1, `well in: on ${Math.round(late * 100)}% of visits`);
  // A fight with a chance of its own keeps it.
  const lockIn = (LEVELS as Record<string, LevelDef>).pub.encounters.find((e) => e.chance !== undefined)!;
  let a = 0, b = 0;
  for (let t = 0; t < 300; t++) { if (fightIsOn(lockIn, 'pub', t, 0)) a++; if (fightIsOn(lockIn, 'pub', t, 9)) b++; }
  assert(a === b, 'the lock-in changed with stage');
});

test('early street trouble is lighter lads, two at most', () => {
  const wave = [{ archetype: 'hooded' as const }, { archetype: 'knifeman' as const }, { archetype: 'thug' as const }];
  const w0 = scaledWave(wave, 0);
  assert(w0.length === 2, `stage 0 wave of ${w0.length}`);
  for (const e of w0) assert(ARCHETYPES[e.archetype].level <= levelCap(0), `${e.archetype} level ${ARCHETYPES[e.archetype].level} at stage 0`);
  const w5 = scaledWave(wave, 5);
  assert(w5.length === 3 && w5[1].archetype === 'knifeman', 'later on, the fight as designed');
  assert(waveCap(1) <= waveCap(2) && levelCap(0) < levelCap(3), 'the caps grow');
});

test('every optional fight on the first streets is within the caps at the start', () => {
  for (const id of ['estate', 'residential', 'high_street', 'leisure', 'tanner_footpath']) {
    const lv = (LEVELS as Record<string, LevelDef>)[id];
    for (const e of lv.encounters.filter((x) => x.optional)) for (const w of e.waves) {
      const s = scaledWave(w.enemies, 0);
      assert(s.length <= 2 && s.every((x) => ARCHETYPES[x.archetype].level <= 2), `${id}/${e.id}: ${s.map((x) => x.archetype)}`);
    }
  }
});

test('a visit is worth the same on average: rarer fights pay more', () => {
  for (let st = 0; st < 8; st++) assert(Math.abs(optionalChance(st) * payScale(st) - 1) < 1e-9, `stage ${st}`);
});

test('the optional fight in the World: lighter at the start, paid up', () => {
  const p = fresh();
  const lv = (LEVELS as Record<string, LevelDef>).residential;
  // Find a trip it's on at stage 0.
  const def = lv.encounters.find((e) => e.id === 'garages')!;
  let trip = 0;
  while (!fightIsOn(def, 'residential', trip, 0)) trip++;
  p.save.trips = trip;
  const w = new World(lv, p, { entry: lv.entries[0].id, seed: 3, civilians: false });
  const st = w.encounters.find((e) => e.def.id === 'garages')!;
  assert(st.status === 'waiting', 'it should be on this trip');
  w.player.pos.x = def.triggerX + 1;
  for (let i = 0; i < 5 && st.status === 'waiting'; i++) w.step(emptyCommand());
  const kinds = st.enemies.map((f) => (w as unknown as { archetypeOf: Map<unknown, keyof typeof ARCHETYPES> }).archetypeOf.get(f)!);
  assert(st.enemies.length <= 2 && kinds.every((a) => ARCHETYPES[a].level <= 2), `spawned ${kinds}`);
  const pocket = p.save.cash.pocket;
  for (const f of st.enemies) { f.vitals.health = 0; f.knockOut(); }
  for (let i = 0; i < 120 && st.status !== 'cleared'; i++) w.step(emptyCommand());
  assert(st.status === 'cleared', 'didn’t clear');
  const paid = p.save.cash.pocket - pocket;
  assert(paid >= Math.round(def.reward.cash * 0.5 * payScale(0)) - 1, `paid £${paid}`);
});

test('being jumped on the way is rarer at the start', () => {
  const p = fresh();
  const early = ambushChance(p, 'residential');
  beat(p, 8);
  const late = ambushChance(p, 'residential');
  assert(early > 0 && early < late * 0.5, `early ${early.toFixed(3)} late ${late.toFixed(3)}`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
