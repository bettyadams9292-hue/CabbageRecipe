/**
 * CaliLabs FM, the phone app: Live (the station), Library (every song), Favourites and Now Playing. It plays on
 * your CaliPods only (wear them in the Earbuds slot); without them it says so here, in the app, and plays nothing.
 * Live can't be skipped or scrubbed (it's a broadcast); your own music can.
 */
import { h } from '../dom';
import type { RadioController } from '../../controllers/RadioController';
import { libraryTracks } from '../../radio/library';
import { CLIPS, recorded } from '../../radio/clips';
import { art, kindLabel, LOGO, progressBar, ticker, trackRow, transport, volume } from '../radioUI';

export type RadioTab = 'live' | 'library' | 'favourites' | 'now';
export interface RadioAppState {
  tab: RadioTab;
}

export function radioApp(radio: RadioController, state: RadioAppState, rerender: () => void, saved: () => void): HTMLElement {
  const go = (tab: RadioTab) => () => {
    state.tab = tab;
    radio.notice = '';
    rerender();
  };
  const act = (fn: () => void) => () => {
    fn();
    saved();
    rerender();
  };
  const tabs = h('div', { class: 'rd-tabs', role: 'tablist' },
    ...([['live', 'Live'], ['library', 'Library'], ['favourites', 'Favourites'], ['now', 'Now Playing']] as [RadioTab, string][]).map(([id, name]) =>
      h('button', { class: `rd-tab${state.tab === id ? ' on' : ''}`, role: 'tab', 'aria-selected': state.tab === id ? 'true' : 'false', 'data-nav': true, onclick: go(id) }, name)),
  );
  const body: HTMLElement[] = [];
  // Why it won't play (no earbuds): said here, never a browser alert.
  const refusal = radio.personalRefusal();
  const notice = radio.notice || '';
  if (notice) body.push(h('div', { class: 'rd-notice', role: 'status' }, h('img', { src: '/icons/hg/calilabs_fm.webp', alt: '' }), h('span', { text: notice })));

  const mine = radio.personalNow();
  const playingId = mine?.track?.id ?? null;
  const tracksMode = radio.state().personal.mode === 'tracks';

  if (state.tab === 'live') {
    const onAir = isLive(radio);
    const card = h('div', { class: 'rd-live' });
    const fill = () => {
      const n = radio.liveNow();
      const next = radio.upNext();
      card.replaceChildren(
        h('div', { class: 'rd-live-head' }, h('img', { class: 'rd-logo', src: LOGO, alt: 'CaliLabs FM' }), h('span', { class: 'rd-onair' }, h('i', {}), 'LIVE')),
        h('div', { class: 'rd-live-now' },
          art(n.art),
          h('div', { class: 'rd-what' }, h('small', { text: kindLabel(n) }), h('b', { text: n.title }), h('span', { text: n.sub })),
        ),
        next ? h('p', { class: 'rd-next' }, h('small', { text: 'Up next' }), h('span', { text: `${next.title} · ${next.artist}` })) : h('span', {}),
      );
    };
    fill();
    let last = radio.liveNow().title;
    ticker(card, () => {
      const t = radio.liveNow().title;
      if (t !== last) (last = t), fill();
    });
    body.push(card);
    body.push(h('div', { class: 'rd-controls' },
      onAir
        ? h('button', { class: 'rd-chip on', onclick: act(() => radio.stopPersonal()) }, 'Stop listening')
        : h('button', { class: 'rd-chip primary', onclick: act(() => radio.listenLive()) }, 'Listen live'),
    ));
    body.push(volume(radio.personalVolume(), (v) => (radio.setPersonalVolume(v), saved()), 'Earbuds volume'));
    body.push(h('p', { class: 'rd-small', text: `${CLIPS.some((c) => c.voice !== 'instrumental' && recorded(c)) ? 'Presented by Kilowatt. ' : ''}Music by Leeko. The broadcast carries on while you’re away: tune back in and it’s wherever it’s got to.` }));
  } else if (state.tab === 'library' || state.tab === 'favourites') {
    const favs = state.tab === 'favourites';
    const list = libraryTracks().filter((t) => !favs || radio.isFavourite(t.id));
    if (!list.length) body.push(h('p', { class: 'ph-empty', text: favs ? 'No favourites yet. Tap the star by a song in the Library.' : 'No songs on this phone yet.' }));
    else {
      body.push(h('div', { class: 'rd-listhead' },
        h('span', { text: `${list.length} song${list.length === 1 ? '' : 's'}` }),
        h('button', { class: 'rd-chip', onclick: act(() => radio.playTrack(list[0].id, list.map((t) => t.id))) }, 'Play all'),
      ));
      for (const t of list) {
        const row = trackRow(t, {
          playing: tracksMode && playingId === t.id,
          fav: radio.isFavourite(t.id),
          play: act(() => {
            if (radio.playTrack(t.id, list.map((x) => x.id))) state.tab = 'now';
          }),
          favourite: act(() => radio.toggleFavourite(t.id)),
        });
        row.dataset.track = t.id;
        body.push(row);
      }
      // The song playing moves on by itself: keep its row marked.
      const first = body[body.length - 1];
      ticker(first, () => {
        const now = radio.state().personal.mode === 'tracks' ? radio.personalNow()?.track?.id : null;
        first.parentElement?.querySelectorAll<HTMLElement>('.rd-row[data-track]').forEach((r) => r.classList.toggle('playing', r.dataset.track === now));
      });
    }
  } else {
    // Now Playing.
    const n = radio.personalNow();
    const out = radio.output();
    if (!n) {
      body.push(h('div', { class: 'rd-idle' },
        h('img', { class: 'rd-logo big', src: LOGO, alt: 'CaliLabs FM' }),
        h('p', { text: refusal ?? 'Nothing playing. Tune in to CaliLabs FM or pick a song from your Library.' }),
        h('div', { class: 'rd-controls' },
          h('button', { class: 'rd-chip primary', onclick: act(() => radio.listenLive()) }, 'Listen live'),
          h('button', { class: 'rd-chip', onclick: go('library') }, 'Library'),
        ),
      ));
      if (out === 'radio') body.push(h('p', { class: 'rd-small', text: 'You can hear the radio in this room.' }));
    } else {
      const live = isLive(radio);
      const s = radio.state();
      const now = h('div', { class: 'rd-now' });
      const fill = () => {
        const m = radio.personalNow();
        if (!m) return;
        now.replaceChildren(
          art(m.art, 'rd-cover'),
          h('div', { class: 'rd-what big' },
            h('small', { text: live ? `CaliLabs FM · ${kindLabel(m)}` : m.track?.genre ?? '' }),
            h('b', { text: m.title }),
            h('span', { text: m.sub }),
          ),
        );
      };
      fill();
      let last = n.title;
      ticker(now, () => {
        const t = radio.personalNow()?.title;
        if (t && t !== last) (last = t), fill();
      });
      body.push(now);
      body.push(progressBar(() => radio.personalNow(), live ? undefined : (sec) => (radio.seekTo(sec), saved())));
      if (live)
        body.push(h('div', { class: 'rd-transport' },
          h('span', { class: 'rd-onair' }, h('i', {}), 'LIVE'),
          transport('stop', 'Stop listening', act(() => radio.stopPersonal()), false, true),
        ));
      else {
        const fav = n.track ? radio.isFavourite(n.track.id) : false;
        body.push(h('div', { class: 'rd-transport' },
          transport('shuffle', s.shuffle ? 'Shuffle on' : 'Shuffle off', act(() => radio.setShuffle(!s.shuffle)), s.shuffle),
          transport('prev', 'Previous', act(() => radio.prev())),
          transport(n.paused ? 'play' : 'pause', n.paused ? 'Play' : 'Pause', act(() => radio.togglePause()), false, true),
          transport('next', 'Next', act(() => radio.next())),
          transport(s.repeat === 'one' ? 'repeat1' : 'repeat', s.repeat === 'off' ? 'Repeat off' : s.repeat === 'all' ? 'Repeat all' : 'Repeat one', act(() => radio.setRepeat(s.repeat === 'off' ? 'all' : s.repeat === 'all' ? 'one' : 'off')), s.repeat !== 'off'),
        ));
        if (n.track)
          body.push(h('div', { class: 'rd-controls' },
            h('button', { class: `rd-chip${fav ? ' on' : ''}`, 'aria-pressed': fav ? 'true' : 'false', onclick: act(() => radio.toggleFavourite(n.track!.id)) }, fav ? 'In favourites' : 'Add to favourites'),
            h('button', { class: 'rd-chip', onclick: act(() => radio.stopPersonal()) }, 'Stop'),
          ));
      }
      body.push(volume(radio.personalVolume(), (v) => (radio.setPersonalVolume(v), saved()), 'Earbuds volume'));
      body.push(h('p', { class: 'rd-device' }, h('img', { src: '/icons/hg/calilabs_fm.webp', alt: '' }), h('span', { text: 'Playing on your CaliPods' })));
    }
  }
  return h('div', { class: 'rd-app' }, tabs, h('div', { class: `rd-pane tab-${state.tab}` }, ...body));
}

const isLive = (radio: RadioController) => radio.state().personal.mode === 'live' && radio.earbudsIn();
