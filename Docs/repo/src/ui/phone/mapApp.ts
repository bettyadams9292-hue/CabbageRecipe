/**
 * Maps, the phone's map app: a dark map in the style of a phone's own maps app, of the town as a real street plan
 * (map/worldMap.ts LAYOUT, FEATURES). A blue dot for you and a button that brings you back to it; layer chips that
 * switch kinds of place on and off (the story to start with); small round markers that merge into a counted bubble
 * where they'd pile up, with names where there's room; and a sheet at the bottom you pull up: places to search, or
 * the place you tapped with Directions (the route shows in blue), Run there, Drive, a cab, or the way home.
 */
import { riskWord } from '../../travel/onFoot';
import { h } from '../dom';
import type { AreaId, Progress } from '../../progress/Progress';
import { clockOf } from '../../world/clock';
import { hoursText, isOpenAt } from '../../world/hours';
import {
  MAP_H, MAP_PER_MILE, MAP_W, along, markers, place, playerPoint, roadPoints, roads, route, travelOptions, unlocked, lockReason,
  blurb, districts, districtBorders, FEATURES, MARKER_LABELS, type MapMarker, type MarkerKind, type Pt, type TravelOption,
} from '../../map/worldMap';
import { paintedIconUrl, type IconName } from '../icons';

export interface MapAppDeps {
  progress: Progress;
  here: { area: AreaId; x: number };
  calm: boolean;
  select?: AreaId;
  travel(area: AreaId, opt: TravelOption): void;
  setDestination(area: AreaId | null): void;
}

const NS = 'http://www.w3.org/2000/svg';
const pts = (list: Pt[]) => list.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' ');
const esc = (t: string) => t.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

const KIND_ICON: Record<MarkerKind, IconName> = {
  home: 'home', mission: 'mission', boss: 'check', side: 'side', shop: 'shop', clothes: 'clothes', pawn: 'pawn', gym: 'gym', pub: 'pub',
  casino: 'casino', cars: 'cars', bikes: 'bikes', property: 'property', contact: 'contact', street: 'street', parked: 'parked', police: 'police',
  atm: 'valuable', mods: 'edit', lockup: 'key',
};
/** Pin colours, as a maps app does by kind of place. */
const KIND_COLOUR: Record<MarkerKind, string> = {
  home: '#34c759', mission: '#ff3b30', boss: '#8e8e93', side: '#ff9500', shop: '#0a84ff', clothes: '#ff2d55', pawn: '#ffcc00', gym: '#ff453a',
  pub: '#a2845e', casino: '#bf5af2', cars: '#64d2ff', bikes: '#30d158', property: '#34c759', contact: '#ffd60a', street: '#8e8e93', parked: '#34c759', police: '#0a3d91',
  atm: '#1d6fd1', mods: '#ff9f0a', lockup: '#c7a03b',
};
/**
 * Layers, as a real maps app has: the story is on to start with (and home, your car and the lock-up always show);
 * everything else is a layer you switch on. Your choice is kept for next time.
 */
type Layer = 'story' | 'shops' | 'food' | 'gyms' | 'money' | 'motors' | 'jobs' | 'yours';
const LAYERS: { id: Layer; label: string; kinds: MarkerKind[] }[] = [
  { id: 'story', label: 'Story', kinds: ['mission', 'boss', 'side'] },
  { id: 'shops', label: 'Shops', kinds: ['shop', 'clothes', 'pawn'] },
  { id: 'food', label: 'Pubs & fun', kinds: ['pub', 'casino'] },
  { id: 'gyms', label: 'Gyms', kinds: ['gym'] },
  { id: 'money', label: 'Money', kinds: ['atm', 'pawn', 'police'] },
  { id: 'motors', label: 'Motors', kinds: ['cars', 'bikes', 'mods'] },
  { id: 'jobs', label: 'Jobs', kinds: ['contact'] },
  { id: 'yours', label: 'Yours', kinds: ['property'] },
];
/** Always on the map, whatever the layers: where you live, your car, the lock-up. */
const ALWAYS: ReadonlySet<MarkerKind> = new Set(['home', 'parked', 'lockup']);
const LAYER_KEY = 'hg.map.layers';
function savedLayers(): Set<Layer> {
  try {
    const v = JSON.parse(localStorage.getItem(LAYER_KEY) ?? 'null');
    if (Array.isArray(v)) return new Set(v.filter((x): x is Layer => LAYERS.some((l) => l.id === x)));
  } catch {
    /* no storage: the default */
  }
  return new Set<Layer>(['story']);
}
function keepLayers(on: Set<Layer>): void {
  try {
    localStorage.setItem(LAYER_KEY, JSON.stringify([...on]));
  } catch {
    /* fine without */
  }
}
/** The sheet's heights, as a share of the map: just the search, a place's card, the whole list. */
type SheetAt = 'peek' | 'half' | 'full';
const SHEET_H: Record<SheetAt, number> = { peek: 0.17, half: 0.46, full: 0.86 };
/** The zoom the map opens at (map units a screen pixel): a few streets round you, as a maps app shows. */
const DEFAULT_K = 2.2;
/** Markers closer than this on screen (px) merge into one bubble with a count. */
const CLUSTER_PX = 34;
/** Map units per screen pixel: street names show below this, district names above the second. */
const STREET_NAMES_K = 2.2;
const DISTRICT_NAMES_K = 1.3;
/** Kinds ranked for which marker leads a bubble and gets its label first. */
const RANK: MarkerKind[] = ['mission', 'home', 'boss', 'parked', 'lockup', 'side', 'contact', 'gym', 'shop', 'clothes', 'pub', 'casino', 'cars', 'bikes', 'mods', 'atm', 'pawn', 'police', 'property', 'street'];

/** The town itself, drawn in the dark maps palette: land, parks, water, railway, back streets, A-roads, streets, names. */
function townArt(p: Progress, hereDistrict: string): string {
  const rs = roads();
  const f = FEATURES;
  const o: string[] = [];
  o.push(`<rect x="-900" y="-900" width="${MAP_W + 1800}" height="${MAP_H + 1800}" class="pm-land"/>`);
  for (const pk of f.parks) o.push(`<polygon class="pm-park" points="${pts(pk)}"/>`);
  f.water.forEach((w, i) => o.push(`<polyline class="pm-water${i ? ' canal' : ''}" points="${pts(w)}"/>`));
  for (const m of f.minor) o.push(`<polyline class="pm-minor-case" points="${pts(m)}"/>`);
  for (const m of f.minor) o.push(`<polyline class="pm-minor" points="${pts(m)}"/>`);
  for (const a of f.arterial) o.push(`<polyline class="pm-arterial-case" points="${pts(a)}"/>`);
  for (const a of f.arterial) o.push(`<polyline class="pm-arterial" points="${pts(a)}"/>`);
  for (const r of f.rail) o.push(`<polyline class="pm-rail" points="${pts(r)}"/><polyline class="pm-rail-ties" points="${pts(r)}"/>`);
  // Each district is a soft band along its own streets (so it sits exactly where it is in the game), yours lit,
  // locked ones hatched.
  o.push(`<defs><pattern id="pm-hatch" width="26" height="26" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect width="26" height="26" fill="#1c1c1f"/><rect width="9" height="26" fill="#3a3a3e"/></pattern></defs>`);
  const ds = districts(p);
  for (const dd of ds) {
    const cls = `pm-zone${dd.name === hereDistrict ? ' here' : ''}${dd.open ? '' : ' locked'}`;
    for (const r of dd.roads) o.push(`<polyline class="${cls}" points="${pts(r)}"/>`);
  }
  for (const l of f.links) o.push(`<polyline class="pm-casing link" points="${pts(l)}"/>`);
  for (const l of f.links) o.push(`<polyline class="pm-road link" points="${pts(l)}"/>`);
  for (const r of rs) o.push(`<polyline class="pm-casing ${r.road}" points="${pts(r.pts)}"/>`);
  for (const r of rs) o.push(`<polyline class="pm-road ${r.road}${unlocked(p, r.id) ? '' : ' shut'}" points="${pts(r.pts)}"/>`);
  for (const b of districtBorders()) {
    const nx = -Math.sin(b.ang) * 30;
    const ny = Math.cos(b.ang) * 30;
    o.push(`<line class="pm-border" x1="${(b.at.x - nx).toFixed(1)}" y1="${(b.at.y - ny).toFixed(1)}" x2="${(b.at.x + nx).toFixed(1)}" y2="${(b.at.y + ny).toFixed(1)}"/>`);
  }
  for (const l of f.labels) o.push(`<text class="pm-feature ${l.kind}" x="${l.at.x.toFixed(0)}" y="${l.at.y.toFixed(0)}" transform="rotate(${l.ang} ${l.at.x.toFixed(0)} ${l.at.y.toFixed(0)})">${esc(l.text)}</text>`);
  // A-road numbers on their links.
  f.links.forEach((l, i) => {
    const c = along(l, 0.5);
    o.push(`<g class="pm-shield"><rect x="${(c.x - 26).toFixed(0)}" y="${(c.y - 13).toFixed(0)}" width="52" height="26" rx="4"/><text x="${c.x.toFixed(0)}" y="${(c.y + 6).toFixed(0)}">A${(61 + i * 7) % 100 || 1}</text></g>`);
  });
  // Street names along their roads (close up), district names over their streets (further out).
  for (const r of rs) {
    const a = along(r.pts, 0.38);
    const b = along(r.pts, 0.62);
    let ang = (Math.atan2(b.y - a.y, b.x - a.x) * 180) / Math.PI;
    if (ang > 90) ang -= 180;
    if (ang < -90) ang += 180;
    const c = along(r.pts, 0.5);
    o.push(`<text class="pm-street" x="${c.x.toFixed(1)}" y="${(c.y + 5).toFixed(1)}" transform="rotate(${ang.toFixed(1)} ${c.x.toFixed(1)} ${c.y.toFixed(1)})">${esc(r.name)}</text>`);
  }
  for (const dd of ds) {
    const lock = dd.open ? '' : '🔒 ';
    o.push(`<text class="pm-district${dd.open ? '' : ' locked'}${dd.name === hereDistrict ? ' here' : ''}" x="${dd.label.x.toFixed(0)}" y="${dd.label.y.toFixed(0)}">${lock}${esc(dd.name.toUpperCase())}</text>`);
  }
  return o.join('');
}

export function mapApp(d: MapAppDeps): HTMLElement {
  const p = d.progress;
  const here = playerPoint(d.here.area, d.here.x);
  const all = markers(p).filter((m) => m.kind !== 'street');
  const layers = savedLayers();
  const kindsOn = (): Set<MarkerKind> => new Set([...ALWAYS, ...LAYERS.filter((l) => layers.has(l.id)).flatMap((l) => l.kinds)]);
  let query = '';
  let selected: MapMarker | null = null;
  let dest: AreaId | null = p.save.destination;
  let sheetUp = false;

  const svg = document.createElementNS(NS, 'svg');
  svg.setAttribute('class', 'pm-svg');
  const art = document.createElementNS(NS, 'g');
  art.innerHTML = townArt(p, place(d.here.area).district);
  const routeG = document.createElementNS(NS, 'g');
  const pinG = document.createElementNS(NS, 'g');
  const youG = document.createElementNS(NS, 'g');
  youG.innerHTML = `<circle class="pm-you-halo" r="34"/><circle class="pm-you-ring" r="15"/><circle class="pm-you" r="11"/>` +
    `<g class="pm-tag you" transform="translate(0 30)"><rect x="-27" y="0" width="54" height="20" rx="10"/><text x="0" y="14">YOU</text></g>`;
  // The destination: a flag with its name on, drawn at the place and scaled like the pins.
  const destG = document.createElementNS(NS, 'g');
  // Bubbles for markers too close together to tell apart at this zoom: tap one to zoom in on them.
  const clusterG = document.createElementNS(NS, 'g');
  svg.append(art, routeG, pinG, clusterG, destG, youG);
  /** True while the map is centred on you (the locate button shows filled). */
  let following = true;

  // The camera: centre and width in map units. Moved only through setView / animateTo / the gestures below, so
  // everything that follows it (pins, your dot, the route) updates in one place.
  const view = { x: here.x, y: here.y, w: 0 };
  const sideways = () => root.getBoundingClientRect().width > root.getBoundingClientRect().height;
  let rect = { left: 0, top: 0, width: 0, height: 0 };
  const measure = () => {
    const r = svg.getBoundingClientRect();
    rect = { left: r.left, top: r.top, width: r.width, height: r.height };
  };
  /** Map units per screen pixel now. */
  const kNow = () => (rect.width ? view.w / rect.width : 1);
  /** The zoom the pins and labels were last laid out at (they're only re-laid when it moves enough). */
  let laidK = 0;
  const apply = (relayout = false) => {
    if (!rect.width) measure();
    if (!rect.width) return;
    if (!view.w) view.w = rect.width * DEFAULT_K;
    const aspect = rect.height / rect.width;
    const vh = view.w * aspect;
    svg.setAttribute('viewBox', `${(view.x - view.w / 2).toFixed(1)} ${(view.y - vh / 2).toFixed(1)} ${view.w.toFixed(1)} ${vh.toFixed(1)}`);
    const k = kNow();
    youG.setAttribute('transform', `translate(${here.x} ${here.y}) scale(${k.toFixed(3)})`);
    routeG.querySelectorAll<SVGElement>('.pm-route').forEach((e) => e.setAttribute('stroke-width', String(Math.max(10, 7 * k))));
    routeG.querySelectorAll<SVGElement>('.pm-route-case').forEach((e) => e.setAttribute('stroke-width', String(Math.max(14, 10 * k))));
    routeG.querySelectorAll<SVGElement>('.pm-chev').forEach((e) => e.setAttribute('transform', `${e.dataset.at} scale(${k.toFixed(3)})`));
    if (dest) destG.setAttribute('transform', `translate(${place(dest).at.x.toFixed(1)} ${place(dest).at.y.toFixed(1)}) scale(${k.toFixed(3)})`);
    svg.style.setProperty('--k', k.toFixed(3));
    // Names fade in and out by zoom (CSS), never pop.
    svg.classList.toggle('streets-off', k > STREET_NAMES_K);
    svg.classList.toggle('districts-off', k < DISTRICT_NAMES_K);
    svg.classList.toggle('features-off', k > 2.8);
    if (relayout || !laidK || Math.abs(k - laidK) / laidK > 0.05) {
      laidK = k;
      layoutPins(k);
      layoutDistricts(k);
    } else {
      // Same zoom near enough: just keep every pin and bubble its size on screen.
      for (const el of pinG.children as unknown as SVGGElement[]) if (el.style.display !== 'none') el.setAttribute('transform', `translate(${el.dataset.x} ${el.dataset.y}) scale(${(k * (el.dataset.key === selected?.key ? 1.25 : 1)).toFixed(3)})`);
      for (const el of clusterG.children as unknown as SVGGElement[]) el.setAttribute('transform', `translate(${el.dataset.x} ${el.dataset.y}) scale(${k.toFixed(3)})`);
    }
    locate.classList.toggle('on', following);
  };

  /** District names that would run into one another: yours first, then open ones, the rest faded out. */
  function layoutDistricts(k: number): void {
    const boxes: { x0: number; x1: number; y0: number; y1: number }[] = [];
    const names = Array.from(art.querySelectorAll<SVGTextElement>('.pm-district'))
      .sort((a, b) => Number(b.classList.contains('here')) - Number(a.classList.contains('here')) || Number(a.classList.contains('locked')) - Number(b.classList.contains('locked')));
    for (const t of names) {
      const x = Number(t.getAttribute('x')) / k;
      const y = Number(t.getAttribute('y')) / k;
      const w = (t.textContent ?? '').length * 7.6 + 6;
      const box = { x0: x - w / 2, x1: x + w / 2, y0: y - 12, y1: y + 3 };
      const free = !boxes.some((b) => b.x0 < box.x1 && b.x1 > box.x0 && b.y0 < box.y1 && b.y1 > box.y0);
      t.classList.toggle('hid', !free);
      if (free) boxes.push(box);
    }
  }

  // ---- the camera: smooth moves, momentum ----
  const MIN_W = 320;
  const MAX_W = MAP_W * 1.05;
  const clampView = () => {
    view.w = Math.max(MIN_W, Math.min(MAX_W, view.w));
    view.x = Math.max(-200, Math.min(MAP_W + 200, view.x));
    view.y = Math.max(-200, Math.min(MAP_H + 200, view.y));
  };
  let anim: { from: { x: number; y: number; w: number }; to: { x: number; y: number; w: number }; t0: number; ms: number } | null = null;
  let glide: { vx: number; vy: number; last: number } | null = null;
  let raf = 0;
  const ease = (t: number) => 1 - Math.pow(1 - t, 3);
  const loop = (now: number) => {
    raf = 0;
    if (!root.isConnected && laidK) return;
    if (anim) {
      const t = Math.min(1, (now - anim.t0) / anim.ms);
      const e = ease(t);
      // Zoom moves in log space, so going in and out feels even.
      view.w = Math.exp(Math.log(anim.from.w) + (Math.log(anim.to.w) - Math.log(anim.from.w)) * e);
      view.x = anim.from.x + (anim.to.x - anim.from.x) * e;
      view.y = anim.from.y + (anim.to.y - anim.from.y) * e;
      if (t >= 1) anim = null;
      apply(!anim);
    } else if (glide) {
      const dt = Math.min(48, now - glide.last);
      glide.last = now;
      view.x += glide.vx * dt;
      view.y += glide.vy * dt;
      // A flick runs on and slows like a real map (about a third of a second to lose two thirds of its speed).
      const decay = Math.exp(-dt / 325);
      glide.vx *= decay;
      glide.vy *= decay;
      clampView();
      if (Math.hypot(glide.vx, glide.vy) * 1000 < kNow() * 12) {
        glide = null;
        apply(true);
      } else apply();
    }
    if (anim || glide) raf = requestAnimationFrame(loop);
  };
  const kickLoop = () => {
    if (!raf) raf = requestAnimationFrame(loop);
  };
  /** Glide the camera to a view (eased, about a third of a second). */
  function animateTo(x: number, y: number, w: number, ms = 380): void {
    glide = null;
    const to = { x, y, w: Math.max(MIN_W, Math.min(MAX_W, w)) };
    if (!rect.width || !view.w || window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) {
      Object.assign(view, to);
      clampView();
      apply(true);
      return;
    }
    anim = { from: { ...view }, to, t0: performance.now(), ms };
    kickLoop();
  }
  /** Zoom by a factor keeping the map point under a screen point where it is. */
  function zoomAbout(sx: number, sy: number, factor: number, animate = false): void {
    measure();
    const k = kNow();
    const mx = view.x + (sx - rect.left - rect.width / 2) * k;
    const my = view.y + (sy - rect.top - rect.height / 2) * k;
    const w = Math.max(MIN_W, Math.min(MAX_W, view.w * factor));
    const k2 = w / rect.width;
    const x = mx - (sx - rect.left - rect.width / 2) * k2;
    const y = my - (sy - rect.top - rect.height / 2) * k2;
    following = false;
    if (animate) animateTo(x, y, w, 300);
    else {
      Object.assign(view, { x, y, w });
      clampView();
      apply();
    }
  }

  /**
   * Place the markers for this zoom: the most important first; anything within CLUSTER_PX of a marker already
   * placed joins its bubble instead of piling on top; then labels for single markers, where they fit.
   */
  function layoutPins(k: number): void {
    const gs = Array.from(pinG.children) as SVGGElement[];
    const items = gs.map((g) => ({ g, m: all.find((x) => x.key === g.dataset.key)! }))
      .sort((a, b) => Number(b.m.key === selected?.key) - Number(a.m.key === selected?.key) || RANK.indexOf(a.m.kind) - RANK.indexOf(b.m.kind));
    const heads: { at: Pt; members: MapMarker[]; g: SVGGElement }[] = [];
    for (const it of items) {
      const near = it.m.key === selected?.key ? null : heads.find((c) => Math.hypot(c.at.x - it.m.at.x, c.at.y - it.m.at.y) / k < CLUSTER_PX);
      if (near) {
        near.members.push(it.m);
        it.g.style.display = 'none';
        continue;
      }
      heads.push({ at: it.m.at, members: [it.m], g: it.g });
      it.g.style.display = '';
      it.g.dataset.x = it.m.at.x.toFixed(1);
      it.g.dataset.y = it.m.at.y.toFixed(1);
      it.g.setAttribute('transform', `translate(${it.m.at.x.toFixed(1)} ${it.m.at.y.toFixed(1)}) scale(${(k * (selected?.key === it.m.key ? 1.25 : 1)).toFixed(3)})`);
    }
    clusterG.innerHTML = '';
    const taken: { x0: number; x1: number; y0: number; y1: number }[] = [];
    for (const c of heads) {
      const label = c.g.querySelector<SVGTextElement>('.pm-label');
      if (c.members.length > 1) {
        // A bubble: the count, over the lead marker (which stays visible behind it as a hint of what's there).
        c.g.style.display = 'none';
        const b = document.createElementNS(NS, 'g');
        b.setAttribute('class', 'pm-cluster');
        b.dataset.x = c.at.x.toFixed(1);
        b.dataset.y = c.at.y.toFixed(1);
        b.setAttribute('transform', `translate(${c.at.x.toFixed(1)} ${c.at.y.toFixed(1)}) scale(${k.toFixed(3)})`);
        b.innerHTML = `<circle r="17"/><text y="5">${c.members.length}</text>`;
        b.addEventListener('click', (e) => {
          e.stopPropagation();
          following = false;
          animateTo(c.members.reduce((n, m) => n + m.at.x, 0) / c.members.length, c.members.reduce((n, m) => n + m.at.y, 0) / c.members.length, Math.max(MIN_W, view.w * 0.4));
        });
        clusterG.append(b);
        continue;
      }
      if (!label) continue;
      // Its name beside it, if that space is free (in screen pixels).
      const sx = c.at.x / k;
      const sy = c.at.y / k;
      const w = Math.min(150, 7 * (label.textContent ?? '').length + 8);
      const box = { x0: sx + 14, x1: sx + 14 + w, y0: sy - 9, y1: sy + 9 };
      const free = !taken.some((t) => t.x0 < box.x1 && t.x1 > box.x0 && t.y0 < box.y1 && t.y1 > box.y0) &&
        !heads.some((o) => o !== c && Math.abs(o.at.x / k - (box.x0 + box.x1) / 2) < w / 2 + 12 && Math.abs(o.at.y / k - sy) < 16);
      label.style.display = free ? '' : 'none';
      if (free) taken.push(box);
    }
  }
  function drawPins(): void {
    const kinds = kindsOn();
    pinG.innerHTML = '';
    for (const m of all) {
      if (!kinds.has(m.kind) && m.key !== selected?.key && m.area !== dest) continue;
      const g = document.createElementNS(NS, 'g') as SVGGElement;
      g.dataset.key = m.key;
      const open = unlocked(p, m.area);
      const icon = paintedIconUrl(KIND_ICON[m.kind]);
      const big = m.kind === 'mission' || m.kind === 'home';
      const r = big ? 15 : 12;
      // On the map, just who or what it is (Gaz Mullins, not the whole job); the sheet has the rest.
      const name = m.label.replace(/^Yours: /, '').split(/: | \(/)[0];
      g.setAttribute('class', `pm-pin${open ? '' : ' locked'}${selected?.key === m.key ? ' sel' : ''}${m.kind === 'mission' ? ' mission' : ''}`);
      // A round badge in the kind's colour with its icon (pulsing for where the story wants you), its name beside it.
      g.innerHTML = (m.kind === 'mission' ? `<circle class="pm-pulse" r="${r + 6}"/>` : '') +
        `<circle class="pm-pin-body" r="${r}" fill="${open ? KIND_COLOUR[m.kind] : '#48484a'}"/>` +
        (icon ? `<image href="${icon}" x="${-r + 3}" y="${-r + 3}" width="${(r - 3) * 2}" height="${(r - 3) * 2}"/>` : '') +
        `<text class="pm-label" x="${r + 5}" y="5">${esc(name.length > 22 ? `${name.slice(0, 21)}…` : name)}</text>`;
      g.addEventListener('click', (e) => {
        e.stopPropagation();
        pick(m);
      });
      pinG.append(g);
    }
    apply(true);
  }

  /** Zoom to the whole route, you to there, clear of the sheet. */
  function fitRoute(): void {
    if (!dest) return;
    const r = route(p, d.here.area, dest);
    const ptsAll: Pt[] = [here, place(dest).at, ...((r ?? []).flatMap((a) => roadPoints(a) ?? []))];
    const xs = ptsAll.map((q) => q.x);
    const ys = ptsAll.map((q) => q.y);
    const bw = Math.max(...xs) - Math.min(...xs);
    const bh = Math.max(...ys) - Math.min(...ys);
    const rect = svg.getBoundingClientRect();
    const aspect = rect.width ? rect.height / rect.width : 1.6;
    // The free part: the top 58% upright, the left 52% sideways.
    const fw = sideways() ? 0.52 : 1;
    const fh = sideways() ? 1 : 1 - SHEET_H.peek - 0.08;
    const w = Math.max(MIN_W, Math.min(MAX_W, Math.max(bw / fw, bh / fh / aspect) * 1.25));
    const vh = w * aspect;
    const cx = (Math.max(...xs) + Math.min(...xs)) / 2;
    const cy = (Math.max(...ys) + Math.min(...ys)) / 2;
    following = false;
    animateTo(sideways() ? cx + w * (0.5 - fw / 2) : cx, sideways() ? cy : cy + vh * (0.5 - fh / 2), w, 520);
  }

  /**
   * The way there as one line from you to the place: each street on the route taken in the direction you'll walk
   * it (from the end nearest where the last one left off), your own street only from where you stand.
   */
  function routePath(): Pt[] {
    if (!dest) return [];
    const r = route(p, d.here.area, dest);
    if (!r) return [];
    const path: Pt[] = [here];
    const near = (list: Pt[], q: Pt) => list.reduce((bi, s, i) => (Math.hypot(s.x - q.x, s.y - q.y) < Math.hypot(list[bi].x - q.x, list[bi].y - q.y) ? i : bi), 0);
    const streets = [d.here.area, ...r].filter((a) => roadPoints(a));
    streets.forEach((a, n) => {
      let list = roadPoints(a)!.slice();
      const last = path[path.length - 1];
      if (n === 0) {
        // From where you stand towards the end that leads on (the next street, or the place itself).
        const next = streets[1] ? roadPoints(streets[1])! : [place(dest!).at];
        const toward = next[near(next, list[list.length - 1])];
        const endA = Math.hypot(list[0].x - toward.x, list[0].y - toward.y);
        const endB = Math.hypot(list[list.length - 1].x - toward.x, list[list.length - 1].y - toward.y);
        if (endA < endB) list.reverse();
        list = list.slice(near(list, here));
      } else if (Math.hypot(list[list.length - 1].x - last.x, list[list.length - 1].y - last.y) < Math.hypot(list[0].x - last.x, list[0].y - last.y)) list.reverse();
      // The last street only as far as the place (a street destination is its middle, not its far end).
      if (n === streets.length - 1) list = list.slice(0, near(list, place(dest!).at) + 1);
      path.push(...list);
    });
    path.push(place(dest).at);
    return path;
  }

  function drawRoute(): void {
    routeG.innerHTML = '';
    destG.innerHTML = '';
    if (!dest) return;
    const path = routePath();
    if (path.length < 2) return;
    // Chevrons along the way, pointing the way you're going.
    const chev: string[] = [];
    let carry = 60;
    for (let i = 1; i < path.length; i++) {
      const a = path[i - 1];
      const b = path[i];
      const len = Math.hypot(b.x - a.x, b.y - a.y);
      const ang = (Math.atan2(b.y - a.y, b.x - a.x) * 180) / Math.PI;
      for (let t = carry; t < len; t += 150) {
        const x = a.x + ((b.x - a.x) * t) / len;
        const y = a.y + ((b.y - a.y) * t) / len;
        chev.push(`<path class="pm-chev" data-at="translate(${x.toFixed(1)} ${y.toFixed(1)}) rotate(${ang.toFixed(1)})" d="M-5 -6 L3 0 L-5 6"/>`);
        carry = t + 150 - len;
      }
      if (carry >= len) carry -= len;
    }
    routeG.innerHTML = `<polyline class="pm-route-case" points="${pts(path)}"/><polyline class="pm-route" points="${pts(path)}"/>` + chev.join('');
    const name = place(dest).name;
    const w = Math.min(220, 18 + name.length * 8.2);
    destG.innerHTML = `<path class="pm-flagpole" d="M0 0 L0 -44"/><path class="pm-flag" d="M0 -44 L24 -37 L0 -30 Z"/><circle class="pm-destdot" r="7"/>` +
      `<g class="pm-tag dest" transform="translate(0 -70)"><rect x="${(-w / 2).toFixed(1)}" y="0" width="${w.toFixed(1)}" height="20" rx="10"/><text x="0" y="14">${esc(name.length > 24 ? `${name.slice(0, 23)}…` : name)}</text></g>`;
    apply(true);
  }

  // ---- the sheet: three heights, as a maps app has (peek: just the search; half: a place; full: the list) ----
  const sheet = h('div', { class: 'pm-sheet' });
  const grab = h('div', { class: 'pm-grab', role: 'button', 'aria-label': 'Pull up or down', tabindex: '0', onclick: () => setSheet(sheetAt === 'full' ? 'peek' : sheetAt === 'peek' ? 'half' : 'full') });
  let sheetAt: SheetAt = 'peek';
  const setSheet = (at: SheetAt | boolean) => {
    sheetAt = at === true ? 'full' : at === false ? (selected ? 'half' : 'peek') : at;
    sheetUp = sheetAt === 'full';
    root.classList.toggle('sheet-up', sheetUp);
    root.dataset.sheet = sheetAt;
    sheet.style.removeProperty('height');
    root.style.setProperty('--sheet', `${SHEET_H[sheetAt] * 100}%`);
  };
  // Drag it by its top (the handle and the search row): it follows your finger and settles on the nearest height,
  // or the next one the way you flicked it.
  {
    let start: { y: number; h: number; t: number; lastY: number; lastT: number; v: number } | null = null;
    sheet.addEventListener('pointerdown', (e) => {
      const target = e.target as HTMLElement;
      if (sideways() || !(target.closest('.pm-grab') || target.closest('.pm-placehead') || (target.closest('.pm-searchrow') && !target.closest('input')))) return;
      const total = root.getBoundingClientRect().height;
      start = { y: e.clientY, h: sheet.getBoundingClientRect().height / total, t: performance.now(), lastY: e.clientY, lastT: performance.now(), v: 0 };
      sheet.setPointerCapture(e.pointerId);
      sheet.classList.add('dragging');
    });
    sheet.addEventListener('pointermove', (e) => {
      if (!start) return;
      const total = root.getBoundingClientRect().height;
      const now = performance.now();
      start.v = (start.lastY - e.clientY) / Math.max(1, now - start.lastT) / total;
      start.lastY = e.clientY;
      start.lastT = now;
      const f = Math.max(SHEET_H.peek * 0.8, Math.min(SHEET_H.full, start.h + (start.y - e.clientY) / total));
      sheet.style.height = `${f * 100}%`;
      root.style.setProperty('--sheet', `${f * 100}%`);
    });
    const end = (e: PointerEvent) => {
      if (!start) return;
      sheet.classList.remove('dragging');
      const total = root.getBoundingClientRect().height;
      const moved = Math.abs(e.clientY - start.y) > 6;
      const f = start.h + (start.y - e.clientY) / total;
      const v = start.v;
      start = null;
      if (!moved) return;
      const order: SheetAt[] = ['peek', 'half', 'full'];
      // A flick goes one step the way it was flicked; otherwise the nearest height.
      let at = order.reduce((b, o) => (Math.abs(SHEET_H[o] - f) < Math.abs(SHEET_H[b] - f) ? o : b), 'peek' as SheetAt);
      if (Math.abs(v) > 0.0012) {
        const i = order.findIndex((o) => SHEET_H[o] >= f - 0.02);
        at = v > 0 ? order[Math.min(2, Math.max(0, i))] : order[Math.max(0, (i < 0 ? 2 : i) - 1)];
      }
      setSheet(at);
    };
    sheet.addEventListener('pointerup', end);
    sheet.addEventListener('pointercancel', end);
  }

  function fillSheet(): void {
    if (selected) return fillPlace(selected);
    const search = h('input', { class: 'pm-search', type: 'search', placeholder: 'Search Maps', value: query }) as HTMLInputElement;
    search.addEventListener('input', () => {
      query = search.value;
      list.replaceChildren(...results());
    });
    search.addEventListener('focus', () => setSheet('full'));
    const list = h('div', { class: 'pm-list' }, ...results());
    sheet.replaceChildren(grab, h('div', { class: 'pm-searchrow' }, search), list);
  }

  function results(): HTMLElement[] {
    const q = query.trim().toLowerCase();
    // With a search, everywhere; without, what the map's showing.
    const kinds = kindsOn();
    const rows = all
      .filter((m) => q || kinds.has(m.kind))
      .filter((m) => !q || m.label.toLowerCase().includes(q) || place(m.area).district.toLowerCase().includes(q))
      // Home and the route first, then open places nearest you, then the locked ones.
      .map((m) => ({ m, dist: Math.hypot(m.at.x - here.x, m.at.y - here.y), open: unlocked(p, m.area) }))
      .sort((a, b) => Number(b.m.kind === 'home') - Number(a.m.kind === 'home') || Number(b.m.area === dest) - Number(a.m.area === dest) || Number(b.open) - Number(a.open) || a.dist - b.dist);
    if (!rows.length) return [h('p', { class: 'pm-empty', text: 'No results' })];
    const out: HTMLElement[] = [];
    if (!q) out.push(h('div', { class: 'pm-head', text: 'On the map' }));
    for (const { m, dist, open } of rows.slice(0, 40)) {
      out.push(h('button', { class: `pm-row${open ? '' : ' locked'}`, onclick: () => pick(m) },
        h('span', { class: 'pm-dot', style: `background:${open ? KIND_COLOUR[m.kind] : '#48484a'}` }, h('img', { src: paintedIconUrl(KIND_ICON[m.kind]) ?? '', alt: '' })),
        h('span', { class: 'pm-rowtext' }, h('b', { text: m.label.replace(/^Yours: /, '') }), h('span', { text: `${place(m.area).district} · ${distText(dist)}${open ? '' : ' · locked'}` })),
      ));
    }
    return out;
  }

  const distText = (u: number) => `${(u / MAP_PER_MILE).toFixed(1)} mi`;

  function fillPlace(m: MapMarker): void {
    const pl = place(m.area);
    const open = unlocked(p, m.area);
    const opts = travelOptions(p, d.here.area, m.area, d.calm, d.here.x);
    const cab = opts.find((x) => x.kind === 'cab');
    const drive = opts.find((x) => x.kind === 'drive');
    const home = opts.find((x) => x.kind === 'home');
    const walk = opts.find((x) => x.kind === 'walk');
    const isHere = opts.some((x) => x.kind === 'here');
    const actions: HTMLElement[] = [];
    if (!isHere && open && walk?.ok) {
      const on = dest === m.area;
      actions.push(h('button', { class: `pm-act primary${on ? ' on' : ''}`, onclick: () => {
        dest = on ? null : m.area;
        d.setDestination(dest);
        drawRoute();
        fillPlace(m);
        if (dest) setSheet('peek');
        if (dest) fitRoute();
      } }, on ? 'End route' : 'Directions', h('small', { text: on ? '' : walk.label.replace('Walk: ', '').replace(/, free, .*$/, '') })));
      // Or run it on your own (TravelController): free, along the streets; move to take over.
      actions.push(h('button', { class: 'pm-act', disabled: !d.calm, onclick: () => d.travel(m.area, walk) }, 'Run there', h('small', { text: d.calm ? `Free · ${riskWord(walk.risk ?? 0)}` : 'Not with a fight on' })));
    }
    if (home) actions.push(h('button', { class: 'pm-act', disabled: !home.ok, onclick: () => d.travel(m.area, home) }, 'Go home', h('small', { text: home.ok ? 'On foot' : home.why ?? '' })));
    if (drive && !isHere) actions.push(h('button', { class: 'pm-act', disabled: !drive.ok, onclick: () => d.travel(m.area, drive) }, 'Drive', h('small', { text: drive.ok ? 'Your car · free' : drive.why ?? '' })));
    if (cab) actions.push(h('button', { class: 'pm-act', disabled: !cab.ok, onclick: () => d.travel(m.area, cab) }, `Cab £${cab.cost}`, h('small', { text: cab.ok ? `Duber · ${cab.miles?.toFixed(1)} mi` : cab.why ?? '' })));
    sheet.replaceChildren(
      grab,
      h('div', { class: 'pm-place' },
        h('div', { class: 'pm-placehead' },
          h('span', { class: 'pm-dot big', style: `background:${open ? KIND_COLOUR[m.kind] : '#48484a'}` }, h('img', { src: paintedIconUrl(KIND_ICON[m.kind]) ?? '', alt: '' })),
          h('div', {}, h('b', { text: m.label.replace(/^Yours: /, '') }), h('span', { text: `${MARKER_LABELS[m.kind]} · ${pl.district} · ${isHere ? 'You’re here' : distText(Math.hypot(m.at.x - here.x, m.at.y - here.y))}${open ? '' : ' · Locked'}` })),
          h('button', { class: 'pm-x', 'aria-label': 'Close', onclick: () => { selected = null; drawPins(); fillSheet(); setSheet('peek'); } }, '×'),
        ),
        actions.length ? h('div', { class: 'pm-acts' }, ...actions) : null,
        !open ? h('p', { class: 'pm-lock', text: lockReason(p, m.area) ?? 'Locked for now' }) : null,
        // Opening hours (world/hours.ts): open now and till when, or when it opens.
        open && hoursText(m.area) ? (() => {
          const now = clockOf(p);
          const on = isOpenAt(m.area, now);
          const h0 = hoursText(m.area)!;
          return h('p', { class: `pm-hours${on ? ' on' : ''}` }, h('b', { text: on ? 'Open' : 'Shut' }), ` · ${on ? `till ${h0.split('–')[1]}` : `opens ${h0.split('–')[0]}`} · ${h0}`);
        })() : null,
        h('p', { class: 'pm-blurb', text: blurb(m.area) }),
      ),
    );
  }

  /** Bring a point into the part of the map the sheet doesn't cover (gliding there). */
  function show(at: Pt, w = view.w): void {
    measure();
    const vh = w * (rect.width ? rect.height / rect.width : 1.6);
    if (sideways()) animateTo(at.x + w * 0.23, at.y, w);
    else animateTo(at.x, at.y + vh * (SHEET_H[selected ? 'half' : sheetAt === 'full' ? 'half' : sheetAt] / 2), w);
  }

  function pick(m: MapMarker): void {
    selected = m;
    following = false;
    drawPins();
    fillSheet();
    setSheet('half');
    show(m.at, Math.min(view.w, (rect.width || 360) * 1.6));
  }

  // ---- top: layer chips (each switches its places on or off); right: show where you are ----
  const chips = h('div', { class: 'pm-chips', role: 'group', 'aria-label': 'Show on the map' }, ...LAYERS.map((l) => {
    const count = all.filter((m) => l.kinds.includes(m.kind)).length;
    return h('button', { class: `pm-chip${layers.has(l.id) ? ' on' : ''}`, 'aria-pressed': String(layers.has(l.id)), disabled: !count, onclick: (e: Event) => {
      if (layers.has(l.id)) layers.delete(l.id);
      else layers.add(l.id);
      keepLayers(layers);
      const b = e.currentTarget as HTMLElement;
      b.classList.toggle('on', layers.has(l.id));
      b.setAttribute('aria-pressed', String(layers.has(l.id)));
      selected = null;
      drawPins();
      fillSheet();
    } }, l.label, h('span', { class: 'pm-count', text: String(count) }));
  }));
  // The location button: centres on you, close in; filled while the map is following you.
  const locate = h('button', { class: 'pm-locate on', 'aria-label': 'Show where you are', onclick: () => {
    following = true;
    show(here, (rect.width || svg.getBoundingClientRect().width) * DEFAULT_K);
  } });
  locate.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M21 3 3 10.5l7.6 2.9L13.5 21z"/></svg>';
  const whereTag = h('div', { class: 'pm-where' }, h('span', { class: 'pm-where-dot' }), place(d.here.area).name);

  const root = h('div', { class: 'pm-app' }, h('div', { class: 'pm-mapwrap' }, svg), chips, whereTag, locate, sheet);

  // ---- gestures: drag with momentum, pinch about your fingers, wheel and double-tap about the pointer ----
  const touches = new Map<number, { x: number; y: number }>();
  let pinch: { d: number; w: number; mx: number; my: number } | null = null;
  let moved = false;
  let trail: { x: number; y: number; t: number }[] = [];
  let lastTap = { t: 0, x: 0, y: 0 };
  const centroid = () => {
    const v = [...touches.values()];
    return { x: v.reduce((n, q) => n + q.x, 0) / v.length, y: v.reduce((n, q) => n + q.y, 0) / v.length };
  };
  const startPinch = () => {
    const [a, b] = [...touches.values()];
    const c = centroid();
    const k = kNow();
    pinch = { d: Math.hypot(a.x - b.x, a.y - b.y), w: view.w, mx: view.x + (c.x - rect.left - rect.width / 2) * k, my: view.y + (c.y - rect.top - rect.height / 2) * k };
  };
  svg.addEventListener('pointerdown', (e) => {
    svg.setPointerCapture(e.pointerId);
    measure();
    anim = null;
    glide = null;
    touches.set(e.pointerId, { x: e.clientX, y: e.clientY });
    moved = false;
    trail = [{ x: e.clientX, y: e.clientY, t: performance.now() }];
    if (touches.size === 2) startPinch();
  });
  svg.addEventListener('pointermove', (e) => {
    const t = touches.get(e.pointerId);
    if (!t) return;
    const k = kNow();
    if (touches.size === 1) {
      const dx = e.clientX - t.x;
      const dy = e.clientY - t.y;
      if (!moved && Math.abs(e.clientX - trail[0].x) + Math.abs(e.clientY - trail[0].y) > 6) {
        moved = true;
        following = false;
      }
      if (moved) {
        view.x -= dx * k;
        view.y -= dy * k;
      }
      trail.push({ x: e.clientX, y: e.clientY, t: performance.now() });
      if (trail.length > 6) trail.shift();
    }
    touches.set(e.pointerId, { x: e.clientX, y: e.clientY });
    if (touches.size === 2 && pinch) {
      const [a, b] = [...touches.values()];
      const c = centroid();
      view.w = Math.max(MIN_W, Math.min(MAX_W, (pinch.w * pinch.d) / Math.max(10, Math.hypot(a.x - b.x, a.y - b.y))));
      // The map point that was under your fingers stays under them (pinch and drag together).
      const k2 = view.w / rect.width;
      view.x = pinch.mx - (c.x - rect.left - rect.width / 2) * k2;
      view.y = pinch.my - (c.y - rect.top - rect.height / 2) * k2;
      moved = true;
      following = false;
    }
    clampView();
    apply();
  });
  const up = (e: PointerEvent) => {
    const wasPinch = touches.size === 2;
    touches.delete(e.pointerId);
    if (touches.size === 1 && wasPinch) {
      // One finger left after a pinch: carry on dragging from where it is, no jump.
      pinch = null;
      trail = [];
      return;
    }
    if (touches.size) return;
    pinch = null;
    if (moved && trail.length >= 2 && !wasPinch) {
      const a = trail[0];
      const b = trail[trail.length - 1];
      const dt = b.t - a.t;
      if (dt > 0 && performance.now() - b.t < 80) {
        const k = kNow();
        glide = { vx: (-(b.x - a.x) / dt) * k, vy: (-(b.y - a.y) / dt) * k, last: performance.now() };
        kickLoop();
        return;
      }
    }
    apply(true);
    // A quick second tap in the same spot zooms in there (touch has no dblclick worth trusting).
    if (!moved && e.pointerType === 'touch') {
      const now = performance.now();
      if (now - lastTap.t < 300 && Math.hypot(e.clientX - lastTap.x, e.clientY - lastTap.y) < 30) {
        zoomAbout(e.clientX, e.clientY, 0.5, true);
        lastTap.t = 0;
      } else lastTap = { t: now, x: e.clientX, y: e.clientY };
    }
  };
  svg.addEventListener('pointerup', up);
  svg.addEventListener('pointercancel', up);
  svg.addEventListener('click', () => {
    if (moved) return;
    // A tap on the map (not a pin) closes what's open and drops the sheet.
    if (selected) {
      selected = null;
      drawPins();
      fillSheet();
    }
    setSheet('peek');
  });
  // A mouse wheel or trackpad: smooth zoom about the pointer.
  svg.addEventListener('wheel', (e) => {
    e.preventDefault();
    zoomAbout(e.clientX, e.clientY, Math.exp(Math.max(-0.5, Math.min(0.5, e.deltaY * (e.deltaMode === 1 ? 0.05 : 0.0022)))));
    clearTimeout(wheelEnd);
    wheelEnd = window.setTimeout(() => apply(true), 140);
  }, { passive: false });
  let wheelEnd = 0;
  svg.addEventListener('dblclick', (e) => zoomAbout(e.clientX, e.clientY, 0.5, true));

  drawPins();
  drawRoute();
  const first = d.select ? all.find((m) => m.area === d.select) : null;
  setSheet('peek');
  if (first) pick(first);
  else fillSheet();
  // Size the view once the phone has laid it out, then fly in to you (or the place asked for).
  requestAnimationFrame(() => {
    measure();
    if (!rect.width) return;
    const w = rect.width * DEFAULT_K;
    if (selected) {
      Object.assign(view, { x: selected.at.x, y: selected.at.y, w: w * 2 });
      apply(true);
      show(selected.at, w * 0.75);
    } else {
      Object.assign(view, { x: here.x, y: here.y, w: w * 2.2 });
      apply(true);
      show(here, w);
    }
  });
  new ResizeObserver(() => {
    measure();
    apply(true);
  }).observe(svg);
  return root;
}
