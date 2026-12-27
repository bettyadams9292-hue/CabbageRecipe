/**
 * Props built in code: home, the basement and the garage: the bed, wardrobe and desk, sofa and telly, the kitchen, the bathroom, the home gym and workshop, the stairs, the grow and the business terminal.
 * Moved out of LevelView.buildProp unchanged; LevelView hands each builder its helpers (`view`, a PropKit) and the prop
 * being built. Each builder answers whether the kind was one of its own.
 */
import * as THREE from 'three';
import { woodFloorTexture } from '../../levelTextures';
import { doorPiece } from '../DoorLibrary';
import { type HydroModelId, hydroPiece, hydroReady } from '../HydroLibrary';
import { approvedAt } from '../approvedFit';
import { biscuitTin } from '../biscuitTin';
import type { PropBuild, PropKit } from './kit';

export function buildHomeProp(view: PropKit, { p, g, W, D, hx, c, B, C }: PropBuild): boolean {
    switch (p.kind) {
      // ---- home ----
      case 'bed': {
        if (view.fit(g, 'bedDouble', W, 0.75, D)) break;
        B(W, 0.4, D, 0, 0.2, 0, view.mat('#4a3a2a', 0.8));
        B(W - 0.05, 0.2, D - 0.05, 0, 0.5, 0, view.mat('#e8e4d8', 1));
        B(W - 0.06, 0.08, D * 0.65, 0, 0.62, D * 0.15, view.mat('#2a4a7a', 1));
        B(W * 0.7, 0.12, 0.35, 0, 0.64, -D / 2 + 0.25, view.mat('#f4f0e8', 1));
        B(W, 0.9, 0.06, 0, 0.45, -D / 2, view.mat('#4a3a2a', 0.8));
        break;
      }
      case 'wardrobe': {
        if (view.fit(g, 'bookcaseClosedDoors', W, 2.1, D)) break;
        const wood = view.mat('#7a5a3a', 0.7);
        B(W, 2.1, D, 0, 1.05, 0, wood);
        B(0.02, 1.9, 0.01, 0, 1.05, D / 2 + 0.005, view.mat('#2a1a0a'), false);
        for (const dx of [-0.08, 0.08]) B(0.03, 0.15, 0.04, dx, 1.1, D / 2 + 0.02, view.mat('#c9a227', 0.3, 0.8), false);
        break;
      }
      case 'desk': {
        // The biscuit tin (your savings) at the left end of the desktop, turned a little as if just put down.
        const tin = (y: number) => {
          const t = biscuitTin(p.item);
          if (!t) return false;
          t.position.set(-W / 2 + 0.22, y, 0.02);
          t.rotation.y = 0.12;
          g.add(t);
          return true;
        };
        if (view.fit(g, 'desk', W, 0.78, D)) {
          view.fit(g, 'laptop', 0.4, 0.25, 0.3, { x: 0.02, y: 0.78 });
          view.fit(g, 'lampRoundTable', 0.2, 0.42, 0.2, { x: W / 2 - 0.2, y: 0.78 });
          tin(0.78);
          break;
        }
        const wood = view.mat('#9a7a5a', 0.7);
        B(W, 0.05, D, 0, 0.75, 0, wood);
        for (const dx of [-W / 2 + 0.04, W / 2 - 0.04]) B(0.05, 0.75, D, dx, 0.375, 0, wood);
        // Biscuit tin and lamp.
        if (!tin(0.775)) C(0.13, 0.13, 0.12, -0.2, 0.84, 0.05, view.mat('#1d4a8a', 0.3, 0.6));
        B(0.05, 0.4, 0.05, 0.4, 0.97, -0.1, view.mat('#222', 0.5));
        B(0.2, 0.12, 0.2, 0.4, 1.2, -0.05, view.mat('#f0e0b0', 0.6, 0, { emissive: 0xffd080, emissiveIntensity: 0.8 }), false);
        break;
      }
      case 'sofa': {
        if (view.fit(g, 'loungeSofa', p.turned ? D : W, 0.85, p.turned ? W : D, { upholstery: c ?? '#4a5a3a', turn: p.turned ? Math.PI / 2 : 0 })) break;
        const fabric = view.mat(c ?? '#4a5a3a', 1);
        B(W, 0.42, D, 0, 0.21, 0, fabric);
        if (p.turned) {
          // Back against the wall on the left, arms at each end, facing into the room.
          B(0.22, 0.5, D, -W / 2 + 0.11, 0.6, 0, fabric);
          for (const dz of [-D / 2 + 0.1, D / 2 - 0.1]) B(W, 0.62, 0.2, 0, 0.31, dz, fabric);
          B(W * 0.5, 0.12, D * 0.35, 0.05, 0.48, -D * 0.2, view.mat('#c9a227', 1), false);
        } else {
          B(W, 0.5, 0.22, 0, 0.6, D / 2 - 0.11, fabric);
          for (const dx of [-W / 2 + 0.1, W / 2 - 0.1]) B(0.2, 0.62, D, dx, 0.31, 0, fabric);
        }
        break;
      }
      case 'tv': {
        if (view.fit(g, 'cabinetTelevision', W, 0.5, D)) {
          view.fit(g, 'televisionModern', W * 1.05, 0.72, 0.12, { y: 0.5 });
          break;
        }
        B(W, 0.45, D, 0, 0.22, 0, view.mat('#2a2a2a', 0.6));
        B(W * 1.1, 0.7, 0.05, 0, 0.85, 0, view.mat('#0a0a0a', 0.2, 0.5));
        B(W * 1.05, 0.64, 0.01, 0, 0.85, 0.03, view.mat('#0a0e18', 0.1, 0, { emissive: 0x3a6aff, emissiveIntensity: 0.6 }), false);
        break;
      }
      case 'table': {
        // The house phone (the approved black desk telephone) sits on the table the phone station is at, the
        // handset towards you, a little to one side.
        if ((view.level.stations ?? []).some((st) => st.id === 'contacts' && Math.abs(st.x - p.x) < 0.4)) {
          const tel = approvedAt('blackDeskTelephone');
          if (tel) {
            tel.position.set(0.12, 0.765, 0.02);
            tel.rotation.y = -0.18;
            g.add(tel);
          }
        }
        if (view.fit(g, 'table', W, 0.76, D)) break;
        const wood = view.mat('#8a6a4a', 0.7);
        B(W, 0.05, D, 0, 0.74, 0, wood);
        for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) for (const dz of [-D / 2 + 0.05, D / 2 - 0.05]) B(0.05, 0.74, 0.05, dx, 0.37, dz, wood, false);
        break;
      }
      case 'fridge': {
        if (view.fit(g, 'kitchenFridgeLarge', W, 1.8, D)) break;
        B(W, 1.8, D, 0, 0.9, 0, view.mat('#e8e8e4', 0.3, 0.1));
        B(0.03, 0.4, 0.04, W / 2 - 0.08, 1.2, D / 2 + 0.02, view.mat('#888', 0.3, 0.8), false);
        B(W - 0.02, 0.01, 0.01, 0, 1.15, D / 2 + 0.005, view.mat('#aaa'), false);
        break;
      }
      case 'cooker':
        if (view.fit(g, 'kitchenStove', W, 0.92, D)) break;
        B(W, 0.9, D, 0, 0.45, 0, view.mat('#e8e8e4', 0.3, 0.2));
        break;
      case 'counter': {
        if (view.fit(g, 'kitchenCabinet', W * 0.4, 0.92, D, { x: -W * 0.3 }) && view.fit(g, 'kitchenSink', W * 0.3, 0.92, D, { x: W * 0.05 }) && view.fit(g, 'kitchenStove', W * 0.3, 0.92, D, { x: W * 0.35 })) {
          view.fit(g, 'kitchenMicrowave', 0.45, 0.28, 0.32, { x: -W * 0.3, y: 0.92 });
          break;
        }
        B(W, 0.88, D, 0, 0.44, 0, view.mat('#e8e4d8', 0.6));
        B(W + 0.04, 0.05, D + 0.04, 0, 0.9, 0, view.mat('#3a3a38', 0.3));
        // Hob, sink, kettle.
        B(0.55, 0.01, 0.45, -W / 2 + 0.45, 0.93, 0, view.mat('#111', 0.2));
        B(0.5, 0.02, 0.38, W / 2 - 0.5, 0.92, 0, view.mat('#aab', 0.2, 0.9));
        C(0.09, 0.1, 0.22, 0.1, 1.03, -0.05, view.mat('#c0c0c0', 0.3, 0.8), 12);
        break;
      }
      case 'weights': {
        const steel = view.mat('#2a2a2a', 0.5, 0.7);
        B(W, 0.4, D, 0, 0.2, 0, view.mat('#1a1a1a', 0.8));
        for (const dx of [-W / 2 + 0.1, W / 2 - 0.1]) B(0.06, 1.2, 0.06, dx, 0.6, -D / 2 + 0.1, steel);
        const bar = C(0.02, 0.02, W + 0.4, 0, 1.15, -D / 2 + 0.1, view.mat('#c0c0c0', 0.2, 0.9), 8);
        bar.rotation.z = Math.PI / 2;
        for (const dx of [-W / 2 - 0.05, W / 2 + 0.05]) {
          const pl = C(0.22, 0.22, 0.06, dx, 1.15, -D / 2 + 0.1, steel);
          pl.rotation.z = Math.PI / 2;
        }
        break;
      }
      case 'bag': {
        // The standing punch bag (LowPoly Gym Assets).
        if (view.gym(g, 'punch_bag', hx * 2, 1.9, hx * 2, { keepAspect: true })) break;
        C(hx, hx, 1.1, 0, 1.1, 0, view.mat('#7a1a1a', 0.7));
        C(0.01, 0.01, 0.9, 0, 2.1, 0, view.mat('#888', 0.3, 0.9), 6);
        break;
      }
      case 'rack': {
        B(W, 1.0, D, 0, 0.5, 0, view.mat('#2a2a2a', 0.6, 0.6));
        for (let i = 0; i < 5; i++) C(0.07, 0.07, 0.14, -W / 2 + 0.2 + i * 0.3, 0.75, 0, view.mat('#1a1a1a', 0.5, 0.7), 10).rotation.z = Math.PI / 2;
        break;
      }
      case 'workbench': {
        if (view.fitting(g, 'workbench', W, 2.0, D)) break;
        const wood = view.mat('#8a6a3a', 0.85);
        B(W, 0.08, D, 0, 0.9, 0, wood);
        for (const dx of [-W / 2 + 0.06, W / 2 - 0.06]) B(0.08, 0.9, D - 0.1, dx, 0.45, 0, wood);
        B(W, 1.0, 0.04, 0, 1.6, -D / 2, view.mat('#5a4a3a', 0.9)); // pegboard
        for (let i = 0; i < 5; i++) B(0.04, 0.25, 0.03, -W / 2 + 0.3 + i * 0.35, 1.6, -D / 2 + 0.04, view.mat('#9aa', 0.4, 0.8), false);
        break;
      }
      case 'shelves': {
        if (view.piece(g, 'cafe/wire-shelving-rack', W, 1.9, D)) {
          for (let i = 0; i < 6; i++) B(0.3, 0.25, 0.3, -W / 2 + 0.25 + (i % 3) * 0.5, 0.55 + Math.floor(i / 3) * 0.5 + 0.125, 0, view.mat(['#a87a4a', '#3a5a8a', '#8a2a2a'][i % 3], 0.9), false);
          break;
        }
        const m = view.mat('#5a5e64', 0.6, 0.6);
        for (let i = 0; i < 4; i++) B(W, 0.03, D, 0, 0.3 + i * 0.5, 0, m);
        for (const dx of [-W / 2, W / 2]) B(0.04, 1.9, D, dx, 0.95, 0, m);
        for (let i = 0; i < 6; i++) B(0.3, 0.25, 0.3, -W / 2 + 0.25 + (i % 3) * 0.5, 0.45 + Math.floor(i / 3) * 0.5, 0, view.mat(['#a87a4a', '#3a5a8a', '#8a2a2a'][i % 3], 0.9), false);
        break;
      }
      case 'chest': {
        // The stash: a safe from the approved expansion, its size set by how much the stash holds.
        if (p.item?.startsWith('safe')) {
          const safe = approvedAt(p.item, { scale: p.scale ?? 1 });
          if (safe) {
            g.add(safe);
            break;
          }
        }
        // Ottoman storage chest: wood with iron straps and a brass lock.
        const wood = new THREE.MeshStandardMaterial({ map: woodFloorTexture(1, 0.5), color: 0x8a5a32, roughness: 0.6 });
        B(W, 0.55, D, 0, 0.3, 0, wood);
        const lid = B(W + 0.04, 0.12, D + 0.04, 0, 0.64, 0, wood);
        lid.castShadow = true;
        for (const dx of [-W / 3, W / 3]) B(0.06, 0.68, D + 0.06, dx, 0.34, 0, view.mat('#2a2a2a', 0.5, 0.7), false);
        B(0.12, 0.14, 0.03, 0, 0.5, D / 2 + 0.03, view.mat('#c9a227', 0.25, 0.9), false);
        break;
      }
      case 'bath': {
        if (view.fit(g, 'bathtub', W, 0.6, D)) break;
        const white = view.mat('#f4f2ec', 0.25);
        B(W, 0.55, D, 0, 0.28, 0, white);
        B(W - 0.14, 0.04, D - 0.12, 0, 0.53, 0, view.mat('#a8c8d8', 0.05, 0.1, { emissive: 0x2a4a5a, emissiveIntensity: 0.2 }), false);
        B(W, 0.04, 0.03, 0, 0.3, D / 2 + 0.01, view.mat('#e8e4dc', 0.3), false);
        C(0.02, 0.02, 0.22, W / 2 - 0.15, 0.68, -D / 2 + 0.06, view.mat('#d8d8d8', 0.15, 1), 8);
        // Shower over the bath: rail and curtain.
        B(0.02, 0.02, D, -W / 2 + 0.05, 2.0, 0, view.mat('#d8d8d8', 0.15, 1), false);
        B(0.02, 1.3, D * 0.8, -W / 2 + 0.06, 1.35, 0.05, view.mat('#e8f0f4', 1, 0, { transparent: true, opacity: 0.8 }), false);
        C(0.07, 0.07, 0.02, -W / 2 + 0.3, 1.9, -D / 2 + 0.05, view.mat('#d8d8d8', 0.15, 1), 12);
        break;
      }
      case 'toilet': {
        if (view.fit(g, 'toilet', W, 0.8, D)) break;
        const white = view.mat('#f4f2ec', 0.25);
        B(W * 0.8, 0.4, D * 0.7, 0, 0.2, 0.05, white);
        B(W, 0.06, D * 0.85, 0, 0.42, 0.06, white);
        B(W * 1.3, 0.38, 0.18, 0, 0.62, -D / 2 + 0.09, white);
        B(0.06, 0.02, 0.03, 0.06, 0.8, -D / 2 + 0.1, view.mat('#d8d8d8', 0.15, 1), false);
        break;
      }
      case 'basin': {
        const white = view.mat('#f4f2ec', 0.25);
        C(0.07, 0.09, 0.78, 0, 0.39, -0.02, white, 12);
        B(W, 0.14, D, 0, 0.84, 0, white);
        B(W - 0.1, 0.02, D - 0.1, 0, 0.91, 0.02, view.mat('#a8c8d8', 0.05, 0.1), false);
        C(0.015, 0.015, 0.14, 0, 0.98, -D / 2 + 0.05, view.mat('#d8d8d8', 0.15, 1), 8);
        break;
      }
      case 'computer_desk': {
        const wood = view.mat('#3a2a1e', 0.5);
        B(W, 0.05, D, 0, 0.75, 0, wood);
        for (const dx of [-W / 2 + 0.04, W / 2 - 0.04]) B(0.05, 0.75, D - 0.04, dx, 0.375, 0, view.mat('#1a1a1c', 0.4, 0.4));
        // Monitor, keyboard, mouse, a tower, a lamp: obviously the computer.
        B(0.62, 0.38, 0.03, -0.05, 1.1, -D / 2 + 0.12, view.mat('#111', 0.3, 0.3), false);
        B(0.58, 0.34, 0.01, -0.05, 1.1, -D / 2 + 0.14, view.mat('#0a1220', 0.2, 0, { emissive: 0x4a8aff, emissiveIntensity: 0.75 }), false);
        B(0.06, 0.14, 0.06, -0.05, 0.85, -D / 2 + 0.12, view.mat('#111', 0.3, 0.3), false);
        B(0.42, 0.02, 0.14, -0.05, 0.785, 0.06, view.mat('#1a1a1c', 0.5), false);
        B(0.06, 0.02, 0.1, 0.25, 0.785, 0.08, view.mat('#1a1a1c', 0.5), false);
        B(0.2, 0.42, 0.42, W / 2 - 0.16, 0.21, 0, view.mat('#1a1a1c', 0.4, 0.3));
        B(0.01, 0.08, 0.02, W / 2 - 0.06, 0.36, 0.2, view.mat('#40ff90', 0.3, 0, { emissive: 0x40ff90, emissiveIntensity: 1.2 }), false);
        C(0.18, 0.2, 0.06, -0.05, 0.5, D / 2 + 0.3, view.mat('#1a1a1c', 0.8), 14);
        C(0.03, 0.03, 0.45, -0.05, 0.22, D / 2 + 0.3, view.mat('#2a2a2e', 0.4, 0.6), 8);
        break;
      }
      case 'staircase': {
        // A flight of stairs up to the landing against the back wall, with a banister along the open side.
        const tread = view.mat(c ?? '#8a6040', 0.55);
        const riser = view.mat('#f0ece2', 0.7);
        const steps = 12;
        for (let i = 0; i < steps; i++) {
          const x = -W / 2 + (W / steps) * (i + 0.5);
          B(W / steps + 0.01, 0.04, D, x, 0.21 * (i + 1), 0, tread, false);
          B(0.02, 0.21, D, x - W / steps / 2, 0.21 * (i + 0.5), 0, riser, false);
        }
        // Stringer and the wall it's against.
        const string = new THREE.Mesh(new THREE.BoxGeometry(Math.hypot(W, 2.52), 0.22, 0.05), riser);
        string.rotation.z = Math.atan2(2.52, W);
        string.position.set(0, 1.2, D / 2);
        g.add(string);
        const rail = view.mat('#3a2416', 0.4);
        const bar = new THREE.Mesh(new THREE.BoxGeometry(Math.hypot(W, 2.52), 0.06, 0.06), rail);
        bar.rotation.z = Math.atan2(2.52, W);
        bar.position.set(0, 2.15, D / 2);
        g.add(bar);
        for (let i = 0; i <= steps; i += 2) B(0.03, 0.9, 0.03, -W / 2 + (W / steps) * i, 0.21 * i + 0.45, D / 2, riser, false);
        B(0.12, 1.2, 0.12, -W / 2, 0.6, D / 2, rail);
        break;
      }
      case 'stairwell': {
        // A hole in the garage floor with a steel balustrade, and stairs dropping away to the back.
        const concrete = view.mat('#8a8884', 0.9);
        const n = 8;
        for (let i = 0; i < n; i++) {
          const d = (D * 0.9) / n;
          B(W - 0.1, 0.05, d + 0.02, 0, -0.18 * (i + 1), D / 2 - 0.05 - d * (i + 0.5), concrete, false);
          B(W - 0.1, 0.18, 0.02, 0, -0.18 * (i + 0.5), D / 2 - 0.05 - d * i, view.mat('#6a6864', 0.95), false);
        }
        // Side walls of the stairwell going down.
        for (const dx of [-W / 2, W / 2]) B(0.05, 1.5, D, dx, -0.75, 0, view.mat('#6a6864', 0.95), false);
        // Hazard nosing, rail and posts.
        B(W, 0.03, 0.06, 0, 0.015, D / 2 - 0.03, view.mat('#e8c020', 0.6, 0, { emissive: 0x5a4a00, emissiveIntensity: 0.3 }), false);
        const rail = view.mat('#c8c8c8', 0.25, 0.85);
        for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) {
          for (const dz of [-D / 2 + 0.05, 0, D / 2 - 0.15]) C(0.02, 0.02, 1.0, dx, 0.5, dz, rail, 8);
          B(0.04, 0.04, D - 0.1, dx, 1.0, -0.05, rail, false);
          B(0.02, 0.02, D - 0.1, dx, 0.5, -0.05, rail, false);
        }
        B(W - 0.06, 0.04, 0.04, 0, 1.0, -D / 2 + 0.05, rail, false);
        // A warm light down the well.
        const glow = view.mat('#fff4d8', 0.3, 0, { emissive: 0xffd8a0, emissiveIntensity: 1.2 });
        B(0.3, 0.06, 0.1, 0, -1.0, -D / 2 + 0.06, glow, false);
        break;
      }
      case 'hydro_prop': {
        // Hydroponics dressing (HydroLibrary), at its real size; nothing until the pack loads.
        const m = hydroPiece((p.item ?? 'cannabis_plant') as HydroModelId, 0, 0, 0, { native: true, turn: -(p.rot ?? 0) * (Math.PI / 2) });
        if (m) g.add(m);
        break;
      }
      case 'basement_stairs': {
        // Timber stairs coming down the left wall, with a handrail and the door at the top.
        const tread = view.mat('#7a5a3a', 0.7);
        const n = 9;
        const rise = 0.18;
        for (let i = 0; i < n; i++) {
          const y = 0.18 + i * rise;
          B(W, 0.05, D / n + 0.05, 0, y, D / 2 - (i + 0.5) * (D / n), tread);
          B(W, 0.18, 0.02, 0, y - 0.1, D / 2 - i * (D / n), view.mat('#5a4028', 0.8), false);
        }
        for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) {
          const stringer = B(0.05, 0.3, Math.hypot(D, n * rise), dx, (n * rise) / 2 + 0.05, 0, view.mat('#5a4028', 0.8));
          stringer.rotation.x = Math.atan2(n * rise, D); // low at the front, up to the door at the back
        }
        const rail = B(0.05, 0.05, Math.hypot(D, n * rise), W / 2 + 0.05, (n * rise) / 2 + 0.95, 0, view.mat('#2a2a2e', 0.4, 0.6), false);
        rail.rotation.x = Math.atan2(n * rise, D);
        const steelDoor = view.level.facades[0]?.flags?.includes('security_door');
        // The door at the top: a worn timber door, or the steel one once it's fitted.
        const top = steelDoor ? null : doorPiece('stairs', 4242, 1.0, 2.1);
        if (top) {
          top.position.set(p.x, n * rise + 0.05, view.back + 0.02);
          view.group.add(top);
        } else {
          view.box(0.95, 2.05, 0.08, p.x, n * rise + 1.1, view.back + 0.06, steelDoor ? view.mat('#4a5058', 0.35, 0.8) : view.mat('#6a5038', 0.7), false);
          if (steelDoor) for (const y of [0.5, 1.0, 1.5]) view.box(0.9, 0.04, 0.03, p.x, n * rise + 0.1 + y, view.back + 0.11, view.mat('#2a2e34', 0.4, 0.8), false);
        }
        break;
      }
      case 'terminal_desk': {
        const pro = view.level.facades[0]?.flags?.some((f) => f === 'tier3' || f === 'lounge');
        B(W, 0.05, D, 0, 0.76, 0, view.mat(pro ? '#2a2a2e' : '#8a6a4a', 0.5));
        for (const dx of [-W / 2 + 0.04, W / 2 - 0.04]) B(0.05, 0.76, D - 0.04, dx, 0.38, 0, view.mat('#2a2a2e', 0.5, 0.4));
        // Laptop (or a pro monitor bank), always lit: it's the way in.
        B(0.36, 0.02, 0.25, -0.1, 0.795, 0.02, view.mat('#2a2a2e', 0.3, 0.5), false);
        const screen = B(0.36, 0.24, 0.015, -0.1, 0.92, -0.1, view.mat('#0a1018', 0.2, 0, { emissive: 0x40ff90, emissiveIntensity: 0.7 }), false);
        screen.rotation.x = -0.2;
        if (pro) for (const dx of [-0.45, 0.35]) B(0.4, 0.26, 0.03, dx, 1.12, -D / 2 + 0.05, view.mat('#0a1018', 0.2, 0, { emissive: 0x3a6aff, emissiveIntensity: 0.6 }), false);
        C(0.2, 0.22, 0.08, 0.1, 0.5, D / 2 + 0.25, view.mat('#1a1a1c', 0.8), 14);
        C(0.03, 0.03, 0.45, 0.1, 0.22, D / 2 + 0.25, view.mat('#2a2a2e', 0.4, 0.6), 8);
        break;
      }
      case 'grow_shelf': {
        // B&THC' shelving, stocked with the hydroponics pack's kit (room kit or lighting, air and nutrients).
        if (hydroReady() && view.fitting(g, 'grow_shelf', W, 2.0, D)) {
          const stock: HydroModelId[][] = p.label === 'environment'
            ? [['water_pump', 'water_pump', 'fan', 'fan'], ['nutrient_bottles', 'nutrient_bottles', 'nutrient_bottles', 'ph_meter', 'ph_meter'], ['grow_light', 'grow_light'], ['nutrient_bottles', 'watering_can', 'nutrient_bottles']]
            : [['dwc_bucket', 'dwc_bucket', 'reservoir'], ['seedling_tray', 'seedling_tray', 'seedling_tray'], ['cannabis_plant', 'cannabis_plant', 'cannabis_plant', 'cannabis_plant'], ['harvest_crate', 'watering_can', 'strawberry_planter']];
          stock.forEach((row, l) => {
            const y = 0.12 + l * 0.48 + 0.0125;
            const slot = (W - 0.12) / row.length;
            row.forEach((id, k) => {
              const m = hydroPiece(id, slot - 0.06, 0.42, D - 0.08, { keepAspect: true });
              if (!m) return;
              m.position.set(-W / 2 + 0.06 + slot * (k + 0.5), y, 0.02);
              g.add(m);
            });
          });
          break;
        }
        const H = 2.0;
        for (const dx of [-W / 2 + 0.03, W / 2 - 0.03]) B(0.04, H, D, dx, H / 2, 0, view.mat('#e8ece8', 0.4, 0.3));
        B(W, H, 0.02, 0, H / 2, -D / 2 + 0.01, view.mat('#2a8a3a', 0.8), false);
        const cols = p.label === 'environment' ? ['#1a1a1c', '#c8ccd0', '#2a2a2e', '#e8e4dc'] : ['#1a1a1c', '#2a8a3a', '#e8e4dc', '#c8a870'];
        for (let l = 0; l < 4; l++) {
          const y = 0.12 + l * 0.48;
          B(W, 0.03, D, 0, y, 0, view.mat('#e8ece8', 0.4, 0.3), false);
          for (let k = 0; k < 4; k++) {
            const bw = 0.32 + (k % 2) * 0.08;
            B(bw, 0.3 - (k % 3) * 0.05, D - 0.08, -W / 2 + 0.25 + k * (W - 0.4) / 3.5, y + 0.17, 0, view.mat(cols[(k + l) % cols.length], 0.6));
          }
          // Price strip.
          B(W, 0.04, 0.01, 0, y - 0.02, D / 2 + 0.005, view.mat('#ffd23d', 0.6, 0, { emissive: 0x7a6a10, emissiveIntensity: 0.3 }), false);
        }
        break;
      }
      case 'bike_stand': {
        B(W, 0.12, D, 0, 0.06, 0, view.mat('#1a1a1c', 0.4, 0.5));
        B(W - 0.08, 0.02, D - 0.08, 0, 0.13, 0, view.mat('#e86a10', 0.5, 0, { emissive: 0xe86a10, emissiveIntensity: 0.25 }), false);
        break;
      }
      default:
        return false;
    }
    return true;
}
