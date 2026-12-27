/**
 * Businesses you own (Living World, Stage D): a launderette, a chippy, a hand car wash, a tanning shop and an
 * off-licence, each in its own district. You buy the lease there, a manager runs it, and the till fills while
 * you play (play time, like rent and the grow: `save.playTime`).
 *
 * - Takings go into the till, which holds `TILL_MINUTES` of trading: past that the manager stops taking cash till
 *   you've been in and emptied it. You empty it in person, anywhere in that district.
 * - Running costs (rent, rates, wages) come out of your bank account as they fall due, till full or not. Can't
 *   pay, and it's arrears; the next takings you collect clear them first. More than `ARREARS_HOURS` of costs
 *   owing and the landlord changes the locks: the lease is gone.
 * - Staff: skeleton, normal or full. More staff take more and cost more; full fills the till faster.
 * - A big till in a rough district gets robbed now and then (`robChance`); CCTV halves it.
 * - Sell the lease back for `RESALE` of what you paid.
 *
 * Open once Sully's beaten (`FIRMS_FLAG`). Pays back in about 13 hours at normal staff, as rent does (11–17),
 * but only if you keep emptying the till.
 */
import type { Progress } from '../progress/Progress';
import { record } from '../progress/finance';
import { ROUGH_DISTRICTS } from '../progress/cops';
import { addRep, REP } from '../progress/reputation';

export type FirmId = 'launderette' | 'chippy' | 'carwash' | 'tanning' | 'offie';

export interface FirmDef {
  id: FirmId;
  name: string;
  kind: string;
  district: string;
  /** The lease premium. */
  price: number;
  /** Takings an hour of play, normal staff. */
  takings: number;
  /** Running costs an hour: rent and rates (fixed), wages (by staff). */
  rent: number;
  wages: number;
  blurb: string;
}

export const FIRMS_FLAG = 'boss_sully';
/** Minutes of takings the till holds. */
export const TILL_MINUTES = 45;
/** Hours of costs owing before the lease is taken back. */
export const ARREARS_HOURS = 3;
export const RESALE = 0.7;
export const CCTV_PRICE = 2500;
export const STAFF = [
  { name: 'Skeleton staff', takings: 0.65, wages: 0.5 },
  { name: 'Normal staff', takings: 1, wages: 1 },
  { name: 'Fully staffed', takings: 1.3, wages: 1.6 },
] as const;

const firm = (id: FirmId, name: string, kind: string, district: string, price: number, blurb: string): FirmDef => {
  // Normal staff nets the price back in 13 hours; costs are 30% of takings, 40% of that rent and rates.
  const net = price / 13;
  const takings = Math.round(net / 0.7 / 10) * 10;
  const costs = takings * 0.3;
  return { id, name, kind, district, price, takings, rent: Math.round((costs * 0.4) / 10) * 10, wages: Math.round((costs * 0.6) / 10) * 10, blurb };
};

export const FIRMS: Readonly<Record<FirmId, FirmDef>> = {
  launderette: firm('launderette', 'Suds Up Launderette', 'Launderette', 'Hollins', 18000, 'Six washers, four dryers and a change machine. Cash in, cash out, nobody asks.'),
  chippy: firm('chippy', 'The Codfather', 'Chip shop', 'High Street', 35000, 'Busy at dinner and after the pubs shut. The fryers are older than you.'),
  carwash: firm('carwash', 'Sparkle Hand Car Wash', 'Hand car wash', 'Industrial Quarter', 28000, 'A forecourt, three pressure washers and a lad called Arben who runs it.'),
  tanning: firm('tanning', 'Glow Up Tanning', 'Tanning shop', 'City Centre', 45000, 'Five stand-up beds and a queue on Fridays.'),
  offie: firm('offie', 'Booze Express', 'Off-licence', 'Kingsway', 70000, 'Open late, a bell on the door and a bat under the counter.'),
};
export const FIRM_LIST: readonly FirmDef[] = Object.values(FIRMS);

export interface FirmHolding {
  id: FirmId;
  paid: number;
  staff: 0 | 1 | 2;
  cctv: boolean;
  /** Cash in the till. */
  till: number;
  /** Costs owing you couldn't pay. */
  arrears: number;
  /** Costs run up but not yet taken (paid in whole pounds). */
  due: number;
  /** Play time it's settled to. */
  at: number;
  /** Takings banked in all, and costs paid. */
  taken: number;
  spent: number;
}

export interface FirmsSave {
  owned: FirmHolding[];
}

export const defaultFirms = (): FirmsSave => ({ owned: [] });

export function sanitiseFirms(raw: unknown, playTime: number): FirmsSave {
  const out = defaultFirms();
  const r = raw as Partial<FirmsSave> | null;
  if (!r || !Array.isArray(r.owned)) return out;
  const num = (v: unknown, d = 0) => (typeof v === 'number' && Number.isFinite(v) && v >= 0 ? v : d);
  for (const h of r.owned) {
    if (!h || !(h.id in FIRMS) || out.owned.some((o) => o.id === h.id)) continue;
    out.owned.push({
      id: h.id, paid: num(h.paid, FIRMS[h.id].price), staff: h.staff === 0 || h.staff === 2 ? h.staff : 1, cctv: h.cctv === true,
      till: num(h.till), arrears: num(h.arrears), due: num(h.due), at: Math.min(num(h.at, playTime), playTime), taken: num(h.taken), spent: num(h.spent),
    });
  }
  return out;
}

const firmsOf = (p: Progress): FirmsSave => (p.save.firms ??= defaultFirms());
export const firmsOpen = (p: Progress): boolean => !!p.save.flags[FIRMS_FLAG];
export const ownedFirm = (p: Progress, id: FirmId): FirmHolding | undefined => firmsOf(p).owned.find((h) => h.id === id);
export const ownedFirms = (p: Progress): FirmHolding[] => firmsOf(p).owned;

/** Takings and costs an hour for this holding. */
export function rates(h: Pick<FirmHolding, 'id' | 'staff'>): { takings: number; costs: number; till: number } {
  const d = FIRMS[h.id];
  const s = STAFF[h.staff];
  const takings = d.takings * s.takings;
  return { takings, costs: d.rent + d.wages * s.wages, till: Math.round((takings * TILL_MINUTES) / 60) };
}

/** The chance a minute the till's robbed (only once there's real money in it). */
export function robChance(h: FirmHolding): number {
  if (h.till < 400) return 0;
  return (ROUGH_DISTRICTS.has(FIRMS[h.id].district) ? 0.004 : 0.0015) * (h.cctv ? 0.5 : 1);
}

export interface FirmNews {
  id: FirmId;
  kind: 'robbed' | 'full' | 'arrears' | 'lost';
  amount: number;
}

/** Bring every business up to now: takings into the till, costs out of the bank, the odd robbery. */
export function settleFirms(p: Progress, rng: () => number = Math.random): FirmNews[] {
  const s = p.save;
  const now = s.playTime;
  const news: FirmNews[] = [];
  const f = firmsOf(p);
  for (const h of [...f.owned]) {
    const r = rates(h);
    const wasFull = h.till >= r.till;
    // A minute at a time (a day of play at most), so a robbery can land partway.
    const minutes = Math.min(Math.floor((now - h.at) / 60), 24 * 60);
    if (minutes <= 0) continue;
    h.at += minutes * 60;
    if (now - h.at > 24 * 3600) h.at = now - 59;
    for (let m = 0; m < minutes; m++) {
      h.till = Math.min(r.till, h.till + r.takings / 60);
      h.due += r.costs / 60;
      const c = robChance(h);
      if (c && rng() < c) {
        news.push({ id: h.id, kind: 'robbed', amount: Math.round(h.till) });
        h.till = 0;
      }
    }
    h.till = Math.round(h.till * 100) / 100;
    // Costs from the bank, in whole pounds; what it can't cover goes on the arrears.
    const owe = Math.floor(h.due);
    h.due -= owe;
    if (owe > 0) {
      const paid = Math.min(owe, Math.max(0, s.cash.bank));
      s.cash.bank -= paid;
      h.spent += paid;
      if (paid) record(s.finance, now, 'business', `${FIRMS[h.id].name}: running costs`, -paid);
      if (owe > paid) {
        const was = h.arrears;
        h.arrears += owe - paid;
        if (!was) news.push({ id: h.id, kind: 'arrears', amount: owe - paid });
      }
    }
    if (h.arrears > r.costs * ARREARS_HOURS) {
      f.owned.splice(f.owned.indexOf(h), 1);
      news.push({ id: h.id, kind: 'lost', amount: Math.round(h.arrears) });
      continue;
    }
    if (!wasFull && h.till >= r.till) news.push({ id: h.id, kind: 'full', amount: Math.round(h.till) });
  }
  return news;
}

export type FirmResult = { ok: true; amount: number } | { ok: false; reason: string };

/** Why you can't buy this one now, or null. */
export function buyRefusal(p: Progress, id: FirmId): string | null {
  const d = FIRMS[id];
  if (!firmsOpen(p)) return 'Nobody’s selling to you yet. Make a name first (beat Sully).';
  if (ownedFirm(p, id)) return 'It’s yours already.';
  if (!p.save.bank) return 'Open a bank account first (CaliStore): the costs go out by direct debit.';
  if (p.here !== d.district) return `Go and see it first: it’s in ${d.district}.`;
  if (p.save.cash.bank < d.price) return `The lease is ${gbp(d.price)}, paid from your bank. You’ve ${gbp(p.save.cash.bank)} in there.`;
  return null;
}

export function buyFirm(p: Progress, id: FirmId): FirmResult {
  const why = buyRefusal(p, id);
  if (why) return { ok: false, reason: why };
  const s = p.save;
  const d = FIRMS[id];
  s.cash.bank -= d.price;
  record(s.finance, s.playTime, 'business', `Bought the lease on ${d.name}`, -d.price);
  // A local business with your name over it: people round here take you more seriously.
  addRep(p, REP.business, d.district);
  firmsOf(p).owned.push({ id, paid: d.price, staff: 1, cctv: false, till: 0, arrears: 0, due: 0, at: s.playTime, taken: 0, spent: 0 });
  return { ok: true, amount: d.price };
}

/** Empty the till into your pocket (arrears first). In person: anywhere in its district. */
export function collectTill(p: Progress, id: FirmId): FirmResult {
  settleFirms(p);
  const h = ownedFirm(p, id);
  if (!h) return { ok: false, reason: 'Not yours.' };
  if (p.here !== FIRMS[id].district) return { ok: false, reason: `You empty the till in person: it’s in ${FIRMS[id].district}.` };
  const cash = Math.floor(h.till);
  if (cash <= 0) return { ok: false, reason: 'Nothing in the till yet.' };
  h.till -= cash;
  const clear = Math.min(h.arrears, cash);
  h.arrears -= clear;
  const s = p.save;
  if (clear) record(s.finance, s.playTime, 'business', `${FIRMS[id].name}: arrears cleared`, -clear);
  h.taken += cash;
  record(s.finance, s.playTime, 'business', `${FIRMS[id].name}: takings`, cash);
  p.addCash(cash - clear);
  return { ok: true, amount: cash - clear };
}

export function setStaff(p: Progress, id: FirmId, staff: 0 | 1 | 2): void {
  settleFirms(p);
  const h = ownedFirm(p, id);
  if (h) h.staff = staff;
}

export function fitCctv(p: Progress, id: FirmId): FirmResult {
  const h = ownedFirm(p, id);
  if (!h) return { ok: false, reason: 'Not yours.' };
  if (h.cctv) return { ok: false, reason: 'It’s got cameras already.' };
  if (p.save.cash.bank < CCTV_PRICE) return { ok: false, reason: `Cameras are ${gbp(CCTV_PRICE)} from your bank.` };
  p.save.cash.bank -= CCTV_PRICE;
  h.cctv = true;
  record(p.save.finance, p.save.playTime, 'business', `${FIRMS[id].name}: CCTV fitted`, -CCTV_PRICE);
  return { ok: true, amount: CCTV_PRICE };
}

/** Sell the lease: a share of what you paid into the bank, and the till's yours to keep if you're there. */
export function sellFirm(p: Progress, id: FirmId): FirmResult {
  settleFirms(p);
  const f = firmsOf(p);
  const h = ownedFirm(p, id);
  if (!h) return { ok: false, reason: 'Not yours.' };
  const s = p.save;
  const back = Math.max(0, Math.round(h.paid * RESALE) - Math.ceil(h.arrears));
  s.cash.bank += back;
  record(s.finance, s.playTime, 'business', `Sold the lease on ${FIRMS[id].name}`, back);
  f.owned.splice(f.owned.indexOf(h), 1);
  return { ok: true, amount: back };
}

export const gbp = (n: number) => `£${Math.round(n).toLocaleString('en-GB')}`;

/** A line for a piece of news. */
export function newsText(n: FirmNews): string {
  const name = FIRMS[n.id].name;
  if (n.kind === 'robbed') return `${name}: robbed! ${gbp(n.amount)} gone from the till.`;
  if (n.kind === 'full') return `${name}: the till’s full. Go and empty it or it stops taking.`;
  if (n.kind === 'arrears') return `${name}: couldn’t cover the costs from your bank. You’re in arrears.`;
  return `${name}: the landlord’s changed the locks over ${gbp(n.amount)} of arrears. The lease is gone.`;
}
