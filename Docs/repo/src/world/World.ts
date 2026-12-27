import { MANHUNT_ARRIVE, MANHUNT_ON_SCENE } from '../progress/policeForce';
import { optionalChance, payScale, scaledArchetype, scaledWave, storyStage, waveCap } from './encounterScale';
import { greeting, repIn, tierOf } from '../progress/reputation';
import { CELL } from './interiors';
import { metroVisit, tickMetro, trainAt } from '../travel/metro';
import { streetSolids } from '../city/street';
import { atmOpen, bankOf } from '../money/atm';
import { doorX } from '../city/doorSpots';
import { BODY_RADIUS } from '../core/constants';
import { BOSS_DAMAGE_TAKEN, ENEMY_DAMAGE_TAKEN, fightStrength, SECOND_WIND } from './fightTuning';
import { ARCHETYPES, GRUNT_NAMES, NAMED_GRUNTS, archetypeAppearance, type Archetype, type ArchetypeId } from '../ai/archetypes';
import { AttackTokens } from '../ai/AttackTokens';
import { BOSSES, type BossDef, type BossPhase } from '../ai/bosses';
import { DummyBrain } from '../ai/DummyBrain';
import { FighterAI } from '../ai/FighterAI';
import { randomAppearance, sparringPartnerAppearance, type CharacterAppearance, type HairStyle, type TopStyle } from '../character/Appearance';
import { clockOf, hourOf, minuteOfDay } from './clock';
import { ADDICT_SHARE, HAPPY_MULT, MATCH_CROWD, MATCH_ROUGH, MATCH_SCRAP, noteEvent, PAY_DAY_CASH, PAY_DAY_CROWD, rollEvent, SALE_MINUTES, SALE_MULT, SALE_NAMES, SALE_SHOPS, SUNDAY_CROWD, VAN_GOODS, type EventId } from './events';
import { hoursText, shutText } from './hours';
import { CivilianBrain } from './civilians';
import { Pedestrians, type PedestrianWorld } from './Pedestrians';
import { Duels, type DuelWorld } from './Duels';
import { Dealing, type DealingWorld } from './Dealing';
import { Jobs, type JobsWorld } from './Jobs';
import { CompanionBrain } from '../companions/brain';
import { COMPANIONS, companionGainXp, crewState, type CompanionDef } from '../companions/companions';
import type { CrewOrder } from '../companions/brain';
import { HomeBrain, HomeLife } from '../companions/home';
import { FIGHT_STYLES, PERSONALITIES, lineFor, type LineKind } from '../companions/personality';
import { applyCrewModifiers, companionFighter } from '../companions/crewFighter';
import { HitLedger, type Injury } from '../condition/condition';
import type { WeaponMods } from '../combat/weaponMods';
import { SPAR_SPOT } from '../training/gym';
import { hitSphereOf, resolveHit } from '../combat/CombatSystem';
import { move, startMove } from '../combat/MoveData';
import type { WeaponData, WeaponId } from '../combat/Weapons';
import { SIM_HZ } from '../core/constants';
import { EventBus } from '../core/EventBus';
import { Rng } from '../core/Rng';
import type { Bout } from '../fightclub/club';
import { gangMods, HEAT, huntChance } from '../progress/heat';
import { TIPOFF_SECONDS } from '../progress/cops';
import { Police, type PoliceWorld } from './Police';
import { Mugging, type MuggingWorld } from './Mugging';
import { Bail, type BailResult, type BailWorld } from './Bail';
import { ASSAULT_HEAT } from './Mugging';
import { Simulation } from '../core/Simulation';
import { getStyle } from '../data/styles';
import { Fighter } from '../fighter/Fighter';
import { emptyCommand, type CommandFrame } from '../input/Commands';
import { TutorialBrain, type LessonMode } from '../ai/TutorialBrain';
import type { ItemStack } from '../items/Inventory';
import { ITEMS, weaponItemId } from '../items/items';
import { hash01 } from '../realty/catalogue';
import { isJunction, JUNCTION_GAP } from './sideStreets';
import { ADDICT_ASK_EVERY, ADDICT_ASKS, ADDICT_GAVE_UP, ADDICT_GIVE_UP, ADDICT_NOTICE, ADDICT_PRICE_SHARE, ADDICT_SCORED, ADDICT_SPURNED, ADDICT_THANKS, DECENT_HELP, DECENT_LINES, GIFT_STREET_HEAT, ROUGH_LINES } from './streetFolk';
import { competition } from '../business/streetDealers';
import { dealingOpen, dealsOnYou, streetPrice, type Drug } from '../business/dealing';
import { objectiveOf, timeLeft, type ActiveJob, type Job, type JobPaid } from '../jobs/jobs';
import { onStrip } from './strip';
import { BOOST_COOLDOWN, BOOSTS_PER_BOSS, BOOSTS_PER_FIGHT, HOTBAR_COOLDOWN, hotbarView, refillHotbar, type HotbarSlot } from '../items/hotbar';
import { bossDropValue, lootTableFor, rollLoot } from '../items/loot';
import type { AreaId, Progress } from '../progress/Progress';
import { defaultAttributes } from '../stats/Stats';
import { Arena, type Obstacle } from './Arena';
import { gateNeeds, lockedMessage } from './gates';
import {
  propBox,
  propHalf,
  type PropDef,
  type BreakableDef,
  type ContainerDef,
  type EncounterDef,
  type ExitDef,
  type GateDef,
  type LeverDef,
  type LevelDef,
  type PickupDef,
  type StationDef,
} from './LevelTypes';

export const PLAYER_ID = 1;
const INTERACT_RANGE = 1.35;
/** Steps of pushing up into a junction's mouth before you turn in (about a fifth of a second). */
export const TURN_PUSH = 12;
/** Energy a second while you sit on a bench (needs are 0–100). */
export const SEAT_REST = 0.35;
/** What someone sat at a table does, a while at a time (World.updateNpcLife). */
const SIT_LIFE = ['sit_drink', 'sit_talk', 'sit', 'sit_phone', 'sit_drink', 'sit_arms', 'sit_back'] as const;
const CASH_RANGE = 0.75;
const ENEMY_CLEAR_FRAMES = 150;
const DEFEAT_DELAY = 150;
const SEARCH_FRAMES = 30;
/** Containers with random loot refill every this many trips. */
export const CONTAINER_REFILL_TRIPS = 6;
/** Max things lying about in one area; the oldest junk is cleared first. */
const MAX_GROUND_ITEMS = 40;

export interface WorldEvents {
  /** `seam`: you walked over the line into the next district; there is no door and no fade (see strip.ts). */
  'area:exit': { to: AreaId; entry: string; seam?: boolean };
  'area:locked': { text: string };
  'encounter:start': { id: string; boss: BossDef | null };
  /** You pussied out: `dropped` thrown down (0 = none on you, so they'll remember you). */
  bail: { dropped: number; grudge: boolean };
  'hotbar:used': { slot: HotbarSlot };
  /** A district you ran from with nothing on you: this fight comes at you twice as hard. */
  grudge: { district: string };
  'encounter:wave': { id: string; wave: number; of: number };
  'encounter:cleared': { id: string; cash: number; xp: number; optional: boolean; secondWind?: boolean };
  'boss:phase': { boss: BossDef; phase: BossPhase };
  /** `items`: what went in your pockets; `worth`: what all the drops would sell for. */
  'boss:defeated': { boss: BossDef; first: boolean; cash: number; xp: number; items: string[]; left: string[]; worth: number };
  cash: { amount: number };
  'item:picked': { name: string; qty: number; rarity: string; stolen: boolean };
  'item:full': { name: string };
  'item:held': { name: string };
  searched: { label: string; found: string[] };
  broken: { label: string };
  secret: { label: string };
  unlock: { text: string };
  'level:up': { level: number };
  'gate:opened': { label: string };
  station: { id: StationDef['id']; station: StationDef };
  /** Officers turned up: the one you'd talk to, whether you know him (from a bung before), and whether there's time for a word. */
  'police:arrive': { count: number; lead: string; known: 'bent' | 'straight' | null; talk: boolean; more?: boolean; manhunt?: boolean };
  /** Kerrigan's tipped you off: the police are waiting here, and you've this long to clear off. */
  'police:tipoff': { seconds: number };
  'alarm': { shop: string };
  'player:defeated': { byPolice: boolean };
  /** A fight left someone hurt: `who` is 'you' or a companion id. */
  'injury': { who: string; name: string; injuries: Injury[] };
  /** A companion levelled up. */
  'companion:level': { id: string; name: string; level: number };
  'companion:up': { name: string };
  /** A crew member says something (shown over their head). */
  'crew:say': { fighter: Fighter; name: string; text: string };
  /** An enemy shouts: a taunt, or the warning before jumping in. */
  'enemy:say': { fighter: Fighter; text: string; kind: 'taunt' | 'warn' };
  /** You mugged a passer-by: they handed it over and ran, or squared up. */
  mug: { name: string; resisted: boolean; items: string[]; cash: number; heat: number; witnesses: number; hero: string | null; police: number | null; known: boolean };
  /** You put down someone who was only defending themselves or someone else. */
  assault: { name: string; heat: number };
  /** The district's crew have come looking for you (gang heat). */
  'gang:hunt': { district: string; count: number; gang: number };
  /** You put down the lads they sent. */
  'gang:beaten': { district: string; gang: number };
  /** You walked into a district where people know your face from muggings. */
  'known:face': { district: string };
  /** Someone on the street has a job for you (src/jobs): Game shows what it is. */
  'job:offer': { job: Job; name: string };
  /** The job's moved on: you've done the hard part, now go back (`back`), or it's on the clock. */
  'job:step': { job: ActiveJob; text: string };
  /** Done and paid where it happened (a delivery, a deal, a street job). */
  'job:done': { paid: JobPaid; text: string };
  'job:failed': { text: string };
  /** A deal sold on the street (business/dealing.ts); `undercover`: the punter was police. */
  'deal:sold': { drug: Drug; qty: number; price: number; undercover: boolean };
  /** USE on a street dealer (business/streetDealers.ts): Game shows what you can do. */
  'dealer:talk': { name: string; district: string };
  'seat:sat': Record<string, never>;
  /** USE while sat on a bench: wait a while or get up. */
  'seat:wait': Record<string, never>;
  'addict:ask': { name: string };
  'folk:helped': { item: string; qty: number };
  /** You've put the street dealer down: his stash is on the floor and the corner's yours. */
  'dealer:down': { name: string; district: string };
  'duel:start': { kind: 'spar' | 'challenge' | 'club'; name: string };
  'duel:end': { kind: 'spar' | 'challenge' | 'club'; id: string; won: boolean; stopped: boolean; landed: number; blocked: number; seconds: number };
}

export interface EncounterState {
  def: EncounterDef;
  /** After you pussy out, it doesn't start again until this frame (they're busy with your money). */
  retryAt?: number;
  status: 'waiting' | 'active' | 'cleared';
  wave: number;
  enemies: Fighter[];
  boss: Fighter | null;
  bossDef: BossDef | null;
  phasesDone: number;
}

/** Anything lying on the ground: a weapon, food, a phone, a watch... */
export interface GroundItem {
  key: string;
  stack: ItemStack;
  x: number;
  z: number;
  /** Level pickup id (one-time pickups are remembered). */
  pickupId?: string;
  once?: boolean;
  /** Lands with a little bounce. */
  bornAt: number;
  /** A boss reward the save remembers (save.bossLoot): it is still here when you come back. */
  kept?: boolean;
}

export interface CashPickup {
  key: string;
  x: number;
  z: number;
  amount: number;
  /** Level pickup id, for one-time cash. */
  def: PickupDef | null;
  /** Thrown down when you pussied out: it's theirs now, you can't pick it back up. */
  bait?: boolean;
}

export { BAIL_MAX, BAIL_MIN, type BailResult } from './Bail';
export { ASSAULT_HEAT, heroChance, MUG_HEAT, MUG_WITNESS_HEAT, mugHaul, mugResistChance, policeCallChance, valuablesOf } from './Mugging';

export interface SecretSpot {
  key: string;
  def: PickupDef;
  x: number;
  z: number;
}

export interface Projectile {
  key: string;
  weapon: WeaponData;
  hits: number;
  thrower: Fighter;
  x: number;
  y: number;
  z: number;
  vx: number;
  spin: number;
  life: number;
  stolen?: boolean;
}

interface BreakableState {
  def: BreakableDef;
  hp: number;
  broken: boolean;
  obstacle: Obstacle;
  lastHitBy: number;
}

export type Interactable =
  | { kind: 'exit'; x: number; z: number; label: string; exit: ExitDef; locked: boolean; /** Shut for the night (world/hours.ts): "Shut. Opens at 08:00". */ shut?: string | null }
  | { kind: 'lever'; x: number; z: number; label: string; lever: LeverDef; done: boolean }
  | { kind: 'station'; x: number; z: number; label: string; station: StationDef; closed: boolean }
  | { kind: 'item'; x: number; z: number; label: string; item: GroundItem }
  | { kind: 'container'; x: number; z: number; label: string; container: ContainerDef; empty: boolean }
  | { kind: 'mug'; x: number; z: number; label: string; target: Fighter }
  | { kind: 'seat'; x: number; z: number; label: string; up: boolean }
  | { kind: 'addict'; x: number; z: number; label: string; target: Fighter }
  /** The passer-by with a job, or the person at the far end of yours (the debtor, the recipient, the buyer). */
  | { kind: 'job'; x: number; z: number; label: string; f: Fighter; role: 'giver' | 'target' }
  | { kind: 'dealer'; x: number; z: number; label: string; f: Fighter }
  /** A punter who'll buy deals off you (business/dealing.ts). */
  | { kind: 'deal'; x: number; z: number; label: string; target: Fighter; drug: Drug; qty: number; price: number };

/**
 * One area of the world running live: the level's collision, the player,
 * encounters and bosses, loot, containers, breakables, weapons on the
 * ground, gates, levers, exits, shopkeepers and hub stations. Every change
 * to progress goes through Progress, so rewards are paid once, items are
 * never duplicated and everything survives saving.
 */
/**
 * Is an optional fight with a `chance` on this trip? Rolled from the area, the fight and the trip number (not
 * the fight's own RNG), so a rebuild mid-visit keeps the answer and the next visit rolls again.
 */
export function fightIsOn(def: EncounterDef, area: string, trips: number, stage = Infinity): boolean {
  if (!def.optional) return true;
  // A fight with no chance of its own follows your stage (world/encounterScale.ts): rarer on the first streets.
  const chance = def.chance ?? optionalChance(stage);
  if (chance >= 1) return true;
  return hash01(`fight:${area}:${def.id}:${trips}`) < chance;
}

/** Whatever drives a fighter in this world. */
export type Brain = FighterAI | DummyBrain | CivilianBrain | CompanionBrain | LeaveBrain | TutorialBrain;

export class World {
  readonly sim: Simulation;
  readonly arena: Arena;
  readonly player: Fighter;
  readonly events = new EventBus<WorldEvents>();
  readonly tokens = new AttackTokens(2);
  readonly encounters: EncounterState[] = [];
  readonly items: GroundItem[] = [];
  readonly cash: CashPickup[] = [];
  readonly secrets: SecretSpot[] = [];
  readonly projectiles: Projectile[] = [];
  readonly breakables: BreakableState[] = [];
  /** Shopkeepers and other people standing at stations, by station id. */
  readonly npcs = new Map<StationDef, Fighter>();
  enemies: Fighter[] = [];
  /** What the player can interact with right now (for the prompt). */
  interactable: Interactable | null = null;
  /** Frames left of searching a container (the player stands still). */
  searching = 0;
  private searchTarget: ContainerDef | null = null;
  private brains = new Map<Fighter, Brain>();
  private archetypeOf = new Map<Fighter, string>();
  private koAt = new Map<Fighter, number>();
  private gateObstacles = new Map<string, Obstacle>();
  private nextId = 2;
  private exitRequested = false;
  private defeated = false;
  private defeatAt = -1;
  private edgePush = 0;
  private lockedMsgAt = -999;
  private itemSeq = 0;
  private lastX: number;
  private lootRng: Rng;
  /** The police: who's on the way, who's here, Kerrigan's tip-off, bungs (world/Police.ts). */
  private readonly cops = new Police(this.policeWorld());
  /** Bunged officers walking off: removed when they're out of sight. */
  private readonly leaving = new Map<Fighter, number>();
  /** This visit's stations: the level's, plus things that come and go (a parked bike). */
  readonly stations: StationDef[];

  /** Optional fights finished on this visit (so rebuilding the area doesn't re-arm them). */
  clearedOptional(): string[] {
    return this.encounters.filter((e) => e.def.optional && e.status === 'cleared').map((e) => e.def.id);
  }

  addStation(s: StationDef): void {
    this.stations.push(s);
  }

  /**
   * Something set down where someone may be standing (your bike as you get off it): not solid till nobody's in it,
   * then solid like anything else. `id` replaces an earlier one of the same id.
   */
  settleObstacle(id: string, x: number, z: number, hx: number, hz: number): void {
    this.clearObstacle(id);
    const o: Obstacle = { id, minX: x - hx, maxX: x + hx, minZ: z - hz, maxZ: z + hz, solid: false };
    this.arena.obstacles.push(o);
    this.settling.push(o);
  }

  clearObstacle(id: string): void {
    this.arena.obstacles = this.arena.obstacles.filter((o) => o.id !== id);
    this.settling = this.settling.filter((o) => o.id !== id);
  }

  private settling: Obstacle[] = [];

  /** Settle what nobody's standing in any more. */
  private settleObstacles(): void {
    for (let i = this.settling.length - 1; i >= 0; i--) {
      const o = this.settling[i];
      const r = BODY_RADIUS + 0.05;
      if (this.sim.fighters.some((f) => f.pos.x > o.minX - r && f.pos.x < o.maxX + r && f.pos.z > o.minZ - r && f.pos.z < o.maxZ + r)) continue;
      o.solid = true;
      this.settling.splice(i, 1);
    }
  }

  removeStation(id: string): void {
    for (let i = this.stations.length - 1; i >= 0; i--) if (this.stations[i].id === id) this.stations.splice(i, 1);
  }

  /** Mo, in the home gym. */
  sparPartner: Fighter | null = null;

  // ---- jobs (world/Jobs.ts; the jobs themselves are src/jobs) --------------------------------------------------

  private readonly jobs = new Jobs(this.jobsWorld());

  /** What Jobs needs from this world. */
  private jobsWorld(): JobsWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get level() {
        return w.level;
      },
      get progress() {
        return w.progress;
      },
      get sim() {
        return w.sim;
      },
      get player() {
        return w.player;
      },
      get events() {
        return w.events;
      },
      get civilians() {
        return w.civilians;
      },
      get enemies() {
        return w.enemies;
      },
      get brains() {
        return w.brains;
      },
      get archetypeOf() {
        return w.archetypeOf;
      },
      get leaving() {
        return w.leaving;
      },
      get inFight() {
        return w.inFight;
      },
      get rival() {
        return w.rival;
      },
      punters: () => w.punters(),
      nextId: () => w.nextId++,
      say: (f, lines) => w.say(f, lines),
      standSpot: (x, i) => w.standSpot(x, i),
      standStill: (f) => w.standStill(f),
      spawnEnemy: (id, x, z, weapon, name, look) => w.spawnEnemy(id, x, z, weapon, name, look),
      enemyBrain: (f, a) => w.enemyBrain(f, a),
      dropOnGround: (stack, x, z) => w.dropOnGround(stack, x, z),
      walkOff: (f) => w.walkOff(f),
    };
  }

  /** Who's at the far end of the job you're on, here: the one you're after and their mates. */
  get jobFolk(): Jobs['jobFolk'] {
    return this.jobs.jobFolk;
  }

  /** Someone on the street with a job for you (and whether they've said hello yet). */
  get jobGiver(): Jobs['jobGiver'] {
    return this.jobs.jobGiver;
  }

  /** The job you're on is here and not done: put them where they're meant to be. */
  setUpJob(): void {
    this.jobs.setUpJob();
  }

  /** Who to put a badge over: someone with a job, and who you're after (till they're down or it's done). */
  jobMarks(): { f: Fighter; kind: 'giver' | 'target' | 'punter' | 'dealer' }[] {
    return this.jobs.jobMarks();
  }

  /** A street job taken: they're off, and they won't be back on this trip. */
  giverTook(): void {
    this.jobs.giverTook();
  }


  /** Somewhere to stand along the back of the street, clear of what's there. */
  private standSpot(x: number, i: number): { x: number; z: number } {
    const b = this.arena.bounds;
    return this.freeSpot(x + (i === 0 ? 0 : (i % 2 ? 1 : -1) * (0.8 + Math.floor((i - 1) / 2) * 0.8)), b.minZ + 0.45 + (i ? 0.25 : 0));
  }

  /** Someone stood waiting: neutral, still, not in the fight (yet). */
  private standStill(f: Fighter): void {
    f.team = 'neutral';
    this.enemies = this.enemies.filter((e) => e !== f);
    this.tokens.release(f);
    const brain = new DummyBrain(f, this.sim.rng);
    brain.mode = 'stand';
    this.brains.set(f, brain);
  }

  private say(f: Fighter, lines: readonly string[]): void {
    this.events.emit('enemy:say', { fighter: f, text: lines[Math.floor(this.lootRng.next() * lines.length) % lines.length], kind: 'taunt' });
  }

  // ---- the drug trade: the rival dealer and the punters (world/Dealing.ts) ----------------------------------

  private readonly dealing = new Dealing(this.dealingWorld());

  /** What Dealing needs from this world: read through, with the police it can call. */
  private dealingWorld(): DealingWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get level() {
        return w.level;
      },
      get progress() {
        return w.progress;
      },
      get arena() {
        return w.arena;
      },
      get sim() {
        return w.sim;
      },
      get player() {
        return w.player;
      },
      get events() {
        return w.events;
      },
      get lootRng() {
        return w.lootRng;
      },
      get civilians() {
        return w.civilians;
      },
      get enemies() {
        return w.enemies;
      },
      get cash() {
        return w.cash;
      },
      get brains() {
        return w.brains;
      },
      get archetypeOf() {
        return w.archetypeOf;
      },
      get mugged() {
        return w.mugs.mugged;
      },
      get jobGiver() {
        return w.jobGiver;
      },
      get inFight() {
        return w.inFight;
      },
      get locked() {
        return w.locked;
      },
      get duel() {
        return w.duel;
      },
      get undercoverBoost() {
        return w.undercoverBoost;
      },
      get policeDue() {
        return w.cops.due;
      },
      set policeDue(d) {
        w.cops.due = d;
      },
      get policeSpawned() {
        return w.cops.spawned;
      },
      set policeSpawned(s: boolean) {
        w.cops.spawned = s;
      },
      nextId: () => w.nextId++,
      itemSeq: () => w.itemSeq++,
      say: (f, lines) => w.say(f, lines),
      standSpot: (x, i) => w.standSpot(x, i),
      standStill: (f) => w.standStill(f),
      spawnEnemy: (id, x, z) => w.spawnEnemy(id, x, z),
      enemyBrain: (f, a) => w.enemyBrain(f, a),
      dropOnGround: (stack, x, z) => w.dropOnGround(stack, x, z),
    };
  }

  /** Whoever's dealing on this street: him, his mates once he's called them, and how it's going. */
  get rival(): Dealing['rival'] {
    return this.dealing.rival;
  }

  /** Lean on him: he pays a cut, or squares up. */
  taxDealer(): { paid: number } | { fights: true } | null {
    return this.dealing.taxDealer();
  }

  /** Run him off: he and his mates have it out with you. */
  runOffDealer(): void {
    this.dealing.runOffDealer();
  }

  /** Punters about (for the badges over their heads). */
  punters(): Fighter[] {
    return this.dealing.punters();
  }

  // ---- your crew ---------------------------------------------------------------------

  readonly crew: CrewMember[] = [];
  /** The house's side of home life (at home only). */
  homeLife: HomeLife | null = null;
  private crewRng = new Rng(4711);
  private lastSay = -999;
  /** At home: you've moved away from the front door since coming in (so heading back to it means going out). */
  private doorArmed = false;

  /** First crew member (older single-companion code and tests). */
  get companion(): Fighter | null {
    return this.crew[0]?.f ?? null;
  }
  get companionDef(): CompanionDef | null {
    return this.crew[0]?.def ?? null;
  }
  memberOf(f: Fighter): CrewMember | null {
    return this.crew.find((m) => m.f === f) ?? null;
  }

  /** Bring a crew member in: next to you, or (at home) through the door / already settled. */
  private spawnCrew(def: CompanionDef, how: 'beside' | 'door' | 'settled', index: number, from?: { x: number; z: number }): void {
    const p = this.player;
    const spot = from ? this.freeSpot(from.x, from.z) : how === 'beside'
      ? this.freeSpot(p.pos.x - p.facing * (1.3 + index * 0.7), Math.max(this.arena.bounds.minZ + 0.3, p.pos.z + (index % 2 ? 0.45 : -0.4)))
      : { x: p.pos.x, z: p.pos.z };
    // Same build as the crew screen shows: look, style, level, injuries, health carried over, their weapon.
    const f = companionFighter(this.progress, def, this.nextId++, spot.x, spot.z);
    f.facing = p.facing;
    this.sim.add(f);
    const moves = FIGHT_STYLES[def.fightStyle];
    const a = { ...ARCHETYPES.boxer, ...def.ai, ...moves.ai, id: 'boxer' as const, name: def.nickname, style: moves.moves, attributes: def.attributes, retreatsWhenTired: true, look: () => ({}), buttonBias: { heavy: moves.heavyBias, kick: moves.kickBias } };
    const fight = new FighterAI(f, a, this.sim.rng, this.tokens, this.arena);
    const rng = () => this.crewRng.next();
    const brain = new CompanionBrain(f, def, p, fight, this.arena, {
      ignore: () => this.duel?.f ?? this.sparPartner,
      engaged: () => !!this.activeEncounter || this.enemies.some((e) => !e.isKO && !this.bail?.crew.has(e) && Math.abs(e.pos.x - p.pos.x) < 9) || this.police.some((e) => !e.isKO),
      enemies: () => [...this.enemies, ...this.police],
      crew: () => this.crew.map((m) => m.f),
      weaponNear: (x, z, r) => {
        const g = this.items.find((it) => ITEMS[it.stack.id]?.weapon && Math.abs(it.x - x) < r && Math.abs(it.z - z) < r * 0.6);
        return g ? { x: g.x, z: g.z } : null;
      },
      say: (kind) => this.crewSay(m, kind),
      rng,
    });
    const m: CrewMember = { f, def, brain, downAt: -1, pocket: null, weaponId: f.weapon?.data.id ?? null };
    this.brains.set(f, brain);
    this.crew.push(m);
    if (this.homeLife) {
      const hb = new HomeBrain(f, def.personality, this.homeLife, this.arena, rng, (frame) => brain.followOnly(frame));
      brain.home = hb;
      if (how === 'door') {
        // Through the front door a step behind you, then into the house.
        const door = this.level.exits.find((e) => e.kind === 'door' && e.to !== 'basement') ?? { x: p.pos.x, z: p.pos.z };
        f.pos.x = door.x + (index + 1) * 0.35 * (index % 2 ? -1 : 1);
        f.pos.z = Math.max(this.arena.bounds.minZ + 0.25, door.z + 0.3);
        m.enterAt = this.sim.frame + 25 + index * 35;
        this.sim.remove(f); // added when they come through the door
        m.waiting = true;
        hb.enter({ x: door.x, z: door.z });
      } else hb.settle();
    }
  }

  /** A line from a crew member, if they're the talkative sort and nobody's just spoken. */
  private crewSay(m: CrewMember, kind: LineKind): void {
    const frame = this.sim.frame;
    if (frame - this.lastSay < SIM_HZ * 2.5 || frame - (m.saidAt ?? -999) < SIM_HZ * 7) return;
    if (kind !== 'down' && this.crewRng.next() > PERSONALITIES[m.def.personality].chatty) return;
    const text = lineFor(m.def.personality, kind, this.crewRng.next());
    if (!text) return;
    this.lastSay = frame;
    m.saidAt = frame;
    this.events.emit('crew:say', { fighter: m.f, name: m.def.nickname, text });
  }

  /** Give orders to everyone out with you: follow, wait here, or stay close and ready. */
  orderCrew(order: CrewOrder): number {
    let n = 0;
    for (const m of this.crew) {
      if (m.brain.home) continue;
      m.brain.setOrder(order);
      n++;
    }
    return n;
  }

  /** Call the crew at home to come with you round the house (or let them go back to relaxing). */
  callHomeCrew(on: boolean, ids?: string[]): void {
    for (const m of this.crew) if (m.brain.home && (!ids || ids.includes(m.def.id))) m.brain.home.following = on;
  }

  /** Who's sat down resting at home right now (for faster recovery). */
  restingIds(): string[] {
    return this.crew.filter((m) => m.brain.home?.resting).map((m) => m.def.id);
  }

  /** Their level and injuries, as stat modifiers. */
  private applyCompanionCondition(f: Fighter, def: CompanionDef): void {
    applyCrewModifiers(f, def, this.progress);
  }

  /** Write your crew's live health and weapons back to the save (called every second and on leaving). */
  syncCompanion(): void {
    for (const m of this.crew) {
      const f = m.f;
      const st = crewState(this.progress, m.def.id);
      if (!m.waiting) st.health = Math.max(0.05, Math.min(1, f.vitals.health / Math.max(1, f.vitals.maxHealth)));
      const held = f.weapon ?? m.pocket;
      if (st.weapon) {
        if (!held) st.weapon = null; // broke in the fight
        else if (weaponItemId(held.data.id) !== st.weapon.id) st.weapon = this.progress.newStack(weaponItemId(held.data.id), 1, { hits: held.hits, mods: held.mods });
        else st.weapon.hits = held.hits;
      } else if (held) {
        // Picked one up in a fight (weapons specialists do): theirs now.
        st.weapon = this.progress.newStack(weaponItemId(held.data.id), 1, { hits: held.hits, mods: held.mods });
      }
    }
  }

  // ---- injuries: counting what you and your crew take in a fight ----

  private ledgers = new Map<Fighter, HitLedger>();
  private fightWasOn = false;

  private ledgerFor(f: Fighter): HitLedger | null {
    if (f !== this.player && !this.memberOf(f)) return null;
    if (this.duel?.kind === 'spar') return null; // Mo pulls his punches
    let l = this.ledgers.get(f);
    if (!l) this.ledgers.set(f, (l = new HitLedger()));
    return l;
  }

  /** Is a fight going on around you? */
  get fightOn(): boolean {
    const p = this.player;
    return !!this.activeEncounter || this.locked || (!!this.duel && this.duel.kind !== 'spar') || this.police.some((e) => !e.isKO) || this.enemies.some((e) => !e.isKO && !this.bail?.crew.has(e) && Math.abs(e.pos.x - p.pos.x) < 9);
  }

  /** The fight's over (or you went down): turn hits taken into injuries. */
  settleInjuries(): void {
    for (const [f, l] of this.ledgers) {
      if (!l.total && !l.knockedOut) continue;
      if (f === this.player) {
        const hurt = l.settle(this.progress.save.condition, f.vitals.maxHealth);
        if (hurt.length) {
          this.progress.applyModifiers(f, this.difficulty);
          this.events.emit('injury', { who: 'you', name: 'You', injuries: hurt });
        }
        continue;
      }
      const m = this.memberOf(f);
      if (!m) continue;
      const st = crewState(this.progress, m.def.id);
      const hurt = l.settle(st.condition, f.vitals.maxHealth);
      st.fights++;
      // A fight takes it out of them: rest brings it back down.
      st.fatigue = Math.min(100, st.fatigue + 12 + Math.min(18, l.total / 10));
      this.applyCompanionCondition(f, m.def);
      if (hurt.length) this.events.emit('injury', { who: m.def.id, name: m.def.nickname, injuries: hurt });
    }
    this.ledgers.clear();
  }

  private updateInjuries(): void {
    const on = this.fightOn;
    if (this.fightWasOn && !on) this.settleInjuries();
    this.fightWasOn = on;
  }

  /** Back on their feet once the fight's over; walk in from the edge if left far behind; pick weapons up. */
  private updateCompanion(): void {
    const p = this.player;
    const fightOn = !!this.activeEncounter || this.enemies.some((e) => !e.isKO && !this.bail?.crew.has(e) && Math.abs(e.pos.x - p.pos.x) < 9);
    if (this.homeLife) this.homeLife.update(1 / SIM_HZ, this.crew.map((m) => m.brain.home!).filter(Boolean));
    for (const m of this.crew) {
      const f = m.f;
      if (m.waiting) {
        // Coming through the front door behind you.
        if (this.sim.frame >= (m.enterAt ?? 0)) {
          m.waiting = false;
          this.sim.add(f);
        }
        continue;
      }
      if (f.isKO) {
        if (m.downAt < 0) m.downAt = this.sim.frame;
        if (!fightOn && this.sim.frame - m.downAt > SIM_HZ * 3) {
          const pos = { ...f.pos };
          f.respawn();
          f.pos = { x: pos.x, y: 0, z: pos.z };
          f.vitals.health = Math.round(f.vitals.maxHealth * 0.4);
          if (m.pocket) {
            f.equipWeapon(m.pocket.data.id, m.pocket.hits, m.pocket.mods);
            m.pocket = null;
          }
          m.downAt = -1;
          this.events.emit('companion:up', { name: f.name });
        }
        continue;
      }
      m.downAt = -1;
      // Weapons specialist: picks up whatever they walk onto.
      if (m.brain.style.weaponClasses && !f.weapon && f.isFree) {
        const i = this.items.findIndex((it) => !it.kept && ITEMS[it.stack.id]?.weapon && Math.abs(it.x - f.pos.x) < 0.5 && Math.abs(it.z - f.pos.z) < 0.4);
        if (i >= 0) {
          const it = this.items[i];
          this.items.splice(i, 1);
          f.equipWeapon(ITEMS[it.stack.id].weapon!, it.stack.hits, it.stack.mods);
          this.crewSay(m, 'win');
        }
      }
      // What's in their hands changed: their weapon skill applies to the new one.
      const wid = f.weapon?.data.id ?? null;
      if (wid !== m.weaponId) {
        m.weaponId = wid;
        this.applyCompanionCondition(f, m.def);
      }
      if (m.brain.home) {
        // Heading for the front door: the ones following you get up and come along.
        const door = this.level.exits.find((e) => e.kind === 'door' && e.to !== 'basement');
        const following = this.progress.save.companions.following.includes(m.def.id);
        // Only once you've been away from the door (not the moment you walk in through it).
        if (door && Math.abs(p.pos.x - door.x) > 2.5) this.doorArmed = true;
        if (door && this.doorArmed && following && Math.abs(p.pos.x - door.x) < 1.4 && p.pos.z < door.z + 0.9) m.brain.home.following = true;
        continue;
      }
      // Left a long way behind (pushed back by a crowd, a long run): come in from just off-screen.
      if (!fightOn && m.brain.order !== 'wait' && (m.brain.catchUp || Math.abs(f.pos.x - p.pos.x) > 16)) {
        const spot = this.freeSpot(p.pos.x - p.facing * 10, p.pos.z);
        f.pos.x = spot.x;
        f.pos.z = spot.z;
        m.brain.catchUp = false;
      }
    }
  }

  // ---- ambient pedestrians -------------------------------------------------------------

  /** Difficulty this world was built at (for re-applying your modifiers). */
  difficulty: 'easy' | 'normal' | 'hard' = 'normal';
  readonly civilians: { f: Fighter; brain: CivilianBrain }[] = [];
  /** Passers-by, people on the Metro's stairs and train passengers (world/Pedestrians.ts). */
  private readonly peds = new Pedestrians(this.pedestrianWorld());

  /** What Pedestrians needs from this world: read through, with the three things it changes. */
  private pedestrianWorld(): PedestrianWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get level() {
        return w.level;
      },
      get progress() {
        return w.progress;
      },
      get arena() {
        return w.arena;
      },
      get sim() {
        return w.sim;
      },
      get player() {
        return w.player;
      },
      get lootRng() {
        return w.lootRng;
      },
      get events() {
        return w.events;
      },
      get civilians() {
        return w.civilians;
      },
      get brains() {
        return w.brains;
      },
      get activeEncounter() {
        return w.activeEncounter;
      },
      get locked() {
        return w.locked;
      },
      get enemies() {
        return w.enemies;
      },
      get police() {
        return w.police;
      },
      get crew() {
        return w.crew;
      },
      get bail() {
        return w.bail;
      },
      get mugged() {
        return w.mugs.mugged;
      },
      get addicts() {
        return w.addicts;
      },
      get crowdMult() {
        return w.crowdMult;
      },
      get roughShare() {
        return w.roughShare;
      },
      get addictShare() {
        return w.addictShare;
      },
      get knownSaid() {
        return w.mugs.knownSaid;
      },
      set knownSaid(v: boolean) {
        w.mugs.knownSaid = v;
      },
      get addictTalking() {
        return w.addictTalking;
      },
      set addictTalking(v: Fighter | null) {
        w.addictTalking = v;
      },
      nextId: () => w.nextId++,
      folk: (c, frame, calm) => w.folk(c, frame, calm),
    };
  }



  // ---- the Metro ---------------------------------------------------------------------------------------------

  /** Doing time: you stay in the cell (its barred front is shut) till it's up. */
  private holdInCell(): void {
    if (this.level.id !== 'police_station' || !this.progress.save.police.serving) return;
    const p = this.player;
    const x0 = CELL.x - CELL.hw + 0.35;
    const x1 = CELL.x + CELL.hw - 0.35;
    const z1 = CELL.z + CELL.hd - 0.35;
    p.pos.x = Math.min(x1, Math.max(x0, p.pos.x));
    if (p.pos.z > z1) p.pos.z = z1;
  }

  /** Set while a scripted move carries the player (stairs). */
  stairAnim = false;

  // ---- sparring, lessons, challenges and the Scrap Yard fight club (world/Duels.ts) --------------------------

  duel: { f: Fighter; kind: 'spar' | 'challenge' | 'club'; id: string; landed: number; blocked: number; started: number } | null = null;

  private readonly duels = new Duels(this.duelWorld());

  /** What Duels needs from this world: read through, with the duel and the fight list it changes. */
  private duelWorld(): DuelWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get level() {
        return w.level;
      },
      get progress() {
        return w.progress;
      },
      get arena() {
        return w.arena;
      },
      get sim() {
        return w.sim;
      },
      get tokens() {
        return w.tokens;
      },
      get player() {
        return w.player;
      },
      get events() {
        return w.events;
      },
      get activeEncounter() {
        return w.activeEncounter;
      },
      get sparPartner() {
        return w.sparPartner;
      },
      get npcs() {
        return w.npcs;
      },
      get brains() {
        return w.brains;
      },
      get koAt() {
        return w.koAt;
      },
      get duel() {
        return w.duel;
      },
      set duel(d) {
        w.duel = d;
      },
      get enemies() {
        return w.enemies;
      },
      set enemies(e: Fighter[]) {
        w.enemies = e;
      },
      nextId: () => w.nextId++,
      say: (f, lines) => w.say(f, lines),
      enemyBrain: (f, a) => w.enemyBrain(f, a),
      putAwayWeapon: () => w.putAwayWeapon(),
    };
  }

  /** Mo puts his gloves up. He hits softly and stops before anyone gets hurt. */
  startSpar(): boolean {
    return this.duels.startSpar();
  }

  /** A tutorial lesson with Mo (src/tutorial), his choices scripted by TutorialBrain. */
  startLesson(mode: LessonMode): boolean {
    return this.duels.startLesson(mode);
  }

  /** Mo, in a lesson or not. */
  get sparringPartner(): Fighter | null {
    return this.duels.sparringPartner;
  }

  /** In a tutorial lesson with Mo now. */
  get inLesson(): boolean {
    return this.duels.inLesson;
  }

  /** A pub regular wants a straightener before they'll join you. */
  startChallenge(station: StationDef, def: CompanionDef): boolean {
    return this.duels.startChallenge(station, def);
  }

  /** Stop sparring (walk away or ask). */
  stopDuel(): void {
    this.duels.stopDuel();
  }

  /** The next fight club opponent, waiting at the side of the pit (not in the fight list till the bell). */
  get clubFoe(): { f: Fighter; bout: Bout } | null {
    return this.duels.clubFoe;
  }

  /** The fight's on in the pit now. */
  get clubBout(): boolean {
    return this.duels.clubBout;
  }

  /** The bell at the Scrap Yard: you and them to your corners, and it's on. */
  startClubFight(): { ok: boolean; reason?: string } {
    return this.duels.startClubFight();
  }

  /** XP from the fight club, levelling you up like any other (World.pay). */
  clubXp(xp: number): void {
    this.pay(0, xp);
  }

  constructor(
    readonly level: LevelDef,
    readonly progress: Progress,
    opts: {
      entry: string;
      touch?: boolean;
      carry?: { health: number; stamina: number } | null;
      seed?: number;
      difficulty?: 'easy' | 'normal' | 'hard';
      /** Start here instead of at the entry (rebuilding the area around the player). */
      at?: { x: number; z: number };
      /** Optional fights already done on this visit (kept when the area is rebuilt in place). */
      keepCleared?: string[];
      /** Companion who follows you here. */
      companion?: CompanionDef | null;
      /** Everyone following you (newer than \`companion\`). */
      companions?: CompanionDef[];
      /** At home: the crew who live there (relaxing), and who's coming in with you through the door. */
      home?: { residents: CompanionDef[]; arriving: CompanionDef[] };
      /** Ambient pedestrians (off in tests unless asked for). */
      civilians?: boolean;
      /**
       * Someone just hired (or won over) at their seat in the bar: they get up from there and walk over to you,
       * or, with no room in your crew, walk out of the door on their way home.
       */
      justHired?: string | null;
    },
  ) {
    progress.enterDistrict(level.district);
    // The tin's on the bedroom desk: in reach anywhere in your own house.
    progress.inHouse = level.id === 'home' || level.id === 'basement';
    // Fighters for hire wait at their seats only until they're on your side: then they're with you, or at home.
    const hired = new Set(progress.save.companions.recruited);
    const seats = (level.stations ?? []).filter((st) => st.id === 'recruit' && !!st.tab && hired.has(st.tab));
    this.stations = (level.stations ?? []).filter((st) => !seats.includes(st));
    // Every cashpoint is a cashpoint (money/atm.ts): stand in front of it to use it. The street ones are set into the
    // wall (not solid), so passers-by walk past them as they would the wall.
    // The machine's bank (Califax or Lloyd's THC) rides on the station's tab; before the second boss they're all out of service.
    for (const pr of level.props)
      if (pr.kind === 'atm') {
        const bank = bankOf(pr.label);
        this.stations.push({ id: 'atm', x: pr.x, z: Math.min(level.bounds.maxZ - 0.3, pr.z + 0.6), label: atmOpen(progress) ? `Use the ${bank.name} cash machine` : `${bank.name} cash machine (out of service)`, tab: bank.id });
      } else if (pr.kind === 'bank_front') {
        // The branch: its counter is through the door at the left end of the front (LevelView bank_front), where
        // you pay in and take out (money/banking.ts). Open from the start, unlike the machines.
        const bank = bankOf(pr.label);
        this.stations.push({ id: 'bank_counter', x: pr.x - propHalf(pr)[0] + 0.9, z: Math.min(level.bounds.maxZ - 0.3, pr.z + 0.6), label: `Into ${bank.name}`, tab: bank.id });
      }
    const obstacles: Obstacle[] = [];
    // On a kit street, what's drawn can be bigger than a prop's box (a kit car, a skip): collide with what you see.
    const drawn = streetSolids(level);
    const settle: PropDef[] = [];
    level.props.forEach((p, i) => {
      if (p.settle) settle.push(p);
      const box = propBox(p);
      if (!box) return;
      for (const d of drawn) if (d.prop === i) {
        box.minX = Math.min(box.minX, d.x0);
        box.maxX = Math.max(box.maxX, d.x1);
        box.minZ = Math.min(box.minZ, d.z0);
        box.maxZ = Math.max(box.maxZ, d.z1);
      }
      obstacles.push(box);
    });
    // Lamp columns at the kerb.
    for (const d of drawn) if (d.prop < 0) obstacles.push({ minX: d.x0, maxX: d.x1, minZ: d.z0, maxZ: d.z1 });
    for (const w of level.walls ?? []) obstacles.push({ ...w });
    for (const g of level.gates ?? []) {
      const o: Obstacle = { id: g.id, minX: g.x - 0.12, maxX: g.x + 0.12, minZ: g.z0, maxZ: g.z1, solid: !progress.has(g.openFlag) };
      this.gateObstacles.set(g.id, o);
      obstacles.push(o);
    }
    for (const b of level.breakables ?? []) {
      const broken = progress.has(this.brokenKey(b));
      const o: Obstacle = { id: `brk_${b.id}`, minX: b.x - 0.4, maxX: b.x + 0.4, minZ: b.z - 0.35, maxZ: b.z + 0.35, solid: !broken };
      obstacles.push(o);
      this.breakables.push({ def: b, hp: b.hp, broken, obstacle: o, lastHitBy: -1 });
    }
    this.arena = new Arena({ ...level.bounds }, level.name, obstacles);
    for (const p of settle) {
      const [hx, hz] = propHalf(p);
      this.settleObstacle(`settle:${p.x}:${p.z}`, p.x, p.z, hx, hz);
    }
    const seed = opts.seed ?? (Date.now() & 0xffff);
    this.sim = new Simulation(this.arena, seed);
    this.lootRng = new Rng(seed * 31 + 7);

    const entry = level.entries.find((e) => e.id === opts.entry) ?? level.entries[0];
    const cfg = progress.fighterConfig(PLAYER_ID, entry.x, entry.z, !!opts.touch);
    this.player = this.sim.add(new Fighter(cfg));
    this.difficulty = opts.difficulty ?? 'normal';
    progress.applyModifiers(this.player, this.difficulty);
    this.player.vitals.reset();
    if (opts.carry) {
      this.player.vitals.health = Math.max(1, Math.min(this.player.vitals.maxHealth, opts.carry.health));
      this.player.vitals.stamina = Math.min(this.player.vitals.maxStamina, opts.carry.stamina);
    }
    this.player.facing = entry.facing;
    if (opts.at) {
      this.player.pos.x = opts.at.x;
      this.player.pos.z = opts.at.z;
      this.arena.clamp(this.player.pos);
    }
    // Fights trigger when you cross their line. Start the line-check from where you
    // actually are, or a rebuild that puts you mid-street "crosses" every line on the way.
    this.lastX = this.player.pos.x;

    for (const def of level.encounters) {
      const cleared =
        (def.optional && !!opts.keepCleared?.includes(def.id)) ||
        (def.optional && !fightIsOn(def, level.id, progress.save.trips, storyStage(progress))) ||
        (!def.optional && (progress.has(this.clearedKey(def)) || (def.boss ? progress.has(BOSSES[def.boss].flag) : false)));
      this.encounters.push({ def, status: cleared ? 'cleared' : 'waiting', wave: 0, enemies: [], boss: null, bossDef: null, phasesDone: 0 });
    }
    // Boss rewards you had no room for are still where they fell.
    for (const k of progress.save.bossLoot) {
      if (k.area === level.id) this.items.push({ key: `g${this.itemSeq++}`, stack: k.stack, x: k.x, z: k.z, bornAt: -999, kept: true });
    }
    for (const p of level.pickups) {
      const oneTime = p.kind === 'cash' || p.kind === 'secret' || p.once;
      if (oneTime && progress.has(this.pickupKey(p))) continue;
      // Everyday finds (chips, a bottle) come back, but only every few trips, so re-entering can't farm them.
      if (!oneTime && progress.has(this.restockKey(p))) continue;
      if (p.kind === 'cash') this.cash.push({ key: p.id, x: p.x, z: p.z, amount: p.amount ?? 0, def: p });
      else if (p.kind === 'secret') this.secrets.push({ key: p.id, def: p, x: p.x, z: p.z });
      else if (p.item && ITEMS[p.item]) {
        // A placeholder stack: it gets a real uid when it's picked up.
        this.items.push({ key: `lvl_${p.id}`, stack: { uid: '', id: p.item, qty: p.qty ?? 1 }, x: p.x, z: p.z, pickupId: p.id, once: p.once, bornAt: -999 });
      }
    }
    for (const s of this.stations) {
      if (s.id === 'sparring') this.spawnSparringPartner(s);
      if (s.npc) this.spawnNpc(s);
    }
    // Jobs: the people at the far end of the one you're on, and maybe someone on the street with one for you.
    this.jobs.setUpJob();
    this.duels.setUpClub();
    if (opts.civilians !== false) {
      this.jobs.setUpStreetGiver();
      this.dealing.setUpDealer();
      this.setUpEvent();
    }

    if (opts.home) {
      this.homeLife = new HomeLife(level, this.arena, () => this.crewRng.next(), (f, text) => {
        const m = this.memberOf(f);
        if (m) this.events.emit('crew:say', { fighter: f, name: m.def.nickname, text });
      });
      opts.home.residents.forEach((d, i) => this.spawnCrew(d, 'settled', i));
      opts.home.arriving.forEach((d, i) => this.spawnCrew(d, 'door', i));
    } else {
      const list = opts.companions ?? (opts.companion ? [opts.companion] : []);
      // Just hired: up from their seat (where you hired them), not out of thin air beside you.
      const seat = opts.justHired ? seats.find((st) => st.tab === opts.justHired) : undefined;
      const seatSpot = seat ? { x: seat.x + (seat.npc?.dx ?? 0), z: seat.z + (seat.npc?.dz ?? -0.9) } : undefined;
      list.forEach((d, i) => this.spawnCrew(d, 'beside', i, d.id === opts.justHired ? seatSpot : undefined));
      // No room in your crew: they finish their drink and head home, out of the door.
      if (seat && seatSpot && opts.justHired && !list.some((d) => d.id === opts.justHired)) {
        const def = COMPANIONS[opts.justHired];
        if (def) this.headHome(def, seatSpot);
      }
    }
    // Counter-fighters answer blocks and parries.
    this.sim.bus.on('hit:blocked', ({ target }) => this.memberOf(target)?.brain.onBlocked(this.sim.frame));
    this.sim.bus.on('hit:parried', ({ target }) => this.memberOf(target)?.brain.onBlocked(this.sim.frame));
    if (opts.civilians !== false) this.peds.setUp();
    this.events.on('encounter:start', () => {
      for (const c of this.civilians) c.brain.react(this.player.pos.x, this.sim.frame);
    });
    // A punch thrown anywhere on the street turns heads, not just a scripted fight.
    this.sim.bus.on('hit:landed', ({ target }) => {
      for (const c of this.civilians) if (Math.abs(c.f.pos.x - target.pos.x) < 9) c.brain.react(target.pos.x, this.sim.frame);
    });
    // Duel bookkeeping: what you landed and blocked against your sparring partner or challenger.
    this.sim.bus.on('hit:landed', ({ attacker, target }) => {
      if (!this.duel) return;
      if (attacker === this.player && target === this.duel.f) this.duel.landed++;
    });
    this.sim.bus.on('hit:blocked', ({ attacker, target, move }) => {
      if (this.duel && target === this.player && attacker === this.duel.f) this.duel.blocked++;
      // Blocking a heavy blow still hurts the arms.
      if (move.damage >= 12) this.ledgerFor(target)?.record(move.height, move.damage * 0.4, true);
    });
    this.sim.bus.on('hit:landed', ({ target, move, damage }) => {
      this.ledgerFor(target)?.record(move.height, damage, false);
    });

    this.sim.bus.on('fighter:ko', ({ fighter, by }) => {
      const l = this.ledgerFor(fighter);
      if (l) l.knockedOut = true;
      // Your crew learn from every fight they're in.
      if (fighter.team === 'enemy') {
        for (const m of this.crew) {
          if (m.f.isKO || m.waiting) continue;
          const st = crewState(this.progress, m.def.id);
          if (by === m.f) st.kos++;
          const up = companionGainXp(st, by === m.f ? 25 : 12);
          if (up) {
            this.applyCompanionCondition(m.f, m.def);
            this.events.emit('companion:level', { id: m.def.id, name: m.def.nickname, level: st.level });
          }
          if (by === m.f) this.crewSay(m, 'win');
        }
      }
      if (fighter === this.player) return;
      // Putting an officer down goes on your record, whoever gets the last hit in.
      if (this.police.includes(fighter)) progress.logCrime('assault_police');
      if (this.mugs.mugLoot.has(fighter) && !this.mugs.assaulted.has(fighter)) {
        this.mugs.assaulted.add(fighter);
        progress.addHeatOf(HEAT.assault);
        progress.logCrime('assault');
        this.events.emit('assault', { name: fighter.name, heat: ASSAULT_HEAT });
      }
      this.koAt.set(fighter, this.sim.frame);
      this.tokens.release(fighter);
      if (fighter.team === 'enemy' && this.brains.get(fighter) instanceof FighterAI) progress.save.stats.kos++;
    });

    // Heat: if you're wanted, the police might be waiting for you on the street.
    // Not down the Scrap Yard: the police don't know it's there.
    const street = !['home', 'shop', 'pawn', 'pub'].includes(level.theme) && level.id !== 'fight_club';
    // A manhunt (progress/policeForce.ts): they find you anywhere, indoors and at home too, within seconds.
    if (progress.manhunt && !progress.save.police.serving) this.cops.due = { at: SIM_HZ * MANHUNT_ARRIVE, count: MANHUNT_ON_SCENE };
    else if (street && progress.save.heat >= 40 && this.lootRng.next() < progress.save.heat / 120) {
      // Kerrigan rings ahead: they'll be a while, and you know they're coming.
      const tipped = progress.save.police.contact;
      this.cops.due = { at: SIM_HZ * (tipped ? TIPOFF_SECONDS : 6), count: progress.save.heat >= 75 ? 3 : 2 };
      if (tipped) this.cops.tipoff = TIPOFF_SECONDS;
    }
    // Gang heat: their crew may come looking for you a few seconds after you walk in (once a visit).
    const gang = progress.heatIn().gang;
    if (street && !level.deep && level.encounters.length && huntChance(gang) > 0 && this.lootRng.next() < huntChance(gang)) this.huntDue = SIM_HZ * (6 + this.lootRng.next() * 6);
  }

  /** Frame the district's crew turn up looking for you (gang heat), or null. */
  private huntDue: number | null = null;
  /** The lads they sent: put them all down and their grudge eases (HEAT.beatHunters). */
  private hunters: Fighter[] = [];

  /** Their crew's grudge on one of their lads (progress/heat.ts gangMods). */
  private applyGrudge(f: Fighter, g: { dealt: number; taken: number }): void {
    f.stats.addModifier({ id: 'grudge_dealt', source: 'grudge', stat: 'damageMult', mul: g.dealt });
    f.stats.addModifier({ id: 'grudge_taken', source: 'grudge', stat: 'damageTakenMult', mul: g.taken });
  }

  private updateHunt(): void {
    const frame = this.sim.frame;
    if (this.hunters.length && this.hunters.every((f) => f.isKO || !this.enemies.includes(f))) {
      if (this.hunters.some((f) => f.isKO)) {
        this.progress.addHeatOf(HEAT.beatHunters);
        this.events.emit('gang:beaten', { district: this.level.district, gang: this.progress.heatIn().gang });
      }
      this.hunters = [];
    }
    if (this.huntDue === null || frame < this.huntDue) return;
    // Not into the middle of something else: they wait.
    if (this.activeEncounter || this.locked || this.duel || this.player.isKO || this.progress.save.property.riding) {
      this.huntDue = frame + SIM_HZ * 3;
      return;
    }
    this.huntDue = null;
    const gang = this.progress.heatIn().gang;
    const n = gang >= 80 ? 3 : 2;
    const g = gangMods(gang);
    const p = this.player;
    const side = this.lootRng.next() < 0.5 ? -1 : 1;
    const ids: ArchetypeId[] = ['hothead', 'thug', 'brawler'];
    for (let i = 0; i < n; i++) {
      const f = this.spawnEnemy(ids[i % ids.length], this.spawnX(null, i) , this.spawnZ(i));
      // From off-screen, one side or both.
      f.pos.x = Math.max(this.arena.bounds.minX + 0.5, Math.min(this.arena.bounds.maxX - 0.5, p.pos.x + (i % 2 ? -side : side) * (9 + i)));
      if (g) this.applyGrudge(f, g);
      this.hunters.push(f);
    }
    this.events.emit('enemy:say', { fighter: this.hunters[0], text: ['There he is!', 'That’s him. Get him!', 'You’ve got some front coming back here.', 'Remember us?'][Math.floor(this.lootRng.next() * 4)], kind: 'taunt' });
    for (const c of this.civilians) c.brain.react(p.pos.x, frame);
    this.events.emit('gang:hunt', { district: this.level.district, count: n, gang });
  }

  /**
   * Jumped on the way somewhere (the run-there autopilot, travel/onFoot.ts): a few lads off the street come at you
   * from one side, an ordinary street fight. False if something's already going on.
   */
  ambush(n: number, exact = false): boolean {
    const p = this.player;
    if (this.activeEncounter || this.locked || this.duel || p.isKO || this.policeActive || this.progress.save.property.riding) return false;
    if (this.enemies.some((e) => !e.isKO)) return false;
    const side = this.lootRng.next() < 0.5 ? -1 : 1;
    // Lighter lads and fewer of them while you're starting out (world/encounterScale.ts).
    const stage = storyStage(this.progress);
    const ids = (['hooded', 'thug', 'runner'] as ArchetypeId[]).map((a) => scaledArchetype(a, stage));
    // An event that says how many (the gang's car) means it; ordinary trouble is capped.
    if (!exact) n = Math.min(n, waveCap(stage));
    const out: Fighter[] = [];
    for (let i = 0; i < n; i++) {
      const f = this.spawnEnemy(ids[i % ids.length], this.spawnX(null, i), this.spawnZ(i));
      f.pos.x = Math.max(this.arena.bounds.minX + 0.5, Math.min(this.arena.bounds.maxX - 0.5, p.pos.x + side * (7 + i * 1.4)));
      out.push(f);
    }
    this.events.emit('enemy:say', { fighter: out[0], text: ['Oi! Where d’you think you’re going?', 'Empty your pockets, mate.', 'Wrong street, pal.', 'You lost or something?'][Math.floor(this.lootRng.next() * 4)], kind: 'taunt' });
    for (const c of this.civilians) c.brain.react(p.pos.x, this.sim.frame);
    return true;
  }

  private clearedKey(def: EncounterDef): string {
    return `cleared:${this.level.id}:${def.id}`;
  }

  private pickupKey(p: PickupDef): string {
    return `pickup:${this.level.id}:${p.id}`;
  }

  private brokenKey(b: BreakableDef): string {
    return `broken:${this.level.id}:${b.id}:${Math.floor(this.progress.save.trips / CONTAINER_REFILL_TRIPS)}`;
  }

  containerKey(c: ContainerDef): string {
    // Fixed finds are once ever; random loot refills every few trips.
    return c.fixed ? `searched:${this.level.id}:${c.id}` : `searched:${this.level.id}:${c.id}:${Math.floor(this.progress.save.trips / CONTAINER_REFILL_TRIPS)}`;
  }

  /** The container being searched right now (the lock-up's door lifts while you open it). */
  get searchingId(): string | null {
    return this.searching > 0 ? this.searchTarget?.id ?? null : null;
  }

  isSearched(c: ContainerDef): boolean {
    return this.progress.has(this.containerKey(c));
  }

  isBroken(id: string): boolean {
    return this.breakables.find((b) => b.def.id === id)?.broken ?? false;
  }

  /** The enemy to show in the top-right bar: whoever you're squaring up to, if they're close. */
  get focusEnemy(): Fighter | null {
    const p = this.player;
    const near = (f: Fighter) => !f.isKO && f.team === 'enemy' && Math.abs(f.pos.x - p.pos.x) < 6;
    const t = p.target;
    if (t && near(t)) return t;
    const boss = this.activeBoss;
    if (boss && !boss.isKO) return boss;
    return this.enemies.find(near) ?? null;
  }

  /** Is knocking out `f` the blow that wins the current fight? (The last one standing in the last wave, or the boss.) */
  isFinalBlow(f: Fighter): boolean {
    const e = this.activeEncounter;
    if (!e || !e.enemies.includes(f)) return false;
    if (e.boss) return f === e.boss;
    return e.wave >= e.def.waves.length - 1 && e.enemies.every((x) => x === f || x.isKO);
  }

  get activeEncounter(): EncounterState | null {
    return this.encounters.find((e) => e.status === 'active') ?? null;
  }

  get activeBoss(): Fighter | null {
    return this.activeEncounter?.boss ?? null;
  }

  /** True while walled into a fight (no leaving, no going home). */
  get locked(): boolean {
    return this.arena.lock !== null;
  }

  /** Police on the scene and still standing. */
  get policeActive(): boolean {
    return this.police.some((f) => !f.isKO);
  }

  /** What the HUD should say you're doing. */
  get objective(): string {
    if (this.policeActive) return 'Police! Leave the area or fight your way out';
    const a = this.activeEncounter;
    if (a) {
      if (a.bossDef) return `Beat ${a.bossDef.name}`;
      return a.def.lock ? 'Clear the area' : 'Deal with them';
    }
    // On a job: that's what you're doing (the phone's Jobs app still shows the story).
    const job = this.progress.save.jobs.active;
    if (job) {
      const t = timeLeft(this.progress);
      return `${objectiveOf(job)}${t !== null ? ` (${Math.floor(t / 60)}:${String(t % 60).padStart(2, '0')})` : ''}`;
    }
    const next = this.encounters.find((e) => e.status === 'waiting' && !e.def.optional && e.def.objective);
    if (next) return next.def.objective!;
    // Every fight here is won. If the way on needs more than that, say what, instead of the old "beat the boss" line.
    if (this.encounters.every((e) => e.def.optional || e.status === 'cleared')) {
      const shut = this.level.exits.find((e) => e.kind === 'edge' && e.requiresAll && exitLocked(e, this.progress));
      const need = shut ? gateNeeds(shut, this.progress, this.level.id)[0] : null;
      if (shut && need) return `${shut.label ?? 'The way on'} is locked: ${need.label}`;
      const on = this.level.exits.find((e) => e.kind === 'edge' && e.requiresAll && !exitLocked(e, this.progress));
      if (on) return `${on.label ?? 'The way on'} is open: head ${on.side === 'left' ? 'west' : 'east'}`;
    }
    return this.level.objective;
  }

  // ---- getting round things ----------------------------------------------------

  /** Which way (in depth) each fighter is going round the thing in front of them, and until when. */
  private detours = new Map<Fighter, { side: number; until: number }>();

  /**
   * Walking (or backing) straight into a bin, bench or car: rather than stop dead against it, step round it.
   * Finds the nearest clear line in depth (either side, up to 1.6 m) and adds the sideways step to the
   * command; the forward push stays, so you carry on the moment you're past. Only when you aren't already
   * steering in depth yourself, and nothing changes if there's no way round (a wall, a closed gate).
   */
  private steerAround(f: Fighter, cmd: CommandFrame, frame: number): CommandFrame {
    if (!f.isFree || f.anchored || !f.grounded || Math.abs(cmd.moveX) < 0.3 || Math.abs(cmd.moveZ) > 0.3) {
      this.detours.delete(f);
      return cmd;
    }
    const a = this.arena;
    const dir = Math.sign(cmd.moveX);
    const ahead = f.pos.x + dir * 0.15;
    const r = BODY_RADIUS;
    if (!a.blocked(ahead, f.pos.z, r)) {
      this.detours.delete(f);
      return cmd;
    }
    const b = a.bounds;
    const lo = b.minZ + r;
    const hi = b.maxZ - r;
    // Keep going round the way you started, so you don't dither at the corner.
    const held = this.detours.get(f);
    if (held && held.until > frame) return { ...cmd, moveZ: held.side };
    const clearRun = (z: number) => {
      if (z < lo || z > hi || a.blocked(ahead, z, r)) return false;
      for (let k = 1; k <= 4; k++) if (a.blocked(f.pos.x, f.pos.z + ((z - f.pos.z) * k) / 4, r * 0.9)) return false;
      return true;
    };
    for (let step = 0.1; step <= 1.6; step += 0.1) {
      const up = clearRun(f.pos.z - step);
      const down = clearRun(f.pos.z + step);
      if (!up && !down) continue;
      // Both open: go towards the middle of the pavement.
      const side = up && down ? (f.pos.z > (lo + hi) / 2 ? -1 : 1) : up ? -1 : 1;
      this.detours.set(f, { side, until: frame + 20 });
      return { ...cmd, moveZ: side };
    }
    return cmd;
  }

  // ---- per-frame update -------------------------------------------------------

  step(input: CommandFrame): void {
    if (this.settling.length) this.settleObstacles();
    const frame = this.sim.frame;
    let cmd = input;
    const p = this.player;

    // Searching a container: stand still until it's done.
    if (this.searching > 0) {
      cmd = { ...cmd, moveX: 0, moveZ: 0, block: false, pressed: { ...cmd.pressed, lp: false, hp: false, lk: false, hk: false, grab: false, jump: false, dodge: false } };
      if (p.isKO || p.state === 'hitstun' || p.state === 'knockdown') this.searching = 0;
      else if (--this.searching === 0 && this.searchTarget) this.finishSearch(this.searchTarget);
    }

    // USE and GRAB are separate. Out of a fight USE (E, the touch USE button, LB on a pad) uses what's in front of
    // you and nothing grabs. In a fight (sparring too) nothing is used: GRAB grabs, or, with nobody in reach, picks up
    // a weapon or item lying at your feet. (LB on a pad sends both; which one counts follows the same rule.)
    // Running off from one counts too (until you're clear), and so does anyone holding you or held by you.
    const fighting = this.fightOn || !!this.duel || !!this.bail || !!p.grapple || this.enemies.some((e) => !e.isKO && e.target === p && Math.abs(e.pos.x - p.pos.x) < 4);
    // Sat on a bench: any move, hit, or USE again gets you up; till then you stay put and rest.
    if (this.sitting) {
      const pr = cmd.pressed;
      const go = fighting || p.isKO || p.state === 'hitstun' || p.state === 'knockdown' || Math.abs(cmd.moveX) > 0.3 || Math.abs(cmd.moveZ) > 0.3 || pr.lp || pr.hp || pr.lk || pr.hk || pr.jump || pr.dodge;
      // USE while sat: wait a while or get up (Game's bench screen, world/waiting.ts); any move still gets you up.
      if (!go && cmd.use) this.events.emit('seat:wait', {});
      if (go) {
        this.standUp();
        cmd = { ...cmd, use: false };
      } else {
        const s = this.sitting;
        p.pos.x = s.x;
        p.pos.z = s.z;
        const n = this.progress.save.needs;
        n.energy = Math.min(100, n.energy + SEAT_REST / SIM_HZ);
        cmd = emptyCommand();
        this.interactable = { kind: 'seat', x: s.x, z: s.z, label: 'Wait or get up', up: true };
      }
    }
    if (this.sitting) {
      // (held above)
    } else if (fighting) {
      this.interactable = null;
      cmd = { ...cmd, use: false };
      if (cmd.pressed.grab && p.isFree && !p.isKO && this.searching <= 0 && !this.enemyInGrabRange()) {
        const it = this.findInteractable();
        if (it?.kind === 'item') {
          cmd = { ...cmd, pressed: { ...cmd.pressed, grab: false } };
          this.interact(it);
        }
      }
    } else {
      cmd = { ...cmd, pressed: { ...cmd.pressed, grab: false } };
      this.interactable = p.isKO || this.searching > 0 ? null : this.findInteractable();
      if (cmd.use && this.interactable && p.isFree) this.interact(this.interactable);
    }

    const commands = new Map<number, CommandFrame>();
    // Pussied out: you're off, flat out, whatever you press.
    if (this.bail && frame < this.bail.until) cmd = { ...emptyCommand(), moveX: this.bail.dir, run: true };
    else if (this.bail && this.bail.until > 0) {
      p.ghost = false;
      this.player.stats.removeModifier('bail_run');
      this.bail.until = 0;
    }
    commands.set(PLAYER_ID, this.steerAround(p, cmd, frame));
    // Passers-by find their own way round things (CivilianBrain); everyone else gets the same help as you.
    for (const [f, brain] of this.brains) {
      const grab = this.running.scrambleCommand(f, frame);
      commands.set(f.id, grab ?? (f.team === 'neutral' ? brain.think(frame) : this.steerAround(f, brain.think(frame), frame)));
    }
    this.running.endScramble(frame);
    this.sim.step(commands);
    this.holdInCell();
    if (this.level.theme === 'metro') {
      tickMetro(1 / 60);
      this.peds.updatePassengers();
    }
    this.peds.updateStairs();

    this.syncHeld();
    this.collectDroppedWeapons();
    this.launchThrown();
    this.updateProjectiles();
    this.checkBreakables();
    this.collectCash();
    this.checkSecrets();
    this.updateEncounters();
    this.updatePolice();
    this.updateHunt();
    this.jobs.update();
    this.dealing.update();
    this.cleanUpKOs();
    this.updateCompanion();
    this.updateInjuries();
    this.peds.update();
    this.updateNpcLife();
    this.updateEvent();
    this.duels.update();
    this.checkEdgeExits(cmd);

    if (p.isKO && !this.defeated && !this.duel) {
      if (this.defeatAt < 0) this.defeatAt = this.sim.frame;
      if (this.sim.frame - this.defeatAt >= DEFEAT_DELAY) {
        this.defeated = true;
        this.settleInjuries();
        this.events.emit('player:defeated', { byPolice: this.policeActive });
      }
    }
  }

  // ---- the weapon in your hands ------------------------------------------------------

  /** Keep the save's held weapon in step with what the fighter is actually holding. */
  private syncHeld(): void {
    const s = this.progress.save;
    const w = this.player.weapon;
    if (!w) {
      // Let go of (dropped, thrown, broken): remember whether it was stolen, so what lands on the floor still is.
      if (s.held) this.letGoStolen = !!s.held.stolen;
      s.held = null;
      return;
    }
    const id = weaponItemId(w.data.id);
    if (!s.held || s.held.id !== id) {
      // Picked up, or broke into something else (bottle -> broken bottle).
      const stolen = s.held?.stolen;
      s.held = this.progress.newStack(id, 1, { hits: w.hits, stolen, mods: w.mods });
    } else s.held.hits = w.hits;
  }

  /** Whether the weapon you last let go of was stolen (a thrown or dropped stolen weapon stays stolen). */
  private letGoStolen = false;

  private collectDroppedWeapons(): void {
    for (const f of this.sim.fighters) {
      if (!f.droppedWeapon) continue;
      const w = f.droppedWeapon;
      f.droppedWeapon = null;
      const member = this.memberOf(f);
      if (member && (crewState(this.progress, member.def.id).weapon || member.brain.style.weaponClasses)) {
        member.pocket = w;
        continue;
      }
      if (w.data.breaks && w.hits <= 1 && f !== this.player) continue; // nearly done anyway
      const stolen = f === this.player ? this.letGoStolen || undefined : undefined;
      this.dropOnGround(this.progress.newStack(weaponItemId(w.data.id), 1, { hits: w.hits, mods: w.mods, stolen }), f.pos.x - f.facing * 0.4, f.pos.z);
    }
  }

  // ---- thrown weapons -----------------------------------------------------------------

  private launchThrown(): void {
    for (const f of this.sim.fighters) {
      if (!f.thrownWeapon) continue;
      const t = f.thrownWeapon;
      f.thrownWeapon = null;
      this.projectiles.push({ key: `p${this.itemSeq++}`, weapon: t.data, hits: t.hits, thrower: f, x: f.pos.x + f.facing * 0.4, y: 1.3, z: f.pos.z, vx: f.facing * 13, spin: 0, life: 50, stolen: f === this.player ? this.letGoStolen || undefined : undefined });
    }
  }

  private updateProjectiles(): void {
    const dt = 1 / SIM_HZ;
    for (let i = this.projectiles.length - 1; i >= 0; i--) {
      const pr = this.projectiles[i];
      pr.x += pr.vx * dt;
      pr.y = Math.max(0.15, pr.y - dt * 0.6);
      pr.spin += dt * 18;
      pr.life--;
      let hit: Fighter | null = null;
      for (const f of this.sim.fighters) {
        if (f === pr.thrower || f.team === pr.thrower.team || f.team === 'neutral' || f.isKO || f.isInvulnerable) continue;
        if (Math.abs(f.pos.x - pr.x) < 0.45 && Math.abs(f.pos.z - pr.z) < 0.55) {
          hit = f;
          break;
        }
      }
      const wallHit = this.arena.blocked(pr.x, pr.z, 0.1) || pr.x < this.arena.bounds.minX || pr.x > this.arena.bounds.maxX;
      if (hit) {
        const data = move({
          id: `${pr.weapon.id}_thrown`, name: `Thrown ${pr.weapon.name.toLowerCase()}`, style: 'weapon', button: 'hp', kind: 'heavy', anim: 'overhand',
          startup: 1, active: 1, recovery: 1, damage: pr.weapon.throwDamage, reaction: pr.weapon.weight >= 2 ? 'knockdown' : 'stagger',
          knockback: 3 + pr.weapon.weight * 0.4, poiseDamage: 40, hitstop: 8, hitstun: 26,
        });
        resolveHit(pr.thrower, hit, startMove(data, 1), this.sim.frame, this.sim.bus, this.sim.rng, { x: pr.x, y: pr.y, z: pr.z, r: 0.3 });
      }
      if (hit || wallHit || pr.life <= 0) {
        this.projectiles.splice(i, 1);
        // Fragile things smash; sturdy ones land and can be picked up again.
        const left = pr.hits - 1;
        if (!pr.weapon.breaks || left > 0) {
          const x = hit ? hit.pos.x - Math.sign(pr.vx) * 0.5 : Math.max(this.arena.bounds.minX + 0.3, Math.min(this.arena.bounds.maxX - 0.3, pr.x - Math.sign(pr.vx) * 0.3));
          if (pr.weapon.breaksInto && hit) continue;
          this.dropOnGround(this.progress.newStack(weaponItemId(pr.weapon.id), 1, { hits: Math.max(1, left), stolen: pr.stolen }), x, pr.z);
        }
      }
    }
  }

  // ---- breakables ---------------------------------------------------------------------

  private checkBreakables(): void {
    const p = this.player;
    const m = p.move;
    if (!m || m.frame < m.startup || m.frame >= m.startup + m.active) return;
    const sphere = hitSphereOf(p, m);
    for (const b of this.breakables) {
      if (b.broken || b.lastHitBy === this.sim.frame - m.frame) continue;
      const o = b.obstacle;
      const cx = Math.max(o.minX, Math.min(o.maxX, sphere.x));
      const cz = Math.max(o.minZ, Math.min(o.maxZ, sphere.z));
      if (Math.hypot(cx - sphere.x, cz - sphere.z) > sphere.r + 0.25 || sphere.y > 1.8) continue;
      // One hit per swing.
      b.lastHitBy = this.sim.frame - m.frame;
      b.hp -= m.data.kind === 'heavy' || m.data.kind === 'special' ? 2 : 1;
      if (b.hp > 0) continue;
      b.broken = true;
      o.solid = false;
      this.progress.set(this.brokenKey(b.def));
      const label = BREAK_LABELS[b.def.kind];
      if (b.def.drops) this.dropOnGround(this.progress.newStack(weaponItemId(b.def.drops)), b.def.x, b.def.z + 0.3);
      if (b.def.loot) this.spillLoot(b.def.loot, b.def.x, b.def.z + 0.3);
      this.events.emit('broken', { label });
    }
  }

  // ---- loot ---------------------------------------------------------------------------

  /** Leave something on the ground (drops, overflow, things you put down). */
  dropOnGround(stack: ItemStack, x: number, z: number): GroundItem {
    const b = this.arena.bounds;
    const pos = { x: Math.max(b.minX + 0.3, Math.min(b.maxX - 0.3, x)), z: Math.max(b.minZ + 0.1, Math.min(b.maxZ - 0.1, z)) };
    // Never inside furniture: push out of anything solid.
    this.arena.clamp(pos, 0.15);
    const g: GroundItem = { key: `g${this.itemSeq++}`, stack, x: pos.x, z: pos.z, bornAt: this.sim.frame };
    this.items.push(g);
    // Keep the area tidy: clear the cheapest old junk, never valuables or quest items.
    if (this.items.length > MAX_GROUND_ITEMS) {
      const junk = this.items.findIndex((it) => it !== g && ITEMS[it.stack.id].value <= 2 && !ITEMS[it.stack.id].questFlag && !it.pickupId && !it.kept);
      if (junk >= 0) this.items.splice(junk, 1);
    }
    return g;
  }

  /** Leave a boss reward on the ground and remember it in the save until it is picked up. */
  private keepOnGround(stack: ItemStack, x: number, z: number): void {
    const g = this.dropOnGround(stack, x, z);
    g.kept = true;
    this.progress.save.bossLoot.push({ area: this.level.id, x: g.x, z: g.z, stack });
  }

  /** A kept reward was taken (all of it, or all but `rest`): bring the save's record in line. */
  private keptTaken(uid: string, rest: ItemStack | null): void {
    const list = this.progress.save.bossLoot;
    const i = list.findIndex((k) => k.stack.uid === uid);
    if (i < 0) return;
    if (rest) list[i] = { ...list[i], stack: rest };
    else list.splice(i, 1);
  }

  private spillLoot(tableId: string, x: number, z: number): string[] {
    const roll = rollLoot(tableId, () => this.lootRng.next());
    const names: string[] = [];
    if (roll.cash > 0) {
      this.cash.push({ key: `c${this.itemSeq++}`, x, z, amount: roll.cash, def: null });
      names.push(`£${roll.cash}`);
    }
    roll.items.forEach((it, i) => {
      this.dropOnGround(this.progress.newStack(it.id, it.qty), x + (i - roll.items.length / 2) * 0.35, z + 0.15 * (i % 2));
      names.push(ITEMS[it.id].name);
    });
    return names;
  }

  private collectCash(): void {
    const p = this.player;
    if (p.isKO) return;
    for (let i = this.cash.length - 1; i >= 0; i--) {
      const c = this.cash[i];
      if (c.bait) continue;
      if (Math.hypot(c.x - p.pos.x, (c.z - p.pos.z) * 1.4) > CASH_RANGE) continue;
      this.cash.splice(i, 1);
      if (c.def) {
        if (!this.progress.claim(this.pickupKey(c.def))) continue;
        this.progress.set(this.pickupKey(c.def));
      }
      this.progress.addCash(c.amount);
      this.events.emit('cash', { amount: c.amount });
    }
  }

  private checkSecrets(): void {
    const p = this.player;
    if (p.isKO) return;
    for (let i = this.secrets.length - 1; i >= 0; i--) {
      const s = this.secrets[i];
      if (Math.hypot(s.x - p.pos.x, (s.z - p.pos.z) * 1.4) > CASH_RANGE) continue;
      this.secrets.splice(i, 1);
      if (!this.progress.claim(this.pickupKey(s.def))) continue;
      this.progress.set(this.pickupKey(s.def));
      this.progress.save.stats.secrets++;
      const r = s.def.reward ?? {};
      const parts: string[] = [];
      if (r.cash) {
        this.progress.addCash(r.cash);
        parts.push(`£${r.cash}`);
      }
      for (const id of r.items ?? []) {
        if (!ITEMS[id]) continue;
        const left = this.progress.giveItem(id);
        if (left) this.dropOnGround(left, s.x, s.z + 0.3);
        parts.push(ITEMS[id].name + (left ? ' (on the floor: pockets full)' : ''));
      }
      this.events.emit('secret', { label: `${s.def.label ?? 'Secret stash'}${parts.length ? `: ${parts.join(', ')}` : ''}` });
    }
  }

  // ---- encounters and bosses ------------------------------------------------------

  /** Pussying out (world/Bail.ts): the price, the cash thrown down, and them scrambling for it. */
  private readonly running = new Bail(this.bailWorld());

  /** What Bail needs from this world. */
  private bailWorld(): BailWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get progress() {
        return w.progress;
      },
      get arena() {
        return w.arena;
      },
      get sim() {
        return w.sim;
      },
      get player() {
        return w.player;
      },
      get events() {
        return w.events;
      },
      get lootRng() {
        return w.lootRng;
      },
      get tokens() {
        return w.tokens;
      },
      get cash() {
        return w.cash;
      },
      get encounters() {
        return w.encounters;
      },
      get activeEncounter() {
        return w.activeEncounter;
      },
      get activeBoss() {
        return w.activeBoss;
      },
      get police() {
        return w.police;
      },
      get duel() {
        return w.duel;
      },
      get inFight() {
        return w.inFight;
      },
      get brains() {
        return w.brains;
      },
      get mugs() {
        return w.mugs;
      },
      get enemies() {
        return w.enemies;
      },
      set enemies(e: Fighter[]) {
        w.enemies = e;
      },
      itemSeq: () => w.itemSeq++,
    };
  }

  /** Pussying out: you sprint off, they go for the money you threw down, then drift off. */
  get bail(): Bail['bail'] {
    return this.running.bail;
  }

  /** Can you pussy out right now? Not from a boss, the police, a duel or a spar; not on the floor or held. */
  canBail(): { ok: true; cost: number; share: number } | { ok: false; reason: string } {
    return this.running.canBail();
  }

  get inFight(): boolean {
    const p = this.player;
    return !!this.activeEncounter || this.enemies.some((e) => !e.isKO && !this.bail?.crew.has(e) && Math.abs(e.pos.x - p.pos.x) < 9);
  }

  /** Pussy out (world/Bail.ts): throw down a share of the cash on you and leg it. */
  bailOut(): BailResult {
    return this.running.bailOut();
  }

  private updateEncounters(): void {
    const p = this.player;
    const x0 = this.lastX;
    const x1 = p.pos.x;
    this.lastX = x1;
    for (const e of this.encounters) {
      // Fights start when you cross their line, from either direction.
      const t = e.def.triggerX;
      const crossed = (x0 < t && x1 >= t) || (x0 > t && x1 <= t);
      // Side fights are street-corner trouble you only meet on foot: ride past and they don't
      // start (they're still there when you come back walking). Story fights start either way.
      const ridingPast = e.def.optional && this.progress.save.property.riding;
      if (e.status === 'waiting' && crossed && !ridingPast && !this.activeEncounter && !p.isKO && this.sim.frame >= (e.retryAt ?? 0)) this.startEncounter(e);
      if (e.status !== 'active') continue;
      if (e.boss) this.updateBossPhases(e);
      const alive = e.enemies.filter((f) => !f.isKO);
      if (alive.length === 0) {
        if (e.wave + 1 < e.def.waves.length) {
          e.wave++;
          this.spawnWave(e);
          this.events.emit('encounter:wave', { id: e.def.id, wave: e.wave + 1, of: e.def.waves.length });
        } else {
          this.finishEncounter(e);
        }
      }
    }
  }

  private startEncounter(e: EncounterState): void {
    e.status = 'active';
    e.wave = 0;
    if (e.def.lock) this.arena.lock = { minX: e.def.lock[0], maxX: e.def.lock[1] };
    if (e.def.boss) {
      const def = BOSSES[e.def.boss];
      e.bossDef = def;
      e.boss = this.spawnBoss(def, e);
      // You've taken on their boss: their crew are involved now (gang heat can rise) until you beat them.
      if (!this.progress.has(def.flag)) this.progress.gangProvoked();
      this.tune(e.boss, e, true);
      e.enemies.push(e.boss);
    }
    this.spawnWave(e);
    this.events.emit('encounter:start', { id: e.def.id, boss: e.bossDef });
    if (gangMods(this.progress.heatIn().gang)) this.events.emit('grudge', { district: this.level.district });
  }

  private spawnWave(e: EncounterState): void {
    const wave = e.def.waves[e.wave];
    if (!wave) return;
    const grudge = gangMods(this.progress.heatIn().gang);
    // Street trouble (optional fights) follows your stage: lighter lads, fewer of them, on the first streets.
    const enemies = e.def.optional ? scaledWave(wave.enemies, storyStage(this.progress)) : wave.enemies;
    enemies.forEach((spec, i) => {
      const f = this.spawnEnemy(spec.archetype, this.spawnX(e, i), this.spawnZ(i), spec.weapon);
      this.tune(f, e, false);
      if (grudge) this.applyGrudge(f, grudge);
      e.enemies.push(f);
    });
  }

  /** Main fights are tuned per fight (see fightTuning.ts); optional scraps keep their own numbers. */
  private tune(f: Fighter, e: EncounterState, boss: boolean): void {
    if (e.def.optional) return;
    const s = fightStrength(this.level.id, e.def.id);
    f.stats.addModifier({ id: 'tune_taken', source: 'tuning', stat: 'damageTakenMult', mul: (boss ? BOSS_DAMAGE_TAKEN : ENEMY_DAMAGE_TAKEN) / s });
    if (s !== 1) f.stats.addModifier({ id: 'tune_dealt', source: 'tuning', stat: 'damageMult', mul: s });
  }

  /** Enemies come in from the edges of the fight, alternating sides. */
  private spawnX(e: EncounterState | null, i: number): number {
    const lo = e?.def.lock ? e.def.lock[0] + 0.8 : this.player.pos.x - 7;
    const hi = e?.def.lock ? e.def.lock[1] - 0.8 : this.player.pos.x + 7;
    const right = i % 2 === 0;
    const base = right ? hi : lo;
    let x = Math.max(this.arena.bounds.minX + 0.5, Math.min(this.arena.bounds.maxX - 0.5, base + (right ? -1 : 1) * Math.floor(i / 2) * 0.9));
    // Never spawn on top of the player.
    if (Math.abs(x - this.player.pos.x) < 2.5) x = this.player.pos.x + (right ? 3 : -3);
    return Math.max(this.arena.bounds.minX + 0.5, Math.min(this.arena.bounds.maxX - 0.5, x));
  }

  private spawnZ(i: number): number {
    const b = this.arena.bounds;
    const lanes = [0, b.minZ + 0.7, b.maxZ - 0.6, -0.8, 0.8];
    return lanes[i % lanes.length];
  }

  private finishEncounter(e: EncounterState): void {
    e.status = 'cleared';
    this.arena.lock = null;
    // Their crew: beat their boss and they're finished with you; beat them while they're after you and some of
    // that settles; pick fights when they weren't bothered and they start to be.
    if (e.bossDef) this.progress.gangDone();
    else this.progress.addHeatOf(gangMods(this.progress.heatIn().gang) ? { gang: -15 } : HEAT.beatCrew);
    const def = e.def;
    let cash = def.reward.cash;
    let xp = def.reward.xp;
    if (!def.optional) {
      this.progress.set(this.clearedKey(def));
      // Mandatory fights pay once.
      if (!this.progress.claim(`enc:${this.level.id}:${def.id}`)) {
        cash = 0;
        xp = 0;
      }
    } else {
      // Optional fights come back each visit, so they pay less. Ones made rarer by your stage pay that much more
      // when they do happen, so a visit's worth the same on average (world/encounterScale.ts).
      const k = def.chance === undefined ? payScale(storyStage(this.progress)) : 1;
      cash = Math.round(cash * 0.5 * k);
      xp = Math.round(xp * 0.5 * k);
    }
    if (e.bossDef) {
      const first = this.progress.claim(`boss:${e.bossDef.id}`);
      const items: string[] = [];
      const left: string[] = [];
      if (first) {
        this.progress.set(e.bossDef.flag);
        this.progress.save.stats.bosses++;
        cash += e.bossDef.reward.cash;
        xp += e.bossDef.reward.xp;
        // Unique drops: straight into your pockets. If they're full, the reward lands by the boss
        // and the save remembers it, so it is never lost by leaving, going home or closing the game.
        (e.bossDef.drops ?? []).forEach((id, i) => {
          if (!ITEMS[id]) return;
          const over = this.progress.giveItem(id);
          if (over) {
            this.keepOnGround(over, e.boss!.pos.x + (i - 0.5) * 0.7, e.boss!.pos.z + 0.35);
            left.push(ITEMS[id].name);
          } else items.push(ITEMS[id].name);
        });
      }
      this.pay(cash, xp);
      const worth = first ? bossDropValue(e.bossDef.drops ?? []) : 0;
      this.events.emit('boss:defeated', { boss: e.bossDef, first, cash, xp, items, left, worth });
      return;
    }
    this.pay(cash, xp);
    // Second wind: winning a main fight gets you back up to at least half health for the next one.
    let secondWind = false;
    const v = this.player.vitals;
    if (!def.optional && !this.player.isKO && v.health < v.maxHealth * SECOND_WIND) {
      v.health = Math.round(v.maxHealth * SECOND_WIND);
      secondWind = true;
    }
    this.events.emit('encounter:cleared', { id: def.id, cash, xp, optional: def.optional, secondWind });
  }

  private pay(cash: number, xp: number): void {
    if (cash > 0) this.progress.addCash(cash);
    if (xp > 0) {
      const levels = this.progress.addXp(xp);
      if (levels > 0) {
        this.player.stats.level = this.progress.save.level;
        this.events.emit('level:up', { level: this.progress.save.level });
      }
    }
  }

  private spawnBoss(def: BossDef, e: EncounterState): Fighter {
    const x = e.def.lock ? e.def.lock[1] - 2 : this.player.pos.x + 5;
    const f = new Fighter({
      id: this.nextId++,
      name: def.name,
      team: 'enemy',
      attributes: { ...def.attributes },
      level: def.level,
      style: getStyle(def.style),
      secondaryStyle: def.secondaryStyle ? getStyle(def.secondaryStyle) : null,
      x,
      z: 0,
      appearance: { ...sparringPartnerAppearance(), accessories: [], ...def.appearance },
      weapon: def.weapon ?? null,
    });
    f.stats.addModifier({ id: 'boss_health', source: 'boss', flat: 'maxHealth', add: def.bonusHealth });
    f.vitals.reset();
    f.poise = f.stats.maxPoise;
    f.facing = -1;
    this.sim.add(f);
    this.enemies.push(f);
    const brain: Archetype = { ...def.brain, id: 'boss', name: def.name, description: def.title, look: () => ({}), boss: false };
    this.brains.set(f, this.enemyBrain(f, brain));
    this.archetypeOf.set(f, 'boss');
    return f;
  }

  private updateBossPhases(e: EncounterState): void {
    const boss = e.boss!;
    const def = e.bossDef!;
    if (boss.isKO) return;
    const frac = boss.vitals.health / boss.vitals.maxHealth;
    while (e.phasesDone < def.phases.length && frac < def.phases[e.phasesDone].below) {
      const phase = def.phases[e.phasesDone++];
      const brain = this.brains.get(boss);
      if (brain instanceof FighterAI) {
        const a = brain.archetype;
        if (phase.aggression !== undefined) a.aggression = phase.aggression;
        if (phase.parryBonus) a.parryChance += phase.parryBonus;
        if (phase.grabBonus) a.grabChance += phase.grabBonus;
      }
      if (phase.damageMult) boss.stats.addModifier({ id: `phase_dmg_${e.phasesDone}`, source: 'boss_phase', stat: 'damageMult', mul: phase.damageMult });
      if (phase.speedMult) {
        boss.stats.addModifier({ id: `phase_spd_${e.phasesDone}`, source: 'boss_phase', stat: 'attackSpeedMult', mul: phase.speedMult });
        boss.stats.addModifier({ id: `phase_move_${e.phasesDone}`, source: 'boss_phase', stat: 'moveSpeedMult', mul: phase.speedMult });
      }
      if (phase.swap && boss.secondaryStyle) boss.usingSecondary = !boss.usingSecondary;
      if (phase.weapon) boss.equipWeapon(phase.weapon);
      phase.summon?.forEach((s, i) => {
        const f = this.spawnEnemy(s.archetype, this.spawnX(e, i + 1), this.spawnZ(i + 1), s.weapon);
        this.tune(f, e, false);
        e.enemies.push(f);
      });
      // A short dramatic pause: everyone freezes and the player is pushed back.
      const dir = Math.sign(this.player.pos.x - boss.pos.x) || 1;
      if (!this.player.grapple) this.player.knockVel = dir * 3;
      boss.hitstop = 24;
      this.events.emit('boss:phase', { boss: def, phase });
    }
  }

  /** Nearest spot to (x, z) where a body fits: nobody spawns inside a pub chair. */
  freeSpot(x: number, z: number): { x: number; z: number } {
    const b = this.arena.bounds;
    const ok = (px: number, pz: number) => px >= b.minX && px <= b.maxX && pz >= b.minZ && pz <= b.maxZ && !this.arena.blocked(px, pz, BODY_RADIUS);
    if (ok(x, z)) return { x, z };
    for (let r = 0.2; r <= 4; r += 0.2) {
      for (let k = 0; k < 16; k++) {
        const a = (k / 16) * Math.PI * 2;
        const px = x + Math.cos(a) * r;
        const pz = z + Math.sin(a) * r * 0.6;
        if (ok(px, pz)) return { x: px, z: pz };
      }
    }
    return { x, z };
  }

  /**
   * Enemies in the towns past Hale House: the same kinds of fighter, but each town out they are
   * stronger all round, quicker to react, readier to block and they throw longer combinations.
   */
  private toughened(a: Archetype, id: ArchetypeId): Archetype {
    const t = this.level.threat ?? 0;
    if (!t || id === 'police') return a;
    const up = (n: number): number => n + t;
    const at = a.attributes;
    return {
      ...a,
      level: a.level + t,
      attributes: { strength: up(at.strength), speed: up(at.speed), endurance: up(at.endurance), agility: up(at.agility), defence: up(at.defence), technique: up(at.technique) },
      reactionFrames: Math.max(6, a.reactionFrames - t * 2),
      blockChance: Math.min(0.6, a.blockChance + t * 0.03),
      aggression: Math.min(0.85, a.aggression + t * 0.03),
      comboLength: Math.min(5, a.comboLength + (t >= 3 ? 1 : 0)),
    };
  }

  spawnEnemy(id: ArchetypeId, x: number, z: number, weapon?: WeaponId, name?: string, look?: CharacterAppearance, card?: Archetype): Fighter {
    ({ x, z } = this.freeSpot(x, z));
    // `card`: an archetype worked out for this one (police built against you, progress/policeForce.ts).
    const a = card ?? this.toughened(ARCHETYPES[id], id);
    // Grunts get a first name (picked from their id, so the same fight names the same lads), with
    // their type under the bar; bosses and the rest keep the archetype's name.
    const named = NAMED_GRUNTS.has(id);
    const first = GRUNT_NAMES.male[(this.nextId * 7 + this.level.id.length * 3) % GRUNT_NAMES.male.length];
    const f = new Fighter({
      id: this.nextId++,
      name: name ?? (named ? first : a.name),
      team: 'enemy',
      attributes: { ...a.attributes },
      level: a.level,
      style: getStyle(a.style),
      secondaryStyle: a.secondaryStyle ? getStyle(a.secondaryStyle) : null,
      x,
      z,
      appearance: look ?? archetypeAppearance(a, this.nextId * 7919 + this.level.id.length),
      weapon: weapon ?? a.weapon ?? null,
    });
    if (named) f.tag = a.name;
    f.facing = x > this.player.pos.x ? -1 : 1;
    this.sim.add(f);
    this.enemies.push(f);
    this.brains.set(f, this.enemyBrain(f, { ...a }));
    this.archetypeOf.set(f, id);
    return f;
  }

  /** Cousin Mo: stands on the gym mat, not a target, until you ask him to spar. */
  private spawnSparringPartner(s: StationDef): void {
    const f = new Fighter({
      id: this.nextId++,
      name: 'Cousin Mo',
      team: 'neutral',
      attributes: defaultAttributes(6),
      style: getStyle('street'),
      x: SPAR_SPOT.x,
      z: SPAR_SPOT.z,
      appearance: sparringPartnerAppearance(),
    });
    f.facing = -1;
    this.sim.add(f);
    const brain = new DummyBrain(f, this.sim.rng);
    brain.mode = 'stand';
    this.brains.set(f, brain);
    this.sparPartner = f;
    void s;
  }

  /** Shopkeepers and bar staff: they stand at their station and can't be hit unless things turn nasty. */
  private spawnNpc(s: StationDef): void {
    const n = s.npc!;
    const rng = new Rng(n.seed);
    const look: CharacterAppearance = { ...randomAppearance(() => rng.next(), n.body ?? 'male'), accessories: [] };
    if (n.top) look.top = n.top as TopStyle;
    if (n.topColour) look.topColour = n.topColour;
    if (n.skinTone) look.skinTone = n.skinTone;
    if (n.hair) look.hair = n.hair as HairStyle;
    if (n.hairColour) look.hairColour = n.hairColour;
    if (n.tattoos) look.tattoos = { ...look.tattoos, ...(n.tattoos as Partial<CharacterAppearance['tattoos']>) };
    // Sully runs the Scrap Yard: he looks like himself, not a stranger with his name.
    if (s.id === 'fight_club') Object.assign(look, BOSSES.sully.appearance);
    const f = new Fighter({
      id: this.nextId++,
      name: n.name,
      team: 'neutral',
      attributes: defaultAttributes(7),
      style: getStyle('street'),
      x: s.x + (n.dx ?? 0),
      z: s.z + (n.dz ?? -0.9),
      appearance: look,
    });
    f.facing = n.facing ?? 1;
    // Sat on a chair (anchored there, so nothing pushes them off it), or stood chatting (see updateNpcLife).
    if (n.pose === 'sit') {
      f.anchored = true;
      f.activity = 'sit';
    } else if (n.pose === 'talk') f.ambientPose = 'talk';
    // Behind a counter, in a corner, or sat waiting to be hired: background people, on the lighter body every
    // passer-by uses. The pub's ten fighters for hire on full bodies were 450k of its 830k triangles a frame; hired,
    // they're built in full from the next place you go.
    f.background = !n.tattoos;
    this.sim.add(f);
    const brain = new DummyBrain(f, this.sim.rng);
    brain.mode = 'stand';
    this.brains.set(f, brain);
    this.npcs.set(s, f);
  }

  /**
   * People sat or stood about a room (the Firm in the pub) live a little: whoever's sat shifts between a drink, a
   * word across the table, their phone, arms folded and leaning back; a pair stood together take turns talking.
   * Each changes on their own clock (seeded by who they are), so the room never moves as one.
   */
  private updateNpcLife(): void {
    const frame = this.sim.frame;
    if (frame % 30 !== 0) return;
    this.releaseHired();
    let i = 0;
    for (const [s, f] of this.npcs) {
      const n = s.npc;
      i++;
      if (!n?.pose || f.team !== 'neutral' || f.isKO || this.duel?.f === f) continue;
      const beat = Math.floor((frame / SIM_HZ + (n.seed % 13)) / (7 + (n.seed % 5)));
      if (n.pose === 'sit' && f.anchored) f.activity = SIT_LIFE[(beat + n.seed) % SIT_LIFE.length];
      // Stood in pairs: one talks while the other listens, turn and turn about.
      else if (n.pose === 'talk') f.ambientPose = (Math.floor(frame / SIM_HZ / 6) + i) % 2 === 0 ? 'talk' : null;
    }
  }

  /**
   * Someone you've hired is on your side now, not sat waiting for hire: if the room wasn't rebuilt after the deal
   * (the screen closed some other way), their seat empties here, and they come with you if there's room in your crew,
   * or head home if not. Never left in the pub as one of the Firm.
   */
  private releaseHired(): void {
    const hired = this.progress.save.companions.recruited;
    for (const [s, f] of [...this.npcs]) {
      if (s.id !== 'recruit' || !s.tab || !hired.includes(s.tab) || this.duel?.f === f) continue;
      const def = COMPANIONS[s.tab];
      this.npcs.delete(s);
      const at = this.stations.indexOf(s);
      if (at >= 0) this.stations.splice(at, 1);
      this.brains.delete(f);
      this.sim.remove(f);
      if (!def || this.crew.some((m) => m.def.id === def.id)) continue;
      const spot = { x: f.pos.x, z: f.pos.z };
      if (this.progress.save.companions.following.includes(def.id)) this.spawnCrew(def, 'beside', this.crew.length, spot);
      else this.headHome(def, spot);
    }
  }

  private lastEnemySay = -9999;

  /** An enemy's brain, with its shouts going to speech bubbles (rationed so a crowd doesn't chatter). */
  private enemyBrain(f: Fighter, a: Archetype): FighterAI {
    const brain = new FighterAI(f, a, this.sim.rng, this.tokens, this.arena);
    brain.onSay = (text, kind) => {
      // A jump-in warning always gets through quickly: it's how you know to turn round.
      const gap = kind === 'warn' ? 45 : 200;
      if (this.sim.frame - this.lastEnemySay < gap) return;
      this.lastEnemySay = this.sim.frame;
      this.events.emit('enemy:say', { fighter: f, text, kind });
    };
    return brain;
  }

  /** A shopkeeper who's had enough: they fight back. */
  turnHostile(f: Fighter, archetype: ArchetypeId = 'defender'): void {
    f.team = 'enemy';
    const a = ARCHETYPES[archetype];
    this.brains.set(f, new FighterAI(f, { ...a }, this.sim.rng, this.tokens, this.arena));
    this.archetypeOf.set(f, 'shopkeeper');
    this.enemies.push(f);
  }

  /** The alarm's gone off: police turn up after a delay. */
  raiseAlarm(shop: string, delayFrames: number, count: number): void {
    this.cops.due = { at: this.sim.frame + delayFrames, count };
    this.cops.spawned = false;
    this.events.emit('alarm', { shop });
  }

  /** What Police needs from this world. */
  private policeWorld(): PoliceWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get level() {
        return w.level;
      },
      get progress() {
        return w.progress;
      },
      get sim() {
        return w.sim;
      },
      get player() {
        return w.player;
      },
      get events() {
        return w.events;
      },
      get duel() {
        return w.duel;
      },
      get activeEncounter() {
        return w.activeEncounter;
      },
      get leaving() {
        return w.leaving;
      },
      spawnEnemy: (id, x, z, weapon, name, look) => w.spawnEnemy(id, x, z, weapon, name, look),
      spawnX: (i) => w.spawnX(null, i),
      spawnZ: (i) => w.spawnZ(i),
      walkOff: (f) => w.walkOff(f),
    };
  }

  /** The officers who've turned up on this visit. */
  get police(): Fighter[] {
    return this.cops.officers;
  }

  private updatePolice(): void {
    this.cops.tellTipoff();
    this.updateLeaving();
    this.cops.update();
  }

  /** What a bung costs the officers here now. */
  bungPrice(): number {
    return this.cops.bungPrice();
  }

  /**
   * Have a word: offer the lead officer a bung (world/Police.ts). 'taken', 'refused', or 'broke' (not enough
   * cash on you).
   */
  bung(): 'taken' | 'refused' | 'broke' | 'manhunt' {
    return this.cops.bung();
  }

  /** Hired with no room in your crew: they get up and walk out of the door, home, and are gone. */
  private headHome(def: CompanionDef, from: { x: number; z: number }): void {
    const door = this.level.exits.find((e) => e.kind === 'door') ?? this.level.exits[0];
    // Up from the table and out onto the walkway first, or they'd walk into the furniture on the way to the door.
    const lane = this.freeSpot(from.x, Math.min(from.z, 0.3));
    from = lane;
    const f = companionFighter(this.progress, def, this.nextId++, from.x, from.z);
    f.team = 'neutral';
    const doorX = door ? door.x : this.arena.bounds.minX;
    const dir = doorX < from.x ? -1 : 1;
    f.facing = dir;
    this.sim.add(f);
    this.brains.set(f, new LeaveBrain(dir));
    // Gone at the door, or after long enough to have got there.
    this.leaving.set(f, this.sim.frame + Math.ceil(SIM_HZ * (Math.abs(doorX - from.x) / 1.2 + 2)));
    this.exitAt.set(f, doorX);
  }

  /** Where someone walking out is heading (they go when they reach it). */
  private readonly exitAt = new Map<Fighter, number>();

  /** Off they go, the way they're facing away from you, and out of the fight. */
  private walkOff(f: Fighter): void {
    const dir = f.pos.x >= this.player.pos.x ? 1 : -1;
    this.brains.set(f, new LeaveBrain(dir));
    this.tokens.release(f);
    this.enemies = this.enemies.filter((x) => x !== f);
    this.cops.remove(f);
    f.team = 'neutral';
    this.leaving.set(f, this.sim.frame + SIM_HZ * 5);
  }

  private updateLeaving(): void {
    for (const [f, until] of this.leaving) {
      const door = this.exitAt.get(f);
      const there = door !== undefined && Math.abs(f.pos.x - door) < 0.7;
      if (this.sim.frame < until && !there) continue;
      this.leaving.delete(f);
      this.exitAt.delete(f);
      this.brains.delete(f);
      this.sim.remove(f);
    }
  }

  /** Remove beaten enemies after a moment, dropping loot. The sparring partner just gets up again. */
  private cleanUpKOs(): void {
    for (const [f, at] of this.koAt) {
      if (this.sim.frame - at < ENEMY_CLEAR_FRAMES) continue;
      this.koAt.delete(f);
      const brain = this.brains.get(f);
      if (brain instanceof DummyBrain && f.team !== 'neutral') {
        f.respawn();
        continue;
      }
      if (this.encounters.some((e) => e.boss === f)) continue;
      const arch = brain instanceof FighterAI ? brain.archetype : null;
      const kind = this.archetypeOf.get(f) ?? 'thug';
      const mugged = this.mugs.mugLoot.get(f);
      if (mugged) {
        // Whoever you mugged fought for it and lost: it's all on the floor, hot.
        this.mugs.mugLoot.delete(f);
        mugged.items.forEach((id, k) => this.dropOnGround(this.progress.newStack(id, 1, { stolen: true }), f.pos.x + (k - mugged.items.length / 2) * 0.35, f.pos.z + 0.15 * (k % 2)));
        if (mugged.cash > 0) this.cash.push({ key: `c${this.itemSeq++}`, x: f.pos.x, z: f.pos.z - 0.15, amount: mugged.cash, def: null });
      } else if (kind !== 'shopkeeper') this.spillLoot(lootTableFor(kind), f.pos.x, f.pos.z);
      if (arch?.xp) this.pay(0, arch.xp);
      this.sim.remove(f);
      this.brains.delete(f);
      this.tokens.release(f);
      this.enemies = this.enemies.filter((e) => e !== f);
    }
  }

  // ---- interaction ------------------------------------------------------------------

  private enemyInGrabRange(): boolean {
    const p = this.player;
    return this.enemies.some((e) => !e.isKO && e.team === 'enemy' && Math.abs(e.pos.x - p.pos.x) < 0.95 && Math.abs(e.pos.z - p.pos.z) < 0.5 && !(this.brains.get(e) instanceof DummyBrain));
  }

  private findInteractable(): Interactable | null {
    const p = this.player;
    const options: Interactable[] = [];
    for (const ex of this.level.exits) {
      if (ex.kind !== 'door') continue;
      // On the door you can see: the kit may draw it a little along from the exit's own spot.
      const shut = shutText(ex.to, clockOf(this.progress));
      options.push({ kind: 'exit', x: doorX(this.level, ex.x), z: ex.z, label: ex.label, exit: ex, locked: !!shut || exitLocked(ex, this.progress), shut });
    }
    for (const l of this.level.levers ?? []) options.push({ kind: 'lever', x: l.x, z: l.z, label: l.label, lever: l, done: this.progress.has(l.sets) });
    for (const s of this.stations) {
      if (s.id === 'sparring' && (this.duel || !this.sparPartner)) continue;
      if (s.id === 'recruit' && this.duel) continue;
      // The Metro: the train's doors only while one's in; the board otherwise.
      if (s.id === 'metro_train' || s.id === 'metro_board') {
        const train = trainAt(metroVisit()).boardable;
        if (s.id === 'metro_train' && !train) continue;
        if (s.id === 'metro_board' && train) continue;
      }
      const npc = this.npcs.get(s);
      if (npc && (npc.team !== 'neutral' || npc.isKO)) continue;
      options.push({ kind: 'station', x: s.x, z: s.z, label: s.label, station: s, closed: !!s.shop && !this.progress.isShopOpen(s.shop) });
    }
    for (const o of this.jobs.jobOptions()) options.push(o);
    for (const it of this.items) {
      const d = ITEMS[it.stack.id];
      options.push({ kind: 'item', x: it.x, z: it.z, label: `Pick up ${d.name.toLowerCase()}${it.stack.qty > 1 ? ` ×${it.stack.qty}` : ''}`, item: it });
    }
    for (const c of this.level.containers ?? []) options.push({ kind: 'container', x: c.x, z: c.z, label: c.label, container: c, empty: this.isSearched(c) });
    for (const st of this.seats()) options.push({ kind: 'seat', x: st.x, z: st.z, label: 'Sit down', up: false });
    let best: Interactable | null = null;
    let bestD = Infinity;
    for (const o of options) {
      // Things on the floor need you to be closer than things on walls.
      const range = o.kind === 'item' ? 0.95 : INTERACT_RANGE;
      // A door is drawn on the wall behind its exit spot: anywhere in front of it, from the wall out to the spot, counts.
      const ox = o.kind === 'exit' ? Math.max(o.x - 0.55, Math.min(o.x + 0.55, p.pos.x)) : o.x;
      // A bench is used from its front edge (its seat is inside the bench).
      const oz = o.kind === 'exit' ? Math.max(this.arena.bounds.minZ, Math.min(o.z, p.pos.z)) : o.kind === 'seat' ? o.z + 0.35 : o.z;
      let d = Math.hypot(ox - p.pos.x, (oz - p.pos.z) * 1.2);
      if (o.kind === 'container' && o.empty) d += 0.4; // prefer something useful
      if (o.kind === 'job') d -= 0.25; // the person you came to see, over a door behind them
      if (o.kind === 'seat') d += 0.3; // a bench is never in the way of a door or a stash
      if (d > range || d >= bestD) continue;
      // No using things through walls.
      if (d > 0.05 && this.arena.lineBlocked(p.pos.x, p.pos.z, ox, oz)) continue;
      best = o;
      bestD = d;
    }
    return best ?? this.findAddict() ?? this.dealing.findPunter() ?? this.mugs.findMuggable();
  }

  // ---- street events (world/events.ts) ---------------------------------------------------------------------------

  /** The event on this visit, if any. */
  event: EventId | null = null;
  /** Plain clothes about: punters are this much likelier to be police. */
  private undercoverBoost = 1;
  /** A scrap kicks off a few seconds after you arrive (frame), not on top of you at the door. */
  private scrapAt = -1;
  /** How many lads the scrap brings (the gang's car brings three). */
  private scrapSize = 0;
  /** Step 2: more or fewer people about, fatter wallets, a share of hard lads or addicts, police on foot. */
  private crowdMult = 1;
  private mugCashMult = 1;
  private roughShare = 0;
  private addictShare = 0;
  private footPatrol = false;

  private setUpEvent(): void {
    const p = this.progress;
    const lvl = this.level;
    if (!onStrip(lvl.id) || lvl.deep || !p.save.tutorial.essentialDone) return;
    const clock = clockOf(p);
    const doors = lvl.exits.filter((e) => e.kind === 'door').map((e) => e.to);
    const deals = dealsOnYou(p);
    const where = { district: lvl.district, doors, carrying: deals.weed + deals.coke + deals.pills > 0, gang: p.heatIn(lvl.district).gang };
    const e = rollEvent(where, lvl.id, p.save.trips, clock, p.save.events);
    if (!e) return;
    this.event = e.id;
    noteEvent(p.save.events, e.id, lvl.id, clock);
    const r = new Rng(Math.floor(hash01(`eventspot:${lvl.id}:${p.save.trips}`) * 1e6) + 11);
    let text = e.text;
    switch (e.id) {
      case 'wallet': {
        const dir = r.next() < 0.5 ? -1 : 1;
        const b = this.arena.bounds;
        const x = Math.max(b.minX + 1, Math.min(b.maxX - 1, this.player.pos.x + dir * (6 + r.next() * 8)));
        this.cash.push({ key: `ev${this.itemSeq++}`, x, z: b.minZ + 0.6 + r.next() * 1.2, amount: 8 + Math.floor(r.next() * 23), def: null });
        break;
      }
      case 'scrap':
        this.scrapAt = this.sim.frame + 4 * SIM_HZ;
        break;
      case 'plain_clothes':
        this.undercoverBoost = 2;
        break;
      case 'sale': {
        const area = doors.find((d) => SALE_SHOPS[d])!;
        p.save.events.sale = { shop: SALE_SHOPS[area], until: clock + SALE_MINUTES, mult: SALE_MULT };
        text = `Sale on at ${SALE_NAMES[area] ?? 'the shop'}: 20% off for the next three hours.`;
        break;
      }
      case 'happy_hour': {
        const toSeven = (19 - hourOf(clock)) * 60 - (minuteOfDay(clock) % 60);
        p.save.events.sale = { shop: 'pub', until: clock + Math.max(1, toSeven), mult: HAPPY_MULT };
        break;
      }
      case 'closing_time':
        this.roughShare = 0.5;
        break;
      case 'pay_day':
        this.crowdMult = PAY_DAY_CROWD;
        this.mugCashMult = PAY_DAY_CASH;
        break;
      case 'match_day':
        this.crowdMult = MATCH_CROWD;
        this.roughShare = MATCH_ROUGH;
        if (r.next() < MATCH_SCRAP) this.scrapAt = this.sim.frame + 9 * SIM_HZ;
        break;
      case 'sunday_quiet':
        this.crowdMult = SUNDAY_CROWD;
        break;
      case 'foot_patrol':
        this.footPatrol = true;
        break;
      case 'addicts_out':
        this.addictShare = ADDICT_SHARE;
        break;
      case 'gang_cruise':
        this.scrapAt = this.sim.frame + 6 * SIM_HZ;
        this.scrapSize = 3;
        break;
      case 'bin_bags':
      case 'off_a_van': {
        // Left on the pavement a little way up or down the street from where you came in.
        const dir = r.next() < 0.5 ? -1 : 1;
        const b = this.arena.bounds;
        const x = Math.max(b.minX + 1, Math.min(b.maxX - 1, this.player.pos.x + dir * (5 + r.next() * 7)));
        const z = b.minZ + 0.5 + r.next() * 0.9;
        if (e.id === 'off_a_van') {
          const id = VAN_GOODS[Math.floor(r.next() * VAN_GOODS.length) % VAN_GOODS.length];
          if (ITEMS[id]) this.dropOnGround(p.newStack(id, 1, { stolen: true }), x, z);
        } else {
          const roll = rollLoot('bin', () => r.next());
          roll.items.slice(0, 2).forEach((it, k) => ITEMS[it.id] && this.dropOnGround(p.newStack(it.id, it.qty), x + k * 0.35, z));
          if (roll.cash > 0) this.cash.push({ key: `ev${this.itemSeq++}`, x: x - 0.3, z, amount: roll.cash, def: null });
          // Nothing worth having in it after all: a couple of quid, so it's never an empty promise.
          if (!roll.items.length && !roll.cash) this.cash.push({ key: `ev${this.itemSeq++}`, x, z, amount: 2 + Math.floor(r.next() * 4), def: null });
        }
        break;
      }
    }
    this.eventText = text;
  }
  /** What's happening, for Game to say once the street's up. */
  eventText: string | null = null;

  private updateEvent(): void {
    if (this.scrapAt >= 0 && this.sim.frame >= this.scrapAt) {
      // Something else going on (a fight, the police): it'll wait.
      if (this.ambush(this.scrapSize || 2 + (this.lootRng.next() < 0.4 ? 1 : 0), !!this.scrapSize)) this.scrapAt = -1;
      else this.scrapAt = this.sim.frame + 2 * SIM_HZ;
    }
  }

  // ---- who's who on the street (world/streetFolk.ts) ---------------------------------------------------------

  /** Addicts after you: when they started, when they next ask. */
  private addicts = new Map<Fighter, { since: number; nextAsk: number }>();
  /** Spoken to, answered or given up: they leave you be now. */
  private folkDone = new WeakSet<Fighter>();
  private helpedThisTrip = false;
  /** Its own dice, so the street folk never shift loot or a fight. */
  private folkRng = new Rng(4242);
  /** The addict you're talking to (Game's screen answers through addictGive / addictSell / addictRefuse). */
  addictTalking: Fighter | null = null;

  private folkSay(f: Fighter, lines: readonly string[]): void {
    this.events.emit('enemy:say', { fighter: f, text: lines[Math.floor(this.folkRng.next() * lines.length) % lines.length], kind: 'taunt' });
  }

  /** What each kind does with you about (only while things are calm and you're on foot). */
  private folk(c: { f: Fighter; brain: CivilianBrain }, frame: number, calm: boolean): void {
    const k = c.brain.kind;
    const p = this.player;
    if (k === 'ordinary') {
      // Ordinary folk say nothing to a stranger; once they know your name (progress/reputation.ts) they do.
      if (!calm || c.f.isKO || this.folkDone.has(c.f) || this.mugs.mugged.has(c.f) || c.brain.activity === 'flee') return;
      if (Math.abs(c.f.pos.x - p.pos.x) > 1.4 || Math.abs(c.f.pos.z - p.pos.z) > 1.0) return;
      this.folkDone.add(c.f);
      // Nobody's heard of you: nothing said, and nothing rolled (the folk dice stay as they were).
      if (tierOf(repIn(this.progress)) === 'unknown') return;
      const g = greeting(repIn(this.progress), this.progress.save.character.name, this.folkRng.next());
      if (g && this.folkRng.next() < 0.45) this.folkSay(c.f, [g]);
      return;
    }
    const busy = !calm || !!this.duel || this.locked || this.progress.save.property.riding || c.brain.activity === 'flee' || this.mugs.mugged.has(c.f) || c.f.isKO;
    if (busy) {
      if (c.brain.seek) this.addictLeaves(c, null);
      return;
    }
    const dx = Math.abs(c.f.pos.x - p.pos.x);
    const dz = Math.abs(c.f.pos.z - p.pos.z);
    if (k === 'addict') {
      if (this.folkDone.has(c.f) || this.addictTalking === c.f) return;
      const st = this.addicts.get(c.f);
      if (!st) {
        if (dx < ADDICT_NOTICE && frame % 30 === c.f.id % 30) {
          this.addicts.set(c.f, { since: frame, nextAsk: frame + 40 });
          c.brain.seek = p;
        }
        return;
      }
      if (frame >= st.nextAsk && dx < 2.4) {
        this.folkSay(c.f, ADDICT_ASKS);
        st.nextAsk = frame + ADDICT_ASK_EVERY * SIM_HZ;
      }
      if (frame - st.since > ADDICT_GIVE_UP * SIM_HZ || dx > 14) this.addictLeaves(c, ADDICT_GAVE_UP);
      return;
    }
    if (this.folkDone.has(c.f) || dx > 1.4 || dz > 1.0) return;
    this.folkDone.add(c.f);
    const standing = tierOf(repIn(this.progress));
    const named = standing === 'unknown' ? null : greeting(repIn(this.progress), this.progress.save.character.name, this.folkRng.next());
    if (k === 'rough') {
      // Hard lads give a known name a nod, not lip.
      if (this.folkRng.next() < 0.6) this.folkSay(c.f, named && (standing === 'respected' || standing === 'legend') ? [named] : ROUGH_LINES);
      return;
    }
    // Decent: a nod, and if you're in a bad way, plasters (once a trip).
    if (p.vitals.health < p.vitals.maxHealth * 0.4 && !this.helpedThisTrip && this.progress.giveItem('plasters', 2)) {
      this.helpedThisTrip = true;
      this.folkSay(c.f, DECENT_HELP);
      this.events.emit('folk:helped', { item: 'Plasters', qty: 2 });
    } else if (this.folkRng.next() < 0.4) this.folkSay(c.f, named ? [named] : DECENT_LINES);
  }

  /** An addict gives up on you (or you've answered): a line, and off the other way. */
  private addictLeaves(c: { f: Fighter; brain: CivilianBrain }, lines: readonly string[] | null): void {
    this.addicts.delete(c.f);
    this.folkDone.add(c.f);
    c.brain.seek = null;
    if (this.addictTalking === c.f) this.addictTalking = null;
    if (lines) this.folkSay(c.f, lines);
    c.brain.dir = c.f.pos.x < this.player.pos.x ? -1 : 1;
  }

  /** An addict who's come up to you, close enough to answer. */
  private findAddict(): Interactable | null {
    const p = this.player;
    if (this.inFight || this.duel || this.locked || this.progress.save.property.riding) return null;
    for (const [f] of this.addicts) {
      if (f.isKO || Math.hypot(f.pos.x - p.pos.x, (f.pos.z - p.pos.z) * 1.2) > 1.5) continue;
      const him = f.appearance.body === 'female' ? 'her' : 'him';
      return { kind: 'addict', x: f.pos.x, z: f.pos.z, label: `Talk to ${him}: after money or gear`, target: f };
    }
    return null;
  }

  /** Deals you could sell an addict now, and what they'd pay for one (a share of the street price). */
  addictOffer(): { drug: Drug; price: number } | null {
    if (!dealingOpen(this.progress)) return null;
    const have = dealsOnYou(this.progress);
    const drug = (['weed', 'pills', 'coke'] as Drug[]).find((d) => have[d] > 0);
    if (!drug) return null;
    const each = streetPrice(this.progress, drug, this.level.district, this.dealing.east(), competition(this.progress, this.level.district));
    return { drug, price: Math.max(1, Math.round(each * ADDICT_PRICE_SHARE)) };
  }

  private talking(): { f: Fighter; brain: CivilianBrain } | null {
    const f = this.addictTalking;
    return (f && this.civilians.find((c) => c.f === f)) || null;
  }

  /** A few quid: they're grateful, and the street thinks a little better of you. */
  addictGive(amount: number): boolean {
    const c = this.talking();
    if (!c || !this.progress.pay(amount, 'cash')) return false;
    this.progress.addHeatOf({ street: GIFT_STREET_HEAT }, this.level.district);
    this.addictLeaves(c, ADDICT_THANKS);
    return true;
  }

  /** Sell them a deal, cheap: still a sale (heat, a record, maybe plain clothes). */
  addictSell(): boolean {
    const c = this.talking();
    const o = this.addictOffer();
    if (!c || !o) return false;
    this.dealing.sellTo({ kind: 'deal', x: c.f.pos.x, z: c.f.pos.z, label: '', target: c.f, drug: o.drug, qty: 1, price: o.price });
    this.addictLeaves(c, ADDICT_SCORED);
    return true;
  }

  addictRefuse(): void {
    const c = this.talking();
    if (c) this.addictLeaves(c, ADDICT_SPURNED);
  }

  // ---- seats (benches on the street, in the Metro, in waiting rooms) ------------------------------------------

  /** Where you're sat, if you are. */
  sitting: { x: number; z: number } | null = null;

  /** Benches you could sit on now: not at home (the house has its own seats), and not one somebody's on. */
  private seats(): { x: number; z: number }[] {
    if (this.level.id === 'home' || this.homeLife || this.progress.save.property.riding) return [];
    const out: { x: number; z: number }[] = [];
    for (const pr of this.level.props) {
      if (pr.kind !== 'bench' || pr.turned) continue;
      const x = pr.x;
      const z = pr.z + 0.15;
      if (this.sim.fighters.some((o) => o !== this.player && !o.isKO && Math.abs(o.pos.x - x) < 0.45 && Math.abs(o.pos.z - z) < 0.4)) continue;
      out.push({ x, z });
    }
    return out;
  }

  private sitDown(x: number, z: number): void {
    const p = this.player;
    this.sitting = { x, z };
    p.pos.x = x;
    p.pos.z = z;
    p.anchored = true;
    p.activity = 'sit';
    p.yawOverride = 0;
    // Passers-by leave it to you.
    const h = this.peds.hotspots.find((s) => s.kind === 'sit' && Math.abs(s.x - x) < 0.3 && Math.abs(s.z - z) < 0.3);
    if (h) h.taken = h.slots + 1;
    this.events.emit('seat:sat', {});
  }

  standUp(): void {
    const s = this.sitting;
    if (!s) return;
    const p = this.player;
    this.sitting = null;
    p.anchored = false;
    p.activity = null;
    p.yawOverride = null;
    // A step off the front of the bench.
    p.pos.z = s.z + 0.4;
    this.arena.clamp(p.pos);
    const h = this.peds.hotspots.find((x) => x.kind === 'sit' && Math.abs(x.x - s.x) < 0.3 && Math.abs(x.z - s.z) < 0.3);
    if (h) h.taken = 0;
  }

  /** Mugging: who's been mugged, what they're carrying if they fought back, the 999 call (world/Mugging.ts). */
  private readonly mugs = new Mugging(this.muggingWorld());

  /** What Mugging needs from this world. */
  private muggingWorld(): MuggingWorld {
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const w = this;
    return {
      get level() {
        return w.level;
      },
      get progress() {
        return w.progress;
      },
      get arena() {
        return w.arena;
      },
      get sim() {
        return w.sim;
      },
      get player() {
        return w.player;
      },
      get events() {
        return w.events;
      },
      get lootRng() {
        return w.lootRng;
      },
      get civilians() {
        return w.civilians;
      },
      get cash() {
        return w.cash;
      },
      get archetypeOf() {
        return w.archetypeOf;
      },
      get cops() {
        return w.cops;
      },
      get inFight() {
        return w.inFight;
      },
      get duel() {
        return w.duel;
      },
      get locked() {
        return w.locked;
      },
      get footPatrol() {
        return w.footPatrol;
      },
      get mugCashMult() {
        return w.mugCashMult;
      },
      itemSeq: () => w.itemSeq++,
      dropOnGround: (stack, x, z) => w.dropOnGround(stack, x, z),
      turnHostile: (f, arch) => w.turnHostile(f, arch),
    };
  }

  /**
   * Mug a passer-by (world/Mugging.ts): they hand it over and leg it, or square up and fight for it. Heat either
   * way, and everyone about sees it.
   */
  mug(target: Fighter): { resisted: boolean; items: string[]; cash: number } | null {
    return this.mugs.mug(target);
  }

  private interact(it: Interactable): void {
    switch (it.kind) {
      case 'exit':
        if (it.locked && it.shut && !exitLocked(it.exit, this.progress)) {
          this.events.emit('area:locked', { text: `${it.shut}. Open ${hoursText(it.exit.to)}.` });
          return;
        }
        if (it.locked) {
          const shut = it.exit.shop && !this.progress.isShopOpen(it.exit.shop);
          this.events.emit('area:locked', { text: shut ? `Shutters down. Closed for ${this.progress.shop(it.exit.shop!).closedUntil - this.progress.save.trips} more trips after what happened.` : (it.exit.lockedText ?? 'Locked') });
          return;
        }
        if (this.locked) {
          this.events.emit('area:locked', { text: 'Not while there’s a fight on' });
          return;
        }
        this.requestExit(it.exit);
        return;
      case 'lever':
        if (it.done) return;
        this.progress.set(it.lever.sets);
        for (const g of this.level.gates ?? []) if (g.openFlag === it.lever.sets) this.openGate(g);
        this.events.emit('unlock', { text: it.lever.doneText });
        return;
      case 'station':
        if (it.closed) {
          this.events.emit('area:locked', { text: 'Shutters are down. Closed for now.' });
          return;
        }
        this.events.emit('station', { id: it.station.id, station: it.station });
        return;
      case 'item':
        this.pickUp(it.item);
        return;
      case 'mug':
        this.mugs.mug(it.target);
        return;
      case 'seat':
        if (!it.up) this.sitDown(it.x, it.z);
        return;
      case 'addict':
        this.addictTalking = it.target;
        it.target.facing = this.player.pos.x < it.target.pos.x ? -1 : 1;
        this.events.emit('addict:ask', { name: it.target.appearance.body === 'female' ? 'her' : 'him' });
        return;
      case 'job':
        this.jobs.talkJob(it.f, it.role);
        return;
      case 'dealer':
        it.f.facing = this.player.pos.x < it.f.pos.x ? -1 : 1;
        this.events.emit('dealer:talk', { name: it.f.name, district: this.level.district });
        return;
      case 'deal':
        this.dealing.sellTo(it);
        return;
      case 'container':
        if (it.container.requires && !this.progress.has(it.container.requires)) {
          this.events.emit('area:locked', { text: it.container.lockedText ?? 'Locked' });
          return;
        }
        if (it.empty) {
          this.events.emit('searched', { label: it.container.label.replace(/^Search /, ''), found: [] });
          return;
        }
        this.searching = SEARCH_FRAMES;
        this.searchTarget = it.container;
        return;
    }
  }

  /** Weapons go in your hands; everything else in your pockets. */
  pickUp(g: GroundItem): boolean {
    const idx = this.items.indexOf(g);
    if (idx < 0) return false;
    const d = ITEMS[g.stack.id];
    const p = this.player;
    // Level pickups get a real stack the moment they're taken.
    const stack = g.stack.uid ? g.stack : this.progress.newStack(g.stack.id, g.stack.qty, {});
    if (d.weapon) {
      this.items.splice(idx, 1);
      if (p.weapon) {
        // Swap: the one you were holding goes in your pockets, or on the floor if they're full.
        const old = this.progress.save.held;
        this.progress.save.held = null;
        p.weapon = null;
        if (old) {
          const left = this.progress.pocket(old);
          if (left) this.dropOnGround(left, p.pos.x, p.pos.z);
        }
      }
      p.equipWeapon(d.weapon, stack.hits, stack.mods);
      this.progress.save.held = stack;
      if (g.kept) this.keptTaken(stack.uid, null);
      this.markPickupTaken(g);
      this.events.emit('item:held', { name: d.name });
      return true;
    }
    if (this.progress.spaceFor(stack.id, stack) < 1) {
      this.events.emit('item:full', { name: d.name });
      return false;
    }
    this.items.splice(idx, 1);
    const qty = stack.qty;
    const uid = stack.uid;
    const left = this.progress.pocket(stack);
    if (left) this.items.splice(idx, 0, { ...g, stack: left });
    if (g.kept) this.keptTaken(uid, left);
    this.markPickupTaken(g);
    this.events.emit('item:picked', { name: d.name, qty: qty - (left?.qty ?? 0), rarity: d.rarity, stolen: !!stack.stolen });
    if (left) this.events.emit('item:full', { name: d.name });
    return true;
  }

  private markPickupTaken(g: GroundItem): void {
    if (!g.pickupId) return;
    const def = this.level.pickups.find((p) => p.id === g.pickupId);
    if (def) this.progress.set(g.once ? this.pickupKey(def) : this.restockKey(def));
  }

  /** Key for a repeatable pickup in the current restock window. */
  restockKey(p: PickupDef): string {
    return `restock:${this.level.id}:${p.id}:${Math.floor(this.progress.save.trips / CONTAINER_REFILL_TRIPS)}`;
  }

  private finishSearch(c: ContainerDef): void {
    this.searchTarget = null;
    if (this.isSearched(c)) return;
    this.progress.set(this.containerKey(c));
    const found: string[] = [];
    const give = (id: string, qty: number) => {
      if (!ITEMS[id]) return;
      const left = this.progress.giveItem(id, qty);
      if (left) this.dropOnGround(left, c.x, c.z + 0.4);
      found.push(`${ITEMS[id].name}${qty > 1 ? ` ×${qty}` : ''}${left ? ' (dropped: pockets full)' : ''}`);
    };
    if (c.cash) {
      this.progress.addCash(c.cash);
      found.push(`£${c.cash}`);
    }
    if (c.fixed) for (const f of c.fixed) give(f.id, f.qty ?? 1);
    if (c.loot) {
      const roll = rollLoot(c.loot, () => this.lootRng.next());
      if (roll.cash) {
        this.progress.addCash(roll.cash);
        found.push(`£${roll.cash}`);
      }
      for (const it of roll.items) give(it.id, it.qty);
    }
    this.events.emit('searched', { label: c.label.replace(/^Search /, ''), found });
  }

  private openGate(g: GateDef): void {
    const o = this.gateObstacles.get(g.id);
    if (o) o.solid = false;
    this.events.emit('gate:opened', { label: g.label });
  }

  isGateOpen(g: GateDef): boolean {
    return this.gateObstacles.get(g.id)?.solid === false;
  }

  /** Use a consumable from the inventory screen, applying it to the fighter. */
  /** Sim frame of the last stamina booster, and how many this fight (see BOOSTS_PER_FIGHT). */
  private boostAt = -Infinity;
  private boostsThisFight = 0;
  private boostFighting = false;

  /** The booster cap for the fight you're in: how many more you can take (null out of a fight). */
  get boostsLeft(): number | null {
    this.syncBoostFight();
    if (!this.boostFighting) return null;
    const cap = this.activeBoss || this.encounters.some((e) => e.status === 'active' && e.boss) ? BOOSTS_PER_BOSS : BOOSTS_PER_FIGHT;
    return Math.max(0, cap - this.boostsThisFight);
  }

  /** The wait after a booster, 1 just taken .. 0 ready. */
  get boostWait(): number {
    return Math.max(0, 1 - (this.sim.frame - this.boostAt) / (BOOST_COOLDOWN * SIM_HZ));
  }

  /** A new fight starts the count again. */
  private syncBoostFight(): void {
    const now = this.inFight;
    if (now && !this.boostFighting) this.boostsThisFight = 0;
    this.boostFighting = now;
  }

  useItem(uid: string): { ok: boolean; text: string } {
    const st = this.progress.save.inventory.find((x) => x.uid === uid);
    const boost = !!(st && ITEMS[st.id]?.boost);
    if (boost) {
      const left = this.boostsLeft;
      if (left === 0) return { ok: false, text: this.activeBoss ? `No more boosters this fight (${BOOSTS_PER_BOSS} against a boss)` : `No more boosters this fight (${BOOSTS_PER_FIGHT} a fight)` };
      if (this.boostWait > 0) return { ok: false, text: `Booster in ${Math.ceil((this.boostWait * BOOST_COOLDOWN))} s` };
    }
    const r = this.progress.use(uid);
    if (r.ok && boost) {
      this.boostAt = this.sim.frame;
      if (this.boostFighting) this.boostsThisFight++;
    }
    if (!r.ok) return { ok: false, text: r.reason };
    if (r.treated) this.progress.applyModifiers(this.player, this.difficulty);
    const v = this.player.vitals;
    const before = v.health;
    const heal = r.heal + r.healPct * v.maxHealth;
    if (heal > 0) v.heal(heal);
    if (r.stamina > 0) v.restoreStamina(r.stamina);
    const gained = Math.round(v.health - before);
    const treated = r.treated ? ` · treated: ${r.treated.toLowerCase()}` : '';
    return { ok: true, text: `${r.name}${gained > 0 ? `: +${gained} health` : ''}${r.stamina > 0 ? `${gained > 0 ? ',' : ':'} +${r.stamina} stamina` : ''}${treated}` };
  }

  /** Put something down from the inventory screen. */
  dropFromInventory(uid: string, qty = Infinity): boolean {
    const st = this.progress.drop(uid, qty);
    if (!st) return false;
    this.dropOnGround(st, this.player.pos.x + this.player.facing * 0.4, this.player.pos.z);
    return true;
  }

  /** Equip a weapon from your pockets (inventory screen). */
  holdFromInventory(uid: string): boolean {
    const r = this.progress.hold(uid);
    if (!r.ok) return false;
    const st = this.progress.save.held!;
    this.player.equipWeapon(ITEMS[st.id].weapon!, st.hits, st.mods);
    return true;
  }

  /** Put the weapon in your hands away (inventory screen). */
  putAwayWeapon(): boolean {
    const r = this.progress.unhold();
    if (!r.ok) return false;
    this.player.weapon = null;
    return true;
  }

  /** Sim frame of the last medical or food use from the hotbar: a short wait between them, so healing is a choice in a fight, not a button to mash. */
  private hotbarAt = -Infinity;

  /** How much of the wait after a medical or food use is left, 1 just used .. 0 ready. */
  get hotbarWait(): number {
    return Math.max(0, 1 - (this.sim.frame - this.hotbarAt) / (HOTBAR_COOLDOWN * SIM_HZ));
  }

  /**
   * Use a hotbar slot (items/hotbar.ts), in or out of a fight: patch up, eat or drink the slot's item, or draw
   * its weapon (put it away when it's the one in your hands and there's no other). Afterwards the slot keeps its
   * item, or pulls in the next suitable thing from your pockets when that was the last of it.
   */
  useHotbar(slot: HotbarSlot): { ok: boolean; text: string; next?: string | null } {
    const p = this.player;
    if (p.vitals.health <= 0 || !p.isFree) return { ok: false, text: 'Not now' };
    // The wait is for patching up and eating; drawing or putting away a weapon never waits on it.
    if (slot !== 'weapon' && this.sim.frame - this.hotbarAt < HOTBAR_COOLDOWN * SIM_HZ) return { ok: false, text: 'Hang on' };
    const s = this.progress.save;
    const v = hotbarView(s, slot);
    let r: { ok: boolean; text: string };
    if (slot === 'weapon') {
      if (v.stack) {
        const name = ITEMS[v.stack.id].name;
        r = this.holdFromInventory(v.stack.uid) ? { ok: true, text: `${name} out` } : { ok: false, text: 'Can’t right now' };
      } else if (v.inHand) {
        const name = ITEMS[v.inHand.id].name;
        r = this.putAwayWeapon() ? { ok: true, text: `${name} away` } : { ok: false, text: 'Your pockets are full' };
      } else r = { ok: false, text: 'No weapon on you' };
    } else if (!v.stack) {
      r = { ok: false, text: slot === 'medic' ? 'Nothing to patch up with' : slot === 'stamina' ? 'Nothing to get your legs back' : 'Nothing to eat or drink' };
    } else r = this.useItem(v.stack.uid);
    if (!r.ok) return r;
    if (slot !== 'weapon') this.hotbarAt = this.sim.frame;
    const next = refillHotbar(s, slot);
    this.events.emit('hotbar:used', { slot });
    return { ...r, next };
  }

  // ---- exits ----------------------------------------------------------------------

  private checkEdgeExits(cmd: CommandFrame): void {
    const p = this.player;
    if (!p.isFree || this.exitRequested) return;
    const b = this.arena.bounds;
    let pushing: 'left' | 'right' | null = null;
    if (p.pos.x <= b.minX + 0.05 && cmd.moveX < -0.5) pushing = 'left';
    else if (p.pos.x >= b.maxX - 0.05 && cmd.moveX > 0.5) pushing = 'right';
    if (!pushing) {
      this.edgePush = 0;
      this.turnIn(cmd);
      return;
    }
    const ex = this.level.exits.find((e) => e.kind === 'edge' && e.side === pushing);
    if (!ex) return;
    // The next district on the long street: keep walking, there is nothing to push against.
    if (ex.seam && !exitLocked(ex, this.progress)) return this.requestExit(ex);
    this.edgePush++;
    if (this.edgePush < 12) return;
    if (exitLocked(ex, this.progress)) {
      if (this.sim.frame - this.lockedMsgAt > 2 * SIM_HZ) {
        this.lockedMsgAt = this.sim.frame;
        this.events.emit('area:locked', { text: lockedMessage(ex, this.progress, this.level.id) });
      }
      return;
    }
    this.requestExit(ex);
  }

  /**
   * Walk up into a junction's gap and you turn into the side street, the way you'd walk round a corner: no stopping
   * to press USE. A short push against the back of the pavement in the mouth, so brushing past doesn't take you in.
   */
  private turnPush = 0;
  private turnIn(cmd: CommandFrame): void {
    const p = this.player;
    const b = this.arena.bounds;
    const ex = cmd.moveZ < -0.5 && p.pos.z <= b.minZ + 0.12 ? this.level.exits.find((e) => isJunction(e) && Math.abs(p.pos.x - e.x) < JUNCTION_GAP - 0.5) : undefined;
    if (!ex) {
      this.turnPush = 0;
      return;
    }
    if (++this.turnPush < TURN_PUSH) return;
    if (exitLocked(ex, this.progress)) {
      if (this.sim.frame - this.lockedMsgAt > 2 * SIM_HZ) {
        this.lockedMsgAt = this.sim.frame;
        this.events.emit('area:locked', { text: lockedMessage(ex, this.progress, this.level.id) });
      }
      return;
    }
    this.requestExit(ex);
  }

  private requestExit(ex: ExitDef): void {
    if (this.exitRequested) return;
    this.exitRequested = true;
    this.events.emit('area:exit', { to: ex.to, entry: ex.toEntry, seam: ex.seam === true });
  }

  /** Health and stamina to take into the next area (the weapon in your hands is in the save). */
  carry(): { health: number; stamina: number } {
    return { health: this.player.vitals.health, stamina: this.player.vitals.stamina };
  }
}

/** An exit you can't use yet. */
export function exitLocked(ex: ExitDef, progress: Progress): boolean {
  if (ex.custody && progress.save.police.serving) return true;
  if (ex.shop && !progress.isShopOpen(ex.shop)) return true;
  if (ex.requires && !progress.has(ex.requires)) return true;
  if (ex.rep && repIn(progress, ex.rep.district) < ex.rep.min) return true;
  return !!ex.requiresAll && ex.requiresAll.some((f) => !progress.has(f));
}

const BREAK_LABELS: Record<BreakableDef['kind'], string> = {
  crate: 'Crate smashed',
  pallet: 'Pallet smashed',
  chair: 'Chair smashed',
  table: 'Table smashed',
  tv: 'Telly smashed',
  boxes: 'Boxes knocked over',
  window: 'Window smashed',
  barrel: 'Barrel knocked over',
};

/** One of your crew in this area. */
export interface CrewMember {
  f: Fighter;
  def: CompanionDef;
  brain: CompanionBrain;
  downAt: number;
  /** A weapon knocked out of their hand: they keep hold of it and pick it back up when they're up. */
  pocket: { data: WeaponData; hits: number; mods?: WeaponMods } | null;
  weaponId: string | null;
  /** Not in yet (coming through the door after you). */
  waiting?: boolean;
  enterAt?: number;
  saidAt?: number;
}

/** A bunged officer strolling off down the street. */
class LeaveBrain {
  constructor(private readonly dir: number) {}
  think(): CommandFrame {
    return { ...emptyCommand(), moveX: this.dir };
  }
}
