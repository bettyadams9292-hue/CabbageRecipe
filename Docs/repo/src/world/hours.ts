/**
 * Opening hours (Living World, Stage C step 3): which places you walk into keep hours on the town's clock
 * (world/clock.ts), and whether they're open now.
 *
 * Only places behind a door keep hours. Streets, side streets, home and everything you own, the police station and
 * the Metro are always open, and so is anything at a hatch or a counter out on the street. A shut place's door
 * has its shutter down (LevelView), its USE says when it opens (World), and the map's place card gives its hours.
 * You're never thrown out: closing time only stops you going in.
 *
 * A day is about an hour of play and a night's sleep wakes you at 07:00, so the hours are long ones: the shops are open
 * twelve hours a day, and most things are open by the time you're up and out.
 *
 * Pure: numbers only.
 */
import type { AreaId } from '../progress/Progress';
import { minuteOfDay, minutesUntil, timeText } from './clock';

/** Opening and closing hour (24 h; a closing hour at or before the opening one runs past midnight). */
export type Hours = readonly [open: number, close: number];

const SHOP: Hours = [8, 20];

export const HOURS: Partial<Record<AreaId, Hours>> = {
  // Shops.
  clothes_shop: SHOP,
  furniture_shop: SHOP,
  bike_shop: SHOP,
  grow_shop: SHOP,
  gym_store: SHOP,
  pawn_shop: SHOP,
  jeweller: [9, 19],
  car_dealer: [9, 18],
  estate_agent: [9, 18],
  // Services.
  barber_shop: [9, 19],
  tattoo_studio: [11, 22],
  // Gyms open early and close late.
  boxing_gym: [6, 22],
  karate_dojo: [6, 22],
  wrestling_club: [6, 22],
  // Weatherspoons does breakfast and has a late licence.
  pub: [8, 0],
  casino: [12, 6],
  // The Scrap Yard only goes on after dark.
  fight_club: [20, 4],
};

export function hoursOf(area: string): Hours | null {
  return HOURS[area as AreaId] ?? null;
}

/** Open at this time? Places with no hours always are. */
export function isOpenAt(area: string, clock: number): boolean {
  const h = hoursOf(area);
  if (!h) return true;
  const m = minuteOfDay(clock);
  const open = h[0] * 60;
  const close = h[1] * 60;
  return close > open ? m >= open && m < close : m >= open || m < close;
}

/** "08:00–20:00", or null for always open. */
export function hoursText(area: string): string | null {
  const h = hoursOf(area);
  return h ? `${timeText(h[0] * 60)}–${timeText(h[1] * 60)}` : null;
}

/** Minutes until it next opens (0 if open now). */
export function minutesToOpen(area: string, clock: number): number {
  const h = hoursOf(area);
  if (!h || isOpenAt(area, clock)) return 0;
  return minutesUntil(clock, h[0]);
}

/** Minutes until it shuts (Infinity if it never does). */
export function minutesToClose(area: string, clock: number): number {
  const h = hoursOf(area);
  if (!h) return Infinity;
  if (!isOpenAt(area, clock)) return 0;
  return minutesUntil(clock, h[1]);
}

/** Why you can't go in right now ("Shut. Opens at 08:00"), or null when it's open. */
export function shutText(area: string, clock: number): string | null {
  const h = hoursOf(area);
  if (!h || isOpenAt(area, clock)) return null;
  return `Shut. Opens at ${timeText(h[0] * 60)}`;
}
