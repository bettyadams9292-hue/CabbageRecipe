/**
 * What each station opens, out of Game.ts: the counters, tills, machines and kit you USE around town and at home
 * (shops, the bank, cash machines, the gym, the computer, the casino and pub games, the estate agent, the radio and
 * the rest). Game does the part every station shares first (play paused, and what closing, saving and a change to the
 * fighter do) and hands this the station; it gives back the screen to show, or nothing when the station did its
 * thing without one. Everything it needs from Game comes through a small host.
 */
import type { AudioManager } from '../audio/AudioManager';
import { dealingOpen } from '../business/dealing';
import { COMPANIONS } from '../companions/companions';
import type { Bout } from '../fightclub/club';
import { suppliesBody } from '../home/supplies';
import { ITEMS } from '../items/items';
import { PAWN_HATCH_RATE } from '../items/shops';
import type { ContactId } from '../jobs/jobs';
import { atmOpen, bankOf } from '../money/atm';
import type { AreaId, Progress } from '../progress/Progress';
import { canTrain, recover, SPAR_TRAINS } from '../training/gym';
import type { FightGym } from '../training/styleGyms';
import { atmScreen } from '../ui/atmUI';
import { branchScreen } from '../ui/branchUI';
import { growShopScreen, terminalScreen } from '../ui/businessUI';
import { recruitScreen } from '../ui/companionUI';
import { prepScreen, wholesaleRows } from '../ui/dealingUI';
import { clubScreen } from '../ui/fightClubUI';
import { coachBoardScreen, gymStoreScreen, styleCoachScreen } from '../ui/gymUI';
import type { Hud } from '../ui/Hud';
import { barScreen, sofaScreen, tinScreen } from '../ui/hub';
import { pawnScreen, storageScreen } from '../ui/inventoryUI';
import { jewellerScreen } from '../ui/jewelleryUI';
import { jewellersPiece } from '../items/jewellery';
import { contactScreen, type JobActions } from '../ui/jobsUI';
import type { Phone } from '../ui/phone/Phone';
import { bikeShopScreen, blackjackScreen, carDealerScreen, carScreen, cashierScreen, computerScreen, furnitureShopScreen, garageBikeScreen, plannerScreen, rouletteScreen, slotsScreen } from '../ui/propertyUI';
import { dartsScreen, poolScreen } from '../ui/pubGamesUI';
import { radioScreen } from '../ui/radioUI';
import { estateAgentScreen, propertyBrochureScreen, realtyBody, type RealtyActions } from '../ui/realtyUI';
import type { Screen, UIManager } from '../ui/UIManager';
import { workshopScreen } from '../ui/workshopUI';
import type { StationDef, StationId } from '../world/LevelTypes';
import type { World } from '../world/World';
import type { MetroController } from './MetroController';
import type { PlacementController } from './PlacementController';
import type { PoliceController } from './PoliceController';
import type { RadioController } from './RadioController';
import type { TrainingController } from './TrainingController';
import type { TravelController } from './TravelController';

export interface StationsHost {
  ui(): UIManager;
  hud(): Hud;
  audio(): AudioManager;
  phone(): Phone;
  radio(): RadioController;
  police(): PoliceController;
  metro(): MetroController;
  placing(): PlacementController;
  training(): TrainingController;
  travel(): TravelController;
  world(): World | null;
  /** Back to play from a paused station (touch controls back). */
  backToPlay(): void;
  resume(): void;
  /** No fight or trouble about (the car can be driven). */
  calm(): boolean;
  enterArea(area: AreaId, entry: string, opts?: { carry?: { health: number; stamina: number } | null; at?: { x: number; z: number } }): void;
  /** Save the game; false when the save was refused. */
  save(): boolean;
  /** The fighter changed (look, stats, crew): rebuild them where they stand on close. */
  markDirty(): void;
  /** Someone was just hired at the bar (they get up and come over when it's rebuilt). */
  hired(id: string | undefined): void;
  realtyActions(): RealtyActions;
  jobActions(close: () => void): JobActions;
  clubFight(w: World, b: Bout, close: () => void): string | null;
  robShop(shop: 'threads' | 'pawn' | 'pub', at: { x: number; z: number }): void;
  /** Rest on the sofa or your own bed: what it did, to say. */
  restAtHome(): string;
}

/** What Game hands a station: closing it, saving after money or items changed, and saving after the fighter changed. */
export interface StationCalls {
  close: () => void;
  saved: () => void;
  changed: () => void;
}

export class StationsController {
  constructor(private readonly host: StationsHost) {}

  /** The screen this station opens, or nothing when it acted without one (or had nothing to open). */
  screenFor(id: StationId, station: StationDef | undefined, at: { x: number; z: number } | undefined, p: Progress, w: World, calls: StationCalls): Screen | undefined {
    const h = this.host;
    const { close, saved, changed } = calls;
      let screen: Screen | undefined;
      switch (id) {
        case 'gym':
          screen = coachBoardScreen(p, close, changed);
          break;
        case 'computer':
          // The property portfolio is on the home computer too.
          screen = computerScreen(p, close, saved, (uid, room) => h.placing().startPlacing(uid, room), [{ id: 'supplies', name: 'Supplements', body: suppliesBody(p, saved) }, { id: 'property', name: 'Property', body: realtyBody(p, h.realtyActions(), p.save.portfolio.holdings.length ? 'mine' : 'market') }]);
          break;
        case 'gym_counter':
          screen = gymStoreScreen(p, close, saved, station?.tab);
          break;
        case 'style_coach':
          screen = styleCoachScreen(p, close, changed, (station?.tab ?? 'boxing_gym') as FightGym['id']);
          break;
        case 'recruit': {
          const before = new Set(p.save.companions.recruited);
          screen = recruitScreen(p, station?.tab ?? '', close, () => {
            saved();
            h.markDirty();
            // Hired here: they get up from their seat when the bar's rebuilt, not stand there waiting for hire.
            h.hired(p.save.companions.recruited.find((id) => !before.has(id)));
          }, () => {
            h.ui().replaceAll(null);
            h.backToPlay();
            const def = COMPANIONS[station?.tab ?? ''];
            if (station && def && w.startChallenge(station, def)) h.hud().toast(`${def.nickname} squares up. Beat them and they’ll join you.`, 'warn');
          });
          break;
        }
        case 'train':
          h.backToPlay();
          { h.training().startGymSession(station?.tab ?? ''); return; }
        case 'style_drill':
          h.backToPlay();
          { h.training().startDrill((station?.tab ?? 'boxing_gym') as FightGym['id']); return; }
        case 'sparring':
          h.backToPlay();
          if (w.duel) {
            w.stopDuel();
            return;
          }
          {
            const can = canTrain(p, SPAR_TRAINS);
            if (!can.ok) { h.hud().toast(can.reason, 'warn'); return; }
          }
          if (w.startSpar()) h.hud().toast('Gloves up. Mo hits softly and it stops before anyone’s hurt. Walk away to stop.', 'item');
          return;
        case 'garage':
          screen = workshopScreen(p, close, () => {
            saved();
            // What's in your hands may have changed (repaired, upgraded): rebuild the fighter's weapon.
            const held = p.save.held;
            if (held) w.player.equipWeapon(ITEMS[held.id].weapon!, held.hits, held.mods);
          });
          break;
        case 'storage':
          screen = storageScreen(p, h.ui(), changed, close);
          break;
        case 'sofa':
          // Sitting down to catch up is rest: fatigue drops, injuries ease, the crew recover.
          recover(p.save.gym, p.save.playTime, 25);
          h.hud().toast(h.restAtHome(), 'item');
          screen = sofaScreen(p, close, () => h.save());
          break;
        case 'contacts':
          // The landline: ring Duber on the phone.
          h.backToPlay();
          h.phone().open('cabs');
          return;
        case 'tin':
          screen = tinScreen(p, close, saved, () => {
            // Redraw the house so the desk carries the new tin; you stay where you stood.
            const w = h.world();
            if (!w || w.level.id !== 'home') return;
            close();
            h.enterArea('home', 'start', { at: { x: w.player.pos.x, z: w.player.pos.z } });
            h.hud().toast('Savings moved into the new tin', 'item');
          });
          break;
        case 'metro_board':
          { h.metro().board(); return; }
        case 'metro_train': {
          const sc = h.metro().doors(w.level.id, close);
          if (!sc) return;
          screen = sc;
          break;
        }
        case 'bank_counter':
          screen = branchScreen(p, station?.tab === 'lloyds' ? 'lloyds' : 'califax', saved, close);
          break;
        case 'atm':
          if (!atmOpen(p)) {
            h.backToPlay();
            { h.hud().toast('OUT OF SERVICE. Sorry for any inconvenience.', 'warn'); return; }
          }
          screen = atmScreen(p, h.ui(), w.level.district, bankOf(station?.tab), saved, close, (k) => h.audio().atm(k));
          break;
        case 'front_desk':
          screen = h.police().frontDesk(close);
          break;
        case 'contact':
          screen = contactScreen(p, (station?.tab ?? 'terry') as ContactId, close, h.jobActions(close), station?.tab === 'kez' && dealingOpen(p) ? (msg, rebuild) => wholesaleRows(p, msg, rebuild, saved) : undefined);
          break;
        case 'fight_club':
          screen = clubScreen(p, close, (b) => h.clubFight(w, b, close));
          break;
        case 'prep':
          screen = prepScreen(p, close, saved, changed);
          break;
        case 'radio':
          screen = radioScreen(p, h.radio(), station?.tab ?? '', close, saved);
          break;
        case 'cash_hatch':
          screen = pawnScreen(p, h.ui(), saved, close, { priceMult: 1 / PAWN_HATCH_RATE });
          h.hud().toast('Stash Converters: they pay less than Cash Degenerator in the City Centre.', 'info');
          break;
        case 'pawn_counter':
          screen = pawnScreen(p, h.ui(), saved, close, { rob: () => h.robShop('pawn', at ?? { x: 7.2, z: 0.6 }), priceMult: p.priceMult('pawn') });
          break;
        case 'bar':
          screen = barScreen(p, close, saved, () => h.robShop('pub', at ?? { x: 6.5, z: 0.6 }));
          break;
        case 'planner':
          screen = plannerScreen(p, close, saved, (uid, room) => h.placing().startPlacing(uid, room));
          break;
        case 'furniture_counter':
          screen = furnitureShopScreen(p, close, saved);
          break;
        case 'car_counter':
          screen = carDealerScreen(p, close, saved);
          break;
        case 'bike_counter':
          screen = bikeShopScreen(p, close, saved);
          break;
        case 'bike_rack':
          screen = garageBikeScreen(p, () => {
            // The garage bays change when bikes come and go: rebuild the house.
            h.ui().replaceAll(null);
            h.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
          }, saved, () => {
            h.ui().replaceAll(null);
            h.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
            h.hud().toast('Bike’s out by the front door', 'item');
          });
          break;
        case 'car':
          screen = carScreen(p, w.level.id, h.calm(), close, saved, (area, opt) => h.travel().travelTo(area, opt), () => {
            h.ui().replaceAll(null);
            h.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
            h.hud().toast('Car swapped', 'item');
          });
          break;
        case 'terminal':
          screen = terminalScreen(p, close, saved, (uid) => h.placing().startInstalling(uid), () => {
            h.ui().replaceAll(null);
            h.enterArea('basement', 'stairs', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
          });
          break;
        case 'grow_counter':
        case 'grow_display':
          screen = growShopScreen(p, close, saved, station?.tab ?? 'tents');
          break;
        case 'casino_slots':
        case 'pub_fruit':
          screen = slotsScreen(p, close, saved);
          break;
        case 'pub_darts':
          screen = dartsScreen(p, close, saved);
          break;
        case 'pub_pool':
          screen = poolScreen(p, close, saved);
          break;
        case 'casino_roulette':
          screen = rouletteScreen(p, close, saved);
          break;
        case 'casino_blackjack':
          screen = blackjackScreen(p, close, saved);
          break;
        case 'casino_cashier':
          screen = cashierScreen(p, close, saved, () => h.hud().toast('Prize won: it’s waiting at home', 'cash'));
          break;
        case 'jeweller_case':
        case 'jeweller_counter':
          screen = jewellerScreen(p, close, saved, changed, id === 'jeweller_counter' && p.save.inventory.some((x) => jewellersPiece(x.id)) ? 'sell' : station?.tab ?? 'ring', p.priceMult('jeweller'));
          break;
        case 'agent_desk':
        case 'agent_window':
          screen = estateAgentScreen(p, close, h.realtyActions(), station?.tab === 'rentals' ? 'rentals' : id === 'agent_desk' && p.save.portfolio.holdings.length ? 'mine' : 'market');
          break;
        case 'prop_info': {
          const inside = p.save.portfolio.inside;
          if (!inside) { h.resume(); return; }
          // Buying or selling changes the door and the rooms: rebuild the place on close.
          screen = propertyBrochureScreen(p, inside, () => {
            h.ui().replaceAll(null);
            h.enterArea(w.level.id, inside, { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
          }, h.realtyActions());
          break;
        }
        case 'prop_rest':
          // Your own bed in your own place: the same rest as the sofa at home.
          recover(p.save.gym, p.save.playTime, 25);
          h.hud().toast(h.restAtHome(), 'item');
          h.save();
          h.resume();
          return;
        default:
          h.resume();
          return;
      }
    return screen;
  }
}
