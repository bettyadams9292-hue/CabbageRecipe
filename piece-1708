/**
 * The shops that put you on the studio set, out of Game.ts: JD Streets (try clothes on), the barber (cuts in Vinny's
 * chair, close on the face) and Ink & Iron (designs on bare skin, turned to the place being inked). Each opens the
 * studio with your fighter, shows its screen, previews what you're looking at on the model, and takes you back into
 * the shop where you stood. The shops' rules live in items/, barber/ and tattoo/, their screens in ui/; Game hands
 * this what it needs as a small host, so nothing here reaches into Game's own state.
 */
import type { CharacterAppearance, TattooSlot } from '../character/Appearance';
import { ITEMS } from '../items/items';
import type { AreaId, Progress } from '../progress/Progress';
import type { StudioFraming } from '../render/StudioView';
import { barberScreen } from '../ui/barberUI';
import { clothesShopScreen } from '../ui/inventoryUI';
import { tattooScreen } from '../ui/tattooUI';
import type { Screen, UIManager } from '../ui/UIManager';
import type { World } from '../world/World';

/** Hats (and the head guard) come off in the chair, so the cut or the ink shows. */
const HATS: ReadonlySet<string> = new Set(['cap', 'beanie', 'bucket_hat', 'flat_cap', 'headguard']);

/** Which way the fighter turns to show each place being inked (radians from facing you). */
const TATTOO_YAW: Record<TattooSlot, number> = { rightUpperArm: 1.1, rightForearm: 1.1, leftUpperArm: -1.1, leftForearm: -1.1, chest: 0, neck: 0 };

export interface StudioShopsHost {
  progress(): Progress | null;
  world(): World | null;
  ui(): UIManager;
  /** Show a screen over everything (replacing what's open). */
  show(screen: Screen): void;
  /** Onto the studio set with this look; `chair` for the barber's and tattooist's (the face sits higher on phones). */
  enterStudio(look: CharacterAppearance, chair: boolean): void;
  /** Whether the studio set is up (previews are skipped when it isn't). */
  studioUp(): boolean;
  /** What the model on the set should wear next. */
  preview(look: CharacterAppearance): void;
  frame(framing: StudioFraming): void;
  rotate(d: number): void;
  /** Turn the model to an angle (the place being inked). */
  setYaw(yaw: number): void;
  /** Back into the shop where you stood. */
  enterArea(area: AreaId, entry: string, opts: { at: { x: number; z: number }; carry: { health: number; stamina: number } | null }): void;
  rob(at: { x: number; z: number }): void;
  save(): void;
}

export class StudioShopsController {
  constructor(private readonly host: StudioShopsHost) {}

  /** Where you were, to come back to: the shop's area, the spot and your health and stamina. */
  private leave(): { back: () => void; at: { x: number; z: number } } | null {
    const w = this.host.world();
    if (!w || !this.host.progress()) return null;
    const at = { x: w.player.pos.x, z: w.player.pos.z };
    const carry = w.carry();
    const area = w.level.id as AreaId;
    return { at, back: () => this.host.enterArea(area, 'door', { at, carry }) };
  }

  /** JD Streets: browse with your fighter on the studio set, then back into the shop. */
  openClothesShop(): void {
    const h = this.host;
    const p = h.progress();
    const from = this.leave();
    if (!p || !from) return;
    h.enterStudio(p.appearance(), false);
    let framing: StudioFraming = 'full';
    h.frame(framing);
    h.show(
      clothesShopScreen(
        p,
        h.ui(),
        {
          preview: (id) => {
            if (!h.studioUp()) return;
            const look = p.appearance();
            const wear = id ? ITEMS[id]?.wear : undefined;
            if (wear) {
              if (wear.top) { look.top = wear.top; look.topColour = wear.colour ?? look.topColour; }
              if (wear.bottoms) { look.bottoms = wear.bottoms; look.bottomsColour = wear.colour ?? look.bottomsColour; }
              if (wear.shoes) { look.shoes = wear.shoes; look.shoesColour = wear.colour ?? look.shoesColour; }
              if (wear.accessory && !look.accessories.includes(wear.accessory)) look.accessories = [...look.accessories, wear.accessory];
              if (wear.chain) look.chainColour = wear.chain;
              if ((wear.slot === 'head' || wear.slot === 'face') && wear.colour) look.headColour = wear.colour;
            }
            h.preview(look);
          },
          rotate: (d) => h.rotate(d),
          zoom: () => {
            framing = framing === 'full' ? 'upper' : framing === 'upper' ? 'face' : 'full';
            h.frame(framing);
          },
          changed: () => h.save(),
          rob: () => h.rob(from.at),
          priceMult: p.priceMult('threads'),
        },
        from.back,
      ),
    );
  }

  /** NeXo Cutz: in Vinny's chair on the studio set, close on the face, trying cuts on before you pay. */
  openBarber(): void {
    const h = this.host;
    const p = h.progress();
    const from = this.leave();
    if (!p || !from) return;
    h.enterStudio(p.appearance(), true);
    let framing: StudioFraming = 'face';
    h.frame(framing);
    h.show(
      barberScreen(
        p,
        h.ui(),
        {
          preview: (cut) => {
            if (!h.studioUp()) return;
            // Hat off in the chair, so the cut shows.
            const look = { ...p.appearance(), ...cut };
            look.accessories = look.accessories.filter((x) => !HATS.has(x));
            h.preview(look);
          },
          rotate: (d) => h.rotate(d),
          zoom: () => {
            framing = framing === 'face' ? 'upper' : framing === 'upper' ? 'full' : 'face';
            h.frame(framing);
          },
          changed: () => h.save(),
        },
        from.back,
      ),
    );
  }

  /**
   * Ink & Iron: on the studio set with your top off, trying designs on before Shaz does them. The fighter turns to
   * show the place you're looking at; the hat and gloves come off too, so nothing hides the ink.
   */
  openTattoo(): void {
    const h = this.host;
    const p = h.progress();
    const from = this.leave();
    if (!p || !from) return;
    h.enterStudio(p.appearance(), true);
    let framing: StudioFraming = 'upper';
    const frame = (f: StudioFraming) => {
      framing = f;
      h.frame(f);
    };
    frame('upper');
    let lastSlot: TattooSlot | null | undefined;
    h.show(
      tattooScreen(
        p,
        h.ui(),
        {
          preview: (ink, slot) => {
            if (!h.studioUp()) return;
            const base = p.appearance();
            const look = { ...base, ...ink, top: base.body === 'female' ? ('vest' as const) : ('none' as const) };
            look.accessories = look.accessories.filter((x) => !HATS.has(x) && x !== 'wraps' && x !== 'snood');
            h.preview(look);
            // Turn to the place being looked at, once per change of place (Turn still works in between).
            if (slot !== lastSlot) {
              lastSlot = slot;
              h.setYaw(slot ? TATTOO_YAW[slot] : 0);
              frame(slot === 'neck' ? 'face' : 'upper');
            }
          },
          rotate: (d) => h.rotate(d),
          zoom: () => frame(framing === 'face' ? 'upper' : framing === 'upper' ? 'full' : 'face'),
          changed: () => h.save(),
        },
        from.back,
      ),
    );
  }
}
