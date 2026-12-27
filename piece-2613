/**
 * What the town's clock (world/clock.ts) means for the street: how much daylight there is, when the lamps and
 * windows come on, and how busy the pavements are (Living World, Stage C step 2).
 *
 * Pure numbers from the clock. The renderer (GameRenderer.applyDaylight, LevelView.setDaylight, PostFX.setDaylight
 * and the window shader's `WINDOW_NIGHT`) turns them into light; Pedestrians.setUp into people.
 *
 * The day: first light from 06:00, full daylight 07:30–17:00, dusk to 19:00, night from then until morning. Golden
 * hour warms the light around sunrise and sunset. Street lamps come on as the daylight goes and stay on all night.
 */
import { minuteOfDay, period } from './clock';

export interface Daylight {
  /** 0 at night, 1 in full daylight. */
  sun: number;
  /** 0–1: how warm and low the light is (around sunrise and sunset). */
  golden: number;
  /** 0–1: street lamps and lit signs on. */
  lamps: number;
  /** 0–1: share of rooms with the light on behind the windows (1 = the night's share). */
  windows: number;
}

const DAWN0 = 6 * 60;
const DAWN1 = 7.5 * 60;
const DUSK0 = 17 * 60;
const DUSK1 = 19 * 60;

const smooth = (a: number, b: number, x: number): number => {
  const t = Math.max(0, Math.min(1, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
};

export function daylight(clock: number): Daylight {
  const m = minuteOfDay(clock);
  const sun = smooth(DAWN0, DAWN1, m) * (1 - smooth(DUSK0, DUSK1, m));
  // Golden hour: a bump either side of full day, strongest at the middle of dawn and dusk.
  const bump = (centre: number, half: number) => Math.max(0, 1 - Math.abs(m - centre) / half);
  const golden = Math.max(bump((DAWN0 + DAWN1) / 2 + 20, 70), bump((DUSK0 + DUSK1) / 2 - 10, 80));
  const lamps = 1 - smooth(0.35, 0.8, sun);
  // Rooms light up as it gets dark, and a few still lit in the small hours go off.
  const late = m >= 60 && m < 5 * 60 ? 0.55 : 1;
  const windows = Math.max(0.12, (1 - smooth(0.2, 0.75, sun)) * late);
  return { sun, golden, lamps, windows };
}

/** Nightlife streets are busiest in the evening and at night. */
export const NIGHTLIFE_AREAS: readonly string[] = ['nightlife', 'leisure', 'metro_neon_mile'];

/**
 * How many of a street's usual passers-by are about (1 = its usual number). Mornings and afternoons are as busy as
 * ever, evenings quieter, and late at night only a few, except where the bars and clubs are.
 */
export function crowdShare(clock: number, area: string): number {
  const p = period(clock);
  const night = NIGHTLIFE_AREAS.includes(area);
  if (p === 'evening') return night ? 1.2 : 0.75;
  if (p === 'night') return night ? 1 : 0.35;
  return 1;
}
