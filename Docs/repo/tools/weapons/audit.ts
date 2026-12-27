/**
 * Weapons audit: every weapon, light and heavy, against someone standing still at a range of distances.
 * Prints where each swing first stops landing (its real reach), how long it takes to land, damage, and damage a
 * second against a fists baseline. `npx tsx tools/weapons/audit.ts`.
 */
import { defaultAppearance } from '../../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../../src/character/Character';
import { WEAPONS, WEAPON_IDS, type WeaponId } from '../../src/combat/Weapons';
import { emptyCommand, type AttackButton } from '../../src/input/Commands';
import { newSave, Progress } from '../../src/progress/Progress';
import { LEVELS } from '../../src/world/levels';
import { World } from '../../src/world/World';

const street = LEVELS.high_street;
const progress = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));

export interface Swing { landed: boolean; frame: number; damage: number; busy: number }

/** One swing at someone standing still `dist` metres in front. */
export function swing(weapon: WeaponId | null, button: AttackButton, dist: number): Swing {
  const p = progress();
  const w = new World(street, p, { entry: street.entries[0].id, seed: 3, civilians: false });
  const me = w.player;
  me.pos.x = 40;
  me.pos.z = 0;
  me.facing = 1;
  if (weapon) me.equipWeapon(weapon);
  const them = w.spawnEnemy('thug', 40 + dist, 0);
  them.facing = -1;
  // Stood still (a dummy's brain), but still on the other side.
  (w as unknown as { standStill(f: unknown): void }).standStill(them);
  them.team = 'enemy';
  // Nobody else about (the street has its own people standing where we test).
  for (const f of w.sim.fighters) if (f !== me && f !== them) f.pos.x += 500;
  const before = them.vitals.health;
  let landed = -1;
  let damage = 0;
  w.sim.bus.on('hit:landed', ({ attacker, target, damage: d }) => {
    if (attacker === me && target === them && landed < 0) {
      landed = w.sim.frame;
      damage = d;
    }
  });
  const start = w.sim.frame;
  const cmd = emptyCommand();
  cmd.pressed[button] = true;
  w.step(cmd);
  let busy = 0;
  for (let i = 0; i < 90; i++) {
    // Keep them where they were put until the swing has had its chance (they'd otherwise walk on from the spawn).
    if (landed < 0) {
      them.pos.x = 40 + dist;
      them.pos.z = 0;
    }
    w.step(emptyCommand());
    if (me.state === 'attack') busy = i + 2;
  }
  void before;
  return { landed: landed >= 0, frame: landed >= 0 ? landed - start : -1, damage, busy };
}

/** The nearest range a swing still lands at (from 0.5 m out). */
function nearOf(weapon: WeaponId | null, button: AttackButton): number {
  for (let d = 0.5; d <= 2.6; d += 0.05) if (swing(weapon, button, d).landed) return d;
  return -1;
}

function reachOf(weapon: WeaponId | null, button: AttackButton): number {
  let last = 0;
  for (let d = 0.5; d <= 2.6; d += 0.05) if (swing(weapon, button, d).landed) last = d;
  return last;
}

if (process.argv[1]?.endsWith('audit.ts')) {
  const rows: string[] = [];
  const fist = swing(null, 'lp', 0.8);
  const fistH = swing(null, 'hp', 0.8);
  console.log(`fists: jab ${fist.damage} dmg at frame ${fist.frame}, busy ${fist.busy}; heavy ${fistH.damage} at ${fistH.frame}, busy ${fistH.busy}; reach ${reachOf(null, 'lp').toFixed(2)} / ${reachOf(null, 'hp').toFixed(2)}`);
  console.log('weapon          stated   light: reach  hit@  dmg  busy  dps |  heavy: reach  hit@  dmg  busy  dps');
  for (const id of WEAPON_IDS) {
    const d = WEAPONS[id];
    const out = [id.padEnd(15), d.light.reach.toFixed(2).padStart(6)];
    for (const b of ['lp', 'hp'] as AttackButton[]) {
      const r = reachOf(id, b);
      const near = nearOf(id, b);
      const s = swing(id, b, Math.max(near, Math.min(r, 0.8)));
      out.push(` ${near.toFixed(2)}-`);
      const dps = s.landed ? (s.damage / Math.max(1, s.busy)) * 60 : 0;
      out.push(`   ${r.toFixed(2).padStart(5)}  ${String(s.frame).padStart(4)} ${String(Math.round(s.damage)).padStart(4)} ${String(s.busy).padStart(5)} ${dps.toFixed(0).padStart(4)}`);
    }
    rows.push(out.join(''));
  }
  console.log(rows.join('\n'));
}
