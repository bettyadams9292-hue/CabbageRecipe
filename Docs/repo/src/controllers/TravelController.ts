/**
 * Getting about, out of Game.ts: a cab, a ride home, driving your own car, and Run there (your fighter runs the
 * route on their own, stopping for fights and being jumped on the way). The rules live in map/worldMap.ts (routes,
 * fares, cab stops), travel/onFoot.ts (ambushes) and property/parking.ts; this is the wiring between them and play.
 * Game hands it what it needs as a small host, so nothing here reaches into Game's own state.
 */
import { manhuntRefusal } from '../progress/policeForce';
import type { CommandFrame } from '../input/Commands';
import { cabMiles, cabStop, nextExit, type TravelOption } from '../map/worldMap';
import type { AreaId, Progress } from '../progress/Progress';
import { CARS } from '../property/catalogue';
import type { ParkingSpot } from '../property/parking';
import { ambushSize, jumped } from '../travel/onFoot';
import { passMinutes, rideMinutes } from '../world/clock';
import { LEVELS } from '../world/levels';
import type { World } from '../world/World';

export interface TravelHost {
  world(): World | null;
  progress(): Progress | null;
  /** Game time in seconds (for the breather after a fight on a run). */
  time(): number;
  /** No fight on. */
  calm(): boolean;
  toast(text: string, kind: 'info' | 'cash' | 'warn' | 'item'): void;
  /** Close every screen and play on. */
  play(): void;
  /** Leave whatever screen is up and go back to play. */
  backToPlay(): void;
  /** Off in a cab from the phone's map: put the phone away at once. */
  putPhoneAway(): void;
  /** Off the bike (it stays parked where you got off). */
  dismount(): void;
  goHome(): void;
  /** Move to an area at an arrival spot, keeping health and stamina. */
  goTo(area: AreaId, entry: string): void;
  save(): void;
  /** Forget keys held down (so the run isn't taken over by a key still held from the map). */
  flushInput(): void;
}

/**
 * Running somewhere on your own: where to, the journey's number (its ambush rolls), the street you're on and
 * whether it's rolled, and a pause while a fight's on. Any input takes over.
 */
interface AutoRun {
  dest: AreaId;
  journey: number;
  from: string;
  area: string;
  enterX: number;
  jump: boolean;
  fought: boolean;
  resumeAt: number;
  useAt: number;
  lastX: number;
  stuck: number;
  swerve: number;
}

export class TravelController {
  private run: AutoRun | null = null;

  constructor(private readonly host: TravelHost) {}

  /** Where you're running to, if you are (the objective plate says "Running to …"). */
  get running(): AreaId | null {
    return this.run?.dest ?? null;
  }

  /** Stop a run without a word (the menu, going down, a cab). */
  cancel(): void {
    this.run = null;
  }

  /** Go somewhere by cab, drive, run, or head home: from the map, the phone or the car's own screen. */
  travelTo(area: AreaId, opt: TravelOption): void {
    this.run = null;
    const h = this.host;
    const w = h.world();
    const p = h.progress();
    if (!w || !p) return;
    // Off in a cab (from the map inside the phone): put the phone away first.
    h.putPhoneAway();
    // A ride home, a cab or a drive takes its time on the town's clock (world/clock.ts).
    // A manhunt: on foot is the only way about (progress/policeForce.ts).
    const hunted = opt.kind === 'walk' ? null : manhuntRefusal(p.manhunt, 'ride');
    if (hunted) {
      h.backToPlay();
      return h.toast(hunted, 'warn');
    }
    const ride = () => passMinutes(p, rideMinutes(opt.miles ?? cabMiles(w.level.id as AreaId, area, w.player.pos.x)));
    if (opt.kind === 'home') {
      ride();
      h.play();
      if (p.save.property.riding) h.dismount();
      return h.goHome();
    }
    if (opt.kind === 'walk') return this.startRun(area);
    if (opt.kind === 'drive') {
      if (!opt.ok) {
        h.backToPlay();
        return h.toast(opt.why ?? 'Can’t drive there', 'warn');
      }
      ride();
      return this.driveTo(area, opt.park ?? null, opt.entry);
    }
    if (opt.kind !== 'cab' || !opt.entry) return h.backToPlay();
    if (!p.pay(opt.cost)) {
      h.backToPlay();
      return h.toast(`The fare’s £${opt.cost}. You haven’t got it on you${p.save.bank ? ' or on your card' : ''}.`, 'warn');
    }
    if (p.save.destination === area) p.save.destination = null;
    ride();
    h.play();
    // The bike stays parked where you got off it.
    if (p.save.property.riding) h.dismount();
    h.toast(`Duber: ${opt.miles !== undefined ? `${opt.miles.toFixed(1)} miles, ` : ''}£${opt.cost}. ${LEVELS[area].name}, sorted.`, 'cash');
    h.goTo(area, opt.entry);
  }

  /**
   * Drive your own car (map → Drive, or the car's own screen): free, no street fights on the way, and the car is
   * left at the other end (`park`; null puts it back on the drive at home). Only one car is ever out.
   */
  private driveTo(area: AreaId, park: ParkingSpot | null, entry?: string): void {
    const h = this.host;
    const w = h.world();
    const p = h.progress();
    if (!w || !p) return;
    const prop = p.save.property;
    const car = prop.cars.find((c) => c.uid === prop.activeCar);
    if (!car) return h.backToPlay();
    prop.carOut = park ? { uid: car.uid, ...park } : null;
    if (p.save.destination === area) p.save.destination = null;
    h.play();
    if (prop.riding) h.dismount();
    h.save();
    const name = CARS[car.id].name;
    if (!park) {
      h.toast(`Drove the ${name} home. It’s on the drive.`, 'item');
      return h.goHome();
    }
    h.toast(`Drove the ${name} to ${LEVELS[area].name}. It’s parked${park.area === area ? ' up the road' : ` on ${LEVELS[park.area].name}`}.`, 'item');
    h.goTo(area, entry ?? cabStop(area)?.entry ?? 'left');
  }

  /** Run there (map → Run there): your fighter runs the route on their own; move or press anything to take over. */
  private startRun(dest: AreaId): void {
    const h = this.host;
    const w = h.world();
    const p = h.progress();
    if (!w || !p) return;
    if (nextExit(p, w.level.id, dest) === null) {
      h.backToPlay();
      return h.toast('No way through from here yet', 'warn');
    }
    if (p.save.property.riding) h.dismount();
    p.save.destination = dest;
    this.run = { dest, journey: Math.floor(Math.random() * 1e6), from: w.level.id, area: w.level.id, enterX: w.player.pos.x, jump: false, fought: false, resumeAt: 0, useAt: 0, lastX: w.player.pos.x, stuck: 0, swerve: 0 };
    h.play();
    h.flushInput();
    h.toast(`Running to ${LEVELS[dest].name}. Move to take over.`, 'item');
  }

  private stopRun(text?: string): void {
    this.run = null;
    if (text) this.host.toast(text, 'info');
  }

  /**
   * One step of play's input while running: steer for the next exit on the route, use its door, stop for fights and
   * at the end. Not running, the input passes straight through.
   */
  command(cmd: CommandFrame): CommandFrame {
    const a = this.run;
    const h = this.host;
    const w = h.world();
    const p = h.progress();
    if (!a || !w || !p) return cmd;
    const pressed = Object.values(cmd.pressed).some(Boolean);
    if (Math.abs(cmd.moveX) > 0.25 || Math.abs(cmd.moveZ) > 0.25 || pressed || cmd.use || cmd.block) {
      this.stopRun('You’ve taken over.');
      return cmd;
    }
    const here = w.level.id as AreaId;
    if (here === a.dest || (a.dest === 'basement' && here === 'home')) {
      this.stopRun(`You’re at ${LEVELS[a.dest].name}.`);
      return cmd;
    }
    // A new street: roll once for being jumped on it (never the one you set off from), and run a bit first.
    if (a.area !== here) {
      a.area = here;
      a.enterX = w.player.pos.x;
      a.jump = jumped(p, here, a.journey);
    }
    // A fight: you're on your own till it's done, then off again after a breather.
    if (!h.calm()) {
      a.fought = true;
      a.resumeAt = 0;
      return cmd;
    }
    if (a.fought) {
      if (!a.resumeAt) {
        a.resumeAt = h.time() + 1.6;
        h.toast(`Back on your way to ${LEVELS[a.dest].name}. Move to take over.`, 'item');
      }
      if (h.time() < a.resumeAt) return cmd;
      a.fought = false;
      a.resumeAt = 0;
    }
    if (a.jump && Math.abs(w.player.pos.x - a.enterX) > 9) {
      a.jump = false;
      if (w.ambush(ambushSize(p))) {
        a.fought = true;
        h.toast('Jumped! Sort them out and you’ll carry on.', 'warn');
        return cmd;
      }
    }
    const ex = nextExit(p, here, a.dest);
    if (!ex) {
      this.stopRun('No way through from here yet.');
      return cmd;
    }
    const pos = w.player.pos;
    const out: CommandFrame = { ...cmd, pressed: { ...cmd.pressed } };
    const dx = ex.x - pos.x;
    // Stuck on something (a skip, a parked car): swing out into the road for a bit.
    if (Math.abs(pos.x - a.lastX) < 0.004) a.stuck++;
    else a.stuck = Math.max(0, a.stuck - 2);
    a.lastX = pos.x;
    if (a.stuck > 25) a.swerve = 50;
    const near = ex.kind === 'door' && Math.abs(dx) < 2.2;
    // Run in the open lane (props stand against the wall or at the kerb), cutting in to a door only at the end. If
    // something stands in the lane ahead (a parked van, a skip), take the clearest line past it instead.
    const want = near ? ex.z + 0.55 : 0.15;
    let tz = want;
    if (!near) {
      const lane = clearLane(w, pos.x, pos.z, Math.sign(dx) || 1, want);
      if (lane !== null) tz = lane;
    }
    if (a.swerve > 0) {
      // Still stuck on the line it chose: try the far side of the walkway.
      tz = a.swerve > 25 ? w.arena.bounds.maxZ - 0.3 : w.arena.bounds.minZ + 0.3;
      a.swerve--;
    }
    const dz = tz - pos.z;
    out.moveZ = Math.abs(dz) > 0.12 ? Math.sign(dz) * Math.min(1, Math.max(0.4, Math.abs(dz) * 2)) : 0;
    if (ex.kind === 'door') {
      if (Math.abs(dx) > 0.35) {
        out.moveX = Math.sign(dx) * Math.min(1, Math.max(0.35, Math.abs(dx)));
        out.run = Math.abs(dx) > 2.5;
      } else if (Math.abs(dz) < 0.45 && h.time() >= a.useAt) {
        out.use = true;
        a.useAt = h.time() + 0.8;
      }
    } else {
      // Off the end of the street.
      out.moveX = Math.sign(dx) || 1;
      out.run = true;
    }
    return out;
  }
}

/**
 * The line (z) to run along past whatever is ahead: the clear line nearest `want` along the next 3.5 m, that can
 * be reached from where you are. Null if every line is blocked.
 */
export function clearLane(w: World, x: number, z: number, dir: number, want: number): number | null {
  const { minZ, maxZ } = w.arena.bounds;
  const clear = (lz: number): boolean => {
    for (let d = 0.3; d <= 3.5; d += 0.25) if (w.arena.blocked(x + dir * d, lz)) return false;
    // Getting across to it: the strip between here and there, just ahead.
    const step = lz > z ? 0.2 : -0.2;
    for (let q = z; Math.abs(q - lz) > 0.2; q += step) if (w.arena.blocked(x + dir * 0.35, q)) return false;
    return true;
  };
  if (clear(want)) return want;
  let best: number | null = null;
  for (let lz = minZ + 0.3; lz <= maxZ - 0.3; lz += 0.2) if (clear(lz) && (best === null || Math.abs(lz - want) < Math.abs(best - want))) best = lz;
  return best;
}
