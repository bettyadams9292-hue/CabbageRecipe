/**
 * Props built in code: street furniture, vehicles and what lies about outside: bins, skips, cars and vans, phone boxes, bus stops, benches, barriers, lamps, bollards, the market, the docks, the shopping centre, cash machines and bank fronts.
 * Moved out of LevelView.buildProp unchanged; LevelView hands each builder its helpers (`view`, a PropKit) and the prop
 * being built. Each builder answers whether the kind was one of its own.
 */
import { orSongPoster, spotKey } from '../../songPosters';
import * as THREE from 'three';
import { bankOf } from '../../../money/atm';
import { concreteTexture, corrugatedTexture, posterTexture, signTexture } from '../../levelTextures';
import { produceHeap, type ProduceId } from '../KenneyLibrary';
import { fittedProp } from '../PropLibrary';
import { type SecurityModelId, securityPiece } from '../SecurityLibrary';
import { buildCar } from '../../street/carModel';
import type { PropBuild, PropKit } from './kit';

export function buildStreetProp(view: PropKit, { p, g, W, D, hx, hz, c, B, C }: PropBuild): boolean {
    switch (p.kind) {
      case 'bin': {
        const m = view.mat(c ?? '#1b1d22', 0.55);
        B(W, 1.0, D, 0, 0.55, 0, m);
        B(W + 0.04, 0.06, D + 0.06, 0, 1.08, 0, m);
        break;
      }
      case 'skip': {
        const m = view.mat(c ?? '#d6a21a', 0.6, 0.3);
        const s = B(W, 1.1, D, 0, 0.55, 0, m);
        s.scale.set(1, 1, 1);
        B(W - 0.3, 0.3, D - 0.2, 0, 1.15, 0, view.mat('#4a4038', 1));
        break;
      }
      case 'car':
      case 'homecar':
      {
        const colour = c ?? (p.kind === 'homecar' ? '#2a4a6a' : ['#1f2a44', '#6b6b70', '#2a2a2a', '#8a8a82'][Math.floor(view.rnd() * 4)]);
        if (view.streetPass) {
          const car = buildCar(W, D, colour, p.kind === 'homecar');
          g.add(car);
          if (p.z > 0.6) view.foreCars.push({ car, x: p.x, z: p.z, hx, hz });
        } else view.car(g, W, D, colour, p.kind === 'homecar');
        break;
      }
      case 'van': {
        const paint = view.mat(c ?? '#e8e8e2', 0.35, 0.4);
        B(W, 1.9, D, 0, 1.25, 0, paint);
        B(0.9, 1.2, D - 0.1, W / 2 - 0.45, 1.0, 0, view.mat('#0a0d12', 0.1, 0.8), false);
        for (const dx of [-W / 2 + 0.8, W / 2 - 0.9]) for (const dz of [-D / 2 + 0.1, D / 2 - 0.1]) {
          const t = C(0.36, 0.36, 0.25, dx, 0.36, dz, view.mat('#0b0b0b', 0.9));
          t.rotation.x = Math.PI / 2;
        }
        break;
      }
      case 'phonebox': {
        const red = view.mat('#b3121b', 0.35, 0.1);
        B(W, 2.4, D, 0, 1.2, 0, red);
        B(W - 0.15, 1.6, D + 0.01, 0, 1.25, 0, view.mat('#1a1a1a', 0.1, 0.5, { emissive: 0xfff0c0, emissiveIntensity: 0.25 }), false);
        B(W + 0.06, 0.12, D + 0.06, 0, 2.46, 0, red);
        const t = signTexture('TELEPHONE', '#111', '#fff', { w: 512, h: 96 });
        const sign = new THREE.Mesh(new THREE.PlaneGeometry(W - 0.15, 0.18), new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.6 }));
        sign.position.set(0, 2.25, D / 2 + 0.01);
        g.add(sign);
        break;
      }
      case 'busstop': {
        const steel = view.mat('#2b2e33', 0.4, 0.7);
        for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) B(0.08, 2.4, 0.08, dx, 1.2, 0, steel);
        B(W, 0.08, D + 0.5, 0, 2.42, 0.2, steel);
        const glass = new THREE.MeshStandardMaterial({ color: 0x9ab0c0, roughness: 0.05, metalness: 0.2, transparent: true, opacity: 0.25 });
        B(W - 0.1, 2.0, 0.03, 0, 1.2, -D / 2 + 0.05, glass, false);
        // The ad panel: mostly a CaliLabs FM release poster (render/songPosters.ts).
        const ad = orSongPoster(posterTexture(view.rnd), spotKey(view.level.id, p.x, 1), 'tall', 0.85);
        B(1.2, 1.7, 0.06, W / 2 - 0.7, 1.3, -D / 2 + 0.09, new THREE.MeshStandardMaterial({ map: ad, emissive: 0xffffff, emissiveMap: ad, emissiveIntensity: 0.5 }), false);
        B(1.6, 0.06, 0.3, -0.4, 0.55, -D / 2 + 0.25, steel);
        break;
      }
      case 'bench': {
        const wood = view.mat('#6a4a2a', 0.8);
        B(W, 0.06, D, 0, 0.48, 0, wood);
        B(W, 0.4, 0.05, 0, 0.75, -D / 2 + 0.03, wood);
        for (const dx of [-W / 2 + 0.15, W / 2 - 0.15]) B(0.06, 0.48, D, dx, 0.24, 0, view.mat('#1a1a1a', 0.4, 0.7));
        break;
      }
      case 'barrier': {
        const steel = view.mat('#9aa0a6', 0.4, 0.8);
        B(W, 0.05, 0.05, 0, 1.05, 0, steel);
        B(W, 0.05, 0.05, 0, 0.2, 0, steel);
        for (let x = -W / 2 + 0.05; x <= W / 2; x += 0.15) B(0.025, 0.85, 0.025, x, 0.62, 0, steel, false);
        for (const dx of [-W / 2 + 0.1, W / 2 - 0.1]) B(0.05, 0.05, D * 2, dx, 0.03, 0, steel);
        break;
      }
      case 'pallets': {
        const wood = view.mat('#a8865a', 0.95);
        for (let i = 0; i < 4; i++) B(W, 0.14, D, 0, 0.07 + i * 0.15, 0, wood);
        break;
      }
      case 'crates': {
        const wood = view.mat(c ?? '#8a6a3a', 0.9);
        B(W, 0.9, D, 0, 0.45, 0, wood);
        B(W * 0.8, 0.6, D * 0.8, 0.05, 1.2, 0, wood);
        break;
      }
      case 'drum': {
        const m = view.mat(c ?? ['#2a4a7a', '#7a2a1a', '#3a5a3a'][Math.floor(view.rnd() * 3)], 0.5, 0.6);
        C(hx, hx, 0.9, 0, 0.45, 0, m);
        C(hx + 0.01, hx + 0.01, 0.04, 0, 0.3, 0, view.mat('#222', 0.5, 0.6));
        C(hx + 0.01, hx + 0.01, 0.04, 0, 0.6, 0, view.mat('#222', 0.5, 0.6));
        break;
      }
      case 'cone': {
        C(0.02, 0.17, 0.7, 0, 0.35, 0, view.mat('#ff5a1a', 0.6));
        C(0.09, 0.12, 0.12, 0, 0.4, 0, view.mat('#f0f0f0', 0.6));
        B(0.4, 0.04, 0.4, 0, 0.02, 0, view.mat('#1a1a1a', 0.8));
        break;
      }
      case 'trolley': {
        const wire = view.mat('#b0b4b8', 0.3, 0.9);
        // Basket: a grille of thin bars, with a handle and four legs on castors.
        for (let x = -W / 2; x <= W / 2 + 0.001; x += W / 6) {
          B(0.012, 0.45, 0.012, x, 0.8, -D / 2, wire, false);
          B(0.012, 0.45, 0.012, x, 0.8, D / 2, wire, false);
        }
        for (let z = -D / 2; z <= D / 2 + 0.001; z += D / 4) {
          B(0.012, 0.45, 0.012, -W / 2, 0.8, z, wire, false);
          B(0.012, 0.45, 0.012, W / 2, 0.8, z, wire, false);
        }
        for (const y of [0.58, 0.8, 1.02]) {
          B(W, 0.012, 0.012, 0, y, -D / 2, wire, false);
          B(W, 0.012, 0.012, 0, y, D / 2, wire, false);
          B(0.012, 0.012, D, -W / 2, y, 0, wire, false);
          B(0.012, 0.012, D, W / 2, y, 0, wire, false);
        }
        B(W, 0.012, D, 0, 0.58, 0, wire, false);
        B(0.05, 0.05, D + 0.1, -W / 2 - 0.08, 1.08, 0, view.mat('#2a5ad6', 0.5), false);
        for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) for (const dz of [-D / 2 + 0.05, D / 2 - 0.05]) {
          B(0.025, 0.5, 0.025, dx, 0.3, dz, wire, false);
          C(0.045, 0.045, 0.03, dx, 0.05, dz, view.mat('#111', 0.8), 10).rotation.x = Math.PI / 2;
        }
        break;
      }
      case 'postbox': {
        const red = view.mat('#b3121b', 0.35, 0.1);
        C(hx, hx, 1.25, 0, 0.77, 0, red, 20);
        C(hx + 0.03, hx + 0.03, 0.15, 0, 0.075, 0, view.mat('#0e0e0e', 0.6));
        const cap = new THREE.Mesh(new THREE.SphereGeometry(hx + 0.02, 20, 10, 0, Math.PI * 2, 0, Math.PI / 2), red);
        cap.position.y = 1.4;
        g.add(cap);
        B(0.26, 0.04, 0.02, 0, 1.15, hx, view.mat('#0e0e0e', 0.6), false);
        break;
      }
      case 'bollard': {
        C(0.1, 0.12, 0.9, 0, 0.45, 0, view.mat('#111215', 0.4, 0.5));
        C(0.105, 0.105, 0.06, 0, 0.78, 0, view.mat('#d4af37', 0.4));
        break;
      }
      case 'planter': {
        B(W, 0.7, D, 0, 0.35, 0, view.mat('#6a6862', 0.95));
        const bush = new THREE.Mesh(new THREE.SphereGeometry(Math.min(hx, hz) * 1.1, 10, 8), view.mat('#2d5a2a', 0.9));
        bush.scale.set(hx / Math.min(hx, hz), 0.7, 1);
        bush.position.y = 0.85;
        bush.castShadow = true;
        g.add(bush);
        break;
      }
      case 'scrap': {
        const rust = view.mat('#6a3a1a', 0.8, 0.5);
        const steel = view.mat('#5a5e64', 0.6, 0.7);
        for (let i = 0; i < 9; i++) {
          const w = 0.4 + view.rnd() * 0.8;
          const h = 0.2 + view.rnd() * 0.5;
          const b = B(w, h, 0.3 + view.rnd() * 0.6, (view.rnd() - 0.5) * (W - w), h / 2 + (i > 5 ? 0.4 : 0), (view.rnd() - 0.5) * (D - 0.4), view.rnd() < 0.5 ? rust : steel);
          b.rotation.y = view.rnd() * 3;
        }
        // Old tyres.
        for (let i = 0; i < 2; i++) {
          const t = new THREE.Mesh(new THREE.TorusGeometry(0.3, 0.12, 8, 16), view.mat('#0b0b0b', 0.9));
          t.rotation.x = Math.PI / 2;
          t.position.set(-W / 2 + 0.4 + i * 0.6, 0.12, D / 2 - 0.35);
          g.add(t);
        }
        break;
      }
      case 'dumpster': {
        const model = fittedProp('dumpster', W, 1.35, D);
        if (model) {
          g.add(model);
          break;
        }
        const m = view.mat(c ?? '#2a5a3a', 0.6, 0.4);
        B(W, 1.2, D, 0, 0.7, 0, m);
        const lid = B(W, 0.06, D * 0.55, 0, 1.36, -D * 0.2, view.mat('#1a1a1a', 0.7));
        lid.rotation.x = -0.25;
        for (const dx of [-W / 2 + 0.15, W / 2 - 0.15]) for (const dz of [-D / 2 + 0.1, D / 2 - 0.1]) C(0.07, 0.07, 0.1, dx, 0.05, dz, view.mat('#111', 0.9), 10);
        B(W + 0.04, 0.06, 0.06, 0, 1.15, D / 2, view.mat('#555', 0.5, 0.6), false);
        break;
      }
      case 'rubbish_bags': {
        const m = view.mat('#111214', 0.25, 0.1);
        for (let i = 0; i < 4; i++) {
          const bag = new THREE.Mesh(new THREE.SphereGeometry(0.28, 10, 8), m);
          bag.scale.set(1, 0.85 + view.rnd() * 0.3, 1);
          bag.position.set((i - 1.5) * 0.28, 0.24 + (i === 2 ? 0.3 : 0), (view.rnd() - 0.5) * 0.3);
          bag.castShadow = true;
          g.add(bag);
        }
        break;
      }
      case 'cardboard': {
        const m = view.mat('#a8865a', 0.95);
        B(W, 0.5, D, 0, 0.25, 0, m);
        B(W * 0.7, 0.35, D * 0.7, 0.1, 0.68, 0, m);
        const flap = B(W * 0.7, 0.02, 0.3, 0.1, 0.88, D * 0.35, m, false);
        flap.rotation.x = 0.8;
        break;
      }
      case 'abandoned_car': {
        view.car(g, W, D, c ?? '#5a3a2a', false);
        // Burnt out: dark, windows gone, on its rims.
        g.traverse((o: THREE.Object3D) => {
          if (o instanceof THREE.Mesh && o.material instanceof THREE.MeshStandardMaterial && o.material.metalness > 0.6) o.material = view.mat('#2a2420', 1, 0.3);
        });
        g.position.y = -0.12;
        break;
      }
      case 'container': {
        const m = new THREE.MeshStandardMaterial({ map: corrugatedTexture(c ?? ['#b3121b', '#1f5a9a', '#2a6a3a', '#c97a1a'][Math.floor(view.rnd() * 4)], 6, 1), roughness: 0.6, metalness: 0.4 });
        B(W, 2.6, D, 0, 1.3, 0, m);
        for (const dx of [W / 2 - 0.02]) for (const dz of [-0.4, 0.4]) B(0.04, 2.4, 0.04, dx, 1.3, dz, view.mat('#2a2a2a', 0.5, 0.7), false);
        break;
      }
      case 'market_stall': {
        const wood = view.mat('#7a5a32', 0.8);
        B(W, 0.08, D, 0, 0.9, 0, wood);
        for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) for (const dz of [-D / 2 + 0.05, D / 2 - 0.05]) B(0.05, 2.2, 0.05, dx, 1.1, dz, view.mat('#5a5e64', 0.5, 0.6), false);
        const stripes = ['#b3121b', '#f0ece0'];
        for (let i = 0; i < 8; i++) {
          const s2 = B(W / 8, 0.04, D + 0.3, -W / 2 + W / 16 + (i * W) / 8, 2.2, 0, view.mat(c && i % 2 === 0 ? c : stripes[i % 2], 0.9), false);
          s2.rotation.x = 0.15;
        }
        // Produce heaped in crates (Kenney's food kit), a different stall mix each time.
        const mixes: ProduceId[][] = [
          ['apple', 'orange', 'banana', 'pear', 'lemon', 'grapes'],
          ['tomato', 'carrot', 'onion', 'paprika', 'broccoli', 'cabbage', 'mushroom', 'leek'],
          ['bread', 'loaf', 'loaf-round', 'croissant'],
          ['fish', 'meat-raw', 'cheese'],
        ];
        const mix = mixes[Math.floor(view.rnd() * mixes.length)];
        for (let i = 0; i < 4; i++) {
          const x = -W / 2 + W / 8 + (i * W) / 4;
          B(W / 4.5, 0.15, D * 0.7, x, 1.02, 0, view.mat('#a8865a', 0.9), false);
          const heap = produceHeap(mix[(i + Math.floor(view.rnd() * 9)) % mix.length], W / 5, D * 0.6, () => view.rnd(), mix === mixes[2] ? 0.16 : 0.09);
          if (heap) {
            heap.position.set(x, 1.1, 0);
            g.add(heap);
          } else B(W / 5, 0.08, D * 0.6, x, 1.12, 0, view.mat(['#d84a1a', '#3a8a2a', '#e8c82a', '#7a1a4a'][i], 0.8), false);
        }
        break;
      }
      case 'turnstile': {
        B(W * 0.4, 1.0, D, -W * 0.3, 0.5, 0, view.mat('#9aa0a8', 0.3, 0.8));
        for (let i = 0; i < 3; i++) {
          const arm = B(0.5, 0.04, 0.04, 0.05, 0.9, 0, view.mat('#c8ccd0', 0.2, 0.9), false);
          arm.rotation.x = (i * Math.PI * 2) / 3;
          arm.position.x = 0.1;
        }
        break;
      }
      case 'pillar':
        B(W, 3.4, D, 0, 1.7, 0, new THREE.MeshStandardMaterial({ map: concreteTexture('#7a7874', 1, 3), roughness: 1 }));
        B(W + 0.02, 0.4, D + 0.02, 0, 0.8, 0, view.mat('#d8b018', 0.6), false);
        break;
      case 'bike_rack': {
        const m = view.mat('#2a2e33', 0.4, 0.7);
        for (let x = -W / 2 + 0.2; x <= W / 2 - 0.2; x += 0.6) {
          const hoop = new THREE.Mesh(new THREE.TorusGeometry(0.35, 0.025, 6, 16, Math.PI), m);
          hoop.position.set(x, 0, 0);
          hoop.castShadow = true;
          g.add(hoop);
        }
        break;
      }
      case 'lamp_post': {
        C(0.06, 0.09, 6, 0, 3, 0, view.mat('#2a2e33', 0.5, 0.6), 8);
        B(0.1, 0.08, 0.9, 0, 6, 0.4, view.mat('#2a2e33', 0.5, 0.6));
        B(0.3, 0.12, 0.5, 0, 5.92, 0.8, view.mat('#ffffff', 0.4, 0, { emissive: 0xffc070, emissiveIntensity: 1.4 }), false);
        break;
      }
      case 'traffic_light': {
        C(0.05, 0.05, 3, 0, 1.5, 0, view.mat('#2a2a2a', 0.5, 0.6), 8);
        B(0.3, 0.85, 0.22, 0, 3.3, 0, view.mat('#141414', 0.5));
        [0xff2020, 0xffa020, 0x20ff60].forEach((col, i) => B(0.16, 0.16, 0.03, 0, 3.58 - i * 0.27, 0.12, view.mat('#111', 0.3, 0, { emissive: col, emissiveIntensity: i === 0 ? 1.4 : 0.08 }), false));
        break;
      }
      case 'sign_post': {
        C(0.04, 0.04, 2.6, 0, 1.3, 0, view.mat('#8a9098', 0.4, 0.7), 8);
        const t = signTexture(p.label ?? 'NO BALL GAMES', '#ffffff', '#1a1a1a', { w: 512, h: 256 });
        B(0.8, 0.5, 0.03, 0, 2.4, 0.04, new THREE.MeshStandardMaterial({ map: t }), false);
        break;
      }
      case 'bollard_row': {
        for (let x = -W / 2 + 0.15; x <= W / 2; x += 0.75) {
          C(0.1, 0.12, 0.9, x, 0.45, 0, view.mat('#1a1a1a', 0.5, 0.4), 12);
          C(0.105, 0.105, 0.08, x, 0.78, 0, view.mat('#e8e4d8', 0.4, 0, { emissive: 0x404040, emissiveIntensity: 0.4 }), 12);
        }
        break;
      }
      case 'bus': {
        const paint = view.mat(c ?? '#b3121b', 0.35, 0.3);
        B(W, 2.9, D, 0, 1.75, 0, paint);
        B(W - 0.6, 0.8, D + 0.02, -0.1, 1.9, 0, view.mat('#0a0d12', 0.1, 0.8, { emissive: 0xfff0c8, emissiveIntensity: 0.15 }), false);
        B(W - 0.6, 0.6, D + 0.02, -0.1, 2.85, 0, view.mat('#0a0d12', 0.1, 0.8), false);
        B(0.04, 0.4, 1.6, W / 2 + 0.01, 3.0, 0, view.mat('#111', 0.3, 0, { emissive: 0xffa020, emissiveIntensity: 1 }), false);
        for (const dx of [-W / 2 + 1.2, W / 2 - 1.4]) for (const dz of [-D / 2 + 0.1, D / 2 - 0.1]) C(0.5, 0.5, 0.3, dx, 0.5, dz, view.mat('#0b0b0b', 0.9)).rotation.x = Math.PI / 2;
        break;
      }
      case 'forklift': {
        const y = view.mat(c ?? '#d8a018', 0.5, 0.3);
        B(W * 0.6, 0.9, D, -W * 0.15, 0.65, 0, y);
        B(W * 0.4, 0.05, D * 0.8, -W * 0.15, 2.1, 0, view.mat('#1a1a1a', 0.5, 0.6));
        for (const dx of [-W * 0.4, W * 0.1]) for (const dz of [-D / 2 + 0.05, D / 2 - 0.05]) B(0.05, 1.9, 0.05, dx, 1.2, dz, view.mat('#1a1a1a', 0.5, 0.6), false);
        B(0.1, 2.2, D * 0.8, W * 0.2, 1.1, 0, view.mat('#2a2a2a', 0.5, 0.7));
        for (const dz of [-0.25, 0.25]) B(0.9, 0.06, 0.12, W * 0.2 + 0.45, 0.12, dz, view.mat('#3a3a3a', 0.5, 0.7));
        for (const dx of [-W * 0.35, W * 0.05]) for (const dz of [-D / 2, D / 2]) C(0.25, 0.25, 0.2, dx, 0.25, dz, view.mat('#0b0b0b', 0.9)).rotation.x = Math.PI / 2;
        break;
      }
      case 'bollard_dock': {
        C(W * 0.7, W, 0.6, 0, 0.3, 0, view.mat('#1a1a1a', 0.6, 0.5), 12);
        C(W, W, 0.08, 0, 0.62, 0, view.mat('#1a1a1a', 0.6, 0.5), 12);
        const rope = new THREE.Mesh(new THREE.TorusGeometry(W * 0.8, 0.03, 6, 16), view.mat('#c8b080', 1));
        rope.rotation.x = Math.PI / 2;
        rope.position.y = 0.45;
        g.add(rope);
        break;
      }
      case 'crane_leg': {
        const m = view.mat('#c9a227', 0.6, 0.4);
        B(W, 12, D, 0, 6, 0, m);
        for (let y = 1; y < 12; y += 1.5) {
          const brace = B(0.06, 1.6, D + 0.02, 0, y, 0, view.mat('#8a6a12', 0.6, 0.5), false);
          brace.rotation.x = 0.7;
        }
        B(W + 0.6, 0.4, D + 0.6, 0, 0.2, 0, view.mat('#2a2a2a', 0.6, 0.6));
        break;
      }
      case 'kiosk': {
        B(W, 2.4, D, 0, 1.2, 0, view.mat(c ?? '#1d3a2a', 0.5));
        B(W - 0.3, 0.9, 0.04, 0, 1.6, D / 2 + 0.01, view.mat('#101418', 0.05, 0.7, { emissive: 0xfff2d8, emissiveIntensity: 0.7 }), false);
        B(W + 0.3, 0.1, D + 0.4, 0, 2.45, 0, view.mat('#1a1a1a', 0.5));
        const t = signTexture(p.label ?? 'NEWS', '#c81e1e', '#ffffff', { w: 512, h: 128 });
        B(W, 0.3, 0.04, 0, 2.2, D / 2 + 0.03, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.4 }), false);
        break;
      }
      case 'fountain': {
        C(W, W, 0.5, 0, 0.25, 0, new THREE.MeshStandardMaterial({ map: concreteTexture('#a8a498', 2, 1), roughness: 0.9 }), 24);
        const water = C(W - 0.1, W - 0.1, 0.02, 0, 0.45, 0, view.mat('#1a3a4a', 0.05, 0.5, { emissive: 0x2a5a7a, emissiveIntensity: 0.5 }), 24);
        water.castShadow = false;
        C(0.15, 0.25, 1.4, 0, 0.9, 0, view.mat('#a8a498', 0.9), 12);
        C(0.5, 0.4, 0.15, 0, 1.6, 0, view.mat('#a8a498', 0.9), 16);
        break;
      }
      case 'escalator': {
        const ramp = B(W, 0.3, D, 0, 1.2, 0, view.mat('#b8bcc4', 0.3, 0.8));
        ramp.rotation.z = 0.5;
        for (const dz of [-D / 2, D / 2]) {
          const side = B(W + 0.2, 1.0, 0.06, 0, 1.6, dz, view.mat('#a8c8d8', 0.05, 0.3, { transparent: true, opacity: 0.4 }), false);
          side.rotation.z = 0.5;
          const rail = B(W + 0.3, 0.06, 0.08, 0, 2.15, dz, view.mat('#1a1a1a', 0.5), false);
          rail.rotation.z = 0.5;
        }
        break;
      }
      case 'mall_planter': {
        B(W, 0.6, D, 0, 0.3, 0, view.mat('#d8d4cc', 0.4));
        B(W - 0.1, 0.05, D - 0.1, 0, 0.6, 0, view.mat('#3a2a1a', 1), false);
        for (let i = 0; i < 3; i++) {
          const tree = new THREE.Mesh(new THREE.ConeGeometry(0.35, 1.6, 8), view.mat('#2a5a2a', 0.9));
          tree.position.set(-W / 3 + (i * W) / 3, 1.4, 0);
          tree.castShadow = true;
          g.add(tree);
        }
        break;
      }
      case 'atm': {
        // A real through-the-wall machine (money/atm.ts): only its face shows, set back in a granite pier on the
        // building line, under a hood, with the bank's lit logo over it. Nothing stands out on the pavement.
        const bank = bankOf(p.label);
        const wz = view.back - p.z;
        const fz = wz + 0.2;
        const stone = view.mat('#2b2d30', 0.5, 0.15, { flatShading: false });
        // The pier, built round the opening (0.9 × 1.25 m, its foot at 0.75 m).
        B(0.3, 3.2, 0.2, -0.6, 1.6, wz + 0.1, stone);
        B(0.3, 3.2, 0.2, 0.6, 1.6, wz + 0.1, stone);
        B(0.9, 0.75, 0.2, 0, 0.375, wz + 0.1, stone);
        B(0.9, 1.2, 0.2, 0, 2.6, wz + 0.1, stone);
        // The machine's face at the back of the recess.
        // Brushed steel, kept as asked (an extra keeps the texture library off it).
        const steel = view.mat('#8d939a', 0.35, 0.85, { flatShading: false });
        // The face sits 6 cm back in the pier: in front of a branch's stone cladding (12 cm off the wall).
        const rz = fz - 0.06;
        B(0.9, 1.25, 0.04, 0, 1.375, rz - 0.02, steel, false);
        // Screen: the bank's own colours, its logo on it.
        let screen: THREE.Texture | null = null;
        if (bank.logo) {
          screen = new THREE.TextureLoader().load(bank.logo);
          screen.colorSpace = THREE.SRGBColorSpace;
        }
        B(0.5, 0.36, 0.03, 0, 1.64, rz, view.mat('#15181c', 0.3, 0.4), false);
        const scr = new THREE.Mesh(new THREE.PlaneGeometry(0.42, 0.3), new THREE.MeshStandardMaterial({ color: screen ? 0xffffff : new THREE.Color(bank.bg), map: screen, emissive: 0xffffff, emissiveMap: screen, emissiveIntensity: screen ? 0.85 : 0.2, roughness: 0.2 }));
        scr.position.set(0, 1.64, rz + 0.017);
        if (!screen) (scr.material as THREE.MeshStandardMaterial).emissive = new THREE.Color(bank.bg);
        g.add(scr);
        // Side keys either side of the screen.
        const key = view.mat('#c8ccd0', 0.4, 0.7);
        for (let i = 0; i < 4; i++) for (const sx of [-0.3, 0.3]) B(0.05, 0.035, 0.025, sx, 1.53 + i * 0.075, rz, key, false);
        // The keypad on a sloped shelf, the card slot lit in the bank's colour, the cash and receipt slots.
        const pad = new THREE.Group();
        pad.position.set(-0.05, 1.2, rz + 0.07);
        pad.rotation.x = -0.5;
        g.add(pad);
        view.box(0.34, 0.03, 0.18, 0, 0, 0, view.mat('#3a3e44', 0.4, 0.7), false, pad);
        const keyCap = view.mat('#d8dce0', 0.5, 0.6);
        for (let r = 0; r < 4; r++) for (let k = 0; k < 3; k++) view.box(0.05, 0.015, 0.03, -0.09 + k * 0.06, 0.022, -0.06 + r * 0.04, keyCap, false, pad);
        for (let r = 0; r < 3; r++) view.box(0.055, 0.015, 0.03, 0.12, 0.022, -0.05 + r * 0.045, view.mat(['#c8102e', '#e8c82a', '#2a8a3a'][r], 0.5), false, pad);
        const glow = view.mat(bank.accent, 0.3, 0.2, { emissive: new THREE.Color(bank.accent).getHex(), emissiveIntensity: 1.2 });
        B(0.1, 0.06, 0.03, 0.3, 1.3, rz, view.mat('#1a1c20', 0.4, 0.5), false);
        B(0.08, 0.012, 0.032, 0.3, 1.3, rz + 0.002, glow, false);
        B(0.36, 0.05, 0.03, 0, 0.93, rz, view.mat('#111214', 0.4, 0.5), false);
        B(0.3, 0.008, 0.032, 0, 0.955, rz + 0.002, glow, false);
        B(0.08, 0.02, 0.03, 0.3, 1.05, rz, view.mat('#111214', 0.4, 0.5), false);
        // CASH over the screen, and a hood over the opening.
        const t = signTexture('CASH', bank.fascia[0], bank.fascia[1], { w: 256, h: 96 });
        B(0.6, 0.14, 0.02, 0, 1.92, rz + 0.005, new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.55 }), false);
        B(1.0, 0.04, 0.24, 0, 2.02, fz - 0.06, steel, false);
        // The bank's lit logo on the pier over it (Leeko's approved fascia artwork).
        let head: THREE.Texture = signTexture(bank.mark, bank.fascia[0], bank.fascia[1], { w: 512, h: 112 });
        if (bank.fasciaArt) {
          head = new THREE.TextureLoader().load(bank.fasciaArt);
          head.colorSpace = THREE.SRGBColorSpace;
          head.anisotropy = 4;
        }
        B(1.36, 0.3, 0.03, 0, 2.42, fz + 0.016, new THREE.MeshStandardMaterial({ map: head, emissive: 0xffffff, emissiveMap: head, emissiveIntensity: 0.6 }), false);
        break;
      }
      case 'bank_front': {
        // A bank branch's ground floor laid over its building: Portland stone and a granite plinth, the bank's lit
        // fascia, a glazed door at the left end and windows with its offers. Its cash machine is an 'atm' prop
        // set into the right end (the pier stands proud of the stone).
        const bank = bankOf(p.label);
        const wz = view.back - p.z;
        const hw = W / 2;
        const stoneM = view.mat('#d9d3c5', 0.85);
        B(W, 3.95, 0.12, 0, 1.975, wz + 0.06, stoneM);
        B(W + 0.04, 0.42, 0.18, 0, 0.21, wz + 0.09, view.mat('#2b2d30', 0.45, 0.15));
        // Cornice and fascia.
        B(W + 0.1, 0.12, 0.26, 0, 3.98, wz + 0.13, stoneM);
        let head: THREE.Texture = signTexture(bank.mark, bank.fascia[0], bank.fascia[1], { w: 1024, h: 224 });
        if (bank.fasciaArt) {
          head = new THREE.TextureLoader().load(bank.fasciaArt);
          head.colorSpace = THREE.SRGBColorSpace;
          head.anisotropy = 8;
        }
        const fw = Math.min(W - 0.5, 0.66 * 4.57);
        B(fw + 0.08, 0.74, 0.06, 0, 3.4, wz + 0.15, view.mat('#1a1c20', 0.4, 0.6));
        B(fw, 0.66, 0.02, 0, 3.4, wz + 0.19, new THREE.MeshStandardMaterial({ map: head, emissive: 0xffffff, emissiveMap: head, emissiveIntensity: 0.65 }), false);
        // The door: bronze frame, glass, a push plate, the opening hours on the glass.
        const bronze = view.mat('#5a4630', 0.35, 0.8);
        const dx = -hw + 0.9;
        B(1.2, 2.5, 0.08, dx, 1.25 + 0.42, wz + 0.13, bronze);
        B(1.04, 2.34, 0.02, dx, 1.25 + 0.42, wz + 0.18, view.mat('#0c141c', 0.04, 0.9, { emissive: 0xffe8c8, emissiveIntensity: 0.05 }), false);
        const hours = signTexture('MON–FRI 9–4:30', '#14202a', '#e8e4d8', { w: 512, h: 96 });
        B(0.6, 0.11, 0.01, dx, 1.5, wz + 0.195, new THREE.MeshStandardMaterial({ map: hours, transparent: true, emissive: 0xffffff, emissiveMap: hours, emissiveIntensity: 0.3 }), false);
        // Windows between the door and the machine, with the bank's offers in them.
        const x0 = dx + 0.9;
        const x1 = hw - 1.7;
        const offers = bank.id === 'lloyds' ? ['SAVINGS 4.1% AER', 'TALK TO US ABOUT LOANS', 'MORTGAGE ADVICE'] : ['MORTGAGES FROM 3.9%', 'SWITCH & GET £150', 'BUSINESS BANKING'];
        const n = Math.max(1, Math.round((x1 - x0) / 1.8));
        const ww = (x1 - x0) / n;
        for (let i = 0; i < n; i++) {
          const cx = x0 + ww * (i + 0.5);
          B(ww - 0.2, 2.0, 0.06, cx, 1.55, wz + 0.13, bronze);
          B(ww - 0.32, 1.88, 0.02, cx, 1.55, wz + 0.165, view.mat('#0c141c', 0.04, 0.9, { emissive: 0xffe8c8, emissiveIntensity: 0.05 }), false);
          const card = signTexture(offers[i % offers.length], bank.bg, '#ffffff', { w: 512, h: 160 });
          B(Math.min(1.1, ww - 0.5), 0.34, 0.01, cx, 1.55, wz + 0.175, new THREE.MeshStandardMaterial({ map: card, emissive: 0xffffff, emissiveMap: card, emissiveIntensity: 0.45 }), false);
        }
        break;
      }
      case 'vending': {
        if (view.piece(g, 'cafe/drinks-fridge', W, 1.9, D)) break;
        B(W, 1.9, D, 0, 0.95, 0, view.mat(c ?? '#b3121b', 0.4, 0.3));
        B(W * 0.65, 1.3, 0.02, -W * 0.12, 1.15, D / 2 + 0.01, view.mat('#101418', 0.05, 0.6, { emissive: 0xfff8e8, emissiveIntensity: 0.8 }), false);
        for (let r = 0; r < 4; r++) for (let k = 0; k < 4; k++) B(0.08, 0.16, 0.05, -W * 0.4 + k * 0.13, 0.65 + r * 0.32, D / 2 - 0.04, view.mat(['#d82a2a', '#2a8ad8', '#e8c82a', '#2a8a3a'][(r + k) % 4], 0.4), false);
        break;
      }
      case 'security_post': {
        // A CCTV post (security set) at its real height: cameras, lamp and junction boxes up the pole.
        const m = securityPiece((p.item ?? 'post_high') as SecurityModelId, 1, { turn: -(p.rot ?? 0) * (Math.PI / 2) });
        if (m) g.add(m);
        break;
      }
      case 'junk': {
        const card = view.mat('#a8845a', 0.95);
        if (p.label === 'mattress') {
          const m = B(W * 2 * 0.45, 1.8, 0.25, 0, 0.9, -D / 2 + 0.2, view.mat('#c8bca0', 1));
          m.rotation.x = -0.12;
          B(0.6, 0.05, 0.8, 0.3, 0.03, 0.05, view.mat('#4a3a2a', 0.9));
          C(0.3, 0.3, 0.05, -0.4, 0.3, 0.1, view.mat('#2a2a2a', 0.9), 16).rotation.x = Math.PI / 2;
        } else if (p.label === 'tins') {
          for (let i = 0; i < 9; i++) C(0.11, 0.11, 0.22, -0.35 + (i % 3) * 0.3, 0.11 + Math.floor(i / 6) * 0.22, -0.3 + Math.floor(i / 3) % 2 * 0.35, view.mat(['#d8d4c8', '#7a8a9a', '#a85a3a'][i % 3], 0.6, 0.4), 12);
          B(0.9, 0.04, 0.5, 0, 0.5, -0.1, view.mat('#5a4a3a', 0.9));
        } else {
          for (let i = 0; i < 6; i++) {
            const b = B(0.55, 0.42, 0.45, -0.5 + (i % 3) * 0.5, 0.21 + Math.floor(i / 3) * 0.42, -0.05 + ((i * 7) % 3) * 0.05, card);
            b.rotation.y = ((i * 13) % 5 - 2) * 0.06;
          }
        }
        break;
      }
      case 'tyre_stack': {
        const tyre = view.mat('#0f0f10', 0.95);
        for (let i = 0; i < 4; i++) {
          const t = new THREE.Mesh(new THREE.TorusGeometry(W / 2 - 0.1, 0.1, 8, 20), tyre);
          t.rotation.x = Math.PI / 2;
          t.position.set(0, 0.1 + i * 0.2, 0);
          t.castShadow = true;
          g.add(t);
        }
        break;
      }
      default:
        return false;
    }
    return true;
}
