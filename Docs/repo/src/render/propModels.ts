import type { CarMods } from '../property/carMods';
import * as THREE from 'three';
import { BIKES, CARS, FURNITURE, type CarDef, type FurnitureDef } from '../property/catalogue';
import { signTexture } from './levelTextures';
import { EQUIPMENT } from '../business/catalogue';
import { GYM_KIT } from '../training/gym';
import { gymKitPiece } from './props/GymLibrary';
import { hydroPiece, hydroReady, type HydroModelId } from './props/HydroLibrary';
import { securityPiece, type SecurityModelId } from './props/SecurityLibrary';
import { homeFurnitureModel } from './props/homeFurniture';
import { packFurnitureModel } from './props/packFurniture';
import { approvedAt } from './props/approvedFit';
import { carPiece } from './props/VehicleLibrary';
import { parkedBike } from './props/bikes';

/**
 * Furniture, cars and off-road bikes, built from primitives so they share
 * materials and stay cheap. Used by the levels, the shop previews and the
 * rider on a bike. Each model faces the camera (+z) at rotation 0, stands on
 * y = 0 and is centred on x/z; cars and bikes point their nose along +x.
 */

const mats = new Map<string, THREE.MeshStandardMaterial>();
export function mat(colour: string | number, rough = 0.8, metal = 0, extra: Partial<THREE.MeshStandardMaterialParameters> = {}): THREE.MeshStandardMaterial {
  const key = `${colour}|${rough}|${metal}|${JSON.stringify(extra)}`;
  let m = mats.get(key);
  if (!m) {
    m = new THREE.MeshStandardMaterial({ color: colour, roughness: rough, metalness: metal, ...extra });
    mats.set(key, m);
  }
  return m;
}

const boxGeo = new THREE.BoxGeometry(1, 1, 1);
const cylGeo = new Map<string, THREE.CylinderGeometry>();
function cylinder(r0: number, r1: number, h: number, seg: number): THREE.CylinderGeometry {
  const k = `${r0}|${r1}|${h}|${seg}`;
  let g = cylGeo.get(k);
  if (!g) {
    g = new THREE.CylinderGeometry(r0, r1, h, seg);
    cylGeo.set(k, g);
  }
  return g;
}


function B(g: THREE.Object3D, w: number, h: number, d: number, x: number, y: number, z: number, m: THREE.Material, cast = true): THREE.Mesh {
  const mesh = new THREE.Mesh(boxGeo, m);
  mesh.scale.set(w, h, d);
  mesh.position.set(x, y, z);
  mesh.castShadow = cast;
  mesh.receiveShadow = true;
  mesh.userData.shared = true;
  g.add(mesh);
  return mesh;
}

function C(g: THREE.Object3D, r0: number, r1: number, h: number, x: number, y: number, z: number, m: THREE.Material, seg = 14, cast = true): THREE.Mesh {
  const geo = cylinder(r0, r1, h, seg);
  const mesh = new THREE.Mesh(geo, m);
  mesh.position.set(x, y, z);
  mesh.castShadow = cast;
  mesh.receiveShadow = true;
  mesh.userData.shared = true;
  g.add(mesh);
  return mesh;
}

const darker = (hex: string, k: number) => {
  const c = new THREE.Color(hex);
  c.multiplyScalar(k);
  return `#${c.getHexString()}`;
};

// ---- furniture -------------------------------------------------------------------------------

/** A furniture piece. Wall pieces hang at their own height with their back on z = -depth/2. */
export function buildFurnitureModel(id: string, colour?: string): THREE.Group {
  // The interior furniture pack where it has the piece; Kenney's kit when it's loaded and mapped; the built-in model otherwise.
  const pack = packFurnitureModel(id, colour);
  if (pack) return pack;
  const kit = homeFurnitureModel(id, colour);
  if (kit) return kit;
  const def = FURNITURE[id];
  const g = new THREE.Group();
  if (!def) {
    B(g, 0.6, 0.6, 0.6, 0, 0.3, 0, mat('#888'));
    return g;
  }
  const c = colour ?? def.colours[0];
  const W = def.size[0] * 2;
  const D = def.size[1] * 2;
  const y0 = def.mount === 'wall' ? (def.wallY ?? 1.6) : 0;
  furniture(g, def, c, W, D, y0);
  return g;
}

function furniture(g: THREE.Group, def: FurnitureDef, c: string, W: number, D: number, y0: number): void {
  const fabric = mat(c, 1);
  const wood = mat(c, 0.55);
  const dark = mat('#1a1a1c', 0.5);
  const legs = (w: number, d: number, h: number, m: THREE.Material, r = 0.025) => {
    for (const dx of [-w / 2, w / 2]) for (const dz of [-d / 2, d / 2]) C(g, r, r, h, dx, h / 2, dz, m, 6, false);
  };
  switch (def.id) {
    case 'sofa_3':
    case 'sofa_2': {
      B(g, W - 0.3, 0.22, D - 0.2, 0, 0.28, 0.05, fabric);
      B(g, W, 0.14, D, 0, 0.14, 0, mat(darker(c, 0.7), 1));
      B(g, W, 0.55, 0.24, 0, 0.56, -D / 2 + 0.12, fabric);
      for (const dx of [-W / 2 + 0.11, W / 2 - 0.11]) B(g, 0.22, 0.58, D, dx, 0.31, 0, fabric);
      const n = def.id === 'sofa_3' ? 3 : 2;
      for (let i = 0; i < n; i++) {
        const w = (W - 0.44) / n;
        B(g, w - 0.04, 0.1, D - 0.35, -W / 2 + 0.22 + w * (i + 0.5), 0.44, 0.08, mat(darker(c, 1.15), 1));
        B(g, w - 0.08, 0.36, 0.12, -W / 2 + 0.22 + w * (i + 0.5), 0.64, -D / 2 + 0.3, mat(darker(c, 1.1), 1));
      }
      B(g, 0.3, 0.28, 0.1, -W / 2 + 0.45, 0.62, -D / 2 + 0.42, mat('#c9a227', 1), false);
      legs(W - 0.1, D - 0.1, 0.07, mat('#2a1a10', 0.5), 0.03);
      break;
    }
    case 'armchair': {
      B(g, W - 0.24, 0.16, D - 0.15, 0, 0.36, 0.04, mat(darker(c, 1.1), 1));
      B(g, W, 0.24, D, 0, 0.2, 0, fabric);
      B(g, W, 0.85, 0.18, 0, 0.7, -D / 2 + 0.09, fabric);
      for (const dx of [-W / 2 + 0.08, W / 2 - 0.08]) B(g, 0.16, 0.5, D - 0.1, dx, 0.45, 0.03, fabric);
      legs(W - 0.1, D - 0.1, 0.08, mat('#2a1a10', 0.5), 0.025);
      break;
    }
    case 'coffee_table':
      B(g, W, 0.05, D, 0, 0.42, 0, wood);
      B(g, W - 0.1, 0.03, D - 0.08, 0, 0.12, 0, wood, false);
      legs(W - 0.08, D - 0.08, 0.42, wood, 0.03);
      B(g, 0.16, 0.03, 0.06, 0.2, 0.46, 0.05, dark, false);
      break;
    case 'tv_unit':
      B(g, W, 0.42, D, 0, 0.25, 0, wood);
      for (const dx of [-W / 4, W / 4]) B(g, W / 2 - 0.04, 0.34, 0.01, dx, 0.25, D / 2 + 0.005, mat(darker(c, 0.85), 0.5), false);
      B(g, 0.12, 0.02, 0.01, -0.06, 0.25, D / 2 + 0.012, mat('#c8c8c8', 0.3, 0.8), false);
      legs(W - 0.1, D - 0.06, 0.04, dark);
      break;
    case 'radio': {
      // A micro hi-fi on a low black ash stand: the unit in the middle (display, buttons, the volume knob, a CD
      // slot), a speaker either side with its grille and cone showing through, CaliLabs FM on the fascia.
      const body = mat(c, 0.45, 0.25);
      const ash = mat('#141416', 0.7);
      const grille = mat('#0b0b0d', 0.95);
      const trim = mat('#8a8e94', 0.35, 0.8);
      const sh = 0.34; // stand height
      B(g, W, 0.03, D, 0, sh, 0, ash);
      B(g, W - 0.04, 0.02, D - 0.04, 0, 0.06, 0, ash, false);
      for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) for (const dz of [-D / 2 + 0.03, D / 2 - 0.03]) B(g, 0.03, sh, 0.03, dx, sh / 2, dz, ash);
      const y = sh + 0.015;
      // The unit.
      const uw = 0.26, uh = 0.13, ud = 0.22;
      B(g, uw, uh, ud, 0, y + uh / 2, 0, body);
      B(g, uw - 0.02, 0.004, ud - 0.02, 0, y + uh + 0.002, 0, trim, false);
      const disp = typeof document === 'undefined' ? null : new THREE.CanvasTexture((() => {
        const cv = document.createElement('canvas');
        cv.width = 256; cv.height = 64;
        const x = cv.getContext('2d')!;
        x.fillStyle = '#060607'; x.fillRect(0, 0, 256, 64);
        x.fillStyle = '#ff2a32'; x.font = 'bold 30px monospace'; x.textAlign = 'center'; x.fillText('98.4 FM', 128, 30);
        x.fillStyle = '#c81620'; x.font = 'bold 15px sans-serif'; x.fillText('CALILABS FM', 128, 54);
        return cv;
      })());
      if (disp) disp.colorSpace = THREE.SRGBColorSpace;
      B(g, 0.17, 0.045, 0.004, 0, y + uh * 0.66, ud / 2 + 0.002, disp ? new THREE.MeshStandardMaterial({ map: disp, emissive: 0xffffff, emissiveMap: disp, emissiveIntensity: 0.7, roughness: 0.3 }) : mat('#200406', 0.3, 0, { emissive: 0xff2a32, emissiveIntensity: 0.4 }), false);
      B(g, 0.15, 0.006, 0.004, 0, y + uh * 0.38, ud / 2 + 0.002, mat('#050506', 0.4), false); // CD slot
      for (let i = 0; i < 5; i++) B(g, 0.014, 0.008, 0.006, -0.06 + i * 0.022, y + uh * 0.18, ud / 2 + 0.003, trim, false);
      const knob = C(g, 0.018, 0.02, 0.016, 0.1, y + uh * 0.25, ud / 2 + 0.008, trim, 16, false);
      knob.rotation.x = Math.PI / 2;
      // The speakers.
      const sw = (W - uw) / 2 - 0.03, shh = 0.22, sd = 0.2;
      for (const side of [-1, 1]) {
        const sx = side * (uw / 2 + 0.015 + sw / 2);
        B(g, sw, shh, sd, sx, y + shh / 2, 0, body);
        B(g, sw - 0.02, shh - 0.02, 0.004, sx, y + shh / 2, sd / 2 + 0.002, grille, false);
        for (const [cy, r] of [[0.07, 0.042], [0.165, 0.018]] as const) {
          const cone = C(g, r, r * 0.75, 0.006, sx, y + cy, sd / 2 + 0.006, mat('#1d1d21', 0.6), 18, false);
          cone.rotation.x = Math.PI / 2;
        }
      }
      break;
    }
    case 'tv_43': {
      B(g, W, 0.48, D, 0, 0.24, 0, mat('#2a2a2a', 0.6));
      B(g, 0.08, 0.2, 0.06, 0, 0.58, 0, dark);
      B(g, W * 1.05, 0.62, 0.05, 0, 0.98, 0, mat(c, 0.3, 0.5));
      B(g, W, 0.56, 0.01, 0, 0.98, 0.028, mat('#0a0e18', 0.1, 0, { emissive: 0x3a6aff, emissiveIntensity: 0.55 }), false);
      break;
    }
    case 'tv_65': {
      B(g, W, 0.86, 0.05, 0, y0, -D / 2 + 0.03, mat(c, 0.3, 0.5));
      B(g, W - 0.04, 0.8, 0.01, 0, y0, -D / 2 + 0.06, mat('#0a0e18', 0.1, 0, { emissive: 0x5a7aff, emissiveIntensity: 0.6 }), false);
      break;
    }
    case 'bookcase': {
      const H = 1.9;
      B(g, W, H, 0.03, 0, H / 2, -D / 2 + 0.015, wood);
      for (const dx of [-W / 2 + 0.02, W / 2 - 0.02]) B(g, 0.04, H, D, dx, H / 2, 0, wood);
      for (let i = 0; i < 6; i++) B(g, W - 0.04, 0.03, D, 0, 0.05 + i * 0.37, 0, wood, false);
      const bookCols = ['#7a1414', '#1f2a44', '#2a5a3a', '#c9a227', '#e8e4dc', '#4a2a5a'];
      for (let s = 0; s < 5; s++) {
        let x = -W / 2 + 0.06;
        let k = s * 3;
        while (x < W / 2 - 0.12) {
          const bw = 0.04 + ((k * 7) % 5) * 0.012;
          const bh = 0.22 + ((k * 13) % 4) * 0.025;
          B(g, bw, bh, D - 0.08, x + bw / 2, 0.07 + s * 0.37 + bh / 2, 0, mat(bookCols[k % bookCols.length], 0.9), false);
          x += bw + 0.008;
          k++;
        }
      }
      break;
    }
    case 'shelf_low':
      B(g, W, 0.8, D, 0, 0.4, 0, wood);
      for (let i = 0; i < 4; i++) {
        const x = -W / 2 + W / 8 + (i % 2 === 0 ? 0 : W / 4) + Math.floor(i / 2) * (W / 2);
        B(g, W / 4 - 0.06, 0.3, 0.02, x, i < 2 ? 0.22 : 0.58, D / 2 + 0.01, mat(['#c8a070', '#e8e4dc', '#2a2a2e', '#a85a3a'][i], 1), false);
      }
      break;
    case 'rug_round': {
      const r = new THREE.Mesh(new THREE.CircleGeometry(1, 40), mat(c, 1));
      r.rotation.x = -Math.PI / 2;
      r.scale.set(W / 2, D / 2, 1);
      r.position.y = 0.012;
      r.receiveShadow = true;
      g.add(r);
      const ring = new THREE.Mesh(new THREE.RingGeometry(0.72, 0.8, 40), mat(darker(c, 1.5), 1));
      ring.rotation.x = -Math.PI / 2;
      ring.scale.set(W / 2, D / 2, 1);
      ring.position.y = 0.014;
      g.add(ring);
      break;
    }
    case 'rug_long':
    case 'bath_mat': {
      B(g, W, 0.015, D, 0, 0.008, 0, mat(c, 1), false);
      if (def.id === 'rug_long') {
        B(g, W - 0.16, 0.017, D - 0.16, 0, 0.009, 0, mat(darker(c, 1.4), 1), false);
        B(g, W - 0.36, 0.019, D - 0.36, 0, 0.01, 0, mat(c, 1), false);
        B(g, W * 0.3, 0.021, D * 0.3, 0, 0.011, 0, mat('#c9a227', 1), false);
      }
      break;
    }
    case 'bed_double':
    case 'bed_single': {
      B(g, W, 0.3, D, 0, 0.2, 0.02, mat('#2a1a10', 0.6));
      B(g, W - 0.06, 0.2, D - 0.1, 0, 0.45, 0.04, mat('#f0eee8', 0.9));
      B(g, W - 0.02, 0.1, D * 0.62, 0, 0.56, D * 0.17, fabric);
      B(g, W, 1.05, 0.12, 0, 0.6, -D / 2 + 0.06, fabric);
      const pillows = def.id === 'bed_double' ? [-W / 4, W / 4] : [0];
      for (const dx of pillows) B(g, W / pillows.length - 0.12, 0.12, 0.32, dx, 0.6, -D / 2 + 0.3, mat('#ffffff', 1));
      break;
    }
    case 'wardrobe2': {
      const H = 1.95;
      B(g, W, H, D, 0, H / 2 + 0.05, 0, wood);
      B(g, 0.01, H - 0.12, 0.01, 0, H / 2 + 0.05, D / 2 + 0.006, mat(darker(c, 0.6), 0.6), false);
      for (const dx of [-0.08, 0.08]) B(g, 0.02, 0.22, 0.03, dx, 1.05, D / 2 + 0.02, mat('#c8c8c8', 0.3, 0.8), false);
      B(g, W + 0.04, 0.05, D + 0.04, 0, H + 0.075, 0, wood);
      break;
    }
    case 'bedside':
      B(g, W, 0.5, D, 0, 0.27, 0, wood);
      B(g, W - 0.06, 0.16, 0.01, 0, 0.4, D / 2 + 0.005, mat(darker(c, 0.85), 0.5), false);
      B(g, 0.08, 0.02, 0.02, 0, 0.4, D / 2 + 0.015, mat('#c8c8c8', 0.3, 0.8), false);
      C(g, 0.06, 0.08, 0.2, 0.06, 0.62, 0, mat('#e8e4dc', 0.5));
      C(g, 0.12, 0.08, 0.14, 0.06, 0.79, 0, mat('#fff4d8', 1, 0, { emissive: 0xffd8a0, emissiveIntensity: 0.6 }), 14, false);
      break;
    case 'drawers':
      B(g, W, 0.85, D, 0, 0.45, 0, wood);
      for (let i = 0; i < 4; i++) {
        B(g, W - 0.06, 0.18, 0.01, 0, 0.15 + i * 0.2, D / 2 + 0.005, mat(darker(c, 0.85), 0.5), false);
        B(g, 0.12, 0.02, 0.02, 0, 0.18 + i * 0.2, D / 2 + 0.015, mat('#c8c8c8', 0.3, 0.8), false);
      }
      break;
    case 'mirror_stand': {
      const f = B(g, W, 1.6, 0.04, 0, 0.85, 0, mat(c, 0.4, 0.5));
      f.rotation.x = -0.08;
      const m = B(g, W - 0.08, 1.5, 0.01, 0, 0.85, 0.025, mat('#a8b8c8', 0.05, 0.2, { emissive: 0x6a7a8a, emissiveIntensity: 0.45 }), false);
      m.rotation.x = -0.08;
      for (const dx of [-W / 2, W / 2]) B(g, 0.03, 0.03, D * 2, dx, 0.02, -0.05, mat(c, 0.4, 0.5));
      break;
    }
    case 'desk2':
      B(g, W, 0.04, D, 0, 0.74, 0, wood);
      for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) B(g, 0.04, 0.74, D, dx, 0.37, 0, wood);
      B(g, 0.34, 0.02, 0.24, -0.1, 0.77, 0, mat('#2a2a2e', 0.4, 0.4), false);
      B(g, 0.34, 0.22, 0.01, -0.1, 0.88, -0.11, mat('#0a0e18', 0.2, 0, { emissive: 0x2a4a8a, emissiveIntensity: 0.4 }), false);
      break;
    case 'dining_table':
      B(g, W, 0.05, D, 0, 0.75, 0, wood);
      legs(W - 0.1, D - 0.1, 0.75, wood, 0.035);
      C(g, 0.08, 0.06, 0.18, 0, 0.86, 0, mat('#e8e4dc', 0.3), 12);
      break;
    case 'dining_chair':
      B(g, W, 0.04, D, 0, 0.46, 0, wood);
      legs(W - 0.05, D - 0.05, 0.46, wood, 0.02);
      B(g, W, 0.45, 0.03, 0, 0.7, -D / 2 + 0.015, wood);
      break;
    case 'fridge2': {
      const m = mat(c, 0.25, 0.6);
      B(g, W, 1.8, D, 0, 0.9, 0, m);
      B(g, 0.01, 1.76, 0.01, 0, 0.9, D / 2 + 0.005, mat('#1a1a1a', 0.5), false);
      for (const dx of [-0.05, 0.05]) B(g, 0.025, 0.6, 0.04, dx, 1.1, D / 2 + 0.03, mat('#c8c8c8', 0.2, 0.9), false);
      B(g, 0.2, 0.28, 0.01, -W / 4, 1.2, D / 2 + 0.008, mat('#2a2a2e', 0.3), false);
      break;
    }
    case 'cupboard':
    case 'worktop': {
      B(g, W, 0.86, D - 0.04, 0, 0.45, -0.02, mat(c, 0.6));
      B(g, W + 0.02, 0.04, D, 0, 0.9, 0, mat('#3a3a3a', 0.35, 0.2));
      const n = def.id === 'worktop' ? 2 : 1;
      for (let i = 0; i < n; i++) B(g, 0.12, 0.02, 0.02, -W / 2 + (W / n) * (i + 0.5), 0.75, D / 2 - 0.01, mat('#c8c8c8', 0.3, 0.8), false);
      if (def.id === 'worktop') {
        B(g, 0.4, 0.04, 0.3, W / 4, 0.93, 0, mat('#c8c8c8', 0.2, 0.9), false);
        C(g, 0.015, 0.015, 0.3, W / 4, 1.05, -D / 2 + 0.08, mat('#c8c8c8', 0.2, 0.9), 8, false);
      }
      break;
    }
    case 'washer':
      B(g, W, 0.85, D, 0, 0.43, 0, mat(c, 0.4, 0.2));
      {
        const door = C(g, 0.18, 0.18, 0.04, 0, 0.4, D / 2 + 0.01, mat('#2a3a4a', 0.1, 0.6), 24, false);
        door.rotation.x = Math.PI / 2;
      }
      B(g, W - 0.06, 0.1, 0.01, 0, 0.78, D / 2 + 0.005, mat('#c8c8c8', 0.4), false);
      break;
    case 'island':
      B(g, W - 0.2, 0.86, D - 0.15, 0, 0.45, -0.07, mat(c, 0.6));
      B(g, W, 0.05, D, 0, 0.9, 0, mat('#e8e4dc', 0.25));
      for (const dx of [-W / 4, W / 4]) {
        C(g, 0.15, 0.15, 0.04, dx, 0.66, D / 2 + 0.05, mat('#2a2a2e', 0.5), 12);
        C(g, 0.02, 0.02, 0.64, dx, 0.32, D / 2 + 0.05, mat('#c8c8c8', 0.3, 0.8), 6, false);
      }
      break;
    case 'wall_cupboards':
      B(g, W, 0.6, D, 0, y0, 0, mat(c, 0.6));
      for (const dx of [-W / 4, W / 4]) {
        B(g, W / 2 - 0.04, 0.56, 0.01, dx, y0, D / 2 + 0.005, mat(darker(c, 0.9), 0.6), false);
        B(g, 0.02, 0.12, 0.02, dx + (dx < 0 ? W / 4 - 0.06 : -W / 4 + 0.06), y0 - 0.18, D / 2 + 0.015, mat('#c8c8c8', 0.3, 0.8), false);
      }
      break;
    case 'bath_cabinet':
      B(g, W, 0.55, D, 0, y0, 0, mat(c, 0.5));
      B(g, W - 0.06, 0.49, 0.01, 0, y0, D / 2 + 0.005, mat('#a8b8c8', 0.05, 0.2, { emissive: 0x6a7a8a, emissiveIntensity: 0.4 }), false);
      break;
    case 'bath_mirror': {
      const rim = C(g, W / 2, W / 2, 0.03, 0, y0, -D / 2 + 0.02, mat(c, 0.3, 0.8), 32, false);
      rim.rotation.x = Math.PI / 2;
      const glass = C(g, W / 2 - 0.03, W / 2 - 0.03, 0.03, 0, y0, -D / 2 + 0.03, mat('#a8b8c8', 0.05, 0.2, { emissive: 0x6a7a8a, emissiveIntensity: 0.45 }), 32, false);
      glass.rotation.x = Math.PI / 2;
      break;
    }
    case 'bath_tower':
      B(g, W, 1.6, D, 0, 0.8, 0, mat(c, 0.6));
      for (let i = 0; i < 3; i++) B(g, W - 0.08, 0.16, D - 0.04, 0, 0.35 + i * 0.4, 0.01, mat(['#e8e4dc', '#3a5a4a', '#e8e4dc'][i], 1), false);
      break;
    case 'towel_rail':
      for (let i = 0; i < 5; i++) C(g, 0.012, 0.012, W, 0, y0 - 0.3 + i * 0.15, -D / 2 + 0.04, mat(c, 0.2, 0.9), 6, false).rotation.z = Math.PI / 2;
      for (const dx of [-W / 2, W / 2]) C(g, 0.015, 0.015, 0.75, dx, y0, -D / 2 + 0.04, mat(c, 0.2, 0.9), 6, false);
      B(g, W * 0.7, 0.4, 0.03, 0, y0 - 0.05, -D / 2 + 0.07, mat('#e8e4dc', 1), false);
      break;
    case 'laundry':
      C(g, W / 2 - 0.02, W / 2, 0.5, 0, 0.25, 0, mat(c, 1), 14);
      C(g, W / 2, W / 2, 0.04, 0, 0.52, 0, mat(darker(c, 0.85), 1), 14);
      break;
    case 'painting':
    case 'canvas_art':
    case 'poster_frame': {
      const h = def.id === 'canvas_art' ? 0.75 : def.id === 'poster_frame' ? 0.85 : 0.65;
      if (def.id !== 'canvas_art') B(g, W, h, 0.03, 0, y0, -D / 2 + 0.015, mat(c, 0.4, def.id === 'painting' ? 0.6 : 0), false);
      const art = new THREE.Mesh(new THREE.PlaneGeometry(W - (def.id === 'canvas_art' ? 0 : 0.08), h - (def.id === 'canvas_art' ? 0 : 0.08)), artMaterial(def.id, c));
      art.position.set(0, y0, -D / 2 + 0.035);
      g.add(art);
      break;
    }
    case 'wall_clock': {
      const face = C(g, W / 2, W / 2, 0.04, 0, y0, -D / 2 + 0.02, mat('#f0eee8', 0.6), 32, false);
      face.rotation.x = Math.PI / 2;
      const rim = new THREE.Mesh(new THREE.TorusGeometry(W / 2, 0.018, 8, 32), mat(c, 0.3, 0.6));
      rim.position.set(0, y0, -D / 2 + 0.04);
      g.add(rim);
      const h1 = B(g, 0.012, W * 0.3, 0.005, 0, y0 + W * 0.12, -D / 2 + 0.045, mat('#111'), false);
      h1.rotation.z = -0.6;
      B(g, 0.012, W * 0.38, 0.005, 0.03, y0 + 0.05, -D / 2 + 0.046, mat('#111'), false).rotation.z = 1.9;
      break;
    }
    case 'wall_shelf':
      B(g, W, 0.04, D, 0, y0, 0, wood);
      C(g, 0.05, 0.06, 0.18, -W / 3, y0 + 0.11, 0, mat('#1f2a44', 0.3), 12);
      C(g, 0.03, 0.03, 0.1, -W / 10, y0 + 0.07, 0, mat('#f0eee8', 0.6, 0, { emissive: 0xffc070, emissiveIntensity: 0.3 }), 10);
      B(g, 0.12, 0.16, 0.08, W / 4, y0 + 0.1, 0, mat('#c9a227', 0.3, 0.7));
      break;
    case 'plant_tall':
    case 'plant_small': {
      const tall = def.id === 'plant_tall';
      const pr = W / 2 - 0.02;
      C(g, pr, pr * 0.8, tall ? 0.35 : 0.18, 0, tall ? 0.175 : 0.09, 0, mat(c, 0.5), 14);
      const leaf = mat('#2f6b3a', 0.85);
      if (tall) {
        C(g, 0.02, 0.025, 0.9, 0, 0.75, 0, mat('#5a3a1a', 0.9), 6, false);
        for (let i = 0; i < 9; i++) {
          const l = new THREE.Mesh(new THREE.SphereGeometry(0.13, 8, 6), leaf);
          const a = i * 2.4;
          l.scale.set(1, 0.6, 0.35);
          l.position.set(Math.cos(a) * 0.14, 0.75 + i * 0.09, Math.sin(a) * 0.1);
          l.rotation.set(0.3, a, 0.4);
          l.castShadow = true;
          g.add(l);
        }
      } else {
        for (let i = 0; i < 6; i++) {
          const l = B(g, 0.05, 0.42, 0.015, Math.cos(i) * 0.04, 0.38, Math.sin(i) * 0.04, mat('#3a6a2a', 0.8));
          l.rotation.set(Math.sin(i * 1.7) * 0.25, i, Math.cos(i * 1.3) * 0.2);
        }
      }
      break;
    }
    case 'vase':
      C(g, W / 2 - 0.04, W / 2, 0.6, 0, 0.3, 0, mat(c, 0.15, 0.1), 16);
      C(g, 0.05, W / 2 - 0.04, 0.12, 0, 0.66, 0, mat(c, 0.15, 0.1), 16);
      for (let i = 0; i < 7; i++) C(g, 0.006, 0.006, 0.6, Math.cos(i) * 0.03, 0.98, Math.sin(i) * 0.03, mat('#c8a870', 1), 4, false).rotation.set(Math.sin(i) * 0.3, 0, Math.cos(i) * 0.3);
      break;
    case 'trophy_cab':
      B(g, W, 1.6, D, 0, 0.8, 0, wood);
      B(g, W - 0.08, 1.2, 0.01, 0, 1.0, D / 2 + 0.005, mat('#a8c8d8', 0.05, 0.2, { transparent: true, opacity: 0.35 }), false);
      for (let i = 0; i < 3; i++) {
        C(g, 0.05, 0.03, 0.22, -0.2 + i * 0.2, 0.62 + (i % 2) * 0.4, 0, mat('#c9a227', 0.2, 0.9, { emissive: 0x5a4010, emissiveIntensity: 0.3 }), 10);
      }
      B(g, 0.5, 0.06, 0.05, 0, 1.35, 0, mat('#c9a227', 0.2, 0.9), false);
      break;
    case 'floor_lamp':
      C(g, 0.13, 0.15, 0.04, 0, 0.02, 0, mat(c, 0.3, 0.7), 16);
      C(g, 0.015, 0.015, 1.45, 0, 0.75, 0, mat(c, 0.3, 0.7), 6, false);
      C(g, 0.12, 0.18, 0.26, 0, 1.52, 0, mat('#f0e8d8', 1, 0, { emissive: 0xffd8a0, emissiveIntensity: 0.8, side: THREE.DoubleSide }), 16, false);
      break;
    case 'arc_lamp': {
      C(g, 0.16, 0.18, 0.06, 0, 0.03, 0, mat('#e8e4dc', 0.3), 16);
      C(g, 0.015, 0.015, 1.6, 0, 0.8, 0, mat(c, 0.3, 0.8), 6, false);
      const arm = C(g, 0.012, 0.012, 1.0, 0.35, 1.85, 0.25, mat(c, 0.3, 0.8), 6, false);
      arm.rotation.z = -1.0;
      arm.rotation.x = 0.5;
      const shade = new THREE.Mesh(new THREE.SphereGeometry(0.17, 16, 8, 0, Math.PI * 2, 0, Math.PI / 2), mat(c, 0.3, 0.8, { side: THREE.DoubleSide, emissive: 0xffd8a0, emissiveIntensity: 0.2 }));
      shade.position.set(0.75, 2.0, 0.5);
      g.add(shade);
      break;
    }
    case 'wall_light':
      B(g, 0.08, 0.14, 0.04, 0, y0, -D / 2 + 0.02, mat(c, 0.3, 0.8), false);
      C(g, 0.07, 0.04, 0.12, 0, y0 + 0.06, 0, mat('#f8f0e0', 0.6, 0, { emissive: 0xffd8a0, emissiveIntensity: 1.0 }), 12, false);
      break;
    case 'neon_sign': {
      const tex = signTexture('KNOCKOUT', '#000000', c, { neon: true, w: 512, h: 128 });
      const m = new THREE.MeshBasicMaterial({ map: tex, transparent: true, color: 0xffffff });
      B(g, W, 0.36, 0.02, 0, y0, -D / 2 + 0.01, mat('#111', 0.5), false);
      const p = new THREE.Mesh(new THREE.PlaneGeometry(W - 0.04, 0.32), m);
      p.position.set(0, y0, -D / 2 + 0.025);
      g.add(p);
      break;
    }
    default:
      B(g, W, 0.8, D, 0, def.mount === 'wall' ? y0 : 0.4, 0, wood);
  }
}

const artCache = new Map<string, THREE.Material>();
function artMaterial(id: string, colour: string): THREE.Material {
  const k = `${id}|${colour}`;
  let m = artCache.get(k);
  if (m) return m;
  const cnv = document.createElement('canvas');
  cnv.width = 128;
  cnv.height = 128;
  const g = cnv.getContext('2d')!;
  if (id === 'painting') {
    const sky = g.createLinearGradient(0, 0, 0, 80);
    sky.addColorStop(0, '#6a8ab8');
    sky.addColorStop(1, '#e8c8a0');
    g.fillStyle = sky;
    g.fillRect(0, 0, 128, 128);
    g.fillStyle = '#4a6a3a';
    g.beginPath();
    g.moveTo(0, 90);
    g.quadraticCurveTo(40, 60, 80, 85);
    g.quadraticCurveTo(110, 70, 128, 80);
    g.lineTo(128, 128);
    g.lineTo(0, 128);
    g.fill();
    g.fillStyle = '#2f4a2a';
    g.fillRect(0, 105, 128, 23);
  } else if (id === 'canvas_art') {
    g.fillStyle = '#f0eee8';
    g.fillRect(0, 0, 128, 128);
    const cols = [colour, '#1a1a1a', '#e8c040', '#2a6aa8', '#d84a2a'];
    for (let i = 0; i < 7; i++) {
      g.fillStyle = cols[i % cols.length];
      g.globalAlpha = 0.85;
      g.beginPath();
      g.arc(20 + ((i * 37) % 100), 20 + ((i * 53) % 100), 12 + ((i * 11) % 22), 0, Math.PI * 2);
      g.fill();
    }
    g.globalAlpha = 1;
  } else {
    g.fillStyle = '#1a1a1a';
    g.fillRect(0, 0, 128, 128);
    g.fillStyle = '#d84a2a';
    g.fillRect(10, 10, 108, 60);
    g.fillStyle = '#f0eee8';
    g.font = 'bold 22px sans-serif';
    g.textAlign = 'center';
    g.fillText('LIVE', 64, 48);
    g.font = '12px sans-serif';
    g.fillText('THE BRIXTON', 64, 92);
    g.fillText('ACADEMY', 64, 108);
  }
  const t = new THREE.CanvasTexture(cnv);
  t.colorSpace = THREE.SRGBColorSpace;
  m = new THREE.MeshStandardMaterial({ map: t, roughness: 0.8 });
  artCache.set(k, m);
  return m;
}

// ---- cars ------------------------------------------------------------------------------------------

/** A car with its nose along +x. */
export function buildCarModel(id: string, colour?: string, mods?: CarMods): THREE.Group {
  const def = CARS[id];
  const g = new THREE.Group();
  if (!def) return g;
  // The model from VehicleLibrary when it has loaded; the code-built car otherwise.
  const model = carPiece(id, colour ?? def.colours[0], def.size[0] * 2, def.size[1] * 2, mods);
  if (model) {
    g.add(model);
    if (id === 'warden') wardenKit(g, model);
    return g;
  }
  car(g, def, colour ?? def.colours[0]);
  return g;
}

/** The Warden's roof rack, snorkel and spare wheel, on top of the shared SUV model. */
function wardenKit(g: THREE.Group, model: THREE.Object3D): void {
  const box = new THREE.Box3().setFromObject(model);
  const L = box.max.x - box.min.x;
  const Wd = box.max.z - box.min.z;
  const top = box.max.y;
  const trim = mat('#141416', 0.5, 0.3);
  B(g, L * 0.42, 0.05, Wd * 0.8, -L * 0.08, top + 0.06, 0, trim, false);
  for (const dx of [-L * 0.27, -L * 0.08, L * 0.11]) for (const dz of [-Wd * 0.38, Wd * 0.38]) B(g, 0.04, 0.07, 0.04, dx, top + 0.02, dz, trim, false);
  B(g, 0.08, top * 0.45, 0.08, L * 0.18, top * 0.62, Wd / 2 + 0.03, trim, false);
  const spare = C(g, 0.36, 0.36, 0.2, box.min.x - 0.1, top * 0.5, 0, mat('#0b0b0b', 0.9), 16);
  spare.rotation.z = Math.PI / 2;
}

function car(g: THREE.Group, def: CarDef, colour: string): void {
  const L = def.size[0] * 2;
  const Wd = def.size[1] * 2;
  const cls = def.cls;
  const paint = mat(colour, 0.22, 0.75);
  const glass = mat('#0a0d12', 0.08, 0.85);
  const trim = mat('#141416', 0.5, 0.3);
  const chrome = mat('#d8d8d8', 0.15, 1);
  const tall = cls === 'suv' || cls === '4x4';
  const low = cls === 'sports' || cls === 'performance';
  const wheelR = tall ? 0.4 : low ? 0.34 : 0.32;
  const ride = tall ? 0.42 : low ? 0.22 : 0.3;
  const bodyH = tall ? 0.7 : low ? 0.42 : 0.55;
  const cabinH = tall ? 0.62 : low ? 0.4 : 0.52;
  // Cabin position and length differ by shape.
  const cab = cls === 'hatchback' ? { x: -0.1, l: 0.58 } : cls === 'saloon' ? { x: -0.05, l: 0.46 } : low ? { x: -0.18, l: 0.38 } : cls === '4x4' && def.id === 'brute' ? { x: 0.25, l: 0.36 } : { x: -0.08, l: 0.6 };

  const body = B(g, L, bodyH, Wd, 0, ride + bodyH / 2, 0, paint);
  body.castShadow = true;
  // Bonnet slope and bumpers.
  B(g, 0.12, bodyH * 0.6, Wd - 0.04, L / 2 + 0.03, ride + bodyH * 0.35, 0, trim);
  B(g, 0.12, bodyH * 0.6, Wd - 0.04, -L / 2 - 0.03, ride + bodyH * 0.35, 0, trim);
  // Glasshouse.
  const cl = L * cab.l;
  B(g, cl, cabinH, Wd - 0.12, cab.x * L, ride + bodyH + cabinH / 2, 0, glass);
  B(g, cl * (low ? 0.75 : 0.88), 0.05, Wd - 0.14, cab.x * L - (low ? cl * 0.08 : 0), ride + bodyH + cabinH + 0.02, 0, paint);
  // Pillars.
  for (const dx of [-cl / 2, cl / 2]) B(g, 0.06, cabinH, Wd - 0.1, cab.x * L + dx, ride + bodyH + cabinH / 2, 0, paint, false);
  B(g, 0.06, cabinH, Wd - 0.1, cab.x * L, ride + bodyH + cabinH / 2, 0, paint, false);
  // Sills and arches.
  B(g, L * 0.7, 0.08, Wd + 0.02, 0, ride + 0.04, 0, trim, false);
  // Wheels.
  const tyre = mat('#0b0b0b', 0.9);
  const rim = mat(low ? '#2a2a2e' : '#b8b8bc', 0.25, 0.9);
  const wx = L / 2 - wheelR - 0.25;
  for (const dx of [-wx, wx]) for (const dz of [-Wd / 2 + 0.06, Wd / 2 - 0.06]) {
    const t = C(g, wheelR, wheelR, 0.24, dx, wheelR, dz, tyre, 18);
    t.rotation.x = Math.PI / 2;
    const r = C(g, wheelR * 0.62, wheelR * 0.62, 0.02, dx, wheelR, dz + Math.sign(dz) * 0.125, rim, 12, false);
    r.rotation.x = Math.PI / 2;
  }
  // Lights and plates.
  for (const dz of [-Wd / 2 + 0.18, Wd / 2 - 0.18]) {
    B(g, 0.03, 0.1, 0.22, L / 2 + 0.005, ride + bodyH * 0.72, dz, mat('#f8f8f0', 0.2, 0, { emissive: 0xfff8e0, emissiveIntensity: 0.6 }), false);
    B(g, 0.03, 0.1, 0.22, -L / 2 - 0.005, ride + bodyH * 0.72, dz, mat('#8a1010', 0.3, 0, { emissive: 0xc81010, emissiveIntensity: 0.5 }), false);
  }
  B(g, 0.02, 0.11, 0.5, L / 2 + 0.1, ride + bodyH * 0.3, 0, mat('#f0f0e8', 0.5), false);
  B(g, 0.02, 0.11, 0.5, -L / 2 - 0.1, ride + bodyH * 0.3, 0, mat('#e0b400', 0.5), false);
  // Grille.
  B(g, 0.02, bodyH * 0.3, Wd * 0.45, L / 2 + 0.01, ride + bodyH * 0.45, 0, def.cls === 'saloon' || def.id === 'sovereign' ? chrome : trim, false);
  // Mirrors and handles.
  for (const dz of [-Wd / 2 - 0.05, Wd / 2 + 0.05]) {
    B(g, 0.1, 0.07, 0.08, cab.x * L + cl / 2 - 0.05, ride + bodyH + 0.06, dz, paint, false);
    B(g, 0.1, 0.025, 0.02, cab.x * L, ride + bodyH * 0.8, dz * 0.97, chrome, false);
  }
  // Class extras.
  if (cls === 'performance' || def.id === 'vixen') {
    B(g, 0.25, 0.04, Wd - 0.1, -L / 2 + 0.15, ride + bodyH + (def.id === 'hornet' ? 0.38 : 0.12), 0, paint);
    for (const dz of [-Wd / 2 + 0.25, Wd / 2 - 0.25]) B(g, 0.08, def.id === 'hornet' ? 0.36 : 0.1, 0.04, -L / 2 + 0.15, ride + bodyH + (def.id === 'hornet' ? 0.18 : 0.05), dz, trim, false);
  }
  if (cls === '4x4') {
    B(g, L * 0.45, 0.05, Wd - 0.1, cab.x * L, ride + bodyH + cabinH + 0.1, 0, trim, false);
    const spare = C(g, wheelR, wheelR, 0.2, -L / 2 - 0.12, ride + bodyH * 0.7, 0, tyre, 16);
    spare.rotation.z = Math.PI / 2;
    if (def.id === 'brute') B(g, L * 0.35, 0.05, Wd - 0.1, -L * 0.3, ride + bodyH + 0.02, 0, trim, false);
  }
  if (cls === 'suv' || cls === 'saloon') for (const dz of [-Wd / 2 + 0.05, Wd / 2 - 0.05]) B(g, L * 0.5, 0.03, 0.02, -0.1, ride + bodyH * 0.5, dz * 1.01, chrome, false);
}

// ---- off-road bikes --------------------------------------------------------------------------------

/** An off-road bike with its front wheel along +x. */
/** A parked bike or scooter: the approved model (render/props/bikes.ts), painted in its owner's colour. */
export function buildBikeModel(id: string, colour?: string): THREE.Group {
  const g = new THREE.Group();
  if (!BIKES[id]) return g;
  g.add(parkedBike(id, colour || BIKES[id].colours[0]));
  return g;
}

/** Car or bike, whichever the id is. */
export function buildVehicleModel(id: string, colour?: string, mods?: CarMods): THREE.Group {
  return CARS[id] ? buildCarModel(id, colour, mods) : buildBikeModel(id, colour);
}

// ---- basement business equipment -------------------------------------------------------------------

/**
 * Wall kit from the security set (SecurityLibrary): the CCTV camera, the alarm (bell box with its
 * keypad below) and the electrical control panel. False until the set loads.
 */
function securityEquipment(g: THREE.Group, id: string, D: number, y0: number, on: boolean): boolean {
  const put = (m: SecurityModelId, scale: number, x: number, y: number): boolean => {
    const p = securityPiece(m, scale, { dim: !on });
    if (!p) return false;
    p.position.set(x, y, -D / 2);
    g.add(p);
    return true;
  };
  switch (id) {
    case 'cctv':
      return put('wall_camera', 1.3, 0, y0 - 0.1);
    case 'alarm':
      if (!put('alarm_box', 1.8, 0, y0 + 0.15)) return false;
      put('keypad', 1.4, 0.35, y0 - 0.6);
      return true;
    case 'control':
      return put('electric_box_open', 2.0, 0, y0);
    default:
      return false;
  }
}

/**
 * Grow kit from the hydroponics pack (HydroLibrary). Lights glow only while the business runs;
 * storage fills with harvest crates. False until the pack loads, or for kit it has nothing for
 * (security, air handling, cooling and climate units keep their own models).
 */
function hydroEquipment(g: THREE.Group, id: string, W: number, D: number, on: boolean, fill: number): boolean {
  const put = (m: HydroModelId, w: number, h: number, d: number, x = 0, y = 0, z = 0, keepAspect = false, turn = 0): boolean => {
    const p = hydroPiece(m, w, h, d, { keepAspect, dim: !on, turn });
    if (!p) return false;
    p.position.set(x, y, z);
    g.add(p);
    return true;
  };
  if (!hydroReady()) return false;
  const steel = mat('#8a8e94', 0.4, 0.7);
  // The crop: a potted plant, each one turned a little differently.
  const plant = (x: number, z: number, h: number, i: number) => put('cannabis_plant', h * 0.6, h, h * 0.6, x, 0, z, true, i * 2.1);
  switch (id) {
    case 'tent_s':
    case 'tent_m':
    case 'tent_l':
    case 'tent_xl': {
      // A tent with its plants in a grid on the floor, smaller the more it holds.
      put('grow_tent', W, 1.95, D);
      const n = EQUIPMENT[id]?.plants ?? 1;
      const cols = Math.ceil(Math.sqrt(n));
      const rows = Math.ceil(n / cols);
      const cell = Math.min(W / cols, D / rows);
      for (let i = 0; i < n; i++) plant(-W / 2 + (W / cols) * ((i % cols) + 0.5), -D / 2 + (D / rows) * (Math.floor(i / cols) + 0.5), Math.min(1.15, (cell / 0.6) * 0.95), i);
      return true;
    }
    case 'tent_d':
      put('grow_tent', W / 2 - 0.02, 1.95, D, -W / 4);
      put('grow_tent', W / 2 - 0.02, 1.95, D, W / 4);
      plant(-W / 4, 0, 1.15, 0);
      plant(W / 4, 0, 1.15, 1);
      return true;
    case 'module': {
      // A walk-in grow room: a row of plants under the lights, fed from a reservoir and pump.
      for (let i = 0; i < 4; i++) plant(-0.45 + (i - 1.5) * 0.45, -D / 2 + 0.35, 1.2, i);
      for (const dx of [-W / 4 - 0.2, W / 4 - 0.55]) put('grow_light', (W - 1.2) / 2, 0.3, 0.2, dx, 1.95, -D / 2 + 0.35, true);
      for (const dx of [-W / 2 + 0.05, W / 2 - 1.05]) C(g, 0.02, 0.02, 2.3, dx, 1.15, -D / 2 + 0.35, steel, 6);
      B(g, W - 1.0, 0.03, 0.03, -0.45, 2.3, -D / 2 + 0.35, steel, false);
      put('reservoir', 0.8, 0.85, 0.55, W / 2 - 0.45, 0, -D / 2 + 0.3, true);
      put('water_pump', 0.45, 0.4, 0.2, W / 2 - 0.45, 0, 0.3, true);
      put('ph_meter', 0.05, 0.3, 0.04, W / 2 - 0.2, 0.75, -D / 2 + 0.3, true);
      return true;
    }
    case 'shelving':
    case 'pallet_rack': {
      // The racking stays; what fills it as stock builds is crates of harvest.
      const H = id === 'pallet_rack' ? 2.2 : 1.8;
      const frame = id === 'pallet_rack' ? mat('#1f4fa8', 0.5, 0.4) : steel;
      for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) for (const dz of [-D / 2 + 0.02, D / 2 - 0.02]) B(g, 0.05, H, 0.04, dx, H / 2, dz, frame);
      const levels = id === 'pallet_rack' ? 3 : 4;
      const per = id === 'pallet_rack' ? 4 : 3;
      let shown = Math.round(fill * levels * per);
      for (let l = 0; l < levels; l++) {
        const y = 0.1 + (l * (H - 0.15)) / levels;
        B(g, W, 0.03, D, 0, y, 0, id === 'pallet_rack' ? mat('#e86a10', 0.5, 0.3) : steel, false);
        for (let k = 0; k < per && shown > 0; k++, shown--) put('harvest_crate', W / per - 0.06, 0.3, D - 0.06, -W / 2 + (W / per) * (k + 0.5), y + 0.015, 0, true);
      }
      return true;
    }
    case 'workbench2':
      put('potting_bench', W, 1.2, D);
      put('seedling_tray', 0.5, 0.15, 0.34, -W / 4, 0.86, 0.05, true);
      put('nutrient_bottles', 0.3, 0.2, 0.1, W / 4, 0.86, -0.05, true);
      return true;
    case 'led_rig':
    case 'cmh':
    case 'hps':
    case 'led_array':
    case 'light_bars': {
      // Floor stand with grow lights hanging from the top bar, plants growing under them.
      const H = 1.75;
      for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) {
        C(g, 0.02, 0.02, H, dx, H / 2, 0, steel, 6);
        B(g, 0.06, 0.03, D, dx, 0.015, 0, steel, false);
      }
      B(g, W, 0.03, 0.03, 0, H, 0, steel, false);
      const n = id === 'led_array' ? 2 : id === 'light_bars' ? 3 : 1;
      const lw = (W - 0.12) / n;
      for (let i = 0; i < n; i++) put('grow_light', lw - 0.04, 0.5, 0.2, -W / 2 + 0.06 + lw * (i + 0.5), H - 0.44 * (lw - 0.04), 0, true);
      for (let i = 0; i < n; i++) plant(-W / 2 + 0.06 + lw * (i + 0.5), 0, Math.min(1.15, (lw - 0.04) / 0.52), i);
      return true;
    }
    case 'fan':
      return put('fan', W, 0.9, D, 0, 0, 0, true);
    case 'clip_fan':
      return put('fan', W, 0.35, D, 0, 0, 0, true);
    default:
      return false;
  }
}

/**
 * Grow shop and basement equipment. `state` is 'ok|fill|on': faulty kit has
 * no glow and a hazard tag; storage fills with boxes as stock builds; lights
 * glow when the business is running.
 */
export function buildEquipmentModel(id: string, state = 'ok|0|on'): THREE.Group {
  const def = EQUIPMENT[id];
  const g = new THREE.Group();
  if (!def) return g;
  const [cond, fillS, power] = state.split('|');
  const faulty = cond === 'faulty';
  const on = power === 'on' && !faulty;
  const fill = Math.max(0, Math.min(1, Number(fillS) || 0));
  const W = def.size[0] * 2;
  const D = def.size[1] * 2;
  const y0 = def.mount === 'wall' ? def.wallY ?? 1.6 : 0;
  const steel = mat('#8a8e94', 0.4, 0.7);
  const dark = mat('#1c1e22', 0.5, 0.4);
  const black = mat('#111214', 0.6);
  const glow = (c: number, k = 1) => mat('#ffffff', 0.4, 0, { emissive: c, emissiveIntensity: on ? k : 0.05 });
  const foliage = (x: number, z: number, h: number, r: number) => {
    // Stylised greenery: clusters, nothing botanical.
    for (let i = 0; i < 4; i++) {
      const s = new THREE.Mesh(new THREE.IcosahedronGeometry(r * (0.7 + 0.1 * i), 0), mat(i % 2 ? '#2f7a32' : '#3d8f3a', 0.85));
      s.position.set(x + Math.cos(i * 1.9) * r * 0.4, h - i * r * 0.35, z + Math.sin(i * 1.9) * r * 0.3);
      s.castShadow = true;
      g.add(s);
    }
    C(g, r * 0.6, r * 0.5, 0.22, x, 0.11, z, mat('#2a2a2a', 0.8), 10);
  };
  if (hydroEquipment(g, id, W, D, on, fill) || securityEquipment(g, id, D, y0, on)) {
    if (faulty) B(g, Math.min(W, 0.5), 0.06, 0.01, 0, def.mount === 'wall' ? y0 - 0.3 : 0.6, def.mount === 'wall' ? -D / 2 + 0.06 : D / 2 + 0.03, mat('#e8c020', 0.6, 0, { emissive: 0x7a5a00, emissiveIntensity: 0.4 }), false);
    return g;
  }
  switch (id) {
    case 'tent_s':
    case 'tent_m':
    case 'tent_l':
    case 'tent_xl':
    case 'tent_d': {
      const H = 1.9;
      const fabric = mat('#1a1a1c', 0.95);
      // Frame, fabric walls (front rolled half up), silver lining glowing inside.
      for (const dx of [-W / 2, W / 2]) for (const dz of [-D / 2, D / 2]) C(g, 0.015, 0.015, H, dx, H / 2, dz, steel, 6, false);
      B(g, W, 0.02, D, 0, H, 0, fabric);
      B(g, 0.02, H, D, -W / 2, H / 2, 0, fabric);
      B(g, 0.02, H, D, W / 2, H / 2, 0, fabric);
      B(g, W, H, 0.02, 0, H / 2, -D / 2, fabric);
      B(g, W, H * 0.35, 0.02, 0, H - H * 0.175, D / 2, fabric);
      B(g, W, 0.12, 0.08, 0, H * 0.62, D / 2 + 0.02, fabric);
      B(g, W - 0.04, H * 0.6, 0.01, 0, H * 0.31, -D / 2 + 0.02, mat('#c8ccd0', 0.2, 0.8, { emissive: 0xf0d8ff, emissiveIntensity: on ? 0.25 : 0 }), false);
      // Lamp hanging inside.
      B(g, W * 0.7, 0.04, D * 0.6, 0, H - 0.25, 0, glow(0xf4d8ff, 1.3), false);
      const n = Math.min(6, EQUIPMENT[id]?.plants ?? 2);
      for (let i = 0; i < n; i++) foliage(-W / 2 + (W / n) * (i + 0.5), 0.05, 0.75, 0.16);
      if (id === 'tent_d') B(g, 0.02, H * 0.6, 0.03, 0, H * 0.31, D / 2 + 0.01, mat('#2a2a2e', 0.6), false);
      break;
    }
    case 'module': {
      const H = 2.2;
      const panel = mat('#e8ece8', 0.5);
      B(g, W, H, D, 0, H / 2, 0, panel);
      for (let x = -W / 2 + 0.6; x < W / 2; x += 0.6) B(g, 0.02, H, D + 0.01, x, H / 2, 0, mat('#c8ccc8', 0.5), false);
      B(g, 0.8, 1.9, 0.03, -W / 4, 0.95, D / 2 + 0.01, mat('#d0d4d0', 0.4, 0.3), false);
      B(g, 0.05, 0.2, 0.04, -W / 4 + 0.3, 1.0, D / 2 + 0.04, steel, false);
      // Window into the lit room.
      B(g, 0.9, 0.5, 0.02, W / 4, 1.4, D / 2 + 0.01, glow(0xe8d0ff, 0.9), false);
      B(g, W, 0.08, D, 0, H + 0.04, 0, dark);
      C(g, 0.12, 0.12, 0.5, W / 3, H + 0.3, 0, steel, 12);
      B(g, 0.3, 0.12, 0.02, W / 2 - 0.3, 1.9, D / 2 + 0.012, glow(on ? 0x40ff70 : 0x400000, 0.9), false);
      break;
    }
    case 'shelving':
    case 'pallet_rack': {
      const H = id === 'pallet_rack' ? 2.2 : 1.8;
      const frame = id === 'pallet_rack' ? mat('#1f4fa8', 0.5, 0.4) : steel;
      for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) for (const dz of [-D / 2 + 0.02, D / 2 - 0.02]) B(g, 0.05, H, 0.04, dx, H / 2, dz, frame);
      const levels = id === 'pallet_rack' ? 3 : 4;
      let shown = Math.round(fill * levels * (id === 'pallet_rack' ? 4 : 3));
      for (let l = 0; l < levels; l++) {
        const y = 0.1 + l * (H - 0.15) / levels;
        B(g, W, 0.03, D, 0, y, 0, id === 'pallet_rack' ? mat('#e86a10', 0.5, 0.3) : steel, false);
        const per = id === 'pallet_rack' ? 4 : 3;
        for (let k = 0; k < per && shown > 0; k++, shown--) B(g, W / per - 0.06, 0.26, D - 0.08, -W / 2 + (W / per) * (k + 0.5), y + 0.15, 0, mat(k % 2 ? '#b8946a' : '#a8845a', 0.95));
      }
      break;
    }
    case 'cabinet':
      B(g, W, 1.8, D, 0, 0.9, 0, mat('#5a6a5a', 0.4, 0.4));
      B(g, 0.01, 1.7, 0.01, 0, 0.9, D / 2 + 0.005, black, false);
      B(g, 0.08, 0.08, 0.03, 0.1, 1.0, D / 2 + 0.02, mat('#c9a227', 0.3, 0.8), false);
      for (const y of [0.3, 1.6]) B(g, W - 0.1, 0.03, 0.01, 0, y, D / 2 + 0.005, mat('#4a5a4a', 0.5), false);
      break;
    case 'workbench2':
      B(g, W, 0.06, D, 0, 0.9, 0, mat('#a87a4a', 0.6));
      for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) B(g, 0.06, 0.9, D - 0.06, dx, 0.45, 0, steel);
      B(g, W - 0.1, 0.03, D - 0.1, 0, 0.25, 0, steel, false);
      B(g, W, 0.7, 0.03, 0, 1.3, -D / 2 + 0.015, mat('#c8a870', 0.9), false);
      B(g, 0.25, 0.12, 0.2, -W / 4, 0.99, 0, mat('#2a2a2e', 0.4), false);
      B(g, 0.2, 0.1, 0.15, W / 4, 0.98, 0.02, mat('#b8946a', 0.95));
      C(g, 0.04, 0.04, 0.12, 0.05, 0.99, 0.05, mat('#e8e4dc', 0.4), 10);
      break;
    case 'led_rig':
    case 'cmh':
    case 'hps':
    case 'led_array':
    case 'light_bars': {
      // Floor stand with a hanging panel; plants under it on bigger rigs.
      const H = 1.7;
      for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) {
        C(g, 0.02, 0.02, H, dx, H / 2, 0, steel, 6);
        B(g, 0.06, 0.03, D, dx, 0.015, 0, steel, false);
      }
      B(g, W, 0.03, 0.03, 0, H, 0, steel, false);
      const bars = id === 'led_array' ? 3 : id === 'light_bars' ? 6 : 1;
      for (let i = 0; i < bars; i++) {
        const x = bars === 1 ? 0 : -W / 2 + 0.1 + ((W - 0.2) / (bars - 1)) * i;
        B(g, bars === 1 ? W * 0.8 : 0.06, 0.04, D * 0.8, x, H - 0.3, 0, dark, false);
        B(g, bars === 1 ? W * 0.75 : 0.05, 0.01, D * 0.75, x, H - 0.325, 0, glow(id === 'hps' ? 0xffb050 : id === 'cmh' ? 0xfff2e0 : 0xffd8ff, 1.6), false);
      }
      B(g, 0.12, 0.08, 0.06, W / 2 - 0.1, H - 0.2, 0, dark, false);
      if (id === 'led_array' || id === 'light_bars') foliage(0, 0, 0.6, 0.15);
      break;
    }
    case 'clip_fan': {
      C(g, 0.02, 0.02, 0.5, 0, 0.25, 0, steel, 6);
      const head = C(g, 0.13, 0.13, 0.06, 0, 0.55, 0, mat('#2a2a2a', 0.7), 16);
      head.rotation.x = Math.PI / 2;
      break;
    }
    case 'fan': {
      const f = C(g, 0.12, 0.12, 0.35, 0, 0.6, 0, steel, 16);
      f.rotation.z = Math.PI / 2;
      C(g, 0.16, 0.16, 0.7, 0, 0.35, 0, mat('#2a2a2a', 0.9), 16);
      C(g, 0.17, 0.17, 0.03, 0, 0.71, 0, steel, 16);
      const duct = C(g, 0.08, 0.08, 1.4, 0, 1.45, 0, mat('#b8b8b0', 0.4, 0.6, { flatShading: true }), 10);
      duct.castShadow = false;
      break;
    }
    case 'air_handler':
    case 'air_system': {
      const H = id === 'air_system' ? 1.5 : 1.1;
      B(g, W, H, D, 0, H / 2, 0, mat('#c8ccd0', 0.4, 0.6));
      for (let y = 0.2; y < H - 0.1; y += 0.07) B(g, W * 0.45, 0.02, 0.01, -W / 4, y, D / 2 + 0.005, dark, false);
      const r = C(g, Math.min(W, H) * 0.22, Math.min(W, H) * 0.22, 0.03, W / 4, H / 2, D / 2 + 0.01, dark, 20, false);
      r.rotation.x = Math.PI / 2;
      B(g, 0.08, 0.05, 0.01, W / 4, H - 0.12, D / 2 + 0.01, glow(on ? 0x40ff70 : 0x200000, 0.9), false);
      const duct = B(g, 0.35, 2.6 - H, 0.35, -W / 4, H + (2.6 - H) / 2, 0, mat('#b8b8b0', 0.4, 0.6));
      duct.castShadow = false;
      break;
    }
    case 'cooler':
      B(g, W, 0.8, D, 0, 0.42, 0, mat('#f0eee8', 0.4));
      for (let y = 0.5; y < 0.75; y += 0.05) B(g, W - 0.08, 0.015, 0.01, 0, y, D / 2 + 0.005, mat('#8a8a8a', 0.5), false);
      B(g, 0.1, 0.04, 0.01, 0, 0.25, D / 2 + 0.005, glow(0x40c0ff, 0.9), false);
      for (const dx of [-W / 3, W / 3]) C(g, 0.03, 0.03, 0.04, dx, 0.02, D / 3, black, 8);
      {
        const hose = C(g, 0.06, 0.06, 1.6, 0, 1.6, -D / 2 + 0.08, mat('#c8c8c0', 0.5, 0.4), 10);
        hose.castShadow = false;
      }
      break;
    case 'climate':
      B(g, W, 1.8, D, 0, 0.9, 0, mat('#e8ece8', 0.4, 0.3));
      B(g, W - 0.12, 0.5, 0.01, 0, 1.4, D / 2 + 0.005, mat('#2a2e34', 0.3), false);
      B(g, W - 0.2, 0.22, 0.01, 0, 1.45, D / 2 + 0.01, glow(0x40c0ff, 0.8), false);
      for (let y = 0.2; y < 1.0; y += 0.06) B(g, W - 0.1, 0.02, 0.01, 0, y, D / 2 + 0.005, mat('#a8acb0', 0.5), false);
      break;
    case 'control':
      B(g, W, 0.5, D, 0, y0, -D / 2 + 0.04, mat('#d8dcd8', 0.4, 0.3));
      for (let i = 0; i < 5; i++) B(g, 0.04, 0.08, 0.02, -W / 2 + 0.08 + i * 0.12, y0 + 0.08, 0.005, mat(i % 2 ? '#2a2a2e' : '#c81010', 0.5), false);
      B(g, W - 0.08, 0.1, 0.01, 0, y0 - 0.12, 0.003, glow(0x40ff70, 0.8), false);
      C(g, 0.02, 0.02, 0.8, W / 2 - 0.05, y0 + 0.65, -D / 2 + 0.04, black, 6, false);
      break;
    case 'sensor':
      B(g, W, 0.24, D, 0, y0, -D / 2 + 0.03, mat('#f0eee8', 0.4));
      B(g, W - 0.06, 0.12, 0.01, 0, y0 + 0.03, 0.005, glow(0x40ffc0, 1.1), false);
      break;
    case 'cctv': {
      B(g, 0.06, 0.06, 0.16, 0, y0, -D / 2 + 0.08, mat('#e8e8e4', 0.4));
      const cam = B(g, 0.12, 0.1, 0.24, 0, y0 - 0.05, 0.05, mat('#e8e8e4', 0.4));
      cam.rotation.x = 0.35;
      const lens = C(g, 0.03, 0.03, 0.02, 0, y0 - 0.1, 0.17, black, 10, false);
      lens.rotation.x = Math.PI / 2 + 0.35;
      B(g, 0.015, 0.015, 0.01, 0.04, y0 - 0.02, 0.17, glow(0xff2020, 1.5), false);
      break;
    }
    case 'monitors':
      B(g, W, 0.05, D, 0, 0.75, 0, mat('#2a2a2e', 0.5));
      for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) B(g, 0.05, 0.75, D - 0.05, dx, 0.375, 0, mat('#2a2a2e', 0.5));
      for (let i = 0; i < 4; i++) {
        const x = (i % 2 ? 0.27 : -0.27) * (W / 1.2);
        const y = i < 2 ? 1.05 : 1.37;
        B(g, 0.5, 0.3, 0.04, x, y, -D / 2 + 0.06, black, false);
        B(g, 0.46, 0.26, 0.01, x, y, -D / 2 + 0.085, mat('#101820', 0.2, 0, { emissive: on ? [0x3a6a5a, 0x4a5a7a, 0x5a6a4a, 0x3a5a7a][i] : 0x050505, emissiveIntensity: 0.9 }), false);
      }
      B(g, 0.4, 0.02, 0.14, 0, 0.785, 0.05, dark, false);
      break;
    case 'alarm':
      B(g, W * 1.4, 0.26, D, 0, y0, -D / 2 + 0.03, mat('#f0eee8', 0.4));
      B(g, 0.2, 0.08, 0.01, 0, y0 + 0.05, 0.004, glow(0x40c0ff, 0.8), false);
      for (let i = 0; i < 6; i++) B(g, 0.035, 0.035, 0.01, -0.05 + (i % 3) * 0.05, y0 - 0.05 - Math.floor(i / 3) * 0.05, 0.004, mat('#2a2a2e', 0.5), false);
      B(g, 0.03, 0.03, 0.01, 0.12, y0 + 0.08, 0.004, glow(0xff2020, 1.2), false);
      break;
    case 'safe':
      B(g, W, 0.75, D, 0, 0.38, 0, mat('#3a3e44', 0.35, 0.7));
      B(g, W - 0.08, 0.67, 0.01, 0, 0.38, D / 2 + 0.005, mat('#2e3238', 0.35, 0.7), false);
      {
        const dial = C(g, 0.07, 0.07, 0.03, 0.05, 0.45, D / 2 + 0.02, mat('#c8c8c8', 0.2, 0.9), 20, false);
        dial.rotation.x = Math.PI / 2;
      }
      B(g, 0.03, 0.15, 0.03, 0.18, 0.38, D / 2 + 0.02, mat('#c8c8c8', 0.2, 0.9), false);
      break;
    default:
      B(g, W, 1, D, 0, def.mount === 'wall' ? y0 : 0.5, 0, steel);
  }
  if (faulty) {
    // Hazard tag and tape.
    B(g, Math.min(W, 0.5), 0.06, 0.01, 0, def.mount === 'wall' ? y0 - 0.2 : 0.6, (def.mount === 'wall' ? 0.02 : D / 2 + 0.03), mat('#e8c020', 0.6, 0, { emissive: 0x7a5a00, emissiveIntensity: 0.4 }), false);
  }
  return g;
}

/** Whatever a catalogue id is: furniture, a vehicle or basement equipment. */
export function buildAnyModel(id: string, colour?: string, state?: string, mods?: CarMods): THREE.Group {
  if (GYM_KIT[id]) return buildGymKitModel(id);
  if (FURNITURE[id]) return buildFurnitureModel(id, colour);
  if (EQUIPMENT[id]) return buildEquipmentModel(id, state);
  return buildVehicleModel(id, colour, mods);
}

// ---- home gym kit ------------------------------------------------------------------------------------

/** Gym kit, facing the camera, standing on y = 0 (the speed ball hangs on the wall). */
/** Home gym kit drawn from the approved gym expansion: the commercial dumbbell rack, the squat rack, the studio bike. */
const KIT_APPROVED: Record<string, string> = { dumbbells: 'dumbbellRack', barbell: 'squatRack', exercise_bike: 'exerciseBike' };

export function buildGymKitModel(id: string): THREE.Group {
  // The approved expansion where it has the piece (at its own size, a little smaller if the slot needs it); the
  // low-poly gym models when they've loaded (GymLibrary.ts); the built-in kit until then.
  const size = GYM_KIT[id]?.size;
  const ap = KIT_APPROVED[id] && size ? approvedAt(KIT_APPROVED[id], { fit: [size[0] * 2 * 1.35, size[1] * 2 * 2.4] }) : null;
  if (ap) return ap;
  const kit = size ? gymKitPiece(id, size) : null;
  if (kit) return kit;
  const g = new THREE.Group();
  const black = mat('#141416', 0.5, 0.3);
  const steel = mat('#b8bcc2', 0.3, 0.85);
  const rubber = mat('#1c1c1e', 0.95);
  const red = mat('#9a1c1c', 0.5);
  switch (id) {
    case 'dumbbells': {
      // Two-tier rack of hex dumbbells.
      for (const dx of [-0.38, 0.38]) B(g, 0.05, 0.75, 0.5, dx, 0.375, 0, black);
      for (const [y, dz] of [[0.42, 0.1], [0.72, -0.1]] as const) {
        const tier = B(g, 0.82, 0.03, 0.2, 0, y, dz, black);
        tier.rotation.x = -0.25;
        for (let i = 0; i < 4; i++) {
          const x = -0.28 + i * 0.19;
          const bar = C(g, 0.015, 0.015, 0.16, x, y + 0.07, dz, steel, 6, false);
          bar.rotation.x = Math.PI / 2;
          for (const ez of [-0.07, 0.07]) {
            const hex = C(g, 0.045 + i * 0.006, 0.045 + i * 0.006, 0.05, x, y + 0.07, dz + ez, rubber, 6);
            hex.rotation.x = Math.PI / 2;
          }
        }
      }
      break;
    }
    case 'barbell': {
      // Squat rack with a loaded bar, and a flat bench in front.
      for (const dx of [-0.6, 0.6]) {
        B(g, 0.07, 1.9, 0.07, dx, 0.95, -0.15, black);
        B(g, 0.07, 0.07, 0.6, dx, 0.035, 0.0, black);
        B(g, 0.1, 0.05, 0.12, dx, 1.35, -0.06, red, false);
      }
      B(g, 1.27, 0.07, 0.07, 0, 1.88, -0.15, black);
      const bar = C(g, 0.016, 0.016, 1.7, 0, 1.42, -0.06, steel, 8);
      bar.rotation.z = Math.PI / 2;
      for (const s of [-1, 1]) for (let k = 0; k < 2; k++) {
        const plate = C(g, 0.22 - k * 0.05, 0.22 - k * 0.05, 0.04, s * (0.68 + k * 0.05), 1.42, -0.06, k ? red : black, 20);
        plate.rotation.z = Math.PI / 2;
      }
      B(g, 0.32, 0.08, 0.22, 0, 0.42, 0.22, red);
      B(g, 0.06, 0.38, 0.06, 0, 0.19, 0.22, black);
      break;
    }
    case 'treadmill': {
      B(g, 1.7, 0.16, 0.66, 0, 0.08, 0, black);
      B(g, 1.5, 0.02, 0.5, -0.05, 0.17, 0, mat('#2a2a2c', 0.9), false);
      for (const dz of [-0.3, 0.3]) {
        const up = B(g, 0.05, 1.15, 0.05, 0.72, 0.6, dz, steel);
        up.rotation.z = 0.25;
        B(g, 0.4, 0.04, 0.04, 0.6, 1.05, dz, black, false);
      }
      B(g, 0.25, 0.22, 0.6, 0.86, 1.2, 0, black);
      B(g, 0.02, 0.14, 0.4, 0.735, 1.22, 0, mat('#0a1018', 0.2, 0, { emissive: 0x40c0ff, emissiveIntensity: 0.6 }), false);
      break;
    }
    case 'exercise_bike': {
      B(g, 1.0, 0.06, 0.4, 0, 0.03, 0, black);
      const frame = B(g, 0.08, 0.85, 0.08, -0.05, 0.45, 0, mat('#d8d8dc', 0.4, 0.6));
      frame.rotation.z = -0.35;
      const fly = C(g, 0.24, 0.24, 0.08, 0.3, 0.3, 0, mat('#3a3a3e', 0.35, 0.8), 24);
      fly.rotation.x = Math.PI / 2;
      B(g, 0.3, 0.07, 0.18, -0.2, 0.86, 0, black);
      C(g, 0.025, 0.025, 0.4, -0.15, 0.68, 0, steel, 8, false);
      const stem = B(g, 0.05, 0.55, 0.05, 0.32, 0.85, 0, steel);
      stem.rotation.z = 0.25;
      const bars = C(g, 0.02, 0.02, 0.45, 0.42, 1.1, 0, black, 8, false);
      bars.rotation.x = Math.PI / 2;
      B(g, 0.12, 0.08, 0.14, 0.42, 1.18, 0, mat('#0a1018', 0.2, 0, { emissive: 0x40ff90, emissiveIntensity: 0.6 }), false);
      for (const dz of [-0.12, 0.12]) B(g, 0.1, 0.03, 0.06, 0.1, 0.3 + dz * 0.8, dz * 1.5, black, false);
      break;
    }
    case 'speed_ball': {
      const y = 1.7;
      B(g, 0.6, 0.06, 0.4, 0, y + 0.3, 0, mat('#6a4a2a', 0.6));
      B(g, 0.6, 0.5, 0.04, 0, y + 0.05, -0.18, mat('#6a4a2a', 0.6));
      const ball = new THREE.Mesh(new THREE.SphereGeometry(0.1, 14, 10), mat('#7a1414', 0.4));
      ball.scale.set(1, 1.3, 1);
      ball.position.set(0, y + 0.08, 0.05);
      ball.castShadow = true;
      g.add(ball);
      C(g, 0.01, 0.01, 0.1, 0, y + 0.24, 0.05, black, 4, false);
      break;
    }
    case 'bag': {
      // Ceiling bracket, chain, the bag.
      B(g, 0.08, 0.08, 0.7, 0, 2.75, -0.25, black, false);
      C(g, 0.01, 0.01, 0.55, 0, 2.45, 0, steel, 4, false);
      C(g, 0.2, 0.2, 1.05, 0, 1.6, 0, mat('#7a1414', 0.7), 18);
      C(g, 0.205, 0.205, 0.08, 0, 2.1, 0, black, 18);
      C(g, 0.205, 0.205, 0.05, 0, 1.1, 0, black, 18);
      break;
    }
    case 'mat': {
      B(g, 1.5, 0.04, 1.6, 0, 0.02, 0, mat('#1f3a6a', 0.9), false);
      B(g, 1.46, 0.042, 0.04, 0, 0.022, 0, mat('#e8e4dc', 0.9), false);
      for (const dx of [-0.4, 0.4]) B(g, 0.02, 0.042, 1.56, dx, 0.022, 0, mat('#16305a', 0.9), false);
      // A skipping rope coiled at the edge.
      const rope = new THREE.Mesh(new THREE.TorusGeometry(0.12, 0.008, 4, 16), mat('#e8c020', 0.6));
      rope.rotation.x = Math.PI / 2;
      rope.position.set(0.55, 0.05, -0.6);
      g.add(rope);
      break;
    }
    default:
      B(g, 0.8, 1, 0.5, 0, 0.5, 0, black);
  }
  return g;
}
