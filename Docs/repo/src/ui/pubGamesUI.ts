/**
 * Darts and pool at Weatherspoons (activities/pubGames.ts). Pick a regular to play for their stake, then stop the
 * moving marker: on the board for darts, in the green for pool. Tap, click, Enter or A throws or shoots.
 */
import { h } from './dom';
import { menuButton } from './controls';
import { panelScreen } from './hub';
import type { Screen } from './UIManager';
import type { Progress } from '../progress/Progress';
import { DART_VISITS, DARTS_A_VISIT, dartScore, payOut, playedToday, POTS_TO_WIN, potted, REGULARS, regularDart, regularVisit, stakeUp, type Regular } from '../activities/pubGames';

/** A marker swinging along a bar; `read()` says where it is now (-1 to 1). */
function meter(kind: 'darts' | 'pool', speed: number): { el: HTMLElement; read: () => number; stop: () => void } {
  const marker = h('i', { class: 'pg-mark' });
  const el = h('div', { class: `pg-meter ${kind}` }, h('span', { class: 'pg-zone' }), marker);
  const t0 = performance.now();
  let raf = 0;
  let pos = 0;
  const tick = (t: number) => {
    pos = Math.sin(((t - t0) / 1000) * speed);
    marker.style.left = `${50 + pos * 48}%`;
    raf = requestAnimationFrame(tick);
  };
  raf = requestAnimationFrame(tick);
  return { el, read: () => pos, stop: () => cancelAnimationFrame(raf) };
}

function pickRegular(p: Progress, game: string, go: (r: Regular) => void, msg: (t: string, bad?: boolean) => void): HTMLElement[] {
  return [
    h('p', { text: `Who are you playing? You put your stake down, winner takes both. You’ve £${p.save.cash.pocket} on you.` }),
    ...REGULARS.map((r) => h('div', { class: 'shop-row' },
      h('div', { class: 'what' }, h('b', { text: r.name }), h('span', { text: `£${r.stake} a ${game}. ${r.skill < 0.5 ? 'Likes a pint more than the game.' : r.skill < 0.7 ? 'Plays most nights.' : 'Pub champion three years running.'}` })),
      (() => {
        const b = menuButton(playedToday(p, r) ? 'Played' : `£${r.stake}`, () => (stakeUp(p, r) ? go(r) : msg(playedToday(p, r) ? `${r.name}’s had enough of you for today.` : `You need £${r.stake} on you.`, true)));
        if (playedToday(p, r)) b.setAttribute('disabled', '');
        return b;
      })(),
    )),
  ];
}

export function dartsScreen(p: Progress, close: () => void, saved: () => void): Screen {
  let reg: Regular | null = null;
  let you: number[] = [];
  let them: number[] = [];
  let last = '';
  let m: ReturnType<typeof meter> | null = null;
  let done = false;
  const throwDart = (rebuild: () => void) => {
    if (!reg || !m || done) return;
    const s = dartScore(m.read());
    you.push(s.score);
    last = `${s.label}${s.score ? ` (${s.score})` : ''}`;
    // Their visit after each of yours.
    if (you.length % DARTS_A_VISIT === 0) for (let i = 0; i < DARTS_A_VISIT; i++) them.push(dartScore(regularDart(reg, Math.random)).score);
    if (you.length >= DART_VISITS * DARTS_A_VISIT) done = true;
    rebuild();
  };
  const screen = panelScreen('Darts', p, (msg, rebuild) => {
    m?.stop();
    m = null;
    if (!reg) return pickRegular(p, 'game', (r) => ((reg = r), (you = []), (them = []), (last = ''), (done = false), rebuild()), msg);
    const sum = (a: number[]) => a.reduce((x, y) => x + y, 0);
    const rows: HTMLElement[] = [
      h('div', { class: 'pg-score' },
        h('div', {}, h('span', { text: 'You' }), h('b', { text: String(sum(you)) })),
        h('div', {}, h('span', { text: reg.name }), h('b', { text: String(sum(them)) })),
        h('div', {}, h('span', { text: 'Darts left' }), h('b', { text: String(DART_VISITS * DARTS_A_VISIT - you.length) })),
      ),
    ];
    if (last) rows.push(h('p', { class: 'pg-last', text: last }));
    if (done) {
      const y = sum(you), t = sum(them);
      const won = y > t || (y === t && Math.random() < 0.5);
      if (won) payOut(p, reg);
      saved();
      rows.push(h('p', { class: `pg-result ${won ? 'won' : 'lost'}`, text: won ? `You win £${reg.stake * 2}.${y === t ? ' (On a dart at the bull.)' : ''}` : `${reg.name} takes the £${reg.stake * 2}.` }),
        h('div', { class: 'row-actions' }, menuButton('Another game', () => ((reg = null), rebuild()), '', 'primary'), menuButton('Done', close)));
      return rows;
    }
    m = meter('darts', 2.6 + (reg.skill - 0.45) * 2);
    rows.push(h('p', { class: 'hint', text: 'Stop the marker in the middle: the bull, then treble 20 either side of it.' }), m.el,
      h('div', { class: 'row-actions' }, menuButton('Throw', () => throwDart(rebuild), '', 'primary')));
    return rows;
  }, () => (m?.stop(), close()));
  return screen;
}

export function poolScreen(p: Progress, close: () => void, saved: () => void): Screen {
  let reg: Regular | null = null;
  let you = 0;
  let them = 0;
  let last = '';
  let m: ReturnType<typeof meter> | null = null;
  let done: 'won' | 'lost' | null = null;
  const shoot = (rebuild: () => void) => {
    if (!reg || !m || done) return;
    const black = you === POTS_TO_WIN - 1;
    if (potted(m.read(), black)) {
      you++;
      last = black ? 'The black’s down!' : 'In it goes.';
      if (you >= POTS_TO_WIN) done = 'won';
    } else {
      const n = regularVisit(reg, them, Math.random);
      them += n;
      last = `Missed. ${reg.name} pots ${n === 0 ? 'nothing' : n === 1 ? 'one' : n}${them >= POTS_TO_WIN ? ' and the black.' : '.'}`;
      if (them >= POTS_TO_WIN) done = 'lost';
    }
    rebuild();
  };
  return panelScreen('Pool', p, (msg, rebuild) => {
    m?.stop();
    m = null;
    if (!reg) return pickRegular(p, 'frame', (r) => ((reg = r), (you = 0), (them = 0), (last = ''), (done = null), rebuild()), msg);
    const rows: HTMLElement[] = [
      h('div', { class: 'pg-score' },
        h('div', {}, h('span', { text: 'You' }), h('b', { text: `${you}/${POTS_TO_WIN}` })),
        h('div', {}, h('span', { text: reg.name }), h('b', { text: `${them}/${POTS_TO_WIN}` })),
      ),
    ];
    if (last) rows.push(h('p', { class: 'pg-last', text: last }));
    if (done) {
      if (done === 'won') payOut(p, reg);
      saved();
      rows.push(h('p', { class: `pg-result ${done}`, text: done === 'won' ? `Frame’s yours: £${reg.stake * 2}.` : `${reg.name} takes the frame and the £${reg.stake * 2}.` }),
        h('div', { class: 'row-actions' }, menuButton('Rack ’em up again', () => ((reg = null), rebuild()), '', 'primary'), menuButton('Done', close)));
      return rows;
    }
    m = meter('pool', 2.4 + (reg.skill - 0.45) * 2);
    rows.push(h('p', { class: 'hint', text: you === POTS_TO_WIN - 1 ? 'On the black: it wants the middle of the green.' : 'Stop the power in the green to pot it. Miss, and it’s their shot.' }), m.el,
      h('div', { class: 'row-actions' }, menuButton('Take the shot', () => shoot(rebuild), '', 'primary')));
    return rows;
  }, () => (m?.stop(), close()));
}
