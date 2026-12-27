import { priceTier, SHOP_TIER_NAMES, tierLockFor } from '../items/shopTiers';
import type { Progress } from '../progress/Progress';
import { MOVE_UNLOCKS, MOVE_UNLOCK_IDS, UPGRADES, UPGRADE_IDS, STYLE_LESSONS, effectiveRank, type UpgradeId } from '../progress/catalogue';
import { STYLES } from '../data/styles';
import type { StyleId } from '../styles/StyleData';
import {
  FATIGUE_LIMIT,
  GYM_KIT,
  GYM_KIT_LIST,
  MAX_TRAINING_RANK,
  SPAR_TRAINS,
  buyGymKit,
  currentFatigue,
  sellGymKit,
  xpForRank,
  type GymKitDef,
} from '../training/gym';
import {
  FIGHT_GYMS,
  GYM_OF_STYLE,
  MAX_STYLE_RANK,
  STYLE_XP,
  nextRankNeeds,
  rankUpStyle,
  styleRank,
  type FightGym,
} from '../training/styleGyms';
import { cycleRow, menuButton } from './controls';
import { h } from './dom';
import { BalanceGame, CircuitGame, LiftGame, PadGame, PowerGame, RhythmGame, StrideGame, ZoneGame, type GameKind, type TrainButton, type TrainGame } from '../training/minigames';
import { panelScreen, result, shopRow } from './hub';
import { previewCanvas } from './propPreview';
import type { Screen } from './UIManager';

const money = (n: number) => `£${Math.round(n).toLocaleString('en-GB')}`;

function bar(value: number, max: number, cls = ''): HTMLElement {
  const b = h('div', { class: `stat-bar ${cls}` }, h('i', {}));
  (b.firstChild as HTMLElement).style.width = `${Math.max(0, Math.min(100, (value / Math.max(1, max)) * 100))}%`;
  return b;
}

const pips = (n: number, max: number) => `${'▮'.repeat(n)}${'▯'.repeat(Math.max(0, max - n))}`;

/** What each style rank gives, for the coach and the board. */
export const RANK_TEXT = ['', 'The style: its moves, two-hit strings, its defence', 'Its special moves', 'Full combo strings, clinch power move, submissions', '+5% damage with it', 'Mastery: another +5%'];

function fatigueRow(p: Progress): HTMLElement {
  const f = Math.round(currentFatigue(p.save.gym, p.save.playTime));
  return h('div', { class: 'stat-row' }, h('span', { text: 'Fatigue' }), bar(f, 100, f >= FATIGUE_LIMIT ? 'warn' : ''), h('em', { text: `${f}%` }));
}

// ---- the coach's board in the home gym -----------------------------------------------------------

export function coachBoardScreen(progress: Progress, close: () => void, changed: () => void): Screen {
  return panelScreen('Training plan', progress, (msg) => {
    const s = progress.save;
    const rows: HTMLElement[] = [
      h('p', { class: 'hint', text: 'You get stronger by training on the kit in this gym, not by buying it. Each session costs fatigue; rest on the sofa or eat to recover. Higher ranks take much more work, and ranks 6-10 count for half.' }),
      fatigueRow(progress),
      h('h3', { text: 'Body (home gym)' }),
    ];
    for (const id of UPGRADE_IDS) {
      const def = UPGRADES[id];
      const rank = s.upgrades[id];
      const kit = GYM_KIT_LIST.filter((k) => k.trains === id).map((k) => `${k.name}${s.gym.owned.includes(k.id) ? '' : ' (not owned)'}`);
      if (id === SPAR_TRAINS) kit.push('Sparring with Mo');
      const xp = s.gym.xp[id] ?? 0;
      const need = rank < MAX_TRAINING_RANK ? xpForRank(rank) : 0;
      rows.push(h('div', { class: 'train-row' },
        h('div', { class: 'what' }, h('b', { text: `${def.name}  ${pips(rank, MAX_TRAINING_RANK)}` }), h('span', { text: `${def.per}. Now worth ${effectiveRank(rank)} ranks. Trained by: ${kit.join(', ') || 'nothing yet'}` })),
        rank >= MAX_TRAINING_RANK ? h('em', { text: 'Top rank' }) : h('div', { class: 'train-xp' }, bar(xp, need), h('em', { text: `${xp}/${need} XP` })),
      ));
    }
    rows.push(h('h3', { text: 'Techniques (bought here)' }));
    for (const id of MOVE_UNLOCK_IDS) {
      const def = MOVE_UNLOCKS[id];
      const have = s.moves.includes(id);
      const locked = !!def.requires && !progress.has(def.requires);
      rows.push(shopRow(def.name, locked ? `${def.text} (${def.requiresText})` : def.text, have ? 'Learned' : locked ? 'Locked' : `£${def.cost}`, have || locked ? null : () => result(progress.buyMove(id), `Learned ${def.name.toLowerCase()}`, msg, changed), have));
    }
    rows.push(h('h3', { text: 'Fighting styles (learned at the fighting gyms)' }));
    for (const l of STYLE_LESSONS) {
      const r = styleRank(progress, l.style);
      const gym = GYM_OF_STYLE[l.style];
      rows.push(h('div', { class: 'shop-row' + (r ? ' owned' : '') }, h('div', { class: 'what' }, h('b', { text: `${STYLES[l.style].name}  ${pips(r, MAX_STYLE_RANK)}` }), h('span', { text: `${gym?.name ?? ''}${r ? ` · next: ${RANK_TEXT[r + 1] ?? 'mastered'}` : ' · not learned'}` })), h('span', { text: '' })));
    }
    const learned = s.styles.learned;
    rows.push(
      h('h3', { text: 'Your styles' }),
      cycleRow<StyleId>('Main style', learned.map((id) => ({ value: id, label: STYLES[id].name })), s.styles.primary, (v) => {
        progress.setStyles(v, s.styles.secondary === v ? null : s.styles.secondary);
        changed();
      }),
      cycleRow<StyleId | null>('Swap style (Tab)', [{ value: null, label: 'None' }, ...learned.map((id) => ({ value: id as StyleId | null, label: STYLES[id].name }))], s.styles.secondary, (v) => {
        progress.setStyles(s.styles.primary, v);
        changed();
      }),
    );
    return rows;
  }, close);
}

// ---- PureGraft ---------------------------------------------------------------------------------

export function gymStoreScreen(progress: Progress, close: () => void, saved: () => void, startId = 'dumbbells'): Screen {
  let sel = GYM_KIT[startId] ? startId : 'dumbbells';
  let armed = false;
  return panelScreen('PureGraft Fitness', progress, (msg, rebuild) => {
    const g = progress.save.gym;
    const def = GYM_KIT[sel];
    const owned = g.owned.includes(def.id);
    const list = h('div', { class: 'prop-list' }, ...GYM_KIT_LIST.map((k) =>
      h('button', { class: `prop-item${k.id === sel ? ' on' : ''}`, 'data-nav': true, onclick: () => ((sel = k.id), (armed = false), rebuild()) },
        h('b', { text: k.name }), h('span', { text: `${money(k.price)} · trains ${k.attribute.toLowerCase()}${g.owned.includes(k.id) ? ' · in your gym' : tierLockFor(progress, priceTier('gym', k.price)) ? ' · SOON' : ''}` }))));
    const rank = progress.save.upgrades[def.trains];
    const tier = priceTier('gym', def.price);
    const lock = tierLockFor(progress, tier);
    const detail = h('div', { class: 'prop-detail' },
      previewCanvas(def.id, ''),
      h('h3', { text: `${def.name} — ${money(def.price)}` }),
      h('p', { class: 'hint', text: `${def.blurb} Trains ${UPGRADES[def.trains].name} (${def.attribute}); you're rank ${rank}/${MAX_TRAINING_RANK}. Delivered and set up in your home gym.` }),
      h('p', { class: 'hint', text: 'Buying it doesn’t make you stronger: training on it does, a session at a time.' }),
      owned
        ? h('div', { class: 'row-actions' }, h('span', { class: 'owned-tag', text: 'In your gym' }), menuButton(`Sell back ${money(def.price / 2)}`, () => {
          const r = sellGymKit(progress, def.id);
          if (r.ok) {
            saved();
            msg(`Sold for ${money(r.refund)}`);
          } else msg(r.reason, true);
          rebuild();
        }, undefined, 'small'))
        : lock
          ? h('div', { class: 'tier-lock' }, h('p', { class: 'hint', text: `${SHOP_TIER_NAMES[tier]}: ${lock}` }), menuButton('SOON', () => msg(lock, true), undefined, 'small'))
          : menuButton(armed ? `Confirm ${money(def.price)}` : `Buy ${money(def.price)}`, () => {
          if (!armed) {
            armed = true;
            return rebuild();
          }
          armed = false;
          result(buyGymKit(progress, def.id), `${def.name} delivered to your home gym`, msg, saved);
          rebuild();
        }, armed ? 'Click again to confirm' : undefined),
    );
    return [h('p', { class: 'hint', text: 'Kit for the home gym at 14 Tanner Road. One of each fits.' }), h('div', { class: 'prop-shop' }, list, detail)];
  }, close);
}

// ---- fighting gym coach -----------------------------------------------------------------------------

export function styleCoachScreen(progress: Progress, close: () => void, saved: () => void, gymId: FightGym['id']): Screen {
  const gym = FIGHT_GYMS.find((g) => g.id === gymId)!;
  let armed: string | null = null;
  return panelScreen(gym.name, progress, (msg, rebuild) => {
    const s = progress.save;
    const rows: HTMLElement[] = [
      h('p', { class: 'hint', text: `${gym.coach}: “${gym.blurb}” Drill on the pads to earn drill XP, then come and see me for the next rank. Ranks need drill XP, training points (one per level-up) and the fee.` }),
      h('p', { class: 'hint', text: `Training points: ${s.trainingPoints}. Taking any style to rank 3 also gives +1 Technique (up to +4): learn more than one.` }),
    ];
    for (const style of gym.styles) {
      const r = styleRank(progress, style);
      const need = nextRankNeeds(progress, style);
      const prog = s.styleTraining[style] ?? { rank: 0, xp: 0 };
      rows.push(h('h3', { text: `${STYLES[style].name}  ${pips(r, MAX_STYLE_RANK)}` }), h('p', { class: 'hint', text: STYLES[style].blurb }));
      for (let i = 1; i <= MAX_STYLE_RANK; i++) rows.push(h('div', { class: `rank-line${i <= r ? ' done' : ''}` }, h('span', { text: `Rank ${i}` }), h('span', { text: RANK_TEXT[i] })));
      if (!need) {
        rows.push(h('p', { class: 'hint', text: 'Mastered.' }));
        continue;
      }
      const locked = need.requires && !progress.has(need.requires);
      const lacks: string[] = [];
      if (locked) lacks.push(need.requiresText ?? 'Not yet');
      if (prog.xp < need.xp) lacks.push(`drill XP ${prog.xp}/${need.xp}`);
      if (s.trainingPoints < need.points) lacks.push(`${need.points} training point${need.points > 1 ? 's' : ''}`);
      if (!progress.canAfford(need.cash)) lacks.push(money(need.cash));
      if (need.xp) rows.push(h('div', { class: 'stat-row' }, h('span', { text: 'Drill XP' }), bar(prog.xp, need.xp), h('em', { text: `${prog.xp}/${need.xp}` })));
      const label = need.rank === 1 ? `Learn ${STYLES[style].name} — ${money(need.cash)}` : `Rank ${need.rank} — ${money(need.cash)}${need.points ? ` + ${need.points} pt` : ''}`;
      const key = `${style}:${need.rank}`;
      const btn = menuButton(armed === key ? `Confirm: ${label}` : label, () => {
        if (lacks.length) return msg(`Still need: ${lacks.join(', ')}`, true);
        if (armed !== key) {
          armed = key;
          return rebuild();
        }
        armed = null;
        result(rankUpStyle(progress, style, gymId), need.rank === 1 ? `${STYLES[style].name} learned. Pick it on the coach’s board at home (or here).` : `${STYLES[style].name} rank ${need.rank}: ${RANK_TEXT[need.rank]}`, msg, saved);
        rebuild();
      }, lacks.length ? `Need: ${lacks.join(', ')}` : armed === key ? 'Click again to confirm' : undefined);
      if (lacks.length) btn.classList.add('dim');
      rows.push(btn);
    }
    const learned = s.styles.learned;
    rows.push(
      h('h3', { text: 'Your styles' }),
      cycleRow<StyleId>('Main style', learned.map((id) => ({ value: id, label: STYLES[id].name })), s.styles.primary, (v) => {
        progress.setStyles(v, s.styles.secondary === v ? null : s.styles.secondary);
        saved();
      }),
    );
    void STYLE_XP;
    return rows;
  }, close);
}

// ---- the training games (home gym kit and fighting-gym pads) ---------------------------------------------------

/** What each button is called on its touch button, and the keys that press it. */
const BTN: Record<TrainButton, { label: string; keys: string }> = {
  act: { label: 'Hold', keys: 'Space' },
  left: { label: '◀', keys: 'A / ←' },
  right: { label: '▶', keys: 'D / →' },
  up: { label: '↑', keys: 'W / ↑' },
  down: { label: '↓', keys: 'S / ↓' },
  lp: { label: 'Jab', keys: 'J' },
  hp: { label: 'Cross', keys: 'I' },
  lk: { label: 'Low kick', keys: 'K' },
  hk: { label: 'High kick', keys: 'L' },
};
/** Keys to buttons, for `TrainingController.trainingKey`. */
export const TRAIN_KEYS: Record<string, TrainButton> = {
  Space: 'act', KeyE: 'act', Enter: 'act',
  KeyA: 'left', ArrowLeft: 'left', KeyD: 'right', ArrowRight: 'right',
  KeyW: 'up', ArrowUp: 'up', KeyS: 'down', ArrowDown: 'down',
  KeyJ: 'lp', KeyI: 'hp', KeyK: 'lk', KeyL: 'hk',
};

/** The words on the buttons for each game: a foot, a hand, a strike. */
function buttonLabel(kind: GameKind, b: TrainButton): string {
  if (kind === 'stride') return b === 'left' ? 'Left foot' : 'Right foot';
  if (kind === 'rhythm') return b === 'left' ? 'Left hand' : 'Right hand';
  if (kind === 'lift') return 'Hold to lift';
  if (kind === 'zone') return 'Hold to push';
  if (kind === 'balance' && b === 'act') return 'Hold to drive';
  return BTN[b].label;
}

/** How long ahead a beat is drawn, in seconds. */
const LANE_AHEAD = 1.6;

/**
 * A training session on screen: the game's own picture (a weight on its way up, a bar to keep level, the belt's
 * footfalls, the bike's needle, the speed ball's rings, the bag's swing, the circuit's steps, the coach's pads),
 * the buttons it uses (hold ones held), and how it's going. The rules are training/minigames.ts.
 */
export class TrainingScreen {
  readonly el: HTMLElement;
  private stage: HTMLElement;
  private count: HTMLElement;
  private flash: HTMLElement;
  private shown = 0;
  private parts: Record<string, HTMLElement> = {};
  private notes = new Map<object, HTMLElement>();
  private held = new Set<TrainButton>();

  constructor(readonly game: TrainGame, readonly kit: GymKitDef | null, title: string, what: string, private readonly onEnd: () => void, private readonly onCancel: () => void) {
    this.stage = h('div', { class: `tg-stage tg-${game.kind}` });
    this.count = h('div', { class: 'tg-count' });
    this.flash = h('div', { class: 'tg-flash' });
    const pad = h('div', { class: `tg-pad n${game.buttons.length}` },
      ...game.buttons.map((b) => {
        const btn = h('button', { class: `editor-btn tg-btn b-${b}${b === 'act' ? ' ok' : ''}`, 'aria-label': buttonLabel(game.kind, b), text: buttonLabel(game.kind, b) });
        const down = (e: Event) => (e.preventDefault(), this.press(b));
        const up = (e: Event) => (e.preventDefault(), this.release(b));
        btn.addEventListener('pointerdown', down);
        btn.addEventListener('pointerup', up);
        btn.addEventListener('pointercancel', up);
        btn.addEventListener('pointerleave', up);
        btn.addEventListener('contextmenu', (e) => e.preventDefault());
        return btn;
      }));
    const keys = h('div', { class: 'editor-keys tg-keys', text: game.buttons.map((b) => `${BTN[b].keys} ${buttonLabel(game.kind, b).toLowerCase()}`).join(' · ') + ' · Esc stop' });
    this.el = h('div', { class: 'training-overlay tg' },
      h('div', { class: 'tg-head' }, h('div', { class: 'editor-title', text: title }), this.count, h('button', { class: 'icon-btn tg-stop', 'aria-label': 'Stop', text: 'Stop', onclick: (e: Event) => (e.preventDefault(), this.stop()) })),
      h('div', { class: 'hint tg-how', text: `${what}. ${game.how}` }),
      this.stage,
      this.flash,
      pad,
      keys,
    );
    this.build();
    this.draw();
  }

  /** Training XP for kit sessions (training/gym.ts finishSession). */
  get grades() {
    return this.game.grades;
  }

  press(b: TrainButton): void {
    if (this.held.has(b) || !this.game.buttons.includes(b)) return;
    this.held.add(b);
    this.el.querySelector(`.tg-btn[aria-label="${buttonLabel(this.game.kind, b)}"]`)?.classList.add('down');
    this.game.press(b);
    this.after();
  }
  release(b: TrainButton): void {
    if (!this.held.delete(b)) return;
    this.el.querySelector(`.tg-btn[aria-label="${buttonLabel(this.game.kind, b)}"]`)?.classList.remove('down');
    this.game.release(b);
    this.after();
  }

  /** Call every frame. */
  update(dt: number): void {
    if (this.closed) return;
    this.game.update(dt);
    this.draw();
    this.after();
  }

  private closed = false;
  stop(): void {
    if (this.closed) return;
    this.closed = true;
    if (!this.game.grades.length) this.onCancel();
    else this.onEnd();
  }
  private after(): void {
    const f = this.game.feedback;
    if (f && f.n !== this.shown) {
      this.shown = f.n;
      this.flash.textContent = f.text;
      this.flash.className = `tg-flash ${f.grade}`;
      // Restart the pop.
      void this.flash.offsetWidth;
      this.flash.classList.add('pop');
    }
    if (this.game.done && !this.closed) {
      this.closed = true;
      // A moment to see the last rep.
      setTimeout(() => this.onEnd(), 450);
    }
  }

  // ---- the pictures ----

  private part(name: string, cls: string, parent: HTMLElement = this.stage): HTMLElement {
    const el = h('div', { class: cls });
    parent.append(el);
    this.parts[name] = el;
    return el;
  }

  private build(): void {
    const k = this.game.kind;
    if (k === 'lift') {
      const col = this.part('col', 'tg-column');
      this.part('band', 'tg-band', col);
      this.part('weight', 'tg-weight', col);
      this.part('label', 'tg-side', this.stage);
    } else if (k === 'balance') {
      const rig = this.part('rig', 'tg-rig');
      this.part('level', 'tg-level', rig);
      const bar = this.part('bar', 'tg-barbell', rig);
      bar.append(h('i', { class: 'tg-plate l' }), h('i', { class: 'tg-plate r' }));
      const col = this.part('col', 'tg-column thin');
      this.part('weight', 'tg-fill', col);
    } else if (k === 'zone') {
      const dial = this.part('dial', 'tg-dial');
      this.part('band', 'tg-band', dial);
      this.part('needle', 'tg-needle', dial);
      this.part('label', 'tg-side');
      const prog = this.part('prog', 'tg-progress');
      this.part('fill', 'tg-fill', prog);
    } else if (k === 'power') {
      const arc = this.part('arc', 'tg-swing');
      this.part('sweet', 'tg-sweet', arc);
      this.part('bag', 'tg-bag', arc);
      this.part('you', 'tg-you', arc).textContent = 'YOU';
      this.part('call', 'tg-call');
    } else if (k === 'rhythm') {
      const ring = this.part('ball', 'tg-ball');
      ring.append(h('i', {}));
      this.part('left', 'tg-hand l', this.stage).textContent = 'L';
      this.part('right', 'tg-hand r', this.stage).textContent = 'R';
    } else {
      // A lane the steps run along to a line: footfalls on the belt, the circuit's moves, the coach's pads.
      const lane = this.part('lane', 'tg-lane');
      this.part('line', 'tg-line', lane);
      if (k === 'circuit' || k === 'pads') this.part('label', 'tg-side');
    }
  }

  private draw(): void {
    const g = this.game;
    this.count.textContent = g instanceof PadGame ? `Combination ${g.repNo} of ${g.reps}` : `Rep ${g.repNo} of ${g.reps}`;
    const p = this.parts;
    if (g instanceof LiftGame) {
      p.band.style.bottom = `${(g.target - g.width / 2) * 100}%`;
      p.band.style.height = `${g.width * 100}%`;
      p.weight.style.bottom = `${g.height * 100}%`;
      p.label.textContent = g.lowering ? 'Lowering…' : g.holding ? 'Curling' : 'Ready';
    } else if (g instanceof BalanceGame) {
      p.bar.style.transform = `rotate(${g.tilt * 28}deg) translateY(${-g.lift * 36}px)`;
      p.bar.classList.toggle('off', Math.abs(g.tilt) > g.level);
      p.weight.style.height = `${g.lift * 100}%`;
    } else if (g instanceof ZoneGame) {
      p.band.style.left = `${(g.zone - g.width / 2) * 100}%`;
      p.band.style.width = `${g.width * 100}%`;
      p.needle.style.left = `${g.cadence * 100}%`;
      p.needle.classList.toggle('in', Math.abs(g.cadence - g.zone) <= g.width / 2);
      p.label.textContent = g.sprint ? 'Sprint' : 'Recover';
      p.fill.style.width = `${g.progress * 100}%`;
    } else if (g instanceof PowerGame) {
      // Near you (left) when the swing is 1.
      p.bag.style.left = `${((1 - g.swing) / 2) * 80 + 10}%`;
      p.bag.classList.toggle('coming', g.coming);
      p.sweet.style.width = `${(g.sweet / 2) * 80 + 4}%`;
      p.call.textContent = g.call === 'lp' ? 'Jab' : 'Cross';
    } else if (g instanceof RhythmGame) {
      const live = g.beats.filter((b) => !b.hit && g.ahead(b) > -0.05);
      const next = live[0];
      const ring = p.ball.firstChild as HTMLElement;
      const s = next ? 1 + Math.max(0, Math.min(1, g.ahead(next) / 0.6)) * 1.4 : 1;
      ring.style.transform = `scale(${s})`;
      ring.style.opacity = next ? '1' : '0';
      p.left.classList.toggle('next', next?.button === 'left');
      p.right.classList.toggle('next', next?.button === 'right');
    } else {
      this.drawLane(g as StrideGame | CircuitGame | PadGame);
    }
  }

  private drawLane(g: StrideGame | CircuitGame | PadGame): void {
    const lane = this.parts.lane;
    const keep = new Set<object>();
    for (const b of g.beats) {
      const ahead = g.ahead(b);
      if (ahead > LANE_AHEAD || ahead < -0.35) continue;
      keep.add(b);
      let el = this.notes.get(b);
      if (!el) {
        el = h('div', { class: `tg-note ${g.kind === 'stride' ? `foot ${b.button}` : g.kind === 'pads' ? 'pad' : 'arrow'}`, text: b.label });
        lane.append(el);
        this.notes.set(b, el);
      }
      // The line is 14% in from the left.
      el.style.left = `${14 + (ahead / LANE_AHEAD) * 80}%`;
      el.className = el.className.replace(/ (perfect|good|miss)$/, '') + (b.hit ? ` ${b.hit}` : '');
    }
    for (const [b, el] of this.notes) if (!keep.has(b)) (el.remove(), this.notes.delete(b));
    if (this.parts.label) this.parts.label.textContent = g instanceof CircuitGame ? g.move.name : g instanceof PadGame ? g.combo.names.join(', ') : '';
  }
}

export type { UpgradeId };
