/**
 * Reputation, district by district (Living World, Stage E): what the people round there think of you, from what
 * you've done there. Unlike heat it doesn't cool: it's your name. -100 to 100, from nobody (0).
 *
 * - Up: seeing off the trouble that fights there (`REP.fight`, a boss `REP.boss`), jobs done there, running off a
 *   street dealer, putting money in an addict's hand, honest shifts, a business of yours on the street.
 * - Down: mugging people, putting down someone defending themselves, running from a fight, dealing on their corners.
 *
 * What it does:
 * - Prices: shops in a district where you're respected knock a bit off; where you're hated they charge you extra
 *   (`repPrice`, through `Progress.priceMult`).
 * - Greetings: passers-by say your name, or cross the road (`greeting`).
 * - Rumours: once people know you, they tell you things (world/rumours.ts, `RUMOUR_AT`).
 */
import type { Progress } from './Progress';

export const REP = {
  fight: 3,
  optional: 2,
  boss: 15,
  job: 4,
  dealerDown: 6,
  gave: 2,
  shiftHour: 1,
  business: 10,
  gangBeaten: 3,
  mug: -6,
  assault: -5,
  bail: -3,
  deal: -1,
} as const;

export const REP_MIN = -100;
export const REP_MAX = 100;

export type RepTier = 'hated' | 'disliked' | 'unknown' | 'known' | 'respected' | 'legend';
export const TIER_NAMES: Record<RepTier, string> = { hated: 'Hated', disliked: 'Not welcome', unknown: 'Nobody', known: 'Known', respected: 'Respected', legend: 'A legend' };

export function tierOf(rep: number): RepTier {
  if (rep <= -40) return 'hated';
  if (rep <= -15) return 'disliked';
  if (rep < 15) return 'unknown';
  if (rep < 40) return 'known';
  if (rep < 70) return 'respected';
  return 'legend';
}

/** What a district's shops charge you, as a share of the ticket. */
export function repPrice(rep: number): number {
  const t = tierOf(rep);
  return t === 'legend' ? 0.9 : t === 'respected' ? 0.95 : t === 'disliked' ? 1.05 : t === 'hated' ? 1.12 : 1;
}

/** Your standing in a district (where you are, by default). */
export function repIn(p: Progress, district = p.here): number {
  return p.save.rep?.[district] ?? 0;
}

/** Move your name in a district up or down; returns the new value. */
export function addRep(p: Progress, amount: number, district = p.here): number {
  if (!district || !amount) return repIn(p, district);
  const map = (p.save.rep ??= {});
  const v = Math.max(REP_MIN, Math.min(REP_MAX, (map[district] ?? 0) + amount));
  map[district] = Math.round(v * 10) / 10;
  return map[district];
}

export function sanitiseRep(raw: unknown): Record<string, number> {
  const out: Record<string, number> = {};
  if (!raw || typeof raw !== 'object') return out;
  for (const [k, v] of Object.entries(raw as Record<string, unknown>)) if (typeof v === 'number' && Number.isFinite(v)) out[k] = Math.max(REP_MIN, Math.min(REP_MAX, v));
  return out;
}

/** What a passer-by says to you here, or null for the usual. `name` is your name. */
export function greeting(rep: number, name: string, roll: number): string | null {
  const t = tierOf(rep);
  const first = name.trim().split(/\s+/)[0] || 'mate';
  if (t === 'legend') return [`${first}! Good to see you.`, `Alright, ${first}. Drink on me sometime.`, `That’s ${first}, that is.`][Math.floor(roll * 3)];
  if (t === 'respected') return [`Alright, ${first}.`, `Morning, ${first}.`, 'Thanks for sorting them lot out.'][Math.floor(roll * 3)];
  if (t === 'known') return roll < 0.5 ? `Alright, ${first}?` : null;
  if (t === 'disliked') return ['Don’t start anything round here.', 'Oh, it’s him.', 'Keep away from me.'][Math.floor(roll * 3)];
  if (t === 'hated') return ['Somebody ring the police.', 'You’ve got a nerve showing your face.', 'Get away from me!'][Math.floor(roll * 3)];
  return null;
}

/** Standing at which a district's people tell you something (world/rumours.ts). */
export const RUMOUR_AT = [15, 30, 50, 75] as const;

export interface RumoursSave {
  /** What you've been told about: `area:pickup id`. */
  heard: string[];
  /** How many of `RUMOUR_AT`'s steps each district has given you. */
  told: Record<string, number>;
}

export const defaultRumours = (): RumoursSave => ({ heard: [], told: {} });

export function sanitiseRumours(raw: unknown): RumoursSave {
  const out = defaultRumours();
  const r = raw as Partial<RumoursSave> | null;
  if (!r || typeof r !== 'object') return out;
  if (Array.isArray(r.heard)) out.heard = r.heard.filter((k) => typeof k === 'string' && k.includes(':')).slice(0, 200);
  if (r.told && typeof r.told === 'object') for (const [k, v] of Object.entries(r.told)) if (typeof v === 'number' && v >= 0) out.told[k] = Math.min(RUMOUR_AT.length, Math.floor(v));
  return out;
}
