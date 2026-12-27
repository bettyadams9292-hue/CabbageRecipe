/**
 * One-on-one fights, out of World.ts: sparring with Mo, his tutorial lessons, a pub regular's challenge before they'll
 * join you, and the Scrap Yard fight club (the crowd round the pit, tonight's opponent, the bell, to the stoppage).
 * The fight on now is still `World.duel` (combat counts its landed and blocked hits); World keeps its public
 * methods (startSpar, startClubFight and the rest) and passes them through to this.
 */
import { DummyBrain } from '../ai/DummyBrain';
import { FighterAI } from '../ai/FighterAI';
import { type LessonMode, TutorialBrain } from '../ai/TutorialBrain';
import { type Archetype, archetypeAppearance, ARCHETYPES } from '../ai/archetypes';
import { type CharacterAppearance, randomAppearance } from '../character/Appearance';
import { type CompanionDef } from '../companions/companions';
import { Rng } from '../core/Rng';
import { SIM_HZ } from '../core/constants';
import { getStyle } from '../data/styles';
import { type Bout, clubTick, foughtTonight, nextBout } from '../fightclub/club';
import { Fighter } from '../fighter/Fighter';
import { hash01 } from '../realty/catalogue';
import { defaultAttributes } from '../stats/Stats';
import { type StationDef } from './LevelTypes';
import { PIT, PIT_CORNERS, PIT_WAIT } from './interiors';
import type { AttackTokens } from '../ai/AttackTokens';
import type { EventBus } from '../core/EventBus';
import type { Simulation } from '../core/Simulation';
import type { Progress } from '../progress/Progress';
import type { Arena } from './Arena';
import type { LevelDef } from './LevelTypes';
import type { Brain, WorldEvents } from './World';

/** The one-on-one fight on now: who, what kind, and its tally. */
export type Duel = { f: Fighter; kind: 'spar' | 'challenge' | 'club'; id: string; landed: number; blocked: number; started: number } | null;

/** What the duels need from World. */
export interface DuelWorld {
  readonly level: LevelDef;
  readonly progress: Progress;
  readonly arena: Arena;
  readonly sim: Simulation;
  readonly tokens: AttackTokens;
  readonly player: Fighter;
  readonly events: EventBus<WorldEvents>;
  readonly activeEncounter: unknown;
  /** Mo, if he's here. */
  readonly sparPartner: Fighter | null;
  /** The people stood at stations (a pub regular you can challenge). */
  readonly npcs: { get(s: StationDef): Fighter | undefined };
  /** Who drives each fighter (World's map). */
  readonly brains: { get(f: Fighter): Brain | undefined; set(f: Fighter, b: Brain): unknown };
  readonly koAt: { delete(f: Fighter): boolean };
  /** The fight on now (World's own, so combat can count its hits). */
  duel: Duel | null;
  enemies: Fighter[];
  /** The next free fighter id. */
  nextId(): number;
  /** Something said over a fighter's head. */
  say(f: Fighter, lines: readonly string[]): void;
  enemyBrain(f: Fighter, a: Archetype): FighterAI;
  /** Your weapon into your pocket; false when there's no room. */
  putAwayWeapon(): boolean;
}

export class Duels {
  constructor(private readonly w: DuelWorld) {}

  /** Mo puts his gloves up. He hits softly and stops before anyone gets hurt. */
  startSpar(): boolean {
    const f = this.w.sparPartner;
    if (!f || this.w.duel || this.w.activeEncounter) return false;
    f.team = 'enemy';
    f.stats.addModifier({ id: 'spar_soft', source: 'spar', stat: 'damageMult', mul: 0.35 });
    this.w.brains.set(f, new FighterAI(f, { ...ARCHETYPES.casual, aggression: 0.35, blockChance: 0.45, comboLength: 2, specialChance: 0, grabChance: 0.05 }, this.w.sim.rng, this.w.tokens, this.w.arena));
    this.w.duel = { f, kind: 'spar', id: 'mo', landed: 0, blocked: 0, started: this.w.sim.frame };
    this.w.events.emit('duel:start', { kind: 'spar', name: f.name });
    return true;
  }

  /**
   * A tutorial lesson with Mo (src/tutorial): sparring, with his choices scripted by TutorialBrain. His hits
   * barely land and he never goes down, so a lesson can't be lost; walk away and it stops like any spar.
   */
  startLesson(mode: LessonMode): boolean {
    const f = this.w.sparPartner;
    if (!f || this.w.activeEncounter) return false;
    if (this.w.duel && this.w.duel.id !== 'lesson') return false;
    if (!this.w.duel) {
      f.team = 'enemy';
      f.stats.addModifier({ id: 'spar_soft', source: 'spar', stat: 'damageMult', mul: 0.02 });
      this.w.duel = { f, kind: 'spar', id: 'lesson', landed: 0, blocked: 0, started: this.w.sim.frame };
      this.w.events.emit('duel:start', { kind: 'spar', name: f.name });
    }
    let brain = this.w.brains.get(f);
    if (!(brain instanceof TutorialBrain)) {
      brain = new TutorialBrain(f);
      this.w.brains.set(f, brain);
    }
    brain.setMode(mode, this.w.sim.frame);
    return true;
  }

  /** Mo, in a lesson or not (the tutorial checks he's there before asking for him). */
  get sparringPartner(): Fighter | null {
    return this.w.sparPartner ?? null;
  }

  /** In a tutorial lesson with Mo now. */
  get inLesson(): boolean {
    return this.w.duel?.id === 'lesson';
  }

  /** A pub regular wants a straightener before they'll join you. */
  startChallenge(station: StationDef, def: CompanionDef): boolean {
    const f = this.w.npcs.get(station);
    if (!f || this.w.duel || this.w.activeEncounter) return false;
    // Up off their seat and out onto the floor first.
    if (f.anchored) {
      f.anchored = false;
      f.activity = null;
      f.pos.z = station.z;
      this.w.arena.clamp(f.pos);
    }
    f.ambientPose = null;
    f.team = 'enemy';
    // A proper scrap: tougher than an ordinary regular.
    f.stats.addModifier({ id: 'challenger', source: 'challenge', flat: 'maxHealth', add: 40 });
    f.vitals.reset();
    const a = { ...ARCHETYPES.grappler, ...def.ai, style: def.style, look: () => ({}) };
    this.w.brains.set(f, new FighterAI(f, a, this.w.sim.rng, this.w.tokens, this.w.arena));
    this.w.duel = { f, kind: 'challenge', id: def.id, landed: 0, blocked: 0, started: this.w.sim.frame };
    this.w.events.emit('duel:start', { kind: 'challenge', name: def.nickname });
    return true;
  }

  /** Stop sparring (walk away or ask). */
  stopDuel(): void {
    if (this.w.duel) this.endDuel(false, true);
  }

  update(): void {
    const d = this.w.duel;
    if (!d) return;
    const p = this.w.player;
    const them = d.f;
    // A lesson can't be lost or won: both of you stay on your feet (only walking away ends it).
    if (d.id === 'lesson') {
      for (const x of [p, them]) if (!x.isKO) x.vitals.health = Math.max(x.vitals.health, x.vitals.maxHealth * 0.6);
      if (Math.abs(p.pos.x - them.pos.x) > 7) this.endDuel(false, true);
      return;
    }
    // The Scrap Yard: to the stoppage. Down and out (or walk out of the pit) loses; put them down to win.
    if (d.kind === 'club') {
      if (them.isKO || them.vitals.health <= 0) this.endDuel(true, false);
      else if (p.isKO || p.vitals.health <= 0) {
        if (this.clubDownAt < 0) this.clubDownAt = this.w.sim.frame;
        // Let the knockdown land before the doctor's in.
        if (this.w.sim.frame - this.clubDownAt > SIM_HZ * 1.5) this.endDuel(false, false);
      } else if (Math.abs(p.pos.x - PIT.x) > PIT.w / 2 + 3) this.endDuel(false, true);
      return;
    }
    const pLow = p.isKO || p.vitals.health <= p.vitals.maxHealth * 0.25;
    const tLow = them.isKO || them.vitals.health <= them.vitals.maxHealth * 0.2;
    // Walked well away: it's over.
    const walked = Math.abs(p.pos.x - them.pos.x) > 7;
    if (tLow) this.endDuel(true, false);
    else if (pLow) this.endDuel(false, false);
    else if (walked) this.endDuel(false, true);
  }

  private endDuel(won: boolean, stopped: boolean): void {
    const d = this.w.duel!;
    const p = this.w.player;
    const f = d.f;
    f.team = 'neutral';
    f.stats.removeModifier('spar_soft');
    const brain = new DummyBrain(f, this.w.sim.rng);
    brain.mode = 'stand';
    this.w.brains.set(f, brain);
    // Nobody leaves hurt: you both get patched up.
    for (const x of [p, f]) {
      if (x.isKO) {
        const pos = { ...x.pos };
        x.respawn();
        x.pos = { x: pos.x, y: 0, z: pos.z };
      }
      x.vitals.health = Math.max(x.vitals.health, Math.round(x.vitals.maxHealth * 0.6));
    }
    this.w.tokens.release(f);
    // The Scrap Yard: their fight's over, they're off out of the pit (and off the fight list).
    if (d.kind === 'club') {
      this.clubDownAt = -1;
      this.w.enemies = this.w.enemies.filter((e) => e !== f);
      this.w.koAt.delete(f);
      this.clubFoe = null;
    }
    const frames = this.w.sim.frame - d.started;
    this.w.duel = null;
    this.w.events.emit('duel:end', { kind: d.kind, id: d.id, won, stopped, landed: d.landed, blocked: d.blocked, seconds: Math.round(frames / SIM_HZ) });
  }

  // ---- the Scrap Yard fight club (fightclub/club.ts) -----------------------------------------

  /** The next opponent, waiting at the side of the pit (not in the fight list till the bell). */
  clubFoe: { f: Fighter; bout: Bout } | null = null;
  private clubDownAt = -1;
  /** The crowd round the pit. */
  private clubCrowd: Fighter[] = [];

  /** The fight's on in the pit now. */
  get clubBout(): boolean {
    return this.w.duel?.kind === 'club';
  }

  /** Into the Scrap Yard: the crowd round the pit, and tonight's opponent if you've a fight to have. */
  setUpClub(): void {
    if (this.w.level.id !== 'fight_club') return;
    const p = this.w.progress;
    const r = new Rng(31 + p.save.trips * 7);
    // The crowd: along the back wall and either end of the pit, never on it.
    const spots = [
      { x: 8.4, z: -1.0 }, { x: 10.0, z: -1.15 }, { x: 11.7, z: -1.0 }, { x: 13.4, z: -1.15 }, { x: 15.1, z: -1.0 }, { x: 16.7, z: -1.1 },
      { x: PIT.x - PIT.w / 2 - 0.9, z: PIT.z + 0.6 }, { x: PIT.x - PIT.w / 2 - 1.1, z: PIT.z + 1.8 }, { x: PIT.x + PIT.w / 2 + 0.9, z: PIT.z + 1.4 },
    ];
    for (const sp of spots) {
      const body = r.next() < 0.25 ? 'female' : 'male';
      const look: CharacterAppearance = { ...randomAppearance(() => r.next(), body), accessories: [] };
      const f = new Fighter({ id: this.w.nextId(), name: '', team: 'neutral', attributes: defaultAttributes(5), style: getStyle('street'), x: sp.x, z: sp.z, appearance: look });
      f.facing = sp.x < PIT.x ? 1 : -1;
      f.background = true;
      this.w.sim.add(f);
      const brain = new DummyBrain(f, this.w.sim.rng);
      brain.mode = 'stand';
      this.w.brains.set(f, brain);
      this.clubCrowd.push(f);
    }
    clubTick(p);
    const bout = nextBout(p);
    if (!bout || foughtTonight(p)) return;
    const who = bout.who;
    const rr = new Rng(Math.floor(hash01(`club:${who.id}`) * 1e6) + 5);
    const a = ARCHETYPES[who.arch];
    const look: CharacterAppearance = { ...archetypeAppearance(a, Math.floor(rr.next() * 1e6)), body: who.body, accessories: ['wraps'] };
    if (who.body === 'female') Object.assign(look, randomAppearance(() => rr.next(), 'female'), { top: 'vest', bottoms: 'shorts', accessories: ['wraps'] });
    const f = new Fighter({
      id: this.w.nextId(),
      name: who.name,
      team: 'neutral',
      attributes: { strength: who.attr, speed: who.attr, endurance: who.attr, agility: who.attr, defence: who.attr, technique: who.attr },
      level: Math.max(1, who.attr - 5),
      style: getStyle(who.style),
      x: PIT_WAIT.x,
      z: PIT_WAIT.z,
      appearance: look,
      weapon: null,
    });
    f.tag = bout.kind === 'defence' ? 'Wants your belt' : bout.kind === 'title' ? (bout.rematch ? 'Has your belt' : 'Champion') : `“${who.nick}”`;
    f.facing = -1;
    this.w.sim.add(f);
    const brain = new DummyBrain(f, this.w.sim.rng);
    brain.mode = 'stand';
    this.w.brains.set(f, brain);
    this.clubFoe = { f, bout };
  }

  /**
   * The bell: you and them to your corners, and it's on. No weapons in the pit (yours goes in your pocket), no
   * crew (they watch). The buy-in's already paid (club.ts enterBout).
   */
  startClubFight(): { ok: boolean; reason?: string } {
    const c = this.clubFoe;
    if (!c || this.w.duel || this.w.activeEncounter) return { ok: false, reason: 'Nobody to fight' };
    if (this.w.player.weapon && !this.w.putAwayWeapon()) return { ok: false, reason: 'No weapons in the pit, and your pockets are full' };
    const { f, bout } = c;
    const who = bout.who;
    const p = this.w.player;
    p.pos = { x: PIT_CORNERS.you.x, y: 0, z: PIT_CORNERS.you.z };
    p.facing = 1;
    p.vitals.reset();
    f.pos = { x: PIT_CORNERS.them.x, y: 0, z: PIT_CORNERS.them.z };
    f.facing = -1;
    f.team = 'enemy';
    f.stats.addModifier({ id: 'club_health', source: 'club', flat: 'maxHealth', add: who.health });
    f.vitals.reset();
    const base = ARCHETYPES[who.arch];
    const a: Archetype = {
      ...base,
      style: who.style,
      weapon: undefined,
      cashDrop: 0,
      xp: 0,
      reactionFrames: Math.max(6, base.reactionFrames - Math.max(0, who.attr - 9)),
      blockChance: Math.min(0.6, base.blockChance + (who.attr - 9) * 0.02),
      aggression: Math.min(0.85, base.aggression + 0.1),
      // Champions and challengers fight like bosses: their whole bag of tricks.
      comboLength: Math.min(5, base.comboLength + (bout.kind === 'ladder' ? 0 : 1)),
    };
    this.w.enemies.push(f);
    this.w.brains.set(f, this.w.enemyBrain(f, a));
    this.w.duel = { f, kind: 'club', id: bout.kind === 'ladder' ? `ladder:${bout.rank}` : bout.kind, landed: 0, blocked: 0, started: this.w.sim.frame };
    this.clubDownAt = -1;
    this.w.say(f, [who.line]);
    this.w.events.emit('duel:start', { kind: 'club', name: who.name });
    return { ok: true };
  }
}
