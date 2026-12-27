/**
 * Up and down (Living World, Stage D): places reached by stairs from somewhere you already go.
 *
 * - The cellar under Weatherspoons: kegs and stock, Ray's float hidden down there, and now and then two lads
 *   helping themselves.
 * - Ray's spare room, up the stairs from the bar: a bed for the night away from home (`ROOM_PRICE`).
 * - The roof of No Chance Parking, up the stair core at the end of level 3: the whole town at your feet, a bench,
 *   something stashed by the plant, and lads up there drinking some nights.
 *
 * `addUpAndDown` puts the stairs into the places they go from. Each way back puts you at the stairs you came by.
 */
import type { LevelDef, PropDef } from './LevelTypes';
import { FURNITURE } from '../property/catalogue';
import { deepRoom } from './rooms';
import { D } from './roomDecor';

/** A night in Ray's spare room. */
export const ROOM_PRICE = 15;
/** The name you need on the High Street (progress/reputation.ts) before Ray lets you upstairs, and down the cellar. */
export const ROOM_REP = 15;
export const CELLAR_REP = 40;
/** How often lads are in the cellar, and up on the roof. */
export const CELLAR_CHANCE = 0.3;
export const ROOF_CHANCE = 0.5;

const ROOM = { minZ: -1.6, maxZ: 1.4 };
const F = (item: string, x: number, z: number, extra: Partial<PropDef> = {}): PropDef => ({ kind: 'furniture', item, x, z, size: FURNITURE[item].size, colour: extra.colour ?? FURNITURE[item].colours[0], solid: FURNITURE[item].mount === 'floor', wallY: FURNITURE[item].wallY, ...extra });

/** Where the stairs are in the places they leave from. */
export const PUB_CELLAR_X = 35.2;
export const PUB_UPSTAIRS_X = 18.7;
export const ROOF_STAIRS_X = 77.2;

const pubCellar: LevelDef = {
  id: 'pub_cellar',
  name: 'The cellar',
  district: 'High Street',
  theme: 'basement',
  bounds: { minX: 0, maxX: 16, ...ROOM },
  entries: [{ id: 'stairs', x: 1.6, z: -0.6, facing: 1 }],
  exits: [{ id: 'up_stairs', kind: 'door', x: 1.0, z: -1.6, to: 'pub', toEntry: 'cellar', label: 'Up the stairs to the bar' }],
  facades: [{ kind: 'basement', x0: 0, x1: 16, label: 'CELLAR', flags: ['cellar'] }],
  props: [
    // Kegs on their racks along the back wall, the gas and the lines going up; stock stacked by the far wall.
    D('kegRack', 4.4, -1.15),
    D('kegRack', 7.2, -1.15),
    { kind: 'drum', x: 9.4, z: -1.3 },
    D('storageRack', 12.0, -1.2),
    D('milkCrate', 14.6, -1.3),
    D('cardboardBox', 15.2, 0.9),
    { kind: 'crates', x: 10.6, z: 1.0 },
    { kind: 'pallets', x: 14.2, z: 4.6 },
    D('kegRack', 6.0, 4.9),
  ],
  pickups: [
    { id: 'float', kind: 'secret', x: 15.4, z: -1.5, label: 'Behind the stock: Ray’s float tin', reward: { cash: 60 } },
    { id: 'crisps', kind: 'item', item: 'meal_deal', x: 8.4, z: 0.4 },
  ],
  containers: [{ id: 'stock', kind: 'crate', x: 13.4, z: 0.6, label: 'Go through the stock boxes', loot: 'bin' }],
  encounters: [
    {
      // Two lads in through the drop hatch, helping themselves to the lager.
      id: 'cellar_thieves', triggerX: 7, optional: true, chance: CELLAR_CHANCE,
      waves: [{ enemies: [{ archetype: 'casual' }, { archetype: 'hooded' }] }],
      reward: { cash: 40, xp: 120 },
    },
  ],
  lights: [
    { x: 3.5, y: 2.8, z: -0.6, colour: 0xffd8a0, intensity: 7, range: 7 },
    { x: 9.0, y: 2.8, z: -0.4, colour: 0xffe2b0, intensity: 8, range: 7 },
    { x: 14.0, y: 2.8, z: -0.4, colour: 0xffc890, intensity: 6, range: 7 },
  ],
  weather: 'indoors',
  objective: 'Ray’s cellar: kegs, stock and the drop hatch to the street',
};

const pubRoom: LevelDef = {
  id: 'pub_room',
  name: 'Ray’s spare room',
  district: 'High Street',
  theme: 'pub',
  bounds: { minX: 0, maxX: 9, ...ROOM },
  entries: [{ id: 'stairs', x: 1.6, z: -0.6, facing: 1 }],
  exits: [{ id: 'down_stairs', kind: 'door', x: 1.0, z: -1.6, to: 'pub', toEntry: 'upstairs', label: 'Down the stairs to the bar' }],
  facades: [{ kind: 'interior', x0: 0, x1: 9, label: 'THE ROOM UPSTAIRS', colour: '#4a3a2e' }],
  props: [
    F('bed_double', 5.6, -0.95, { colour: '#6a2a24' }),
    F('bedside', 7.4, -1.4),
    F('armchair', 3.2, -1.45, { colour: '#4a3a2a' }),
    F('rug_long', 5.0, 0.4, { colour: '#5a3a2a', solid: false }),
    F('painting', 4.2, -2.0, { wallY: 1.8 }),
    F('wall_light', 7.4, -2.0, { wallY: 1.9 }),
    { kind: 'tv', x: 8.4, z: 4.8 },
  ],
  stations: [{ id: 'pub_room', x: 5.6, z: 0.25, label: `Kip here tonight (£${ROOM_PRICE}, to Ray)` }],
  pickups: [],
  encounters: [],
  lights: [
    { x: 3.0, y: 2.6, z: -0.4, colour: 0xffc890, intensity: 6, range: 7 },
    { x: 7.0, y: 2.6, z: -0.4, colour: 0xffd8a0, intensity: 6, range: 7 },
  ],
  weather: 'indoors',
  objective: 'Ray’s spare room: a bed for the night, cash to Ray',
};

const roof: LevelDef = {
  id: 'car_park_roof',
  name: 'The roof',
  district: 'Multi-storey',
  theme: 'rooftop',
  bounds: { minX: 0, maxX: 40, minZ: -1.8, maxZ: 1.8 },
  entries: [{ id: 'stairs', x: 3.2, z: -0.6, facing: 1 }],
  exits: [{ id: 'down_stairs', kind: 'door', x: 2.6, z: -1.8, to: 'car_park', toEntry: 'roof_stairs', label: 'Down the stairs to level 3' }],
  // The stair core at the near end, then the parapet and the town beyond.
  facades: [{ kind: 'roof', x0: 0, x1: 40, label: 'NO CHANCE PARKING' }],
  props: [
    D('airConUnit', 9.0, -1.4),
    D('airConUnit', 10.4, -1.4),
    { kind: 'drum', x: 16.0, z: -1.45 },
    { kind: 'pallets', x: 21.0, z: -1.3 },
    // A bench someone carried up, looking out over the front.
    { kind: 'bench', x: 28.0, z: -1.45, size: [0.9, 0.25] },
    D('airConUnit', 35.0, -1.4),
    D('cardboardBox', 37.6, -1.45),
  ],
  pickups: [
    { id: 'plant_stash', kind: 'secret', x: 11.8, z: -1.6, label: 'Taped under the air con unit', reward: { cash: 150, items: ['energy_drink'] } },
    { id: 'cans', kind: 'item', item: 'energy_drink', x: 30.0, z: 0.8 },
  ],
  containers: [{ id: 'roof_boxes', kind: 'crate', x: 37.6, z: -0.6, label: 'Search the boxes', loot: 'bin' }],
  encounters: [
    {
      // Lads up here with a crate of cans and a speaker: they don't like company.
      id: 'roof_lads', triggerX: 18, optional: true, chance: ROOF_CHANCE,
      waves: [{ enemies: [{ archetype: 'brawler' }, { archetype: 'casual' }] }, { enemies: [{ archetype: 'tooled', weapon: 'crowbar' }] }],
      reward: { cash: 70, xp: 200 },
    },
  ],
  lights: [
    { x: 4, y: 3.2, z: 0.2, colour: 0xffd8a0, intensity: 6, range: 9 },
    { x: 22, y: 3.6, z: 0.4, colour: 0xe8f0ff, intensity: 5, range: 12 },
  ],
  weather: 'clear',
  objective: 'The roof: the whole town at your feet',
};

export const UP_AND_DOWN: Record<'pub_cellar' | 'pub_room' | 'car_park_roof', LevelDef> = {
  pub_cellar: deepRoom(pubCellar),
  pub_room: deepRoom(pubRoom),
  car_park_roof: roof,
};

/** The stairs into these from where they go from (called once the levels are built). */
export function addUpAndDown(levels: Record<string, LevelDef>): void {
  const add = (area: string, exit: LevelDef['exits'][number], entry: LevelDef['entries'][number]) => {
    const l = levels[area];
    if (!l) return;
    if (!l.exits.some((e) => e.id === exit.id)) l.exits.push(exit);
    if (!l.entries.some((e) => e.id === entry.id)) l.entries.push(entry);
  };
  add('pub', { id: 'cellar_stairs', kind: 'door', x: PUB_CELLAR_X, z: -1.6, to: 'pub_cellar', toEntry: 'stairs', label: 'Down the stairs to the cellar', rep: { district: 'High Street', min: CELLAR_REP }, lockedText: 'Staff only. Ray lets people he trusts down there: get yourself respected on the High Street.' }, { id: 'cellar', x: PUB_CELLAR_X - 0.6, z: -0.7, facing: -1 });
  add('pub', { id: 'upstairs_stairs', kind: 'door', x: PUB_UPSTAIRS_X, z: -1.6, to: 'pub_room', toEntry: 'stairs', label: 'Up the stairs (Ray’s spare room)', rep: { district: 'High Street', min: ROOM_REP }, lockedText: 'Private. Ray only rents the room to people he knows: get your name known on the High Street.' }, { id: 'upstairs', x: PUB_UPSTAIRS_X, z: -0.7, facing: 1 });
  add('car_park', { id: 'roof_stairs', kind: 'door', x: ROOF_STAIRS_X, z: -1.6, to: 'car_park_roof', toEntry: 'stairs', label: 'Up the stairs to the roof' }, { id: 'roof_stairs', x: ROOF_STAIRS_X - 0.8, z: -0.8, facing: -1 });
}
