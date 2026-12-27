/**
 * Shifts (Living World, Stage D): honest work by the hour at places in town. You ask at the counter, pick how many
 * hours, and the town's clock moves on while you graft: pay in your hand at the end, tired and hungry for it.
 * Each place has its hours; you can do 8 hours' work a game day in all.
 *
 * - Bar work at Weatherspoons (Ray): steady, not much.
 * - Van runs for Sofa So Good: better paid, harder going.
 * - Door work at The Grand Gamble, nights: the best pay, and some nights there's trouble to sort (a bonus, and XP).
 *
 * Pure: the rules. The rows that offer them are in ui/shiftsUI.ts, on each place's own screen.
 */
import type { Progress } from '../progress/Progress';
import { clockOf, dayOf, hourOf, passMinutes } from '../world/clock';
import { addRep, REP } from '../progress/reputation';

export type ShiftId = 'bar' | 'vans' | 'door';

export interface ShiftDef {
  id: ShiftId;
  name: string;
  /** Who you ask, and what they say. */
  boss: string;
  pitch: string;
  /** When the work's on (24 h; a close at or before the open runs past midnight). */
  hours: readonly [open: number, close: number];
  /** Pay an hour, cash in hand. */
  rate: number;
  /** Energy and hunger an hour of it costs (needs are 0–100). */
  energy: number;
  hunger: number;
  /** Door work: the chance in four hours of trouble, and what sorting it adds. */
  trouble?: { chance: number; bonus: number; xp: number };
}

export const SHIFTS: Readonly<Record<ShiftId, ShiftDef>> = {
  bar: { id: 'bar', name: 'Bar work', boss: 'Ray', pitch: 'Pulling pints and collecting glasses. Nine quid an hour, cash.', hours: [8, 24], rate: 9, energy: 5, hunger: 6 },
  vans: { id: 'vans', name: 'Van runs', boss: 'Gary', pitch: 'Lifting sofas up tower-block stairs. Twelve an hour, and you’ll feel it.', hours: [8, 20], rate: 12, energy: 9, hunger: 9 },
  door: { id: 'door', name: 'Door work', boss: 'Tony', pitch: 'On the door from eight. Fifteen an hour; some nights you earn it.', hours: [20, 4], rate: 15, energy: 7, hunger: 6, trouble: { chance: 0.3, bonus: 25, xp: 40 } },
};

/** Hours of work a game day, all shifts together. */
export const DAY_LIMIT = 8;
/** Lengths you can pick. */
export const SHIFT_LENGTHS = [2, 4, 6] as const;

const KEY_DAY = 'shift:day';
const KEY_HOURS = 'shift:hours';

/** Hours already worked today. */
export function workedToday(p: Progress): number {
  const pl = p.save.events.played ?? {};
  return pl[KEY_DAY] === dayOf(clockOf(p)) ? pl[KEY_HOURS] ?? 0 : 0;
}

/** Whole hours of this shift still on from now (0 if it isn't on). */
export function hoursLeft(def: ShiftDef, clock: number): number {
  const h = hourOf(clock);
  const [o, c] = def.hours;
  const on = c > o ? h >= o && h < c : h >= o || h < c;
  if (!on) return 0;
  return ((c - h + 24) % 24) || 24;
}

const hh = (n: number) => `${String(n % 24).padStart(2, '0')}:00`;

/** Why you can't do `hours` of it now, or null if you can. */
export function shiftRefusal(p: Progress, def: ShiftDef, hours: number): string | null {
  const left = hoursLeft(def, clockOf(p));
  if (!left) return `No work on now: ${def.boss} wants people ${hh(def.hours[0])}–${hh(def.hours[1])}.`;
  if (hours > left) return `Only ${left} hour${left === 1 ? '' : 's'} of it left.`;
  if (workedToday(p) + hours > DAY_LIMIT) return `You’ve done ${workedToday(p)} hours today. ${DAY_LIMIT} is enough for anyone.`;
  if (p.save.needs.energy < def.energy * hours + 5) return 'You’re too knackered for that many hours. Rest first.';
  return null;
}

export interface ShiftResult {
  pay: number;
  trouble: boolean;
  xp: number;
  /** Levels gained from the XP. */
  levels: number;
}

/** Work it: the clock moves on, you're paid cash, tired and hungry. */
export function workShift(p: Progress, id: ShiftId, hours: number, rng: () => number = Math.random): ShiftResult | string {
  const def = SHIFTS[id];
  const why = shiftRefusal(p, def, hours);
  if (why) return why;
  const day = dayOf(clockOf(p));
  const n = p.save.needs;
  n.energy = Math.max(0, n.energy - def.energy * hours);
  n.hunger = Math.max(0, n.hunger - def.hunger * hours);
  passMinutes(p, hours * 60);
  const pl = (p.save.events.played ??= {});
  if (pl[KEY_DAY] !== day) pl[KEY_HOURS] = 0;
  pl[KEY_DAY] = day;
  pl[KEY_HOURS] = (pl[KEY_HOURS] ?? 0) + hours;
  const trouble = !!def.trouble && rng() < 1 - Math.pow(1 - def.trouble.chance, hours / 4);
  const pay = def.rate * hours + (trouble ? def.trouble!.bonus : 0);
  p.addCash(pay);
  // Honest work: the people round here see you grafting.
  addRep(p, REP.shiftHour * hours);
  const xp = trouble ? def.trouble!.xp : 0;
  const levels = xp ? p.addXp(xp) : 0;
  return { pay, trouble, xp, levels };
}
