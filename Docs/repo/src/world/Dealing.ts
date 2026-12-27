/**
 * The drug trade on the street, out of World.ts: the rival dealer working a rough street (his look and spot,
 * taxing him, running him off, his mates, what drops when he's down) and the punters among the passers-by
 * (who's after what, selling to them, and the plain-clothes ones). World keeps its public methods (rival,
 * taxDealer, runOffDealer, punters) and passes them through to this.
 */
import { type ArchetypeId, ARCHETYPES } from '../ai/archetypes';
import { dealingOpen, dealsOnYou, type Drug, DRUG_DEFS, DRUGS, recordSale, SALE_HEAT, streetPrice, takeFromPockets, undercoverChance } from '../business/dealing';
import { competition, type Dealer, dealerIn, rivalIn, takeCorner, taxOffer } from '../business/streetDealers';
import { type CharacterAppearance, randomAppearance } from '../character/Appearance';
import { Rng } from '../core/Rng';
import { SIM_HZ } from '../core/constants';
import { getStyle } from '../data/styles';
import { Fighter } from '../fighter/Fighter';
import { spotIn, stripAreaOf } from '../jobs/jobs';
import { hash01 } from '../realty/catalogue';
import { defaultAttributes } from '../stats/Stats';
import { onStrip, stripIndex } from './strip';
import type { FighterAI } from '../ai/FighterAI';
import type { Archetype } from '../ai/archetypes';
import type { CivilianBrain } from './civilians';
import type { EventBus } from '../core/EventBus';
import type { Simulation } from '../core/Simulation';
import type { ItemStack } from '../items/Inventory';
import type { Progress } from '../progress/Progress';
import type { Arena } from './Arena';
import type { LevelDef } from './LevelTypes';
import type { Brain, CashPickup, GroundItem, Interactable, WorldEvents } from './World';

/** About this share of passers-by are punters, when you've got something to sell. */
export const PUNTER_SHARE = 0.3;

/** What the drug trade needs from World. */
export interface DealingWorld {
  readonly level: LevelDef;
  readonly progress: Progress;
  readonly arena: Arena;
  readonly sim: Simulation;
  readonly player: Fighter;
  readonly events: EventBus<WorldEvents>;
  readonly lootRng: Rng;
  readonly civilians: readonly { f: Fighter; brain: CivilianBrain }[];
  readonly enemies: Fighter[];
  readonly cash: CashPickup[];
  readonly brains: { set(f: Fighter, b: Brain): unknown };
  readonly archetypeOf: { set(f: Fighter, a: string): unknown };
  /** People you've mugged: no sale to them. */
  readonly mugged: { has(f: Fighter): boolean };
  /** Someone on this street with a job for you. */
  readonly jobGiver: { f: Fighter } | null;
  readonly inFight: boolean;
  readonly locked: boolean;
  readonly duel: unknown;
  /** Plain clothes more likely (a street event). */
  readonly undercoverBoost: number;
  /** Police on their way: when, and how many. */
  policeDue: { at: number; count: number } | null;
  policeSpawned: boolean;
  nextId(): number;
  /** The next key for something on the floor. */
  itemSeq(): number;
  say(f: Fighter, lines: readonly string[]): void;
  standSpot(x: number, i: number): { x: number; z: number };
  standStill(f: Fighter): void;
  spawnEnemy(id: ArchetypeId, x: number, z: number): Fighter;
  enemyBrain(f: Fighter, a: Archetype): FighterAI;
  dropOnGround(stack: ItemStack, x: number, z: number): GroundItem;
}

export class Dealing {
  constructor(private readonly w: DealingWorld) {}

  /** Whoever's dealing on this street: him, his mates once he's called them, and how it's going. */
  rival: { f: Fighter; d: Dealer; mates: { f: Fighter; arch: ArchetypeId }[]; hostile: boolean; done: boolean } | null = null;

  /** A rough street with a rival dealer working it: he stands against a wall, a purple £ over his head. */
  setUpDealer(): void {
    const id = this.w.level.id;
    const p = this.w.progress;
    if (!onStrip(id) || this.w.level.deep || !p.save.tutorial.essentialDone || !rivalIn(p, this.w.level.district)) return;
    const d = dealerIn(p, this.w.level.district);
    const r = new Rng(Math.floor(hash01(`dealerlook:${this.w.level.district}:${p.save.trips >> 2}`) * 1e6) + 11);
    let x = spotIn(id, () => r.next());
    // Not on top of someone with a job.
    if (this.w.jobGiver && Math.abs(this.w.jobGiver.f.pos.x - x) < 4) x += x > this.w.jobGiver.f.pos.x ? 4 : -4;
    const spot = this.w.standSpot(x, 0);
    const look: CharacterAppearance = { ...randomAppearance(() => r.next(), 'male'), top: r.next() < 0.6 ? 'hoodie' : 'puffer', topColour: r.next() < 0.5 ? '#1b1d22' : '#2b2e35', accessories: r.next() < 0.6 ? ['cap'] : [] };
    const f = new Fighter({ id: this.w.nextId(), name: d.name, team: 'neutral', attributes: defaultAttributes(Math.min(14, 4 + Math.floor(p.save.level / 2))), style: getStyle('street'), x: spot.x, z: spot.z, appearance: look });
    f.tag = 'Dealer';
    f.facing = f.pos.x > this.w.player.pos.x ? -1 : 1;
    this.w.sim.add(f);
    this.w.standStill(f);
    this.rival = { f, d, mates: [], hostile: false, done: false };
  }

  /** Lean on him: he pays a cut, or squares up. */
  taxDealer(): { paid: number } | { fights: true } | null {
    const r = this.rival;
    if (!r || r.hostile || r.f.isKO) return null;
    const out = taxOffer(this.w.progress, this.w.level.district, this.w.lootRng.next());
    if ('paid' in out) {
      this.w.say(r.f, ['Alright, alright. Here. Now leave it.', 'Fine. Same time next week, yeah?', 'Take it. Don’t make a habit of it.']);
      this.w.events.emit('cash', { amount: out.paid });
    } else this.dealerSquareUp(['Tax? From me? Lads!', 'You’re having a laugh. Get him.', 'Wrong corner, mate.']);
    return out;
  }

  /** Run him off: he and his mates have it out with you. */
  runOffDealer(): void {
    const r = this.rival;
    if (!r || r.hostile || r.f.isKO) return;
    this.w.progress.addHeatOf({ street: 2 });
    this.dealerSquareUp(['My corner. Always has been. Lads!', 'Come on then!', 'You want it? Take it off me.']);
  }

  private dealerSquareUp(lines: readonly string[]): void {
    const r = this.rival;
    if (!r || r.hostile) return;
    r.hostile = true;
    this.w.say(r.f, lines);
    const arches: ArchetypeId[] = ['thug', 'hooded', 'runner'];
    for (let i = 0; i < r.d.mates; i++) {
      const sp = this.w.standSpot(r.f.pos.x + (i ? 1.4 : -1.4), i + 1);
      // His mates come out of the doorway behind him.
      const m = this.w.spawnEnemy(arches[i % arches.length], sp.x, sp.z);
      r.mates.push({ f: m, arch: arches[i % arches.length] });
    }
    r.f.team = 'enemy';
    this.w.brains.set(r.f, this.w.enemyBrain(r.f, { ...ARCHETYPES.brawler }));
    this.w.archetypeOf.set(r.f, 'brawler');
    this.w.enemies.push(r.f);
    for (const c of this.w.civilians) c.brain.react(this.w.player.pos.x, this.w.sim.frame);
  }

  /** He's down: the stash and his cash on the floor, the corner yours. */
  update(): void {
    const r = this.rival;
    if (!r || !r.hostile || r.done || !r.f.isKO) return;
    r.done = true;
    const at = r.f.pos;
    let k = 0;
    for (const drug of DRUGS) {
      const n = r.d.stock[drug];
      if (n > 0) this.w.dropOnGround(this.w.progress.newStack(DRUG_DEFS[drug].dealItem, n, { stolen: true }), at.x + (k++ - 1) * 0.35, at.z + 0.2);
    }
    this.w.cash.push({ key: `c${this.w.itemSeq()}`, x: at.x, z: at.z - 0.15, amount: r.d.cash, def: null });
    takeCorner(this.w.progress, this.w.level.district);
    this.w.progress.logCrime('assault');
    this.w.events.emit('dealer:down', { name: r.f.name, district: this.w.level.district });
  }

  /** About this share of passers-by are punters, when you've got something to sell. */
  private served = new WeakSet<Fighter>();
  private soldHere = false;

  /** Is this passer-by after something, and what? Fixed for the person and the trip. */
  private punterWants(f: Fighter, have: Record<Drug, number>): { drug: Drug; qty: number } | null {
    if (this.served.has(f) || this.w.mugged.has(f)) return null;
    const h = (salt: string) => hash01(`punter:${f.id}:${this.w.progress.save.trips}:${salt}`);
    if (h('is') >= PUNTER_SHARE) return null;
    const east = this.east();
    // What they're after: weed most, pills next, coke more the further east you are.
    const weights: Record<Drug, number> = { weed: 0.5, pills: 0.3, coke: 0.2 + 0.04 * east };
    const want = DRUGS.filter((d) => have[d] > 0);
    if (!want.length) return null;
    const total = want.reduce((n, d) => n + weights[d], 0);
    let r = h('drug') * total;
    let drug = want[0];
    for (const d of want) {
      if (r < weights[d]) {
        drug = d;
        break;
      }
      r -= weights[d];
    }
    return { drug, qty: Math.min(have[drug], 1 + Math.floor(h('qty') * 3)) };
  }

  /** How far east this street is (strip steps past the estate). */
  east(): number {
    return Math.max(0, stripIndex(stripAreaOf(this.w.level.id)) - stripIndex('estate'));
  }

  /** Punters about (for the badges over their heads). */
  punters(): Fighter[] {
    if (!dealingOpen(this.w.progress) || this.w.inFight || this.w.level.deep) return [];
    const have = dealsOnYou(this.w.progress);
    if (!DRUGS.some((d) => have[d] > 0)) return [];
    return this.w.civilians.filter((c) => c.brain.activity !== 'flee' && !c.f.isKO && this.punterWants(c.f, have)).map((c) => c.f);
  }

  /** A punter close enough to sell to, when you're carrying something they want. */
  findPunter(): Interactable | null {
    const p = this.w.player;
    if (!dealingOpen(this.w.progress) || this.w.inFight || this.w.duel || this.w.locked || this.w.progress.save.property.riding) return null;
    const have = dealsOnYou(this.w.progress);
    if (!DRUGS.some((d) => have[d] > 0)) return null;
    let best: { f: Fighter; drug: Drug; qty: number } | null = null;
    let bd = 1.1;
    for (const c of this.w.civilians) {
      if (c.brain.activity === 'flee' || c.f.isKO) continue;
      const d = Math.hypot(c.f.pos.x - p.pos.x, (c.f.pos.z - p.pos.z) * 1.2);
      if (d >= bd || this.w.arena.lineBlocked(p.pos.x, p.pos.z, c.f.pos.x, c.f.pos.z)) continue;
      const w = this.punterWants(c.f, have);
      if (!w) continue;
      best = { f: c.f, ...w };
      bd = d;
    }
    if (!best) return null;
    const each = streetPrice(this.w.progress, best.drug, this.w.level.district, this.east(), competition(this.w.progress, this.w.level.district));
    const dd = DRUG_DEFS[best.drug];
    const what = best.qty > 1 ? `${best.qty} ${dd.dealPlural}` : dd.dealName.toLowerCase();
    return { kind: 'deal', x: best.f.pos.x, z: best.f.pos.z, label: `Sell: ${what} £${each * best.qty}`, target: best.f, drug: best.drug, qty: best.qty, price: each * best.qty };
  }

  /** Sell to a punter: the money, a bit of XP, heat, and now and then it's the police. */
  sellTo(it: Extract<Interactable, { kind: 'deal' }>): void {
    const p = this.w.progress;
    const c = this.w.civilians.find((x) => x.f === it.target);
    if (!c || this.served.has(it.target)) return;
    if (!takeFromPockets(p, DRUG_DEFS[it.drug].dealItem, it.qty)) return;
    this.served.add(it.target);
    const h = p.heatIn();
    const undercover = this.w.lootRng.next() < Math.min(0.9, undercoverChance(h.police) * this.w.undercoverBoost);
    p.addHeatOf({ police: SALE_HEAT.police * it.qty, street: SALE_HEAT.street * it.qty }, this.w.level.district);
    if (!this.soldHere || undercover) p.logCrime('dealing', this.w.level.district);
    this.soldHere = true;
    if (undercover) {
      // Plain clothes: the money's evidence, and the van's round the corner.
      this.w.say(it.target, ['Police! Stay where you are!', 'You’re nicked, son. Hands where I can see them.', 'Wrong customer, mate. Police!']);
      p.addHeatOf({ police: 25 }, this.w.level.district);
      this.w.policeDue = { at: this.w.sim.frame + 3 * SIM_HZ, count: 2 };
      this.w.policeSpawned = false;
      c.brain.bolt(this.w.player.pos.x, this.w.sim.frame);
    } else {
      p.addCash(it.price);
      recordSale(p, it.drug, it.qty, it.price, this.w.level.district);
      const levels = p.addXp(2 * it.qty);
      if (levels > 0) {
        this.w.player.stats.level = p.save.level;
        this.w.events.emit('level:up', { level: p.save.level });
      }
      this.w.say(it.target, ['Cheers, mate.', 'Sound. Same again next week?', 'Nice one.', 'Lovely. Keep it quiet, yeah?']);
    }
    this.w.events.emit('deal:sold', { drug: it.drug, qty: it.qty, price: undercover ? 0 : it.price, undercover });
  }
}
