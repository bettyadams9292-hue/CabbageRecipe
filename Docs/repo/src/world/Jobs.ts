/**
 * Jobs on the street, out of World.ts (the jobs themselves are src/jobs): putting the people at the far end of
 * the job you're on where they're meant to be, the passer-by with a one-off job, the badges over heads, talking
 * to them, their squaring up, and what happens to them moving the job on. World keeps its public names
 * (jobFolk, jobGiver, setUpJob, jobMarks, giverTook) and passes them through to this.
 */
import { type ArchetypeId, ARCHETYPES, GRUNT_NAMES } from '../ai/archetypes';
import { type CharacterAppearance, randomAppearance } from '../character/Appearance';
import { Rng } from '../core/Rng';
import { getStyle } from '../data/styles';
import { Fighter } from '../fighter/Fighter';
import { ITEMS } from '../items/items';
import { checkJob, completeJob, jobStep, spotIn, STREET_CHANCE, streetJob, TARGET_ARCH } from '../jobs/jobs';
import { hash01 } from '../realty/catalogue';
import { defaultAttributes } from '../stats/Stats';
import { onStrip } from './strip';
import type { FighterAI } from '../ai/FighterAI';
import type { Archetype } from '../ai/archetypes';
import type { CivilianBrain } from './civilians';
import type { EventBus } from '../core/EventBus';
import type { Simulation } from '../core/Simulation';
import type { ItemStack } from '../items/Inventory';
import type { WeaponId } from '../combat/Weapons';
import type { Progress } from '../progress/Progress';
import type { LevelDef } from './LevelTypes';
import type { Dealing } from './Dealing';
import type { Brain, GroundItem, Interactable, WorldEvents } from './World';

/** What jobs need from World. */
export interface JobsWorld {
  readonly level: LevelDef;
  readonly progress: Progress;
  readonly sim: Simulation;
  readonly player: Fighter;
  readonly events: EventBus<WorldEvents>;
  readonly civilians: readonly { f: Fighter; brain: CivilianBrain }[];
  readonly enemies: Fighter[];
  readonly brains: { set(f: Fighter, b: Brain): unknown };
  readonly archetypeOf: { set(f: Fighter, a: string): unknown };
  /** People walking off the street (not to be talked to or badged). */
  readonly leaving: { has(f: Fighter): boolean };
  readonly inFight: boolean;
  /** The rival dealer on this street (a badge and someone to talk to). */
  readonly rival: Dealing['rival'];
  /** Punters about, for their badges. */
  punters(): Fighter[];
  nextId(): number;
  say(f: Fighter, lines: readonly string[]): void;
  standSpot(x: number, i: number): { x: number; z: number };
  standStill(f: Fighter): void;
  spawnEnemy(id: ArchetypeId, x: number, z: number, weapon?: WeaponId, name?: string, look?: CharacterAppearance): Fighter;
  enemyBrain(f: Fighter, a: Archetype): FighterAI;
  dropOnGround(stack: ItemStack, x: number, z: number): GroundItem;
  /** Off down the street and gone. */
  walkOff(f: Fighter): void;
}

export class Jobs {
  constructor(private readonly w: JobsWorld) {}

  /** Who's at the far end of the job you're on, here: the one you're after and their mates. */
  readonly jobFolk: { f: Fighter; role: 'target' | 'mate'; arch: ArchetypeId; hostile: boolean }[] = [];
  /** Someone on the street with a job for you (and whether they've said hello yet). */
  jobGiver: { f: Fighter; said: boolean } | null = null;
  private jobDone = false;
  private jobCheckAt = 0;

  /** The job you're on is here and not done: put them where they're meant to be. */
  setUpJob(): void {
    const j = this.w.progress.save.jobs.active;
    if (!j || j.stage !== 'go' || j.area !== this.w.level.id || this.jobFolk.length) return;
    this.jobDone = false;
    const rng = new Rng(j.seed);
    const pick = <T,>(l: readonly T[]) => l[Math.floor(rng.next() * l.length) % l.length];
    const fighter = j.kind === 'sort' || j.kind === 'recover';
    const arch: ArchetypeId = fighter ? pick(TARGET_ARCH.sort) : j.kind === 'deliver' ? 'casual' : 'thug';
    const spot = this.w.standSpot(j.x, 0);
    const look = j.body === 'female' || !fighter ? { ...randomAppearance(() => rng.next(), j.body), accessories: [] } : undefined;
    const t = this.w.spawnEnemy(arch, spot.x, spot.z, undefined, j.target, look);
    t.tag = j.kind === 'deliver' ? 'Waiting for a parcel' : j.kind === 'deal' ? 'Buyer' : j.kind === 'debt' ? `Owes £${j.owed}` : 'Your target';
    this.w.standStill(t);
    t.facing = t.pos.x > this.w.player.pos.x ? -1 : 1;
    this.jobFolk.push({ f: t, role: 'target', arch, hostile: false });
    if (j.kind === 'deliver') return;
    for (let i = 0; i < j.mates; i++) {
      const a = pick(TARGET_ARCH.mate);
      const sp = this.w.standSpot(j.x, i + 1);
      const m = this.w.spawnEnemy(a, sp.x, sp.z);
      this.w.standStill(m);
      m.facing = t.facing;
      this.jobFolk.push({ f: m, role: 'mate', arch: a, hostile: false });
    }
  }

  /** On a street (not inside, not home), sometimes: someone with a job, stood against the wall, waving you over. */
  setUpStreetGiver(): void {
    const id = this.w.level.id;
    const p = this.w.progress;
    if (!onStrip(id) || this.w.level.deep || p.save.jobs.active || p.has(`streetjob:${id}:${p.save.trips}`)) return;
    // Not while you're still learning the ropes.
    if (!p.save.tutorial.essentialDone) return;
    if (hash01(`streetgiver:${id}:${p.save.trips}`) >= STREET_CHANCE) return;
    const r = new Rng(Math.floor(hash01(`giverlook:${id}:${p.save.trips}`) * 1e6) + 3);
    const body = r.next() < 0.4 ? 'female' : 'male';
    const names = body === 'female' ? GRUNT_NAMES.female : GRUNT_NAMES.male;
    const name = names[Math.floor(r.next() * names.length) % names.length];
    const spot = this.w.standSpot(spotIn(id, () => r.next()), 0);
    const look: CharacterAppearance = { ...randomAppearance(() => r.next(), body), accessories: [] };
    const f = new Fighter({ id: this.w.nextId(), name, team: 'neutral', attributes: defaultAttributes(5), style: getStyle('street'), x: spot.x, z: spot.z, appearance: look });
    f.tag = 'Needs a hand';
    f.facing = f.pos.x > this.w.player.pos.x ? -1 : 1;
    this.w.sim.add(f);
    this.w.standStill(f);
    this.jobGiver = { f, said: false };
  }

  /** Who to put a badge over: someone with a job, and who you're after (till they're down or it's done). */
  jobMarks(): { f: Fighter; kind: 'giver' | 'target' | 'punter' | 'dealer' }[] {
    const out: { f: Fighter; kind: 'giver' | 'target' | 'punter' | 'dealer' }[] = this.w.punters().map((f) => ({ f, kind: 'punter' as const }));
    const r = this.w.rival;
    if (r && !r.f.isKO && !this.w.leaving.has(r.f)) out.push({ f: r.f, kind: 'dealer' });
    const g = this.jobGiver;
    if (g && !this.w.leaving.has(g.f) && !g.f.isKO) out.push({ f: g.f, kind: 'giver' });
    const t = this.jobFolk.find((x) => x.role === 'target');
    if (t && !this.jobDone && !t.f.isKO && !this.w.leaving.has(t.f) && this.w.progress.save.jobs.active) out.push({ f: t.f, kind: 'target' });
    return out;
  }

  /** The people in a job you can talk to right now. */
  jobOptions(): Interactable[] {
    const out: Interactable[] = [];
    const r = this.w.rival;
    if (r && !r.hostile && !r.f.isKO && r.f.team === 'neutral' && !this.w.leaving.has(r.f) && !this.w.inFight) out.push({ kind: 'dealer', x: r.f.pos.x, z: r.f.pos.z, label: `Talk to ${r.f.name}: deals on this corner`, f: r.f });
    const g = this.jobGiver;
    if (g && !g.f.isKO && g.f.team === 'neutral' && !this.w.leaving.has(g.f)) out.push({ kind: 'job', x: g.f.pos.x, z: g.f.pos.z, label: `Talk to ${g.f.name}: needs a hand`, f: g.f, role: 'giver' });
    const j = this.w.progress.save.jobs.active;
    const t = this.jobFolk.find((x) => x.role === 'target');
    if (j && t && !t.hostile && !t.f.isKO && !this.jobDone && !this.w.leaving.has(t.f)) {
      const label = j.kind === 'debt' ? `Lean on ${j.target}: owes £${j.owed}` : j.kind === 'deliver' ? `Hand ${j.target} the parcel` : j.kind === 'deal' ? `Sell ${j.target} the package: £${j.cash}` : null;
      if (label) out.push({ kind: 'job', x: t.f.pos.x, z: t.f.pos.z, label, f: t.f, role: 'target' });
    }
    return out;
  }

  /** They've had enough talking: everyone at the far end of the job squares up. */
  private jobSquareUp(): void {
    for (const x of this.jobFolk) {
      if (x.hostile || x.f.isKO) continue;
      x.hostile = true;
      x.f.team = 'enemy';
      this.w.brains.set(x.f, this.w.enemyBrain(x.f, { ...ARCHETYPES[x.arch] }));
      this.w.archetypeOf.set(x.f, x.arch);
      this.w.enemies.push(x.f);
      if (x.role === 'target') x.f.tag = 'Your target';
    }
    for (const c of this.w.civilians) c.brain.react(this.w.player.pos.x, this.w.sim.frame);
  }

  talkJob(f: Fighter, role: 'giver' | 'target'): void {
    const p = this.w.progress;
    if (role === 'giver') {
      this.w.events.emit('job:offer', { job: streetJob(p, this.w.level.id, f.name), name: f.name });
      return;
    }
    const j = p.save.jobs.active;
    if (!j || this.jobDone) return;
    f.facing = this.w.player.pos.x < f.pos.x ? -1 : 1;
    if (j.kind === 'deliver') {
      this.w.say(f, ['About time. Here, for your trouble.', 'Lovely. Nobody followed you?', 'Cheers. Now forget my face.']);
      this.finishJob();
      this.w.walkOff(f);
      return;
    }
    if (j.kind === 'debt') {
      if (j.fights) {
        this.w.say(f, ['I’m not paying a penny. Lads!', 'You and whose army?', 'Tell Bev she can whistle for it.', 'Get him!']);
        this.jobSquareUp();
        return;
      }
      this.w.say(f, ['Alright, alright! Here, it’s all there.', 'I was going to pay, honest! Take it.', 'Don’t hurt me. Here.']);
      this.collected();
      this.w.walkOff(f);
      return;
    }
    if (j.kind === 'deal') {
      if (j.fights) {
        this.w.say(f, ['Tell you what: I’ll have it for free.', 'Nice. Now hand it over, and you walk away.', 'Lads, he’s on his own.']);
        this.jobSquareUp();
        return;
      }
      this.w.say(f, ['Sound. Pleasure doing business.', 'Cash is all there. Count it if you like.', 'Same again next week, yeah?']);
      this.finishJob();
      this.w.walkOff(f);
    }
  }

  /** The debt's in your hand: back to whoever's owed it (or paid now, for a street job). */
  private collected(): void {
    const j = this.w.progress.save.jobs.active;
    if (!j) return;
    this.jobDone = true;
    if (jobStep(this.w.progress) === 'back') this.w.events.emit('job:step', { job: j, text: `Got the £${j.owed}. Take it back to ${j.giver.split(' ')[0]}.` });
    else this.finishJob();
  }

  /** Paid where it happened. Anything you've no room for is left at your feet. */
  private finishJob(): void {
    const p = this.w.progress;
    const j = p.save.jobs.active;
    if (!j) return;
    this.jobDone = true;
    const paid = completeJob(p);
    if (!paid) return;
    for (const o of paid.over) this.w.dropOnGround(p.newStack(o.id, o.qty), this.w.player.pos.x, this.w.player.pos.z + 0.2);
    if (paid.levels > 0) {
      this.w.player.stats.level = p.save.level;
      this.w.events.emit('level:up', { level: p.save.level });
    }
    this.w.events.emit('job:done', { paid, text: `${paid.title}: done. £${paid.cash} and ${paid.xp} XP${paid.items.length ? `, plus ${paid.items.map((id) => ITEMS[id]?.name ?? id).join(', ')}` : ''}.` });
  }

  /** A street job taken: they're off, and they won't be back on this trip. */
  giverTook(): void {
    const g = this.jobGiver;
    this.w.progress.set(`streetjob:${this.w.level.id}:${this.w.progress.save.trips}`);
    if (g) {
      this.w.say(g.f, ['Cheers. I owe you one.', 'Nice one. Don’t let me down.', 'Brilliant. I’ll be waiting.']);
      this.w.walkOff(g.f);
    }
    this.jobGiver = null;
    this.setUpJob();
  }

  /** Every frame: the job's people react to you, and what happens to them moves the job on. */
  update(): void {
    const p = this.w.player;
    const g = this.jobGiver;
    if (g && !g.said && !this.w.inFight && Math.abs(g.f.pos.x - p.pos.x) < 6) {
      g.said = true;
      g.f.facing = p.pos.x < g.f.pos.x ? -1 : 1;
      this.w.say(g.f, ['Oi! You look like you can handle yourself.', 'Here, mate. Got a minute? I’ll pay.', 'Excuse me! You look like you could help me out.']);
    }
    const frame = this.w.sim.frame;
    if (frame >= this.jobCheckAt) {
      this.jobCheckAt = frame + 30;
      const before = this.w.progress.save.jobs.active;
      const stage = before?.stage;
      const failed = checkJob(this.w.progress);
      if (failed) this.w.events.emit('job:failed', { text: failed });
      const j = this.w.progress.save.jobs.active;
      // Picked up what you came for: back you go (or paid, for a street job).
      if (j && stage === 'go' && j.stage === 'back') this.w.events.emit('job:step', { job: j, text: `Got the ${ITEMS[j.item!]?.name.toLowerCase()}. Take it back to ${j.giver.split(' ')[0]}.` });
      if (j && j.kind === 'recover' && j.from === 'street' && p && this.w.progress.save.inventory.some((x) => x.id === j.item)) this.finishJob();
    }
    const j = this.w.progress.save.jobs.active;
    if (!j || !this.jobFolk.length || this.jobDone) return;
    const t = this.jobFolk.find((x) => x.role === 'target');
    if (!t) return;
    // Sorting someone out, or taking something off them: they see you coming.
    if ((j.kind === 'sort' || j.kind === 'recover') && !t.hostile && !p.isKO && Math.abs(t.f.pos.x - p.pos.x) < 5.5 && Math.abs(t.f.pos.z - p.pos.z) < 3) {
      this.w.say(t.f, j.kind === 'sort' ? ['Who sent you? Come on then!', 'You’ve got the wrong street, pal.', 'Here he is. Get him, lads!'] : ['It’s mine now. Want it? Come and get it.', 'Finders keepers, mate.', 'Not a chance. Lads!']);
      this.jobSquareUp();
    }
    if (!t.f.isKO || !t.hostile) return;
    this.jobDone = true;
    if (j.kind === 'sort') {
      if (jobStep(this.w.progress) === 'back') this.w.events.emit('job:step', { job: j, text: `${j.target}’s sorted. Go back to ${j.giver.split(' ')[0]} for your money.` });
      else this.finishJob();
    } else if (j.kind === 'recover' && j.item) {
      this.w.dropOnGround(this.w.progress.newStack(j.item, 1), t.f.pos.x, t.f.pos.z + 0.3);
      this.w.events.emit('job:step', { job: j, text: `${j.target} dropped the ${ITEMS[j.item]?.name.toLowerCase()}. Pick it up.` });
    } else if (j.kind === 'debt') this.collected();
    else if (j.kind === 'deal') this.finishJob();
  }
}
