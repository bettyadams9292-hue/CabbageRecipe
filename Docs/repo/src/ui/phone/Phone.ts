/**
 * The phone (CaliLabsOS): how you get at everything out of a fight. Pull it up with its button (or P), put it away
 * the same way. It slides up from the bottom right like a phone out of a pocket, and slides back down.
 *
 * Apps that live on the phone: Messages (Mo, your needs, what's happened), Cabs (Duber and walking home),
 * your bank's app (Califax or Lloyd's THC, picked in CaliStore: your money and where it went), Jobs (what to do next) and Home (edit your house, when you're in it).
 * Map, Me and Crew and Settings open inside it (your pockets and bag are on you, not on the phone), like the bigger apps on a real phone.
 */
import { repIn, TIER_NAMES, tierOf as repTier } from '../../progress/reputation';
import { openRumours } from '../../world/rumours';
import { ARREARS_HOURS, buyFirm, buyRefusal, CCTV_PRICE, collectTill, fitCctv, FIRM_LIST, FIRMS, firmsOpen, gbp, newsText, ownedFirm, ownedFirms, rates, RESALE, sellFirm, setStaff, settleFirms, STAFF, TILL_MINUTES, type FirmId, type FirmResult } from '../../business/firms';
import { BANKS, OTHER_BANK_FEE } from '../../money/atm';
import { BANK_PITCH, BRANCH_OF, accountNumber, chooseBank, myBank } from '../../money/banking';
import { h } from '../dom';
import type { AreaId, Progress } from '../../progress/Progress';
import { clockOf, dayName, dayOf, timeText } from '../../world/clock';
import { cabStop, onMap, place, places, travelOptions, unlocked, type TravelOption } from '../../map/worldMap';
import { CAB_FLAG, CAB_PER_MILE, moHint } from '../hub';
import { LEVELS } from '../../world/levels';
import { embedPortraitRules, markNarrow } from './embedCss';
import { mapApp } from './mapApp';
import { radioApp, type RadioAppState } from './radioApp';
import type { RadioController } from '../../controllers/RadioController';
import { GANG_GRUDGE, GANG_HUNT, HEAT_KINDS, heatWord, KNOWN_FACE_HEAT, type HeatKind } from '../../progress/heat';
import { ARREST_HEAT } from '../../world/robbery';
import { coolPrice, gearBackPrice } from '../../progress/cops';
import { COMPANIONS } from '../../companions/companions';
import { kerriganCool, kerriganGearBack, seizedValue, type Favour } from '../../world/custody';
import { type WikiDeps, type WikiPage } from './wikiApp';
import { browserApp, newBrowser, type BrowserState, type BrowserView } from './browserApp';
import { APP, APPS, CASES, STORE_APPS, batteryPct, downloadMs, install, installed, mbText, roomFor, storage, uninstall, wallpaperCss, BANK_APP_MB, type AppKey } from '../../progress/phoneApps';
import { settingsApp } from './settingsApp';
import { phoneModel } from './model';
import { shopApp } from './shopApp';
import { photosApp } from './photosApp';
import { CONTACT_IDS, CONTACTS, contactOpen, failJob, objectiveOf, standingWith, tierOf, timeLeft, type ActiveJob } from '../../jobs/jobs';

export interface PhoneMessage {
  text: string;
  kind: string;
  /** When it last came in (Date.now()). */
  at?: number;
  /** How many times it's come in. */
  count?: number;
}

/** "now", "4m", "2h": how long ago, the way a phone says it. */
export function ago(at: number | undefined, now = Date.now()): string {
  if (!at) return '';
  const s = Math.max(0, Math.round((now - at) / 1000));
  return s < 45 ? 'now' : s < 3600 ? `${Math.max(1, Math.round(s / 60))}m` : s < 86400 ? `${Math.round(s / 3600)}h` : `${Math.round(s / 86400)}d`;
}

export interface PhoneDeps {
  /** GraftWiki: the controller in hand and your styles, for its Controls and Moves pages. */
  wiki: WikiDeps;
  progress(): Progress | null;
  /** Where you are, and whether it's calm enough to leave (no fight, no police). */
  here(): { area: AreaId; calm: boolean; x: number } | null;
  /** The route on the map (null: none). */
  setDestination(area: AreaId | null): void;
  objective(): string;
  messages(): { needs: { key: string; tip: string; urgency: number }[]; log: PhoneMessage[] };
  markRead(): void;
  unread(): number;
  travel(area: AreaId, opt: TravelOption): void;
  /** Something changed that should be saved now (a favour from Kerrigan). */
  saved(): void;
  /** In your own house (the Home app). */
  atHome(): boolean;
  editHome(): void;
  openMap(): void;
  openBag(): void;
  openMe(tab: 'character' | 'crew'): void;
  openSettings(): void;
  /** Screens go inside this element while an app shows them (null: back over the game). */
  host(el: HTMLElement | null): void;
  /** Is a screen showing inside the phone? */
  hosting(): boolean;
  /** Close the screen showing inside the phone, as its own Back would. */
  closeHosted(): void;
  /** The phone opened or closed: stop and start play (`launching`: an app opens full screen next). */
  shown(open: boolean, launching?: boolean): void;
  sound(kind: 'open' | 'close' | 'tap'): void;
  /** CaliLabs FM (controllers/RadioController.ts). */
  radio(): RadioController;
}

export type AppId = 'home' | 'messages' | 'cabs' | 'bank' | 'store' | 'jobs' | 'heat' | 'house' | 'embed' | 'map' | 'browser' | 'firms' | 'radio' | 'settings' | 'shop' | 'photos';

interface AppDef {
  id: string;
  name: string;
  icon: string;
  open: () => void;
  badge?: () => number;
  /** A picture for the icon in place of the painted one (the bank's logo), on its own colour. */
  img?: string;
  tint?: string;
}

/** A centred bar for your name: right of centre for good, left for bad. */
const repBar = (v: number): string => (v >= 0 ? `left:50%;width:${v / 2}%` : `left:${50 + v / 2}%;width:${-v / 2}%;background:#e8333a`);
const ICON = (f: string) => `/icons/hg/${f}.webp`;

/** The control nearest `from` in a direction, by where they are on screen (ties to the one most in line). */
export function nearest(all: HTMLElement[], from: HTMLElement, dir: 'up' | 'down' | 'left' | 'right'): HTMLElement | null {
  const c = (e: HTMLElement) => {
    const r = e.getBoundingClientRect();
    return { x: r.left + r.width / 2, y: r.top + r.height / 2 };
  };
  const o = c(from);
  let best: HTMLElement | null = null;
  let score = Infinity;
  for (const e of all) {
    if (e === from) continue;
    const p = c(e);
    const dx = p.x - o.x;
    const dy = p.y - o.y;
    const along = dir === 'left' ? -dx : dir === 'right' ? dx : dir === 'up' ? -dy : dy;
    const across = dir === 'left' || dir === 'right' ? Math.abs(dy) : Math.abs(dx);
    if (along <= 2) continue;
    const s = along + across * 2;
    if (s < score) {
      score = s;
      best = e;
    }
  }
  return best;
}
/** Kept along the bottom of the home screen, as a phone's dock. */
const DOCK: readonly AppKey[] = ['messages', 'map', 'browser', 'store'];
const money = (n: number) => `£${Math.round(n).toLocaleString('en-GB')}`;

export class Phone {
  readonly el: HTMLElement;
  private screen: HTMLElement;
  private clock: HTMLElement;
  private app: AppId = 'home';
  /** Surf: its history and where you were, kept while the phone's away. */
  private browser: BrowserState = newBrowser();
  private browserView: BrowserView | null = null;
  /** Settings, the CaliLabs shop and Photos: their own views, kept while they're open (each has its own Back). */
  private view: { app: AppId; el: HTMLElement; back(): boolean } | null = null;
  private airplane: HTMLElement;
  /** CaliStore: the list, or one app's page. */
  private storePage: AppKey | 'bank:califax' | 'bank:lloyds' | null = null;
  /** Apps downloading now (real time; the phone pauses play). */
  private downloads = new Map<string, { t0: number; ms: number }>();
  private dlRaf = 0;
  /** Holding an icon on the home screen: icons wobble and can be taken off. */
  private editing = false;
  private holdTimer = 0;
  private openNow = false;
  private clockTimer = 0;
  /** Stops watching the hosted app view's width. */
  private unwatch: () => void = () => {};
  /** The control picked with the keys or a pad (null: none yet). */
  private picked: HTMLElement | null = null;

  constructor(private d: PhoneDeps) {
    this.clock = h('span', { class: 'ph-time' });
    this.airplane = h('span', { class: 'ph-plane', 'aria-label': 'Airplane Mode' });
    this.screen = h('div', { class: 'ph-screen' });
    this.el = h(
      'div',
      { class: 'phone off', 'aria-hidden': 'true', role: 'dialog', 'aria-label': 'Phone' },
      h('div', { class: 'ph-shade', onclick: () => this.close() }),
      h(
        'div',
        { class: 'ph-device' },
        h('div', { class: 'ph-bezel' },
          h('div', { class: 'ph-status' }, this.clock, h('span', { class: 'ph-island' }), this.airplane, h('span', { class: 'ph-sig' }, h('i'), h('i'), h('i'), h('i')), h('span', { class: 'ph-batt' }, h('i'))),
          this.screen,
          // The Duo's fold, down the middle of the unfolded screen (only drawn when it's unfolded: .phone.duo).
          h('span', { class: 'ph-crease', 'aria-hidden': 'true' }),
          h('button', { class: 'ph-homebar', 'aria-label': 'Home screen', onclick: () => this.go('home') }),
        ),
      ),
    );
    // Wider than tall (a desktop, or a phone held sideways): the phone lays out wide. On a desktop or tablet it's the
    // CaliPhone Duo, unfolded (a fold and a punch-hole camera); on a mobile it's the CaliPhone turned sideways (no fold).
    this.el.classList.add(phoneModel() === 'phone' ? 'caliphone' : 'calduo');
    const fold = () => this.el.classList.toggle('duo', window.innerWidth > window.innerHeight);
    fold();
    window.addEventListener('resize', fold);
    window.addEventListener('orientationchange', fold);
  }

  get isOpen(): boolean {
    return this.openNow;
  }

  /** Pull the phone up, on its home screen or straight into an app. */
  open(app: AppId = 'home'): void {
    if (!this.d.progress()) return;
    this.app = app;
    this.restyle();
    this.render();
    this.tick();
    this.openNow = true;
    this.el.classList.remove('off', 'leaving');
    this.el.setAttribute('aria-hidden', 'false');
    // Next frame, so the slide-up animates from the pocket.
    requestAnimationFrame(() => requestAnimationFrame(() => this.openNow && this.el.classList.add('up')));
    this.d.sound('open');
    this.d.shown(true);
    this.clockTimer = window.setInterval(() => this.tick(), 1000);
  }

  /** Put it away. `then` runs once it's down. */
  close(then?: () => void): void {
    if (!this.openNow) return;
    if (this.d.hosting()) this.d.closeHosted();
    this.d.host(null);
    this.openNow = false;
    clearInterval(this.clockTimer);
    this.unwatch();
    this.unwatch = () => {};
    this.pick(null);
    this.el.classList.remove('up');
    this.el.classList.add('leaving');
    this.el.setAttribute('aria-hidden', 'true');
    this.d.sound('close');
    const done = () => {
      if (this.openNow) return;
      this.el.classList.add('off');
      this.el.classList.remove('leaving');
      this.d.shown(false, !!then);
      if (then) then();
    };
    window.setTimeout(done, 260);
  }

  toggle(): void {
    if (this.openNow) this.close();
    else this.open();
  }

  /** Back: an app goes back to the home screen; the home screen puts the phone away. */
  back(): void {
    if (this.app === 'embed' && this.d.hosting()) this.d.closeHosted();
    else if (this.app === 'browser' && this.browserView?.back()) return;
    else if (this.view && this.view.app === this.app && this.view.back()) return;
    else if (this.app === 'store' && this.storePage) ((this.storePage = null), this.render());
    else if (this.app === 'home' && this.editing) this.setEditing(false);
    else if (this.app !== 'home') this.go('home');
    else this.close();
  }

  /** Put the phone away at once, no animation (the area is reloading under it). */
  dismiss(): void {
    if (!this.openNow) return;
    this.openNow = false;
    clearInterval(this.clockTimer);
    this.unwatch();
    this.unwatch = () => {};
    this.pick(null);
    this.d.host(null);
    this.el.classList.remove('up', 'leaving');
    this.el.classList.add('off');
    this.el.setAttribute('aria-hidden', 'true');
    this.d.shown(false, true);
  }

  /** The screen inside the phone closed: back to the home screen, unless another took its place. */
  hostEmptied(): void {
    window.setTimeout(() => {
      if (this.openNow && this.app === 'embed' && !this.d.hosting()) this.go('home');
    }, 0);
  }

  /** Something new came in: refresh what's showing. */
  refresh(): void {
    if (this.openNow) this.render();
  }

  private go(app: AppId): void {
    this.d.sound('tap');
    if (app !== 'home') this.editing = false;
    if (this.view && this.view.app !== app) this.view = null;
    if (app !== 'embed') {
      this.d.host(null);
      this.unwatch();
      this.unwatch = () => {};
    }
    this.app = app;
    this.render();
  }

  /** A bigger app (Map, Me, Crew, Settings): its screen opens inside the phone, under the phone's own bar. */
  private launch(fn: () => void, title = ''): void {
    this.d.sound('tap');
    this.app = 'embed';
    const box = h('div', { class: 'ph-embed' });
    this.screen.replaceChildren(h('div', { class: 'ph-appview view-embed' },
      h('div', { class: 'ph-bar' },
        h('button', { class: 'ph-back', 'aria-label': 'Back', onclick: () => this.back() }, h('img', { src: ICON('arrow_left'), alt: '' })),
        h('b', { text: title }),
      ),
      box,
    ));
    this.screen.dataset.app = 'embed';
    this.el.classList.add('full');
    embedPortraitRules();
    this.unwatch();
    this.unwatch = markNarrow(box);
    this.d.host(box);
    fn();
  }

  /** Put the phone away and then do something in the world (a cab ride, editing the house). */
  private leave(fn: () => void): void {
    this.d.sound('tap');
    this.close(fn);
  }

  /**
   * The keys or a pad, on the phone's own screens: arrows (or the D-pad / stick) move between its buttons by where
   * they are on screen, Enter (or A) presses the one picked. Mouse, touch and pen just press buttons directly.
   * Returns whether the phone used it.
   */
  nav(a: 'up' | 'down' | 'left' | 'right' | 'confirm'): boolean {
    if (!this.openNow || this.app === 'embed') return false;
    const all = Array.from(this.screen.querySelectorAll<HTMLElement>('button, a[href], input, [tabindex="0"]')).filter((e) => {
      if ((e as HTMLButtonElement).disabled) return false;
      const r = e.getBoundingClientRect();
      return r.width > 0 && r.height > 0;
    });
    if (!all.length) return false;
    const cur = this.picked && this.picked.isConnected && all.includes(this.picked) ? this.picked : null;
    if (a === 'confirm') {
      if (!cur) return this.pick(all.find((e) => e.classList.contains('ph-app')) ?? all[0]), true;
      if (cur instanceof HTMLInputElement) cur.focus();
      else cur.click();
      return true;
    }
    if (!cur) return this.pick(all.find((e) => e.classList.contains('ph-app')) ?? all[0]), true;
    this.pick(nearest(all, cur, a) ?? cur);
    return true;
  }

  private pick(el: HTMLElement | null): void {
    this.picked?.classList.remove('ph-pick');
    this.picked = el;
    if (!el) return;
    el.classList.add('ph-pick');
    el.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    this.d.sound('open');
  }

  private tick(): void {
    // The town's clock, not the real one (world/clock.ts).
    const p = this.d.progress();
    const t = p ? timeText(clockOf(p)) : '';
    if (this.clock.textContent !== t) this.clock.textContent = t;
    if (p) this.restyle();
  }

  private render(): void {
    if (this.app === 'embed') return;
    this.picked = null;
    // In an app the phone comes to the middle of the screen and grows; on its home screen it sits in the corner.
    this.el.classList.toggle('full', this.app !== 'home');
    if (this.app === 'map') return this.renderMap();
    if (this.app === 'browser') return this.renderBrowser();
    if (this.app === 'settings' || this.app === 'shop' || this.app === 'photos') return this.renderView(this.app);
    if (this.app === 'radio') return this.renderRadio();
    const view = this.app === 'home' ? this.homeScreen() : this.appScreen(this.app);
    this.screen.replaceChildren(view);
    this.screen.dataset.app = this.app;
  }

  /** Open the phone straight on a GraftWiki article (the pause menu's Controls and Moves): Surf, on graftwiki.co.uk. */
  openWiki(page: WikiPage): void {
    this.openUrl(page === 'index' ? 'graftwiki.co.uk' : `graftwiki.co.uk/wiki/${page}`);
  }

  /** Open Surf on a page (from Messages, Heat's "How heat works", the pause menu). */
  openUrl(url: string): void {
    this.browser.history = this.browser.history.slice(0, this.browser.at + 1);
    this.browser.history.push({ url, scroll: 0 });
    this.browser.at = this.browser.history.length - 1;
    this.browserView = null;
    if (this.openNow) this.go('browser');
    else this.open('browser');
  }

  /** Settings, the shop and Photos: built once when opened, kept while you're in them. */
  private renderView(app: 'settings' | 'shop' | 'photos'): void {
    if (this.view?.app === app && this.screen.contains(this.view.el)) return;
    const p = () => this.d.progress()!;
    const tap = () => this.d.sound('tap');
    const restyle = () => this.restyle();
    const saved = () => this.d.saved();
    const v = app === 'settings'
      ? settingsApp({ progress: p, atHome: () => this.d.atHome(), podsIn: () => this.d.radio().earbudsIn(), openGame: () => this.launch(() => this.d.openSettings(), 'Hard Graft'), restyle, saved, sound: tap, place: () => {
        const here = this.d.here();
        return here ? place(here.area).name : 'Brack';
      } })
      : app === 'shop'
        ? shopApp({ progress: p, saved, sound: tap, restyle })
        : photosApp({ phone: () => (p().save.phone ??= { apps: [] }), setWallpaper: (id) => ((p().save.phone!.wallpaper = id), restyle(), saved(), tap()), sound: tap });
    this.view = { app, ...v };
    const titled = app !== 'settings';
    this.screen.replaceChildren(h('div', { class: `ph-appview view-${app}` },
      titled ? h('div', { class: 'ph-bar' }, h('button', { class: 'ph-back', 'aria-label': 'Back', onclick: () => this.back() }, h('img', { src: ICON('arrow_left'), alt: '' })), h('b', { text: app === 'shop' ? 'CaliLabs' : 'Photos' })) : null,
      h('div', { class: 'ph-viewbody' }, v.el),
      app === 'settings' ? h('button', { class: 'st-exit', 'aria-label': 'Home screen', onclick: () => this.go('home') }) : null,
    ));
    this.screen.dataset.app = app;
  }

  /** The phone's look from the save: wallpaper, brightness, the case's colour, Airplane Mode and the battery. */
  private restyle(): void {
    const p = this.d.progress();
    if (!p) return;
    const ph = p.save.phone ?? { apps: [] };
    this.screen.style.setProperty('--wall', wallpaperCss(ph.wallpaper));
    this.screen.style.setProperty('--dim', String(Math.max(0, 1 - (ph.brightness ?? 1)) * 0.75));
    const c = CASES.find((k) => k.id === ph.case) ?? CASES[0];
    this.el.style.setProperty('--case', c.colour);
    this.el.style.setProperty('--case-edge', c.edge);
    this.airplane.classList.toggle('on', !!ph.airplane);
    this.el.classList.toggle('airplane', !!ph.airplane);
    const pct = batteryPct(clockOf(p));
    const bar = this.el.querySelector<HTMLElement>('.ph-batt i');
    if (bar && bar.style.width !== `${pct}%`) {
      bar.style.width = `${pct}%`;
      bar.classList.toggle('low', pct <= 20);
    }
  }

  /** Surf: the browser keeps its page (and the page its scroll) when the phone refreshes under it. */
  private renderBrowser(): void {
    if (this.browserView && this.screen.contains(this.browserView.el)) return;
    this.browserView = browserApp({
      progress: () => this.d.progress()!,
      wiki: this.d.wiki,
      radio: () => this.d.radio(),
      openApp: (id) => this.openApp(id),
      sound: () => this.d.sound('tap'),
    }, this.browser);
    const view = h('div', { class: 'ph-appview view-browser' }, this.browserView.el);
    this.screen.replaceChildren(view);
    this.screen.dataset.app = 'browser';
  }

  /** Open an app by its key, or its page in CaliStore when it isn't on the phone. */
  private openApp(id: AppKey): void {
    const p = this.d.progress()!;
    if (!installed(p, id)) {
      this.storePage = id;
      return this.go('store');
    }
    this.appDefs().find((a) => a.id === id)?.open();
  }

  /** CaliLabs FM: its own tabs under the phone's bar, live lines that tick while it's open. */
  private radioState: RadioAppState = { tab: 'live' };
  private renderRadio(): void {
    const body = this.screen.querySelector('.rd-pane') as HTMLElement | null;
    const y = body?.scrollTop ?? 0;
    const view = h(
      'div',
      { class: 'ph-appview view-radio' },
      h('div', { class: 'ph-bar' },
        h('button', { class: 'ph-back', 'aria-label': 'Back', onclick: () => this.go('home') }, h('img', { src: ICON('arrow_left'), alt: '' })),
        h('b', { text: 'CaliLabs FM' }),
      ),
      h('div', { class: 'ph-body rd-body' }, radioApp(this.d.radio(), this.radioState, () => {
        this.d.sound('tap');
        this.renderRadio();
      }, () => this.d.saved())),
    );
    this.screen.replaceChildren(view);
    this.screen.dataset.app = 'radio';
    const again = this.screen.querySelector('.rd-pane') as HTMLElement | null;
    if (again && body) again.scrollTop = y;
  }

  /** Maps: full-bleed, its own sheet and buttons; a small back button over the map. */
  private renderMap(): void {
    const p = this.d.progress();
    const here = this.d.here();
    if (!p || !here) return;
    const view = mapApp({
      progress: p,
      here: { area: here.area, x: here.x },
      calm: here.calm,
      travel: (area, opt) => this.leave(() => this.d.travel(area, opt)),
      setDestination: (area) => this.d.setDestination(area),
    });
    this.screen.replaceChildren(h('div', { class: 'ph-appview view-map' }, view, h('button', { class: 'pm-back', 'aria-label': 'Back', onclick: () => this.go('home') }, h('img', { src: ICON('arrow_left'), alt: '' }))));
    this.screen.dataset.app = 'map';
  }

  // ---- home screen ---------------------------------------------------------------------------

  /** Every app the phone knows how to open, installed or not. */
  private appDefs(): (AppDef & { id: AppKey })[] {
    const unread = () => this.d.unread();
    const open: Record<AppKey, () => void> = {
      messages: () => this.go('messages'),
      map: () => this.go('map'),
      browser: () => this.go('browser'),
      store: () => ((this.storePage = null), this.go('store')),
      settings: () => this.go('settings'),
      shop: () => this.go('shop'),
      photos: () => this.go('photos'),
      me: () => this.launch(() => this.d.openMe('character'), 'Me'),
      cabs: () => this.go('cabs'),
      jobs: () => this.go('jobs'),
      crew: () => this.launch(() => this.d.openMe('crew'), 'Crew'),
      heat: () => ((this.kerriganSaid = ''), this.go('heat')),
      radio: () => ((this.d.radio().notice = ''), this.go('radio')),
      house: () => this.go('house'),
      firms: () => ((this.firmSaid = ''), this.go('firms')),
    };
    return APPS.map((a) => ({
      id: a.id, name: a.name, icon: a.icon, open: open[a.id], img: a.id === 'photos' ? '/art/menu/street-3.webp' : undefined,
      badge: a.id === 'messages' ? unread : a.id === 'store' ? () => this.storeDot() : undefined,
    }));
  }

  /** The store's dot: no bank yet, or something you'll want that isn't on the phone. */
  private storeDot(): number {
    const p = this.d.progress();
    if (!p) return 0;
    return (p.save.bank ? 0 : 1) + (firmsOpen(p) && !installed(p, 'firms') ? 1 : 0);
  }

  /** On the home screen: what's installed (the Business app only once there are leases), and your bank's app. */
  private apps(): AppDef[] {
    const p = this.d.progress()!;
    const defs = this.appDefs().filter((a) => !DOCK.includes(a.id) && (installed(p, a.id) || this.downloads.has(a.id)) && (a.id !== 'firms' || firmsOpen(p)));
    const bank = this.bankApp();
    const i = defs.findIndex((a) => a.id === 'cabs');
    defs.splice(i < 0 ? 0 : i + 1, 0, ...(bank as (AppDef & { id: AppKey })[]));
    return defs;
  }

  private dock(): AppDef[] {
    return this.appDefs().filter((a) => DOCK.includes(a.id));
  }

  /** Your bank's own app, once you've picked one in the store. */
  private bankApp(): AppDef[] {
    const b = myBank(this.d.progress()!);
    return b ? [{ id: 'bank', name: b.name, icon: 'coins', img: b.logo, tint: b.bg, open: () => this.go('bank') }] : [];
  }

  private homeScreen(): HTMLElement {
    const p = this.d.progress()!;
    const c = clockOf(p);
    const icon = (a: AppDef) => {
      const n = a.badge?.() ?? 0;
      const dl = this.downloads.get(a.id);
      const removable = (STORE_APPS as readonly string[]).includes(a.id) && !dl;
      const el = h('button', { class: `ph-app app-${a.id}${dl ? ' dl' : ''}`, 'data-app': a.id, onclick: () => {
        if (this.editing || dl) return;
        a.open();
      } },
        h('span', { class: `ph-appicon${a.img ? ' logo' : ''}`, style: a.tint ? `background:${a.tint}` : '' },
          h('img', { src: a.img ?? ICON(a.icon), alt: '', draggable: 'false' }),
          n && !dl ? h('span', { class: 'ph-badge', text: String(Math.min(n, 9)) }) : null,
          dl ? h('span', { class: 'ph-dlpie', 'data-dl': a.id }) : null,
          removable ? h('span', { class: 'ph-minus', role: 'button', 'aria-label': `Remove ${a.name}`, onclick: (e: Event) => (e.stopPropagation(), this.askRemove(a.id as AppKey)) }) : null,
        ),
        h('span', { class: 'ph-appname', text: dl ? (this.dlPct(a.id) < 1 ? 'Loading…' : 'Installing…') : a.name }),
      );
      // Hold an icon to take apps off (as a real phone does).
      const cancel = () => clearTimeout(this.holdTimer);
      el.addEventListener('pointerdown', () => {
        cancel();
        this.holdTimer = window.setTimeout(() => this.setEditing(true), 550);
      });
      el.addEventListener('pointerup', cancel);
      el.addEventListener('pointerleave', cancel);
      el.addEventListener('pointercancel', cancel);
      el.addEventListener('contextmenu', (e) => e.preventDefault());
      return el;
    };
    return h(
      'div',
      { class: `ph-home${this.editing ? ' editing' : ''}`, onclick: (e: Event) => {
        if (this.editing && !(e.target as HTMLElement).closest('.ph-app, .ph-done, .ph-sheet')) this.setEditing(false);
      } },
      this.editing ? h('button', { class: 'ph-done', onclick: () => this.setEditing(false), text: 'Done' }) : null,
      h('div', { class: 'ph-lock' },
        h('div', { class: 'ph-bigtime', text: timeText(c) }),
        h('div', { class: 'ph-date', text: `${dayName(c)}, day ${dayOf(c)}` }),
        h('div', { class: 'ph-widget' }, h('span', { text: 'On you' }), h('b', { text: money(p.save.cash.pocket) }), ...(p.save.bank ? [h('span', { text: 'Bank' }), h('b', { text: money(p.save.cash.bank) })] : [])),
      ),
      h('div', { class: 'ph-side' },
        h('div', { class: 'ph-grid' }, ...this.apps().map(icon)),
        h('div', { class: 'ph-dock' }, ...this.dock().map(icon)),
      ),
      h('div', { class: 'ph-os', text: 'CaliLabsOS' }),
    );
  }

  private setEditing(on: boolean): void {
    if (this.editing === on) return;
    this.editing = on;
    if (this.app === 'home') this.render();
  }

  /** "Remove Jobs?": a sheet over the home screen. Nothing's lost: the app's data is in the save. */
  private askRemove(id: AppKey): void {
    const home = this.screen.querySelector('.ph-home');
    if (!home) return;
    home.querySelector('.ph-sheet')?.remove();
    const sheet = h('div', { class: 'ph-sheet' },
      h('div', { class: 'ph-sheet-card' },
        h('span', { class: 'ph-appicon' }, h('img', { src: ICON(APP[id].icon), alt: '' })),
        h('b', { text: `Remove “${APP[id].name}”?` }),
        h('p', { text: 'It comes off your phone. Get it again any time from CaliStore: nothing in it is lost.' }),
        h('button', { class: 'ph-sheet-btn danger', onclick: () => {
          const el = this.screen.querySelector(`.ph-app[data-app="${id}"]`);
          sheet.remove();
          el?.classList.add('going');
          window.setTimeout(() => {
            if (uninstall(this.d.progress()!, id)) this.d.saved();
            this.render();
          }, 260);
        } }, 'Remove app'),
        h('button', { class: 'ph-sheet-btn', onclick: () => sheet.remove() }, 'Cancel'),
      ),
    );
    home.append(sheet);
  }

  // ---- downloads ---------------------------------------------------------------------------------

  private dlPct(id: string): number {
    const d = this.downloads.get(id);
    return d ? Math.min(1, (Date.now() - d.t0) / d.ms) : 1;
  }

  /** Get an app: it goes on the phone now, and downloads on screen (store button and home icon fill a ring). */
  private getApp(id: AppKey | 'bank:califax' | 'bank:lloyds'): void {
    const p = this.d.progress()!;
    // Room for it? (A Duo has room for every app in the store, but the check is the phone's, not the store's.)
    const need = id.startsWith('bank:') ? (p.save.bank ? 0 : BANK_APP_MB) : APP[id as AppKey].sizeMb;
    if (!roomFor(p, need)) {
      this.storeSaid = `Not enough storage: ${APP[id as AppKey]?.name ?? 'this app'} needs ${mbText(need)}. Delete an app in Settings → General → Phone Storage.`;
      return this.render();
    }
    this.storeSaid = '';
    if (id.startsWith('bank:')) {
      const bank = id.slice(5) as 'califax' | 'lloyds';
      if (!chooseBank(p, bank)) return;
      this.downloads.set(id, { t0: Date.now(), ms: 2200 });
    } else {
      if (!install(p, id as AppKey)) return;
      this.downloads.set(id, { t0: Date.now(), ms: downloadMs(id as AppKey) });
    }
    this.d.saved();
    this.d.sound('tap');
    this.render();
    this.tickDownloads();
  }

  private tickDownloads(): void {
    if (this.dlRaf) return;
    const step = () => {
      this.dlRaf = 0;
      let done = false;
      for (const [id] of this.downloads) {
        const pct = this.dlPct(id);
        this.screen.querySelectorAll<HTMLElement>(`[data-dl="${id}"]`).forEach((el) => el.style.setProperty('--pct', String(pct)));
        // The last stretch reads "Installing…" on the home screen.
        if (pct >= 0.85) this.screen.querySelectorAll<HTMLElement>(`.ph-app[data-app="${id}"] .ph-appname`).forEach((e) => (e.textContent = 'Installing…'));
        if (pct >= 1) {
          this.downloads.delete(id);
          this.justDone.add(id.startsWith('bank:') ? 'bank' : id);
          done = true;
        }
      }
      if (done && this.openNow && (this.app === 'home' || this.app === 'store')) {
        this.render();
        // The new icon pops in.
        this.screen.querySelectorAll('.ph-app').forEach((e) => {
          const id = (e as HTMLElement).dataset.app;
          if (id && this.justDone.has(id)) e.classList.add('arrived');
        });
        this.justDone.clear();
      }
      if (this.downloads.size) this.dlRaf = requestAnimationFrame(step);
    };
    this.dlRaf = requestAnimationFrame(step);
  }
  private justDone = new Set<string>();

  // ---- apps --------------------------------------------------------------------------------------

  private appScreen(app: AppId): HTMLElement {
    const titles: Record<AppId, string> = { home: '', messages: 'Messages', cabs: 'Duber', bank: myBank(this.d.progress()!)?.name ?? 'Bank', store: 'CaliStore', jobs: 'Jobs', heat: 'Heat', house: 'Home', embed: '', map: 'Maps', browser: 'Surf', settings: 'Settings', shop: 'CaliLabs', photos: 'Photos', firms: 'Business', radio: 'CaliLabs FM' };
    const body = app === 'messages' ? this.messages() : app === 'cabs' ? this.cabs() : app === 'bank' ? this.bank() : app === 'store' ? this.store() : app === 'jobs' ? this.jobs() : app === 'heat' ? this.heat() : app === 'firms' ? this.firms() : this.house();
    return h(
      'div',
      { class: `ph-appview view-${app}` },
      h('div', { class: 'ph-bar' },
        h('button', { class: 'ph-back', 'aria-label': 'Back', onclick: () => this.go('home') }, h('img', { src: ICON('arrow_left'), alt: '' })),
        h('b', { text: titles[app] }),
      ),
      h('div', { class: 'ph-body' }, ...body),
    );
  }

  private messages(): HTMLElement[] {
    const p = this.d.progress()!;
    const { needs, log } = this.d.messages();
    this.d.markRead();
    const out: HTMLElement[] = [
      h('div', { class: 'ph-thread' },
        h('div', { class: 'ph-avatar', text: 'M' }),
        h('div', { class: 'ph-bubble' }, h('b', { text: 'Mo' }), h('p', { text: moHint(p) })),
      ),
    ];
    // Bent Kerrigan, once he's your contact: his favours are in the Heat app, so his thread points there.
    if (p.save.police.contact && !p.save.police.burned)
      out.push(h('button', { class: 'ph-thread ph-thread-btn', 'data-nav': true, onclick: () => ((this.kerriganSaid = ''), this.go('heat')) },
        h('div', { class: 'ph-avatar kerrigan', text: 'K' }),
        h('div', { class: 'ph-bubble' }, h('b', { text: 'Sgt Kerrigan' }), h('p', { text: 'Need a street cooled off, your gear out of the property store, or a word on who’s looking for you? Open Heat. And not on this phone again.' })),
      ));
    if (needs.length) {
      out.push(h('div', { class: 'ph-sec', text: 'You' }));
      for (const n of needs) out.push(h('div', { class: `ph-note need u${n.urgency}` }, h('img', { src: ICON(n.key === 'hunger' ? 'food' : n.key === 'hygiene' ? 'shower' : n.key === 'bladder' ? 'toilet' : n.key === 'teeth' ? 'tooth' : n.key === 'energy' ? 'sleep' : 'info'), alt: '' }), h('span', { text: n.tip })));
    }
    out.push(h('div', { class: 'ph-sec', text: 'Recent' }));
    if (!log.length) out.push(h('p', { class: 'ph-empty', text: 'Nothing new.' }));
    // Newest first, each with how long ago it came in.
    const recent = [...log].reverse().sort((a, b) => (b.at ?? 0) - (a.at ?? 0));
    for (const m of recent)
      out.push(h('div', { class: `ph-note ${m.kind}` }, h('span', { text: m.text }), h('small', { class: 'ph-ago', text: `${(m.count ?? 1) > 1 ? `×${m.count}  ` : ''}${ago(m.at)}` })));
    return out;
  }

  private cabs(): HTMLElement[] {
    const p = this.d.progress()!;
    const here = this.d.here();
    if (!here) return [];
    const out: HTMLElement[] = [
      h('div', { class: 'ph-hero' }, h('img', { src: ICON('car_hatch'), alt: '' }), h('div', {}, h('b', { text: `On the meter: £${CAB_FLAG.toFixed(2)} + £${CAB_PER_MILE.toFixed(2)} a mile` }), h('span', { text: `Cash or card. ${money(p.spendable())} you can pay with here.` }))),
    ];
    if (!here.calm) out.push(h('p', { class: 'ph-warn', text: 'Not with a fight on. Sort it out first.' }));
    // Home first, then everywhere a cab stops that you know.
    const homeOpt = travelOptions(p, here.area, 'home', here.calm).find((o) => o.kind === 'home');
    if (homeOpt && here.area !== 'home' && here.area !== 'basement') out.push(this.ride('Home', '14 Tanner Road', homeOpt, 'home'));
    const seen = new Set<AreaId>();
    for (const pl of places()) {
      if (pl.id === here.area || seen.has(pl.id) || !onMap(pl.id) || !cabStop(pl.id) || !unlocked(p, pl.id)) continue;
      seen.add(pl.id);
      const opt = travelOptions(p, here.area, pl.id, here.calm, here.x).find((o) => o.kind === 'cab');
      if (opt) out.push(this.ride(pl.name, pl.district, opt, pl.id));
    }
    return out;
  }

  private ride(name: string, where: string, opt: TravelOption, area: AreaId): HTMLElement {
    return h('div', { class: 'ph-row' },
      h('div', { class: 'ph-what' }, h('b', { text: name }), h('span', { text: opt.ok ? (opt.miles !== undefined ? `${where} · ${opt.miles.toFixed(1)} mi` : where) : opt.why ?? where })),
      h('button', { class: 'ph-btn', disabled: !opt.ok, onclick: () => this.leave(() => this.d.travel(area, opt)) }, opt.kind === 'home' ? 'Go' : `£${opt.cost}`),
    );
  }

  /** Heat, district by district: where you are first, then the hottest. */
  private heat(): HTMLElement[] {
    const p = this.d.progress()!;
    const map = p.save.districtHeat;
    const here = p.here;
    const total = (d: string) => HEAT_KINDS.reduce((t, k) => t + p.heatIn(d)[k], 0);
    const names = [...new Set([here, ...Object.keys(map), ...Object.keys(p.save.rep ?? {})].filter(Boolean))].sort((a, b) => (a === here ? -1 : b === here ? 1 : total(b) - total(a)));
    const LABEL: Record<HeatKind, string> = { police: 'Police', street: 'Locals', gang: 'Gang' };
    const card = (d: string) => {
      const h0 = p.heatIn(d);
      const notes: string[] = [];
      if (h0.police >= ARREST_HEAT) notes.push('Wanted: lose a fight here and you’re nicked.');
      else if (h0.police >= 40) notes.push('The police may be waiting when you arrive.');
      if (h0.street >= KNOWN_FACE_HEAT) notes.push('People know your face.');
      if (p.gangOn(d) && h0.gang < GANG_GRUDGE) notes.push('You’ve taken on their boss: their crew are watching you.');
      if (h0.gang >= GANG_HUNT) notes.push('Their crew are looking for you.');
      else if (h0.gang >= GANG_GRUDGE) notes.push('Their crew come at you harder.');
      return h('div', { class: `ph-heat${d === here ? ' here' : ''}` },
        h('div', { class: 'ph-heat-head' }, h('b', { text: d }), d === here ? h('span', { class: 'ph-heat-here', text: 'You’re here' }) : null),
        ...HEAT_KINDS.map((k) => h('div', { class: `ph-heat-row k-${k}` },
          h('span', { class: 'ph-heat-k', text: LABEL[k] }),
          h('span', { class: 'ph-heat-bar' }, h('i', { style: `width:${h0[k]}%` })),
          h('span', { class: 'ph-heat-w', text: k === 'gang' && !p.gangOn(d) && !h0.gang ? 'Not involved' : heatWord(h0[k]) }),
        )),
        h('div', { class: 'ph-heat-row k-rep' },
          h('span', { class: 'ph-heat-k', text: 'Name' }),
          h('span', { class: 'ph-rep-bar' }, h('i', { style: repBar(repIn(p, d)) })),
          h('span', { class: 'ph-heat-w', text: TIER_NAMES[repTier(repIn(p, d))] }),
        ),
        notes.length ? h('p', { class: 'ph-heat-note', text: notes.join(' ') }) : null,
      );
    };
    const out: HTMLElement[] = [h('p', { class: 'ph-heat-intro', text: 'What the police, the locals and the gangs think of you, and your name round there. Heat cools off as you move about; your name doesn’t.' })];
    // What people have told you about and you haven't found yet (world/rumours.ts).
    const rumours = openRumours(p);
    if (rumours.length) {
      out.push(h('div', { class: 'ph-sec', text: 'Rumours' }));
      for (const r of rumours) out.push(h('div', { class: 'ph-note item' }, h('span', { text: `${r.street}: “${r.label}”` })));
    }
    out.push(...this.kerrigan(names));
    if (!names.length) out.push(h('p', { class: 'ph-empty', text: 'Nobody’s looking for you. Yet.' }));
    for (const d of names) out.push(card(d));
    out.push(h('button', { class: 'ph-link', onclick: () => this.openUrl('graftwiki.co.uk/wiki/heat'), text: 'How heat works' }));
    return out;
  }

  /** What Kerrigan last said (a favour done, or him getting caught). */
  private kerriganSaid = '';

  /**
   * Sgt Kerrigan, once you've paid him to lose your paperwork (progress/cops.ts): he cools a district's police
   * down and gets seized gear out of the property store, for a price, and tips you off when they're waiting for
   * you. Every favour has a small chance he's caught, and then the police everywhere come for you.
   */
  private kerrigan(districts: string[]): HTMLElement[] {
    const p = this.d.progress()!;
    const s = p.save.police;
    const out: HTMLElement[] = [];
    if (this.kerriganSaid) out.push(h('p', { class: 'ph-warn ph-kerrigan-said', text: this.kerriganSaid }));
    if (!s.contact) return out;
    out.push(h('div', { class: 'ph-sec', text: 'Sgt Kerrigan' }));
    out.push(h('p', { class: 'ph-heat-note', text: 'Bent as a nine-bob note. He rings ahead when they’re waiting for you. Every favour’s a risk: if he’s caught, he talks.' }));
    const done = (f: Favour, what: string) => {
      this.kerriganSaid = f.caught
        ? `Kerrigan’s been caught on the take, and he’s talking. Police heat up everywhere. He’s off your phone for good.`
        : `Kerrigan: "Done." ${what} (£${f.price})`;
      this.d.saved();
      this.render();
    };
    const have = p.spendable();
    for (const d of districts) {
      const heat = p.heatIn(d).police;
      if (heat <= 0) continue;
      const price = coolPrice(heat);
      out.push(h('div', { class: 'ph-row' },
        h('div', { class: 'ph-what' }, h('b', { text: `Cool off ${d}` }), h('span', { text: 'Police heat there to nothing' })),
        h('button', { class: 'ph-btn', disabled: have < price, onclick: () => done(kerriganCool(p, d, Math.random()), `${d}’s gone quiet.`) }, money(price)),
      ));
    }
    if (s.seized.length) {
      const n = s.seized.reduce((t, x) => t + x.qty, 0);
      const price = gearBackPrice(seizedValue(p));
      out.push(h('div', { class: 'ph-row' },
        h('div', { class: 'ph-what' }, h('b', { text: 'Gear back' }), h('span', { text: `${n} seized item${n === 1 ? '' : 's'} out of the property store, to your stash at home (still hot)` })),
        h('button', { class: 'ph-btn', disabled: have < price, onclick: () => done(kerriganGearBack(p, Math.random()), 'It’s in your stash.') }, money(price)),
      ));
    }
    return out;
  }

  /** CaliStore: the phone's app store. Apps download with a ring and land on the home screen; the banks' apps
   * open your account there (or move it); CaliLabs' own earbuds are sold here too. */
  private store(): HTMLElement[] {
    const p = this.d.progress()!;
    if (this.storePage) return this.storeDetail(this.storePage);
    const mine = p.save.bank;
    const apps = STORE_APPS.filter((id) => id !== 'firms' || firmsOpen(p));
    // The pick: the first thing you haven't got (your bank first, then the station, then the rest).
    const pickId = !mine ? 'bank:califax' : apps.find((id) => !installed(p, id));
    const out: HTMLElement[] = [];
    if (pickId) {
      const info = this.storeInfo(pickId);
      out.push(h('div', { class: `cs-pick ${pickId.replace(':', '-')}`, role: 'button', tabindex: '0', onclick: () => ((this.storePage = pickId), this.render()) },
        h('span', { class: 'cs-pick-k', text: !mine ? 'Start here' : 'Editors’ pick' }),
        h('b', { class: 'cs-pick-t', text: info.headline }),
        h('div', { class: 'cs-row in' }, this.storeIcon(pickId), h('div', { class: 'cs-what' }, h('b', { text: info.name }), h('span', { text: info.tagline })), this.getButton(pickId)),
      ));
    }
    const section = (title: string, ids: (AppKey | 'bank:califax' | 'bank:lloyds')[]) => {
      out.push(h('h3', { class: 'cs-h', text: title }));
      out.push(h('div', { class: 'cs-list' }, ...ids.map((id) => {
        const info = this.storeInfo(id);
        return h('div', { class: 'cs-row', role: 'button', tabindex: '0', onclick: () => ((this.storePage = id), this.d.sound('tap'), this.render()) },
          this.storeIcon(id), h('div', { class: 'cs-what' }, h('b', { text: info.name }), h('span', { text: info.tagline })), this.getButton(id));
      })));
    };
    section('Banking', ['bank:califax', 'bank:lloyds']);
    section('Apps for your phone', apps);
    // CaliLabs' own products are in their own app now.
    out.push(h('button', { class: 'cs-promo', onclick: () => this.go('shop') }, h('img', { src: ICON('cali_labs'), alt: '' }), h('span', {}, h('b', { text: 'CaliPods, the hi-fi and cases' }), h('small', { text: 'In the CaliLabs app on your home screen' })), h('i', {})));
    const st = storage(p);
    out.push(h('p', { class: 'cs-space', text: `${mbText(st.free)} free on your phone` }));
    if (this.storeSaid) out.push(h('p', { class: 'ph-small ph-said', text: this.storeSaid }));
    return out;
  }

  private storeInfo(id: AppKey | 'bank:califax' | 'bank:lloyds'): { name: string; tagline: string; headline: string; dev: string; category: string; size: number; rating: number; ratings: string; about: string; does: string[] } {
    if (id.startsWith('bank:')) {
      const b = BANKS[id.slice(5) as 'califax' | 'lloyds'];
      const pitch = BANK_PITCH[b.id];
      return { name: b.name, tagline: pitch.tagline, headline: 'Open a bank account in a minute', dev: b.name, category: 'Finance', size: BANK_APP_MB, rating: b.id === 'califax' ? 4.6 : 4.5, ratings: b.id === 'califax' ? '284K' : '197K', about: `${pitch.tagline} Getting the app opens your account; switching banks is free.`, does: pitch.perks };
    }
    const a = APP[id as AppKey];
    const headlines: Partial<Record<AppKey, string>> = { radio: 'The sound of the streets, live', heat: 'Know how hot it is before you go', house: 'Your house, from your phone', firms: 'Be your own boss', jobs: 'Work that pays cash', cabs: 'Get there in a Duber', crew: 'Keep your crew close' };
    return { name: a.name, tagline: a.tagline, headline: headlines[a.id] ?? a.tagline, dev: a.dev, category: a.category, size: a.sizeMb, rating: a.rating, ratings: a.ratings, about: a.about, does: a.does };
  }

  private storeIcon(id: AppKey | 'bank:califax' | 'bank:lloyds', big = false): HTMLElement {
    if (id.startsWith('bank:')) {
      const b = BANKS[id.slice(5) as 'califax' | 'lloyds'];
      return h('span', { class: `ph-appicon logo${big ? ' big' : ''}`, style: `background:${b.bg}` }, h('img', { src: b.logo ?? ICON('coins'), alt: '', draggable: 'false' }));
    }
    return h('span', { class: `ph-appicon${big ? ' big' : ''}` }, h('img', { src: ICON(APP[id as AppKey].icon), alt: '', draggable: 'false' }));
  }

  /** Get / a filling ring while it downloads / Open (Switch for the other bank). */
  private getButton(id: AppKey | 'bank:califax' | 'bank:lloyds'): HTMLElement {
    const p = this.d.progress()!;
    if (this.downloads.has(id)) {
      const ring = h('span', { class: 'cs-ring', 'data-dl': id, role: 'progressbar', 'aria-label': 'Downloading' }, h('i', {}));
      ring.style.setProperty('--pct', String(this.dlPct(id)));
      return ring;
    }
    const isBank = id.startsWith('bank:');
    const have = isBank ? p.save.bank === id.slice(5) : installed(p, id as AppKey);
    const label = have ? 'Open' : isBank && p.save.bank ? 'Switch' : 'Get';
    return h('button', { class: `cs-get${have ? ' open' : ''}`, onclick: (e: Event) => {
      e.stopPropagation();
      if (!have) return this.getApp(id);
      this.storePage = null;
      if (isBank) this.go('bank');
      else this.openApp(id as AppKey);
    } }, label);
  }

  /** One app's page in the store. */
  private storeDetail(id: AppKey | 'bank:califax' | 'bank:lloyds'): HTMLElement[] {
    const p = this.d.progress()!;
    const info = this.storeInfo(id);
    const removable = !id.startsWith('bank:') && installed(p, id as AppKey) && !this.downloads.has(id);
    return [
      h('button', { class: 'cs-back', onclick: () => ((this.storePage = null), this.d.sound('tap'), this.render()) }, '‹ CaliStore'),
      h('div', { class: 'cs-head' }, this.storeIcon(id, true), h('div', { class: 'cs-what' }, h('b', { text: info.name }), h('span', { text: info.dev }), this.getButton(id))),
      h('div', { class: 'cs-stats' },
        h('div', {}, h('span', { text: `${info.ratings} ratings` }), h('b', { text: info.rating.toFixed(1) }), h('i', { class: 'cs-stars', style: `--r:${info.rating}` })),
        h('div', {}, h('span', { text: 'Age' }), h('b', { text: '18+' }), h('small', { text: 'Years old' })),
        h('div', {}, h('span', { text: 'Category' }), h('b', { class: 'sm', text: info.category })),
        h('div', {}, h('span', { text: 'Size' }), h('b', { text: String(info.size) }), h('small', { text: 'MB' })),
      ),
      h('p', { class: 'cs-about', text: info.about }),
      h('h3', { class: 'cs-h', text: 'What it does' }),
      h('ul', { class: 'cs-does' }, ...info.does.map((t) => h('li', { text: t }))),
      removable ? h('button', { class: 'cs-remove', onclick: () => {
        if (uninstall(p, id as AppKey)) this.d.saved();
        this.d.sound('tap');
        this.render();
      } }, 'Remove from phone') : null,
    ].filter(Boolean) as HTMLElement[];
  }

  /** What the last CaliStore purchase said. */
  private storeSaid = '';

  private bank(): HTMLElement[] {
    const p = this.d.progress()!;
    const s = p.save;
    const f = s.finance;
    const rent = f.totals.rent.in;
    const b = myBank(p);
    if (!b) return this.store();
    // Balance only: money goes in at a branch, comes out at a branch or a cash machine (money/banking.ts).
    const card = h('div', { class: `ph-card ph-bankcard bank-${b.id}`, style: `--bk-bg:${b.bg};--bk-panel:${b.panel};--bk-accent:${b.accent}` },
        h('span', { text: 'Available balance' }), h('b', { class: 'ph-total', text: money(s.cash.bank) }),
        h('div', { class: 'ph-split' },
          h('div', {}, h('span', { text: 'Account' }), h('b', { text: accountNumber(s.character.name, b.id) })),
          h('div', {}, h('span', { text: 'Card' }), h('b', { text: 'Debit, contactless' })),
        ),
      );
    if (b.logo) card.prepend(h('img', { class: 'ph-banklogo', src: b.logo, alt: b.name, draggable: 'false' }));
    const out: HTMLElement[] = [
      card,
      h('p', { class: 'ph-small', text: `Pay in and take out at the ${b.name} branch (${BRANCH_OF[b.id]}). ${b.name} cash machines are free; other banks’ charge £${OTHER_BANK_FEE}. Shops take your card when your cash runs out.` }),
    ];
    const owed = s.police.owed;
    if (owed) {
      const who = COMPANIONS[owed.id]?.nickname ?? 'Your crew';
      out.push(h('div', { class: 'ph-row' }, h('div', { class: 'ph-what' }, h('b', { text: `Owed to ${who}` }), h('span', { text: 'Your bail money. Pay it in the Crew screen, or it comes out of your pockets, then this account, when you get home.' })), h('b', { class: 'ph-out', text: money(owed.left) })));
    }
    if (rent) out.push(h('div', { class: 'ph-row' }, h('div', { class: 'ph-what' }, h('b', { text: 'Rent in so far' }), h('span', { text: 'From the places you let out' })), h('b', { class: 'ph-in', text: money(rent) })));
    const lines = f.ledger.slice(-8).reverse();
    if (lines.length) {
      out.push(h('div', { class: 'ph-sec', text: 'Statement' }));
      for (const l of lines) out.push(h('div', { class: 'ph-line' }, h('span', { text: l.what }), l.amount ? h('b', { class: l.amount > 0 ? 'ph-in' : 'ph-out', text: `${l.amount > 0 ? '+' : '−'}${money(Math.abs(l.amount))}` }) : null));
    }
    return out;
  }

  /** The last thing the Business app said (a refusal or what happened). */
  private firmSaid = '';
  private firmSellArmed: FirmId | null = null;

  /** Your businesses: tills, costs, staff, cameras; and the ones for sale (business/firms.ts). */
  private firms(): HTMLElement[] {
    const p = this.d.progress()!;
    const news = settleFirms(p);
    if (news.length) this.d.saved();
    const out: HTMLElement[] = [];
    const act = (r: FirmResult | null, done: string) => {
      this.firmSaid = r && !r.ok ? r.reason : done;
      if (!r || r.ok) this.d.saved();
      this.d.sound('tap');
      this.render();
    };
    for (const n of news) out.push(h('p', { class: `ph-warn${n.kind === 'full' ? ' soft' : ''}`, text: newsText(n) }));
    if (this.firmSaid) out.push(h('p', { class: 'ph-small ph-said', text: this.firmSaid }));
    const mine = ownedFirms(p);
    if (mine.length) out.push(h('div', { class: 'ph-sec', text: 'Yours' }));
    for (const hd of mine) {
      const d = FIRMS[hd.id];
      const r = rates(hd);
      const here = p.here === d.district;
      const full = hd.till >= r.till;
      out.push(h('div', { class: 'ph-card ph-firm' },
        h('div', { class: 'ph-firm-head' }, h('b', { text: d.name }), h('span', { text: `${d.kind}, ${d.district}` })),
        h('div', { class: 'ph-firm-till' },
          h('span', { text: full ? 'Till full: stopped taking' : 'In the till' }),
          h('b', { class: full ? 'ph-out' : 'ph-in', text: `${gbp(hd.till)} of ${gbp(r.till)}` }),
          h('span', { class: 'ph-heat-bar' }, h('i', { style: `width:${Math.min(100, (hd.till / r.till) * 100)}%` })),
        ),
        h('div', { class: 'ph-split' },
          h('div', {}, h('span', { text: 'Takings' }), h('b', { text: `${gbp(r.takings)}/h` })),
          h('div', {}, h('span', { text: 'Costs (from your bank)' }), h('b', { text: `${gbp(r.costs)}/h` })),
        ),
        hd.arrears > 0 ? h('p', { class: 'ph-warn', text: `${gbp(hd.arrears)} in arrears: put money in your bank or empty the till. Past ${gbp(r.costs * ARREARS_HOURS)} the landlord takes it back.` }) : null,
        h('div', { class: 'ph-chips' }, ...STAFF.map((st, i) => h('button', { class: `ph-chip${hd.staff === i ? ' on' : ''}`, onclick: () => { setStaff(p, hd.id, i as 0 | 1 | 2); act(null, `${d.name}: ${st.name.toLowerCase()} from now on.`); } }, st.name))),
        h('div', { class: 'ph-firm-btns' },
          h('button', { class: 'ph-btn', disabled: !here || hd.till < 1, onclick: () => { const x = collectTill(p, hd.id); act(x, x.ok ? `${gbp(x.amount)} from the till into your pocket.` : ''); } }, here ? 'Empty the till' : `In ${d.district}`),
          hd.cctv ? h('span', { class: 'ph-small', text: 'CCTV fitted' }) : h('button', { class: 'ph-btn ghost', onclick: () => { const x = fitCctv(p, hd.id); act(x, 'Cameras up: robbers think twice now.'); } }, `CCTV ${gbp(CCTV_PRICE)}`),
          h('button', { class: 'ph-btn ghost', onclick: () => {
            if (this.firmSellArmed !== hd.id) { this.firmSellArmed = hd.id; this.firmSaid = `Sell the lease for ${gbp(Math.round(hd.paid * RESALE))}? Tap Sell again.`; return this.render(); }
            this.firmSellArmed = null;
            const x = sellFirm(p, hd.id);
            act(x, x.ok ? `Sold. ${gbp(x.amount)} into your bank.` : '');
          } }, this.firmSellArmed === hd.id ? 'Sure?' : 'Sell'),
        ),
        h('p', { class: 'ph-small', text: `Taken ${gbp(hd.taken)}, costs paid ${gbp(hd.spent)}, lease ${gbp(hd.paid)}.` }),
      ));
    }
    const forSale = FIRM_LIST.filter((d) => !ownedFirm(p, d.id));
    if (forSale.length) out.push(h('div', { class: 'ph-sec', text: 'Leases for sale' }));
    for (const d of forSale) {
      const why = buyRefusal(p, d.id);
      const r = rates({ id: d.id, staff: 1 });
      out.push(h('div', { class: 'ph-row ph-firm-sale' },
        h('div', { class: 'ph-what' }, h('b', { text: `${d.name}, ${d.district}` }), h('span', { text: `${d.blurb} About ${gbp(r.takings)} an hour in, ${gbp(r.costs)} out.` }), why ? h('small', { class: 'ph-why', text: why }) : null),
        h('button', { class: 'ph-btn', disabled: !!why, onclick: () => { const x = buyFirm(p, d.id); act(x, x.ok ? `${d.name} is yours. The manager’s got the keys; empty the till when you’re round here.` : ''); } }, gbp(d.price)),
      ));
    }
    out.push(h('p', { class: 'ph-small', text: `A manager runs each one while you play. The till holds ${TILL_MINUTES} minutes of trading: empty it in person, anywhere in that district. Costs go out of your bank whether the till’s full or not.` }));
    return out;
  }

  /** Armed by the first tap on "Drop the job" (the second drops it). */
  private dropArmed = false;

  private jobs(): HTMLElement[] {
    const p = this.d.progress()!;
    const dest = p.save.destination;
    const j = p.save.jobs.active;
    const out: HTMLElement[] = [];
    if (j) {
      const left = timeLeft(p);
      const to = this.jobArea(j);
      out.push(
        h('div', { class: 'ph-sec', text: 'On a job' }),
        h('div', { class: 'ph-card ph-job' },
          h('b', { text: j.title }),
          h('span', { text: `For ${j.giver}` }),
          h('p', { text: `${objectiveOf(j)}${left !== null ? `. ${Math.floor(left / 60)}:${String(left % 60).padStart(2, '0')} left.` : '.'}` }),
          h('div', { class: 'ph-actions' },
            h('button', { class: 'ph-btn', onclick: () => {
              this.d.setDestination(to);
              this.go('map');
            } }, 'Directions'),
            h('button', { class: `ph-btn${this.dropArmed ? ' danger' : ''}`, onclick: () => {
              if (!this.dropArmed) {
                this.dropArmed = true;
                return this.go('jobs');
              }
              this.dropArmed = false;
              failJob(p, 'dropped');
              this.d.saved();
              this.go('jobs');
            } }, this.dropArmed ? 'Tap again to drop it' : 'Drop the job'),
          ),
        ),
      );
    }
    out.push(
      h('div', { class: 'ph-sec', text: j ? 'The story' : 'Now' }),
      h('div', { class: 'ph-card ph-job' }, h('b', { text: j ? moHint(p) : this.d.objective() || 'Nothing on. Have a look round.' })),
    );
    if (!j) out.push(h('div', { class: 'ph-sec', text: 'Mo says' }), h('div', { class: 'ph-bubble solo' }, h('p', { text: moHint(p) })));
    if (dest && LEVELS[dest]) {
      out.push(h('div', { class: 'ph-sec', text: 'Heading to' }), h('div', { class: 'ph-row' },
        h('div', { class: 'ph-what' }, h('b', { text: place(dest).name }), h('span', { text: place(dest).district })),
        h('button', { class: 'ph-btn', onclick: () => this.go('map') }, 'Map'),
      ));
    }
    // Who gives out work, where to find them, and how you stand with them.
    out.push(h('div', { class: 'ph-sec', text: 'Contacts' }));
    for (const id of CONTACT_IDS) {
      const c = CONTACTS[id];
      const open = contactOpen(p, id);
      const met = p.save.jobs.met.includes(id);
      const tier = tierOf(standingWith(p, id));
      out.push(h('div', { class: 'ph-row ph-contact' },
        h('div', { class: 'ph-what' }, h('b', { text: `${c.name} · ${c.role}` }), h('span', { text: open ? c.where : `${c.where}. Not open to you yet.` })),
        open ? h('span', { class: 'ph-standing', text: met ? tier.name : 'Not met' }) : null,
        open ? h('button', { class: 'ph-btn', onclick: () => {
          this.d.setDestination(c.area);
          this.go('map');
        } }, 'Map') : null,
      ));
    }
    out.push(h('p', { class: 'ph-empty', text: 'Walk up to a contact and press USE to see their work. Now and then someone on the street needs a hand too: look for the yellow mark.' }));
    return out;
  }

  /** Where the job takes you next: the target's street, or back to whoever gave it. */
  private jobArea(j: ActiveJob): AreaId {
    if (j.stage === 'back' && j.from !== 'street') return CONTACTS[j.from].area;
    return j.area;
  }

  private house(): HTMLElement[] {
    if (!this.d.atHome()) {
      const here = this.d.here();
      const p = this.d.progress()!;
      const opt = here ? travelOptions(p, here.area, 'home', here.calm).find((o) => o.kind === 'home') : undefined;
      return [
        h('div', { class: 'ph-hero' }, h('img', { src: ICON('house'), alt: '' }), h('div', {}, h('b', { text: '14 Tanner Road' }), h('span', { text: 'You can change your house when you’re in it.' }))),
        ...(opt ? [this.ride('Go home', 'Free, on foot', opt, 'home')] : []),
      ];
    }
    return [
      h('div', { class: 'ph-hero' }, h('img', { src: ICON('house'), alt: '' }), h('div', {}, h('b', { text: '14 Tanner Road' }), h('span', { text: 'Move, turn, recolour, store or sell your furniture.' }))),
      h('button', { class: 'ph-btn wide', onclick: () => this.leave(() => this.d.editHome()) }, 'Edit home'),
    ];
  }
}
