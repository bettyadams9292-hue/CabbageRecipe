// Runs inside the web game's page (injected by vite.bridge.config.mjs). Exports what the game itself has built, so the
// Unity port keeps Hard Graft's exact look: the streets and rooms (LevelView), the people (CharacterRig on MakeHuman
// bodies, with the game's own clothes), and each area's definition. Nothing here draws anything new.
//
// Use, on a page opened as /?shot=area&id=<area id>:
//   await __bridge.exportArea()      // Areas/<id>/<id>.glb + level.json
//   await __bridge.exportPeople()    // People/<id>/<name>_<n>.glb + .json for everyone in the area
import * as THREE from 'three';
import { GLTFExporter } from 'three/examples/jsm/exporters/GLTFExporter.js';

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function save(path, data) {
  const body = typeof data === 'string' ? data : data instanceof ArrayBuffer ? new Uint8Array(data) : data;
  const res = await fetch('/__bridge/save?path=' + encodeURIComponent(path), { method: 'POST', body });
  if (!res.ok) throw new Error(`save ${path}: ${res.status} ${await res.text()}`);
  return res.json();
}

/** JSON without functions, Sets as arrays, cycles cut. */
function plain(value) {
  const seen = new WeakSet();
  return JSON.stringify(
    value,
    (_k, v) => {
      if (typeof v === 'function') return undefined;
      if (v instanceof Set) return [...v];
      if (v instanceof Map) return Object.fromEntries(v);
      if (v && typeof v === 'object') {
        if (v.isObject3D || v.isMaterial || v.isTexture || v.isBufferGeometry) return undefined;
        if (seen.has(v)) return undefined;
        seen.add(v);
      }
      return v;
    },
    1,
  );
}

async function ready() {
  for (let i = 0; i < 600 && !(window.__shot && window.__shot.ready); i++) await sleep(100);
  if (!window.__shot?.ready) throw new Error('the shot never finished loading');
  if (window.__shot.error) throw new Error(window.__shot.error);
  const game = window.__game;
  if (game.assets?.ready) await game.assets.ready;
  // Let background building (neighbours, posters, merges) finish: the scheduler works a little each frame.
  for (let i = 0; i < 20; i++) {
    game.advance?.(6);
    await sleep(100);
  }
  return game;
}

/** Textures still waiting for their picture (drawn on first use) can't be written: leave them off. */
function dropEmptyTextures(object) {
  object.traverse((o) => {
    if (!o.isMesh) return;
    for (const m of Array.isArray(o.material) ? o.material : [o.material]) {
      if (!m) continue;
      for (const k of ['map', 'emissiveMap', 'normalMap', 'roughnessMap', 'metalnessMap', 'aoMap', 'alphaMap', 'bumpMap']) {
        const t = m[k];
        const img = t?.image ?? t?.source?.data;
        if (t && (!img || (img.width ?? img.videoWidth ?? 0) === 0)) m[k] = null;
      }
    }
  });
}

async function glb(object) {
  dropEmptyTextures(object);
  const exporter = new GLTFExporter();
  return exporter.parseAsync(object, { binary: true, onlyVisible: true, maxTextureSize: 2048, includeCustomExtensions: false });
}

function areaId() {
  return new URLSearchParams(location.search).get('id') ?? 'home';
}

/** Put faded vehicles back solid (the side-on camera fades parked cars between it and the player). */
function unfade(group) {
  group.traverse((o) => {
    const fade = o.userData?.fade;
    if (!fade?.materials) return;
    fade.value = 1;
    for (const m of fade.materials) {
      m.opacity = 1;
      m.transparent = false;
      m.depthWrite = true;
      m.needsUpdate = true;
    }
  });
}

/**
 * Plain house frontages (semis, terraces, house fronts) are left as slots for the open world to fill with the
 * town's own houses (houses1.fbx); a frontage with a door you can go through (home, a property) stays the game's.
 */
const HOUSE_KINDS = new Set(['semi', 'terrace', 'house_front']);
function takeHouses(facades, doors) {
  // The frontage stays in the plan (so its neighbours aren't stretched over the gap, and its front garden, gate and
  // bins stay the game's); only its house models are left out when the street is baked (see build()).
  const slots = [];
  for (const f of facades) {
    if (!HOUSE_KINDS.has(f.kind) || f.x1 - f.x0 < 3) continue;
    if (doors.some((x) => x >= f.x0 - 0.5 && x <= f.x1 + 0.5)) continue;
    slots.push({ kind: f.kind, x0: f.x0, x1: f.x1 });
  }
  return { facades, slots };
}

/** Road the side-on camera looked across: the open world draws the whole carriageway itself, kerb to kerb. */
const ROAD_MODELS = new Set(['cars/road-tile', 'cars/lane-marking-decal']);

/**
 * High street chains from the game's own brands (city/brands.ts) for the shops across the road: the kind of names
 * any British high street repeats. The story's own businesses (gyms, the tattooist, the pawn hatch) stay where the
 * game put them.
 */
const CHAINS = ['LADSBROKE', 'POUNDTOWN', 'BOOZE BROTHERS', 'PUFF & CONNECT', 'ABRA KEBABRA', 'DONER DYNASTY', 'THE CODFATHER', 'CLUCKIN’ HELL', 'THE MUNCH BOX', 'NAILED IT', 'PEAKY BARBERS', 'CASH DEGENERATOR', 'DEBT365', 'PRIMEARK', 'CARPETWRONG', 'CURRUPTYS', 'WRONGMOVE', 'JD STREETS'];
const SHOPLIKE = new Set(['shop', 'showroom', 'casino', 'gym_front', 'club', 'precinct', 'mall', 'office']);

/**
 * The other side of a street, from the street's own makings: the same district (so the same paving, lamps, tints and
 * kit), the same kinds of building in the same widths, the same street furniture and parked cars, but none of its
 * doors, fights, pickups or people, and its named shops traded for high street chains. Built in the street's own
 * frame; the open world turns it round to face the street across the road.
 */
function farSideOf(level) {
  let k = 0;
  const seed = [...level.id].reduce((h, c) => (h * 31 + c.charCodeAt(0)) >>> 0, 7);
  const facades = level.facades.map((f) => {
    if (!f.label) return { ...f };
    if (f.kind === 'pub') return { ...f, label: 'WEATHERSPOONS' };
    if (SHOPLIKE.has(f.kind)) return { ...f, kind: 'shop', label: CHAINS[(seed + k++ * 7) % CHAINS.length], colour: undefined };
    return { ...f, label: undefined };
  });
  return {
    ...level,
    facades,
    props: level.props.filter((p) => !p.item),
    exits: level.exits.filter((e) => e.kind === 'edge'),
    entries: [],
    pickups: [],
    containers: [],
    breakables: [],
    encounters: [],
    stations: [],
    npcs: [],
  };
}

/**
 * One of the long street's districts (or a side street), as a whole street for the open world: this side as the
 * game draws it, and the far side (farSideOf), each without the half-road and the backdrop of buildings the side-on
 * camera needed (the open world has the town's own blocks behind). Junction gaps are opened as wide as the side
 * street that turns off there. Saves Areas/<id>/<id>.glb (this side), far.glb, street.json and level.json.
 *
 * `mouths`: [{ x, half }] gaps to open in this side's frontage, where side streets turn off.
 */
async function exportStreet({ mouths = [], farMouths = [], cutGroundBefore: cutGroundBefore0 = null, cutBuildingsBefore: cutBuildingsBefore0 = null } = {}) {
  const game = await ready();
  const id = areaId();
  const { LEVELS } = await import('/src/world/levels.ts');
  const street = await import('/src/city/street.ts');
  const { LevelView } = await import('/src/render/LevelView.ts');
  const level = LEVELS[id];
  const district = street.DISTRICTS[id];
  if (!level || !district || !street.kitStreet(level)) return exportArea();
  const progress = game.world?.progress ?? game.progress;
  // No backdrop: the town's own blocks stand behind (restored after, in case this page goes on to play).
  const skyline = district.skyline;
  district.skyline = 'none';
  const plan0 = street.planStreet(level);
  const lane = !!district.backLane;
  const kerb = plan0.kerbZ ?? (lane ? null : plan0.front);

  // This side: its junction exits become real gaps as wide as the street that turns off there.
  const cutWith = (facades, list) => {
    let out = facades;
    for (const m of list) {
      const a = m.x - m.half, b = m.x + m.half;
      out = out.flatMap((f) => (f.x1 <= a || f.x0 >= b ? [f] : [
        ...(f.x0 < a ? [{ ...f, x1: a }] : []),
        ...(f.x1 > b ? [{ ...f, x0: b, label: f.x0 < a ? undefined : f.label }] : []),
      ]));
    }
    return out;
  };
  const doors = level.exits.filter((e) => e.kind === 'door' && !e.junction).map((e) => e.x);
  const nearHouses = takeHouses(cutWith(level.facades, mouths), doors);
  const near = { ...level, facades: nearHouses.facades, exits: level.exits.filter((e) => !(e.kind === 'door' && e.junction)) };
  const far0 = farSideOf(level);
  const farHouses = takeHouses(cutWith(far0.facades, farMouths), []);
  const far = { ...far0, facades: farHouses.facades };

  const kitIndex = (await (await fetch('/models/polyfork/kit.json')).json()).models;
  const build = (lv, { keepGround, mirrored, slots }) => {
    // The far side runs the other way (x' = minX + maxX − x): its cuts are the near side's, mirrored.
    const flip = (x) => (x === null ? null : mirrored ? level.bounds.minX + level.bounds.maxX - x : x);
    const cutGroundBefore = flip(cutGroundBefore0), cutBuildingsBefore = flip(cutBuildingsBefore0);
    const v = new LevelView(lv, progress, true);
    const plan = v.street;
    if (plan) {
      plan.placements = plan.placements.filter((p) => !ROAD_MODELS.has(p.model)
        // A lane's far half walks on the near half's setts: one ground, not two laid on each other.
        && (keepGround || !/tile|curb-strip/.test(p.model))
        // Nothing past the kerb but what stands on the road (parked cars); setts past a lane's middle are the far side's.
        && (lane ? p.z <= plan.front + 0.5 || !/tile/.test(p.model) : true)
        // The house in a house slot is the town's own (houses1.fbx), placed in Unity.
        && !(kitIndex[p.model]?.building && slots.some((sl) => p.x >= sl.x0 - 0.2 && p.x <= sl.x1 + 0.2))
        // A side street: no ground across its main street's pavement, no buildings in front of its main street's.
        && (cutGroundBefore === null || (cutGroundBefore < level.bounds.minX ? p.x >= cutGroundBefore : p.x <= cutGroundBefore))
        && (cutBuildingsBefore === null || !kitIndex[p.model]?.building || (cutBuildingsBefore < level.bounds.minX + 1 ? p.x >= cutBuildingsBefore : p.x <= cutBuildingsBefore)));
      // Their signs and shopfront dressing go with them.
      if (cutBuildingsBefore !== null) {
        const keep = (x) => (cutBuildingsBefore < level.bounds.minX + 1 ? x >= cutBuildingsBefore : x <= cutBuildingsBefore);
        plan.signs = plan.signs.filter((g) => keep(g.x));
        plan.decals = plan.decals.filter((g) => keep(g.x));
        plan.approved = plan.approved.filter((g) => keep(g.x));
        plan.goods = plan.goods.filter((g) => keep(g.prop.x));
      }
      // Double yellows and the parking lane's edge line stay; nothing else lies on the carriageway.
      plan.surfaces = plan.surfaces.filter((s) => s.kind !== 'road');
    }
    v.finishBuild();
    // The renderer's own backdrop for the side-on camera (plain blocks and yards 18 m and more behind the frontage):
    // in the open world the town's blocks stand there.
    const behind = (plan?.back ?? lv.bounds.minZ - 0.55) - 15.5;
    const box = new THREE.Box3();
    for (const child of [...v.group.children]) {
      box.setFromObject(child);
      if (!box.isEmpty() && box.min.z < behind) child.removeFromParent();
    }
    unfade(v.group);
    v.group.updateMatrixWorld(true);
    return v;
  };
  const nv = build(near, { keepGround: true, mirrored: false, slots: nearHouses.slots });
  const fv = build(far, { keepGround: !lane, mirrored: true, slots: farHouses.slots });
  district.skyline = skyline;

  const nb = await glb(nv.group);
  await save(`Areas/${id}/${id}.glb`, nb);
  const fb = await glb(fv.group);
  await save(`Areas/${id}/far.glb`, fb);
  const box = new THREE.Box3().setFromObject(nv.group);
  const fbox = new THREE.Box3().setFromObject(fv.group);
  await save(`Areas/${id}/street.json`, JSON.stringify({
    id, lane, kerb, farMouths, houses: nearHouses.slots, farHouses: farHouses.slots, cutGroundBefore: cutGroundBefore0, cutBuildingsBefore: cutBuildingsBefore0, back: plan0.back, front: plan0.front, x0: plan0.x0, x1: plan0.x1, ground: plan0.ground,
    minX: level.bounds.minX, maxX: level.bounds.maxX, mouths,
    near: { min: box.min.toArray(), max: box.max.toArray() }, far: { min: fbox.min.toArray(), max: fbox.max.toArray() },
  }, null, 1));
  await save(`Areas/${id}/level.json`, plain({ id, def: level, bounds: { min: box.min, max: box.max } }));
  nv.dispose?.();
  fv.dispose?.();
  return { id, near: nb.byteLength, far: fb.byteLength, lane, kerb };
}

/** The area as the game drew it, plus its definition (exits, encounters, NPC stations, props). */
async function exportArea() {
  const game = await ready();
  const id = areaId();
  const r = game.renderer;
  const level = r.levelView;
  if (!level) throw new Error('no level drawn');
  // The side-on camera fades parked cars between it and the player (street/carModel.ts fadeCar): put them back solid.
  level.group.traverse((o) => {
    const fade = o.userData?.fade;
    if (!fade?.materials) return;
    fade.value = 1;
    for (const m of fade.materials) {
      m.opacity = 1;
      m.transparent = false;
      m.depthWrite = true;
      m.needsUpdate = true;
    }
  });
  level.group.updateMatrixWorld(true);
  const box = new THREE.Box3().setFromObject(level.group);
  let meshes = 0;
  level.group.traverse((o) => o.isMesh && meshes++);
  const bytes = await glb(level.group);
  await save(`Areas/${id}/${id}.glb`, bytes);
  const { LEVELS } = await import('/src/world/levels.ts');
  await save(`Areas/${id}/level.json`, plain({ id, def: LEVELS[id] ?? null, bounds: { min: box.min, max: box.max } }));
  return { id, meshes, bytes: bytes.byteLength, bounds: [box.min.toArray(), box.max.toArray()] };
}

/** Everyone standing in the area, dressed as the game dresses them, with the numbers the animator needs. */
async function exportPeople() {
  const game = await ready();
  const id = areaId();
  const views = game.renderer.views;
  const out = [];
  let n = 0;
  for (const [, view] of views) {
    const f = view.fighter;
    const rig = view.rig;
    if (!rig) continue;
    const name = (f.name || 'person').replace(/[^a-z0-9]+/gi, '_').toLowerCase();
    // At rest: the animator's joints back to zero, and the skeleton synced to them.
    for (const j of Object.values(rig.joints)) j.rotation.set(0, 0, 0);
    rig.joints.hips.position.copy(rig.hipsRest);
    rig.pitch.rotation.set(0, 0, 0);
    rig.pitch.position.set(0, 0, 0);
    rig.sync?.();
    const holder = new THREE.Group();
    holder.name = name;
    const parent = rig.root.parent;
    const saved = { p: rig.root.position.clone(), q: rig.root.quaternion.clone(), s: rig.root.scale.clone() };
    holder.add(rig.root);
    rig.root.position.set(0, 0, 0);
    rig.root.quaternion.identity();
    let bytes;
    try {
      bytes = await glb(holder);
    } finally {
      rig.root.position.copy(saved.p);
      rig.root.quaternion.copy(saved.q);
      rig.root.scale.copy(saved.s);
      parent?.add(rig.root);
    }
    const file = `People/${id}/${name}_${n}`;
    await save(file + '.glb', bytes);
    await save(
      file + '.json',
      plain({
        name: f.name,
        tag: f.tag ?? null,
        team: f.team,
        background: !!f.background,
        appearance: f.appearance,
        metrics: rig.metrics,
        hipsRest: rig.hipsRest.toArray(),
        rootScale: saved.s.toArray(),
        joints: Object.keys(rig.joints),
        jointNodes: Object.fromEntries(Object.entries(rig.joints).map(([k, o]) => [k, o.name])),
      }),
    );
    out.push({ file, bytes: bytes.byteLength });
    n++;
  }
  return out;
}

/**
 * The low-poly kit the streets are built from (public/models/polyfork), every model at its own size, standing on
 * y = 0, centred, front to +z, as the game's kitPiece() makes it. One glb, a node per model named by its id
 * ('nyc/bldg-shop-row'); Unity places them where the town needs buildings the strips don't bring.
 */
async function exportKit() {
  const kit = await import('/src/render/kit/PolyKit.ts');
  if (!(await kit.loadPolyKit())) throw new Error('kit did not load');
  const index = (await (await fetch('/models/polyfork/kit.json')).json()).models;
  const root = new THREE.Group();
  root.name = 'polykit';
  const sizes = {};
  for (const [id, info] of Object.entries(index)) {
    const w = info.max[0] - info.min[0], h = info.max[1] - info.min[1], d = info.max[2] - info.min[2];
    const piece = kit.kitPiece(id, w, h, d);
    if (!piece) continue;
    piece.name = id;
    root.add(piece);
    sizes[id] = [w, h, d];
  }
  root.updateMatrixWorld(true);
  const bytes = await glb(root);
  await save('Kit/polykit.glb', bytes);
  await save('Kit/polykit.json', JSON.stringify({ sizes }, null, 1));
  return { models: Object.keys(sizes).length, bytes: bytes.byteLength };
}

/**
 * Export many areas one after another, each in its own frame (a fresh game, as a shot page would load it), then thrown
 * away. Runs in the background: progress is on window.__bridgeProgress. `people` also exports who's standing there.
 */
function exportAll(ids, { people = false } = {}) {
  const progress = { total: ids.length, done: [], failed: [], current: null, finished: false };
  window.__bridgeProgress = progress;
  (async () => {
    for (const id of ids) {
      progress.current = id;
      const frame = document.createElement('iframe');
      frame.style.cssText = 'position:fixed;left:0;top:0;width:1280px;height:720px;opacity:0.01;pointer-events:none;z-index:-1';
      frame.src = `/?shot=area&id=${encodeURIComponent(id)}`;
      document.body.appendChild(frame);
      try {
        for (let i = 0; i < 300 && !frame.contentWindow?.__bridge; i++) await sleep(100);
        const b = frame.contentWindow.__bridge;
        if (!b) throw new Error('bridge never loaded');
        const area = await b.exportArea();
        if (people) await b.exportPeople();
        progress.done.push({ id, bytes: area.bytes, meshes: area.meshes });
      } catch (e) {
        progress.failed.push({ id, error: String(e?.message ?? e) });
      }
      frame.remove();
      await sleep(300);
    }
    progress.current = null;
    progress.finished = true;
  })();
  return progress;
}

/**
 * Every street in jobs.json (written by Tools/Export/exportBrack.mts: each street's junction gaps and side-street
 * cuts), each in a fresh frame as a shot page loads it. Progress on window.__bridgeProgress.
 */
function exportStreets(jobs) {
  const progress = { total: jobs.length, done: [], failed: [], current: null, finished: false };
  window.__bridgeProgress = progress;
  (async () => {
    for (const job of jobs) {
      progress.current = job.id;
      const frame = document.createElement('iframe');
      frame.style.cssText = 'position:fixed;left:0;top:0;width:1280px;height:720px;opacity:0.01;pointer-events:none;z-index:-1';
      frame.src = `/?shot=area&id=${encodeURIComponent(job.id)}`;
      document.body.appendChild(frame);
      try {
        for (let i = 0; i < 300 && !frame.contentWindow?.__bridge; i++) await sleep(100);
        const b = frame.contentWindow.__bridge;
        if (!b) throw new Error('bridge never loaded');
        progress.done.push(await b.exportStreet(job));
      } catch (e) {
        progress.failed.push({ id: job.id, error: String(e?.message ?? e) });
      }
      frame.remove();
      await sleep(300);
    }
    progress.current = null;
    progress.finished = true;
  })();
  return progress;
}

window.__bridge = { exportArea, exportStreet, exportStreets, exportPeople, exportAll, exportKit, save, ready };
console.log('[bridge] exporter ready');
