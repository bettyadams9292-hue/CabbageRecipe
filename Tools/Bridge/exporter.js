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

async function glb(object) {
  const exporter = new GLTFExporter();
  return exporter.parseAsync(object, { binary: true, onlyVisible: true, maxTextureSize: 2048, includeCustomExtensions: false });
}

function areaId() {
  return new URLSearchParams(location.search).get('id') ?? 'home';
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

window.__bridge = { exportArea, exportPeople, exportAll, exportKit, save, ready };
console.log('[bridge] exporter ready');
