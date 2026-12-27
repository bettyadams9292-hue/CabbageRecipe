/**
 * CaliLabs FM in play, out of Game.ts: the radio clock, what each output should be playing (the earbuds, the radio
 * in the room you're in), the volumes and ducking, and the controls the phone app and a radio's screen use. The
 * running order and the queue rules are pure (radio/schedule.ts); the sound is radio/RadioEngine.ts. Game hands it
 * a small host each frame.
 *
 * - The earbuds: only with CaliPods in your ears (wear slot `earbuds`). Personal: nobody else hears them, and they
 *   carry on through doors, cabs, the Metro, menus and the phone, never starting the song again.
 * - Radios: furniture in your house. Heard from where they stand: quieter the further off, panned to their side,
 *   muffled from the basement; not at all anywhere else (nothing streams for a radio you can't hear). One left on
 *   is just where the broadcast or its song has got to when you come back.
 * - With your earbuds playing, a radio in the room is turned down to nothing for you; its own state is untouched.
 * - In a fight it all dips under the fight; at a boss or a club bout, or when you're down, it goes quiet.
 */
import type { Progress } from '../progress/Progress';
import type { Settings } from '../save/Settings';
import { RadioEngine, type ChannelTarget } from '../radio/RadioEngine';
import { Broadcast, liveClip, playFrom, position, seek, setPaused, setShuffle, settleTracks, skipNext, skipPrev, type Repeat, type Segment, type TrackPlay } from '../radio/schedule';
import { CLIP, type RadioWorld } from '../radio/clips';
import { libraryTracks, TRACK, trackLength, type Track } from '../radio/library';
import { defaultRadio, type RadioDevice, type RadioSave } from '../radio/state';
import { RADIO_AUDIO } from '../radio/audio.generated';
import { FURNITURE } from '../property/catalogue';
import { clockOf, hourOf } from '../world/clock';

export const EARBUDS_ID = 'calipods';
export const RADIO_FURNITURE = 'radio';
/** How far a radio carries (m): full at arm's length, gone by here. */
const HEARD_TO = 13;

export interface RadioHost {
  progress(): Progress | null;
  settings(): Readonly<Settings>;
  /** Playing a story (not on the menus or the creator). */
  inGame(): boolean;
  /** The area you're in, and where you are in it. */
  where(): { area: string; x: number; z: number } | null;
  /** In a fight; at a boss or a club bout; knocked down. */
  fight(): 'none' | 'fight' | 'big';
  down(): boolean;
}

export interface NowPlaying {
  kind: 'song' | 'talk' | 'ad' | 'ident' | 'nothing';
  title: string;
  sub: string;
  art: string;
  track: Track | null;
  /** Seconds in, and the length (0: a live broadcast you can't see the end of). */
  at: number;
  length: number;
  paused: boolean;
}

export type Output = 'earbuds' | 'radio' | 'none';

export class RadioController {
  readonly engine: RadioEngine;
  private broadcast: Broadcast | null = null;
  private skip = new Set<string>();
  private since = 0;
  /** Talk slots swapped for news, fixed once decided so every output says the same thing. */
  private aired = new Map<number, string>();
  private recent = new Set<string>();
  private audibleNow = false;
  private inEarsNow = false;
  private earsGainNow = 0;
  /** Shown in the phone app (no browser alerts): why the last request didn't play. */
  notice = '';

  constructor(private readonly host: RadioHost) {
    this.engine = new RadioEngine((url) => {
      // A file that won't load: leave it out of the running order from here on.
      for (const t of Object.values(TRACK)) if (t.file === url) this.skip.add(t.id);
      for (const c of Object.values(CLIP)) if (c.file === url) this.skip.add(c.id);
      this.broadcast = null;
    });
  }

  private get save(): RadioSave | null {
    const p = this.host.progress();
    if (!p) return null;
    return (p.save.radio ??= defaultRadio());
  }

  get clock(): number {
    return this.save?.clock ?? 0;
  }

  // ---- the broadcast -------------------------------------------------------------------------------------

  private live(): Broadcast {
    const s = this.save!;
    if (!this.broadcast || this.broadcast.seed !== s.seed) this.broadcast = new Broadcast(s.seed, new Set(this.skip));
    return this.broadcast;
  }

  private world(): RadioWorld | null {
    const p = this.host.progress();
    if (!p) return null;
    const seen = new Set<string>([...Object.keys(p.save.districtHeat ?? {}), ...Object.keys(p.save.rep ?? {})]);
    return { has: (f) => !!p.save.flags[f], hour: hourOf(clockOf(p)), here: p.here, seen: (d) => seen.has(d) || p.here === d };
  }

  /** The clip or song actually on air in this segment (a talk slot may carry news). */
  private onAir(seg: Segment): string {
    if (seg.kind === 'song') return seg.id;
    let id = this.aired.get(seg.start);
    if (!id) {
      id = liveClip(seg, this.world(), this.recent, ((seg.start * 9301 + 49297) % 233280) / 233280);
      this.aired.set(seg.start, id);
      if (id !== seg.id) this.recent.add(id);
      if (this.aired.size > 64) this.aired.delete(this.aired.keys().next().value as number);
    }
    return id;
  }

  /** What's on CaliLabs FM now. */
  liveNow(): NowPlaying {
    if (!this.save) return { kind: 'nothing', title: 'CaliLabs FM', sub: '', art: '/art/radio/calilabs_fm.webp', track: null, at: 0, length: 0, paused: false };
    const { seg, offset } = this.live().at(this.clock);
    const id = this.onAir(seg);
    if (seg.kind === 'song') {
      const t = TRACK[id];
      return { kind: 'song', title: t.title, sub: t.artist, art: t.art, track: t, at: offset, length: seg.length, paused: false };
    }
    const c = CLIP[id];
    const kind = c?.kind === 'ad' ? 'ad' : c?.kind === 'sting' || c?.kind === 'ident' ? 'ident' : 'talk';
    const title = kind === 'ad' ? `Advert: ${c.brand}` : kind === 'ident' ? 'CaliLabs FM' : 'Kilowatt on the mic';
    const sub = kind === 'ad' ? 'A word from our sponsors' : kind === 'ident' ? 'The sound of the streets' : 'Live on CaliLabs FM';
    return { kind, title, sub, art: '/art/radio/calilabs_fm.webp', track: null, at: offset, length: seg.length, paused: false };
  }

  /** The next song on CaliLabs FM (for "Up next"), or null if there's nothing in the rotation. */
  upNext(): Track | null {
    if (!this.save) return null;
    const b = this.live();
    let { seg } = b.at(this.clock);
    for (let i = 0; i < 12; i++) {
      seg = b.at(seg.start + seg.length + 0.001).seg;
      if (seg.kind === 'song') return TRACK[seg.id] ?? null;
    }
    return null;
  }

  private liveTarget(vol: number): ChannelTarget {
    const b = this.live();
    const { seg, offset, next } = b.at(this.clock);
    const id = this.onAir(seg);
    const url = seg.kind === 'song' ? TRACK[id].file : CLIP[id].file;
    const nextUrl = next.kind === 'song' ? TRACK[next.id]?.file : CLIP[next.id]?.file;
    const voice = seg.kind === 'clip' && CLIP[id]?.voice !== 'instrumental' ? this.host.settings().voiceVolume ?? 0.9 : 1;
    return { url, offset, gain: vol * voice * (RADIO_AUDIO[url]?.gain ?? 1), next: nextUrl };
  }

  private tracksTarget(p: TrackPlay, vol: number): ChannelTarget | null {
    const at = settleTracks(p, this.clock);
    if (!at) return null;
    const t = TRACK[at.id];
    const nextId = p.order[(p.index + 1) % p.order.length];
    return { url: t.file, offset: at.offset, gain: vol * (RADIO_AUDIO[t.file]?.gain ?? 1), paused: p.pausedAt !== null, next: nextId ? TRACK[nextId]?.file : undefined };
  }

  // ---- each frame ------------------------------------------------------------------------------------------

  /** The radio's clock runs whenever a story's going (menus and the phone too); outputs are set four times a second. */
  tick(dt: number, now: number): void {
    const s = this.save;
    if (!s || !this.host.inGame()) {
      this.engine.set('personal', null, now);
      this.engine.set('room', null, now);
      this.audibleNow = false;
      this.inEarsNow = false;
      return;
    }
    s.clock += Math.min(dt, 0.25);
    this.since += dt;
    if (this.since < 0.25) return;
    this.since = 0;
    this.sync(now);
  }

  /** Earbuds in. */
  earbudsIn(): boolean {
    return this.host.progress()?.save.worn.earbuds?.id === EARBUDS_ID;
  }

  /** The room radio dips in a fight; your earbuds only stop for a boss or a knockdown (they're in your ears). */
  private duck(earbuds = false): number {
    if (this.host.down()) return 0;
    const f = this.host.fight();
    return f === 'big' ? 0 : f === 'fight' && !earbuds ? 0.5 : 1;
  }

  private sync(now: number): void {
    const s = this.save!;
    const duck = this.duck();
    // The earbuds: off if they're out (taken off, sold, lost), whatever was on.
    let personal: ChannelTarget | null = null;
    if (!this.earbudsIn() && s.personal.mode !== 'off') s.personal.mode = 'off';
    if (s.personal.mode === 'live') personal = this.liveTarget(s.personal.volume);
    else if (s.personal.mode === 'tracks' && s.personal.tracks) {
      personal = this.tracksTarget(s.personal.tracks, s.personal.volume);
      if (!personal) s.personal.mode = 'off';
    }
    if (personal) personal.gain *= this.duck(true);
    this.inEarsNow = !!personal && !personal.paused && personal.gain > 0.001;
    this.earsGainNow = personal && !personal.paused ? personal.gain : 0;
    this.engine.set('personal', personal, now);
    // The room: the loudest radio you can hear from where you stand.
    let room: ChannelTarget | null = null;
    const heard = this.heardRadio();
    if (heard) {
      const dev = s.devices[heard.uid];
      const t = dev.mode === 'tracks' && dev.tracks ? this.tracksTarget(dev.tracks, dev.volume) : this.liveTarget(dev.volume);
      if (t) {
        // Your own earbuds come first: the radio's still on, you just don't hear it over them.
        t.gain *= heard.level * duck * (personal && !personal.paused ? 0 : 1);
        t.pan = heard.pan;
        t.muffled = heard.muffled;
        room = t;
      } else if (dev.mode === 'tracks') dev.on = false;
    }
    this.engine.set('room', room, now);
    this.audibleNow = (!!personal && personal.gain > 0.001 && !personal.paused) || (!!room && room.gain > 0.001 && !room.paused);
  }

  /** A radio you can hear from here: in the house, or muffled from the basement under it. */
  private heardRadio(): { uid: string; level: number; pan: number; muffled: boolean } | null {
    const p = this.host.progress();
    const at = this.host.where();
    const s = this.save;
    if (!p || !at || !s) return null;
    const home = at.area === 'home';
    const under = at.area === 'basement';
    if (!home && !under) return null;
    let best: { uid: string; level: number; pan: number; muffled: boolean } | null = null;
    for (const f of p.save.property.furniture) {
      if (f.id !== RADIO_FURNITURE || !f.at) continue;
      const dev = s.devices[f.uid];
      if (!dev?.on) continue;
      const d = home ? Math.hypot(f.at.x - at.x, (f.at.z - at.z) * 1.2) : 6;
      const level = under ? 0.22 : Math.max(0, 1 - Math.max(0, d - 1) / (HEARD_TO - 1)) ** 1.6;
      if (level <= 0.01) continue;
      const pan = home ? Math.max(-0.8, Math.min(0.8, (f.at.x - at.x) / 5)) : 0;
      if (!best || level > best.level) best = { uid: f.uid, level, pan, muffled: under };
    }
    return best;
  }

  /** Something you can hear is playing (the game's own music steps aside). */
  get audible(): boolean {
    return this.audibleNow && this.engine.ready;
  }

  /** Your earbuds are playing: the game's own sounds go quiet under them (Game.updateMusic). */
  get inEars(): boolean {
    return this.inEarsNow && this.engine.ready;
  }

  /** Your earbuds should be playing (whether or not the browser has let sound start yet): for tests. */
  get inEarsWanted(): boolean {
    return this.inEarsNow;
  }

  /** What your earbuds are playing at, 0 to 1 (before the Radio volume setting): for tests. */
  get earbudsGain(): number {
    return this.earsGainNow;
  }

  /** Something should be playing (whether or not the browser has let sound start yet): for tests and the app. */
  get wanted(): boolean {
    return this.audibleNow;
  }

  // ---- the earbuds (the phone app) -----------------------------------------------------------------------

  /** Why you can't listen on the earbuds now, or null. */
  personalRefusal(): string | null {
    if (!this.host.progress()) return 'Start or load a game first.';
    if (!this.earbudsIn()) return 'Put your CaliPods in to listen. Wear them from Pockets & bag (they go in the Earbuds slot).';
    return null;
  }

  output(): Output {
    const s = this.save;
    if (!s) return 'none';
    if (s.personal.mode !== 'off' && this.earbudsIn()) return 'earbuds';
    return this.heardRadio() ? 'radio' : 'none';
  }

  listenLive(): boolean {
    const why = this.personalRefusal();
    this.notice = why ?? '';
    if (why) return false;
    this.save!.personal.mode = 'live';
    this.since = 1;
    return true;
  }

  stopPersonal(): void {
    if (this.save) this.save.personal.mode = 'off';
    this.since = 1;
  }

  /** Play a song now (and the rest of `list` after it). */
  playTrack(id: string, list: string[] = libraryTracks().map((t) => t.id)): boolean {
    const why = this.personalRefusal();
    this.notice = why ?? '';
    if (why || !trackLength(id)) return false;
    const s = this.save!;
    s.personal.tracks = playFrom(list, id, this.clock, s.shuffle, s.repeat);
    s.personal.mode = 'tracks';
    this.since = 1;
    return true;
  }

  private mine(): TrackPlay | null {
    const s = this.save;
    return s?.personal.mode === 'tracks' ? s.personal.tracks : null;
  }

  togglePause(): void {
    const t = this.mine();
    if (t) setPaused(t, this.clock, t.pausedAt === null);
    this.since = 1;
  }

  next(): void {
    const t = this.mine();
    if (t && !skipNext(t, this.clock)) this.stopPersonal();
    this.since = 1;
  }

  prev(): void {
    const t = this.mine();
    if (t) skipPrev(t, this.clock);
    this.since = 1;
  }

  seekTo(seconds: number): void {
    const t = this.mine();
    if (t) seek(t, this.clock, seconds);
    this.since = 1;
  }

  setShuffle(on: boolean): void {
    const s = this.save;
    if (!s) return;
    s.shuffle = on;
    const t = this.mine();
    if (t) setShuffle(t, on, libraryTracks().map((x) => x.id), this.clock);
  }

  setRepeat(r: Repeat): void {
    const s = this.save;
    if (!s) return;
    s.repeat = r;
    const t = this.mine();
    if (t) t.repeat = r;
  }

  /** The radio's save (a new game's if there's none yet). */
  state(): RadioSave {
    return this.save ?? defaultRadio();
  }

  personalVolume(): number {
    return this.save?.personal.volume ?? 0.8;
  }

  setPersonalVolume(v: number): void {
    if (this.save) this.save.personal.volume = Math.max(0, Math.min(1, v));
    this.since = 1;
  }

  /** What's on the earbuds. */
  personalNow(): NowPlaying | null {
    const s = this.save;
    if (!s || s.personal.mode === 'off') return null;
    if (s.personal.mode === 'live') return this.liveNow();
    const t = s.personal.tracks;
    if (!t) return null;
    const at = settleTracks(t, this.clock);
    if (!at) return null;
    const tr = TRACK[at.id];
    return { kind: 'song', title: tr.title, sub: tr.artist, art: tr.art, track: tr, at: position(t, this.clock), length: trackLength(tr), paused: t.pausedAt !== null };
  }

  isFavourite(id: string): boolean {
    return !!this.save?.favourites.includes(id);
  }

  toggleFavourite(id: string): void {
    const s = this.save;
    if (!s || !TRACK[id]) return;
    s.favourites = s.favourites.includes(id) ? s.favourites.filter((x) => x !== id) : [...s.favourites, id];
  }

  // ---- a radio you own (its screen) ----------------------------------------------------------------------

  device(uid: string): RadioDevice {
    const s = this.save!;
    return (s.devices[uid] ??= { on: false, volume: 0.6, mode: 'live', tracks: null });
  }

  deviceNow(uid: string): NowPlaying | null {
    const d = this.device(uid);
    if (!d.on) return null;
    if (d.mode === 'live' || !d.tracks) return this.liveNow();
    const at = settleTracks(d.tracks, this.clock);
    if (!at) return null;
    const tr = TRACK[at.id];
    return { kind: 'song', title: tr.title, sub: tr.artist, art: tr.art, track: tr, at: at.offset, length: trackLength(tr), paused: false };
  }

  setDevice(uid: string, patch: Partial<Pick<RadioDevice, 'on' | 'volume' | 'mode'>>): void {
    const d = this.device(uid);
    Object.assign(d, patch);
    if (d.mode === 'tracks' && !d.tracks) {
      const all = libraryTracks().map((t) => t.id);
      if (all.length) d.tracks = playFrom(all, all[0], this.clock, true, 'all');
      else d.mode = 'live';
    }
    this.since = 1;
  }

  devicePlay(uid: string, id: string): void {
    const d = this.device(uid);
    d.tracks = playFrom(libraryTracks().map((t) => t.id), id, this.clock, this.save!.shuffle, 'all');
    d.mode = 'tracks';
    d.on = true;
    this.since = 1;
  }

  deviceSkip(uid: string, dir: 1 | -1): void {
    const d = this.device(uid);
    if (d.mode !== 'tracks' || !d.tracks) return;
    if (dir > 0) skipNext(d.tracks, this.clock);
    else skipPrev(d.tracks, this.clock);
    this.since = 1;
  }

  /** Radios you've bought (placed or in storage), for a name: "Radio (living room)". */
  static isRadio(id: string): boolean {
    return id === RADIO_FURNITURE && !!FURNITURE[id];
  }
}
