/**
 * Props built in code: the bigger houses' rooms and the estate agent: agent boards and windows, the pool, the cinema, the conservatory and terrace, the dressing room.
 * Moved out of LevelView.buildProp unchanged; LevelView hands each builder its helpers (`view`, a PropKit) and the prop
 * being built. Each builder answers whether the kind was one of its own.
 */
import * as THREE from 'three';
import { signTexture } from '../../levelTextures';
import type { PropBuild, PropKit } from './kit';

export function buildPropertyProp(view: PropKit, { p, g, W, D, B, C }: PropBuild): boolean {
    switch (p.kind) {
      case 'agent_board': {
        // An estate agent's board on a post: FOR SALE, TO LET, SOLD, LET BY.
        const text = p.label ?? 'FOR SALE';
        const sold = /SOLD|LET BY|^LET/.test(text);
        const t = signTexture(text, sold ? '#b3121b' : '#16365a', '#ffffff', { w: 384, h: 256 });
        B(0.08, 2.0, 0.08, 0, 1.0, 0, view.mat('#e8e4dc', 0.6));
        const board = new THREE.Mesh(new THREE.BoxGeometry(0.75, 0.5, 0.03), [view.mat('#e8e4dc', 0.6), view.mat('#e8e4dc', 0.6), view.mat('#e8e4dc', 0.6), view.mat('#e8e4dc', 0.6), new THREE.MeshStandardMaterial({ map: t, roughness: 0.6 }), view.mat('#e8e4dc', 0.6)]);
        board.position.set(0, 1.9, 0.06);
        board.castShadow = true;
        g.add(board);
        break;
      }
      // The big rooms' fittings, plain, for when the property kit hasn't loaded.
      case 'agent_window': {
        const alu = view.mat('#c8ccd2', 0.35, 0.8);
        for (const sx of [-1, 1]) B(0.05, 2.2, 0.05, sx * W / 2, 1.1, 0, alu);
        B(W - 0.1, 0.3, 0.02, 0, 1.95, 0, view.mat('#16365a', 0.5), false);
        for (let i = 0; i < 6; i++) B(0.58, 0.62, 0.012, -0.68 + (i % 3) * 0.68, i < 3 ? 1.36 : 0.62, 0, view.mat('#f8f6f0', 0.6), false);
        break;
      }
      case 'pool_basin': {
        B(W, 0.4, D, 0, 0.2, 0, view.mat('#dfe8ea', 0.4));
        B(W - 0.4, 0.02, D - 0.4, 0, 0.4, 0, view.mat('#2a9ac8', 0.05, 0.1, { emissive: 0x0a3a5a }), false);
        break;
      }
      case 'pool_lounger':
        B(W, 0.32, D, 0, 0.16, 0, view.mat('#e8e4dc', 0.5));
        B(W - 0.5, 0.07, D - 0.06, 0.2, 0.35, 0, view.mat('#3a6a8a', 0.9), false);
        break;
      case 'cinema_screen':
        B(3.2, 1.8, 0.06, 0, 1.8, 0, view.mat('#9ab8e8', 0.5, 0, { emissive: 0x7a98d8, emissiveIntensity: 0.8 }), false);
        break;
      case 'projector':
        B(0.36, 0.12, 0.3, 0, 2.6, 0, view.mat('#e8e4dc', 0.4), false);
        break;
      case 'cinema_seats':
        B(W, 0.45, D, 0, 0.22, 0, view.mat('#2a2a2e', 0.5));
        B(W, 0.55, 0.2, 0, 0.72, -D / 2 + 0.1, view.mat('#2a2a2e', 0.5));
        break;
      case 'conservatory_glazing':
      case 'terrace_balustrade': {
        const glass = new THREE.MeshStandardMaterial({ color: 0xbcd4e8, transparent: true, opacity: 0.25, roughness: 0.05 });
        B(W, p.kind === 'conservatory_glazing' ? 0.6 : 0.12, 0.25, 0, p.kind === 'conservatory_glazing' ? 0.3 : 0.06, 0, view.mat(p.kind === 'conservatory_glazing' ? '#8a4a36' : '#cfc8b8', 0.9));
        B(W, p.kind === 'conservatory_glazing' ? 2.0 : 1.0, 0.03, 0, p.kind === 'conservatory_glazing' ? 1.6 : 0.62, 0.1, glass, false);
        break;
      }
      case 'terrace_deck':
        B(W, 0.03, D, 0, 0.015, 0, view.mat('#8a5a32', 0.8), false);
        break;
      case 'terrace_sofa':
        B(W, 0.4, D, 0, 0.2, 0, view.mat('#5a4a3a', 0.9));
        B(W - 0.2, 0.12, D - 0.2, 0, 0.46, 0.05, view.mat('#e8e0cc', 0.95), false);
        break;
      case 'terrace_table':
        C(0.45, 0.45, 0.03, 0, 0.72, 0, view.mat('#e8e4dc', 0.3));
        C(0.03, 0.03, 0.72, 0, 0.36, 0, view.mat('#2a2a2e', 0.4, 0.6), 6);
        break;
      case 'wardrobe_wall':
        B(W, 2.6, D, 0, 1.3, 0, view.mat('#2a2a2e', 0.5));
        break;
      case 'dressing_island':
        B(W, 0.9, D, 0, 0.45, 0, view.mat('#4a2e1a', 0.5));
        break;
      default:
        return false;
    }
    return true;
}
