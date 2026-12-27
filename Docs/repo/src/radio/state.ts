/**
 * What the radio keeps in your save (`save.radio`): the radio clock, your favourites, your own playback and its
 * preferences, the earbuds' volume, and each radio you own (by its furniture uid): on or off, its volume, and
 * whether it's on CaliLabs FM or playing your music. Old saves start with nothing on.
 */
import type { Repeat, TrackPlay } from './schedule';
import { TRACK } from './library';

export interface RadioDevice {
  on: boolean;
  /** 0–1. */
  volume: number;
  mode: 'live' | 'tracks';
  tracks: TrackPlay | null;
}

export interface RadioSave {
  /** Seconds the game has been running (menus and the phone too): every radio and the earbuds read it. */
  clock: number;
  /** The broadcast's seed: one per save, so two saves don't hear the same running order. */
  seed: number;
  favourites: string[];
  /** On the earbuds: CaliLabs FM, your music, or nothing. */
  personal: { mode: 'off' | 'live' | 'tracks'; tracks: TrackPlay | null; volume: number };
  shuffle: boolean;
  repeat: Repeat;
  devices: Record<string, RadioDevice>;
}

export function defaultRadio(seed = Math.floor(Math.random() * 1e9)): RadioSave {
  return { clock: 0, seed, favourites: [], personal: { mode: 'off', tracks: null, volume: 0.8 }, shuffle: false, repeat: 'all', devices: {} };
}

const num = (v: unknown, d: number, lo = 0, hi = Infinity) => (typeof v === 'number' && Number.isFinite(v) ? Math.min(hi, Math.max(lo, v)) : d);
const REPEATS: Repeat[] = ['off', 'all', 'one'];

function tracks(raw: unknown): TrackPlay | null {
  const r = raw as Partial<TrackPlay> | null;
  if (!r || typeof r !== 'object' || !Array.isArray(r.order)) return null;
  const order = r.order.filter((x): x is string => typeof x === 'string' && !!TRACK[x]);
  if (!order.length) return null;
  return {
    order,
    index: Math.min(order.length - 1, Math.max(0, Math.floor(num(r.index, 0)))),
    startedAt: num(r.startedAt, 0, -1e9),
    pausedAt: r.pausedAt === null || r.pausedAt === undefined ? null : num(r.pausedAt, 0),
    shuffle: r.shuffle === true,
    repeat: REPEATS.includes(r.repeat as Repeat) ? (r.repeat as Repeat) : 'all',
  };
}

export function sanitiseRadio(raw: unknown): RadioSave {
  const out = defaultRadio();
  const r = raw as Partial<RadioSave> | null;
  if (!r || typeof r !== 'object') return out;
  out.clock = num(r.clock, 0);
  out.seed = Math.floor(num(r.seed, out.seed));
  if (Array.isArray(r.favourites)) out.favourites = [...new Set(r.favourites.filter((x) => typeof x === 'string' && !!TRACK[x]))];
  const p = r.personal as Partial<RadioSave['personal']> | undefined;
  if (p) {
    const t = tracks(p.tracks);
    out.personal = { mode: p.mode === 'live' || (p.mode === 'tracks' && t) ? p.mode : 'off', tracks: t, volume: num(p.volume, 0.8, 0, 1) };
  }
  out.shuffle = r.shuffle === true;
  out.repeat = REPEATS.includes(r.repeat as Repeat) ? (r.repeat as Repeat) : 'all';
  if (r.devices && typeof r.devices === 'object')
    for (const [uid, d] of Object.entries(r.devices as Record<string, Partial<RadioDevice>>)) {
      if (!d || typeof d !== 'object') continue;
      const t = tracks(d.tracks);
      out.devices[uid] = { on: d.on === true, volume: num(d.volume, 0.6, 0, 1), mode: d.mode === 'tracks' && t ? 'tracks' : 'live', tracks: t };
    }
  return out;
}
