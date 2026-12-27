/**
 * Waiting: sat on a bench, or at home, you can let the clock run on to a time of day (the shops opening, the
 * clubs, the small hours) instead of walking about for it. The clock keeps pace with your feet (`world/clock.ts`),
 * so a day is about an hour of play; this is the way to skip the bits you don't want.
 *
 * Waiting costs what that time would: you get hungrier, grubbier and need the loo as if it had passed, at home's
 * gentler rates indoors. You rest while sat, so energy comes back a little. Like a night's sleep it moves the town's
 * clock only: the business timers stay on play time (`save.playTime`, Leeko's rule).
 */
import type { Progress } from '../progress/Progress';
import { tickNeeds } from '../home/needs';
import { CLOCK_RATE, clockOf, durationText, minutesUntil, passMinutes, timeText } from './clock';

/** The furthest you can wait in one go (game minutes): never round to the same time tomorrow. */
export const WAIT_MAX = 16 * 60;
/** Energy back for every game hour sat waiting. */
export const WAIT_REST_AN_HOUR = 4;

export type WaitId = 'hour' | 'morning' | 'midday' | 'evening' | 'night';

export interface WaitChoice {
  id: WaitId;
  /** Button text: "Till evening (18:00)". */
  label: string;
  /** Game minutes it takes from now. */
  minutes: number;
}

const TO: { id: Exclude<WaitId, 'hour'>; name: string; hour: number }[] = [
  { id: 'morning', name: 'morning', hour: 8 },
  { id: 'midday', name: 'midday', hour: 12 },
  { id: 'evening', name: 'evening', hour: 18 },
  { id: 'night', name: 'night', hour: 22 },
];

/** What you can wait for from this time: an hour, and each time of day not more than `WAIT_MAX` away, soonest first. */
export function waitChoices(clock: number): WaitChoice[] {
  const out: WaitChoice[] = [{ id: 'hour', label: 'An hour', minutes: 60 }];
  const later = TO.map((t) => ({ id: t.id, label: `Till ${t.name} (${String(t.hour).padStart(2, '0')}:00)`, minutes: minutesUntil(clock, t.hour) }))
    .filter((c) => c.minutes > 60 && c.minutes <= WAIT_MAX)
    .sort((a, b) => a.minutes - b.minutes);
  return out.concat(later);
}

/** What stops a wait (and won't let one start): too hungry, bursting, or filthy. */
export const WAIT_LIMITS = { hunger: 15, bladder: 85, hygiene: 10 } as const;
/** The wait is gone through in steps this long (game minutes), checking you're still all right after each. */
export const WAIT_STEP = 10;
/** Needs wear faster the longer you sit: each hour sat adds this much to the rate (an hour in: ×1.15, eight: ×2.2). */
export const WAIT_WEAR_AN_HOUR = 0.15;

export type NeedStop = 'hunger' | 'bladder' | 'hygiene';
export const STOP_TEXT: Record<NeedStop, string> = {
  hunger: 'You need to eat.',
  bladder: 'You need the toilet.',
  hygiene: 'You need a wash.',
};

/** The need that won't let you sit any longer, if one. */
export function needStop(p: Progress): NeedStop | null {
  const n = p.save.needs;
  if (n.bladder >= WAIT_LIMITS.bladder) return 'bladder';
  if (n.hunger <= WAIT_LIMITS.hunger) return 'hunger';
  if (n.hygiene <= WAIT_LIMITS.hygiene) return 'hygiene';
  return null;
}

export type WaitResult =
  | { ok: true; minutes: number; text: string; stopped: NeedStop | null }
  | { ok: false; reason: string; stopped: NeedStop | null };

/**
 * A wait in progress, a `WAIT_STEP` at a time, so the game can play it out as a fast-forward (ui/fastForward.ts):
 * each step the needs wear as that time would (home's gentler rates indoors), faster the longer you've sat
 * (`WAIT_WEAR_AN_HOUR`), energy comes back a little, and the clock moves on. A need crossing `WAIT_LIMITS` stops it.
 */
export class WaitRun {
  done = 0;
  stopped: NeedStop | null = null;
  readonly startClock: number;
  constructor(readonly p: Progress, readonly total: number, readonly home: boolean) {
    this.startClock = clockOf(p);
  }

  get finished(): boolean {
    return this.stopped !== null || this.done >= this.total;
  }

  /** One step on. */
  step(): void {
    if (this.finished) return;
    const n = this.p.save.needs;
    const step = Math.min(WAIT_STEP, this.total - this.done);
    const wear = 1 + (WAIT_WEAR_AN_HOUR * (this.done + step / 2)) / 60;
    const energy = n.energy;
    // In play seconds, as the needs are kept; energy rested instead of spent.
    tickNeeds(n, (step / CLOCK_RATE) * wear, { home: this.home, fighting: false });
    n.energy = Math.min(100, energy + (WAIT_REST_AN_HOUR * step) / 60);
    passMinutes(this.p, step);
    this.done += step;
    this.stopped = needStop(this.p);
  }

  /** Straight to the end (or to the need that stops it). */
  finish(): void {
    while (!this.finished) this.step();
  }

  /** What to tell you, once it's over. */
  result(): WaitResult {
    const now = timeText(clockOf(this.p));
    if (this.stopped) return { ok: true, minutes: this.done, stopped: this.stopped, text: `${STOP_TEXT[this.stopped]} Gave up waiting at ${now}, after ${durationText(this.done)}.` };
    const n = this.p.save.needs;
    const warn = n.bladder > 70 ? ' You’ll need the toilet soon.' : n.hunger < 30 ? ' You’re getting hungry.' : '';
    return { ok: true, minutes: this.done, stopped: null, text: `Waited ${durationText(this.done)}. It’s ${now}.${warn}` };
  }
}

/** Start a wait, or say why you can't (a need already too bad, or nothing to wait for). */
export function beginWait(p: Progress, minutes: number, home: boolean): WaitRun | { ok: false; reason: string; stopped: NeedStop | null } {
  const m = Math.max(0, Math.min(WAIT_MAX, Math.round(minutes)));
  if (!m) return { ok: false, reason: 'Nothing to wait for.', stopped: null };
  const first = needStop(p);
  if (first) return { ok: false, reason: STOP_TEXT[first], stopped: first };
  return new WaitRun(p, m, home);
}

/** The whole wait at once (tests, and anywhere there's no screen to play it on). */
export function waitFor(p: Progress, minutes: number, home: boolean): WaitResult {
  const run = beginWait(p, minutes, home);
  if (!(run instanceof WaitRun)) return run;
  run.finish();
  return run.result();
}

/** How long the fast-forward plays (real seconds): longer waits a little longer, never a drag. */
export function ffSeconds(minutes: number): number {
  return Math.max(1.8, Math.min(4.2, 1.5 + (minutes / 60) * 0.2));
}

/** The need's name and its art, for the fast-forward's rows. */
export const NEED_ROWS: { key: 'hunger' | 'bladder' | 'hygiene' | 'energy'; name: string; icon: string; stop?: NeedStop }[] = [
  { key: 'hunger', name: 'Hunger', icon: '/icons/hg/badge/food.webp', stop: 'hunger' },
  { key: 'bladder', name: 'Toilet', icon: '/icons/hg/badge/toilet.webp', stop: 'bladder' },
  { key: 'hygiene', name: 'Hygiene', icon: '/icons/hg/badge/shower.webp', stop: 'hygiene' },
  { key: 'energy', name: 'Energy', icon: '/icons/hg/badge/sleep.webp' },
];

/** How a wait would go, without waiting: how long you'd last and what would stop you (for the wait screen). */
export function previewWait(p: Progress, minutes: number, home: boolean): { minutes: number; stopped: NeedStop | null } {
  const needs = { ...p.save.needs };
  const clock = p.save.clock;
  const r = waitFor(p, minutes, home);
  Object.assign(p.save.needs, needs);
  p.save.clock = clock;
  return { minutes: r.ok ? r.minutes : 0, stopped: r.stopped };
}

/** "You’d need the toilet after about 2 h 10 min." */
export function stopLine(stop: NeedStop, minutes: number): string {
  const what = stop === 'hunger' ? 'something to eat' : stop === 'bladder' ? 'the toilet' : 'a wash';
  return minutes ? `You’d need ${what} after about ${durationText(minutes)}.` : `You need ${what} first.`;
}
