/**
 * Street events (Living World, Stage C step 4): a data-driven list of things that happen as you walk into a street,
 * by place and time of day, each with a chance, a cooldown in game hours, and never twice running on the same street.
 *
 * At most one event a visit, rolled once when the street is set up (from the street, the trip and the event, so a
 * reload keeps the answer). What each one does uses what's already in the game: a wallet on the pavement is cash to
 * pick up, a scrap is lads coming at you, a sale and happy hour cut a shop's prices (Progress.priceMult), plain clothes
 * double the chance a punter is a copper. The World carries them out; Game says what's happening.
 *
 * Pure: the list and the roll. Saved in `save.events`.
 */
import { ROUGH_DISTRICTS } from '../progress/cops';
import { hash01 } from '../realty/catalogue';
import { dayOf, hourOf, period, type Period } from './clock';

export type EventId =
  | 'wallet' | 'scrap' | 'sale' | 'happy_hour' | 'plain_clothes' | 'closing_time'
  // Step 2 (4 Dec 2026): the week, the gangs, the police on foot, and things left lying about.
  | 'pay_day' | 'match_day' | 'sunday_quiet' | 'foot_patrol' | 'gang_cruise' | 'bin_bags' | 'off_a_van' | 'addicts_out';

/** Shops a sale can be on, by the area behind their door, and their id in `save.shops`. */
export const SALE_SHOPS: Readonly<Record<string, string>> = { clothes_shop: 'threads', jeweller: 'jeweller', pawn_shop: 'pawn' };
/** Their names on the street, for what Game says. */
export const SALE_NAMES: Readonly<Record<string, string>> = { clothes_shop: 'JD Streets', jeweller: 'H. Sterling', pawn_shop: 'Cash Degenerator' };
export const SALE_MULT = 0.8;
export const HAPPY_MULT = 0.5;
/** A sale lasts this long (game minutes). */
export const SALE_MINUTES = 180;

export interface EventWhere {
  district: string;
  /** Areas behind the street's doors. */
  doors: readonly string[];
  /** Carrying deals to sell. */
  carrying: boolean;
  /** Gang heat here (progress/heat.ts). */
  gang: number;
}

export interface EventDef {
  id: EventId;
  /** Where it can happen. */
  where: (w: EventWhere) => boolean;
  /** Parts of the day it can happen in (or exact hours, `hours`). */
  when?: readonly Period[];
  hours?: readonly [from: number, to: number];
  /** Days of the week it can happen on (0 Monday … 6 Sunday; the game starts on a Monday, world/clock.ts). */
  days?: readonly number[];
  chance: number;
  /** Game hours before it can happen again anywhere. */
  cooldown: number;
  /** What Game says when it starts. */
  text: string;
}

const NIGHT_STREETS = new Set(['Neon Mile', 'Leisure Park', 'High Street', 'City Centre']);
/** Where people shop, and where the crowds go on a match day. */
export const SHOPPING_STREETS = new Set(['High Street', 'City Centre', 'Riverside Centre', 'Kingsway', 'Old Market', 'Kirkgate']);
const MATCH_STREETS = new Set(['High Street', 'City Centre', 'Old Market', 'Neon Mile']);

/** What the step-2 events change while they're on (World reads these). */
export const PAY_DAY_CASH = 2;
export const PAY_DAY_CROWD = 1.3;
export const MATCH_CROWD = 1.5;
export const MATCH_ROUGH = 0.45;
export const MATCH_SCRAP = 0.4;
export const SUNDAY_CROWD = 0.4;
export const ADDICT_SHARE = 0.45;
/** On foot patrol: someone always rings it in, and the police are there in seconds. */
export const PATROL_CALL = 0.35;
export const PATROL_SECONDS = 8;
/** The gang cruise only where they've already got it in for you (progress/heat.ts GANG_GRUDGE). */
export const CRUISE_HEAT = 20;

export const EVENTS: readonly EventDef[] = [
  { id: 'happy_hour', where: (w) => w.doors.includes('pub'), hours: [17, 19], chance: 1, cooldown: 20, text: 'Happy hour at Weatherspoons: half price at the bar till seven.' },
  { id: 'sale', where: (w) => w.doors.some((d) => SALE_SHOPS[d]), when: ['morning', 'afternoon'], chance: 0.15, cooldown: 8, text: 'Sale on: 20% off for the next three hours.' },
  { id: 'plain_clothes', where: (w) => w.carrying, when: ['evening', 'night'], chance: 0.22, cooldown: 4, text: 'Word is there’s plain clothes about tonight. Careful who you sell to.' },
  { id: 'scrap', where: (w) => ROUGH_DISTRICTS.has(w.district), when: ['evening', 'night'], chance: 0.14, cooldown: 2, text: 'A scrap’s kicking off up the street.' },
  { id: 'closing_time', where: (w) => NIGHT_STREETS.has(w.district), hours: [23, 2], chance: 0.35, cooldown: 20, text: 'Chucking-out time: the streets are full of the worse for wear.' },
  // Step 2. Listed before the wallet so the everyday one doesn't crowd them out.
  { id: 'gang_cruise', where: (w) => w.gang >= CRUISE_HEAT, when: ['evening', 'night'], chance: 0.3, cooldown: 3, text: 'A car’s crawling past. Same lads keep looking over.' },
  { id: 'match_day', where: (w) => MATCH_STREETS.has(w.district), days: [5], hours: [12, 19], chance: 0.6, cooldown: 24, text: 'Match day: the lads are out in their colours. Keep your head down.' },
  { id: 'pay_day', where: (w) => SHOPPING_STREETS.has(w.district), days: [4], hours: [12, 22], chance: 0.5, cooldown: 20, text: 'Payday Friday: the street’s rammed and everyone’s got a few quid on them.' },
  { id: 'foot_patrol', where: (w) => !ROUGH_DISTRICTS.has(w.district), when: ['morning', 'afternoon'], chance: 0.12, cooldown: 6, text: 'Police on foot patrol round here. Not the day for it.' },
  { id: 'addicts_out', where: (w) => ROUGH_DISTRICTS.has(w.district), when: ['night'], chance: 0.2, cooldown: 8, text: 'The street’s full of people looking for something tonight.' },
  { id: 'sunday_quiet', where: () => true, days: [6], hours: [6, 12], chance: 0.5, cooldown: 24, text: 'Sunday morning. Dead quiet out.' },
  { id: 'off_a_van', where: (w) => SHOPPING_STREETS.has(w.district), when: ['morning', 'afternoon'], chance: 0.06, cooldown: 12, text: 'A box fell off the back of a van. Nobody’s claiming it.' },
  { id: 'bin_bags', where: () => true, hours: [6, 11], chance: 0.08, cooldown: 6, text: 'Someone’s bin bag’s split all over the pavement. Might be something in it.' },
  { id: 'wallet', where: () => true, chance: 0.07, cooldown: 4, text: 'Someone’s dropped their wallet on the pavement.' },
];

/** What fell off the van: one of these, stolen. */
export const VAN_GOODS = ['calipods', 'headphones', 'phone_cheap', 'smartwatch', 'sunglasses'] as const;

export interface EventsSave {
  /** Game clock each event last happened. */
  last: Partial<Record<EventId, number>>;
  /** The street each last happened on (no repeats there). */
  lastArea: Partial<Record<EventId, string>>;
  /** A sale on: which shop, till when (game clock), and how much off. */
  sale?: { shop: string; until: number; mult: number };
  /** Pub regulars you've played (activities/pubGames.ts), and the day: each plays you once a day. */
  played?: Record<string, number>;
}

export function defaultEvents(): EventsSave {
  return { last: {}, lastArea: {} };
}

export function sanitiseEvents(v: unknown): EventsSave {
  const r = (v && typeof v === 'object' ? v : {}) as Partial<EventsSave>;
  const num = (x: unknown) => (typeof x === 'number' && Number.isFinite(x) && x >= 0 ? x : undefined);
  const out = defaultEvents();
  for (const e of EVENTS) {
    const t = num(r.last?.[e.id]);
    if (t !== undefined) out.last[e.id] = t;
    const a = r.lastArea?.[e.id];
    if (typeof a === 'string') out.lastArea[e.id] = a;
  }
  const s = r.sale;
  if (s && typeof s.shop === 'string' && num(s.until) !== undefined && typeof s.mult === 'number' && s.mult > 0 && s.mult <= 1) out.sale = { shop: s.shop, until: s.until, mult: s.mult };
  if (r.played && typeof r.played === 'object') {
    out.played = {};
    for (const [k, d] of Object.entries(r.played)) if (typeof d === 'number' && Number.isFinite(d)) out.played[k] = d;
  }
  return out;
}

function inHours(h: number, [from, to]: readonly [number, number]): boolean {
  return to > from ? h >= from && h < to : h >= from || h < to;
}

/** Can this event happen here and now (before its chance)? */
export function eventFits(e: EventDef, w: EventWhere, area: string, clock: number, save: EventsSave): boolean {
  if (e.when && !e.when.includes(period(clock))) return false;
  if (e.hours && !inHours(hourOf(clock), e.hours)) return false;
  if (e.days && !e.days.includes((dayOf(clock) - 1) % 7)) return false;
  const last = save.last[e.id];
  if (last !== undefined && clock - last < e.cooldown * 60) return false;
  if (save.lastArea[e.id] === area) return false;
  return e.where(w);
}

/** The event for this visit, if any: the first in the list that fits and comes up. */
export function rollEvent(w: EventWhere, area: string, trips: number, clock: number, save: EventsSave): EventDef | null {
  for (const e of EVENTS) {
    if (!eventFits(e, w, area, clock, save)) continue;
    if (hash01(`event:${e.id}:${area}:${trips}`) < e.chance) return e;
  }
  return null;
}

/** Remember it happened. */
export function noteEvent(save: EventsSave, id: EventId, area: string, clock: number): void {
  save.last[id] = clock;
  save.lastArea[id] = area;
}
