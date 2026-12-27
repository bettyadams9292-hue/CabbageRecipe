import * as THREE from 'three';
import type { Fighter } from '../fighter/Fighter';
import type { ArenaBounds } from '../world/Arena';

/**
 * Side-on fight camera. Frames the player and their current target, pulls
 * back as they spread apart, stays inside the arena, and shakes on impact.
 */
export class CameraRig {
  readonly camera: THREE.PerspectiveCamera;
  private focus = new THREE.Vector3(0, 1.05, 0);
  private distance = 8.5;
  private shake = 0;
  private shakeSeed = 0;
  /** Phones sit a little closer so fighters read on a small screen. */
  compact = false;
  /**
   * Indoors in a room at its real depth (world/rooms.ts): the back wall and the front edge of the floor. The camera
   * rises and looks down into the room, backing off just enough to show it all between the HUD and the controls.
   */
  room: { back: number; front: number } | null = null;
  /**
   * Indoors, how close: 0 the whole room in view; 1 zoomed, closer and following you round the room; 2 just you,
   * close up and lower, as in a cutscene.
   */
  roomZoom: 0 | 1 | 2 = 0;
  /** Indoors: how far down the camera looks (radians): steeper on a tall screen, shallower on a wide one. */
  private get roomPitch(): number {
    const base = this.camera.aspect < 1 ? 0.62 : 0.46;
    return this.roomZoom === 2 ? base * 0.55 : base;
  }

  constructor(aspect: number) {
    this.camera = new THREE.PerspectiveCamera(34, aspect, 0.1, 120);
    this.camera.position.set(0, 2.4, 8.5);
  }

  setAspect(aspect: number): void {
    this.camera.aspect = aspect;
    // Keep horizontal coverage reasonable on tall (portrait) screens.
    // Portrait trades a little width for bigger fighters (the off-screen markers show anyone outside it).
    this.camera.fov = aspect < 1 ? 46 : aspect < 1.4 ? 42 : 34;
    this.camera.updateProjectionMatrix();
  }

  addShake(amount: number): void {
    this.shake = Math.min(0.35, this.shake + amount);
  }

  /** A quick push in toward a big hit (0..1), springing straight back out. */
  private punch = 0;
  private punchX = 0;
  addPunch(amount: number, atX: number): void {
    if (amount > this.punch) this.punchX = atX;
    this.punch = Math.min(1, Math.max(this.punch, amount));
  }

  /** The final blow: drift in on where it landed and hold there while time is slowed (0 lets go). */
  private cine = 0;
  private cineWant = 0;
  private cineAt = new THREE.Vector3();
  setCinematic(amount: number, at?: { x: number; y: number; z: number }): void {
    this.cineWant = amount;
    if (at) this.cineAt.set(at.x, at.y, at.z);
  }

  /** Where the camera sits and looks, with the shake, the punch-in and any cinematic push applied. */
  private place(dt: number): void {
    this.shakeSeed += dt * 60;
    const sx = this.shake * (Math.sin(this.shakeSeed * 1.7) + Math.sin(this.shakeSeed * 3.1) * 0.5);
    const sy = this.shake * (Math.cos(this.shakeSeed * 2.3) * 0.7);
    this.shake = Math.max(0, this.shake - dt * 1.6);
    // The punch snaps in and eases back out over about a quarter of a second.
    this.punch = Math.max(0, this.punch - dt * 4.5);
    this.cine += (this.cineWant - this.cine) * (1 - Math.exp(-(this.cineWant > this.cine ? 6 : 3) * dt));
    const p = this.punch * this.punch;
    const pull = 1 - 0.1 * p - 0.38 * this.cine;
    const fx = this.focus.x + (this.punchX - this.focus.x) * 0.25 * p + (this.cineAt.x - this.focus.x) * 0.6 * this.cine;
    const fy = this.focus.y + (this.cineAt.y - 0.2 - this.focus.y) * 0.5 * this.cine;
    const dist = this.distance * pull;
    if (this.room) {
      // Looking down into the room from above its open front.
      const th = this.roomPitch;
      const lookY = (this.roomZoom === 2 ? 1.05 : 0.9) - 0.3 * this.cine;
      this.camera.position.set(fx + sx, lookY + dist * Math.sin(th) + sy, this.focus.z + dist * Math.cos(th));
      this.camera.lookAt(fx + sx * 0.5, lookY, this.focus.z);
      return;
    }
    this.camera.position.set(fx + sx, 2.35 + dist * 0.06 - 0.35 * this.cine + sy, this.focus.z + dist);
    this.camera.lookAt(fx + sx * 0.5, fy + 0.15, this.focus.z - 0.4);
  }

  update(dt: number, player: Fighter | null, target: Fighter | null, bounds: ArenaBounds): void {
    let cx = 0;
    let spread = 0;
    if (player) {
      cx = player.drawPos.x;
      if (target && Math.abs(target.drawPos.x - player.drawPos.x) < 9) {
        cx = (player.drawPos.x + target.drawPos.x) / 2;
        spread = Math.abs(target.drawPos.x - player.drawPos.x);
      }
    }
    const base = this.compact ? 7.2 : 8.5;
    const wantDist = Math.min(base + 4, base + Math.max(0, spread - 2.5) * 0.6);
    // Keep the view inside the alley.
    const halfWidth = Math.tan(THREE.MathUtils.degToRad(this.camera.fov / 2)) * wantDist * this.camera.aspect;
    const minX = bounds.minX + halfWidth * 0.55;
    const maxX = bounds.maxX - halfWidth * 0.55;
    cx = minX < maxX ? Math.min(maxX, Math.max(minX, cx)) : 0;

    const k = 1 - Math.exp(-5 * dt);
    this.focus.x += (cx - this.focus.x) * k;
    this.focus.z += ((player?.drawPos.z ?? 0) * 0.3 - this.focus.z) * k;
    this.distance += (wantDist - this.distance) * (1 - Math.exp(-3 * dt));

    this.place(dt);
  }

  private deadX = 0;
  private worldReady = false;
  /** How far ahead of you the camera looks (eased), and where it wanted to be last frame. */
  private lead = 0;
  private lastCx = 0;

  /** Snap straight to the player (new area). */
  resetWorld(): void {
    this.worldReady = false;
  }

  /**
   * Exploring the world: the camera holds still while you move about inside a
   * dead zone, frames you and whoever you're fighting, and is clamped so it
   * never looks past the ends of the area (or out of a locked fight).
   */
  /**
   * Slide the whole frame sideways by dx in one step. Crossing from one district of the long street
   * into the next re-bases the world on the new district; the camera moves with it so nothing is seen to jump.
   */
  shift(dx: number): void {
    this.deadX += dx;
    this.lastCx += dx;
    this.focus.x += dx;
    this.camera.position.x += dx;
  }

  /** `open`: ends of the area where the street carries on into the next district, so the camera is not held back there. */
  updateWorld(dt: number, player: Fighter, target: Fighter | null, bounds: ArenaBounds, lock: { minX: number; maxX: number } | null, open: { left: boolean; right: boolean } = { left: false, right: false }): void {
    if (!this.worldReady) {
      this.deadX = player.drawPos.x;
      this.focus.set(player.drawPos.x, 1.05, player.drawPos.z * 0.3);
      this.distance = this.compact ? 7.2 : 8.5;
    }
    // Half the width you can see where people stand, at the current distance. A portrait phone sees only
    // about 1.7 m either side, so the dead zone and the lead scale with it.
    const seen = () => Math.tan(THREE.MathUtils.degToRad(this.camera.fov / 2)) * this.distance * this.camera.aspect;
    const DEAD = Math.min(1.2, seen() * 0.3);
    // Look ahead the way you're going (most when running), so you see what's coming instead of chasing yourself:
    // a sprint puts you about a third of the way back from the middle. The lead itself eases in and out, so
    // turning round swings the view across smoothly rather than snapping.
    const wantLead = Math.max(-seen() * 0.65, Math.min(seen() * 0.65, player.vel.x * 0.35));
    this.lead += (wantLead - this.lead) * (this.worldReady ? 1 - Math.exp(-2.5 * dt) : 1);
    const px = player.drawPos.x + this.lead;
    if (px > this.deadX + DEAD) this.deadX = px - DEAD;
    if (px < this.deadX - DEAD) this.deadX = px + DEAD;
    let cx = this.deadX;
    let spread = 0;
    if (target && !target.isKO && Math.abs(target.drawPos.x - player.drawPos.x) < 8) {
      cx = (player.drawPos.x + target.drawPos.x) / 2;
      spread = Math.abs(target.drawPos.x - player.drawPos.x);
      this.deadX = cx;
    }
    const base = this.compact ? 7.2 : 8.5;
    const shot = this.room ? this.roomShot(player.drawPos.z) : null;
    const wantDist = shot ? shot.dist + Math.max(0, spread - 3) * 0.4 : Math.min(base + 3, base + Math.max(0, spread - 3) * 0.5);
    // Half the visible width where the fighters stand.
    const halfW = Math.tan(THREE.MathUtils.degToRad(this.camera.fov / 2)) * wantDist * this.camera.aspect;
    const clampTo = (lo: number, hi: number, slack: number) => {
      const a = lo + halfW - slack;
      const b = hi - halfW + slack;
      cx = a <= b ? Math.min(b, Math.max(a, cx)) : (lo + hi) / 2;
    };
    if (lock) clampTo(lock.minX, lock.maxX, 1.5);
    clampTo(open.left ? -1e6 : bounds.minX, open.right ? 1e6 : bounds.maxX, 1.0);

    const k = this.worldReady ? 1 - Math.exp(-6 * dt) : 1;
    // Move with where the camera wants to be before easing towards it, so a steady run is followed exactly
    // (easing alone trails a sprinting player by about a metre, which on a phone is most of the screen).
    // Only small, smooth changes are carried; a jump (new target, area end) is still eased.
    const moved = cx - this.lastCx;
    if (this.worldReady && Math.abs(moved) < 0.5) this.focus.x += moved;
    this.lastCx = cx;
    this.worldReady = true;
    this.focus.x += (cx - this.focus.x) * k;
    this.focus.z += ((shot ? shot.z : player.drawPos.z * 0.3) - this.focus.z) * k;
    this.distance += (wantDist - this.distance) * (this.worldReady && k < 1 ? 1 - Math.exp(-3 * dt) : 1);
    // Whatever else is going on (a sprint, a far-off target), you never leave the screen: the camera is held
    // so you're at least 0.55 m inside either edge. An enemy that ends up outside gets an edge arrow instead.
    const room = Math.max(0.3, seen() - 0.55);
    if (player.drawPos.x - this.focus.x > room) this.focus.x = player.drawPos.x - room;
    if (this.focus.x - player.drawPos.x > room) this.focus.x = player.drawPos.x + room;

    this.place(dt);
  }

  /**
   * Indoors: where to look (z) and how far back to stand so the top of the back wall and the front edge of the floor
   * both sit inside the part of the screen the HUD and the controls leave clear.
   */
  private roomShot(playerZ: number): { z: number; dist: number } {
    const r = this.room!;
    const mid = (r.back + r.front) / 2;
    const z = mid + (playerZ - mid) * 0.3;
    const th = this.roomPitch;
    const lookY = 0.9;
    const tanHalf = Math.tan(THREE.MathUtils.degToRad(this.camera.fov / 2));
    const portrait = this.camera.aspect < 1;
    // Clear band in screen space (-1 bottom .. 1 top): the HUD sits over the top, the touch pad over the bottom.
    const top = portrait ? 0.5 : 0.42;
    const bottom = portrait ? -0.42 : -0.9;
    const ndc = (py: number, pz: number, d: number): number => {
      const cy = lookY + d * Math.sin(th);
      const cz = z + d * Math.cos(th);
      const rel = Math.atan2(py - cy, cz - pz) + th;
      return Math.tan(rel) / tanHalf;
    };
    let d = 5;
    while (d < 26 && (ndc(2.9, r.back, d) > top || ndc(0, r.front, d) < bottom)) d += 0.25;
    // Zoomed in: a little over half as far, looking where you stand.
    if (this.roomZoom === 1) return { z: mid + (playerZ - mid) * 0.85, dist: Math.max(4.2, d * 0.58) };
    if (this.roomZoom === 2) return { z: playerZ, dist: this.camera.aspect < 1 ? 3.4 : 3.0 };
    return { z, dist: d };
  }

  get focusX(): number {
    return this.focus.x;
  }

  /** Gentle drift used behind the main menu. */
  attract(time: number): void {
    const x = Math.sin(time * 0.08) * 5;
    this.camera.position.set(x, 2.1, 7.5);
    this.camera.lookAt(x * 0.8, 1.4, -1);
  }

  /** Project a world point to screen pixels (for damage numbers). */
  project(x: number, y: number, z: number, width: number, height: number): { x: number; y: number; visible: boolean } {
    const v = new THREE.Vector3(x, y, z).project(this.camera);
    return { x: ((v.x + 1) / 2) * width, y: ((1 - v.y) / 2) * height, visible: v.z < 1 };
  }
}
