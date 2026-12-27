/**
 * The police on the street, out of World.ts: who's on the way and when, Kerrigan's tip-off, the officers who
 * turn up (the district's own, in turn, each with a name and bent or not, progress/cops.ts), and a bung to the
 * lead officer. What calls them stays where it happens in World (an alarm, a 999 call after a mugging, a wanted
 * face walking in, a plain-clothes punter); World passes `police`, `bungPrice` and `bung` through.
 */
import { BRIBERY_HEAT, BUNG_COOL, bungPrice, copFor, REFUSED_DEALT, REFUSED_TAKEN, type Cop } from '../progress/cops';
import { MANHUNT_ON_SCENE, MANHUNT_REINFORCE, officerMods, scaledOfficer } from '../progress/policeForce';
import { ARCHETYPES, type Archetype, type ArchetypeId } from '../ai/archetypes';
import { SIM_HZ } from '../core/constants';
import type { CharacterAppearance } from '../character/Appearance';
import type { WeaponId } from '../combat/Weapons';
import type { EventBus } from '../core/EventBus';
import type { Simulation } from '../core/Simulation';
import type { Fighter } from '../fighter/Fighter';
import type { Progress } from '../progress/Progress';
import type { LevelDef } from './LevelTypes';
import type { WorldEvents } from './World';

/** What the police need from World. */
export interface PoliceWorld {
  readonly level: LevelDef;
  readonly progress: Progress;
  readonly sim: Simulation;
  readonly player: Fighter;
  readonly events: EventBus<WorldEvents>;
  readonly duel: unknown;
  readonly activeEncounter: unknown;
  /** People walking off the street (bunged officers among them). */
  readonly leaving: { has(f: Fighter): boolean };
  spawnEnemy(id: ArchetypeId, x: number, z: number, weapon?: WeaponId, name?: string, look?: CharacterAppearance, card?: Archetype): Fighter;
  /** Where the i-th of a group comes in. */
  spawnX(i: number): number;
  spawnZ(i: number): number;
  /** Off down the street and gone. */
  walkOff(f: Fighter): void;
}

export class Police {
  /** Police arriving after an alarm: frame they turn up, how many. */
  due: { at: number; count: number } | null = null;
  spawned = false;
  /** The officers who've turned up on this visit. */
  readonly officers: Fighter[] = [];
  /** Each officer's name and whether he's bent (progress/cops.ts). */
  private readonly copOf = new Map<Fighter, Cop>();
  /** Kerrigan's tip-off, waiting for the first frame to be told. */
  tipoff = 0;

  constructor(private readonly w: PoliceWorld) {}

  /** Kerrigan's tip-off, told on the first frame. */
  tellTipoff(): void {
    if (this.tipoff) {
      this.w.events.emit('police:tipoff', { seconds: this.tipoff });
      this.tipoff = 0;
    }
  }

  /**
   * Their time's come: the district's own officers turn up, built against you (progress/policeForce.ts). In a
   * manhunt they don't stop: once fewer than MANHUNT_ON_SCENE are still up, the next lot is a few seconds away.
   */
  update(): void {
    const manhunt = this.w.progress.manhunt;
    if (manhunt && this.spawned && !this.w.player.isKO && !this.due) {
      const up = this.standing().length;
      if (up < MANHUNT_ON_SCENE) this.due = { at: this.w.sim.frame + MANHUNT_REINFORCE * SIM_HZ, count: MANHUNT_ON_SCENE - up };
    }
    if (!this.due || this.w.sim.frame < this.due.at) return;
    // Outside a manhunt they come once a visit.
    if (this.spawned && !manhunt) return;
    const more = this.spawned;
    this.spawned = true;
    const n = this.due.count;
    this.due = null;
    // The district's own officers, in turn: you keep meeting the same faces.
    const district = this.w.level.district;
    const first = this.w.progress.save.trips * 2 + this.officers.length;
    const heat = this.w.progress.save.heat;
    const you = this.w.player.stats;
    const card = scaledOfficer(ARCHETYPES.police, heat, you, manhunt);
    let lead: Cop | null = null;
    for (let i = 0; i < n; i++) {
      const cop = copFor(district, first + i);
      const f = this.w.spawnEnemy('police', this.w.spawnX(i), this.w.spawnZ(i), undefined, cop.name, undefined, card);
      f.tag = 'Police';
      for (const m of officerMods(heat, you, manhunt)) f.stats.addModifier(m);
      f.vitals.health = f.stats.maxHealth;
      this.copOf.set(f, cop);
      this.officers.push(f);
      lead ??= cop;
    }
    // The first lot of a visit stop you for a word; more of them in a manhunt just pile in.
    const talk = !more && !this.w.duel && !this.w.activeEncounter && !this.w.player.isKO;
    this.w.events.emit('police:arrive', { count: n, lead: lead!.name, known: this.w.progress.save.police.known[lead!.name] ?? null, talk, more, manhunt });
  }

  /** Off the list (walking off). */
  remove(f: Fighter): void {
    const i = this.officers.indexOf(f);
    if (i >= 0) this.officers.splice(i, 1);
  }

  /** The officers on the street now, still standing. */
  private standing(): Fighter[] {
    return this.officers.filter((f) => !f.isKO && !this.w.leaving.has(f));
  }

  /** What a bung costs the officers here now. */
  bungPrice(): number {
    return bungPrice(this.w.progress.save.heat, Math.max(1, this.standing().length));
  }

  /**
   * Have a word: offer the lead officer a bung. A bent one takes it, they all walk off and the district cools; a
   * straight one won't have it (bribery on your record, more heat, and they come at you harder). 'broke': you
   * haven't got it on you in cash (nothing happens).
   */
  bung(): 'taken' | 'refused' | 'broke' | 'manhunt' {
    // Every officer in Brack is after you: nobody's taking money now.
    if (this.w.progress.manhunt) return 'manhunt';
    const cops = this.standing();
    const lead = cops[0];
    const cop = lead ? this.copOf.get(lead) : undefined;
    if (!lead || !cop) return 'refused';
    const p = this.w.progress;
    const price = this.bungPrice();
    // A bung is cash in hand.
    if (!p.canAfford(price, 'cash')) return 'broke';
    p.save.police.known[cop.name] = cop.bent ? 'bent' : 'straight';
    if (cop.bent) {
      p.pay(price, 'cash');
      p.setHeat('police', Math.max(0, p.heatIn().police - BUNG_COOL), this.w.level.district);
      for (const f of cops) this.w.walkOff(f);
      this.due = null;
      return 'taken';
    }
    p.logCrime('bribery');
    p.addHeatOf({ police: BRIBERY_HEAT });
    for (const f of cops) {
      f.stats.addModifier({ id: 'bribed_dealt', source: 'bribery', stat: 'damageMult', mul: REFUSED_DEALT });
      f.stats.addModifier({ id: 'bribed_taken', source: 'bribery', stat: 'damageTakenMult', mul: REFUSED_TAKEN });
    }
    return 'refused';
  }
}
