/** Weapons make sense: they hit along their length, buttons say what they do, blades are an offence, stolen stays stolen. */
import { readFileSync } from 'node:fs';
import { WEAPONS, WEAPON_IDS } from '../src/combat/Weapons';
import { weaponItemId } from '../src/items/items';
import { book } from '../src/world/custody';
import { swing } from '../tools/weapons/audit';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { emptyCommand } from '../src/input/Commands';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const progress = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));

console.log('Weapons');
test('every weapon lands on someone stood close, and out at the end of its reach', () => {
  const bad: string[] = [];
  for (const id of WEAPON_IDS) {
    for (const b of ['lp', 'hp'] as const) {
      if (!swing(id, b, 0.6).landed) bad.push(`${id} ${b} close`);
      if (!swing(id, b, WEAPONS[id].light.reach + 0.4).landed) bad.push(`${id} ${b} at reach`);
    }
  }
  assert(!bad.length, bad.join(', '));
});
test('a long weapon hits along its shaft (a pole at arm’s length), not only with its tip', () => {
  for (const id of ['pole', 'pool_cue', 'road_sign', 'rake', 'garden_fork'] as const) assert(swing(id, 'lp', 0.7).landed, id);
});
test('nicked with a blade on you: it’s taken, and it’s a charge; a bat you own is left alone', () => {
  const p = progress();
  p.save.held = p.newStack(weaponItemId('knife'), 1, {});
  p.giveItem(weaponItemId('machete'));
  p.giveItem(weaponItemId('baseball_bat'));
  const b = book(p);
  assert(b.charges.some((c) => c.crime === 'bladed_article'), `charges: ${b.charges.map((c) => c.crime)}`);
  assert(!p.save.held && !p.save.inventory.some((s) => s.id === weaponItemId('machete')), 'blades taken');
  assert(p.save.inventory.some((s) => s.id === weaponItemId('baseball_bat')), 'the bat is yours');
  assert(p.save.police.seized.some((s) => s.id === weaponItemId('knife')), 'into the property store');
  const clean = progress();
  assert(!book(clean).charges.some((c) => c.crime === 'bladed_article'), 'no blade, no charge');
});
test('a stolen weapon you drop or throw is still stolen where it lands', () => {
  for (const id of ['baseball_bat', 'brick'] as const) {
    const p = progress();
    const street = LEVELS.high_street;
    const w = new World(street, p, { entry: street.entries[0].id, seed: 3, civilians: false });
    const me = w.player;
    me.pos.x = 40;
    me.facing = 1;
    p.save.held = p.newStack(weaponItemId(id), 1, { stolen: true });
    me.equipWeapon(id);
    // A fight on, but nobody near enough to grab: GRAB drops the bat, throws the brick.
    w.spawnEnemy('thug', 47, 0);
    w.step(emptyCommand());
    const before = w.items.length;
    const cmd = emptyCommand();
    cmd.pressed.grab = true;
    w.step(cmd);
    for (let i = 0; i < 70; i++) w.step(emptyCommand());
    const landed = w.items.slice(before).find((it) => it.stack.id === weaponItemId(id)) ?? w.items.find((it) => it.stack.id === weaponItemId(id));
    assert(landed, `${id} landed`);
    assert(landed!.stack.stolen, `${id} still stolen`);
  }
});
test('the touch buttons say what they do with a weapon in hand', () => {
  const t = readFileSync('src/ui/TouchControls.ts', 'utf8');
  assert(t.includes("say('grab', w ? (w.throwable ? 'Throw' : 'Drop') : 'Grab')") && t.includes("say('lp', w ? 'Swing' : 'Punch')"), 'captions');
  assert(readFileSync('src/Game.ts', 'utf8').includes('this.touch.setWeapon('), 'kept up to date');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
