import { BACKGROUND_POSE_DISTANCE } from '../performance/FrameBudget';
import { levelReady, prepareLevel } from '../performance/levelAssets';
import { updateDrawPos } from './interp';
import { PRIORITY } from '../performance/requests';
import { addJob, BACKGROUND_BUDGET_MS, runBackground, type JobHandle } from '../performance/scheduler';
import { PerfStats } from '../performance/perfStats';
import { humanSpecFor, humansOn } from './human/HumanRig';
import { buildHumanLater, humanBuilt, humanMaterials, humanSpecLoaded } from './human/HumanBuilder';
import * as THREE from 'three';
import { clockOf } from '../world/clock';
import { daylight } from '../world/daylight';
import { STREET_LIGHT } from './kit/PolyKit';
import { themeProfile } from './themes';
import type { LevelDef } from '../world/LevelTypes';
import type { Simulation } from '../core/Simulation';
import { HitboxView } from '../debug/HitboxView';
import type { Fighter } from '../fighter/Fighter';
import type { Quality } from '../save/Settings';
import { ArenaView } from './ArenaView';
import { CameraRig } from './CameraRig';
import { FighterView } from './FighterView';
import { HitFX } from './HitFX';
import { HouseFX } from './HouseFX';
import { FRAMING, StudioView, type StudioFraming } from './StudioView';
import type { CharacterAppearance } from '../character/Appearance';
import type { World } from '../world/World';
import { LevelView, backWallZ } from './LevelView';
import { LEVELS } from '../world/levels';
import { stripNeighbours } from '../world/strip';
import { resolveLook, type Look } from './look/looks';
import { PostFX } from './look/PostFX';

/**
 * Background milliseconds a frame while the district you're heading for isn't built yet, by how soon you'll be
 * there (seconds at the speed you're going, `districtBudget`): the budget rises in steps as you near the end, so
 * the build is spread over many frames instead of finished in one long one. Only when you're about to see past
 * the end with it still unbuilt (inside FINISH_SEAM_M) is it finished at once.
 */
const BUDGET_BY_ETA: [number, number][] = [
  [1.5, 12],
  [3, 8],
  [6, 5],
];
/** How near an end of the street counts as heading for the next district, standing still (about a screen). */
const URGENT_SEAM_M = 20;
/** Nearer than this to an end whose district isn't built yet, it's finished at once. */
const FINISH_SEAM_M = 4;
/** Where the browser links in the background, a district's shaders get this long before they're waited for. */
const LINK_WAIT_MS = 1500;
/** Nearer than this to its end, a district still being finished goes in at once. */
const LINK_NEAR_M = 8;

/** Shader error checks on development pages only (?debug, ?perf, localhost, shot pages). */
function shaderChecks(): boolean {
  if (typeof window === 'undefined') return true;
  const q = new URLSearchParams(window.location.search);
  return q.has('debug') || q.has('perf') || q.has('shot') || window.location.hostname === 'localhost' || window.location.hostname === '127.0.0.1';
}

type Program = { isReady(): boolean; getUniforms(): unknown };
const programOf = (r: THREE.WebGLRenderer, m: THREE.Material): Program | undefined => (r.properties.get(m) as { currentProgram?: Program }).currentProgram;

/** The browser has finished linking this material's program (always true where it can't link in the background). */
function linked(r: THREE.WebGLRenderer, m: THREE.Material): boolean {
  const program = programOf(r, m);
  return !program || program.isReady();
}

/** What three.js does the first time a program is drawn (wait for its link, read its uniforms), done now. */
function firstUse(r: THREE.WebGLRenderer, m: THREE.Material): void {
  programOf(r, m)?.getUniforms();
}

/**
 * A texture is sent to the GPU the first time something using it is drawn, in the middle of that frame: a 512 px
 * picture with its mipmaps is a few milliseconds on a phone, and a district or a person arriving brings dozens
 * (the frames that ran long walking the High Street here were mostly that). These are sent ahead instead.
 */
function texturesIn(r: THREE.WebGLRenderer, root: THREE.Object3D, out = new Set<THREE.Texture>()): Set<THREE.Texture> {
  root.traverse((o: THREE.Object3D) => {
    const mats = (o as THREE.Mesh).material;
    if (mats) for (const m of Array.isArray(mats) ? mats : [mats]) texturesOf(r, m, out);
  });
  return out;
}

function texturesOf(r: THREE.WebGLRenderer, m: THREE.Material, out: Set<THREE.Texture>): void {
  const take = (v: unknown): void => {
    const t = v as THREE.Texture | null;
    if (t && t.isTexture && waiting(r, t)) out.add(t);
  };
  for (const k of Object.keys(m)) take((m as unknown as Record<string, unknown>)[k]);
  const u = (m as THREE.ShaderMaterial).uniforms;
  if (u) for (const k of Object.keys(u)) take(u[k]?.value);
}

/** Has a picture (or data) to send, and hasn't been sent as it is now. */
function waiting(r: THREE.WebGLRenderer, t: THREE.Texture): boolean {
  if (t.version === 0 || (t as THREE.VideoTexture).isVideoTexture || (t as THREE.Texture & { isRenderTargetTexture?: boolean }).isRenderTargetTexture) return false;
  return (r.properties.get(t) as { __version?: number }).__version !== t.version;
}

/** Send what's still waiting, stopping at `deadline` (at least one each time). True once they're all on the GPU. */
function upload(r: THREE.WebGLRenderer, left: THREE.Texture[], deadline: number): boolean {
  do {
    const t = left.pop();
    if (!t) return true;
    if (waiting(r, t)) r.initTexture(t);
  } while (performance.now() < deadline);
  return left.length === 0;
}

/** How many of the streets' own lights are drawn at once (GameRenderer.extraPool). */
const EXTRA_LIGHTS = 2;

const BG = 0x0a0c12;
/** The sky by day (a bright British overcast) and at golden hour, for applyDaylight. */
const DAY_SKY = new THREE.Color(0x9fadbb);
const GOLDEN_SKY = new THREE.Color(0xc0907a);

/** Owns the Three.js renderer and every view of the current simulation. */
/**
 * Shot pages build the districts either side at once, so pictures don't depend on timing. `&stream=real` keeps the
 * game's own background streaming on a shot page, for measuring what arriving really costs (tools/perf/bench.py).
 */
function shotStreaming(): boolean {
  const q = window.location.search;
  return /[?&](shot|human)=/.test(q) && !/[?&]stream=real\b/.test(q);
}

export class GameRenderer {
  /** Update everything but don't draw. The visual tests fast-forward with this; only the last frames are drawn. */
  skipDraw = false;
  readonly renderer: THREE.WebGLRenderer;
  readonly scene = new THREE.Scene();
  readonly cameraRig: CameraRig;
  readonly fx = new HitFX();
  /** The house's activity effects (fridge door, steam, shower water). */
  readonly house = new HouseFX();
  readonly hitboxes = new HitboxView();
  private arenaView: ArenaView | null = null;
  private levelView: LevelView | null = null;
  private world: World | null = null;
  private views = new Map<number, FighterView>();
  private sim: Simulation | null = null;
  private quality: Quality;
  private studio: {
    view: StudioView;
    framing: StudioFraming;
    yaw: number;
    /** Where the menu panel sits, so the model is framed in the free space. */
    panel: 'left' | 'bottom' | 'chair' | 'none';
    camY: number;
    camDist: number;
  } | null = null;
  onFootstep: (() => void) | null = null;
  /** The look the scene is drawn through (`?look=`), or null for the plain picture. */
  private postfx: PostFX | null = null;

  constructor(private readonly container: HTMLElement, quality: Quality, lighting = true) {
    this.quality = quality;
    const look = resolveLook(window.location.search, lighting);
    // With the look on (Settings → Lighting, the default) the scene is drawn into the look's own buffer (multisampled
    // at high quality) and the screen only ever gets one full-screen picture: a multisampled screen would smooth
    // nothing and cost its memory and a resolve every frame. Only the plain picture draws straight to the screen.
    this.renderer = new THREE.WebGLRenderer({ antialias: quality !== 'low' && !look, powerPreference: 'high-performance' });
    this.renderer.outputColorSpace = THREE.SRGBColorSpace;
    // three.js reads back every program's compile and link logs the first time it's drawn, three calls that each
    // wait for the driver. Only worth it while developing (?debug, localhost), where a broken shader should shout.
    this.renderer.debug.checkShaderErrors = shaderChecks();
    // Counted across every pass of a frame (the scene, shadows, post-processing) and reset at the frame's start, so
    // the development numbers (PerfStats) are the whole frame, not the last full-screen pass.
    this.renderer.info.autoReset = false;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.renderer.toneMappingExposure = 1.3;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    container.appendChild(this.renderer.domElement);

    this.scene.background = new THREE.Color(BG);
    this.scene.fog = new THREE.FogExp2(BG, 0.028);
    this.scene.add(this.fx.points, this.hitboxes.group, this.house.group);

    this.cameraRig = new CameraRig(1);
    this.resize();
    window.addEventListener('resize', () => this.resize());
    this.applyQuality(quality);
    this.lighting = lighting;
    this.setLook(look);
  }

  /** Draw through a look, or pass null for the plain picture. Low quality never uses one: it is the fallback for weak devices. */
  setLook(look: Look | null): void {
    this.wantedLook = look;
    this.postfx?.dispose();
    this.postfx = null;
    if (look && this.quality !== 'low' && !this.lookDropped) {
      // Multisampling through the look is the dearest part; only high quality pays for it.
      this.postfx = new PostFX(this.renderer, this.scene, this.cameraRig.camera, look, this.quality === 'high');
      this.postfx.setInterior(this.interior);
      this.resize();
    }
  }

  get look(): Look | null {
    return this.postfx?.look ?? null;
  }

  private interior = false;
  private wantedLook: Look | null = null;
  private lighting = true;
  /** Set when a device proved too slow for the look even at the lowest resolution; it stays off until reload. */
  private lookDropped = false;

  /** The player's Display setting: lighting and glow on or off. */
  setLighting(on: boolean): void {
    if (on === this.lighting) return;
    this.lighting = on;
    this.lookDropped = false;
    this.setLook(resolveLook(window.location.search, on));
  }

  get canvas(): HTMLCanvasElement {
    return this.renderer.domElement;
  }

  resize(): void {
    const w = this.container.clientWidth || window.innerWidth;
    const h = this.container.clientHeight || window.innerHeight;
    this.renderer.setSize(w, h, false);
    this.postfx?.setSize(w, h, this.renderer.getPixelRatio());
    this.cameraRig.setAspect(w / h);
    this.cameraRig.compact = Math.min(w, h) < 520;
    this.canvasRect = null;
  }

  /**
   * Where the canvas is on the page, read once and kept till the next resize. screenOf is asked for every
   * speech bubble, job badge and edge arrow every frame, between the HUD's style changes: reading the page's
   * layout each time made the browser lay the page out again for each one, a real cost on phones.
   */
  private canvasRect: DOMRect | null = null;
  private readonly screenPoint = new THREE.Vector3();

  applyQuality(q: Quality): void {
    const changed = q !== this.quality;
    this.quality = q;
    if (changed && this.wantedLook) this.setLook(this.wantedLook);
    const dpr = window.devicePixelRatio || 1;
    this.renderer.setPixelRatio((q === 'low' ? Math.min(dpr, 1) : q === 'medium' ? Math.min(dpr, 1.5) : Math.min(dpr, 2)) * (this.resScale ?? 1));
    this.renderer.shadowMap.enabled = q !== 'low';
    // Soft shadows filter every shadowed pixel many times over: high only. Medium (phones) gets plain PCF,
    // a few lookups, edges a touch harder.
    const shadowType = q === 'high' ? THREE.PCFSoftShadowMap : THREE.PCFShadowMap;
    if (this.renderer.shadowMap.type !== shadowType) {
      this.renderer.shadowMap.type = shadowType;
      this.renderer.shadowMap.needsUpdate = true;
    }
    if (changed) this.resCeiling = 1;
    const lights = [...(this.arenaView?.shadowLights ?? []), ...(this.levelView?.shadowLights ?? []), ...(this.near.left?.shadowLights ?? []), ...(this.near.right?.shadowLights ?? [])];
    if (lights.length) {
      for (const l of lights) {
        l.castShadow = q !== 'low';
        const size = q === 'high' ? 2048 : 1024;
        if (l.shadow.mapSize.x !== size || l.shadow.mapSize.y !== size) {
          l.shadow.mapSize.set(size, size);
          l.shadow.map?.dispose();
          l.shadow.map = null;
        }
      }
    }
    this.resize();
  }

  /**
   * The street you last left, kept standing (off the scene) for when you come straight back: out of the pub or
   * your house onto the same street. Building a street is the biggest single freeze on arriving (the estate cost
   * 0.4–0.7 s of main thread every time you stepped out of your front door, docs/production/BENCHMARKS.md).
   * One street at most; it's reused only if its level is exactly as it was built (`levelKey`) and nothing was
   * changed on it mid-visit (`LevelView.altered`), and dropped as soon as you arrive on any other street.
   */
  private parked: { view: LevelView; key: string } | null = null;

  /** What a street was built from, to tell whether a kept one still matches. */
  static levelKey(level: LevelDef): string {
    return JSON.stringify(level);
  }

  private park(view: LevelView): void {
    // Leaving a room keeps the street that was kept; leaving a street keeps that one instead. (`?park=0` turns
    // keeping off, to measure against.)
    if (!view.street || view.altered || /[?&]park=0\b/.test(window.location.search)) {
      view.dispose();
      return;
    }
    this.dropParked();
    view.setActive(false);
    this.parked = { view, key: GameRenderer.levelKey(view.level) };
  }

  private dropParked(): void {
    if (!this.parked) return;
    this.parked.view.dispose();
    this.parked = null;
  }

  /** The kept street, if it's this one and unchanged; otherwise nothing (and a kept street is dropped on arriving at another street). */
  private unpark(world: World): LevelView | null {
    const kept = this.parked;
    if (!kept) return null;
    const same = kept.view.ownedBy(world.progress) && kept.view.level.id === world.level.id && kept.key === GameRenderer.levelKey(world.level);
    if (!same) {
      // Into a room, the street stays kept (you'll likely walk back out); onto another street, it goes.
      if (!themeProfile(world.level.theme).interior || world.level.exits.some((x) => x.kind === 'edge')) this.dropParked();
      return null;
    }
    this.parked = null;
    const v = kept.view;
    v.group.position.x = 0;
    v.setActive(true);
    v.refreshLocks();
    return v;
  }

  /** Swap in a new simulation (e.g. starting a fight). */
  attach(sim: Simulation): void {
    this.detach();
    this.sim = sim;
    this.interior = false;
    this.postfx?.setInterior(false);
    this.arenaView = new ArenaView(sim.arena);
    this.scene.add(this.arenaView.group);
    this.applyQuality(this.quality);
    for (const f of sim.fighters) this.addFighter(f);
  }

  /** Story mode: an area of the neighbourhood. */
  attachWorld(world: World): void {
    // Walking over the line into the next district of the long street: its scenery is already standing there.
    const side = this.world && this.levelView?.street ? (this.near.left?.level.id === world.level.id ? 'left' : this.near.right?.level.id === world.level.id ? 'right' : null) : null;
    if (side) return this.crossSeam(world, side);
    this.detach();
    this.sim = world.sim;
    this.world = world;
    this.levelView = this.unpark(world) ?? new LevelView(world.level, world.progress);
    this.scene.add(this.levelView.group);
    this.applyAtmosphere(world);
    this.cameraRig.resetWorld();
    this.applyQuality(this.quality);
    // You and your crew now; anyone else whose clothes aren't in yet comes on a moment later (syncFighters).
    for (const f of world.sim.fighters) if (f.team === 'player' || this.lookLoaded(f)) this.addFighter(f);
    if (this.levelView.street) {
      this.ensureLampPool();
      this.streamNeighbours(world);
    }
    // Rooms don't use the street's lights: out of the scene there, rather than six or eight lights shining nothing.
    for (const l of [...this.lampPool, ...this.extraPool]) l.visible = !!this.levelView.street;
    // Compile every shader the area needs now, during the fade, instead of mid-fight; and send its textures.
    this.precompile(this.scene, false);
    upload(this.renderer, [...texturesIn(this.renderer, this.scene)], Infinity);
  }

  /**
   * Compile the shaders for whatever's in `root` before it's drawn. Shaders drawn through the look (into its
   * buffer) are built differently from ones drawn straight to the screen, so they're compiled for whichever this
   * frame will really use: compiled for the wrong one they'd all be built again on the first frame, which is
   * the stall this is meant to save. `later`: in the background where the browser can (a district streamed in
   * next door), so walking into it doesn't hitch.
   */
  private precompile(root: THREE.Object3D, later: boolean): Set<THREE.Material> | null {
    const r = this.renderer;
    const prev = r.getRenderTarget();
    r.setRenderTarget(this.postfx ? this.postfx.sceneTarget : null);
    try {
      // Not compileAsync: its poll for readiness throws (uncaught, from a timer) if the district is disposed first,
      // as when you walk straight through it. A district streamed in next door waits for its own (revealLinked).
      void later;
      return r.compile(root, this.cameraRig.camera, this.scene);
    } catch (e) {
      console.warn('[render] precompile failed', e);
      return null;
    } finally {
      r.setRenderTarget(prev);
    }
  }

  /**
   * Districts built next door whose shaders are still being finished. Compiling only hands the shaders to the
   * browser's GPU process; three.js then waits for each to finish linking the first time it's drawn. A district
   * put in the scene straight after compiling made the next frames wait on all of its programs at once (30–90 ms a
   * frame, measured on the estate). So it's held out of the scene while a background job (one budget with the
   * rest, performance/scheduler.ts) finishes its programs one at a time: where the browser links in the background
   * (KHR_parallel_shader_compile) only once each says it's ready, elsewhere by asking for it, which waits for that
   * one program and no other. Then it's put in. Near its end (LINK_NEAR_M) what's left is finished at once.
   */
  private linking = new Map<LevelView, { side: 'left' | 'right'; job: JobHandle; finish: () => void }>();

  /** Finish a district's programs a step at a time, then put it in the scene (see `linking`). */
  private linkThenShow(v: LevelView, side: 'left' | 'right', mats: Set<THREE.Material>, show: () => void): void {
    const r = this.renderer;
    const left = [...mats];
    // Then its textures, a few a step (see texturesIn).
    let pictures: THREE.Texture[] | null = null;
    const since = performance.now();
    const parallel = r.extensions.has('KHR_parallel_shader_compile');
    const finish = (): void => {
      for (const m of left) firstUse(r, m);
      left.length = 0;
    };
    const job = addJob({
      priority: PRIORITY.soon,
      step: (deadline) => {
        if (pictures) return upload(r, pictures, deadline);
        // At least one a step (the scheduler runs one step every frame there's work): one program's wait at most.
        do {
          const m = left[left.length - 1];
          if (!m) break;
          // Still linking in the background: come back to it (all of them at once after LINK_WAIT_MS).
          if (parallel && !linked(r, m) && performance.now() - since < LINK_WAIT_MS) return false;
          firstUse(r, m);
          left.pop();
        } while (performance.now() < deadline);
        if (left.length) return false;
        pictures = [...texturesIn(r, v.group)];
        return pictures.length === 0;
      },
      done: () => {
        this.linking.delete(v);
        show();
      },
    });
    this.linking.set(v, { side, job, finish: () => {
      job.cancel();
      finish();
      this.linking.delete(v);
      show();
    } });
  }

  /** About to walk into a district still being finished: finish it now (one slow frame beats walking into nothing). */
  private revealLinked(focus: Fighter | null): void {
    if (!this.linking.size || !focus || !this.world) return;
    const b = this.world.level.bounds;
    for (const l of [...this.linking.values()]) if ((l.side === 'left' ? focus.pos.x - b.minX : b.maxX - focus.pos.x) < LINK_NEAR_M) l.finish();
  }

  /** Sky colour and fog for the district you are in. */
  private applyAtmosphere(world: World): void {
    const prof = themeProfile(world.level.theme);
    const street = !!this.levelView?.street;
    const bg = prof.interior ? 0x07080b : prof.roofed && !street ? prof.bg : street || world.level.theme === 'estate' || world.level.theme === 'high_street' ? BG : prof.bg;
    this.scene.background = new THREE.Color(bg);
    // The same fog kept and changed, not a new one: three.js looks every material's program up again the frame the
    // scene's fog becomes a different object, which was every crossing from one district into the next.
    const density = prof.interior || (!prof.fog && !street) ? 0 : street ? 0.016 : prof.fog;
    if (!density) this.scene.fog = null;
    else if (this.scene.fog instanceof THREE.FogExp2) {
      this.scene.fog.color.set(bg);
      this.scene.fog.density = density;
    } else this.scene.fog = new THREE.FogExp2(bg, density);
    this.interior = !!prof.interior;
    // The sky the time of day starts from (applyDaylight); rooms and covered places keep their own.
    this.nightSky = !prof.interior && !(prof.roofed && !street) ? new THREE.Color(bg) : null;
    this.dayKey = -1;
    this.postfx?.setInterior(this.interior);
  }

  // ---- the long street: the districts either side are kept standing so you can walk straight through ----

  /** The districts either side of the one you are in, already built, each placed where it joins on. */
  private near: { left: LevelView | null; right: LevelView | null } = { left: null, right: null };
  /** One fixed set of lamp lights shared by every district of the street (see LevelView.lampSpecs). */
  private lampPool: THREE.PointLight[] = [];
  /** Outdoors, the sky colour at night (applyAtmosphere); null indoors, where the time of day doesn't show. */
  private nightSky: THREE.Color | null = null;
  /** How bright the street lamps are (world/daylight.ts): 1 at night. */
  private lampLevel = 1;
  private dayKey = -1;
  private readonly skyNow = new THREE.Color();

  /**
   * The town's clock on the street (Living World, Stage C step 2): sky and fog, the district's lights and its
   * neighbours', the street lamps, the kit windows and the look all follow the time of day. Cheap: it only touches
   * anything when the daylight has moved, a step about every few seconds of play.
   */
  private applyDaylight(world: World): void {
    const d = daylight(clockOf(world.progress));
    // Each district keeps its own last value, so ones built next door since pick it up straight away.
    for (const v of [this.levelView, this.near.left, this.near.right]) v?.setDaylight(d);
    const key = Math.round(d.sun * 200) * 1e6 + Math.round(d.golden * 200) * 1e3 + Math.round(d.lamps * 200);
    if (key === this.dayKey) return;
    this.dayKey = key;
    const outdoors = !!this.nightSky;
    this.lampLevel = d.lamps;
    STREET_LIGHT.rlNight.value = d.windows;
    STREET_LIGHT.rlSun.value = d.sun;
    STREET_LIGHT.rlLamps.value = d.lamps;
    this.postfx?.setDaylight(outdoors ? d.sun : 0, outdoors ? d.golden : 0, true);
    if (!this.nightSky) return;
    this.skyNow.copy(this.nightSky).lerp(DAY_SKY, d.sun).lerp(GOLDEN_SKY, d.golden * 0.35 * (1 - d.sun * 0.5));
    if (this.scene.background instanceof THREE.Color) this.scene.background.copy(this.skyNow);
    if (this.scene.fog) this.scene.fog.color.copy(this.skyNow);
  }
  private streamJob = 0;
  /** Districts still being built, and their background jobs. */
  private pendingDistricts = new Map<LevelView, JobHandle>();
  /** Which end of the street each of those joins on to. */
  private pendingSide = new Map<LevelView, 'left' | 'right'>();

  private cancelPendingDistricts(): void {
    for (const [v, h] of this.pendingDistricts) {
      h.cancel();
      v.dispose();
    }
    this.pendingDistricts.clear();
    this.pendingSide.clear();
    for (const [v, l] of this.linking) {
      l.job.cancel();
      v.dispose();
    }
    this.linking.clear();
  }

  private ensureLampPool(): void {
    if (this.lampPool.length) return;
    for (let i = 0; i < 6; i++) {
      const l = new THREE.PointLight(0xffb070, 0, 12, 1.6);
      this.lampPool.push(l);
      this.scene.add(l);
    }
    for (let i = 0; i < EXTRA_LIGHTS; i++) {
      const l = new THREE.PointLight(0xffb070, 0, 18, 1.6);
      this.extraPool.push(l);
      this.scene.add(l);
    }
  }

  /**
   * The districts' own lights on the street (LevelView.pooledLights: the glow from across the road, a subway
   * stairwell's light), drawn through this fixed set: the nearest to being in reach of the view. One reaches 18 m,
   * so on any street there are seldom more than two that can light what's on screen; the rest are out of reach and
   * add nothing. The count of lights in the scene stays the same whatever districts are standing.
   */
  private extraPool: THREE.PointLight[] = [];
  private readonly extraNear: { l: THREE.PointLight; x: number; reach: number }[] = [];

  private updateExtraLights(): void {
    if (!this.extraPool.length) return;
    const cx = this.cameraRig.focusX;
    const near = this.extraNear;
    near.length = 0;
    for (const v of [this.levelView, this.near.left, this.near.right]) {
      if (!v?.street) continue;
      for (const l of v.pooledLights) {
        const x = v.group.position.x + l.position.x;
        near.push({ l, x, reach: Math.abs(x - cx) - l.distance });
      }
    }
    near.sort((a, b) => a.reach - b.reach);
    for (let i = 0; i < this.extraPool.length; i++) {
      const p = this.extraPool[i];
      const n = near[i];
      if (!n) {
        p.intensity = 0;
        continue;
      }
      p.position.set(n.x, n.l.position.y, n.l.position.z);
      p.color.copy(n.l.color);
      p.intensity = n.l.intensity;
      p.distance = n.l.distance;
      p.decay = n.l.decay;
    }
  }

  private dropNear(side: 'left' | 'right'): void {
    const v = this.near[side];
    if (!v) return;
    this.scene.remove(v.group);
    v.dispose();
    this.near[side] = null;
  }

  /** Build whichever neighbouring districts are not standing yet. Done a moment later, so it never lands on the frame you cross a seam. */
  private streamNeighbours(world: World): void {
    const job = ++this.streamJob;
    this.cancelPendingDistricts();
    const here = world.level;
    const ids = stripNeighbours(here.id);
    const build = (side: 'left' | 'right'): void => {
      if (job !== this.streamJob || this.world !== world || !this.levelView) return;
      const id = ids[side];
      if (this.near[side] && this.near[side]!.level.id !== id) this.dropNear(side);
      if (!id || this.near[side]) return;
      const immediate = this.deterministicStream || shotStreaming();
      // Its models first (usually in already): a district built without them would keep the stand-ins.
      if (!immediate && !levelReady(id, true)) {
        void prepareLevel(id, PRIORITY.soon, true).then(() => build(side));
        return;
      }
      const v = new LevelView(LEVELS[id], world.progress, !immediate);
      // Declared before the job: on a shot page the job runs (and calls this) as soon as it's added.
      const publish = (): void => {
      v.setActive(false);
      v.group.position.x = side === 'left' ? here.bounds.minX - v.level.bounds.maxX : here.bounds.maxX - v.level.bounds.minX;
      // Configure only the new district's lights; avoid resizing all render targets.
      for (const l of v.shadowLights) {
        l.castShadow = this.quality !== 'low';
        const size = this.quality === 'high' ? 2048 : 1024;
        l.shadow.mapSize.set(size, size);
      }
      // Its shaders, before you walk into it: compiled for the scene it's joining (its own lights are off while
      // it's next door), then held back until the browser has linked them (revealLinked).
      const mats = this.precompile(v.group, true);
      const show = (): void => {
        this.near[side] = v;
        this.scene.add(v.group);
      };
      if (immediate || !mats) show();
      else this.linkThenShow(v, side, mats, show);
      };
      // Built a few milliseconds a frame, in the one background budget all such work shares (performance/scheduler.ts).
      const handle = addJob({
        priority: PRIORITY.soon,
        step: (deadline) => v.buildUntil(deadline),
        done: () => {
          this.pendingDistricts.delete(v);
          this.pendingSide.delete(v);
          if (job !== this.streamJob || this.world !== world) {
            v.dispose();
            return;
          }
          publish();
        },
      });
      this.pendingDistricts.set(v, handle);
      this.pendingSide.set(v, side);
      if (immediate) runBackground(Infinity);
    };
    // Whichever end you are nearer comes first.
    const mid = (here.bounds.minX + here.bounds.maxX) / 2;
    const order: ('left' | 'right')[] = world.player.pos.x < mid ? ['left', 'right'] : ['right', 'left'];
    if (typeof window === 'undefined' || this.deterministicStream || shotStreaming()) {
      order.forEach(build);
      return;
    }
    // Building a district takes tens of milliseconds: do it when the browser is idle (between frames,
    // once the crossing has settled), each side separately, rather than on a fixed timer.
    const idle = (fn: () => void, wait: number): void => {
      const w = window as unknown as { requestIdleCallback?: (cb: () => void, o: { timeout: number }) => number };
      window.setTimeout(() => (w.requestIdleCallback ? w.requestIdleCallback(fn, { timeout: 1200 }) : fn()), wait);
    };
    idle(() => build(order[0]), 250);
    idle(() => build(order[1]), 900);
  }

  /** The visual tests build both neighbours at once so every picture is the same. */
  deterministicStream = false;

  private crossSeam(world: World, side: 'left' | 'right'): void {
    const old = this.levelView!;
    const next = this.near[side]!;
    const other = side === 'left' ? 'right' : 'left';
    // Everything is re-based on the new district: it moves to the origin and the rest slides by the same amount.
    const dx = -next.group.position.x;
    this.dropNear(other);
    this.near[other] = old;
    this.near[side] = null;
    next.group.position.x = 0;
    old.group.position.x += dx;
    old.setActive(false);
    next.setActive(true);
    this.levelView = next;
    this.cameraRig.shift(dx);
    this.house.clear();
    // The player and their crew walk over with you: keep their models and carry them on to the new
    // district's fighters (matched by team and name), so nothing is rebuilt on the crossing frame.
    const keep = new Map<string, FighterView>();
    for (const v of this.views.values()) {
      const f = v.fighter;
      if (f.team === 'player' && !keep.has(`${f.team}:${f.name}`)) keep.set(`${f.team}:${f.name}`, v);
      else {
        this.scene.remove(v.root);
        v.dispose();
      }
    }
    this.views.clear();
    this.lookState.clear();
    this.sim = world.sim;
    this.world = world;
    this.applyAtmosphere(world);
    for (const f of world.sim.fighters) {
      const v = keep.get(`${f.team}:${f.name}`);
      if (v) {
        keep.delete(`${f.team}:${f.name}`);
        v.rebind(f);
        v.telegraphs = false;
        this.views.set(f.id, v);
      }
    }
    // Everyone else arrives over the next few frames (syncFighters), not on the crossing frame.
    for (const v of keep.values()) {
      this.scene.remove(v.root);
      v.dispose();
    }
    this.streamNeighbours(world);
  }

  /** Point the shared lamp lights at the street lamps nearest the camera, across the district you are in and the ones beside it. */
  private readonly nearestLamps: { x: number; y: number; z: number; colour: number; intensity: number; range: number; d: number }[] = [];

  private updateLamps(): void {
    if (!this.lampPool.length) return;
    const cx = this.cameraRig.focusX;
    const nearest = this.nearestLamps;
    let count = 0;
    const limit = this.lampPool.length;
    // Keep only the closest lamps, in stable distance order, reusing the six records.
    for (const v of [this.levelView, this.near.left, this.near.right]) {
      if (!v?.street) continue;
      for (const l of v.lampSpecs) {
        const x = l.x + v.group.position.x;
        const d = Math.abs(x - cx);
        let i = count;
        while (i > 0 && nearest[i - 1].d > d) i--;
        if (i >= limit) continue;
        const end = Math.min(count, limit - 1);
        if (!nearest[end]) nearest[end] = { x: 0, y: 0, z: 0, colour: 0, intensity: 0, range: 0, d: 0 };
        const slot = nearest[end];
        for (let j = end; j > i; j--) nearest[j] = nearest[j - 1];
        nearest[i] = slot;
        slot.x = x; slot.y = l.y; slot.z = l.z;
        slot.colour = l.colour; slot.intensity = l.intensity; slot.range = l.range; slot.d = d;
        count = Math.min(count + 1, limit);
      }
    }
    for (let i = 0; i < limit; i++) {
      const light = this.lampPool[i];
      if (i >= count) { light.intensity = 0; continue; }
      const l = nearest[i];
      light.position.set(l.x, l.y, l.z);
      light.color.setHex(l.colour);
      light.distance = l.range;
      light.intensity = l.intensity * this.lampLevel * Math.max(0, Math.min(1, (30 - l.d) / 8));
    }
  }

  /** Character creator / sheet: one fighter on the studio set. */
  attachStudio(sim: Simulation): void {
    this.detach();
    this.sim = sim;
    const view = new StudioView();
    this.scene.add(view.group);
    this.studio = { view, framing: 'full', yaw: 0.35, panel: 'left', camY: FRAMING.full.y, camDist: FRAMING.full.distance };
    for (const f of sim.fighters) this.addFighter(f);
    this.scene.fog = null;
  }

  setStudioFraming(framing: StudioFraming): void {
    if (this.studio) this.studio.framing = framing;
  }

  setStudioPanel(panel: 'left' | 'bottom' | 'chair' | 'none'): void {
    if (this.studio) this.studio.panel = panel;
  }

  /** Turntable rotation (radians). */
  /** Turn the model on the studio set to face this way (radians; 0 faces the camera). */
  setStudioYaw(yaw: number): void {
    if (this.studio) this.studio.yaw = yaw;
  }

  rotateStudio(delta: number): void {
    if (this.studio) this.studio.yaw += delta;
  }

  setPreviewAppearance(f: Fighter, appearance: CharacterAppearance): void {
    this.views.get(f.id)?.setAppearance(appearance);
  }

  detach(): void {
    this.house.clear();
    if (this.studio) {
      this.scene.remove(this.studio.view.group);
      this.studio.view.dispose();
      this.studio = null;
      this.scene.fog = new THREE.FogExp2(BG, 0.028);
    }
    if (this.arenaView) {
      this.scene.remove(this.arenaView.group);
      this.arenaView.group.traverse((o: THREE.Object3D) => {
        if (o instanceof THREE.Mesh) {
          o.geometry.dispose();
          const mats = Array.isArray(o.material) ? o.material : [o.material];
          for (const m of mats) {
            (m as THREE.MeshStandardMaterial).map?.dispose();
            (m as THREE.MeshStandardMaterial).emissiveMap?.dispose();
            m.dispose();
          }
        }
      });
      this.arenaView = null;
    }
    this.streamJob++;
    this.cancelPendingDistricts();
    this.dropNear('left');
    this.dropNear('right');
    for (const l of this.lampPool) l.intensity = 0;
    for (const l of this.extraPool) l.intensity = 0;
    if (this.levelView) {
      this.scene.remove(this.levelView.group);
      this.park(this.levelView);
      this.levelView = null;
      this.world = null;
      this.scene.background = new THREE.Color(BG);
      this.scene.fog = new THREE.FogExp2(BG, 0.028);
    }
    for (const v of this.views.values()) {
      this.scene.remove(v.root);
      v.dispose();
    }
    this.views.clear();
    this.lookState.clear();
    this.sim = null;
  }

  private addFighter(f: Fighter): void {
    const v = new FighterView(f);
    if (f.team === 'player') v.onStep = () => this.onFootstep?.();
    v.telegraphs = f.team === 'enemy' && !!this.world;
    this.views.set(f.id, v);
    this.scene.add(v.root);
  }

  /** Add views for new fighters and drop views of fighters that left the simulation. */
  syncFighters(): void {
    if (!this.sim) return;
    const fightersById = new Map(this.sim.fighters.map((f) => [f.id, f]));
    for (const [id, v] of this.views) {
      if (v.fighter !== fightersById.get(id)) {
        this.scene.remove(v.root);
        v.dispose();
        this.views.delete(id);
      }
    }
    // New people are built one at a time, so a crowd arriving (a district crossed into, a gang
    // stepping out) is spread over a few frames rather than one long one. You and your crew first.
    let built = 0;
    for (const f of this.sim.fighters) {
      if (this.views.has(f.id)) continue;
      if (f.team !== 'player' && built >= 1) break;
      if (f.team !== 'player' && !this.readyToShow(f)) continue;
      this.addFighter(f);
      this.lookState.delete(f.id);
      if (f.team !== 'player') built++;
    }
    if (this.lookState.size > 64) for (const id of this.lookState.keys()) if (!fightersById.has(id)) this.lookState.delete(id);
  }

  /** People arriving mid-play whose look is being built in the background ('wait'), or is ready ('now'). */
  private lookState = new Map<number, 'wait' | 'now'>();

  /**
   * Someone who turns up mid-play (a passer-by walking on, the police, a gang) is built in the background
   * (HumanBuilder.buildHumanLater, a worker) and drawn once they're ready, a moment later and off-screen:
   * building them here was a stall of a tenth of a second or more on a phone. You and your crew never wait,
   * and nor does anyone already there when an area opens (built during the fade, in attachWorld).
   */
  /** Everything this person wears has loaded (or they aren't a MakeHuman person): they can be built now. */
  private lookLoaded(f: Fighter): boolean {
    const spec = humansOn() ? humanSpecFor(f.appearance, !!f.background) : null;
    return !spec || humanSpecLoaded(spec);
  }

  private readyToShow(f: Fighter): boolean {
    const st = this.lookState.get(f.id);
    if (st) return st === 'now';
    const spec = humansOn() ? humanSpecFor(f.appearance, !!f.background) : null;
    if (!spec || humanBuilt(spec)) return true;
    this.lookState.set(f.id, 'wait');
    // Built or not (no worker: built here after all), they're shown next time round.
    const sim = this.sim;
    const here = (): boolean => this.sim === sim && !!sim?.fighters.includes(f);
    const ready = (): void => {
      if (!here()) return;
      // Their textures go to the GPU in the background first (see texturesIn), not on the frame they appear.
      const pictures = new Set<THREE.Texture>();
      for (const m of humanMaterials(spec)) texturesOf(this.renderer, m, pictures);
      const left = [...pictures];
      if (!left.length) return void this.lookState.set(f.id, 'now');
      addJob({
        priority: PRIORITY.soon,
        step: (deadline) => !here() || upload(this.renderer, left, deadline),
        done: () => {
          if (here()) this.lookState.set(f.id, 'now');
        },
      });
    };
    void buildHumanLater(spec).then(ready, ready);
    return false;
  }

  /** Props that come and go during a visit (a parked bike). */
  setDynamicProp(key: string, p: import('../world/LevelTypes').PropDef | null): void {
    if (p) this.levelView?.addDynamicProp(key, p);
    else this.levelView?.removeDynamicProp(key);
  }

  hideLevelProp(p: import('../world/LevelTypes').PropDef): void {
    this.levelView?.hideProp(p);
  }

  /** The home placement editor's preview piece. */
  setGhost(item: string | null, colour: string, at?: { x: number; z: number; rot: number }, ok = true): void {
    this.levelView?.setGhost(item, colour, at, ok);
  }

  viewOf(f: Fighter): FighterView | undefined {
    return this.views.get(f.id);
  }

  private updateStudioCamera(dt: number): void {
    const st = this.studio!;
    for (const v of this.views.values()) v.extraYaw = st.yaw - (v.fighter.facing * Math.PI) / 2;
    const target = FRAMING[st.framing];
    const k = 1 - Math.exp(-6 * dt);
    st.camY += (target.y - st.camY) * k;
    // Portrait phones show the model in the top half only, so step back further.
    // The barber's chair on an upright phone: the board covers more, so the head goes higher still.
    const dist = target.distance * (st.panel === 'bottom' ? 1.4 : st.panel === 'chair' ? 1.3 : 1);
    st.camDist += (dist - st.camDist) * k;
    const cam = this.cameraRig.camera;
    // Shift the view so the model sits in the space not covered by the menu panel.
    const halfH = Math.tan(THREE.MathUtils.degToRad(cam.fov / 2)) * st.camDist;
    const halfW = halfH * cam.aspect;
    const offX = st.panel === 'left' ? -halfW * 0.38 : 0;
    const offY = st.panel === 'bottom' ? -halfH * 0.56 : st.panel === 'chair' ? -halfH * 0.66 : 0;
    cam.position.set(offX, st.camY + 0.05 + offY, st.camDist);
    cam.lookAt(offX, st.camY + offY, 0);
  }

  /** Where a point in the world is on screen (CSS pixels), or null if it's behind the camera. */
  screenOf(x: number, y: number, z: number): { x: number; y: number } | null {
    const v = this.screenPoint.set(x, y, z).project(this.cameraRig.camera);
    if (v.z > 1) return null;
    const r = (this.canvasRect ??= this.renderer.domElement.getBoundingClientRect());
    return { x: r.left + ((v.x + 1) / 2) * r.width, y: r.top + ((1 - v.y) / 2) * r.height };
  }

  /** @param focus the player fighter (camera follows), or null for the menu drift */
  /**
   * `dt` is game time (slowed for a knockout, three times as fast in a wait), what everything moves and animates
   * by. `realDt` is the frame's real time, what frame times and the resolution go by: judged on game time, a wait
   * looked three times slower than it was and dropped the resolution (and then the look) every few seconds, and
   * slow motion looked fast and raised it, each change rebuilding every buffer on the frame it happened.
   */
  render(dt: number, time: number, focus: Fighter | null, realDt = dt): void {
    this.renderer.info.reset();
    const start = performance.now();
    this.revealLinked(focus);
    if (this.sim) {
      if (this.world || this.views.size !== this.sim.fighters.length) this.syncFighters();
      // Who gets posed how often (FighterView.update): the camera's view, widened so a shadow or a step back into
      // frame never shows a stale pose.
      const cam = this.cameraRig.camera;
      cam.updateMatrixWorld();
      this.viewProj.multiplyMatrices(cam.projectionMatrix, cam.matrixWorldInverse);
      this.frustum.setFromProjectionMatrix(this.viewProj);
      const tiered = !!this.world && !!focus && !this.studio && !this.deterministicStream;
      for (const v of this.views.values()) updateDrawPos(v.fighter);
      for (const v of this.views.values()) {
        const f = v.fighter;
        let tier: 0 | 1 | 2 = 0;
        if (tiered && f !== focus && f.team !== 'player' && f.team !== 'enemy') {
          this.tierSphere.center.set(f.pos.x, f.pos.y + 0.9, f.pos.z);
          if (!this.frustum.intersectsSphere(this.tierSphere)) tier = 2;
          else if (Math.abs(f.pos.x - focus!.pos.x) > BACKGROUND_POSE_DISTANCE && Math.abs(f.pos.x - this.cameraRig.focusX) > BACKGROUND_POSE_DISTANCE) tier = 1;
        }
        v.update(dt, time, tier);
      }
      if (this.studio) {
        this.updateStudioCamera(dt);
      } else {
        this.hitboxes.update(this.sim.fighters);
        this.arenaView?.update(time);
        if (this.world && focus) {
          // A room at its real depth gets the camera that looks down into it.
          const lv = this.world.level;
          this.cameraRig.room = lv.deep ? { back: backWallZ(lv), front: lv.bounds.maxZ } : null;
          document.body.classList.toggle('room-on', !!lv.deep);
          document.body.classList.toggle('home-on', lv.id === 'home');
          this.cameraRig.updateWorld(dt, focus, focus.target, this.sim.arena.bounds, this.sim.arena.lock, { left: !!this.near.left, right: !!this.near.right });
          this.levelView?.update(dt, time, this.world, this.cameraRig.focusX);
          this.applyDaylight(this.world);
          this.updateLamps();
          this.updateExtraLights();
        } else if (focus) this.cameraRig.update(dt, focus, focus.target, this.sim.arena.bounds);
        else this.cameraRig.attract(time);
      }
    }
    this.fx.update(dt);
    this.house.update(dt);
    if (!this.skipDraw) {
      if (this.postfx) this.postfx.render(this.cameraRig.camera, time);
      else this.renderer.render(this.scene, this.cameraRig.camera);
    }
    // Background work (the districts next door): a few milliseconds a frame, more when you're close enough to
    // an end of the street to see past it, so the next district is never missing when you get there.
    const bgStart = performance.now();
    runBackground(this.districtBudget(focus));
    this.perf.frame(realDt, performance.now() - bgStart, this.renderer.info, this.sim?.fighters.length ?? 0);
    this.cpuAvg += (this.frameCpuMs + (performance.now() - start) - this.cpuAvg) * 0.05;
    this.frameCpuMs = 0;
    this.adaptResolution(realDt);
  }

  private readonly frustum = new THREE.Frustum();
  private readonly viewProj = new THREE.Matrix4();
  /** A person's reach for the visibility test: about 4 m, so shadows and arms near the edge count as in view. */
  private readonly tierSphere = new THREE.Sphere(new THREE.Vector3(), 4);

  /**
   * The background budget this frame. A district next door still being built gets more as you head for it: by how
   * many seconds away its end is at the speed you're moving towards it (or, standing, by distance), in steps
   * (BUDGET_BY_ETA), so the work is spread out ahead of you. Inside FINISH_SEAM_M with it unbuilt it's finished at
   * once: one longer frame is better than walking into nothing.
   */
  private districtBudget(focus: Fighter | null): number {
    if (!this.pendingDistricts.size || !this.world || !focus) return BACKGROUND_BUDGET_MS;
    const b = this.world.level.bounds;
    // Only the ends whose district is still being built. Just over a seam you stand a step from the district you
    // came from, which is built: going by the nearer end of either kind finished the far one at once there, a
    // long frame straight after every crossing.
    let budget = BACKGROUND_BUDGET_MS;
    for (const side of this.pendingSide.values()) {
      const d = side === 'left' ? focus.pos.x - b.minX : b.maxX - focus.pos.x;
      if (d < FINISH_SEAM_M) return Infinity;
      // Speed towards that end.
      const v = side === 'left' ? -focus.vel.x : focus.vel.x;
      const eta = v > 0.3 ? d / v : d < URGENT_SEAM_M ? 6 : Infinity;
      for (const [t, ms] of BUDGET_BY_ETA) if (eta <= t) {
        budget = Math.max(budget, ms);
        break;
      }
    }
    return budget;
  }

  /** Development numbers (performance/perfStats.ts): read from the console as `__perf()`, never drawn in game. */
  readonly perf = new PerfStats();

  /** Milliseconds the game spent on this frame before drawing it (Game.frame: input, simulation, HUD). */
  frameCpuMs = 0;
  /** Smoothed main-thread milliseconds a frame (the game's own work plus building and submitting the picture). */
  private cpuAvg = 0;

  // ---- dynamic resolution -------------------------------------------------------------
  /** 1 = the quality setting's pixel ratio; drops in steps when frames run long, recovers when there's headroom. */
  private resScale = 1;
  /**
   * The highest it may go back up to. Going up and straight back down again (a phone sitting just at the edge)
   * means rebuilding the picture's buffers every few seconds, which is its own stutter: so once a rise has to be
   * taken back, the rise stops there (till the quality setting changes).
   */
  private resCeiling = 1;
  private lastRise = -1e9;
  private clock = 0;
  private slowTime = 0;
  private fastTime = 0;
  private frameAvg = 1 / 60;

  private adaptResolution(dt: number): void {
    if (dt <= 0 || dt > 0.25) return; // tab switches and pauses aren't lag
    this.clock += dt;
    this.frameAvg += (dt - this.frameAvg) * 0.05;
    if (this.frameAvg > 1 / 45) {
      this.slowTime += dt;
      this.fastTime = 0;
    } else if (this.frameAvg < 1 / 58) {
      this.fastTime += dt;
      this.slowTime = 0;
    } else {
      this.slowTime = 0;
      this.fastTime = 0;
    }
    // Slow frames with the main thread busy most of the frame are the CPU's doing (scripts, the simulation, scenery
    // being built): fewer pixels wouldn't help them, and would only blur the picture. Only frames where the main
    // thread finishes well inside the frame and still waits on the GPU drop resolution.
    const gpuBound = this.cpuAvg < this.frameAvg * 1000 * 0.7;
    if (!gpuBound && this.slowTime > 1.5) {
      this.slowTime = 0;
      return;
    }
    if (this.slowTime > 1.5 && this.resScale > 0.55) {
      // Slow again soon after going up: that rise was too far.
      if (this.clock - this.lastRise < 20) this.resCeiling = Math.max(0.55, this.resScale - 0.15);
      this.setResScale(this.resScale - 0.15);
      this.slowTime = 0;
    } else if (this.slowTime > 3 && this.postfx) {
      // Already at the lowest resolution and still slow: the look goes before the frame rate does.
      this.lookDropped = true;
      this.setLook(this.wantedLook);
      this.slowTime = 0;
    } else if (this.fastTime > 6 && this.resScale < this.resCeiling - 0.001) {
      this.setResScale(Math.min(this.resCeiling, this.resScale + 0.1));
      this.lastRise = this.clock;
      this.fastTime = 0;
    }
  }

  private setResScale(v: number): void {
    this.resScale = Math.max(0.55, Math.min(1, v));
    this.renderer.setPixelRatio(this.basePixelRatio() * this.resScale);
    this.resize();
  }

  private basePixelRatio(): number {
    const dpr = window.devicePixelRatio || 1;
    return this.quality === 'low' ? Math.min(dpr, 1) : this.quality === 'medium' ? Math.min(dpr, 1.5) : Math.min(dpr, 2);
  }
}
