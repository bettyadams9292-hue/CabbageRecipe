import * as THREE from 'three';

/**
 * A see-through, double-sided material is drawn by three.js twice for each object that uses it: back faces, then
 * front faces. It does that by switching the material's side and marking it changed before each pass, so every
 * such object costs two full program look-ups a frame (about 75 µs each on a desktop, on the main thread), and the
 * look-up runs again next frame. Hair, eyes and shop glass are all like that: in the pub it was about a millisecond
 * a frame for nothing.
 *
 * Drawn instead as two objects: the mesh itself with a back-faced copy of its material, and a child with the same
 * geometry and a front-faced copy. Both sit at the same place, so three sorts them next to each other, back first
 * (it was made first), exactly the order its own two passes used, and neither material ever changes.
 */

interface Pair {
  src: THREE.Material;
  back: THREE.Material;
  front: THREE.Material;
  /** The source's version and colour, opacity and so on when the copies were last brought up to date. */
  version: number;
  seen: unknown[];
}
const pairs = new WeakMap<THREE.Material, Pair>();

type Tinted = THREE.Material & { color?: THREE.Color; emissive?: THREE.Color; emissiveIntensity?: number; map?: THREE.Texture | null };
/** What code changes on a material as it goes, without marking it changed. */
const look = (m: Tinted): unknown[] => [m.opacity, m.visible, m.color?.getHex(), m.emissive?.getHex(), m.emissiveIntensity, m.map];

/**
 * Keep the copies in step with the material they came from: anything that still holds it (a texture arriving
 * late, a colour or opacity changed as it goes) changes both. Checked before each draw: a few comparisons.
 */
function keepUp(p: Pair): void {
  const src = p.src as Tinted;
  if (src.version !== p.version) {
    p.version = src.version;
    for (const c of [p.back, p.front]) {
      const side = c.side;
      const shadow = c.shadowSide;
      c.copy(src);
      c.side = side;
      c.shadowSide = shadow;
      c.onBeforeCompile = src.onBeforeCompile;
      c.customProgramCacheKey = src.customProgramCacheKey;
      c.needsUpdate = true;
    }
    p.seen = look(src);
    return;
  }
  const now = look(src);
  if (now.every((v, i) => v === p.seen[i])) return;
  p.seen = now;
  for (const c of [p.back, p.front] as Tinted[]) {
    c.opacity = src.opacity;
    c.visible = src.visible;
    if (src.color) c.color!.copy(src.color);
    if (src.emissive) c.emissive!.copy(src.emissive);
    if (src.emissiveIntensity !== undefined) c.emissiveIntensity = src.emissiveIntensity;
    if (src.map !== undefined) c.map = src.map;
  }
}

/** Drawn in two passes by three.js (see above). */
export function drawnTwice(m: THREE.Material): boolean {
  return m.transparent && m.side === THREE.DoubleSide && !m.forceSinglePass;
}

/** A copy of `m` with its own side, keeping any shader changes (`clone` leaves those behind). */
export function sided<T extends THREE.Material>(m: T, side: THREE.Side): T {
  const c = m.clone() as T;
  c.onBeforeCompile = m.onBeforeCompile;
  c.customProgramCacheKey = m.customProgramCacheKey;
  c.side = side;
  // Its shadow is still cast from both sides, as the double-sided material's was.
  if (side === THREE.BackSide) c.shadowSide = m.shadowSide ?? THREE.DoubleSide;
  return c;
}

/** The back- and front-faced copies of `m`, made once and shared by everything that used `m`. */
function sidesOf(m: THREE.Material): Pair {
  let p = pairs.get(m);
  if (!p) pairs.set(m, (p = { src: m, back: sided(m, THREE.BackSide), front: sided(m, THREE.FrontSide), version: m.version, seen: look(m as Tinted) }));
  return p;
}

/**
 * Draw a mesh whose material three would draw twice as two meshes instead (see above). Not for skinned meshes,
 * whose copies are made where they're built (HumanBuilder). Nothing changes for any other mesh.
 */
export function backThenFront(mesh: THREE.Mesh): void {
  const m = mesh.material;
  if (Array.isArray(m) || !drawnTwice(m) || (mesh as THREE.SkinnedMesh).isSkinnedMesh) return;
  const p = sidesOf(m);
  const { back, front } = p;
  mesh.material = back;
  // The back copy draws first: bring both up to date then.
  const before = mesh.onBeforeRender;
  mesh.onBeforeRender = function (...args) {
    keepUp(p);
    before.apply(this, args);
  };
  const f = new THREE.Mesh(mesh.geometry, front);
  f.name = mesh.name;
  f.renderOrder = mesh.renderOrder;
  f.receiveShadow = mesh.receiveShadow;
  // The back copy casts the shadow for both (from both sides, as before).
  f.castShadow = false;
  f.frustumCulled = mesh.frustumCulled;
  f.userData.shared = mesh.userData.shared;
  f.userData.frontOf = mesh;
  mesh.add(f);
}

/** Every mesh under `root` (see backThenFront). */
export function backThenFrontAll(root: THREE.Object3D): void {
  const found: THREE.Mesh[] = [];
  root.traverse((o: THREE.Object3D) => {
    const mesh = o as THREE.Mesh;
    if (mesh.isMesh && !mesh.userData.frontOf) found.push(mesh);
  });
  for (const mesh of found) backThenFront(mesh);
}
