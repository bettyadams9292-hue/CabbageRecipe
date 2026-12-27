/**
 * Mugging, out of World.ts: who you can mug, what they hand over or fight for, who saw it, have-a-go heroes, the
 * 999 call, and the odds behind all of it (exported here and from World as before). World keeps `mug` and
 * reads who's been mugged, and what a fighter-back is carrying, through `mugs`.
 */
import { type ArchetypeId, GRUNT_NAMES } from '../ai/archetypes';
import { type CharacterAppearance } from '../character/Appearance';
import { SIM_HZ } from '../core/constants';
import { Fighter } from '../fighter/Fighter';
import { ITEMS } from '../items/items';
import { HEAT, KNOWN_FACE_HEAT } from '../progress/heat';
import { CivilianBrain } from './civilians';
import { PATROL_CALL, PATROL_SECONDS } from './events';
import { ARREST_HEAT } from './robbery';
import { ADDICT_WALLET_MAX, resistShift } from './streetFolk';
import type { EventBus } from '../core/EventBus';
import type { Rng } from '../core/Rng';
import type { Simulation } from '../core/Simulation';
import type { ItemStack } from '../items/Inventory';
import type { Progress } from '../progress/Progress';
import type { Arena } from './Arena';
import type { LevelDef } from './LevelTypes';
import type { Police } from './Police';
import type { CashPickup, GroundItem, Interactable, WorldEvents } from './World';

/** Police heat for mugging someone in the street (handed over or not); street heat is HEAT.mug.street. */
export const MUG_HEAT = HEAT.mug.police;
/** More police heat for each person who saw it (they'll describe you). */
export const MUG_WITNESS_HEAT = HEAT.witness.police;
/** Putting down someone who only fought for their own stuff, or stepped in to help: assault. */
export const ASSAULT_HEAT = HEAT.assault.police;

/**
 * The chance someone rings the police: more witnesses, and the worse the locals think of you (street heat), the
 * likelier; once the police already want you here (ARREST_HEAT) it's certain.
 */
export function policeCallChance(witnesses: number, street: number, police: number): number {
  if (police >= ARREST_HEAT) return 1;
  return Math.min(0.9, (witnesses > 0 ? 0.12 + witnesses * 0.14 : 0.04) + street / 250);
}

/** Someone steady on the street stepping in to help: likelier the worse the locals think of you. */
export function heroChance(street: number): number {
  return Math.min(0.65, 0.3 + street / 250);
}

/** What a passer-by is seen wearing that's worth anything (it raises the odds they'll fight for it). */
export function valuablesOf(a: CharacterAppearance): string[] {
  const out: string[] = [];
  if (a.accessories.includes('chain')) out.push(a.chainColour === 'gold' ? 'chain_gold' : 'chain_silver');
  if (a.accessories.includes('watch')) out.push('watch_basic');
  if (a.accessories.includes('ring')) out.push('ring_signet');
  if (a.accessories.includes('earring')) out.push('earring_silver');
  return out;
}

/**
 * What you actually get off someone you mug: a roll for each pocket, not everything they own. Most have a wallet
 * with a few quid in it; some a phone; worn jewellery almost never comes off (one cheap piece at most, gold
 * rarely). And a street that's just been worked (`streak`: muggings here in the last MUG_MEMORY seconds) gives up
 * less: people keep their wallets in, more of them have nothing on them. So mugging is a desperate few quid,
 * never a way to fund the game (docs/ECONOMY.md).
 */
export function mugHaul(next: () => number, a: CharacterAppearance, streak: number): { items: string[]; cash: number } {
  const fall = 1 / (1 + 0.6 * streak);
  if (next() < Math.min(0.75, 0.12 + 0.18 * streak)) return { items: [], cash: next() < 0.5 ? Math.round(1 + next() * 3) : 0 };
  const items: string[] = [];
  const cash = next() < 0.8 ? Math.round((3 + next() * 22) * fall) : 0;
  if (next() < 0.25 * fall) items.push('phone_cheap');
  const worn = valuablesOf(a).sort((x, y) => (ITEMS[x]?.value ?? 0) - (ITEMS[y]?.value ?? 0))[0];
  if (worn && next() < (worn === 'chain_gold' || worn === 'ring_signet' ? 0.05 : 0.12) * fall) items.push(worn);
  return { items, cash };
}

/**
 * Whether someone you're mugging fights for it, 0–1: by temper (the nervy hand it over, the steady won't), a bit
 * more for a man, more for something worth fighting for, less once you're a known face (your level).
 */
export function mugResistChance(temper: 'nervy' | 'nosy' | 'steady', male: boolean, worth: number, level: number): number {
  const base = temper === 'nervy' ? 0.12 : temper === 'nosy' ? 0.38 : 0.6;
  const v = base + (male ? 0.1 : -0.12) + Math.min(0.15, worth / 1200) - Math.min(0.2, Math.max(0, level - 3) * 0.02);
  return Math.max(0.05, Math.min(0.85, v));
}

/** What mugging needs from World. */
export interface MuggingWorld {
  readonly level: LevelDef;
  readonly progress: Progress;
  readonly arena: Arena;
  readonly sim: Simulation;
  readonly player: Fighter;
  readonly events: EventBus<WorldEvents>;
  readonly lootRng: Rng;
  readonly civilians: { f: Fighter; brain: CivilianBrain }[];
  readonly cash: CashPickup[];
  readonly archetypeOf: { set(f: Fighter, a: string): unknown };
  /** The police: a 999 call books them in. */
  readonly cops: Police;
  readonly inFight: boolean;
  readonly duel: unknown;
  readonly locked: boolean;
  /** Police on foot today (a street event): calls answered in seconds. */
  readonly footPatrol: boolean;
  /** Payday: wallets fuller (a street event). */
  readonly mugCashMult: number;
  /** The next key for something on the floor. */
  itemSeq(): number;
  dropOnGround(stack: ItemStack, x: number, z: number): GroundItem;
  turnHostile(f: Fighter, archetype?: ArchetypeId): void;
}

export class Mugging {
  constructor(private readonly w: MuggingWorld) {}

  /** People you've already mugged (they're running, or they've had their go). */
  readonly mugged = new WeakSet<Fighter>();
  /** What a passer-by who fought back had on them: dropped when you put them down. */
  readonly mugLoot = new Map<Fighter, { items: string[]; cash: number }>();
  readonly assaulted = new WeakSet<Fighter>();
  knownSaid = false;

  /**
   * Someone close enough to mug, when there's nothing else to use: out of a fight, on foot, and only people
   * walking about or stood (not anyone already running from trouble).
   */
  findMuggable(): Interactable | null {
    const p = this.w.player;
    if (this.w.inFight || this.w.duel || this.w.locked || this.w.progress.save.property.riding) return null;
    let best: Fighter | null = null;
    let bd = 1.05;
    for (const c of this.w.civilians) {
      if (this.mugged.has(c.f) || c.brain.activity === 'flee' || c.f.isKO) continue;
      const d = Math.hypot(c.f.pos.x - p.pos.x, (c.f.pos.z - p.pos.z) * 1.2);
      if (d >= bd || this.w.arena.lineBlocked(p.pos.x, p.pos.z, c.f.pos.x, c.f.pos.z)) continue;
      best = c.f;
      bd = d;
    }
    if (!best) return null;
    const a = best.appearance;
    const him = a.body === 'female' ? 'her' : 'him';
    // You don't know what's in their pockets till you try.
    const label = `Mug ${him}`;
    return { kind: 'mug', x: best.pos.x, z: best.pos.z, label, target: best };
  }

  /**
   * Mug a passer-by. They either hand it all over and leg it (what they're wearing and their wallet, dropped at
   * their feet, marked stolen), or square up and fight for it, and you get it off them when they're down. Either
   * way it's heat (MUG_HEAT), and everyone about sees it.
   */
  mug(target: Fighter): { resisted: boolean; items: string[]; cash: number } | null {
    const i = this.w.civilians.findIndex((c) => c.f === target);
    if (i < 0 || this.mugged.has(target)) return null;
    const c = this.w.civilians[i];
    const p = this.w.player;
    const rng = this.w.lootRng;
    const a = target.appearance;
    const male = a.body !== 'female';
    const streak = this.w.progress.mugStreak(this.w.level.district);
    let { items, cash } = mugHaul(() => rng.next(), a, streak);
    cash = Math.round(cash * this.w.mugCashMult);
    // An addict's got nothing worth having.
    if (c.brain.kind === 'addict') {
      items = [];
      cash = Math.min(cash, ADDICT_WALLET_MAX);
    }
    this.w.progress.noteMugging(this.w.level.district);
    // What they're seen wearing makes them likelier to fight, whatever they'd actually hand over.
    const worth = valuablesOf(a).reduce((t, id) => t + (ITEMS[id]?.value ?? 0), 0) + cash;
    const resisted = rng.next() < Math.max(0.05, Math.min(0.9, mugResistChance(c.brain.temper, male, worth, this.w.progress.save.level) + resistShift(c.brain.kind)));
    this.mugged.add(target);
    // Who saw it (before they scatter): each one is someone who'll describe you.
    const witnesses = this.w.civilians.filter((o) => o !== c && !o.f.isKO && Math.abs(o.f.pos.x - target.pos.x) < 9);
    const wasKnown = this.w.progress.heatIn().street >= KNOWN_FACE_HEAT;
    // A street that's just been worked notices quicker: each mugging here in a while adds half again.
    const again = 1 + 0.5 * streak;
    const heat = Math.round((HEAT.mug.police + witnesses.length * HEAT.witness.police) * again);
    const h = this.w.progress.addHeatOf({ police: heat, street: Math.round((HEAT.mug.street + witnesses.length * HEAT.witness.street) * again) });
    this.w.progress.logCrime('mugging');
    target.facing = p.pos.x < target.pos.x ? -1 : 1;
    const say = (f: Fighter, lines: string[]) => this.w.events.emit('enemy:say', { fighter: f, text: lines[Math.floor(rng.next() * lines.length)], kind: 'taunt' });
    if (resisted) {
      this.squareUp(c, c.brain.temper === 'steady' && male ? 'brawler' : 'thug', { items, cash });
      say(target, male ? ['You what? Come on then!', 'Try it, pal.', 'Not a chance. Come on!', 'You picked the wrong one.'] : ['Get your hands off me!', 'Try it. Go on.', 'Not a chance!']);
    } else {
      // Handed over: dropped at their feet, and they're off.
      const dir = target.pos.x >= p.pos.x ? 1 : -1;
      items.forEach((id, k) => this.w.dropOnGround(this.w.progress.newStack(id, 1, { stolen: true }), target.pos.x - dir * 0.35 + (k - items.length / 2) * 0.3, target.pos.z + 0.12 * (k % 2)));
      this.w.cash.push({ key: `c${this.w.itemSeq()}`, x: target.pos.x - dir * 0.2, z: target.pos.z - 0.1, amount: cash, def: null });
      c.brain.bolt(p.pos.x, this.w.sim.frame);
      say(target, ['Alright! Take it, take it!', 'Don’t hurt me, here!', 'Have it! Just have it!', 'Fine! It’s yours!']);
    }
    // A have-a-go hero: someone steady and close by won't just stand and watch.
    const hero = witnesses.find((o) => o.brain.temper === 'steady' && o.f.appearance.body !== 'female' && !this.mugged.has(o.f) && Math.abs(o.f.pos.x - p.pos.x) < 7);
    let stepped: Fighter | null = null;
    if (hero && rng.next() < heroChance(h.street)) {
      stepped = hero.f;
      this.mugged.add(hero.f);
      this.squareUp(hero, 'brawler', { items: [], cash: Math.round(5 + rng.next() * 20) });
      say(hero.f, ['Oi! Leave them alone!', 'Pick on someone your own size!', 'Not on my street, pal.', 'Right, you. Come here.']);
    }
    // Someone rings the police.
    let police: number | null = null;
    if (!this.w.cops.due && rng.next() < Math.min(1, policeCallChance(witnesses.length, h.street, h.police) + (this.w.footPatrol ? PATROL_CALL : 0))) {
      const wanted = h.police >= ARREST_HEAT;
      police = this.w.footPatrol ? PATROL_SECONDS : Math.round(wanted ? 12 : 20 + rng.next() * 15);
      this.w.cops.due = { at: this.w.sim.frame + police * SIM_HZ, count: wanted ? 3 : 2 };
      this.w.cops.spawned = false;
    }
    for (const o of this.w.civilians) if (Math.abs(o.f.pos.x - target.pos.x) < 9) o.brain.react(target.pos.x, this.w.sim.frame);
    this.w.events.emit('mug', { name: target.name, resisted, items, cash, heat, witnesses: witnesses.length, hero: stepped?.name ?? null, police, known: !wasKnown && h.street >= KNOWN_FACE_HEAT });
    return { resisted, items, cash };
  }

  /** A passer-by off the street and into a fight: their walking pace goes, they fight at full speed, with a name. */
  private squareUp(c: { f: Fighter; brain: CivilianBrain }, arch: ArchetypeId, loot: { items: string[]; cash: number }): void {
    const f = c.f;
    c.brain.release();
    const i = this.w.civilians.indexOf(c);
    if (i >= 0) this.w.civilians.splice(i, 1);
    f.stats.removeModifier('stroll');
    f.stats.removeModifier('civ_hurry');
    this.w.turnHostile(f, arch);
    this.w.archetypeOf.set(f, 'mugged');
    this.mugLoot.set(f, loot);
    const names = f.appearance.body === 'female' ? GRUNT_NAMES.female : GRUNT_NAMES.male;
    (f as { name: string }).name = names[f.id % names.length];
  }
}
