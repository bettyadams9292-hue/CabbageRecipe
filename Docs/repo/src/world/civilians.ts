import { emptyCommand, type CommandFrame } from '../input/Commands';
import type { Fighter } from '../fighter/Fighter';
import type { Arena } from './Arena';
import type { Rng } from '../core/Rng';
import type { AreaId } from '../progress/Progress';
import type { FolkKind } from './streetFolk';

/**
 * Ambient pedestrians. Neutral fighters (they can't be hit and nobody
 * targets them) that walk the pavements, browse shop windows, chat in pairs,
 * hang about outside pubs and sit on benches. Only a handful exist at once,
 * spawned just off-screen around the player and removed once well behind,
 * so the street feels busy without the cost of a crowd.
 */

export type CivilianActivity = 'walk' | 'browse' | 'chat' | 'group' | 'sit' | 'flee' | 'watch' | 'wait';

/** How someone takes trouble: runs from it, stops to watch it, or just gives it a wide berth. */
export type Temper = 'nervy' | 'nosy' | 'steady';

/** How busy each street is (max pedestrians alive near you). Not listed = nobody about. */
export const CIVILIAN_DENSITY: Partial<Record<AreaId, number>> = {
  // The Metro's stations: passengers in the hall and waiting on the platform.
  metro_tanner_road: 6, metro_high_street: 8, metro_market_square: 9, metro_canal_docks: 5, metro_riverside: 8, metro_neon_mile: 7, metro_deep_line: 4,
  estate: 5, high_street: 9, city: 9, subway: 4, residential: 6, leisure: 6, stadium: 6, market: 7, mall: 8, precinct: 7, nightlife: 8,
  ind_estate: 4, docks: 2, car_park: 2, underground: 5, alleys: 2, industrial: 3,
  // Side streets (world/sideStreets.ts): quieter than the main road, but never dead. Neon Alley and Cooper's Yard
  // are cut-throughs people use; the towpath and Harrow Cut barely anyone.
  mill_lane: 3, canal_towpath: 2, tanner_footpath: 3, terrace_walk: 4, gasworks_road: 2, railway_arches: 3, chandlers_lane: 2,
  coopers_yard: 4, neon_alley: 5, harrow_cut: 2,
};

/** Spawn and despawn distances from the player (m). The camera shows about ±9 m. */
export const SPAWN_MIN = 11;
export const SPAWN_MAX = 17;
export const DESPAWN = 22;
/** Out together: the share of walkers with a friend alongside. */
export const PAIR_SHARE = 0.18;
/** The chance a walker heading towards an open shop goes in. */
export const SHOP_IN = 0.14;
/** The share of new walkers who come out of a shop door rather than walking in from off the street. */
export const SHOP_OUT = 0.3;
/** A walker's speed at a full stride, for guessing before they've got going (m/s; Fighter WALK_SPEED × a stroll). */
const WALK_GUESS = 1.4;

/** A place people stop: a shop window, a pub doorway, a bench. */
export interface Hotspot {
  kind: 'browse' | 'chat' | 'group' | 'sit';
  x: number;
  z: number;
  /** For benches: which way they face. */
  facing?: 1 | -1;
  /** How many it holds. */
  slots: number;
  taken: number;
}

/**
 * One pedestrian's mind.
 *
 * Walking: keeps to a lane of their own, and deals with whoever is ahead the
 * way people do. Oncoming or standing: pick a side once (everyone keeps to
 * the same hand, so two people never mirror each other) and commit to it
 * until past. Slower walker in front: overtake if there's room, otherwise
 * drop to their pace. No room at all: wait, and only turn back when patience
 * runs out.
 *
 * Trouble: each person has a temper. The nervy run, the nosy back off and
 * watch, the steady turn away from it and carry on.
 */
export class CivilianBrain {
  activity: CivilianActivity;
  /** Lane depth to walk along. */
  laneZ: number;
  dir: 1 | -1;
  /** Frame to move on from a stop. */
  until = 0;
  spot: Hotspot | null = null;
  /** Where to stand at the spot (offset for pairs and groups). */
  standAt: { x: number; z: number; face: 1 | -1 } | null = null;
  readonly temper: Temper;
  /** Who they are (world/streetFolk.ts): set by the World when they're made. */
  kind: FolkKind = 'ordinary';
  /** Someone they're walking up to (an addict after money or gear): they come to arm's length and stand facing them. */
  seek: Fighter | null = null;
  /** How much room they like around them (m). */
  readonly space: number;
  /** How long they'll stand blocked before giving up and turning back (frames). */
  readonly patience: number;

  /** The person being passed, and the side chosen. Kept until they're behind us. */
  private pass: { id: number; side: 1 | -1; until: number; z: number } | null = null;
  /** Walking with someone (a pair out together): never treated as someone to get past. */
  friend: Fighter | null = null;
  /** The one of a pair who keeps level with the other, on this side of them. */
  follow: CivilianBrain | null = null;
  followSide: 1 | -1 = 1;
  /** Heading into a shop: its door (x) and the building line (z); `arrived` once through it (the World takes them). */
  goal: { x: number; z: number } | null = null;
  arrived = false;
  /** Decided about the shops they pass (each walker considers going in once). */
  considered = new Set<number>();
  /** A way round scenery ahead: the line to take, kept until we're past (pastX). */
  private detour: { z: number | null; pastX: number } | null = null;
  /** Their own walk: pace (a share of full stride), how much it drifts and how often; sway about the lane. */
  private readonly paceBase: number;
  private readonly paceDrift: number;
  private readonly pacePeriod: number;
  private readonly swayAmp: number;
  private readonly swayPeriod: number;
  private readonly phase: number;
  private sidestep = 0;
  private blockedFrames = 0;
  private waitUntil = 0;
  private stuck = 0;
  private tracked = false;
  private lastX = 0;
  private lastZ = 0;
  private wanted = false;
  /** Where the trouble is, while there is some. */
  private danger: number | null = null;
  private reactedAt = -9999;

  constructor(
    readonly self: Fighter,
    private readonly arena: Arena,
    private readonly rng: Rng,
    lanes: number[],
    start: CivilianActivity,
    /** Everyone else on the street, so it can step round people as well as things. */
    private readonly people: () => readonly Fighter[] = () => [],
    /** The furthest out they'll walk: the kerb, on streets with a road (pedestrians stay on the pavement). */
    private readonly walkMaxZ = Infinity,
  ) {
    this.activity = start;
    this.dir = rng.next() < 0.5 ? 1 : -1;
    // Nobody walks an identical line: each has their own offset within the lane.
    const b = arena.bounds;
    const lane = lanes[Math.floor(rng.next() * lanes.length)] + (rng.next() - 0.5) * 0.3;
    this.laneZ = Math.min(Math.min(this.zMax, walkMaxZ) - 0.2, Math.max(b.minZ + 0.25, lane));
    const t = rng.next();
    this.temper = t < 0.38 ? 'nervy' : t < 0.68 ? 'nosy' : 'steady';
    this.space = 0.42 + rng.next() * 0.3;
    this.patience = Math.round(50 + rng.next() * 70);
    this.paceBase = 0.96 + rng.next() * 0.1;
    this.paceDrift = 0.03 + rng.next() * 0.07;
    this.pacePeriod = Math.round(360 + rng.next() * 600);
    this.swayAmp = 0.04 + rng.next() * 0.16;
    this.swayPeriod = Math.round(780 + rng.next() * 900);
    this.phase = rng.next() * Math.PI * 2;
    this.lastX = self.pos.x;
    this.lastZ = self.pos.z;
  }

  /** Go to a hotspot and stay a while. */
  claim(spot: Hotspot, index: number, frame: number): void {
    this.spot = spot;
    spot.taken++;
    this.activity = spot.kind;
    this.pass = null;
    const spread = spot.kind === 'chat' ? [-0.45, 0.45] : spot.kind === 'group' ? [-0.6, 0.05, 0.65] : [0];
    const dx = spread[index % spread.length];
    const face: 1 | -1 = spot.kind === 'chat' || spot.kind === 'group' ? (dx < 0 ? 1 : -1) : spot.facing ?? 1;
    this.standAt = { x: spot.x + dx, z: spot.z + (spot.kind === 'group' ? (index === 1 ? -0.35 : 0.1) : 0), face };
    this.until = frame + 60 * (spot.kind === 'sit' ? 30 + this.rng.next() * 40 : spot.kind === 'browse' ? 5 + this.rng.next() * 8 : 15 + this.rng.next() * 30);
  }

  release(): void {
    if (this.spot) this.spot.taken = Math.max(0, this.spot.taken - 1);
    this.spot = null;
    this.standAt = null;
    this.activity = 'walk';
  }

  /** The trouble's over: back to a normal walk. */
  calm(frame = Infinity): void {
    if (this.danger === null && this.activity !== 'flee' && this.activity !== 'watch') return;
    // People don't forget a punch-up the instant it stops.
    if (frame - this.reactedAt < 240) return;
    this.danger = null;
    this.self.ghost = false;
    if (this.self.stats.hasModifier('civ_hurry')) this.self.stats.removeModifier('civ_hurry');
    if (this.activity === 'flee' || this.activity === 'watch') this.activity = this.standAt ? this.spot?.kind ?? 'walk' : 'walk';
  }

  /**
   * A fight is going on between lo and hi: anyone inside it (or within a couple of metres of it) gets out to the
   * nearer end and past it. With a wall at their back (the end of the street), they go the other way along the back
   * of the pavement. Watchers keep watching, from outside it.
   */
  clearOf(lo: number, hi: number, frame: number): void {
    const x = this.self.pos.x;
    const pad = 2.4;
    if (x < lo - pad || x > hi + pad) return;
    const b = this.arena.bounds;
    let out: 1 | -1 = x - lo < hi - x ? -1 : 1;
    if (out < 0 && lo - pad - 1 < b.minX) out = 1;
    if (out > 0 && hi + pad + 1 > b.maxX) out = -1;
    this.reactedAt = frame;
    this.release();
    this.activity = 'flee';
    this.danger = out < 0 ? hi : lo;
    this.pass = null;
    this.dir = out;
    this.hurry(1.9);
    // Through the fight's bodies, not stuck pushing against them.
    this.self.ghost = true;
  }

  /** Run from something at x. */
  flee(fromX: number): void {
    this.parted();
    this.goal = null;
    this.release();
    this.activity = 'flee';
    this.danger = fromX;
    this.pass = null;
    this.dir = this.self.pos.x < fromX ? -1 : 1;
    this.hurry(1.9);
  }

  /** Mugged: off at a sprint, and they don't calm down for a good while (calm waits on reactedAt). */
  bolt(fromX: number, frame: number): void {
    this.flee(fromX);
    this.reactedAt = frame + 600;
    this.hurry(2.3);
  }

  private hurry(mul: number): void {
    if (this.self.stats.hasModifier('civ_hurry')) this.self.stats.removeModifier('civ_hurry');
    this.self.stats.addModifier({ id: 'civ_hurry', source: 'civilian', stat: 'moveSpeedMult', mul });
  }

  /**
   * Something kicked off at x. What this person does about it depends on who
   * they are and how close it is; far enough away, nothing.
   */
  react(fromX: number, frame: number): void {
    const dist = Math.abs(this.self.pos.x - fromX);
    if (dist > 13) return;
    if (this.activity === 'flee') return;
    if (frame - this.reactedAt < 90 && this.danger !== null) {
      this.danger = fromX;
      return;
    }
    this.reactedAt = frame;
    // Right on top of it, nearly everyone gets out of the way first.
    const temper: Temper = dist < 2.2 && this.temper !== 'nosy' ? 'nervy' : this.temper;
    if (temper === 'nervy') {
      this.flee(fromX);
    } else if (temper === 'nosy') {
      this.release();
      this.activity = 'watch';
      this.danger = fromX;
      this.pass = null;
    } else {
      // Steady: stay sat or chatting unless it's close; a walker heading into it turns round and walks on briskly.
      this.danger = fromX;
      if (this.standAt && dist > 5) return;
      this.release();
      if ((fromX - this.self.pos.x) * this.dir > 0) this.dir = (this.dir * -1) as 1 | -1;
      this.hurry(1.25);
    }
  }

  /** Sat or chatting: the renderer reads this for the pose. */
  get pose(): 'sit' | 'talk' | 'browse' | 'watch' | null {
    // Stood watching a fight from a safe distance: filming it, pointing, cheering.
    if (this.activity === 'watch' && this.danger !== null && Math.abs(this.self.pos.x - this.danger) >= 4.6) return 'watch';
    if (!this.standAt) return null;
    const at = Math.abs(this.self.pos.x - this.standAt.x) < 0.2 && Math.abs(this.self.pos.z - this.standAt.z) < 0.2;
    if (!at) return null;
    return this.activity === 'sit' ? 'sit' : this.activity === 'browse' ? 'browse' : 'talk';
  }

  /** Front edge of where they walk: the street's own edge, or the kerb if that's nearer. */
  private get zMax(): number {
    return Math.min(this.arena.bounds.maxZ, this.walkMaxZ);
  }

  think(frame: number): CommandFrame {
    const cmd = this.decide(frame);
    // Never step off the kerb: anyone over it (pushed, or spawned there) heads back to the pavement.
    if (this.walkMaxZ < Infinity) {
      const z = this.self.pos.z;
      if (z > this.walkMaxZ - 0.05 && cmd.moveZ > 0) cmd.moveZ = 0;
      if (z > this.walkMaxZ) cmd.moveZ = -1;
    }
    return cmd;
  }

  private decide(frame: number): CommandFrame {
    const cmd = emptyCommand();
    const me = this.self;

    if (this.activity === 'watch' && this.danger !== null) {
      // Far enough to be safe, near enough to see.
      const away = me.pos.x - this.danger;
      const d = Math.abs(away);
      const out: 1 | -1 = away >= 0 ? 1 : -1;
      if (d < 4.6) {
        this.dir = out;
        cmd.moveX = out;
        this.steer(cmd, frame);
      } else {
        me.facing = (out * -1) as 1 | -1;
        const dz = this.laneZ - me.pos.z;
        if (Math.abs(dz) > 0.1) cmd.moveZ = Math.sign(dz) * 0.5;
      }
      this.track(cmd, frame);
      return cmd;
    }

    if (this.seek && this.activity !== 'flee') {
      const t = this.seek;
      const dx = t.pos.x - me.pos.x;
      const dz = t.pos.z - me.pos.z;
      const d = Math.hypot(dx, dz);
      if (this.standAt) this.release();
      me.facing = dx >= 0 ? 1 : -1;
      if (d > 1.05) {
        // Straight at them, but round anything in the way.
        cmd.moveX = Math.abs(dx) > 0.3 ? Math.sign(dx) : dx / 0.3;
        cmd.moveZ = Math.abs(dz) > 0.15 ? Math.sign(dz) * 0.8 : 0;
        this.dir = dx >= 0 ? 1 : -1;
        this.avoidScenery(cmd, frame);
        this.track(cmd, frame);
      }
      return cmd;
    }

    if (this.standAt) {
      const dx = this.standAt.x - me.pos.x;
      const dz = this.standAt.z - me.pos.z;
      if (Math.abs(dx) > 0.12 || Math.abs(dz) > 0.12) {
        // Someone's standing where we meant to: don't shove in, give the spot up.
        const taken = this.people().some((o) => o !== me && !o.isKO && Math.abs(o.pos.x - this.standAt!.x) < 0.3 && Math.abs(o.pos.z - this.standAt!.z) < 0.3);
        if (taken) {
          this.release();
        } else {
          cmd.moveX = Math.abs(dx) > 0.12 ? Math.sign(dx) : 0;
          cmd.moveZ = Math.abs(dz) > 0.12 ? Math.sign(dz) * 0.8 : 0;
          this.avoidScenery(cmd, frame);
          this.track(cmd, frame);
          return cmd;
        }
      } else {
        me.facing = this.danger !== null ? (this.danger > me.pos.x ? 1 : -1) : this.standAt.face;
        if (frame >= this.until) {
          this.release();
          this.dir = this.rng.next() < 0.5 ? 1 : -1;
        }
        return cmd;
      }
    }

    // Stood waiting for a gap.
    if (frame < this.waitUntil) {
      this.activity = this.activity === 'flee' ? 'flee' : 'wait';
      return cmd;
    }
    if (this.activity === 'wait') this.activity = 'walk';

    cmd.moveX = this.dir;
    this.steer(cmd, frame);
    this.track(cmd, frame);
    return cmd;
  }

  /**
   * Walk on, like a person would: look a few metres ahead, not at your feet. A bin or a bench coming up is
   * stepped round in good time on a gentle curve; someone coming the other way is passed on our own side
   * (oncoming and standing people on the left of our way, slower walkers overtaken on the other), chosen early
   * from where they'll be, not where they are; someone ahead at our pace we just follow. Steering is smooth
   * (sideways speed in proportion to how far off our line we are), and slowing is gradual, so nobody jerks from
   * side to side or stops dead unless they're truly boxed in. Each person has their own pace (which drifts a
   * little as they go) and their own easy sway about their line.
   */
  private steer(cmd: CommandFrame, frame: number): void {
    const me = this.self;
    const dir = this.dir;
    const b = this.arena.bounds;
    const lo = b.minZ + 0.2;
    const hi = this.zMax - 0.2;
    let speed = this.paceAt(frame);
    // Out together: keep level with them, a shoulder's width to their side, whatever they're doing.
    const lead = this.follow;
    if (lead) {
      if (lead.self.isKO || lead.activity !== 'walk' || lead.standAt || lead.arrived || this.activity !== 'walk') this.parted();
      else {
        this.dir = lead.dir;
        this.laneZ = Math.min(hi, Math.max(lo, lead.self.pos.z + this.followSide * 0.58));
        const gap = (lead.self.pos.x - me.pos.x) * this.dir;
        speed = lead.paceAt(frame) * Math.min(1.3, Math.max(0.35, 1 + gap * 0.7));
      }
    }
    // Into a shop: along to the door, then in through it.
    const g = this.goal;
    if (g) {
      const dx = g.x - me.pos.x;
      if (dx * this.dir < -0.6) this.goal = null;
      else if (Math.abs(dx) < 1.4) {
        this.pass = null;
        this.detour = null;
        cmd.moveX = Math.max(-1, Math.min(1, dx * 1.6)) * speed;
        cmd.moveZ = Math.max(-0.8, Math.min(0.8, (g.z - me.pos.z) * 1.6));
        if (Math.abs(dx) < 0.3 && me.pos.z - g.z < 0.25) this.arrived = true;
        return;
      }
    }
    // Our line: the lane plus our own sway.
    let target = Math.min(hi, Math.max(lo, this.laneZ + this.sway(frame)));

    // Scenery ahead: a detour planned a couple of metres out, held until we're past it.
    if (this.detour && (me.pos.x - this.detour.pastX) * dir > 0) {
      // Past it: carry on along the line we're on now rather than cutting straight back (people don't).
      this.detour = null;
      this.keepLine(lo, hi);
    }
    if (!this.detour && frame % 6 === this.self.id % 6) this.detour = this.planDetour(target);
    if (this.detour) {
      if (this.detour.z === null) {
        // No way past along the pavement at all: stop a moment, then go back the way we came.
        this.detour = null;
        if (this.standAt) this.release();
        this.waitUntil = frame + 20 + Math.floor(this.rng.next() * 30);
        this.dir = (dir * -1) as 1 | -1;
        return;
      }
      target = this.detour.z;
    }

    // People: whoever we'd meet in the next few seconds, nearest first.
    const pass = this.pass;
    if (pass) {
      const o = this.people().find((q) => q.id === pass.id);
      const along = o ? (o.pos.x - me.pos.x) * dir : -9;
      if (!o || o.isKO || along < -0.5 || frame > pass.until) {
        this.pass = null;
        this.keepLine(lo, hi);
      }
      else if (!this.detour) {
        // The line was chosen when we decided to pass; only move further out if they drift towards it (never
        // follow them about as they wander, which reads as weaving).
        const want = o.pos.z + pass.side * (this.space + 0.32);
        if ((want - pass.z) * pass.side > 0) pass.z = Math.min(hi, Math.max(lo, want));
        // Pinned to the edge on our side: can't make the gap that way, so go round the other.
        if (Math.abs(pass.z - want) > 0.2 && along > 0.7) {
          const other = o.pos.z - pass.side * (this.space + 0.32);
          if (other >= lo && other <= hi && !this.arena.blocked(me.pos.x + dir * 0.6, other, 0.25)) {
            pass.side = (pass.side * -1) as 1 | -1;
            pass.z = other;
          }
        }
        target = pass.z;
        // Ease off only while still alongside and not yet out of their way.
        if (along < 0.8 && Math.abs(o.pos.z - me.pos.z) < 0.42) speed *= 0.45;
      }
    }
    if (!this.pass) {
      const t = this.threat();
      if (t) {
        const { o, along, sameWay, theirPace, myPace } = t;
        if (sameWay && theirPace >= myPace * 0.9) {
          // As quick as us: fall in behind, no closer than a step.
          speed *= Math.min(1, Math.max(0.3, (along - 0.6) / 0.9));
        } else {
          const pref: 1 | -1 = sameWay ? ((dir * -1) as 1 | -1) : dir;
          const side = this.freeSide(o, pref);
          if (side) {
            this.pass = { id: o.id, side, until: frame + 360, z: Math.min(hi, Math.max(lo, o.pos.z + side * (this.space + 0.32))) };
            this.blockedFrames = 0;
            target = this.pass.z;
          } else if (sameWay) {
            speed *= Math.min(1, Math.max(0.2, theirPace / myPace)) * (along < 1.1 ? 0.9 : 1);
          } else {
            // Nowhere to go round them here: another part of the pavement, or slow, wait, and at last turn back.
            const lane = along < 1.6 ? this.clearLane(o) : null;
            if (lane !== null) {
              this.laneZ = lane;
              this.pass = { id: o.id, side: lane > o.pos.z ? 1 : -1, until: frame + 360, z: lane };
              target = lane;
            } else {
              speed *= Math.min(1, Math.max(0, (along - 0.65) / 1.1));
              if (along < 0.9) {
                this.wanted = true;
                if (++this.blockedFrames > this.patience) {
                  this.blockedFrames = 0;
                  this.dir = (dir * -1) as 1 | -1;
                }
              }
            }
          }
        }
      } else this.blockedFrames = Math.max(0, this.blockedFrames - 2);
    }

    // Smooth steering onto the line.
    // Getting out of someone's or something's way is a purposeful step; drifting back to our own line is unhurried.
    const dz = target - me.pos.z;
    const avoiding = !!this.pass || !!this.detour;
    const cap = avoiding ? 0.75 : 0.3;
    cmd.moveZ = Math.abs(dz) < 0.01 ? 0 : Math.max(-cap, Math.min(cap, dz * (avoiding ? 1.4 : 0.9)));
    // A sharp step across takes a little pace off going forward.
    cmd.moveX = dir * speed * (1 - Math.min(0.45, Math.abs(cmd.moveZ) * 0.35));
    // Last word: never walk into something solid just ahead on the line we're on (the detour should have seen it).
    if (this.arena.blocked(me.pos.x + dir * 0.42, me.pos.z, 0.24)) {
      cmd.moveX *= 0.2;
      if (!this.detour && frame % 6 !== this.self.id % 6) this.detour = this.planDetour(me.pos.z);
    }
  }

  /** A pair goes their separate ways (one stopped, ran, or went in somewhere). */
  parted(): void {
    if (this.follow) this.follow.friend = null;
    this.follow = null;
    this.friend = null;
  }

  /** Make the line we're walking now our lane (after stepping round something), if it's a sensible one. */
  private keepLine(lo: number, hi: number): void {
    const z = this.self.pos.z;
    if (z > lo + 0.15 && z < hi - 0.1) this.laneZ = z;
  }

  /** Our pace now: our own, drifting slowly (a person walks a little quicker, then a little slower). */
  private paceAt(frame: number): number {
    return this.paceBase * (1 + this.paceDrift * Math.sin((frame / this.pacePeriod) * Math.PI * 2 + this.phase));
  }

  /** Our easy sway about the lane (m): never the same line twice, never a zigzag. */
  private sway(frame: number): number {
    return this.swayAmp * Math.sin((frame / this.swayPeriod) * Math.PI * 2 + this.phase * 1.7);
  }

  /** The first person we'd run into in the next few seconds, if any. */
  private threat(): { o: Fighter; along: number; sameWay: boolean; theirPace: number; myPace: number } | null {
    const me = this.self;
    const dir = this.dir;
    const myPace = Math.max(0.35, Math.abs(me.vel.x), WALK_GUESS * this.paceBase);
    let best: { o: Fighter; along: number; sameWay: boolean; theirPace: number; myPace: number } | null = null;
    let bestT = 2.6;
    for (const o of this.people()) {
      if (o === me || o.isKO || o.ghost || o === this.friend) continue;
      const along = (o.pos.x - me.pos.x) * dir;
      if (along <= 0.05 || along > 4.2) continue;
      const theirPace = o.vel.x * dir;
      const closing = myPace - theirPace;
      const sameWay = theirPace > 0.25;
      // When will we be level, and how far apart across the pavement will we be then?
      const t = closing > 0.05 ? Math.max(0, along - 0.55) / closing : sameWay ? 9 : along / myPace;
      if (t > bestT) continue;
      const theirZ = o.pos.z + o.vel.z * Math.min(t, 1.2);
      if (Math.abs(theirZ - me.pos.z) > this.space + 0.18 && Math.abs(o.pos.z - me.pos.z) > this.space + 0.12) continue;
      best = { o, along, sameWay, theirPace: Math.max(0, theirPace), myPace };
      bestT = t;
    }
    return best;
  }

  /**
   * Is anything solid on our line in the next couple of metres? If so, the nearest line across the pavement that
   * gets us past it (and is clear from here to there), held until we're past; `z: null` if there's none.
   */
  private planDetour(line: number): { z: number | null; pastX: number } | null {
    const me = this.self;
    const dir = this.dir;
    const b = this.arena.bounds;
    const lo = b.minZ + 0.2;
    const hi = this.zMax - 0.2;
    const R = 0.27;
    let first = -1;
    let last = -1;
    for (let k = 1; k <= 9; k++) {
      const d = 0.3 * k;
      if (this.arena.blocked(me.pos.x + dir * d, line, R)) {
        if (first < 0) first = d;
        last = d;
      } else if (first >= 0 && d - last > 0.6) break;
    }
    if (first < 0) return null;
    // How far the thing goes on: keep looking past where we stopped.
    for (let d = last + 0.3; d < last + 3; d += 0.3) {
      if (!this.arena.blocked(me.pos.x + dir * d, line, R)) break;
      last = d;
    }
    const pastX = me.pos.x + dir * (last + 0.5);
    let best: number | null = null;
    let bestScore = Infinity;
    // Nearest line to ours, but rather the side we're already heading towards than a sudden switch back.
    const heading = Math.abs(me.vel.z) > 0.15 ? Math.sign(me.vel.z) : 0;
    const score = (z: number) => Math.abs(z - line) + (heading && Math.sign(z - me.pos.z) === -heading ? 0.3 : 0);
    for (let z = lo; z <= hi + 1e-6; z += 0.12) {
      if (score(z) >= bestScore) continue;
      let ok = true;
      for (let d = Math.max(0.3, first - 0.6); ok && d <= last + 0.5; d += 0.25) if (this.arena.blocked(me.pos.x + dir * d, z, R)) ok = false;
      // And the way across to it, over the steps before the obstacle.
      for (let k = 1; ok && k <= 4; k++) {
        const f = k / 4;
        if (this.arena.blocked(me.pos.x + dir * first * f * 0.8, me.pos.z + (z - me.pos.z) * f, R)) ok = false;
      }
      // Not into someone standing about there (a browser at a window, a chat by the bench).
      if (ok)
        for (const q of this.people()) {
          if (q === me || q === this.friend || q.isKO || Math.hypot(q.vel.x, q.vel.z) > 0.3) continue;
          const a = (q.pos.x - me.pos.x) * dir;
          if (a > first - 0.8 && a < last + 0.8 && Math.abs(q.pos.z - z) < this.space + 0.2) ok = false;
        }
      if (ok) (best = z), (bestScore = score(z));
    }
    return { z: best, pastX };
  }

  /** Which side of someone is open: the preferred one if it is, else the other, else neither (0). */
  private freeSide(o: Fighter, pref: 1 | -1): 1 | -1 | 0 {
    const me = this.self;
    const b = this.arena.bounds;
    for (const side of [pref, (pref * -1) as 1 | -1]) {
      const tz = o.pos.z + side * (this.space + 0.3);
      if (tz < b.minZ + 0.15 || tz > this.zMax - 0.15) continue;
      if (this.arena.blocked(o.pos.x, tz, 0.25) || this.arena.blocked((o.pos.x + me.pos.x) / 2, tz, 0.25)) continue;
      // Somebody else already in that gap?
      const crowded = this.people().some((q) => q !== me && q !== o && !q.isKO && Math.abs(q.pos.x - o.pos.x) < 0.9 && Math.abs(q.pos.z - tz) < 0.4);
      if (crowded) continue;
      return side;
    }
    return 0;
  }

  /** A line across the pavement that is open for the next few steps past whoever is blocking us, nearest first. */
  private clearLane(o: Fighter): number | null {
    const me = this.self;
    const b = this.arena.bounds;
    let best: number | null = null;
    for (let z = b.minZ + 0.3; z <= this.zMax - 0.25; z += 0.3) {
      if (Math.abs(z - o.pos.z) < this.space + 0.3) continue;
      let open = true;
      for (const step of [0, 0.6, 1.2, 1.8]) {
        const x = me.pos.x + this.dir * step;
        if (this.arena.blocked(x, z, 0.25)) open = false;
      }
      // The way across to it must be open too.
      for (let k = 1; open && k <= 3; k++) if (this.arena.blocked(me.pos.x, me.pos.z + ((z - me.pos.z) * k) / 3, 0.25)) open = false;
      if (open && this.people().some((q) => q !== me && !q.isKO && Math.abs(q.pos.x - (me.pos.x + this.dir * 0.8)) < 1.2 && Math.abs(q.pos.z - z) < 0.4)) open = false;
      if (open && (best === null || Math.abs(z - me.pos.z) < Math.abs(best - me.pos.z))) best = z;
    }
    return best;
  }

  /** Step round scenery; if there's no way through, wait a moment, then turn back. */
  private avoidScenery(cmd: CommandFrame, frame: number): void {
    const me = this.self;
    const sx = Math.sign(cmd.moveX);
    if (sx && this.arena.blocked(me.pos.x + sx * 0.55, me.pos.z, 0.25)) {
      if (!this.sidestep) {
        const b = this.arena.bounds;
        const up = me.pos.z - 0.7 > b.minZ && !this.arena.blocked(me.pos.x + sx * 0.55, me.pos.z - 0.7, 0.25);
        const down = me.pos.z + 0.7 < this.zMax && !this.arena.blocked(me.pos.x + sx * 0.55, me.pos.z + 0.7, 0.25);
        // Prefer the side our lane is on, so we don't wander across the street for a bin.
        const laneSide = this.laneZ < me.pos.z ? -1 : 1;
        this.sidestep = up && down ? laneSide : up ? -1 : down ? 1 : 0;
        if (!this.sidestep) {
          if (this.standAt) this.release();
          this.waitUntil = frame + 30 + Math.floor(this.rng.next() * 40);
          this.dir = (this.dir * -1) as 1 | -1;
        }
      }
      cmd.moveZ = this.sidestep;
      cmd.moveX = sx * 0.25;
    } else if (this.sidestep && !this.arena.blocked(me.pos.x + sx * 0.4, me.pos.z - this.sidestep * 0.6, 0.25)) {
      this.sidestep = 0;
    }
  }

  /**
   * Notice when we mean to move and aren't getting anywhere, and recover in
   * steps: try the other side, then wait for it to clear, then turn back.
   */
  private track(cmd: CommandFrame, frame: number): void {
    if (cmd.moveX !== 0 || cmd.moveZ !== 0) this.wanted = true;
    if (frame % 45 !== 0) return;
    const me = this.self;
    // The first look only notes where we are: someone who's just set off hasn't had a chance to move yet.
    if (!this.tracked) {
      this.tracked = true;
      this.lastX = me.pos.x;
      this.lastZ = me.pos.z;
      this.wanted = false;
      return;
    }
    const moved = Math.hypot(me.pos.x - this.lastX, me.pos.z - this.lastZ);
    this.lastX = me.pos.x;
    this.lastZ = me.pos.z;
    const wanted = this.wanted;
    this.wanted = false;
    if (!wanted || moved > 0.12) {
      this.stuck = 0;
      return;
    }
    this.stuck++;
    if (this.stuck === 1) {
      if (this.pass) {
        // The side we chose isn't working: go round the other way.
        const b = this.arena.bounds;
        const o = this.people().find((q) => q.id === this.pass!.id);
        this.pass.side = (this.pass.side * -1) as 1 | -1;
        if (o) this.pass.z = Math.min(this.zMax - 0.15, Math.max(b.minZ + 0.15, o.pos.z + this.pass.side * (this.space + 0.3)));
      }
      this.sidestep = this.sidestep ? -this.sidestep : 0;
    } else if (this.stuck === 2) {
      this.pass = null;
      this.sidestep = 0;
      this.waitUntil = frame + 50 + Math.floor(this.rng.next() * 60);
    } else {
      this.stuck = 0;
      this.pass = null;
      this.sidestep = 0;
      if (this.standAt) this.release();
      this.dir = (this.dir * -1) as 1 | -1;
    }
  }
}
