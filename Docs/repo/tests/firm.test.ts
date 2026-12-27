/** The Firm in the pub: fighters for hire sat and stood about like people, never in a table, and gone once hired. */
import { LEVELS } from '../src/world/levels';
import { World } from '../src/world/World';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { emptyCommand } from '../src/input/Commands';
import { hireCompanion } from '../src/companions/companions';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const fresh = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.cash.pocket = 5000;
  return p;
};

console.log('The Firm');
test('sat on chairs or stood in pairs, none against the wall, none in a table, and you can reach every one', () => {
  const w = new World(LEVELS.pub, fresh(), { entry: 'door', seed: 1, civilians: false });
  const firm = [...w.npcs].filter(([s]) => s.id === 'recruit');
  assert(firm.length >= 10, `${firm.length} for hire`);
  for (const [s, f] of firm) {
    assert(f.pos.z > 1, `${s.tab} out on the floor (z ${f.pos.z.toFixed(2)})`);
    if (s.npc?.pose === 'sit') assert(f.activity && f.activity.startsWith('sit') && f.anchored, `${s.tab} sat`);
    else assert(!w.arena.blocked(f.pos.x, f.pos.z, 0.3), `${s.tab} stood clear of the furniture`);
    assert(!w.arena.blocked(s.x, s.z, 0.3), `${s.tab}: the spot you talk to them from is clear`);
  }
  const talkers = firm.filter(([s]) => s.npc?.pose === 'talk');
  for (let i = 0; i + 1 < talkers.length; i += 2) assert(talkers[i][1].facing === 1 && talkers[i + 1][1].facing === -1, 'pairs face each other');
});
test('hired: their seat empties even if the room isn’t rebuilt, and they come with you', () => {
  const p = fresh();
  const w = new World(LEVELS.pub, p, { entry: 'door', seed: 1, civilians: false });
  const [s, f] = [...w.npcs].find(([x]) => x.id === 'recruit' && x.tab === 'danny')!;
  assert(hireCompanion(p, 'danny').ok, 'hired');
  for (let i = 0; i < 40; i++) w.step(emptyCommand());
  assert(!w.npcs.has(s) && !w.sim.fighters.includes(f), 'no longer one of the Firm');
  assert(!w.stations.includes(s), 'nothing to hire there now');
  assert(w.sim.fighters.some((x) => x.team === 'player' && x.name.includes('Jabs')), 'with you');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
