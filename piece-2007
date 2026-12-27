/**
 * What LevelView hands the code-built prop builders (street.ts, home.ts, property.ts, venues.ts): its own helpers
 * and fields (`PropKit`), and the prop being built with its group, size and box and cylinder shorthands (`PropBuild`).
 */
import type * as THREE from 'three';
import type { LevelDef, PropDef } from '../../../world/LevelTypes';
import type { GymModelId } from '../GymLibrary';
import type { FurnitureId } from '../KenneyLibrary';
import type { ShopModelId } from '../ShopLibrary';

export interface PropKit {
  readonly level: LevelDef;
  /** The level's root group (most props add to their own group `g` instead). */
  readonly group: THREE.Group;
  /** z of the back wall. */
  readonly back: number;
  /** The level's own random numbers, so a street is built the same every time. */
  readonly rnd: () => number;
  readonly streetPass: boolean;
  /** Cars parked in front of the walkway, faded when you're behind them. */
  readonly foreCars: { car: THREE.Object3D; x: number; z: number; hx: number; hz: number }[];
  /** Things that turn every frame (the barber's pole). */
  readonly spinners: THREE.Object3D[];
  mat(colour: string | number, rough?: number, metal?: number, extra?: Partial<THREE.MeshStandardMaterialParameters>): THREE.MeshStandardMaterial;
  box(w: number, h: number, d: number, x: number, y: number, z: number, m: THREE.Material, cast?: boolean, parent?: THREE.Object3D): THREE.Mesh;
  panel(w: number, h: number, x: number, y: number, m: THREE.Material, dz?: number): THREE.Mesh;
  fit(g: THREE.Group, id: FurnitureId, w: number, h: number, d: number, o?: { x?: number; y?: number; z?: number; upholstery?: string; turn?: number }): boolean;
  fitting(g: THREE.Group, id: ShopModelId, w: number, h: number, d: number, o?: { x?: number; y?: number; z?: number; keepAspect?: boolean; native?: boolean }): boolean;
  piece(g: THREE.Group, id: string, w: number, h: number, d: number, o?: { x?: number; y?: number; z?: number; keepAspect?: boolean; turn?: number; paint?: string }): boolean;
  gym(g: THREE.Group, id: GymModelId, w: number, h: number, d: number, o?: { x?: number; y?: number; z?: number; keepAspect?: boolean; turn?: number }): boolean;
  approvedGymProp(g: THREE.Group, item: string): boolean;
  car(g: THREE.Group, W: number, D: number, colour: string, home: boolean): void;
  rouletteMat(): THREE.Material;
  layoutTexture(): THREE.CanvasTexture;
}

/** The prop being built: its group (already placed at the prop), its full and half size, colour and shorthands. */
export interface PropBuild {
  p: PropDef;
  g: THREE.Group;
  W: number;
  D: number;
  hx: number;
  hz: number;
  c: PropDef['colour'];
  /** A box in the prop's group (casts a shadow unless told not to). */
  B: (w: number, h: number, d: number, x: number, y: number, z: number, m: THREE.Material, cast?: boolean) => THREE.Mesh;
  /** A cylinder in the prop's group. */
  C: (r0: number, r1: number, h: number, x: number, y: number, z: number, m: THREE.Material, seg?: number) => THREE.Mesh;
}
