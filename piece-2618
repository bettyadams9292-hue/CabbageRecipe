import { walletLine } from '../money/banking';
import { DEFAULT_TIN, TIN_STYLES } from '../render/props/biscuitTin';
import { BOSSES } from '../ai/bosses';
import { WEAPONS } from '../combat/Weapons';
import { STYLES } from '../data/styles';
import {
  MOVE_UNLOCKS,
  MOVE_UNLOCK_IDS,
  STYLE_LESSONS,
  UPGRADES,
  UPGRADE_IDS,
  xpForNextLevel,
} from '../progress/catalogue';
import type { AreaId, Progress, PurchaseResult } from '../progress/Progress';
import type { ItemStack } from '../items/Inventory';
import { ITEMS } from '../items/items';
import type { StyleId } from '../styles/StyleData';
import { LEVELS, DISTRICT_ORDER } from '../world/levels';
import { cycleRow, menuButton } from './controls';
import { h } from './dom';
import { firstTitle, titleArt, slugify } from './titles';
import { icon } from './icons';
import { shiftRows } from './shiftsUI';
import { COMPANIONS } from '../companions/companions';
import type { Screen } from './UIManager';

/**
 * The home hub's rooms and the story-mode menus. Every button here changes
 * the save through Progress; `changed` saves it and refreshes the player.
 */

export const MEAL_COST = 15;
/**
 * Duber run on the meter, like a real black cab or private hire: a flag fall when you get in, then so much a
 * mile, never under the minimum. A hop to the pub is a fiver; the far side of town about £20.
 */
export const CAB_FLAG = 3.6;
export const CAB_PER_MILE = 2.4;
export const CAB_MIN = 5;
/** Total secrets hidden around the neighbourhood. */
export const SECRET_COUNT = Object.values(LEVELS).reduce((n, l) => n + l.pickups.filter((p) => p.kind === 'secret').length, 0);

/** A shop's heading in its painted title where there is one ("PureGraft Fitness" uses PureGraft's), else the words. */
/** A shop's heading: its name, set in the screen's own type (the venue theme, ui/venueTheme.ts). */
function headingArt(title: string): HTMLElement | string {
  return title;
}

export function panelScreen(title: string, progress: Progress, body: (msg: (text: string, bad?: boolean) => void, rebuild: () => void) => HTMLElement[], close: () => void): Screen {
  const el = h('div', { class: 'screen panel-screen hub-screen' });
  let message = '';
  let bad = false;
  const build = () => {
    const wallet = walletLine(progress);
    const msgEl = h('div', { class: `hub-msg${bad ? ' bad' : ''}`, text: message });
    const set = (text: string, b = false) => {
      message = text;
      bad = b;
      build();
    };
    el.replaceChildren(
      h('div', { class: 'hub-head' }, h('h2', {}, headingArt(title)), h('span', { class: 'wallet', text: wallet }), h('button', { class: 'icon-btn', 'aria-label': 'Close', title: 'Close (Esc)', onclick: () => close() }, icon('close'))),
      h('div', { class: 'panel' }, ...body(set, build), msgEl),
      h('div', { class: 'panel-actions' }, menuButton('Back', close)),
    );
  };
  build();
  return { el, onBack: close, onShow: build };
}

export function shopRow(name: string, text: string, button: string, onClick: (() => void) | null, owned = false): HTMLElement {
  const b = menuButton(button, () => onClick?.());
  if (!onClick) b.setAttribute('disabled', '');
  return h('div', { class: `shop-row${owned ? ' owned' : ''}` }, h('div', { class: 'what' }, h('b', { text: name }), h('span', { text })), b);
}

export const result = (r: PurchaseResult, ok: string, msg: (t: string, bad?: boolean) => void, changed: () => void) => {
  if (r.ok) {
    changed();
    msg(ok);
  } else msg(r.reason, true);
};

// ---- gym ------------------------------------------------------------------------------

export function gymScreen(progress: Progress, close: () => void, changed: () => void): Screen {
  return panelScreen('Gym', progress, (msg) => {
    const s = progress.save;
    const rows: HTMLElement[] = [h('p', { class: 'hint', text: `Training points: ${s.trainingPoints} (one per level). Upgrades also cost money.` }), h('h3', { text: 'Training' })];
    for (const id of UPGRADE_IDS) {
      const def = UPGRADES[id];
      const rank = s.upgrades[id];
      const maxed = rank >= def.maxRank;
      rows.push(
        shopRow(`${def.name}  ${'▮'.repeat(rank)}${'▯'.repeat(def.maxRank - rank)}`, def.per, maxed ? 'Maxed' : `£${def.cost(rank)} + 1 pt`, maxed ? null : () => result(progress.buyUpgrade(id), `${def.name} up to rank ${rank + 1}`, msg, changed), maxed),
      );
    }
    rows.push(h('h3', { text: 'Moves' }));
    for (const id of MOVE_UNLOCK_IDS) {
      const def = MOVE_UNLOCKS[id];
      const have = s.moves.includes(id);
      const locked = !!def.requires && !progress.has(def.requires);
      rows.push(shopRow(def.name, locked ? `${def.text} (${def.requiresText})` : def.text, have ? 'Learned' : locked ? 'Locked' : `£${def.cost}`, have || locked ? null : () => result(progress.buyMove(id), `Learned ${def.name.toLowerCase()}`, msg, changed), have));
    }
    rows.push(h('h3', { text: 'Styles' }));
    for (const l of STYLE_LESSONS) {
      const have = s.styles.learned.includes(l.style);
      const locked = !!l.requires && !progress.has(l.requires);
      const name = STYLES[l.style].name;
      rows.push(shopRow(name, locked ? `${l.teacher} (${l.requiresText})` : `Taught by ${l.teacher}`, have ? 'Learned' : locked ? 'Locked' : `£${l.cost}`, have || locked ? null : () => result(progress.learnStyle(l.style), `Learned ${name}`, msg, changed), have));
    }
    const learned = s.styles.learned;
    rows.push(
      h('h3', { text: 'Your styles' }),
      cycleRow<StyleId>('Main style', learned.map((id) => ({ value: id, label: STYLES[id].name })), s.styles.primary, (v) => {
        progress.setStyles(v, s.styles.secondary === v ? null : s.styles.secondary);
        changed();
      }),
      cycleRow<StyleId | null>('Swap style (Tab)', [{ value: null, label: 'None' }, ...learned.map((id) => ({ value: id as StyleId | null, label: STYLES[id].name }))], s.styles.secondary, (v) => {
        progress.setStyles(s.styles.primary, v);
        changed();
      }),
    );
    return rows;
  }, close);
}

// ---- kitchen --------------------------------------------------------------------------

export function kitchenScreen(progress: Progress, close: () => void, heal: () => number, changed: () => void): Screen {
  return panelScreen('Kitchen', progress, (msg) => {
    const s = progress.save;
    return [
      shopRow('Brew and a sit down', 'Back to full health and stamina. Free.', 'Recover', () => {
        const n = heal();
        msg(n > 0 ? `Recovered ${n} health` : 'Already feeling fine');
      }),
      shopRow('Full English', `+25 max health for your next trip out (lost if you get battered).`, s.mealBuff ? 'Eaten' : `£${MEAL_COST}`, s.mealBuff ? null : () => result(progress.buyMeal(MEAL_COST), 'Proper fry-up. +25 max health until you’re next home.', msg, changed), s.mealBuff),
    ];
  }, close);
}

// ---- workbench: repair weapons ----------------------------------------------------------------

/** Cost to bring a weapon back to full: a share of its value per missing hit, at least a quid. */
export function repairCost(st: ItemStack): number {
  const d = ITEMS[st.id];
  const w = d?.weapon ? WEAPONS[d.weapon] : null;
  if (!w || st.hits === undefined || st.hits >= w.durability) return 0;
  const missing = (w.durability - st.hits) / w.durability;
  return Math.max(1, Math.round((w.value + 6) * 0.5 * missing));
}

export function repairScreen(progress: Progress, close: () => void, changed: () => void): Screen {
  return panelScreen('Workbench', progress, (msg) => {
    const s = progress.save;
    const weapons: { st: ItemStack; where: string }[] = [];
    if (s.held) weapons.push({ st: s.held, where: 'in your hands' });
    for (const st of s.inventory) if (ITEMS[st.id].weapon) weapons.push({ st, where: 'in your pockets' });
    for (const st of s.storage) if (ITEMS[st.id].weapon) weapons.push({ st, where: 'in the stash' });
    const rows: HTMLElement[] = [h('p', { class: 'hint', text: 'Tape, glue and the odd bolt. Bring a battered weapon back to full strength. Things that smash (bottles, tellies) can\u2019t be fixed.' })];
    if (!weapons.length) rows.push(h('p', { text: 'No weapons to work on. Pick some up out there; spares can live in the stash.' }));
    for (const { st, where } of weapons) {
      const d = ITEMS[st.id];
      const w = WEAPONS[d.weapon!];
      const cost = repairCost(st);
      const fixable = !w.breaks || w.durability > 2;
      rows.push(
        shopRow(`${d.name}  ${st.hits ?? w.durability}/${w.durability}`, where, cost === 0 ? 'Good as new' : !fixable ? 'Can\u2019t fix' : `Fix \u00a3${cost}`, cost === 0 || !fixable ? null : () => {
          if (!progress.pay(cost)) return msg(`Need \u00a3${cost}`, true);
          st.hits = w.durability;
          changed();
          msg(`${d.name} fixed up`);
        }),
      );
    }
    return rows;
  }, close);
}

// ---- Weatherspoons bar -----------------------------------------------------------------------------

export const BAR_MENU: { id: string; price: number }[] = [
  { id: 'can_of_pop', price: 2 },
  { id: 'water', price: 1 },
  { id: 'flask_tea', price: 3 },
  { id: 'sausage_roll', price: 3 },
  { id: 'pasty', price: 4 },
  { id: 'fry_up', price: 12 },
  { id: 'plasters', price: 3 },
  { id: 'first_aid', price: 12 },
];

export function barScreen(progress: Progress, close: () => void, changed: () => void, rob?: () => void): Screen {
  let confirmRob = false;
  return panelScreen('Weatherspoons', progress, (msg, rebuild) => {
    const rows: HTMLElement[] = [h('p', { class: 'hint', text: '"What can I get you? Kitchen\u2019s open till ten. And there\u2019s a first aid kit behind the bar, if you\u2019re after a fight."' })];
    // Ray remembers a robbery: prices go up by the same margin as at JD Streets.
    const mult = progress.priceMult('pub');
    if (mult > 1) rows.push(h('p', { class: 'warn-line', text: 'Ray hasn\u2019t forgotten. Everything costs you more now.' }));
    for (const m of BAR_MENU) {
      const d = ITEMS[m.id];
      const price = Math.round(m.price * mult);
      rows.push(
        shopRow(d.name, d.use?.text ?? d.text, `\u00a3${price}`, () => {
          if (progress.spaceFor(m.id) < 1) return msg('Your pockets are full', true);
          if (!progress.pay(price)) return msg(`You need \u00a3${price}`, true);
          progress.giveItem(m.id);
          changed();
          msg(`${d.name}. In your pocket.`);
        }),
      );
    }
    rows.push(...shiftRows(progress, 'bar', msg, changed));
    if (rob) {
      rows.push(
        confirmRob
          ? shopRow('Do it: rob the pub', 'Grab the takings. Alarm, police and heat follow.', 'Rob', () => rob())
          : shopRow('Rob the pub\u2026', 'Think about it first', 'Rob?', () => { confirmRob = true; rebuild(); }),
      );
    }
    return rows;
  }, close);
}

// ---- living room: sofa, phone, tin -----------------------------------------------------

export function sofaScreen(progress: Progress, close: () => void, save: () => boolean): Screen {
  return panelScreen('Living room', progress, (msg) => {
    const s = progress.save;
    const rows: HTMLElement[] = [h('h3', { text: 'The story so far' })];
    let nextShown = false;
    for (const d of DISTRICT_ORDER) {
      const done = progress.has(d.flag);
      const boss = Object.values(BOSSES).find((b) => b.flag === d.flag)!;
      const next = !done && !nextShown;
      if (next) nextShown = true;
      rows.push(h('div', { class: 'shop-row' + (done ? ' owned' : '') }, h('div', { class: 'what' }, h('b', { text: `${boss.name}, ${boss.title}` }), h('span', { text: done ? `Beaten. ${LEVELS[d.area].district} is yours.` : next ? `Next: ${d.label}.` : 'Not yet.' })), h('span', { text: '' })));
    }
    if (progress.has('boss_dunc')) rows.push(h('p', { class: 'hint', text: 'Big Dunc is done. The neighbourhood is yours. Keep exploring for anything you missed.' }));
    rows.push(
      h('h3', { text: 'Record' }),
      h('p', { text: `Level ${s.level} · XP ${s.xp}/${xpForNextLevel(s.level)} · ${s.stats.kos} knocked out · ${s.stats.bosses} bosses · ${s.stats.secrets}/${SECRET_COUNT} secrets · battered ${s.stats.deaths} times` }),
      shopRow('Save the game', s.savedAt ? `Last saved ${new Date(s.savedAt).toLocaleString()}` : 'Not saved yet', 'Save', () => msg(save() ? 'Saved' : 'Couldn’t save: your browser blocked storage', !save)),
    );
    return rows;
  }, close);
}

/** Areas you can get a cab to, and what opens each one. */
export const TAXI_STOPS: { area: AreaId; entry: string; requires?: string; requiresText?: string }[] = [
  { area: 'high_street', entry: 'left' },
  { area: 'alleys', entry: 'left', requires: 'boss_gaffer', requiresText: 'Beat the Gaffer first' },
  { area: 'industrial', entry: 'left', requires: 'boss_gaffer', requiresText: 'Beat the Gaffer first' },
  { area: 'subway', entry: 'left', requires: 'boss_sully', requiresText: 'Beat Sully first' },
  { area: 'city', entry: 'left', requires: 'boss_sully', requiresText: 'Beat Sully first' },
  { area: 'territory', entry: 'left', requires: 'boss_ratcatcher', requiresText: 'Beat the Ratcatcher first' },
  { area: 'residential', entry: 'right' },
  { area: 'leisure', entry: 'right', requires: 'boss_estate_king', requiresText: 'Beat the Estate King first' },
  { area: 'market', entry: 'left', requires: 'boss_gaffer', requiresText: 'Beat the Gaffer first' },
  { area: 'docks', entry: 'left', requires: 'boss_sully', requiresText: 'Beat Sully first' },
  { area: 'precinct', entry: 'left', requires: 'boss_sully', requiresText: 'Beat Sully first' },
  { area: 'mall', entry: 'left', requires: 'boss_precinct', requiresText: 'Beat Dean Pryce first' },
];

/** Straight to the shop door (only once its street is open: worldMap `unlocked`). */
export const SHOP_STOPS: { area: AreaId; entry: string; where: string; shop?: string }[] = [
  { area: 'pawn_shop', entry: 'door', where: 'Sell valuables. Market Square, City Centre', shop: 'pawn' },
  { area: 'police_station', entry: 'door', where: 'Your record, settle fines. Market Square, City Centre' },
  { area: 'fight_club', entry: 'door', where: 'The fight club under Hard Knocks. Canal Side Works' },
  { area: 'clothes_shop', entry: 'door', where: 'Clothes and bags. High Street', shop: 'threads' },
  { area: 'barber_shop', entry: 'door', where: 'Peaky Barbers: haircuts, beards and colour. High Street' },
  { area: 'tattoo_studio', entry: 'door', where: 'Ink & Iron: tattoos and laser removal. Hollins Estate' },
  { area: 'pub', entry: 'door', where: 'Food, drink, pool. High Street', shop: 'pub' },
  { area: 'furniture_shop', entry: 'door', where: 'Furniture, floors and walls. High Street' },
  { area: 'car_dealer', entry: 'door', where: 'Cars. Brackley Trading Estate' },
  { area: 'bike_shop', entry: 'door', where: 'Off-road bikes. Brackley Trading Estate' },
  { area: 'gym_store', entry: 'door', where: 'Home gym equipment. Leisure Park' },
  { area: 'boxing_gym', entry: 'door', where: 'Boxing and kickboxing. Tanner Road Estate' },
  { area: 'karate_dojo', entry: 'door', where: 'Karate and Muay Thai. Leisure Park' },
  { area: 'wrestling_club', entry: 'door', where: 'Wrestling and BJJ. Kingsway Precinct' },
  { area: 'grow_shop', entry: 'door', where: 'Basement equipment. Brackley Trading Estate' },
  { area: 'casino', entry: 'door', where: 'Slots, roulette, blackjack, prize motors. Market Square' },
  { area: 'jeweller', entry: 'door', where: 'Rings, watches, chains and grills. Riverside Centre', shop: 'jeweller' },
  { area: 'estate_agent', entry: 'door', where: 'Buy, sell and let property. Wrongmove, Market Square' },
  { area: 'ashcombe', entry: 'gate', where: 'Mansions and penthouses for sale. Off Leisure Park' },
];

export function contactsScreen(progress: Progress, close: () => void, openMap: () => void, crew?: () => void): Screen {
  return panelScreen('Phone', progress, () => {
    const s = progress.save;
    const next = DISTRICT_ORDER.find((d) => !d.optional && !progress.has(d.flag));
    return [
      h('div', { class: 'phone-msg' }, h('b', { text: 'Mo' }), h('p', { text: next ? `“${hintFor(next.flag)}”` : '“You did it. Nobody runs these streets now. Mad.”' })),
      shopRow('Duber', `On the meter: £${CAB_FLAG.toFixed(2)} and £${CAB_PER_MILE.toFixed(2)} a mile, cash or card. Pick where on the map.`, 'Open map', openMap),
      ...(crew ? [shopRow('Your crew', s.companions.following.length ? `Following you: ${s.companions.following.map((id) => COMPANIONS[id]?.nickname ?? id).join(', ')}` : `${s.companions.recruited.length} hired. Nobody with you.`, 'Manage (H)', crew)] : []),
    ];
  }, close);
}

/** What Mo says about the next job (the phone's Messages and Jobs apps). */
export function moHint(progress: Progress): string {
  const next = DISTRICT_ORDER.find((d) => !d.optional && !progress.has(d.flag));
  return next ? hintFor(next.flag) : 'You did it. Nobody runs these streets now. Mad.';
}

function hintFor(flag: string): string {
  switch (flag) {
    case 'boss_gaffer':
      return 'Gaz Mullins thinks he owns the High Street. He drinks at the Dodgy Arms, far end. Sort him out and the alleys open up.';
    case 'boss_sully':
      return 'Sully Kane used to be a proper boxer. Runs a gym at the end of the Canal Side yard. Watch his hands.';
    case 'boss_ratcatcher':
      return 'The Ratcatcher drinks at the Rat & Crown in town. He’ll try to tie you up. Don’t let him get you on the floor.';
    case 'boss_docks':
      return 'Down the towpath from Sully\u2019s yard there\u2019s the old canal docks. Big Lenny Shaw runs them. Huge bloke, grabs and throws.';
    case 'boss_precinct':
      return 'Kingsway Precinct, through the walkway off Market Square. Dean Pryce takes money off every shop. He\u2019s got the VIP passes for the Neon Mile too.';
    case 'boss_nightclub':
      return 'With Pryce\u2019s VIP pass you can get onto the Neon Mile. Simone Achebe owns After Hours. Fast feet, watch the kicks.';
    case 'boss_stadium':
      return 'Kirkgate Ground, past the leisure park. You need the service key: Maureen at the Old Market keeps one. The firm\u2019s top boy is Carl Briggs.';
    case 'boss_dunc':
      return 'Big Dunc. The Pit, past the city. Everything leads back to him.';
    default:
      return 'Victor Hale. Hale House, past the Pit. This is where it ends.';
  }
}

/** Put in and take out rows for the tin: all of it, or a few round amounts. */
function tinMoves(progress: Progress, msg: (t: string, bad?: boolean) => void, changed: () => void): HTMLElement[] {
  const c = progress.save.cash;
  const amounts = (have: number) => [...new Set([10, 50, 100, 500].filter((n) => n < have).concat(have > 0 ? [have] : []))];
  const rows: HTMLElement[] = [];
  rows.push(shopRow('Put in', c.pocket > 0 ? `£${c.pocket} on you` : 'Nothing on you', c.pocket > 0 ? `All £${c.pocket}` : 'Nothing', c.pocket > 0 ? () => {
    const n = progress.toTin(c.pocket);
    changed();
    msg(`Put £${n} in the tin. £${c.tin} in it now.`);
  } : null));
  for (const n of amounts(c.pocket).filter((n) => n !== c.pocket)) rows.push(shopRow(`Put in £${n}`, '', `£${n}`, () => { progress.toTin(n); changed(); msg(`Put £${n} in the tin.`); }));
  rows.push(shopRow('Take out', c.tin > 0 ? `£${c.tin} in the tin` : 'The tin’s empty', c.tin > 0 ? `All £${c.tin}` : 'Nothing', c.tin > 0 ? () => {
    const n = progress.fromTin(c.tin);
    changed();
    msg(`Took £${n} out. It’s on you now: mind how you go.`);
  } : null));
  for (const n of amounts(c.tin).filter((n) => n !== c.tin)) rows.push(shopRow(`Take out £${n}`, '', `£${n}`, () => { progress.fromTin(n); changed(); msg(`Took £${n} out.`); }));
  return rows;
}

export function tinScreen(progress: Progress, close: () => void, changed: () => void, restyle?: () => void): Screen {
  return panelScreen('Biscuit tin', progress, (msg, rebuild) => {
    const s = progress.save;
    const now = s.property.tin ?? DEFAULT_TIN;
    return [
      h('p', { text: 'The tin is your stash. Nobody gets at it: not the police, not a mugger, not a beating. It only opens here at home, so money in it stays here till you take it out. Cash on you goes with you.' }),
      h('div', { class: 'tin-balance' }, h('span', { text: 'In the tin' }), h('b', { text: `£${s.cash.tin.toLocaleString('en-GB')}` }), h('span', { text: 'On you' }), h('b', { text: `£${s.cash.pocket.toLocaleString('en-GB')}` })),
      ...tinMoves(progress, msg, changed),
      // Which tin sits on the desk: the three ornate tins, free to swap.
      ...TIN_STYLES.map((t) => shopRow(`${t.name} tin`, t.id === now ? 'On the desk now' : 'Swap your savings into this one', t.id === now ? 'In use' : 'Use this tin', t.id === now ? null : () => {
        s.property.tin = t.id;
        changed();
        restyle?.();
        msg(`Your savings are in the ${t.name.toLowerCase()} tin now.`);
        rebuild();
      })),
    ];
  }, close);
}

// ---- story menus --------------------------------------------------------------------------

/** Where you are and how you're doing, beside the pause menu. */
export interface PauseStatus {
  place: string;
  district: string;
  clock: string;
  cash: number;
  level: number;
  /** Share of the way to the next level, 0–1. */
  xp: number;
  health: number;
  maxHealth: number;
  objective: string;
}

/**
 * The pause menu: the main menu's lettering over the game, quiet until chosen (one item "on" at a time, moved by
 * pointer, keys and pad alike), and beside it a card of where you are: the street and district, the clock, the cash
 * on you, your level and health, and what you're doing. Upright phones put the card on top and the list under it.
 */
export function storyPauseMenu(actions: { resume: () => void; inventory: () => void; map: () => void; character: () => void; home: (() => void) | null; homeWhy: string; save: () => void; settings: () => void; controls: () => void; moves: () => void; tutorials: () => void; quit: () => void }, status?: PauseStatus): Screen {
  const item = (label: string, go: () => void, sub: string, cls = '') =>
    h('button', { class: `menu-btn nav-item ${cls}`, 'data-nav': true, onclick: () => go() },
      h('span', { class: 'nav-label', text: label }),
      h('span', { class: 'nav-sub', text: sub }),
    );
  const list = h(
    'nav',
    { class: 'menu-list nav-list', 'aria-label': 'Pause menu' },
    item('Resume', actions.resume, 'Back to the street', 'primary'),
    item('Moves', actions.moves, 'Every move and combo you know'),
    item('Tutorials', actions.tutorials, 'Every lesson, and replays'),
    item('Save', actions.save, 'Three slots, and backups'),
    item('Settings', actions.settings, 'Sound, picture, difficulty'),
    item('Controls', actions.controls, 'Every button, on every pad'),
    item('Save and quit', actions.quit, 'To the main menu', 'quiet'),
  );
  list.addEventListener('pointerover', (e) => {
    const b = (e.target as HTMLElement).closest<HTMLElement>('.nav-item');
    if (!b || b.classList.contains('focused')) return;
    for (const x of list.querySelectorAll('.nav-item.focused')) x.classList.remove('focused');
    b.classList.add('focused');
    b.focus({ preventScroll: true });
  });
  Array.from(list.children).forEach((c, i) => (c as HTMLElement).style.setProperty('--i', String(i)));
  list.firstElementChild?.classList.add('focused');
  const card = status
    ? h('aside', { class: 'pz-status', 'aria-label': 'Where you are' },
        h('div', { class: 'pz-kicker', text: status.place.toLowerCase().includes(status.district.toLowerCase()) ? 'Where you are' : status.district }),
        h('div', { class: 'pz-place', text: status.place }),
        h('div', { class: 'pz-row' },
          h('span', { class: 'pz-chip', text: status.clock }),
          h('span', { class: 'pz-chip cash', text: `£${status.cash.toLocaleString('en-GB')}` }),
        ),
        h('div', { class: 'pz-stat' },
          h('span', { class: 'pz-k', text: `Level ${status.level}` }),
          h('span', { class: 'pz-bar xp' }, h('i', { style: `width:${Math.round(Math.max(0, Math.min(1, status.xp)) * 100)}%` })),
        ),
        h('div', { class: 'pz-stat' },
          h('span', { class: 'pz-k', text: `Health ${Math.round(status.health)}/${Math.round(status.maxHealth)}` }),
          h('span', { class: 'pz-bar hp' }, h('i', { style: `width:${Math.round((status.health / Math.max(1, status.maxHealth)) * 100)}%` })),
        ),
        status.objective ? h('div', { class: 'pz-obj' }, h('span', { class: 'pz-k', text: 'Now' }), h('p', { text: status.objective })) : null,
      )
    : null;
  const el = h(
    'div',
    { class: 'screen pause-menu hg-pause' },
    h('div', { class: 'hgp-shade', 'aria-hidden': 'true' }),
    h('div', { class: 'hgp-main' }, h('div', { class: 'hgp-title', role: 'heading', 'aria-level': '2', text: 'Paused' }), list),
    card,
  );
  return {
    el,
    onBack: actions.resume,
    onAction: (a) => {
      if (a === 'pause') {
        actions.resume();
        return true;
      }
      if (a === 'map') {
        actions.map();
        return true;
      }
      if (a === 'inventory') {
        actions.inventory();
        return true;
      }
      if (a === 'character') {
        actions.character();
        return true;
      }
      return false;
    },
  };
}

/** `art`: title graphics to show for the heading, the first that exists (e.g. you-win, level-complete). */
export function rewardScreen(title: string, lines: { text: string; big?: boolean }[], buttons: { label: string; sub?: string; go: () => void }[], art: string[] = []): Screen {
  const slug = firstTitle(...art);
  const el = h(
    'div',
    { class: `screen pause-menu${slug ? ' reward-art' : ''}` },
    h('h2', {}, slug ? titleArt(title, slug, 'reward-title') : title),
    h('ul', { class: 'reward-list' }, ...lines.map((l) => h('li', { class: l.big ? 'big' : '', text: l.text }))),
    h('nav', { class: 'menu-list' }, ...buttons.map((b) => menuButton(b.label, b.go, b.sub, '', undefined, undefined, slugify(b.label)))),
  );
  // Back picks the first (main) choice: never strands you on this screen.
  return { el, onBack: buttons[0].go };
}
