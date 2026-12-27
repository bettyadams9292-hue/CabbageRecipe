/**
 * CaliLabs FM on screen: the pieces shared by the phone's radio app (ui/phone/radioApp.ts) and a radio you own
 * (the screen its station opens). Everything here reads the RadioController and calls its controls; nothing keeps
 * its own idea of what's playing. A live line (`ticker`) keeps the time and progress moving while it's on screen.
 */
import { h } from './dom';
import { clockText, libraryTracks, trackLength, type Track } from '../radio/library';
import type { NowPlaying, RadioController } from '../controllers/RadioController';
import type { Progress } from '../progress/Progress';
import { panelScreen } from './hub';
import type { Screen } from './UIManager';

export const LOGO = '/art/radio/calilabs_fm.webp';

/** Keeps `fn` running four times a second while `el` is on the page; stops by itself once it isn't. */
export function ticker(el: HTMLElement, fn: () => void): void {
  let started = false;
  const id = window.setInterval(() => {
    if (!el.isConnected) {
      if (started) window.clearInterval(id);
      return;
    }
    started = true;
    fn();
  }, 250);
  // Never attached at all (a screen thrown away before it showed): stop after a few seconds.
  window.setTimeout(() => !started && window.clearInterval(id), 5000);
}

/** Art for something playing: the song's cover, or the station's logo for talk and adverts. */
export function art(src: string, cls = 'rd-art'): HTMLElement {
  return h('img', { class: cls, src, alt: '', draggable: 'false' });
}

export function kindLabel(n: NowPlaying): string {
  return n.kind === 'ad' ? 'Advert' : n.kind === 'talk' ? 'On the mic' : n.kind === 'ident' ? 'CaliLabs FM' : 'Now playing';
}

/** A slim progress bar with the times either side. `onSeek` makes it a slider (your own music only). */
export function progressBar(get: () => NowPlaying | null, onSeek?: (seconds: number) => void): HTMLElement {
  const fill = h('i', {});
  const at = h('span', { class: 'rd-time' });
  const len = h('span', { class: 'rd-time' });
  const bar = h('div', { class: `rd-bar${onSeek ? ' seek' : ''}`, role: onSeek ? 'slider' : 'progressbar', 'aria-label': 'Position' }, fill);
  const draw = () => {
    const n = get();
    if (!n) return;
    const live = !n.track || n.length <= 0;
    fill.style.width = `${live ? 100 : Math.min(100, (n.at / n.length) * 100)}%`;
    at.textContent = live ? 'LIVE' : clockText(n.at);
    len.textContent = live ? '' : clockText(n.length);
    bar.classList.toggle('live', live);
  };
  if (onSeek) {
    const go = (ev: PointerEvent) => {
      const n = get();
      if (!n || n.length <= 0) return;
      const r = bar.getBoundingClientRect();
      onSeek(Math.max(0, Math.min(1, (ev.clientX - r.left) / r.width)) * n.length);
      draw();
    };
    bar.addEventListener('pointerdown', (ev) => {
      go(ev);
      bar.setPointerCapture(ev.pointerId);
    });
    bar.addEventListener('pointermove', (ev) => bar.hasPointerCapture(ev.pointerId) && go(ev));
  }
  const el = h('div', { class: 'rd-progress' }, at, bar, len);
  draw();
  ticker(el, draw);
  return el;
}

/** A volume slider (0–1). */
export function volume(value: number, set: (v: number) => void, label = 'Volume'): HTMLElement {
  const input = h('input', { type: 'range', min: '0', max: '100', step: '1', value: String(Math.round(value * 100)), 'aria-label': label }) as HTMLInputElement;
  input.addEventListener('input', () => set(Number(input.value) / 100));
  return h('label', { class: 'rd-vol' }, h('span', { text: label }), input);
}

/** A round transport button with a drawn symbol (no painted title: these are controls, not menu buttons). */
export function transport(kind: 'play' | 'pause' | 'next' | 'prev' | 'stop' | 'shuffle' | 'repeat' | 'repeat1', label: string, onClick: () => void, on = false, big = false): HTMLElement {
  return h('button', { class: `rd-tp ${kind}${on ? ' on' : ''}${big ? ' big' : ''}`, 'aria-label': label, title: label, 'aria-pressed': on ? 'true' : 'false', onclick: onClick }, h('i', {}));
}

export function trackRow(t: Track, opts: { playing: boolean; fav: boolean; play: () => void; favourite?: () => void }): HTMLElement {
  return h('div', { class: `rd-row${opts.playing ? ' playing' : ''}` },
    h('button', { class: 'rd-row-main', 'data-nav': true, 'aria-label': `Play ${t.title}`, onclick: opts.play },
      art(t.art, 'rd-thumb'),
      h('span', { class: 'rd-what' }, h('b', { text: t.title }), h('small', { text: `${t.artist} · ${clockText(trackLength(t))}${t.explicit ? ' · E' : ''}` })),
    ),
    opts.favourite ? h('button', { class: `rd-fav${opts.fav ? ' on' : ''}`, 'aria-label': opts.fav ? `Remove ${t.title} from favourites` : `Add ${t.title} to favourites`, 'aria-pressed': opts.fav ? 'true' : 'false', onclick: opts.favourite }, h('i', {})) : null,
  );
}

/**
 * The screen a radio you own opens (its station): power, volume, CaliLabs FM or your own music, the songs, skip.
 * Its state lives on the radio (`save.radio.devices[uid]`), so it carries on where it was while you're out.
 */
export function radioScreen(p: Progress, radio: RadioController, uid: string, close: () => void, saved: () => void): Screen {
  return panelScreen('CaliLabs hi-fi', p, (msg, rebuild) => {
    const d = radio.device(uid);
    const act = (fn: () => void) => () => {
      fn();
      saved();
      rebuild();
    };
    const rows: HTMLElement[] = [];
    const n = radio.deviceNow(uid);
    // The display: kept up to date while it's open (a new song, an advert, Kilowatt on the mic).
    const deck = h('div', { class: `rd-deck${d.on ? ' on' : ''}` });
    const drawDeck = (m: NowPlaying | null) =>
      deck.replaceChildren(
        art(m?.art ?? LOGO, 'rd-deck-art'),
        h('div', { class: 'rd-deck-text' },
          h('small', { text: !d.on ? 'Standby' : d.mode === 'live' ? `CaliLabs FM · 98.4${m && m.kind !== 'song' ? ` · ${kindLabel(m)}` : ''}` : 'My music' }),
          h('b', { text: m ? m.title : 'Off' }),
          h('span', { text: m ? m.sub : 'Turn it on to listen.' }),
        ),
      );
    drawDeck(n);
    let shown = n ? `${n.title}|${n.sub}` : '';
    ticker(deck, () => {
      const m = radio.deviceNow(uid);
      const key = m ? `${m.title}|${m.sub}` : '';
      if (key === shown) return;
      shown = key;
      drawDeck(m);
      deck.parentElement?.querySelectorAll<HTMLElement>('.rd-row[data-track]').forEach((r) => r.classList.toggle('playing', r.dataset.track === m?.track?.id));
    });
    rows.push(deck);
    if (d.on && n) rows.push(progressBar(() => radio.deviceNow(uid)));
    // Power, source, skip.
    rows.push(h('div', { class: 'rd-controls' },
      h('button', { class: `rd-chip${d.on ? ' on' : ''}`, 'aria-pressed': d.on ? 'true' : 'false', onclick: act(() => radio.setDevice(uid, { on: !d.on })) }, d.on ? 'Turn off' : 'Turn on'),
      h('button', { class: `rd-chip${d.mode === 'live' ? ' on' : ''}`, 'aria-pressed': d.mode === 'live' ? 'true' : 'false', onclick: act(() => radio.setDevice(uid, { mode: 'live', on: true })) }, 'CaliLabs FM'),
      h('button', { class: `rd-chip${d.mode === 'tracks' ? ' on' : ''}`, 'aria-pressed': d.mode === 'tracks' ? 'true' : 'false', onclick: act(() => radio.setDevice(uid, { mode: 'tracks', on: true })) }, 'My music'),
    ));
    if (d.on && d.mode === 'tracks')
      rows.push(h('div', { class: 'rd-transport' },
        transport('prev', 'Previous song', act(() => radio.deviceSkip(uid, -1))),
        transport('next', 'Next song', act(() => radio.deviceSkip(uid, 1))),
      ));
    rows.push(volume(d.volume, (v) => {
      radio.setDevice(uid, { volume: v });
      saved();
    }));
    if (radio.earbudsIn() && radio.output() === 'earbuds')
      rows.push(h('p', { class: 'rd-note', text: 'Your CaliPods are playing, so you won’t hear the radio over them. Stop them in the phone’s CaliLabs FM app.' }));
    // Pick a song: your own music only. CaliLabs FM is a live broadcast, so there's nothing to choose there.
    if (d.on && d.mode === 'tracks') {
      rows.push(h('div', { class: 'job-sec', text: 'My music' }));
      for (const t of libraryTracks()) {
        const row = trackRow(t, { playing: n?.track?.id === t.id, fav: false, play: act(() => {
          radio.devicePlay(uid, t.id);
          msg(`Playing ${t.title}.`);
        }) });
        row.dataset.track = t.id;
        rows.push(row);
      }
    } else if (d.on) rows.push(h('p', { class: 'rd-small', text: 'Live on CaliLabs FM: songs, Kilowatt and the adverts as they go out. Switch to My music to pick your own songs.' }));
    return rows;
  }, close);
}
