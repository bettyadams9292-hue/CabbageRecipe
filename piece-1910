import { manhuntRefusal } from './progress/policeForce';
import { waitScreen } from './ui/kitchenUI';
import { fastForward, type FastForward } from './ui/fastForward';
import { WaitRun, beginWait } from './world/waiting';
import { decorate, venueFor } from './ui/venueTheme';
import { addRep, REP, repIn, TIER_NAMES, tierOf, type RepTier } from './progress/reputation';
import { newRumours, rumourText } from './world/rumours';
const REP_ORDER: RepTier[] = ['hated', 'disliked', 'unknown', 'known', 'respected', 'legend'];
import { FIRMS, gbp, newsText, ownedFirms, settleFirms } from './business/firms';
import { RadioController } from './controllers/RadioController';
import { MetroController } from './controllers/MetroController';
import { addictScreen } from './ui/folkUI';
import { interp } from './render/interp';
import { TravelController } from './controllers/TravelController';
import { PlacementController } from './controllers/PlacementController';
import { TrainingController } from './controllers/TrainingController';
import { StudioShopsController } from './controllers/StudioShopsController';
import { StationsController } from './controllers/StationsController';
import { CHALLENGE_PAY, WorldEventsController } from './controllers/WorldEventsController';
import { PoliceController } from './controllers/PoliceController';
import { humanSpecLoaded, preloadHuman, type HumanSpec } from './render/human/HumanBuilder';
import { humanSpecFor, humansOn } from './render/human/HumanRig';
import { isSideStreet } from './world/sideStreets';
import { safeResume } from './progress/resume';
import { bankPrompt } from './ui/bankPrompt';
import { setHumansEnabled } from './render/human/HumanRig';
import { dealingOpen, tickPrep } from './business/dealing';
import { streetDealerScreen } from './ui/dealingUI';
import { canFight, clubOpen, enterBout, settleBout, type Bout } from './fightclub/club';
import { acceptJob, completeJob, failJob, objectiveOf, type Job } from './jobs/jobs';
import { offerScreen, type JobActions } from './ui/jobsUI';
import { AudioManager, type MusicTrack } from './audio/AudioManager';
import { moveListScreen, type Device } from './ui/moveList';
import { DT } from './core/constants';
import { TrainingMode } from './core/TrainingMode';
import { ARCHETYPE_IDS, type ArchetypeId } from './ai/archetypes';
import type { TrainingOpponent } from './core/TrainingMode';
import type { StyleId } from './styles/StyleData';
import { practiceScreen } from './ui/PracticeScreen';
import { InputManager, type InputSource, type MenuAction } from './input/InputManager';
import { GameRenderer } from './render/GameRenderer';
import { SettingsStore, type Settings } from './save/Settings';
import { Hud } from './ui/Hud';
import { HouseController, NUDGES } from './home/house';
import type { NeedKey } from './home/needs';
import { attention } from './home/needs';
import type { Screen } from './ui/UIManager';
import { TouchControls } from './ui/TouchControls';
import { UIManager } from './ui/UIManager';
import { controlsScreen, mainMenu, pauseMenu, settingsScreen } from './ui/screens';
import { characterCreator } from './ui/CharacterCreator';
import { characterSheet, confirmScreen } from './ui/CharacterSheet';
import { CharacterStore } from './save/CharacterStore';
import type { PlayerCharacter } from './character/Character';
import { randomAppearance, type CharacterAppearance } from './character/Appearance';
import { Simulation } from './core/Simulation';
import { Fighter } from './fighter/Fighter';
import { Arena } from './world/Arena';
import { STYLES } from './data/styles';
import { defaultAttributes } from './stats/Stats';
import { emptyCommand, type AttackButton } from './input/Commands';
import type { StudioFraming } from './render/StudioView';
import { parseImport, SaveStore, type Slot } from './save/SaveStore';
import { downloadText, pickTextFile, savesScreen } from './ui/savesUI';
import { newSave, Progress, type AreaId } from './progress/Progress';
import { xpForNextLevel } from './progress/catalogue';
import { STARTER_ACCESSORIES, STARTER_BOTTOMS, STARTER_SHOES, STARTER_TOPS } from './character/Appearance';
import { ITEMS } from './items/items';
import { HOTBAR_SLOTS, hotbarView, type HotbarSlot } from './items/hotbar';

import { inventoryScreen } from './ui/inventoryUI';
import { ROBBABLE, robShop } from './world/robbery';
import { book, repayCrew, timeLeft } from './world/custody';
import { World } from './world/World';
import { gateNeeds, type GateNeed } from './world/gates';
import type { BossDef } from './ai/bosses';
import { LEVELS } from './world/levels';
import type { Simulation as Sim } from './core/Simulation';
import { mapScreen } from './ui/mapUI';
import { profileScreen } from './ui/profileUI';
import { nextExit } from './map/worldMap';
import { clockOf, period, shortClock, sleepThrough, tickClock } from './world/clock';
import { ROOM_PRICE } from './world/upstairs';
import { Phone } from './ui/phone/Phone';
import { storyPauseMenu, type PauseStatus } from './ui/hub';
import type { StationDef, StationId } from './world/LevelTypes';
import { h } from './ui/dom';
import { loadCharacterModels } from './render/characterModels';
import { resolveLevel } from './property/levels';
import { BIKES, bikeHandling } from './property/catalogue';
import { STAIRWELL } from './property/home';
import { mountBike, parkBike, ridingBike, storeBike } from './property/state';
import { tickBusiness } from './business/production';
import { type RealtyActions } from './ui/realtyUI';
import { PROPERTIES } from './realty/catalogue';
import { access, settle as settlePortfolio } from './realty/portfolio';
import { COMPANIONS, COMPANION_WAITS_OUTSIDE, companionAvailable, companionRecover, crewState, followMe, relaxAtHome, winChallenge } from './companions/companions';
import { healOverTime, treatInjury } from './condition/condition';
import { applyCrewModifiers } from './companions/crewFighter';
import { SPAR_FATIGUE, SPAR_TRAINS, finishSession, recover, type RepGrade } from './training/gym';
import { themeProfile } from './render/themes';
import { TutorialManager } from './tutorial/TutorialManager';
import { DYNAMIC_LEVELS, everySetSettled, levelProgress, levelReady, prepareLevel, recordLevel } from './performance/levelAssets';
import { LevelView } from './render/LevelView';
import { PRIORITY } from './performance/requests';
import type { LevelDef } from './world/LevelTypes';
import { tutorialLibrary } from './tutorial/library';

/** How long a hotbar press waits for you to be free to act (ms). */
const HOTBAR_BUFFER_MS = 650;

/** Longest an arrival waits for its area's models before the built-in versions stand in. */
const LEVEL_WAIT_MS = 20000;

type GameState = 'menu' | 'studio' | 'playing' | 'paused' | 'transition' | 'editing' | 'training';
const MAX_STEPS_PER_FRAME = 5;

/**
 * Top-level game: owns settings, input, audio, rendering and UI, and runs
 * the fixed 60 Hz simulation inside a variable-rate render loop.
 */
/** Minutes and seconds, 3:05. */
const clock = (s: number): string => `${Math.floor(s / 60)}:${String(Math.floor(s % 60)).padStart(2, '0')}`;

export class Game {
  /** How much faster the town runs behind a wait's fast-forward (passers-by hurry past, the light moves). */
  static readonly FFWD_SPEED = 3;
  private settings = new SettingsStore();
  private input = new InputManager();
  readonly audio: AudioManager;
  private renderer: GameRenderer;
  private ui: UIManager;
  private hud: Hud;
  private phone!: Phone;
  /** The tutorial: lessons on a new game, hints later, Pause → Tutorials (src/tutorial). */
  private tutorial!: TutorialManager;
  private touch: TouchControls;
  private mode: TrainingMode | null = null;
  /** Training-ground choices, kept for the session. */
  private training: { mode: TrainingOpponent; archetype: ArchetypeId; primary: StyleId; secondary: StyleId | null } = {
    mode: 'stand',
    archetype: 'thug',
    primary: 'street',
    secondary: null,
  };
  private characters = new CharacterStore();
  private character: PlayerCharacter | null = null;
  /** Character creator / sheet preview: a one-fighter simulation on the studio set. */
  private studio: { sim: Simulation; fighter: Fighter; framing: StudioFraming; nextDemo: number; pending: CharacterAppearance | null } | null = null;
  private store = new SaveStore();
  private progress: Progress | null = null;
  private world: World | null = null;
  private worldUnsub: (() => void)[] = [];
  private fadeEl: HTMLElement;
  /** Scheduled end-of-fight screens (shown a moment after the KO). */
  private pending: { at: number; show: () => void } | null = null;
  /** Hub panel changed the save: rebuild the player when it closes. */
  private hubDirty = false;
  /** Just hired in the bar: they get up from their seat when the area's rebuilt (World justHired). */
  private justHired: string | null = null;
  /** The HUD's word, sounds, saves and result screens for what happens in the world (controllers/WorldEventsController.ts). */
  private readonly worldEvents = new WorldEventsController({
    progress: () => this.progress,
    world: () => this.world,
    time: () => this.time,
    hud: () => this.hud,
    audio: () => this.audio,
    ui: () => this.ui,
    police: () => this.police,
    travel: () => this.travel,
    tutorial: () => this.tutorial,
    save: () => this.saveGame(),
    shake: (amount) => {
      if (this.settings.get().screenShake) this.renderer.cameraRig.addShake(amount);
    },
    later: (delay, show) => {
      this.pending = { at: this.time + delay, show };
    },
    pausePlay: () => {
      this.state = 'paused';
      this.touch.release();
      this.updateTouchVisibility();
    },
    resume: () => this.resume(),
    goHome: (full) => this.goHome(full),
    knockOff: () => {
      this.knockOff = true;
    },
    koShot: () => this.koShot,
    nicked: (delay) => this.nicked(delay),
    walkStairs: (w, to, entry) => this.walkStairs(w, to, entry),
    crossSeam: (w, to, entry) => this.crossSeam(w, to, entry),
    changeArea: (area, entry, carry) => this.changeArea(area, entry, carry),
    duelEnded: (w, e) => this.duelEnded(w, e),
    openStation: (id, from) => this.openStation(id, from),
    jobOffer: (job, name) => this.jobOffer(job, name),
    streetDealer: (district) => this.streetDealer(district),
    addictAsk: (name) => this.addictAsk(name),
    benchWait: () => this.benchWait(),
    judgeBossRun: (id) => this.judgeBossRun(id),
    unlockedBy: (flag) => this.unlockedBy(flag),
    gateAfter: (boss, w) => this.gateAfter(boss, w),
  });
  /** What each station around town and at home opens (controllers/StationsController.ts). */
  private readonly stations = new StationsController({
    ui: () => this.ui,
    hud: () => this.hud,
    audio: () => this.audio,
    phone: () => this.phone,
    radio: () => this.radio,
    police: () => this.police,
    metro: () => this.metro,
    placing: () => this.placing,
    training: () => this.trainingSession,
    travel: () => this.travel,
    world: () => this.world,
    backToPlay: () => this.backToPlay(),
    resume: () => this.resume(),
    calm: () => this.calm(),
    enterArea: (area, entry, opts) => this.enterArea(area, entry, opts),
    save: () => this.saveGame(),
    markDirty: () => {
      this.hubDirty = true;
    },
    hired: (id) => {
      if (id) this.justHired = id;
    },
    realtyActions: () => this.realtyActions(),
    jobActions: (close) => this.jobActions(close),
    clubFight: (w, b, close) => this.clubFight(w, b, close),
    robShop: (shop, at) => this.robShop(shop, at),
    restAtHome: () => this.restAtHome(),
  });
  /** JD Streets, the barber and the tattooist on the studio set (controllers/StudioShopsController.ts). */
  private readonly studioShops = new StudioShopsController({
    progress: () => this.progress,
    world: () => this.world,
    ui: () => this.ui,
    show: (screen) => this.ui.replaceAll(screen),
    enterStudio: (look, chair) => {
      this.enterStudio(look);
      if (chair) {
        this.inChair = true;
        this.updateStudioPanel();
      }
    },
    studioUp: () => !!this.studio,
    preview: (look) => {
      if (this.studio) this.studio.pending = look;
    },
    frame: (f) => {
      if (this.studio) this.studio.framing = f;
      this.renderer.setStudioFraming(f);
    },
    rotate: (d) => this.renderer.rotateStudio(d),
    setYaw: (y) => this.renderer.setStudioYaw(y),
    enterArea: (area, entry, opts) => this.enterArea(area, entry, opts),
    rob: (at) => this.robShop('threads', at),
    save: () => this.saveGame(),
  });
  /** Home gym sessions and fighting-gym drills (controllers/TrainingController.ts). */
  private readonly trainingSession = new TrainingController({
    progress: () => this.progress,
    world: () => this.world,
    toast: (t, k) => this.hud.toast(t, k),
    overlay: (el) => this.uiRoot.append(el),
    setState: (st) => {
      this.state = st;
    },
    touchControls: () => this.updateTouchVisibility(),
    backToPlay: () => this.backToPlay(),
    enterArea: (area, entry, opts) => this.enterArea(area, entry, opts),
    save: () => this.saveGame(),
  });
  /** Placing furniture and basement kit, and Edit home (controllers/PlacementController.ts). */
  private readonly placing = new PlacementController({
    progress: () => this.progress,
    world: () => this.world,
    toast: (t, k) => this.hud.toast(t, k),
    show: (screen) => this.ui.replaceAll(screen),
    overlay: (el) => this.uiRoot.append(el),
    enterArea: (area, entry, opts) => this.enterArea(area, entry, opts),
    setState: (st) => {
      this.state = st;
    },
    touchControls: () => this.updateTouchVisibility(),
    releaseInput: () => {
      this.touch.release();
      this.input.flush();
    },
    setGhost: (item, colour, at, ok) => this.renderer.setGhost(item, colour, at, ok),
    save: () => this.saveGame(),
  });
  /** Cabs, driving and Run there (controllers/TravelController.ts). */
  private readonly travel = new TravelController({
    world: () => this.world,
    progress: () => this.progress,
    time: () => this.time,
    calm: () => this.calm(),
    toast: (t, k) => this.hud.toast(t, k),
    play: () => {
      this.ui.replaceAll(null);
      this.state = 'playing';
    },
    backToPlay: () => this.backToPlay(),
    putPhoneAway: () => {
      if (!this.phone.isOpen) return;
      this.ui.setHost(null);
      this.ui.replaceAll(null);
      this.phone.dismiss();
    },
    dismount: () => this.dismount(),
    goHome: () => this.goHome(false),
    goTo: (area, entry) => this.changeArea(area, entry, this.world?.carry() ?? null),
    save: () => this.saveGame(),
    flushInput: () => this.input.flush(),
  });
  /** The house's activities: cooking, eating, washing, sleeping. */
  private house!: HouseController;
  private state: GameState = 'menu';
  /** The Metro's wiring (controllers/MetroController.ts). */
  private readonly metro = new MetroController({
    progress: () => this.progress,
    backToPlay: () => this.backToPlay(),
    play: () => {
      this.ui.replaceAll(null);
      this.state = 'playing';
    },
    toast: (t, k) => this.hud.toast(t, k),
    goTo: (area, entry) => this.changeArea(area, entry, this.world?.carry() ?? null),
  });
  /** CaliLabs FM: the earbuds and the radios at home (controllers/RadioController.ts). */
  readonly radio = new RadioController({
    progress: () => this.progress,
    settings: () => this.settings.get(),
    inGame: () => !!this.progress && this.state !== 'menu' && this.state !== 'studio',
    where: () => (this.world ? { area: this.world.level.id, x: this.world.player.pos.x, z: this.world.player.pos.z } : null),
    fight: () => (!this.world ? 'none' : this.world.activeBoss || this.world.clubBout ? 'big' : this.world.fightOn ? 'fight' : 'none'),
    down: () => !!this.world?.player.isKO,
  });
  private readonly police = new PoliceController({
    progress: () => this.progress,
    world: () => this.world,
    show: (screen) => this.ui.replaceAll(screen),
    resume: () => {
      this.ui.replaceAll(null);
      this.state = 'playing';
      this.updateTouchVisibility();
    },
    toast: (t, k) => this.hud.toast(t, k),
    notify: (t, k) => this.hud.notify(t, k),
    save: () => void this.saveGame(),
    nicked: (delay) => this.nicked(delay),
    // Leaving custody (bail, the cell): health and stamina aren't carried, as before.
    goTo: (area, entry) => this.changeArea(area, entry, null),
  });
  private unsubscribe: (() => void)[] = [];
  private accumulator = 0;
  /** Slow motion: how fast game time runs (1 = normal), and how many real seconds of slowness are left. */
  private timeScale = 1;
  private slowLeft = 0;
  private slowScale = 1;
  private lastCleanNotice = -99;
  private last = 0;
  private time = 0;

  constructor(gameRoot: HTMLElement, private readonly uiRoot: HTMLElement) {
    const s = this.settings.get();
    this.audio = new AudioManager(s);
    this.audio.onUnlock((ctx, out) => this.radio.engine.attach(ctx, out));
    this.renderer = new GameRenderer(gameRoot, s.quality, s.lighting);
    setHumansEnabled(s.quality !== 'low');
    this.renderer.onFootstep = () => this.audio.step();
    this.ui = new UIManager(uiRoot);
    // Screens opened in play look like the place they're opened in; menus and the phone keep their own look.
    this.ui.decorate = (el) => {
      // The studio (trying on clothes, the barber's and tattoo chairs) has no world: it's still the place you're in.
      const where = this.world?.level.id ?? (this.state === 'studio' ? this.placeId : null);
      if (this.state === 'menu' || this.phone?.isOpen || !where) return;
      decorate(el, venueFor(where, this.lastStation), where);
      this.lastStation = null;
    };
    this.house = new HouseController({
      world: () => this.world,
      progress: () => this.progress,
      fx: (key, spec) => this.renderer.house.set(key, spec),
      sound: (kind) => this.audio.house(kind),
      loop: (id, on) => this.audio.loop(id, on),
      toast: (text, kind) => this.hud.toast(text, kind ?? 'info'),
      nudge: (text) => this.hud.remember(text, 'warn'),
      say: (text) => this.world && this.hud.speech(this.world.player, '', text),
      panel: (make, closed) => this.housePanel(make, closed),
      refresh: () => {
        if (this.world && this.progress) this.progress.applyModifiers(this.world.player, this.world.difficulty);
      },
      save: () => this.saveGame(),
      restAtHome: () => this.restAtHome(),
      wait: (minutes, label, home, done) => this.startWait(minutes, label, home, done),
    });
    this.ui.onNavigate = () => this.audio.uiMove();
    this.ui.onConfirm = () => this.audio.uiConfirm();

    this.hud = new Hud({
      setMode: (m) => this.setTrainingMode(m),
      nextOpponent: () => this.nextOpponent(),
      reset: () => this.resetPositions(),
      pause: () => this.pause(),
      map: () => {
        if (this.state === 'playing') this.openMap();
      },
      inventory: () => {
        if (this.state === 'playing' && this.world) this.openInventory();
      },
      character: () => {
        if (this.state === 'playing' && this.world) this.openProfile();
      },
      use: () => {
        if (this.state === 'playing') this.input.useFromTouch();
      },
      zoom: () => {
        if (this.state === 'playing') this.toggleRoomZoom();
      },
      editHome: () => {
        if (this.state === 'playing') this.placing.openEditHome();
      },
      phone: () => this.togglePhone(),
      bail: () => this.pussyOut(),
      hotbar: (slot) => this.input.hotbarFromScreen(slot, this.touchWanted() ? 'touch' : 'keyboard'),
    });
    this.hud.setZoomed(0);
    this.tutorial = new TutorialManager(
      {
        progress: () => (this.world ? this.progress : null),
        world: () => this.world,
        playing: () => this.state === 'playing' && !this.ui.isOpen && !this.phone?.isOpen,
        device: () => (this.touchWanted() ? 'touch' : this.input.lastDevice === 'gamepad' ? 'gamepad' : 'keyboard'),
        hintsOn: () => this.settings.get().tutorialHints,
        save: () => this.saveGame(),
        sound: (k) => (k === 'step' ? this.audio.uiMove() : this.audio.uiConfirm()),
        playerScreenX: () => {
          const pl = this.world?.player;
          const at = pl ? this.renderer.screenOf(pl.pos.x, 1, pl.pos.z) : null;
          return at ? at.x / Math.max(1, window.innerWidth) : null;
        },
      },
      this.hud.lesson,
    );
    this.phone = new Phone({
      wiki: {
        device: () => (this.input.lastDevice === 'gamepad' ? 'gamepad' : this.touchWanted() ? 'touch' : 'keyboard'),
        styles: () => {
          const p = this.activePlayer;
          return p ? [p.primaryStyle, ...(p.secondaryStyle ? [p.secondaryStyle] : [])] : [];
        },
        tech: (id) => this.activePlayer?.techLevel(id) ?? 5,
      },
      progress: () => this.progress,
      here: () => (this.world ? { area: this.world.level.id as AreaId, calm: this.calm(), x: this.world.player.pos.x } : null),
      setDestination: (area) => {
        if (!this.progress) return;
        this.progress.save.destination = area;
        this.saveGame();
      },
      objective: () => this.hud.objectiveText(),
      messages: () => this.hud.messages(),
      markRead: () => this.hud.markRead(),
      unread: () => this.hud.unreadCount(),
      travel: (area, opt) => this.travel.travelTo(area, opt),
      saved: () => this.saveGame(),
      atHome: () => this.world?.level.id === 'home',
      editHome: () => {
        this.backToPlay();
        this.placing.openEditHome();
      },
      // These open their screens inside the phone (the UI manager's host is the phone's app view).
      openMap: () => this.openMap(),
      openBag: () => this.openInventory(),
      openMe: (tab) => this.openProfile(tab),
      openSettings: () => this.ui.replaceAll(settingsScreen(this.settings, this.ui)),
      host: (el) => this.ui.setHost(el),
      hosting: () => this.ui.hosted && this.ui.isOpen,
      closeHosted: () => {
        const top = this.ui.top;
        if (top?.onBack) top.onBack();
        else this.ui.replaceAll(null);
        // Whatever it left open (a confirm), it all goes.
        if (this.ui.isOpen && this.ui.hosted) this.ui.replaceAll(null);
      },
      shown: (open, launching) => {
        this.tutorial?.feed({ type: 'phone', open });
        if (open) {
          this.state = 'paused';
          this.input.flush();
          this.touch.release();
          this.updateTouchVisibility();
          document.body.classList.add('phone-on');
        } else {
          document.body.classList.remove('phone-on');
          if (!launching) this.backToPlay();
        }
      },
      sound: (kind) => (kind === 'tap' ? this.audio.uiConfirm() : this.audio.uiMove()),
      radio: () => this.radio,
    });
    this.hud.el.style.display = 'none';
    uiRoot.append(this.hud.el);
    this.hud.attach();

    this.touch = new TouchControls(this.input);
    uiRoot.append(this.touch.el);
    this.fadeEl = h('div', { class: 'fade' });
    uiRoot.append(this.fadeEl);

    this.input.onMenu((a, src, fightKey) => this.onMenuAction(a, src, fightKey));
    uiRoot.append(this.phone.el);
    this.ui.onHostEmpty = () => this.phone.hostEmptied();
    window.addEventListener('keydown', (e) => this.onKey(e));
    // Training games hold buttons down: they need to hear the key come back up.
    window.addEventListener('keyup', (e) => {
      if (this.state === 'training') this.trainingSession.trainingKey(e);
    });

    // Audio can only start after a user gesture.
    const unlock = () => {
      this.audio.unlock();
      this.audio.startAmbience();
    };
    window.addEventListener('pointerdown', unlock);
    window.addEventListener('keydown', unlock);

    this.settings.onChange((next) => this.applySettings(next));
    this.applySettings(s);

    // Story save (falls back to the backup, or migrates a Stage 1-3 fighter).
    const loaded = this.store.load();
    if (loaded) {
      this.progress = new Progress(loaded.save);
      this.character = loaded.save.character;
    } else {
      this.character = this.characters.load();
    }
    window.addEventListener('resize', () => this.updateStudioPanel());
    this.showMainMenu();
    if (loaded?.recovered) this.hud.notify(`Your last save was damaged: loaded from its ${loaded.from ?? 'backup'}`, 'warn');

    document.addEventListener('visibilitychange', () => {
      if (document.hidden && this.state === 'playing') this.pause();
      this.audio.setPageHidden(document.hidden);
      // Back from another tab: the first frame counts as one normal frame, not the time away (which would
      // read as a slow frame and could drop the resolution).
      if (!document.hidden) this.last = 0;
    });
    // Closing the tab mid-trip: keep the save current (area and entry were saved on arrival).
    window.addEventListener('pagehide', () => {
      if (this.progress) this.saveGame();
    });

    requestAnimationFrame((t) => this.frame(t));
  }

  // ---- flow ----------------------------------------------------------------

  private showMainMenu(): void {
    this.travel.cancel();
    this.tutorial?.stop();
    this.state = 'menu';
    this.studio = null;
    this.leaveWorld();
    this.unwire();
    // The alley, with your fighter in it, sits behind the main menu.
    this.mode = new TrainingMode({ character: this.character });
    this.renderer.attach(this.mode.sim);
    this.hud.el.style.display = 'none';
    this.updateTouchVisibility();
    const p = this.progress;
    const cont = p ? `${p.save.character.name} \u00b7 level ${p.save.level} \u00b7 ${LEVELS[p.save.area].district}` : null;
    this.ui.replaceAll(
      mainMenu(!!this.character, cont, {
        newGame: () => this.whenLoaded(() => this.newGame()),
        continue: () => this.whenLoaded(() => this.continueStory()),
        training: () => this.whenLoaded(() => this.startTraining()),
        character: () => this.whenLoaded(() => this.openSheet()),
        settings: () => this.ui.push(settingsScreen(this.settings, this.ui)),
        controls: () => this.ui.push(controlsScreen(this.ui)),
        saves: () => this.whenLoaded(() => this.openSaves(false)),
      }),
    );
  }

  /**
   * The 3D (characters, the street kits, props, animation) loads in the background while the menu's up, so the
   * menu shows at once (main.ts). Anything that needs it waits here, with a loading bar, the first time.
   */
  assets: { ready: Promise<unknown>; progress: () => number } = { ready: Promise.resolve(), progress: () => 1 };

  get lowGraphics(): boolean {
    return this.settings.get().quality === 'low';
  }
  private assetsDone = false;
  private assetsWaiting = false;

  private whenLoaded(go: () => void): void {
    if (this.assetsDone) return go();
    if (this.assetsWaiting) return;
    this.assetsWaiting = true;
    const overlay = this.loadingOverlay('Loading the streets', () => this.assets.progress());
    // Only what every location uses is waited for here; each area's own models load as you go to it (enterArea).
    // Every download gives up after a while (performance/assetFetch.ts), so this always finishes.
    void this.assets.ready.then(() => {
      overlay.remove();
      this.assetsDone = true;
      this.assetsWaiting = false;
      go();
    }, () => {
      overlay.remove();
      this.assetsWaiting = false;
    });
  }

  /** The loading bar over the screen (`progress` 0–1). `remove()` takes it away. */
  private loadingOverlay(label: string, progress: () => number): { remove(): void } {
    // The boot screen's look (index.html: .hg-load): the logo over a darkened street, a fine bar, the per cent.
    const bar = h('div', { class: 'hg-load-fill' });
    const pct = h('span', { class: 'hg-load-pct', text: '0%' });
    const wait = h('div', { class: 'hg-load', role: 'status', 'aria-live': 'polite' },
      h('img', { class: 'hg-load-logo', src: '/icons/hg/logo.webp', alt: 'Hard Graft', draggable: 'false' }),
      h('div', { class: 'hg-load-meter' }, h('div', { class: 'hg-load-track' }, bar), h('div', { class: 'hg-load-row' }, h('span', { text: label }), pct)),
    );
    document.body.append(wait);
    const tick = setInterval(() => {
      const k = Math.max(0, Math.min(1, progress()));
      bar.style.width = `${Math.round(4 + k * 96)}%`;
      pct.textContent = `${Math.round(k * 100)}%`;
    }, 120);
    return {
      remove: () => {
        clearInterval(tick);
        wait.style.opacity = '0';
        setTimeout(() => wait.remove(), 280);
      },
    };
  }

  private newGame(): void {
    if (!this.character) {
      this.openCreator('new');
      return;
    }
    this.ui.push(
      confirmScreen(
        'Start again?',
        `This replaces ${this.character.name} and all story progress.`,
        'Start a new fighter',
        'Keep my fighter',
        () => this.openCreator('new'),
        () => this.ui.pop(),
      ),
    );
  }

  // ---- studio: character creator and sheet ------------------------------------

  private enterStudio(appearance: CharacterAppearance): void {
    this.inChair = false;
    const sim = new Simulation(new Arena({ minX: -0.5, maxX: 0.5, minZ: -0.3, maxZ: 0.3 }, 'Studio'), 99);
    const fighter = sim.add(
      new Fighter({
        id: 1,
        name: 'Preview',
        team: 'player',
        attributes: defaultAttributes(5),
        style: STYLES.street,
        appearance,
      }),
    );
    fighter.facing = 1;
    this.mode = null;
    this.leaveWorld();
    this.unwire();
    this.renderer.attachStudio(sim);
    this.studio = { sim, fighter, framing: 'full', nextDemo: 120, pending: null };
    this.state = 'studio';
    this.hud.el.style.display = 'none';
    this.updateTouchVisibility();
    this.updateStudioPanel();
  }

  private updateStudioPanel(): void {
    if (!this.studio) return;
    const portrait = window.innerHeight > window.innerWidth && window.innerWidth < 760;
    this.renderer.setStudioPanel(portrait ? (this.inChair ? 'chair' : 'bottom') : 'left');
  }

  /** In the barber's chair: on an upright phone the face sits higher, above the board of cuts. */
  private inChair = false;

  /** @param back where 'edit' returns to: the character sheet, or home (the wardrobe). */
  private openCreator(mode: 'new' | 'edit', back: 'sheet' | 'home' = 'sheet', at?: { x: number; z: number }): void {
    const existing = mode === 'edit' ? this.character ?? undefined : undefined;
    const startLook = existing?.appearance ?? stripLocked(characterCreatorDefault());
    const isLocked = starterLocked;
    const returnTo = () => (back === 'home' ? this.enterArea('home', 'start', { at }) : this.openSheet());
    this.enterStudio(startLook);
    const screen = characterCreator(
      mode,
      {
        preview: (a) => {
          // Batch rebuilds to once per frame while sliders are dragged.
          if (this.studio) this.studio.pending = a;
        },
        frame: (f) => {
          if (!this.studio) return;
          this.studio.framing = f;
          this.renderer.setStudioFraming(f);
        },
        rotate: (d) => this.renderer.rotateStudio(d),
        done: ({ character, appearance }) => {
          if (mode === 'new' && character) {
            this.character = character;
            this.progress = new Progress(newSave(character));
          } else if (this.character) {
            this.character = { ...this.character, appearance };
            if (this.progress) this.progress.save.character = this.character;
          }
          // The training ground still reads the Stage 1-3 store.
          if (this.character) this.characters.save(this.character);
          if (this.progress && !this.saveGame()) this.hud.notify('Couldn\u2019t save: your browser blocked storage', 'warn');
          if (mode === 'new') this.startStory(true);
          else returnTo();
        },
        cancel: () => (mode === 'edit' ? returnTo() : this.showMainMenu()),
      },
      existing,
      startLook,
      isLocked,
    );
    this.ui.replaceAll(screen);
  }

  private openSheet(back: 'menu' | 'home' = 'menu', at?: { x: number; z: number }): void {
    if (!this.character) return this.showMainMenu();
    this.enterStudio(this.character.appearance);
    this.renderer.setStudioFraming('full');
    this.ui.replaceAll(
      characterSheet(this.character, {
        editLook: () => this.openCreator('edit', back === 'home' ? 'home' : 'sheet', at),
        back: () => (back === 'home' ? this.enterArea('home', 'start', { at }) : this.showMainMenu()),
      }),
    );
  }

  /** Scripted shadow-boxing for the preview model, so you see your fighter move. */
  private stepStudio(dt: number): void {
    const st = this.studio;
    if (!st) return;
    if (st.pending) {
      this.renderer.setPreviewAppearance(st.fighter, st.pending);
      st.pending = null;
    }
    this.accumulator += dt;
    let steps = 0;
    while (this.accumulator >= DT && steps < MAX_STEPS_PER_FRAME) {
      const cmd = emptyCommand();
      if (st.sim.frame >= st.nextDemo) {
        st.nextDemo = st.sim.frame + 150 + Math.floor(Math.random() * 90);
        if (st.framing === 'full') {
          const buttons: AttackButton[] = ['lp', 'lp', 'hp', 'lk', 'hk'];
          cmd.pressed[buttons[Math.floor(Math.random() * buttons.length)]] = true;
        }
      }
      st.sim.step(new Map([[st.fighter.id, cmd]]));
      st.fighter.vitals.reset();
      st.fighter.pos.x = 0;
      st.fighter.pos.z = 0;
      this.accumulator -= DT;
      steps++;
    }
    if (steps === MAX_STEPS_PER_FRAME) this.accumulator = 0;
  }

  private startTraining(): void {
    this.audio.unlock();
    this.audio.startAmbience();
    this.unwire();
    this.leaveWorld();
    this.studio = null;
    const t = this.training;
    this.mode = new TrainingMode({ touch: this.touchWanted(), character: this.character, practice: { primary: t.primary, secondary: t.secondary } });
    this.mode.archetype = t.archetype;
    this.mode.setMode(t.mode);
    this.renderer.attach(this.mode.sim);
    this.wire(this.mode.sim);
    this.hud.setStory(false);
    this.hud.setMode(t.mode, t.archetype);
    this.ui.replaceAll(null);
    this.hud.el.style.display = 'block';
    this.state = 'playing';
    this.accumulator = 0;
    // A bag bought or swapped in a shop goes straight on you.
    if (this.world && this.progress) this.renderer.viewOf(this.world.player)?.setBag(this.progress.save.worn.back?.id ?? null);
    this.input.flush();
    this.updateTouchVisibility();
    this.hud.notify('TRAINING GROUND', 'big');
  }

  /** What the pause menu's card shows. */
  private pauseStatus(): PauseStatus | undefined {
    const p = this.progress;
    const w = this.world;
    if (!p || !w) return undefined;
    const s = p.save;
    return {
      place: w.level.name,
      district: w.level.district,
      clock: shortClock(clockOf(p)),
      cash: s.cash.pocket,
      level: s.level,
      xp: s.xp / Math.max(1, xpForNextLevel(s.level)),
      health: w.player.vitals.health,
      maxHealth: w.player.vitals.maxHealth,
      objective: this.hud.objectiveText(),
    };
  }

  private pause(): void {
    if (this.state !== 'playing') return;
    this.state = 'paused';
    this.input.flush();
    this.touch.release();
    this.updateTouchVisibility();
    if (this.world) {
      const w = this.world;
      const atHome = w.level.id === 'home';
      this.ui.replaceAll(
        storyPauseMenu({
          resume: () => this.resume(),
          inventory: () => this.openInventory(),
          map: () => {
            this.state = 'playing';
            this.openMap();
          },
          character: () => {
            this.state = 'playing';
            this.openProfile();
          },
          home: atHome || w.locked || w.player.isKO || this.progress?.save.police.serving ? null : () => this.goHome(false),
          homeWhy: this.progress?.save.police.serving ? 'Not while you\u2019re doing your time' : atHome ? '' : 'Can\u2019t head home in the middle of a fight',
          save: () => this.openSaves(true),
          settings: () => this.ui.push(settingsScreen(this.settings, this.ui)),
          // Controls and Moves are GraftWiki articles on the phone: the pause menu goes, the phone comes up on them.
          controls: () => this.wikiFromPause('controls'),
          moves: () => this.wikiFromPause('moves'),
          tutorials: () => this.openTutorials(),
          quit: () => {
            this.saveGame();
            this.showMainMenu();
          },
        }, this.pauseStatus()),
      );
      this.pauseShown = true;
      this.tutorial.feed({ type: 'pause', open: true });
      return;
    }
    this.ui.replaceAll(
      pauseMenu({
        resume: () => this.resume(),
        settings: () => this.ui.push(settingsScreen(this.settings, this.ui)),
        controls: () => this.ui.push(controlsScreen(this.ui)),
        moves: () => this.openMoves(),
        practice: () =>
          this.ui.push(
            practiceScreen(this.training.primary, this.training.secondary, this.ui, (primary, secondary) => {
              this.training.primary = primary;
              this.training.secondary = secondary;
              this.mode?.setPracticeStyles(primary, secondary);
            }),
          ),
        quit: () => this.quitToMenu(),
      }),
    );
  }

  /** From the pause menu to a GraftWiki article on the phone (the training ground, with no save, keeps the old screens). */
  private wikiFromPause(page: 'controls' | 'moves'): void {
    if (!this.progress) {
      if (page === 'controls') this.ui.push(controlsScreen(this.ui));
      else this.openMoves();
      return;
    }
    if (this.phoneHeld()) return;
    this.ui.replaceAll(null);
    this.phone.openWiki(page);
  }

  /** Booked in at the station: the desk has your phone till you walk out (no cabs home). Says so; true if held. */
  private phoneHeld(): boolean {
    if (!this.progress?.save.police.custody) return false;
    this.hud.toast('They took your phone at the custody desk. You get it back when you walk out of the station.', 'warn');
    return true;
  }

  /** Pause → Moves: the player's style (and second style), named for the controller in hand. */
  private openMoves(): void {
    const p = this.activePlayer;
    if (!p) return;
    const styles = [p.primaryStyle, ...(p.secondaryStyle ? [p.secondaryStyle] : [])];
    const device: Device = this.input.lastDevice === 'gamepad' ? 'gamepad' : this.touchWanted() ? 'touch' : 'keyboard';
    this.ui.push(moveListScreen(styles, device, () => this.ui.pop(), (id) => p.techLevel(id)));
  }

  /** Back to the game from a station that opened nothing (or handed over to something else): controls back too. */
  private backToPlay(): void {
    // With the phone up, play stays stopped: closing an app inside it goes back to its home screen.
    if (this.phone?.isOpen) return;
    this.state = 'playing';
    this.accumulator = 0;
    this.input.flush();
    this.updateTouchVisibility();
  }

  private resume(): void {
    if (this.state !== 'paused') return;
    this.ui.replaceAll(null);
    if (this.phone?.isOpen) return;
    this.state = 'playing';
    this.accumulator = 0;
    this.input.flush();
    this.updateTouchVisibility();
    if (this.pauseShown) {
      this.pauseShown = false;
      this.tutorial.feed({ type: 'pause', open: false });
    }
  }

  /** The pause menu is up (so closing it tells the tutorial you've resumed). */
  private pauseShown = false;

  /** Pause → Tutorials: every lesson, its status, replays (src/tutorial/library.ts). */
  private openTutorials(): void {
    const p = this.progress;
    if (!p) return;
    const play = () => {
      this.ui.replaceAll(null);
      this.resume();
    };
    this.ui.push(
      tutorialLibrary(p, {
        replay: (id) => {
          this.tutorial.replayChapter(id);
          play();
        },
        hint: (id) => {
          this.tutorial.showHint(id);
          play();
        },
        guide: (id) => {
          this.tutorial.startGuide(id, true);
          play();
        },
        resume: () => {
          this.tutorial.resumeAll();
          play();
        },
        skip: () => {
          this.tutorial.skipAll();
          play();
        },
        back: () => this.ui.pop(),
        atHome: () => this.world?.level.id === 'home',
      }),
    );
  }

  private quitToMenu(): void {
    this.showMainMenu();
  }

  private setTrainingMode(m: TrainingOpponent): void {
    this.training.mode = m;
    this.mode?.setMode(m);
    this.renderer.syncFighters();
    this.hud.setMode(m, this.training.archetype);
    this.hud.notify(m === 'spar' ? this.mode?.enemies[0]?.name.toUpperCase() ?? 'SPAR' : m === 'group' ? 'THREE OF THEM' : 'TRAINING', 'info');
  }

  private nextOpponent(): void {
    const i = ARCHETYPE_IDS.indexOf(this.training.archetype);
    this.training.archetype = ARCHETYPE_IDS[(i + 1) % ARCHETYPE_IDS.length];
    if (this.mode) this.mode.archetype = this.training.archetype;
    this.setTrainingMode('spar');
  }

  private resetPositions(): void {
    if (!this.mode) return;
    this.mode.player.respawn();
    this.mode.setMode(this.mode.mode);
    this.renderer.syncFighters();
    this.hud.notify('RESET', 'info');
  }


  // ---- story mode ---------------------------------------------------------------

  private get activePlayer(): Fighter | null {
    return this.world?.player ?? this.mode?.player ?? null;
  }

  private saveGame(): boolean {
    if (!this.progress) return false;
    this.world?.syncCompanion();
    this.progress.save.savedAt = new Date().toISOString();
    const ok = this.store.write(this.progress.save);
    // Say so when a save doesn't take (at most once a minute), and why: storage full or blocked, or the game
    // refusing to save something it couldn't load back (the last good save is kept either way).
    if (!ok && performance.now() - this.saveWarnedAt > 60_000) {
      this.saveWarnedAt = performance.now();
      this.hud.notify(
        this.store.lastError === 'invalid'
          ? 'Couldn’t save: something in this game wouldn’t load back, so your last save is kept.'
          : 'Couldn’t save: the browser’s storage is full or blocked. Pause → Save → Download keeps a copy.',
        'warn',
      );
    }
    return ok;
  }

  private saveWarnedAt = -Infinity;

  /** Development performance numbers (main.ts exposes them as `__perf()` on dev and ?perf pages). */
  perfReport(): unknown {
    return this.renderer.perf.report();
  }

  /** The saves screen: slots, save, load, download and bring in a backup, empty a slot (ui/savesUI.ts). */
  private openSaves(inGame: boolean): void {
    const store = this.store;
    const close = () => this.ui.pop();
    const fromFile = (slot: Slot, done: (msg: string, bad: boolean) => void) =>
      pickTextFile((text) => {
        if (text === null) return done('No file read.', true);
        const r = parseImport(text);
        if (!r.ok) return done(r.why, true);
        if (!store.importInto(r.save, slot)) return done('Couldn’t write it: storage is full or blocked.', true);
        // Brought into the slot you're playing: the game you're in is that save now.
        if (store.slot === slot && this.progress) {
          this.progress = new Progress(r.save);
          this.character = r.save.character;
          this.ui.replaceAll(null);
          this.continueStory();
          return;
        }
        done(`${r.save.character.name} (level ${r.save.level}) is in slot ${slot}.`, false);
      });
    const loadSlot = (slot: Slot) => {
      if (inGame) this.saveGame();
      const got = store.load(slot);
      if (!got) return;
      store.slot = slot;
      this.progress = new Progress(got.save);
      this.character = got.save.character;
      this.ui.replaceAll(null);
      this.continueStory();
      if (got.recovered) this.hud.notify(`Loaded from the slot’s ${got.from ?? 'backup'}: its last save was damaged`, 'warn');
    };
    this.ui.push(
      savesScreen({
        slots: () => store.slots(),
        current: () => (this.progress ? store.slot : null),
        saveNow: inGame ? () => this.saveGame() : null,
        saveTo: inGame
          ? (slot) => {
              const was = store.slot;
              store.slot = slot;
              const ok = this.saveGame();
              if (!ok) store.slot = was;
              return ok;
            }
          : null,
        load: loadSlot,
        fresh: (slot) => {
          if (inGame) this.saveGame();
          store.slot = slot;
          this.progress = null;
          this.character = null;
          this.ui.replaceAll(null);
          this.openCreator('new');
        },
        exportSlot: (slot) => {
          const text = store.exportSlot(slot);
          const name = store.slots().find((x) => x.slot === slot)?.name || 'fighter';
          return !!text && downloadText(`hard-graft-${name.toLowerCase().replace(/[^a-z0-9]+/g, '-')}-slot${slot}-${new Date().toISOString().slice(0, 10)}.hgsave`, text);
        },
        importFile: fromFile,
        remove: (slot) => store.clearSlot(slot),
        close,
      }),
    );
  }

  private continueStory(): void {
    if (!this.progress) return this.newGame();
    this.startStory(false);
  }

  private startStory(fresh: boolean): void {
    const p = this.progress!;
    this.audio.unlock();
    this.audio.startAmbience();
    if (fresh) {
      this.enterArea('home', 'start');
      if (p.save.tutorial.essentialDone) this.hud.toast('Have a look round the house. The front door’s in the living room.', 'info');
      return;
    }
    // Still doing time: back in the cell, whatever the save says.
    if (p.save.police.serving) return this.enterArea('police_station' as AreaId, 'cell');
    const { area, entry } = safeResume(p);
    this.enterArea(area, entry);
  }

  /** Build an area and drop the player in. Saves where you are so a closed tab resumes here. */
  /**
   * Go to an area once its models are in. Usually they already are (the area you're in loads its doors' and
   * neighbours' models in the background, `prepareAround`); if not, play holds behind the loading bar until they
   * are (or LEVEL_WAIT_MS passes and the built-in versions stand in), so a room is never built with pieces missing.
   * `then` runs once you're there.
   */
  private enterArea(area: AreaId, entry: string, opts: { carry?: { health: number; stamina: number } | null; at?: { x: number; z: number } } = {}, then?: () => void): void {
    // Home, the basement and the estate depend on what you own: list what this visit's version needs, so it
    // waits for those models only (a property interior still waits for every set).
    if (this.progress && area !== 'property' && DYNAMIC_LEVELS.has(area) && !everySetSettled()) {
      const p = this.progress;
      const level = resolveLevel(area, p.save);
      // What the view draws comes from the level and what you own (furniture, the car, flags).
      const key = JSON.stringify([level, p.save.property ?? null, p.save.flags ?? null]);
      recordLevel(area, () => new LevelView(level, p).dispose(), key);
    }
    if (levelReady(area) && this.ownLookLoaded()) {
      this.enterAreaNow(area, entry, opts);
      then?.();
      return;
    }
    const token = ++this.arrivalToken;
    const was = this.state;
    // From the menus the menu stays up (nothing 3D is drawn there); from play, play stops while it waits.
    if (was !== 'menu' && was !== 'studio') this.state = 'transition';
    this.touch.release();
    const overlay = this.loadingOverlay('Loading', () => levelProgress(area));
    const timer = window.setTimeout(() => go(), LEVEL_WAIT_MS);
    const go = (): void => {
      window.clearTimeout(timer);
      overlay.remove();
      if (token !== this.arrivalToken) return;
      this.arrivalToken++;
      if (!this.progress) {
        this.state = was;
        return;
      }
      this.enterAreaNow(area, entry, opts);
      then?.();
    };
    // Your own clothes too (clothes load when first worn): you never turn up half-dressed.
    void Promise.all([prepareLevel(area, PRIORITY.now), this.loadOwnLook()]).then(go);
  }

  /** The spec of your own look, for the MakeHuman builder (null with the older models). */
  private ownSpec(): HumanSpec | null {
    const a = this.progress?.save.character.appearance;
    return a && humansOn() ? humanSpecFor(a, false) : null;
  }

  private ownLookLoaded(): boolean {
    const s = this.ownSpec();
    return !s || humanSpecLoaded(s);
  }

  private loadOwnLook(): Promise<void> {
    const s = this.ownSpec();
    return s ? preloadHuman(s).catch(() => undefined) : Promise.resolve();
  }

  /** Bumped when a held arrival goes ahead (or another replaces it), so each one happens once. */
  private arrivalToken = 0;

  /** The models for every door and both ends of this area, loaded next, so walking on rarely waits. */
  private prepareAround(level: LevelDef): void {
    const next = new Set<string>();
    for (const x of level.exits) if (x.to) next.add(x.to);
    for (const id of next) if (!levelReady(id)) void prepareLevel(id, PRIORITY.soon);
  }

  private enterAreaNow(area: AreaId, entry: string, opts: { carry?: { health: number; stamina: number } | null; at?: { x: number; z: number } } = {}): void {
    // Reloading the area (new clothes, a crew change, a cab): the phone goes away first, no animation.
    if (this.phone?.isOpen) {
      this.ui.setHost(null);
      this.ui.replaceAll(null);
      this.phone.dismiss();
    }
    const p = this.progress!;
    this.house.abort();
    this.audio.stopLoops();
    const leaving = this.world ? { area: this.world.level.id, x: this.world.player.pos.x, z: this.world.player.pos.z } : null;
    // In or out of a building: the door goes.
    const indoors = (id: AreaId) => !!LEVELS[id] && !LEVELS[id].exits.some((x) => x.kind === 'edge');
    if (leaving && leaving.area !== area && (indoors(area) || indoors(leaving.area as AreaId))) this.audio.door();
    // Your companion's health and weapon go with them; anything you took in a fight left half-done still counts.
    this.world?.settleInjuries();
    this.world?.syncCompanion();
    this.bikeArrivals(area, leaving);
    // Which property you're walking into (its door's entry is the property's id); tenants' homes stay shut.
    if (area === 'property') {
      const id = PROPERTIES[entry] ? entry : p.save.portfolio.inside;
      const ok = id ? access(p.save, id) : null;
      if (!id || !ok?.ok) {
        if (ok && !ok.ok) this.hud.toast(ok.reason, 'warn');
        const def = id ? PROPERTIES[id] : null;
        return this.enterArea(def ? def.area : 'home', def ? `prop_${def.id}` : 'door', opts);
      }
      p.save.portfolio.inside = id;
      if (entry === 'start' || !PROPERTIES[entry]) entry = id;
      // Walked in from the street: its door goes back to that street.
      if (leaving && leaving.area !== 'property' && LEVELS[leaving.area as AreaId]?.exits.some((x) => x.to === 'property' && x.toEntry === id)) p.save.portfolio.viaAgent = false;
    } else {
      p.save.portfolio.inside = null;
      p.save.portfolio.viaAgent = false;
    }
    // A Metro station: off a train you're on the platform with it still there; down the stairs, the timetable is
    // wherever it is (travel/metro.ts).
    this.placeId = area;
    this.metro.arrive(area, entry, p);
    const level = resolveLevel(area, p.save);
    this.unwire();
    this.leaveWorld();
    this.mode = null;
    this.studio = null;
    this.pending = null;
    const from = p.save.area;
    const carry = opts.carry ? { ...opts.carry } : null;
    // A till left open in a robbery doesn't stay open once you've gone.
    for (const k of Object.keys(p.save.flags)) if (k.endsWith('_robbable')) delete p.save.flags[k];
    // Moving between areas is the game's clock: heat dies down, shops reopen.
    if (area !== from) p.tick();
    // Home: the trip's meal is used up.
    if (area === 'home' && from !== 'home' && p.save.mealBuff) p.save.mealBuff = false;
    // Out of the station: your phone back from the desk.
    if (area !== 'police_station') p.save.police.custody = false;
    document.body.classList.toggle('phone-held', p.save.police.custody);
    // Home with the crew's bail money owed: it comes out of your pockets, then your account (never the tin).
    if (area === 'home' && p.save.police.owed) {
      const o = p.save.police.owed;
      const who = COMPANIONS[o.id]?.nickname ?? 'Your mate';
      const paid = repayCrew(p);
      if (paid) this.hud.toast(p.save.police.owed ? `Paid ${who} \u00a3${paid} of your bail money. Still owe \u00a3${p.save.police.owed.left}.` : `Paid ${who} back the \u00a3${paid} bail money. Square again.`, 'cash');
    }
    // Rebuilding the area you're in (after a menu) keeps this visit's finished side-fights finished.
    const keepCleared = leaving && leaving.area === area && this.world ? this.world.clearedOptional() : [];
    // Your crew: whoever's following you and fit comes along. Too hurt: they stay home resting until they're fit.
    const following = p.save.companions.following.map((id) => COMPANIONS[id]).filter(Boolean);
    const fit = following.filter((d) => companionAvailable(crewState(p, d.id)).ok);
    if (area !== from && area !== 'home' && !COMPANION_WAITS_OUTSIDE.has(area)) {
      for (const d of following) {
        const ok = companionAvailable(crewState(p, d.id));
        if (!ok.ok) this.hud.toast(`${d.nickname} is resting at home: ${ok.reason.toLowerCase()}`, 'warn');
      }
    }
    let companions: typeof fit = [];
    let home: { residents: typeof fit; arriving: typeof fit } | undefined;
    if (area === 'home') {
      // Everyone lives here. Those who came out with you walk in through the front door behind you;
      // the rest are already in, relaxing. (Rebuilding the house in place: everyone's already settled.)
      const arrivingNow = from !== 'home' && entry === 'door';
      const arriving = arrivingNow ? fit : [];
      const residents = p.save.companions.recruited.map((id) => COMPANIONS[id]).filter((d) => d && !arriving.includes(d));
      home = { residents, arriving };
    } else if (!COMPANION_WAITS_OUTSIDE.has(area)) companions = fit;
    const justHired = area === from ? this.justHired : null;
    this.justHired = null;
    const world = new World(level, p, { entry, touch: this.touchWanted(), carry, difficulty: this.settings.get().difficulty, at: opts.at, keepCleared, companions, home, justHired });
    if (justHired && !companions.some((d) => d.id === justHired) && COMPANIONS[justHired]) {
      this.hud.toast(`${COMPANIONS[justHired].nickname} heads home. Your crew’s full: bring them out from your phone.`, 'item');
    }
    this.world = world;
    p.save.area = area;
    p.save.entry = level.entries.some((e) => e.id === entry) ? entry : level.entries[0].id;
    this.saveGame();

    this.renderer.attachWorld(world);
    this.prepareAround(level);
    this.wire(world.sim);
    this.wireWorld(world);
    this.applyRiding();
    this.hud.setStory(true);
    this.hud.el.style.display = 'block';
    this.ui.replaceAll(null);
    this.state = 'playing';
    this.accumulator = 0;
    this.input.flush();
    this.updateTouchVisibility();
    if (area !== from || !opts.at) this.hud.showBanner(level.district, level.name);
    this.dealingNews(area);
    this.firmNews();
    // Anything your name round here has earned since (shifts, a business bought here).
    this.repMoved(0);
    this.clubNews();
    // Something happening on this street (world/events.ts).
    if (world.eventText) this.hud.notify(world.eventText, world.event === 'scrap' || world.event === 'plain_clothes' || world.event === 'gang_cruise' || world.event === 'match_day' || world.event === 'foot_patrol' ? 'warn' : 'info');
    // First time here: one line pointing out what's on the street (the map has the rest).
    const firstVisit = !p.save.visited.includes(area);
    if (firstVisit) {
      p.save.visited.push(area);
      // Houses for sale all open into the one viewing level, which is named after whichever house was last
      // shown: leave them out (they're on the map as listings), and name each place once.
      const doors = level.exits.filter((e) => e.kind === 'door' && e.to !== 'home' && e.to !== 'property' && LEVELS[e.to] && !LEVELS[e.to].exits.some((x) => x.kind === 'edge'));
      const names = [...new Set(doors.map((e) => LEVELS[e.to].name))];
      if (names.length) this.hud.toast(`On this street: ${names.join(', ')}. M for the map.`, 'item');
      // A side street found: it goes on the map, and it's another way between the two streets it joins.
      if (isSideStreet(area)) this.hud.notify(`New street: ${level.name}. Another way through, on your map now.`, 'info');
    }
    // Arrived where the map's route was going.
    if (p.save.destination && (p.save.destination === area || (p.save.destination === 'basement' && area === 'home'))) {
      this.hud.toast(`You’ve arrived: ${LEVELS[area].name}`, 'cash');
      p.save.destination = null;
    }
    if (area === 'home' && p.save.cash.pocket > 0) this.hud.toast(`£${p.save.cash.pocket} in your pocket: put it in the biscuit tin (bedroom desk)`, 'cash');
  }

  private leaveWorld(): void {
    this.house.abort();
    this.audio.stopLoops();
    this.hud.setActivity(null);
    this.hud.clearBubbles();
    for (const off of this.worldUnsub) off();
    this.worldUnsub = [];
    this.world = null;
    this.pending = null;
  }

  /**
   * Walk over the line into the next district of the long street. The new district's world starts
   * with you exactly where you were, a step over the line, still moving, so there is no stop.
   */
  private crossSeam(w: World, to: AreaId, entry: string): void {
    const there = LEVELS[to].bounds;
    const pl = w.player;
    const x = entry === 'left' ? there.minX + 0.08 : there.maxX - 0.08;
    const z = Math.max(there.minZ, Math.min(there.maxZ, pl.pos.z));
    const facing = pl.facing;
    this.enterArea(to, entry, { carry: w.carry(), at: { x, z } }, () => {
      if (this.world) this.world.player.facing = facing;
    });
  }

  /** Fade out, swap area, fade in. */
  private changeArea(area: AreaId, entry: string, carry: { health: number; stamina: number } | null): void {
    if (this.state === 'transition') return;
    this.state = 'transition';
    this.touch.release();
    this.fadeEl.classList.add('on');
    window.setTimeout(() => {
      if (!this.progress) return;
      this.enterArea(area, entry, { carry }, () => window.setTimeout(() => this.fadeEl.classList.remove('on'), 60));
    }, 380);
  }

  /**
   * The hotbar (items/hotbar.ts): use what was pressed (1, 2, 3, Back + X / Y / B, or a tap on a slot), in a fight
   * or out of one, then show each slot's item. A slot whose item has run out shows the next suitable thing in
   * your pockets, and a toast says what came in.
   */
  /** A hotbar press waiting for you to be free (mid-punch, or reeling from one). */
  private hotbarPending: { slot: HotbarSlot; until: number } | null = null;

  private updateHotbar(): void {
    const w = this.world!;
    const s = this.progress!.save;
    const live = this.state === 'playing' && !this.ui.isOpen && !this.phone?.isOpen && !this.mode;
    const now = performance.now();
    const pressed = this.input.takeHotbar();
    // A press while you're mid-punch or reeling from one waits a moment for you to be free, so it isn't lost.
    if (!pressed.length && this.hotbarPending && now < this.hotbarPending.until) pressed.push(this.hotbarPending.slot);
    else if (this.hotbarPending && now >= this.hotbarPending.until) {
      // It never got its moment: a shake of the slot says it didn't go.
      this.hud.flashHotbar(this.hotbarPending.slot, false);
      this.hotbarPending = null;
    }
    if (pressed.length) this.hotbarPending = null;
    for (const slot of pressed) {
      if (!live) continue;
      const before = s.hotbar[slot];
      const r = w.useHotbar(slot);
      // Mid-punch, reeling, or still in the wait after the last heal: hold the press a moment rather than lose it.
      if (!r.ok && (r.text === 'Not now' || r.text === 'Hang on')) {
        if (!this.hotbarPending) this.hotbarPending = { slot, until: now + HOTBAR_BUFFER_MS };
        continue;
      }
      this.hud.flashHotbar(slot, r.ok);
      if (!r.ok) {
        this.hud.toast(r.text, 'warn');
        this.audio.uiMove();
        continue;
      }
      if (slot === 'medic') this.audio.uiConfirm();
      else if (slot === 'food') this.audio.house('eat');
      else if (slot === 'stamina') this.audio.house('clink');
      else this.audio.uiConfirm();
      const swapped = r.next && before && r.next !== before ? ITEMS[r.next]?.name : null;
      const left = hotbarView(s, slot);
      const out = slot !== 'weapon' && !left.stack ? ` Last one: no more ${slot === 'medic' ? 'medical' : slot === 'stamina' ? 'boosters' : 'food or drink'} on you.` : '';
      this.hud.toast(`${r.text}${swapped ? `. Next up: ${swapped}` : ''}${out ? `.${out}` : ''}`, slot === 'weapon' ? 'info' : 'item');
    }
    if (!live) {
      this.hud.setHotbar(null, 0);
      return;
    }
    const views = HOTBAR_SLOTS.map((slot) => {
      const v = hotbarView(s, slot);
      // The weapon in your hands wears as you fight: show its live count.
      if (v.inHand && w.player.weapon) v.inHand = { ...v.inHand, hits: w.player.weapon.hits };
      return v;
    });
    this.hud.setHotbar(views, w.hotbarWait, { wait: w.boostWait, left: w.boostsLeft });
  }

  private goHome(fullHealth: boolean): void {
    const w = this.world;
    const carry = w && !fullHealth ? w.carry() : null;
    this.changeArea('home', 'door', carry);
  }

  private updateStoryHud(dt: number): void {
    const w = this.world!;
    const s = this.progress!.save;
    this.bankNudge(dt);
    const boss = w.activeBoss;
    const def = w.activeEncounter?.bossDef ?? null;
    let objective = w.objective;
    if (w.level.id === 'home' && s.cash.pocket > 0) objective = `Put your £${s.cash.pocket} in the biscuit tin`;
    if (s.police.serving) objective = `In the cells: ${clock(Math.ceil(timeLeft(this.progress!)))} to do`;
    this.hud.updateStory(
      {
        pocket: s.cash.pocket,
        bank: s.cash.bank,
        clock: { text: shortClock(clockOf(this.progress!)), period: period(clockOf(this.progress!)) },
        level: s.level,
        xp: s.xp,
        xpNext: xpForNextLevel(s.level),
        objective,
        weapon: w.player.weapon ? `${w.player.weapon.data.name} (${w.player.weapon.hits})` : null,
        boss: boss && def ? { name: def.name, title: def.title, health: boss.vitals.health, max: boss.vitals.maxHealth } : null,
        slots: { used: s.inventory.length, cap: this.progress!.inventoryCap },
        condition: w.player.weapon ? w.player.weapon.hits / w.player.weapon.data.durability : null,
        heat: s.heat,
        police: w.policeActive,
        route: this.routeHint(),
        fighting: !this.calm(),
      },
      dt,
    );
    this.hud.setBail(this.state === 'playing' ? w.canBail() : null);
    this.updateHotbar();
    this.hud.setActivity(this.house.status);
    this.hud.setNeeds(attention(s.needs).map((a) => ({ key: a.key, text: a.label.label, urgency: a.label.urgency, tip: NUDGES[a.key as NeedKey] })));
  }

  /** Pussy out of a fight (X, or the button): throw down some cash and leg it (World.bailOut). */
  private pussyOut(): void {
    const w = this.world;
    if (!w || this.state !== 'playing') return;
    const r = w.bailOut();
    if (!r.ok) {
      this.hud.toast(r.reason, 'warn');
      return;
    }
    if (r.dropped > 0) this.audio.coins();
    this.audio.swing(false);
    const lines = ['YOU FUCKING PUSSY!', 'BOTTLED IT!', 'RUN, YOU PUSSY!', 'LEGGED IT!'];
    const title = lines[Math.floor(Math.random() * lines.length)];
    this.hud.shame(title, r.grudge ? 'Skint and legged it, you gimp. They’ll remember your face.' : `You dropped £${r.dropped} (${Math.round(r.share * 100)}% of it), you gimp.`);
    this.hud.remember(
      r.grudge ? 'Gang heat: you legged it with nothing on you. Their crew round here won’t forget it.' : `Legged it: threw down £${r.dropped} (${Math.round(r.share * 100)}%) and they went for that instead. Gang heat up a bit.`,
      r.grudge ? 'warn' : 'cash',
    );
  }

  /** A house panel (fridge, recipe book, bed...): the world waits while it's open. */
  private housePanel(make: (close: () => void) => Screen, closed?: () => void): void {
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    const close = () => {
      this.ui.replaceAll(null);
      this.resume();
      closed?.();
    };
    this.ui.replaceAll(make(close));
  }

  /** The map's route, as a line for the HUD: which way, through which exit, how far. */
  private routeHint(): string | null {
    const w = this.world!;
    const p = this.progress!;
    const dest = p.save.destination;
    if (!dest) return null;
    const name = `${this.travel.running ? 'Running to ' : ''}${LEVELS[dest].name}`;
    const ex = nextExit(p, w.level.id, dest);
    if (!ex) return `${name}: no way through from here yet`;
    const dx = ex.x - w.player.pos.x;
    const m = Math.round(Math.abs(dx));
    if (ex.kind === 'door') return m < 2 ? `${name}: through this door (use) to ${LEVELS[ex.to].name}` : `${name}: door ${dx > 0 ? '→' : '←'} ${m} m (${LEVELS[ex.to].name})`;
    return `${name}: ${dx > 0 ? '→ east' : '← west'} ${m} m to ${LEVELS[ex.to].name}`;
  }

  private wireWorld(w: World): void {
    this.worldUnsub.push(...this.tutorial.attach(w, w.sim.bus));
    this.worldUnsub.push(...this.repWire(w));
    this.worldUnsub.push(...this.worldEvents.wire(w));
  }

  /**
   * A gate that needs several things, one of which this boss (or what he dropped) provides. Says whether
   * it is now open, or what is left. Early bosses don't mention a far-off gate: only the fight in the
   * gate's own district, or the one that finally opens it, does.
   */
  private gateAfter(boss: BossDef, w: World): { name: string; needs: GateNeed[] } | null {
    const gave = new Set([boss.flag, ...(boss.drops ?? []).map((id) => ITEMS[id]?.questFlag).filter((f): f is string => !!f)]);
    for (const l of Object.values(LEVELS)) {
      for (const ex of l.exits) {
        if (ex.kind !== 'edge' || !ex.requiresAll?.some((f) => gave.has(f))) continue;
        const needs = gateNeeds(ex, this.progress!, w.level.id);
        if (needs.length && l.id !== w.level.id) continue;
        return { name: ex.label ?? LEVELS[ex.to].name, needs };
      }
    }
    return null;
  }

  private unlockedBy(flag: string): string | null {
    for (const l of Object.values(LEVELS)) for (const ex of l.exits) if (ex.requires === flag) return `the way from ${l.district} to ${LEVELS[ex.to].district}`;
    return null;
  }

  /** Hub rooms: freeze the world and open the room's panel. */
  /** What the property screens can do: save, and take you to a property (a viewing, or your own place). */
  private realtyActions(): RealtyActions {
    return {
      saved: () => this.saveGame(),
      visit: (id) => {
        const def = PROPERTIES[id];
        if (!def) return;
        const ok = access(this.progress!.save, id);
        if (!ok.ok) {
          this.hud.toast(ok.reason, 'warn');
          return;
        }
        this.ui.replaceAll(null);
        this.state = 'playing';
        this.hud.toast(`${def.name}: have a look round. The brochure’s in the hall.`, 'item');
        // Booked through the agent: the front door leads out onto the property's street if you've been there, or
        // home if you haven't (a viewing can't be a way onto streets you haven't reached).
        this.progress!.save.portfolio.viaAgent = !this.progress!.save.visited.includes(def.area);
        this.changeArea('property', id, null);
      },
    };
  }

  /** What was last used, so its screen can look like it (ui/venueTheme.ts). */
  private lastStation: string | null = null;
  /** The last area entered (kept while the studio stands in for the world). */
  private placeId: string | null = null;

  private openStation(id: StationId, from?: StationDef): void {
    this.lastStation = id;
    const w = this.world;
    const p = this.progress;
    if (!w || !p) return;
    const station = from ?? w.stations.find((s) => s.id === id);
    const at = station ? { x: w.player.pos.x, z: w.player.pos.z } : undefined;
    if (id === 'wardrobe') return this.openCreator('edit', 'home', at);
    if (id === 'mirror') return this.openSheet('home', at);
    if (id === 'clothes_counter' || id === 'changing') return this.studioShops.openClothesShop();
    if (id === 'barber_chair') return this.studioShops.openBarber();
    if (id === 'tattoo_chair') return this.studioShops.openTattoo();
    if (id === 'bike') return this.mountParkedBike();
    if (id === 'pub_room') return this.kipAtRays();
    // The house: the fridge, the cooker, the bathroom, the bed... (they freeze nothing until a list opens).
    if (this.house.handles(id) && w.level.id === 'home') return this.house.open(id, station);
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    this.hubDirty = false;
    /** Changes that alter the player (look, stats, styles): rebuild on close. */
    const changed = () => {
      this.hubDirty = true;
      this.saveGame();
    };
    /** Changes to money and items only: just save. */
    const saved = () => {
      this.saveGame();
      // Keep the weapon in your hands in step with the save (repairs).
      const held = p.save.held;
      if (held && w.player.weapon && held.hits !== undefined) w.player.weapon.hits = held.hits;
    };
    const close = () => {
      this.ui.replaceAll(null);
      if (this.hubDirty) {
        // Rebuild the player with the new styles, upgrades and kit, right where they stood.
        this.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
        this.hud.toast('Kit updated', 'item');
      } else this.resume();
    };
    const screen = this.stations.screenFor(id, station, at, p, w, { close, saved, changed });
    if (screen) this.ui.replaceAll(screen);
  }

  /** Sparring and challenge fights finishing. */
  private duelEnded(w: World, e: { kind: 'spar' | 'challenge' | 'club'; id: string; won: boolean; stopped: boolean; landed: number; blocked: number; seconds: number }): void {
    const p = this.progress;
    if (!p) return;
    // A tutorial lesson with Mo pays nothing, so replaying one never earns anything.
    if (e.id === 'lesson') return;
    if (e.kind === 'club') {
      const b = this.clubBooked;
      this.clubBooked = null;
      if (!b) return;
      const r = settleBout(p, b, e.won && !e.stopped);
      w.clubXp(r.xp);
      if (r.crowned) this.hud.notify('CHAMPION!', 'big', ['you-win']);
      else if (r.won) this.hud.notify('YOU WIN', 'big', ['you-win']);
      this.hud.toast(e.stopped && !e.won ? `You walked out of the pit. ${r.text}` : r.text, r.won ? 'cash' : 'warn');
      if (r.won) this.audio.coins();
      this.saveGame();
      this.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
      return;
    }
    if (e.kind === 'spar') {
      // Defence training from what you landed and blocked, worth less the shorter it was.
      const reps = Math.min(10, Math.floor((e.landed + e.blocked * 1.5) / 2));
      const grades = Array.from({ length: Math.max(1, reps) }, (_, i) => (i < e.landed / 2 ? 'perfect' : 'good') as RepGrade);
      if (e.seconds < 8 || reps === 0) {
        this.hud.toast('Spar over. Too short to count for much: go a few rounds next time.', 'item');
        return;
      }
      const r = finishSession(p, SPAR_TRAINS, 9, SPAR_FATIGUE, grades);
      if (r.ok) {
        this.hud.toast(`Spar over (${e.landed} landed, ${e.blocked} blocked). Defence +${r.xp} XP${r.rankedUp ? ` — RANK ${r.rank}!` : ''} · fatigue ${r.fatigue}%`, r.rankedUp ? 'cash' : 'item');
        if (r.rankedUp) this.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
      }
      this.saveGame();
      return;
    }
    const def = COMPANIONS[e.id];
    if (e.won && def) {
      winChallenge(p, e.id);
      this.justHired = e.id;
      this.saveGame();
      this.hud.toast(`${def.nickname}: “Fair enough. I’m in.” Bring them along from your phone, or they’ll follow you now.`, 'cash');
      this.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
    } else if (def) this.hud.toast(e.stopped ? `You walked away from ${def.nickname}.` : `${def.nickname} put you down. Come back when you’re ready.`, 'warn');
  }

  // ---- the basement stairs ------------------------------------------------------------

  private stairAnim: { t: number; dur: number; from: { x: number; y: number; z: number }; to: { x: number; y: number; z: number }; done: () => void } | null = null;

  /** Walk down the garage stairwell (or up from the basement), fade, and arrive walking off the stairs. */
  private walkStairs(w: World, to: AreaId, entry: string): void {
    if (this.state === 'transition') return;
    this.state = 'transition';
    this.touch.release();
    const p = w.player;
    const carry = w.carry();
    const down = to === 'basement';
    const from = { x: p.pos.x, y: 0, z: p.pos.z };
    const target = down ? { x: STAIRWELL.x, y: -1.45, z: STAIRWELL.z - 0.75 } : { x: 0.75, y: 1.6, z: -2.0 };
    p.facing = target.x >= from.x ? 1 : -1;
    // Fade as you disappear down (or up) the stairs.
    window.setTimeout(() => this.fadeEl.classList.add('on'), 620);
    this.stairAnim = {
      t: 0, dur: 0.95, from, to: target,
      done: () => {
        window.setTimeout(() => {
          if (!this.progress) return;
          this.enterArea(to, entry, { carry }, () => {
          // Arrive on the stairs and step off them.
          const nw = this.world!;
          const q = nw.player;
          const land = { x: q.pos.x, y: 0, z: q.pos.z };
          const start = down ? { x: 0.8, y: 1.3, z: -1.75 } : { x: STAIRWELL.x, y: -1.3, z: STAIRWELL.z - 0.6 };
          q.pos.x = start.x;
          q.pos.z = start.z;
          q.pos.y = start.y;
          this.state = 'transition';
          this.stairAnim = { t: 0, dur: 0.8, from: start, to: land, done: () => (this.state = 'playing') };
          window.setTimeout(() => this.fadeEl.classList.remove('on'), 60);
          });
        }, 260);
      },
    };
  }

  private updateStairs(dt: number): void {
    const a = this.stairAnim;
    const w = this.world;
    if (!a || !w) return;
    a.t += dt;
    const k = Math.min(1, a.t / a.dur);
    const e = k * k * (3 - 2 * k);
    const p = w.player;
    p.pos.x = a.from.x + (a.to.x - a.from.x) * e;
    p.pos.z = a.from.z + (a.to.z - a.from.z) * e;
    p.pos.y = a.from.y + (a.to.y - a.from.y) * e;
    if (k >= 1) {
      this.stairAnim = null;
      if (a.to.y === 0) p.pos.y = 0;
      a.done();
    }
  }

  // ---- bikes -------------------------------------------------------------------------

  /**
   * Riding into somewhere: home puts the bike away in the garage; any other
   * building means you leave it parked outside the door; streets you ride on.
   */
  private bikeArrivals(area: AreaId, leaving: { area: AreaId; x: number; z: number } | null): void {
    const p = this.progress!;
    const prop = p.save.property;
    if (!prop.riding || !prop.bikeOut) return;
    if (leaving && leaving.area === area) return;
    if (area === 'home') {
      storeBike(p);
      this.hud.toast('Bike put away in the garage', 'item');
    } else if (themeProfile(LEVELS[area].theme).interior || themeProfile(LEVELS[area].theme).roofed && LEVELS[area].theme !== 'subway') {
      if (leaving) {
        parkBike(p, leaving.area, leaving.x, leaving.z);
        this.hud.toast('Bike parked outside', 'item');
      } else storeBike(p);
    } else prop.bikeOut.area = area;
  }

  /**
   * Put the player on the bike if they're riding: it handles as itself (momentum, braking, turning round when
   * stopped), and the rider is fitted to it. `getOn`: they've just got on here, so play the leg swing.
   */
  private applyRiding(getOn = false): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p) return;
    const ride = ridingBike(p);
    const view = this.renderer.viewOf(w.player);
    view?.setBag(p.save.worn.back?.id ?? null);
    w.player.stats.removeModifier('riding');
    if (!ride) {
      w.player.vehicle = null;
      w.player.rideSpeed = 0;
      view?.setMount(null);
      return;
    }
    w.player.vehicle = bikeHandling(ride.def);
    w.player.rideSpeed = 0;
    if (getOn) w.player.holdFrames = 30;
    view?.rideBike(ride.owned.id, ride.owned.colour);
    // Arriving somewhere already riding: you're on it, no swing.
    if (view && !getOn) view.skipMount();
  }

  /**
   * Get on the bike parked here. Done in place: the area is NOT rebuilt (rebuilding
   * re-armed the street's fights and, before the encounter fix, set one off under you).
   */
  private mountParkedBike(): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p) return;
    if (w.activeEncounter || w.locked) return this.hud.toast('Not with a fight on', 'warn');
    const r = mountBike(p, w.level.id);
    if (!r.ok) return this.hud.toast(r.reason, 'warn');
    w.removeStation('bike');
    this.renderer.setDynamicProp('parked_bike', null);
    this.hideLevelBike(w);
    // It's under you now, not in your way.
    w.clearObstacle('parked_bike');
    for (const o of w.arena.obstacles) if (o.id?.startsWith('settle:') && Math.abs((o.minX + o.maxX) / 2 - p.save.property.bikeOut!.x) < 0.05) w.clearObstacle(o.id);
    // Stand on the bike's spot so you ride off from where it was.
    const out = p.save.property.bikeOut!;
    w.player.pos.x = out.x;
    w.player.pos.z = out.z;
    w.arena.clamp(w.player.pos);
    // Facing the way the bike points.
    w.player.facing = out.left ? -1 : 1;
    this.applyRiding(true);
    this.saveGame();
    this.hud.toast(`On the ${BIKES[p.save.property.bikes.find((b) => b.uid === out.uid)?.id ?? '']?.name.toLowerCase() ?? 'bike'}. USE (away from doors) to get off.`, 'item');
  }

  /** The level's own parked-bike prop (built with the area) goes when you ride off. */
  private hideLevelBike(w: World): void {
    const prop = w.level.props.find((x) => x.kind === 'vehicle' && x.solid === false && BIKES[x.item ?? ''] && x.label !== 'podium');
    if (prop) this.renderer.hideLevelProp(prop);
  }

  /** Get off and leave the bike parked here, in place (no rebuild). */
  private dismount(reason?: string): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p || !p.save.property.riding) return;
    // Leave it somewhere it doesn't sit inside a bin or a wall: nearest clear spot along the street.
    const clear = (x: number, z: number) => {
      for (let dx = -0.95; dx <= 0.95; dx += 0.3) for (const dz of [-0.3, 0, 0.3]) if (w.arena.blocked(x + dx, z + dz, 0.02)) return false;
      const b = w.arena.bounds;
      return x - 0.95 > b.minX && x + 0.95 < b.maxX;
    };
    let spot = { x: w.player.pos.x, z: w.player.pos.z };
    search: for (let r = 0; r <= 6; r += 0.25) for (const sx of [1, -1]) for (const z of [spot.z, 0.3, 0.9, -0.3]) {
      if (clear(spot.x + sx * r, z)) {
        spot = { x: spot.x + sx * r, z };
        break search;
      }
    }
    parkBike(p, w.level.id, spot.x, spot.z, w.player.facing < 0);
    w.player.stats.removeModifier('riding');
    w.player.vehicle = null;
    w.player.rideSpeed = 0;
    const owned = p.save.property.bikes.find((b) => b.uid === p.save.property.bikeOut!.uid)!;
    w.removeStation('bike');
    w.addStation({ id: 'bike', x: spot.x, z: spot.z + 0.2, label: `Your ${BIKES[owned.id].name}: get on` });
    // Solid once you've stepped off it.
    w.settleObstacle('parked_bike', spot.x, spot.z, 0.95, 0.3);
    const park = () => this.renderer.setDynamicProp('parked_bike', { kind: 'vehicle', item: owned.id, colour: owned.colour, x: spot.x, z: spot.z, size: [0.95, 0.3], solid: false, rot: w.player.facing < 0 ? 2 : 0 });
    const view = this.renderer.viewOf(w.player);
    if (reason || !view) {
      // Knocked off: no time to swing a leg over.
      view?.setMount(null);
      park();
    } else {
      // Stop where the bike is parked, swing off, then step back from it to stand beside it.
      w.player.pos.x = spot.x;
      w.player.pos.z = spot.z;
      w.player.holdFrames = 26;
      view.leaveBike(() => {
        park();
        if (this.world === w) w.player.pos.z = Math.min(w.arena.bounds.maxZ - 0.2, spot.z + 0.45);
      });
    }
    this.saveGame();
    if (reason) this.hud.toast(reason, 'warn');
  }

  // ---- the basement business clock ----------------------------------------------------------------

  private bizTimer = 0;
  /** Set by a hit landing on you while riding; handled at the top of the next step. */
  private knockOff = false;

  /** Play time drives the business. Checked once a second; news comes up as toasts. */
  private businessClock(dt: number): void {
    const p = this.progress;
    if (!p) return;
    p.save.playTime += dt;
    tickClock(p, dt);
    this.police.updateSentence();
    this.bizTimer += dt;
    if (this.bizTimer < 1) return;
    const step = this.bizTimer;
    this.bizTimer = 0;
    this.conditionClock(step);
    // Rent day, tenants moving in and out.
    for (const n of settlePortfolio(p.save, p.save.playTime)) this.hud.toast(`Property: ${n.text}`, n.kind === 'out' ? 'warn' : 'cash');
    const b = p.save.basement;
    if (!b.business.active) {
      b.business.lastTick = p.save.playTime;
      return;
    }
    for (const e of tickBusiness(b, p.save.playTime, p.wanted)) this.hud.toast(`Basement: ${e.text}`, e.kind === 'storage_full' ? 'item' : 'warn');
  }

  /** Injuries heal with time (three times faster at home); your crew get their strength back. */
  private conditionClock(dt: number): void {
    const p = this.progress!;
    const w = this.world;
    this.house.tickNeeds(dt);
    const home = w?.level.id === 'home' || w?.level.id === 'basement';
    const healed = healOverTime(p.save.condition, dt, home ? 3 : 1);
    if (healed.length && w) {
      p.applyModifiers(w.player, w.difficulty);
      this.hud.toast(`Healed: ${healed.join(', ').toLowerCase()}`, 'item');
    }
    // Crew in the house: sat down rests best (health and fatigue), stood about less so.
    const resting = new Set(w?.restingIds() ?? []);
    for (const m of w?.crew ?? []) {
      if (!m.brain.home || m.f.isKO) continue;
      const rate = resting.has(m.def.id) ? 1 / 100 : 1 / 200;
      m.f.vitals.health = Math.min(m.f.vitals.maxHealth, m.f.vitals.health + m.f.vitals.maxHealth * rate * dt);
    }
    w?.syncCompanion();
    const out = new Set((w?.crew ?? []).filter((m) => !m.brain.home).map((m) => m.def.id));
    const inHouse = new Set((w?.crew ?? []).filter((m) => m.brain.home).map((m) => m.def.id));
    for (const id of p.save.companions.recruited) {
      const st = crewState(p, id);
      healOverTime(st.condition, dt, out.has(id) ? 1 : 3);
      // Out with you: health comes back in the fight's own time. At home (off-screen): resting.
      if (!out.has(id) && !inHouse.has(id)) companionRecover(st, dt, true);
      // Fatigue: sat on the sofa clears it quickest.
      const fatigueDrop = resting.has(id) ? 1.2 : inHouse.has(id) || !out.has(id) ? 0.5 : 0.12;
      const before = st.fatigue;
      st.fatigue = Math.max(0, st.fatigue - fatigueDrop * dt);
      if (before >= 50 !== st.fatigue >= 50 || (before >= 75) !== (st.fatigue >= 75)) {
        const m = w?.crew.find((c) => c.def.id === id);
        if (m) applyCrewModifiers(m.f, m.def, p);
      }
    }
  }

  /** A proper rest at home: every injury (yours and your crew's) down a level, crew back to full health. */
  private restAtHome(): string {
    const p = this.progress!;
    const fixed: string[] = [];
    for (const i of [...p.save.condition.injuries]) {
      const r = treatInjury(p.save.condition, i.part);
      if (r) fixed.push(r.name);
    }
    for (const id of p.save.companions.recruited) {
      const st = crewState(p, id);
      for (const i of [...st.condition.injuries]) treatInjury(st.condition, i.part);
      st.health = 1;
      st.fatigue = Math.max(0, st.fatigue - 50);
    }
    if (this.world) p.applyModifiers(this.world.player, this.world.difficulty);
    return fixed.length ? `Rested: ${fixed.join(', ').toLowerCase()} feel${fixed.length === 1 ? 's' : ''} better. The crew are rested too.` : 'Rested. The crew are fit and ready.';
  }

  // ---- inventory ------------------------------------------------------------------

  /** Nothing going on: no fight, no police, not down. Cabs, heading home and the Tab / I shortcuts need it. */
  private calm(): boolean {
    const w = this.world;
    if (!w) return false;
    const p = w.player;
    if (w.activeEncounter || w.locked || w.policeActive || w.duel || p.isKO) return false;
    return !w.enemies.some((e) => !e.isKO && Math.abs(e.pos.x - p.pos.x) < 12);
  }

  /** Pull the phone up or put it away. Not in a fight, a menu, or before there's a game. */
  private togglePhone(): void {
    if (this.phone.isOpen) return this.phone.close();
    if (this.state !== 'playing' || !this.world || !this.progress || this.ui.isOpen) return;
    if (this.house.active) this.house.abort();
    if (!this.calm()) {
      this.hud.toast('Not now. You’re in a fight.', 'warn');
      return;
    }
    if (this.phoneHeld()) return;
    this.phone.open();
  }

  /** The town map: see everything, set a route, take a cab or head home (with a confirm step). */
  private openMap(select?: AreaId): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p || (this.state !== 'playing' && this.state !== 'paused')) return;
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    const close = () => this.resume();
    this.ui.replaceAll(
      mapScreen({
        progress: p,
        here: { area: w.level.id, x: w.player.pos.x },
        calm: this.calm(),
        select,
        close,
        setDestination: (area) => {
          p.save.destination = area;
          this.saveGame();
        },
        travel: (area, opt) => this.travel.travelTo(area, opt),
      }),
    );
  }

  /**
   * Crew orders. Saved: 'follow' (comes out with you) and 'home' (stays home relaxing).
   * For now only: 'wait' (stay here), 'ready' (close and ready for a fight), 'callover' / 'relax' (at home).
   * Returns a line to show, and whether the area needs rebuilding (someone joins or leaves you).
   */
  private crewOrder(id: string, order: 'follow' | 'home' | 'wait' | 'ready' | 'callover' | 'relax'): { ok: boolean; text: string; rebuild?: boolean } {
    const p = this.progress!;
    const w = this.world;
    const def = COMPANIONS[id];
    const m = w?.crew.find((c) => c.def.id === id);
    switch (order) {
      case 'follow': {
        const r = followMe(p, id);
        if (!r.ok) return { ok: false, text: r.reason };
        if (m && !m.brain.home) {
          m.brain.setOrder('follow');
          return { ok: true, text: `${def.nickname}: “Right behind you.”` };
        }
        return { ok: true, text: `${def.nickname} will come out with you`, rebuild: !w?.homeLife };
      }
      case 'home': {
        const r = relaxAtHome(p, id);
        if (!r.ok) return { ok: false, text: r.reason };
        if (m?.brain.home) m.brain.home.following = false;
        return { ok: true, text: `${def.nickname} is staying home to relax`, rebuild: !!m && !m.brain.home };
      }
      case 'wait':
      case 'ready':
        if (!m || m.brain.home) return { ok: false, text: 'Only for someone out with you' };
        m.brain.setOrder(order);
        return { ok: true, text: order === 'wait' ? `${def.nickname} waits here` : `${def.nickname} stays close, ready for trouble` };
      case 'callover':
      case 'relax':
        if (!m?.brain.home) return { ok: false, text: 'Only at home' };
        m.brain.home.following = order === 'callover';
        return { ok: true, text: order === 'callover' ? `${def.nickname} gets up and comes with you` : `${def.nickname} goes back to relaxing` };
    }
  }

  /** G: quick orders for everyone with you: follow → wait here → ready → follow. At home: come with me / relax. */
  private quickCrewOrder(): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p) return;
    const out = w.crew.filter((m) => !m.brain.home && !m.waiting);
    if (out.length) {
      const now = out[0].brain.order;
      const next = now === 'follow' ? 'wait' : now === 'wait' ? 'ready' : 'follow';
      w.orderCrew(next);
      this.hud.toast(next === 'wait' ? 'Crew: wait here' : next === 'ready' ? 'Crew: stay close, ready for trouble' : 'Crew: follow me', 'item');
      return;
    }
    const mine = w.crew.filter((m) => m.brain.home && p.save.companions.following.includes(m.def.id));
    if (!mine.length) return this.hud.toast(p.save.companions.recruited.length ? 'Nobody’s with you. H → Crew to pick who follows you.' : 'No crew yet: fighters for hire at Weatherspoons', 'item');
    const on = !mine[0].brain.home!.following;
    w.callHomeCrew(on, mine.map((m) => m.def.id));
    this.hud.toast(on ? 'Crew: up you get, come with me' : 'Crew: make yourselves at home', 'item');
  }

  /** Character & Crew (H): your numbers, condition and kit; your crew's. */
  private openProfile(tab: 'character' | 'crew' = 'character', crewId?: string): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p || (this.state !== 'playing' && this.state !== 'paused')) return;
    if (tab === 'character') this.tutorial.feed({ type: 'screen', name: 'me' });
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    w.syncCompanion();
    let crewDirty = false;
    this.ui.replaceAll(
      profileScreen({
        progress: p,
        player: w.player,
        liveCrew: w.crew.filter((m) => !m.waiting).map((m) => ({ id: m.def.id, f: m.f })),
        order: (id, order) => this.crewOrder(id, order),
        tab,
        crewId,
        crewChanged: () => {
          crewDirty = true;
        },
        saved: () => this.saveGame(),
        close: () => {
          this.ui.replaceAll(null);
          if (!crewDirty) return this.resume();
          if (!this.calm()) {
            this.hud.toast('Crew changes take effect once this fight’s over and you move on', 'item');
            return this.resume();
          }
          // Bring the new crew in (or send them home) right where you stand.
          this.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
        },
      }),
    );
  }

  private openInventory(): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p) return;
    this.tutorial.feed({ type: 'screen', name: 'bag' });
    p.set('seen:bag');
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    let lookChanged = false;
    const before = JSON.stringify(p.appearance()) + JSON.stringify(p.save.worn);
    const close = () => {
      this.ui.replaceAll(null);
      lookChanged = JSON.stringify(p.appearance()) + JSON.stringify(p.save.worn) !== before;
      if (lookChanged) {
        // New clothes or kit: rebuild the player model and stats where they stand.
        this.enterArea(w.level.id, 'start', { at: { x: w.player.pos.x, z: w.player.pos.z }, carry: w.carry() });
      } else this.resume();
    };
    this.ui.replaceAll(
      inventoryScreen(
        p,
        this.ui,
        {
          use: (uid) => {
            const r = w.useItem(uid);
            if (r.ok) this.audio.uiConfirm();
            return r;
          },
          hold: (uid) => w.holdFromInventory(uid),
          putAway: () => w.putAwayWeapon(),
          drop: (uid, qty) => w.dropFromInventory(uid, qty),
          changed: () => this.saveGame(),
          showOnMap: (area) => {
            close();
            this.openMap(area);
          },
        },
        close,
        { atHome: w.level.id === 'home' },
      ),
    );
  }

  // ---- shops ------------------------------------------------------------------------

  /**
   * Robbing JD Streets. Priya either empties the till or fights back; either
   * way the alarm goes, the police come, your heat goes up, the shop shuts
   * for a while and she charges you more afterwards. Each robbery pays less.
   */
  private robShop(shopId: 'threads' | 'pawn' | 'pub', at: { x: number; z: number }): void {
    const p = this.progress!;
    const spec = ROBBABLE[shopId];
    // The shop you're standing in, rebuilt in place: its models are already in.
    this.enterAreaNow(spec.area, 'door', { at });
    const w = this.world!;
    const keeper = [...w.npcs.entries()].find(([st]) => st.id === spec.counter)?.[1] ?? null;
    const r = robShop(p, w, shopId, keeper);
    p.logCrime('robbery');
    this.hud.notify('ROBBERY', 'big');
    this.audio.guardBreak();
    if (r.resisted) {
      this.hud.toast(shopId === 'pawn' ? '"Wrong shop, son." Mr Kaur reaches under the counter for a cosh.' : shopId === 'pub' ? '"In my pub?" Ray vaults the bar.' : '"Not again. Not in my shop." Priya comes over the counter.', 'warn');
      if (r.guard) this.hud.toast('A security guard steps out from the back.', 'warn');
    } else {
      this.hud.toast(`"Take it! Just take it!" ${spec.keeper} empties the till: £${r.till}.`, 'cash');
    }
    this.hud.toast(`Grabbed: ${r.grabbed.map((id) => ITEMS[id].name).join(', ')} (stolen)`, 'item');
    this.hud.toast(`Alarm going off. Police in ${Math.round(r.alarmIn / 60)} seconds.`, 'warn');
    this.saveGame();
  }

  /**
   * The front counter at Kirkgate Constabulary: what's on your record, and settling up a district's fines
   * early (clears its police heat and the crimes logged there) at a price (`settlePrice`).
   */
  /**
   * Dealing (business/dealing.ts): the first time it's open, Kez gets in touch; back home, what the prep table's
   * bagged up while you were out.
   */
  /** Sully, once you've beaten him: there's money in fighting, under his old gym. */
  private clubNews(): void {
    const p = this.progress;
    if (!p || !clubOpen(p) || p.save.club.told) return;
    p.save.club.told = true;
    this.hud.remember('Sully: You’ve got hands, kid. There’s fights every night in the cellar under my old gym: the Scrap Yard. Real purses, and a belt if you’re good enough. Come down.', 'item');
    this.hud.toast('Sully: Fights every night under my old gym. Come down.', 'item');
    this.saveGame();
  }

  /** The bout booked at the Scrap Yard, for settling up when it's over. */
  private clubBooked: Bout | null = null;

  /** Ring the bell at the Scrap Yard: a reason if you can't. */
  private clubFight(w: World, b: Bout, close: () => void): string | null {
    const p = this.progress!;
    const can = canFight(p, b);
    if (!can.ok) return can.reason;
    if (!w.clubFoe) return 'Nobody’s waiting for you tonight.';
    const r = w.startClubFight();
    if (!r.ok) return r.reason ?? 'Not now';
    enterBout(p, b);
    this.clubBooked = b;
    this.saveGame();
    close();
    if (b.kind === 'ladder') this.hud.notify('FIGHT!', 'big', ['fight']);
    else {
      this.hud.notify(b.who.name.toUpperCase(), 'big', ['fight']);
      if (this.settings.get().screenShake) this.renderer.cameraRig.addShake(0.15);
    }
    this.audio.guardBreak();
    return null;
  }

  /**
   * No bank on the phone yet (a new game once its first lessons are done, or a save from before banks): once a
   * session, when nothing else is going on, ask them to pick one in CaliStore (money/banking.ts).
   */
  private bankAsked = false;
  private bankWait = 0;
  private bankNudge(dt: number): void {
    const p = this.progress;
    if (this.bankAsked || !p || p.save.bank || this.state !== 'playing' || this.ui.isOpen || this.phone.isOpen) return;
    if (!p.save.tutorial.essentialDone || this.tutorial.active || !this.calm() || this.phoneHeld()) {
      this.bankWait = 0;
      return;
    }
    this.bankWait += dt;
    if (this.bankWait < 4) return;
    this.bankAsked = true;
    this.state = 'paused';
    const back = () => {
      this.ui.replaceAll(null);
      this.state = 'playing';
      this.updateTouchVisibility();
    };
    this.ui.replaceAll(bankPrompt(
      () => {
        back();
        this.phone.open('store');
      },
      () => {
        back();
        this.hud.toast('Pick a bank any time: CaliStore on your phone.', 'info');
      },
    ));
    this.updateTouchVisibility();
  }

  /** Your name round here (progress/reputation.ts): what you do moves it, and a better name brings rumours. */
  private repWire(w: World): Array<() => void> {
    const ev = w.events;
    const rep = (n: number) => this.repMoved(n);
    return [
      ev.on('encounter:cleared', ({ optional }) => rep(optional ? REP.optional : REP.fight)),
      ev.on('boss:defeated', () => rep(REP.boss)),
      ev.on('job:done', () => rep(REP.job)),
      ev.on('dealer:down', () => rep(REP.dealerDown)),
      ev.on('gang:beaten', () => rep(REP.gangBeaten)),
      ev.on('mug', () => rep(REP.mug)),
      ev.on('assault', () => rep(REP.assault)),
      ev.on('bail', () => rep(REP.bail)),
      ev.on('deal:sold', () => rep(REP.deal)),
    ];
  }

  /** Move your name where you are; tell you when it changes tier, and pass on anything people now tell you. */
  repMoved(n: number): void {
    const p = this.progress;
    if (!p || !p.here) return;
    const before = tierOf(repIn(p));
    const after = tierOf(addRep(p, n));
    if (after !== before) {
      const up = REP_ORDER.indexOf(after) > REP_ORDER.indexOf(before);
      const t = `${p.here}: your name’s going ${up ? 'up' : 'down'}. ${TIER_NAMES[after]} round here.`;
      this.hud.remember(t, up ? 'item' : 'warn');
      this.hud.toast(t, up ? 'item' : 'warn');
    }
    for (const r of newRumours(p)) {
      const t = rumourText(r);
      this.hud.remember(t, 'item');
      this.hud.toast(t, 'item');
    }
  }

  private firmToldIn = '';
  /** Ray's spare room (world/upstairs.ts): pay him, sleep through to the morning, wake rested. */
  private kipAtRays(): void {
    const w = this.world;
    const p = this.progress;
    if (!w || !p) return;
    const hunted = manhuntRefusal(p.manhunt, 'rest');
    if (hunted) return this.hud.toast(hunted, 'warn');
    if (!p.pay(ROOM_PRICE)) return this.hud.toast(`Ray wants £${ROOM_PRICE} for the room. You haven’t got it.`, 'warn');
    const n = p.save.needs;
    const v = w.player.vitals;
    n.energy = 100;
    recover(p.save.gym, p.save.playTime, 100);
    v.health = v.maxHealth;
    v.stamina = v.maxStamina;
    n.hunger = Math.max(5, n.hunger - 12);
    n.bladder = Math.min(100, n.bladder + 20);
    n.hygiene = Math.max(0, n.hygiene - 8);
    sleepThrough(p);
    this.audio.house('bed');
    this.hud.toast(`Slept at Ray’s. It’s ${shortClock(clockOf(p))}. Rested, but you could do with a shower.`, 'item');
    this.saveGame();
  }

  /** Your businesses, brought up to now on each arrival: robberies, a full till, arrears, a lease lost. */
  private firmNews(): void {
    const p = this.progress;
    if (!p || !ownedFirms(p).length) return;
    const news = settleFirms(p);
    for (const n of news) {
      const t = newsText(n);
      this.hud.remember(t, n.kind === 'full' ? 'item' : 'warn');
      if (n.kind !== 'full') this.hud.toast(t, 'warn');
    }
    // In one of your businesses' districts with takings waiting: say so once.
    const here = ownedFirms(p).find((h) => FIRMS[h.id].district === p.here && h.till >= 50);
    if (here && this.firmToldIn !== p.here) this.hud.toast(`${FIRMS[here.id].name}: ${gbp(here.till)} in the till. Empty it from the phone’s Business app.`, 'item');
    this.firmToldIn = here ? p.here : '';
    if (news.length) this.saveGame();
  }

  private dealingNews(area: string): void {
    const p = this.progress;
    if (!p || !dealingOpen(p)) return;
    const s = p.save.dealing;
    if (!s.told) {
      s.told = true;
      this.hud.remember('Kez: You’re making a name. I’ve got a connect: weed, coke, pills, bought in bulk, cheap. Come and see me on Hollins. And clear a bit of your garage.', 'item');
      this.hud.toast('Kez: I’ve got something for you. Hollins.', 'item');
      this.saveGame();
    }
    if (area === 'home' && s.table) {
      const done = tickPrep(p);
      const n = done.weed + done.coke + done.pills;
      if (n) this.hud.toast(`Prep table: ${n} deals bagged up and waiting`, 'item');
    }
  }

  /** What the contact screen's buttons do (src/jobs). */
  private jobActions(close: () => void): JobActions {
    const p = this.progress!;
    return {
      take: (job) => {
        const r = acceptJob(p, job);
        if (!r.ok) return { ok: false, reason: r.reason };
        this.saveGame();
        close();
        this.world?.setUpJob();
        this.hud.toast(`Job: ${objectiveOf(p.save.jobs.active!)}`, 'info');
        this.tutorial.feed({ type: 'job', stage: 'taken' });
        return { ok: true };
      },
      handIn: () => {
        const paid = completeJob(p);
        if (!paid) return null;
        this.repMoved(REP.job);
        this.tutorial.feed({ type: 'job', stage: 'done' });
        const w = this.world;
        if (w) {
          for (const o of paid.over) w.dropOnGround(p.newStack(o.id, o.qty), w.player.pos.x, w.player.pos.z + 0.2);
          if (paid.levels > 0) {
            w.player.stats.level = p.save.level;
            this.hud.toast(`Level up! You're level ${p.save.level}`, 'item');
          }
        }
        this.saveGame();
        this.audio.coins();
        return `Paid: £${paid.cash} and ${paid.xp} XP${paid.items.length ? `, plus ${paid.items.map((id) => ITEMS[id]?.name ?? id).join(', ')}` : ''}${paid.over.length ? ' (no room: it’s at your feet)' : ''}.${paid.tier ? ` You’re ${paid.tier.toLowerCase()} now.` : ''}`;
      },
      drop: () => {
        const j = failJob(p, 'dropped');
        if (j) this.tutorial.feed({ type: 'job', stage: 'failed' });
        this.saveGame();
        return j ? `Dropped: ${j.title}. ${j.giver.split(' ')[0]} isn’t impressed.` : null;
      },
    };
  }

  /** Someone on the street has a job: show it, and take it if you want it. */
  private jobOffer(job: Job, name: string): void {
    const p = this.progress;
    const w = this.world;
    if (!p || !w) return;
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    const close = () => {
      this.ui.replaceAll(null);
      this.resume();
    };
    this.ui.replaceAll(offerScreen(p, job, name, () => {
      const r = acceptJob(p, job);
      if (!r.ok) return { ok: false, reason: r.reason };
      w.giverTook();
      this.saveGame();
      close();
      this.tutorial.feed({ type: 'job', stage: 'taken' });
      this.hud.toast(`Job: ${objectiveOf(p.save.jobs.active!)}`, 'info');
      return { ok: true };
    }, close));
  }

  /** USE on a street dealer: the screen, and the World's side of what you pick. */
  /** Someone after money or gear (world/streetFolk.ts). */
  /** USE sat on a bench: wait a while (world/waiting.ts), or get up. */
  private benchWait(): void {
    const p = this.progress;
    const w = this.world;
    if (!p || !w || !w.sitting) return;
    const hunted = manhuntRefusal(p.manhunt, 'rest');
    if (hunted) return this.hud.toast(hunted, 'warn');
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    const close = () => {
      this.ui.replaceAll(null);
      this.resume();
    };
    this.ui.replaceAll(waitScreen('On the bench', p, close, false, (c) => {
      close();
      this.startWait(c.minutes, c.label, false, (stopped) => {
        // A need got too bad: you're up off the bench.
        if (stopped) w.standUp();
      });
    }, { name: 'Get up', text: 'Back on your feet.', button: 'Get up', go: () => (w.standUp(), close()) }));
  }

  /** The wait being played out (ui/fastForward.ts), if one is. */
  private ffwd: FastForward | null = null;
  private ffwdBench = false;

  /**
   * Play a wait out as a fast-forward: the clock runs on a step at a time over a few seconds, the town carries on
   * faster behind it, the HUD steps aside. `done(stopped)` when it's over: `stopped` if a need cut it short or
   * wouldn't let it start.
   */
  startWait(minutes: number, label: string, home: boolean, done: (stopped: boolean) => void): void {
    const p = this.progress;
    if (!p || this.ffwd) return;
    const run = beginWait(p, minutes, home);
    if (!(run instanceof WaitRun)) {
      this.hud.toast(run.reason, 'warn');
      done(!!run.stopped);
      return;
    }
    this.touch.release();
    this.input.flush();
    this.ffwdBench = !!this.world?.sitting;
    this.ffwd = fastForward(run, label, (r) => {
      this.ffwd = null;
      this.input.flush();
      this.hud.toast(r.ok ? r.text : r.reason, r.stopped ? 'warn' : 'info');
      if (this.world) this.progress?.applyModifiers(this.world.player, this.world.difficulty);
      this.saveGame();
      done(!!r.stopped);
      this.updateTouchVisibility();
    });
  }

  private addictAsk(him: string): void {
    const p = this.progress;
    const w = this.world;
    if (!p || !w) return;
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    const close = (refused = true) => {
      if (refused) w.addictRefuse();
      this.ui.replaceAll(null);
      this.resume();
    };
    this.ui.replaceAll(addictScreen(p, him, w.addictOffer(), (a) => {
      if (a === 'refuse') return close();
      if (a === 'sell') w.addictSell();
      else if (w.addictGive(a.give)) {
        this.audio.coins();
        this.repMoved(REP.gave);
      }
      close(false);
      this.saveGame();
    }, () => close()));
  }

  private streetDealer(district: string): void {
    const p = this.progress;
    const w = this.world;
    if (!p || !w) return;
    this.state = 'paused';
    this.touch.release();
    this.input.flush();
    this.updateTouchVisibility();
    const close = () => {
      this.ui.replaceAll(null);
      this.resume();
    };
    this.ui.replaceAll(streetDealerScreen(p, district, () => this.saveGame(), (what) => {
      close();
      if (what === 'run') {
        w.runOffDealer();
        this.hud.toast('He’s calling his mates over.', 'warn');
      } else {
        const r = w.taxDealer();
        if (r && 'fights' in r) this.hud.toast('He’s not paying. His mates are coming over.', 'warn');
      }
      this.saveGame();
    }, close));
  }

  /** Nicked: booked in at the Kirkgate Constabulary, with a charge sheet and a choice. */
  private nicked(delay: number): void {
    const p = this.progress!;
    const b = book(p);
    p.save.mealBuff = false;
    this.saveGame();
    this.pending = {
      at: this.time + delay,
      show: () => {
        this.state = 'paused';
        this.touch.release();
        this.updateTouchVisibility();
        this.ui.replaceAll(this.police.chargeSheet(b));
      },
    };
  }

  // ---- input -----------------------------------------------------------------

  /** Indoors: the whole room, zoomed in following you, or just you close up, in turn. Kept for the session. */
  private toggleRoomZoom(): void {
    const rig = this.renderer.cameraRig;
    if (!this.world?.level.deep) return;
    rig.roomZoom = ((rig.roomZoom + 1) % 3) as 0 | 1 | 2;
    this.hud.setZoomed(rig.roomZoom);
  }

  private onMenuAction(a: MenuAction, src: InputSource, fightKey = false): void {
    this.audio.unlock();
    if (this.phone.isOpen) {
      if (a === 'phone') this.phone.close();
      // An app's screen inside the phone takes its own keys (Back closes it, back to the phone's home).
      else if (this.ui.isOpen && this.ui.hosted) this.ui.handle(a, src);
      else if (a === 'back' || a === 'pause') this.phone.back();
      // Keys and pads move between the phone's buttons and press them (mouse, touch and pen press them directly).
      else if (a === 'up' || a === 'down' || a === 'left' || a === 'right' || a === 'confirm') this.phone.nav(a);
      return;
    }
    if (a === 'phone') {
      this.togglePhone();
      return;
    }
    if (a === 'bail') {
      if (!this.ui.isOpen) this.pussyOut();
      return;
    }
    if (this.ui.isOpen) {
      this.ui.handle(a, src);
      return;
    }
    // A tutorial card you read: Enter (or A on a pad) moves it on.
    if (a === 'confirm' && this.state === 'playing' && this.tutorial.wantsNext) {
      this.tutorial.next();
      return;
    }
    // Doing something in the house: Esc stops it; opening a menu stops it first.
    if (this.state === 'playing' && this.house.active) {
      if (a === 'pause' || a === 'back') {
        this.house.cancel();
        return;
      }
      if (a === 'inventory' || a === 'map' || a === 'character' || a === 'crew') this.house.abort();
    }
    if (a === 'zoom') {
      if (this.state === 'playing') this.toggleRoomZoom();
      return;
    }
    if (this.state === 'playing' && a === 'character' && this.world && !this.mode) {
      this.openProfile();
      return;
    }
    if (this.state === 'playing' && a === 'crew' && this.world && !this.mode) {
      this.quickCrewOrder();
      return;
    }
    if (this.state === 'playing' && (a === 'inventory' || a === 'map') && this.world) {
      // Tab and I are fight keys too (swap style, heavy punch): in a fight they stay that.
      if (fightKey && !this.calm()) return;
      if (fightKey) this.input.cancelPress(a === 'map' ? 'swap' : 'hp');
      if (a === 'map') this.openMap();
      else this.openInventory();
      return;
    }
    if (this.state === 'playing' && (a === 'pause' || (a === 'back' && src === 'keyboard'))) this.pause();
  }

  /** When FLAILING may next be said (real time). */
  private flailSaidAt = 0;

  private onKey(e: KeyboardEvent): void {
    if (this.state === 'editing') return this.placing.editorKey(e);
    if (this.state === 'training') return this.trainingSession.trainingKey(e);
    if (e.code === 'F1') {
      e.preventDefault();
      this.settings.update({ showHitboxes: !this.settings.get().showHitboxes });
      return;
    }
    if (this.state !== 'playing' || e.repeat || this.world) return;
    if (e.code === 'Digit1') this.setTrainingMode('stand');
    else if (e.code === 'Digit2') this.setTrainingMode('block');
    else if (e.code === 'Digit3') this.setTrainingMode('spar');
    else if (e.code === 'Digit4') this.setTrainingMode('group');
    else if (e.code === 'KeyN') this.nextOpponent();
    else if (e.code === 'KeyR') this.resetPositions();
  }

  // ---- settings ------------------------------------------------------------

  private applySettings(s: Settings): void {
    // Difficulty applies straight away, keeping the current health fraction.
    if (this.world && this.progress) {
      const v = this.world.player.vitals;
      const frac = v.health / v.maxHealth;
      this.progress.applyModifiers(this.world.player, s.difficulty);
      v.health = Math.max(1, Math.round(v.maxHealth * frac));
    }
    this.audio.applySettings(s);
    this.input.vibration = s.vibration;
    this.renderer.applyQuality(s.quality);
    setHumansEnabled(s.quality !== 'low');
    // Low graphics draws people with the older, lighter models: fetched the first time they're wanted.
    if (s.quality === 'low') void loadCharacterModels();
    this.renderer.setLighting(s.lighting);
    this.renderer.hitboxes.visible = s.showHitboxes;
    // No frame-rate counter in the game (Leeko's rule): the old setting is ignored.
    this.hud.setFpsVisible(false);
    this.updateTouchVisibility();
  }

  // ---- boss challenges and the KO photo ----------------------------------------------

  /** The boss fight in progress: when it started, damage you took, whether you blocked. */
  private bossRun: { boss: Fighter; start: number; taken: number; blocked: boolean; maxHp: number } | null = null;
  private koShotAt = 0;
  private koShot: string | null = null;

  private trackBossRun(): void {
    const boss = this.world?.activeBoss ?? null;
    if (boss && this.bossRun?.boss !== boss && !boss.isKO) {
      this.bossRun = { boss, start: this.time, taken: 0, blocked: false, maxHp: this.world!.player.vitals.maxHealth };
      this.koShot = null;
    }
  }

  /**
   * Three challenges on every boss, judged when it goes down: each pays once (CHALLENGE_PAY), and the
   * victory screen lists all three, ticked or not, so there's a reason to go back and do it better.
   */
  private judgeBossRun(bossId: string): { name: string; text: string; done: boolean; paid: boolean }[] {
    const run = this.bossRun;
    this.bossRun = null;
    if (!run || !this.progress) return [];
    const secs = this.time - run.start;
    const list = [
      { id: 'untouchable', name: 'Untouchable', text: 'lose less than a quarter of your health', done: run.taken < run.maxHp * 0.25 },
      { id: 'no_guard', name: 'No guard', text: 'win without blocking', done: !run.blocked },
      { id: 'quick', name: 'Quick work', text: `win inside ${BOSS_QUICK_SECONDS} seconds`, done: secs < BOSS_QUICK_SECONDS },
    ];
    return list.map((c) => {
      const key = `challenge:${bossId}:${c.id}`;
      const before = this.progress!.has(key);
      const paid = c.done && this.progress!.claim(key);
      if (paid) this.progress!.addCash(CHALLENGE_PAY);
      return { name: c.name, text: c.text, done: c.done || before, paid };
    });
  }

  /** The frame as drawn, with the game's name and the round stamped on (a JPEG data URL), or null. */
  private captureKo(): string | null {
    try {
      const src = this.renderer.canvas;
      const c = document.createElement('canvas');
      const scale = Math.min(1, 1280 / Math.max(src.width, src.height));
      c.width = Math.round(src.width * scale);
      c.height = Math.round(src.height * scale);
      const g = c.getContext('2d');
      if (!g) return null;
      g.drawImage(src, 0, 0, c.width, c.height);
      const u = c.height / 20;
      g.fillStyle = 'rgba(10, 11, 9, 0.6)';
      g.fillRect(0, c.height - u * 2.2, c.width, u * 2.2);
      g.font = `italic 900 ${Math.round(u * 1.2)}px "Big Shoulders Display", Impact, sans-serif`;
      g.fillStyle = '#ffffff';
      g.textBaseline = 'middle';
      g.fillText('HARD GRAFT', u * 0.8, c.height - u * 1.1);
      const name = this.progress?.save.character.name ?? '';
      g.textAlign = 'right';
      g.fillStyle = '#e8333a';
      g.fillText(`K.O.${name ? `  \u00b7  ${name.toUpperCase()}` : ''}`, c.width - u * 0.8, c.height - u * 1.1);
      return c.toDataURL('image/jpeg', 0.88);
    } catch {
      return null;
    }
  }

  /** Arrows on the screen edge for enemies closing in from outside the view (tight in portrait). */
  private readonly projectHud = (x: number, y: number, z: number) => this.renderer.screenOf(x, y, z);

  private updateEdgeMarkers(player: Fighter): void {
    const out: { y: number; side: -1 | 1; near: boolean }[] = [];
    const foes = this.world ? [...this.world.enemies, ...this.world.police] : [];
    const w = window.innerWidth;
    for (const e of foes) {
      if (e.isKO || Math.abs(e.pos.x - player.pos.x) > 14) continue;
      const p = this.renderer.screenOf(e.pos.x, e.pos.y + 1.2, e.pos.z);
      if (!p || (p.x >= 0 && p.x <= w)) continue;
      out.push({ y: Math.max(80, Math.min(window.innerHeight * 0.6, p.y)), side: p.x < 0 ? -1 : 1, near: Math.abs(e.pos.x - player.pos.x) < 4 });
    }
    this.hud.updateMarkers(out);
  }

  /** Menu theme on the menus, the street track outside, the boss track while a boss is up, quiet indoors. */
  private updateMusic(): void {
    let want: MusicTrack | null = null;
    if (this.state === 'menu' || this.state === 'studio') want = 'menu';
    else if (this.world) {
      if (this.world.activeBoss || this.world.clubBout) want = 'boss';
      else if (!INDOOR_THEMES.has(this.world.level.theme) && this.world.level.weather !== 'indoors') want = 'street';
    } else if (this.mode) want = 'street';
    // CaliLabs FM playing where you can hear it (earbuds, a radio in the room): the game's own street music steps
    // aside so the two never play over each other. A boss or a club bout keeps its music; the radio goes quiet then.
    if (want === 'street' && this.radio.audible) want = null;
    this.audio.setMusic(want);
    // No street noise on the menus or indoors; under the music outside, so sirens don't drown it.
    const outdoors = !!this.world && !INDOOR_THEMES.has(this.world.level.theme) && this.world.level.weather !== 'indoors';
    const musicOn = want !== null && want !== 'menu' && this.settings.get().musicVolume > 0.01;
    const menus = this.state === 'menu' || this.state === 'studio';
    // CaliPods in and playing: only the song. No street bed, the game's effects faint underneath (AudioManager.setEarbuds).
    const ears = this.radio.inEars;
    this.audio.setEarbuds(ears);
    // Inside any building (every room, shop, station and the Metro), none of the street at all (Leeko, 5 Dec).
    this.audio.setAmbienceLevel(menus || ears ? 0 : !this.world ? (this.mode ? 0.4 : 0) : !outdoors ? 0 : musicOn ? (want === 'boss' ? 0.7 : 0.4) : 1);
  }

  private touchWanted(): boolean {
    const mode = this.settings.get().touchControls;
    if (mode === 'on') return true;
    if (mode === 'off') return false;
    // Asked every frame (the tutorial's key names): the media query is made once and read, not built each time.
    this.coarse ??= window.matchMedia?.('(pointer: coarse)') ?? null;
    return !!this.coarse?.matches || 'ontouchstart' in window;
  }
  private coarse: MediaQueryList | null | undefined;

  private updateTouchVisibility(): void {
    // Paused, in a panel or placing furniture: nothing to use, so no USE plate or button over it.
    if (this.state !== 'playing') {
      this.hud.setPrompt('', null);
      document.body.classList.remove('can-use');
    }
    document.body.classList.toggle('in-fight', this.state === 'playing' || this.state === 'transition');
    this.touch.visible = this.state === 'playing' && this.touchWanted();
    this.uiRoot.classList.toggle('touch-ui', this.touchWanted());
    this.uiRoot.classList.toggle('tc-on', this.touchWanted());
  }

  // ---- events from the fight -----------------------------------------------------

  private wire(sim: Sim): void {
    const bus = sim.bus;
    const isPlayer = (f: { team: string }) => f.team === 'player';
    const cam = this.renderer.cameraRig;
    const floatAt = (x: number, y: number, z: number, text: string, kind: 'dmg' | 'clean' | 'block') => {
      const c = this.renderer.canvas;
      const p = cam.project(x, y, z, c.clientWidth, c.clientHeight);
      if (p.visible) this.hud.floater(p.x, p.y, text, kind);
    };

    this.unsubscribe.push(
      bus.on('move:started', ({ fighter, move }) => {
        this.audio.swing(move.kind === 'heavy');
        if (isPlayer(fighter)) this.coachSaw.add(move.button);
        // An enemy loading up a big, slow shot at you: a red flash on the fist or foot, early enough to block,
        // dodge or step out. Quick shots get none; reading those is down to you.
        const big = move.kind === 'heavy' || move.kind === 'special' || move.kind === 'finisher';
        if (big && move.startup >= 11 && !isPlayer(fighter) && fighter.team === 'enemy' && fighter.target && isPlayer(fighter.target)) {
          const foot = move.limb.endsWith('Foot') || move.limb === 'knee';
          this.renderer.fx.burst(fighter.pos.x + fighter.facing * (foot ? 0.25 : 0.32), fighter.pos.y + (foot ? 0.75 : 1.35), fighter.pos.z, fighter.facing, 'danger');
          this.audio.danger();
        }
      }),
      bus.on('hit:landed', (hit) => {
        const heavy = hit.move.kind === 'heavy';
        this.audio.impact(heavy ? 1 : hit.move.damage > 6 ? 0.45 : 0.15, hit.clean);
        this.renderer.fx.burst(hit.x, hit.y, hit.z, Math.sign(hit.target.pos.x - hit.attacker.pos.x) || 1, heavy ? 'heavy' : 'hit');
        this.renderer.viewOf(hit.target)?.flash();
        if (this.settings.get().screenShake) cam.addShake(0.03 + hit.damage * 0.007);
        floatAt(hit.x, hit.y + 0.25, hit.z, `${Math.round(hit.damage)}`, hit.clean ? 'clean' : 'dmg');
        // Big hits push the camera in for a moment: counters, and heavy shots that land clean.
        const big = hit.counter ? 0.9 : heavy && hit.clean ? 0.7 : heavy ? 0.35 : 0;
        if (big && this.settings.get().screenShake) cam.addPunch(big, hit.x);
        if (isPlayer(hit.attacker)) {
          this.hud.showCombo(hit.comboHits);
          this.input.rumble(heavy ? 0.5 : 0.15, heavy ? 0.3 : 0.25, heavy ? 90 : 45);
          if (hit.counter) this.hud.notify('COUNTER', 'warn');
          // A clean hit is worth calling out, but not every time: once in a while reads, every hit is noise.
          else if (hit.clean && this.time - this.lastCleanNotice > 3) {
            this.lastCleanNotice = this.time;
            this.hud.notify('CLEAN HIT', 'info');
          }
        }
        if (isPlayer(hit.target)) {
          if (this.bossRun) this.bossRun.taken += hit.damage;
          const share = hit.damage / Math.max(1, hit.target.vitals.maxHealth);
          this.hud.hurt(Math.min(1, share * 6));
          this.input.rumble(0.35 + share * 4, 0.4, heavy ? 160 : 90);
        }
      }),
      bus.on('hit:blocked', (hit) => {
        this.audio.block();
        this.renderer.fx.burst(hit.x, hit.y, hit.z, Math.sign(hit.target.pos.x - hit.attacker.pos.x) || 1, 'block');
        floatAt(hit.x, hit.y + 0.25, hit.z, hit.damage >= 0.5 ? `${Math.round(hit.damage)}` : 'BLOCK', 'block');
        if (isPlayer(hit.target) || isPlayer(hit.attacker)) this.input.rumble(0.1, 0.3, 30);
        if (isPlayer(hit.target) && this.bossRun) this.bossRun.blocked = true;
      }),
      bus.on('guard:broken', () => {
        this.audio.guardBreak();
        this.hud.notify('GUARD BREAK', 'warn');
        if (this.settings.get().screenShake) cam.addShake(0.12);
      }),
      bus.on('fighter:knockdown', () => {
        this.audio.knockdown();
        this.input.rumble(0.8, 0.5, 140);
        this.hud.notify('KNOCKDOWN', 'info');
      }),
      bus.on('fighter:ko', ({ fighter }) => {
        this.audio.ko();
        // A boss going down: take the KO photo a moment in, once the camera has pushed in.
        if (this.world && fighter === this.world.activeBoss) this.koShotAt = this.time + 0.45;
        this.input.rumble(1, 0.6, 200);
        this.hud.notify(isPlayer(fighter) ? 'YOU’RE DOWN' : 'K.O.', 'big');
        if (this.settings.get().screenShake) cam.addShake(0.25);
        // The blow that wins the fight (or loses it) plays in slow motion, with the camera pushing in.
        const final = this.world?.isFinalBlow(fighter) ?? false;
        if (final || isPlayer(fighter)) {
          this.slowMo(final ? 0.75 : 0.6, final ? 0.22 : 0.35);
          cam.setCinematic(final ? 1 : 0.6, { x: fighter.pos.x, y: 1.1, z: fighter.pos.z });
        }
      }),
      bus.on('action:refused', ({ fighter }) => {
        if (isPlayer(fighter)) this.hud.notify('TOO TIRED', 'warn');
      }),
      // Mashing: the string drops and you're left open (Fighter FLAIL_PRESSES). Said once in a while, not every time.
      bus.on('fighter:flail', ({ fighter }) => {
        const now = performance.now();
        if (!isPlayer(fighter) || now < this.flailSaidAt) return;
        this.flailSaidAt = now + 20000;
        this.hud.notify('FLAILING', 'warn');
        this.hud.toast('Mashing leaves you open. One press as each shot lands keeps a combo going.', 'warn');
      }),
      bus.on('fighter:fatigue', ({ fighter, state }) => {
        if (isPlayer(fighter) && state === 'exhausted') this.hud.notify('EXHAUSTED — BACK OFF', 'warn');
      }),
      // An enemy getting ready to parry: a glint on their guard and a bright scrape, in time to see it.
      bus.on('fighter:tell', ({ fighter }) => {
        if (isPlayer(fighter)) return;
        this.audio.tell();
        this.renderer.fx.burst(fighter.pos.x + fighter.facing * 0.28, fighter.pos.y + 1.45, fighter.pos.z, fighter.facing, 'glint');
      }),
      bus.on('weapon:broken', ({ name, smashed }) => {
        if (smashed) this.audio.smash(/bottle|glass|jar/i.test(name));
      }),
      bus.on('hit:parried', ({ target }) => {
        this.audio.block();
        this.renderer.fx.burst(target.pos.x + target.facing * 0.4, target.pos.y + 1.4, target.pos.z, target.facing, 'block');
        if (isPlayer(target)) this.hud.notify('PARRY! COUNTER NOW', 'warn');
        else this.hud.notify('PARRIED', 'info');
      }),
      bus.on('fighter:finished', ({ by }) => {
        if (this.settings.get().screenShake) {
          cam.addShake(0.35);
          cam.addPunch(1, by.pos.x);
        }
        this.hud.notify(isPlayer(by) ? 'FINISHED!' : 'FINISHED', 'big');
      }),
      bus.on('grapple:start', ({ holder, phase }) => {
        this.audio.impact(0.3, false);
        if (phase === 'ground') this.hud.notify(isPlayer(holder) ? 'TAKEDOWN' : 'TAKEN DOWN', 'info');
      }),
      bus.on('grapple:takedown', () => {
        this.audio.knockdown();
        this.hud.notify('TAKEDOWN', 'info');
      }),
      bus.on('grapple:throw', ({ wall }) => {
        this.audio.knockdown();
        if (this.settings.get().screenShake) cam.addShake(0.15);
        this.hud.notify(wall ? 'INTO THE WALL!' : 'THROWN', 'warn');
      }),
      bus.on('grapple:escape', ({ held }) => this.hud.notify(isPlayer(held) ? 'BROKE FREE' : 'THEY BROKE FREE', 'info')),
      bus.on('grapple:sprawl', ({ defender }) => this.hud.notify(isPlayer(defender) ? 'SPRAWL!' : 'SPRAWLED', 'warn')),
      bus.on('submission', ({ holder }) => {
        this.audio.ko();
        this.hud.notify(isPlayer(holder) ? 'TAPPED OUT' : 'YOU TAPPED', 'big');
      }),
      bus.on('fighter:sweep', ({ fighter }) => this.hud.notify(isPlayer(fighter) ? 'SWEEP!' : 'SWEPT', 'warn')),
      bus.on('style:swapped', ({ fighter, style }) => {
        if (isPlayer(fighter)) this.hud.notify(style.name.toUpperCase(), 'info');
      }),
      bus.on('fighter:respawn', ({ fighter }) => {
        this.hud.notify(isPlayer(fighter) ? 'BACK ON YOUR FEET' : 'PARTNER’S BACK UP', 'info');
      }),
    );
  }

  /** Context help: grapple options, escapes, submissions, finishers. */
  private updatePrompt(): void {
    const p = this.activePlayer!;
    const touch = this.touchWanted();
    // Keys are marked ⟦…⟧ so the HUD can set them as key caps.
    const k = (key: string, pad: string, t: string) => `\u27e6${touch ? t : this.input.lastDevice === 'gamepad' ? pad : key}\u27e7`;
    const link = p.grapple;
    let text = '';
    let sub: number | null = null;
    if (link?.role === 'holder') {
      const s = p.style;
      if (link.phase === 'ground') {
        text = s.ground
          ? `${k('J', 'X', 'PUNCH')} ground strikes \u00b7 ${k('I', 'Y', 'hard PUNCH')} ${s.moves[s.ground.submission].name} \u00b7 ${k('U', 'LB', 'GRAB')} let go`
          : `${k('U', 'LB', 'GRAB')} let go`;
        if (link.submitting) sub = link.subProgress;
      } else {
        text = `${k('J', 'X', 'PUNCH')} ${s.moves[s.clinch.strike].name} \u00b7 ${k('K', 'A', 'KICK')} ${s.moves[s.clinch.throw].name} \u00b7 ${k('L', 'B', 'hard KICK')} ${s.moves[s.clinch.power].name} \u00b7 ${k('U', 'LB', 'GRAB')} let go`;
      }
    } else if (link?.role === 'held') {
      text = link.submitting ? `SUBMISSION! Hold ${k('Space', 'RT', 'BLOCK')} to resist \u00b7 ${k('U', 'LB', 'GRAB')} to escape` : `${k('U', 'LB', 'GRAB')} to break free`;
      if (link.submitting) sub = link.subProgress;
    } else if (p.canFinish()) {
      text = `FINISH IT: ${k('O + I', 'RB + Y', 'SPECIAL, then hard PUNCH')}`;
    } else if (p.couldFinish()) {
      text = `Finisher recharging: ${p.finisherSeconds()}s. Keep hitting.`;
    } else if (p.state === 'knockdown' && p.stateFrame > 10) {
      text = `Get up: ${k('C', 'L3', 'JUMP')} quick \u00b7 ${k('W/S', 'up/down', 'stick up/down')} roll \u00b7 attack to get up swinging${p.style.defence === 'guard_pull' ? ` \u00b7 ${k('U', 'LB', 'GRAB')} sweep` : ''}`;
    }
    if (!text) text = this.coachText(p, k);
    let interact = false;
    let useLabel = "";
    const it = this.world?.interactable;
    // Nothing to use while a panel (the fridge, a shop, the map) is open over the game.
    if (this.house.active || this.ui.isOpen) text = '';
    else if (!text && it && p.isFree) {
      const locked = it.kind === 'exit' && it.locked;
      const done = it.kind === 'lever' && it.done;
      if (!done) {
        // House labels are "THING|What it does": FRIDGE  [E]  Open fridge.
        const [what, how] = it.label.includes('|') ? it.label.split('|') : [null, it.label];
        // "THING" on the plate, the key, then what it does; locked doors say so.
        // A place shut for the night says when it opens instead of "locked" (world/hours.ts).
        const why = it.kind === 'exit' && it.shut ? ` (${it.shut.replace('Shut. Opens', 'shut, opens')})` : locked ? ' (locked)' : '';
        text = `${what ? `${what}\u0001` : ''}${k('E', 'LB', 'USE')} ${how}${why}`;
        interact = true;
        useLabel = `${how}${why}`;
      }
    }
    this.hud.setPrompt(text, sub, interact);
    document.body.classList.toggle('can-use', interact);
    this.touch.setUse(interact ? useLabel : null);
    const held = this.world?.player.weapon;
    this.touch.setWeapon(held ? held.data : null);
  }

  // ---- the first fight teaches the buttons ------------------------------------------

  /** Buttons and actions the player has used since the coach started (moves add their button). */
  private coachSaw = new Set<string>();
  private coachStep = 0;
  private coachShown = 0;

  /**
   * Story mode's first fights walk you through the basics, one prompt at a time: each step waits until
   * you've done it (and has been up long enough to read). Done once per save ('coach:done').
   */
  private coachText(p: Fighter, k: (key: string, pad: string, t: string) => string): string {
    const prog = this.progress;
    if (!this.world || !prog || prog.has('coach:done') || !this.world.fightOn || this.state !== 'playing') return '';
    // Saves with the tutorial learn the buttons from Mo (src/tutorial); this coach is for older saves.
    if (!prog.save.tutorial.hints.includes('*')) return '';
    // Saves from before the coach existed, past the first level, already know the buttons.
    if (prog.save.level > 1) {
      prog.set('coach:done');
      return '';
    }
    if (p.state === 'block' || p.state === 'blockstun') this.coachSaw.add('block');
    if (p.state === 'dodge') this.coachSaw.add('dodge');
    const steps: { text: string; done: () => boolean; min?: number }[] = [
      { text: `${k('J', 'X', 'PUNCH')} Throw a punch`, done: () => this.coachSaw.has('lp') },
      { text: `${k('K', 'A', 'KICK')} Now a kick: it reaches further`, done: () => this.coachSaw.has('lk') },
      { text: `${k('I', 'Y', 'hard PUNCH')} or ${k('L', 'B', 'hard KICK')} Hard shots hit harder but are slower`, done: () => this.coachSaw.has('hp') || this.coachSaw.has('hk') },
      { text: `Hold ${k('Space', 'RT', 'BLOCK')} when they swing. Tap it just before a hit to parry`, done: () => this.coachSaw.has('block') },
      { text: `${k('Shift', 'LT', 'DODGE')} Slip out of the way`, done: () => this.coachSaw.has('dodge') },
      { text: `Chain them: ${k('J', 'X', 'PUNCH')} ${k('J', 'X', 'PUNCH')} ${k('J', 'X', 'PUNCH')} ${k('I', 'Y', 'hard PUNCH')}. Every combo is in Pause → Moves`, done: () => false, min: 6 },
    ];
    const step = steps[this.coachStep];
    if (!step) return '';
    if (this.coachShown === 0) this.coachShown = this.time;
    const up = this.time - this.coachShown;
    if (up > (step.min ?? 1.5) && (step.done() || step.min !== undefined)) {
      this.coachStep++;
      this.coachShown = 0;
      this.coachSaw.clear();
      if (this.coachStep >= steps.length) prog.set('coach:done');
      return this.coachStep < steps.length ? steps[this.coachStep].text : '';
    }
    return step.text;
  }

  private unwire(): void {
    for (const off of this.unsubscribe) off();
    this.unsubscribe = [];
  }

  // ---- main loop -------------------------------------------------------------

  /** Visual tests drive the clock themselves (see `advance`); the browser's own frames are then ignored. */
  manualClock = false;

  /** Run exactly n frames at 60 a second, whatever the real clock says. For the visual tests and debugging. */
  advance(n: number): void {
    for (let i = 0; i < n; i++) {
      // Every frame is simulated and animated; only the last two are drawn, which is all a picture needs.
      this.renderer.skipDraw = i < n - 2;
      this.last = this.manualTime;
      this.manualTime += 1000 / 60;
      this.frame(this.manualTime, true);
    }
  }

  private manualTime = 1000;

  /** Slow time to `scale` for `seconds` of real time (the visual tests keep normal speed). */
  private slowMo(seconds: number, scale: number): void {
    if (this.manualClock) return;
    // Already slowed: keep whichever is slower.
    this.slowScale = this.slowLeft > 0 ? Math.min(this.slowScale, scale) : scale;
    this.slowLeft = Math.max(this.slowLeft, seconds);
  }

  private frame(t: number, forced = false): void {
    if (this.manualClock && !forced) {
      requestAnimationFrame((n) => this.frame(n));
      return;
    }
    const frameStart = performance.now();
    const realDt = this.last === 0 ? 1 / 60 : Math.max(0, Math.min(0.1, (t - this.last) / 1000));
    this.last = t;
    // Slow motion: hold the slow speed, then ease back to normal over about a third of a second.
    if (this.ffwd) this.timeScale = Game.FFWD_SPEED;
    else if (this.slowLeft > 0) {
      this.slowLeft -= realDt;
      this.timeScale = this.slowScale;
      if (this.slowLeft <= 0) this.renderer.cameraRig.setCinematic(0);
    } else this.timeScale = Math.min(1, this.timeScale + realDt * 2.5);
    // The fight and everything drawn run on game time; the HUD keeps real time.
    const dt = this.state === 'playing' ? realDt * this.timeScale : realDt;
    this.time += dt;

    const pad = this.input.pollGamepad();

    if (this.state === 'playing' && (this.mode || this.world)) {
      this.accumulator += dt;
      let steps = 0;
      while (this.accumulator >= DT && steps < MAX_STEPS_PER_FRAME && this.state === 'playing') {
        let cmd = this.ffwd ? (this.input.flush(), emptyCommand()) : this.input.sample(pad);
        if (this.world && this.progress?.save.property.riding) {
          // On a bike: no fighting. Interact away from anything gets you off. Only a real hit
          // knocks you off (see wireWorld), not a fight merely starting nearby.
          if (this.knockOff) {
            this.knockOff = false;
            this.dismount('Knocked off the bike');
          } else if (cmd.use && !this.world.interactable) {
            this.dismount();
            break;
          }
          cmd = { ...cmd, special: false, block: false, pressed: { ...cmd.pressed, lp: false, hp: false, lk: false, hk: false, dodge: false, jump: false, swap: false } };
        }
        if (this.world) {
          if (this.house.active) cmd = this.house.command(cmd, DT);
          else cmd = this.travel.command(cmd);
          this.world.step(cmd);
          // Waiting: the wait moves the clock and the needs itself (world/waiting.ts); the businesses keep play time.
          if (!this.ffwd) this.businessClock(DT);
        } else this.mode!.step(cmd);
        this.accumulator -= DT;
        steps++;
      }
      if (steps === MAX_STEPS_PER_FRAME) this.accumulator = 0;
      interp.alpha = Math.min(1, this.accumulator / DT);
      if (this.pending && this.time >= this.pending.at && this.state === 'playing') {
        const show = this.pending.show;
        this.pending = null;
        show();
      }
    } else if (this.state === 'studio') {
      this.input.flush();
      this.stepStudio(dt);
      interp.alpha = 1;
    } else {
      this.input.flush();
    }

    if (this.state === 'playing') this.house.update();
    if (this.ffwd) {
      // Trouble, or off the bench some other way: stop the wait where it's got to.
      const w = this.world;
      if (!w || w.fightOn || this.state !== 'playing' || (this.ffwdBench && !w.sitting)) this.ffwd.remove();
      else this.ffwd.update(realDt);
    }
    this.radio.tick(realDt, performance.now() / 1000);
    this.updateMusic();
    const player = this.activePlayer;
    const inFight = (this.state === 'playing' || this.state === 'paused' || this.state === 'transition' || this.state === 'editing' || this.state === 'training') && !!player;
    this.updateStairs(dt);
    this.trainingSession.update(dt);
    // The main menu's painted streets cover the whole screen: nothing 3D is drawn behind them.
    if (this.state !== 'menu') {
      this.renderer.frameCpuMs = performance.now() - frameStart;
      this.renderer.render(dt, this.time, inFight ? player : null, realDt);
    }
    this.trackBossRun();
    if (this.koShotAt && this.time >= this.koShotAt) {
      this.koShotAt = 0;
      this.koShot = this.captureKo();
    }
    if (inFight && player) {
      const enemy = this.world ? this.world.focusEnemy : this.mode!.focusEnemy;
      // In story mode the boss has its own bar along the bottom.
      this.hud.update(realDt, player, this.world?.activeBoss && enemy === this.world.activeBoss ? null : enemy);
      this.hud.updateBubbles(this.projectHud);
      this.hud.updateJobMarks(this.world ? this.world.jobMarks() : [], this.projectHud);
      this.updateEdgeMarkers(player);
      document.body.classList.toggle('fight-on', !!this.world?.fightOn);
      // Out and about in the story with no fight near: the touch pad drops to PUNCH, KICK and JUMP.
      document.body.classList.toggle('roam', !!this.world && !this.world.fightOn);
      if (this.world && this.progress) this.updateStoryHud(dt);
      if (this.world && this.progress) this.tutorial.update(realDt);
      this.updatePrompt();
    }

    if (!forced) requestAnimationFrame((n) => this.frame(n));
  }
}

/** Boss challenges: the time limit on Quick work (what each pays is CHALLENGE_PAY in WorldEventsController). */
const BOSS_QUICK_SECONDS = 75;

/** Places with no music: home, shops, the pub and other rooms (their own sounds carry them). */
const INDOOR_THEMES = new Set<string>(['home', 'shop', 'pawn', 'pub', 'furniture_store', 'car_showroom', 'bike_shop', 'basement', 'grow_shop', 'gym_store', 'casino']);

/** Your own clothes are the basics; everything else is bought, found or stolen and worn from the inventory. */
function starterLocked(key: string): boolean {
  const [kind, v] = key.split(':');
  if (kind === 'top') return !(STARTER_TOPS as readonly string[]).includes(v);
  if (kind === 'bottoms') return !(STARTER_BOTTOMS as readonly string[]).includes(v);
  if (kind === 'shoes') return !(STARTER_SHOES as readonly string[]).includes(v);
  if (kind === 'acc') return !(STARTER_ACCESSORIES as readonly string[]).includes(v);
  return false;
}

/** New fighters start in their own clothes. */
function stripLocked(a: CharacterAppearance): CharacterAppearance {
  const out = { ...a, accessories: a.accessories.filter((x) => !starterLocked(`acc:${x}`)) };
  if (starterLocked(`top:${a.top}`)) out.top = 'hoodie';
  if (starterLocked(`bottoms:${a.bottoms}`)) out.bottoms = 'trackies';
  if (starterLocked(`shoes:${a.shoes}`)) out.shoes = 'trainers';
  return out;
}

function characterCreatorDefault(): CharacterAppearance {
  // A fresh random look each time you start a new fighter.
  return randomAppearance();
}

