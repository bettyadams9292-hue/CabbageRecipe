import type { Settings } from '../save/Settings';

/**
 * Recorded sets: `sfx_<set>_<n>` in the asset manifest (see public/audio/CREDITS.md). Everything from
 * `swing` on is original, rendered offline by tools/audio/make_sounds.py.
 */
type SoundSet = 'punch_medium' | 'punch_heavy' | 'body_medium' | 'body_heavy' | 'step' | 'glass' | 'metal' | 'cloth' | 'coins' | 'door_open' | 'door_close'
  | 'swing' | 'tell' | 'danger' | 'ui_move' | 'ui_confirm'
  | 'house_fridge_open' | 'house_fridge_close' | 'house_cupboard' | 'house_chop' | 'house_clink' | 'house_eat' | 'house_flush' | 'house_tap_on' | 'house_switch';

/** Loops kept for seamless playback: the file is the loop plus this margin either side (MP3 priming). */
const LOOP_PAD = 0.1;

/**
 * Web Audio sound engine. Fights use recorded impacts, body falls, cloth and
 * footsteps (Kenney, CC0), layered with a little synthesis for weight. Each
 * play picks a different take than last time, nudges the pitch and level, so
 * a flurry never sounds like one sample on repeat. Whooshes, the parry tell,
 * menu sounds, the house and the street's ambience are original recordings
 * made by tools/audio/make_sounds.py. Every recorded sound falls back to its
 * synthesised version if its file hasn't loaded.
 */
/** The game's sound effects under CaliPods: faint, so the song is on top. */
export const EARBUDS_SFX = 0.12;

export class AudioManager {
  private ctx: AudioContext | null = null;
  private master!: GainNode;
  private sfx!: GainNode;
  private ambience!: GainNode;
  private music!: GainNode;
  /** CaliLabs FM (radio/RadioEngine.ts): the radios and the earbuds, under their own volume. */
  private radio!: GainNode;
  private unlockHooks: ((ctx: AudioContext, out: GainNode) => void)[] = [];
  private noiseBuffer!: AudioBuffer;
  private ambienceStarted = false;
  private settings: Settings;

  /** Recorded sounds: raw bytes as they arrive, decoded once audio is unlocked. */
  private raw = new Map<string, ArrayBuffer>();
  private decoded = new Map<string, AudioBuffer>();
  private lastTake = new Map<string, number>();

  constructor(settings: Settings) {
    this.settings = settings;
  }

  /** Hand over a recorded sound's file (id like `sfx_punch_heavy_2`); it's decoded when audio is allowed. */
  addRecorded(id: string, data: ArrayBuffer): void {
    this.raw.set(id, data);
    if (this.ctx) this.decode(id);
  }

  /**
   * A song decoded is about 60 MB of samples (two and a half minutes of 48 kHz stereo): only the one that's
   * wanted is decoded, and the others are let go (their small MP3 stays, to decode again if they come back),
   * so a phone isn't holding every song at once.
   */
  private static isSong(id: string): boolean {
    return id.startsWith('sfx_music_');
  }
  private decoding = new Set<string>();

  private decode(id: string): void {
    const data = this.raw.get(id);
    if (!data || !this.ctx || this.decoded.has(id) || this.decoding.has(id)) return;
    if (AudioManager.isSong(id) && id !== `sfx_music_${this.musicWant}`) return;
    this.decoding.add(id);
    // decodeAudioData takes ownership of the buffer: give it a copy.
    this.ctx.decodeAudioData(data.slice(0)).then(
      (b) => {
        this.decoding.delete(id);
        this.decoded.set(id, b);
        if (id === 'sfx_amb_night_0') this.upgradeAmbience();
        if (id === `sfx_music_${this.musicWant}`) this.syncMusic();
      },
      () => {
        this.decoding.delete(id);
        this.raw.delete(id);
      },
    );
  }

  /** A take from a recorded set, never the same one twice running; null while none are ready. */
  private take(set: SoundSet): AudioBuffer | null {
    const ready: number[] = [];
    for (let i = 0; i < 6; i++) if (this.decoded.has(`sfx_${set}_${i}`)) ready.push(i);
    if (!ready.length) return null;
    const last = this.lastTake.get(set);
    const pool = ready.length > 1 ? ready.filter((i) => i !== last) : ready;
    const i = pool[Math.floor(Math.random() * pool.length)];
    this.lastTake.set(set, i);
    return this.decoded.get(`sfx_${set}_${i}`)!;
  }

  /** Play a take with a little random pitch and level. Returns false if the set isn't loaded (use the synth). */
  private play(set: SoundSet, gain: number, rate = 1, delay = 0, spread = 0.06): boolean {
    const buf = this.take(set);
    if (!buf || !this.ctx) return false;
    const src = this.ctx.createBufferSource();
    src.buffer = buf;
    src.playbackRate.value = rate * (1 + (Math.random() * 2 - 1) * spread);
    const g = this.ctx.createGain();
    g.gain.value = gain * (0.9 + Math.random() * 0.2);
    src.connect(g).connect(this.sfx);
    src.start(this.ctx.currentTime + delay);
    return true;
  }

  /** Tab hidden or phone locked: stop the audio clock (music, loops and the synthesised beds), so nothing plays
   * or burns battery out of sight; picked up where it was when the page comes back. */
  private hiddenStop = false;
  setPageHidden(hidden: boolean): void {
    if (!this.ctx) return;
    if (hidden && this.ctx.state === 'running') {
      this.hiddenStop = true;
      void this.ctx.suspend();
    } else if (!hidden && this.hiddenStop) {
      this.hiddenStop = false;
      void this.ctx.resume();
    }
  }

  /** Browsers only allow audio after a user gesture; call from the first click/tap/key. */
  unlock(): void {
    if (this.ctx) {
      if (this.ctx.state === 'suspended') void this.ctx.resume();
      return;
    }
    const Ctx = window.AudioContext ?? (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
    if (!Ctx) return;
    this.ctx = new Ctx();
    this.master = this.ctx.createGain();
    this.sfx = this.ctx.createGain();
    this.ambience = this.ctx.createGain();
    this.sfx.connect(this.master);
    this.ambience.connect(this.master);
    this.music = this.ctx.createGain();
    this.music.connect(this.master);
    this.radio = this.ctx.createGain();
    this.radio.connect(this.master);
    this.master.connect(this.ctx.destination);
    this.noiseBuffer = this.makeNoise(2);
    this.applySettings(this.settings);
    for (const id of this.raw.keys()) this.decode(id);
    this.syncMusic();
    for (const fn of this.unlockHooks) fn(this.ctx, this.radio);
  }

  /** The radio's way out (null until audio's allowed): its context and its bus, under Radio volume. */
  radioOut(): { ctx: AudioContext; out: GainNode } | null {
    return this.ctx ? { ctx: this.ctx, out: this.radio } : null;
  }

  /** Called (within the user's first tap) once audio is allowed: the radio primes its players there (iOS). */
  onUnlock(fn: (ctx: AudioContext, out: GainNode) => void): void {
    this.unlockHooks.push(fn);
    if (this.ctx) fn(this.ctx, this.radio);
  }

  applySettings(s: Settings): void {
    this.settings = s;
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    this.master.gain.setTargetAtTime(s.masterVolume, t, 0.05);
    this.sfx.gain.setTargetAtTime(s.effectsVolume * this.earbudsLevel, t, 0.05);
    this.ambience.gain.setTargetAtTime(s.ambienceVolume * 0.6 * this.ambienceLevel, t, 0.2);
    this.music.gain.setTargetAtTime(s.musicVolume * 0.5, t, 0.2);
    this.radio.gain.setTargetAtTime((s.radioVolume ?? 0.8) * 0.5, t, 0.2);
  }

  private makeNoise(seconds: number): AudioBuffer {
    const ctx = this.ctx!;
    const buf = ctx.createBuffer(1, Math.floor(ctx.sampleRate * seconds), ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    return buf;
  }

  private noise(dest: AudioNode, start: number, dur: number, filterType: BiquadFilterType, freq: number, gain: number, q = 1): BiquadFilterNode {
    const ctx = this.ctx!;
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    const filter = ctx.createBiquadFilter();
    filter.type = filterType;
    filter.frequency.value = freq;
    filter.Q.value = q;
    const g = ctx.createGain();
    g.gain.setValueAtTime(gain, start);
    g.gain.exponentialRampToValueAtTime(0.0001, start + dur);
    src.connect(filter).connect(g).connect(dest);
    src.start(start, Math.random() * 1.5);
    src.stop(start + dur + 0.02);
    return filter;
  }

  private thump(dest: AudioNode, start: number, freq: number, dur: number, gain: number): void {
    const ctx = this.ctx!;
    const osc = ctx.createOscillator();
    osc.type = 'sine';
    osc.frequency.setValueAtTime(freq, start);
    osc.frequency.exponentialRampToValueAtTime(Math.max(30, freq * 0.4), start + dur);
    const g = ctx.createGain();
    g.gain.setValueAtTime(gain, start);
    g.gain.exponentialRampToValueAtTime(0.0001, start + dur);
    osc.connect(g).connect(dest);
    osc.start(start);
    osc.stop(start + dur + 0.02);
  }

  /** Swing: a whoosh, with the rustle of clothes behind it; heavier moves are lower and longer. */
  swing(heavy: boolean): void {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const cloth = this.play('cloth', heavy ? 0.32 : 0.2, heavy ? 0.85 : 1.15, 0, 0.1);
    if (this.play('swing', heavy ? 0.42 : 0.26, heavy ? 0.78 : 1.2, 0, 0.08)) return;
    const f = this.noise(this.sfx, t, heavy ? 0.22 : 0.12, 'bandpass', heavy ? 700 : 1400, (heavy ? 0.25 : 0.15) * (cloth ? 0.75 : 1), 1.2);
    f.frequency.setValueAtTime(heavy ? 400 : 900, t);
    f.frequency.exponentialRampToValueAtTime(heavy ? 1500 : 2600, t + (heavy ? 0.2 : 0.1));
  }

  /**
   * Body impact; weight 0 (jab) .. 1 (heavy). A recorded punch (lighter takes pitched up for jabs), a
   * body thud under the heavy ones, and a short synthesised low end so it lands in the chest.
   */
  impact(weight: number, clean: boolean): void {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const pitch = 1 + (Math.random() - 0.5) * 0.15;
    const heavy = weight >= 0.7;
    const recorded = heavy ? this.play('punch_heavy', 0.95, 0.95) : this.play('punch_medium', 0.5 + weight * 0.5, 1.12 - weight * 0.15);
    if (recorded) {
      if (heavy) this.play('body_heavy', 0.35, 1.05, 0.01);
      if (clean) this.play('punch_heavy', 0.3, 1.25, 0.012);
      this.thump(this.sfx, t, (100 - weight * 40) * pitch, 0.08 + weight * 0.12, 0.25 + weight * 0.25);
      return;
    }
    this.thump(this.sfx, t, (110 - weight * 45) * pitch, 0.12 + weight * 0.18, 0.7 + weight * 0.3);
    this.noise(this.sfx, t, 0.05 + weight * 0.06, 'lowpass', 2200 - weight * 900, 0.55 + weight * 0.25);
    if (clean) this.noise(this.sfx, t, 0.08, 'highpass', 3500, 0.25);
  }

  /** Blocked hit: a dull, padded thud on the forearms with a slap on top. */
  block(): void {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const recorded = this.play('body_medium', 0.6, 1.15);
    this.noise(this.sfx, t, 0.06, 'bandpass', 1800, recorded ? 0.22 : 0.45, 2);
    if (!recorded) this.thump(this.sfx, t, 160, 0.08, 0.35);
  }

  /** An enemy squaring up to parry: a short, bright scrape you learn to listen for. */
  tell(): void {
    if (!this.ctx) return;
    if (this.play('tell', 0.4, 1, 0, 0.04)) return;
    const t = this.ctx.currentTime;
    this.noise(this.sfx, t, 0.07, 'bandpass', 5200, 0.22, 6);
  }

  /** A big shot being loaded up at you: a low swell you learn to block or move on. */
  danger(): void {
    if (!this.ctx) return;
    if (this.play('danger', 0.45, 1, 0, 0.03)) return;
    const t = this.ctx.currentTime;
    const f = this.noise(this.sfx, t, 0.18, 'bandpass', 300, 0.2, 2);
    f.frequency.setValueAtTime(220, t);
    f.frequency.exponentialRampToValueAtTime(520, t + 0.16);
  }

  guardBreak(): void {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const recorded = this.play('punch_heavy', 1, 0.82);
    if (recorded) this.play('body_heavy', 0.6, 0.9, 0.02);
    this.noise(this.sfx, t, 0.25, 'bandpass', 900, recorded ? 0.3 : 0.6, 0.8);
    this.thump(this.sfx, t, 90, 0.3, recorded ? 0.5 : 0.8);
  }

  /** Hitting the floor: the body lands a beat after the blow. */
  knockdown(): void {
    if (!this.ctx) return;
    if (this.play('body_heavy', 1, 0.88, 0.25)) {
      this.play('step', 0.35, 0.8, 0.32);
      this.thump(this.sfx, this.ctx.currentTime + 0.25, 65, 0.25, 0.45);
      return;
    }
    const t = this.ctx.currentTime + 0.25;
    this.thump(this.sfx, t, 70, 0.35, 0.9);
    this.noise(this.sfx, t, 0.3, 'lowpass', 600, 0.5);
  }

  /** Out cold: the big shot, then the body going down. */
  ko(): void {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    if (this.play('punch_heavy', 1, 0.82)) {
      this.play('body_heavy', 1, 0.8, 0.38);
      this.thump(this.sfx, t, 55, 0.6, 0.6);
      return;
    }
    this.thump(this.sfx, t, 55, 0.9, 1);
    this.noise(this.sfx, t, 0.7, 'lowpass', 400, 0.4);
  }

  step(): void {
    if (!this.ctx) return;
    if (this.play('step', 0.16, 1, 0, 0.08)) return;
    this.noise(this.sfx, this.ctx.currentTime, 0.05, 'bandpass', 500 + Math.random() * 200, 0.08, 1.5);
  }

  /** A bottle smashing (or another weapon breaking). */
  smash(glass: boolean): void {
    if (!this.ctx) return;
    if (glass ? this.play('glass', 0.8) : this.play('metal', 0.5, 0.8)) return;
    this.noise(this.sfx, this.ctx.currentTime, 0.25, 'highpass', glass ? 4000 : 1500, 0.35);
  }

  /** Picking up cash. */
  coins(): void {
    if (!this.ctx) return;
    if (!this.play('coins', 0.55)) this.uiConfirm();
  }

  /** Going in or out of a building. */
  door(): void {
    if (!this.ctx) return;
    if (this.play('door_open', 0.5)) this.play('door_close', 0.45, 1, 0.55);
  }

  uiMove(): void {
    if (!this.ctx) return;
    if (this.play('ui_move', 0.14, 1, 0, 0.05)) return;
    this.noise(this.sfx, this.ctx.currentTime, 0.03, 'highpass', 4000, 0.08);
  }

  uiConfirm(): void {
    if (!this.ctx) return;
    if (this.play('ui_confirm', 0.32, 1, 0, 0.02)) return;
    this.thump(this.sfx, this.ctx.currentTime, 220, 0.12, 0.3);
  }

  /** Cash machine software (ui/atmUI.ts): keypad clicks, a confirm double beep, a low error buzz, notes counted. */
  atm(kind: 'key' | 'ok' | 'err' | 'count'): void {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    const beep = (at: number, freq: number, dur: number, gain: number, type: OscillatorType = 'square') => {
      const ctx = this.ctx!;
      const osc = ctx.createOscillator();
      osc.type = type;
      osc.frequency.setValueAtTime(freq, at);
      const g = ctx.createGain();
      g.gain.setValueAtTime(0.0001, at);
      g.gain.linearRampToValueAtTime(gain, at + 0.005);
      g.gain.setValueAtTime(gain, at + dur - 0.01);
      g.gain.linearRampToValueAtTime(0.0001, at + dur);
      osc.connect(g).connect(this.sfx);
      osc.start(at);
      osc.stop(at + dur + 0.02);
    };
    if (kind === 'key') beep(t, 1320, 0.06, 0.035);
    else if (kind === 'ok') {
      beep(t, 1046, 0.09, 0.04);
      beep(t + 0.12, 1568, 0.12, 0.04);
    } else if (kind === 'err') beep(t, 220, 0.32, 0.05, 'sawtooth');
    else for (let i = 0; i < 9; i++) this.noise(this.sfx, t + i * 0.055, 0.035, 'bandpass', 2600, 0.05);
  }

  // ---- the house (Stage 12) ----

  private loops = new Map<string, { stop: () => void }>();

  /** A filtered-noise loop that fades in and out: running water, the shower, a sizzling pan. */
  loop(id: 'shower' | 'tap' | 'sizzle' | 'oven', on: boolean): void {
    const cur = this.loops.get(id);
    if (!on) {
      cur?.stop();
      this.loops.delete(id);
      return;
    }
    if (!this.ctx || cur) return;
    const ctx = this.ctx;
    const rec = this.decoded.get(`sfx_loop_${id}_0`);
    if (rec) {
      this.loops.set(id, this.recordedLoop(rec, this.sfx, { shower: 0.3, tap: 0.22, sizzle: 0.22, oven: 0.2 }[id], 0.3));
      return;
    }
    const src = ctx.createBufferSource();
    src.buffer = this.noiseBuffer;
    src.loop = true;
    const f = ctx.createBiquadFilter();
    const g = ctx.createGain();
    const t = ctx.currentTime;
    const spec = { shower: ['bandpass', 2600, 0.5, 0.22], tap: ['bandpass', 3200, 0.8, 0.12], sizzle: ['highpass', 5000, 0.7, 0.1], oven: ['lowpass', 180, 0.7, 0.12] } as const;
    const [type, freq, q, vol] = spec[id];
    f.type = type;
    f.frequency.value = freq;
    f.Q.value = q;
    g.gain.setValueAtTime(0.0001, t);
    g.gain.exponentialRampToValueAtTime(vol, t + 0.3);
    // Crackle on the pan: the level wobbles.
    let lfo: OscillatorNode | null = null;
    if (id === 'sizzle' || id === 'shower') {
      lfo = ctx.createOscillator();
      lfo.frequency.value = id === 'sizzle' ? 13 : 3;
      const lg = ctx.createGain();
      lg.gain.value = vol * 0.35;
      lfo.connect(lg).connect(g.gain);
      lfo.start();
    }
    src.connect(f).connect(g).connect(this.sfx);
    src.start();
    this.loops.set(id, {
      stop: () => {
        const now = ctx.currentTime;
        g.gain.cancelScheduledValues(now);
        g.gain.setValueAtTime(Math.max(0.0001, g.gain.value), now);
        g.gain.exponentialRampToValueAtTime(0.0001, now + 0.35);
        src.stop(now + 0.4);
        lfo?.stop(now + 0.4);
      },
    });
  }

  /** Play a recorded loop between its pads, fading in; returns how to fade it out and stop. */
  private recordedLoop(buf: AudioBuffer, dest: AudioNode, vol: number, fadeIn: number, song?: { loopStart: number; loopEnd: number; from: number }): { stop: () => number } {
    const ctx = this.ctx!;
    const src = ctx.createBufferSource();
    src.buffer = buf;
    src.loop = true;
    src.loopStart = song ? song.loopStart : LOOP_PAD;
    src.loopEnd = song ? Math.min(song.loopEnd, buf.duration) : buf.duration - LOOP_PAD;
    const g = ctx.createGain();
    const t = ctx.currentTime;
    g.gain.setValueAtTime(0.0001, t);
    g.gain.exponentialRampToValueAtTime(vol, t + fadeIn);
    src.connect(g).connect(dest);
    const from = song ? song.from : LOOP_PAD;
    src.start(t, from);
    return {
      // Fades out and stops; says where in the buffer it had got to (so a song can carry on from there).
      stop: () => {
        const now = ctx.currentTime;
        let at = from + (now - t);
        if (at > src.loopEnd) at = src.loopStart + ((at - src.loopStart) % (src.loopEnd - src.loopStart));
        g.gain.cancelScheduledValues(now);
        g.gain.setValueAtTime(Math.max(0.0001, g.gain.value), now);
        g.gain.exponentialRampToValueAtTime(0.0001, now + 0.35);
        src.stop(now + 0.4);
        return at;
      },
    };
  }

  stopLoops(): void {
    for (const id of [...this.loops.keys()]) this.loop(id as 'shower', false);
  }

  /** One-off household sounds. */
  house(kind: 'fridge_open' | 'fridge_close' | 'cupboard' | 'chop' | 'clink' | 'eat' | 'flush' | 'tap_on' | 'switch' | 'bed' | 'brush'): void {
    if (!this.ctx) return;
    const gain: Partial<Record<typeof kind, number>> = { fridge_open: 0.5, fridge_close: 0.55, cupboard: 0.5, chop: 0.45, clink: 0.3, eat: 0.4, flush: 0.5, tap_on: 0.35, switch: 0.4 };
    const g = gain[kind];
    if (g !== undefined && this.play(`house_${kind}` as SoundSet, g, 1, 0, kind === 'chop' || kind === 'clink' || kind === 'eat' ? 0.06 : 0.03)) return;
    const t = this.ctx.currentTime;
    switch (kind) {
      case 'fridge_open':
        this.noise(this.sfx, t, 0.12, 'lowpass', 700, 0.35);
        this.thump(this.sfx, t + 0.02, 120, 0.1, 0.2);
        break;
      case 'fridge_close':
        this.thump(this.sfx, t, 90, 0.18, 0.5);
        this.noise(this.sfx, t, 0.08, 'lowpass', 900, 0.3);
        break;
      case 'cupboard':
        this.thump(this.sfx, t, 180, 0.08, 0.35);
        this.noise(this.sfx, t, 0.05, 'bandpass', 1500, 0.2, 2);
        break;
      case 'chop':
        this.thump(this.sfx, t, 240 + Math.random() * 40, 0.05, 0.3);
        this.noise(this.sfx, t, 0.03, 'highpass', 2500, 0.15);
        break;
      case 'clink':
        this.noise(this.sfx, t, 0.12, 'bandpass', 4200 + Math.random() * 800, 0.18, 12);
        break;
      case 'eat':
        for (let i = 0; i < 3; i++) this.noise(this.sfx, t + i * 0.07, 0.05, 'bandpass', 1200 + Math.random() * 600, 0.1, 2);
        break;
      case 'flush': {
        const f = this.noise(this.sfx, t, 2.2, 'bandpass', 900, 0.35, 0.6);
        f.frequency.setValueAtTime(600, t);
        f.frequency.exponentialRampToValueAtTime(1800, t + 0.6);
        f.frequency.exponentialRampToValueAtTime(400, t + 2.2);
        this.noise(this.sfx, t, 0.1, 'highpass', 3000, 0.15);
        break;
      }
      case 'tap_on':
        this.noise(this.sfx, t, 0.06, 'highpass', 3000, 0.12);
        break;
      case 'switch':
        this.noise(this.sfx, t, 0.03, 'highpass', 5000, 0.2);
        this.thump(this.sfx, t, 300, 0.04, 0.15);
        break;
      case 'bed':
        this.noise(this.sfx, t, 0.4, 'lowpass', 500, 0.25);
        break;
      case 'brush':
        for (let i = 0; i < 4; i++) this.noise(this.sfx, t + i * 0.09, 0.07, 'bandpass', 5000, 0.08, 3);
        break;
    }
  }

  /** How much of the game's own sound effects come through: all of it, or a little under CaliPods. */
  private earbudsLevel = 1;

  /**
   * CaliPods playing: the songs are what you hear. The fight and the town come through faintly (`EARBUDS_SFX`),
   * as through real earbuds; the street bed and the game's music are off (Game.updateMusic). Safe every frame.
   */
  setEarbuds(on: boolean): void {
    const level = on ? EARBUDS_SFX : 1;
    if (level === this.earbudsLevel) return;
    this.earbudsLevel = level;
    if (!this.ctx) return;
    this.sfx.gain.setTargetAtTime((this.settings?.effectsVolume ?? 1) * level, this.ctx.currentTime, 0.25);
  }

  private ambienceStop: (() => void) | null = null;
  private ambienceRecorded = false;
  /** How much of the street bed to hear where you are (0 on the menus); see `setAmbienceLevel`. */
  private ambienceLevel = 0;

  /**
   * The street's night bed (traffic, sirens, dogs) belongs on the street: none on the menus, faint through
   * the walls indoors, and kept under the music when a track is playing. Safe to call every frame.
   */
  setAmbienceLevel(level: number): void {
    if (Math.abs(level - this.ambienceLevel) < 0.001) return;
    this.ambienceLevel = level;
    if (!this.ctx) return;
    // A quick fade out (leaving the street for the menu), a slower one back in.
    this.ambience.gain.setTargetAtTime((this.settings?.ambienceVolume ?? 1) * 0.6 * level, this.ctx.currentTime, level === 0 ? 0.15 : 0.6);
  }

  /** Night-time city bed: the recorded estate at night, or synthesised traffic rumble and wind until it loads. */
  startAmbience(): void {
    if (!this.ctx || this.ambienceStarted) return;
    this.ambienceStarted = true;
    if (this.upgradeAmbience()) return;
    const ctx = this.ctx;
    const src = ctx.createBufferSource();
    src.buffer = this.makeNoise(4);
    src.loop = true;
    const low = ctx.createBiquadFilter();
    low.type = 'lowpass';
    low.frequency.value = 260;
    const g = ctx.createGain();
    g.gain.value = 0.5;
    // Slow swell like passing traffic.
    const lfo = ctx.createOscillator();
    lfo.frequency.value = 0.07;
    const lfoGain = ctx.createGain();
    lfoGain.gain.value = 0.25;
    lfo.connect(lfoGain).connect(g.gain);
    src.connect(low).connect(g).connect(this.ambience);
    src.start();
    lfo.start();
    this.ambienceStop = () => {
      const now = ctx.currentTime;
      g.gain.cancelScheduledValues(now);
      lfoGain.gain.setValueAtTime(0, now);
      g.gain.setValueAtTime(g.gain.value, now);
      g.gain.linearRampToValueAtTime(0, now + 1.5);
      src.stop(now + 1.6);
      lfo.stop(now + 1.6);
    };
  }

  /** Swap the synthesised bed for the recorded one once it's decoded (crossfading). True if it's playing. */
  private upgradeAmbience(): boolean {
    if (!this.ctx || !this.ambienceStarted || this.ambienceRecorded) return this.ambienceRecorded;
    const buf = this.decoded.get('sfx_amb_night_0');
    if (!buf) return false;
    this.ambienceRecorded = true;
    this.ambienceStop?.();
    this.ambienceStop = null;
    this.recordedLoop(buf, this.ambience, 0.55, 1.5);
    return true;
  }

  // ---- music -----------------------------------------------------------------

  /** Fetches a song not downloaded yet (set by audio/recorded.ts; songs other than the menu's load when wanted). */
  fetchSong: ((id: string) => void) | null = null;
  private musicWant: MusicTrack | null = null;
  private musicNow: { track: MusicTrack; stop: () => number } | null = null;
  /** Where each song had got to when it last stopped, and when: back on the street within a few minutes, it carries on. */
  private musicLeft = new Map<MusicTrack, { at: number; when: number }>();

  /**
   * Play a music loop (public/audio/music_*.mp3, made by tools/audio/make_music.py), crossfading from
   * whatever was on; null fades it out. Safe to call every frame: it only acts on a change.
   */
  setMusic(track: MusicTrack | null): void {
    if (track === this.musicWant) return;
    this.musicWant = track;
    // Not downloaded yet: ask for it (audio/recorded.ts), sound or no sound yet; addRecorded decodes it when it lands.
    if (track && !this.raw.has(`sfx_music_${track}`)) this.fetchSong?.(`sfx_music_${track}`);
    this.syncMusic();
  }

  private syncMusic(): void {
    if (!this.ctx) return;
    if (this.musicNow?.track === this.musicWant) return;
    const want = this.musicWant ? `sfx_music_${this.musicWant}` : null;
    const buf = want ? this.decoded.get(want) : null;
    if (want && !buf) {
      // Not decoded (or not downloaded) yet: decode() calls back here once it is.
      this.decode(want);
      return;
    }
    if (this.musicNow) this.musicLeft.set(this.musicNow.track, { at: this.musicNow.stop(), when: this.ctx.currentTime });
    this.musicNow = null;
    // Let go of the songs that aren't playing (the one fading out keeps its own reference till it's done). Not
    // for silence (going indoors): the street's song is kept for when you come back out.
    if (want) for (const id of [...this.decoded.keys()]) if (AudioManager.isSong(id) && id !== want) this.decoded.delete(id);
    if (this.musicWant && buf) {
      const song = MUSIC_LOOPS[this.musicWant];
      let play: { loopStart: number; loopEnd: number; from: number } | undefined;
      if (song) {
        // The intro plays once from the top; back within five minutes, it picks up where it was.
        const left = this.musicLeft.get(this.musicWant);
        play = { ...song, from: left && this.ctx.currentTime - left.when < 300 ? left.at : 0 };
      }
      const loop = this.recordedLoop(buf, this.music, song?.vol ?? 1, this.musicWant === 'boss' ? 0.6 : play?.from ? 1.2 : 2.5, play);
      this.musicNow = { track: this.musicWant, stop: loop.stop };
    }
  }
}

export type MusicTrack = 'menu' | 'street' | 'boss';

/**
 * Leeko's songs (Suno), made into loops by tools/audio/loop_music.py: each plays from the top once, then loops
 * loopStart..loopEnd for ever (a whole number of bars, the seam blended so it can't be heard). The times are the
 * ones the script prints. vol brings them up to the level the game's other music played at.
 */
const MUSIC_LOOPS: Partial<Record<MusicTrack, { loopStart: number; loopEnd: number; vol: number }>> = {
  // "Hard Graft Pays Off": the title screen (142 bpm, a 90-bar loop).
  menu: { loopStart: 7.76, loopEnd: 159.86933, vol: 1.7 },
  // "Backstreet Mood": out on the streets (134 bpm, a 68-bar loop).
  street: { loopStart: 43.84, loopEnd: 165.62931, vol: 1.7 },
};
