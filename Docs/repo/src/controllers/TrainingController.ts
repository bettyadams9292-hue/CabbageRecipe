/**
 * Training, out of Game.ts: a session on your home gym kit (the rep timing game while your fighter does the work,
 * working through the kit's routine) and pad drills at a fighting gym (the style's combinations on cue). The rules
 * live in training/gym.ts and training/styleGyms.ts and the games in ui/gymUI.ts; this is the wiring between them
 * and play. Game hands it what it needs as a small host, so nothing here reaches into Game's own state.
 */
import { STYLES } from '../data/styles';
import type { AreaId, Progress } from '../progress/Progress';
import type { StyleId } from '../styles/StyleData';
import { GYM_KIT, canTrain, finishSession, type TrainingActivity } from '../training/gym';
import { FIGHT_GYMS, canDrill, drillSet, finishDrill, nextRankNeeds, styleRank, type FightGym } from '../training/styleGyms';
import { kitGame, PadGame } from '../training/minigames';
import { TRAIN_KEYS, TrainingScreen } from '../ui/gymUI';
import type { World } from '../world/World';

/** How long each exercise in a gym routine lasts before the next. */
export const ROUTINE_SECONDS = 6;

export interface TrainingHost {
  progress(): Progress | null;
  world(): World | null;
  toast(text: string, kind: 'info' | 'cash' | 'warn' | 'item'): void;
  /** Put an element over the game (the timing game). */
  overlay(el: HTMLElement): void;
  setState(state: 'training'): void;
  /** Show or hide the touch controls for the state play is in. */
  touchControls(): void;
  /** Leave whatever screen is up and go back to play. */
  backToPlay(): void;
  /** Rebuild the area around you (a rank up changes your stats). */
  enterArea(area: AreaId, entry: string, opts: { at: { x: number; z: number }; carry: { health: number; stamina: number } | null }): void;
  save(): void;
}

export class TrainingController {
  constructor(private readonly host: TrainingHost) {}

  /** A session or drill is on. */
  get active(): boolean {
    return this.session !== null;
  }

  /** Each frame: the timing game, and the kit's routine (a few seconds an exercise) on your fighter. */
  update(dt: number): void {
    const sess = this.session;
    if (!sess) return;
    sess.screen.update(dt);
    const player = this.host.world()?.player;
    if (sess.routine && sess.routine.length > 1 && player) {
      sess.clock = (sess.clock ?? 0) + dt;
      player.activity = sess.routine[Math.floor(sess.clock / ROUTINE_SECONDS) % sess.routine.length];
    }
  }

  private session: { screen: TrainingScreen; restore: { x: number; z: number; facing: 1 | -1 }; routine?: TrainingActivity[]; clock?: number } | null = null;

  /** Use a piece of home gym kit: the rep timing game while your fighter does the work. */
  startGymSession(kitId: string): void {
    const w = this.host.world();
    const p = this.host.progress();
    if (!w || !p || this.session) return;
    const kit = GYM_KIT[kitId];
    if (!kit) return;
    if (!p.save.gym.owned.includes(kitId)) return this.host.toast(`No ${kit.name.toLowerCase()} yet. PureGraft in Leisure Park sells them.`, 'warn');
    const can = canTrain(p, kit.trains);
    if (!can.ok) return this.host.toast(can.reason, 'warn');
    const f = w.player;
    const restore = { x: f.pos.x, z: f.pos.z, facing: f.facing };
    f.pos.x = kit.slot.x + kit.use.dx;
    f.pos.z = kit.slot.z + kit.use.dz;
    f.pos.y = kit.use.y ?? 0;
    f.facing = kit.use.facing;
    f.activity = kit.activity;
    const rank = p.save.upgrades[kit.trains];
    // The kit's own game (training/minigames.ts): a curl, a bar to keep level, the belt, the bike, the speed ball, the bag, the circuit.
    const screen = new TrainingScreen(kitGame(kit.id, 10, rank), kit, kit.name, `Training ${kit.attribute}`, () => this.endTraining(), () => this.endTraining());
    this.session = { screen, restore, routine: kit.routine, clock: 0 };
    this.host.setState('training');
    this.host.touchControls();
    this.host.overlay(screen.el);
  }

  private endTraining(): void {
    const s = this.session;
    const w = this.host.world();
    const p = this.host.progress();
    if (!s || !w || !p) return;
    this.session = null;
    s.screen.el.remove();
    const f = w.player;
    f.activity = null;
    f.pos = { x: s.restore.x, y: 0, z: s.restore.z };
    f.facing = s.restore.facing;
    this.host.backToPlay();
    const game = s.screen.game;
    if (!(game instanceof PadGame)) {
      const kit = s.screen.kit!;
      const r = finishSession(p, kit.trains, kit.perRep, kit.fatigue, game.grades);
      if (!r.ok) return;
      const perfect = game.grades.filter((g) => g === 'perfect').length;
      this.host.toast(`${kit.attribute}: +${r.xp} XP (${perfect} perfect)${r.rankedUp ? ` — RANK ${r.rank}!` : ` · ${r.toNext}/${r.needed} to rank ${r.rank + 1}`} · fatigue ${r.fatigue}%`, r.rankedUp ? 'cash' : 'item');
      // Rank ups change your stats: rebuild the fighter in place.
      if (r.rankedUp) this.host.enterArea(w.level.id as AreaId, 'start', { at: { x: f.pos.x, z: f.pos.z }, carry: w.carry() });
      else this.host.save();
    } else {
      const g = game;
      const gymId = this.drillGym!;
      const gym = FIGHT_GYMS.find((x) => x.id === gymId)!;
      const style = this.drillStyle!;
      if (!g.results.length) return;
      const r = finishDrill(p, style, g.results);
      const clean = g.results.filter((x) => x.clean).length;
      const need = nextRankNeeds(p, style);
      this.host.toast(`${STYLES[style].name} drill: ${clean}/${g.results.length} clean, +${r.xp} drill XP${need?.xp ? ` (${Math.min(r.total, need.xp)}/${need.xp} for rank ${need.rank})` : ''}. See ${gym.coach} to rank up.`, 'item');
      this.host.save();
    }
  }

  private drillGym: FightGym['id'] | null = null;
  private drillStyle: StyleId | null = null;

  /** Pad work at a fighting gym: throw the style's real combinations on cue. */
  startDrill(gymId: FightGym['id']): void {
    const w = this.host.world();
    const p = this.host.progress();
    if (!w || !p || this.session) return;
    const gym = FIGHT_GYMS.find((g) => g.id === gymId)!;
    // Drill your main style if it's taught here, otherwise the first one you know from this gym.
    const style = gym.styles.includes(p.save.styles.primary) && styleRank(p, p.save.styles.primary) > 0 ? p.save.styles.primary : gym.styles.find((st) => styleRank(p, st) > 0);
    if (!style) return this.host.toast(`Learn ${gym.styles.map((st) => STYLES[st].name).join(' or ')} from ${gym.coach} first`, 'warn');
    const can = canDrill(p, style);
    if (!can.ok) return this.host.toast(can.reason, 'warn');
    const combos = drillSet(style, styleRank(p, style), p.save.gym.sessions + (p.save.styleTraining[style]?.xp ?? 0));
    if (!combos.length) return;
    p.save.gym.sessions++;
    const f = w.player;
    const restore = { x: f.pos.x, z: f.pos.z, facing: f.facing };
    f.facing = 1;
    f.activity = 'bag';
    this.drillGym = gymId;
    this.drillStyle = style;
    // Pad work: the coach holds up a pad for each strike of the style's real combinations.
    const screen = new TrainingScreen(new PadGame(combos, styleRank(p, style)), null, `${STYLES[style].name} pads with ${gym.coach}`, 'Pad work', () => this.endTraining(), () => this.endTraining());
    this.session = { screen, restore };
    this.host.setState('training');
    this.host.touchControls();
    this.host.overlay(screen.el);
  }

  /** Keys while training: held buttons are held (keydown and keyup both come here). */
  trainingKey(e: KeyboardEvent): void {
    const sc = this.session?.screen;
    if (!sc) return;
    if (e.code === 'Escape') {
      if (e.type === 'keydown') sc.stop();
    } else {
      const b = TRAIN_KEYS[e.code];
      if (!b || !sc.game.buttons.includes(b)) return;
      if (e.type === 'keyup') sc.release(b);
      else if (!e.repeat) sc.press(b);
    }
    e.preventDefault();
  }
}
