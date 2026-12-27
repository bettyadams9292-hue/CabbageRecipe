import type { PropKit } from './props/built/kit';
import { orSongPoster, songAt, songPosterTexture, songSpot, spotKey } from './songPosters';
import { buildHomeProp } from './props/built/home';
import { buildPropertyProp } from './props/built/property';
import { buildStreetProp } from './props/built/street';
import { buildVenuesProp } from './props/built/venues';
import { Rng } from '../core/Rng';
import { CELL } from '../world/interiors';
import { buildMetroStation, type MetroView } from './metroStation';
import { mergeParts } from './mergeParts';
import { stationAt } from '../travel/metro';
import { stationOf, type StationId as MetroStop } from '../travel/subway';
import { glassLettering } from './brandArt';
import { advanceWork, DISTRICT_BUILD_BUDGET_MS } from '../performance/FrameBudget';
import * as THREE from 'three';
import { backThenFrontAll } from './twoSided';
import { doorX } from '../city/doorSpots';
import type { Daylight } from '../world/daylight';
import { clockOf } from '../world/clock';
import { hoursOf, hoursText, isOpenAt } from '../world/hours';
import { furniture, type FurnitureId } from './props/KenneyLibrary';
import { gymPiece, type GymModelId } from './props/GymLibrary';
import { shopPiece, type ShopModelId } from './props/ShopLibrary';
import { packWood } from './props/packFurniture';
import { approvedAt } from './props/approvedFit';
import { GARAGE } from '../property/home';
import { securityPiece, type SecurityModelId } from './props/SecurityLibrary';
import { doorPiece, type DoorStyle } from './props/DoorLibrary';
import { MANSION_WIDTH, PROPERTY_PROP_KINDS, propertyPiece, propertyProp } from './props/PropertyLibrary';
import { surfaceMaterial, kitGroundTexture as kitTexture, type Surface, type SurfaceOptions } from './street/Flooring';
import { StreetDressing } from './street/StreetDressing';
import { SLICE_LEVELS, streetPassEnabled } from './street/slice';
import { KIT_KINDS } from '../city/catalogue';
import { hashString, planFacade, type FacadePlan } from '../city/compose';
import { cityKit } from './city/CityKit';
import { buildCityFacades, type SignedFacade } from './city/CityFacades';
import { lootModel } from './props/PropLibrary';
import { pickupFx, type PickupFx } from './props/pickupFx';
import { UseMarker } from './props/useMarker';
import { fadeCar } from './street/carModel';
import type { Progress } from '../progress/Progress';
import type { ContainerDef, ExitDef, FacadeDef, LevelDef, PropDef, Theme } from '../world/LevelTypes';
import { LOCKUP_DEPTH, LOCKUP_DOOR_H, LOCKUP_DOOR_W, LOCKUP_HALF, LOCKUP_HEIGHT, LOCKUP_ID, LOCKUP_OPEN_SECONDS } from '../world/lockup';
import { propHalf } from '../world/LevelTypes';
import { buildAnyModel, buildEquipmentModel, buildGymKitModel, buildFurnitureModel, buildVehicleModel } from './propModels';
import { EQUIPMENT } from '../business/catalogue';
import { CARS, FINISHES, FURNITURE } from '../property/catalogue';
import { themeProfile } from './themes';
import { kitStreet, planStreet, type ApprovedPlacement, type ShopDoor, type ShopGood, type StreetPlan } from '../city/street';
import { bakeApprovedSteps, prototype, prototypeReady, type ApprovedCopy } from './approved/prototype';
import { bakeStatic, bakeStaticSteps } from './bakeStatic';
import { buildKitStreetSteps, kitFloor, kitPiece, kitWall, polyKitReady, type KitFloor, type KitStreetView } from './kit/PolyKit';
import { exitLocked, type World } from '../world/World';
import { isSubwayStairs, SUBWAY_GAP } from '../world/strip';
import { isJunction, JUNCTION_GAP } from '../world/sideStreets';
import { LEVELS } from '../world/levels';
import {
  concreteTexture,
  corrugatedTexture,
  graffitiTexture,
  markingsTexture,
  plasterTexture,
  posterTexture,
  seeded,
  signTexture,
  tileTexture,
  windowGridTexture,
  woodFloorTexture,
} from './levelTextures';
import { brickTexture, canvas, shutterTexture, toTexture } from './textures';
import { attachNormals, finishMaterial, flatNormalCanvas, textureImage, windowCell, type WindowCell } from './textureFiles';
import { BRICKS, CONCRETES, FLOOR_TILES, PLACE_FLOORS, WALL_TILES, WOODS, WOOD_FLOORS, guess } from './materials/assign';
import { dress, fitUVs, nearest, pick, surface, type LibraryName } from './materials/library';
import { buildWeaponMesh, disposeGroup } from './weaponMesh';
import { WEAPONS } from '../combat/Weapons';
import { RARITY_COLOURS, itemDef } from '../items/items';
import { itemIconUrl } from '../ui/itemIcons';

/** How far the scenery carries on past the playable ends, so the camera never sees past it. */
export const LEVEL_EXTENT = 16;

/** The back wall sits just behind the walkable band (body radius plus room for door frames and sills), so you can walk right up to it. */
export function backWallZ(level: LevelDef): number {
  return level.bounds.minZ - 0.55;
}

/** Indoor fittings baked together once built (see the props loop in `build`): nothing hides, moves or animates them. */
const STILL_PROPS: ReadonlySet<string> = new Set(['slot_machine', 'fruit_machine', 'pub_table', 'bar', 'blackjack_table', 'casino_cage', 'prize_podium', 'pool_table', 'dj_booth', 'jukebox', 'shop_counter', 'shop_shelf', 'display_cabinet', 'glass_counter', 'shop_rail']);

const STREET_THEMES: Theme[] = ['estate', 'high_street', 'city', 'residential', 'leisure', 'stadium', 'nightlife', 'ind_estate'];

/**
 * Builds an area of the world from its LevelDef: ground, building fronts,
 * street furniture (sized from the same table as collision), lights, doors,
 * gates, levers, and the live pickups and weapons lying about.
 */
/** How tall each searchable thing stands (m), for the sparkle over it. */
const CONTAINER_TOP: Partial<Record<ContainerDef['kind'], number>> = { bin: 1.05, skip: 0.95, car: 1.4, drawers: 0.9, cupboard: 1.9, wardrobe: 2.0, crate: 0.7, locker: 1.85, bag: 0.4, dumpster: 1.3, till: 1.1 };

// Daylight colours for setDaylight (the night's are the rig's own).
const DAY_SKY = new THREE.Color(0xc9d3de);
const DAY_GROUND = new THREE.Color(0x5a554c);
const GOLD_SKY = new THREE.Color(0xf0b890);
const NIGHT_FRONT = new THREE.Color(0xffd2a8);
const DAY_FRONT = new THREE.Color(0xfff6ea);
const GOLD_FRONT = new THREE.Color(0xffb070);
const NIGHT_SUN = new THREE.Color(0x9fb0e0);
const DAY_SUN = new THREE.Color(0xfff2e0);

export class LevelView {
  readonly group = new THREE.Group();
  readonly shadowLights: THREE.DirectionalLight[] = [];
  private readonly back: number;
  private readonly X0: number;
  private readonly X1: number;
  private readonly rnd: () => number;
  /** How many buildings the city kit put up in this area (0 = none, the built-in frontages). */
  cityBuilt = 0;
  /** Doorways the city kit built, so exits use them instead of drawing their own. */
  private kitDoors: number[] = [];
  /** Doors the frontages draw themselves (house doors, mansion gates): an exit there uses that door, not another. */
  private ownDoors: number[] = [];
  private mats = new Map<string, THREE.MeshStandardMaterial>();
  private pickupMeshes = new Map<string, THREE.Object3D>();
  /** Secrets' glints, kept apart from the cash: sharing one map, each list's sync threw the other's meshes away and rebuilt them every frame. */
  private secretMeshes = new Map<string, THREE.Object3D>();
  private itemMeshes = new Map<string, THREE.Object3D>();
  private projMeshes = new Map<string, THREE.Object3D>();
  private breakMeshes = new Map<string, { whole: THREE.Object3D; debris: THREE.Object3D }>();
  private containerMarks = new Map<string, THREE.Object3D>();
  /** The boss-reward lock-up (world/lockup.ts): its door (swings up and in) and the reward on show inside. */
  private lockup: { id: string; pivot: THREE.Object3D; padlock: THREE.Object3D; reward: THREE.Object3D; light: THREE.Mesh; t: number; start: number | null } | null = null;
  private gates = new Map<string, { mesh: THREE.Object3D; lift: number }>();
  private levers = new Map<string, { handle: THREE.Object3D; lamp: THREE.MeshStandardMaterial }>();
  private exitSigns: { exit: ExitDef; mat: THREE.MeshStandardMaterial; text: THREE.Mesh; locked: boolean | null }[] = [];
  private marker = new UseMarker();
  private flicker: { light: THREE.PointLight; base: number }[] = [];
  /** Outdoors, the time of day (world/daylight.ts, set by GameRenderer): the rig's lights and their night values. */
  private dayRig: { hemi: THREE.HemisphereLight; front: THREE.DirectionalLight; spill: THREE.PointLight | null; hemiI: number; frontI: number; sunI: number; sky: THREE.Color; ground: THREE.Color } | null = null;
  private lampScale = 1;
  /** The last daylight set, so nothing is touched when it hasn't moved. */
  private dayKey = -1;
  private sun: THREE.DirectionalLight;
  private water: THREE.Mesh | null = null;
  /** Phase 3 street pass (`?street=classic` turns it off). */
  private readonly streetPass = streetPassEnabled(window.location.search);
  private dressing: StreetDressing | null = null;
  /** Cars between the camera and the play area: they fade when the player walks behind one. */
  private foreCars: { car: THREE.Object3D; x: number; z: number; hx: number; hz: number }[] = [];
  /** The flat's room dividers: they fade right out when you're beside one, so it never hides you. */
  private fadeWalls: { mat: THREE.MeshStandardMaterial; x: number }[] = [];

  /** The long street, built from the low-poly kits (city/street.ts). Null for interiors, or with `?world=classic`. */
  readonly street: StreetPlan | null;
  private kitView: KitStreetView | null = null;
  /** The area's own sky and key lights. Only the district you are standing in has them switched on. */
  private readonly lightRig = new THREE.Group();
  /** Street lamps of a kit street: the renderer lights the nearest few from one shared pool, so walking between districts never changes how many lights the shaders are built for. */
  readonly lampSpecs: { x: number; y: number; z: number; colour: number; intensity: number; range: number }[] = [];
  /**
   * On a street, its other lights (the glow from across the road, the light down a subway stairwell): kept hidden and
   * lit through the renderer's fixed set (GameRenderer.extraPool), so the number of lights in the scene never changes
   * as districts come and go. Every material's shader is built for a number of lights: one district more or less
   * used to rebuild them all, a freeze of a second or more the first time.
   */
  readonly pooledLights: THREE.PointLight[] = [];
  private seamBlocks: { exit: ExitDef; group: THREE.Object3D }[] = [];
  /** Shutters pulled down over the doors of places shut for the night (world/hours.ts), shown by the clock. */
  private nightShutters: { area: string; group: THREE.Object3D }[] = [];
  /** Rooms and shops drawn to match the low-poly streets (flat colours, kit floor tiles). */
  private lowPoly = false;
  /** The kind of prop or building being built right now: tells mat() what a plain colour is the surface of. */
  private building = '';

  /**
   * The texture-library floor for a kind of floor: boards, tiles, carpet or a sealed concrete floor.
   * The place decides which (a pub's boards aren't a dojo's); rooms in one building differ by a seed,
   * so a house doesn't have one floor throughout. Carpets and concrete keep the colour asked for.
   */
  private libraryFloor(kind: KitFloor, colour: string, x0: number): THREE.MeshStandardMaterial | null {
    const seed = hash(`${this.level.id}:floor:${Math.round(x0)}`);
    const place = PLACE_FLOORS[this.level.theme === 'shop' ? (this.level.id.includes('jewel') ? 'jeweller' : this.level.id.includes('agent') || this.level.id.includes('keys') ? 'estate_agent' : 'shop') : this.level.theme];
    let set: LibraryName;
    let tint: string | undefined;
    if (place) set = pick(place, seed);
    else if (kind === 'boards') set = nearest(WOOD_FLOORS, colour, seed, 4);
    else if (kind === 'tiles' || kind === 'encaustic') set = kind === 'encaustic' ? pick(['Tiles131', 'Tiles074', 'Tiles143', 'Tiles144'] as LibraryName[], seed) : nearest(FLOOR_TILES, colour, seed, 3);
    else if (kind === 'carpet') {
      set = nearest(['Fabric029', 'Fabric028', 'Fabric082A'] as LibraryName[], colour, seed, 1);
      tint = colour;
    } else {
      set = nearest(CONCRETES, colour, seed, 1);
      tint = colour;
    }
    // Plain weaves and concrete take the colour asked for; patterned floors keep their own.
    if (set.startsWith('Concrete') || set === 'Fabric029' || set === 'Fabric028' || set === 'Fabric082A') tint = colour;
    return surface(set, { tint, rough: set.startsWith('Tiles') ? 0.9 : 1 });
  }

  /** A floor from the kit's tiles in the low-poly look; false (and nothing added) without the kit. */
  private kitGround(kind: KitFloor, x0: number, x1: number, z0: number, z1: number, colour: string): boolean {
    if (!this.lowPoly) return false;
    // A real floor from the texture library where one suits this kind of floor in this kind of place.
    const lib = this.libraryFloor(kind, colour, x0);
    if (lib) {
      this.ground(x0, x1, z0, z1, lib);
      return true;
    }
    const m = kitFloor(kind, x0, x1, z0, z1, colour, hash(`${this.level.id}:${Math.round(x0 * 10)}`));
    if (!m) return false;
    this.group.add(m);
    return true;
  }

  constructor(readonly level: LevelDef, private readonly progress: Progress, deferBuild = false) {
    this.back = backWallZ(level);
    const classic = new URLSearchParams(window.location.search).get('world') === 'classic';
    this.street = !classic && kitStreet(level) && polyKitReady() ? planStreet(level) : null;
    this.lowPoly = !classic && polyKitReady();
    // Inside a building the scenery stops at its end walls: past them is black, not more floor and the next room.
    const extent = level.deep ? 0 : LEVEL_EXTENT;
    this.X0 = this.street ? this.street.x0 : level.bounds.minX - extent;
    this.X1 = this.street ? this.street.x1 : level.bounds.maxX + extent;
    this.group.add(this.lightRig);
    this.rnd = seeded(hash(level.id));
    this.group.add(this.marker.root);
    this.marker.measure = (x, z) => this.topAt(x, z);
    this.sun = new THREE.DirectionalLight(0x9fb0e0, 0.55);
    this.buildSteps = this.build();
    if (!deferBuild) this.finishBuild();
  }

  private buildSteps: Generator<void, void, unknown> | null;

  /** Advance construction without exposing a partially built district. */
  advanceBuild(budgetMs = DISTRICT_BUILD_BUDGET_MS): boolean {
    if (!this.buildSteps) return true;
    if (!advanceWork(this.buildSteps, budgetMs).done) return false;
    this.buildSteps = null;
    return true;
  }

  /** Build until `deadline` (performance.now() time), at least one step; true once it's all built. */
  buildUntil(deadline: number): boolean {
    if (!this.buildSteps) return true;
    let r = this.buildSteps.next();
    while (!r.done && performance.now() < deadline) r = this.buildSteps.next();
    if (!r.done) return false;
    this.buildSteps = null;
    return true;
  }

  finishBuild(): void { while (!this.advanceBuild(Infinity)) { /* drain */ } }

  // ---- helpers ------------------------------------------------------------------

  private mat(colour: string | number, rough = 0.8, metal = 0, extra: Partial<THREE.MeshStandardMaterialParameters> = {}): THREE.MeshStandardMaterial {
    // Plain surfaces get a real one from the texture library, chosen by what is being built (materials/assign.ts).
    // Anything with extras (glowing, see-through, double-sided) is left exactly as asked for.
    const lib = Object.keys(extra).length === 0 ? guess(colour, rough, metal, this.building, hash(`${this.level.id}:${this.building}`)) : null;
    const key = `${colour}|${rough}|${metal}|${JSON.stringify(extra)}|${lib?.set ?? ''}`;
    let m = this.mats.get(key);
    if (!m) {
      m = new THREE.MeshStandardMaterial({ color: colour, roughness: rough, metalness: metal, ...extra });
      if (lib) dress(m, lib.set, { tint: lib.tint ? colour : undefined, rough: lib.rough ?? Math.min(1, rough + 0.25), normal: lib.normal, plain: lib.plain });
      this.mats.set(key, m);
    }
    return m;
  }

  private box(w: number, h: number, d: number, x: number, y: number, z: number, m: THREE.Material, cast = true, parent: THREE.Object3D = this.group): THREE.Mesh {
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
    mesh.position.set(x, y, z);
    mesh.castShadow = cast;
    mesh.receiveShadow = true;
    parent.add(mesh);
    this.made.add(mesh);
    return mesh;
  }

  private cyl(r0: number, r1: number, h: number, x: number, y: number, z: number, m: THREE.Material, seg = 16, parent: THREE.Object3D = this.group): THREE.Mesh {
    const mesh = new THREE.Mesh(new THREE.CylinderGeometry(r0, r1, h, seg), m);
    mesh.position.set(x, y, z);
    mesh.castShadow = true;
    mesh.receiveShadow = true;
    parent.add(mesh);
    this.made.add(mesh);
    return mesh;
  }

  /** Every box and cylinder built for this level (`mergeStatic` merges the ones nothing else holds on to). */
  private made = new Set<THREE.Mesh>();

  /**
   * Rooms, counters, tables and shelving are built from dozens of boxes and cylinders, each its own draw. Once
   * the level's built, the ones that share a parent, a material and shadow settings become one mesh in that
   * parent: the picture is the same, with fewer draws (and fewer shadow draws). Left alone: anything the view
   * keeps hold of to change later (doors, gates, levers, signs, breakables: found in its own fields, with
   * everything inside them), and the top-level pieces each prop is hidden by.
   */
  private mergeStatic(): void {
    const keep = new Set<THREE.Object3D>();
    const seen = new Set<unknown>();
    const visit = (v: unknown, depth: number): void => {
      if (!v || typeof v !== 'object' || seen.has(v) || depth > 5) return;
      seen.add(v);
      if (v instanceof THREE.Object3D) {
        if (v === this.group) return;
        v.traverse((o) => keep.add(o));
        return;
      }
      if (v instanceof THREE.Material || v instanceof THREE.BufferGeometry || v instanceof THREE.Texture) return;
      if (Array.isArray(v) || v instanceof Set) for (const x of v) visit(x, depth + 1);
      else if (v instanceof Map) for (const x of v.values()) visit(x, depth + 1);
      else if (Object.getPrototypeOf(v) === Object.prototype) for (const x of Object.values(v)) visit(x, depth + 1);
    };
    for (const [k, v] of Object.entries(this)) {
      if (k === 'made' || k === 'group' || k === 'level' || k === 'propObjects') continue;
      visit(v, 0);
    }
    for (const list of this.propObjects.values()) for (const o of list) keep.add(o);
    const parts = new Set<THREE.Mesh>();
    for (const m of this.made) if (!keep.has(m)) parts.add(m);
    mergeParts(parts);
    this.made.clear();
  }

  /** A flat panel on the back wall, slightly in front of it. */
  private panel(w: number, h: number, x: number, y: number, m: THREE.Material, dz = 0.02): THREE.Mesh {
    const mesh = new THREE.Mesh(new THREE.PlaneGeometry(w, h), m);
    mesh.position.set(x, y, this.back + dz);
    mesh.receiveShadow = true;
    this.group.add(mesh);
    return mesh;
  }

  private ground(x0: number, x1: number, z0: number, z1: number, m: THREE.Material, y = 0): THREE.Mesh {
    const mesh = new THREE.Mesh(new THREE.PlaneGeometry(x1 - x0, z1 - z0), m);
    mesh.rotation.x = -Math.PI / 2;
    mesh.position.set((x0 + x1) / 2, y, (z0 + z1) / 2);
    mesh.receiveShadow = true;
    this.group.add(mesh);
    return mesh;
  }

  /** Floor finishes at home: boards, carpet or tiles in the finish's colours. */
  private floorFinish(id: string, w: number, d: number): THREE.MeshStandardMaterial {
    const file = finishMaterial(id, w, d);
    if (file) return file;
    const f = FINISHES[id];
    switch (f.pattern) {
      case 'boards':
        return new THREE.MeshStandardMaterial({ map: woodFloorTexture(w / 2, d / 2), roughness: 0.5, color: f.colour });
      case 'tiles':
        return new THREE.MeshStandardMaterial({ map: tileTexture(f.colour, f.colour2 ?? '#555', w / 0.6, d / 0.6, 64), roughness: 0.35 });
      default:
        return new THREE.MeshStandardMaterial({ map: plasterTexture(f.colour, w / 1.5, d / 1.5), roughness: 1, color: 0xf0f0f0 });
    }
  }

  /** Wall finishes at home: paint, paper, brick slips, panelling or tiles. */
  private wallFinish(id: string, w: number, h: number): THREE.MeshStandardMaterial {
    const file = finishMaterial(id, w, h);
    if (file) return file;
    const f = FINISHES[id];
    switch (f.pattern) {
      case 'tiles':
        return new THREE.MeshStandardMaterial({ map: tileTexture(f.colour, f.colour2 ?? '#999', w / 0.3, h / 0.15, 48), roughness: 0.3 });
      case 'brick':
        return new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, h / 4), roughness: 0.95, color: 0xd8b8a8 });
      case 'stripes': {
        const [c, g] = canvas(64, 64);
        g.fillStyle = f.colour;
        g.fillRect(0, 0, 64, 64);
        g.fillStyle = f.colour2 ?? '#888';
        for (let x = 0; x < 64; x += 16) g.fillRect(x, 0, 6, 64);
        return new THREE.MeshStandardMaterial({ map: toTexture(c, w / 0.6, 1), roughness: 0.9 });
      }
      case 'panelling':
        return new THREE.MeshStandardMaterial({ map: plasterTexture(f.colour2 ?? '#e8e4dc', w / 3, 1), roughness: 0.9 });
      default:
        return new THREE.MeshStandardMaterial({ map: plasterTexture(f.colour, w / 3, 1), roughness: 0.9 });
    }
  }

  // ---- building the area -----------------------------------------------------------

  private *build(): Generator<void, void, unknown> {
    const lvl = this.level;
    if (this.street) {
      // Ground, buildings, shop interiors, street furniture and vehicles all come from the kit plan.
      this.kitView = yield* buildKitStreetSteps(this.street);
      if (this.kitView) {
        this.group.add(this.kitView.group);
        for (const f of this.kitView.faders) this.foreCars.push({ car: f.group, x: f.x, z: f.z, hx: f.hx, hz: f.hz });
      }
      this.kitDoors = this.street.doors;
      yield;
      yield* this.buildShopGoods(this.street.goods);
      yield;
      this.buildShopDoors(this.street.shopDoors);
      yield;
      this.buildNightShutters(this.street.shopDoors);
      yield;
      yield* this.buildApproved(this.street.approved);
      yield;
      this.flyposters();
      this.backdrop();
      if (this.street.backs.length) {
        yield;
        this.buildBacks(this.street.backs);
      }
    } else {
      this.buildGround();
      this.buildNightShutters([]);
    }
    yield;
    // Carry the end facades on past the edges so the camera never sees a gap.
    const fac = this.street ? [] : [...lvl.facades].sort((a, b) => a.x0 - b.x0);
    if (fac.length) {
      const last = fac[fac.length - 1];
      const run: FacadeDef[] = [{ ...fac[0], x0: this.X0, x1: fac[0].x0, label: undefined }, ...fac, { ...last, x0: last.x1, x1: this.X1, label: undefined }];
      // Kit-built frontages (the city builder) where the kit has loaded; everything else keeps its own builder.
      const kit = new URLSearchParams(window.location.search).get('city') === 'classic' ? null : cityKit();
      const plans: FacadePlan[] = [];
      const signs: SignedFacade[] = [];
      let recent: string[] = [];
      for (const f of run) {
        if (f.x1 - f.x0 < 0.05) continue;
        if (!kit || !KIT_KINDS.has(f.kind)) {
          this.buildFacade(f);
          recent = [];
          yield;
          continue;
        }
        const doors = lvl.exits.filter((e) => e.kind === 'door' && e.x >= f.x0 && e.x <= f.x1).map((e) => e.x);
        const plan = planFacade({ kind: f.kind, x0: f.x0, x1: f.x1, label: f.label, theme: lvl.theme, seed: hashString(`${lvl.id}:${f.x0}`), doors, recent });
        recent = [...recent, ...plan.buildings.map((b) => b.design.id)].slice(-2);
        plans.push(plan);
        signs.push({ kind: f.kind, label: f.label === 'back' ? undefined : f.label, colour: f.colour, buildings: plan.buildings });
      }
      if (kit && plans.length) {
        const city = buildCityFacades(kit, plans, this.back, signs);
        this.group.add(city);
        this.cityBuilt = plans.reduce((n, p) => n + p.buildings.length, 0);
        this.kitDoors = plans.flatMap((p) => p.buildings.flatMap((b) => b.doors));
      }
    }
    if (!this.street && themeProfile(lvl.theme).skyline !== 'none') this.buildSkyline();
    for (const w of lvl.walls ?? []) this.buildWall(w);
    const decor: ApprovedPlacement[] = [];
    // Fittings indoors that never move, hide or light up on their own (slot rows, tables, the bar): built into one
    // group and baked into a mesh per material, so a casino's fourteen slot machines are a handful of draws, not 98.
    const still = new THREE.Group();
    for (let i = 0; i < lvl.props.length; i++) {
      const p = lvl.props[i];
      // A kit model already stands in for this one.
      if (this.street?.propDone[i]) continue;
      // Approved models (room dressing) are baked together below.
      if (p.kind === 'decor' && p.item) {
        decor.push({ id: p.item, x: p.x, y: p.wallY ?? 0, z: p.z, ry: -(p.rot ?? 0) * (Math.PI / 2), ...(p.colour && packWood(p.item) ? { recolour: [[packWood(p.item)!, p.colour]] as [string, string][] } : {}) });
        continue;
      }
      // An approved model made for the first time (a parked bike, a safe) is a long piece of work on its own: a
      // step of its own, so a district built in the background doesn't do it on top of a prop in the same frame.
      if (p.item && !prototypeReady(p.item)) {
        prototype(p.item);
        yield;
      }
      const before = this.group.children.length;
      this.building = p.kind;
      this.buildProp(p);
      this.building = '';
      if (!this.street && STILL_PROPS.has(p.kind)) {
        for (const o of this.group.children.slice(before)) still.add(o);
        continue;
      }
      this.propObjects.set(p, this.group.children.slice(before));
      yield;
    }
    if (still.children.length) this.group.add(bakeStatic(still, true));
    if (decor.length) yield* this.buildApproved(decor);
    yield;
    for (const ex of lvl.exits) { this.buildExit(ex); yield; }
    for (const c of lvl.containers ?? []) if (c.id === LOCKUP_ID) this.buildLockup(c);
    if (lvl.deep) this.buildPartitions();
    if (lvl.id === 'police_station') this.buildCell();
    for (const g of lvl.gates ?? []) this.buildGate(g.id, g.x, g.z0, g.z1);
    for (const l of lvl.levers ?? []) this.buildLever(l.id, l.x);
    if (!this.street) this.buildGraffiti();
    this.buildLights();
    if (!this.street && this.streetPass && SLICE_LEVELS.includes(lvl.id)) {
      this.dressing = new StreetDressing(lvl, this.back, lvl.bounds.maxZ + 0.4, this.X0, this.X1, seeded(hash(`${lvl.id}:dressing`)));
      this.group.add(this.dressing.group);
    }
    // Normal maps for every texture that came from a file (public/textures).
    yield;
    attachNormals(this.group);
    if (this.lowPoly && themeProfile(lvl.theme).interior) flattenTextures(this.group);
    // Library textures repeat at their real size on whatever they were put on.
    fitUVs(this.group);
    yield;
    // Then the plain parts become a few meshes (after the UVs are fitted to each part's own size).
    this.mergeStatic();
    // Glass and the like, seen from both sides: two meshes, so three needn't look its program up twice a frame.
    backThenFrontAll(this.group);
    if (this.street) this.poolLights();
  }

  /** Hide this street's own point lights for the renderer's fixed set to draw (see pooledLights). */
  private poolLights(): void {
    this.group.traverse((o: THREE.Object3D) => {
      const l = o as THREE.PointLight;
      if (!l.isPointLight || l.parent !== this.group) return;
      l.visible = false;
      this.pooledLights.push(l);
    });
  }

  /**
   * The owner's approved British models on a kit street (city/street.ts APPROVED_STREET): each at its real size,
   * shrunk only where the prop's collision box (its slot) is smaller, stood on the ground, baked per 12 m chunk.
   */
  /** Bakes the copies a piece at a time (yielding between, for a district built in the background). */
  private *buildApproved(list: readonly ApprovedPlacement[]): Generator<void, void, unknown> {
    if (!list.length) return;
    // Each model made for the first time is a step of its own (see the props above).
    for (const a of list) if (!prototypeReady(a.id)) {
      prototype(a.id);
      yield;
    }
    const copies: ApprovedCopy[] = list.map((a) => {
      const box = prototype(a.id).box;
      const w = box.max.x - box.min.x;
      const d = box.max.z - box.min.z;
      const turned = Math.abs(Math.sin(a.ry)) > 0.7;
      const [mw, md] = turned ? [d, w] : [w, d];
      // Real size beside the player (a bus shelter is 2.5 m tall, a phone box 2.7 m). Only its depth gives way to a
      // shallow slot (down to half), so a shelter or bench never shrinks to fit the pavement; its length and height
      // shrink only if the slot is far shorter than it (never under 85%).
      let s: [number, number, number] = [1, 1, 1];
      if (a.fit && !a.indoor) {
        const along = Math.max(0.85, Math.min(1, ((a.fit.hx * 2) / mw) * 1.1));
        const across = Math.max(0.5, Math.min(along, ((a.fit.hz * 2) / md) * 1.25));
        s = turned ? [across, along, along] : [along, along, across];
      }
      if (a.scale) s = a.scale;
      return { id: a.id, x: a.x, y: a.y - box.min.y * s[1], z: a.z, ry: a.ry, s, recolour: a.recolour };
    });
    // Bus shelters carry a lit ad panel on the back glazing of one bay: a CaliLabs FM release poster
    // (render/songPosters.ts), like a real shelter's six-sheet. Its own mesh, not baked, so the cover can land late.
    for (const c of copies) {
      if (c.id !== 'busShelter') continue;
      const k: [number, number, number] = Array.isArray(c.s) ? c.s : [c.s ?? 1, c.s ?? 1, c.s ?? 1];
      const tex = songPosterTexture(songAt(spotKey(this.level.id, c.x, 1)), 'tall');
      const panel = new THREE.Mesh(
        new THREE.PlaneGeometry(1.04, 1.44),
        new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.55, roughness: 0.35 }),
      );
      const local = new THREE.Vector3(0.76 * k[0], 1.24 * k[1] + c.y, -0.43 * k[2]).applyAxisAngle(new THREE.Vector3(0, 1, 0), c.ry);
      panel.position.set(c.x + local.x, local.y, c.z + local.z);
      panel.rotation.y = c.ry;
      panel.scale.set(k[0], k[1], 1);
      panel.name = 'shelter-poster';
      this.group.add(panel);
    }
    const out = copies.filter((_, i) => !list[i].indoor);
    const inside = copies.filter((_, i) => list[i].indoor);
    if (out.length) this.group.add(yield* bakeApprovedSteps(out, { shadows: true, name: 'approved-street' }));
    // Behind the glass, under the shop's own light: no sun shadows (as the other shop stock).
    if (inside.length) this.group.add(yield* bakeApprovedSteps(inside, { shadows: false, name: 'approved-shops' }));
  }

  /**
   * What the shops on a kit street sell (clothes rails, gym kit, motorbikes, sofas…): level props built like any
   * other, turned and stood on the shop floor, then baked into a few meshes per shop so a street full of stocked
   * windows costs a handful of draws, not thousands.
   */
  private *buildShopGoods(goods: readonly ShopGood[]): Generator<void, void, unknown> {
    if (!goods.length) return;
    // Goods are grouped by the shop they're in (every shop's goods arrive together, left to right).
    let batch: THREE.Object3D[] = [];
    let lastX = goods[0].prop.x;
    const self = this;
    // Baked a piece at a time too (bakeStaticSteps): a whole shop's stock merged in one step was a long one.
    function* flush(): Generator<void, void, unknown> {
      if (!batch.length) return;
      const shop = new THREE.Group();
      shop.name = 'shop-goods';
      for (const o of batch) shop.add(o);
      batch = [];
      // Behind the glass, under the shop's own light: the goods needn't cast sun shadows.
      self.group.add(yield* bakeStaticSteps(shop, false));
    }
    for (const g of goods) {
      if (Math.abs(g.prop.x - lastX) > 9) yield* flush();
      lastX = g.prop.x;
      const before = this.group.children.length;
      this.buildProp({ ...g.prop, solid: false } as PropDef);
      for (const o of this.group.children.slice(before)) {
        o.rotation.y += g.ry;
        o.position.y += g.y;
        batch.push(o);
      }
      // A piece at a time (a street's whole stock built and baked in one go was a long step of its build).
      yield;
    }
    yield* flush();
  }

  /**
   * The walls between rooms in a room at its real depth (world/rooms.ts): plastered partitions from the back wall to
   * the front edge, the doorway left open where the walkway runs, with a skirting board and a capped top so the
   * cut edge reads as a wall seen from above.
   */
  private buildPartitions(): void {
    const plaster = this.mat('#ece8e0', 0.92);
    const cap = this.mat('#d8d2c6', 0.8);
    const skirting = this.mat('#f4f2ec', 0.6);
    const H = this.level.theme === 'basement' ? 3.6 : 2.9;
    for (const w of this.level.walls ?? []) {
      if (w.visual === 'none') continue;
      const z0 = Math.max(w.minZ, this.back);
      const z1 = Math.min(w.maxZ, this.level.bounds.maxZ + 0.3);
      if (z1 - z0 < 0.2) continue;
      const cx = (w.minX + w.maxX) / 2;
      const t = Math.max(0.12, w.maxX - w.minX);
      const cz = (z0 + z1) / 2;
      this.box(t, H, z1 - z0, cx, H / 2, cz, plaster);
      this.box(t + 0.02, 0.04, z1 - z0, cx, H + 0.02, cz, cap, false);
      for (const side of [-1, 1]) this.box(0.02, 0.12, z1 - z0, cx + side * (t / 2 + 0.01), 0.06, cz, skirting, false);
    }
  }

  /** Put a Kenney furniture model into the prop group, fitted to w × h × d; false if the kit isn't loaded. */
  private fit(g: THREE.Group, id: FurnitureId, w: number, h: number, d: number, o: { x?: number; y?: number; z?: number; upholstery?: string; turn?: number } = {}): boolean {
    const m = furniture(id, w, h, d, { upholstery: o.upholstery, turn: o.turn });
    if (!m) return false;
    m.position.set(o.x ?? 0, o.y ?? 0, o.z ?? 0);
    g.add(m);
    return true;
  }

  /** Put a gym model (GymLibrary) into the group, fitted to w × h × d; false until they've loaded. */
  /**
   * A roller shutter (the approved corrugated one, its housing on top) filling w x h with its foot at y0, standing
   * just proud of the wall at z. Half-drawn shutters are the same model, shorter. Returns false if it can't be made.
   */
  private rollerShutter(cx: number, y0: number, w: number, h: number, z: number): boolean {
    const m = approvedAt('rollerShutter');
    if (!m) return false;
    m.scale.set(w / 2.55, h / 2.47, 0.6);
    m.position.set(cx, y0, z + 0.11);
    this.group.add(m);
    return true;
  }

  /** Gym dressing the approved expansion covers: plate stacks (25 down to 10 kg), and a pair of hex dumbbells. */
  private approvedGymProp(g: THREE.Group, item: string): boolean {
    if (item === 'plate_stack' || item === 'plate_stack_b') {
      const plates = item === 'plate_stack' ? ['plate25kg', 'plate20kg', 'plate15kg', 'plate10kg'] : ['plate20kg', 'plate20kg', 'plate10kg', 'plate5kg'];
      let y = 0;
      for (const id of plates) {
        const m = approvedAt(id);
        if (!m) return false;
        m.position.y = y;
        y += 0.055;
        g.add(m);
      }
      return true;
    }
    if (item === 'dumbbell_medium' || item === 'dumbbell_large' || item === 'dumbbell_small') {
      const id = item === 'dumbbell_large' ? 'hexDumbbell20' : 'hexDumbbell10';
      for (const dz of [-0.1, 0.1]) {
        const m = approvedAt(id);
        if (!m) return false;
        m.position.z = dz;
        g.add(m);
      }
      return true;
    }
    return false;
  }

  private gym(g: THREE.Group, id: GymModelId, w: number, h: number, d: number, o: { x?: number; y?: number; z?: number; keepAspect?: boolean; turn?: number } = {}): boolean {
    const m = gymPiece(id, w, h, d, o);
    if (!m) return false;
    m.position.set(o.x ?? 0, o.y ?? 0, o.z ?? 0);
    g.add(m);
    return true;
  }

  /**
   * A real door (DoorLibrary) in a doorway on the back wall: x its centre, w × h the opening, `out` in front of
   * the wall. Picked per level and spot, so a street keeps its doors. False until the doors load.
   */
  private door(style: DoorStyle, x: number, w: number, h: number, out = 0.02, y = 0): boolean {
    // Whether the model or the plain fallback ends up here, there is a door at x now.
    if (!this.buildingExit) this.ownDoors.push(x);
    const m = doorPiece(style, hashString(`${this.level.id}:${Math.round(x * 10)}`), w, h);
    if (!m) return false;
    m.position.set(x, y, this.back + out);
    this.group.add(m);
    return true;
  }

  /**
   * Every shop's front door, in the gap left in its glass (city/street.ts ShopDoor): an aluminium frame in the
   * glazing's dark grey, a glazed leaf with a push bar and a kick plate, the shop's name and its hours on the
   * glass, and a fixed glass panel above, up to the top of the screen. A shop you can go into has its exit here.
   */
  private buildShopDoors(doors: ShopDoor[]): void {
    const alu = this.mat('#2c2f33', 0.35, 0.75, { flatShading: false });
    const steel = this.mat('#b9bdc2', 0.3, 0.9, { flatShading: false });
    const glass = this.mat('#9fb4c4', 0.06, 0.3, { transparent: true, opacity: 0.16, depthWrite: false });
    for (const d of doors) {
      const z = d.z;
      const hw = d.w / 2;
      const top = 2.92;
      const head = 2.38;
      // The frame: jambs, the head between door and fanlight, and the threshold.
      this.box(0.07, top - 0.1, 0.12, d.x - hw + 0.035, 0.1 + (top - 0.1) / 2, z - 0.06, alu, false);
      this.box(0.07, top - 0.1, 0.12, d.x + hw - 0.035, 0.1 + (top - 0.1) / 2, z - 0.06, alu, false);
      this.box(d.w, 0.07, 0.12, d.x, head, z - 0.06, alu, false);
      this.box(d.w, 0.04, 0.16, d.x, 0.12, z - 0.06, steel, false);
      // The door leaf: a slim frame round its glass, hung to one side, slightly ajar on the push side.
      const lw = d.w - 0.16;
      const leaf = new THREE.Group();
      leaf.position.set(d.x, 0.14, z - 0.1);
      this.group.add(leaf);
      this.box(lw, 0.09, 0.05, 0, head - 0.2, 0, alu, false, leaf);
      this.box(lw, 0.2, 0.05, 0, 0.1, 0, alu, false, leaf);
      this.box(0.08, head - 0.18, 0.05, -lw / 2 + 0.04, (head - 0.18) / 2, 0, alu, false, leaf);
      this.box(0.08, head - 0.18, 0.05, lw / 2 - 0.04, (head - 0.18) / 2, 0, alu, false, leaf);
      this.box(lw - 0.16, head - 0.47, 0.012, 0, 0.2 + (head - 0.47) / 2, 0, glass, false, leaf);
      // Kick plate and a push bar across the glass.
      this.box(lw - 0.16, 0.16, 0.01, 0, 0.12, 0.03, steel, false, leaf);
      this.box(lw - 0.36, 0.035, 0.035, 0, 1.0, 0.06, steel, false, leaf);
      for (const s of [-1, 1]) this.box(0.03, 0.03, 0.05, s * (lw / 2 - 0.2), 1.0, 0.035, steel, false, leaf);
      // The shop's name and hours on the glass.
      const name = glassLettering(d.brand.lower ? d.name.toLowerCase() : d.name, d.brand.face, (lw - 0.3) / 0.12);
      // The real hours of the place behind the door, if it keeps any (world/hours.ts).
      const ex = this.level.exits.find((e) => e.kind === 'door' && hoursOf(e.to) && Math.abs(doorX(this.level, e.x) - d.x) < 1.4);
      const hours = glassLettering(ex ? `OPEN ${hoursText(ex.to)} · 7 DAYS` : 'OPEN 9–6 · 7 DAYS', 'heavy', (lw - 0.4) / 0.07, '#e8e4d8');
      const nameM = new THREE.MeshStandardMaterial({ map: name, transparent: true, depthWrite: false, emissive: 0xffffff, emissiveMap: name, emissiveIntensity: 0.25 });
      const hoursM = new THREE.MeshStandardMaterial({ map: hours, transparent: true, depthWrite: false, emissive: 0xffffff, emissiveMap: hours, emissiveIntensity: 0.2 });
      const n = new THREE.Mesh(new THREE.PlaneGeometry(lw - 0.3, 0.12), nameM);
      n.position.set(0, 1.55, 0.012);
      const hm = new THREE.Mesh(new THREE.PlaneGeometry(lw - 0.4, 0.07), hoursM);
      hm.position.set(0, 1.38, 0.012);
      leaf.add(n, hm);
      // The fanlight over the door.
      this.box(d.w - 0.14, top - head - 0.06, 0.012, d.x, head + (top - head) / 2, z - 0.1, glass, false);
    }
  }

  /**
   * A roller shutter over the door of every place here that keeps hours (world/hours.ts), down while it's shut:
   * the approved shutter, or a corrugated panel if that hasn't loaded. Fitted to the shopfront's own door where
   * there is one. Hidden while open (update).
   */
  private buildNightShutters(doors: ShopDoor[]): void {
    for (const ex of this.level.exits) {
      if (ex.kind !== 'door' || !hoursOf(ex.to)) continue;
      const x = doorX(this.level, ex.x);
      const d = doors.find((sd) => Math.abs(sd.x - x) < 1.4);
      const w = d ? d.w + 0.12 : 1.5;
      const z = d ? d.z + 0.03 : this.back + 0.1;
      const h = d ? 2.95 : 2.5;
      const g = new THREE.Group();
      g.name = `night-shutter:${ex.to}`;
      const m = approvedAt('rollerShutter');
      if (m) {
        m.scale.set(w / 2.55, h / 2.47, 0.5);
        m.position.set(x, 0, z);
        g.add(m);
      } else {
        const panel = new THREE.Mesh(new THREE.BoxGeometry(w, h, 0.05), new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.6, metalness: 0.5 }));
        panel.position.set(x, h / 2, z + 0.03);
        g.add(panel);
      }
      g.visible = false;
      this.group.add(g);
      this.nightShutters.push({ area: ex.to, group: g });
    }
  }

  /** A security-set piece (SecurityLibrary) on the back wall: x along the street, y its height, `out` in front of the wall. */
  private secure(id: SecurityModelId, x: number, y: number, out = 0, scale = 1, turn = 0): boolean {
    const m = securityPiece(id, scale, { turn });
    if (!m) return false;
    m.position.set(x, y, this.back + out);
    this.group.add(m);
    return true;
  }

  /** Put a shop or casino fitting (ShopLibrary) into the group; false until they've loaded. */
  private fitting(g: THREE.Group, id: ShopModelId, w: number, h: number, d: number, o: { x?: number; y?: number; z?: number; keepAspect?: boolean; native?: boolean } = {}): boolean {
    const m = shopPiece(id, w, h, d, o);
    if (!m) return false;
    m.position.set(o.x ?? 0, o.y ?? 0, o.z ?? 0);
    g.add(m);
    return true;
  }

  /** Put a Polyfork kit piece (e.g. 'cafe/bistro-chair') into the group, fitted to w × h × d; false until the kit has loaded. */
  private piece(g: THREE.Group, id: string, w: number, h: number, d: number, o: { x?: number; y?: number; z?: number; keepAspect?: boolean; turn?: number; paint?: string } = {}): boolean {
    const m = kitPiece(id, w, h, d, o);
    if (!m) return false;
    m.position.set(o.x ?? 0, o.y ?? 0, o.z ?? 0);
    g.add(m);
    return true;
  }

  /** Granite kerbstones along the edge of the pavement: separate stones, each a slightly different grey. */
  private kerb(x0: number, x1: number, z: number, h: number): void {
    const len = 0.9;
    const n = Math.ceil((x1 - x0) / len);
    const geo = new THREE.BoxGeometry(len - 0.012, h, 0.22);
    // Rounded-off top edge: pull the top front corners in a touch.
    const p = geo.getAttribute('position') as THREE.BufferAttribute;
    for (let i = 0; i < p.count; i++) if (p.getY(i) > 0 && p.getZ(i) > 0) p.setZ(i, p.getZ(i) - 0.02);
    geo.computeVertexNormals();
    const mat = new THREE.MeshStandardMaterial({ map: kitTexture('T_Concrete_BaseColor', true), normalMap: kitTexture('T_Concrete_Normal', false), color: '#b8b8b6', roughness: 0.75 });
    const mesh = new THREE.InstancedMesh(geo, mat, n);
    const m = new THREE.Matrix4();
    const c = new THREE.Color();
    for (let i = 0; i < n; i++) {
      m.makeTranslation(x0 + (i + 0.5) * len, h / 2, z);
      mesh.setMatrixAt(i, m);
      const k = 0.75 + this.rnd() * 0.3;
      mesh.setColorAt(i, c.setRGB(k, k, k * (0.97 + this.rnd() * 0.05)));
    }
    mesh.receiveShadow = true;
    this.group.add(mesh);
  }

  /** British road markings: double yellow lines by the kerb, a dashed white centre line, and drain grates in the gutter. */
  private roadMarkings(x0: number, x1: number, z: number): void {
    const paint = (colour: string) => new THREE.MeshStandardMaterial({ color: colour, roughness: 0.6, transparent: true, opacity: 0.85, polygonOffset: true, polygonOffsetFactor: -2 });
    const yellow = paint('#d8a823');
    const white = paint('#e4e2dc');
    const strip = (xa: number, xb: number, zc: number, w: number, m: THREE.Material) => {
      const g = new THREE.Mesh(new THREE.PlaneGeometry(xb - xa, w), m);
      g.rotation.x = -Math.PI / 2;
      g.position.set((xa + xb) / 2, -0.012, zc);
      this.group.add(g);
    };
    strip(x0, x1, z + 0.3, 0.07, yellow);
    strip(x0, x1, z + 0.45, 0.07, yellow);
    for (let x = x0 + 1; x < x1; x += 6) strip(x, x + 3, z + 5.2, 0.1, white);
    // Gully grates in the gutter.
    const grate = new THREE.MeshStandardMaterial({ color: '#1c1d20', roughness: 0.5, metalness: 0.7 });
    for (let x = x0 + 4 + this.rnd() * 6; x < x1 - 2; x += 14 + this.rnd() * 8) {
      const g = new THREE.Mesh(new THREE.BoxGeometry(0.45, 0.01, 0.3), grate);
      g.position.set(x, -0.012, z + 0.2);
      this.group.add(g);
      for (let k = -0.18; k <= 0.18; k += 0.06) {
        const bar = new THREE.Mesh(new THREE.BoxGeometry(0.02, 0.012, 0.26), this.mat('#050506', 1));
        bar.position.set(x + k, -0.008, z + 0.2);
        this.group.add(bar);
      }
    }
  }

  private buildGround(): void {
    // A station lays its own floors, platform and track (render/metroStation.ts).
    if (this.level.theme === 'metro') return;
    const { minX, maxX, maxZ } = this.level.bounds;
    const X0 = this.X0;
    const X1 = this.X1;
    const W = X1 - X0;
    const front = maxZ + 0.4;
    const theme = this.level.theme;
    if (theme === 'home') {
      const floors: Record<string, THREE.Material> = {
        Gym: new THREE.MeshStandardMaterial({ color: 0x1d2a22, roughness: 0.95 }),
        Garage: new THREE.MeshStandardMaterial({ map: concreteTexture('#7a7874', 4, 2), roughness: 0.9 }),
      };
      for (const f of this.level.facades) {
        const fin = f.floor ? FINISHES[f.floor] : undefined;
        const mat = fin ? this.floorFinish(fin.id, f.x1 - f.x0, front - this.back) : floors[f.label ?? ''] ?? new THREE.MeshStandardMaterial({ map: woodFloorTexture(4, 2) });
        // Leave a hole in the floor where the stairs go down.
        const well = this.level.props.find((q) => q.kind === 'stairwell' && q.x > f.x0 && q.x < f.x1);
        const lp: [KitFloor, string] | null = fin
          ? [fin.pattern === 'boards' ? 'boards' : fin.pattern === 'tiles' ? 'encaustic' : 'carpet', fin.colour]
          : f.label === 'Gym' ? ['resin', '#2a3a30'] : f.label === 'Garage' ? ['resin', '#7a7874'] : ['boards', '#9a7a5a'];
        // A finish from its texture file is laid as it is; otherwise the kit's floor tiles in its colour.
        if (!well && !mat.userData.finishFile && this.kitGround(lp[0], f.x0, f.x1, this.back, front, lp[1])) {
          if (f.x0 > minX) this.box(0.24, 0.015, front - 0.1, f.x0, 0.008, (front + 0.1) / 2 + 0.05, this.mat('#8a7a5a', 0.5, 0.3), false);
          continue;
        }
        if (well) {
          const [hx, hz] = propHalf(well);
          const h = { x0: well.x - hx, x1: well.x + hx, z1: well.z + hz };
          this.ground(f.x0, h.x0, this.back, front, mat);
          this.ground(h.x1, f.x1, this.back, front, mat);
          this.ground(h.x0, h.x1, h.z1, front, mat);
        } else this.ground(f.x0, f.x1, this.back, front, mat);
        // Thresholds between rooms.
        if (f.x0 > minX) this.box(0.24, 0.015, front - 0.1, f.x0, 0.008, (front + 0.1) / 2 + 0.05, this.mat('#8a7a5a', 0.5, 0.3), false);
      }
      // Cutaway edge of the floor, and outside darkness beyond.
      this.box(maxX - minX, 0.3, 0.2, (minX + maxX) / 2, -0.15, front + 0.1, this.mat('#2a2522'), false);
      this.ground(X0, X1, front + 0.2, front + 20, this.mat('#07080b', 1), -0.3);
      // Outside walls at the ends.
      this.box(0.3, 3, front - this.back, minX - 0.15, 1.5, (front + this.back) / 2, this.mat('#4a4038'));
      this.box(0.3, 3, front - this.back, maxX + 0.15, 1.5, (front + this.back) / 2, this.mat('#4a4038'));
      return;
    }
    if (theme === 'subway') {
      this.ground(X0, X1, this.back, front + 3, new THREE.MeshStandardMaterial({ map: tileTexture('#8a8578', '#4a4740', W / 2, 3, 64), roughness: 0.55 }));
      // Ceiling with strip lights.
      const ceiling = new THREE.Mesh(new THREE.PlaneGeometry(W, front - this.back + 2), new THREE.MeshStandardMaterial({ map: concreteTexture('#5a5a58', W / 4, 1), roughness: 1, side: THREE.DoubleSide }));
      ceiling.rotation.x = Math.PI / 2;
      ceiling.position.set((X0 + X1) / 2, 3.3, (this.back + front) / 2 - 0.5);
      this.group.add(ceiling);
      for (let x = X0 + 4; x < X1; x += 8) this.box(1.6, 0.06, 0.18, x, 3.26, this.back + 1.2, this.mat('#ffffff', 0.4, 0, { emissive: 0xe8fff0, emissiveIntensity: 1.2 }), false);
      // Low tiled wall along the front.
      this.box(W, 0.5, 0.25, (X0 + X1) / 2, 0.25, front + 0.15, new THREE.MeshStandardMaterial({ map: tileTexture('#c9c2a8', '#5c574c', W / 2, 1), roughness: 0.4 }));
      return;
    }
    const prof = themeProfile(theme);
    if (prof.interior) return this.interiorGround(front);
    if (prof.roofed) return this.roofedGround(front);
    if (theme === 'rooftop') return this.rooftopGround(front);
    const depth = front - this.back;
    void depth;
    // Surfaces from the city kit's textures (street/Flooring.ts): each district has its own.
    // Dry: no rain any more, just the slight sheen of a city night.
    const wet = 0.25;
    const seed = hash(this.level.id) % 97;
    const surf = (kind: Surface, tint?: string, extra: Partial<SurfaceOptions> = {}) =>
      surfaceMaterial(kind, { tint, wallZ: this.back, kerbZ: prof.road ? front : 1e4, wet, seed, ...extra });
    const SURFACES: Partial<Record<string, () => THREE.MeshStandardMaterial>> = {
      city: () => surf('flags'),
      nightlife: () => surf('flags', '#9a9aa2'),
      precinct: () => surf('paviours', '#d8c8b8'),
      leisure: () => surf('paviours', '#c4a090'),
      residential: () => surf('paving', '#d6d2c8'),
      market: () => surf('setts'),
      alleys: () => surf('setts', '#8a8478'),
      stadium: () => surf('concrete', '#c8c4bc'),
      docks: () => surf('concrete', '#a8a49c'),
      industrial: () => surf('yard', undefined, { bays: 2.6 }),
      ind_estate: () => surf('yard', undefined, { bays: 2.6 }),
      territory: () => surf('yard', '#9a948c', { bays: 0 }),
      hq: () => surf('yard', '#8a8680', { bays: 3 }),
      factory: () => surf('concrete', '#9a968c'),
    };
    const groundMat: THREE.MeshStandardMaterial = (SURFACES[theme] ?? (() => surf('paving')))();
    this.ground(X0, X1, this.back, front, groundMat);
    if (!prof.road && theme !== 'alleys') {
      if (theme === 'docks') {
        // Quay edge and black water beyond.
        this.box(W, 0.3, 0.4, (X0 + X1) / 2, -0.05, front + 0.2, new THREE.MeshStandardMaterial({ map: concreteTexture('#8a8780', W / 3, 1), roughness: 0.95 }), false);
        this.box(W, 0.08, 0.08, (X0 + X1) / 2, 0.14, front + 0.36, this.mat('#c9a227', 0.6), false);
        const water = new THREE.Mesh(new THREE.PlaneGeometry(W, 40), this.mat('#0a1620', 0.08, 0.6, { emissive: 0x0a1a2a, emissiveIntensity: 0.4 }));
        water.rotation.x = -Math.PI / 2;
        water.position.set((X0 + X1) / 2, -0.9, front + 20.4);
        this.group.add(water);
        this.water = water;
        return;
      }
      // A forecourt or yard: kerb, then more of the same surface fading into the dark.
      this.kerb(X0, X1, front + 0.1, 0.14);
      this.ground(X0, X1, front + 0.2, front + 14, surfaceMaterial('concrete', { tint: '#5a5a5c', wet, seed, kerbZ: front + 0.2 }), -0.01);
      return;
    }
    if (theme === 'alleys') {
      // Low back wall of the gardens opposite.
      this.ground(X0, X1, front, front + 12, surfaceMaterial('dirt', { tint: '#8a8070', wet, seed }));
      this.box(W, 0.6, 0.3, (X0 + X1) / 2, 0.3, front + 0.5, new THREE.MeshStandardMaterial({ map: brickTexture(W / 4, 0.3) }));
      return;
    }
    this.kerb(X0, X1, front + 0.12, 0.12);
    this.ground(X0, X1, front + 0.25, front + 14, surfaceMaterial('asphalt', { wet, seed, patches: true, kerbZ: front + 0.3 }), -0.02);
    this.roadMarkings(X0, X1, front + 0.25);
    // Pedestrian guard rails on the busy roads, with gaps.
    if (theme === 'high_street' || theme === 'city') {
      const rail = this.mat('#2b2e33', 0.4, 0.7);
      for (let x = X0 + 3; x < X1 - 3; x += 9) {
        this.box(3, 0.04, 0.04, x + 1.5, 0.7, front + 0.05, rail, false);
        this.box(3, 0.04, 0.04, x + 1.5, 0.15, front + 0.05, rail, false);
        for (let k = 0; k <= 3; k += 0.5) this.box(0.02, 0.55, 0.02, x + k, 0.42, front + 0.05, rail, false);
      }
    }
  }

  /** Shops, the pawn shop and the pub: a cutaway room like the flat, with the right floor. */
  private interiorGround(front: number): void {
    const { minX, maxX } = this.level.bounds;
    const theme = this.level.theme;
    const W = maxX - minX;
    const depth = front - this.back;
    const flags = this.level.facades[0]?.flags ?? [];
    const floor =
      theme === 'basement'
        ? this.basementFloor(W, depth, flags)
        : theme === 'grow_shop'
          ? new THREE.MeshStandardMaterial({ map: tileTexture('#e8ece4', '#c8ccc4', W / 0.6, depth / 0.6, 64), roughness: 0.3 })
          : theme === 'gym_store' || theme === 'wrestling_club'
            ? new THREE.MeshStandardMaterial({ map: concreteTexture('#2a2c30', W / 3, depth / 3), roughness: 0.6 })
            : theme === 'boxing_gym' || theme === 'karate_dojo'
              ? new THREE.MeshStandardMaterial({ map: woodFloorTexture(W / 2, depth / 2), roughness: 0.5, color: theme === 'karate_dojo' ? 0xe8d0a0 : 0xa08060 })
          : theme === 'furniture_store'
        ? new THREE.MeshStandardMaterial({ map: woodFloorTexture(W / 2, depth / 2), roughness: 0.45, color: 0xc8a882 })
        : theme === 'car_showroom'
          ? new THREE.MeshStandardMaterial({ map: tileTexture('#d8dadc', '#b8babc', W / 1.2, depth / 1.2, 64), roughness: 0.12, metalness: 0.15 })
          : theme === 'bike_shop'
            ? new THREE.MeshStandardMaterial({ map: concreteTexture('#4a4c50', W / 4, depth / 4), roughness: 0.4, metalness: 0.1 })
            : theme === 'casino'
              ? new THREE.MeshStandardMaterial({ map: this.casinoCarpet(W, depth), roughness: 1 })
              : theme === 'shop'
        ? new THREE.MeshStandardMaterial({ map: tileTexture('#e8e4dc', '#b8b4ac', W / 0.8, depth / 0.8, 64), roughness: 0.25, metalness: 0.05 })
        : theme === 'pawn'
          ? new THREE.MeshStandardMaterial({ map: tileTexture('#5a1e22', '#4a181c', W / 0.5, depth / 0.5, 32), roughness: 1 })
          : new THREE.MeshStandardMaterial({ map: woodFloorTexture(W / 2, depth / 2), roughness: 0.55, color: 0x9a7a5a });
    const LP: Partial<Record<string, [KitFloor, string]>> = {
      grow_shop: ['tiles', '#e8ece4'],
      gym_store: ['resin', '#2a2c30'],
      wrestling_club: ['resin', '#2a2c30'],
      boxing_gym: ['boards', '#a08060'],
      karate_dojo: ['boards', '#e8d0a0'],
      furniture_store: ['boards', '#c8a882'],
      car_showroom: ['tiles', '#d8dadc'],
      bike_shop: ['resin', '#4a4c50'],
      casino: ['carpet', '#5a1a2a'],
      shop: ['tiles', '#c4beb4'],
      pawn: ['carpet', '#5a1e22'],
      pub: ['boards', '#6a4a2a'],
      jeweller: ['tiles', '#2a2a30'],
      estate_agent: ['boards', '#8a6a4a'],
    };
    const lp = theme === 'basement' ? undefined : LP[theme] ?? ['boards', '#9a7a5a'];
    if (!lp || !this.kitGround(lp[0], minX, maxX, this.back, front, lp[1])) this.ground(minX, maxX, this.back, front, floor);
    this.box(W, 0.3, 0.2, (minX + maxX) / 2, -0.15, front + 0.1, this.mat('#2a2522'), false);
    this.ground(this.X0, this.X1, front + 0.2, front + 20, this.mat('#07080b', 1), -0.3);
    for (const x of [minX - 0.15, maxX + 0.15]) this.box(0.3, 3.2, depth, x, 1.6, (front + this.back) / 2, this.mat('#3a332c'));
  }

  private casinoCarpet(W: number, D: number): THREE.CanvasTexture {
    const [c, g] = canvas(128, 128);
    g.fillStyle = '#5a0a14';
    g.fillRect(0, 0, 128, 128);
    g.strokeStyle = '#c9a227';
    g.lineWidth = 3;
    for (let i = 0; i < 4; i++) {
      g.beginPath();
      g.arc(32 + (i % 2) * 64, 32 + Math.floor(i / 2) * 64, 22, 0, Math.PI * 2);
      g.stroke();
    }
    g.fillStyle = '#1a3a6a';
    for (let i = 0; i < 4; i++) {
      g.beginPath();
      g.arc(64 * (i % 2), 64 * Math.floor(i / 2), 10, 0, Math.PI * 2);
      g.fill();
    }
    return toTexture(c, W / 1.6, D / 1.6);
  }

  /**
   * A flat roof (world/upstairs.ts): felt underfoot, a brick parapet along the front with its coping, and the
   * town round you lower down: blocks standing up from the streets far below, lit windows after dark. Plain
   * colours for the far blocks (library textures that far off shimmer on phones).
   */
  private rooftopGround(front: number): void {
    const X0 = this.X0;
    const X1 = this.X1;
    const W = X1 - X0;
    const deck = this.ground(X0, X1, this.back, front + 0.7, surface('Road012A', { tint: '#7a7a7e', rough: 0.95 }));
    fitUVs(deck);
    const brick = surface('Bricks041');
    const coping = surface('Concrete042A', { tint: '#b8b4ac' });
    const wall = this.box(W, 0.6, 0.3, (X0 + X1) / 2, 0.3, front + 0.85, brick);
    fitUVs(wall);
    this.box(W, 0.08, 0.42, (X0 + X1) / 2, 0.64, front + 0.85, coping, false);
    // The streets a long way down.
    this.ground(X0 - 120, X1 + 120, front + 1.2, front + 140, this.mat('#0c0e12', 1), -26);
    this.ground(X0 - 120, X1 + 120, this.back - 160, this.back - 6, this.mat('#0c0e12', 1), -26);
    // The town: rows of blocks behind and off to the sides, their roofs mostly below this one.
    const tones = ['#2a2d36', '#30333c', '#26292f', '#353840', '#2c2a2e'];
    for (const [z0, rise, step] of [[-14, 0, 9], [-34, 6, 12], [-62, 14, 16]] as const) {
      let x = X0 - 90;
      while (x < X1 + 90) {
        const w = step * (0.6 + this.rnd() * 0.7);
        const top = -10 + rise + this.rnd() * (12 + rise);
        const h = top + 26;
        const tex = windowGridTexture(Math.max(2, Math.round(w / 1.6)), Math.max(3, Math.round(h / 2.4)), '#ffcf7a', '#14161c', '#1b1d24', 0.22);
        const m = new THREE.MeshStandardMaterial({ color: tones[Math.floor(this.rnd() * tones.length)], emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.5, roughness: 1 });
        const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, 8 + this.rnd() * 6), m);
        b.position.set(x + w / 2, top - h / 2, this.back + z0 - this.rnd() * 6);
        this.group.add(b);
        x += w + 1.5 + this.rnd() * 4;
      }
    }
  }

  /** The back of a flat roof: the stair core you came up by, plant, a tank, aerials, and the parapet. */
  private roofFacade(f: FacadeDef): void {
    const z = this.back;
    const brick = surface('Bricks041');
    const coping = surface('Concrete042A', { tint: '#b8b4ac' });
    const steel = surface('Metal034', { tint: '#8a8e94' });
    const W = f.x1 - f.x0;
    // The parapet along the back, with a gap where the stair core stands.
    const core0 = f.x0;
    const core1 = f.x0 + 5.2;
    const run = this.box(f.x1 - core1, 1.0, 0.3, (core1 + f.x1) / 2, 0.5, z - 0.15, brick);
    fitUVs(run);
    this.box(f.x1 - core1, 0.08, 0.42, (core1 + f.x1) / 2, 1.04, z - 0.15, coping, false);
    // The stair core: a brick box with a flat lid, its doorway on the roof.
    const core = this.box(core1 - core0, 3.0, 3.0, (core0 + core1) / 2, 1.5, z - 1.5, brick);
    fitUVs(core);
    this.box(core1 - core0 + 0.3, 0.14, 3.3, (core0 + core1) / 2, 3.07, z - 1.5, coping, false);
    if (f.label) {
      const t = signTexture(f.label, '#f2efe8', '#1d2a44', { w: 512, h: 64 });
      this.box(3.2, 0.42, 0.04, (core0 + core1) / 2 + 0.5, 2.62, z + 0.03, new THREE.MeshStandardMaterial({ map: t, roughness: 0.6 }), false);
    }
    // A lift motor room and the water tank on its stand, behind the parapet.
    const motor = this.box(4.2, 2.2, 2.6, f.x0 + W * 0.55, 1.1, z - 1.9, brick);
    fitUVs(motor);
    this.box(4.4, 0.12, 2.8, f.x0 + W * 0.55, 2.26, z - 1.9, coping, false);
    for (const dx of [-0.8, 0.8]) for (const dz of [-0.6, 0.6]) this.box(0.1, 1.2, 0.1, f.x0 + W * 0.8 + dx, 0.6, z - 1.6 + dz, steel, false);
    this.cyl(1.0, 1.0, 1.6, f.x0 + W * 0.8, 2.0, z - 1.6, steel, 20);
    // Aerials and a dish.
    for (const x of [f.x0 + W * 0.3, f.x0 + W * 0.68]) {
      this.cyl(0.03, 0.03, 2.6, x, 2.3, z - 0.5, steel, 6);
      this.box(1.2, 0.03, 0.03, x, 3.3, z - 0.5, steel, false);
      this.box(0.8, 0.03, 0.03, x, 2.9, z - 0.5, steel, false);
    }
    this.cyl(0.03, 0.03, 1.5, f.x0 + W * 0.92, 0.75, z - 0.5, steel, 6);
    const dish = this.cyl(0.3, 0.04, 0.12, f.x0 + W * 0.92, 1.55, z - 0.42, this.mat('#9a9ca2', 0.5, 0.3), 18);
    dish.rotation.x = Math.PI / 2.6;
  }

  /** Car park decks, the mall and the old tunnels: floor, ceiling, columns along the front. */
  private roofedGround(front: number): void {
    const theme = this.level.theme;
    const X0 = this.X0;
    const X1 = this.X1;
    const W = X1 - X0;
    const depth = front - this.back;
    const mall = theme === 'mall';
    const floor = mall
      ? new THREE.MeshStandardMaterial({ map: tileTexture('#b8b4ac', '#8a867e', W / 1.2, depth / 1.2, 64), roughness: 0.22, metalness: 0.1 })
      : theme === 'car_park'
        ? new THREE.MeshStandardMaterial({ map: markingsTexture('#4a4a4c', '#e8e8e0', W / 5), roughness: 0.9 })
        : new THREE.MeshStandardMaterial({ map: concreteTexture('#4a4844', W / 4, depth / 4), roughness: 1 });
    this.ground(X0, X1, this.back, front + 3, floor);
    const ceilH = mall ? 4.2 : theme === 'car_park' ? 2.9 : 3.4;
    const ceiling = new THREE.Mesh(new THREE.PlaneGeometry(W, depth + 4), new THREE.MeshStandardMaterial({ map: concreteTexture(mall ? '#c8c4bc' : '#4a4a48', W / 4, 1), roughness: 1, side: THREE.DoubleSide }));
    ceiling.rotation.x = Math.PI / 2;
    ceiling.position.set((X0 + X1) / 2, ceilH, (this.back + front) / 2);
    this.group.add(ceiling);
    // Ceiling beams or light strips.
    for (let x = X0 + 3; x < X1; x += mall ? 5 : 7) {
      if (mall) this.box(2.4, 0.05, 0.5, x, ceilH - 0.03, this.back + 1.4, this.mat('#ffffff', 0.4, 0, { emissive: 0xfff8e8, emissiveIntensity: 1.1 }), false);
      else this.box(0.5, 0.45, depth + 3, x, ceilH - 0.22, (this.back + front) / 2, new THREE.MeshStandardMaterial({ map: concreteTexture('#5a5856', 1, 2), roughness: 1 }), false);
    }
    // Columns along the open front so it reads as a structure.
    for (let x = X0 + 2; x < X1; x += mall ? 10 : 8) {
      const col = mall ? this.mat('#e8e4dc', 0.3) : new THREE.MeshStandardMaterial({ map: concreteTexture('#7a7874', 1, 2), roughness: 0.95 });
      this.box(0.5, ceilH, 0.5, x, ceilH / 2, front + 1.6, col, true);
      if (theme === 'car_park') this.box(0.52, 0.5, 0.52, x, 0.6, front + 1.6, this.mat('#d8b018', 0.6), false);
    }
    if (theme === 'car_park') {
      // Open side onto the night: a low parapet.
      this.box(W, 1.0, 0.25, (X0 + X1) / 2, 0.5, front + 2.6, new THREE.MeshStandardMaterial({ map: concreteTexture('#6a6864', W / 3, 1) }), true);
    }
  }

  private updateWeather(time: number): void {
    if (this.water) (this.water.material as THREE.MeshStandardMaterial).emissiveIntensity = 0.35 + Math.sin(time * 0.8) * 0.08;
  }


  private buildSkyline(): void {
    const theme = this.level.theme;
    const z = this.back - 14;
    const W = this.X1 - this.X0 + 40;
    let x = this.X0 - 20;
    while (x < this.X0 - 20 + W) {
      const w = 6 + this.rnd() * 10;
      const city = themeProfile(theme).skyline === 'city';
      const h = (city ? 18 : 10) + this.rnd() * (city ? 24 : 12);
      const tex = windowGridTexture(Math.max(2, Math.round(w / 1.5)), Math.max(3, Math.round(h / 2)), '#ffcf7a', '#14161c', '#1b1d24', 0.25);
      const m = new THREE.MeshStandardMaterial({ color: 0x1c1f27, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.55, roughness: 1 });
      const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, 6), m);
      b.position.set(x + w / 2, h / 2, z - this.rnd() * 10);
      this.group.add(b);
      x += w + this.rnd() * 3;
    }
  }

  // ---- facades -------------------------------------------------------------------

  private buildFacade(f: FacadeDef): void {
    if (f.x1 - f.x0 < 0.05) return;
    this.building = f.kind;
    try {
      this.buildFacadeKind(f);
    } finally {
      this.building = '';
    }
  }

  private buildFacadeKind(f: FacadeDef): void {
    switch (f.kind) {
      case 'terrace':
        return this.terrace(f, f.label === 'back');
      case 'house_front':
        return this.houseFront(f);
      case 'showroom':
        return this.showroom(f);
      case 'casino':
        return this.casinoFront(f);
      case 'basement':
        return this.basementWalls(f);
      case 'gym_front':
        return this.gymFront(f);
      case 'shop':
        return this.shop(f);
      case 'pub':
        return this.pub(f);
      case 'tower':
        return this.tower(f);
      case 'garages':
        return this.garages(f);
      case 'warehouse':
        return this.warehouse(f);
      case 'fence':
        return this.fence(f);
      case 'hoarding':
        return this.hoarding(f);
      case 'subway':
        return this.subwayWall(f);
      case 'office':
        return this.office(f);
      case 'club':
        return this.club(f);
      case 'room':
        return this.room(f);
      case 'semi':
        return this.semi(f);
      case 'precinct':
        return this.precinct(f);
      case 'mall':
        return this.mallFront(f);
      case 'stand':
        return this.stand(f);
      case 'leisure':
        return this.leisure(f);
      case 'dock':
        return this.dock(f);
      case 'containers':
        return this.containerStack(f);
      case 'market':
        return this.marketHall(f);
      case 'car_park':
        return this.carParkWall(f);
      case 'roof':
        return this.roofFacade(f);
      case 'ruin':
        return this.ruin(f);
      case 'platform':
        return this.platform(f);
      case 'metro':
        return this.metroStation();
      case 'fortress':
        return this.fortress(f);
      case 'interior':
        return this.interior(f);
      case 'mansion':
        return this.mansion(f);
      default:
        // Never leave a hole: plain brick for anything without a builder yet.
        return this.brickWall(f.x0, f.x1, 6);
    }
  }

  /** 1930s semis: pebbledash, bay windows, hipped roofs, little front walls. */
  private semi(f: FacadeDef): void {
    const H = 6.6;
    const dash = new THREE.MeshStandardMaterial({ map: plasterTexture('#c8c0b0', (f.x1 - f.x0) / 3, 2), roughness: 1 });
    this.panel(f.x1 - f.x0, H, (f.x0 + f.x1) / 2, H / 2, dash, 0);
    const doorCols = ['#ffffff', '#1d3a2a', '#7a1414', '#1d2a5a', '#3a3a3a'];
    for (let x = f.x0 + 0.5; x + 7.5 <= f.x1 + 0.01; x += 8) {
      for (const [dx, door] of [[1.6, 3.4], [6.4, 4.6]] as const) {
        // Brick bay, two storeys, with white uPVC frames.
        this.box(2.2, 4.8, 0.5, x + dx, 2.4, this.back + 0.25, new THREE.MeshStandardMaterial({ map: brickTexture(0.6, 1.2), color: 0xd8b8a0 }));
        this.box(1.9, 1.3, 0.05, x + dx, 1.6, this.back + 0.52, this.windowMat(this.rnd() < 0.5 ? 0.5 : 0), false);
        this.box(1.9, 1.2, 0.05, x + dx, 4.0, this.back + 0.52, this.windowMat(this.rnd() < 0.35 ? 0.4 : 0), false);
        for (const y of [1.6, 4.0]) this.box(2.0, 0.07, 0.07, x + dx, y, this.back + 0.55, this.mat('#f4f4f0', 0.4), false);
        const col = doorCols[Math.floor(this.rnd() * doorCols.length)];
        if (!this.door('house', x + door, 1.1, 2.15)) this.box(1.0, 2.1, 0.08, x + door, 1.05, this.back + 0.04, this.mat(col, 0.4));
        this.box(1.3, 0.1, 0.6, x + door, 2.3, this.back + 0.3, this.mat('#e8e4d8', 0.7), false);
      }
      // Hipped roof and chimney.
      const roof = this.box(8, 0.2, 3.2, x + 4, H + 0.6, this.back - 1.2, this.mat('#4a2e26', 0.8));
      roof.rotation.x = -0.45;
      this.box(0.8, 1.4, 0.6, x + 4, H + 1.2, this.back - 0.6, new THREE.MeshStandardMaterial({ map: brickTexture(0.3, 0.4) }));
      // Satellite dish.
      if (this.rnd() < 0.6) {
        const dish = this.cyl(0.32, 0.05, 0.12, x + 1.6, 5.6, this.back + 0.55, this.mat('#d8d8d4', 0.4, 0.3), 16);
        dish.rotation.x = Math.PI / 2.6;
      }
    }
    // Low garden wall in front.
    this.box(f.x1 - f.x0, 0.55, 0.22, (f.x0 + f.x1) / 2, 0.27, this.back + 0.95, new THREE.MeshStandardMaterial({ map: brickTexture((f.x1 - f.x0) / 4, 0.2) }), true);
  }

  /** 1960s shopping parade: concrete canopy over shopfronts, flats above. */
  private precinct(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 8;
    this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: concreteTexture('#6e6a62', w / 3, 2), roughness: 1 }), 0);
    const tex = windowGridTexture(Math.max(2, Math.round(w / 2)), 2, '#ffd08a', '#1a1d24', '#7a766c', 0.3);
    this.panel(w - 0.6, 3, cx, 6, new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.25 }), 0.03);
    const lit = f.label !== 'TO LET';
    const colour = f.colour ?? '#2a5a8a';
    this.box(w - 0.4, 2.6, 0.06, cx, 1.3, this.back + 0.08, this.mat('#0e1216', 0.05, 0.7, { emissive: 0xffe8c8, emissiveIntensity: lit ? 0.26 : 0.02 }), false);
    if (!lit || this.rnd() < 0.3) {
      const h = lit ? 1 : 2.6;
      if (!this.rollerShutter(cx, 2.6 - h, w - 0.4, h, this.back + 0.08)) this.box(w - 0.4, h, 0.05, cx, lit ? 2.1 : 1.3, this.back + 0.12, new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.6, metalness: 0.5 }), false);
    }
    // Deep concrete canopy along the whole parade.
    this.box(w, 0.35, 1.8, cx, 3.25, this.back + 0.9, new THREE.MeshStandardMaterial({ map: concreteTexture('#7a766c', w / 4, 1), roughness: 1 }));
    if (f.label) {
      const t = signTexture(f.label, colour, '#ffffff');
      this.box(w - 0.6, 0.55, 0.08, cx, 3.25, this.back + 1.82, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: lit ? 0.45 : 0.05 }), false);
    }
    // Underside downlights.
    for (let x = f.x0 + 1.5; x < f.x1 - 1; x += 3) this.box(0.3, 0.03, 0.3, x, 3.06, this.back + 1.2, this.mat('#ffffff', 0.4, 0, { emissive: 0xfff4d8, emissiveIntensity: lit ? 1 : 0.1 }), false);
  }

  /** Inside the shopping centre: glass shopfronts with backlit fascias. */
  private mallFront(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const colour = f.colour ?? '#3a3a40';
    this.panel(w, 4.2, cx, 2.1, this.mat('#8e8a84', 0.5), 0);
    this.box(w - 0.6, 2.8, 0.05, cx, 1.4, this.back + 0.1, this.mat('#1a2026', 0.04, 0.8, { emissive: 0xfff4e4, emissiveIntensity: 0.3 }), false);
    for (let x = f.x0 + 0.3; x <= f.x1 - 0.2; x += 2.4) this.box(0.06, 2.8, 0.08, x, 1.4, this.back + 0.12, this.mat('#b8bcc4', 0.25, 0.9), false);
    // Displays behind the glass.
    for (let x = f.x0 + 1.4; x < f.x1 - 1; x += 2.4) {
      const h = 0.5 + this.rnd() * 0.9;
      this.box(1.4, h, 0.4, x, h / 2, this.back + 0.04, this.mat(['#e8e4dc', colour, '#202024'][Math.floor(this.rnd() * 3)], 0.5), false);
    }
    if (f.label) {
      const t = signTexture(f.label, colour, '#ffffff');
      this.box(Math.min(w - 1, 9), 0.7, 0.12, cx, 3.35, this.back + 0.14, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.9 }), false);
    }
  }

  /** The football ground: corrugated stand rising behind a turnstile wall. */
  private stand(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.box(w, 3.2, 0.3, cx, 1.6, this.back + 0.05, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 0.8), color: 0xc8a8a0 }));
    // Raked stand behind.
    for (let i = 0; i < 8; i++) this.box(w, 0.5, 1.2, cx, 3.5 + i * 0.55, this.back - 0.6 - i * 1.0, this.mat(i % 2 ? '#b3121b' : '#8a0e14', 0.8), false);
    const roof = this.box(w, 0.15, 10, cx, 8.8, this.back - 4, new THREE.MeshStandardMaterial({ map: corrugatedTexture('#c8ccd0', w / 3, 3), roughness: 0.5, metalness: 0.5 }), false);
    roof.rotation.x = 0.08;
    for (let x = f.x0 + 4; x < f.x1; x += 10) this.box(0.3, 9, 0.3, x, 4.5, this.back - 0.2, this.mat('#2a3a5a', 0.5, 0.6));
    // Turnstile doors.
    for (let x = f.x0 + 3; x < f.x1 - 2; x += 6) {
      this.box(1.0, 2.1, 0.05, x, 1.05, this.back + 0.22, this.mat('#2a3a5a', 0.4, 0.3), false);
      const t = signTexture(`TURNSTILES ${String.fromCharCode(65 + Math.floor((x - f.x0) / 6))}`, '#1a1a1a', '#ffd23d', { w: 512, h: 96 });
      this.box(1.4, 0.26, 0.04, x, 2.35, this.back + 0.22, new THREE.MeshStandardMaterial({ map: t }), false);
    }
    if (f.label) {
      const t = signTexture(f.label, '#b3121b', '#ffffff');
      this.box(Math.min(w - 2, 14), 1.0, 0.1, cx, 2.9, this.back + 0.25, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.3 }), false);
    }
    // Floodlight pylon.
    this.box(0.3, 18, 0.3, f.x1 - 3, 9, this.back - 6, this.mat('#4a4d52', 0.5, 0.6));
    this.box(3, 1.4, 0.4, f.x1 - 3, 18, this.back - 6, this.mat('#ffffff', 0.3, 0, { emissive: 0xffffff, emissiveIntensity: 1.6 }), false);
  }

  /** Council leisure centre: brown brick, blue panels, big glazed entrance. */
  private leisure(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.panel(w, 7, cx, 3.5, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 1.8), color: 0xa88a70 }), 0);
    this.box(w, 1.2, 0.1, cx, 6.4, this.back + 0.06, this.mat('#1f5a9a', 0.5), false);
    this.box(w * 0.4, 3, 0.06, cx, 1.5, this.back + 0.1, this.mat('#0c1418', 0.05, 0.8, { emissive: 0xc8e8ff, emissiveIntensity: 0.5 }), false);
    for (let x = cx - w * 0.2; x <= cx + w * 0.2; x += 1.6) this.box(0.06, 3, 0.08, x, 1.5, this.back + 0.12, this.mat('#1f5a9a', 0.4), false);
    // High strip windows into the pool hall.
    this.box(w - 2, 0.9, 0.05, cx, 4.6, this.back + 0.04, this.mat('#0c1418', 0.05, 0.6, { emissive: 0x5ac8e8, emissiveIntensity: 0.55 }), false);
    if (f.label) {
      const t = signTexture(f.label, '#1f5a9a', '#ffffff');
      this.box(Math.min(w - 2, 12), 0.7, 0.08, cx, 3.5, this.back + 0.12, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.4 }), false);
    }
  }

  /** Dockside warehouse: tall brick, loading doors on every floor, a hoist beam. */
  private dock(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 13;
    this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, H / 4), color: 0x9a6a5a }), 0);
    for (let x = f.x0 + 2; x < f.x1 - 1; x += 4) {
      for (let y = 4.5; y < H - 1; y += 3) this.windowAt(x, y, 1.0, 1.6, this.windowMat(this.rnd() < 0.15 ? 0.3 : 0));
    }
    // Loading bays stacked up the middle with a hoist.
    for (let y = 1.4; y < H - 1; y += 3) this.box(2.2, 2.4, 0.08, cx, y, this.back + 0.05, this.mat('#2a3a3a', 0.8), false);
    this.box(0.25, 0.25, 1.8, cx, H - 0.4, this.back + 0.9, this.mat('#2a2a2a', 0.5, 0.7));
    this.cyl(0.015, 0.015, 3, cx, H - 2, this.back + 1.7, this.mat('#1a1a1a', 0.5, 0.8), 6);
    if (f.label) {
      const t = signTexture(f.label, '#e8e4d8', '#1a1a1a', { serif: true });
      this.panel(Math.min(w - 2, 14), 0.9, cx, H - 0.9, new THREE.MeshStandardMaterial({ map: t, roughness: 0.9 }), 0.04);
    }
  }

  /** Shipping containers stacked two and three high. */
  private containerStack(f: FacadeDef): void {
    const cols = ['#b3121b', '#1f5a9a', '#2a6a3a', '#c97a1a', '#5a5e64', '#d8d4cc'];
    for (let x = f.x0; x + 6 <= f.x1 + 0.5; x += 6.2) {
      const n = 2 + Math.floor(this.rnd() * 2);
      for (let i = 0; i < n; i++) {
        const c = cols[Math.floor(this.rnd() * cols.length)];
        const m = new THREE.MeshStandardMaterial({ map: corrugatedTexture(c, 6, 1), roughness: 0.6, metalness: 0.4 });
        this.box(6, 2.6, 2.4, x + 3, 1.3 + i * 2.6, this.back - 1.2 - (i % 2) * 0.1, m);
        this.box(0.08, 2.4, 0.06, x + 1.5, 1.3 + i * 2.6, this.back + 0.01, this.mat('#2a2a2a', 0.6, 0.6), false);
      }
    }
    // Gantry crane over the yard.
    const cx = (f.x0 + f.x1) / 2;
    this.box(0.6, 20, 0.6, f.x0 + 1, 10, this.back - 8, this.mat('#c9a227', 0.6, 0.4));
    this.box(0.6, 20, 0.6, f.x1 - 1, 10, this.back - 8, this.mat('#c9a227', 0.6, 0.4));
    this.box(f.x1 - f.x0, 1, 1, cx, 20, this.back - 8, this.mat('#c9a227', 0.6, 0.4));
  }

  /** Victorian market hall: cast iron and glass. */
  private marketHall(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.panel(w, 9, cx, 4.5, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 2.2), color: 0xd8a890 }), 0);
    for (let x = f.x0 + 3; x < f.x1 - 2; x += 6) {
      // Arched openings with iron gates half open.
      this.box(3.8, 4.2, 0.06, x, 2.1, this.back + 0.04, this.mat('#1a1410', 0.9, 0, { emissive: 0xffb050, emissiveIntensity: 0.12 }), false);
      const arch = new THREE.Mesh(new THREE.CircleGeometry(1.9, 20, 0, Math.PI), this.mat('#1a1410', 0.9, 0, { emissive: 0xffb050, emissiveIntensity: 0.12 }));
      arch.position.set(x, 4.2, this.back + 0.05);
      this.group.add(arch);
      for (let k = -1.7; k <= -0.2; k += 0.15) this.box(0.025, 4, 0.025, x + k, 2, this.back + 0.1, this.mat('#1d3a2a', 0.5, 0.6), false);
      this.windowAt(x, 7.2, 2.4, 1.2, this.windowMat(0.2));
    }
    if (f.label) {
      const t = signTexture(f.label, '#1d3a2a', '#d9b65a', { serif: true });
      this.panel(Math.min(w - 4, 16), 1.0, cx, 8.4, new THREE.MeshStandardMaterial({ map: t }), 0.04);
    }
    // Clock.
    const clock = new THREE.Mesh(new THREE.CircleGeometry(0.6, 24), this.mat('#f0ece0', 0.5, 0, { emissive: 0xfff0d0, emissiveIntensity: 0.4 }));
    clock.position.set(cx, 10.2, this.back + 0.05);
    this.group.add(clock);
    this.box(2, 2, 0.3, cx, 10.2, this.back - 0.1, new THREE.MeshStandardMaterial({ map: brickTexture(0.5, 0.5), color: 0xd8a890 }));
  }

  /** Back wall of a car park deck: painted concrete, bay numbers, pipes. */
  private carParkWall(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.panel(w, 3, cx, 1.5, new THREE.MeshStandardMaterial({ map: concreteTexture('#7a7874', w / 3, 1), roughness: 1 }), 0);
    this.box(w, 0.9, 0.03, cx, 0.45, this.back + 0.02, this.mat('#d8b018', 0.7), false);
    for (let x = f.x0 + 1.25; x < f.x1; x += 2.5) {
      const t = signTexture(`${Math.floor((x - f.x0) / 2.5) + 1}`, '#d8b018', '#1a1a1a', { w: 128, h: 128 });
      this.panel(0.4, 0.4, x, 1.6, new THREE.MeshStandardMaterial({ map: t }), 0.04);
    }
    this.cyl(0.08, 0.08, w, cx, 2.6, this.back + 0.2, this.mat('#9a4a1a', 0.6, 0.4), 8).rotation.z = Math.PI / 2;
    if (f.label) {
      const t = signTexture(f.label, '#1a3a6a', '#ffffff');
      for (let x = f.x0 + 8; x < f.x1; x += 24) this.panel(2.4, 0.6, x, 2.2, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.3 }), 0.05);
    }
  }

  /** Derelict mill: broken windows, missing roof, buddleia growing out the brick. */
  private ruin(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 11;
    this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, H / 4), color: 0x8a6a5a }), 0);
    for (let x = f.x0 + 2; x < f.x1 - 1; x += 3.2) {
      for (let y = 2.2; y < H - 1; y += 3) {
        this.windowAt(x, y, 1.6, 2, this.mat('#050608', 1));
        // Shards left in the frames.
        if (this.rnd() < 0.6) this.box(0.6, 0.5, 0.02, x - 0.4, y + 0.6, this.back + 0.08, this.mat('#5a6a7a', 0.1, 0.4, { transparent: true, opacity: 0.6 }), false);
        if (this.rnd() < 0.3) this.box(1.8, 2.2, 0.05, x, y, this.back + 0.1, this.mat('#a88a5e', 0.95), false);
      }
    }
    // Jagged roofline and roof trusses open to the sky.
    for (let x = f.x0; x < f.x1; x += 1.2) this.box(1.2, 0.4 + this.rnd() * 1.4, 0.4, x + 0.6, H + 0.2, this.back - 0.2, new THREE.MeshStandardMaterial({ map: brickTexture(0.3, 0.3), color: 0x8a6a5a }), false);
    for (let x = f.x0 + 2; x < f.x1; x += 4) {
      const t = this.box(0.15, 0.15, 6, x, H + 0.8, this.back - 3, this.mat('#3a2a1a', 0.9), false);
      t.rotation.x = (this.rnd() - 0.5) * 0.3;
    }
    // Weeds.
    for (let i = 0; i < w / 4; i++) {
      const bush = new THREE.Mesh(new THREE.SphereGeometry(0.3 + this.rnd() * 0.3, 8, 6), this.mat(this.rnd() < 0.3 ? '#7a4a8a' : '#3a5a2a', 1));
      bush.position.set(f.x0 + this.rnd() * w, this.rnd() < 0.5 ? 0.2 : 2 + this.rnd() * 6, this.back + 0.2);
      this.group.add(bush);
    }
    if (f.label) {
      const t = signTexture(f.label, '#d8d0b8', '#3a2a1a', { serif: true });
      this.panel(Math.min(w - 2, 12), 0.9, cx, H - 0.6, new THREE.MeshStandardMaterial({ map: t, roughness: 1, color: 0x9a9080 }), 0.04);
    }
  }

  /** Disused underground platform: curved tiled tunnel, roundel, track bed in front. */
  /**
   * The single holding cell, fitted out (world/interiors.ts CELL): a barred front with a gate that's shut while
   * you're doing your time and slides open when it's done, a blue wipe-clean mattress on the bench, a steel toilet,
   * a frosted glass-block window high up, a caged light and a painted dado. Steel and paint from the library.
   */
  private cellGate: THREE.Group | null = null;
  private buildCell(): void {
    const { x, z, hw, hd } = CELL;
    const front = z + hd - 0.04;
    const steel = this.mat('#8d939b', 0.35, 0.6);
    const paint = this.mat('#c9ccc4', 0.85);
    const dado = this.mat('#2f4a6b', 0.7);
    // Bars across the front, either side of the gate, and a top and bottom rail.
    const gateW = 0.95;
    for (let bx = x - hw + 0.08; bx < x + hw - 0.05; bx += 0.13) {
      if (Math.abs(bx - (x + hw - 0.25 - gateW / 2)) < gateW / 2) continue;
      this.box(0.035, 2.3, 0.035, bx, 1.15, front, steel, false);
    }
    this.box(hw * 2, 0.08, 0.08, x, 2.3, front, steel, false);
    this.box(hw * 2, 0.06, 0.06, x, 0.05, front, steel, false);
    this.box(hw * 2, 0.06, 0.06, x, 1.05, front, steel, false);
    // The gate: its own group, so it can slide along behind the bars.
    const gate = new THREE.Group();
    const gx = x + hw - 0.25 - gateW / 2;
    for (let i = 0; i < 7; i++) this.box(0.035, 2.2, 0.035, -gateW / 2 + 0.07 + i * 0.135, 1.12, 0, steel, false, gate);
    this.box(gateW, 0.06, 0.06, 0, 2.2, 0, steel, false, gate);
    this.box(gateW, 0.06, 0.06, 0, 1.05, 0, steel, false, gate);
    this.box(gateW, 0.06, 0.06, 0, 0.08, 0, steel, false, gate);
    this.box(0.16, 0.26, 0.08, gateW / 2 - 0.12, 1.05, 0.05, this.mat('#3b3f45', 0.4, 0.7), false, gate);
    gate.position.set(gx, 0, front - 0.06);
    gate.userData.shutX = gx;
    gate.userData.openX = gx - gateW + 0.05;
    this.group.add(gate);
    this.cellGate = gate;
    // Inside: the dado and paint on the walls, the mattress, the toilet, the window and the light.
    const back = z - hd + 0.08;
    this.box(hw * 2 - 0.3, 1.0, 0.02, x, 0.5, back, dado, false);
    this.box(hw * 2 - 0.3, 1.5, 0.02, x, 1.75, back, paint, false);
    this.box(1.8, 0.08, 0.62, x - hw + 1.15, 0.5, back + 0.36, this.mat('#2453a8', 0.55), false);
    this.box(1.8, 0.42, 0.62, x - hw + 1.15, 0.23, back + 0.36, this.mat('#a7aaa4', 0.8), false);
    this.cyl(0.2, 0.17, 0.42, x + hw - 0.45, 0.21, back + 0.3, this.mat('#c4c9cf', 0.3, 0.7), 16);
    this.box(0.4, 0.05, 0.36, x + hw - 0.45, 0.44, back + 0.3, this.mat('#9aa0a7', 0.3, 0.7), false);
    this.box(0.7, 0.3, 0.04, x - 0.2, 2.15, back + 0.01, this.mat('#dfe9ee', 0.2, 0, { emissive: 0xcfe2ee, emissiveIntensity: 0.4 }), false);
    for (let i = 0; i < 4; i++) this.box(0.02, 0.3, 0.05, x - 0.53 + i * 0.22, 2.15, back + 0.03, this.mat('#8a9096', 0.5), false);
    this.box(0.5, 0.06, 0.18, x, 2.45, z, this.mat('#ffffff', 0.4, 0, { emissive: 0xf4f6ff, emissiveIntensity: 0.9 }), false);
    const lamp = new THREE.PointLight(0xe9efff, 2.2, 4.5, 1.6);
    lamp.position.set(x, 2.3, z);
    this.group.add(lamp);
  }

  /** A Brack Metro station: the whole room is one build (render/metroStation.ts). */
  private metro: MetroView | null = null;
  private metroStation(): void {
    const id = stationAt(this.level.id);
    // Once: the frontage is cut round the way out, so this is asked for once a piece. A second station built
    // beside the first had its own train, which nothing moved: the train that stood at the platform for ever.
    if (!id || this.metro) return;
    this.metro = buildMetroStation(id, this.back);
    this.group.add(this.metro.group);
  }

  private platform(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.panel(w, 3.4, cx, 1.7, new THREE.MeshStandardMaterial({ map: tileTexture('#a8a088', '#3a3830', w / 2, 2), roughness: 0.6, color: 0x9a9480 }), 0);
    this.box(w, 0.2, 0.04, cx, 1.0, this.back + 0.03, this.mat('#6a1414', 0.5), false);
    for (let x = f.x0 + 6; x < f.x1 - 3; x += 14) {
      // Roundel.
      const ring = new THREE.Mesh(new THREE.TorusGeometry(0.55, 0.12, 8, 32), this.mat('#8a1a1a', 0.5));
      ring.position.set(x, 2.1, this.back + 0.06);
      this.group.add(ring);
      const t = signTexture(f.label ?? 'KIRKGATE', '#1a2a6a', '#ffffff', { w: 512, h: 96 });
      this.panel(1.6, 0.3, x, 2.1, new THREE.MeshStandardMaterial({ map: t }), 0.1);
      this.box(2.4, 1.4, 0.05, x + 5, 1.9, this.back + 0.04, this.mat('#222', 0.5), false);
      this.panel(2.2, 1.2, x + 5, 1.9, new THREE.MeshStandardMaterial({ map: orSongPoster(posterTexture(this.rnd), spotKey(this.level.id, x, 4), 'wide', 0.6), roughness: 0.9, color: 0x8a8070 }), 0.08);
    }
  }

  /** The Boss's compound: high concrete wall, razor wire, cameras, a gate. */
  private fortress(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.panel(w, 4.5, cx, 2.25, new THREE.MeshStandardMaterial({ map: concreteTexture('#5a5854', w / 3, 1.5), roughness: 1 }), 0);
    for (let x = f.x0 + 0.5; x < f.x1; x += 3) this.box(0.35, 4.6, 0.3, x, 2.3, this.back + 0.1, this.mat('#4a4844', 1));
    // Razor wire coils.
    for (let x = f.x0 + 0.5; x < f.x1; x += 0.6) {
      const c = new THREE.Mesh(new THREE.TorusGeometry(0.28, 0.01, 4, 14), this.mat('#b8bcc4', 0.3, 0.9));
      c.position.set(x, 4.85, this.back + 0.05);
      c.rotation.y = Math.PI / 2.4;
      this.group.add(c);
    }
    for (let x = f.x0 + 5; x < f.x1; x += 12) {
      this.box(0.3, 0.2, 0.35, x, 4.2, this.back + 0.3, this.mat('#e8e8e4', 0.4));
      this.box(0.06, 0.06, 0.06, x, 4.2, this.back + 0.5, this.mat('#ff2020', 0.4, 0, { emissive: 0xff2020, emissiveIntensity: 1.5 }), false);
    }
    // Glass tower beyond the wall.
    const tex = windowGridTexture(Math.max(3, Math.round(w / 2)), 10, '#ffd8a8', '#0a0c10', '#14161c', 0.25);
    const tower = new THREE.Mesh(new THREE.PlaneGeometry(w * 0.8, 22), new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.5, roughness: 0.2, metalness: 0.6 }));
    tower.position.set(cx, 11, this.back - 8);
    this.group.add(tower);
    if (f.label) {
      const t = signTexture(f.label, '#0a0a0c', '#d9b65a', { serif: true });
      this.box(Math.min(w - 4, 10), 0.8, 0.08, cx, 3.2, this.back + 0.08, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.35 }), false);
    }
  }

  /** The back wall of a shop or pub interior. */
  private interior(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const theme = this.level.theme;
    const H = 3.2;
    // Dome cameras up by the ceiling: one in the corner of every shop, a row of them in the casino.
    if (theme === 'casino') for (let x = f.x0 + 3; x < f.x1 - 1; x += 6) this.secure('wall_dome', x, H - 0.25, 0.02, 1.4);
    else this.secure('wall_dome', f.x1 - 1.0, H - 0.25, 0.02, 1.4);
    const colour = f.colour ?? '#8c7a5e';
    if (theme === 'gym_store' || theme === 'boxing_gym' || theme === 'karate_dojo' || theme === 'wrestling_club') {
      this.gymInterior(f, theme);
    } else if (theme === 'grow_shop') {
      this.growShopInterior(f);
    } else if (theme === 'furniture_store' || theme === 'car_showroom' || theme === 'bike_shop' || theme === 'casino') {
      this.showroomInterior(f, theme);
    } else if (theme === 'pub') {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture('#6a2a1e', w / 3, 1), roughness: 0.9 }), 0);
      // Wood panelling to dado height, brass rail, framed pictures.
      this.box(w, 1.1, 0.04, cx, 0.55, this.back + 0.02, new THREE.MeshStandardMaterial({ map: woodFloorTexture(w / 2, 0.5), roughness: 0.5, color: 0x6a3a1a }), false);
      this.box(w, 0.05, 0.06, cx, 1.12, this.back + 0.05, this.mat('#c9a227', 0.2, 0.9), false);
      for (let x = f.x0 + 2; x < f.x1 - 1; x += 3.4) {
        this.box(0.7, 0.55, 0.03, x, 2.0, this.back + 0.03, this.mat('#2a1a0a', 0.5), false);
        this.panel(0.58, 0.43, x, 2.0, new THREE.MeshStandardMaterial({ map: posterTexture(this.rnd), color: 0xa89878, roughness: 0.9 }), 0.05);
      }
      // Optics and bottles behind the bar.
      for (const st of this.level.stations ?? []) {
        if (st.id !== 'bar') continue;
        this.box(3.6, 0.04, 0.25, st.x, 1.6, this.back + 0.12, this.mat('#3a2010', 0.5), false);
        this.box(3.6, 0.04, 0.25, st.x, 2.1, this.back + 0.12, this.mat('#3a2010', 0.5), false);
        for (let i = 0; i < 16; i++) {
          const b = this.cyl(0.035, 0.035, 0.28, st.x - 1.7 + (i % 8) * 0.48, i < 8 ? 1.76 : 2.26, this.back + 0.14, this.mat(['#2f6b3a', '#8a5a1a', '#d8d4c8', '#5a1a1a'][i % 4], 0.1, 0.1, { emissive: 0xffa040, emissiveIntensity: 0.15 }), 8);
          b.castShadow = false;
        }
        this.panel(3.8, 0.9, st.x, 1.85, this.mat('#a8b8c8', 0.05, 0.3, { emissive: 0x4a3020, emissiveIntensity: 0.3 }), 0.01);
      }
    } else if (theme === 'pawn') {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture(colour, w / 3, 1), roughness: 0.95 }), 0);
      // Barred window and a wall of guitars, tools and tellies for sale.
      const wx = f.x1 - 2.2;
      this.box(1.8, 1.2, 0.04, wx, 1.9, this.back + 0.02, this.mat('#0b1020', 0.1, 0.4, { emissive: 0x2a3a6a, emissiveIntensity: 0.5 }), false);
      for (let k = -0.8; k <= 0.8; k += 0.2) this.box(0.025, 1.2, 0.025, wx + k, 1.9, this.back + 0.06, this.mat('#1a1a1a', 0.5, 0.8), false);
      for (let x = f.x0 + 1; x < f.x1 - 4; x += 1.1) {
        if (this.rnd() < 0.5) {
          const body = this.box(0.32, 0.42, 0.06, x, 2.25, this.back + 0.05, this.mat(['#a0401a', '#1a1a1a', '#e8d8b0'][Math.floor(this.rnd() * 3)], 0.3), false);
          body.rotation.z = 0.08;
          this.box(0.05, 0.5, 0.03, x, 2.7, this.back + 0.05, this.mat('#3a2010', 0.5), false);
        } else {
          this.box(0.5, 0.35, 0.3, x, 2.55, this.back + 0.15, this.mat('#2a2a2a', 0.5), false);
        }
      }
      if (f.label) {
        const t = signTexture(f.label, '#1a1a1a', '#ffd23d', { w: 1024, h: 128 });
        this.panel(Math.min(w - 2, 7), 0.45, cx, 2.85, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.6 }), 0.05);
      }
    } else {
      // Clothes shop: bright white walls, slatwall, a big backlit logo.
      this.panel(w, H, cx, H / 2, this.mat(colour, 0.7), 0);
      for (let y = 0.4; y < 2.6; y += 0.2) this.box(w, 0.02, 0.02, cx, y, this.back + 0.02, this.mat('#c8c4bc', 0.5), false);
      for (let x = f.x0 + 1.5; x < f.x1 - 1; x += 2.5) {
        // Folded tees and hats on the slatwall.
        for (let k = 0; k < 3; k++) this.box(0.4, 0.08, 0.25, x - 0.5 + k * 0.5, 1.5 + (k % 2) * 0.6, this.back + 0.14, this.mat(['#1a1a1a', '#e8e4dc', '#7a1414', '#1f2a44', '#3a5a3a'][Math.floor(this.rnd() * 5)], 0.9), false);
      }
      if (f.label) {
        const t = signTexture(f.label, '#101012', '#ffffff', { w: 512, h: 128 });
        this.panel(3.2, 0.8, cx, 2.6, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.8 }), 0.05);
      }
    }
    this.box(w, 0.12, 0.04, cx, 0.06, this.back + 0.03, this.mat('#2a2420', 0.6), false);
    this.box(w, 0.25, 0.6, cx, H + 0.12, this.back + 0.3, this.mat('#c8c4bc', 0.9), false);
  }

  /**
   * Number 14: your own house. Red brick, tiled roof with gutters and a
   * downpipe, chimney, sills, a proper front door with handle and letterbox,
   * porch light, a low garden wall, the drive and the front path.
   */
  private houseFront(f: FacadeDef): void {
    const H = 6.4;
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    // Real extent only: the end-caps carry plain terrace on past the edges.
    if (!f.label) return this.terrace(f, false);
    this.brickWall(f.x0, f.x1, H, 0xffe8dc);
    // Soldier course over the ground floor and a string course.
    this.box(w, 0.1, 0.06, cx, 2.75, this.back + 0.03, this.mat('#7a3a2a', 0.9), false);
    const door = this.level.exits.find((e) => e.kind === 'door' && e.to === 'home');
    const dx = door ? door.x : cx;
    // Front door: panelled, with glass, handle, letterbox and number.
    const frame = this.mat('#f0eee6', 0.5);
    if (!this.door('house', dx, 1.25, 2.35, 0.02, 0.12)) {
      this.box(1.3, 2.35, 0.08, dx, 1.17, this.back + 0.04, frame, false);
      this.box(1.05, 2.15, 0.08, dx, 1.08, this.back + 0.08, this.mat('#1d3a2a', 0.35, 0.1), false);
      for (const dy of [0.45, 1.05]) this.box(0.75, 0.42, 0.02, dx, dy, this.back + 0.13, this.mat('#173022', 0.4), false);
      this.box(0.75, 0.42, 0.02, dx, 1.7, this.back + 0.13, this.mat('#c8d8e8', 0.1, 0.3, { emissive: 0xffd8a0, emissiveIntensity: 0.35 }), false);
      this.box(0.28, 0.06, 0.03, dx, 1.3, this.back + 0.14, this.mat('#c9a227', 0.25, 0.9), false);
      this.cyl(0.035, 0.035, 0.08, dx + 0.38, 1.05, this.back + 0.16, this.mat('#c9a227', 0.25, 0.9), 10).rotation.x = Math.PI / 2;
      this.box(0.2, 0.12, 0.04, dx, 2.0, this.back + 0.14, this.mat('#c9a227', 0.25, 0.9), false);
    }
    const plate = new THREE.MeshStandardMaterial({ map: signTexture(f.label, '#e8e4d8', '#111', { w: 128, h: 128, serif: true }) });
    this.panel(0.26, 0.26, dx + 0.85, 1.8, plate, 0.05);
    // Step and porch canopy with a light.
    this.box(1.5, 0.12, 0.45, dx, 0.06, this.back + 0.24, this.mat('#9a968c', 0.9));
    this.box(1.7, 0.08, 0.7, dx, 2.5, this.back + 0.35, this.mat('#2a2d33', 0.6));
    this.box(0.12, 0.2, 0.1, dx - 0.85, 2.0, this.back + 0.06, this.mat('#111', 0.4, 0.5), false);
    this.box(0.08, 0.12, 0.08, dx - 0.85, 1.95, this.back + 0.12, this.mat('#fff4d8', 0.3, 0, { emissive: 0xffd8a0, emissiveIntensity: 1.2 }), false);
    // Bay window downstairs, two upstairs.
    const glass = this.windowMat(0.6);
    const bayX = dx + 2.7;
    this.windowAt(bayX, 1.55, 2.0, 1.4, glass);
    this.box(2.4, 0.12, 0.35, bayX, 2.36, this.back + 0.18, this.mat('#e8e4d8', 0.7), false);
    this.windowAt(dx, 4.5, 1.1, 1.2, this.windowMat(0));
    this.windowAt(bayX, 4.5, 1.5, 1.2, this.windowMat(0.4));
    this.windowAt(dx - 3.2, 4.5, 1.5, 1.2, this.windowMat(0));
    // Garage door on the left of the drive.
    const gx = f.x0 + 2.4;
    // The approved up-and-over garage door, a house's own; the drawn shutter only if it can't be made.
    const up = approvedAt('estateGarageDoor');
    if (up) {
      const sz = prototype('estateGarageDoor').box.getSize(new THREE.Vector3());
      up.scale.set(3.6 / sz.x, 2.4 / sz.y, 1);
      up.position.set(gx, 0, this.back + 0.04);
      this.group.add(up);
    } else {
      const sh = new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.55, metalness: 0.45, color: 0xd8d8d0 });
      this.box(3.6, 2.4, 0.06, gx, 1.2, this.back + 0.04, sh, false);
      this.box(3.9, 0.12, 0.1, gx, 2.46, this.back + 0.06, frame, false);
    }
    // Tiled roof, gutter, downpipe, chimney.
    const roof = new THREE.MeshStandardMaterial({ map: tileTexture('#6a2a1e', '#3a160e', w / 0.35, 8, 32), roughness: 0.8 });
    const r = this.box(w + 0.3, 0.12, 2.8, cx, H + 0.75, this.back - 1.0, roof);
    r.rotation.x = 0.55;
    this.box(w + 0.35, 0.12, 0.14, cx, H + 0.05, this.back + 0.12, this.mat('#15161a', 0.5, 0.3), false);
    this.cyl(0.05, 0.05, H, f.x1 - 0.3, H / 2, this.back + 0.12, this.mat('#15161a', 0.5, 0.3), 8);
    this.box(0.18, 0.25, 0.25, f.x1 - 0.3, 0.12, this.back + 0.15, this.mat('#15161a', 0.5, 0.3), false);
    this.box(1.1, 1.4, 0.7, f.x0 + 1.2, H + 1.4, this.back - 0.4, new THREE.MeshStandardMaterial({ map: brickTexture(0.35, 0.4) }));
    for (const k of [0, 0.35]) this.cyl(0.09, 0.11, 0.4, f.x0 + 1.0 + k, H + 2.3, this.back - 0.4, this.mat('#7a4a2a'));
    // Satellite dish and an outside tap.
    const dish = this.cyl(0.32, 0.05, 0.12, bayX + 1.4, 3.6, this.back + 0.2, this.mat('#d8d8d0', 0.5, 0.3), 16);
    dish.rotation.x = Math.PI / 2 - 0.3;
    this.box(0.06, 0.12, 0.08, f.x1 - 0.8, 0.6, this.back + 0.06, this.mat('#c9a227', 0.3, 0.8), false);
    // Garden: low brick wall with copings in front of the bay, a gravel strip, the drive and the path.
    const front = this.level.bounds.minZ + 0.25;
    const wallX0 = dx + 0.8;
    const wallX1 = f.x1 - 0.2;
    if (wallX1 - wallX0 > 1) {
      // A narrow planted bed under the bay window, edged by a low wall.
      this.ground(wallX0, wallX1, this.back + 0.02, front, this.mat('#2a3a1e', 1), 0.004);
      for (let x = wallX0 + 0.4; x < wallX1 - 0.3; x += 0.55) {
        const b = new THREE.Mesh(new THREE.SphereGeometry(0.22, 10, 8), this.mat(this.rnd() < 0.3 ? '#4a6a2a' : '#2f5a26', 0.9));
        b.scale.set(1, 0.75, 0.8);
        b.position.set(x, 0.18, this.back + 0.3);
        b.castShadow = true;
        this.group.add(b);
      }
      this.box(wallX1 - wallX0, 0.45, 0.16, (wallX0 + wallX1) / 2, 0.22, front, new THREE.MeshStandardMaterial({ map: brickTexture((wallX1 - wallX0) / 2, 0.25) }));
      this.box(wallX1 - wallX0 + 0.05, 0.06, 0.22, (wallX0 + wallX1) / 2, 0.48, front, this.mat('#bdb8aa', 0.8), false);
    }
    // Block-paved drive from the garage to the kerb, and the path to the door.
    const drive = new THREE.MeshStandardMaterial({ map: tileTexture('#8a6a5a', '#5a4438', 14, 10, 32), roughness: 0.9 });
    this.ground(f.x0 + 0.1, dx - 0.75, this.back + 0.02, this.level.bounds.maxZ + 0.35, drive, 0.006);
    this.ground(dx - 0.6, dx + 0.6, this.back + 0.02, this.level.bounds.maxZ + 0.35, this.mat('#a8a49a', 0.85), 0.007);
    // Dropped kerb.
    this.box(dx - f.x0 - 0.8, 0.05, 0.25, (f.x0 + 0.1 + dx - 0.75) / 2, 0.03, this.level.bounds.maxZ + 0.52, this.mat('#9a9890', 0.9), false);
  }

  /** A shop with a big glass showroom front: furniture, cars, bikes. */
  private showroom(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const colour = f.colour ?? '#1f4fa8';
    if (!f.label) return this.warehouseOrShop(f);
    const trade = this.level.theme === 'ind_estate';
    const H = trade ? 7 : 7.5;
    if (trade) {
      // Portal-frame unit: cladding above, glazing below.
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: corrugatedTexture('#c8ccd0', w / 2, 2), roughness: 0.6, metalness: 0.3 }), 0);
    } else this.brickWall(f.x0, f.x1, H);
    if (!trade) for (let x = f.x0 + 1.5; x < f.x1 - 0.5; x += 3) this.windowAt(x, 5.4, 1.2, 1.3, this.windowMat(this.rnd() < 0.5 ? 0.45 : 0));
    // Glazing in bays with slim mullions, lit from inside.
    const gw = w - 1.0;
    const glass = this.mat('#101820', 0.05, 0.7, { emissive: 0xf4f0e8, emissiveIntensity: 0.55 });
    this.box(gw + 0.2, 3.2, 0.08, cx, 1.65, this.back + 0.04, this.mat('#1a1a1c', 0.4, 0.5));
    this.box(gw, 3.0, 0.06, cx, 1.6, this.back + 0.09, glass, false);
    for (let x = f.x0 + 0.5; x <= f.x1 - 0.5 + 0.01; x += gw / Math.max(2, Math.round(gw / 2.4))) this.box(0.08, 3.0, 0.1, x, 1.6, this.back + 0.11, this.mat('#1a1a1c', 0.3, 0.6), false);
    // What's in the window: silhouettes of the stock.
    const kind = /MOTORS|ARNOLD SHARK/.test(f.label) ? 'car' : /MOTO|HALFRAUDS/.test(f.label) ? 'bike' : /GREEN|B&THC/.test(f.label) ? 'grow' : 'furniture';
    const sil = this.mat('#1a1a1c', 0.6, 0, { transparent: true, opacity: 0.55 });
    for (let x = f.x0 + 2.2; x < f.x1 - 1.5; x += kind === 'car' ? 5 : 2.6) {
      if (kind === 'car') {
        this.box(3.6, 0.7, 0.02, x, 0.75, this.back + 0.12, sil, false);
        this.box(1.8, 0.5, 0.02, x - 0.2, 1.35, this.back + 0.12, sil, false);
      } else if (kind === 'grow') {
        this.box(1.2, 1.9, 0.02, x, 0.95, this.back + 0.12, sil, false);
        this.box(1.0, 0.05, 0.02, x, 1.6, this.back + 0.13, this.mat('#ffffff', 0.5, 0, { emissive: 0xd8a0ff, emissiveIntensity: 1.2 }), false);
      } else if (kind === 'bike') {
        for (const dx of [-0.6, 0.6]) {
          const wh = new THREE.Mesh(new THREE.TorusGeometry(0.33, 0.06, 6, 20), sil);
          wh.position.set(x + dx, 0.45, this.back + 0.12);
          this.group.add(wh);
        }
        this.box(1.0, 0.25, 0.02, x, 0.95, this.back + 0.12, sil, false);
      } else {
        this.box(1.6, 0.5, 0.02, x, 0.5, this.back + 0.12, sil, false);
        this.box(1.6, 0.4, 0.02, x, 0.95, this.back + 0.12, sil, false);
        this.box(0.06, 1.4, 0.02, x + 1.0, 0.8, this.back + 0.12, sil, false);
      }
    }
    // Fascia sign, lit.
    const t = signTexture(f.label, colour, '#ffffff', { w: 1024, h: 160 });
    const sign = new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.5 });
    this.box(Math.min(w - 0.6, 11), 0.9, 0.18, cx, 3.75, this.back + 0.16, sign, false);
    // Totem sign and flags on the trade estate.
    if (trade) {
      const tt = signTexture(kind === 'car' ? 'NEW · USED · FINANCE' : kind === 'grow' ? 'LIGHTING · AIR · TENTS' : 'MX · ENDURO · SERVICE', '#ffffff', colour, { w: 512, h: 128 });
      this.box(0.15, 4.2, 0.15, f.x1 - 1.2, 2.1, this.back + 0.4, this.mat('#2a2a2e', 0.4, 0.6));
      this.box(1.6, 0.8, 0.12, f.x1 - 1.2, 3.9, this.back + 0.4, new THREE.MeshStandardMaterial({ map: tt, emissive: 0xffffff, emissiveMap: tt, emissiveIntensity: 0.4 }), false);
      for (let i = 0; i < 3; i++) {
        const fx = f.x0 + 1.0 + i * 1.2;
        this.cyl(0.03, 0.03, 4.4, fx, 2.2, this.back + 0.35, this.mat('#d8d8d8', 0.3, 0.8), 6);
        this.box(0.6, 0.35, 0.01, fx + 0.32, 4.1, this.back + 0.35, this.mat(i % 2 ? colour : '#ffffff', 0.9), false);
      }
    }
    // Entrance canopy over the door.
    const door = this.level.exits.find((e) => e.kind === 'door' && e.x >= f.x0 && e.x <= f.x1);
    if (door) {
      this.box(2.4, 0.12, 1.0, door.x, 2.95, this.back + 0.5, this.mat(colour, 0.5));
      this.box(1.4, 2.4, 0.04, door.x, 1.2, this.back + 0.13, this.mat('#c8dce8', 0.05, 0.2, { emissive: 0xf8f4e8, emissiveIntensity: 0.7 }), false);
    }
  }

  private warehouseOrShop(f: FacadeDef): void {
    if (this.level.theme === 'ind_estate') return this.warehouse(f);
    return this.brickWall(f.x0, f.x1, 7.5);
  }

  /** The Grand Gamble: black and gold, neon, marquee bulbs, a red carpet and a doorman's rope. */
  private casinoFront(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    if (!f.label) return this.office(f);
    const H = 9;
    this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture('#141012', w / 3, 3), roughness: 0.4, metalness: 0.2 }), 0);
    const gold = this.mat('#c9a227', 0.25, 0.9, { emissive: 0x5a4010, emissiveIntensity: 0.4 });
    // Gold pilasters and cornice.
    for (let x = f.x0 + 0.3; x <= f.x1 - 0.3 + 0.01; x += (w - 0.6) / 4) this.box(0.35, H - 0.6, 0.2, x, (H - 0.6) / 2, this.back + 0.1, gold);
    this.box(w, 0.35, 0.4, cx, H - 0.2, this.back + 0.2, gold);
    // Smoked glass upstairs.
    for (let x = f.x0 + 1.6; x < f.x1 - 1; x += (w - 0.6) / 4) this.box(2.6, 2.4, 0.05, x + 0.4, 6.2, this.back + 0.04, this.mat('#1a0a12', 0.05, 0.8, { emissive: 0xff2a6a, emissiveIntensity: 0.12 }), false);
    // Neon name and a lion.
    const t = signTexture(f.label, '#000000', '#ffd23d', { neon: true, w: 1024, h: 192 });
    const neon = new THREE.Mesh(new THREE.PlaneGeometry(9, 1.6), new THREE.MeshBasicMaterial({ map: t, transparent: true }));
    neon.position.set(cx, 4.4, this.back + 0.22);
    this.group.add(neon);
    const t2 = signTexture('CASINO', '#000000', '#ff3a8a', { neon: true, w: 512, h: 128 });
    const neon2 = new THREE.Mesh(new THREE.PlaneGeometry(3.6, 0.9), new THREE.MeshBasicMaterial({ map: t2, transparent: true }));
    neon2.position.set(cx, 3.35, this.back + 0.22);
    this.group.add(neon2);
    // Marquee canopy with bulbs.
    const door = this.level.exits.find((e) => e.kind === 'door' && e.x >= f.x0 && e.x <= f.x1);
    const dx = door?.x ?? cx;
    this.box(6, 0.4, 1.4, dx, 2.85, this.back + 0.7, this.mat('#1a1012', 0.4, 0.3));
    const bulb = this.mat('#fff4d8', 0.3, 0, { emissive: 0xffe0a0, emissiveIntensity: 1.6 });
    for (let x = dx - 2.9; x <= dx + 2.9; x += 0.3) {
      const b = new THREE.Mesh(new THREE.SphereGeometry(0.04, 6, 4), bulb);
      b.position.set(x, 2.62, this.back + 1.42);
      this.group.add(b);
    }
    // Revolving-style doors, red carpet, brass posts and rope.
    this.box(2.2, 2.5, 0.06, dx, 1.25, this.back + 0.1, this.mat('#2a1a0a', 0.1, 0.5, { emissive: 0xffb050, emissiveIntensity: 0.5 }), false);
    this.box(0.08, 2.5, 0.1, dx, 1.25, this.back + 0.14, gold, false);
    this.ground(dx - 1.1, dx + 1.1, this.back + 0.05, this.level.bounds.minZ + 0.9, this.mat('#7a0a14', 1), 0.008);
    for (const side of [-1, 1]) {
      for (const k of [0.3, 1.1]) this.cyl(0.04, 0.06, 0.9, dx + side * 1.35, 0.45, this.level.bounds.minZ + k - 0.6, gold, 10);
      const rope = this.cyl(0.025, 0.025, 0.8, dx + side * 1.35, 0.78, this.level.bounds.minZ + 0.1, this.mat('#a01020', 0.8), 6);
      rope.rotation.x = Math.PI / 2;
    }
  }

  private basementFloor(W: number, D: number, flags: string[]): THREE.MeshStandardMaterial {
    if (flags.includes('epoxy_floor')) {
      const [c, g] = canvas(256, 64);
      g.fillStyle = '#6a6e74';
      g.fillRect(0, 0, 256, 64);
      g.fillStyle = 'rgba(255,255,255,0.06)';
      for (let i = 0; i < 200; i++) g.fillRect(Math.random() * 256, Math.random() * 64, 2, 2);
      g.fillStyle = '#e8c020';
      g.fillRect(0, 50, 256, 4);
      return new THREE.MeshStandardMaterial({ map: toTexture(c, W / 4, D / 3), roughness: 0.25, metalness: 0.1 });
    }
    const sealed = flags.some((f) => f !== 'tier0' && f.startsWith('tier'));
    const m = new THREE.MeshStandardMaterial({ map: concreteTexture(sealed ? '#7a7874' : '#5e5a54', W / 3, D / 3), roughness: sealed ? 0.6 : 0.98 });
    return m;
  }

  /**
   * The basement: brick and concrete walls, joists, pipes, cables and a fuse
   * board. Gets cleaner, brighter and more serious with each tier and improvement.
   */
  private basementWalls(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const flags = f.flags ?? [];
    const has = (k: string) => flags.includes(k);
    const tier = Number((flags.find((x) => x.startsWith('tier')) ?? 'tier0').slice(4));
    const H = 3.8;
    if (has('tiled_walls')) {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture('#e8e8e4', w / 3, 1), roughness: 0.8 }), 0);
      this.box(w, 1.6, 0.03, cx, 0.8, this.back + 0.02, new THREE.MeshStandardMaterial({ map: tileTexture('#f4f4f0', '#b8b8b0', w / 0.3, 1.6 / 0.15, 48), roughness: 0.25 }), false);
    } else if (has('white_walls')) {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, H / 4), color: 0xf4f2ec, roughness: 0.95 }), 0);
    } else {
      // Old brick, damp tide-mark, a concrete plinth.
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, H / 4), color: tier === 0 ? 0x8a7a6a : 0xb8a898, roughness: 1 }), 0);
      this.box(w, 0.5, 0.05, cx, 0.25, this.back + 0.03, new THREE.MeshStandardMaterial({ map: concreteTexture('#5a5650', w / 3, 0.3), roughness: 1 }), false);
      if (tier === 0) for (let x = f.x0 + 3; x < f.x1 - 1; x += 4.5) this.panel(1.8 + this.rnd(), 0.9, x, 0.9, this.mat('#2a2620', 1, 0, { transparent: true, opacity: 0.35 }), 0.04);
    }
    // Joists and a ceiling.
    const joist = this.mat(tier === 0 ? '#5a4632' : '#7a6448', 0.85);
    // Joists and ceiling run back from the wall over the first stretch of the room only, so the camera can see in.
    const ceilD = 3.6;
    for (let x = f.x0 + 1.9; x < f.x1; x += 0.9) this.box(0.1, 0.22, ceilD, x, H - 0.31, this.back + ceilD / 2 - 0.2, joist, false);
    this.box(w, 0.08, ceilD + 0.2, cx, H - 0.16, this.back + ceilD / 2 - 0.1, this.mat(tier === 0 ? '#3a3228' : '#d8d4c8', 0.95), false);
    // Pipes and a cable tray along the wall.
    const pipe = this.mat('#b87333', 0.35, 0.8);
    for (const [y, r] of [[3.0, 0.035], [2.88, 0.025]] as const) {
      const pp = this.cyl(r, r, w, cx, y, this.back + 0.12, pipe, 8);
      pp.rotation.z = Math.PI / 2;
      pp.castShadow = false;
    }
    this.box(w, 0.03, 0.15, cx, 2.72, this.back + 0.1, this.mat('#8a8e94', 0.5, 0.6), false);
    for (let x = f.x0 + 2.5; x < f.x1 - 0.5; x += 5) this.box(0.6, 0.02, 0.1, x, 2.75, this.back + 0.1, this.mat('#2a2a2a', 0.8), false);
    // Fuse board and meter by the terminal; a better board once rewired.
    const rewired = has('electrics') || has('three_phase');
    // The junction box (security set): battered and hanging open until you rewire, then a tidy closed board.
    if (!this.secure(rewired ? 'electric_box' : tier === 0 ? 'electric_box_broken' : 'electric_box_open', 4.4, 1.85, 0.03, 2.2)) {
      this.box(0.5, 0.65, 0.12, 4.4, 1.7, this.back + 0.06, this.mat(rewired ? '#f0eee8' : '#3a3428', 0.5), false);
      this.box(0.42, 0.2, 0.02, 4.4, 1.75, this.back + 0.13, this.mat(rewired ? '#2a2a2e' : '#1a1a1a', 0.4), false);
    }
    if (has('three_phase') && !this.secure('electric_box', 5.1, 1.85, 0.03, 2.2)) this.box(0.5, 0.4, 0.15, 4.4, 2.3, this.back + 0.08, this.mat('#e8c020', 0.5), false);
    // The steel door comes with an entry keypad and a motion sensor on the stairs.
    if (has('security_door')) {
      this.secure('keypad', 1.45, 2.75, 0.03, 1.6); // beside the door at the top of the stairs
      this.secure('motion_sensor', 2.1, 3.3, 0.03, 1.8);
    }
    // Ducting along the ceiling.
    if (has('ducting')) {
      const duct = this.mat('#c8c8c0', 0.35, 0.7);
      this.box(w - 2, 0.35, 0.35, cx + 1, 3.2, this.back + 0.6, duct, false);
      for (let x = f.x0 + 3; x < f.x1 - 1; x += 3) this.box(0.4, 0.04, 0.4, x, 3.0, this.back + 0.6, this.mat('#2a2a2a', 0.5), false);
    }
    // Lighting: a bare bulb, then battens, then LED panels.
    if (has('led_lighting')) {
      for (let x = f.x0 + 3; x < f.x1; x += 3) this.box(0.6, 0.03, 0.6, x, H - 0.42, this.back + 1.3, this.mat('#ffffff', 0.4, 0, { emissive: 0xf4f8ff, emissiveIntensity: 1.4 }), false);
    } else if (tier >= 1) {
      for (let x = f.x0 + 3; x < f.x1; x += 6) this.box(1.2, 0.05, 0.08, x, H - 0.45, this.back + 1.2, this.mat('#ffffff', 0.4, 0, { emissive: 0xfff4e0, emissiveIntensity: 1.2 }), false);
    } else {
      for (const x of [4, 10]) {
        this.cyl(0.005, 0.005, 0.5, x, H - 0.65, this.back + 1.3, this.mat('#111'), 4).castShadow = false;
        const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.06, 10, 8), this.mat('#fff4d8', 0.3, 0, { emissive: 0xffc070, emissiveIntensity: 1.6 }));
        bulb.position.set(x, H - 0.95, this.back + 1.3);
        this.group.add(bulb);
      }
    }
    // Office corner and branding at the top tier; a lounge if bought.
    if (tier >= 3) {
      const t = signTexture('TANNER ROAD SUPPLY CO.', '#101418', '#40ff90', { w: 1024, h: 128 });
      this.panel(5, 0.6, f.x1 - 5, 2.4, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.6 }), 0.05);
      this.box(0.06, 2.2, 0.06, 14, 1.1, this.back + 0.1, this.mat('#e8c020', 0.6), false);
    }
    if (has('lounge')) {
      const rug = new THREE.Mesh(new THREE.PlaneGeometry(1.6, 1.0), this.mat('#7a2a2a', 1));
      rug.rotation.x = -Math.PI / 2;
      rug.position.set(3.0, 0.012, -0.2);
      this.group.add(rug);
      const t = signTexture('OPEN', '#000000', '#ff3a8a', { neon: true, w: 256, h: 128 });
      const n = new THREE.Mesh(new THREE.PlaneGeometry(0.8, 0.4), new THREE.MeshBasicMaterial({ map: t, transparent: true }));
      n.position.set(3.0, 2.0, this.back + 0.05);
      this.group.add(n);
      this.box(0.25, 0.4, 0.25, 3.75, 0.98, this.back + 0.4, this.mat('#2a2a2e', 0.3, 0.6), false);
    }
  }

  /** Gym store and fighting gyms: their own wall, posters, branding. */
  private gymInterior(f: FacadeDef, theme: Theme): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 3.2;
    const wall = f.colour ?? '#3a3c40';
    if (theme === 'boxing_gym') {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, H / 4), color: 0xc8a898, roughness: 0.95 }), 0);
    } else this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture(wall, w / 3, 1), roughness: 0.85 }), 0);
    if (f.label) {
      const accent = theme === 'karate_dojo' ? '#7a1414' : theme === 'wrestling_club' ? '#e8c020' : theme === 'gym_store' ? '#9a1c1c' : '#f0eee8';
      const t = signTexture(f.label, theme === 'karate_dojo' ? '#f0eee8' : '#141416', accent, { w: 1024, h: 112 });
      this.panel(Math.min(w - 2, 10), 0.55, cx, 2.75, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.25 }), 0.05);
    }
    // Posters / scrolls / belts on the wall.
    const items = theme === 'boxing_gym' ? ['FIGHT NIGHT', 'ABA CHAMPS 1994', 'NO PAIN'] : theme === 'karate_dojo' ? ['空手', 'RESPECT', 'BELT GRADING'] : theme === 'wrestling_club' ? ['TAKEDOWN', 'CLUB RULES', 'GRAPPLE'] : ['NEW IN', 'HOME GYM SALE', 'TRAIN HARD'];
    items.forEach((text, i) => {
      const t = signTexture(text, i % 2 ? '#f0eee8' : '#1a1a1c', i % 2 ? '#7a1414' : '#e8c020', { w: 256, h: 192 });
      this.panel(0.9, 0.68, f.x0 + 2.2 + i * ((w - 4) / 2.6), 1.75, new THREE.MeshStandardMaterial({ map: t }), 0.04);
    });
    if (theme === 'gym_store') this.box(w, 1.0, 0.03, cx, 0.5, this.back + 0.02, this.mat('#1a1a1c', 0.5), false);
  }

  /** B&THC: bright white walls, green branding, product boards, a purple-lit demo corner. */
  private growShopInterior(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 3.2;
    this.panel(w, H, cx, H / 2, this.mat(f.colour ?? '#e8ece4', 0.7), 0);
    this.box(w, 0.35, 0.03, cx, 2.55, this.back + 0.02, this.mat('#2a8a3a', 0.5), false);
    if (f.label) {
      const t = signTexture(f.label, '#2a8a3a', '#ffffff', { w: 1024, h: 96 });
      this.panel(Math.min(w - 1, 11), 0.5, cx, 2.9, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.5 }), 0.05);
    }
    // Demo corner glow and info boards.
    this.box(5, 2.2, 0.02, 11.3, 1.2, this.back + 0.02, this.mat('#2a1a3a', 0.6, 0, { emissive: 0x3a1a5a, emissiveIntensity: 0.35 }), false);
    for (const [x, text] of [[3.0, 'ROOM KIT'], [5.6, 'LIGHT · AIR'], [14.9, 'SECURITY']] as const) {
      const t = signTexture(text, '#ffffff', '#2a8a3a', { w: 512, h: 128 });
      this.panel(1.6, 0.4, x, 2.25, new THREE.MeshStandardMaterial({ map: t }), 0.05);
    }
  }

  /** A fight gym in an old brick unit: painted sign, steel door, steamed-up windows with a bag in them. */
  private gymFront(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    if (!f.label) return this.brickWall(f.x0, f.x1, 6);
    this.brickWall(f.x0, f.x1, 6.2);
    const colour = f.colour ?? '#7a1414';
    const t = signTexture(f.label, colour, '#f0eee8', { w: 1024, h: 160, serif: true });
    this.box(Math.min(w - 1, 9), 0.9, 0.12, cx, 3.6, this.back + 0.1, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.35 }), false);
    const sil = this.mat('#1a1a1c', 0.6, 0, { transparent: true, opacity: 0.6 });
    for (const x of [f.x0 + 2.2, f.x1 - 2.2]) {
      this.box(2.6, 1.6, 0.05, x, 1.6, this.back + 0.04, this.mat('#a8b8c0', 0.3, 0.2, { emissive: 0xfff0d8, emissiveIntensity: 0.35 }), false);
      this.box(0.4, 1.0, 0.02, x - 0.5, 1.7, this.back + 0.07, sil, false);
      this.box(2.7, 0.08, 0.1, x, 0.78, this.back + 0.08, this.mat('#e8e4dc', 0.6), false);
    }
    const door = this.level.exits.find((e) => e.kind === 'door' && e.x >= f.x0 && e.x <= f.x1);
    if (door) {
      if (!this.door('service', door.x, 1.3, 2.3, 0.04)) this.box(1.3, 2.3, 0.06, door.x, 1.15, this.back + 0.06, this.mat('#2a2e34', 0.4, 0.7), false);
      this.box(1.6, 0.1, 0.5, door.x, 2.45, this.back + 0.25, this.mat(colour, 0.5), false);
      this.box(0.1, 0.18, 0.1, door.x + 0.75, 2.2, this.back + 0.08, this.mat('#fff4d8', 0.3, 0, { emissive: 0xffd8a0, emissiveIntensity: 1.2 }), false);
    }
  }

  /** Back walls of the furniture shop, car showroom, bike shop and casino. */
  private showroomInterior(f: FacadeDef, theme: Theme): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 3.2;
    const colour = f.colour ?? '#e8e4dc';
    const label = (text: string, bg: string, fg: string, width: number, y: number, glow = 0.8) => {
      const t = signTexture(text, bg, fg, { w: 1024, h: 128 });
      this.panel(width, width / 8, cx, y, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: glow }), 0.05);
    };
    if (theme === 'furniture_store') {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture(colour, w / 3, 1), roughness: 0.9 }), 0);
      // Timber slat feature wall behind the counter, pendant lights, price cards.
      for (let x = f.x1 - 5; x < f.x1 - 0.2; x += 0.18) this.box(0.1, H, 0.05, x, H / 2, this.back + 0.03, this.mat('#a87a4a', 0.6), false);
      for (let x = f.x0 + 2.5; x < f.x1 - 2; x += 3.5) {
        this.cyl(0.006, 0.006, 0.8, x, H - 0.4, this.back + 1.3, this.mat('#111'), 4);
        this.cyl(0.08, 0.25, 0.25, x, H - 0.9, this.back + 1.3, this.mat('#1a1a1c', 0.5, 0.3, { emissive: 0xffd8a0, emissiveIntensity: 0.25, side: THREE.DoubleSide }), 16);
        this.panel(0.5, 0.3, x + 1.2, 1.1, new THREE.MeshStandardMaterial({ map: signTexture(`£${[95, 180, 290, 420, 160][Math.floor(this.rnd() * 5)]}`, '#ffffff', '#c81010', { w: 256, h: 128 }) }), 0.04);
      }
      if (f.label) label(f.label, '#2a4a3a', '#f0eee8', 8, 2.75, 0.5);
    } else if (theme === 'car_showroom') {
      this.panel(w, H, cx, H / 2, this.mat(colour, 0.5), 0);
      // Brand wall: big blue stripe, backlit logo, finance boards.
      this.box(w, 0.5, 0.03, cx, 2.3, this.back + 0.02, this.mat('#1f4fa8', 0.4, 0, { emissive: 0x1f4fa8, emissiveIntensity: 0.4 }), false);
      for (let x = f.x0 + 3; x < f.x1 - 4; x += 5.2) {
        this.box(1.6, 1.0, 0.03, x + 2.6, 1.3, this.back + 0.03, this.mat('#111', 0.2), false);
        this.panel(1.5, 0.9, x + 2.6, 1.3, new THREE.MeshStandardMaterial({ map: signTexture(['0% FINANCE', 'PART EX', '12 MONTH MOT', 'DRIVE AWAY'][Math.floor(this.rnd() * 4)], '#0a1830', '#ffffff', { w: 256, h: 160 }), emissive: 0xffffff, emissiveIntensity: 0.15 }), 0.05);
      }
      if (f.label) label(f.label, '#1f4fa8', '#ffffff', 9, 2.82, 0.9);
      // Ceiling light rails.
      for (let x = f.x0 + 2; x < f.x1; x += 4) this.box(2.4, 0.04, 0.1, x, H - 0.05, this.back + 1.4, this.mat('#ffffff', 0.4, 0, { emissive: 0xf4f8ff, emissiveIntensity: 1.2 }), false);
    } else if (theme === 'bike_shop') {
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: corrugatedTexture('#2a2c30', w / 2, 1), roughness: 0.6, metalness: 0.4 }), 0);
      // Helmets and goggles on shelves, a pegboard of tools in the workshop end, MX banners.
      for (let x = f.x0 + 1.5; x < f.x1 - 7; x += 2.1) {
        this.box(1.6, 0.04, 0.3, x + 0.5, 2.0, this.back + 0.15, this.mat('#1a1a1c', 0.4, 0.5), false);
        for (let k = 0; k < 3; k++) {
          const hm = new THREE.Mesh(new THREE.SphereGeometry(0.14, 12, 10), this.mat(['#e86a10', '#1f4fa8', '#e8e4dc', '#c81010', '#3a9a3a'][Math.floor(this.rnd() * 5)], 0.25, 0.2));
          hm.scale.set(1, 0.9, 1.15);
          hm.position.set(x + k * 0.5, 2.16, this.back + 0.17);
          this.group.add(hm);
        }
      }
      this.box(4, 1.3, 0.03, f.x1 - 4.5, 1.7, this.back + 0.02, this.mat('#a8885a', 0.9), false);
      for (let i = 0; i < 10; i++) this.box(0.05, 0.25 + (i % 3) * 0.1, 0.03, f.x1 - 6.3 + i * 0.38, 1.75, this.back + 0.05, this.mat(i % 3 ? '#2a2a2e' : '#c81010', 0.4, 0.6), false);
      for (let i = 0; i < 3; i++) {
        const t = signTexture(['MOTOCROSS', 'ENDURO', 'RACE READY'][i], ['#e86a10', '#1a1a1a', '#1f4fa8'][i], '#ffffff', { w: 512, h: 128 });
        this.panel(2.2, 0.55, f.x0 + 3 + i * 4, 2.75, new THREE.MeshStandardMaterial({ map: t }), 0.04);
      }
      if (f.label) label(f.label, '#e86a10', '#111111', 7, 1.0, 0.4);
    } else {
      // Casino: deep red walls, gold trim, mirrored panels, chandeliers.
      this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: plasterTexture(colour, w / 3, 1), roughness: 0.7 }), 0);
      const gold = this.mat('#c9a227', 0.25, 0.9, { emissive: 0x5a4010, emissiveIntensity: 0.3 });
      this.box(w, 0.06, 0.06, cx, 1.0, this.back + 0.04, gold, false);
      this.box(w, 0.06, 0.06, cx, 2.6, this.back + 0.04, gold, false);
      for (let x = f.x0 + 2; x < f.x1 - 1; x += 3) this.box(1.2, 1.4, 0.02, x, 1.8, this.back + 0.03, this.mat('#3a2a2a', 0.05, 0.6, { emissive: 0x5a2a1a, emissiveIntensity: 0.25 }), false);
      for (let x = f.x0 + 4; x < f.x1 - 2; x += 7) {
        this.cyl(0.01, 0.01, 0.5, x, H - 0.25, this.back + 1.3, gold, 4);
        for (let k = 0; k < 8; k++) {
          const a = (k / 8) * Math.PI * 2;
          const drop = new THREE.Mesh(new THREE.SphereGeometry(0.05, 6, 4), this.mat('#fff4d8', 0.1, 0, { emissive: 0xffe0a0, emissiveIntensity: 1.4 }));
          drop.position.set(x + Math.cos(a) * 0.35, H - 0.6, this.back + 1.3 + Math.sin(a) * 0.35);
          this.group.add(drop);
        }
        this.cyl(0.38, 0.2, 0.08, x, H - 0.52, this.back + 1.3, gold, 16);
      }
      if (f.label) {
        const t = signTexture(f.label, '#000000', '#ffd23d', { neon: true, w: 1024, h: 160 });
        const n = new THREE.Mesh(new THREE.PlaneGeometry(6, 0.95), new THREE.MeshBasicMaterial({ map: t, transparent: true }));
        n.position.set(cx - 4, 2.85, this.back + 0.06);
        this.group.add(n);
      }
    }
  }

  /** Brick wall the full width of a facade. */
  private brickWall(x0: number, x1: number, h: number, tint = 0xffffff): void {
    const w = x1 - x0;
    const m = new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, h / 4), roughness: 0.95, color: tint });
    this.panel(w, h, (x0 + x1) / 2, h / 2, m, 0);
  }

  private terrace(f: FacadeDef, backs: boolean, number?: string): void {
    const H = 7.2;
    this.brickWall(f.x0, f.x1, H, backs ? 0xb0a8a0 : 0xffffff);
    const doorCols = ['#1d3a2a', '#7a1414', '#1d2a5a', '#2a2a2a', '#5a3a1a', '#3a6a6a'];
    const glass = this.windowMat(0.35);
    for (let x = f.x0 + 0.4; x + 4.6 <= f.x1 + 0.01; x += 5) {
      // Downstairs and upstairs bay windows.
      const lit = this.rnd() < 0.5;
      this.windowAt(x + 2.9, 1.7, 1.6, 1.4, lit ? glass : this.windowMat(0));
      this.windowAt(x + 2.9, 4.6, 1.6, 1.3, this.rnd() < 0.4 ? glass : this.windowMat(0));
      this.windowAt(x + 1.0, 4.6, 0.9, 1.3, this.windowMat(this.rnd() < 0.3 ? 0.3 : 0));
      if (backs) {
        // Back yards: a wall and a gate rather than front doors.
        this.box(4.9, 1.9, 0.12, x + 2.3, 0.95, this.back + 0.06, new THREE.MeshStandardMaterial({ map: brickTexture(1.2, 0.5) }));
        if (!this.door('service', x + 1.0, 0.95, 1.75, 0.12)) this.box(0.9, 1.6, 0.04, x + 1.0, 0.8, this.back + 0.14, this.mat('#4a3a2a', 0.9));
      } else {
        const col = doorCols[Math.floor(this.rnd() * doorCols.length)];
        if (!this.door('house', x + 1.0, 1.05, 2.15)) {
          this.box(0.95, 2.1, 0.08, x + 1.0, 1.05, this.back + 0.04, this.mat(col, 0.5));
          this.box(0.05, 0.05, 0.05, x + 1.3, 1.0, this.back + 0.1, this.mat('#c9a227', 0.3, 0.8), false);
        }
        this.box(1.15, 0.12, 0.25, x + 1.0, 2.25, this.back + 0.12, this.mat('#d8d4c8', 0.7));
      }
      // Chimney stacks on the roofline.
      this.box(0.9, 1.0, 0.6, x + 4.8, H + 0.5, this.back - 0.2, new THREE.MeshStandardMaterial({ map: brickTexture(0.3, 0.3) }));
      this.cyl(0.08, 0.1, 0.4, x + 4.65, H + 1.2, this.back - 0.2, this.mat('#7a4a2a'));
      // Drainpipe.
      this.cyl(0.045, 0.045, H, x + 4.75, H / 2, this.back + 0.08, this.mat('#15161a', 0.5, 0.4), 8);
    }
    // Slate roof.
    this.box(f.x1 - f.x0, 0.2, 2.4, (f.x0 + f.x1) / 2, H + 0.1, this.back - 1.1, this.mat('#2a2d33', 0.7));
    if (number) {
      const plate = new THREE.MeshStandardMaterial({ map: signTexture(number, '#e8e4d8', '#111', { w: 128, h: 128, serif: true }) });
      const x = (f.x0 + f.x1) / 2;
      this.box(1.1, 2.1, 0.08, x, 1.05, this.back + 0.04, this.mat('#7a1414', 0.4));
      const n = this.panel(0.3, 0.3, x, 2.5, plate, 0.06);
      n.castShadow = false;
    }
  }

  private litWindows: THREE.MeshStandardMaterial[] = [];
  private pubGlassMat: THREE.MeshStandardMaterial | null = null;

  private pubGlass(): THREE.MeshStandardMaterial {
    if (!this.pubGlassMat) {
      const [c, g] = canvas(128, 128);
      const grad = g.createLinearGradient(0, 0, 0, 128);
      grad.addColorStop(0, '#5a2a0a');
      grad.addColorStop(0.5, '#e8902a');
      grad.addColorStop(1, '#7a3a10');
      g.fillStyle = grad;
      g.fillRect(0, 0, 128, 128);
      // Silhouettes of drinkers at the bar.
      g.fillStyle = 'rgba(30,12,4,0.7)';
      for (let i = 0; i < 3; i++) {
        const x = 14 + i * 40 + this.rnd() * 10;
        g.beginPath();
        g.arc(x, 52, 9, 0, Math.PI * 2);
        g.fill();
        g.fillRect(x - 14, 62, 28, 66);
      }
      // Frosted lower half.
      g.fillStyle = 'rgba(255,230,190,0.35)';
      g.fillRect(0, 84, 128, 44);
      this.pubGlassMat = new THREE.MeshStandardMaterial({ color: 0x111111, roughness: 0.3, emissive: 0xffffff, emissiveMap: toTexture(c), emissiveIntensity: 0.6 });
    }
    return this.pubGlassMat;
  }

  /** Dark glass, or a lit room behind net curtains. */
  private windowMat(lit: number): THREE.MeshStandardMaterial {
    if (lit <= 0.05) return this.mat('#0a0c12', 0.15, 0.6, { emissive: 0x3a4a6a, emissiveIntensity: 0.06 });
    if (this.litWindows.length < 4) {
      const tex = litWindowTexture(this.rnd);
      this.litWindows.push(new THREE.MeshStandardMaterial({ color: 0x111111, roughness: 0.2, metalness: 0.3, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.9 }));
    }
    return this.litWindows[Math.floor(this.rnd() * this.litWindows.length)];
  }

  private windowAt(x: number, y: number, w: number, h: number, m: THREE.Material): void {
    this.box(w + 0.16, h + 0.16, 0.06, x, y, this.back + 0.02, this.mat('#e8e4d8', 0.6), false);
    this.box(w, h, 0.07, x, y, this.back + 0.03, m, false);
    this.box(w + 0.3, 0.08, 0.18, x, y - h / 2 - 0.1, this.back + 0.08, this.mat('#bdb8aa', 0.8), false);
  }

  private shop(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.brickWall(f.x0, f.x1, 7.5);
    // Upstairs flats.
    for (let x = f.x0 + 1.5; x < f.x1 - 0.5; x += 3) this.windowAt(x, 5.2, 1.2, 1.4, this.windowMat(this.rnd() < 0.4 ? 0.4 : 0));
    // Shopfront: lit glass, part shuttered, fascia sign.
    const colour = f.colour ?? '#8a1a1a';
    this.box(w - 0.4, 3.1, 0.1, cx, 1.55, this.back + 0.05, this.mat('#1a1a1a', 0.5));
    const lit = f.label !== 'TO LET';
    const glass = this.mat('#101418', 0.05, 0.7, { emissive: 0xfff2d8, emissiveIntensity: lit ? 0.75 : 0.03 });
    this.box(w - 1.0, 2.2, 0.06, cx - 0.4, 1.3, this.back + 0.12, glass, false);
    if (this.rnd() < 0.5 || !lit) {
      const h = lit ? 0.9 : 2.2;
      if (!this.rollerShutter(cx - 0.4, 2.4 - h, w - 1.0, h, this.back + 0.12)) {
        const sh = new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.6, metalness: 0.5 });
        this.box(w - 1.0, h, 0.05, cx - 0.4, lit ? 1.95 : 1.3, this.back + 0.16, sh, false);
      }
    }
    if (!this.door('shop', f.x1 - 0.65, 0.95, 2.2, 0.1)) this.box(0.9, 2.2, 0.06, f.x1 - 0.65, 1.1, this.back + 0.12, this.mat('#222', 0.5));
    if (f.label) {
      const sign = new THREE.MeshStandardMaterial({ map: signTexture(f.label, colour, '#ffffff'), emissive: 0xffffff, emissiveMap: signTexture(f.label, colour, '#ffffff'), emissiveIntensity: lit ? 0.35 : 0.05 });
      this.box(w - 0.4, 0.75, 0.15, cx, 3.5, this.back + 0.15, sign, false);
    } else {
      this.box(w - 0.4, 0.75, 0.15, cx, 3.5, this.back + 0.15, this.mat(colour, 0.6), false);
    }
    // Burglar alarm bell box over the fascia, as on every high-street shop.
    this.secure('alarm_box', f.x0 + 0.55, 4.3, 0.02, 2.2);
    // Striped awning on some.
    if (lit && this.rnd() < 0.4) {
      const aw = this.box(w - 1, 0.06, 1.0, cx - 0.4, 2.9, this.back + 0.6, this.mat(colour, 0.9), false);
      aw.rotation.x = 0.35;
    }
  }

  private pub(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const colour = f.colour ?? '#1d3a2a';
    this.brickWall(f.x0, f.x1, 8);
    for (let x = f.x0 + 1.6; x < f.x1 - 0.5; x += 2.8) this.windowAt(x, 5.4, 1.3, 1.5, this.windowMat(this.rnd() < 0.5 ? 0.5 : 0.1));
    // Painted ground floor with frosted, glowing windows.
    this.box(w - 0.2, 3.3, 0.12, cx, 1.65, this.back + 0.06, this.mat(colour, 0.35));
    // Etched, glowing pub windows with glazing bars.
    for (let x = f.x0 + 1.6; x < f.x1 - 1.5; x += 2.6) {
      this.box(1.8, 1.6, 0.06, x, 1.5, this.back + 0.14, this.pubGlass(), false);
      this.box(0.05, 1.6, 0.08, x, 1.5, this.back + 0.16, this.mat(colour, 0.4), false);
      this.box(1.8, 0.05, 0.08, x, 1.9, this.back + 0.16, this.mat(colour, 0.4), false);
    }
    if (!this.door('shop', f.x1 - 1.2, 1.15, 2.3, 0.12)) this.box(1.1, 2.3, 0.06, f.x1 - 1.2, 1.15, this.back + 0.14, this.mat('#2a1a0e', 0.4));
    if (f.label) {
      const tex = signTexture(f.label, colour, '#d9b65a', { serif: true });
      this.box(w - 0.4, 0.7, 0.16, cx, 3.65, this.back + 0.16, new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.25 }), false);
    }
    // Hanging sign on a bracket.
    this.box(0.06, 0.06, 1.0, f.x0 + 1.0, 4.6, this.back + 0.5, this.mat('#111', 0.4, 0.7), false);
    this.box(0.08, 0.9, 0.7, f.x0 + 1.0, 4.1, this.back + 0.75, this.mat(colour, 0.5));
    this.secure('alarm_box', f.x1 - 0.8, 4.5, 0.02, 2.2);
    // Hanging baskets.
    for (const x of [f.x0 + 3, f.x1 - 3]) {
      const b = new THREE.Mesh(new THREE.SphereGeometry(0.28, 10, 8), this.mat('#3a6a2a', 0.9));
      b.position.set(x, 3.0, this.back + 0.45);
      this.group.add(b);
    }
  }

  private tower(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 16;
    const conc = new THREE.MeshStandardMaterial({ map: concreteTexture('#8a877e', w / 3, H / 3), roughness: 0.95 });
    this.panel(w, H, cx, H / 2, conc, 0);
    const tex = windowGridTexture(Math.round(w / 1.6), 6, '#ffd08a', '#20242c', '#8a877e', 0.4);
    const win = new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.5, roughness: 0.4 });
    this.panel(w - 0.8, H - 4.5, cx, 4 + (H - 4.5) / 2, win, 0.03);
    // Balconies.
    for (let y = 5; y < H; y += 2.1) this.box(w - 0.8, 0.12, 0.6, cx, y, this.back + 0.3, this.mat('#6a675e', 0.9), false);
    // Entrance with a security door.
    this.box(2.4, 2.6, 0.2, cx, 1.3, this.back + 0.1, this.mat('#2d3a4a', 0.4, 0.4));
    this.box(1.6, 2.2, 0.06, cx, 1.1, this.back + 0.22, this.mat('#0c0e12', 0.1, 0.6, { emissive: 0xc8e0ff, emissiveIntensity: 0.25 }), false);
    const sign = signTexture(f.label ?? 'TANNER HOUSE 1-48', '#1d3a6a', '#ffffff', { w: 512, h: 96 });
    this.box(2.4, 0.4, 0.06, cx, 2.85, this.back + 0.22, new THREE.MeshStandardMaterial({ map: sign }), false);
    // Door entry keypad, a lamp over the door and a camera watching it.
    this.secure('keypad', cx + 1.45, 1.35, 0.02, 1.6);
    this.secure('wall_lamp', cx - 1.55, 2.75, 0.02, 1.4);
    this.secure('wall_camera', cx + 1.7, 3.3, 0.02, 1.5, -0.4);
  }

  private garages(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.secure('wall_lamp', cx, 2.5, 0.06, 1.5);
    // Tower behind, set back.
    const conc = new THREE.MeshStandardMaterial({ map: concreteTexture('#5a5850', w / 3, 4), roughness: 1, color: 0x9a9890 });
    const back = new THREE.Mesh(new THREE.PlaneGeometry(w, 12), conc);
    back.position.set(cx, 6, this.back - 4);
    this.group.add(back);
    this.box(w, 2.7, 0.3, cx, 1.35, this.back - 0.1, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 0.7) }));
    this.box(w, 0.15, 3.5, cx, 2.75, this.back - 1.8, this.mat('#3a3a3a', 0.9));
    const doorCols = ['#5a6a5a', '#6a5a4a', '#4a5a6a', '#7a7a70'];
    for (let x = f.x0 + 0.3; x + 2.4 <= f.x1; x += 2.8) {
      const d = this.box(2.3, 2.1, 0.06, x + 1.15, 1.1, this.back + 0.08, new THREE.MeshStandardMaterial({ map: corrugatedTexture(doorCols[Math.floor(this.rnd() * 4)], 2, 1), roughness: 0.7, metalness: 0.4 }), false);
      d.rotation.x = 0;
    }
  }

  private warehouse(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 9;
    const theme = this.level.theme;
    const cladding = new THREE.MeshStandardMaterial({ map: corrugatedTexture(theme === 'territory' ? '#4a4038' : '#5f6a70', w / 3, 2), roughness: 0.6, metalness: 0.5 });
    this.panel(w, H, cx, H / 2, cladding, 0);
    this.box(w, 1.2, 0.12, cx, 0.6, this.back + 0.04, new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 0.3) }));
    // Roller door and a lit office window.
    const rw = Math.min(5, w * 0.4);
    if (!this.rollerShutter(cx - w * 0.15, 0, rw, 4.25, this.back + 0.08)) {
      const sh = new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.6, metalness: 0.5 });
      this.box(rw, 4, 0.08, cx - w * 0.15, 2, this.back + 0.15, sh, false);
      this.box(rw + 0.3, 0.3, 0.3, cx - w * 0.15, 4.1, this.back + 0.2, this.mat('#2a2a2a', 0.5, 0.6), false);
    }
    this.windowAt(cx + w * 0.3, 2.2, 1.6, 1.0, this.windowMat(0.6));
    // Security lamp, a camera over the roller door and the alarm box.
    if (!this.secure('wall_lamp', cx + w * 0.3, 4.3, 0.02, 2.2)) this.box(0.4, 0.2, 0.3, cx + w * 0.3, 4.2, this.back + 0.2, this.mat('#ffffff', 0.4, 0, { emissive: 0xe8ffe8, emissiveIntensity: 1.3 }), false);
    this.secure('wall_camera', cx - w * 0.15 + rw / 2 + 0.5, 4.6, 0.02, 1.8, -0.5);
    this.secure('alarm_box', f.x1 - 1.0, 5.2, 0.02, 2.4);
    if (f.label) {
      const tex = signTexture(f.label, theme === 'territory' ? '#2a0e0a' : '#e8e4d8', theme === 'territory' ? '#ff4a2a' : '#1a1a1a', { neon: theme === 'territory' });
      this.box(Math.min(w - 1, 9), 1.0, 0.1, cx, 6.6, this.back + 0.08, new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: theme === 'territory' ? 1.2 : 0.15 }), false);
    }
  }

  /**
   * A big house set back behind railings and gate piers, with a lawn in front. Its style comes from
   * `flags` (georgian, stone, brick or modern), so no two mansions on the road look the same.
   */
  private mansion(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const style = f.flags?.[0] ?? (['georgian', 'stone', 'brick', 'modern'] as const)[hashString(f.label ?? `${f.x0}`) % 4];
    const set = 4.2;
    const z = this.back - set;
    const wallMat =
      style === 'brick'
        ? new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 3), color: 0xb08070, roughness: 0.9 })
        : style === 'modern'
          ? new THREE.MeshStandardMaterial({ map: plasterTexture('#eeece6', w / 4, 3), roughness: 0.6 })
          : new THREE.MeshStandardMaterial({ map: plasterTexture(style === 'stone' ? '#c8bc9e' : '#e6dcc4', w / 4, 3), roughness: 0.85 });
    const trim = this.mat(style === 'modern' ? '#2a2c30' : '#f2eee4', 0.6);
    const mainW = w * (style === 'modern' ? 0.62 : 0.5);
    const wingW = (w - mainW) / 2 - 0.4;
    const H = style === 'modern' ? 7.4 : 9.2;
    // Lawn from the railings back to the house.
    this.ground(f.x0, f.x1, z, this.back, new THREE.MeshStandardMaterial({ color: 0x3f6a34, roughness: 1 }), 0.012);
    this.box(1.6, 0.02, set, cx, 0.02, this.back - set / 2, this.mat('#bdb5a4', 0.95), false);
    if (this.mansionKit(f, style as 'georgian' | 'stone' | 'brick' | 'modern', cx, z, w)) return;
    // The house: a main block and two lower wings set back a little.
    this.box(mainW, H, 0.6, cx, H / 2, z - 0.3, wallMat);
    for (const sx of [-1, 1]) this.box(wingW, H * 0.72, 0.6, cx + sx * (mainW / 2 + wingW / 2 + 0.2), (H * 0.72) / 2, z - 1.2, wallMat);
    const glass = (x: number, y: number, ww: number, hh: number, zz: number) => {
      const m = new THREE.Mesh(new THREE.PlaneGeometry(ww, hh), this.windowMat(this.rnd() < 0.55 ? 0.6 : 0));
      m.position.set(x, y, zz);
      this.group.add(m);
    };
    if (style === 'modern') {
      // Floor-to-ceiling glass bands and a cantilevered upper floor.
      glass(cx, 1.6, mainW - 1.2, 2.6, z + 0.02);
      glass(cx + 0.6, 5.1, mainW - 2.4, 2.4, z + 0.62);
      this.box(mainW + 1.2, 0.35, 1.6, cx + 0.6, 3.6, z + 0.2, this.mat('#f4f2ee', 0.4));
      this.box(mainW + 1.4, 0.3, 1.0, cx, H + 0.15, z, this.mat('#2a2c30', 0.5));
      for (const sx of [-1, 1]) glass(cx + sx * (mainW / 2 + wingW / 2 + 0.2), 2.2, wingW - 0.8, 2.2, z - 0.88);
    } else {
      // Rows of sash windows with surrounds, and a hipped roof.
      const cols = Math.max(3, Math.round(mainW / 2.2));
      for (let r = 0; r < 2; r++)
        for (let c = 0; c < cols; c++) {
          const x = cx - mainW / 2 + (mainW / cols) * (c + 0.5);
          if (r === 0 && Math.abs(x - cx) < 1.2) continue;
          const y = 2 + r * 3.4;
          glass(x, y, 1.0, 1.7, z + 0.02);
          this.box(1.3, 0.12, 0.1, x, y - 0.95, z + 0.05, trim, false);
          this.box(1.3, 0.12, 0.1, x, y + 0.95, z + 0.05, trim, false);
        }
      for (const sx of [-1, 1]) {
        const wx = cx + sx * (mainW / 2 + wingW / 2 + 0.2);
        for (let c = 0; c < Math.max(1, Math.round(wingW / 2.4)); c++) glass(wx - wingW / 2 + (wingW / Math.max(1, Math.round(wingW / 2.4))) * (c + 0.5), 2.2, 0.95, 1.6, z - 0.88);
      }
      const roof = this.mat(style === 'brick' ? '#4a3a32' : '#3a3e46', 0.8);
      const ridge = new THREE.Shape();
      ridge.moveTo(-mainW / 2 - 0.3, 0);
      ridge.lineTo(mainW / 2 + 0.3, 0);
      ridge.lineTo(mainW / 2 - 1.2, 2.2);
      ridge.lineTo(-mainW / 2 + 1.2, 2.2);
      ridge.lineTo(-mainW / 2 - 0.3, 0);
      const rg = new THREE.Mesh(new THREE.ExtrudeGeometry(ridge, { depth: 1.2, bevelEnabled: false }), roof);
      rg.position.set(cx, H, z - 1.1);
      this.group.add(rg);
      this.box(mainW + 0.4, 0.3, 0.3, cx, H, z + 0.05, trim, false);
      // Portico: columns and a pediment over the front door.
      if (style !== 'brick') {
        for (const dx of [-1.6, -0.55, 0.55, 1.6]) this.cyl(0.16, 0.18, 3.4, cx + dx, 1.7, z + 1.0, trim, 12);
        this.box(4.0, 0.4, 1.3, cx, 3.6, z + 0.7, trim, false);
        const ped = new THREE.Shape();
        ped.moveTo(-2.1, 0);
        ped.lineTo(2.1, 0);
        ped.lineTo(0, 1.0);
        ped.lineTo(-2.1, 0);
        const pm = new THREE.Mesh(new THREE.ExtrudeGeometry(ped, { depth: 0.3, bevelEnabled: false }), trim);
        pm.position.set(cx, 3.8, z + 1.1);
        this.group.add(pm);
      }
      // The front door.
      this.box(1.5, 2.8, 0.1, cx, 1.4, z + 0.03, this.mat(style === 'brick' ? '#1d2a1d' : '#1a1a1e', 0.4), false);
    }
    // Railings along the front with gate piers at the drive, lamps on top, and a name plate.
    const iron = this.mat('#18191c', 0.4, 0.6);
    const pierMat = this.mat(style === 'brick' ? '#8a5a48' : '#d8d0c0', 0.8);
    const gateX = this.level.exits.find((e) => e.kind === 'door' && e.x >= f.x0 && e.x <= f.x1)?.x ?? cx;
    const rz = this.back + 0.08;
    this.box(w, 0.5, 0.25, cx, 0.25, rz, pierMat);
    const n = Math.floor(w / 0.16);
    const geo = new THREE.CylinderGeometry(0.018, 0.018, 1.5, 6);
    const inst = new THREE.InstancedMesh(geo, iron, n);
    const mx = new THREE.Matrix4();
    let k = 0;
    for (let i = 0; i < n; i++) {
      const x = f.x0 + i * 0.16 + 0.08;
      if (Math.abs(x - gateX) < 1.7) continue;
      inst.setMatrixAt(k++, mx.makeTranslation(x, 1.25, rz));
    }
    inst.count = k;
    this.group.add(inst);
    this.box(w, 0.05, 0.05, cx, 1.95, rz, iron, false);
    for (const sx of [-1, 1]) {
      const px = gateX + sx * 1.8;
      this.box(0.5, 2.4, 0.5, px, 1.2, rz, pierMat);
      this.box(0.62, 0.12, 0.62, px, 2.45, rz, pierMat, false);
      this.cyl(0.14, 0.14, 0.3, px, 2.66, rz, this.mat('#fff2d0', 0.3, 0, { emissive: 0xffd890, emissiveIntensity: 1.4 }), 10);
    }
    // Gates, open.
    for (const sx of [-1, 1]) {
      const gate = new THREE.Group();
      for (let i = 0; i < 9; i++) this.box(0.025, 1.8, 0.025, sx * (0.08 + i * 0.17), 1.0, 0, iron, false, gate);
      this.box(1.55, 0.06, 0.04, sx * 0.78, 1.85, 0, iron, false, gate);
      this.box(1.55, 0.06, 0.04, sx * 0.78, 0.2, 0, iron, false, gate);
      gate.position.set(gateX + sx * 1.55, 0, rz);
      gate.rotation.y = sx * -1.1;
      this.group.add(gate);
    }
    if (f.label) {
      const t = signTexture(f.label, '#1a1a1e', '#e8d6a0', { w: 512, h: 96 });
      const plate = new THREE.Mesh(new THREE.PlaneGeometry(1.5, 0.28), new THREE.MeshStandardMaterial({ map: t, roughness: 0.4, metalness: 0.3 }));
      plate.position.set(gateX - 1.8, 1.7, rz + 0.26);
      this.group.add(plate);
    }
  }

  /** The mansion, its railings and its gates from the property kit; false (nothing added) until it's loaded. */
  private mansionKit(f: FacadeDef, style: 'georgian' | 'stone' | 'brick' | 'modern', cx: number, z: number, w: number): boolean {
    const house = propertyPiece(`mansion_${style}`);
    const gates = propertyPiece(style === 'brick' ? 'gates_brick' : 'gates_stone');
    if (!house || !gates) return false;
    house.position.set(cx, 0, z);
    house.scale.x = (w - 0.4) / MANSION_WIDTH[style];
    this.group.add(house);
    const gateX = this.level.exits.find((e) => e.kind === 'door' && e.x >= f.x0 && e.x <= f.x1)?.x ?? cx;
    const rz = this.back + 0.08;
    gates.position.set(gateX, 0, rz);
    this.group.add(gates);
    // The gates are the way in: no extra door in the gateway.
    this.ownDoors.push(gateX);
    // Railings either side of the gate piers, in 4 m runs stretched to fill.
    for (const [a, b] of [[f.x0, gateX - 2.08], [gateX + 2.08, f.x1]]) {
      const n = Math.max(1, Math.ceil((b - a) / 4 - 0.01));
      const step = (b - a) / n;
      for (let i = 0; i < n && step > 0.3; i++) {
        const r = propertyPiece(style === 'brick' ? 'railing_brick' : 'railing_stone');
        if (!r) break;
        r.position.set(a + step * (i + 0.5), 0, rz);
        r.scale.x = step / 4;
        this.group.add(r);
      }
    }
    if (f.label) {
      const t = signTexture(f.label, '#1a1a1e', '#e8d6a0', { w: 512, h: 96 });
      const plate = new THREE.Mesh(new THREE.PlaneGeometry(1.5, 0.28), new THREE.MeshStandardMaterial({ map: t, roughness: 0.4, metalness: 0.3 }));
      plate.position.set(gateX - 1.8, 1.7, rz + 0.29);
      this.group.add(plate);
    }
    return true;
  }

  private fence(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    // House backs behind.
    const backWall = new THREE.Mesh(new THREE.PlaneGeometry(w, 8), new THREE.MeshStandardMaterial({ map: brickTexture(w / 4, 2), color: 0x9a928a }));
    backWall.position.set(cx, 4, this.back - 3.5);
    this.group.add(backWall);
    for (let x = f.x0 + 2; x < f.x1 - 1; x += 4) this.windowAt2(x, 4.5, this.back - 3.48);
    // The approved galvanised palisade fence, panels stretched a little to fill the run, baked into one mesh.
    const n = Math.max(1, Math.round(w / 3.17));
    const cw = w / n;
    const panels: ApprovedPlacement[] = [];
    for (let i = 0; i < n; i++) panels.push({ id: 'palisadeFence', x: f.x0 + cw * (i + 0.5), y: 0, z: this.back + 0.1, ry: 0, scale: [cw / 3.17, 1, 1] });
    for (const _ of this.buildApproved(panels)) void _;
  }

  private windowAt2(x: number, y: number, z: number): void {
    const m = this.windowMat(this.rnd() < 0.4 ? 0.45 : 0);
    const w = new THREE.Mesh(new THREE.PlaneGeometry(1.1, 1.2), m);
    w.position.set(x, y, z);
    this.group.add(w);
  }

  private hoarding(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    // Crane and half-built block behind.
    const site = new THREE.Mesh(new THREE.PlaneGeometry(w, 10), new THREE.MeshStandardMaterial({ map: concreteTexture('#6a6862', w / 4, 3), color: 0x8a8880 }));
    site.position.set(cx, 5, this.back - 5);
    this.group.add(site);
    this.box(0.4, 18, 0.4, cx + w * 0.2, 9, this.back - 6, this.mat('#c9a227', 0.6, 0.4));
    this.box(14, 0.4, 0.4, cx + w * 0.2 + 3, 18, this.back - 6, this.mat('#c9a227', 0.6, 0.4));
    // Plywood boards plastered in posters.
    this.box(w, 2.6, 0.08, cx, 1.3, this.back + 0.04, this.mat('#a88a5e', 0.95));
    for (let x = f.x0 + 0.6; x < f.x1 - 0.6; x += 0.8 + this.rnd() * 1.4) {
      // Flyposted: about half are CaliLabs FM release posters (render/songPosters.ts).
      const fly = orSongPoster(posterTexture(this.rnd), spotKey(this.level.id, x, 2), 'tall', 0.5);
      const p = this.panel(0.62, 0.86, x, 1.0 + this.rnd() * 0.8, new THREE.MeshStandardMaterial({ map: fly, roughness: 0.9 }), 0.1 + this.rnd() * 0.01);
      p.rotation.z = (this.rnd() - 0.5) * 0.08;
    }
  }

  /**
   * Kit streets: the building-site hoardings flyposted like real ones, mostly with CaliLabs FM release posters
   * (render/songPosters.ts) and a few of the town's own flyers, in rows and overlapping, each a touch skew. Spots
   * and songs come from the place, not the level's dice, so nothing else on the street moves.
   */
  private flyposters(): void {
    const tilt = seeded(Math.round(Math.abs(spotKey(this.level.id, 0)) * 13) + 7);
    for (const f of this.level.facades) {
      if (f.kind !== 'hoarding') continue;
      for (let x = f.x0 + 0.7, n = 0; x < f.x1 - 0.6; x += 0.66 + tilt() * 0.5, n++) {
        const key = spotKey(this.level.id, x, 2);
        const tex = songSpot(key, 0.7) ? songPosterTexture(songAt(key), 'tall') : posterTexture(tilt);
        const p = this.panel(0.62, 0.86, x, 1.05 + (n % 2) * 0.55 + tilt() * 0.12, new THREE.MeshStandardMaterial({ map: tex, roughness: 0.9 }), 0.03 + (n % 3) * 0.004);
        p.rotation.z = (tilt() - 0.5) * 0.08;
      }
    }
  }

  private subwayWall(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const tiles = new THREE.MeshStandardMaterial({ map: tileTexture('#c9c2a8', '#5c574c', w / 2, 2), roughness: 0.35 });
    this.panel(w, 3.4, cx, 1.7, tiles, 0);
    // Dado stripe and advert frames.
    this.box(w, 0.18, 0.04, cx, 1.1, this.back + 0.03, this.mat('#1d4a7a', 0.4), false);
    for (let x = f.x0 + 3; x < f.x1 - 2; x += 7) {
      this.box(2.0, 1.3, 0.06, x, 1.95, this.back + 0.04, this.mat('#222', 0.4, 0.6), false);
      const ad = orSongPoster(posterTexture(this.rnd), spotKey(this.level.id, x, 3), 'wide', 0.6);
      this.panel(1.85, 1.15, x, 1.95, new THREE.MeshStandardMaterial({ map: ad, emissive: 0xffffff, emissiveMap: ad, emissiveIntensity: 0.15, roughness: 0.5 }), 0.08);
    }
  }

  private office(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 20;
    const tex = windowGridTexture(Math.round(w / 1.2), 14, '#bfe0ff', '#0e1622', '#2a323e', 0.3);
    this.panel(w, H, cx, H / 2, new THREE.MeshStandardMaterial({ map: tex, emissive: 0xffffff, emissiveMap: tex, emissiveIntensity: 0.45, roughness: 0.2, metalness: 0.6 }), 0);
    this.box(w, 3.2, 0.2, cx, 1.6, this.back + 0.1, this.mat('#1a1e26', 0.2, 0.7));
    this.box(w - 1, 2.6, 0.06, cx, 1.4, this.back + 0.22, this.mat('#0c1018', 0.05, 0.8, { emissive: 0xd8e8ff, emissiveIntensity: 0.4 }), false);
    if (f.label) {
      const t = signTexture(f.label, '#1a1e26', '#e8eef8', { w: 1024, h: 128 });
      this.box(Math.min(w - 1, 8), 0.5, 0.06, cx, 3.6, this.back + 0.2, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.4 }), false);
    }
  }

  private club(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    this.panel(w, 9, cx, 4.5, this.mat('#121216', 0.6), 0);
    for (let x = f.x0 + 2; x < f.x1 - 1; x += 3.5) this.windowAt(x, 6, 1.4, 1.6, this.windowMat(0.08));
    const neonCol = f.label === 'AFTER HOURS' ? '#ff4ac0' : '#a070ff';
    if (f.label) {
      const t = signTexture(f.label, '#060608', neonCol, { neon: true });
      this.box(Math.min(w - 2, 8), 1.2, 0.1, cx, 3.8, this.back + 0.1, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 1.6 }), false);
    }
    // Double doors with a glowing canopy.
    this.box(2.2, 2.4, 0.08, cx, 1.2, this.back + 0.06, this.mat('#1a0a14', 0.3));
    this.box(3.2, 0.15, 1.2, cx, 2.7, this.back + 0.6, this.mat('#0a0a0a', 0.3, 0, { emissive: new THREE.Color(neonCol).getHex(), emissiveIntensity: 0.6 }), false);
    // Rope line posts.
    for (const dx of [-1.8, 1.8]) this.cyl(0.04, 0.06, 0.9, cx + dx, 0.45, this.back + 0.12, this.mat('#c9a227', 0.2, 0.9), 8);
  }

  /** The texture-library wall for a wall pattern: painted plaster, brick, tiles or panelling. Null for patterns it has nothing for (stripes). */
  private libraryWall(pattern: string, colour: string, x0: number): THREE.MeshStandardMaterial | null {
    const seed = hash(`${this.level.id}:wall:${Math.round(x0)}`);
    switch (pattern) {
      case 'paint':
        // Painted plaster: the trowelled surface of the pale concrete, in the wall's colour.
        return surface('Concrete034', { tint: colour, normal: 0.45, plain: true });
      case 'brick':
        return surface(pick(BRICKS, seed));
      case 'tiles':
        // Cellars and lock-ups have seen better days: tiles missing.
        return surface(this.level.theme === 'basement' ? pick(['Tiles133C', 'Tiles136C'] as LibraryName[], seed) : pick(WALL_TILES, seed), { rough: 0.9 });
      case 'panelling':
        return surface(nearest(WOODS, colour, seed, 3), { tint: colour });
      default:
        return null;
    }
  }

  private room(f: FacadeDef): void {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const H = 3;
    const colour = f.colour ?? '#8c7a5e';
    const fin = f.wall ? FINISHES[f.wall] : undefined;
    if (this.lowPoly) {
      // Low-poly: a flat-coloured wall with its pattern built from blocks.
      const pattern = fin?.pattern ?? (f.label === 'Garage' ? 'brick' : f.label === 'Kitchen' ? 'tiles' : 'paint');
      const c1 = fin?.colour ?? (f.label === 'Garage' ? '#8a5a48' : f.label === 'Kitchen' ? '#e8e2cc' : colour);
      // A finish from its texture file (public/textures/home); otherwise its pattern built from blocks.
      const file = fin ? finishMaterial(fin.id, w, H) : null;
      const lib = file ? null : this.libraryWall(pattern, c1, f.x0);
      if (file) this.panel(w, H, cx, H / 2, file, 0.02);
      else if (lib) this.panel(w, H, cx, H / 2, lib, 0.02);
      else this.group.add(kitWall(pattern, c1, fin?.colour2, f.x0, f.x1, this.back + 0.02, H));
    } else {
      const wall = fin
        ? this.wallFinish(fin.id, w, H)
        : new THREE.MeshStandardMaterial({ map: f.label === 'Garage' ? brickTexture(w / 4, 1) : f.label === 'Kitchen' ? tileTexture('#e8e2cc', '#9a9480', w / 1.5, 2, 48) : plasterTexture(colour, w / 3, 1), roughness: 0.9 });
      this.panel(w, H, cx, H / 2, wall, 0);
    }
    if (fin?.pattern === 'panelling' && !this.lowPoly) {
      // Panelling to dado height, with a rail.
      this.box(w, 1.05, 0.04, cx, 0.53, this.back + 0.02, new THREE.MeshStandardMaterial({ map: woodFloorTexture(w / 2, 0.5), color: fin.colour, roughness: 0.5 }), false);
      this.box(w, 0.05, 0.06, cx, 1.07, this.back + 0.05, this.mat('#4a2e1a', 0.5), false);
    }
    // Skirting, coving and the ceiling edge to sell the cutaway.
    const isHome = f.label !== 'Garage' && f.label !== 'Gym';
    this.box(w, 0.12, 0.04, cx, 0.06, this.back + 0.03, this.mat('#f0eee6', 0.6), false);
    if (isHome) this.box(w, 0.08, 0.08, cx, H - 0.04, this.back + 0.04, this.mat('#f0eee6', 0.7), false);
    this.box(w, 0.25, 0.6, cx, H + 0.12, this.back + 0.3, this.mat('#d8d4c8', 0.9), false);
    // Door frames where the room meets the next (the gap is at the front).
    if (isHome || f.label === 'Gym') {
      const trim = this.mat('#f0eee6', 0.5);
      for (const x of [f.x0, f.x1]) {
        if (x <= this.level.bounds.minX + 0.01 || x >= this.level.bounds.maxX - 0.01) continue;
        this.box(0.3, 2.25, 0.06, x, 1.12, 0.12, trim, false);
        this.box(0.3, 0.1, 1.4, x, 2.25, 0.75, trim, false);
      }
    }
    // A window onto the night street.
    const wx = f.windowX !== undefined ? f.windowX : isHome ? this.defaultWindowX(f) : null;
    if (wx !== null && wx !== undefined) {
      const bath = f.label === 'Bathroom';
      const ww = bath ? 0.9 : 1.4;
      const wh = bath ? 0.8 : 1.1;
      const wy = bath ? 2.0 : 1.75;
      const win = bath ? this.mat('#c8d4dc', 0.6, 0, { emissive: 0x5a6a8a, emissiveIntensity: 0.35 }) : this.mat('#0b1020', 0.1, 0.4, { emissive: 0x2a3a6a, emissiveIntensity: 0.5 });
      this.box(ww, wh, 0.04, wx, wy, this.back + 0.02, this.mat('#f0eee6', 0.6), false);
      this.box(ww - 0.15, wh - 0.15, 0.05, wx, wy, this.back + 0.03, win, false);
      this.box(0.04, wh - 0.15, 0.06, wx, wy, this.back + 0.05, this.mat('#f0eee6', 0.6), false);
      this.box(ww + 0.2, 0.05, 0.14, wx, wy - wh / 2 - 0.03, this.back + 0.08, this.mat('#f0eee6', 0.6), false);
      if (!bath) {
        const curtain = this.mat(colour === '#6d7a8c' || f.label === 'Bedroom' ? '#2a3a5a' : '#7a2a2a', 1);
        this.box(0.3, 1.3, 0.05, wx - 0.8, 1.85, this.back + 0.08, curtain, false);
        this.box(0.3, 1.3, 0.05, wx + 0.8, 1.85, this.back + 0.08, curtain, false);
        this.cyl(0.015, 0.015, 2.1, wx, 2.45, this.back + 0.1, this.mat('#2a2a2a', 0.4, 0.6), 6).rotation.z = Math.PI / 2;
      }
    }
    // Light switch and a socket by the door gap.
    if (isHome) {
      this.box(0.08, 0.12, 0.02, f.x1 - 0.35, 1.25, this.back + 0.02, this.mat('#f4f2ec', 0.5), false);
      this.box(0.14, 0.08, 0.02, f.x0 + 0.5, 0.32, this.back + 0.02, this.mat('#f4f2ec', 0.5), false);
    }
    // Long mirror on the bedroom wall.
    for (const st of this.level.stations ?? []) {
      if (st.id !== 'mirror' || st.x < f.x0 || st.x > f.x1) continue;
      this.box(0.7, 1.7, 0.04, st.x, 1.15, this.back + 0.03, this.mat('#3a2a1a', 0.6), false);
      this.box(0.6, 1.6, 0.03, st.x, 1.15, this.back + 0.05, this.mat('#a8b8c8', 0.05, 0.2, { emissive: 0x6a7a8a, emissiveIntensity: 0.5 }), false);
    }
    if (f.label === 'Bathroom') {
      // Mirror and shelf over the basin; tiled splashback.
      const basin = this.level.props.find((p) => p.kind === 'basin');
      if (basin) {
        this.box(0.62, 0.55, 0.03, basin.x, 1.55, this.back + 0.03, this.mat('#a8b8c8', 0.05, 0.2, { emissive: 0x6a7a8a, emissiveIntensity: 0.45 }), false);
        this.box(0.62, 0.03, 0.12, basin.x, 1.24, this.back + 0.07, this.mat('#f4f2ec', 0.4), false);
      }
    }
    if (f.label === 'Garage') {
      // The roller door in the back wall with the bikes parked at it; the pegboard of tools and a shelf of boxes over
      // the workbench (property/home.ts GARAGE).
      const door = this.level.id === 'home' ? GARAGE.door : cx + 1.2;
      const bench = this.level.id === 'home' ? GARAGE.bench : cx - 2.6;
      if (!this.rollerShutter(door, 0, GARAGE.doorW, 2.5, this.back)) {
        const sh = new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.6, metalness: 0.5 });
        this.box(3.2, 2.3, 0.05, door, 1.15, this.back + 0.04, sh, false);
      }
      this.box(2.0, 0.9, 0.03, bench, 1.65, this.back + 0.02, this.mat('#a8885a', 0.9), false);
      const tool = this.mat('#2a2a2e', 0.4, 0.7);
      for (let i = 0; i < 6; i++) this.box(0.05, 0.3 + (i % 3) * 0.08, 0.03, bench - 0.8 + i * 0.32, 1.65, this.back + 0.05, i % 2 ? tool : this.mat('#c81010', 0.5), false);
      this.box(2.2, 0.06, 0.25, bench, 2.4, this.back + 0.14, this.mat('#2a2a2e', 0.5, 0.5), false);
      for (let i = 0; i < 3; i++) this.box(0.45, 0.25, 0.22, bench - 0.7 + i * 0.7, 2.57, this.back + 0.14, this.mat(['#3a5a8a', '#c8a020', '#7a1414'][i], 0.6), false);
    }
    if (f.label === 'Gym') {
      // The approved full-height gym mirror, flat to the wall where the old panel was.
      const mirror = approvedAt('gymMirror');
      if (mirror) {
        mirror.position.set(cx - 1.2, 0, this.back + 0.08);
        this.group.add(mirror);
      } else this.box(3, 1.6, 0.03, cx - 1.2, 1.4, this.back + 0.02, this.mat('#a8b8c8', 0.05, 0.2, { emissive: 0x5a6a7a, emissiveIntensity: 0.45 }), false);
    }
    // Name plates only on the garage and gym walls: in your own house "BEDROOM" on the wall read as debug text.
    if (f.label && !isHome) {
      const t = signTexture(f.label.toUpperCase(), '#1a1a1a', '#e8e4d8', { w: 512, h: 96 });
      // Top left of the room, clear of door signs and wall pieces.
      this.panel(1.4, 0.26, f.x0 + 0.95, 2.72, new THREE.MeshStandardMaterial({ map: t }), 0.04);
    }
  }

  private defaultWindowX(f: FacadeDef): number {
    const w = f.x1 - f.x0;
    const cx = (f.x0 + f.x1) / 2;
    const busy = [...this.level.exits.filter((e) => e.kind === 'door').map((e) => e.x), ...(this.level.stations ?? []).filter((s) => s.id === 'mirror').map((s) => s.x)];
    let wx = cx + w * 0.15;
    if (busy.some((x) => Math.abs(x - wx) < 1.8)) wx = cx - w * 0.28;
    return wx;
  }

  private buildWall(w: { minX: number; maxX: number; minZ: number; maxZ: number; visual?: 'wall' | 'none' }): void {
    if (w.visual === 'none') return;
    const home = this.level.theme === 'home';
    if (!home) {
      // Outdoors a barrier is a steel railing (like the gate it meets), not a solid block.
      const steel = this.mat('#3a4048', 0.4, 0.8);
      const len = w.maxX - w.minX;
      const cz = (w.minZ + w.maxZ) / 2;
      const cx = (w.minX + w.maxX) / 2;
      this.box(len, 0.07, 0.07, cx, 1.08, cz, steel);
      this.box(len, 0.05, 0.05, cx, 0.55, cz, steel);
      for (let x = w.minX; x <= w.maxX + 0.01; x += 1.2) this.box(0.07, 1.12, 0.07, x, 0.56, cz, steel);
      return;
    }
    const h = home ? 3 : 1.1;
    // Room dividers are see-through enough that you never lose yourself behind one.
    const m = home ? new THREE.MeshStandardMaterial({ color: '#d8d0c0', roughness: 0.9, transparent: true, opacity: 0.45, depthWrite: false }) : this.mat('#3a3d42', 0.5, 0.6);
    // A see-through divider casts no shadow: it would darken the rooms either side.
    this.box(w.maxX - w.minX, h, w.maxZ - w.minZ, (w.minX + w.maxX) / 2, h / 2, (w.minZ + w.maxZ) / 2, m, !home);
    if (home) this.fadeWalls.push({ mat: m, x: (w.minX + w.maxX) / 2 });
    if (home) {
      // Door frame on the open end.
      this.box(w.maxX - w.minX + 0.12, 0.1, 0.12, (w.minX + w.maxX) / 2, 2.2, w.maxZ, this.mat('#f0ece0', 0.6), false);
    }
  }

  // ---- props --------------------------------------------------------------------

  /** LevelView's own helpers and fields, handed to the code-built prop builders (props/built/). Made once. */
  private kitCache: PropKit | null = null;
  private propKit(): PropKit {
    if (this.kitCache) return this.kitCache;
    // eslint-disable-next-line @typescript-eslint/no-this-alias
    const lv = this;
    this.kitCache = {
      get level() {
        return lv.level;
      },
      get group() {
        return lv.group;
      },
      get back() {
        return lv.back;
      },
      get rnd() {
        return lv.rnd;
      },
      get streetPass() {
        return lv.streetPass;
      },
      get foreCars() {
        return lv.foreCars;
      },
      get spinners() {
        return lv.spinners;
      },
      mat: (colour, rough, metal, extra) => this.mat(colour, rough, metal, extra),
      box: (w, h, d, x, y, z, m, cast, parent) => this.box(w, h, d, x, y, z, m, cast, parent),
      panel: (w, h, x, y, m, dz) => this.panel(w, h, x, y, m, dz),
      fit: (g, id, w, h, d, o) => this.fit(g, id, w, h, d, o),
      fitting: (g, id, w, h, d, o) => this.fitting(g, id, w, h, d, o),
      piece: (g, id, w, h, d, o) => this.piece(g, id, w, h, d, o),
      gym: (g, id, w, h, d, o) => this.gym(g, id, w, h, d, o),
      approvedGymProp: (g, item) => this.approvedGymProp(g, item),
      car: (g, W, D, colour, home) => this.car(g, W, D, colour, home),
      rouletteMat: () => this.rouletteMat(),
      layoutTexture: () => this.layoutTexture(),
    };
    return this.kitCache;
  }

  private buildProp(p: PropDef): void {
    if (p.kind === 'furniture' || p.kind === 'vehicle' || p.kind === 'equipment' || p.kind === 'gym_kit') return this.buildModelProp(p);
    const [hx, hz] = propHalf(p);
    const W = hx * 2;
    const D = hz * 2;
    const g = new THREE.Group();
    g.position.set(p.x, 0, p.z);
    this.group.add(g);
    const c = p.colour;
    const B = (w: number, h: number, d: number, x: number, y: number, z: number, m: THREE.Material, cast = true) => this.box(w, h, d, x, y, z, m, cast, g);
    const C = (r0: number, r1: number, h: number, x: number, y: number, z: number, m: THREE.Material, seg = 16) => this.cyl(r0, r1, h, x, y, z, m, seg, g);
    // Property kit models (PropertyLibrary); the built-in versions below until they load.
    const kitProp = PROPERTY_PROP_KINDS.has(p.kind) ? propertyProp(p.kind, W, D, { colour: c, label: p.label }) : null;
    if (kitProp) {
      g.add(kitProp);
      // A pool at its real size gets lane ropes: floats strung end to end, red at the ends, white between.
      if (p.kind === 'pool_basin' && D > 2.4) {
        const lanes = Math.max(3, Math.round(D / 1.1));
        // Float them on the water: just under the top of the pool model (its coping and water sit above the floor).
        g.updateMatrixWorld(true);
        const top = new THREE.Box3().setFromObject(kitProp).max.y - g.position.y;
        const ry = Math.max(0.06, top - 0.05);
        const red = this.mat('#c81e1e', 0.5);
        const white = this.mat('#f2f2ee', 0.5);
        for (let i = 1; i < lanes; i++) {
          const z = -D / 2 + 0.2 + ((D - 0.4) * i) / lanes;
          // The model's water starts a fifth of the way along (its near end is a sun deck) and stops short of the far end.
          const x0 = -W / 2 + W * 0.19;
          const len = W / 2 - 0.3 - x0;
          const n = Math.round(len / 0.5);
          for (let k = 0; k < n; k++) {
            const x = x0 + (k + 0.5) * (len / n);
            this.box(len / n - 0.04, 0.07, 0.07, x, ry, z, k < 2 || k >= n - 2 ? red : white, false, g);
          }
        }
      }
      return;
    }
    // Built in code, by what kind of place it belongs to (props/built/). The first builder that knows the kind draws it.
    const build = { p, g, W, D, hx, hz, c, B, C };
    const kit = this.propKit();
    if (buildStreetProp(kit, build) || buildHomeProp(kit, build) || buildPropertyProp(kit, build) || buildVenuesProp(kit, build)) return;
      // Anything without a model yet still shows its collision box, so you never bump into thin air.
      B(W || 0.3, 1, D || 0.3, 0, 0.5, 0, this.mat(c ?? '#5a5e64', 0.7));
  }

  /** Furniture and vehicles from the catalogues (propModels.ts). */
  private buildModelProp(p: PropDef): void {
    const g = new THREE.Group();
    g.position.set(p.x, 0, p.z);
    this.group.add(g);
    const rot = p.rot ?? 0;
    if (p.kind === 'gym_kit') {
      const m = buildGymKitModel(p.item ?? '');
      g.add(m);
      if (p.plinth && p.item !== 'speed_ball' && p.item !== 'bag') {
        const [hx, hz] = propHalf(p);
        const r = Math.max(hx, hz) + 0.12;
        const plinth = this.cyl(r, r + 0.04, 0.08, 0, 0.04, 0, this.mat('#2a2c30', 0.3, 0.3), 32, g);
        plinth.scale.z = (hz + 0.15) / r;
        plinth.castShadow = false;
        m.position.y = 0.08;
      }
      if (p.item === 'speed_ball') g.position.z = this.back + 0.25;
      return;
    }
    if (p.kind === 'equipment') {
      const def = EQUIPMENT[p.item ?? ''];
      const m = buildEquipmentModel(p.item ?? '', p.label);
      g.add(m);
      g.rotation.y = -rot * (Math.PI / 2);
      if (def?.mount === 'wall') g.position.z = this.back + def.size[1] + 0.01;
      else if (p.plinth) {
        const r = Math.max(def?.size[0] ?? 0.5, def?.size[1] ?? 0.5) + 0.12;
        const plinth = this.cyl(r, r + 0.04, 0.08, 0, 0.04, 0, this.mat('#e8ece8', 0.2, 0.2), 32, g);
        plinth.scale.z = ((def?.size[1] ?? 0.5) + 0.15) / r;
        plinth.castShadow = false;
        m.position.y = 0.08;
      }
      return;
    }
    if (p.kind === 'furniture') {
      const m = buildFurnitureModel(p.item ?? '', p.colour);
      g.add(m);
      g.rotation.y = -rot * (Math.PI / 2);
      if (p.wallY !== undefined) {
        // Wall pieces hang flat on the back wall, whatever the room's depth.
        const d = FURNITURE[p.item ?? '']?.size[1] ?? 0.05;
        g.position.z = this.back + d + 0.01;
      }
      return;
    }
    const isCar = !!CARS[p.item ?? ''];
    const model = buildVehicleModel(p.item ?? '', p.colour, p.mods);
    g.add(model);
    g.rotation.y = -rot * (Math.PI / 2);
    const [hx, hz] = propHalf(p);
    if (p.label === 'podium') {
      model.position.y = 0.27;
      this.spinners.push(g);
    } else if (p.plinth) {
      const plinth = this.cyl(Math.max(hx, hz) + 0.15, Math.max(hx, hz) + 0.2, 0.12, 0, 0.06, 0, this.mat('#e8e8ec', 0.15, 0.3), 40, g);
      plinth.scale.z = (hz + 0.25) / (Math.max(hx, hz) + 0.2);
      plinth.castShadow = false;
      model.position.y = 0.12;
      const glow = this.cyl(Math.max(hx, hz) + 0.21, Math.max(hx, hz) + 0.21, 0.02, 0, 0.005, 0, this.mat('#ffffff', 0.5, 0, { emissive: isCar ? 0x6aa0ff : 0xff9a3a, emissiveIntensity: 0.8 }), 40, g);
      glow.scale.z = plinth.scale.z;
      glow.castShadow = false;
    } else if (p.leanOnWall) {
      // Leaning on the wall behind it: rolled about the line its wheels stand on, the top towards the building
      // (turned round, the same roll leans the other way, so it flips with the turn).
      model.rotation.x = (rot % 4 === 2 ? 1 : -1) * 0.2;
    } else if (!isCar && p.solid === false) {
      // A parked bike leans on its stand.
      model.rotation.x = -0.12;
    }
  }

  private dynamic = new Map<string, THREE.Object3D[]>();
  /** Meshes each level prop was built into (so one can be hidden mid-visit). */
  private propObjects = new Map<PropDef, THREE.Object3D[]>();

  /** Switch this district's own sky and key lights on or off. Districts streamed in beside the one you are in keep theirs off. */
  setActive(on: boolean): void {
    this.lightRig.visible = on;
  }

  /**
   * Changed since it was built (a prop hidden, one added or taken away mid-visit), so it no longer matches its
   * level as built: GameRenderer won't keep it to reuse.
   */
  altered = false;

  /** Built for this save (a kept street is never handed to another save). */
  ownedBy(progress: Progress): boolean {
    return this.progress === progress;
  }

  /** The seam barriers by what's locked now (they're drawn as built; a view kept for reuse calls this on return). */
  refreshLocks(): void {
    for (const b of this.seamBlocks) b.group.visible = exitLocked(b.exit, this.progress);
  }

  hideProp(p: PropDef): void {
    this.altered = true;
    this.tops.clear();
    for (const o of this.propObjects.get(p) ?? []) o.visible = false;
  }

  /** Add a prop after the level is built (a bike parked mid-visit). Replaces any with the same key. */
  addDynamicProp(key: string, p: PropDef): void {
    this.altered = true;
    this.tops.clear();
    this.removeDynamicProp(key);
    const before = new Set(this.group.children);
    this.buildProp(p);
    this.dynamic.set(key, this.group.children.filter((c: THREE.Object3D) => !before.has(c)));
  }

  removeDynamicProp(key: string): void {
    const list = this.dynamic.get(key);
    if (!list) return;
    this.altered = true;
    this.tops.clear();
    for (const o of list) {
      this.group.remove(o);
      disposeGroup(o);
    }
    this.dynamic.delete(key);
  }

  /** Things that turn slowly (the casino podium). */
  private spinners: THREE.Object3D[] = [];
  private ghost: THREE.Group | null = null;
  private ghostOk: THREE.MeshBasicMaterial | null = null;
  private ghostBad: THREE.MeshBasicMaterial | null = null;

  /** The placement editor's see-through preview: green where it fits, red where it doesn't. */
  setGhost(item: string | null, colour: string, at: { x: number; z: number; rot: number } = { x: 0, z: 0, rot: 0 }, ok = true): void {
    if (!item) {
      if (this.ghost) this.group.remove(this.ghost);
      this.ghost = null;
      return;
    }
    if (!this.ghostOk) {
      this.ghostOk = new THREE.MeshBasicMaterial({ color: 0x3aff7a, transparent: true, opacity: 0.45, depthWrite: false });
      this.ghostBad = new THREE.MeshBasicMaterial({ color: 0xff3a3a, transparent: true, opacity: 0.45, depthWrite: false });
    }
    if (!this.ghost || this.ghost.userData.item !== item) {
      if (this.ghost) this.group.remove(this.ghost);
      const g = new THREE.Group();
      const m = buildAnyModel(item, colour);
      m.traverse((o: THREE.Object3D) => {
        if (o instanceof THREE.Mesh) {
          o.castShadow = false;
          o.userData.shared = true;
        }
      });
      g.add(m);
      // A footprint outline on the floor so you can see exactly where it sits.
      const def = FURNITURE[item] ?? EQUIPMENT[item];
      if (def && def.mount !== 'wall') {
        const foot = new THREE.Mesh(new THREE.PlaneGeometry(def.size[0] * 2, def.size[1] * 2), this.ghostOk);
        foot.rotation.x = -Math.PI / 2;
        foot.position.y = 0.02;
        foot.userData.foot = true;
        g.add(foot);
      }
      g.userData.item = item;
      this.ghost = g;
      this.group.add(g);
    }
    const g = this.ghost;
    const def = FURNITURE[item] ?? EQUIPMENT[item];
    g.position.set(at.x, 0, def?.mount === 'wall' ? this.back + (def.size[1] ?? 0.05) + 0.01 : at.z);
    g.rotation.y = def?.mount === 'wall' ? 0 : -at.rot * (Math.PI / 2);
    const m = ok ? this.ghostOk! : this.ghostBad!;
    g.traverse((o: THREE.Object3D) => {
      if (o instanceof THREE.Mesh) o.material = m;
    });
  }

  private rouletteTex: THREE.Material | null = null;
  private rouletteMat(): THREE.Material {
    if (this.rouletteTex) return this.rouletteTex;
    const [c, g] = canvas(256, 256);
    const reds = new Set([1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36]);
    const order = [0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26];
    for (let i = 0; i < 37; i++) {
      const a0 = (i / 37) * Math.PI * 2;
      const a1 = ((i + 1) / 37) * Math.PI * 2;
      g.fillStyle = order[i] === 0 ? '#1a8a3a' : reds.has(order[i]) ? '#b81414' : '#111';
      g.beginPath();
      g.moveTo(128, 128);
      g.arc(128, 128, 126, a0, a1);
      g.fill();
    }
    g.fillStyle = '#5a3a1a';
    g.beginPath();
    g.arc(128, 128, 70, 0, Math.PI * 2);
    g.fill();
    g.fillStyle = '#c9a227';
    g.beginPath();
    g.arc(128, 128, 22, 0, Math.PI * 2);
    g.fill();
    this.rouletteTex = new THREE.MeshStandardMaterial({ map: toTexture(c), roughness: 0.3, metalness: 0.2 });
    return this.rouletteTex;
  }

  private layoutTex: THREE.CanvasTexture | null = null;
  private layoutTexture(): THREE.CanvasTexture {
    if (this.layoutTex) return this.layoutTex;
    const [c, g] = canvas(512, 160);
    g.fillStyle = '#1a5a2a';
    g.fillRect(0, 0, 512, 160);
    const reds = new Set([1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36]);
    g.strokeStyle = '#f0eee8';
    g.lineWidth = 2;
    g.font = 'bold 16px sans-serif';
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    for (let n = 1; n <= 36; n++) {
      const col = Math.floor((n - 1) / 3);
      const row = 2 - ((n - 1) % 3);
      const x = 40 + col * 38;
      const y = 8 + row * 40;
      g.fillStyle = reds.has(n) ? '#b81414' : '#111';
      g.fillRect(x, y, 38, 40);
      g.strokeRect(x, y, 38, 40);
      g.fillStyle = '#f0eee8';
      g.fillText(String(n), x + 19, y + 20);
    }
    g.fillStyle = '#1a8a3a';
    g.fillRect(4, 8, 36, 120);
    g.strokeRect(4, 8, 36, 120);
    g.fillStyle = '#f0eee8';
    g.fillText('0', 22, 68);
    this.layoutTex = toTexture(c);
    return this.layoutTex;
  }

  private car(g: THREE.Group, W: number, D: number, colour: string, home: boolean): void {
    const paint = this.mat(colour, 0.25, 0.7);
    const glass = this.mat('#0a0d12', 0.1, 0.8);
    this.box(W, 0.7, D, 0, 0.6, 0, paint, true, g);
    this.box(W * 0.54, 0.6, D - 0.12, -0.2, 1.22, 0, glass, true, g);
    this.box(W * 0.5, 0.06, D - 0.18, -0.2, 1.54, 0, paint, true, g);
    const tyre = this.mat('#0b0b0b', 0.9);
    for (const dx of [-W / 2 + 0.65, W / 2 - 0.65]) for (const dz of [-D / 2 + 0.05, D / 2 - 0.05]) {
      const t = this.cyl(0.33, 0.33, 0.24, dx, 0.33, dz, tyre, 16, g);
      t.rotation.x = Math.PI / 2;
    }
    const front = new THREE.Mesh(new THREE.PlaneGeometry(0.52, 0.11), new THREE.MeshBasicMaterial({ color: 0xe8e8e2 }));
    front.position.set(W / 2 + 0.01, 0.55, 0);
    front.rotation.y = Math.PI / 2;
    const rear = new THREE.Mesh(new THREE.PlaneGeometry(0.52, 0.11), new THREE.MeshBasicMaterial({ color: 0xe0b400 }));
    rear.position.set(-W / 2 - 0.01, 0.55, 0);
    rear.rotation.y = -Math.PI / 2;
    g.add(front, rear);
    if (home) {
      // Up on axle stands with the bonnet open: a project car.
      const bonnet = this.box(W * 0.3, 0.04, D - 0.1, W / 2 - W * 0.15, 1.2, 0, paint, true, g);
      bonnet.rotation.z = 0.9;
      bonnet.position.x = W / 2 - W * 0.2;
    }
  }

  // ---- doors, exits, gates, levers ------------------------------------------------------

  /**
   * The line between two districts of the long street. Nothing is drawn when the way is open;
   * when the story still has it shut, a row of barriers stands across the pavement and the road.
   */
  private buildSeam(ex: ExitDef): void {
    if (!ex.requires && !ex.requiresAll) return;
    const g = new THREE.Group();
    const { minZ, maxZ } = this.level.bounds;
    const x = ex.x + (ex.side === 'left' ? 0.35 : -0.35);
    const red = this.mat('#c0262a', 0.6);
    const white = this.mat('#ecebe6', 0.6);
    const leg = this.mat('#2a2d33', 0.5, 0.5);
    for (let z = minZ + 0.5; z <= maxZ + 0.01; z += 1.25) {
      for (let k = 0; k < 5; k++) this.box(0.07, 0.2, 0.22, x, 0.95, z - 0.44 + k * 0.22, k % 2 ? white : red, true, g);
      this.box(0.06, 0.95, 0.06, x, 0.47, z - 0.45, leg, true, g);
      this.box(0.06, 0.95, 0.06, x, 0.47, z + 0.45, leg, true, g);
      this.box(0.4, 0.05, 0.08, x, 0.03, z - 0.45, leg, false, g);
      this.box(0.4, 0.05, 0.08, x, 0.03, z + 0.45, leg, false, g);
    }
    g.visible = exitLocked(ex, this.progress);
    this.group.add(g);
    this.seamBlocks.push({ exit: ex, group: g });
  }

  /** True while an exit is being built, so its own door isn't taken for a frontage's. */
  private buildingExit = false;

  /**
   * The way down to the subway: concrete steps dropping away from the pavement between tiled
   * walls to a lit tunnel mouth, green railings along the top, and a SUBWAY sign on a frame
   * over the entrance. Fills the gap the street plan leaves in the buildings.
   */
  private subwayEntrance(x: number, metro: MetroStop | null = null): void {
    const z0 = this.back + 0.02; // the top step, on the building line
    const W = SUBWAY_GAP * 2;
    const len = 5.2;
    const drop = 3.0;
    const steps = 16;
    const stepW = W - 0.9;
    const concrete = this.mat('#a7a49c', 0.92);
    const nosing = this.mat('#d8b23a', 0.6);
    const tile = this.mat('#e3dccb', 0.45);
    const tileBand = this.mat('#1f4fd1', 0.45);
    const dark = this.mat('#07080b', 1);
    // Black railings, as on a British street (the green was the New York kit's subway look).
    const rail = this.mat('#17191c', 0.45, 0.5);
    const light = this.mat('#fff4d6', 0.4, 0, { emissive: 0xfff0cc, emissiveIntensity: 1.1 });
    const paving = this.mat('#8d8a84', 0.9);
    // The steps, each a block down to the floor of the one below.
    for (let i = 0; i < steps; i++) {
      const tz = z0 - (i + 0.5) * (len / steps);
      const ty = -(i + 1) * (drop / steps);
      this.box(stepW, drop / steps + 0.05, len / steps + 0.02, x, ty + drop / steps / 2 - 0.025, tz, concrete, false);
      this.box(stepW, 0.03, 0.06, x, ty + drop / steps + 0.004, tz + len / steps / 2 - 0.04, nosing, false);
    }
    // A landing at the bottom, and the tunnel mouth beyond it.
    const zb = z0 - len;
    this.box(stepW, 0.2, 1.4, x, -drop - 0.1, zb - 0.7, concrete, false);
    this.box(stepW + 0.1, 2.6, 0.2, x, -drop + 1.3, zb - 1.5, dark, false);
    this.box(stepW, 0.12, 0.3, x, -drop + 2.5, zb - 1.3, light, false);
    // Tiled walls either side, running up past the pavement into a parapet, with a blue band.
    for (const side of [-1, 1]) {
      const wx = x + side * (stepW / 2 + 0.12);
      this.box(0.24, drop + 1.1, len + 1.6, wx, (drop + 1.1) / 2 - drop - 0.05 - 0.05, z0 - (len + 1.6) / 2 + 0.05, tile, false);
      this.box(0.25, 0.22, len + 1.6, wx, -drop + 1.6, z0 - (len + 1.6) / 2 + 0.05, tileBand, false);
      // Strip lights down the walls.
      for (let k = 0; k < 3; k++) this.box(0.05, 0.08, 0.9, wx - side * 0.13, -0.5 - k * 1.0 + 0.1, z0 - 1.2 - k * 1.6, light, false);
      // Railings along the parapet: posts and two rails.
      const rz0 = z0 - 0.1;
      const rz1 = z0 - len - 1.4;
      for (let pz = rz0; pz >= rz1 - 0.01; pz -= 0.9) this.box(0.05, 0.95, 0.05, wx, 1.05 + 0.475, pz, rail, false);
      this.box(0.06, 0.06, rz0 - rz1, wx, 2.0, (rz0 + rz1) / 2, rail, false);
      this.box(0.04, 0.04, rz0 - rz1, wx, 1.45, (rz0 + rz1) / 2, rail, false);
      // Paving beside the well, out to the buildings either side.
      const edge = SUBWAY_GAP - (stepW / 2 + 0.24);
      if (edge > 0.05) this.box(edge, 0.06, len + 1.6, x + side * (stepW / 2 + 0.24 + edge / 2), -0.03, z0 - (len + 1.6) / 2, paving, false);
    }
    // The back of the well at street level, and a wall behind it so the skyline isn't seen through the gap.
    this.box(W, 1.1, 0.25, x, 0.5, zb - 1.6, tile, false);
    this.box(W, 0.1, 0.25, x, 1.08, zb - 1.6, rail, false);
    const brick = this.mat('#7a4636', 0.9);
    this.box(W + 0.2, 4.5, 0.3, x, 2.25, zb - 2.6, brick, false);
    // A frame over the top of the steps carrying the SUBWAY sign.
    for (const side of [-1, 1]) this.box(0.12, 3.1, 0.12, x + side * (stepW / 2 + 0.12), 1.55, z0 + 0.05, rail, false);
    this.box(stepW + 0.4, 0.12, 0.12, x, 3.1, z0 + 0.05, rail, false);
    if (metro) {
      // A station's stairs: the station's name on the line's charcoal, and the roundel on a post at the kerb side.
      const name = stationOf(metro).name.toUpperCase();
      const t = signTexture(`${name} STATION`, '#1d2230', '#ffffff', { w: 768, h: 128 });
      const sign = new THREE.Mesh(new THREE.PlaneGeometry(stepW - 0.1, (stepW - 0.1) / 6), new THREE.MeshStandardMaterial({ map: t, roughness: 0.5, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.3 }));
      sign.position.set(x, 2.75, z0 + 0.12);
      this.group.add(sign);
      const rt = new THREE.TextureLoader().load('/art/metro/roundel.webp');
      rt.colorSpace = THREE.SRGBColorSpace;
      const disc = new THREE.Mesh(new THREE.PlaneGeometry(0.9, 0.9), new THREE.MeshStandardMaterial({ map: rt, transparent: true, roughness: 0.5, emissive: 0xffffff, emissiveMap: rt, emissiveIntensity: 0.35 }));
      disc.position.set(x - stepW / 2 - 0.4, 2.55, z0 + 0.25);
      this.group.add(disc);
      this.box(0.08, 2.1, 0.08, x - stepW / 2 - 0.4, 1.05, z0 + 0.2, rail, false);
    } else {
      const t = signTexture('SUBWAY', '#1f4fd1', '#ffffff', { w: 512, h: 128 });
      const sign = new THREE.Mesh(new THREE.PlaneGeometry(stepW - 0.1, (stepW - 0.1) / 4), new THREE.MeshStandardMaterial({ map: t, roughness: 0.5, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.35 }));
      sign.position.set(x, 2.62, z0 + 0.12);
      this.group.add(sign);
    }
    const lamp = new THREE.PointLight(0xfff0cc, 1.4, 6, 1.6);
    lamp.position.set(x, -1.2, z0 - 2.4);
    this.group.add(lamp);
  }

  /**
   * The lock-up: a single brick garage in its own gap in the frontage (city/street.ts), set back into the building
   * like the rest of the row. Inside: bare block walls, a strip light, shelving, a tyre, and the reward on a crate.
   * The up-and-over door hangs from a pivot at the top of the opening and swings up and in (update()).
   */
  private buildLockup(c: ContainerDef): void {
    const g = new THREE.Group();
    g.position.set(c.x, 0, this.back);
    this.group.add(g);
    this.building = 'garages';
    const W = LOCKUP_HALF * 2;
    const D = LOCKUP_DEPTH;
    const H = LOCKUP_HEIGHT;
    const dw = LOCKUP_DOOR_W;
    const dh = LOCKUP_DOOR_H;
    const brick = new THREE.MeshStandardMaterial({ map: brickTexture(W / 2.2, H / 1.1), roughness: 0.9, color: 0xb08070 });
    const block = this.mat('#8e8c86', 0.95);
    const floor = this.mat('#6d6b66', 0.95);
    const trim = this.mat('#2a2c30', 0.6, 0.3);
    const pier = (W - dw) / 2;
    // The front: piers either side of the opening, a lintel over it, a coping along the top, a flat felt roof.
    for (const sx of [-1, 1]) this.box(pier, H, 0.3, sx * (dw / 2 + pier / 2), H / 2, 0.1, brick, true, g);
    this.box(dw, H - dh, 0.3, 0, dh + (H - dh) / 2, 0.1, brick, true, g);
    this.box(W + 0.1, 0.1, 0.4, 0, H + 0.05, 0.1, trim, true, g);
    this.box(W, 0.08, D + 0.3, 0, H - 0.02, -D / 2, this.mat('#202124', 0.9), true, g);
    // Inside, seen once the door's up.
    this.box(W - 0.1, 0.04, D, 0, 0.01, -D / 2, floor, false, g);
    this.box(W - 0.1, H, 0.1, 0, H / 2, -D, block, false, g);
    for (const sx of [-1, 1]) this.box(0.1, H, D, sx * (W / 2 - 0.1), H / 2, -D / 2, block, false, g);
    this.box(W - 0.1, 0.05, D, 0, dh + 0.25, -D / 2, this.mat('#5a5852', 0.9), false, g);
    const light = this.box(0.12, 0.05, 1.3, 0, dh + 0.2, -D / 2, this.mat('#30302c', 0.4, 0, { emissive: 0xfff4dc, emissiveIntensity: 0 }), false, g);
    // Kit along the walls: shelving with boxes on, a tyre, a jerry can.
    const shelf = this.mat('#3a4a5a', 0.5, 0.5);
    for (const y of [0.4, 1.0, 1.6]) this.box(0.4, 0.04, 1.6, -W / 2 + 0.35, y, -D + 1.0, shelf, false, g);
    for (const y of [0.42, 1.02]) this.box(0.34, 0.3, 0.4, -W / 2 + 0.35, y + 0.17, -D + 0.6, this.mat('#a07a4a', 0.9), false, g);
    const tyre = new THREE.Mesh(new THREE.TorusGeometry(0.3, 0.1, 8, 18), this.mat('#151515', 0.9));
    tyre.position.set(W / 2 - 0.4, 0.4, -D + 0.5);
    tyre.rotation.y = Math.PI / 2;
    g.add(tyre);
    this.box(0.18, 0.32, 0.28, W / 2 - 0.4, 0.16, -1.1, this.mat('#b3261e', 0.5, 0.3), false, g);
    // The reward on a crate in the middle: a crowbar, a games console and a bundle of notes.
    const reward = new THREE.Group();
    reward.position.set(0, 0, -D / 2 - 0.2);
    this.box(0.8, 0.5, 0.6, 0, 0.25, 0, this.mat('#9a7848', 0.9), false, reward);
    const bar = this.box(0.7, 0.03, 0.03, 0, 0.52, 0.18, this.mat('#b3121b', 0.4, 0.6), false, reward);
    bar.rotation.y = 0.3;
    this.box(0.32, 0.07, 0.24, -0.15, 0.535, -0.08, this.mat('#111214', 0.4, 0.2), false, reward);
    this.box(0.18, 0.06, 0.09, 0.22, 0.53, -0.1, this.mat('#4a7a3a', 0.8), false, reward);
    g.add(reward);
    // The up-and-over door: one ribbed steel panel hanging from the top of the opening.
    const pivot = new THREE.Group();
    pivot.position.set(0, dh, 0.03);
    g.add(pivot);
    const panel = new THREE.MeshStandardMaterial({ map: shutterTexture(), roughness: 0.55, metalness: 0.45, color: 0x9fb0a4 });
    this.box(dw - 0.06, dh - 0.02, 0.05, 0, -dh / 2, 0, panel, true, pivot);
    this.box(0.24, 0.05, 0.05, 0, -dh + 0.45, 0.04, trim, false, pivot);
    const padlock = this.box(0.08, 0.1, 0.04, 0, -dh + 0.12, 0.05, this.mat('#c9a227', 0.3, 0.8), false, pivot);
    // A number on the lintel.
    const t = signTexture('LOCK-UP 7', '#e8e4dc', '#1a1a1a', { w: 256, h: 64 });
    this.box(0.7, 0.18, 0.02, 0, dh + 0.3, 0.26, new THREE.MeshStandardMaterial({ map: t, roughness: 0.6 }), false, g);
    this.building = '';
    this.lockup = { id: c.id, pivot, padlock, reward, light, t: 0, start: null };
  }

  private buildExit(ex: ExitDef): void {
    this.buildingExit = true;
    try {
      this.buildExitInner(ex);
    } finally {
      this.buildingExit = false;
    }
  }

  private buildExitInner(ex: ExitDef): void {
    if (ex.seam) return this.buildSeam(ex);
    // A Metro station's way out is its own tiled stairway (render/metroStation.ts): an open way up, never a door.
    if (this.level.theme === 'metro') return;
    if (ex.kind === 'door') {
      const z = this.back + 0.05;
      // Stairs down to the subway: a stairwell in a gap in the buildings, not a door in a garage.
      if (isSubwayStairs(this.level, ex)) {
        this.subwayEntrance(ex.x, stationAt(ex.to));
        this.exitSign(ex, ex.x, 3.35, this.back + 0.4);
        return;
      }
      // A turning into a side street: the street's mouth in a gap in the frontage (world/sideStreets.ts).
      if (isJunction(ex)) {
        this.laneMouth(ex);
        return;
      }
      // The building already has a real doorway here: just sign it.
      const kitDoor = this.kitDoors.find((d) => Math.abs(d - ex.x) <= 1.2);
      // The frontage drew its own door (or a mansion its gates) here: sign that one, add no second door.
      const own = this.ownDoors.find((d) => Math.abs(d - ex.x) <= 1.2);
      if (kitDoor === undefined && own !== undefined) {
        this.exitSign(ex, own, 2.75, z + 0.12);
        return;
      }
      if (kitDoor !== undefined) {
        // Under the shop's own board where there is one, not over it.
        const board = this.street?.signs.find((s) => s.y > 3 && Math.abs(s.x - kitDoor) < s.w / 2 + 0.6);
        this.exitSign(ex, kitDoor, board ? board.y - board.h / 2 - 0.3 : 3.25, this.back + 0.35);
        return;
      }
      // A property for sale or let on a kit street: its building already has a front door, and the listing stands
      // at it (realty/catalogue.ts x), so it's only signed. Drawing a second door here put one over the windows.
      if (this.street && ex.to === 'property') {
        this.exitSign(ex, ex.x, 2.75, z + 0.12);
        return;
      }
      // A real door on the wall behind the door point (DoorLibrary); the old lit doorway until the doors load.
      const isStairs = ex.id.includes('stairs') || ex.id.includes('steps');
      // Stairs drawn as a model (the stairwell in the garage floor, the basement stairs with their own door at the top): just sign them.
      if (isStairs && this.level.props.some((p) => (p.kind === 'stairwell' || p.kind === 'basement_stairs') && Math.abs(p.x - ex.x) < 1.6)) {
        this.exitSign(ex, ex.x, 2.75, z + 0.12);
        return;
      }
      const indoors = themeProfile(this.level.theme).interior;
      // Stairways are an open way through, never a door.
      if (!isStairs && this.door(indoors ? 'interior' : 'service', ex.x, 1.15, 2.25, 0.03)) {
        this.exitSign(ex, ex.x, 2.75, z + 0.12);
        return;
      }
      const frame = this.mat('#e8e4d8', 0.6);
      this.box(1.4, 0.12, 0.14, ex.x, 2.35, z + 0.05, frame, false);
      this.box(0.12, 2.35, 0.14, ex.x - 0.7, 1.17, z + 0.05, frame, false);
      this.box(0.12, 2.35, 0.14, ex.x + 0.7, 1.17, z + 0.05, frame, false);
      const inner = this.mat(isStairs ? '#111316' : '#3a2416', 0.6, 0, { emissive: 0xffd8a0, emissiveIntensity: isStairs ? 0.08 : 0.15 });
      this.box(1.28, 2.25, 0.06, ex.x, 1.12, z, inner, false);
      if (isStairs) for (let i = 0; i < 6; i++) this.box(1.2, 0.05, 0.2, ex.x, 0.15 + i * 0.32, z + 0.06 - i * 0.01, this.mat('#555', 0.9), false);
      this.exitSign(ex, ex.x, 2.75, z + 0.12);
      return;
    }
    // Street sign at the end of the area.
    const b = this.level.bounds;
    const x = ex.side === 'left' ? b.minX + 0.6 : b.maxX - 0.6;
    const z = this.back + 0.1;
    this.cyl(0.05, 0.05, 2.6, x, 1.3, z, this.mat('#2b2e33', 0.4, 0.7), 8);
    this.exitSign(ex, x, 2.4, z + 0.06);
    // Floor chevrons pointing off the edge.
    const chev = this.mat('#ffd23d', 0.6, 0, { emissive: 0xffd23d, emissiveIntensity: 0.25, transparent: true, opacity: 0.6 });
    for (let i = 0; i < 3; i++) {
      const c = new THREE.Mesh(new THREE.PlaneGeometry(0.35, 0.35), chev);
      c.rotation.x = -Math.PI / 2;
      c.rotation.z = Math.PI / 4;
      c.position.set(x + (ex.side === 'left' ? -1 : 1) * (i * 0.5 - 0.6), 0.01, 0);
      this.group.add(c);
    }
  }

  /**
   * The mouth of a side street, in the gap the street plan leaves at a junction. From the main road it has to read as
   * a street you could walk down, not a sign and a wall: the lane's setts run back 26 m with a gully down the middle;
   * the front buildings' gable ends give way to back-yard walls with gates, bins and the backs of the houses set back
   * behind them, rising floor on floor; bracket lamps down its length; and at the far end it comes out onto another
   * street, lit, with the far side's fronts across it, so your eye goes down it and out.
   */
  private laneMouth(ex: ExitDef): void {
    const name = LEVELS[ex.to]?.name ?? ex.label;
    const g = JUNCTION_GAP;
    const z0 = this.back;
    const depth = 26;
    const rnd = new Rng(Math.round(ex.x * 100) + 17);
    const prev = this.building;
    this.building = 'lane';
    const setts = this.mat('#6c6862', 0.95);
    dress(setts, 'PavingStones036', { tint: '#6c6862' });
    const gully = this.mat('#3e3b38', 0.9);
    const brick = this.mat('#7b4737', 0.92);
    dress(brick, 'Bricks005', { tint: '#7b4737' });
    const soot = this.mat('#5e3a2e', 0.92);
    dress(soot, 'Bricks005', { tint: '#5e3a2e' });
    const coping = this.mat('#8d8a84', 0.9);
    const slate = this.mat('#3a3d42', 0.8);
    const glow = this.mat('#ffe2a8', 0.4, 0, { emissive: 0xffd590, emissiveIntensity: 0.9 });
    const dark = this.mat('#1c1f24', 0.3, 0.1);
    const iron = this.mat('#17191c', 0.45, 0.5);
    const gate = this.mat('#3d2e22', 0.85);
    const binCols = ['#2d2f33', '#2d5a2d', '#2a3f7a', '#5a3a2a'];
    // Floor: setts back to the street at the far end, a gully down the middle.
    this.box(g * 2, 0.06, depth + 4, ex.x, -0.04, z0 - (depth + 4) / 2, setts, false);
    this.box(0.22, 0.065, depth, ex.x, -0.035, z0 - depth / 2, gully, false);
    for (const side of [-1, 1]) {
      const wx = ex.x + side * (g - 0.16);
      // The front buildings' gable ends: 3 m of tall wall at the mouth.
      // Thick, reaching out under the next building, so no sliver of sky shows between them.
      this.box(1.0, 6.2, 3, wx + side * 0.34, 3.1, z0 - 1.5, brick, true);
      this.box(1.04, 0.12, 3, wx + side * 0.34, 6.26, z0 - 1.5, coping, false);
      // Then the back yards: a 2 m wall with a gate every few metres, and the backs of the houses behind them.
      let z = z0 - 3;
      while (z > z0 - depth + 0.5) {
        const run = 4.2 + rnd.next() * 1.4;
        const zm = z - run / 2;
        this.box(0.26, 2.0, run, wx, 1.0, zm, soot, true);
        this.box(0.3, 0.08, run, wx, 2.04, zm, coping, false);
        // A yard gate, and sometimes a bin out by it.
        const gz = z - 0.9;
        this.box(0.05, 1.8, 0.9, wx - side * 0.14, 0.92, gz, gate, false);
        if (rnd.next() < 0.6) {
          const bz = z - 1.9 - rnd.next() * 1.2;
          this.box(0.55, 1.05, 0.6, wx - side * 0.45, 0.52, bz, this.mat(binCols[Math.floor(rnd.next() * binCols.length)], 0.6), false);
        }
        // The back of the house: set back across its yard, two storeys and a slate roof, a lit window or not.
        const hx = wx + side * 2.6;
        const h = 6 + rnd.next() * 1.5;
        this.box(4.4, h, run - 0.1, hx, h / 2, zm, rnd.next() < 0.5 ? brick : soot, false);
        this.box(4.6, 0.5, run, hx, h + 0.25, zm, slate, false);
        for (const wy of [2.6, 4.9]) this.box(0.06, 0.9, 0.8, hx - side * 2.21, wy, zm + (rnd.next() - 0.5) * 1.2, rnd.next() < 0.35 ? glow : dark, false);
        // A drainpipe down the back.
        this.box(0.08, h, 0.08, hx - side * 2.24, h / 2, zm + run / 2 - 0.3, iron, false);
        z -= run;
      }
    }
    // Lamps on brackets down its length (emissive only: no extra lights for the shaders to be built for).
    for (const [i, lz] of [z0 - 7, z0 - 16].entries()) {
      const sx = i % 2 ? 1 : -1;
      const bx = ex.x + sx * (g - 0.3);
      this.box(0.5, 0.05, 0.05, bx - sx * 0.2, 3.85, lz, iron, false);
      this.box(0.22, 0.18, 0.22, bx - sx * 0.4, 3.6, lz, glow, false);
    }
    // Out the far end: another street across it, lit, the fronts of the far side facing you.
    const zf = z0 - depth - 4;
    this.box(14, 0.06, 4, ex.x, -0.03, z0 - depth - 2, this.mat('#4a4a4c', 0.95), false);
    this.box(14, 7.5, 0.4, ex.x, 3.75, zf - 0.2, brick, false);
    this.box(14.2, 0.6, 0.6, ex.x, 7.6, zf - 0.2, slate, false);
    for (let wx = ex.x - 6; wx <= ex.x + 6.01; wx += 2) {
      this.box(1.0, 1.3, 0.05, wx, 4.6, zf + 0.02, rnd.next() < 0.5 ? glow : dark, false);
      this.box(1.6, 2.2, 0.05, wx, 1.2, zf + 0.02, rnd.next() < 0.4 ? glow : dark, false);
    }
    // A lamp column on the far pavement, lighting it.
    this.box(0.12, 4.2, 0.12, ex.x + 1.2, 2.1, zf + 1.0, iron, false);
    this.box(0.4, 0.22, 0.4, ex.x + 1.2, 4.3, zf + 1.0, glow, false);
    // The street name on a small plate fixed to the corner, as British street names are: white, black lettering, a
    // thin black border, at head height on the building beside the lane, not a board on posts.
    const t = signTexture(name.replace(/^The /, '').toUpperCase(), '#f7f5ee', '#16181c', { w: 512, h: 112 });
    // On the street end of the lane's left-hand gable wall (1 m wide), so the plate is always on brick.
    const px = ex.x - (g - 0.16) - 0.34;
    const pz = z0 + 0.04;
    this.box(0.9, 0.22, 0.03, px, 2.55, pz - 0.02, this.mat('#16181c', 0.5), false);
    const plate = new THREE.Mesh(new THREE.PlaneGeometry(0.84, 0.17), new THREE.MeshStandardMaterial({ map: t, roughness: 0.6 }));
    plate.position.set(px, 2.55, pz);
    this.group.add(plate);
    this.building = prev;
  }

  /**
   * A back lane's own side (side streets, `District.backLane`): what you saw down the lane from the main road. Yards:
   * a 2 m brick wall on the building line with a timber gate into each yard, and the backs of the houses across
   * their yards behind it, two storeys under slate with drainpipes and a lit window here and there. Rear: the plain
   * back of a club or a shop, a tall sooty wall with a steel door, its notice over it and a bulkhead light.
   */
  /**
   * The town behind the street: a row of plain buildings well back from the frontage, so a gap between two of the
   * kit's buildings (a yard, a hoarding, a car park) shows more town behind it, not the sky's flat void. Left out
   * across a junction, where you look down the side street, and across a subway stairwell. Cheap: a few boxes in
   * two materials, merged with the rest of the level.
   */
  private backdrop(): void {
    if (this.level.deep) return;
    const prev = this.building;
    this.building = 'backdrop';
    // Far enough back to be clear of the deepest kit building (nothing to fight for the same pixels), and plain
    // colours: a library texture this far off shimmered on phones as the camera moved.
    const zf = this.back - 16;
    const rnd = new Rng(hash(`${this.level.id}:backdrop`));
    const mats = ['#6a4536', '#58392f', '#77695c', '#5d5853', '#6f4b3c'].map((c) => this.mat(c, 1));
    const roof = this.mat('#33363b', 1);
    const win = this.mat('#2b3039', 0.6);
    const lit = this.mat('#e8cf9a', 0.6, 0, { emissive: 0xd8b878, emissiveIntensity: 0.35 });
    const holes = this.level.exits.filter((e) => isJunction(e) || isSubwayStairs(this.level, e)).map((e) => e.x);
    // Ground behind the frontage, out to the backdrop: a gap between buildings showed the sky's colour as its floor.
    // Just under street level, so it never fights the street's own ground, and out past both ends.
    // Left open over subway stairwells (they go down behind the building line).
    const yard = this.mat('#4a4744', 1);
    const stairs = this.level.exits.filter((e) => isSubwayStairs(this.level, e)).map((e) => e.x).sort((a, b) => a - b);
    let gx = this.X0 - 12;
    for (const sx of [...stairs, Infinity]) {
      const end = Math.min(this.X1 + 12, sx - SUBWAY_GAP - 0.6);
      if (end > gx) this.box(end - gx, 0.1, this.back - zf + 10, (gx + end) / 2, -0.09, (this.back + zf - 10) / 2 - 0.4, yard, false);
      gx = sx + SUBWAY_GAP + 0.6;
    }
    let x = this.X0 - 6;
    while (x < this.X1 + 6) {
      const w = 6 + rnd.next() * 8;
      const xm = x + w / 2;
      if (!holes.some((hx) => Math.abs(hx - xm) < w / 2 + JUNCTION_GAP + 0.5)) {
        const h = 10 + rnd.next() * 9;
        const d = 8;
        // Each block a little back or forward of its neighbour, so no two faces share a plane.
        const zb = zf - d / 2 - rnd.next() * 1.2;
        this.box(w - 0.3, h, d, xm, h / 2, zb, mats[Math.floor(rnd.next() * mats.length)], false);
        this.box(w - 0.1, 0.4, d + 0.3, xm, h + 0.2, zb, roof, false);
        for (let fy = 3; fy < h - 1.5; fy += 3) for (let fx = x + 1.2; fx < x + w - 1; fx += 2.2) {
          if (rnd.next() < 0.35) continue;
          // Stood well off the wall so the two never fight for the same pixels.
          this.box(1.0, 1.3, 0.1, fx, fy, zb + d / 2 + 0.2, rnd.next() < 0.18 ? lit : win, false);
        }
      }
      x += w;
    }
    this.building = prev;
  }

  private buildBacks(backs: { x0: number; x1: number; kind: 'yards' | 'rear'; label: string }[]): void {
    const prev = this.building;
    this.building = 'lane';
    const z0 = this.back;
    const brick = this.mat('#7b4737', 0.92);
    dress(brick, 'Bricks005', { tint: '#7b4737' });
    const soot = this.mat('#5e3a2e', 0.92);
    dress(soot, 'Bricks005', { tint: '#5e3a2e' });
    const coping = this.mat('#8d8a84', 0.9);
    const slate = this.mat('#3a3d42', 0.8);
    const glow = this.mat('#ffe2a8', 0.4, 0, { emissive: 0xffd590, emissiveIntensity: 0.9 });
    const dark = this.mat('#1c1f24', 0.3, 0.1);
    const iron = this.mat('#17191c', 0.45, 0.5);
    const gate = this.mat('#3d2e22', 0.85);
    const steel = this.mat('#4a5058', 0.5, 0.6);
    for (const b of backs) {
      const rnd = new Rng(Math.round(b.x0 * 100) + 31);
      const w = b.x1 - b.x0;
      if (b.kind === 'rear') {
        const h = 7.5;
        this.box(w, h, 0.4, (b.x0 + b.x1) / 2, h / 2, z0 - 0.2, soot, true);
        this.box(w + 0.1, 0.25, 0.5, (b.x0 + b.x1) / 2, h + 0.12, z0 - 0.2, coping, false);
        const dx = b.x0 + w * (0.3 + rnd.next() * 0.4);
        this.box(1.0, 2.1, 0.08, dx, 1.05, z0 + 0.02, steel, false);
        this.box(0.25, 0.04, 0.06, dx + 0.3, 1.0, z0 + 0.08, iron, false);
        this.box(0.3, 0.16, 0.12, dx, 2.45, z0 + 0.06, glow, false);
        const t = signTexture(b.label, '#1a5e2a', '#ffffff', { w: 512, h: 128 });
        const plate = new THREE.Mesh(new THREE.PlaneGeometry(1.1, 0.28), new THREE.MeshStandardMaterial({ map: t, roughness: 0.6 }));
        plate.position.set(dx, 2.8, z0 + 0.03);
        this.group.add(plate);
        // A few small barred windows high up, and pipes.
        for (let x = b.x0 + 1.5; x < b.x1 - 1; x += 3 + rnd.next() * 2) this.box(0.8, 0.6, 0.05, x, 4.6 + rnd.next() * 1.5, z0 + 0.02, rnd.next() < 0.3 ? glow : dark, false);
        this.box(0.1, h, 0.1, b.x1 - 0.4, h / 2, z0 + 0.06, iron, false);
        continue;
      }
      // Yards: one per house, 4.2–5.6 m wide.
      let x = b.x0;
      while (x < b.x1 - 0.5) {
        const run = Math.min(b.x1 - x, 4.2 + rnd.next() * 1.4);
        const xm = x + run / 2;
        this.box(run, 2.0, 0.26, xm, 1.0, z0 - 0.13, soot, true);
        this.box(run, 0.08, 0.3, xm, 2.04, z0 - 0.13, coping, false);
        const gx = x + 0.6 + rnd.next() * (run - 1.8);
        this.box(0.9, 1.8, 0.05, gx + 0.45, 0.92, z0 + 0.01, gate, false);
        this.box(0.06, 0.04, 0.08, gx + 0.75, 1.0, z0 + 0.06, iron, false);
        // The back of the house, across its yard.
        const h = 6 + rnd.next() * 1.5;
        const hz = z0 - 2.6 - 2.2;
        this.box(run - 0.1, h, 4.4, xm, h / 2, hz, rnd.next() < 0.5 ? brick : soot, false);
        this.box(run, 0.5, 4.6, xm, h + 0.25, hz, slate, false);
        for (const wy of [2.6, 4.9]) this.box(0.8, 0.9, 0.06, xm + (rnd.next() - 0.5) * (run - 1.6), wy, hz + 2.21, rnd.next() < 0.35 ? glow : dark, false);
        this.box(0.08, h, 0.08, x + run - 0.3, h / 2, hz + 2.24, iron, false);
        // A rear extension (the kitchen) out into some yards.
        if (rnd.next() < 0.5) this.box(Math.min(2.4, run * 0.5), 2.8, 1.6, x + 1.4, 1.4, hz + 2.2 + 0.8, brick, false);
        x += run;
      }
    }
    this.building = prev;
  }

  private exitSign(ex: ExitDef, x: number, y: number, z: number): void {
    // No boards over doors: every shop and place has its own sign on its front, and the USE prompt says where a
    // door goes. Only the ends of a street get a street sign.
    if (ex.kind === 'door') return;
    const arrow = ex.kind === 'edge' ? (ex.side === 'left' ? '← ' : '') : '';
    const after = ex.kind === 'edge' && ex.side === 'right' ? ' →' : '';
    const t = signTexture(`${arrow}${ex.label}${after}`, '#16365a', '#ffffff', { w: 768, h: 128 });
    const mat = new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.35 });
    const text = new THREE.Mesh(new THREE.PlaneGeometry(1.8, 0.3), mat);
    text.position.set(x, y, z);
    this.group.add(text);
    this.exitSigns.push({ exit: ex, mat, text, locked: null });
  }

  private buildGate(id: string, x: number, z0: number, z1: number): void {
    const g = new THREE.Group();
    const steel = this.mat('#3a4048', 0.4, 0.8);
    const len = z1 - z0;
    this.box(0.08, 0.08, len, 0, 2.3, 0, steel, true, g);
    this.box(0.08, 0.08, len, 0, 0.2, 0, steel, true, g);
    for (let z = -len / 2; z <= len / 2 + 0.01; z += 0.14) this.box(0.035, 2.2, 0.035, 0, 1.2, z, steel, true, g);
    g.position.set(x, 0, (z0 + z1) / 2);
    this.group.add(g);
    // Fixed posts either side.
    this.box(0.15, 2.6, 0.15, x, 1.3, z0, steel);
    this.box(0.15, 2.6, 0.15, x, 1.3, z1, steel);
    this.gates.set(id, { mesh: g, lift: 0 });
  }

  private buildLever(id: string, x: number): void {
    const z = this.back + 0.07;
    this.box(0.5, 0.7, 0.14, x, 1.2, z, this.mat('#5a6a5a', 0.6, 0.5));
    const lamp = new THREE.MeshStandardMaterial({ color: 0x220000, emissive: 0xff2020, emissiveIntensity: 1 });
    this.box(0.08, 0.08, 0.04, x + 0.15, 1.45, z + 0.08, lamp, false);
    const pivot = new THREE.Group();
    pivot.position.set(x - 0.05, 1.2, z + 0.1);
    this.box(0.05, 0.45, 0.05, 0, 0.22, 0, this.mat('#c0c0c0', 0.3, 0.9), true, pivot);
    this.box(0.1, 0.1, 0.1, 0, 0.45, 0, this.mat('#b3121b', 0.4), true, pivot);
    pivot.rotation.z = 0.6;
    this.group.add(pivot);
    this.levers.set(id, { handle: pivot, lamp });
  }

  // ---- decoration and light ----------------------------------------------------------------

  private buildGraffiti(): void {
    const theme = this.level.theme;
    const density = themeProfile(theme).graffiti;
    if (!density) return;
    for (let x = this.level.bounds.minX + 2; x < this.level.bounds.maxX; x += density * (0.6 + this.rnd() * 0.8)) {
      const w = 1.4 + this.rnd() * 1.2;
      if (this.level.exits.some((e) => e.kind === 'door' && Math.abs(e.x - x) < w / 2 + 0.9)) continue;
      const m = new THREE.MeshStandardMaterial({ map: graffitiTexture(this.rnd), transparent: true, roughness: 0.9, depthWrite: false });
      this.panel(w, w / 2, x, 0.35 + w / 4 + this.rnd() * 0.25, m, 0.09);
    }
  }

  private buildLights(): void {
    const theme = this.level.theme;
    const g = this.group;
    const prof = themeProfile(theme);
    const indoor = !this.street && (prof.interior || prof.roofed);
    // The kit's colours are painted for plain daylight; at night they need a little more sky to read.
    const rig = this.lightRig;
    const hemi = new THREE.HemisphereLight(indoor ? 0x8a8070 : this.street ? 0x6f7a9c : 0x55607e, this.street ? 0x2a2420 : 0x14100c, indoor ? 1.1 : this.street ? 1.25 : 0.9);
    rig.add(hemi);
    const front = new THREE.DirectionalLight(0xffd2a8, indoor ? 0.6 : this.street ? 0.9 : 0.75);
    if (!indoor && !prof.interior) this.dayRig = { hemi, front, spill: null, hemiI: hemi.intensity, frontI: front.intensity, sunI: this.sun.intensity, sky: hemi.color.clone(), ground: hemi.groundColor.clone() };
    front.position.set(2, 3, 12);
    rig.add(front);
    // Shadow-casting light that follows the camera along the street.
    this.sun.position.set(-4, 12, 8);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(1024, 1024);
    // Just wider than the widest view (a landscape phone sees about 11 m of street): 28 m used to draw three
    // times the casters needed into the shadow map, at a third of the sharpness.
    this.sun.shadow.camera.left = -10;
    this.sun.shadow.camera.right = 10;
    this.sun.shadow.camera.top = 10;
    this.sun.shadow.camera.bottom = -6;
    this.sun.shadow.camera.near = 1;
    this.sun.shadow.camera.far = 40;
    this.sun.shadow.bias = -0.0008;
    rig.add(this.sun, this.sun.target);
    this.shadowLights.push(this.sun);

    if (this.street) {
      // Kit streets: the lamp posts are models in the plan, and the renderer's shared pool does the lighting.
      for (const l of this.level.lights) this.lampSpecs.push({ x: l.x, y: l.y, z: l.z, colour: l.colour, intensity: l.intensity, range: l.range ?? 12 });
      return;
    }
    for (const l of this.level.lights) {
      // Rooms are small and pale: their lamps run softer, so walls and paintwork don't burn out white.
      const power = l.intensity * (prof.interior ? 0.72 : 1);
      const light = new THREE.PointLight(l.colour, power, l.range ?? 12, 1.6);
      light.position.set(l.x, l.y, l.z);
      g.add(light);
      this.flicker.push({ light, base: power });
      if (prof.interior) {
        // Ceiling lampshade.
        this.cyl(0.01, 0.01, 0.4, l.x, 2.8, l.z, this.mat('#222'), 6);
        this.cyl(0.12, 0.25, 0.22, l.x, 2.5, l.z, this.mat('#f0e0c0', 0.8, 0, { emissive: l.colour, emissiveIntensity: 0.45 }), 16);
      } else if (theme === 'metro') {
        // A station draws its own strip lights (render/metroStation.ts).
      } else if (prof.roofed) {
        // Strip light hanging from the ceiling.
        this.box(1.4, 0.06, 0.2, l.x, Math.min(l.y + 0.6, 3.25), l.z, this.mat('#ffffff', 0.4, 0, { emissive: l.colour, emissiveIntensity: 1.1 }), false);
      } else {
        // Wall-mounted lamp bracket.
        const z = this.back + 0.05;
        const metal = this.mat('#1c1e22', 0.5, 0.6);
        this.box(0.08, 0.08, l.z - z, l.x, l.y + 0.25, (l.z + z) / 2, metal, false);
        this.box(0.4, 0.16, 0.5, l.x, l.y + 0.15, l.z, metal, false);
        this.box(0.34, 0.03, 0.42, l.x, l.y + 0.06, l.z, new THREE.MeshBasicMaterial({ color: l.colour }), false);
      }
    }
    if (STREET_THEMES.includes(theme)) {
      // Light spilling from the far side of the road.
      const spill = new THREE.PointLight(0xffb070, 8, 18, 1.6);
      spill.position.set((this.level.bounds.minX + this.level.bounds.maxX) / 2, 3, 9);
      g.add(spill);
      if (this.dayRig) this.dayRig.spill = spill;
    }
  }

  // ---- per frame -------------------------------------------------------------------------

  /**
   * The time of day outdoors (world/daylight.ts): by day a bright, cool-grey British sky and a white key light, the
   * lamps out; golden hour warms it; at night the lights as they were built. Rooms aren't touched.
   */
  setDaylight(d: Daylight): void {
    const r = this.dayRig;
    if (!r) return;
    const key = Math.round(d.sun * 200) * 1000 + Math.round(d.golden * 200) + Math.round(d.lamps * 200) * 1e6;
    if (key === this.dayKey) return;
    this.dayKey = key;
    r.hemi.intensity = r.hemiI * (1 + 0.55 * d.sun);
    r.hemi.color.copy(r.sky).lerp(DAY_SKY, d.sun * 0.85).lerp(GOLD_SKY, d.golden * 0.35);
    r.hemi.groundColor.copy(r.ground).lerp(DAY_GROUND, d.sun * 0.8);
    r.front.intensity = r.frontI * (1 + 0.5 * d.sun);
    r.front.color.copy(NIGHT_FRONT).lerp(DAY_FRONT, d.sun).lerp(GOLD_FRONT, d.golden * 0.6);
    this.sun.intensity = r.sunI * (1 + 1.6 * d.sun);
    this.sun.color.copy(NIGHT_SUN).lerp(DAY_SUN, d.sun).lerp(GOLD_FRONT, d.golden * 0.5);
    this.lampScale = 0.08 + 0.92 * d.lamps;
    if (r.spill) r.spill.intensity = 8 * this.lampScale;
  }

  update(dt: number, time: number, world: World, camX: number): void {
    for (const sp of this.spinners) sp.rotation.y = time * 0.25;
    this.metro?.update(dt);
    if (this.cellGate) {
      const g = this.cellGate;
      const want = world.progress.save.police.serving ? g.userData.shutX : g.userData.openX;
      g.position.x += (want - g.position.x) * Math.min(1, dt * 3);
    }
    for (const b of this.seamBlocks) b.group.visible = exitLocked(b.exit, world.progress);
    if (this.nightShutters.length) {
      const now = clockOf(world.progress);
      for (const sh of this.nightShutters) sh.group.visible = !isOpenAt(sh.area, now);
    }
    this.dressing?.update(time, camX);
    if (this.foreCars.length) {
      const pl = world.player.pos;
      for (const c of this.foreCars) fadeCar(c.car, pl.z < c.z - c.hz + 0.2 && Math.abs(pl.x - c.x) < c.hx + 0.6 ? 0.22 : 1, dt);
    }
    if (this.fadeWalls.length) {
      const px = world.player.pos.x;
      for (const w of this.fadeWalls) {
        const target = Math.abs(px - w.x) < 1.8 ? 0.08 : 0.45;
        w.mat.opacity += (target - w.mat.opacity) * Math.min(1, dt * 6);
      }
    }
    // Shadows follow the action.
    this.sun.position.set(camX - 4, 12, 8);
    this.sun.target.position.set(camX, 0, 0);

    for (const [i, f] of this.flicker.entries()) {
      if (themeProfile(this.level.theme).interior) continue;
      const n = Math.sin(time * 13.1 + i * 7) * Math.sin(time * 3.7 + i);
      f.light.intensity = f.base * this.lampScale * (n > 0.985 ? 0.45 : 1);
    }

    this.syncDynamic(world, time);
    this.updateWeather(time);

    // Gates slide up when open.
    for (const g of this.level.gates ?? []) {
      const v = this.gates.get(g.id);
      if (!v) continue;
      const target = world.isGateOpen(g) ? 2.4 : 0;
      v.lift += (target - v.lift) * Math.min(1, dt * 3);
      v.mesh.position.y = v.lift;
    }
    for (const l of this.level.levers ?? []) {
      const v = this.levers.get(l.id);
      if (!v) continue;
      const done = this.progress.has(l.sets);
      v.handle.rotation.z += ((done ? -0.6 : 0.6) - v.handle.rotation.z) * Math.min(1, dt * 8);
      v.lamp.emissive.setHex(done ? 0x20ff40 : 0xff2020);
    }
    for (const s of this.exitSigns) {
      const locked = exitLocked(s.exit, this.progress);
      if (locked === s.locked) continue;
      s.locked = locked;
      const label = locked ? `${s.exit.label} ✖` : s.exit.label;
      const arrowL = s.exit.kind === 'edge' && s.exit.side === 'left' ? '← ' : '';
      const arrowR = s.exit.kind === 'edge' && s.exit.side === 'right' ? ' →' : '';
      const t = signTexture(`${arrowL}${label}${arrowR}`, locked ? '#5a1414' : '#16365a', '#ffffff', { w: 768, h: 128 });
      s.mat.map?.dispose();
      s.mat.map = t;
      s.mat.emissiveMap = t;
      s.mat.needsUpdate = true;
    }

    // Mark whatever you can use right now, round the thing itself: a door's threshold, or the footprint of the
    // furniture or fitting it belongs to (the nearest one to its use spot), not the spot on the floor you stand.
    const it = world.interactable;
    if (!it) this.marker.hide();
    else {
      const bad = (it.kind === 'exit' && it.locked) || (it.kind === 'lever' && it.done) || (it.kind === 'container' && it.empty);
      if (it.kind === 'exit') this.marker.show(it.x, this.back + 0.3, 0.5, 0.24, bad, 'door');
      else if (it.kind === 'item' || (it.kind === 'seat' && it.up)) this.marker.hide();
      // Someone you could mug: a ring round their feet, red (it's a crime).
      else if (it.kind === 'mug') this.marker.show(it.x, it.z, 0.32, 0.26, true, 'person');
      // Someone with a job, or at the far end of yours: a ring round their feet.
      else if (it.kind === 'job' || it.kind === 'deal' || it.kind === 'addict') this.marker.show(it.x, it.z, 0.32, 0.26, false, 'person');
      else {
        const p = this.nearestProp(it.x, it.z);
        if (p) {
          const [hx, hz] = propHalf(p);
          this.marker.show(p.x, p.z, hx, hz, bad);
        } else this.marker.show(it.x, it.z, 0.3, 0.3, bad);
      }
    }
    this.marker.update(time);
  }

  /** How high whatever stands at (x, z) reaches: a ray down from just under a ceiling, skipping the marker. */
  private topRay = new THREE.Raycaster();
  /**
   * Heights already measured, by spot: the ray goes through every triangle of the merged meshes there (20–30 ms
   * on a busy street here), and the marker asks again each time it moves back to something. Forgotten when a prop
   * comes or goes.
   */
  private readonly tops = new Map<string, number | null>();
  private topAt(x: number, z: number): number | null {
    const key = `${x.toFixed(2)}:${z.toFixed(2)}`;
    const had = this.tops.get(key);
    if (had !== undefined) return had;
    const top = this.measureTop(x, z);
    this.tops.set(key, top);
    return top;
  }

  private measureTop(x: number, z: number): number | null {
    this.topRay.set(new THREE.Vector3(x, 2.3, z), new THREE.Vector3(0, -1, 0));
    this.topRay.far = 2.3;
    // Plain meshes near the point only: sprites need a camera to be hit, people move, and the marker is ours.
    const near: THREE.Object3D[] = [];
    const box = new THREE.Box3();
    this.group.traverse((o) => {
      const m = o as THREE.Mesh;
      if (!m.isMesh || (m as unknown as THREE.SkinnedMesh).isSkinnedMesh || !m.visible || o === this.marker.root) return;
      if (!m.geometry.boundingBox) m.geometry.computeBoundingBox();
      box.copy(m.geometry.boundingBox!).applyMatrix4(m.matrixWorld);
      if (x >= box.min.x - 0.01 && x <= box.max.x + 0.01 && z >= box.min.z - 0.01 && z <= box.max.z + 0.01) near.push(m);
    });
    try {
      for (const h of this.topRay.intersectObjects(near, false)) if (h.point.y > 0.08) return h.point.y;
    } catch {
      /* a mesh that can't be hit: fall back to the default height */
    }
    return null;
  }

  /** The furniture or fitting a use spot belongs to: the nearest solid thing to it, within reach. */
  private nearestProp(x: number, z: number): PropDef | null {
    let best: PropDef | null = null;
    let bd = 1.7;
    for (const p of this.level.props) {
      if (p.solid === false || p.kind === 'decor') continue;
      const [hx, hz] = propHalf(p);
      if (hx > 2.6 || hz > 2.6) continue;
      // Distance to its footprint, not its middle: a long counter is near along its whole front.
      const dx = Math.max(0, Math.abs(x - p.x) - hx);
      const dz = Math.max(0, Math.abs(z - p.z) - hz);
      const d = Math.hypot(dx, dz);
      if (d < bd) {
        bd = d;
        best = p;
      }
    }
    return best;
  }

  /** Keeps meshes for everything that comes and goes in the world in step with it. */
  private syncDynamic(world: World, time: number): void {
    const sync = <T extends { key: string }>(list: readonly T[], map: Map<string, THREE.Object3D>, make: (e: T) => THREE.Object3D, place: (m: THREE.Object3D, e: T) => void) => {
      const live = new Set<string>();
      for (const e of list) {
        live.add(e.key);
        let m = map.get(e.key);
        if (!m) {
          m = make(e);
          map.set(e.key, m);
          this.group.add(m);
        }
        place(m, e);
      }
      for (const [k, m] of map) {
        if (live.has(k)) continue;
        this.group.remove(m);
        disposeGroup(m);
        map.delete(k);
      }
    };
    // Cash on the floor: a small stack of notes or a few coins.
    sync(world.cash.map((c) => ({ ...c, key: `c:${c.key}` })), this.pickupMeshes, (c) => {
      // Money glows green on the floor, the notes turning over above it.
      const g = new THREE.Group();
      const notes = this.pickupMesh(c.amount >= 20 ? 'cash' : 'drop');
      const fx = pickupFx('#4fd16a', 0.34, c.x);
      g.add(fx.root, notes, fx.halo);
      g.userData = { fx, notes, halo: fx.halo };
      return g;
    }, (m, c) => {
      m.position.set(c.x, 0, c.z);
      const notes = m.userData.notes as THREE.Object3D;
      notes.position.y = 0.3 + Math.sin(time * 3 + c.x) * 0.06;
      notes.rotation.y = time * 1.8;
      (m.userData.halo as THREE.Object3D).position.y = notes.position.y;
      (m.userData.fx as PickupFx).update(time);
    });
    // Secrets are only a faint glint until you stand on them.
    sync(world.secrets.map((s) => ({ ...s, key: `s:${s.key}` })), this.secretMeshes, () => this.pickupMesh('secret'), (m, s) => {
      m.position.set(s.x, 0.3, s.z);
      m.rotation.y = time * 2;
      m.scale.setScalar(0.8 + Math.sin(time * 5) * 0.2);
    });
    // Items on the ground.
    sync(world.items, this.itemMeshes, (it) => {
      const m = this.groundItemMesh(it.stack.id, it.stack.colour);
      backThenFrontAll(m);
      m.userData.born = it.bornAt < 0 ? -99 : time;
      return m;
    }, (m, it) => {
      const age = Math.max(0, time - (m.userData.born as number));
      const bounce = age < 0.6 ? Math.abs(Math.sin(age * 10)) * (0.6 - age) * 0.5 : 0;
      m.position.set(it.x, bounce, it.z);
      const spin = m.userData.spin as THREE.Object3D | undefined;
      if (spin) {
        spin.rotation.y = time * 1.5;
        spin.position.y = 0.42 + Math.sin(time * 3 + it.x) * 0.05;
        const halo = m.userData.halo as THREE.Object3D | undefined;
        if (halo) halo.position.y = spin.position.y;
      }
      (m.userData.fx as PickupFx | undefined)?.update(time);
    });
    // Thrown weapons, spinning end over end.
    sync(world.projectiles, this.projMeshes, (p) => {
      const g = new THREE.Group();
      const w = buildWeaponMesh(p.weapon);
      w.position.y = -p.weapon.length / 2;
      g.add(w);
      return g;
    }, (m, p) => {
      m.position.set(p.x, p.y, p.z);
      m.rotation.z = -p.spin;
    });
    // Breakables: whole until smashed, then a pile of bits.
    for (const b of world.breakables) {
      let v = this.breakMeshes.get(b.def.id);
      if (!v) {
        v = this.breakableMesh(b.def.kind);
        v.whole.position.set(b.def.x, 0, b.def.z);
        v.debris.position.set(b.def.x, 0, b.def.z);
        this.group.add(v.whole, v.debris);
        this.breakMeshes.set(b.def.id, v);
      }
      v.whole.visible = !b.broken;
      v.debris.visible = b.broken;
      // A little shake when it takes a hit.
      if (!b.broken && b.hp < b.def.hp) v.whole.rotation.z = Math.sin(time * 40) * 0.01 * (b.def.hp - b.hp);
    }
    // The lock-up's door: shut and padlocked till it's opened, then up and in (searching it starts it), and stays up.
    if (this.lockup) {
      const lk = this.lockup;
      const def = this.level.containers?.find((c) => c.id === lk.id);
      const done = !!def && world.isSearched(def);
      const opening = done || world.searchingId === lk.id;
      // Opened on an earlier visit: already up. Opening now: up over LOCKUP_OPEN_SECONDS from when it started.
      if (!opening) lk.start = null;
      else if (lk.start === null) lk.start = done && world.searchingId !== lk.id && lk.t === 0 ? -Infinity : time;
      lk.t = opening && lk.start !== null ? Math.min(1, (time - lk.start) / LOCKUP_OPEN_SECONDS) : 0;
      const e = lk.t * lk.t * (3 - 2 * lk.t);
      lk.pivot.rotation.x = (Math.PI / 2) * 0.97 * e;
      lk.pivot.position.z = 0.03 - 0.35 * e;
      lk.padlock.visible = lk.t === 0;
      // The reward's there till it's taken; the strip light flickers on as the door lifts.
      lk.reward.visible = !done || lk.t < 1;
      (lk.light.material as THREE.MeshStandardMaterial).emissiveIntensity = lk.t > 0.3 ? (lk.t < 0.45 && Math.sin(time * 60) > 0 ? 0.2 : 1.4) : 0;
    }
    // A faint sparkle over anything not yet searched.
    for (const c of this.level.containers ?? []) {
      let m = this.containerMarks.get(c.id);
      if (!m) {
        m = new THREE.Mesh(new THREE.OctahedronGeometry(0.06), new THREE.MeshBasicMaterial({ color: c.requires ? 0xff8a3a : 0xfff2b0, transparent: true, opacity: 0.7 }));
        this.group.add(m);
        this.containerMarks.set(c.id, m);
      }
      const searched = world.isSearched(c);
      m.visible = !searched;
      if (!searched) {
        // Just over the thing itself (a skip's lip, a bin's lid, a wardrobe's top) and a hand's width in front of
        // it, never at a fixed chest height where a low skip left it hanging in the air against the wall.
        m.position.set(c.x, (CONTAINER_TOP[c.kind] ?? 1.0) + 0.18 + Math.sin(time * 2.5 + c.x) * 0.05, c.z + 0.25);
        m.rotation.y = time * 2;
        ((m as THREE.Mesh).material as THREE.MeshBasicMaterial).opacity = 0.35 + 0.35 * Math.max(0, Math.sin(time * 3 + c.x * 1.7));
      }
    }
  }

  /** A weapon lies on the floor; anything else floats as its icon with a rarity ring. */
  private groundItemMesh(id: string, colour?: string): THREE.Object3D {
    const def = itemDef(id);
    const g = new THREE.Group();
    const rarity = new THREE.Color(RARITY_COLOURS[def?.rarity ?? 'common']);
    // The glow: a turning ring flat on the floor, a pool of light, a faint column and drifting motes (pickupFx).
    const fx = pickupFx(rarity, 0.4, (id.length * 1.7) % 6.28);
    g.add(fx.root);
    g.userData.fx = fx;
    const wid = def?.weapon;
    if (wid && WEAPONS[wid]) {
      const w = buildWeaponMesh(WEAPONS[wid]);
      w.rotation.z = Math.PI / 2;
      w.rotation.y = 0.4;
      w.position.set(WEAPONS[wid].length / 2, 0.05, 0);
      g.add(w);
      // Centre it on the ring and rest it on the floor, whatever its shape.
      g.updateMatrixWorld(true);
      const b = new THREE.Box3().setFromObject(w);
      w.position.x -= (b.min.x + b.max.x) / 2;
      w.position.y += 0.01 - b.min.y;
      return g;
    }
    const spin = new THREE.Group();
    // Watches, phones, keys and sunglasses are modelled, and so are food, groceries, materials,
    // collectibles and quest items (by Game id): show the real thing turning over.
    const model = def ? (lootModel(id) ?? lootModel(def.icon)) : null;
    if (model) {
      model.rotation.x = 0.5;
      spin.add(model);
      g.add(spin);
      // The halo floats with the item but faces the camera, so it glows round it from any side.
      g.userData.halo = fx.halo;
      g.add(fx.halo);
      g.userData.spin = spin;
      return g;
    }
    const tex = new THREE.TextureLoader().load(itemIconUrl(id, colour));
    tex.colorSpace = THREE.SRGBColorSpace;
    // Flat: only one side of it ever faces the camera, so one pass draws it as three's two would.
    const card = new THREE.Mesh(new THREE.PlaneGeometry(0.42, 0.42), new THREE.MeshBasicMaterial({ map: tex, transparent: true, side: THREE.DoubleSide, depthWrite: false, forceSinglePass: true }));
    spin.add(card);
    g.add(spin);
    g.userData.halo = fx.halo;
    g.add(fx.halo);
    g.userData.spin = spin;
    return g;
  }

  private breakableMesh(kind: string): { whole: THREE.Object3D; debris: THREE.Object3D } {
    const whole = new THREE.Group();
    const debris = new THREE.Group();
    const wood = this.mat('#9a7a4e', 0.85);
    const B = (w: number, h: number, d: number, x: number, y: number, z: number, m: THREE.Material, parent: THREE.Object3D, rx = 0, rz = 0) => {
      const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), m);
      mesh.position.set(x, y, z);
      mesh.rotation.set(rx, 0, rz);
      mesh.castShadow = true;
      mesh.receiveShadow = true;
      parent.add(mesh);
      return mesh;
    };
    const splinters = (m: THREE.Material, n = 7) => {
      for (let i = 0; i < n; i++) B(0.08 + this.rnd() * 0.4, 0.03, 0.07, (this.rnd() - 0.5) * 0.9, 0.02 + this.rnd() * 0.04, (this.rnd() - 0.5) * 0.6, m, debris, 0, (this.rnd() - 0.5) * 0.3).rotation.y = this.rnd() * 3;
    };
    switch (kind) {
      case 'crate':
        B(0.75, 0.7, 0.65, 0, 0.35, 0, wood, whole);
        for (const y of [0.12, 0.58]) B(0.77, 0.08, 0.67, 0, y, 0, this.mat('#7a5a32', 0.9), whole);
        splinters(wood, 9);
        break;
      case 'pallet':
        for (let i = 0; i < 3; i++) B(0.8, 0.06, 0.6, 0, 0.06 + i * 0.14, 0, wood, whole);
        for (const dx of [-0.35, 0, 0.35]) B(0.08, 0.36, 0.6, dx, 0.18, 0, this.mat('#7a5a32', 0.9), whole);
        splinters(wood, 8);
        break;
      case 'chair':
        for (const [dx, dz] of [[-0.18, -0.18], [0.18, -0.18], [-0.18, 0.18], [0.18, 0.18]]) B(0.04, 0.45, 0.04, dx, 0.22, dz, this.mat('#5a3a20', 0.7), whole);
        B(0.44, 0.05, 0.44, 0, 0.47, 0, this.mat('#5a3a20', 0.7), whole);
        B(0.44, 0.45, 0.04, 0, 0.72, -0.2, this.mat('#5a3a20', 0.7), whole);
        B(0.4, 0.04, 0.4, 0, 0.5, 0, this.mat('#7a1e1e', 0.95), whole);
        splinters(this.mat('#5a3a20', 0.7), 6);
        break;
      case 'table':
        B(0.8, 0.05, 0.7, 0, 0.74, 0, this.mat('#4a2e18', 0.5), whole);
        for (const [dx, dz] of [[-0.34, -0.28], [0.34, -0.28], [-0.34, 0.28], [0.34, 0.28]]) B(0.05, 0.72, 0.05, dx, 0.36, dz, this.mat('#4a2e18', 0.5), whole);
        B(0.8, 0.05, 0.7, 0.1, 0.1, 0, this.mat('#4a2e18', 0.5), debris, 0, 0.25);
        splinters(this.mat('#4a2e18', 0.5), 4);
        break;
      case 'tv':
        B(0.6, 0.45, 0.45, 0, 0.6, 0, this.mat('#2a2a2a', 0.5), whole);
        B(0.5, 0.36, 0.01, 0, 0.6, 0.23, this.mat('#203028', 0.15, 0.3, { emissive: 0x405048, emissiveIntensity: 0.3 }), whole);
        B(0.7, 0.38, 0.5, 0, 0.19, 0, this.mat('#3a2a1a', 0.7), whole);
        B(0.6, 0.4, 0.45, 0, 0.2, 0.05, this.mat('#2a2a2a', 0.5), debris, 0.2, 0.3);
        B(0.7, 0.38, 0.5, 0, 0.19, -0.5, this.mat('#3a2a1a', 0.7), debris);
        break;
      case 'boxes':
        for (const [x, y, s] of [[-0.2, 0.2, 0.4], [0.22, 0.18, 0.36], [0, 0.58, 0.36]]) B(s, s, s, x, y, 0, this.mat('#b08a5a', 0.95), whole);
        for (let i = 0; i < 4; i++) B(0.4, 0.02, 0.35, (this.rnd() - 0.5) * 0.8, 0.02, (this.rnd() - 0.5) * 0.4, this.mat('#b08a5a', 0.95), debris).rotation.y = this.rnd() * 3;
        break;
      case 'window':
        B(1.2, 1.2, 0.06, 0, 1.4, 0, this.mat('#9ab0c8', 0.05, 0.3, { transparent: true, opacity: 0.45 }), whole);
        B(1.3, 0.08, 0.1, 0, 0.78, 0, this.mat('#e8e4d8', 0.6), whole);
        B(1.3, 0.08, 0.1, 0, 0.78, 0, this.mat('#e8e4d8', 0.6), debris);
        for (let i = 0; i < 10; i++) B(0.08 + this.rnd() * 0.1, 0.005, 0.06, (this.rnd() - 0.5) * 1.4, 0.005, (this.rnd() - 0.5) * 0.8, this.mat('#c8d8e8', 0.05, 0.4), debris).rotation.y = this.rnd() * 3;
        break;
      default: {
        // barrel
        const drum = new THREE.Mesh(new THREE.CylinderGeometry(0.3, 0.3, 0.9, 16), this.mat('#2a4a7a', 0.5, 0.5));
        drum.position.y = 0.45;
        drum.castShadow = true;
        whole.add(drum);
        const down = new THREE.Mesh(new THREE.CylinderGeometry(0.3, 0.3, 0.9, 16), this.mat('#2a4a7a', 0.6, 0.5));
        down.rotation.z = Math.PI / 2;
        down.position.set(0.2, 0.3, 0);
        debris.add(down);
      }
    }
    debris.visible = false;
    return { whole, debris };
  }

  private pickupMesh(kind: string): THREE.Object3D {
    const g = new THREE.Group();
    if (kind === 'cash') {
      const note = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.03, 0.14), new THREE.MeshStandardMaterial({ color: 0x7a5aa0, emissive: 0x3a2060, emissiveIntensity: 0.6 }));
      const note2 = note.clone();
      note2.position.y = 0.04;
      note2.rotation.y = 0.4;
      g.add(note, note2);
    } else if (kind === 'drop') {
      const m = new THREE.MeshStandardMaterial({ color: 0xd4af37, metalness: 0.9, roughness: 0.25, emissive: 0x6a5010, emissiveIntensity: 0.6 });
      for (let i = 0; i < 3; i++) {
        const c = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 0.02, 16), m);
        c.position.set((i - 1) * 0.05, i * 0.022, 0);
        g.add(c);
      }
    } else if (kind === 'food') {
      const box = new THREE.Mesh(new THREE.BoxGeometry(0.26, 0.12, 0.18), new THREE.MeshStandardMaterial({ color: 0xf0f0e8, emissive: 0x404040, emissiveIntensity: 0.5 }));
      const band = new THREE.Mesh(new THREE.BoxGeometry(0.27, 0.04, 0.19), new THREE.MeshStandardMaterial({ color: 0xc81e1e, emissive: 0x601010, emissiveIntensity: 0.5 }));
      g.add(box, band);
    } else {
      // Secret: a faint glint you have to notice.
      const glint = new THREE.Mesh(new THREE.OctahedronGeometry(0.08), new THREE.MeshBasicMaterial({ color: 0xfff6c0 }));
      g.add(glint);
    }
    g.traverse((o: THREE.Object3D) => {
      if (o instanceof THREE.Mesh) o.castShadow = true;
    });
    return g;
  }

  dispose(): void {
    this.buildSteps?.return();
    this.buildSteps = null;
    this.dressing?.dispose();
    this.kitView?.dispose();
    disposeGroup(this.group);
  }
}

/**
 * Rooms and shops in the low-poly look: every surface with a painted texture (plaster, boards, tiles,
 * brick, carpet) becomes its texture's average colour, flat-shaded like the street kits. Anything
 * carrying words or pictures that must be read (signs, glowing displays) keeps its texture, as do the
 * shared prop models, the characters and anything lit by its own map.
 */
const flatColour = new WeakMap<THREE.Texture, THREE.Color | null>();
function averageColour(t: THREE.Texture): THREE.Color | null {
  if (flatColour.has(t)) return flatColour.get(t)!;
  let out: THREE.Color | null = null;
  const img = t.image as (CanvasImageSource & { width: number; height: number }) | undefined;
  if (img && img.width && typeof document !== 'undefined') {
    const c = document.createElement('canvas');
    c.width = c.height = 8;
    const g = c.getContext('2d', { willReadFrequently: true });
    if (g) {
      g.drawImage(img, 0, 0, 8, 8);
      const d = g.getImageData(0, 0, 8, 8).data;
      let r = 0;
      let gg = 0;
      let b = 0;
      for (let i = 0; i < d.length; i += 4) {
        r += d[i];
        gg += d[i + 1];
        b += d[i + 2];
      }
      const n = d.length / 4;
      out = new THREE.Color().setRGB(r / n / 255, gg / n / 255, b / n / 255, THREE.SRGBColorSpace);
    }
  }
  flatColour.set(t, out);
  return out;
}

function flattenTextures(root: THREE.Object3D): void {
  const done = new Set<THREE.Material>();
  root.traverse((o: THREE.Object3D) => {
    const mesh = o as THREE.Mesh;
    if (!mesh.isMesh || o.userData.shared) return;
    for (const m of Array.isArray(mesh.material) ? mesh.material : [mesh.material]) {
      const sm = m as THREE.MeshStandardMaterial;
      if (done.has(sm) || !sm.isMeshStandardMaterial || !sm.map || sm.emissiveMap || sm.userData.keepMap || sm.map.userData.text) continue;
      if (!(sm.map as THREE.CanvasTexture).isCanvasTexture) continue;
      const avg = averageColour(sm.map);
      if (!avg) continue;
      done.add(sm);
      sm.color.multiply(avg);
      sm.map.dispose();
      sm.map = null;
      sm.needsUpdate = true;
    }
  });
}

/** A lit room seen through a window: warm light, a lampshade glow, curtains each side. */
function litWindowTexture(rnd: () => number): THREE.CanvasTexture {
  const atlas = textureImage('street/windows');
  if (atlas) {
    // A lit room from the window atlas (its middle square); four draws, as the canvas version makes.
    const lit: WindowCell[] = ['lit_warm', 'lit_warm2_curtains', 'lit_cream_blinds', 'lit_amber_curtains'];
    const kind = lit[Math.floor(rnd() * 4)];
    rnd();
    rnd();
    rnd();
    const [sx, sy, sw] = windowCell(kind);
    const [c, g] = canvas(128, 128);
    g.drawImage(atlas, sx, sy + 40, sw, 128, 0, 0, 128, 128);
    const t = toTexture(c);
    const nAtlas = textureImage('street/windows_n');
    const nc = nAtlas ? flatNormalCanvas(128, 128) : null;
    if (nc && nAtlas) {
      nc.getContext('2d')!.drawImage(nAtlas, sx, sy + 40, sw, 128, 0, 0, 128, 128);
      t.userData.normalImage = nc;
    }
    return t;
  }
  const [c, g] = canvas(128, 128);
  const warm = ['#ffb24a', '#ffcf7a', '#f6e2b0', '#9ab8ff'][Math.floor(rnd() * 4)];
  const grad = g.createRadialGradient(40 + rnd() * 48, 50, 4, 64, 64, 90);
  grad.addColorStop(0, '#ffffff');
  grad.addColorStop(0.25, warm);
  grad.addColorStop(1, '#3a2410');
  g.fillStyle = grad;
  g.fillRect(0, 0, 128, 128);
  g.fillStyle = 'rgba(40,20,10,0.85)';
  g.fillRect(0, 0, 22 + rnd() * 12, 128);
  g.fillRect(128 - 22 - rnd() * 12, 0, 40, 128);
  g.fillStyle = 'rgba(0,0,0,0.6)';
  g.fillRect(62, 0, 4, 128);
  g.fillRect(0, 62, 128, 4);
  return toTexture(c);
}

function hash(s: string): number {
  let h = 2166136261;
  for (let i = 0; i < s.length; i++) h = Math.imul(h ^ s.charCodeAt(i), 16777619);
  return h >>> 0;
}

/** A door that leads somewhere worth a sign: a business, a club, or a route the story opens. */
export function isPoiExit(ex: ExitDef): boolean {
  // Someone's front door: the agent's board outside says whether it's for sale or let.
  if (ex.to === 'property') return false;
  if (ex.shop || ex.requires || ex.requiresAll?.length) return true;
  return /^(Into |Upstairs: |Through |Walkway |Down to )/.test(ex.label);
}
