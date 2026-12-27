/** Benches you can sit on (World.seats / sitDown / standUp): on the street and on the Metro platform. */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { emptyCommand } from '../src/input/Commands';
import { newSave, Progress } from '../src/progress/Progress';
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const progress = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
const use = () => ({ ...emptyCommand(), use: true }) as never;

console.log('Seats');

for (const id of ['high_street', 'metro_high_street', 'boxing_gym']) {
  test(`${id}: walk up to a bench, sit, rest, and get up by moving`, () => {
    const lvl = LEVELS[id];
    const bench = lvl.props.find((p) => p.kind === 'bench' && !p.turned)!;
    const p = progress();
    p.save.needs.energy = 40;
    const w = new World(lvl, p, { entry: lvl.entries[0].id, seed: 2, civilians: false });
    for (const e of w.encounters) e.status = 'cleared';
    w.player.pos.x = bench.x + 0.5;
    w.player.pos.z = bench.z + 0.7;
    w.step(emptyCommand());
    assert(w.interactable?.kind === 'seat' && w.interactable.label === 'Sit down', `offered a seat: ${JSON.stringify(w.interactable?.label)}`);
    w.step(use());
    assert(w.sitting && w.player.activity === 'sit', 'sat down');
    assert(Math.abs(w.player.pos.x - bench.x) < 0.01 && Math.abs(w.player.pos.z - (bench.z + 0.15)) < 0.01, 'on the bench itself');
    for (let i = 0; i < 60 * 10; i++) w.step(emptyCommand());
    assert(w.sitting && Math.abs(w.player.pos.x - bench.x) < 0.01, 'stays sat');
    assert(p.save.needs.energy > 42, `rests (${p.save.needs.energy.toFixed(1)})`);
    assert(w.interactable?.kind === 'seat' && w.interactable.label === 'Wait or get up', 'USE says Wait or get up');
    const c = emptyCommand();
    c.moveX = 1;
    w.step(c);
    assert(!w.sitting && w.player.activity === null && !w.player.anchored, 'up again');
    for (let i = 0; i < 30; i++) w.step(c);
    assert(w.player.pos.x > bench.x + 0.3, 'and walking');
  });
}

test('USE again asks to wait or get up; standUp gets you up; a hit gets you up', () => {
  const lvl = LEVELS.high_street;
  const bench = lvl.props.find((p) => p.kind === 'bench')!;
  const p = progress();
  const w = new World(lvl, p, { entry: lvl.entries[0].id, seed: 2, civilians: false });
  for (const e of w.encounters) e.status = 'cleared';
  w.player.pos.x = bench.x;
  w.player.pos.z = bench.z + 0.6;
  w.step(emptyCommand());
  w.step(use());
  assert(w.sitting, 'sat');
  let asked = 0;
  w.events.on('seat:wait', () => asked++);
  w.step(use());
  assert(w.sitting && asked === 1, 'USE asked (wait or get up) and kept you sat');
  w.standUp();
  assert(!w.sitting, 'Get up stood you up');
  w.step(emptyCommand());
  w.step(use());
  assert(w.sitting, 'sat again');
  w.spawnEnemy('thug', w.player.pos.x + 1.5, w.player.pos.z);
  for (let i = 0; i < 60 * 3 && w.sitting; i++) w.step(emptyCommand());
  assert(!w.sitting, 'a fight gets you up');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
