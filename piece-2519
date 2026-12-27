/**
 * The town's clock (Living World, Stage C step 1: `docs/LIVING_WORLD.md`).
 *
 * `save.clock` is game minutes since midnight at the start of day 1 (a Monday). It moves on with play
 * (`CLOCK_RATE` game minutes a real second, so a day is about an hour of play), and jumps when time passes without
 * you: a night's sleep wakes you in the morning, a nap is an hour, a cab ride, a Metro ride, a haircut or a tattoo
 * takes its minutes. A new game and an old save without a clock both start at 08:00 on day 1.
 *
 * Time and distance agree. The street you walk stands for the town on the map: district centres are about a
 * kilometre apart on the map and about 85 m apart on foot, so each metre walked is `TOWN_METRES_A_METRE` of town.
 * The clock runs at the rate that makes an ordinary walk (`BASE_WALK`, 2.6 m/s on screen) an ordinary walking pace
 * in game time (`WALK_KMH`): ten minutes on the clock is about one district on foot, three or four running, and a
 * couple of miles in a cab. `tests/clock.test.ts` checks the map's scale and every way of getting about.
 *
 * The day has four parts (`period`): morning 06–12, afternoon 12–18, evening 18–22 and night 22–06. Lighting,
 * opening hours and who's about will read them (Stage C steps 2 and 3). The fight club's "one fight a night" reads
 * `clubNight`, which turns over at midday, so an evening and the small hours after it are the same night.
 *
 * Pure: numbers and the save only.
 */
import type { Progress } from '../progress/Progress';

/** Metres of town (on the map) each metre you walk stands for: ~1 km between districts on the map, ~85 m on foot. */
export const TOWN_METRES_A_METRE = 12;
/** An ordinary walk on screen (m/s: `WALK_SPEED` in `fighter/Fighter.ts`). */
export const BASE_WALK = 2.6;
/** And the walking pace that is in game time (km/h). */
export const WALK_KMH = 5;
/**
 * Game minutes per real second of play, from the three above: about 0.37, so a game minute is about 2.7 s and a day
 * a little over an hour of play (GTA's is 48 minutes). Was 1 (a day in 24 minutes): you walked 27 m in ten minutes.
 */
export const CLOCK_RATE = (BASE_WALK * TOWN_METRES_A_METRE) / ((WALK_KMH * 1000) / 60);
/** Town km/h for a speed on screen (m/s): what the clock makes of how fast you're going. */
export const townKmh = (metresASecond: number): number => (metresASecond * TOWN_METRES_A_METRE * 60) / CLOCK_RATE / 1000;
export const MINUTES_A_DAY = 24 * 60;
/** Where a new game (or an old save) starts: 08:00 on day 1. */
export const CLOCK_START = 8 * 60;
/** A night's sleep wakes you at this hour. */
export const WAKE_HOUR = 7;
/** A cab or a drive takes this many minutes a mile (town traffic, about 20 mph), and at least `RIDE_MIN`. */
export const RIDE_MINUTES_A_MILE = 3;
export const RIDE_MIN = 4;

export type Period = 'morning' | 'afternoon' | 'evening' | 'night';
export const DAY_NAMES = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'] as const;

/** A clock reading from anything a save might hold: a number of minutes, never negative. */
export function sanitiseClock(v: unknown): number {
  return typeof v === 'number' && Number.isFinite(v) && v >= 0 ? v : CLOCK_START;
}

export function clockOf(p: Progress): number {
  return p.save.clock ?? CLOCK_START;
}

/** Minutes past midnight (0–1439) and the day (1 for the first). */
export function minuteOfDay(clock: number): number {
  return Math.floor(((clock % MINUTES_A_DAY) + MINUTES_A_DAY) % MINUTES_A_DAY);
}
export function dayOf(clock: number): number {
  return Math.floor(clock / MINUTES_A_DAY) + 1;
}
export function hourOf(clock: number): number {
  return Math.floor(minuteOfDay(clock) / 60);
}

export function period(clock: number): Period {
  const h = hourOf(clock);
  if (h >= 6 && h < 12) return 'morning';
  if (h >= 12 && h < 18) return 'afternoon';
  if (h >= 18 && h < 22) return 'evening';
  return 'night';
}

/** "08:40". */
export function timeText(clock: number): string {
  const m = minuteOfDay(clock);
  return `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`;
}

/** "Monday" for day 1, round the week. */
export function dayName(clock: number): string {
  return DAY_NAMES[(dayOf(clock) - 1) % 7];
}

/** "Mon 08:40". */
export function shortClock(clock: number): string {
  return `${dayName(clock).slice(0, 3)} ${timeText(clock)}`;
}

/** Play moves the clock on. */
export function tickClock(p: Progress, realSeconds: number): void {
  if (realSeconds > 0) p.save.clock = clockOf(p) + realSeconds * CLOCK_RATE;
}

/** Time passing without you there: a ride, a nap. */
export function passMinutes(p: Progress, minutes: number): void {
  if (minutes > 0) p.save.clock = clockOf(p) + minutes;
}

/** Minutes until the next time it's `hour` o'clock (a full day if it's that hour now). */
export function minutesUntil(clock: number, hour: number): number {
  const d = hour * 60 - minuteOfDay(clock);
  return d > 0 ? d : d + MINUTES_A_DAY;
}

/**
 * A night's sleep: you wake at `WAKE_HOUR` the next morning, or after eight hours if bed's in the daytime (sleeping
 * at 10 am doesn't take you to tomorrow). Returns the minutes slept.
 */
export function sleepThrough(p: Progress): number {
  const toMorning = minutesUntil(clockOf(p), WAKE_HOUR);
  const slept = toMorning <= 12 * 60 ? toMorning : 8 * 60;
  passMinutes(p, slept);
  return slept;
}

/** How long a ride of this many miles takes. */
export function rideMinutes(miles: number): number {
  return Math.max(RIDE_MIN, Math.round(miles * RIDE_MINUTES_A_MILE));
}

/** The fight club's night: turns over at midday, so an evening and the small hours after it are one night. */
export function clubNight(clock: number): number {
  return Math.floor((clock + 12 * 60) / MINUTES_A_DAY);
}

/** Minutes until the club's next night starts (midday). */
export function minutesToNextClubNight(clock: number): number {
  return minutesUntil(clock, 12);
}

/** "2 h 10 min", "45 min". */
export function durationText(minutes: number): string {
  const m = Math.max(0, Math.round(minutes));
  const h = Math.floor(m / 60);
  return h ? `${h} h${m % 60 ? ` ${m % 60} min` : ''}` : `${m} min`;
}
