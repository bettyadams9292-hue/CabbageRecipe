import { ROUGH_DISTRICTS } from '../progress/cops';

/**
 * Who's who on the street. Every passer-by is one of these, fixed when they're made:
 * - ordinary: most people, getting on with their day;
 * - decent: says alright, and if you're in a bad way offers you a plaster (once a trip);
 * - rough: mouths off as you pass, and squares up rather than hand anything over;
 * - addict: shuffling, always after a fix. Sees you and comes over, asking for money or gear; you can give
 *   them a few quid, sell them a deal (if you're dealing), or tell them to jog on.
 * How many of each depends on the district: the rough estates have more addicts and hard lads.
 */
export type FolkKind = 'ordinary' | 'decent' | 'rough' | 'addict';

export interface FolkMix {
  decent: number;
  rough: number;
  addict: number;
}

export const MIX_ROUGH: FolkMix = { decent: 0.12, rough: 0.2, addict: 0.14 };
export const MIX_TOWN: FolkMix = { decent: 0.22, rough: 0.08, addict: 0.05 };

export function folkMix(district: string): FolkMix {
  return ROUGH_DISTRICTS.has(district) ? MIX_ROUGH : MIX_TOWN;
}

/** Their kind from a roll in [0, 1). */
export function folkKind(district: string, roll: number): FolkKind {
  const m = folkMix(district);
  if (roll < m.addict) return 'addict';
  if (roll < m.addict + m.rough) return 'rough';
  if (roll < m.addict + m.rough + m.decent) return 'decent';
  return 'ordinary';
}

/** How quickly they walk (their stroll multiplier is drawn in this range). */
export const STROLL: Record<FolkKind, [number, number]> = {
  ordinary: [0.42, 0.72],
  decent: [0.42, 0.68],
  rough: [0.5, 0.75],
  addict: [0.3, 0.42],
};

/** An addict who sees you this close comes over; they ask this often while they follow; give up after this. */
export const ADDICT_NOTICE = 6.5;
export const ADDICT_ASK_EVERY = 5;
export const ADDICT_GIVE_UP = 22;
/** What a few quid buys you: the locals think a little better of you. */
export const ADDICT_GIFTS = [2, 5] as const;
export const GIFT_STREET_HEAT = -2;
/** They'll pay this share of the street price for a deal: they've not got much. */
export const ADDICT_PRICE_SHARE = 0.6;

export const ADDICT_ASKS: readonly string[] = [
  'Spare a couple of quid, mate? For the bus.',
  'Got any gear on you? Anything. I’m rattling here.',
  'Mate. Mate. Just a quid. I’ll pay you back.',
  'You sorting? Go on, I know you are.',
  'I’m not after much. Just enough to get right.',
  'Any change, boss? Haven’t eaten since yesterday.',
];
export const ADDICT_THANKS: readonly string[] = ['You’re a good one. Honest.', 'Bless you, mate. Bless you.', 'Sound. I won’t forget that.', 'Cheers, boss. Cheers.'];
export const ADDICT_SCORED: readonly string[] = ['Oh, you’re a lifesaver.', 'That’s me sorted. Nice one.', 'Knew you were sorting. Ta.'];
export const ADDICT_SPURNED: readonly string[] = ['Alright, alright. No need.', 'Tight. Proper tight.', 'Yeah, well. Your loss, innit.', 'Forget it then.'];
export const ADDICT_GAVE_UP: readonly string[] = ['Forget it then.', 'Fine. I’ll ask someone else.', 'Nobody helps round here.'];

export const ROUGH_LINES: readonly string[] = ['What you looking at?', 'Got a problem, pal?', 'Watch where you’re walking.', 'You lost or something?', 'Keep walking.'];
export const DECENT_LINES: readonly string[] = ['Alright, mate.', 'Morning.', 'You alright?', 'Cold one, isn’t it.'];
export const DECENT_HELP: readonly string[] = ['Christ, you’re in a state. Here, have these.', 'You need patching up. Take these, go on.', 'Here, love. Plasters. Look after yourself.'];

/** A rough lad is likelier to fight than hand anything over; an addict hasn't the fight in them. */
export function resistShift(kind: FolkKind): number {
  return kind === 'rough' ? 0.25 : kind === 'addict' ? -0.2 : kind === 'decent' ? -0.05 : 0;
}

/** What an addict has on them if you mug one: barely anything. */
export const ADDICT_WALLET_MAX = 3;
