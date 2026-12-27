/**
 * The training games (Leeko, 13 Dec 2026: "they should make sense for what they are"). Each piece of home gym kit
 * has its own game, played the way the exercise is done, and the fighting gyms' drills are pad work:
 *
 * - Dumbbells (`lift`): hold to curl the weight up, let go in the squeeze at the top; it comes down under control.
 *   Let go low and it's half a rep; hang on past the top and you've swung it.
 * - Barbell (`balance`): hold to drive the bar up while it tips one way or the other; steer it level with left and
 *   right. Let go and it sinks back; tip it too far and you've dumped it.
 * - Treadmill (`stride`): your feet land on the belt's beat, left, right, left, right; step with the right foot on
 *   each. Off the beat, or the wrong foot, and you stumble.
 * - Exercise bike (`zone`): hold to push the cadence up, ease off to let it drop; keep the needle in the interval's
 *   zone, sprint or recover.
 * - Speed ball (`rhythm`): the ball comes back in the da-da-DUM triplet; hit it with the hand it comes to as its
 *   ring closes.
 * - Heavy bag (`power`): the bag swings away and back; throw the shot called (jab or cross) as it comes back to you,
 *   in the sweet spot. Hit it while it's going away and you've pushed it.
 * - Training mat (`circuit`): each rep is one move of the circuit (skips, push-ups, burpees, squats) as the steps
 *   of the move, each in time.
 * - Fighting gym pads (`pads`): the coach holds up a pad for each strike of the style's real combination; throw that
 *   strike as the ring on the pad closes. Early is air, late is a pad that's gone.
 *
 * Pure: no DOM, a clock moved by `update`, and presses and releases (`press`, `release`). The kit's games give
 * `grades` (one a rep) for training/gym.ts `finishSession`; the pads give `results` for styleGyms.ts `finishDrill`.
 * Pressing anything at random never pays: every game marks a press out of place as a miss or ignores it, so
 * mashing scores worse than leaving it (tests/trainingGames.test.ts).
 */
import type { RepGrade } from './gym';

export type TrainButton = 'act' | 'left' | 'right' | 'up' | 'down' | 'lp' | 'hp' | 'lk' | 'hk';
export type GameKind = 'lift' | 'balance' | 'stride' | 'zone' | 'rhythm' | 'power' | 'circuit' | 'pads';

/** Which game each piece of home kit plays. */
export const KIT_GAME: Record<string, GameKind> = {
  dumbbells: 'lift',
  barbell: 'balance',
  treadmill: 'stride',
  exercise_bike: 'zone',
  speed_ball: 'rhythm',
  bag: 'power',
  mat: 'circuit',
};

/** What a rep said, for the flash. */
export interface Feedback {
  grade: RepGrade;
  text: string;
  /** Counts up so the same words twice still flash. */
  n: number;
}

type Rng = () => number;

/** Shared by every game: the reps, the grades and the last thing said. */
export abstract class TrainGame {
  abstract readonly kind: GameKind;
  readonly grades: RepGrade[] = [];
  feedback: Feedback | null = null;
  done = false;
  protected t = 0;
  private said = 0;

  constructor(readonly reps: number, protected readonly rank: number, protected readonly rng: Rng = Math.random) {}

  /** Which buttons this game uses, for the touch pad and the keys line. */
  abstract readonly buttons: TrainButton[];
  /** What to do, one line. */
  abstract readonly how: string;

  update(dt: number): void {
    if (this.done) return;
    this.t += dt;
    this.tick(dt);
  }
  press(b: TrainButton): void {
    if (!this.done) this.down(b);
  }
  release(b: TrainButton): void {
    if (!this.done) this.up(b);
  }
  protected abstract tick(dt: number): void;
  protected abstract down(b: TrainButton): void;
  protected up(_b: TrainButton): void {}

  protected grade(g: RepGrade, text: string): void {
    this.grades.push(g);
    this.feedback = { grade: g, text, n: ++this.said };
    if (this.grades.length >= this.reps) this.done = true;
    else this.nextRep();
  }
  protected abstract nextRep(): void;

  get repNo(): number {
    return Math.min(this.reps, this.grades.length + 1);
  }
  /** Rank makes it quicker and tighter, up to a point. */
  protected harder(base: number, perRank: number, limit: number): number {
    const v = base + perRank * this.rank;
    return perRank > 0 ? Math.min(limit, v) : Math.max(limit, v);
  }
}

// ---- dumbbells: hold to lift, let go in the squeeze -----------------------------------------------------------

export class LiftGame extends TrainGame {
  readonly kind = 'lift';
  readonly buttons: TrainButton[] = ['act'];
  readonly how = 'Hold to curl the weight up, let go in the squeeze at the top. Don’t swing it.';
  /** 0 hanging, 1 at the top. */
  height = 0;
  /** The squeeze: where to let go. */
  target = 0.82;
  width: number;
  holding = false;
  /** Lowering under control: nothing to do. */
  lowering = false;
  private atTop = 0;
  private waited = 0;
  private readonly rise: number;

  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.rise = this.harder(0.75, 0.05, 1.2);
    this.width = this.harder(0.16, -0.008, 0.08);
    this.nextRep();
  }
  protected nextRep(): void {
    this.target = 0.74 + this.rng() * 0.14;
    this.atTop = 0;
    this.waited = 0;
  }
  protected tick(dt: number): void {
    if (this.lowering) {
      this.height = Math.max(0, this.height - dt * 1.1);
      if (this.height <= 0) this.lowering = false;
      return;
    }
    if (this.holding) {
      this.height = Math.min(1, this.height + dt * this.rise);
      if (this.height >= 1) {
        this.atTop += dt;
        if (this.atTop > 0.3) {
          this.holding = false;
          this.lowering = true;
          this.grade('miss', 'Swung it');
        }
      }
    } else if ((this.waited += dt) > 5) this.grade('miss', 'Too slow');
  }
  protected down(b: TrainButton): void {
    if (b !== 'act' || this.lowering || this.holding) return;
    this.holding = true;
  }
  protected up(b: TrainButton): void {
    if (b !== 'act' || !this.holding) return;
    this.holding = false;
    this.lowering = true;
    const d = Math.abs(this.height - this.target);
    if (d <= this.width / 6) this.grade('perfect', 'Squeezed');
    else if (d <= this.width / 2) this.grade('good', 'Good rep');
    else this.grade('miss', this.height < this.target ? 'Half a rep' : 'Swung it');
  }
}

// ---- barbell: drive it up and keep it level -------------------------------------------------------------------

export class BalanceGame extends TrainGame {
  readonly kind = 'balance';
  readonly buttons: TrainButton[] = ['left', 'act', 'right'];
  readonly how = 'Hold to drive the bar up. It tips: steer it level with left and right. Let go and it sinks.';
  /** How far up, 0 to 1. */
  lift = 0;
  /** Tilt, -1 (dumped left) to 1 (dumped right); level within `level`. */
  tilt = 0;
  readonly level = 0.25;
  holding = false;
  private spin = 0;
  private push = 0;
  private steer = 0;
  private inLine = 0;
  private time = 0;
  private gap = 0;
  private idle = 0;

  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.nextRep();
  }
  protected nextRep(): void {
    this.idle = 0;
    this.lift = 0;
    this.tilt = 0;
    this.spin = 0;
    this.inLine = 0;
    this.time = 0;
    this.push = (this.rng() < 0.5 ? -1 : 1) * (0.5 + this.rng() * 0.4);
    this.gap = 0.6;
  }
  protected tick(dt: number): void {
    if (this.gap > 0) {
      this.gap -= dt;
      return;
    }
    // The bar wants to tip, more the higher it goes and the heavier you train.
    if (this.rng() < dt * 1.2) this.push = (this.rng() < 0.5 ? -1 : 1) * (0.5 + this.rng() * 0.5);
    // The drift builds towards its push (heavier the higher the bar and the higher your rank); steering counters
    // it straight away, a touch faster than it can ever drift, so it can always be held.
    const load = this.harder(0.6, 0.05, 1) * (0.4 + this.lift);
    this.spin += (this.push * load - this.spin) * 1.5 * dt;
    this.tilt = Math.max(-1, Math.min(1, this.tilt + (this.spin + this.steer * 1.2) * dt));
    if (Math.abs(this.tilt) >= 1) return this.grade('miss', 'Dumped it');
    this.lift = Math.max(0, Math.min(1, this.lift + (this.holding ? 0.6 : -0.5) * dt));
    this.time += dt;
    if (this.lift === 0) this.idle += dt;
    if (this.lift > 0 && Math.abs(this.tilt) <= this.level) this.inLine += dt;
    if (this.lift >= 1) {
      const share = this.inLine / Math.max(0.01, this.time - this.idle);
      this.grade(share >= 0.85 ? 'perfect' : share >= 0.6 ? 'good' : 'miss', share >= 0.85 ? 'Locked out clean' : share >= 0.6 ? 'Got it up' : 'All over the place');
    } else if (this.time > 6) this.grade('miss', 'Couldn’t finish it');
  }
  protected down(b: TrainButton): void {
    if (b === 'act') this.holding = true;
    else if (b === 'left') this.steer = -1;
    else if (b === 'right') this.steer = 1;
  }
  protected up(b: TrainButton): void {
    if (b === 'act') this.holding = false;
    else if ((b === 'left' && this.steer < 0) || (b === 'right' && this.steer > 0)) this.steer = 0;
  }
}

// ---- rhythm games: steps on a beat (treadmill, speed ball, pads) ----------------------------------------------

interface Beat {
  at: number;
  button: TrainButton;
  label: string;
  hit?: RepGrade;
}

/** Beats due at set times; press the right button on each. A press with no beat near it is a stumble. */
abstract class BeatGame extends TrainGame {
  beats: Beat[] = [];
  protected first = 0;
  /** Seconds either side that count: perfect inside a third of it. */
  protected window = 0.16;

  protected abstract rep(start: number): Beat[];
  protected abstract judge(beats: Beat[]): void;

  protected nextRep(): void {
    const start = Math.max(this.t, this.beats.length ? this.beats[this.beats.length - 1].at : 0) + 0.9;
    this.beats = this.rep(start);
    this.first = 0;
  }
  protected tick(): void {
    for (const b of this.beats) if (!b.hit && this.t > b.at + this.window) b.hit = 'miss';
    if (this.beats.every((b) => b.hit)) this.judge(this.beats);
  }
  protected down(btn: TrainButton): void {
    const open = this.beats.filter((b) => !b.hit);
    const near = open.find((b) => Math.abs(this.t - b.at) <= this.window);
    if (!near) {
      // Nothing to hit: off the beat. The next one due is spoiled.
      const next = open.find((b) => b.at - this.t < 0.6);
      if (next) next.hit = 'miss';
      return;
    }
    const d = Math.abs(this.t - near.at);
    near.hit = near.button !== btn ? 'miss' : d <= this.window / 3 ? 'perfect' : 'good';
  }
  /** Seconds until each beat, for drawing. */
  ahead(b: Beat): number {
    return b.at - this.t;
  }
  protected summary(beats: Beat[], words: [string, string, string]): void {
    const miss = beats.filter((b) => b.hit === 'miss').length;
    const perfect = beats.filter((b) => b.hit === 'perfect').length;
    this.grade(miss ? 'miss' : perfect === beats.length ? 'perfect' : 'good', miss ? words[2] : perfect === beats.length ? words[0] : words[1]);
  }
}

export class StrideGame extends BeatGame {
  readonly kind = 'stride';
  readonly buttons: TrainButton[] = ['left', 'right'];
  readonly how = 'Step on the belt’s beat: left foot, right foot, as each one lands on the line.';
  readonly step: number;
  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.step = this.harder(0.62, -0.025, 0.42);
    this.window = this.harder(0.15, -0.006, 0.1);
    this.nextRep();
  }
  protected rep(start: number): Beat[] {
    return [0, 1, 2, 3].map((i) => ({ at: start + i * this.step, button: i % 2 ? 'right' : 'left', label: i % 2 ? 'R' : 'L' }));
  }
  protected judge(beats: Beat[]): void {
    this.summary(beats, ['In your stride', 'Kept going', 'Stumbled']);
  }
}

export class RhythmGame extends BeatGame {
  readonly kind = 'rhythm';
  readonly buttons: TrainButton[] = ['left', 'right'];
  readonly how = 'The ball comes back da-da-DUM: hit it with the hand it comes to as its ring closes.';
  private readonly beat: number;
  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.beat = this.harder(0.34, -0.012, 0.24);
    this.window = this.harder(0.13, -0.005, 0.08);
    this.nextRep();
  }
  protected rep(start: number): Beat[] {
    // The triplet: two quick, one held; the hands swap each rep.
    const lead: TrainButton = this.grades.length % 2 ? 'right' : 'left';
    const other: TrainButton = lead === 'left' ? 'right' : 'left';
    const name = (b: TrainButton) => (b === 'left' ? 'L' : 'R');
    return [
      { at: start, button: lead, label: name(lead) },
      { at: start + this.beat, button: other, label: name(other) },
      { at: start + this.beat * 2.5, button: lead, label: name(lead) },
    ];
  }
  protected judge(beats: Beat[]): void {
    this.summary(beats, ['Rattling it', 'In rhythm', 'Lost it']);
  }
}

// ---- heavy bag: the shot called, as it swings back to you -----------------------------------------------------

export class PowerGame extends TrainGame {
  readonly kind = 'power';
  readonly buttons: TrainButton[] = ['lp', 'hp'];
  readonly how = 'Throw the shot called as the bag swings back to you, in the sweet spot. Hit it going away and you’ve pushed it.';
  /** The bag's swing, -1 (away) to 1 (at you). */
  swing = -1;
  /** Coming back towards you. */
  coming = true;
  call: 'lp' | 'hp' = 'lp';
  readonly period: number;
  private phase = 0;
  private thrown = false;
  readonly sweet: number;

  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.period = this.harder(1.5, -0.05, 1.05);
    this.sweet = this.harder(0.18, -0.008, 0.1);
    this.nextRep();
  }
  protected nextRep(): void {
    this.call = this.rng() < 0.5 ? 'lp' : 'hp';
    this.thrown = false;
  }
  protected tick(dt: number): void {
    const was = this.coming;
    this.phase = (this.phase + dt / this.period) % 1;
    // Cosine swing: at you (1) at phase 0.5, away (-1) at 0.
    this.swing = -Math.cos(this.phase * Math.PI * 2);
    this.coming = this.phase < 0.5;
    // Missed the swing: it went back out without a shot.
    if (was && !this.coming && !this.thrown) this.grade('miss', 'Let it go by');
  }
  protected down(b: TrainButton): void {
    if (b !== 'lp' && b !== 'hp') return;
    if (this.thrown) return;
    this.thrown = true;
    if (!this.coming) return this.grade('miss', 'Pushed it');
    if (b !== this.call) return this.grade('miss', b === 'lp' ? 'That’s a jab' : 'That’s a cross');
    const d = 1 - this.swing;
    // Knock the bag back: it swings away from the hit.
    this.phase = 0.5;
    this.coming = false;
    this.grade(d <= this.sweet / 3 ? 'perfect' : d <= this.sweet ? 'good' : 'miss', d <= this.sweet / 3 ? 'Thud' : d <= this.sweet ? 'Landed' : 'Too early');
  }
}

// ---- exercise bike: hold the cadence in the zone --------------------------------------------------------------

export class ZoneGame extends TrainGame {
  readonly kind = 'zone';
  readonly buttons: TrainButton[] = ['act'];
  readonly how = 'Hold to pedal harder, ease off to drop. Keep the needle in the zone: sprint or recover.';
  /** Cadence, 0 to 1. */
  cadence = 0.3;
  zone = 0.5;
  readonly width: number;
  holding = false;
  sprint = false;
  /** How far through the interval, 0 to 1. */
  progress = 0;
  readonly length = 3;
  private inZone = 0;
  private settle = 0.8;

  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.width = this.harder(0.22, -0.01, 0.12);
    this.nextRep();
  }
  protected nextRep(): void {
    this.sprint = this.grades.length % 2 === 0;
    this.zone = this.sprint ? 0.68 + this.rng() * 0.18 : 0.22 + this.rng() * 0.16;
    this.progress = 0;
    this.inZone = 0;
    this.settle = 0.8;
  }
  protected tick(dt: number): void {
    // Pushing builds it, easing off lets it drop; the flywheel carries some.
    this.cadence = Math.max(0, Math.min(1, this.cadence + (this.holding ? 0.55 : -0.42) * dt));
    if (this.settle > 0) {
      this.settle -= dt;
      return;
    }
    this.progress += dt / this.length;
    if (Math.abs(this.cadence - this.zone) <= this.width / 2) this.inZone += dt;
    if (this.progress >= 1) {
      const share = this.inZone / this.length;
      this.grade(share >= 0.85 ? 'perfect' : share >= 0.6 ? 'good' : 'miss', share >= 0.85 ? (this.sprint ? 'Flat out' : 'Recovered') : share >= 0.6 ? 'Held it' : this.sprint ? 'Not enough' : 'Overcooked it');
    }
  }
  protected down(b: TrainButton): void {
    if (b === 'act') this.holding = true;
  }
  protected up(b: TrainButton): void {
    if (b === 'act') this.holding = false;
  }
}

// ---- training mat: each move of the circuit as its steps ------------------------------------------------------

export const CIRCUIT: { name: string; steps: TrainButton[] }[] = [
  { name: 'Skips', steps: ['up', 'up', 'up'] },
  { name: 'Push-up', steps: ['down', 'up'] },
  { name: 'Burpee', steps: ['down', 'left', 'right', 'up'] },
  { name: 'Squat', steps: ['down', 'up'] },
];

export class CircuitGame extends BeatGame {
  readonly kind = 'circuit';
  readonly buttons: TrainButton[] = ['left', 'up', 'down', 'right'];
  readonly how = 'Each move’s steps come round in time: press each as it reaches the line.';
  move = CIRCUIT[0];
  private readonly beat: number;
  constructor(reps: number, rank: number, rng?: Rng) {
    super(reps, rank, rng);
    this.beat = this.harder(0.7, -0.025, 0.48);
    this.window = this.harder(0.18, -0.007, 0.11);
    this.nextRep();
  }
  protected rep(start: number): Beat[] {
    this.move = CIRCUIT[this.grades.length % CIRCUIT.length];
    const arrow: Record<string, string> = { up: '↑', down: '↓', left: '←', right: '→' };
    return this.move.steps.map((s, i) => ({ at: start + i * this.beat, button: s, label: arrow[s] }));
  }
  protected judge(beats: Beat[]): void {
    this.summary(beats, [`Clean ${this.move.name.toLowerCase()}`, `${this.move.name} done`, `Sloppy ${this.move.name.toLowerCase()}`]);
  }
}

// ---- fighting gym pads: the style's combination on the coach's pads -------------------------------------------

export interface PadCombo {
  buttons: ('lp' | 'hp' | 'lk' | 'hk')[];
  names: string[];
}

export class PadGame extends BeatGame {
  readonly kind = 'pads';
  readonly buttons: TrainButton[] = ['lp', 'hp', 'lk', 'hk'];
  readonly how = 'The coach holds a pad up for each strike: throw that strike as the ring on it closes.';
  readonly results: { len: number; clean: boolean }[] = [];
  combo: PadCombo;
  private readonly beat: number;

  constructor(private readonly combos: PadCombo[], rank: number, rng?: Rng) {
    super(combos.length, rank, rng);
    this.combo = combos[0];
    this.beat = this.harder(0.75, -0.04, 0.5);
    this.window = this.harder(0.17, -0.01, 0.11);
    this.nextRep();
  }
  protected rep(start: number): Beat[] {
    this.combo = this.combos[Math.min(this.grades.length, this.combos.length - 1)];
    return this.combo.buttons.map((b, i) => ({ at: start + 0.4 + i * this.beat, button: b, label: this.combo.names[i] }));
  }
  protected judge(beats: Beat[]): void {
    const clean = beats.every((b) => b.hit !== 'miss');
    this.results.push({ len: beats.length, clean });
    this.summary(beats, ['Sharp', 'Clean', beats.some((b) => b.hit === 'miss' && this.t < b.at) ? 'Too early' : 'Missed the pad']);
  }
}

/** The game for a piece of home kit. */
export function kitGame(kitId: string, reps: number, rank: number, rng?: Rng): TrainGame {
  switch (KIT_GAME[kitId] ?? 'lift') {
    case 'balance':
      return new BalanceGame(reps, rank, rng);
    case 'stride':
      return new StrideGame(reps, rank, rng);
    case 'zone':
      return new ZoneGame(reps, rank, rng);
    case 'rhythm':
      return new RhythmGame(reps, rank, rng);
    case 'power':
      return new PowerGame(reps, rank, rng);
    case 'circuit':
      return new CircuitGame(reps, rank, rng);
    default:
      return new LiftGame(reps, rank, rng);
  }
}
