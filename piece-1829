import * as THREE from 'three';
/**
 * Fixed scenes for the visual tests. `?shot=<name>` builds one of these, runs
 * it for an exact number of frames on a fixed clock with fixed random numbers,
 * then sets `window.__shot.ready` so the test runner can take its picture.
 *
 * Nothing here runs in a normal game, and a shot page uses a blank in-memory
 * save (see deterministic.ts), so it can't touch a real one.
 */
import type { Game } from '../Game';
import { createCharacter, emptyAllocation, type PlayerCharacter } from '../character/Character';
import { defaultAppearance } from '../character/Appearance';
import { Progress, newSave, type AreaId } from '../progress/Progress';
import type { TrainingMode, TrainingOpponent } from '../core/TrainingMode';
import type { GameButton } from '../input/InputManager';
import { reseed } from './deterministic';
import { LEVELS } from '../world/levels';
import type { ShotName } from './shotList';
import { BIKE_LIST } from '../property/catalogue';
import { buyBike, mountBike, takeOutBike } from '../property/state';

/** The private parts of Game the scenes drive. Kept here so Game itself stays closed to everything else. */
interface Internals {
  character: PlayerCharacter | null;
  progress: Progress | null;
  mode: TrainingMode | null;
  training: { mode: TrainingOpponent; archetype: string; primary: string; secondary: string | null };
  input: { pressFromTouch(b: GameButton): void; touch: { moveX: number; moveZ: number } };
  showMainMenu(): void;
  openCreator(mode: 'new' | 'edit'): void;
  startTraining(): void;
  enterArea(area: AreaId, entry: string): void;
  world: { player: { pos: { x: number; z: number }; equipWeapon(id: string): void }; items: { key: string; stack: { uid: string; id: string; qty: number }; x: number; z: number; bornAt: number }[] } | null;
}

type SceneFn = (game: Game, g: Internals) => void;

function hero(g: Internals): PlayerCharacter {
  const c = createCharacter({ name: 'Shot', appearance: defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() });
  g.character = c;
  return c;
}

function training(game: Game, g: Internals, opponent: TrainingOpponent, settle = 90): void {
  hero(g);
  g.training.mode = opponent;
  g.startTraining();
  game.advance(settle);
}

function press(game: Game, g: Internals, b: GameButton, frames: number): void {
  g.input.pressFromTouch(b);
  game.advance(frames);
}

function story(game: Game, g: Internals, area: AreaId, entry: string, frames = 120): void {
  g.progress = new Progress(newSave(hero(g)));
  // &calm=1: the area's fights already done, so a picture can be taken anywhere along it without a fight's lock.
  if (new URLSearchParams(location.search).get('calm')) for (const e of LEVELS[area].encounters) g.progress.save.flags[`cleared:${area}:${e.id}`] = true;
  // &clock=HH:MM: the town's clock (world/clock.ts), to see the street at that time of day.
  const hhmm = /^(\d{1,2}):(\d{2})$/.exec(new URLSearchParams(location.search).get('clock') ?? '');
  if (hhmm) g.progress.save.clock = Number(hhmm[1]) * 60 + Number(hhmm[2]);
  g.enterArea(area, entry);
  game.advance(frames);
}

function district(game: Game, g: Internals, area: string): void {
  const lvl = (LEVELS as Record<string, { entries: { id: string }[] }>)[area];
  if (!lvl) throw new Error(`no area ${area}`);
  // &x=<metres>: start there instead (the camera needs the frames after the move to catch up).
  const at = new URLSearchParams(location.search).get('x');
  story(game, g, area as AreaId, lvl.entries[0].id, at ? 10 : 150);
  if (at && g.world) {
    g.world.player.pos.x = Number(at);
    game.advance(200);
  }
}

/** A generated town's street, seen from a quiet stretch a little way in. */
function townStreet(game: Game, g: Internals, area: AreaId): void {
  story(game, g, area, 'left', 10);
  if (g.world) g.world.player.pos.x = 14;
  game.advance(200);
}

// Scenes outside SHOT_NAMES (area, viewing) are for looking by hand, not the visual tests.
export const SHOTS: Record<ShotName, SceneFn> & Record<string, SceneFn> = {
  menu: (game, g) => {
    g.showMainMenu();
    game.advance(60);
  },
  stance: (game, g) => {
    training(game, g, 'stand');
    // &act=<activity>: the player doing a training activity (gym gear in hand), for checking by eye.
    const act = new URLSearchParams(location.search).get('act');
    if (act && g.mode) {
      g.mode.player.activity = act;
      game.advance(Number(new URLSearchParams(location.search).get('frames') ?? 150));
    }
  },
  jab: (game, g) => {
    training(game, g, 'stand');
    press(game, g, 'lp', 7);
  },
  cross: (game, g) => {
    training(game, g, 'stand');
    press(game, g, 'hp', 12);
  },
  kick: (game, g) => {
    training(game, g, 'stand');
    press(game, g, 'hk', 14);
  },
  blocked: (game, g) => {
    training(game, g, 'block');
    press(game, g, 'hp', 14);
  },
  spar: (game, g) => training(game, g, 'spar', 300),
  // ?shot=ride&bike=<id>&at=<x>&go=<frames riding right>, or &geton=<frames> (the leg swing), or &getoff=<frames>:
  // riding a bike or scooter, for checking by eye.
  ride: (game, g) => {
    const q = new URLSearchParams(location.search);
    const id = q.get('bike') ?? BIKE_LIST[0].id;
    const at = Number(q.get('at') ?? 8);
    g.progress = new Progress(newSave(hero(g)));
    g.progress.save.cash.bank = 1e6;
    g.progress.save.bank ??= "califax";
    buyBike(g.progress, id, BIKE_LIST.find((b) => b.id === id)!.colours[0]);
    const uid = g.progress.save.property.bikes[0].uid;
    takeOutBike(g.progress, uid);
    Object.assign(g.progress.save.property.bikeOut!, { area: 'estate', x: at, z: -0.9 });
    const geton = q.get('geton');
    if (!geton) mountBike(g.progress, 'estate');
    g.enterArea('estate', 'home');
    const gi = g as unknown as { world: { player: { pos: { x: number; z: number } } }; mountParkedBike(): void; dismount(reason?: string): void };
    gi.world.player.pos.x = at;
    gi.world.player.pos.z = -0.7;
    game.advance(30);
    if (geton) {
      gi.mountParkedBike();
      game.advance(Number(geton));
      return;
    }
    const go = Number(q.get('go') ?? 0);
    if (go) {
      g.input.touch.moveX = 1;
      game.advance(go);
      g.input.touch.moveX = 0;
    }
    const off = q.get('getoff');
    if (off) {
      game.advance(90);
      gi.dismount();
      game.advance(Number(off));
    }
  },
  group: (game, g) => training(game, g, 'group', 240),
  home: (game, g) => story(game, g, 'home', 'start'),
  estate: (game, g) => story(game, g, 'estate', 'home'),
  // The rest of the phase 3 street: terrace, the first fight under the tower, the garages, the boxing club.
  estate_terrace: (game, g) => {
    story(game, g, 'estate', 'home', 10);
    if (g.world) g.world.player.pos.x = 9;
    game.advance(240);
  },
  estate_fight: (game, g) => {
    story(game, g, 'estate', 'home', 10);
    if (g.world) g.world.player.pos.x = 20;
    game.advance(260);
  },
  estate_garages: (game, g) => story(game, g, 'estate', 'subway'),
  subway_stairs: (game, g) => story(game, g, 'subway', 'estate'),
  estate_gym: (game, g) => story(game, g, 'estate', 'boxing'),
  // One picture per district, from its first entrance, for the city rebuild.
  // The long street: the line between two districts (before and after walking over it), and shops you can see into.
  seam: (game, g) => story(game, g, 'estate', 'right', 200),
  seam_crossed: (game, g) => {
    story(game, g, 'estate', 'right', 60);
    const live = g as unknown as { world: unknown; crossSeam(w: unknown, to: AreaId, entry: string): void };
    live.crossSeam(live.world, 'high_street', 'left');
    game.advance(200);
  },
  high_shops: (game, g) => {
    story(game, g, 'high_street', 'left', 10);
    if (g.world) g.world.player.pos.x = 44;
    game.advance(240);
  },
  city_shops: (game, g) => {
    story(game, g, 'city', 'left', 10);
    if (g.world) g.world.player.pos.x = 40;
    game.advance(240);
  },
  // One street from each generated town east of Hale House.
  town1_quay: (game, g) => townStreet(game, g, 't1d3'),
  town2_works: (game, g) => townStreet(game, g, 't2d2'),
  town3_plaza: (game, g) => townStreet(game, g, 't3d2'),
  town4_suburb: (game, g) => townStreet(game, g, 't4d1'),
  town5_terraces: (game, g) => townStreet(game, g, 't5d2'),
  town6_strip: (game, g) => townStreet(game, g, 't6d2'),
  mall: (game, g) => district(game, g, 'mall'),
  hq: (game, g) => district(game, g, 'hq'),
  high_street: (game, g) => district(game, g, 'high_street'),
  city: (game, g) => district(game, g, 'city'),
  // Interiors in the low-poly look.
  inside_pub: (game, g) => district(game, g, 'pub'),
  inside_shop: (game, g) => district(game, g, 'clothes_shop'),
  inside_pawn: (game, g) => district(game, g, 'pawn_shop'),
  /** `?shot=area&id=<area id>`: any area from its first entry (an interior, a shop, a district). */
  area: (game, g) => district(game, g, new URLSearchParams(location.search).get('id') ?? 'home'),
  /** `?shot=viewing&id=<property id>`: a property's inside, as a viewing. */
  viewing: (game, g) => {
    g.progress = new Progress(newSave(hero(g)));
    g.progress.save.portfolio.inside = new URLSearchParams(location.search).get('id') ?? 'h_hollins_27';
    g.enterArea('property' as AreaId, (LEVELS as Record<string, { entries: { id: string }[] }>).property.entries[0].id);
    game.advance(150);
  },
  industrial: (game, g) => district(game, g, 'industrial'),
  residential: (game, g) => district(game, g, 'residential'),
  precinct: (game, g) => district(game, g, 'precinct'),
  nightlife: (game, g) => district(game, g, 'nightlife'),
  docks: (game, g) => district(game, g, 'docks'),
  market: (game, g) => district(game, g, 'market'),
  ind_estate: (game, g) => district(game, g, 'ind_estate'),
  alleys: (game, g) => district(game, g, 'alleys'),
  // Every modelled prop: weapons and loot on the ground, a crowbar in hand, the estate dumpster behind.
  props: (game, g) => {
    story(game, g, 'residential', 'right', 10);
    const w = g.world;
    if (!w) return;
    w.player.pos.x = 70;
    w.player.equipWeapon('crowbar');
    const lay = ['w_hammer', 'w_crowbar', 'w_wrench', 'w_baseball_bat', 'w_pipe', 'watch_gold', 'sunglasses', 'phone_cheap', 'lockup_key'];
    lay.forEach((id, i) => w.items.push({ key: `shot_${i}`, stack: { uid: '', id, qty: 1 }, x: 66 + i * 0.85, z: 0.9, bornAt: -999 }));
    game.advance(120);
  },
  // The character creator with the new bodies: the body tab, then the face tab with its detail sliders.
  creator: (game, g) => {
    g.openCreator('new');
    game.advance(30);
  },
  creator_face: (game, g) => {
    g.openCreator('new');
    game.advance(5);
    const tab = [...document.querySelectorAll<HTMLButtonElement>('.creator-tabs .tab')].find((b) => b.textContent === 'Face');
    tab?.click();
    game.advance(30);
  },
};

interface ShotState {
  ready: boolean;
  scene: string;
  error?: string;
}

/** For picking things out of a shot from the console: what's drawn at a point on the screen. */
function exposePicker(game: Game): void {
  (window as unknown as { __game: Game }).__game = game;
  void import('../items/jewellery').then((m) => ((window as unknown as { __jewels: unknown }).__jewels = m.JEWEL_LIST));
  // The Metro's timetable, for shots of a train coming in, standing and leaving.
  void import('../travel/metro').then((m) => ((window as unknown as { __metro: unknown }).__metro = m));
  (window as unknown as { __pick: (x: number, y: number) => string[] }).__pick = (x, y) => {
    const r = (game as unknown as { renderer: { cameraRig: { camera: THREE.Camera }; scene: THREE.Scene } }).renderer;
    const rc = new THREE.Raycaster();
    rc.setFromCamera(new THREE.Vector2((x / innerWidth) * 2 - 1, 1 - (y / innerHeight) * 2), r.cameraRig.camera);
    return rc.intersectObjects(r.scene.children, true).filter((h: THREE.Intersection) => h.point.z < 2.2 && h.object.visible && (h.object as THREE.Mesh).isMesh).slice(0, 4).map((h: THREE.Intersection) => {
      const names: string[] = [];
      for (let o: THREE.Object3D | null = h.object; o; o = o.parent) if (o.name) names.push(o.name);
      return `${h.object.type}:${names.join(' < ')} @ ${h.point.x.toFixed(2)},${h.point.y.toFixed(2)},${h.point.z.toFixed(2)}`;
    });
  };
}

export function runShot(game: Game, name: string): void {
  exposePicker(game);
  const out: ShotState = { ready: false, scene: name };
  (window as unknown as { __shot: ShotState }).__shot = out;
  const scene = (SHOTS as Record<string, SceneFn | undefined>)[name];
  try {
    if (!scene) throw new Error(`No such shot: ${name}. Known: ${Object.keys(SHOTS).join(', ')}`);
    reseed();
    scene(game, game as unknown as Internals);
    // &x=<metres>: walk the player (and camera) to that point along the street.
    const at = new URLSearchParams(location.search).get('x');
    const gi = game as unknown as Internals;
    if (at && gi.world) {
      gi.world.player.pos.x = Number(at);
      game.advance(120);
    }
  } catch (e) {
    out.error = (e as Error).message;
    console.error(e);
  }
  // Fonts change the menus' layout; wait for them so every picture has the same text.
  // A training activity's gym gear (&act=) needs the gym pack loaded before the last frame.
  const gear = new URLSearchParams(location.search).get('act') ? import('../render/props/GymLibrary').then((m) => m.loadGym()) : Promise.resolve();
  void Promise.all([document.fonts.ready, gear]).then(() => {
    game.advance(new URLSearchParams(location.search).get('act') ? 30 : 1);
    out.ready = true;
  });
}
