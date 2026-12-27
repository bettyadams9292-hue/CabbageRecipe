/**
 * The people about, out of World.ts: passers-by (spawned near you, walking the pavement's lanes, stopping at
 * hotspots, going into and out of shops, getting out of a fight's way, despawned out of sight), people using the
 * Metro's stairs, and passengers getting on and off a train. World keeps its `civilians` list (other code reads it)
 * and shares it with this; everything else of World's this needs comes through `PedestrianWorld`.
 */
import { type CharacterAppearance } from '../character/Appearance';
import { npc } from '../characters/npcs';
import { kerbFor } from '../city/street';
import { Rng } from '../core/Rng';
import { getStyle } from '../data/styles';
import { Fighter } from '../fighter/Fighter';
import { type AreaId } from '../progress/Progress';
import { KNOWN_FACE_HEAT } from '../progress/heat';
import { hash01 } from '../realty/catalogue';
import { defaultAttributes } from '../stats/Stats';
import { metroVisit, trainAt } from '../travel/metro';
import { CIVILIAN_DENSITY, CivilianBrain, DESPAWN, type Hotspot, PAIR_SHARE, SHOP_IN, SHOP_OUT, SPAWN_MAX, SPAWN_MIN } from './civilians';
import { clockOf } from './clock';
import { crowdShare } from './daylight';
import { isOpenAt } from './hours';
import { PLATFORM_X0, PLATFORM_X1, STAIRS_X, TRAIN_DOORS } from './metroLevels';
import { folkKind, STROLL } from './streetFolk';
import { isSubwayStairs } from './strip';
import type { EventBus } from '../core/EventBus';
import type { Simulation } from '../core/Simulation';
import type { Progress as ProgressT } from '../progress/Progress';
import type { LevelDef } from './LevelTypes';
import type { Arena } from './Arena';
import type { WorldEvents } from './World';

/** A passer-by and what drives them. */
export type Civilian = { f: Fighter; brain: CivilianBrain };

/** What the people about need from World. */
export interface PedestrianWorld {
  readonly level: LevelDef;
  readonly progress: ProgressT;
  readonly arena: Arena;
  readonly sim: Simulation;
  readonly player: Fighter;
  readonly lootRng: Rng;
  readonly events: EventBus<WorldEvents>;
  /** The list World keeps, shared. */
  readonly civilians: Civilian[];
  /** Who drives each fighter (World's map; passers-by are added and taken out as they come and go). */
  readonly brains: { set(f: Fighter, b: CivilianBrain): unknown; has(f: Fighter): boolean; delete(f: Fighter): boolean };
  readonly activeEncounter: unknown;
  readonly locked: boolean;
  readonly enemies: readonly Fighter[];
  readonly police: readonly Fighter[];
  readonly crew: readonly { f: Fighter }[];
  readonly bail: { crew: Set<Fighter> } | null;
  readonly mugged: { has(f: Fighter): boolean };
  readonly addicts: { delete(f: Fighter): boolean };
  readonly crowdMult: number;
  readonly roughShare: number;
  readonly addictShare: number;
  /** Said "people know your face round here" yet this visit. */
  knownSaid: boolean;
  /** The addict you're talking to, if any. */
  addictTalking: Fighter | null;
  /** The next free fighter id. */
  nextId(): number;
  /** What a passer-by says and does as who they are (streetFolk.ts). */
  folk(c: Civilian, frame: number, calm: boolean): void;
}

export class Pedestrians {
  constructor(private readonly w: PedestrianWorld) {}

  /** World's list of passers-by. */
  private get civilians(): Civilian[] {
    return this.w.civilians;
  }

  /** Where people stop: shop doors to look in, outside the pub, benches, spots to chat (seats read these too). */
  hotspots: Hotspot[] = [];
  private civLanes: number[] = [];
  private civCap = 0;

  setUp(): void {
    const usual = CIVILIAN_DENSITY[this.w.level.id as AreaId] ?? 0;
    if (!usual) return;
    // Fewer about late on, more where the bars are (world/daylight.ts).
    const cap = Math.max(1, Math.round(usual * crowdShare(clockOf(this.w.progress), this.w.level.id) * this.w.crowdMult));
    this.civCap = cap;
    const b = this.w.arena.bounds;
    // On streets with a road, people keep to the pavement behind the kerb.
    const kerb = kerbFor(this.w.level);
    this.civMaxZ = kerb === null ? Infinity : kerb - 0.15;
    const edge = Math.min(b.maxZ, this.civMaxZ);
    if (kerb === null) {
      this.civLanes = [b.minZ + 0.45, b.minZ + 1.0, b.maxZ - 0.4].filter((z) => z < b.maxZ - 0.1);
    } else {
      // A pavement is narrower than the whole street: lanes spread evenly across it, and a few
      // fewer people so it doesn't jam.
      // Clear of the shop doorways and benches where people stand (the back 0.7 m).
      const z0 = b.minZ + 0.75;
      const z1 = edge - 0.25;
      const n = z1 > z0 ? Math.min(3, Math.floor((z1 - z0) / 0.4) + 1) : 1;
      this.civLanes = n > 1 ? Array.from({ length: n }, (_, i) => z0 + ((z1 - z0) * i) / (n - 1)) : [(z0 + Math.max(z0, z1)) / 2];
      this.civCap = Math.max(1, Math.round(cap * 0.7));
    }
    const hs: Hotspot[] = [];
    // Shop doors on the street are somewhere to stop and look. Not someone's front door, and not inside the
    // shopping centre, where the whole glass frontage is the window and shoppers already mill about the units.
    if (this.w.level.theme !== 'mall')
      for (const ex of this.w.level.exits) if (ex.kind === 'door' && ex.to !== 'property') hs.push({ kind: 'browse', x: ex.x + 1.3, z: b.minZ + 0.35, facing: -1, slots: 1, taken: 0 });
    for (const f of this.w.level.facades) {
      if (f.kind === 'pub' || f.kind === 'club' || f.kind === 'casino') hs.push({ kind: 'group', x: (f.x0 + f.x1) / 2 + 2, z: b.minZ + 0.7, slots: 3, taken: 0 });
    }
    for (const pr of this.w.level.props) if (pr.kind === 'bench') hs.push({ kind: 'sit', x: pr.x, z: pr.z + 0.15, facing: 1, slots: 1, taken: 0 });
    for (let x = b.minX + 8; x < b.maxX - 6; x += 18) hs.push({ kind: 'chat', x: x + this.w.lootRng.next() * 6, z: b.minZ + 0.6, slots: 2, taken: 0 });
    // Hotspots must be standable.
    this.hotspots = hs.filter((h) => !this.w.arena.blocked(h.x, h.z, 0.3) && h.x > b.minX + 1 && h.x < b.maxX - 1);
    // A few people already about when you arrive (just off-screen).
    for (let i = 0; i < Math.ceil(cap / 2); i++) this.spawn();
  }

  /** Shop doors open now that people go in and out of (not houses, not shut shops). */
  private shopDoors(): { x: number }[] {
    const clock = clockOf(this.w.progress);
    if (this.w.level.theme === 'mall') return [];
    return this.w.level.exits.filter((e) => e.kind === 'door' && e.to !== 'property' && !isSubwayStairs(this.w.level, e) && isOpenAt(e.to, clock) && !this.w.arena.blocked(e.x, this.w.arena.bounds.minZ + 0.3, 0.25));
  }

  /** Pedestrians' front limit (the kerb on streets with a road). */
  private civMaxZ = Infinity;

  spawn(): void {
    /**
     * How many regulars a district has. Every new look is a person built from scratch (morphing the body and
     * cutting their clothes: a stall of a tenth of a second or more on a phone), and built people are kept
     * (HumanBuilder's templates), so a district's crowd stops costing anything once you've seen them all.
     */
    const NPC_POOL = 28;
    const p = this.w.player;
    const b = this.w.arena.bounds;
    const rng = this.w.lootRng;
    // Sometimes they're stood at a hotspot already; otherwise walking in from either side.
    const free = this.hotspots.filter((h) => h.taken < h.slots && Math.abs(h.x - p.pos.x) > SPAWN_MIN && Math.abs(h.x - p.pos.x) < SPAWN_MAX + 4);
    let x: number;
    let z: number;
    const spot = free.length && rng.next() < 0.5 ? free[Math.floor(rng.next() * free.length)] : null;
    // Or out of a shop door, near enough to see them step out.
    const doors = spot ? [] : this.shopDoors().filter((d) => Math.abs(d.x - p.pos.x) > 2.5 && Math.abs(d.x - p.pos.x) < SPAWN_MAX);
    const door = doors.length && rng.next() < SHOP_OUT ? doors[Math.floor(rng.next() * doors.length)] : null;
    if (spot) {
      x = spot.x;
      z = spot.z;
    } else if (door) {
      x = door.x;
      z = b.minZ + 0.3;
    } else {
      const side = rng.next() < 0.5 ? -1 : 1;
      x = p.pos.x + side * (SPAWN_MIN + rng.next() * (SPAWN_MAX - SPAWN_MIN));
      if (x < b.minX + 0.5 || x > b.maxX - 0.5) x = p.pos.x - side * (SPAWN_MIN + rng.next() * (SPAWN_MAX - SPAWN_MIN));
      if (x < b.minX + 0.5 || x > b.maxX - 0.5) return;
      z = this.civLanes[Math.floor(rng.next() * this.civLanes.length)];
    }
    if (this.w.arena.blocked(x, z, 0.3)) return;
    if (this.w.sim.fighters.some((o) => Math.abs(o.pos.x - x) < 0.8 && Math.abs(o.pos.z - z) < 0.6)) return;
    const seed = Math.floor(rng.next() * 1e6);
    const r = new Rng(seed);
    // One of the district's regulars (a stable pool of people: the same one always looks the same).
    const look: CharacterAppearance = npc(this.w.level.id, seed % NPC_POOL).appearance;
    const f = new Fighter({ id: this.w.nextId(), name: 'Passer-by', team: 'neutral', attributes: defaultAttributes(4), style: getStyle('street'), x, z, appearance: look });
    f.background = true;
    // Who they are (streetFolk.ts), from their own seed so it never shifts anyone else's walk.
    const kind = !this.w.progress.save.tutorial.essentialDone
      ? 'ordinary'
      : hash01(`drunk:${seed}`) < this.w.roughShare
        ? 'rough'
        : hash01(`addict:${seed}`) < this.w.addictShare
          ? 'addict'
          : folkKind(this.w.level.district, hash01(`folk:${seed}`));
    const [lo, hi] = STROLL[kind];
    f.stats.addModifier({ id: 'stroll', source: 'civilian', stat: 'moveSpeedMult', mul: lo + r.next() * (hi - lo) });
    this.w.sim.add(f);
    const brain = new CivilianBrain(f, this.w.arena, r, this.civLanes, 'walk', () => this.w.sim.fighters, this.civMaxZ);
    brain.kind = kind;
    if (spot) brain.claim(spot, spot.taken, this.w.sim.frame);
    else if (door) {
      brain.dir = rng.next() < 0.5 ? 1 : -1;
      brain.considered.add(door.x);
    } else brain.dir = x < p.pos.x ? 1 : -1;
    if (this.w.activeEncounter) brain.react(p.pos.x, this.w.sim.frame);
    this.w.brains.set(f, brain);
    this.civilians.push({ f, brain });
    // Some are out together: a friend walking alongside, at their pace.
    if (!spot && !door && kind !== 'addict' && this.civilians.length < this.civCap && rng.next() < PAIR_SHARE) {
      const side: 1 | -1 = z + 0.58 < this.civLanes[this.civLanes.length - 1] + 0.3 ? 1 : -1;
      const z2 = z + side * 0.58;
      if (!this.w.arena.blocked(x, z2, 0.3) && z2 < this.civMaxZ && z2 > b.minZ + 0.25) {
        const seed2 = Math.floor(rng.next() * 1e6);
        const r2 = new Rng(seed2);
        const f2 = new Fighter({ id: this.w.nextId(), name: 'Passer-by', team: 'neutral', attributes: defaultAttributes(4), style: getStyle('street'), x, z: z2, appearance: npc(this.w.level.id, seed2 % NPC_POOL).appearance });
        f2.background = true;
        f2.stats.addModifier({ id: 'stroll', source: 'civilian', stat: 'moveSpeedMult', mul: f.stats.moveSpeedMultiplier });
        this.w.sim.add(f2);
        const b2 = new CivilianBrain(f2, this.w.arena, r2, this.civLanes, 'walk', () => this.w.sim.fighters, this.civMaxZ);
        b2.kind = kind === 'rough' ? 'rough' : 'ordinary';
        b2.dir = brain.dir;
        b2.follow = brain;
        b2.followSide = side;
        b2.friend = f;
        brain.friend = f2;
        this.w.brains.set(f2, b2);
        this.civilians.push({ f: f2, brain: b2 });
      }
    }
  }

  /**
   * People using the stairs, the way you do at home (Game.walkStairs): on a street with a station, now and then a
   * passer-by at the stairwell turns in and walks down out of sight; in a station, passengers come down from the
   * street and walk off along the hall, and some walk up and out. Each is carried along its path by hand
   * (anchored, so the walkway bounds don't hold them), with the walk playing from the movement.
   */
  private stairGoers: { f: Fighter; path: { x: number; y: number; z: number }[]; leg: number; at: number; gone: boolean; brain?: CivilianBrain }[] = [];
  private stairClock = 0;

  private stairwells(): { x: number; down: boolean }[] {
    if (this.w.level.theme === 'metro') return [{ x: STAIRS_X, down: false }];
    return this.w.level.exits.filter((e) => isSubwayStairs(this.w.level, e)).map((e) => ({ x: e.x, down: true }));
  }

  updateStairs(): void {
    const dt = 1 / 60;
    const wells = this.stairwells();
    if (!wells.length || !this.civCap) return;
    const back = this.w.arena.bounds.minZ;
    // Carry everyone already on the stairs.
    for (const g of this.stairGoers) {
      const a = g.path[g.leg];
      const b = g.path[g.leg + 1];
      if (!b) {
        g.gone = true;
        continue;
      }
      const len = Math.max(0.01, Math.hypot(b.x - a.x, b.y - a.y, b.z - a.z));
      g.at += (1.05 * dt) / len;
      const t = Math.min(1, g.at);
      g.f.pos.x = a.x + (b.x - a.x) * t;
      g.f.pos.y = a.y + (b.y - a.y) * t;
      g.f.pos.z = a.z + (b.z - a.z) * t;
      g.f.vel.x = g.f.vel.z = 0;
      if (Math.abs(b.x - a.x) > 0.05) g.f.facing = b.x > a.x ? 1 : -1;
      if (t >= 1) {
        g.leg++;
        g.at = 0;
      }
    }
    for (const g of this.stairGoers.filter((x) => x.gone)) {
      if (g.brain) {
        // Down off the street stairs into the station: hand them back to walking about.
        g.f.anchored = false;
        g.f.pos.y = 0;
        this.w.brains.set(g.f, g.brain);
        g.brain.dir = 1;
      } else {
        this.w.sim.remove(g.f);
        const i = this.civilians.findIndex((c) => c.f === g.f);
        if (i >= 0) this.civilians.splice(i, 1);
      }
    }
    this.stairGoers = this.stairGoers.filter((g) => !g.gone);
    if (this.w.activeEncounter || this.w.locked) return;
    this.stairClock += dt;
    if (this.stairClock < 1.5) return;
    this.stairClock = 0;
    const rng = this.w.lootRng;
    for (const w of wells) {
      if (w.down) {
        // A passer-by walking past the top of the stairs turns in and goes down.
        const c = this.civilians.find((c) => this.w.brains.has(c.f) && Math.abs(c.f.pos.x - w.x) < 0.9 && !c.f.isKO && c.f.team === 'neutral');
        if (!c || rng.next() > 0.45) continue;
        this.w.brains.delete(c.f);
        c.brain.release();
        c.f.anchored = true;
        const top = { x: w.x, y: 0, z: back - 0.1 };
        this.stairGoers.push({ f: c.f, path: [{ ...c.f.pos }, { x: w.x, y: 0, z: back + 0.2 }, top, { x: w.x, y: -3.0, z: back - 5.2 }], leg: 0, at: 0, gone: false });
      } else {
        // In the station: someone comes down from the street, or a passenger by the stairs walks up and out.
        const leaving = this.civilians.find((c) => this.w.brains.has(c.f) && Math.abs(c.f.pos.x - w.x) < 1.6 && !c.f.isKO && c.f.team === 'neutral');
        if (leaving && rng.next() < 0.5) {
          this.w.brains.delete(leaving.f);
          leaving.brain.release();
          leaving.f.anchored = true;
          const foot = { x: w.x, y: 0, z: back + 0.15 };
          this.stairGoers.push({ f: leaving.f, path: [{ ...leaving.f.pos }, foot, { x: w.x, y: 3.3, z: back - 4.8 }], leg: 0, at: 0, gone: false });
        } else if (this.civilians.length < this.civCap && rng.next() < 0.55) {
          this.spawn();
          const c = this.civilians[this.civilians.length - 1];
          if (!c || this.stairGoers.some((g) => g.f === c.f)) continue;
          const brain = c.brain;
          this.w.brains.delete(c.f);
          c.f.anchored = true;
          const top = { x: w.x, y: 3.3, z: back - 4.8 };
          c.f.pos.x = top.x;
          c.f.pos.y = top.y;
          c.f.pos.z = top.z;
          this.stairGoers.push({ f: c.f, path: [top, { x: w.x, y: 0, z: back + 0.15 }, { x: w.x + 1.2, y: 0, z: back + 0.9 }], leg: 0, at: 0, gone: false, brain });
        }
      }
    }
  }

  /** The last train phase seen, so passengers get off and on once a stop. */
  private trainPhase = '';

  /**
   * A train stopping: when its doors open a few people step off onto the platform and walk on, and a few waiting on
   * the platform get on (walked to the nearest door and inside, then gone with the train). Carried like the stair
   * goers (anchored, moved by hand), so nobody walks through the carriage side.
   */
  updatePassengers(): void {
    const st = trainAt(metroVisit());
    const was = this.trainPhase;
    this.trainPhase = st.phase;
    if (st.phase !== 'in' || was === 'in' || !this.civCap || this.w.activeEncounter) return;
    const rng = this.w.lootRng;
    const inside = -3.2;
    const edge = -1.55;
    // Off.
    const off = 1 + Math.floor(rng.next() * 2);
    for (let i = 0; i < off && this.civilians.length < this.civCap; i++) {
      this.spawn();
      const c = this.civilians[this.civilians.length - 1];
      if (!c || this.stairGoers.some((g) => g.f === c.f)) continue;
      const brain = c.brain;
      this.w.brains.delete(c.f);
      c.f.anchored = true;
      const d = TRAIN_DOORS[Math.floor(rng.next() * TRAIN_DOORS.length)];
      c.f.pos.x = d;
      c.f.pos.y = 0;
      c.f.pos.z = inside;
      this.stairGoers.push({ f: c.f, path: [{ x: d, y: 0, z: inside }, { x: d, y: 0, z: edge }, { x: d + (rng.next() < 0.5 ? -1 : 1), y: 0, z: -0.6 }], leg: 0, at: 0, gone: false, brain });
    }
    // On.
    const waiting = this.civilians.filter((c) => this.w.brains.has(c.f) && !c.f.isKO && c.f.team === 'neutral' && c.f.pos.x > PLATFORM_X0 && c.f.pos.x < PLATFORM_X1);
    for (const c of waiting.slice(0, 2)) {
      if (rng.next() < 0.4) continue;
      this.w.brains.delete(c.f);
      c.brain.release();
      c.f.anchored = true;
      const d = TRAIN_DOORS.reduce((a, b) => (Math.abs(b - c.f.pos.x) < Math.abs(a - c.f.pos.x) ? b : a));
      this.stairGoers.push({ f: c.f, path: [{ ...c.f.pos }, { x: d, y: 0, z: edge }, { x: d, y: 0, z: inside }], leg: 0, at: 0, gone: false });
    }
  }

  remove(i: number): void {
    const c = this.civilians[i];
    c.brain.release();
    this.w.addicts.delete(c.f);
    if (this.w.addictTalking === c.f) this.w.addictTalking = null;
    this.w.sim.remove(c.f);
    this.w.brains.delete(c.f);
    this.civilians.splice(i, 1);
  }

  update(): void {
    if (!this.civCap) return;
    const p = this.w.player;
    const frame = this.w.sim.frame;
    const calm = !this.w.activeEncounter && !this.w.locked && !this.w.enemies.some((e) => !e.isKO && !this.w.bail?.crew.has(e));
    // A known face round here: the nervy and the nosy cross the road when you get close (the steady don't).
    const known = this.w.progress.heatIn().street >= KNOWN_FACE_HEAT;
    if (known && !this.w.knownSaid && this.civilians.length) {
      this.w.knownSaid = true;
      this.w.events.emit('known:face', { district: this.w.level.district });
    }
    // The stretch of street the fight takes up (you, everyone in it, and your crew), as it moves: anyone in it, or
    // about to walk into it, gets out of it to the nearer end and past (they used to stand between two fighters).
    let lo = Infinity;
    let hi = -Infinity;
    if (!calm) {
      const in_ = [p, ...this.w.enemies.filter((e) => !e.isKO && !this.w.bail?.crew.has(e) && Math.abs(e.pos.x - p.pos.x) < 14), ...this.w.police.filter((e) => !e.isKO), ...this.w.crew.map((m) => m.f)];
      for (const f of in_) {
        lo = Math.min(lo, f.pos.x);
        hi = Math.max(hi, f.pos.x);
      }
    }
    for (const c of this.civilians) {
      if (calm) c.brain.calm(frame);
      else if (frame % 10 === c.f.id % 10 && !this.w.mugged.has(c.f)) c.brain.clearOf(lo, hi, frame);
      if (known && calm && frame % 15 === c.f.id % 15 && c.brain.temper !== 'steady' && c.brain.activity !== 'flee' && Math.abs(c.f.pos.x - p.pos.x) < 2.4 && Math.abs(c.f.pos.z - p.pos.z) < 1.6) c.brain.react(p.pos.x, frame);
      c.f.ambientPose = c.brain.pose;
      this.w.folk(c, frame, calm);
      // Walkers passing a free hotspot sometimes stop there.
      // (One of a pair doesn't wander off on their own; the one leading stops with their friend, or not at all.)
      if (c.brain.activity === 'walk' && !c.brain.follow && !c.brain.goal && frame % 20 === c.f.id % 20) {
        const mate = c.brain.friend ? this.civilians.find((q) => q.f === c.brain.friend) : undefined;
        const need = mate ? 2 : 1;
        const h = this.hotspots.find((s) => s.slots - s.taken >= need && (mate ? s.kind === 'chat' || s.kind === 'group' : true) && Math.abs(s.x - c.f.pos.x) < 0.6);
        if (h && this.w.lootRng.next() < 0.35 && !this.w.sim.fighters.some((o) => o !== c.f && o !== mate?.f && Math.abs(o.pos.x - h.x) < 0.5 && Math.abs(o.pos.z - h.z) < 0.4 && !this.civilians.some((q) => q.f === o && q.brain.spot === h))) {
          c.brain.claim(h, h.taken, frame);
          if (mate) {
            mate.brain.parted();
            mate.brain.claim(h, h.taken, frame);
            // They leave together too: the stop ends for both at once.
            mate.brain.until = c.brain.until;
          }
        }
      }
    }
    // Gone into a shop: through the door and off the street.
    for (let i = this.civilians.length - 1; i >= 0; i--) {
      const c = this.civilians[i];
      if (!c.brain.arrived) continue;
      for (const o of this.civilians) if (o.brain.follow === c.brain) o.brain.parted();
      this.remove(i);
    }
    // Now and then a walker heading towards an open shop goes in (each thinks about each door once).
    if (calm && frame % 20 === 0)
      for (const c of this.civilians) {
        const br = c.brain;
        if (br.activity !== 'walk' || br.goal || br.standAt || br.follow || br.kind === 'addict') continue;
        for (const d of this.shopDoors()) {
          const ahead = (d.x - c.f.pos.x) * br.dir;
          if (ahead < 2 || ahead > 9 || br.considered.has(d.x)) continue;
          br.considered.add(d.x);
          if (hash01(`shopper:${c.f.id}:${d.x}:${this.w.progress.save.trips}`) < SHOP_IN) br.goal = { x: d.x, z: this.w.arena.bounds.minZ + 0.25 };
          break;
        }
      }
    if (frame % 30 !== 0) return;
    for (let i = this.civilians.length - 1; i >= 0; i--) {
      const f = this.civilians[i].f;
      const b = this.w.arena.bounds;
      const gone = Math.abs(f.pos.x - p.pos.x) > DESPAWN || f.pos.x <= b.minX + 0.3 || f.pos.x >= b.maxX - 0.3;
      if (gone) this.remove(i);
    }
    if (!this.w.activeEncounter && !this.w.locked && this.civilians.length < this.civCap) this.spawn();
  }
}
