/**
 * Rumours (Living World, Stage E): once people round a district know your name (progress/reputation.ts) they tell
 * you things. Each time your standing there passes a step in `RUMOUR_AT`, a local tips you off about something
 * stashed in that district you haven't found yet: the street, and the spot in their words. Rumours land in the
 * phone's Messages and show on the map until you find what they're about. Exploring still finds them anyway.
 */
import type { Progress } from '../progress/Progress';
import { defaultRumours, repIn, RUMOUR_AT, type RumoursSave } from '../progress/reputation';
export { RUMOUR_AT };
import { LEVELS } from './levels';
import type { AreaId } from '../progress/Progress';

export interface Stash {
  key: string;
  area: AreaId;
  id: string;
  x: number;
  label: string;
  district: string;
  street: string;
}

let all: Stash[] | null = null;
/** Every stash in the town (secret pickups), street by street. */
export function stashes(): Stash[] {
  if (all) return all;
  all = [];
  for (const [area, l] of Object.entries(LEVELS)) {
    for (const p of l.pickups) {
      if (p.kind !== 'secret') continue;
      all.push({ key: `${area}:${p.id}`, area: area as AreaId, id: p.id, x: p.x, label: p.label ?? 'Something stashed', district: l.district, street: l.name });
    }
  }
  return all;
}

export const stashOf = (key: string): Stash | undefined => stashes().find((s) => s.key === key);
/** Found it already (World marks a stash found as `pickup:<area>:<id>`). */
export const found = (p: Progress, s: Stash): boolean => p.has(`pickup:${s.area}:${s.id}`);

const rumoursOf = (p: Progress): RumoursSave => (p.save.rumours ??= defaultRumours());

/** What you've been told and not found yet. */
export function openRumours(p: Progress): Stash[] {
  return rumoursOf(p).heard.map(stashOf).filter((s): s is Stash => !!s && !found(p, s));
}

/** Any rumours your standing in this district has earned: each a stash you hadn't found or heard of. */
export function newRumours(p: Progress, district = p.here): Stash[] {
  if (!district) return [];
  const r = rumoursOf(p);
  const rep = repIn(p, district);
  const out: Stash[] = [];
  let given = r.told[district] ?? 0;
  while (given < RUMOUR_AT.length && rep >= RUMOUR_AT[given]) {
    given++;
    const s = stashes().find((x) => x.district === district && !found(p, x) && !r.heard.includes(x.key));
    if (!s) continue;
    r.heard.push(s.key);
    out.push(s);
  }
  r.told[district] = given;
  return out;
}

/** What the local says. */
export function rumourText(s: Stash): string {
  return `Word on the street: something’s stashed on ${s.street}. “${s.label}”, they reckon.`;
}
