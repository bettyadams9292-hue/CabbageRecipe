/**
 * Street trouble scales with how far you've got (docs: CLAUDE.md, Encounter scaling).
 *
 * The story's main fights are tuned one by one (world/fightTuning.ts) and are left alone. Everything else, the
 * optional fights that wait on a street every visit, the side streets' fights, scraps and being jumped on the way
 * somewhere, follows your stage: the number of bosses you've put down.
 *
 * - How often: an optional fight with no chance of its own is on `OPTIONAL_CHANCE[stage]` of visits (a quarter at
 *   the start, every visit once you're well in). Jumped-on-the-way odds are scaled by `AMBUSH_SCALE[stage]`.
 * - How hard: lads above `levelCap(stage)` step down to a lighter kind (`LIGHTER`), and a wave has at most
 *   `waveCap(stage)` of them, so the first streets are a lad or two you can handle, not a knifeman and his mate.
 * - Money: rarer fights pay more when they do happen (`payScale`), so what a visit is worth on average is the same
 *   as before; scaling the trouble down never costs you money or XP.
 */
import type { ArchetypeId } from '../ai/archetypes';
import { ARCHETYPES } from '../ai/archetypes';
import { BOSSES } from '../ai/bosses';
import type { Progress } from '../progress/Progress';
import type { WaveDef } from './LevelTypes';

type EnemySpec = WaveDef['enemies'][number];

/** Optional fights on this share of visits, by stage (0 bosses down, 1, 2, …); the last applies from there on. */
export const OPTIONAL_CHANCE = [0.25, 0.4, 0.55, 0.7, 0.85, 1] as const;
/** Jumped on the way somewhere, scrap and the like: the base odds times this, by stage. */
export const AMBUSH_SCALE = [0.35, 0.55, 0.75, 0.9, 1] as const;
/** The toughest kind of lad (archetype level) street trouble sends at you, by stage. */
export const LEVEL_CAP = [2, 3, 4, 5, 6] as const;
/** At most this many in a wave of street trouble, by stage (from stage 2 on, as designed). */
export const WAVE_CAP = [2, 2, 3] as const;

const at = <T>(xs: readonly T[], i: number): T => xs[Math.max(0, Math.min(xs.length - 1, i))];

/** One step lighter for each kind of lad (the same sort of trouble, less of it). */
export const LIGHTER: Partial<Record<ArchetypeId, ArchetypeId>> = {
  knifeman: 'tooled', hooded: 'hothead', runner: 'hothead', brawler: 'thug', bruiser: 'brawler', defender: 'thug',
  kickboxer: 'hothead', grappler: 'brawler', boxer: 'hothead', docker: 'brawler', casual: 'brawler', security: 'thug',
  bouncer: 'bruiser', gang_enforcer: 'bruiser', elite: 'bruiser', rival: 'elite', hothead: 'thug', tooled: 'thug',
};

/** Your stage: how many bosses you've put down. */
export function storyStage(p: Progress): number {
  let n = 0;
  for (const b of Object.values(BOSSES)) if (p.has(b.flag)) n++;
  return n;
}

export const optionalChance = (stage: number): number => at(OPTIONAL_CHANCE, stage);
export const ambushScale = (stage: number): number => at(AMBUSH_SCALE, stage);
export const levelCap = (stage: number): number => at(LEVEL_CAP, stage);
export const waveCap = (stage: number): number => (stage >= WAVE_CAP.length ? Infinity : WAVE_CAP[stage]);

/** The kind of lad street trouble sends at this stage: stepped down until it's within the cap. */
export function scaledArchetype(id: ArchetypeId, stage: number): ArchetypeId {
  let a = id;
  for (let i = 0; i < 4 && ARCHETYPES[a].level > levelCap(stage); i++) a = LIGHTER[a] ?? a;
  return a;
}

/** A wave of street trouble at this stage: lighter lads, no more than the cap. A knife steps down with its man. */
export function scaledWave(enemies: readonly EnemySpec[], stage: number): EnemySpec[] {
  return enemies.slice(0, waveCap(stage)).map((e) => {
    const a = scaledArchetype(e.archetype, stage);
    return a === e.archetype ? e : { ...e, archetype: a, weapon: a === 'thug' ? undefined : e.weapon };
  });
}

/**
 * How much more a scaled optional fight pays when it happens, so a visit's worth is the same on average:
 * 1 / chance. Only fights scaled here (no chance of their own) get it.
 */
export function payScale(stage: number): number {
  return 1 / optionalChance(stage);
}
