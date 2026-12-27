/**
 * The fast-forward played while you wait (world/waiting.ts): letterbox bars close in, the edges darken, and a time
 * panel low on the screen shows the clock racing on, a clock face with its hands sweeping round, how far through
 * you are, and your needs wearing down. The town keeps going behind it (the Game runs the world faster, and the
 * light follows the clock). If a need gets too bad the clock stops on it, its row turns red, it says why, and the
 * panel goes. Tap anywhere to skip to the end.
 */
import { clockOf, dayName, durationText, period, timeText } from '../world/clock';
import { NEED_ROWS, STOP_TEXT, ffSeconds, type WaitResult, type WaitRun } from '../world/waiting';
import { h } from './dom';

/** Held on a need that's stopped the wait, before the panel goes (seconds). */
const STOP_HOLD = 1.5;
/** The panel easing out (seconds). */
const OUT = 0.45;

export interface FastForward {
  /** A frame on (real seconds). True once it's over and gone. */
  update(dt: number): boolean;
  /** Straight to the end. */
  skip(): void;
  /** Gone at once (leaving the area, a fight). */
  remove(): void;
}

const fill = (key: (typeof NEED_ROWS)[number]['key'], v: number) => (key === 'bladder' ? 100 - v : v);

export function fastForward(run: WaitRun, title: string, onEnd: (r: WaitResult) => void): FastForward {
  const total = ffSeconds(run.total);
  const p = run.p;

  // The clock face: twelve ticks, an hour hand and a minute hand.
  const ns = 'http://www.w3.org/2000/svg';
  const svg = document.createElementNS(ns, 'svg');
  svg.setAttribute('viewBox', '-50 -50 100 100');
  svg.setAttribute('class', 'ffw-face');
  svg.setAttribute('aria-hidden', 'true');
  const ring = document.createElementNS(ns, 'circle');
  ring.setAttribute('r', '46');
  ring.setAttribute('class', 'ffw-ring');
  svg.append(ring);
  for (let i = 0; i < 12; i++) {
    const t = document.createElementNS(ns, 'line');
    const a = (i / 12) * Math.PI * 2;
    const r0 = i % 3 === 0 ? 34 : 38;
    t.setAttribute('x1', String(Math.sin(a) * r0));
    t.setAttribute('y1', String(-Math.cos(a) * r0));
    t.setAttribute('x2', String(Math.sin(a) * 42));
    t.setAttribute('y2', String(-Math.cos(a) * 42));
    t.setAttribute('class', i % 3 === 0 ? 'ffw-tick big' : 'ffw-tick');
    svg.append(t);
  }
  const hour = document.createElementNS(ns, 'line');
  hour.setAttribute('y2', '-22');
  hour.setAttribute('class', 'ffw-hand hour');
  const minute = document.createElementNS(ns, 'line');
  minute.setAttribute('y2', '-34');
  minute.setAttribute('class', 'ffw-hand minute');
  const hub = document.createElementNS(ns, 'circle');
  hub.setAttribute('r', '3.2');
  hub.setAttribute('class', 'ffw-hub');
  svg.append(hour, minute, hub);

  const time = h('div', { class: 'ffw-time' });
  const day = h('div', { class: 'ffw-day' });
  const gone = h('div', { class: 'ffw-gone' });
  const bar = h('div', { class: 'ffw-fill' });
  const note = h('div', { class: 'ffw-note', role: 'status', 'aria-live': 'polite' });
  const rows = NEED_ROWS.map((r) => {
    const fillEl = h('div', { class: 'ffw-need-fill' });
    const el = h('div', { class: 'ffw-need' },
      h('img', { src: r.icon, alt: '', draggable: 'false' }),
      h('div', { class: 'ffw-need-body' }, h('span', { text: r.name }), h('div', { class: 'ffw-need-track' }, fillEl)),
    );
    return { r, el, fillEl };
  });

  const panel = h('div', { class: 'ffw-panel' },
    h('div', { class: 'ffw-clock' }, svg, h('div', { class: 'ffw-read' }, time, day)),
    h('div', { class: 'ffw-side' },
      h('div', { class: 'ffw-head' }, h('span', { class: 'ffw-title', text: title }), gone),
      h('div', { class: 'ffw-track' }, bar),
      h('div', { class: 'ffw-needs' }, ...rows.map((x) => x.el)),
      note,
    ),
  );
  const skipHint = h('div', { class: 'ffw-skip', text: 'Tap to skip' });
  const root = h('div', { class: 'ffw', role: 'dialog', 'aria-label': title },
    h('div', { class: 'ffw-bar top' }), h('div', { class: 'ffw-bar bottom' }), h('div', { class: 'ffw-vignette' }), panel, skipHint);
  document.body.append(root);
  document.body.classList.add('ffwd-on');
  requestAnimationFrame(() => root.classList.add('in'));

  let t = 0;
  let held = 0;
  let leaving = -1;
  let ended = false;

  const draw = () => {
    // The minutes shown run smoothly between the steps actually taken.
    const shownMin = Math.min(run.total * Math.min(1, t / total), run.done);
    const at = run.finished ? clockOf(p) : run.startClock + shownMin;
    time.textContent = timeText(at);
    day.textContent = `${dayName(at)} ${period(at)}`;
    gone.textContent = `+${durationText(Math.round(at - run.startClock))}`;
    bar.style.width = `${Math.round(((at - run.startClock) / run.total) * 100)}%`;
    const mins = ((at % 60) + 60) % 60;
    const hrs = (((at / 60) % 12) + 12) % 12;
    minute.setAttribute('transform', `rotate(${(mins / 60) * 360})`);
    hour.setAttribute('transform', `rotate(${(hrs / 12) * 360})`);
    for (const x of rows) {
      const v = fill(x.r.key, p.save.needs[x.r.key]);
      x.fillEl.style.width = `${Math.max(0, Math.min(100, v))}%`;
      x.el.classList.toggle('low', v < 25);
      x.el.classList.toggle('stopped', !!run.stopped && x.r.stop === run.stopped);
    }
  };

  const end = () => {
    if (ended) return;
    ended = true;
    root.remove();
    document.body.classList.remove('ffwd-on');
    onEnd(run.result());
  };
  const leave = () => {
    if (leaving >= 0) return;
    leaving = 0;
    root.classList.remove('in');
    root.classList.add('out');
  };

  root.addEventListener('pointerdown', (e) => {
    e.preventDefault();
    api.skip();
  });

  const api: FastForward = {
    update(dt) {
      if (ended) return true;
      if (leaving >= 0) {
        leaving += dt;
        if (leaving >= OUT) end();
        return ended;
      }
      t += dt;
      if (!run.finished) {
        const want = run.total * Math.min(1, t / total);
        while (!run.finished && run.done < want) run.step();
      }
      draw();
      if (run.stopped) {
        if (!held) {
          root.classList.add('stopped');
          note.textContent = STOP_TEXT[run.stopped];
          skipHint.textContent = '';
        }
        held += dt;
        if (held >= STOP_HOLD) leave();
      } else if (run.finished && t >= total) leave();
      return ended;
    },
    skip() {
      if (leaving >= 0 || ended) return;
      run.finish();
      t = Math.max(t, total);
      draw();
      if (run.stopped && !held) return; // let the need's message show for its moment
      leave();
    },
    remove() {
      if (ended) return;
      run.finish();
      end();
    },
  };
  draw();
  return api;
}
