/**
 * Where the jewellery and property systems meet the streets: H. Sterling
 * the jewellers in the Riverside Centre, Wrongmove the estate agents in
 * Meridian Financial, Ashcombe Park (the gated road of big houses off Leisure
 * Park), a front door on the street for every property for sale, and the
 * inside of each property, built from what kind of home it is.
 */
import { deepRoom } from '../world/rooms';
import type { EntryDef, ExitDef, FacadeDef, LevelDef, LightDef, PropDef, StationDef } from '../world/LevelTypes';
import { PROP_SIZE, propHalf } from '../world/LevelTypes';
import { FURNITURE } from '../property/catalogue';
import { addDecor, roomDecor, type DecorRoom } from '../world/roomDecor';
import type { AreaId } from '../progress/Progress';
import { PROPERTIES, PROPERTY_LIST, QUALITY_LABELS, formatPounds, type PropertyDef, type RoomKind } from './catalogue';

const ROOM = { minZ: -1.6, maxZ: 1.4 };
const F = (item: string, x: number, z: number, extra: Partial<PropDef> = {}): PropDef => ({
  kind: 'furniture', item, x, z, size: FURNITURE[item].size, colour: extra.colour ?? FURNITURE[item].colours[0], solid: FURNITURE[item].mount === 'floor', wallY: FURNITURE[item].wallY, ...extra,
});

// ---- H. Sterling, jewellers (Riverside Centre) ----------------------------------------------
export const JEWELLER: LevelDef = {
  id: 'jeweller',
  name: 'H. Sterling',
  district: 'Riverside Centre',
  theme: 'jeweller',
  bounds: { minX: 0, maxX: 18, ...ROOM },
  entries: [{ id: 'door', x: 1.4, z: 0.4, facing: 1 }],
  exits: [{ id: 'out', kind: 'door', x: 0.6, z: 0.9, to: 'mall', toEntry: 'jeweller', label: 'Back out to the shopping centre' }],
  facades: [{ kind: 'interior', x0: 0, x1: 18, label: 'H. STERLING — FINE JEWELLERS SINCE 1962', colour: '#1c1c24' }],
  props: [
    { kind: 'display_cabinet', x: 3.2, z: -1.3, label: 'rings' },
    { kind: 'glass_counter', x: 5.6, z: -0.55 },
    { kind: 'display_cabinet', x: 7.6, z: -1.3, label: 'watches' },
    { kind: 'jewel_bust', x: 9.6, z: -1.35 },
    { kind: 'jewel_bust', x: 10.3, z: -1.35, colour: '#2a1a2a' },
    { kind: 'jewel_bust', x: 11.0, z: -1.35 },
    { kind: 'display_cabinet', x: 13.0, z: -1.3, label: 'grills' },
    { kind: 'shop_counter', x: 15.6, z: -0.6 },
    F('plant_tall', 17.4, -1.85, { colour: '#e8e4dc' }),
    F('wall_light', 4.4, -2.0, { colour: '#c9a227' }),
    F('wall_light', 12.0, -2.0, { colour: '#c9a227' }),
    F('rug_long', 9.0, 0.2, { colour: '#1f2a44', solid: false }),
  ],
  stations: [
    { id: 'jeweller_case', x: 3.2, z: -0.65, label: 'RINGS|Look at the rings', tab: 'ring' },
    { id: 'jeweller_case', x: 7.6, z: -0.65, label: 'WATCHES|Look at the watches', tab: 'watch' },
    { id: 'jeweller_case', x: 10.3, z: -0.75, label: 'NECKLACES|Look at the chains', tab: 'necklace' },
    { id: 'jeweller_case', x: 13.0, z: -0.65, label: 'GRILLS|Look at the grills', tab: 'grill' },
    {
      id: 'jeweller_counter', x: 15.6, z: 0.2, label: 'Talk to Marcus (buy, sell back)',
      npc: { name: 'Marcus', seed: 9152, body: 'male', top: 'tshirt', topColour: '#101014', dz: -1.65 },
    },
  ],
  pickups: [],
  encounters: [],
  lights: [
    { x: 3.2, y: 2.6, z: -0.8, colour: 0xfff4e0, intensity: 11, range: 6 },
    { x: 7.6, y: 2.6, z: -0.8, colour: 0xfff4e0, intensity: 11, range: 6 },
    { x: 10.3, y: 2.6, z: -0.8, colour: 0xfff0d8, intensity: 11, range: 6 },
    { x: 13.0, y: 2.6, z: -0.8, colour: 0xfff4e0, intensity: 11, range: 6 },
    { x: 15.6, y: 2.8, z: -0.4, colour: 0xffe8c8, intensity: 8, range: 7 },
  ],
  weather: 'indoors',
  objective: 'Browse the cases, buy at the counter. What you buy goes in your pockets',
};

// ---- Wrongmove, estate agents (Meridian Financial, City Centre) ------------------------------------
export const ESTATE_AGENT: LevelDef = {
  id: 'estate_agent',
  name: 'Wrongmove',
  district: 'City Centre',
  theme: 'estate_agent',
  bounds: { minX: 0, maxX: 14, ...ROOM },
  entries: [{ id: 'door', x: 1.4, z: 0.4, facing: 1 }],
  exits: [{ id: 'out', kind: 'door', x: 0.6, z: 0.9, to: 'city', toEntry: 'agent', label: 'Back out to Market Square' }],
  facades: [{ kind: 'interior', x0: 0, x1: 14, label: 'WRONGMOVE — SALES · LETTINGS · MANAGEMENT', colour: '#e8e4dc' }],
  props: [
    { kind: 'agent_window', x: 3.1, z: -1.85 },
    { kind: 'agent_board', x: 5.25, z: -1.95, label: 'FOR SALE', solid: false },
    { kind: 'agent_board', x: 6.05, z: -1.95, label: 'SOLD', solid: false },
    F('canvas_art', 11.8, -2.0, { colour: '#2a6aa8' }),
    { kind: 'computer_desk', x: 7.0, z: -0.5, size: [0.7, 0.35] },
    { kind: 'computer_desk', x: 10.4, z: -0.5, size: [0.7, 0.35] },
    F('armchair', 5.0, -1.7, { colour: '#3a4a6a' }),
    F('plant_tall', 12.6, -1.85),
    F('bookcase', 13.2, -1.95, { colour: '#e8e4dc' }),
    F('wall_clock', 8.7, -2.0),
  ],
  stations: [
    { id: 'agent_window', x: 3.1, z: -1.0, label: 'LISTINGS|Browse property for sale' },
    {
      id: 'agent_desk', x: 7.0, z: 0.25, label: 'Talk to Fiona (buy, sell, let, your portfolio)',
      npc: { name: 'Fiona', seed: 6203, body: 'female', top: 'tshirt', topColour: '#1f2a44', dz: -1.6 },
    },
    {
      id: 'agent_desk', x: 10.4, z: 0.25, label: 'Talk to Raj (lettings and your tenants)', tab: 'rentals',
      npc: { name: 'Raj', seed: 3318, body: 'male', top: 'tshirt', topColour: '#e8e4dc', dz: -1.6 },
    },
  ],
  pickups: [],
  encounters: [],
  lights: [
    { x: 3.5, y: 2.8, z: -0.4, colour: 0xfff4e8, intensity: 9, range: 8 },
    { x: 9.5, y: 2.8, z: -0.4, colour: 0xfff4e8, intensity: 9, range: 8 },
  ],
  weather: 'indoors',
  objective: 'Buy, sell and let property. Your whole portfolio is at the desk',
};

// ---- Ashcombe Park: the gated road off Leisure Park ---------------------------------------------
const STREET_Z = { minZ: -2, maxZ: 2 };
export const ASHCOMBE: LevelDef = {
  id: 'ashcombe',
  name: 'Ashcombe Park',
  district: 'Ashcombe Park',
  theme: 'ashcombe',
  bounds: { minX: 0, maxX: 196, ...STREET_Z },
  entries: [
    { id: 'gate', x: 3, z: 0, facing: 1 },
    { id: 'left', x: 2, z: 0, facing: 1 },
  ],
  exits: [{ id: 'to_leisure', kind: 'edge', side: 'left', x: 0, z: 0, to: 'leisure', toEntry: 'ashcombe', label: 'Leisure Park' }],
  facades: [
    { kind: 'fence', x0: 0, x1: 12 },
    { kind: 'semi', x0: 12, x1: 30 },
    { kind: 'office', x0: 30, x1: 44, label: 'ASHCOMBE TOWER' },
    { kind: 'tower', x0: 44, x1: 58, label: 'BELGRAVE MANSIONS' },
    { kind: 'mansion', x0: 58, x1: 74, label: 'WYVERN HALL', flags: ['brick'] },
    { kind: 'showroom', x0: 74, x1: 90 },
    { kind: 'office', x0: 90, x1: 106, label: 'THE PINNACLE' },
    { kind: 'mansion', x0: 106, x1: 126, label: 'ASHCOMBE MANOR', flags: ['georgian'] },
    { kind: 'mansion', x0: 126, x1: 146, label: 'THE GLASSHOUSE', flags: ['modern'] },
    { kind: 'mansion', x0: 146, x1: 166, label: 'HEATHFIELD HOUSE', flags: ['stone'] },
    { kind: 'mansion', x0: 166, x1: 186, label: 'KENSINGTON LODGE', flags: ['georgian'] },
    { kind: 'fence', x0: 186, x1: 196 },
  ],
  props: [
    { kind: 'security_post', x: 8, z: -1.85, item: 'post_high' },
    { kind: 'barrier', x: 10.5, z: 1.4 },
    { kind: 'car', x: 26, z: 1.4, colour: '#1a1a1a' },
    { kind: 'planter', x: 33, z: -1.55 },
    { kind: 'lamp_post', x: 46, z: -1.85 },
    { kind: 'car', x: 62, z: 1.4, colour: '#e8e4dc' },
    { kind: 'planter', x: 77.5, z: -1.55 },
    { kind: 'lamp_post', x: 92, z: -1.85 },
    { kind: 'car', x: 101, z: 1.4, colour: '#2a3a5a' },
    { kind: 'bench', x: 110, z: 1.55 },
    { kind: 'lamp_post', x: 128, z: -1.85 },
    { kind: 'car', x: 141, z: 1.4, colour: '#7a1414' },
    { kind: 'security_post', x: 149, z: -1.85, item: 'post_medium' },
    { kind: 'lamp_post', x: 168, z: -1.85 },
    { kind: 'car', x: 181, z: 1.4, colour: '#c9a227' },
    { kind: 'planter', x: 190, z: -1.55 },
  ],
  pickups: [],
  encounters: [],
  lights: [
    { x: 20, y: 4, z: 0, colour: 0xffe2b0, intensity: 14, range: 16 },
    { x: 66, y: 4, z: 0, colour: 0xffe2b0, intensity: 14, range: 16 },
    { x: 116, y: 4, z: 0, colour: 0xffe2b0, intensity: 14, range: 16 },
    { x: 156, y: 4, z: 0, colour: 0xffe2b0, intensity: 14, range: 16 },
  ],
  weather: 'clear',
  objective: 'Private road. The big houses are for sale through Wrongmove: have a look round',
};

/** Doors that lead to the new places from existing streets: [area, exit, matching entry]. */
const NEW_DOORS: { area: AreaId; exit: ExitDef; entry: EntryDef }[] = [
  {
    area: 'mall',
    exit: { id: 'jeweller_door', kind: 'door', x: 34, z: -1.6, to: 'jeweller', toEntry: 'door', shop: 'jeweller', label: 'Into H. Sterling (jewellers)' },
    entry: { id: 'jeweller', x: 34, z: -1.0, facing: -1 },
  },
  {
    area: 'city',
    exit: { id: 'agent_door', kind: 'door', x: 9, z: -1.6, to: 'estate_agent', toEntry: 'door', label: 'Into Wrongmove (estate agents)' },
    entry: { id: 'agent', x: 9, z: -1.0, facing: 1 },
  },
  {
    area: 'leisure',
    exit: { id: 'ashcombe_gate', kind: 'door', x: 4, z: -1.6, to: 'ashcombe', toEntry: 'gate', label: 'Through the gates to Ashcombe Park (private road)' },
    entry: { id: 'ashcombe', x: 4, z: -1.0, facing: 1 },
  },
];

const exitId = (id: string) => `prop_${id}`;

/** Put every property's front door, the jeweller's, the agent's and the Ashcombe gate on their streets. */
export function addPropertyDoors(levels: Record<AreaId, LevelDef>): void {
  for (const d of NEW_DOORS) {
    const l = levels[d.area];
    if (!l.exits.some((e) => e.id === d.exit.id)) l.exits.push(d.exit);
    if (!l.entries.some((e) => e.id === d.entry.id)) l.entries.push(d.entry);
  }
  for (const p of PROPERTY_LIST) {
    const l = levels[p.area];
    if (l.exits.some((e) => e.id === exitId(p.id))) continue;
    l.exits.push({ id: exitId(p.id), kind: 'door', x: p.x, z: -1.6, to: 'property', toEntry: p.id, label: `${p.name}: ${p.type.toLowerCase()} for sale` });
    l.entries.push({ id: exitId(p.id), x: p.x, z: -1.0, facing: 1 });
  }
}

/** What a property's door says and does, for this save: see realty/levels in property/levels.ts. */
export interface DoorState {
  label: string;
  locked?: string;
  board?: string;
}

/** Put the door labels, locks and agents' boards on a street for this save. */
export function dressStreet(level: LevelDef, state: (id: string) => DoorState): LevelDef {
  const here = PROPERTY_LIST.filter((p) => p.area === level.id);
  if (!here.length) return level;
  const props: PropDef[] = [];
  const exits = level.exits.map((e) => {
    const p = e.to === 'property' ? PROPERTIES[e.toEntry] : undefined;
    if (!p) return e;
    const s = state(p.id);
    if (s.board) props.push({ kind: 'agent_board', x: p.x + (p.cat === 'mansion' ? -2.6 : 1.3), z: -1.85, label: s.board, solid: false });
    return s.locked ? { ...e, label: s.label, requires: 'never:let', lockedText: s.locked } : { ...e, label: s.label };
  });
  return { ...level, exits, props: [...level.props, ...props] };
}

// ---- inside a property ----------------------------------------------------------------------------

const ROOM_NAMES: Record<RoomKind, string> = {
  hall: 'Hallway', living: 'Living room', kitchen: 'Kitchen', dining: 'Dining room', bedroom: 'Bedroom', master: 'Master bedroom',
  bathroom: 'Bathroom', ensuite: 'En-suite', studio: 'Studio', study: 'Study', cinema: 'Cinema room', games: 'Games room', gym: 'Home gym',
  bar: 'Bar', pool: 'Pool room', dressing: 'Dressing room', conservatory: 'Conservatory', terrace: 'Roof terrace',
};
const ROOM_WIDTH: Record<RoomKind, number> = {
  hall: 3.4, living: 6.2, kitchen: 4.6, dining: 4.6, bedroom: 4.4, master: 5.6, bathroom: 3.4, ensuite: 3.0, studio: 7.4, study: 4.2,
  cinema: 6.0, games: 6.6, gym: 5.6, bar: 5.0, pool: 12.0, dressing: 3.8, conservatory: 5.4, terrace: 5.6,
};
const WET: RoomKind[] = ['kitchen', 'bathroom', 'ensuite', 'pool'];

/** Floors and walls by fit-out: [floor, wall] for dry rooms, then wet rooms. */
const FINISH_BY_QUALITY: Record<number, { dry: [string, string][]; wet: [string, string] }> = {
  1: { dry: [['f_grey_carpet', 'w_magnolia'], ['f_grey_carpet', 'w_white']], wet: ['f_stone_tiles', 'w_tiles'] },
  2: { dry: [['f_cream_carpet', 'w_magnolia'], ['f_oak', 'w_sage'], ['f_plum_carpet', 'w_slate_blue']], wet: ['f_stone_tiles', 'w_tiles'] },
  3: { dry: [['f_oak', 'w_white'], ['f_cream_carpet', 'w_sage'], ['f_oak', 'w_stripes']], wet: ['f_stone_tiles', 'w_tiles'] },
  4: { dry: [['f_walnut', 'w_charcoal'], ['f_oak', 'w_brick'], ['f_cream_carpet', 'w_navy']], wet: ['f_slate_tiles', 'w_tiles'] },
  5: { dry: [['f_walnut', 'w_panelling'], ['f_check_tiles', 'w_stripes'], ['f_walnut', 'w_charcoal'], ['f_cream_carpet', 'w_navy']], wet: ['f_slate_tiles', 'w_tiles'] },
};

const FABRIC_BY_Q = ['', '#5a5a5e', '#3a4a6a', '#4a5a3a', '#2a2a2e', '#7a2a2a'];
const WOOD_BY_Q = ['', '#c8a070', '#c8a070', '#8a5a32', '#4a2e1a', '#2a2a2e'];

/** What goes in each kind of room, best fit-out last; pieces that don't fit the wall are left out. */
function furnishing(kind: RoomKind, q: number): (string | PropDef['kind'])[] {
  const posh = q >= 4;
  switch (kind) {
    case 'hall':
      return ['table', posh ? 'painting' : 'wall_clock', 'plant_small'];
    case 'living':
      return [posh ? 'arc_lamp' : 'floor_lamp', q >= 2 ? 'sofa_3' : 'sofa_2', 'coffee_table', posh ? 'tv_65' : 'tv_43', 'armchair', 'bookcase', posh ? 'canvas_art' : 'painting'];
    case 'studio':
      return ['bed_single', 'sofa_2', 'tv_43', 'counter', 'cooker', 'fridge', 'poster_frame'];
    case 'kitchen':
      return ['cooker', 'counter', q >= 3 ? 'fridge2' : 'fridge', posh ? 'island' : 'washer', 'wall_cupboards'];
    case 'dining':
      return ['dining_chair', 'dining_table', 'dining_chair', posh ? 'painting' : 'wall_clock', 'plant_tall'];
    case 'bedroom':
      return [q >= 2 ? 'bed_double' : 'bed_single', 'bedside', 'wardrobe2', 'drawers', 'poster_frame'];
    case 'master':
      return ['bedside', 'bed_double', 'bedside', 'wardrobe2', 'mirror_stand', posh ? 'tv_65' : 'painting'];
    case 'bathroom':
    case 'ensuite':
      return ['bath', 'toilet', 'basin', 'bath_cabinet', 'towel_rail'];
    case 'study':
      return ['bookcase', 'desk2', 'armchair', 'bookcase', 'wall_clock'];
    case 'cinema':
      return ['cinema_seats', 'cinema_seats', 'neon_sign'];
    case 'games':
      return ['pool_table', 'jukebox', 'fruit_machine', 'neon_sign'];
    case 'gym':
      return ['weights', 'bag', 'rack', 'mirror_stand'];
    case 'bar':
      return ['bar', 'wall_shelf', 'neon_sign', 'pub_table'];
    case 'pool':
      return ['pool_lounger', 'plant_tall', 'pool_lounger', 'plant_tall'];
    case 'dressing':
      return [];
    case 'conservatory':
      return ['plant_tall', 'armchair', 'coffee_table', 'armchair', 'plant_tall'];
    case 'terrace':
      return ['terrace_sofa', 'terrace_table', 'plant_tall'];
  }
}

const BACK_Z = -2.3;

/**
 * The middle of each room, now rooms are at their real depth (world/rooms.ts): what stands out on the floor rather
 * than against the back wall. All of it is in front of the walkway (z 1.6 and on), so it never blocks the way through.
 */
function midRoom(kind: RoomKind, x0: number, x1: number, q: number): PropDef[] {
  const w = x1 - x0;
  const cx = (x0 + x1) / 2;
  const posh = q >= 4;
  const fabric = FABRIC_BY_Q[q] || '#4a4a4e';
  const wood = WOOD_BY_Q[q] || '#8a5a32';
  const out: PropDef[] = [];
  const f = (item: string, x: number, z: number, extra: Partial<PropDef> = {}) => out.push(F(item, x, z, extra));
  switch (kind) {
    case 'living':
    case 'studio':
      f(posh ? 'rug_long' : 'rug_round', cx, 3.4, { solid: false });
      f('coffee_table', cx, 3.4, { colour: wood });
      f('armchair', cx - 1.5, 3.4, { rot: 3, colour: fabric });
      if (w > 5) f('armchair', cx + 1.5, 3.4, { rot: 1, colour: fabric });
      break;
    case 'dining':
    case 'kitchen':
      f('dining_table', cx, 3.4, { colour: wood });
      for (const dx of [-0.45, 0.45]) {
        f('dining_chair', cx + dx, 2.7, { colour: wood });
        f('dining_chair', cx + dx, 4.1, { rot: 2, colour: wood });
      }
      break;
    case 'bedroom':
    case 'master':
      f('rug_long', cx, 3.0, { solid: false });
      if (w > 4.6) f('armchair', x1 - 1.0, 4.4, { rot: 1, colour: fabric });
      f('plant_tall', x0 + 0.6, 4.8);
      break;
    case 'study':
      f('rug_round', cx, 3.2, { solid: false });
      f('armchair', cx, 3.4, { rot: 2, colour: fabric });
      break;
    case 'cinema':
      // Rows of seats facing the screen on the back wall.
      for (const z of [2.0, 3.3, 4.6]) out.push({ kind: 'cinema_seats', x: cx, z, size: [Math.min(1.6, w / 2 - 0.6), 0.45] });
      break;
    case 'games':
      out.push({ kind: 'pool_table', x: cx, z: 3.4 });
      out.push({ kind: 'pub_table', x: x1 - 0.9, z: 4.8 });
      break;
    case 'bar':
      for (const [dx, z] of [[-1.2, 3.0], [1.2, 4.4]] as const) {
        out.push({ kind: 'pub_table', x: cx + dx, z });
        f('dining_chair', cx + dx - 0.7, z, { rot: 3 });
        f('dining_chair', cx + dx + 0.7, z, { rot: 1 });
      }
      break;
    case 'gym':
      out.push({ kind: 'gym_kit', item: 'mat', x: cx - 0.8, z: 3.4, solid: false });
      out.push({ kind: 'gym_kit', item: 'bag', x: x1 - 1.0, z: 3.8 });
      break;
    case 'pool':
      // A proper pool: lanes running the length of the room, a deck all round, loungers along the front.
      out.push({ kind: 'pool_basin', x: cx, z: 2.9, size: [w / 2 - 0.9, 2.0], solid: false });
      out.push({ kind: 'pool_lounger', x: x0 + 1.4, z: 5.4 });
      out.push({ kind: 'pool_lounger', x: x1 - 1.4, z: 5.4 });
      break;
    case 'conservatory':
      f('armchair', cx - 1.0, 3.2, { colour: fabric });
      f('coffee_table', cx, 3.6, { colour: wood });
      f('plant_tall', x1 - 0.6, 4.6);
      break;
    case 'dressing':
      out.push({ kind: 'dressing_island', x: cx, z: 3.2 });
      break;
    default:
      break;
  }
  return out;
}

/**
 * Fittings built into a room: pieces along the back wall (`span` stretches them to the room's width), the
 * floor, things hung from the ceiling or standing in the middle. `back` is how far the furniture along the
 * back wall moves forward to clear them.
 */
const ROOM_FIT: Partial<Record<RoomKind, { back: number; pieces: { kind: PropDef['kind']; depth: number; span?: boolean; z?: number; solid?: boolean }[] }>> = {
  cinema: { back: 0.3, pieces: [{ kind: 'cinema_screen', depth: 0.24, solid: false }, { kind: 'projector', depth: 0.3, z: -0.2, solid: false }] },
  conservatory: { back: 0.48, pieces: [{ kind: 'conservatory_glazing', depth: 0.48, span: true }] },
  terrace: { back: 0.48, pieces: [{ kind: 'terrace_deck', depth: 7.9, span: true, z: 1.65, solid: false }, { kind: 'terrace_balustrade', depth: 0.48, span: true }] },
  dressing: { back: 0.62, pieces: [{ kind: 'wardrobe_wall', depth: 0.62, span: true }, { kind: 'dressing_island', depth: 0.7, z: -0.75 }] },
};

/**
 * The inside of a property: its rooms side by side along the walkway, each with its own floor, walls and
 * furniture, front door in the hallway. `as` says whether you're viewing it (the brochure) or it's yours.
 */
/** Where the front door is, in the first room's back wall. */
const DOOR_X = 0.9;

export function buildPropertyInterior(p: PropertyDef, as: 'viewing' | 'owner', personal: boolean, priceText: string, viaAgent = false): LevelDef {
  const scale = [0, 0.85, 0.92, 1, 1.08, 1.2][p.quality];
  const fin = FINISH_BY_QUALITY[p.quality];
  const facades: FacadeDef[] = [];
  const decor: PropDef[] = [];
  const props: PropDef[] = [];
  const walls: NonNullable<LevelDef['walls']> = [];
  const lights: LightDef[] = [];
  const stations: StationDef[] = [];
  let x = 0;
  let dry = 0;
  let bedX: number | null = null;
  p.rooms.forEach((kind, i) => {
    // A hall with stairs needs room for the front door and the flight side by side.
    const w = Math.max(kind === 'hall' && p.stairs ? 4.4 : 0, Math.round(ROOM_WIDTH[kind] * scale * 10) / 10);
    const x0 = x;
    const x1 = x + w;
    const [floor, wall] = WET.includes(kind) ? fin.wet : fin.dry[dry++ % fin.dry.length];
    facades.push({ kind: 'room', x0, x1, label: ROOM_NAMES[kind], floor, wall });
    if (i > 0) walls.push({ minX: x0 - 0.1, maxX: x0 + 0.1, minZ: -2.4, maxZ: 0.1 });
    lights.push({ x: (x0 + x1) / 2, y: 2.6, z: -0.3, colour: WET.includes(kind) ? 0xf4f6ff : p.quality >= 4 ? 0xffe0b0 : 0xffd8a0, intensity: 9, range: Math.max(7, w + 2) });
    // Stairs up from the hallway.
    let cursor = x0 + 0.35;
    if (kind === 'hall') {
      if (p.stairs) {
        props.push({ kind: 'staircase', x: x1 - 1.25, z: -1.75, size: [1.1, 0.5], colour: WOOD_BY_Q[p.quality] });
      }
      cursor = x0 + 1.9;
    }
    // The front door is in the first room's back wall (x 0.9): whatever the room, nothing goes in front of it.
    if (i === 0) cursor = Math.max(cursor, DOOR_X + 1.0);
    const limit = kind === 'hall' && p.stairs ? x1 - 2.5 : x1 - 0.3;
    const fit = ROOM_FIT[kind];
    for (const f of fit?.pieces ?? []) {
      const half: [number, number] = [f.span ? (w - 0.3) / 2 : PROP_SIZE[f.kind][0], f.depth / 2];
      props.push({ kind: f.kind, x: (x0 + x1) / 2, z: f.z ?? BACK_Z + f.depth / 2, size: half, ...(f.solid === false ? { solid: false } : {}) });
    }
    const backZ = BACK_Z + (fit?.back ?? 0);
    for (const item of furnishing(kind, p.quality)) {
      const fdef = FURNITURE[item];
      if (fdef) {
        const [hx, hz] = fdef.size;
        if (fdef.mount === 'wall') {
          // Wall pieces hang over whatever's in the middle of the room.
          let wx = (x0 + x1) / 2 + (props.length % 2 ? -0.6 : 0.6);
          // Never hung over the front door.
          if (Math.abs(wx - DOOR_X) < hx + 0.6) wx = DOOR_X + hx + 0.6;
          props.push(F(item, wx, -2.25, { colour: fdef.colours[(p.quality + i) % fdef.colours.length] }));
          continue;
        }
        if (cursor + hx * 2 > limit) continue;
        const colour = fdef.cat === 'living' || fdef.cat === 'bedroom' ? (fdef.colours.includes(FABRIC_BY_Q[p.quality]) ? FABRIC_BY_Q[p.quality] : fdef.colours[0]) : fdef.colours.includes(WOOD_BY_Q[p.quality]) ? WOOD_BY_Q[p.quality] : fdef.colours[0];
        const mount = fdef.mount === 'rug' ? { z: -0.9 } : { z: backZ + hz };
        props.push(F(item, cursor + hx, mount.z, { colour }));
        if ((item === 'bed_double' || item === 'bed_single') && bedX === null) bedX = cursor + hx;
        if (fdef.mount !== 'rug') cursor += hx * 2 + 0.2;
      } else {
        const k = item as PropDef['kind'];
        const [hx, hz] = PROP_SIZE[k];
        if (cursor + hx * 2 > limit) continue;
        props.push({ kind: k, x: cursor + hx, z: Math.max(-1.95, backZ + hz), ...(k === 'fountain' ? { size: [0.9, 0.5] as [number, number] } : {}) });
        cursor += hx * 2 + 0.25;
      }
    }
    props.push(...midRoom(kind, x0, x1, p.quality));
    const dk = DECOR_FOR[kind];
    if (dk) decor.push(...roomDecor(dk, x0, x1));
    x = x1;
  });
  const hallMid = 1.0;
  // A viewing booked through the agent (the office or the computer at home) takes you straight home: the front
  // door can't be a way onto streets further along than you've got.
  const exits: ExitDef[] = [
    as === 'viewing' && viaAgent
      ? { id: 'front_door', kind: 'door', x: DOOR_X, z: -1.4, to: 'home', toEntry: 'door', label: 'Leave: straight home' }
      : { id: 'front_door', kind: 'door', x: DOOR_X, z: -1.4, to: p.area, toEntry: exitId(p.id), label: 'Go out (front door)' },
  ];
  const entries: EntryDef[] = [{ id: p.id, x: 1.4, z: -0.4, facing: 1 }];
  stations.push({
    id: 'prop_info', x: hallMid + 1.2, z: 0.3,
    label: as === 'viewing' ? `BROCHURE|${p.type}, ${priceText}: details and buy` : `YOUR PROPERTY|${p.name}: let, sell or manage`,
  });
  if (as === 'owner' && personal && bedX !== null) stations.push({ id: 'prop_rest', x: bedX, z: -0.15, label: 'BED|Rest here' });
  const built = deepRoom({
    id: 'property',
    name: p.name,
    district: p.locality,
    theme: 'home',
    bounds: { minX: 0, maxX: x, minZ: -1.8, maxZ: 1.4 },
    entries,
    exits,
    facades,
    walls,
    props,
    pickups: [],
    encounters: [],
    stations,
    lights,
    weather: 'indoors',
    objective: as === 'viewing' ? `Viewing: ${p.type.toLowerCase()}, ${QUALITY_LABELS[p.quality].toLowerCase()} fit-out. The brochure's in the hall` : personal ? `${p.name}. Yours` : `${p.name}. Yours, on the market to let`,
  });
  // The way from the front door into the room stays clear: anything standing in front of it (mid-room pieces on the
  // front floor included) is left out. Wall pieces, rugs and the stairs don't count.
  const clear = built.props.filter((pr) => {
    if (pr.solid === false || pr.kind === 'staircase' || (pr.kind === 'furniture' && pr.z <= -2.2)) return true;
    if (pr.kind === 'furniture' && FURNITURE[pr.item ?? '']?.mount === 'rug') return true;
    const [hx] = propHalf(pr);
    return Math.abs(pr.x - DOOR_X) >= hx + 0.55;
  });
  // Each room dressed round its edges with the furniture pack, wherever that touches nothing already there.
  return { ...built, props: [...clear, ...addDecor({ ...built, props: clear }, decor, built.bounds.maxZ)] };
}

/** Which dressing each kind of room gets (world/roomDecor.ts). */
const DECOR_FOR: Partial<Record<RoomKind, DecorRoom>> = {
  hall: 'hall', living: 'living', studio: 'living', kitchen: 'kitchen', dining: 'dining', bedroom: 'bedroom', master: 'bedroom',
  dressing: 'bedroom', bathroom: 'bathroom', ensuite: 'bathroom', study: 'study',
};

/**
 * The fixed stand-in for the inside of a property (the real one is built from the save when you go in).
 * It has an entry for every property so every front door on the street leads somewhere.
 */
export function propertyPlaceholder(): LevelDef {
  const first = PROPERTY_LIST[0];
  const base = buildPropertyInterior(first, 'viewing', false, formatPounds(first.price));
  return { ...base, entries: PROPERTY_LIST.map((p) => ({ id: p.id, x: 1.4, z: -0.4, facing: 1 as const })) };
}
