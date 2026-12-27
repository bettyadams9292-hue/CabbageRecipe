/**
 * Surf, the phone's web browser, and the town's web: Bong (the search engine and home page), GraftWiki, Wrongmove,
 * the Brack Evening Echo, CaliLabs FM, Duber and the Brack Metro. Every page is drawn from the game itself (the
 * wiki's articles, the property list and today's prices, the stories of what you've done, the station's running
 * order, the fares), so nothing on the web is out of step with the town.
 *
 * Upright, the toolbar is at the bottom with the address in the middle, like a phone's browser; on an unfolded Duo
 * (wider than tall) it runs along the top like a desktop's, and sites lay themselves out across both halves.
 * Pages load behind a progress line and fade in; back and forward keep their history and where you'd scrolled to.
 */
import { BOSSES } from '../../ai/bosses';
import type { RadioController } from '../../controllers/RadioController';
import { PROPERTY_LIST, PROPERTIES, PROP_CATS, PROP_CAT_LABELS, TIER_LABELS, marketIndex, monthAt, valueNow, type PropCat, type PropertyDef } from '../../realty/catalogue';
import { owns } from '../../realty/portfolio';
import { TRACKS, rotationTracks } from '../../radio/library';
import type { Progress } from '../../progress/Progress';
import { APP, installed, type AppKey } from '../../progress/phoneApps';
import { CRIME_NAME } from '../../progress/record';
import { FARE_BASE, FARE_PER_ZONE, STATIONS } from '../../travel/subway';
import { clockOf, dayName, dayOf, timeText } from '../../world/clock';
import { h } from '../dom';
import { CAB_FLAG, CAB_PER_MILE } from '../hub';
import { ARTICLES, wikiApp, type WikiDeps, type WikiPage } from './wikiApp';

export interface BrowserDeps {
  progress(): Progress;
  wiki: WikiDeps;
  radio(): RadioController;
  /** Open one of the phone's apps (or its page in CaliStore if it isn't on the phone). */
  openApp(id: AppKey): void;
  sound(kind: 'tap'): void;
}

interface Visit {
  url: string;
  scroll: number;
}

export interface BrowserState {
  history: Visit[];
  at: number;
  /** GraftWiki's own bits: the controller tab picked, the search box. */
  wiki: { device?: import('../moveList').Device; q?: string };
  /** Wrongmove's category tab. */
  homes?: PropCat | 'all';
}

export function newBrowser(url = HOME): BrowserState {
  return { history: [{ url, scroll: 0 }], at: 0, wiki: {} };
}

export const HOME = 'bong.co.uk';
const money = (n: number) => `£${Math.round(n).toLocaleString('en-GB')}`;
const ICON = (f: string) => `/icons/hg/${f}.webp`;

/** The sites on Bong's front page, in order. */
export const FAVOURITES: { url: string; name: string; mark: string; bg: string; fg: string; icon?: string }[] = [
  { url: 'graftwiki.co.uk', name: 'GraftWiki', mark: 'W', bg: '#ffffff', fg: '#202122' },
  { url: 'brackecho.co.uk', name: 'Evening Echo', mark: 'E', bg: '#b3121b', fg: '#ffffff' },
  { url: 'wrongmove.co.uk', name: 'Wrongmove', mark: 'w', bg: '#0f7b5f', fg: '#ffffff' },
  { url: 'calilabs.fm', name: 'CaliLabs FM', mark: 'FM', bg: '#141416', fg: '#ffffff', icon: 'calilabs_fm' },
  { url: 'duber.co.uk', name: 'Duber', mark: 'D', bg: '#000000', fg: '#ffffff' },
  { url: 'brackmetro.gov.uk', name: 'Brack Metro', mark: 'M', bg: '#1d3f8f', fg: '#ffffff' },
];

const SITE_NAME: Record<string, string> = { 'bong.co.uk': 'Bong', ...Object.fromEntries(FAVOURITES.map((f) => [f.url, f.name])) };

/** Domain and path of a url ("graftwiki.co.uk/wiki/heat" → ["graftwiki.co.uk", "wiki/heat"]). */
export function splitUrl(url: string): [string, string] {
  const u = url.replace(/^https?:\/\//, '').replace(/^www\./, '');
  const i = u.indexOf('/');
  return i < 0 ? [u.toLowerCase(), ''] : [u.slice(0, i).toLowerCase(), u.slice(i + 1)];
}

/** What you typed in the address bar: a site if it looks like one, otherwise a Bong search. */
export function typed(text: string): string {
  const t = text.trim();
  if (!t) return HOME;
  if (!/\s/.test(t) && /^[a-z0-9-]+(\.[a-z0-9-]+)+(\/.*)?$/i.test(t.replace(/^https?:\/\//, ''))) return t.replace(/^https?:\/\//, '');
  return `${HOME}/search?q=${encodeURIComponent(t)}`;
}

// ---- search ---------------------------------------------------------------------------------------

export interface Hit {
  url: string;
  title: string;
  snippet: string;
  site: string;
}

/** Everything Bong knows about: the sites, every wiki article, every property, every song, today's stories. */
export function searchIndex(p: Progress): (Hit & { words: string })[] {
  const out: (Hit & { words: string })[] = [];
  const add = (url: string, title: string, snippet: string, words = '') => out.push({ url, title, snippet, site: splitUrl(url)[0], words: `${title} ${snippet} ${words}`.toLowerCase() });
  add('graftwiki.co.uk', 'GraftWiki, the street encyclopedia', 'How to fight, get about and get by: every control, move and system explained.', 'wiki help how guide controls');
  for (const a of ARTICLES) add(`graftwiki.co.uk/wiki/${a.id}`, `${a.title} - GraftWiki`, a.blurb, a.id);
  add('wrongmove.co.uk', 'Wrongmove: houses, flats and mansions for sale in Brack', `${PROPERTY_LIST.length} homes for sale, from studio flats to gated mansions.`, 'property house flat buy rent estate agent home mansion');
  for (const d of PROPERTY_LIST) add(`wrongmove.co.uk/property/${d.id}`, `${d.name}, ${d.locality} - Wrongmove`, `${d.type}, ${d.beds ? `${d.beds} bed` : 'studio'}. ${money(valueNow(d, p.save.playTime))}. ${d.blurb}`, `${d.cat} ${d.area}`);
  add('brackecho.co.uk', 'Brack Evening Echo: news from round here', 'The latest from the streets, the courts and the property market.', 'news paper echo police crime');
  for (const s of stories(p)) add(`brackecho.co.uk/${s.id}`, `${s.head} - Evening Echo`, s.stand, s.words);
  add('calilabs.fm', 'CaliLabs FM: the sound of the streets', 'Live with Kilowatt, and every Leeko track on demand.', 'radio music kilowatt leeko songs station');
  for (const t of TRACKS) add('calilabs.fm', `${t.title} by ${t.artist} - CaliLabs FM`, `${t.genre}${t.explicit ? ', explicit' : ''}. ${t.radio ? 'On the CaliLabs FM rotation.' : 'In the library.'}`, 'song track music');
  add('duber.co.uk', 'Duber: a cab to your door', `On the meter: ${money2(CAB_FLAG)} to start, ${money2(CAB_PER_MILE)} a mile. Home is on us.`, 'cab taxi ride travel fare uber');
  add('brackmetro.gov.uk', 'Brack Metro: stations, fares and opening', `${STATIONS.length} stations from Tanner Road to the Deep Line. Pay as you board.`, 'metro subway train tube underground station fare');
  for (const st of STATIONS) add('brackmetro.gov.uk', `${st.name} station - Brack Metro`, `Zone ${st.zone}. ${p.save.flags[st.opens] ? 'Open.' : 'Shut for now.'}`, 'metro station train');
  return out;
}

const money2 = (n: number) => `£${n.toFixed(2)}`;

/** Bong's answer to a search: every word must be somewhere in the result. Best titles first. */
export function search(p: Progress, q: string): Hit[] {
  const words = q.toLowerCase().split(/[^a-z0-9£']+/).filter((w) => w.length > 1);
  if (!words.length) return [];
  const all = searchIndex(p).filter((e) => words.every((w) => e.words.includes(w)));
  const score = (e: Hit) => words.filter((w) => e.title.toLowerCase().includes(w)).length;
  const seen = new Set<string>();
  return all
    .sort((a, b) => score(b) - score(a))
    .filter((e) => (seen.has(e.title) ? false : (seen.add(e.title), true)))
    .slice(0, 20);
}

// ---- the Evening Echo: stories from what's happened --------------------------------------------------

export interface Story {
  id: string;
  head: string;
  stand: string;
  body: string[];
  tag: string;
  words: string;
}

/** Today's paper, from the save: the bosses, the heat, the market, the station. Same save, same stories. */
export function stories(p: Progress): Story[] {
  const s = p.save;
  const out: Story[] = [];
  const bosses = Object.values(BOSSES);
  const beaten = bosses.filter((b) => s.flags[b.flag]);
  const next = bosses.find((b) => !s.flags[b.flag]);
  const last = beaten[beaten.length - 1];
  if (last)
    out.push({
      id: `floored-${last.id}`, tag: 'Crime', words: `${last.name} ${last.title} ${last.district} boss`,
      head: `${last.title} floored: ${last.district} wakes up under new management`,
      stand: `${last.name}, who ran ${last.district} for years, was put down in front of half the street.`,
      body: [
        `Witnesses say ${last.name}, known locally as ${last.title}, was beaten in a fight that lasted minutes. Nobody has come forward to say who did it, and nobody is likely to.`,
        `Shopkeepers on ${last.district} said things had been quieter since. One, who did not want to be named, said: “Different face, same street.”`,
      ],
    });
  if (next)
    out.push({
      id: `grip-${next.id}`, tag: 'Crime', words: `${next.name} ${next.title} ${next.district}`,
      head: `${next.district} on edge as ${next.title} tightens his grip`,
      stand: `Traders on ${next.district} say they’re paying ${next.name} to keep their windows in.`,
      body: [
        `Business owners on ${next.district} have told the Echo they hand over cash every week to men working for ${next.name}. Police say they have had no complaints.`,
        `“You pay or you get a visit,” one said. “Everyone knows who he is. Nobody’s stood up to him.”`,
      ],
    });
  // The hottest district for the police.
  const hot = Object.entries(s.districtHeat ?? {}).sort((a, b) => b[1].police - a[1].police)[0];
  if (hot && hot[1].police >= 30)
    out.push({
      id: 'patrols', tag: 'Police', words: `police patrols ${hot[0]} heat`,
      head: `Police step up patrols in ${hot[0]}`,
      stand: `Extra officers on foot after a run of incidents. “We know who we’re looking for,” says a spokesman.`,
      body: [`Brack Police have put more officers on the streets of ${hot[0]} after what they called “a pattern of offending”. Residents are asked to report anything suspicious.`],
    });
  const crimes = s.record.filter((r) => r.crime === 'mugging');
  if (crimes.length >= 2) {
    const where = crimes[crimes.length - 1].district;
    out.push({
      id: 'muggings', tag: 'Crime', words: `mugging muggings ${where} ${CRIME_NAME.mugging}`,
      head: `Spate of street robberies in ${where}`,
      stand: `${crimes.length} people robbed in the street. Police warn: keep your phone in your pocket.`,
      body: [`Victims say they were approached by a lone man who asked for their valuables. Several handed them over; some did not, and came off worse.`],
    });
  }
  // The property market, from the same index Wrongmove prices by.
  const m = monthAt(s.playTime);
  const prime = marketIndex('prime', m);
  const budget = marketIndex('budget', m);
  out.push({
    id: 'market', tag: 'Property', words: 'house prices property market ashcombe wrongmove',
    head: Math.abs(prime - 1) < 0.01 ? 'Ashcombe Park prices hold steady: is now the time to buy?' : prime > 1 ? `Ashcombe Park prices up ${Math.round((prime - 1) * 100)}% as buyers pile in` : `Ashcombe Park prices down ${Math.round((1 - prime) * 100)}%: is now the time to buy?`,
    stand: Math.abs(budget - 1) < 0.01 ? 'Estate homes holding their value, says Wrongmove.' : `Estate homes ${budget > 1 ? 'up' : 'down'} ${Math.abs(Math.round((budget - 1) * 100))}% on the year, says Wrongmove.`,
    body: [`Wrongmove’s figures show the gated roads of Ashcombe Park moving ${prime >= 1 ? 'up' : 'down'}, while terraces and flats on the estates ${budget >= 1 ? 'hold their value' : 'slip back'}.`, 'Every home for sale is on wrongmove.co.uk.'],
  });
  const day = dayOf(clockOf(p));
  out.push({
    id: 'weekend', tag: 'What’s on', words: 'match day football payday friday saturday what on',
    head: (day - 1) % 7 === 4 ? 'Payday Friday: the High Street gets ready for a busy one' : (day - 1) % 7 === 5 ? 'Match day: fans urged to behave round Kirkgate' : 'Happy hour back at Weatherspoons, five till seven',
    stand: 'Our guide to the week in Brack.',
    body: ['Payday Friday brings the crowds to the shopping streets. Saturday is match day round Kirkgate. Sunday mornings, the town is dead.'],
  });
  const songs = rotationTracks();
  if (songs.length)
    out.push({
      id: 'leeko', tag: 'Music', words: 'leeko music calilabs fm kilowatt',
      head: `Brack’s own Leeko: ${songs.length} tracks on CaliLabs FM`,
      stand: 'Kilowatt’s station has the local lad on all day.',
      body: [`From ${songs[0].title} to ${songs[songs.length - 1].title}, Leeko’s tracks are on CaliLabs FM round the clock. Listen live at calilabs.fm or in the app.`],
    });
  return out;
}

// ---- the browser ------------------------------------------------------------------------------------

export interface BrowserView {
  el: HTMLElement;
  /** Back a page; false if there's nowhere to go back to. */
  back(): boolean;
  go(url: string): void;
}

export function browserApp(d: BrowserDeps, state: BrowserState): BrowserView {
  const progress = h('span', { class: 'sf-progress' });
  const page = h('div', { class: 'sf-page' });
  const view = h('div', { class: 'sf-view' }, page);
  const lock = h('span', { class: 'sf-lock', 'aria-hidden': 'true' });
  const where = h('span', { class: 'sf-where' });
  const field = h('input', { class: 'sf-field', type: 'search', enterkeyhint: 'go', autocomplete: 'off', spellcheck: 'false', 'aria-label': 'Search or enter website name' }) as HTMLInputElement;
  const suggest = h('div', { class: 'sf-suggest' });
  const btn = (cls: string, label: string, onclick: () => void) => {
    const b = h('button', { class: `sf-btn ${cls}`, 'aria-label': label, onclick });
    b.append(icon(TOOL[cls]));
    return b;
  };
  const backBtn = btn('back', 'Back', () => back());
  const fwdBtn = btn('fwd', 'Forward', () => forward());
  const reloadBtn = btn('reload', 'Reload', () => load(state.history[state.at].url, false));
  const homeBtn = btn('home', 'Bong home', () => go(HOME));
  const pill = h('div', { class: 'sf-pill', role: 'button', tabindex: '0', onclick: () => edit(true) }, lock, where, reloadBtn, field, progress);
  const bar = h('div', { class: 'sf-bar' }, backBtn, fwdBtn, pill, homeBtn);
  const root = h('div', { class: 'sf' }, view, bar, suggest);
  let timer = 0;

  const cur = () => state.history[state.at];
  const syncChrome = () => {
    const [dom] = splitUrl(cur().url);
    where.textContent = dom;
    backBtn.toggleAttribute('disabled', state.at === 0);
    fwdBtn.toggleAttribute('disabled', state.at >= state.history.length - 1);
  };

  function edit(on: boolean): void {
    root.classList.toggle('editing', on);
    if (on) {
      field.value = cur().url === HOME ? '' : cur().url;
      field.placeholder = 'Search or enter website name';
      fillSuggest('');
      requestAnimationFrame(() => {
        field.focus();
        field.select();
      });
    } else field.blur();
  }
  function fillSuggest(q: string): void {
    const qq = q.toLowerCase().trim();
    const sites = FAVOURITES.filter((f) => !qq || f.name.toLowerCase().includes(qq) || f.url.includes(qq));
    const hits = qq.length > 1 ? search(d.progress(), qq).slice(0, 4) : [];
    suggest.replaceChildren(
      ...(qq ? [h('button', { class: 'sf-sug search', onclick: () => submit(q) }, h('i', {}), h('span', { text: `Search Bong for “${q.trim()}”` }))] : []),
      ...sites.map((f) => h('button', { class: 'sf-sug', onclick: () => (edit(false), go(f.url)) }, fav(f, 'mini'), h('span', {}, h('b', { text: f.name }), h('small', { text: f.url })))),
      ...hits.map((x) => h('button', { class: 'sf-sug', onclick: () => (edit(false), go(x.url)) }, h('i', { class: 'doc' }), h('span', {}, h('b', { text: x.title }), h('small', { text: x.url })))),
    );
  }
  const submit = (q: string) => {
    edit(false);
    go(typed(q));
  };
  field.addEventListener('input', () => fillSuggest(field.value));
  field.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') submit(field.value);
    if (e.key === 'Escape') edit(false);
    e.stopPropagation();
  });
  field.addEventListener('blur', () => setTimeout(() => root.classList.contains('editing') && document.activeElement !== field && edit(false), 180));

  /** Load the page at `url` behind the progress line, then fade it in. */
  function load(url: string, fresh: boolean): void {
    clearTimeout(timer);
    cur().scroll = view.scrollTop;
    if (fresh) {
      state.history = state.history.slice(0, state.at + 1);
      state.history.push({ url, scroll: 0 });
      if (state.history.length > 40) state.history.shift();
      state.at = state.history.length - 1;
    }
    syncChrome();
    root.classList.add('loading');
    progress.classList.remove('done');
    progress.style.transition = 'none';
    progress.style.width = '0';
    void progress.offsetWidth;
    progress.style.transition = '';
    progress.style.width = '72%';
    // A little longer for a bigger page, never the same twice running.
    const ms = 260 + (url.length * 37) % 300;
    timer = window.setTimeout(() => {
      draw(true);
      progress.style.width = '100%';
      progress.classList.add('done');
      root.classList.remove('loading');
    }, ms);
  }
  function draw(fade: boolean): void {
    const v = cur();
    const next = render(v.url);
    page.replaceChildren(next);
    page.dataset.site = splitUrl(v.url)[0];
    view.scrollTop = v.scroll;
    if (fade) {
      page.classList.remove('in');
      void page.offsetWidth;
      page.classList.add('in');
    }
  }
  function go(url: string): void {
    d.sound('tap');
    load(url, true);
  }
  function back(): boolean {
    if (root.classList.contains('editing')) {
      edit(false);
      return true;
    }
    if (state.at === 0) return false;
    cur().scroll = view.scrollTop;
    state.at--;
    load(cur().url, false);
    return true;
  }
  function forward(): void {
    if (state.at >= state.history.length - 1) return;
    cur().scroll = view.scrollTop;
    state.at++;
    load(cur().url, false);
  }

  const a = (url: string, ...kids: (HTMLElement | string)[]) => h('a', { href: '#', class: 'sf-a', onclick: (e: Event) => (e.preventDefault(), go(url)) }, ...kids);

  function render(url: string): HTMLElement {
    const [dom, path] = splitUrl(url);
    const p = d.progress();
    if (dom === 'bong.co.uk') return path.startsWith('search') ? results(p, decodeURIComponent((path.split('q=')[1] ?? '').replace(/\+/g, ' '))) : bongHome(p);
    if (dom === 'graftwiki.co.uk') return wiki(path);
    if (dom === 'wrongmove.co.uk') return path.startsWith('property/') ? listing(p, path.slice(9)) : homes(p);
    if (dom === 'brackecho.co.uk') return path ? story(p, path) : echo(p);
    if (dom === 'calilabs.fm') return fm();
    if (dom === 'duber.co.uk') return duber();
    if (dom === 'brackmetro.gov.uk') return metro(p);
    return notFound(dom);
  }

  // ---- Bong ----
  function bongLogo(big = true): HTMLElement {
    return h('span', { class: `gg-logo${big ? ' big' : ''}`, 'aria-label': 'Bong' }, ...'Bong'.split('').map((c, i) => h('b', { class: `c${i}`, text: c })));
  }
  function searchBox(value = ''): HTMLElement {
    const input = h('input', { class: 'gg-input', type: 'search', placeholder: 'Search or type a web address', value, enterkeyhint: 'search', 'aria-label': 'Search' }) as HTMLInputElement;
    input.addEventListener('keydown', (e) => {
      e.stopPropagation();
      if (e.key === 'Enter') submit(input.value);
    });
    return h('form', { class: 'gg-box', onsubmit: (e: Event) => (e.preventDefault(), submit(input.value)) }, h('i', {}), input);
  }
  function bongHome(p: Progress): HTMLElement {
    const top = stories(p)[0];
    const c = clockOf(p);
    return h('div', { class: 'gg-home' },
      bongLogo(),
      h('p', { class: 'gg-tag', text: 'Search the town' }),
      searchBox(),
      h('div', { class: 'gg-favs' }, ...FAVOURITES.map((f) => h('button', { class: 'gg-fav', onclick: () => go(f.url) }, fav(f), h('span', { text: f.name })))),
      top ? h('button', { class: 'gg-card', onclick: () => go(`brackecho.co.uk/${top.id}`) },
        h('span', { class: 'gg-card-src' }, fav(FAVOURITES[1], 'mini'), h('span', { text: `Evening Echo · ${dayName(c)} ${timeText(c)}` })),
        h('b', { text: top.head }),
        h('span', { text: top.stand }),
      ) : null,
      h('p', { class: 'gg-foot', text: 'Brack, United Kingdom' }),
    );
  }
  function results(p: Progress, q: string): HTMLElement {
    const hits = search(p, q);
    return h('div', { class: 'gg-results' },
      h('div', { class: 'gg-rhead' }, h('button', { class: 'gg-mini', onclick: () => go(HOME), 'aria-label': 'Bong home' }, bongLogo(false)), searchBox(q)),
      h('p', { class: 'gg-count', text: hits.length ? `About ${hits.length} result${hits.length === 1 ? '' : 's'} (0.${2 + (q.length % 6)}${q.length % 10} seconds)` : '' }),
      ...(hits.length
        ? hits.map((x) => h('div', { class: 'gg-hit' },
            h('span', { class: 'gg-site' }, fav(FAVOURITES.find((f) => f.url === x.site) ?? FAVOURITES[0], 'mini'), h('span', {}, h('b', { text: SITE_NAME[x.site] ?? x.site }), h('small', { text: x.url.replace('/', ' › ').replace(/\//g, ' › ') }))),
            a(x.url, h('span', { class: 'gg-title', text: x.title })),
            h('p', { text: x.snippet }),
          ))
        : [h('div', { class: 'gg-none' }, h('b', { text: `Your search, “${q}”, didn’t match anything.` }), h('p', { text: 'Try fewer words, or one of these:' }),
            h('div', { class: 'gg-try' }, ...['heat', 'jobs', 'flats', 'Leeko', 'metro', 'controls'].map((t) => h('button', { onclick: () => go(typed(t)), text: t }))))]),
    );
  }

  // ---- GraftWiki ----
  function wiki(path: string): HTMLElement {
    const id = (path.startsWith('wiki/') ? path.slice(5) : '') as WikiPage;
    const page: WikiPage = id && ARTICLES.some((x) => x.id === id) ? id : 'index';
    const goWiki = (pg: WikiPage) => go(pg === 'index' ? 'graftwiki.co.uk' : `graftwiki.co.uk/wiki/${pg}`);
    const main = h('div', { class: 'wk-main' }, wikiApp(d.wiki, page, goWiki, state.wiki));
    if (page === 'index') return h('div', { class: 'wk-site index' }, main);
    // An article: on a wide screen the contents sit down the left page and the article on the right.
    const side = h('nav', { class: 'wk-side', 'aria-label': 'Contents' },
      h('b', { class: 'wk-side-h', text: 'Contents' }),
      ...ARTICLES.map((x) => h('a', { href: '#', class: `wk-side-a${x.id === page ? ' on' : ''}`, onclick: (e: Event) => (e.preventDefault(), goWiki(x.id)) }, h('b', { text: x.title }), h('span', { text: x.blurb }))),
    );
    return h('div', { class: 'wk-site' }, side, main);
  }

  // ---- Wrongmove ----
  function photo(dp: PropertyDef, big = false): HTMLElement {
    // No listing photos yet (asset sheet): a drawn card in the tier's colours with the kind of home.
    return h('div', { class: `wm-photo t-${dp.tier} c-${dp.cat}${big ? ' big' : ''}` }, h('img', { src: ICON(dp.cat === 'mansion' ? 'house' : dp.cat === 'house' ? 'house_semi' : 'tower_block'), alt: '' }), h('span', { text: dp.type }));
  }
  function homes(p: Progress): HTMLElement {
    const cat = state.homes ?? 'all';
    const list = PROPERTY_LIST.filter((x) => cat === 'all' || x.cat === cat).sort((x, y) => valueNow(x, p.save.playTime) - valueNow(y, p.save.playTime));
    const tabs = h('div', { class: 'wm-tabs' }, ...(['all', ...PROP_CATS] as const).map((c) =>
      h('button', { class: `wm-tab${c === cat ? ' on' : ''}`, onclick: () => ((state.homes = c), draw(false)), text: c === 'all' ? 'All' : PROP_CAT_LABELS[c] })));
    return h('div', { class: 'wm' },
      h('header', { class: 'wm-top' }, h('b', { class: 'wm-logo', text: 'wrongmove' }), h('span', { text: 'Find your happy. Or your next earner.' })),
      h('div', { class: 'wm-hero' }, h('b', { text: `${list.length} home${list.length === 1 ? '' : 's'} for sale in Brack` }), h('span', { text: 'Prices today. Viewings at our office or from your home computer.' })),
      tabs,
      h('div', { class: 'wm-list' }, ...list.map((x) => {
        const mine = owns(p.save, x.id);
        return h('button', { class: `wm-card${mine ? ' mine' : ''}`, onclick: () => go(`wrongmove.co.uk/property/${x.id}`) },
          photo(x),
          h('div', { class: 'wm-info' },
            h('b', { class: 'wm-price', text: money(valueNow(x, p.save.playTime)) }),
            h('span', { class: 'wm-name', text: x.name }),
            h('span', { class: 'wm-meta', text: `${x.beds ? `${x.beds} bed` : 'Studio'} · ${x.baths} bath · ${x.sqft.toLocaleString('en-GB')} sq ft · ${x.locality}` }),
            mine ? h('span', { class: 'wm-badge', text: 'Yours' }) : h('span', { class: 'wm-tier', text: TIER_LABELS[x.tier] }),
          ),
        );
      })),
    );
  }
  function listing(p: Progress, id: string): HTMLElement {
    const x = PROPERTIES[id];
    if (!x) return notFound(`wrongmove.co.uk/property/${id}`);
    const mine = owns(p.save, x.id);
    const v = valueNow(x, p.save.playTime);
    const change = v / x.price - 1;
    return h('div', { class: 'wm' },
      h('header', { class: 'wm-top' }, h('b', { class: 'wm-logo', text: 'wrongmove' }), a('wrongmove.co.uk', '‹ All homes')),
      h('div', { class: 'wm-detail' },
        photo(x, true),
        h('div', { class: 'wm-dinfo' },
          h('b', { class: 'wm-price big', text: money(v) }),
          h('span', { class: `wm-move ${change >= 0 ? 'up' : 'down'}`, text: `${change >= 0 ? '▲' : '▼'} ${Math.abs(Math.round(change * 100))}% since listed at ${money(x.price)}` }),
          h('h1', { text: x.name }),
          h('p', { class: 'wm-meta', text: `${x.type}, ${x.locality}` }),
          h('div', { class: 'wm-facts' },
            ...[['Bedrooms', x.beds ? String(x.beds) : 'Studio'], ['Bathrooms', String(x.baths)], ['Size', `${x.sqft.toLocaleString('en-GB')} sq ft`], ['Outside', x.garden ? { yard: 'Yard', garden: 'Garden', grounds: 'Grounds' }[x.garden] : 'None'], ['Stairs', x.stairs ? 'Yes' : 'No'], ['Gated', x.gated ? 'Yes' : 'No']]
              .map(([k, val]) => h('div', {}, h('span', { text: k }), h('b', { text: val })))),
          h('p', { class: 'wm-blurb', text: x.blurb }),
          h('p', { class: mine ? 'wm-note mine' : 'wm-note', text: mine ? 'This one’s yours. Manage it at our office or from your home computer.' : 'To view or buy, visit Wrongmove’s office or use the computer at home.' }),
        ),
      ),
    );
  }

  // ---- the Evening Echo ----
  function mast(): HTMLElement {
    const c = clockOf(d.progress());
    return h('header', { class: 'ec-mast' }, h('button', { class: 'ec-name', onclick: () => go('brackecho.co.uk') }, h('small', { text: 'Brack' }), h('b', { text: 'Evening Echo' })), h('span', { class: 'ec-date', text: `${dayName(c)}, day ${dayOf(c)} · ${timeText(c)}` }));
  }
  function echo(p: Progress): HTMLElement {
    const all = stories(p);
    const [lead, ...rest] = all;
    return h('div', { class: 'ec' }, mast(),
      lead ? h('button', { class: 'ec-lead', onclick: () => go(`brackecho.co.uk/${lead.id}`) }, h('span', { class: 'ec-tag', text: lead.tag }), h('b', { text: lead.head }), h('p', { text: lead.stand })) : null,
      h('div', { class: 'ec-grid' }, ...rest.map((s) => h('button', { class: 'ec-item', onclick: () => go(`brackecho.co.uk/${s.id}`) }, h('span', { class: 'ec-tag', text: s.tag }), h('b', { text: s.head }), h('p', { text: s.stand })))),
    );
  }
  function story(p: Progress, id: string): HTMLElement {
    const s = stories(p).find((x) => x.id === id);
    if (!s) return h('div', { class: 'ec' }, mast(), h('div', { class: 'ec-gone' }, h('b', { text: 'This story has been taken down.' }), a('brackecho.co.uk', 'Today’s news')));
    return h('div', { class: 'ec' }, mast(), h('article', { class: 'ec-story' }, h('span', { class: 'ec-tag', text: s.tag }), h('h1', { text: s.head }), h('p', { class: 'ec-stand', text: s.stand }), h('p', { class: 'ec-by', text: `By our ${s.tag === 'Crime' || s.tag === 'Police' ? 'crime' : s.tag === 'Property' ? 'property' : s.tag === 'Music' ? 'music' : 'news'} reporter` }), ...s.body.map((t) => h('p', { text: t })), a('brackecho.co.uk', '‹ More news')));
  }

  // ---- CaliLabs FM ----
  const appButton = (id: AppKey) => {
    const on = installed(d.progress(), id);
    return h('button', { class: 'sf-appbtn', onclick: () => d.openApp(id) }, h('img', { src: ICON(APP[id].icon), alt: '' }), h('span', { text: on ? `Open in ${APP[id].name}` : `Get ${APP[id].name} on CaliStore` }));
  };
  function fm(): HTMLElement {
    const r = d.radio();
    const now = r.liveNow();
    const next = r.upNext();
    return h('div', { class: 'fm' },
      h('header', { class: 'fm-top' }, h('img', { src: ICON('calilabs_fm'), alt: '' }), h('b', { text: 'CaliLabs FM' }), h('span', { class: 'fm-live' }, h('i', {}), 'Live')),
      h('div', { class: 'fm-now' },
        h('img', { class: 'fm-art', src: now.art, alt: '' }),
        h('div', {}, h('small', { text: 'On air now' }), h('b', { text: now.title }), h('span', { text: now.sub }), next ? h('span', { class: 'fm-next', text: `Up next: ${next.title}` }) : null),
      ),
      appButton('radio'),
      h('h2', { class: 'fm-h', text: 'The music' }),
      h('div', { class: 'fm-tracks' }, ...TRACKS.map((t) => h('div', { class: 'fm-track' }, h('img', { src: t.art, alt: '', loading: 'lazy' }), h('div', {}, h('b', { text: t.title }), h('span', { text: `${t.artist} · ${t.genre}${t.explicit ? ' · E' : ''}` }))))),
      h('p', { class: 'fm-foot', text: 'Presented by Kilowatt. Music by Leeko. Wear CaliPods to listen anywhere.' }),
    );
  }

  // ---- Duber ----
  function duber(): HTMLElement {
    const rows: [string, string][] = [['To start', money2(CAB_FLAG)], ['A mile', money2(CAB_PER_MILE)], ['Across town', 'about £5–£19'], ['Home', 'Free, always']];
    return h('div', { class: 'db' },
      h('header', { class: 'db-top' }, h('b', { text: 'Duber' })),
      h('div', { class: 'db-hero' }, h('b', { text: 'Go anywhere in Brack.' }), h('span', { text: 'A cab to your door, on the meter, booked in seconds.' }), appButton('cabs')),
      h('h2', { class: 'db-h', text: 'Fares' }),
      h('div', { class: 'db-fares' }, ...rows.map(([k, v]) => h('div', {}, h('span', { text: k }), h('b', { text: v })))),
      h('p', { class: 'db-small', text: 'Fares are worked out from where you’re picked up. Get the app, pick a stop, and you’re there.' }),
    );
  }

  // ---- Brack Metro ----
  function metro(p: Progress): HTMLElement {
    return h('div', { class: 'mt' },
      h('header', { class: 'mt-top' }, h('span', { class: 'mt-roundel' }, h('i', {})), h('b', { text: 'Brack Metro' })),
      h('p', { class: 'mt-lead', text: 'One line, end to end. No barriers: pay as you board, cash or card.' }),
      h('ol', { class: 'mt-line' }, ...STATIONS.map((st) => {
        const open = !!p.save.flags[st.opens];
        return h('li', { class: open ? 'open' : 'shut' }, h('i', {}), h('div', {}, h('b', { text: st.name }), h('span', { text: `Zone ${st.zone} · ${open ? 'Open' : 'Shut till its district’s sorted'}` })));
      })),
      h('h2', { class: 'mt-h', text: 'Fares' }),
      h('p', { class: 'mt-small', text: `${money2(FARE_BASE)} a ride, plus ${money2(FARE_PER_ZONE)} for each zone you cross. Trains every minute and a half.` }),
    );
  }

  function notFound(dom: string): HTMLElement {
    return h('div', { class: 'sf-404' }, h('b', { text: 'Surf can’t open the page' }), h('p', { text: `Surf can’t find the server at “${dom}”.` }), h('button', { class: 'sf-appbtn plain', onclick: () => go(typed(dom.replace(/\.(co\.uk|com|fm|gov\.uk)$/, ''))) }, h('span', { text: 'Search Bong instead' })));
  }

  syncChrome();
  draw(true);
  return { el: root, back, go };
}

/** Toolbar glyphs, drawn as a phone's browser draws them (24×24, stroked). */
const TOOL: Record<string, string> = {
  back: 'M15 4.5 7.5 12l7.5 7.5',
  fwd: 'M9 4.5l7.5 7.5L9 19.5',
  reload: 'M19.5 12a7.5 7.5 0 1 1-2.2-5.3M19.5 4v5h-5',
  home: 'M3.5 11 12 3.8l8.5 7.2M6 9.2V20h4.5v-5.5h3V20H18V9.2',
};
function icon(d: string): SVGSVGElement {
  const el = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  el.setAttribute('viewBox', '0 0 24 24');
  el.setAttribute('aria-hidden', 'true');
  const p = document.createElementNS('http://www.w3.org/2000/svg', 'path');
  p.setAttribute('d', d);
  el.append(p);
  return el;
}

function fav(f: (typeof FAVOURITES)[number], size: 'big' | 'mini' = 'big'): HTMLElement {
  return h('span', { class: `sf-fav ${size}`, style: `background:${f.bg};color:${f.fg}` }, f.icon ? h('img', { src: ICON(f.icon), alt: '' }) : h('b', { text: f.mark }));
}
