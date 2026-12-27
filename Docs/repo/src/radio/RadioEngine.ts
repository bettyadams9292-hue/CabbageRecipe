/**
 * Plays CaliLabs FM and your music: a few output channels (the earbuds, the room you're in), each one streaming
 * <audio> element into Web Audio for its level, stereo position and muffling. Streaming, not decoding: a song is
 * read off the network as it plays, never held as 60 MB of samples, and only the file on air and the next one are
 * ever asked for. The game says what each channel should be doing a few times a second (`set`); the engine only
 * acts on a change: a new file fades across, a drift of more than a second and a bit is a seek, anything else is
 * a level change. A file that won't load is reported once (`onBroken`) so the schedule can leave it out.
 *
 * Built for more outputs later (a car's radio is one more channel with its own position and muffling).
 */

export interface ChannelTarget {
  url: string;
  /** Seconds into the file. */
  offset: number;
  /** 0–1 (already including the file's own level, the device's volume and any ducking). */
  gain: number;
  /** -1 left … 1 right. */
  pan?: number;
  /** Heard through a wall or a floor. */
  muffled?: boolean;
  /** Paused (the earbuds' pause): the file stays loaded where it is. */
  paused?: boolean;
  /** The next file, to have it ready. */
  next?: string;
}

const SILENT = 'data:audio/wav;base64,UklGRiQAAABXQVZFZm10IBAAAAABAAEARKwAAIhYAQACABAAZGF0YQAAAAA=';

class Channel {
  readonly el: HTMLAudioElement;
  private readonly pre: HTMLAudioElement;
  private readonly gain: GainNode;
  private readonly panner: StereoPannerNode | null;
  private readonly filter: BiquadFilterNode;
  private url: string | null = null;
  private wantOffset = 0;
  private switching = false;
  private stoppedAt = 0;
  private lastGain = -1;

  constructor(private ctx: AudioContext, out: AudioNode, private onBroken: (url: string) => void) {
    this.el = new Audio();
    this.el.preload = 'auto';
    this.el.crossOrigin = 'anonymous';
    (this.el as HTMLAudioElement & { playsInline?: boolean }).playsInline = true;
    this.pre = new Audio();
    this.pre.preload = 'metadata';
    const src = ctx.createMediaElementSource(this.el);
    this.gain = ctx.createGain();
    this.gain.gain.value = 0;
    this.filter = ctx.createBiquadFilter();
    this.filter.type = 'lowpass';
    this.filter.frequency.value = 20000;
    this.panner = typeof ctx.createStereoPanner === 'function' ? ctx.createStereoPanner() : null;
    src.connect(this.filter).connect(this.gain);
    if (this.panner) this.gain.connect(this.panner).connect(out);
    else this.gain.connect(out);
    this.el.addEventListener('error', () => {
      if (this.url && this.el.src && !this.el.src.startsWith('data:')) this.onBroken(this.url);
    });
    this.el.addEventListener('loadedmetadata', () => {
      if (this.switching) {
        this.switching = false;
        try {
          this.el.currentTime = Math.min(this.wantOffset, Math.max(0, (this.el.duration || 1e9) - 0.25));
        } catch {
          /* not seekable yet: it starts from the top */
        }
      }
    });
  }

  /** In the user's first tap: play something silent so iOS lets this element play later. */
  prime(): void {
    if (this.url) return;
    this.el.src = SILENT;
    void this.el.play().then(() => this.el.pause(), () => undefined);
  }

  set(t: ChannelTarget | null, now: number): void {
    const time = this.ctx.currentTime;
    if (!t || t.gain <= 0.0005) {
      // Fade out; let the file go after a while so nothing's held for nothing.
      if (this.lastGain !== 0) this.gain.gain.setTargetAtTime(0, time, 0.12);
      this.lastGain = 0;
      if (!this.el.paused && this.url) {
        if (!this.stoppedAt) this.stoppedAt = now;
        if (now - this.stoppedAt > 0.5) this.el.pause();
      }
      if (this.url && this.stoppedAt && now - this.stoppedAt > 20) this.release();
      if (!t) return;
    } else this.stoppedAt = 0;
    if (t.url !== this.url) {
      // A new file: down, swap, seek once it knows its length, up.
      this.gain.gain.cancelScheduledValues(time);
      this.gain.gain.setValueAtTime(0, time);
      this.url = t.url;
      this.wantOffset = t.offset;
      this.switching = true;
      this.el.src = t.url;
      this.el.load();
      if (!t.paused && t.gain > 0.0005) void this.el.play().catch(() => undefined);
      this.lastGain = 0;
    } else if (!this.switching && this.el.readyState >= 1) {
      if (Math.abs(this.el.currentTime - t.offset) > 1.4 && !this.el.seeking) {
        try {
          this.el.currentTime = t.offset;
        } catch {
          /* not seekable here: let it run */
        }
      }
      if (t.paused && !this.el.paused) this.el.pause();
      else if (!t.paused && this.el.paused && t.gain > 0.0005) void this.el.play().catch(() => undefined);
    }
    if (t.gain > 0.0005 && Math.abs(t.gain - this.lastGain) > 0.002) {
      this.gain.gain.setTargetAtTime(t.gain, time, this.lastGain === 0 ? 0.25 : 0.15);
      this.lastGain = t.gain;
    }
    if (this.panner) this.panner.pan.setTargetAtTime(t.pan ?? 0, time, 0.1);
    this.filter.frequency.setTargetAtTime(t.muffled ? 520 : 20000, time, 0.2);
    if (t.next && this.pre.getAttribute('src') !== t.next) {
      this.pre.src = t.next;
      this.pre.load();
    }
  }

  private release(): void {
    this.el.pause();
    this.el.removeAttribute('src');
    this.el.load();
    this.pre.removeAttribute('src');
    this.url = null;
    this.stoppedAt = 0;
  }

  /** Where the element really is (for the phone's progress bar when it's ahead of the clock by a little). */
  get playing(): boolean {
    return !!this.url && !this.el.paused && this.lastGain > 0;
  }
}

export type ChannelId = 'personal' | 'room';

export class RadioEngine {
  private channels = new Map<ChannelId, Channel>();
  private ctx: AudioContext | null = null;
  private out: GainNode | null = null;
  readonly broken = new Set<string>();

  constructor(private onBroken: (url: string) => void) {}

  /** Audio's allowed (from AudioManager.onUnlock, inside the tap): make the channels and prime them. */
  attach(ctx: AudioContext, out: GainNode): void {
    if (this.ctx) return;
    this.ctx = ctx;
    this.out = out;
    for (const id of ['personal', 'room'] as ChannelId[]) this.channel(id)?.prime();
  }

  private channel(id: ChannelId): Channel | null {
    if (!this.ctx || !this.out) return null;
    let c = this.channels.get(id);
    if (!c) {
      c = new Channel(this.ctx, this.out, (url) => {
        if (this.broken.has(url)) return;
        this.broken.add(url);
        this.onBroken(url);
      });
      this.channels.set(id, c);
    }
    return c;
  }

  get ready(): boolean {
    return !!this.ctx;
  }

  set(id: ChannelId, t: ChannelTarget | null, now: number): void {
    if (!this.ctx) return;
    if (!t && !this.channels.has(id)) return;
    this.channel(id)?.set(t, now);
  }

  /** Is anything audible coming out (the game's own music steps aside for it). */
  get audible(): boolean {
    for (const c of this.channels.values()) if (c.playing) return true;
    return false;
  }
}
