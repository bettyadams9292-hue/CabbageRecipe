import { ROOM_EXTRA, deepRoom } from '../world/rooms';
import { addDecor, roomDecor } from '../world/roomDecor';
import type { ContainerDef, LevelDef, PropDef, StationDef } from '../world/LevelTypes';
import { propHalf } from '../world/LevelTypes';
import { BIKE_SIZE, BIKES, FURNITURE, GARAGE_SPACES, ROOMS, ROOM_IDS, allowedRooms, roomAt, type FurnitureDef, type RoomId } from './catalogue';
import type { PlacedAt, PropertySave } from './state';
import { gymProps, gymStations, type GymSave } from '../training/gym';

/**
 * 14 Tanner Road, built from the save: the fixed fittings (wardrobe, desk,
 * kitchen, gym, workbench) never move; everything you've bought sits where
 * you put it. The same rules decide whether a spot is free in the placement
 * editor and in the collision the game uses, so what you see is what you bump.
 */

/** Furniture stands against the back wall at most this far back... */
export const BACK_Z = -2.3;
/** ...and never reaches into the walkway along the front of the house. */
export const LANE_Z = 0.55;
/** Rooms are at their real depth now (world/rooms.ts): past the walkway, the rest of the floor is yours to furnish too. */
export const FRONT_FLOOR_Z = 1.6;
export const FRONT_FLOOR_END = HOME_FRONT_Z() - 0.35;
function HOME_FRONT_Z(): number {
  return 1.4 + ROOM_EXTRA;
}
/** Gap kept from the side walls. */
export const SIDE_MARGIN = 0.15;
export const FRONT_DOOR_X = -8;
/**
 * The garage, along its back wall from the left: the roller door with the bikes parked nose-in at it, the safe (the
 * stash), the workbench under its pegboard, and the stairs down to the basement in the far corner.
 */
export const GARAGE = { door: 14.2, doorW: 3.2, safe: 16.75, bench: 18.75 };
/** The stairs down to the basement, in the garage's far back corner. */
export const STAIRWELL = { x: 21.0, z: -1.45, hx: 0.85, hz: 0.9 };
/** Pieces may not touch: keep this much air between them. */
const ALLOWED_GAP = 0.02;

export const HOME_BOUNDS = { minX: -26, maxX: 22, minZ: -1.8, maxZ: 1.4 };

/** Internal walls with a doorway at the front (z 0.1..1.4). */
export const HOME_WALLS = [
  { minX: -20.1, maxX: -19.9, minZ: -2.4, maxZ: 0.1 },
  { minX: -13.1, maxX: -12.9, minZ: -2.4, maxZ: 0.1 },
  { minX: -4.1, maxX: -3.9, minZ: -2.4, maxZ: 0.1 },
  { minX: 1.9, maxX: 2.1, minZ: -2.4, maxZ: 0.1 },
  { minX: 11.9, maxX: 12.1, minZ: -2.4, maxZ: 0.1 },
];

/** Fittings that come with the house. */
export const HOME_FIXTURES: PropDef[] = [
  // bathroom
  { kind: 'bath', x: -24.9, z: -1.9 },
  { kind: 'toilet', x: -23.2, z: -2.0 },
  { kind: 'basin', x: -22.1, z: -2.05 },
  // bedroom
  { kind: 'wardrobe', x: -15.4, z: -1.45 },
  { kind: 'desk', x: -13.9, z: -1.45 },
  { kind: 'furniture', item: 'bedside', x: -17.3, z: -2.08, size: [0.25, 0.22], colour: '#8a5a32' },
  // living room: the hall table with the phone just inside the front door, and the computer desk
  { kind: 'table', x: -6.6, z: -1.9 },
  { kind: 'computer_desk', x: -5.0, z: -1.95, size: [0.6, 0.32] },
  // kitchen
  { kind: 'counter', x: -1.2, z: -1.45 },
  { kind: 'cooker', x: -3.2, z: -1.45 },
  { kind: 'fridge', x: 1.3, z: -1.45 },
  // gym: the kit itself comes from the save (training/gymKit.ts)
  { kind: 'coach_board', x: 2.45, z: -2.2, size: [0.4, 0.06], solid: false },
  // garage: bikes at the roller door, the stash, the workbench, a stack of tyres in the front corner, the stairs down
  { kind: 'workbench', x: GARAGE.bench, z: -1.4 },
  { kind: 'chest', x: GARAGE.safe, z: -1.55 },
  { kind: 'tyre_stack', x: 21.4, z: 4.9 },
  { kind: 'stairwell', x: STAIRWELL.x, z: STAIRWELL.z, size: [STAIRWELL.hx, STAIRWELL.hz] },
];

const FIXED_STATIONS: StationDef[] = [
  { id: 'wardrobe', x: -15.4, z: -0.8, label: 'Wardrobe: change your look' },
  { id: 'mirror', x: -16.9, z: -1.15, label: 'Mirror: check yourself' },
  { id: 'contacts', x: -6.6, z: -1.2, label: 'Phone: ring a cab or your contacts' },
  { id: 'computer', x: -5.0, z: -1.25, label: 'Computer: shop for furniture, arrange the house, decorate' },
  { id: 'tin', x: -13.9, z: -0.9, label: 'Biscuit tin: your savings' },
  { id: 'kitchen', x: -1.2, z: -0.85, label: 'WORKTOP|Prepare food' },
  { id: 'gym', x: 2.45, z: -1.2, label: 'Coach’s board: training plan, moves and styles' },
  { id: 'garage', x: GARAGE.bench, z: -0.75, label: 'Workbench: repair, craft and upgrade weapons' },
  { id: 'storage', x: GARAGE.safe, z: -0.9, label: 'Stash: your safe' },
  { id: 'bike_rack', x: 13.75, z: 0.75, label: 'Bike store: take a bike out or put one away' },
];

export const HOME_CONTAINERS: ContainerDef[] = [
  { id: 'bedside', kind: 'drawers', x: -17.3, z: -1.6, label: 'Search the bedside drawers', fixed: [{ id: 'coin_silver', qty: 2 }, { id: 'plasters', qty: 2 }] },
];

/**
 * The rest of the house that does something (Stage 12): the kitchen, the
 * bathroom. Where you stand to use each (`stand`), and which way you face.
 * Labels are "THING|What it does" (the prompt shows "THING  [E]  What it does").
 */
export interface HouseSpot {
  id: StationDef['id'];
  x: number;
  z: number;
  label: string;
  stand: { x: number; z: number; yaw: number };
}
export const HOUSE_SPOTS: HouseSpot[] = [
  { id: 'cooker', x: -3.2, z: -0.85, label: 'COOKER|Cook food', stand: { x: -3.2, z: -0.74, yaw: Math.PI } },
  { id: 'cupboard', x: -2.05, z: -0.85, label: 'CUPBOARDS|Open cupboards', stand: { x: -2.05, z: -0.74, yaw: Math.PI } },
  { id: 'sink', x: -0.45, z: -0.85, label: 'SINK|Wash hands', stand: { x: -0.45, z: -0.74, yaw: Math.PI } },
  { id: 'fridge', x: 1.3, z: -0.85, label: 'FRIDGE|Open fridge', stand: { x: 1.3, z: -0.7, yaw: Math.PI } },
  { id: 'shower', x: -24.9, z: -0.95, label: 'SHOWER|Take shower', stand: { x: -24.9, z: -1.08, yaw: Math.PI } },
  { id: 'toilet', x: -23.2, z: -1.0, label: 'TOILET|Use toilet', stand: { x: -23.2, z: -1.3, yaw: 0 } },
  { id: 'basin', x: -22.1, z: -1.05, label: 'BATHROOM SINK|Wash and brush teeth', stand: { x: -22.1, z: -1.48, yaw: Math.PI } },
];
export const WORKTOP_STAND = { x: -1.25, z: -0.74, yaw: Math.PI };
export const HOUSE_SPOT_BY_ID: Partial<Record<StationDef['id'], HouseSpot>> = Object.fromEntries(HOUSE_SPOTS.map((h) => [h.id, h]));

/** In a piece's own space (x across, z towards the front) to the world. */
export function pieceLocal(at: { x: number; z: number; rot: number }, lx: number, lz: number): { x: number; z: number; yaw: number } {
  const t = -at.rot * (Math.PI / 2);
  return { x: at.x + lx * Math.cos(t) + lz * Math.sin(t), z: at.z - lx * Math.sin(t) + lz * Math.cos(t), yaw: t };
}

/** Stations that come with furniture you've placed: the bed, the dining table, the telly, the bathroom cabinet. */
export function furnitureStations(prop: PropertySave): StationDef[] {
  const out: StationDef[] = [];
  const seen = new Set<string>();
  for (const f of prop.furniture) {
    const def = FURNITURE[f.id];
    if (!def || !f.at) continue;
    // In the piece's own space its front is always its depth away (pieceLocal turns it), however it's turned.
    const front = (extra: number) => pieceLocal(f.at!, 0, def.size[1] + extra);
    const add = (id: StationDef['id'], label: string, extra = 0.3) => {
      if (seen.has(id)) return;
      const p = def.mount === 'wall' ? { x: f.at!.x, z: -1.1 } : front(extra);
      // Keep it on the floor in front of the walkway; a piece out on the front floor is used from in front of it.
      out.push({ id, x: p.x, z: f.at!.z >= FRONT_FLOOR_Z ? p.z : Math.min(0.5, p.z), label });
      seen.add(id);
    };
    if (f.id === 'bed_double' || f.id === 'bed_single') {
      // You get into bed from the side (the bench is at its foot): its left, about level with the pillows' end.
      if (!seen.has('bed')) {
        const p = pieceLocal(f.at!, -(def.size[0] + 0.25), 0.3);
        out.push({ id: 'bed', x: p.x, z: f.at!.z >= FRONT_FLOOR_Z ? p.z : Math.min(0.5, p.z), label: 'BED|Sleep or rest' });
        seen.add('bed');
      }
    }
    else if (f.id === 'dining_table' || f.id === 'island') add('dining', `${def.name.toUpperCase()}|Sit and eat`, 0.3);
    else if (f.id === 'tv_43' || f.id === 'tv_65') add('tv', 'TV|Watch telly', 0.35);
    else if (f.id === 'bath_cabinet') add('bath_cabinet', 'CABINET|Freshen up');
    else if (f.id === 'radio') {
      // Every radio is its own (its own station, power, volume and what it's playing): one station each.
      const p = front(0.3);
      // Used from the walkway in front of it (it's small, and often has a coffee table or a chair before it).
      out.push({ id: 'radio', x: p.x, z: f.at.z >= FRONT_FLOOR_Z ? p.z : 0.5, label: 'RADIO|CaliLabs FM', tab: f.uid });
    }
  }
  return out;
}

/** Bike bays in the garage: parked side by side in front of the roller door, nose in. */
export const GARAGE_SLOTS = [GARAGE.door - 1, GARAGE.door, GARAGE.door + 1].slice(0, GARAGE_SPACES).map((x) => ({ x, z: -0.85 }));

type Box = { minX: number; maxX: number; minZ: number; maxZ: number };
const overlap = (a: Box, b: Box, gap = 0) => a.minX < b.maxX + gap && a.maxX > b.minX - gap && a.minZ < b.maxZ + gap && a.maxZ > b.minZ - gap;

/** Spots that must stay clear so every station, cupboard and door can be reached from the walkway. */
function clearZones(): Box[] {
  const z: Box[] = [];
  for (const s of FIXED_STATIONS) z.push({ minX: s.x - 0.4, maxX: s.x + 0.4, minZ: s.z - 0.3, maxZ: 1.4 });
  // In front of the drawers, as wide as they are: a bed can stand right beside its bedside table.
  for (const c of HOME_CONTAINERS) z.push({ minX: c.x - 0.25, maxX: c.x + 0.25, minZ: c.z - 0.3, maxZ: 1.4 });
  z.push({ minX: FRONT_DOOR_X - 0.8, maxX: FRONT_DOOR_X + 0.8, minZ: -2.4, maxZ: 1.4 });
  return z;
}
const CLEAR = clearZones();

function fixtureBoxes(): Box[] {
  return HOME_FIXTURES.map((p) => {
    const [hx, hz] = propHalf(p);
    return { minX: p.x - hx, maxX: p.x + hx, minZ: p.z - hz, maxZ: p.z + hz };
  });
}
const FIXED = fixtureBoxes();

/** Footprint of a piece at a spot (x/z half extents swap on quarter turns). */
export function footprint(def: FurnitureDef, at: { x: number; z: number; rot: number }): Box {
  let [hx, hz] = def.size;
  if (def.mount !== 'wall' && at.rot % 2 === 1) [hx, hz] = [hz, hx];
  return { minX: at.x - hx, maxX: at.x + hx, minZ: at.z - hz, maxZ: at.z + hz };
}

/** Where a wall piece hangs: its z is fixed against the back wall. */
export function wallZ(def: FurnitureDef): number {
  return BACK_Z - 0.03 + def.size[1];
}

export type PlacementCheck = { ok: true; room: RoomId } | { ok: false; reason: string };

/**
 * Can this piece go here? Checks the room, the walls, the walkway, doors,
 * stations, the fixed fittings and everything else you've placed.
 */
/**
 * A chair tucked in at a table: it goes under the table's edge from one side only, by no more than about half its
 * depth (the seat under, the back still out), and its middle stays outside the table.
 */
function tucked(chair: Box, table: Box): boolean {
  const cx = (chair.minX + chair.maxX) / 2;
  const cz = (chair.minZ + chair.maxZ) / 2;
  if (cx > table.minX && cx < table.maxX && cz > table.minZ && cz < table.maxZ) return false;
  const ix = Math.min(chair.maxX, table.maxX) - Math.max(chair.minX, table.minX);
  const iz = Math.min(chair.maxZ, table.maxZ) - Math.max(chair.minZ, table.minZ);
  const w = chair.maxX - chair.minX;
  const d = chair.maxZ - chair.minZ;
  // Under the side of the table (overlapping across x) or its front or back (across z).
  const fromSide = ix <= w * 0.55 && iz >= d - 0.001;
  const fromEnd = iz <= d * 0.55 && ix >= w - 0.001;
  return fromSide || fromEnd;
}

export function checkPlacement(prop: PropertySave, def: FurnitureDef, at: { x: number; z: number; rot: number }, ignoreUid?: string): PlacementCheck {
  const room = roomAt(at.x);
  if (!room) return { ok: false, reason: 'Pick a room you can decorate' };
  if (!allowedRooms(def).includes(room)) return { ok: false, reason: `That belongs in the ${allowedRooms(def).map((r) => ROOMS[r].name.toLowerCase()).join(' or ')}` };
  const r = ROOMS[room];
  const box = footprint(def, at);
  if (box.minX < r.x0 + SIDE_MARGIN || box.maxX > r.x1 - SIDE_MARGIN) return { ok: false, reason: 'Hits the wall' };
  const others = prop.furniture.filter((f) => f.uid !== ignoreUid && f.at && FURNITURE[f.id]);
  if (def.mount === 'wall') {
    if (Math.abs(at.x - FRONT_DOOR_X) < 0.75 + def.size[0]) return { ok: false, reason: 'That’s where the front door is' };
    if (Math.abs(at.x - r.window) < (room === 'bathroom' ? 0.5 : 1.12) + def.size[0]) return { ok: false, reason: 'Covers the window' };
    if (room === 'bedroom' && Math.abs(at.x + 16.9) < 0.4 + def.size[0]) return { ok: false, reason: 'Covers the mirror' };
    for (const o of others) {
      const od = FURNITURE[o.id];
      if (od.mount !== 'wall') continue;
      const oy = od.wallY ?? 1.6;
      const y = def.wallY ?? 1.6;
      if (Math.abs(o.at!.x - at.x) < od.size[0] + def.size[0] + 0.05 && Math.abs(oy - y) < 0.6) return { ok: false, reason: `Overlaps the ${od.name.toLowerCase()}` };
    }
    return { ok: true, room };
  }
  if (box.minZ < BACK_Z - 0.001) return { ok: false, reason: 'Hits the wall' };
  if (def.tall && box.minZ < BACK_Z + 0.6 && box.minX < r.window + 1.0 && box.maxX > r.window - 1.0) return { ok: false, reason: 'Too tall to stand in front of the window' };
  // Either against the back, short of the walkway, or out on the floor in front of it.
  const inFront = box.minZ >= FRONT_FLOOR_Z - 0.001;
  if (!inFront && box.maxZ > LANE_Z + 0.001) return { ok: false, reason: 'Blocks the walkway' };
  if (inFront && box.maxZ > FRONT_FLOOR_END + 0.001) return { ok: false, reason: 'Too near the edge of the room' };
  if (def.mount === 'rug') {
    for (const o of others) {
      const od = FURNITURE[o.id];
      if (od.mount === 'rug' && overlap(box, footprint(od, o.at!))) return { ok: false, reason: 'Overlaps another rug' };
    }
    return { ok: true, room };
  }
  for (const w of HOME_WALLS) if (overlap(box, w)) return { ok: false, reason: 'Hits the wall' };
  for (const c of CLEAR) if (overlap(box, c)) return { ok: false, reason: 'Blocks a door, cupboard or station' };
  for (const f of FIXED) if (overlap(box, f, ALLOWED_GAP)) return { ok: false, reason: 'Clips into the fittings' };
  for (const o of others) {
    const od = FURNITURE[o.id];
    if (od.mount !== 'floor') continue;
    const ob = footprint(od, o.at!);
    if (!overlap(box, ob, ALLOWED_GAP)) continue;
    // A chair pushed in under the edge of a table is how they stand, not a clash.
    if (def.tuck === 'chair' && od.tuck === 'table' && tucked(box, ob)) continue;
    if (def.tuck === 'table' && od.tuck === 'chair' && tucked(ob, box)) continue;
    return { ok: false, reason: `Overlaps the ${od.name.toLowerCase()}` };
  }
  return { ok: true, room };
}

/** A sensible first spot for a new piece in a room: against the back wall, first free gap from the left. */
export function suggestSpot(prop: PropertySave, def: FurnitureDef, room: RoomId, ignoreUid?: string): PlacedAt | null {
  const r = ROOMS[room];
  const rots = def.mount === 'wall' ? [0] : [0, 1];
  for (const rot of rots) {
    let [hx, hz] = def.size;
    if (rot % 2 === 1 && def.mount !== 'wall') [hx, hz] = [hz, hx];
    const zs = def.mount === 'wall' ? [wallZ(def)] : [BACK_Z + hz, BACK_Z + hz + 0.4, LANE_Z - hz, FRONT_FLOOR_Z + hz + 0.4, FRONT_FLOOR_Z + hz + 1.6];
    for (const z of zs) {
      for (let x = r.x0 + SIDE_MARGIN + hx + 0.02; x <= r.x1 - SIDE_MARGIN - hx; x += 0.1) {
        const at = { room, x: Math.round(x * 10) / 10, z: Math.round(z * 100) / 100, rot };
        if (checkPlacement(prop, def, at, ignoreUid).ok) return at;
      }
    }
  }
  return null;
}

/** Where to sit down and save: in front of the first sofa or armchair, or a floor cushion. */
export function seatStation(prop: PropertySave): StationDef {
  for (const room of ['living', 'bedroom', 'kitchen'] as RoomId[]) {
    const seat = prop.furniture.find((f) => f.at?.room === room && FURNITURE[f.id]?.seat);
    if (seat) return { id: 'sofa', x: seat.at!.x, z: seat.at!.z >= FRONT_FLOOR_Z ? seat.at!.z + FURNITURE[seat.id].size[1] + 0.4 : 0.75, label: `${FURNITURE[seat.id].name}: catch up and save` };
  }
  return { id: 'sofa', x: -10.6, z: 0.8, label: 'Floor cushion: catch up and save (buy a sofa!)' };
}

/** Props for the garage's bike bays. */
export function garageBikes(prop: PropertySave): PropDef[] {
  const inside = prop.bikes.filter((b) => !(prop.bikeOut && prop.bikeOut.uid === b.uid));
  return inside.slice(0, GARAGE_SLOTS.length).map((b, i) => ({
    kind: 'vehicle', item: b.id, colour: b.colour, x: GARAGE_SLOTS[i].x, z: GARAGE_SLOTS[i].z, rot: 1, size: [BIKE_SIZE[0], Math.max(0.28, BIKES[b.id].wheel * 0.8)] as [number, number],
  }));
}

/** The whole house from the save. */
/**
 * The stash is a safe that grows with it (the approved expansion's safes): small at the start (60 slots), then
 * medium, then large, and the large one bigger again at the most it holds.
 */
export function stashSafe(cap: number): { id: string; scale: number; size: [number, number] } {
  const tier = Math.max(0, Math.round((Math.min(150, cap) - 60) / 30));
  const id = ['safeSmall', 'safeMedium', 'safeLarge', 'safeLarge'][Math.min(3, tier)];
  const scale = tier >= 3 ? 1.12 : 1;
  const half: Record<string, [number, number]> = { safeSmall: [0.28, 0.26], safeMedium: [0.43, 0.4], safeLarge: [0.68, 0.63] };
  const [hx, hz] = half[id];
  return { id, scale, size: [hx * scale, hz * scale] };
}

/** The prep table for dealing (business/dealing.ts): out on the garage floor, the second one beside it. */
export const PREP = { x: 17.0, z: 2.7, x2: 19.4, size: [0.8, 0.42] as [number, number] };

export function buildHomeLevel(base: LevelDef, prop: PropertySave, gym?: GymSave, stashCap = 60, prep: { open: boolean; table: number } = { open: false, table: 0 }): LevelDef {
  // The stash's chest is drawn as its safe, standing against the garage's back wall at the safe's own size.
  const safe = stashSafe(stashCap);
  // The bedroom desk carries the biscuit tin in the style you chose.
  const fixtures = HOME_FIXTURES.map((p) => (p.kind === 'chest' ? { ...p, item: safe.id, scale: safe.scale, size: safe.size, z: -2.02 + safe.size[1] } : p.kind === 'desk' ? { ...p, item: prop.tin } : p));
  const props: PropDef[] = [...fixtures, ...garageBikes(prop), ...(gym ? gymProps(gym) : [])];
  // Dealing: once it's open, the garage floor has a spot for the prep table (and the table, once bought).
  if (prep.table >= 1) props.push({ kind: 'table', x: PREP.x, z: PREP.z, size: PREP.size, colour: '#6a6e74' });
  if (prep.table >= 3) props.push({ kind: 'table', x: PREP.x2, z: PREP.z, size: PREP.size, colour: '#6a6e74' });
  const prepStation: StationDef[] = prep.open ? [{ id: 'prep', x: PREP.x, z: PREP.z + PREP.size[1] + 0.55, label: prep.table ? 'Prep table: bag up, take deals' : 'Garage floor: set up a prep table' }] : [];
  for (const f of prop.furniture) {
    const def = FURNITURE[f.id];
    if (!def || !f.at) continue;
    props.push({
      kind: 'furniture', item: f.id, colour: f.colour, x: f.at.x, z: f.at.z, rot: f.at.rot, size: def.size,
      solid: def.mount === 'floor', wallY: def.mount === 'wall' ? def.wallY : undefined,
    });
  }
  const facades = base.facades.map((fac) => {
    const room = ROOM_IDS.find((r) => ROOMS[r].name === fac.label);
    if (!room) return fac;
    const fin = prop.finishes[room];
    return { ...fac, floor: fin.floor, wall: fin.wall, windowX: ROOMS[room].window };
  });
  const built = deepRoom({
    ...base,
    bounds: { ...HOME_BOUNDS },
    facades,
    walls: HOME_WALLS.map((w) => ({ ...w })),
    props,
    stations: [...FIXED_STATIONS.map((st) => (st.id === 'storage' ? { ...st, z: Math.max(st.z, -2.02 + safe.size[1] * 2 + 0.3) } : st)), ...HOUSE_SPOTS.map(({ id, x, z, label }) => ({ id, x, z, label })), ...furnitureStations(prop), seatStation(prop), ...gymStations(gym), ...prepStation],
    containers: HOME_CONTAINERS.map((c) => ({ ...c })),
  });
  // Each room dressed round its edges with the furniture pack. Anything you've bought or placed comes first: a
  // piece of dressing in its way just isn't put out.
  return { ...built, props: [...built.props, ...addDecor(built, HOME_DECOR, FRONT_FLOOR_END + 0.35)] };
}

/** The garage's dressing (racks, cupboard, boxes): fixed, as the garage isn't furnished from the computer. */
const HOME_DECOR: PropDef[] = roomDecor('garage', 12.1, 22);

/**
 * What furnishes the house's rooms beyond the starter pieces: put out once, as furniture you own, so it can be
 * moved, turned or sold from the computer like anything you buy. A spot that's taken (by something you'd already
 * placed) is skipped.
 */
/*
 * Laid out the way people furnish rooms (big pieces first, then what goes with them; tall things against walls;
 * the walkway along the front of the house and each doorway kept clear; seats facing what they're for):
 * - bathroom: bath, loo and basin along the back; a shelf by the door, the clothes airer out on the floor;
 * - bedroom: the bed under the window, headboard to the wall, a bedside table each side and a bench at its foot;
 *   wardrobe and desk along the back; the tallboy against one side wall and the dressing table with its stool
 *   against the other;
 * - living room: the sofa against the side wall facing the telly across the room, the coffee table between
 *   (about 40 cm from the seat); the coat stand and the phone table either side of the front door, the computer
 *   desk on the back wall; out front a reading corner (armchair, side table, the shelves) and the sideboard;
 * - kitchen: cooker, worktop and fridge along the back; the pantry and open shelves on the side walls, and the
 *   round table with a chair each side in the middle of the floor.
 * Rot 1 faces -x and rot 3 faces +x (pieces are built facing the front, +z).
 */
const HOUSE_DRESSING: { id: string; colour: string; at: PlacedAt; was?: PlacedAt }[] = [
  { id: 'bath_shelf', colour: '#e8e4dc', at: { room: 'bathroom', x: -20.75, z: 1.95, rot: 0 } },
  { id: 'airer', colour: '#c8c8c8', at: { room: 'bathroom', x: -24.6, z: 3.6, rot: 0 }, was: { room: 'bathroom', x: -25.1, z: 4.6, rot: 0 } },
  { id: 'bedside', colour: '#8a5a32', at: { room: 'bedroom', x: -19.5, z: -2.1, rot: 0 } },
  { id: 'storage_bench', colour: '#3a4a6a', at: { room: 'bedroom', x: -18.4, z: -0.05, rot: 0 }, was: { room: 'bedroom', x: -16.6, z: 4.9, rot: 0 } },
  { id: 'tallboy', colour: '#8a5a32', at: { room: 'bedroom', x: -19.58, z: 2.4, rot: 3 }, was: { room: 'bedroom', x: -19.35, z: 2.0, rot: 0 } },
  { id: 'dressing_table', colour: '#e8e4dc', at: { room: 'bedroom', x: -13.52, z: 2.6, rot: 1 }, was: { room: 'bedroom', x: -14.1, z: 2.1, rot: 0 } },
  { id: 'dressing_stool', colour: '#3a4a6a', at: { room: 'bedroom', x: -14.25, z: 2.6, rot: 3 }, was: { room: 'bedroom', x: -14.1, z: 2.95, rot: 0 } },
  { id: 'coat_stand', colour: '#4a2e1a', at: { room: 'living', x: -9.15, z: -1.95, rot: 0 }, was: { room: 'living', x: -4.75, z: 4.9, rot: 0 } },
  { id: 'club_chair', colour: '#7a2a2a', at: { room: 'living', x: -12.45, z: 2.1, rot: 3 }, was: { room: 'living', x: -11.9, z: 4.4, rot: 0 } },
  { id: 'side_table', colour: '#8a5a32', at: { room: 'living', x: -11.74, z: 2.1, rot: 0 }, was: { room: 'living', x: -10.85, z: 4.95, rot: 0 } },
  { id: 'cube_shelves', colour: '#c8a070', at: { room: 'living', x: -4.34, z: 4.45, rot: 1 }, was: { room: 'living', x: -11.95, z: 1.95, rot: 0 } },
  { id: 'sideboard', colour: '#4a2e1a', at: { room: 'living', x: -4.44, z: 2.5, rot: 1 }, was: { room: 'living', x: -5.2, z: 1.95, rot: 0 } },
  { id: 'pantry', colour: '#e8e4dc', at: { room: 'kitchen', x: -3.52, z: 2.3, rot: 3 }, was: { room: 'kitchen', x: -3.15, z: 1.95, rot: 0 } },
  { id: 'open_shelves', colour: '#c8a070', at: { room: 'kitchen', x: 1.67, z: 2.4, rot: 1 }, was: { room: 'kitchen', x: 0.95, z: 1.9, rot: 0 } },
  { id: 'round_table', colour: '#c8a070', at: { room: 'kitchen', x: -0.9, z: 3.8, rot: 0 }, was: { room: 'kitchen', x: -0.9, z: 3.9, rot: 0 } },
  { id: 'windsor_chair', colour: '#8a5a32', at: { room: 'kitchen', x: -1.75, z: 3.8, rot: 3 }, was: { room: 'kitchen', x: -1.75, z: 3.9, rot: 3 } },
  { id: 'windsor_chair', colour: '#8a5a32', at: { room: 'kitchen', x: -0.05, z: 3.8, rot: 1 }, was: { room: 'kitchen', x: -0.05, z: 3.9, rot: 1 } },
];

/** The pieces that came with the house, where they used to stand (for relayHouse) and where they stand now. */
const STARTER_MOVES: { uid: string; id: string; was: PlacedAt; at: PlacedAt }[] = [
  { uid: 'f1', id: 'bed_double', was: { room: 'bedroom', x: -18.8, z: -1.3, rot: 0 }, at: { room: 'bedroom', x: -18.4, z: -1.3, rot: 0 } },
  { uid: 'f2', id: 'sofa_3', was: { room: 'living', x: -11.3, z: -1.85, rot: 0 }, at: { room: 'living', x: -12.38, z: -1.2, rot: 3 } },
  { uid: 'f3', id: 'coffee_table', was: { room: 'living', x: -11.3, z: -0.8, rot: 0 }, at: { room: 'living', x: -10.95, z: -1.2, rot: 1 } },
  { uid: 'f4', id: 'tv_43', was: { room: 'living', x: -9.4, z: -2.1, rot: 0 }, at: { room: 'living', x: -9.7, z: -1.2, rot: 1 } },
];

const sameSpot = (a: PlacedAt | null, b: PlacedAt) => !!a && a.room === b.room && Math.abs(a.x - b.x) < 0.01 && Math.abs(a.z - b.z) < 0.01 && a.rot === b.rot;

/**
 * An old save's free pieces, laid out again once: what came with the house (and still stands where it was put
 * out) moves to the new layout, and is marked free so it sells for nothing. Anything you've moved stays put. All
 * the moving pieces come up first, then go down in order, so a new spot taken by another piece's old one is fine.
 */
export function relayHouse(prop: PropertySave): void {
  if ((prop.laid ?? 1) >= 2) return;
  const moves: { piece: PropertySave['furniture'][number]; at: PlacedAt }[] = [];
  for (const m of STARTER_MOVES) {
    const f = prop.furniture.find((x) => x.uid === m.uid && x.id === m.id);
    if (!f) continue;
    f.free = true;
    if (sameSpot(f.at, m.was)) moves.push({ piece: f, at: m.at });
  }
  const used = new Set<string>();
  for (const d of HOUSE_DRESSING) {
    const f = prop.furniture.find((x) => x.id === d.id && !used.has(x.uid) && (sameSpot(x.at, d.was ?? d.at) || sameSpot(x.at, d.at)));
    if (!f) continue;
    used.add(f.uid);
    f.free = true;
    if (d.was && sameSpot(f.at, d.was)) moves.push({ piece: f, at: d.at });
  }
  const old = moves.map((m) => m.piece.at);
  for (const m of moves) m.piece.at = null;
  moves.forEach((m, i) => {
    const def = FURNITURE[m.piece.id];
    m.piece.at = checkPlacement(prop, def, m.at).ok ? { ...m.at } : checkPlacement(prop, def, old[i]!).ok ? old[i] : null;
  });
  // The second bedside table, if there's room for it.
  if (prop.dressed) {
    const d = HOUSE_DRESSING.find((x) => x.id === 'bedside')!;
    if (checkPlacement(prop, FURNITURE.bedside, d.at).ok) prop.furniture.push({ uid: `f${prop.seq++}`, id: d.id, colour: d.colour, at: { ...d.at }, free: true });
  }
  prop.laid = 2;
}

/**
 * Every house has its own CaliLabs radio from the start (new games and old saves alike, once): on the floor in the
 * living room, against the back wall between the sofa and the telly, or the first of a few spots that's clear. It moves, stores and recolours like any
 * piece, but it's part of the house (`keep`), so it can't be sold. Nowhere clear: it waits in its box to be placed.
 */
const RADIO_SPOTS: PlacedAt[] = [
  { room: 'living', x: -11.0, z: -2.05, rot: 0 },
  { room: 'living', x: -11.75, z: 3, rot: 3 },
  { room: 'kitchen', x: 1.5, z: -2.05, rot: 0 },
  { room: 'bedroom', x: -16.4, z: -2.05, rot: 0 },
];
export function giveRadio(prop: PropertySave): void {
  if (prop.radio) return;
  prop.radio = true;
  if (prop.furniture.some((f) => f.id === 'radio' && f.keep)) return;
  const def = FURNITURE.radio;
  const at = RADIO_SPOTS.find((s) => checkPlacement(prop, def, s).ok) ?? null;
  prop.furniture.push({ uid: `f${prop.seq++}`, id: 'radio', colour: def.colours[0], at: at && { ...at }, free: true, keep: true });
}

/** Put the house's dressing out, once per save (new games and old saves alike). */
export function dressHouse(prop: PropertySave): void {
  if (prop.dressed) return;
  for (const d of HOUSE_DRESSING) {
    const def = FURNITURE[d.id];
    if (!def || !checkPlacement(prop, def, d.at).ok) continue;
    prop.furniture.push({ uid: `f${prop.seq++}`, id: d.id, colour: d.colour, at: { ...d.at }, free: true });
  }
  prop.dressed = true;
  prop.laid = 2;
}
