/** Walking up into a junction turns you into the side street, no USE needed (World.turnIn). */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { emptyCommand } from '../src/input/Commands';
import { newSave, Progress } from '../src/progress/Progress';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { isJunction } from '../src/world/sideStreets';
import { CIVILIAN_DENSITY } from '../src/world/civilians';
import { SIDE_STREETS } from '../src/world/sideStreets';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const progress = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  for (const f of ['boss_gaffer', 'boss_sully', 'boss_ratcatcher', 'boss_dunc', 'has_stadium_key', 'has_vip_pass']) p.save.flags[f] = true;
  return p;
};

console.log('Turning into side streets');

const junctions = Object.values(LEVELS).flatMap((l) => l.exits.filter(isJunction).map((e) => ({ l, e })));

test(`every junction (${junctions.length}): walk up into the mouth and you turn in`, () => {
  assert(junctions.length >= 20, 'found the junctions');
  for (const { l, e } of junctions) {
    const p = progress();
    const w = new World(l, p, { entry: l.entries[0].id, seed: 1, civilians: false });
    for (const en of w.encounters) en.status = 'cleared';
    for (const en of w.enemies) en.knockOut();
    w.player.pos.x = e.x;
    w.player.pos.z = w.arena.bounds.minZ + 0.6;
    let to: string | null = null;
    w.events.on('area:exit', (ev) => (to = ev.to));
    const c = emptyCommand();
    c.moveZ = -1;
    for (let i = 0; i < 60 && !to; i++) w.step(c);
    assert(to === e.to, `${l.id} x ${e.x}: turned into ${to} (wanted ${e.to})`);
  }
});

test('brushing past a junction along the pavement doesn’t take you in', () => {
  const { l, e } = junctions[0];
  const w = new World(l, progress(), { entry: l.entries[0].id, seed: 1, civilians: false });
  for (const en of w.encounters) en.status = 'cleared';
  w.player.pos.x = e.x - 3;
  w.player.pos.z = w.arena.bounds.minZ;
  let to: string | null = null;
  w.events.on('area:exit', (ev) => (to = ev.to));
  const c = emptyCommand();
  c.moveX = 1;
  for (let i = 0; i < 90; i++) w.step(c);
  assert(!to, `walked past (${to})`);
});

test('side streets have people about', () => {
  for (const id of Object.keys(SIDE_STREETS)) assert((CIVILIAN_DENSITY as Record<string, number>)[id] > 0, `${id} has nobody`);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
