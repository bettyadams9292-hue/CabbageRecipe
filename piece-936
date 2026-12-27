/**
 * The placement editor, out of Game.ts: lifting a piece of house furniture (or basement equipment) and moving it
 * about with a see-through preview, the placing bar (a cross of moves, turns, Place / Cancel / Store / Sell), its
 * keys, and Edit home (the planner for the room you're in, which you come back to after placing). The rules live in
 * property/home.ts, property/state.ts and business/basement.ts; this is the wiring between them and play. Game hands
 * it what it needs as a small host, so nothing here reaches into Game's own state.
 */
import { checkEquipmentPlacement, equipmentWallZ, installEquipment, sellEquipment, suggestEquipmentSpot, uninstallEquipment } from '../business/basement';
import { EQUIPMENT, equipmentResale } from '../business/catalogue';
import type { Progress } from '../progress/Progress';
import { FURNITURE, ROOMS, type RoomId } from '../property/catalogue';
import { checkPlacement, suggestSpot, wallZ } from '../property/home';
import { placeFurniture, sellFurniture, storeFurniture, type PlacedAt } from '../property/state';
import { h } from '../ui/dom';
import { plannerScreen } from '../ui/propertyUI';
import type { Screen } from '../ui/UIManager';
import type { World } from '../world/World';

export interface PlacementHost {
  progress(): Progress | null;
  world(): World | null;
  toast(text: string, kind: 'info' | 'cash' | 'warn' | 'item'): void;
  /** Show a screen (null closes every screen). */
  show(screen: Screen | null): void;
  /** Put an element over the game (the placing bar). */
  overlay(el: HTMLElement): void;
  /** Go into the house or the basement at a spot. */
  enterArea(area: 'home' | 'basement', entry: string, opts: { at: { x: number; z: number } }): void;
  setState(state: 'editing' | 'paused'): void;
  /** Show or hide the touch controls for the state play is in. */
  touchControls(): void;
  /** Let go of held touches and keys (a screen is opening). */
  releaseInput(): void;
  /** The see-through preview piece (null hides it). */
  setGhost(item: string | null, colour: string, at?: { x: number; z: number; rot: number }, ok?: boolean): void;
  save(): void;
}

export class PlacementController {
  constructor(private readonly host: PlacementHost) {}

  /** A piece is being placed. */
  get active(): boolean {
    return this.editor !== null;
  }

  private editor: {
    space: 'home' | 'basement';
    uid: string;
    id: string;
    colour: string;
    at: { x: number; z: number; rot: number; room?: RoomId };
    prev: { x: number; z: number; rot: number; room?: RoomId } | null;
    bar: HTMLElement;
    status: HTMLElement;
  } | null = null;

  /** Lift a house piece (or take it out of its box) and move it about with a see-through preview. */
  startPlacing(uid: string, room: RoomId): void {
    const p = this.host.progress();
    if (!p) return;
    const piece = p.save.property.furniture.find((f) => f.uid === uid);
    if (!piece) return;
    const def = FURNITURE[piece.id];
    const prev = piece.at ? { ...piece.at } : null;
    piece.at = null;
    const r = ROOMS[room];
    const at: PlacedAt =
      prev ?? suggestSpot(p.save.property, def, room, uid) ?? { room, x: Math.round(((r.x0 + r.x1) / 2) * 10) / 10, z: def.mount === 'wall' ? wallZ(def) : -1.2, rot: 0 };
    this.openEditor('home', uid, piece.id, piece.colour, def.name, def.mount === 'wall', piece.keep ? -1 : piece.free ? 0 : Math.floor(def.price / 2), at, prev);
  }

  /** Same for a piece of basement equipment. */
  startInstalling(uid: string): void {
    const p = this.host.progress();
    if (!p) return;
    const b = p.save.basement;
    const piece = b.equipment.find((e) => e.uid === uid);
    if (!piece) return;
    const def = EQUIPMENT[piece.id];
    const prev = piece.at ? { ...piece.at } : null;
    piece.at = null;
    const at = prev ?? suggestEquipmentSpot(b, def, uid) ?? { x: 4, z: def.mount === 'wall' ? equipmentWallZ(def) : -1.2, rot: 0 };
    this.openEditor('basement', uid, piece.id, '', def.name, def.mount === 'wall', piece.faulty ? Math.floor(equipmentResale(def.price) / 2) : equipmentResale(def.price), at, prev);
  }

  private openEditor(space: 'home' | 'basement', uid: string, id: string, colour: string, name: string, wall: boolean, resale: number, at: { x: number; z: number; rot: number; room?: RoomId }, prev: typeof at | null): void {
    this.host.show(null);
    this.host.enterArea(space, space === 'home' ? 'start' : 'stairs', { at: { x: at.x, z: 1.0 } });
    this.host.setState('editing');
    this.host.touchControls();
    const status = h('div', { class: 'editor-status' });
    const btn = (label: string, fn: () => void, cls = '') => h('button', { class: `editor-btn ${cls}`, onclick: (e: Event) => (e.preventDefault(), fn()), text: label });
    // A cross of moves with the turns either side of forward; the actions underneath. Taps move 25 cm (the keys
    // 10 cm, Shift for bigger steps).
    const step = 0.25;
    const bar = h('div', { class: 'placement-bar' },
      h('div', { class: 'editor-head' },
        h('div', { class: 'editor-title', text: `${space === 'home' ? 'Placing' : 'Installing'}: ${name}` }),
        status,
      ),
      h('div', { class: `editor-dpad${wall ? ' wall' : ''}` },
        wall ? null : btn('⟲', () => this.turn(-1), 'turn'),
        wall ? null : btn('▲', () => this.nudge(0, -step), 'move up'),
        wall ? null : btn('⟳', () => this.turn(1), 'turn'),
        btn('◀', () => this.nudge(-step, 0), 'move'),
        wall ? null : btn('▼', () => this.nudge(0, step), 'move'),
        btn('▶', () => this.nudge(step, 0), 'move'),
      ),
      h('div', { class: 'editor-actions' },
        btn(space === 'home' ? 'Place' : 'Install', () => this.confirmPlacing(), 'ok'),
        btn('Cancel', () => this.endPlacing('cancel'), 'quiet'),
        btn('Store', () => this.endPlacing('store')),
        resale < 0 ? null : btn(resale > 0 ? `Sell £${resale}` : 'Get rid', () => this.endPlacing('sell'), 'bad'),
      ),
      h('div', { class: 'editor-keys', text: 'Arrows/WASD move · Q/E turn · Shift = bigger steps · Enter place · Esc cancel · Delete store' }),
    );
    this.host.overlay(bar);
    this.editor = { space, uid, id, colour, at, prev, bar, status };
    this.refreshGhost();
  }

  private editorCheck(): { ok: true; room?: RoomId } | { ok: false; reason: string } {
    const ed = this.editor!;
    const p = this.host.progress()!;
    if (ed.space === 'home') return checkPlacement(p.save.property, FURNITURE[ed.id], ed.at, ed.uid);
    return checkEquipmentPlacement(p.save.basement, EQUIPMENT[ed.id], ed.at, ed.uid);
  }

  private editorWall(): boolean {
    const ed = this.editor!;
    return (ed.space === 'home' ? FURNITURE[ed.id] : EQUIPMENT[ed.id]).mount === 'wall';
  }

  private refreshGhost(): void {
    const ed = this.editor;
    const w = this.host.world();
    if (!ed || !w) return;
    const chk = this.editorCheck();
    this.host.setGhost(ed.id, ed.colour, ed.at, chk.ok);
    ed.status.textContent = chk.ok ? (ed.space === 'home' && chk.room ? `Fits here (${ROOMS[chk.room].name})` : 'Fits here') : chk.reason;
    ed.status.className = `editor-status ${chk.ok ? 'ok' : 'bad'}`;
    // Keep the camera on it: the player stands in the walkway opposite.
    w.player.pos.x = Math.max(w.arena.bounds.minX + 0.4, Math.min(w.arena.bounds.maxX - 0.4, ed.at.x));
    w.player.pos.z = 1.0;
  }

  private nudge(dx: number, dz: number): void {
    const ed = this.editor;
    const w = this.host.world();
    if (!ed || !w) return;
    const b = w.level.bounds;
    const x = Math.max(b.minX + 0.1, Math.min(b.maxX - 0.1, Math.round((ed.at.x + dx) * 100) / 100));
    let z = ed.at.z;
    if (!this.editorWall()) z = Math.max(b.minZ - 0.7, Math.min(b.maxZ - 0.4, Math.round((ed.at.z + dz) * 100) / 100));
    const room = ed.space === 'home' ? (Object.keys(ROOMS) as RoomId[]).find((r) => x > ROOMS[r].x0 && x < ROOMS[r].x1) ?? ed.at.room : undefined;
    ed.at = { ...ed.at, x, z, room };
    this.refreshGhost();
  }

  private turn(d: number): void {
    const ed = this.editor;
    if (!ed || this.editorWall()) return;
    ed.at = { ...ed.at, rot: (ed.at.rot + d + 4) % 4 };
    this.refreshGhost();
  }

  private confirmPlacing(): void {
    const ed = this.editor;
    const p = this.host.progress();
    if (!ed || !p) return;
    const r = ed.space === 'home'
      ? placeFurniture(p, ed.uid, { ...ed.at, room: ed.at.room ?? 'living' })
      : installEquipment(p, ed.uid, ed.at);
    if (!r.ok) {
      this.host.toast(r.reason, 'warn');
      return;
    }
    this.host.toast(`${ed.space === 'home' ? FURNITURE[ed.id].name : EQUIPMENT[ed.id].name} ${ed.space === 'home' ? 'placed' : 'installed'}`, 'item');
    this.endPlacing('done');
  }

  /** Leave the editor: put the piece back where it was (cancel), in storage (store), sold, or where you placed it. */
  private endPlacing(how: 'done' | 'cancel' | 'store' | 'sell'): void {
    const ed = this.editor;
    const p = this.host.progress();
    if (!ed || !p) return;
    if (ed.space === 'home') {
      const piece = p.save.property.furniture.find((f) => f.uid === ed.uid);
      if (how === 'cancel' && piece && ed.prev) piece.at = { ...ed.prev, room: ed.prev.room ?? 'living' };
      if (how === 'store') storeFurniture(p, ed.uid);
      if (how === 'sell') {
        const free = !!piece?.free;
        const r = sellFurniture(p, ed.uid);
        if (r.ok) this.host.toast(free ? 'Got rid of it: it came with the house, so there’s nothing for it' : `Sold for £${r.refund}`, free ? 'info' : 'cash');
      }
    } else {
      const piece = p.save.basement.equipment.find((e) => e.uid === ed.uid);
      if (how === 'cancel' && piece) piece.at = ed.prev ? { x: ed.prev.x, z: ed.prev.z, rot: ed.prev.rot } : null;
      if (how === 'store') uninstallEquipment(p, ed.uid);
      if (how === 'sell') {
        const r = sellEquipment(p, ed.uid);
        if (r.ok) this.host.toast(`Sold for £${r.refund}`, 'cash');
      }
    }
    ed.bar.remove();
    this.editor = null;
    this.host.setGhost(null, '');
    const at = { x: this.host.world()?.player.pos.x ?? ed.at.x, z: 1.0 };
    this.host.enterArea(ed.space, ed.space === 'home' ? 'start' : 'stairs', { at });
    // Opened from Edit home: back to it, on the room the piece is in.
    if (ed.space === 'home' && this.editHomeOpen) this.openEditHome(ed.at.room);
  }


  editorKey(e: KeyboardEvent): void {
    const big = e.shiftKey ? 5 : 1;
    const k = e.code;
    if (k === 'ArrowLeft' || k === 'KeyA') this.nudge(-0.1 * big, 0);
    else if (k === 'ArrowRight' || k === 'KeyD') this.nudge(0.1 * big, 0);
    else if (k === 'ArrowUp' || k === 'KeyW') this.nudge(0, -0.1 * big);
    else if (k === 'ArrowDown' || k === 'KeyS') this.nudge(0, 0.1 * big);
    else if (k === 'KeyQ') this.turn(-1);
    else if (k === 'KeyE') this.turn(1);
    else if (k === 'Enter' || k === 'Space') this.confirmPlacing();
    else if (k === 'Escape' || k === 'Backspace') this.endPlacing('cancel');
    else if (k === 'Delete') this.endPlacing('store');
    else return;
    e.preventDefault();
  }


  /**
   * Edit home (the button in your own house): the planner for the room you're standing in. Move, turn, recolour,
   * store or sell anything, or put out what's boxed; after placing a piece you come back here, not to the game.
   */
  private editHomeOpen = false;
  openEditHome(room?: RoomId): void {
    const w = this.host.world();
    const p = this.host.progress();
    if (!w || !p || w.level.id !== 'home' || this.editor) return;
    const here = room ?? (Object.keys(ROOMS) as RoomId[]).find((r) => w.player.pos.x > ROOMS[r].x0 && w.player.pos.x < ROOMS[r].x1) ?? 'living';
    this.host.setState('paused');
    this.host.releaseInput();
    this.host.touchControls();
    this.editHomeOpen = true;
    const close = () => {
      this.editHomeOpen = false;
      this.host.show(null);
      this.host.enterArea('home', 'start', { at: { x: w.player.pos.x, z: w.player.pos.z } });
    };
    this.host.show(plannerScreen(p, close, () => this.host.save(), (uid, r) => this.startPlacing(uid, r), here, 'Edit home'));
  }
}
