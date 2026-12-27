/**
 * Props built in code: shops, the pub, the casino, the barber, the tattooist, the jeweller and the gyms: rails, counters and shelves, the bar and pub games, the gaming tables, the chairs and beds, the ring and the mats.
 * Moved out of LevelView.buildProp unchanged; LevelView hands each builder its helpers (`view`, a PropKit) and the prop
 * being built. Each builder answers whether the kind was one of its own.
 */
import * as THREE from 'three';
import { TATTOO_DESIGNS } from '../../../character/Appearance';
import { hasKitPiece } from '../../kit/PolyKit';
import { signTexture, woodFloorTexture } from '../../levelTextures';
import { type GymModelId } from '../GymLibrary';
import { approvedAt } from '../approvedFit';
import { drawDesign } from '../../skinPainter';
import type { PropBuild, PropKit } from './kit';

export function buildVenuesProp(view: PropKit, { p, g, W, D, c, B, C }: PropBuild): boolean {
    switch (p.kind) {
      case 'shop_rail': {
        if (view.fitting(g, 'clothes_rail', W, 1.57, D)) break;
        const chrome = view.mat('#c8ccd0', 0.15, 0.95);
        for (const dx of [-W / 2 + 0.05, W / 2 - 0.05]) C(0.02, 0.02, 1.5, dx, 0.75, 0, chrome, 8);
        C(0.015, 0.015, W, 0, 1.48, 0, chrome, 8).rotation.z = Math.PI / 2;
        B(W, 0.04, D, 0, 0.03, 0, chrome, false);
        for (let x = -W / 2 + 0.15; x < W / 2 - 0.1; x += 0.11) {
          const col = ['#1a1a1a', '#1f2a44', '#7a1414', '#3a5a3a', '#e8e4dc', '#5a4a3a'][Math.floor(view.rnd() * 6)];
          B(0.04, 0.7, 0.45, x, 1.08, 0, view.mat(col, 0.95), false);
        }
        break;
      }
      case 'mannequin': {
        if (view.fitting(g, (['mannequin', 'mannequin_red', 'mannequin_navy'] as const)[Math.floor(view.rnd() * 3)], 0, 0, 0, { native: true })) break;
        const skin = view.mat('#e8e4dc', 0.35);
        C(0.15, 0.15, 0.02, 0, 0.01, 0, view.mat('#1a1a1a', 0.3, 0.6), 16);
        C(0.015, 0.015, 0.7, 0, 0.36, 0, view.mat('#c8ccd0', 0.15, 0.9), 6);
        B(0.36, 0.55, 0.2, 0, 1.0, 0, view.mat(c ?? ['#1a1a1a', '#7a1414', '#1f2a44'][Math.floor(view.rnd() * 3)], 0.9));
        B(0.34, 0.25, 0.2, 0, 0.62, 0, view.mat('#2a3a5a', 0.9));
        C(0.06, 0.06, 0.1, 0, 1.33, 0, skin, 8);
        const head = new THREE.Mesh(new THREE.SphereGeometry(0.12, 12, 10), skin);
        head.scale.set(0.85, 1.1, 0.95);
        head.position.y = 1.5;
        head.castShadow = true;
        g.add(head);
        for (const dx of [-0.22, 0.22]) B(0.08, 0.5, 0.1, dx, 0.98, 0, view.mat('#1a1a1a', 0.9));
        break;
      }
      case 'display_cabinet':
      case 'glass_counter': {
        const tall = p.kind === 'display_cabinet';
        // A glass counter is the street's display case (Polyfork), with watches and rings glinting inside.
        if (!tall && hasKitPiece('cafe/pastry-display-case')) {
          const n = Math.max(1, Math.round(W / 1.4));
          for (let i = 0; i < n; i++) view.piece(g, 'cafe/pastry-display-case', W / n, 1.1, D, { x: -W / 2 + (W / n) * (i + 0.5) });
          for (let i = 0; i < 8; i++) {
            const gold = view.rnd() < 0.5;
            B(0.08, 0.03, 0.06, -W / 2 + 0.2 + view.rnd() * (W - 0.4), 0.82, (view.rnd() - 0.5) * (D - 0.3), view.mat(gold ? '#d4af37' : '#c8ccd0', 0.15, 0.95, { emissive: gold ? 0x6a5010 : 0x404448, emissiveIntensity: 0.6 }), false);
          }
          break;
        }
        if (tall && view.fitting(g, 'display_cabinet', W, 1.8, D)) break;
        const h = tall ? 1.8 : 1.0;
        B(W, 0.3, D, 0, 0.15, 0, view.mat('#2a1a10', 0.5));
        B(W, h - 0.3, D, 0, 0.15 + h / 2, 0, view.mat('#c8e0f0', 0.02, 0.2, { transparent: true, opacity: 0.25, depthWrite: false }), false);
        for (let k = 0; k < (tall ? 3 : 1); k++) B(W - 0.05, 0.02, D - 0.05, 0, 0.5 + k * 0.45, 0, view.mat('#c8e0f0', 0.05, 0.2, { transparent: true, opacity: 0.4 }), false);
        // Watches, rings, phones glinting on the shelves.
        for (let i = 0; i < (tall ? 12 : 6); i++) {
          const gold = view.rnd() < 0.5;
          B(0.08, 0.03, 0.06, -W / 2 + 0.15 + view.rnd() * (W - 0.3), 0.53 + Math.floor(view.rnd() * (tall ? 3 : 1)) * 0.45, (view.rnd() - 0.5) * (D - 0.2), view.mat(gold ? '#d4af37' : '#c8ccd0', 0.15, 0.95, { emissive: gold ? 0x6a5010 : 0x404448, emissiveIntensity: 0.6 }), false);
        }
        B(W, 0.04, D, 0, 0.15 + h - 0.15 + 0.02, 0, view.mat('#2a1a10', 0.5), false);
        break;
      }
      case 'shop_counter': {
        // The street's own shop counter (Polyfork) in modules, with a till on the end.
        if (hasKitPiece('cafe/service-counter-module')) {
          const n = Math.max(1, Math.round(W / 1.6));
          for (let i = 0; i < n; i++) view.piece(g, 'cafe/service-counter-module', W / n, 1.0, D, { x: -W / 2 + (W / n) * (i + 0.5) });
          view.piece(g, 'cafe/pos-terminal', 0.5, 0.45, 0.4, { x: W / 2 - 0.4, y: 1.0, keepAspect: true });
          break;
        }
        B(W, 1.0, D, 0, 0.5, 0, view.mat(c ?? '#e8e4dc', 0.4));
        B(W + 0.06, 0.05, D + 0.06, 0, 1.02, 0, view.mat('#1a1a1a', 0.3, 0.2));
        B(0.35, 0.25, 0.3, W / 2 - 0.4, 1.17, 0, view.mat('#1a1a1a', 0.4, 0.4));
        B(0.3, 0.2, 0.02, W / 2 - 0.4, 1.4, -0.05, view.mat('#0a1a2a', 0.1, 0.4, { emissive: 0x2a8ad8, emissiveIntensity: 0.7 }), false);
        break;
      }
      case 'shop_shelf': {
        // Wire shelving (Polyfork) stocked with packets and tins.
        if (hasKitPiece('cafe/wire-shelving-rack')) {
          const n = Math.max(1, Math.round(W / 1.2));
          for (let i = 0; i < n; i++) view.piece(g, 'cafe/wire-shelving-rack', W / n, 1.9, D, { x: -W / 2 + (W / n) * (i + 0.5) });
          for (let lv = 0; lv < 4; lv++) {
            for (let x = -W / 2 + 0.14; x < W / 2 - 0.1; x += 0.22) {
              if (view.rnd() < 0.18) continue;
              const tall = 0.12 + view.rnd() * 0.12;
              B(0.16, tall, D * 0.55, x, 0.42 + lv * 0.4 + tall / 2, 0, view.mat(['#1a1a1a', '#e8e4dc', '#7a1414', '#1f2a44', '#c97a1a', '#3a5a3a', '#d8b82a'][Math.floor(view.rnd() * 7)], 0.8), false);
            }
          }
          break;
        }
        const m = view.mat(c ?? '#e8e4dc', 0.6);
        B(W, 1.9, 0.05, 0, 0.95, -D / 2 + 0.03, m);
        for (let i = 0; i < 4; i++) {
          B(W, 0.03, D, 0, 0.3 + i * 0.48, 0, m, false);
          for (let x = -W / 2 + 0.15; x < W / 2 - 0.1; x += 0.25) B(0.2, 0.14, D * 0.7, x, 0.38 + i * 0.48, 0, view.mat(['#1a1a1a', '#e8e4dc', '#7a1414', '#1f2a44', '#c97a1a', '#3a5a3a'][Math.floor(view.rnd() * 6)], 0.9), false);
        }
        break;
      }
      case 'changing_booth': {
        if (view.fitting(g, 'changing_booth', W, 2.2, D)) break;
        const m = view.mat('#e8e4dc', 0.6);
        B(0.04, 2.2, D, -W / 2, 1.1, 0, m);
        B(0.04, 2.2, D, W / 2, 1.1, 0, m);
        B(W, 2.2, 0.04, 0, 1.1, -D / 2, view.mat('#a8b8c8', 0.05, 0.2, { emissive: 0x4a5a6a, emissiveIntensity: 0.4 }));
        C(0.012, 0.012, W, 0, 2.15, D / 2, view.mat('#c8ccd0', 0.2, 0.9), 6).rotation.z = Math.PI / 2;
        B(W * 0.35, 1.9, 0.02, -W * 0.3, 1.18, D / 2, view.mat('#2a3a5a', 0.95), false);
        break;
      }
      case 'bar': {
        const wood = new THREE.MeshStandardMaterial({ map: woodFloorTexture(W / 1.5, 0.6), color: 0x6a3a1a, roughness: 0.4 });
        // The bar front is the street's counter (Polyfork), under a dark polished top.
        if (hasKitPiece('cafe/service-counter-module')) {
          const n = Math.max(1, Math.round(W / 1.6));
          for (let i = 0; i < n; i++) view.piece(g, 'cafe/service-counter-module', W / n, 1.03, D, { x: -W / 2 + (W / n) * (i + 0.5) });
        } else B(W, 1.05, D, 0, 0.52, 0, wood);
        B(W + 0.1, 0.06, D + 0.15, 0, 1.08, 0.05, view.mat('#3a1a0a', 0.25, 0.1));
        B(W, 0.04, 0.04, 0, 0.22, D / 2 + 0.12, view.mat('#c9a227', 0.2, 0.9), false);
        // Beer pumps.
        for (let i = 0; i < 4; i++) {
          C(0.03, 0.04, 0.2, -0.6 + i * 0.4, 1.2, 0.05, view.mat('#c8ccd0', 0.2, 0.9), 8);
          B(0.05, 0.3, 0.05, -0.6 + i * 0.4, 1.4, 0.05, view.mat(['#1a1a1a', '#e8e4dc', '#7a1414', '#1f2a44'][i], 0.4), false);
        }
        for (let i = 0; i < 3; i++) C(0.035, 0.03, 0.14, W / 2 - 0.4 - i * 0.18, 1.18, D / 2 - 0.1, view.mat('#d8a040', 0.1, 0.1, { transparent: true, opacity: 0.8, emissive: 0x6a3a10, emissiveIntensity: 0.3 }), 10);
        break;
      }
      case 'pool_table': {
        B(W, 0.18, D, 0, 0.72, 0, view.mat('#4a2a14', 0.5));
        B(W - 0.25, 0.02, D - 0.25, 0, 0.82, 0, view.mat('#1a5a2a', 1), false);
        for (const dx of [-W / 2 + 0.15, W / 2 - 0.15]) for (const dz of [-D / 2 + 0.15, D / 2 - 0.15]) B(0.14, 0.64, 0.14, dx, 0.32, dz, view.mat('#4a2a14', 0.5));
        const cols = ['#e8c82a', '#c81e1e', '#1a1a1a', '#f0f0f0', '#1f5a9a', '#c81e1e', '#e8c82a'];
        cols.forEach((col, i) => {
          const ball = new THREE.Mesh(new THREE.SphereGeometry(0.03, 10, 8), view.mat(col, 0.15));
          ball.position.set(-0.3 + (i % 4) * 0.2 + view.rnd() * 0.1, 0.86, -0.2 + Math.floor(i / 4) * 0.3);
          g.add(ball);
        });
        // Lampshade over the table.
        B(1.2, 0.18, 0.4, 0, 2.3, 0, view.mat('#1d3a2a', 0.6, 0, { emissive: 0xfff0c8, emissiveIntensity: 0.3 }), false);
        break;
      }
      case 'pub_table': {
        if (view.piece(g, 'cafe/bistro-table', W * 2, 0.76, W * 2)) {
          C(0.035, 0.03, 0.15, 0.1, 0.84, 0.05, view.mat('#d8a040', 0.1, 0.1, { transparent: true, opacity: 0.8 }), 10);
          break;
        }
        C(W, W, 0.05, 0, 0.74, 0, view.mat('#3a2010', 0.35), 20);
        C(0.04, 0.05, 0.7, 0, 0.37, 0, view.mat('#1a1a1a', 0.4, 0.6), 8);
        C(0.25, 0.25, 0.03, 0, 0.02, 0, view.mat('#1a1a1a', 0.4, 0.6), 16);
        C(0.035, 0.03, 0.15, 0.1, 0.84, 0.05, view.mat('#d8a040', 0.1, 0.1, { transparent: true, opacity: 0.8 }), 10);
        break;
      }
      case 'fruit_machine':
      case 'slot_machine': {
        // One cabinet design for the pub's fruit machine and the casino's slots (the pub's runs brighter).
        const cab = view.mat(c ?? (p.kind === 'fruit_machine' ? '#1a1a2a' : '#2a1030'), 0.3, 0.4);
        B(W, 1.15, D, 0, 0.58, 0, cab);
        B(W, 0.55, D * 0.75, 0, 1.42, -D * 0.12, cab);
        B(W - 0.1, 0.38, 0.02, 0, 1.45, D * 0.27, view.mat('#111', 0.2, 0, { emissive: p.kind === 'fruit_machine' ? 0xff8a2a : 0xffc040, emissiveIntensity: 0.9 }), false);
        for (let i = 0; i < 3; i++) B(0.15, 0.24, 0.02, -0.2 + i * 0.2, 1.12, D / 2 + 0.01, view.mat('#f8f4e8', 0.3, 0, { emissive: 0xfff0d0, emissiveIntensity: 0.5 }), false);
        B(W, 0.05, D, 0, 1.73, -D * 0.12, view.mat('#c9a227', 0.2, 0.9, { emissive: 0x7a5a10, emissiveIntensity: 0.4 }), false);
        if (p.kind === 'fruit_machine') for (let i = 0; i < 4; i++) B(0.06, 0.03, 0.03, -0.15 + i * 0.1, 0.95, D / 2 + 0.02, view.mat('#111', 0.3, 0, { emissive: [0xff2020, 0xffd020, 0x20ff60, 0x2080ff][i], emissiveIntensity: 1 }), false);
        const arm = C(0.02, 0.02, 0.5, W / 2 + 0.03, 1.15, 0, view.mat('#d8d8d8', 0.2, 1), 8);
        arm.rotation.z = -0.15;
        const knob = new THREE.Mesh(new THREE.SphereGeometry(0.05, 10, 8), view.mat('#c81010', 0.3));
        knob.position.set(W / 2 + 0.07, 1.42, 0);
        g.add(knob);
        B(W * 0.7, 0.05, 0.12, 0, 0.82, D / 2 + 0.05, view.mat('#1a1a1a', 0.4), false);
        break;
      }
      case 'jukebox': {
        if (view.piece(g, 'cars/jukebox', W, 1.6, D, { keepAspect: true })) break;
        B(W, 1.3, D, 0, 0.65, 0, view.mat('#5a2a14', 0.3));
        const top = C(W / 2, W / 2, D * 2, 0, 1.3, 0, view.mat('#d84a1a', 0.2, 0, { emissive: 0xff8a2a, emissiveIntensity: 0.9 }), 20);
        top.rotation.x = Math.PI / 2;
        B(W * 0.7, 0.4, 0.02, 0, 0.95, D / 2 + 0.01, view.mat('#1a1a1a', 0.1, 0.3, { emissive: 0xffe0a0, emissiveIntensity: 0.6 }), false);
        break;
      }
      case 'dj_booth': {
        B(W, 1.1, D, 0, 0.55, 0, view.mat('#121216', 0.4, 0.3));
        B(W, 0.08, D * 0.9, 0, 1.14, 0, view.mat('#1a1a1a', 0.3, 0.4));
        for (const dx of [-W / 3, W / 3]) {
          const deck = C(0.16, 0.16, 0.03, dx, 1.2, 0, view.mat('#2a2a2a', 0.2, 0.7), 20);
          deck.castShadow = false;
        }
        B(W, 0.06, 0.03, 0, 0.9, D / 2 + 0.01, view.mat('#111', 0.3, 0, { emissive: 0xa070ff, emissiveIntensity: 1.6 }), false);
        break;
      }
      case 'coach_board': {
        B(0.9, 0.6, 0.03, 0, 1.5, 0, view.mat('#f4f4f0', 0.4), false);
        B(0.94, 0.64, 0.02, 0, 1.5, -0.01, view.mat('#8a8e94', 0.3, 0.7), false);
        const t = signTexture('TRAINING PLAN', '#f4f4f0', '#1f4fa8', { w: 256, h: 64 });
        view.panel(0.8, 0.2, p.x, 1.66, new THREE.MeshStandardMaterial({ map: t }), p.z - view.back + 0.03);
        break;
      }
      case 'barber_chair': {
        // A barber's chair facing its mirror (the back wall): chrome pedestal and footrest, red leather seat,
        // arms and back, a headrest on a post.
        const chrome = view.mat('#c8ccd2', 0.25, 0.9);
        const leather = view.mat(c ?? '#8a1418', 0.45);
        C(0.26, 0.3, 0.05, 0, 0.025, 0, chrome, 24);
        C(0.06, 0.08, 0.38, 0, 0.24, 0, chrome, 12);
        B(0.5, 0.12, 0.5, 0, 0.48, 0, leather);
        B(0.5, 0.62, 0.1, 0, 0.82, 0.24, leather);
        for (const sx of [-1, 1]) {
          B(0.07, 0.06, 0.44, sx * 0.27, 0.66, 0.02, leather);
          B(0.04, 0.16, 0.04, sx * 0.27, 0.57, -0.16, chrome);
        }
        B(0.4, 0.03, 0.14, 0, 0.16, -0.34, chrome);
        B(0.03, 0.3, 0.03, 0, 1.24, 0.27, chrome);
        B(0.28, 0.14, 0.08, 0, 1.4, 0.26, leather);
        break;
      }
      case 'barber_station': {
        // The worktop under the mirror: a cabinet, a shelf of products, clippers and a spray bottle.
        B(W, 0.82, D, 0, 0.41, 0, view.mat(c ?? '#1b1d22', 0.6));
        B(W + 0.04, 0.04, D + 0.04, 0, 0.84, 0, view.mat('#e8e6e1', 0.3));
        const tubs = ['#2f6fa8', '#b3121b', '#d4a017', '#e8e6e1', '#2f4a2d'];
        for (let i = 0; i < 5; i++) C(0.035, 0.035, 0.09 + (i % 2) * 0.05, -W / 2 + 0.14 + i * 0.12, 0.9 + (i % 2) * 0.025, -D / 2 + 0.08, view.mat(tubs[i], 0.4), 10);
        B(0.06, 0.04, 0.14, W / 2 - 0.16, 0.88, 0.02, view.mat('#2a2a2e', 0.4, 0.3));
        C(0.03, 0.035, 0.18, W / 2 - 0.32, 0.95, 0.04, view.mat('#9ac8e8', 0.2), 10);
        break;
      }
      case 'tattoo_bed': {
        // A tattoo artist's adjustable bed: black padded top on a chrome column and base, the back raised, an arm
        // rest out to one side.
        const chrome = view.mat('#c8ccd2', 0.25, 0.9);
        const pad = view.mat(c ?? '#141418', 0.5);
        B(W * 0.5, 0.05, D * 0.8, 0, 0.025, 0, chrome);
        C(0.06, 0.08, 0.44, 0, 0.27, 0, chrome, 12);
        B(W * 0.62, 0.12, D, -W * 0.19, 0.56, 0, pad);
        const back = new THREE.Mesh(new THREE.BoxGeometry(W * 0.4, 0.12, D), pad);
        back.rotation.z = -0.5;
        back.position.set(W * 0.26, 0.72, 0);
        back.castShadow = true;
        g.add(back);
        B(0.5, 0.06, 0.16, 0.05, 0.7, D / 2 + 0.12, pad);
        B(0.04, 0.16, 0.04, 0.05, 0.62, D / 2 + 0.12, chrome);
        break;
      }
      case 'flash_wall': {
        // Flash sheets pinned to the wall: the studio's own designs (render/skinPainter.ts), in a grid of sheets.
        const t = flashTexture();
        const board = new THREE.Mesh(new THREE.PlaneGeometry(W, 1.1), new THREE.MeshStandardMaterial({ map: t, roughness: 0.85 }));
        board.position.set(0, 1.55, -D / 2 + 0.02);
        g.add(board);
        break;
      }
      case 'barber_pole': {
        // The striped pole by a barber's door, its stripes turning (spinners), in a glass case with chrome caps.
        const chrome = view.mat('#c8ccd2', 0.25, 0.9);
        B(0.06, 0.06, 0.12, 0, 1.9, -0.05, chrome, false);
        C(0.07, 0.07, 0.06, 0, 2.38, 0, chrome, 16);
        C(0.07, 0.07, 0.06, 0, 1.42, 0, chrome, 16);
        const parts = barberPole();
        const pole = new THREE.Mesh(parts.geo, parts.mat);
        // Its geometry, material and stripes are shared by every pole (disposeGroup leaves them).
        pole.userData.shared = true;
        pole.position.y = 1.9;
        g.add(pole);
        view.spinners.push(pole);
        const glass = view.mat('#ffffff', 0.05, 0, { transparent: true, opacity: 0.18, depthWrite: false });
        C(0.065, 0.065, 0.9, 0, 1.9, 0, glass, 20);
        break;
      }
      case 'jewel_bust': {
        // A velvet display bust with a chain on it, on a small plinth.
        const velvet = view.mat(c ?? '#1a1a22', 0.95);
        B(W, 0.9, D, 0, 0.45, 0, view.mat('#e8e4dc', 0.3));
        C(0.05, 0.07, 0.25, 0, 1.03, 0, velvet, 12);
        const chest = new THREE.Mesh(new THREE.SphereGeometry(0.16, 16, 10, 0, Math.PI * 2, 0, Math.PI / 2), velvet);
        chest.scale.set(1.2, 1, 0.6);
        chest.rotation.x = Math.PI;
        chest.position.y = 1.22;
        g.add(chest);
        const gold = view.mat('#d8b04a', 0.18, 0.95, { emissive: 0x6a5010, emissiveIntensity: 0.6 });
        const ch = new THREE.Mesh(new THREE.TorusGeometry(0.09, 0.012, 6, 24, Math.PI), gold);
        ch.rotation.z = Math.PI;
        ch.position.set(0, 1.2, 0.07);
        g.add(ch);
        break;
      }
      case 'gym_prop': {
        // Plates and loose dumbbells from the approved gym expansion; benches from the gym kit (nothing until it loads).
        if (view.approvedGymProp(g, p.item ?? '')) break;
        view.gym(g, (p.item ?? 'flat_bench') as GymModelId, W, 1.2, D, { keepAspect: true });
        break;
      }
      case 'boxing_ring': {
        // The approved professional four-rope ring, fitted to the floor it stands on.
        const ring = approvedAt('boxingRing', { fit: [W, D + 0.7], max: 1.05 });
        if (ring) {
          g.add(ring);
          break;
        }
        // A ring at its footprint: raised canvas with a skirt, four corner posts (red and blue corners, two neutral),
        // three ropes on every side, padded turnbuckles, and steps up on the near side.
        const H0 = 0.75;
        B(W, H0, D, 0, H0 / 2, 0, view.mat('#1f3a6a', 0.7));
        B(W + 0.3, 0.06, D + 0.3, 0, H0 + 0.03, 0, view.mat('#e8e4dc', 0.9), false);
        const corner = (dx: number, dz: number) => (dx < 0 && dz < 0 ? '#c81010' : dx > 0 && dz > 0 ? '#1f4fa8' : '#e8e4dc');
        for (const dx of [-W / 2, W / 2]) for (const dz of [-D / 2, D / 2]) {
          C(0.06, 0.06, 1.4, dx, H0 + 0.7, dz, view.mat('#2a2a2e', 0.4, 0.6), 10);
          B(0.16, 0.9, 0.16, dx, H0 + 0.75, dz, view.mat(corner(dx, dz), 0.6), false);
        }
        const rope = view.mat('#f2f0ea', 0.6);
        for (const y of [H0 + 0.45, H0 + 0.8, H0 + 1.15]) {
          for (const dz of [-D / 2, D / 2]) B(W, 0.035, 0.035, 0, y, dz, rope, false);
          for (const dx of [-W / 2, W / 2]) B(0.035, 0.035, D, dx, y, 0, rope, false);
        }
        for (let i = 0; i < 3; i++) B(0.9, 0.25 * (i + 1), 0.3, W / 2 - 0.8, 0.125 * (i + 1), D / 2 + 0.75 - i * 0.3, view.mat('#3a3a3e', 0.7));
        break;
      }
      case 'dojo_mat':
      case 'wrestling_mat': {
        const dojo = p.kind === 'dojo_mat';
        B(W, 0.05, D, 0, 0.025, 0, view.mat(dojo ? '#c8b070' : p.colour ?? '#1f4fa8', 0.9), false);
        if (dojo) {
          for (let x = -W / 2 + 0.9; x < W / 2; x += 0.9) B(0.02, 0.052, D, x, 0.026, 0, view.mat('#9a8450', 0.9), false);
          B(W, 0.054, 0.08, 0, 0.027, -D / 2 + 0.04, view.mat('#7a1414', 0.9), false);
          B(W, 0.054, 0.08, 0, 0.027, D / 2 - 0.04, view.mat('#7a1414', 0.9), false);
        } else {
          // The wrestling circle: an inner starting circle and the big outer one, as on a real mat.
          for (const [r0, r1] of [[0.45, 0.52], [Math.min(W, D) / 2 - 0.4, Math.min(W, D) / 2 - 0.28]] as const) {
            const ring = new THREE.Mesh(new THREE.RingGeometry(r0, r1, 48), view.mat('#e8c020', 0.8));
            ring.rotation.x = -Math.PI / 2;
            ring.position.y = 0.055;
            g.add(ring);
          }
        }
        break;
      }
      case 'gym_rack': {
        // Gloves, pads and skipping ropes on a wall rack.
        if (view.gym(g, 'glove_rack', W, 1.6, D, { keepAspect: true, z: -D / 2 + 0.12 })) break;
        const black = view.mat('#141416', 0.5, 0.3);
        for (const dx of [-W / 2 + 0.04, W / 2 - 0.04]) B(0.05, 1.6, D, dx, 0.8, 0, black);
        for (const y of [0.5, 1.0, 1.5]) B(W, 0.03, D, 0, y, 0, black, false);
        for (let i = 0; i < 6; i++) {
          const glove = new THREE.Mesh(new THREE.SphereGeometry(0.09, 10, 8), view.mat(['#c81010', '#1f4fa8', '#1a1a1a'][i % 3], 0.5));
          glove.scale.set(1, 0.8, 1.2);
          glove.position.set(-W / 2 + 0.2 + (i % 3) * 0.28, i < 3 ? 1.08 : 0.58, 0);
          g.add(glove);
        }
        break;
      }
      case 'roulette_table': {
        // The table and the wheel's bowl are a model; the numbered wheel and the layout are drawn on it.
        if (!view.fitting(g, 'roulette_table', W, 1.01, D)) {
          B(W, 0.08, D, 0, 0.82, 0, view.mat('#4a2a14', 0.5));
          B(W - 0.1, 0.02, D - 0.1, 0, 0.87, 0, view.mat('#1a5a2a', 1));
          for (const dx of [-W / 2 + 0.12, W / 2 - 0.12]) for (const dz of [-D / 2 + 0.12, D / 2 - 0.12]) C(0.05, 0.05, 0.8, dx, 0.4, dz, view.mat('#2a1a10', 0.5), 8);
          C(0.36, 0.3, 0.12, -W / 2 + 0.48, 0.94, 0, view.mat('#3a1a0a', 0.3, 0.2), 32).castShadow = false;
        }
        const wheel = C(0.3, 0.3, 0.03, -W / 2 + 0.48, 1.0, 0, view.rouletteMat(), 37);
        wheel.castShadow = false;
        C(0.03, 0.03, 0.12, -W / 2 + 0.48, 1.07, 0, view.mat('#c9a227', 0.2, 1), 8);
        const lay = new THREE.Mesh(new THREE.PlaneGeometry(W - 1.1, D - 0.3), view.mat('#ffffff', 0.9, 0, { map: view.layoutTexture() }));
        lay.rotation.x = -Math.PI / 2;
        lay.position.set(0.35, 0.885, 0);
        g.add(lay);
        for (let i = 0; i < 5; i++) C(0.035, 0.035, 0.02 + (i % 3) * 0.02, 0.1 + i * 0.25, 0.9, -0.15 + (i % 2) * 0.3, view.mat(['#c81010', '#1f4fa8', '#1a1a1a', '#e8e4dc', '#2a8a3a'][i], 0.4), 12).castShadow = false;
        break;
      }
      case 'blackjack_table': {
        if (view.fitting(g, 'blackjack_table', 0, 0, 0, { native: true })) break;
        const top = C(W / 2, W / 2, 0.08, 0, 0.82, 0, view.mat('#4a2a14', 0.5), 40);
        top.scale.z = D / W;
        const felt = C(W / 2 - 0.06, W / 2 - 0.06, 0.02, 0, 0.87, 0, view.mat('#1a5a2a', 1), 40);
        felt.scale.z = D / W;
        felt.castShadow = false;
        C(0.08, 0.12, 0.8, 0, 0.4, 0, view.mat('#2a1a10', 0.5), 12);
        for (let i = 0; i < 5; i++) {
          const a = Math.PI * (0.15 + i * 0.175);
          const card = B(0.1, 0.005, 0.14, Math.cos(a) * W * 0.32, 0.885, Math.sin(a) * D * 0.3, view.mat('#f8f4ec', 0.6), false);
          card.rotation.y = a;
        }
        B(0.3, 0.12, 0.18, 0, 0.92, -D / 2 + 0.2, view.mat('#2a2a2e', 0.4), false);
        // Stools along the front.
        for (let i = 0; i < 3; i++) {
          const x = (i - 1) * W * 0.32;
          C(0.17, 0.17, 0.08, x, 0.68, D / 2 + 0.3, view.mat('#7a1414', 0.8), 14);
          C(0.03, 0.03, 0.66, x, 0.33, D / 2 + 0.3, view.mat('#c9a227', 0.2, 1), 8).castShadow = false;
        }
        break;
      }
      case 'casino_cage': {
        if (!view.fitting(g, 'casino_cage', 0, 0, 0, { native: true })) {
          B(W, 1.0, D, 0, 0.5, 0, view.mat('#2a1a10', 0.4));
          B(W, 0.05, D + 0.05, 0, 1.02, 0, view.mat('#c9a227', 0.2, 0.9));
          for (let x = -W / 2 + 0.1; x <= W / 2 - 0.05; x += 0.12) B(0.015, 1.2, 0.015, x, 1.62, D / 2 - 0.05, view.mat('#c9a227', 0.2, 0.9), false);
          B(W, 0.08, D, 0, 2.25, 0, view.mat('#2a1a10', 0.4), false);
        }
        const t = signTexture('CASHIER', '#1a0a04', '#ffd23d', { w: 512, h: 96 });
        const sign = new THREE.Mesh(new THREE.PlaneGeometry(1.4, 0.26), new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.7 }));
        sign.position.set(0, 2.42, D / 2 + 0.012);
        g.add(sign);
        break;
      }
      case 'prize_podium': {
        const base = C(W / 2, W / 2 + 0.1, 0.25, 0, 0.125, 0, view.mat('#1a1a1c', 0.25, 0.6), 48);
        base.scale.z = D / W;
        const ring = C(W / 2 + 0.02, W / 2 + 0.02, 0.04, 0, 0.25, 0, view.mat('#c9a227', 0.2, 0.9, { emissive: 0xc9a227, emissiveIntensity: 0.5 }), 48);
        ring.scale.z = D / W;
        ring.castShadow = false;
        const t = signTexture('WIN THIS MOTOR', '#3a0e14', '#ffd23d', { w: 1024, h: 128, neon: true });
        const sign = new THREE.Mesh(new THREE.PlaneGeometry(3.2, 0.4), new THREE.MeshStandardMaterial({ map: t, emissive: 0xffffff, emissiveMap: t, emissiveIntensity: 0.9 }));
        sign.position.set(0, 2.55, -D + 0.1);
        g.add(sign);
        break;
      }
      default:
        return false;
    }
    return true;
}

/** The barber's pole: red, white and blue bands slanting round it, one geometry and material for every pole. */
let poleParts: { geo: THREE.CylinderGeometry; mat: THREE.MeshStandardMaterial } | null = null;
function barberPole(): { geo: THREE.CylinderGeometry; mat: THREE.MeshStandardMaterial } {
  if (poleParts) return poleParts;
  const map = barberStripes();
  const mat = new THREE.MeshStandardMaterial({ map, roughness: 0.35, emissive: 0xffffff, emissiveIntensity: 0.25, emissiveMap: map });
  mat.userData.shared = true;
  poleParts = { geo: new THREE.CylinderGeometry(0.055, 0.055, 0.9, 20, 1, true), mat };
  return poleParts;
}

function barberStripes(): THREE.CanvasTexture {
  const c = document.createElement('canvas');
  c.width = 64;
  c.height = 128;
  const g = c.getContext('2d');
  if (g) {
    g.fillStyle = '#f4f2ee';
    g.fillRect(0, 0, 64, 128);
    const bands = ['#c8141e', '#f4f2ee', '#1f3f8a', '#f4f2ee'];
    for (let i = -4; i < 12; i++) {
      g.fillStyle = bands[((i % 4) + 4) % 4];
      g.beginPath();
      g.moveTo(0, i * 16);
      g.lineTo(64, i * 16 - 32);
      g.lineTo(64, i * 16 - 16);
      g.lineTo(0, i * 16 + 16);
      g.closePath();
      g.fill();
    }
  }
  const stripes = new THREE.CanvasTexture(c);
  stripes.colorSpace = THREE.SRGBColorSpace;
  stripes.wrapS = stripes.wrapT = THREE.RepeatWrapping;
  stripes.repeat.set(1, 3);
  return stripes;
}

/** The flash wall's sheets: every tattoo design, black ink on cream card, three rows. */
function flashTexture(): THREE.CanvasTexture {
  const designs = TATTOO_DESIGNS.filter((d) => d !== 'none' && d !== 'sleeve');
  const cols = Math.ceil(designs.length / 2);
  const c = document.createElement('canvas');
  c.width = cols * 96;
  c.height = 2 * 112;
  const g = c.getContext('2d');
  if (g) {
    g.fillStyle = '#1a1612';
    g.fillRect(0, 0, c.width, c.height);
    designs.forEach((d, i) => {
      const x = (i % cols) * 96;
      const y = Math.floor(i / cols) * 112;
      g.fillStyle = '#efe6d2';
      g.fillRect(x + 6, y + 6, 84, 100);
      g.save();
      drawDesign(g, d, x + 48, y + 56, 96, 96, i % 3 === 1 ? '#7a1418' : '#141418');
      g.restore();
    });
  }
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}
