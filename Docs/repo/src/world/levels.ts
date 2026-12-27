import { addSideStreets } from './sideStreets';
import { METRO_LEVELS, addMetroEntrances } from './metroLevels';
import { tidyStreet } from './streetTidy';
import { contactStation } from '../jobs/contacts';
import type { AreaId } from '../progress/Progress';
import { DISTRICTS } from './districts';
import { INTERIORS, fitOut } from './interiors';
import { UP_AND_DOWN, addUpAndDown } from './upstairs';
import { deepRoom } from './rooms';
import type { LevelDef } from './LevelTypes';
import { FRONT_DOOR_X, HOME_BOUNDS, STAIRWELL, buildHomeLevel } from '../property/home';
import { buildBasementLevel, defaultBasement } from '../business/basement';
import { defaultProperty } from '../property/state';
import { defaultGym } from '../training/gym';
import { extendStrip, joinStrip } from './strip';
import { GENERATED_TOWNS, townGate } from './towns';
import { ASHCOMBE, ESTATE_AGENT, JEWELLER, addPropertyDoors, propertyPlaceholder } from '../realty/world';

/**
 * The neighbourhood. Areas join end to end (walk off an edge) or through
 * doors. Each district's way forward opens when its boss is beaten; the
 * subway lever opens a shortcut back to the estate.
 *
 * Coordinates: x runs along the street, z is depth (negative = towards the
 * buildings). The walkable band is bounds.minZ..maxZ.
 */

const STREET_Z = { minZ: -2, maxZ: 2 };

// ---- home --------------------------------------------------------------------

const homeBase: LevelDef = {
  id: 'home',
  name: 'Home',
  district: '14 Tanner Road',
  theme: 'home',
  bounds: { ...HOME_BOUNDS },
  entries: [
    { id: 'start', x: -16, z: 0.4, facing: 1 },
    { id: 'door', x: -8, z: -0.6, facing: 1 },
    { id: 'basement', x: STAIRWELL.x, z: 0.25, facing: 1 },
  ],
  exits: [
    { id: 'front_door', kind: 'door', x: FRONT_DOOR_X, z: -1.4, to: 'estate', toEntry: 'home', label: 'Go out (front door)' },
    { id: 'basement_stairs', kind: 'door', x: STAIRWELL.x, z: -0.3, to: 'basement', toEntry: 'stairs', label: 'Down the stairs to the basement' },
  ],
  facades: [
    { kind: 'room', x0: -26, x1: -20, label: 'Bathroom', colour: '#e8e2cc' },
    { kind: 'room', x0: -20, x1: -13, label: 'Bedroom', colour: '#6d7a8c' },
    { kind: 'room', x0: -13, x1: -4, label: 'Living room', colour: '#8c7a5e' },
    { kind: 'room', x0: -4, x1: 2, label: 'Kitchen', colour: '#c9c2a8' },
    { kind: 'room', x0: 2, x1: 12, label: 'Gym', colour: '#5d6660' },
    { kind: 'room', x0: 12, x1: 22, label: 'Garage', colour: '#6a6a6a' },
  ],
  props: [],
  pickups: [],
  encounters: [],
  weather: 'indoors',
  lights: [
    { x: -23, y: 2.6, z: -0.3, colour: 0xf4f6ff, intensity: 8, range: 7 },
    { x: -16.5, y: 2.6, z: -0.3, colour: 0xffd8a0, intensity: 9, range: 9 },
    { x: -8.5, y: 2.6, z: -0.3, colour: 0xffd090, intensity: 10, range: 10 },
    { x: -1, y: 2.6, z: -0.3, colour: 0xf4f6ff, intensity: 10, range: 8 },
    { x: 4.5, y: 2.6, z: -0.3, colour: 0xe8f0ff, intensity: 10, range: 8 },
    { x: 9.5, y: 2.6, z: -0.3, colour: 0xe8f0ff, intensity: 10, range: 8 },
    { x: 14.5, y: 2.6, z: -0.3, colour: 0xd8e4ff, intensity: 9, range: 8 },
    // Over the stairwell, so the way down is lit.
    { x: STAIRWELL.x, y: 2.4, z: -1.0, colour: 0xfff0d0, intensity: 7, range: 5 },
    { x: 18.5, y: 2.6, z: -0.3, colour: 0xd8e4ff, intensity: 8, range: 7 },
  ],
  objective: 'Head out the front door when you’re ready',
};

/** The house as it comes (the save's own layout is built in property/levels.ts). */
const home: LevelDef = buildHomeLevel(homeBase, defaultProperty(), defaultGym());
export const HOME_BASE = homeBase;

// ---- the estate ------------------------------------------------------------------

const estate: LevelDef = {
  id: 'estate',
  name: 'Tanner Road Estate',
  district: 'Home Estate',
  theme: 'estate',
  bounds: { minX: -12, maxX: 56, ...STREET_Z },
  entries: [
    { id: 'boxing', x: 50, z: -1.0, facing: -1 },
    { id: 'home', x: -6, z: -1.0, facing: 1 },
    { id: 'left', x: -10, z: 0, facing: 1 },
    { id: 'right', x: 54, z: 0, facing: -1 },
    { id: 'subway', x: 33.9, z: -1.0, facing: -1 },
  ],
  exits: [
    { id: 'boxing_door', kind: 'door', x: 50, z: -1.6, to: 'boxing_gym', toEntry: 'door', label: 'Into Punch & Crunch' },
    { id: 'home_door', kind: 'door', x: -6, z: -1.6, to: 'home', toEntry: 'door', label: 'Go home' },
    { id: 'to_residential', kind: 'edge', side: 'left', x: -12, z: 0, to: 'residential', toEntry: 'right', label: 'Hollins Estate' },
    { id: 'to_high_street', kind: 'edge', side: 'right', x: 56, z: 0, to: 'high_street', toEntry: 'left', label: 'High Street' },
    { id: 'subway_steps', kind: 'door', x: 33.9, z: -1.6, to: 'subway', toEntry: 'estate', label: 'Subway steps', requires: 'shortcut_subway', lockedText: 'The subway gate’s chained from the other side' },
  ],
  facades: [
    { kind: 'house_front', x0: -12, x1: 0, label: '14' },
    { kind: 'terrace', x0: 0, x1: 18 },
    { kind: 'tower', x0: 18, x1: 32 },
    { kind: 'garages', x0: 32, x1: 44 },
    { kind: 'gym_front', x0: 44, x1: 56, label: 'PUNCH & CRUNCH', colour: '#7a1414' },
  ],
  // Number 14's low garden wall (drawn with the house front).
  walls: [{ minX: -5.2, maxX: -0.2, minZ: -2.4, maxZ: -1.67, visual: 'none' }],
  props: [
    { kind: 'bin', x: -2.6, z: -1.2 },
    { kind: 'bin', x: -1.8, z: -1.2, colour: '#2d5a2d' },
    { kind: 'car', x: 6, z: 1.4 },
    { kind: 'bench', x: 14, z: -1.6 },
    { kind: 'trolley', x: 22, z: -0.46 },
    { kind: 'skip', x: 28, z: -1.2 },
    { kind: 'bollard', x: 36.4, z: -0.28 },
    { kind: 'bollard', x: 37.6, z: -0.28 },
    { kind: 'cone', x: 42, z: 0.4 },
    { kind: 'car', x: 48, z: 1.4, colour: '#7a1f1f' },
  ],
  pickups: [
    { id: 'tenner', kind: 'cash', x: 28, z: 0.5, amount: 10 },
    { id: 'chips', kind: 'item', item: 'chips', x: 15, z: -1.0 },
    { id: 'bottle', kind: 'item', item: 'w_bottle', x: 24, z: -0.6 },
    { id: 'cone', kind: 'item', item: 'w_cone', x: 41, z: 1.1 },
    { id: 'brick', kind: 'item', item: 'w_brick', x: 31, z: -0.4 },
    { id: 'garages_stash', kind: 'secret', x: 37.9, z: -1.8, label: 'Behind the garages', reward: { cash: 40, items: ['cap_black'] } },
  ],
  containers: [
    { id: 'bins', kind: 'bin', x: -2.2, z: -0.55, label: 'Search the wheelie bins', loot: 'bin' },
    { id: 'skip', kind: 'skip', x: 28, z: -0.25, label: 'Search the skip', loot: 'skip' },
    { id: 'car', kind: 'car', x: 6, z: 0.3, label: 'Search the parked car', loot: 'car' },
    // The Estate King's lock-up: its own garage at the far end of the row (world/lockup.ts), with ordinary garages
    // between it and the subway steps (x 33.9), so it reads as a lock-up of its own and not part of the stairwell.
    { id: 'lockup', kind: 'locker', x: 42.0, z: -1.45, label: 'Open the lock-up', fixed: [{ id: 'w_crowbar' }, { id: 'console' }, { id: 'cash_bundle' }], requires: 'has_lockup_key', lockedText: 'Padlocked. Somebody on Hollins has the key.' },
  ],
  breakables: [
    { id: 'crates1', kind: 'crate', x: 20, z: -1.5, hp: 2, drops: 'plank', loot: 'crate' },
  ],
  weather: 'clear',
  encounters: [
    {
      id: 'lads', triggerX: 18, lock: [10, 34], optional: false,
      // The game's first fight, with the coach on: one lad to learn on, then two.
      waves: [{ enemies: [{ archetype: 'thug' }] }, { enemies: [{ archetype: 'hothead' }, { archetype: 'thug' }] }],
      reward: { cash: 30, xp: 80 }, objective: 'Get past the estate lads',
    },
    { id: 'garage_crew', triggerX: 40, optional: true, waves: [{ enemies: [{ archetype: 'hooded' }, { archetype: 'thug' }] }], reward: { cash: 20, xp: 60 } },
  ],
  lights: [
    { x: 4, y: 4.2, z: 0.6, colour: 0xffb060, intensity: 14, range: 12 },
    { x: 24, y: 4.2, z: 0.6, colour: 0xffb060, intensity: 14, range: 12 },
    { x: 44, y: 4.2, z: 0.6, colour: 0xffb060, intensity: 14, range: 12 },
  ],
  objective: 'Head east to the High Street',
};

// ---- high street -----------------------------------------------------------------

const highStreet: LevelDef = {
  id: 'high_street',
  name: 'The High Street',
  district: 'High Street',
  theme: 'high_street',
  bounds: { minX: 0, maxX: 92, ...STREET_Z },
  entries: [
    { id: 'left', x: 2, z: 0, facing: 1 },
    { id: 'right', x: 90, z: 0, facing: -1 },
    { id: 'pub', x: 30.5, z: -1.0, facing: 1 },
    { id: 'clothes', x: 49, z: -1.0, facing: 1 },
    { id: 'furniture', x: 58, z: -1.0, facing: 1 },
    { id: 'barber', x: 71, z: -1.0, facing: -1 },
  ],
  exits: [
    { id: 'to_estate', kind: 'edge', side: 'left', x: 0, z: 0, to: 'estate', toEntry: 'right', label: 'Estate' },
    { id: 'pub_door', kind: 'door', x: 30.5, z: -1.6, to: 'pub', toEntry: 'door', shop: 'pub', label: 'Into Weatherspoons' },
    { id: 'threads_door', kind: 'door', x: 49, z: -1.6, to: 'clothes_shop', toEntry: 'door', shop: 'threads', label: 'Into JD Streets (clothes shop)' },
    { id: 'furniture_door', kind: 'door', x: 58, z: -1.6, to: 'furniture_shop', toEntry: 'door', label: 'Into Sofa So Good (furniture)' },
    { id: 'barber_door', kind: 'door', x: 71, z: -1.6, to: 'barber_shop', toEntry: 'door', label: 'Into Peaky Barbers (barber)' },
    { id: 'to_alleys', kind: 'edge', side: 'right', x: 92, z: 0, to: 'alleys', toEntry: 'left', label: 'Back alleys', requires: 'boss_gaffer', lockedText: 'Gaffer’s lads block the way. Deal with him first.' },
  ],
  facades: [
    { kind: 'shop', x0: 0, x1: 10, label: 'LADSBROKE' },
    { kind: 'shop', x0: 10, x1: 20, label: 'THE CODFATHER', colour: '#1f4f8a' },
    { kind: 'pub', x0: 20, x1: 34, label: 'WEATHERSPOONS' },
    { kind: 'shop', x0: 34, x1: 44, label: 'PUFF & CONNECT', colour: '#6b2d82' },
    { kind: 'shop', x0: 44, x1: 54, label: 'JD STREETS', colour: '#101012' },
    { kind: 'showroom', x0: 54, x1: 62, label: 'SOFA SO GOOD', colour: '#2a4a3a' },
    { kind: 'shop', x0: 62, x1: 68, label: 'ABRA KEBABRA', colour: '#9a2a1a' },
    { kind: 'shop', x0: 68, x1: 74, label: 'PEAKY BARBERS', colour: '#1f2a44' },
    // The Califax branch (money/atm.ts): its front is the bank_front prop below.
    { kind: 'office', x0: 74, x1: 80, label: 'CALIFAX' },
    { kind: 'pub', x0: 80, x1: 92, label: 'THE DODGY ARMS', colour: '#2a1a12' },
  ],
  // Bev Okafor, the money lender, outside the bookies: jobs (src/jobs).
  stations: [contactStation('bev', 4.2, -1.0, -0.65)],
  props: [
    { kind: 'busstop', x: 8, z: -1.55 },
    { kind: 'phonebox', x: 18, z: -1.4 },
    { kind: 'postbox', x: 33, z: -1.6 },
    { kind: 'bin', x: 40, z: -1.6 },
    { kind: 'bench', x: 50, z: -1.65 },
    { kind: 'van', x: 58, z: 1.2 },
    { kind: 'planter', x: 66, z: -1.5 },
    // Peaky Barbers's pole, on the wall by its door.
    { kind: 'barber_pole', x: 69.6, z: -1.88, solid: false },
    { kind: 'barrier', x: 71, z: 1.6 },
    { kind: 'crates', x: 84, z: -1.5 },
    // The Califax branch, its cash machine in the wall at its right end (money/atm.ts ATM_SITES).
    { kind: 'bank_front', x: 77, z: -2.05, solid: false, label: 'califax' },
    { kind: 'atm', x: 79.25, z: -2.05, solid: false, label: 'califax' },
  ],
  pickups: [
    { id: 'pop', kind: 'item', item: 'can_of_pop', x: 24, z: -1.1 },
    { id: 'kebab', kind: 'item', item: 'kebab', x: 64, z: -1.0 },
    { id: 'change', kind: 'cash', x: 47, z: 0.8, amount: 15 },
    { id: 'phonebox_stash', kind: 'secret', x: 18.8, z: -0.7, label: 'Taped in the phone box', reward: { cash: 60, items: ['watch_silver'] } },
    { id: 'bat', kind: 'item', item: 'w_baseball_bat', x: 55, z: -0.9 },
    { id: 'umbrella', kind: 'item', item: 'w_umbrella', x: 9.5, z: -0.9 },
    { id: 'sign', kind: 'item', item: 'w_road_sign', x: 73, z: 1.2 },
  ],
  containers: [
    { id: 'bin1', kind: 'bin', x: 40, z: -1.0, label: 'Search the litter bin', loot: 'bin' },
    { id: 'van', kind: 'car', x: 58, z: 0.0, label: 'Search the van', loot: 'car' },
    { id: 'crates', kind: 'crate', x: 84, z: -0.85, label: 'Search the beer crates', loot: 'crate' },
  ],
  weather: 'clear',
  encounters: [
    {
      id: 'pub_door', triggerX: 28, lock: [18, 42], optional: false,
      waves: [{ enemies: [{ archetype: 'thug' }, { archetype: 'hothead' }, { archetype: 'thug' }] }, { enemies: [{ archetype: 'bruiser' }, { archetype: 'tooled', weapon: 'bottle' }] }],
      reward: { cash: 50, xp: 150 }, objective: 'Get past Weatherspoons',
    },
    { id: 'kebab_queue', triggerX: 60, optional: true, waves: [{ enemies: [{ archetype: 'defender' }, { archetype: 'thug' }] }], reward: { cash: 30, xp: 90 } },
    {
      id: 'gaffer', triggerX: 80, lock: [70, 92], optional: false, boss: 'gaffer',
      waves: [{ enemies: [{ archetype: 'thug' }] }],
      reward: { cash: 0, xp: 0 }, objective: 'Find the Gaffer at his pub',
    },
  ],
  lights: [
    { x: 12, y: 4.2, z: 0.6, colour: 0xffc070, intensity: 14, range: 13 },
    { x: 34, y: 4.2, z: 0.6, colour: 0xffc070, intensity: 14, range: 13 },
    { x: 56, y: 4.2, z: 0.6, colour: 0xffc070, intensity: 14, range: 13 },
    { x: 80, y: 4.2, z: 0.6, colour: 0xff8050, intensity: 16, range: 14 },
  ],
  objective: 'Find the Gaffer at the end of the High Street',
};

// ---- back alleys -----------------------------------------------------------------

const alleys: LevelDef = {
  id: 'alleys',
  name: 'The Back Alleys',
  district: 'Back Alleys',
  theme: 'alleys',
  bounds: { minX: 0, maxX: 72, minZ: -1.6, maxZ: 1.6 },
  entries: [
    { id: 'left', x: 2, z: 0, facing: 1 },
    { id: 'right', x: 70, z: 0, facing: -1 },
    { id: 'market', x: 46, z: -0.8, facing: 1 },
  ],
  exits: [
    { id: 'to_high_street', kind: 'edge', side: 'left', x: 0, z: 0, to: 'high_street', toEntry: 'right', label: 'High Street' },
    { id: 'market_gates', kind: 'door', x: 46, z: -1.4, to: 'market', toEntry: 'left', label: 'Through the market gates' },
    { id: 'to_industrial', kind: 'edge', side: 'right', x: 72, z: 0, to: 'industrial', toEntry: 'left', label: 'Industrial Quarter' },
  ],
  facades: [
    { kind: 'fence', x0: 0, x1: 16 },
    { kind: 'terrace', x0: 16, x1: 30, label: 'back' },
    { kind: 'hoarding', x0: 30, x1: 44 },
    { kind: 'fence', x0: 44, x1: 58 },
    { kind: 'terrace', x0: 58, x1: 72, label: 'back' },
  ],
  // Nails at the top of the alleys and Dodgy Del round the back of the far terraces, both clear of the fights: jobs (src/jobs).
  stations: [contactStation('nails', 10.2, -0.7, -0.6), contactStation('del', 64.8, -0.7, -0.6)],
  props: [
    { kind: 'bin', x: 6, z: -1.2 },
    { kind: 'bin', x: 6.8, z: -1.2 },
    { kind: 'pallets', x: 12, z: 1.0 },
    { kind: 'skip', x: 22, z: -0.9 },
    { kind: 'crates', x: 33, z: 0.9 },
    { kind: 'drum', x: 39, z: -1.2 },
    { kind: 'drum', x: 39.7, z: -1.0 },
    { kind: 'bin', x: 50, z: 1.2 },
    { kind: 'pallets', x: 62, z: -1.0 },
  ],
  pickups: [
    { id: 'pipe', kind: 'item', item: 'w_pipe', x: 16, z: -0.6 },
    { id: 'pasty', kind: 'item', item: 'pasty', x: 45, z: 0.6 },
    { id: 'skip_stash', kind: 'secret', x: 22, z: 0.1, label: 'Under the skip', reward: { cash: 50, items: ['bomber_jacket'] } },
    { id: 'coins', kind: 'cash', x: 58, z: -1.2, amount: 20 },
    { id: 'chain', kind: 'item', item: 'w_chain', x: 66, z: 0.6 },
    { id: 'broom', kind: 'item', item: 'w_broom', x: 9, z: 0.8 },
  ],
  containers: [
    { id: 'bins', kind: 'bin', x: 6.4, z: -0.55, label: 'Search the bins', loot: 'bin' },
    { id: 'skip', kind: 'skip', x: 22, z: -0.05, label: 'Search the skip', loot: 'skip' },
    { id: 'bin2', kind: 'bin', x: 50, z: 0.55, label: 'Search the bin', loot: 'bin' },
  ],
  breakables: [
    { id: 'pallets1', kind: 'pallet', x: 28, z: 1.1, hp: 2, drops: 'plank' },
    { id: 'boxes1', kind: 'boxes', x: 55, z: -1.2, hp: 1, loot: 'dumpster' },
  ],
  weather: 'clear',
  encounters: [
    {
      id: 'ambush', triggerX: 26, lock: [16, 40], optional: false,
      waves: [{ enemies: [{ archetype: 'hothead' }, { archetype: 'hothead' }] }, { enemies: [{ archetype: 'tooled', weapon: 'pipe' }, { archetype: 'thug' }, { archetype: 'thug' }] }],
      reward: { cash: 50, xp: 160 }, objective: 'Get through the alleys',
    },
    { id: 'dealers', triggerX: 54, optional: true, waves: [{ enemies: [{ archetype: 'defender' }, { archetype: 'knifeman' }] }], reward: { cash: 40, xp: 110 } },
  ],
  lights: [
    { x: 10, y: 3.4, z: -0.6, colour: 0xffe0a0, intensity: 9, range: 10 },
    { x: 34, y: 3.4, z: -0.6, colour: 0x90c0ff, intensity: 9, range: 10 },
    { x: 58, y: 3.4, z: -0.6, colour: 0xffe0a0, intensity: 9, range: 10 },
  ],
  objective: 'Cut through to the Industrial Quarter',
};

// ---- industrial quarter ------------------------------------------------------------

const industrial: LevelDef = {
  id: 'industrial',
  name: 'Canal Side Works',
  district: 'Industrial Quarter',
  theme: 'industrial',
  bounds: { minX: 0, maxX: 92, ...STREET_Z },
  entries: [
    { id: 'left', x: 2, z: 0, facing: 1 },
    { id: 'right', x: 90, z: 0, facing: -1 },
    { id: 'towpath', x: 61, z: -0.8, facing: 1 },
    { id: 'club', x: 84, z: -1.0, facing: -1 },
  ],
  exits: [
    { id: 'to_alleys', kind: 'edge', side: 'left', x: 0, z: 0, to: 'alleys', toEntry: 'right', label: 'Back alleys' },
    { id: 'towpath', kind: 'door', x: 61, z: -1.6, to: 'docks', toEntry: 'left', label: 'Down to the canal towpath', requires: 'boss_sully', lockedText: 'Sully\u2019s lads guard the towpath gate.' },
    { id: 'club_door', kind: 'door', x: 84, z: -1.6, to: 'fight_club', toEntry: 'door', label: 'Down to the Scrap Yard (fight club)', requires: 'boss_sully', lockedText: 'A bouncer on the cellar door: “Members only. Sully says who’s a member.”' },
    { id: 'to_subway', kind: 'edge', side: 'right', x: 92, z: 0, to: 'subway', toEntry: 'left', label: 'Subway', requires: 'boss_sully', lockedText: 'Sully’s gym runs this yard. Beat him first.' },
  ],
  facades: [
    { kind: 'warehouse', x0: 0, x1: 22, label: 'BODGIT & SONS' },
    { kind: 'fence', x0: 22, x1: 32 },
    { kind: 'warehouse', x0: 32, x1: 56, label: 'UNIT 7' },
    { kind: 'garages', x0: 56, x1: 66 },
    { kind: 'warehouse', x0: 66, x1: 92, label: 'HARD KNOCKS' },
  ],
  props: [
    { kind: 'pallets', x: 7, z: -1.4 },
    { kind: 'drum', x: 14, z: 1.3 },
    { kind: 'drum', x: 14.7, z: 1.5 },
    { kind: 'scrap', x: 26, z: -1.1 },
    { kind: 'security_post', item: 'post_short', x: 23.2, z: -1.9 },
    { kind: 'van', x: 40, z: 1.0, colour: '#d8d8d0' },
    { kind: 'crates', x: 50, z: -1.4 },
    { kind: 'crates', x: 51, z: -1.4 },
    { kind: 'barrier', x: 60, z: 1.6 },
    { kind: 'pallets', x: 72, z: -1.4 },
    { kind: 'skip', x: 86, z: -1.2 },
  ],
  pickups: [
    { id: 'pipe', kind: 'item', item: 'w_wrench', x: 20, z: 0.2 },
    { id: 'butty', kind: 'item', item: 'bacon_butty', x: 46, z: -0.6 },
    { id: 'scrap_stash', kind: 'secret', x: 26, z: -0.1, label: 'In the scrap pile', reward: { items: ['steel_toecaps'], cash: 30 } },
    { id: 'wages', kind: 'cash', x: 64, z: 1.4, amount: 25 },
    { id: 'shovel', kind: 'item', item: 'w_shovel', x: 74, z: 0.9 },
  ],
  containers: [
    { id: 'van', kind: 'car', x: 40, z: -0.15, label: 'Search the van', loot: 'car' },
    { id: 'crates', kind: 'crate', x: 50.5, z: -0.7, label: 'Search the crates', loot: 'crate' },
    { id: 'skip', kind: 'skip', x: 86, z: -0.35, label: 'Search the skip', loot: 'skip' },
  ],
  breakables: [
    { id: 'pallets', kind: 'pallet', x: 33, z: 1.2, hp: 2, drops: 'plank' },
  ],
  weather: 'clear',
  encounters: [
    {
      id: 'yard', triggerX: 30, lock: [20, 46], optional: false,
      waves: [{ enemies: [{ archetype: 'bruiser' }, { archetype: 'thug' }, { archetype: 'thug' }] }, { enemies: [{ archetype: 'boxer' }, { archetype: 'tooled', weapon: 'pipe' }] }],
      reward: { cash: 70, xp: 220 }, objective: 'Get across the yard',
    },
    { id: 'loading_bay', triggerX: 58, optional: true, waves: [{ enemies: [{ archetype: 'kickboxer' }, { archetype: 'defender' }] }], reward: { cash: 50, xp: 150 } },
    {
      id: 'sully', triggerX: 78, lock: [68, 92], optional: false, boss: 'sully',
      waves: [{ enemies: [] }],
      reward: { cash: 0, xp: 0 }, objective: 'Find Sully at his boxing gym',
    },
  ],
  lights: [
    { x: 10, y: 5, z: 0.4, colour: 0xd0ffe0, intensity: 14, range: 14 },
    { x: 40, y: 5, z: 0.4, colour: 0xd0ffe0, intensity: 14, range: 14 },
    { x: 80, y: 5, z: 0.4, colour: 0xffd0a0, intensity: 16, range: 14 },
  ],
  objective: 'Find Sully Kane’s gym',
};

// ---- subway ------------------------------------------------------------------------

const subway: LevelDef = {
  id: 'subway',
  name: 'Ring Road Subway',
  district: 'The Subway',
  theme: 'subway',
  bounds: { minX: 0, maxX: 72, minZ: -1.6, maxZ: 1.6 },
  entries: [
    { id: 'left', x: 2, z: 0, facing: 1 },
    { id: 'right', x: 70, z: 0, facing: -1 },
    { id: 'estate', x: 66, z: -0.9, facing: -1 },
    { id: 'platform', x: 8, z: -0.9, facing: 1 },
  ],
  exits: [
    { id: 'to_industrial', kind: 'edge', side: 'left', x: 0, z: 0, to: 'industrial', toEntry: 'right', label: 'Industrial Quarter' },
    { id: 'to_city', kind: 'edge', side: 'right', x: 72, z: 0, to: 'city', toEntry: 'left', label: 'City Centre' },
    { id: 'estate_stairs', kind: 'door', x: 66, z: -1.5, to: 'estate', toEntry: 'subway', label: 'Subway steps to the estate' },
    { id: 'deep_line', kind: 'door', x: 8, z: -1.5, to: 'underground', toEntry: 'left', label: 'Down to the Deep Line platforms', requires: 'boss_ratcatcher', lockedText: 'Shuttered. The Ratcatcher\u2019s crew controls the old lines.' },
  ],
  facades: [
    { kind: 'subway', x0: 0, x1: 72 },
  ],
  // The gate fences off the estate stairs until the lever is pulled.
  walls: [{ minX: 62, maxX: 72, minZ: -0.6, maxZ: -0.45 }],
  gates: [{ id: 'stairs_gate', x: 62, z0: -1.7, z1: -0.45, openFlag: 'shortcut_subway', label: 'Stairs gate' }],
  levers: [{ id: 'gate_lever', x: 44, z: -1.2, sets: 'shortcut_subway', label: 'Pull the gate lever', doneText: 'Shortcut open: the subway stairs now lead to the estate' }],
  props: [
    { kind: 'bin', x: 4, z: -1.25 },
    { kind: 'trolley', x: 20, z: -0.46 },
    { kind: 'barrier', x: 30, z: -1.4 },
    { kind: 'cone', x: 36, z: 0.6 },
    { kind: 'bin', x: 52, z: -0.52 },
    { kind: 'crates', x: 64, z: -0.66 },
    // Street furniture along the underpass road (city kit and the security set).
    { kind: 'security_post', item: 'post_high', x: 13, z: -1.9, solid: false },
    { kind: 'lamp_post', x: 16, z: -0.24 },
    { kind: 'bench', x: 24, z: -1.75 },
    { kind: 'drum', x: 27.4, z: -1.85 },
    { kind: 'kiosk', x: 34, z: -1.95, size: [1.0, 0.5], label: 'NEWS' },
    { kind: 'lamp_post', x: 40, z: -0.24 },
    { kind: 'cardboard', x: 44, z: -1.8 },
    { kind: 'vending', x: 46.6, z: -1.85 },
    { kind: 'bike_rack', x: 56.5, z: -1.85 },
    { kind: 'security_post', item: 'post_medium', x: 59, z: -1.9, solid: false },
    { kind: 'sign_post', x: 61, z: -0.24 },
  ],
  pickups: [
    { id: 'meal_deal', kind: 'item', item: 'meal_deal', x: 26, z: 0.4 },
    { id: 'busker_hat', kind: 'cash', x: 12, z: -1.0, amount: 15 },
    { id: 'tile_stash', kind: 'secret', x: 70, z: -1.3, label: 'Behind a loose tile', reward: { items: ['mouthguard', 'chain_silver'] } },
    { id: 'skateboard', kind: 'item', item: 'w_skateboard', x: 33, z: 0.9 },
  ],
  containers: [
    { id: 'bin', kind: 'bin', x: 4, z: -0.7, label: 'Search the bin', loot: 'bin' },
    { id: 'bin2', kind: 'bin', x: 52, z: 0.7, label: 'Search the bin', loot: 'bin' },
  ],
  weather: 'indoors',
  encounters: [
    {
      id: 'underpass', triggerX: 22, lock: [12, 36], optional: false,
      waves: [{ enemies: [{ archetype: 'kickboxer' }, { archetype: 'hothead' }, { archetype: 'thug' }] }, { enemies: [{ archetype: 'grappler' }, { archetype: 'tooled', weapon: 'bat' }] }],
      reward: { cash: 80, xp: 260 }, objective: 'Get through the underpass',
    },
    { id: 'night_bus_lot', triggerX: 54, optional: true, waves: [{ enemies: [{ archetype: 'elite' }] }], reward: { cash: 60, xp: 180 } },
  ],
  lights: [
    { x: 8, y: 2.8, z: -0.4, colour: 0xe8fff0, intensity: 8, range: 9 },
    { x: 24, y: 2.8, z: -0.4, colour: 0xe8fff0, intensity: 8, range: 9 },
    { x: 40, y: 2.8, z: -0.4, colour: 0xe8fff0, intensity: 8, range: 9 },
    { x: 58, y: 2.8, z: -0.4, colour: 0xe8fff0, intensity: 8, range: 9 },
  ],
  objective: 'Through the subway to the City Centre',
};

// ---- city centre -------------------------------------------------------------------

const city: LevelDef = {
  id: 'city',
  name: 'Market Square',
  district: 'City Centre',
  theme: 'city',
  bounds: { minX: 0, maxX: 92, ...STREET_Z },
  entries: [
    { id: 'left', x: 2, z: 0, facing: 1 },
    { id: 'right', x: 90, z: 0, facing: -1 },
    { id: 'pawn', x: 67, z: -1.0, facing: -1 },
    { id: 'police', x: 25.5, z: -1.0, facing: 1 },
    { id: 'casino', x: 54, z: -1.0, facing: 1 },
    { id: 'precinct', x: 3, z: -1.0, facing: 1 },
    { id: 'neon', x: 38, z: -1.0, facing: 1 },
  ],
  exits: [
    { id: 'to_subway', kind: 'edge', side: 'left', x: 0, z: 0, to: 'subway', toEntry: 'right', label: 'Subway' },
    { id: 'pawn_door', kind: 'door', x: 67, z: -1.6, to: 'pawn_shop', toEntry: 'door', shop: 'pawn', label: 'Into Cash Degenerator' },
    { id: 'police_door', kind: 'door', x: 25.5, z: -1.6, to: 'police_station', toEntry: 'door', label: 'Into Kirkgate Constabulary' },
    { id: 'casino_door', kind: 'door', x: 54, z: -1.6, to: 'casino', toEntry: 'door', label: 'Into the Grand Gamble' },
    { id: 'precinct_walk', kind: 'door', x: 3, z: -1.6, to: 'precinct', toEntry: 'left', label: 'Walkway to Kingsway Precinct' },
    { id: 'neon_mile', kind: 'door', x: 38, z: -1.6, to: 'nightlife', toEntry: 'left', label: 'Through to the Neon Mile', requires: 'has_vip_pass', lockedText: 'The doormen want to see a VIP pass. Whoever runs the precinct hands them out.' },
    { id: 'to_territory', kind: 'edge', side: 'right', x: 92, z: 0, to: 'territory', toEntry: 'left', label: 'The Pit', requires: 'boss_ratcatcher', lockedText: 'The Ratcatcher’s crew won’t let you past' },
  ],
  facades: [
    { kind: 'office', x0: 0, x1: 4, label: 'MERIDIAN FINANCIAL' },
    // The estate agent's own shopfront round its door (realty/world.ts, x 9).
    { kind: 'shop', x0: 4, x1: 11, label: 'WRONGMOVE' },
    // The Lloyd's THC branch (money/atm.ts): its front is the bank_front prop below.
    { kind: 'office', x0: 11, x1: 18, label: 'LLOYD’S THC' },
    { kind: 'office', x0: 18, x1: 30, label: 'KIRKGATE CONSTABULARY', colour: '#16243f' },
    { kind: 'club', x0: 30, x1: 46, label: 'AFTER HOURS' },
    { kind: 'casino', x0: 46, x1: 62, label: 'THE GRAND GAMBLE' },
    { kind: 'shop', x0: 62, x1: 72, label: 'CASH DEGENERATOR', colour: '#c9a227' },
    { kind: 'club', x0: 72, x1: 92, label: 'THE RAT & CROWN' },
  ],
  props: [
    { kind: 'bollard', x: 6, z: -0.28 },
    { kind: 'bollard', x: 7.5, z: -0.28 },
    { kind: 'busstop', x: 14, z: -1.55 },
    { kind: 'planter', x: 24, z: -1.5 },
    { kind: 'barrier', x: 38, z: 1.6 },
    { kind: 'car', x: 52, z: 1.3, colour: '#111111' },
    { kind: 'bench', x: 60, z: -1.65 },
    { kind: 'phonebox', x: 70, z: -1.4 },
    { kind: 'barrier', x: 82, z: -1.6 },
    // Street furniture along the City Centre (city kit and the security set).
    { kind: 'bike_rack', x: 18.6, z: -1.98 },
    { kind: 'bin', x: 29, z: -1.98 },
    { kind: 'vending', x: 34.2, z: -1.98 },
    { kind: 'security_post', item: 'post_high', x: 47, z: -1.95, solid: false },
    { kind: 'bin', x: 62, z: -1.98 },
    // The Lloyd's THC branch, its cash machine in the wall at its right end.
    { kind: 'bank_front', x: 14.5, z: -2.05, solid: false, label: 'lloyds', size: [3.5, 0.2] },
    { kind: 'atm', x: 17.25, z: -2.05, solid: false, label: 'lloyds' },
    { kind: 'security_post', item: 'post_medium', x: 74.5, z: -1.95, solid: false },
    { kind: 'bin', x: 88, z: -1.98 },
    { kind: 'bench', x: 27, z: -1.98 },
    { kind: 'bench', x: 86, z: -1.98 },
    { kind: 'traffic_light', x: 1.5, z: -0.24 },
    { kind: 'sign_post', x: 90.5, z: -0.24 },
  ],
  pickups: [
    { id: 'sausage_roll', kind: 'item', item: 'sausage_roll', x: 22, z: -0.8 },
    { id: 'dropped_wallet', kind: 'cash', x: 44, z: 1.5, amount: 40 },
    { id: 'bat', kind: 'item', item: 'w_bat', x: 56, z: -0.6 },
    { id: 'club_stash', kind: 'secret', x: 31, z: -1.8, label: 'Club bins', reward: { items: ['leather_jacket', 'tracksuit_top'] } },
    { id: 'curry', kind: 'item', item: 'curry', x: 64, z: 0.8 },
    { id: 'golf', kind: 'item', item: 'w_golf_club', x: 77, z: 1.0 },
  ],
  containers: [
    { id: 'car', kind: 'car', x: 52, z: 0.2, label: 'Search the parked car', loot: 'car' },
    { id: 'clubbins', kind: 'dumpster', x: 44, z: -1.3, label: 'Search the club bins', loot: 'dumpster' },
  ],
  weather: 'clear',
  encounters: [
    {
      id: 'square', triggerX: 32, lock: [20, 46], optional: false,
      waves: [{ enemies: [{ archetype: 'boxer' }, { archetype: 'hothead' }, { archetype: 'thug' }] }, { enemies: [{ archetype: 'kickboxer' }, { archetype: 'tooled', weapon: 'bat' }] }],
      reward: { cash: 100, xp: 320 }, objective: 'Get across the square',
    },
    { id: 'doormen', triggerX: 62, optional: true, waves: [{ enemies: [{ archetype: 'defender' }, { archetype: 'defender' }] }], reward: { cash: 70, xp: 200 } },
    {
      id: 'ratcatcher', triggerX: 80, lock: [70, 92], optional: false, boss: 'ratcatcher',
      waves: [{ enemies: [] }],
      reward: { cash: 0, xp: 0 }, objective: 'Find the Ratcatcher at the Rat & Crown',
    },
  ],
  lights: [
    { x: 10, y: 4.6, z: 0.6, colour: 0xfff0d0, intensity: 15, range: 14 },
    { x: 38, y: 4.6, z: 0.6, colour: 0xff70c0, intensity: 15, range: 14 },
    { x: 64, y: 4.6, z: 0.6, colour: 0xfff0d0, intensity: 15, range: 14 },
    { x: 82, y: 4.6, z: 0.6, colour: 0xa070ff, intensity: 16, range: 14 },
  ],
  objective: 'Find the Ratcatcher',
};

// ---- the pit -------------------------------------------------------------------------

const territory: LevelDef = {
  id: 'territory',
  name: 'The Pit',
  district: 'Dunc’s Territory',
  theme: 'territory',
  bounds: { minX: 0, maxX: 80, ...STREET_Z },
  entries: [
    { id: 'left', x: 2, z: 0, facing: 1 },
    { id: 'right', x: 78, z: 0, facing: -1 },
  ],
  exits: [
    { id: 'to_city', kind: 'edge', side: 'left', x: 0, z: 0, to: 'city', toEntry: 'right', label: 'City Centre' },
    { id: 'to_hq', kind: 'edge', side: 'right', x: 80, z: 0, to: 'hq', toEntry: 'left', label: 'Hale House', requiresAll: ['has_dunc_phone', 'boss_docks', 'boss_precinct', 'boss_nightclub', 'boss_stadium'], lockedText: 'Hale House is locked down. Beat Big Dunc, then break the Docks, the Precinct, the Neon Mile and the Firm first.' },
  ],
  facades: [
    { kind: 'warehouse', x0: 0, x1: 20, label: 'CONDEMNED' },
    { kind: 'hoarding', x0: 20, x1: 36 },
    { kind: 'garages', x0: 36, x1: 48 },
    { kind: 'warehouse', x0: 48, x1: 80, label: 'THE PIT' },
  ],
  props: [
    { kind: 'drum', x: 8, z: -1.4 },
    { kind: 'scrap', x: 18, z: 1.0 },
    { kind: 'skip', x: 30, z: -1.2 },
    { kind: 'van', x: 42, z: 1.1, colour: '#202020' },
    { kind: 'pallets', x: 50, z: -1.4 },
    { kind: 'drum', x: 76, z: -1.5 },
    { kind: 'drum', x: 76.7, z: -1.3 },
  ],
  pickups: [
    { id: 'pipe', kind: 'item', item: 'w_metal_bar', x: 12, z: 0.3 },
    { id: 'energy', kind: 'item', item: 'energy_drink', x: 34, z: 0.6 },
    { id: 'firstaid', kind: 'item', item: 'first_aid', x: 47, z: -1.0 },
    { id: 'van_stash', kind: 'secret', x: 42, z: -0.2, label: 'In the van', reward: { items: ['lucky_chain'], cash: 100 } },
  ],
  containers: [
    { id: 'skip', kind: 'skip', x: 30, z: -0.35, label: 'Search the skip', loot: 'skip' },
    { id: 'drums', kind: 'crate', x: 8, z: -0.8, label: 'Search behind the drums', loot: 'crate' },
  ],
  breakables: [
    { id: 'crate1', kind: 'crate', x: 56, z: 1.3, hp: 2, drops: 'plank', loot: 'crate' },
  ],
  weather: 'clear',
  encounters: [
    {
      id: 'gauntlet', triggerX: 22, lock: [10, 38], optional: false,
      waves: [
        { enemies: [{ archetype: 'bruiser' }, { archetype: 'tooled', weapon: 'bat' }, { archetype: 'hothead' }] },
        { enemies: [{ archetype: 'elite' }, { archetype: 'thug' }] },
      ],
      reward: { cash: 150, xp: 450 }, objective: 'Get through Dunc’s crew',
    },
    {
      id: 'dunc', triggerX: 62, lock: [52, 80], optional: false, boss: 'dunc',
      waves: [{ enemies: [] }],
      reward: { cash: 0, xp: 0 }, objective: 'Into the Pit. Big Dunc is waiting.',
    },
  ],
  lights: [
    { x: 14, y: 4.4, z: 0.2, colour: 0xff7a40, intensity: 13, range: 13 },
    { x: 38, y: 4.4, z: 0.2, colour: 0xff7a40, intensity: 13, range: 13 },
    { x: 66, y: 4.4, z: 0.2, colour: 0xff3020, intensity: 18, range: 16 },
  ],
  objective: 'End it with Big Dunc',
};

export const CORE_LEVELS = {
  home,
  estate,
  high_street: highStreet,
  alleys,
  industrial,
  subway,
  city,
  territory,
};


export const LEVELS: Record<AreaId, LevelDef> = {
  ...CORE_LEVELS,
  ...DISTRICTS,
  ...INTERIORS,
  basement: buildBasementLevel(defaultBasement()),
  // The jeweller, the estate agent, Ashcombe Park, and the inside of whichever property you walk into.
  jeweller: deepRoom(fitOut(JEWELLER)),
  estate_agent: deepRoom(fitOut(ESTATE_AGENT)),
  ashcombe: ASHCOMBE,
  property: propertyPlaceholder(),
  // The Brack Metro's stations.
  ...METRO_LEVELS,
  ...UP_AND_DOWN,
} as Record<AreaId, LevelDef>;
addUpAndDown(LEVELS as Record<string, LevelDef>);
addMetroEntrances(LEVELS as Record<string, LevelDef>);
// Every property's front door on its street, and the doors into the new places.
addPropertyDoors(LEVELS);
// East of Hale House the street carries on through the generated towns, each shut until the boss before it is beaten.
for (const town of GENERATED_TOWNS) {
  for (const d of town.districts) LEVELS[d.id] = d;
  const gate = townGate(town.index);
  extendStrip(town.districts.map((d) => d.id), { requires: gate.flag, lockedText: gate.text });
}
// The outdoor districts are one long street: join them end to end.
joinStrip(LEVELS);
// Side streets leave the main road at junctions and come back onto it somewhere else (world/sideStreets.ts).
addSideStreets(LEVELS);
// Street furniture where it belongs: phone boxes against the building, nothing in front of a door (world/streetTidy.ts).
for (const lv of Object.values(LEVELS)) tidyStreet(lv);

/** The story's spine, in order: who to beat next, for the story screen and the phone. */
export const DISTRICT_ORDER: { flag: string; area: AreaId; label: string; optional?: boolean }[] = [
  { flag: 'boss_gaffer', area: 'high_street', label: 'Take the High Street from the Gaffer' },
  { flag: 'boss_estate_king', area: 'residential', label: 'Deal with the Estate King on Hollins', optional: true },
  { flag: 'boss_sully', area: 'industrial', label: 'Beat Sully Kane in the Industrial Quarter' },
  { flag: 'boss_market', area: 'market', label: 'Take on Maureen Doyle at the Old Market', optional: true },
  { flag: 'boss_ratcatcher', area: 'city', label: 'Take down the Ratcatcher in the City Centre' },
  { flag: 'boss_docks', area: 'docks', label: 'Put Big Lenny down at the Canal Docks' },
  { flag: 'boss_precinct', area: 'precinct', label: 'Break Dean Pryce’s grip on Kingsway Precinct' },
  { flag: 'boss_nightclub', area: 'nightlife', label: 'Settle things with Simone Achebe on the Neon Mile' },
  { flag: 'boss_stadium', area: 'stadium', label: 'Beat the firm’s top boy at Kirkgate' },
  { flag: 'boss_factory', area: 'factory', label: 'Face Kasia Nowak in the old factory', optional: true },
  { flag: 'boss_underground', area: 'underground', label: 'Find the Underground King on the Deep Line', optional: true },
  { flag: 'boss_dunc', area: 'territory', label: 'Finish Big Dunc in the Pit' },
  { flag: 'boss_final', area: 'hq', label: 'End it with Victor Hale at Hale House' },
  // Then the towns east of Hale House, one boss at a time.
  ...GENERATED_TOWNS.map((t) => ({ flag: t.boss.flag, area: t.districts[t.districts.length - 1].id, label: `Take ${t.name} from ${t.boss.name}, ${t.boss.title}` })),
];
