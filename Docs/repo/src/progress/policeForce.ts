/**
 * How hard the police come at you (Leeko, 13 Dec 2026: "there's never a point you can overpower them").
 *
 * - Officers are built against you, not a fixed card: each attribute a step or more above yours, a level at least
 *   yours, quicker to react and better at blocking the hotter you are (`scaledOfficer`), and whatever your gear and
 *   buffs add to your hitting and your toughness is matched on top (`officerMods`). However strong you get, they're
 *   a step stronger, and the hotter you are, the bigger the step.
 * - More of them the hotter you are (`officerCount`).
 * - At full police heat anywhere (MANHUNT_HEAT) it's a manhunt (`save.police.manhunt`): wherever you go, the street,
 *   a shop, a pub, your own house, they turn up within seconds (MANHUNT_ARRIVE), and while you're still standing
 *   more keep coming (MANHUNT_ON_SCENE at a time, a fresh lot every MANHUNT_REINFORCE once fewer are up). No bungs,
 *   no cabs, no trains, no driving off, no waiting it out, and the heat doesn't cool. It ends one way: you're caught
 *   (booked in, world/custody.ts `book`), and the heat everywhere drops back to AFTER_MANHUNT.
 */
import type { Archetype } from '../ai/archetypes';
import { ATTRIBUTE_NAMES, ATTRIBUTE_CAP, type Modifier, type Stats } from '../stats/Stats';

/** Police heat (anywhere) that starts a manhunt. */
export const MANHUNT_HEAT = 100;
/** Officers on you at once in a manhunt. */
export const MANHUNT_ON_SCENE = 4;
/** Seconds after you arrive anywhere in a manhunt before they're on you. */
export const MANHUNT_ARRIVE = 3;
/** Seconds before the next lot once fewer than MANHUNT_ON_SCENE are still up. */
export const MANHUNT_REINFORCE = 4;
/** Police heat everywhere is no higher than this once you've been caught. */
export const AFTER_MANHUNT = 60;

/** How far above you they are: 0 when you're barely known, 3 when you're red hot, 4 in a manhunt. */
export function heatStep(heat: number, manhunt: boolean): number {
  return manhunt ? 4 : Math.max(0, Math.min(3, Math.floor(heat / 25)));
}

/** How many come. */
export function officerCount(heat: number, manhunt: boolean): number {
  return manhunt ? MANHUNT_ON_SCENE : heat >= 75 ? 3 : 2;
}

/** An officer built against you: never weaker than the card, always a step or more above you. */
export function scaledOfficer(base: Archetype, heat: number, you: Stats, manhunt: boolean): Archetype {
  const step = heatStep(heat, manhunt);
  const attributes = { ...base.attributes };
  for (const a of ATTRIBUTE_NAMES) attributes[a] = Math.min(ATTRIBUTE_CAP, Math.max(base.attributes[a], Math.ceil(you.attr(a)) + 1 + step));
  return {
    ...base,
    attributes,
    level: Math.max(base.level, you.level + step),
    reactionFrames: Math.max(6, base.reactionFrames - step * 2),
    blockChance: Math.min(0.65, base.blockChance + step * 0.05),
    parryChance: Math.min(0.3, base.parryChance + step * 0.04),
    aggression: Math.min(0.8, base.aggression + step * 0.05),
    grabChance: Math.min(0.55, base.grabChance + step * 0.04),
    comboLength: Math.min(4, base.comboLength + (step >= 2 ? 1 : 0)),
  };
}

/**
 * On top of the attributes: whatever your gear, buffs and upgrades add to your hitting and your toughness, they
 * have too (at the attribute cap that's all that's left to match), plus a little more each step.
 */
export function officerMods(heat: number, you: Stats, manhunt: boolean): Modifier[] {
  const step = heatStep(heat, manhunt);
  const yourHit = Math.max(1, you.derived('damageMult'));
  const yourShrug = Math.max(1, 1 / Math.max(0.05, you.derived('damageTakenMult')));
  return [
    { id: 'force_dealt', source: 'force', stat: 'damageMult', mul: yourShrug * (1 + step * 0.06) },
    { id: 'force_taken', source: 'force', stat: 'damageTakenMult', mul: 1 / (yourHit * (1 + step * 0.06)) },
  ];
}

/** What a manhunt stops you doing: getting away in a cab, a car or a train, or waiting or sleeping it out. */
export function manhuntRefusal(manhunt: boolean, what: 'ride' | 'rest'): string | null {
  if (!manhunt) return null;
  return what === 'ride'
    ? 'Every officer in Brack is looking for you. No cab, car or train will get you away: they’ll have you wherever you go.'
    : 'Not with every officer in Brack after you. They’ll be through the door before you shut your eyes.';
}
