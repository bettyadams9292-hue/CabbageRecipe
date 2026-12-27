/**
 * Pussying out of a fight, out of World.ts: whether you can, its price (a share of the cash on you, rolled per
 * fight on its own dice), throwing the money down and legging it, and the lads you ran from scrambling for it
 * and drifting off. World passes `bail`, `canBail` and `bailOut` through; `inFight` stays on World.
 */
import { endGrapple } from '../combat/Grapple';
import { Rng } from '../core/Rng';
import { SIM_HZ } from '../core/constants';
import { Fighter } from '../fighter/Fighter';
import { type CommandFrame, emptyCommand } from '../input/Commands';
import { HEAT } from '../progress/heat';
import type { AttackTokens } from '../ai/AttackTokens';
import type { EventBus } from '../core/EventBus';
import type { Simulation } from '../core/Simulation';
import type { Progress } from '../progress/Progress';
import type { Arena } from './Arena';
import type { CashPickup, EncounterState, WorldEvents } from './World';

/** Pussying out of a fight (World.bailOut): what it cost you. */
export type BailResult = { ok: true; dropped: number; grudge: boolean; share: number } | { ok: false; reason: string };
/**
 * Share of the cash on you that you throw down to get away: rolled once per fight between these (so the button
 * can tell you what it'll cost), never the same twice in a row.
 */
export const BAIL_MIN = 0.25;
export const BAIL_MAX = 0.6;

/** What running off needs from World. */
export interface BailWorld {
  readonly progress: Progress;
  readonly arena: Arena;
  readonly sim: Simulation;
  readonly player: Fighter;
  readonly events: EventBus<WorldEvents>;
  readonly lootRng: Rng;
  readonly tokens: AttackTokens;
  readonly cash: CashPickup[];
  readonly encounters: readonly EncounterState[];
  readonly activeEncounter: EncounterState | null;
  readonly activeBoss: Fighter | null;
  readonly police: readonly Fighter[];
  readonly duel: unknown;
  readonly inFight: boolean;
  readonly brains: { delete(f: Fighter): boolean };
  /** Who's been mugged and fought back: their loot goes when they wander off. */
  readonly mugs: { readonly mugLoot: { delete(f: Fighter): boolean } };
  enemies: Fighter[];
  /** The next key for something on the floor. */
  itemSeq(): number;
}

export class Bail {
  constructor(private readonly w: BailWorld) {}

  /** Pussying out: you sprint off, they go for the money you threw down, then drift off. */
  bail: { dir: number; until: number; crew: Set<Fighter>; doneAt: number } | null = null;

  /** Can you pussy out right now? Not from a boss, the police, a duel or a spar; not on the floor or held. */
  canBail(): { ok: true; cost: number; share: number } | { ok: false; reason: string } {
    const p = this.w.player;
    if (!this.w.inFight) {
      // A new fight rolls a new price for running from it.
      this.bailShare = null;
      return { ok: false, reason: 'There’s nobody to run from' };
    }
    if (this.w.activeBoss || this.w.encounters.some((e) => e.status === 'active' && e.boss)) return { ok: false, reason: 'No running from a boss. Stand and fight.' };
    if (this.w.duel) return { ok: false, reason: 'You agreed to this one: see it through' };
    if (this.w.police.some((e) => !e.isKO)) return { ok: false, reason: 'You can’t pay off the police' };
    if (p.isKO || !p.isFree) return { ok: false, reason: 'Get up first' };
    const pocket = this.w.progress.save.cash.pocket;
    if (this.bailShare === null) {
      let share = this.lastBailShare;
      // Never the same as last time (to the nearest 5%), so it's a gamble every time.
      for (let i = 0; i < 6 && Math.abs(share - this.lastBailShare) < 0.05; i++) share = Math.round((BAIL_MIN + this.bailRng.next() * (BAIL_MAX - BAIL_MIN)) * 100) / 100;
      this.bailShare = this.lastBailShare = share;
    }
    const share = this.bailShare;
    return { ok: true, share, cost: pocket > 0 ? Math.max(1, Math.round(pocket * share)) : 0 };
  }

  /** This fight's price for running (a share of the cash on you), rolled the first time it's asked for. */
  private bailShare: number | null = null;
  private lastBailShare = 0;
  /** Its own dice, so running away never changes what fights drop. */
  private readonly bailRng = new Rng(0x5eed);

  /**
   * Pussy out: throw down a share of the cash on you (BAIL_MIN–BAIL_MAX, rolled per fight) and leg it. They go for the money instead of
   * you, and you sprint off the screen. With nothing on you they let you go, but the district remembers: its next
   * fight comes at you twice as hard (grudgeKey). The fight is called off and starts again when you come back.
   */
  bailOut(): BailResult {
    const can = this.canBail();
    if (!can.ok) return can;
    const p = this.w.player;
    const frame = this.w.sim.frame;
    const e = this.w.activeEncounter;
    // Everyone in it: the fight's own lads, anyone close, and anyone at all who's after you.
    const crew = new Set<Fighter>(this.w.enemies.filter((f) => !f.isKO && (e?.enemies.includes(f) || Math.abs(f.pos.x - p.pos.x) < 12 || f.target === p)));
    // Anyone of theirs holding someone (one of your crew) lets go: they're after the money now.
    for (const f of crew) if (f.grapple) endGrapple(f.grapple.role === 'holder' ? f : f.grapple.partner, this.w.sim.bus, 'release');
    // Run away from them: from the middle of the crowd, or towards the open side if they're all one way.
    const mid = [...crew].reduce((a, f) => a + f.pos.x, 0) / Math.max(1, crew.size);
    const b = this.w.arena.bounds;
    let dir = p.pos.x >= mid ? 1 : -1;
    if ((dir > 0 && b.maxX - p.pos.x < 3) || (dir < 0 && p.pos.x - b.minX < 3)) dir = -dir;
    const dropped = can.cost;
    if (dropped > 0) {
      this.w.progress.save.cash.pocket -= dropped;
      // Scattered behind you, between you and them: notes and coins, out of your reach.
      const piles = Math.min(6, Math.max(2, Math.ceil(dropped / 15)));
      let left = dropped;
      for (let i = 0; i < piles; i++) {
        const amount = i === piles - 1 ? left : Math.max(1, Math.round(dropped / piles));
        left -= amount;
        if (amount <= 0) continue;
        const x = Math.max(b.minX + 0.3, Math.min(b.maxX - 0.3, p.pos.x - dir * (1.1 + i * 0.35) + (this.w.lootRng.next() - 0.5) * 0.4));
        const z = Math.max(b.minZ + 0.2, Math.min(b.maxZ - 0.2, p.pos.z + (this.w.lootRng.next() - 0.5) * 1.2));
        this.w.cash.push({ key: `c${this.w.itemSeq()}`, x, z, amount, def: null, bait: true });
      }
    }
    // Their crew don't forget it: a bit for running, a lot for running with nothing for them.
    this.w.progress.addHeatOf(dropped > 0 ? HEAT.bail : HEAT.bailBroke);
    // The fight's off; it'll be waiting when you come back (after they've finished with your money).
    if (e) {
      e.status = 'waiting';
      e.wave = 0;
      e.enemies = [];
      e.retryAt = frame + 8 * SIM_HZ;
    }
    this.w.arena.lock = null;
    for (const f of crew) this.w.tokens.release(f);
    p.stats.removeModifier('bail_run');
    p.stats.addModifier({ id: 'bail_run', source: 'bail', stat: 'moveSpeedMult', mul: 1.7 });
    this.bail = { dir, until: frame + Math.round(2.6 * SIM_HZ), crew, doneAt: frame + 7 * SIM_HZ };
    // Nobody body-blocks the way out: you run through anyone in your path (a lad on the side you ran to stood in
    // front of you, both pushing, and you were stuck on him).
    p.ghost = true;
    this.w.events.emit('bail', { dropped, grudge: dropped === 0 });
    const share = can.share;
    this.bailShare = null;
    return { ok: true, dropped, grudge: dropped === 0, share };
  }

  /** One of the crew you ran from: after the nearest of your money, then wandering off the other way. */
  scrambleCommand(f: Fighter, frame: number): CommandFrame | null {
    if (!this.bail || !this.bail.crew.has(f) || f.isKO) return null;
    let best: CashPickup | null = null;
    let bd = Infinity;
    for (const c of this.w.cash) {
      if (!c.bait) continue;
      const d = Math.hypot(c.x - f.pos.x, c.z - f.pos.z);
      if (d < bd) {
        bd = d;
        best = c;
      }
    }
    if (best && bd < 0.45) {
      // Pocketed: gone.
      this.w.cash.splice(this.w.cash.indexOf(best), 1);
      return emptyCommand();
    }
    if (best) {
      const dx = best.x - f.pos.x;
      const dz = best.z - f.pos.z;
      const n = Math.max(1e-6, Math.hypot(dx, dz));
      return { ...emptyCommand(), moveX: dx / n, moveZ: dz / n, run: bd > 1.2 };
    }
    // Money's gone: off they go, away from where you ran.
    return frame < this.bail.doneAt ? { ...emptyCommand(), moveX: -this.bail.dir } : emptyCommand();
  }

  /** Once they've had the money and wandered off, they're gone (no loot: you didn't beat them). */
  endScramble(frame: number): void {
    const b = this.bail;
    if (!b || frame < b.doneAt) return;
    for (const f of b.crew) {
      this.w.mugs.mugLoot.delete(f);
      this.w.sim.remove(f);
      this.w.brains.delete(f);
      this.w.tokens.release(f);
      this.w.enemies = this.w.enemies.filter((x) => x !== f);
    }
    // Whatever they didn't get to is swept up with them.
    for (let i = this.w.cash.length - 1; i >= 0; i--) if (this.w.cash[i].bait) this.w.cash.splice(i, 1);
    this.w.player.stats.removeModifier('bail_run');
    this.w.player.ghost = false;
    this.bail = null;
  }
}
