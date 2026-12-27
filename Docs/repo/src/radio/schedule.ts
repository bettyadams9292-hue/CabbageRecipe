/**
 * CaliLabs FM's running order and your own music, as pure functions of a clock (radio/state.ts `clock`: seconds the
 * game's been running, menus and the phone included, saved with the game). Every radio and the earbuds read the
 * same broadcast at the same moment, so switching from one to another never starts a song again, and a radio left
 * on at home is where it should be when you walk back in, with nothing playing while you're away.
 *
 * The broadcast is built a segment at a time from a seed: songs from a shuffled bag (none twice till they've all
 * had a play), and between them now and then a sting or an ident, the presenter out of one song or into the next,
 * a bit of chat, or every three to five songs an ad break. Only what's recorded goes in (radio/clips.ts), so it
 * never schedules silence. Talk slots can be swapped at air time for something about your game that fits in the
 * same time (a late-night line after ten, news of a boss you've beaten: `liveClip`).
 */
import { CLIPS, clipLength, recorded, type Clip, type ClipKind, type RadioWorld } from './clips';
import { rotationTracks, trackLength, TRACK } from './library';

export interface Segment {
  start: number;
  length: number;
  kind: 'song' | 'clip';
  id: string;
  /** What the gap is for (a talk slot can be swapped for news that fits). */
  slot?: 'talk';
}

export interface Rules {
  /** Songs between ad breaks. */
  adEvery: [number, number];
  /** Ads in a break. */
  adsPerBreak: [number, number];
  /** Chance of the presenter in a gap between songs (when there's no break). */
  talk: number;
  /** Chance of a sting or ident in a gap. */
  ident: number;
}

export const RULES: Rules = { adEvery: [3, 5], adsPerBreak: [1, 2], talk: 0.45, ident: 0.35 };

function rng(seed: number): () => number {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) >>> 0;
    let t = a;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

/** A bag: each one once, shuffled, then again (never the same one either side of a refill). */
class Bag<T> {
  private left: T[] = [];
  private last: T | null = null;
  constructor(private all: readonly T[], private r: () => number) {}
  next(): T | null {
    if (!this.all.length) return null;
    if (!this.left.length) {
      this.left = [...this.all];
      for (let i = this.left.length - 1; i > 0; i--) {
        const j = Math.floor(this.r() * (i + 1));
        [this.left[i], this.left[j]] = [this.left[j], this.left[i]];
      }
      if (this.left.length > 1 && this.left[0] === this.last) [this.left[0], this.left[1]] = [this.left[1], this.left[0]];
    }
    this.last = this.left.shift()!;
    return this.last;
  }
}

const pool = (kinds: ClipKind[], skip: ReadonlySet<string>): Clip[] => CLIPS.filter((c) => kinds.includes(c.kind) && !c.when && recorded(c) && !skip.has(c.id));

/** The broadcast, built on demand from `seed`. Files that failed to load (`skip`) are left out. */
export class Broadcast {
  readonly segments: Segment[] = [];
  private r: () => number;
  private songs: Bag<string>;
  private stings: Bag<Clip>;
  private idents: Bag<Clip>;
  private talk: Bag<Clip>;
  private ads: Bag<Clip>;
  private adsIn: Bag<Clip>;
  private adsOut: Bag<Clip>;
  private outros: Bag<Clip>;
  private intros: Bag<Clip>;
  private sinceAd = 0;
  private adAt: number;
  private end = 0;

  constructor(readonly seed: number, readonly skip: ReadonlySet<string> = new Set(), private rules: Rules = RULES) {
    this.r = rng(seed);
    this.songs = new Bag(rotationTracks().filter((t) => !skip.has(t.id)).map((t) => t.id), this.r);
    this.stings = new Bag(pool(['sting'], skip), this.r);
    this.idents = new Bag(pool(['ident'], skip), this.r);
    this.talk = new Bag(pool(['chat', 'humour'], skip), this.r);
    this.ads = new Bag(CLIPS.filter((c) => c.kind === 'ad' && !c.when && recorded(c) && !skip.has(c.id)), this.r);
    this.adsIn = new Bag(pool(['ad_in'], skip), this.r);
    this.adsOut = new Bag(pool(['ad_out'], skip), this.r);
    this.outros = new Bag(pool(['outro'], skip).filter((c) => !c.track), this.r);
    this.intros = new Bag(pool(['intro'], skip).filter((c) => !c.track), this.r);
    this.adAt = this.between(rules.adEvery);
  }

  private between([a, b]: [number, number]): number {
    return a + Math.floor(this.r() * (b - a + 1));
  }

  private push(kind: Segment['kind'], id: string, slot?: Segment['slot']): void {
    const length = kind === 'song' ? trackLength(id) : clipLength(id);
    if (length <= 0) return;
    this.segments.push({ start: this.end, length, kind, id, ...(slot ? { slot } : {}) });
    this.end += length;
  }

  private own(kind: 'intro' | 'outro', track: string): Clip | undefined {
    return CLIPS.find((c) => c.kind === kind && c.track === track && recorded(c) && !this.skip.has(c.id));
  }

  /** One gap and the song after it. */
  private block(): void {
    const prev = [...this.segments].reverse().find((s) => s.kind === 'song')?.id;
    const song = this.songs.next();
    if (!song) {
      // Nothing to play at all: a sting on a loop rather than dead air (never happens with any song on disk).
      const s = this.stings.next();
      if (s) this.push('clip', s.id);
      else this.end += 60;
      return;
    }
    let talked = false;
    if (prev) {
      this.sinceAd++;
      if (this.sinceAd >= this.adAt) {
        const n = this.between(this.rules.adsPerBreak);
        const ads: Clip[] = [];
        for (let i = 0; i < n; i++) {
          const a = this.ads.next();
          if (a && !ads.includes(a)) ads.push(a);
        }
        if (ads.length) {
          const ain = this.adsIn.next();
          if (ain) this.push('clip', ain.id);
          for (const a of ads) this.push('clip', a.id);
          const out = this.r() < 0.5 ? this.adsOut.next() : null;
          const id = out ?? this.idents.next() ?? this.stings.next();
          if (id) this.push('clip', id.id);
          talked = true;
        }
        this.sinceAd = 0;
        this.adAt = this.between(this.rules.adEvery);
      }
      if (!talked && this.r() < this.rules.talk) {
        // The presenter: out of the last one, or a word, or (below) into the next.
        const roll = this.r();
        const out = roll < 0.4 ? this.own('outro', prev) ?? this.outros.next() : null;
        const chat = !out && roll < 0.75 ? this.talk.next() : null;
        if (out) this.push('clip', out.id);
        else if (chat) this.push('clip', chat.id, 'talk');
        talked = !!(out || chat);
      }
      if (!talked && this.r() < this.rules.ident) {
        const id = this.r() < 0.5 ? this.idents.next() ?? this.stings.next() : this.stings.next() ?? this.idents.next();
        if (id) this.push('clip', id.id);
      }
    } else {
      // Switch-on: the station's name first.
      const id = this.idents.next() ?? this.stings.next();
      if (id) this.push('clip', id.id);
    }
    if (!talked && this.r() < this.rules.talk * 0.6) {
      const into = this.own('intro', song) ?? this.intros.next();
      if (into) this.push('clip', into.id);
    }
    this.push('song', song);
  }

  /** What's on at time t, how far in, and what's next. */
  at(t: number): { seg: Segment; offset: number; next: Segment } {
    const time = Math.max(0, t);
    while (this.end <= time + 400) {
      const before = this.end;
      this.block();
      if (this.end === before) this.end += 1;
    }
    // Binary search the segment that holds t.
    let lo = 0;
    let hi = this.segments.length - 1;
    while (lo < hi) {
      const mid = (lo + hi + 1) >> 1;
      if (this.segments[mid].start <= time) lo = mid;
      else hi = mid - 1;
    }
    const seg = this.segments[lo];
    return { seg, offset: time - seg.start, next: this.segments[lo + 1] ?? seg };
  }
}

/**
 * At air time, a talk slot can carry something about your game that fits in the slot (late night, a district
 * you've been to, news of something that's happened), each said at most once in `recent`.
 */
export function liveClip(seg: Segment, world: RadioWorld | null, recent: ReadonlySet<string>, roll: number): string {
  if (seg.slot !== 'talk' || !world) return seg.id;
  const fits = CLIPS.filter((c) => (c.kind === 'late' || c.kind === 'district' || c.kind === 'world') && c.when?.(world) && recorded(c) && clipLength(c) <= seg.length + 0.25 && !recent.has(c.id));
  if (!fits.length || roll > 0.6) return seg.id;
  return fits[Math.floor(roll / 0.6 * fits.length) % fits.length].id;
}

// ---- your own music: a queue of songs, played from a start time on the same clock -----------------------

export type Repeat = 'off' | 'all' | 'one';

export interface TrackPlay {
  order: string[];
  index: number;
  /** Clock time the current song's 0:00 is at. */
  startedAt: number;
  /** Paused at this point in the song (null: playing). */
  pausedAt: number | null;
  shuffle: boolean;
  repeat: Repeat;
}

function shuffled(ids: string[], first: string, seed: number): string[] {
  const r = rng(seed);
  const rest = ids.filter((x) => x !== first);
  for (let i = rest.length - 1; i > 0; i--) {
    const j = Math.floor(r() * (i + 1));
    [rest[i], rest[j]] = [rest[j], rest[i]];
  }
  return [first, ...rest];
}

/** Start a song: the queue is `list` in order (or shuffled after it), from the song. */
export function playFrom(list: string[], id: string, clock: number, shuffle: boolean, repeat: Repeat): TrackPlay {
  const ids = list.filter((x) => trackLength(x) > 0);
  const order = shuffle ? shuffled(ids, id, Math.floor(clock * 7) + ids.length) : ids;
  return { order, index: Math.max(0, order.indexOf(id)), startedAt: clock, pausedAt: null, shuffle, repeat };
}

/** Where in the song you are. */
export function position(p: TrackPlay, clock: number): number {
  return p.pausedAt ?? clock - p.startedAt;
}

/**
 * Bring a queue up to the clock (songs that have finished move it on, as repeat and shuffle say). Returns the song
 * and how far in, or null once the queue's run out (repeat off).
 */
export function settleTracks(p: TrackPlay, clock: number): { id: string; offset: number } | null {
  for (let guard = 0; guard < 500; guard++) {
    const id = p.order[p.index];
    const len = id ? trackLength(id) : 0;
    if (!id || len <= 0) return null;
    const pos = position(p, clock);
    if (pos < len) return { id, offset: Math.max(0, pos) };
    if (p.pausedAt !== null) {
      p.pausedAt = 0;
      continue;
    }
    if (p.repeat === 'one') p.startedAt += len;
    else if (p.index + 1 < p.order.length) {
      p.index++;
      p.startedAt += len;
    } else if (p.repeat === 'all') {
      p.index = 0;
      if (p.shuffle) p.order = shuffled(p.order, p.order[Math.floor(clock) % p.order.length], Math.floor(clock));
      p.startedAt += len;
    } else return null;
  }
  return null;
}

export function skipNext(p: TrackPlay, clock: number): boolean {
  if (p.index + 1 < p.order.length) p.index++;
  else if (p.repeat !== 'off') p.index = 0;
  else return false;
  p.startedAt = clock;
  if (p.pausedAt !== null) p.pausedAt = 0;
  return true;
}

/** Back to the start of the song, or to the one before if you're in the first few seconds. */
export function skipPrev(p: TrackPlay, clock: number): void {
  if (position(p, clock) < 3) p.index = p.index > 0 ? p.index - 1 : p.repeat === 'all' ? p.order.length - 1 : 0;
  p.startedAt = clock;
  if (p.pausedAt !== null) p.pausedAt = 0;
}

export function seek(p: TrackPlay, clock: number, to: number): void {
  const len = trackLength(p.order[p.index] ?? '');
  const at = Math.max(0, Math.min(len - 0.5, to));
  if (p.pausedAt !== null) p.pausedAt = at;
  else p.startedAt = clock - at;
}

export function setPaused(p: TrackPlay, clock: number, paused: boolean): void {
  if (paused && p.pausedAt === null) p.pausedAt = position(p, clock);
  else if (!paused && p.pausedAt !== null) {
    p.startedAt = clock - p.pausedAt;
    p.pausedAt = null;
  }
}

/** Turn shuffle on or off, keeping the song that's on where it is. */
export function setShuffle(p: TrackPlay, on: boolean, all: string[], clock: number): void {
  const cur = p.order[p.index];
  p.shuffle = on;
  p.order = on ? shuffled(all.filter((x) => trackLength(x) > 0), cur, Math.floor(clock * 13)) : all.filter((x) => trackLength(x) > 0);
  p.index = Math.max(0, p.order.indexOf(cur));
}

export const knownTrack = (id: string): boolean => !!TRACK[id];
