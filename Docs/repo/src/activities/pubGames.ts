/**
 * Pub games (Living World, Stage D): darts and pool against a regular for a stake, at Weatherspoons. Skill games:
 * you stop a moving marker, and where it stops decides the throw or the shot. The regulars are better the more is on
 * it. The fruit machine is the casino's slots (property/casino.ts), so it pays back under 100% like every machine.
 *
 * Pure: the rules and the regulars. The screens are in ui/pubGamesUI.ts.
 */
import type { Progress } from '../progress/Progress';
import { clockOf, dayOf } from '../world/clock';

export type Rng = () => number;

export interface Regular {
  name: string;
  stake: number;
  /** 0–1: how steady their hand is. */
  skill: number;
}

/** Who'll play you, and for what. */
export const REGULARS: readonly Regular[] = [
  { name: 'Old Pete', stake: 5, skill: 0.45 },
  { name: 'Shaun', stake: 10, skill: 0.6 },
  { name: 'Big Deb', stake: 20, skill: 0.75 },
];

/** Each regular plays you once a day: after that they've had enough of you (and you can't farm them). */
export function playedToday(p: Progress, r: Regular): boolean {
  return p.save.events.played?.[r.name] === dayOf(clockOf(p));
}

/** Put your stake down (cash on you): they'll not play you again today. */
export function stakeUp(p: Progress, r: Regular): boolean {
  if (playedToday(p, r) || !p.pay(r.stake, 'cash')) return false;
  (p.save.events.played ??= {})[r.name] = dayOf(clockOf(p));
  return true;
}

/** Won: your stake back and theirs. */
export function payOut(p: Progress, r: Regular): number {
  p.addCash(r.stake * 2);
  return r.stake * 2;
}

// ---- darts ------------------------------------------------------------------------------------------------------

/** Darts: three visits of three darts each, the highest total wins (a draw goes to a dart at the bull). */
export const DART_VISITS = 3;
export const DARTS_A_VISIT = 3;

/** A dart's score from where the marker stopped (0 dead centre, 1 the edge of the board). */
export function dartScore(off: number): { score: number; label: string } {
  const a = Math.abs(off);
  if (a < 0.05) return { score: 50, label: 'Bullseye!' };
  if (a < 0.1) return { score: 25, label: 'Outer bull' };
  if (a < 0.2) return { score: 60, label: 'Treble 20!' };
  if (a < 0.42) return { score: 20, label: '20' };
  if (a < 0.62) return { score: off < 0 ? 5 : 1, label: off < 0 ? '5' : '1' };
  if (a < 0.72) return { score: off < 0 ? 10 : 2, label: off < 0 ? 'Double 5' : 'Double 1' };
  return { score: 0, label: 'Off the board' };
}

/** A regular's dart: spread by how steady they are. */
export function regularDart(r: Regular, rng: Rng): number {
  // Sum of two rolls: a soft bell round the middle.
  const spread = 0.85 * (1 - r.skill);
  return (rng() + rng() - 1) * spread * 1.6;
}

// ---- pool -------------------------------------------------------------------------------------------------------

/** Pool: seven of your colour then the black, eight pots in all. You shoot till you miss; then it's their turn. */
export const POTS_TO_WIN = 8;

/** Does the shot go in? The green band in the middle of the power bar; the black needs it closer. */
export function potted(off: number, onBlack: boolean): boolean {
  return Math.abs(off) < (onBlack ? 0.12 : 0.2);
}

/** A regular's visit to the table: how many they pot before they miss (never past the black). */
export function regularVisit(r: Regular, have: number, rng: Rng): number {
  let n = 0;
  while (have + n < POTS_TO_WIN && rng() < 0.25 + r.skill * 0.5) n++;
  return n;
}
