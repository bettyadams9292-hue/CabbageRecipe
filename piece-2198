import { rarityTier, SHOP_TIER_NAMES, tierLockFor } from '../items/shopTiers';
import type { Progress } from '../progress/Progress';
import {
  FINISHES,
  JEWEL_CATS,
  JEWEL_CAT_LABELS,
  JEWEL_CAT_ONE,
  JEWEL_LIST,
  JEWELS,
  STONES,
  jewelPrice,
  type FinishId,
  type JewelCat,
  type JewelDef,
} from '../items/jewellery';
import { buyJewel, jewellerOffer, jewelleryOwned, ownedCount, sellJewel } from '../items/jewelleryBox';
import type { ItemStack } from '../items/Inventory';
import { JEWEL_SLOT, jewelOfItem } from '../items/jewellery';
import { ITEMS } from '../items/items';
import { RARITY_COLOURS, RARITY_LABELS } from '../items/items';
import { jewelBonus } from '../items/gearBonus';
import { menuButton } from './controls';
import { h } from './dom';
import { icon } from './icons';
import { panelScreen } from './hub';
import type { Screen } from './UIManager';

/**
 * H. Sterling, the jewellers: browse each case, turn a piece over in the
 * preview, pick the metal, buy it, wear it, and sell his pieces back. What you
 * own is carried like anything else (items/jewelleryBox.ts): in your pockets
 * and bag, or the safe at home, and worn from there (Pockets & bag).
 */

const money = (n: number) => `£${n.toLocaleString('en-GB')}`;

/** The turntable, loaded with the first screen that shows it (it brings three.js; the rest of the UI doesn't need it). */
let preview: typeof import('./jewelPreview') | null = null;
function jewelSlot(look: { id: string; finish: FinishId }): HTMLElement {
  if (preview) return preview.jewelCanvas(look);
  const slot = h('div', { class: 'prop-preview jw-preview jw-loading' });
  void import('./jewelPreview').then((m) => {
    preview = m;
    if (slot.isConnected) slot.replaceWith(m.jewelCanvas(look));
  });
  return slot;
}

function chip(text: string, colour: string): HTMLElement {
  const c = h('span', { class: 'jw-chip', text });
  c.style.setProperty('--chip', colour);
  return c;
}

function finishPicker(d: JewelDef, current: FinishId, pick: (f: FinishId) => void): HTMLElement {
  return h('div', { class: 'jw-finishes', role: 'radiogroup', 'aria-label': 'Metal' }, ...d.finishes.map((f) => {
    const fin = FINISHES[f];
    const b = h('button', { class: `jw-finish${f === current ? ' on' : ''}`, 'data-nav': true, role: 'radio', 'aria-checked': String(f === current), onclick: () => pick(f) },
      h('i', {}),
      h('span', { text: fin.name }),
      h('em', { text: money(jewelPrice(d, f)) }));
    (b.firstChild as HTMLElement).style.background = fin.metal2 ? `linear-gradient(135deg, ${fin.metal} 50%, ${fin.metal2} 50%)` : fin.metal;
    return b;
  }));
}

/** What you've got on, one line per kind, at the top of the shop. */
function wornStrip(progress: Progress, off: (c: JewelCat) => void): HTMLElement {
  const s = progress.save;
  return h('div', { class: 'jw-worn' }, ...JEWEL_CATS.map((c) => {
    const st = s.worn[JEWEL_SLOT[c]];
    const look = st ? jewelOfItem(st.id) : undefined;
    const on = st && look && JEWELS[look.id].cat === c ? st : undefined;
    return h('div', { class: `jw-slot${on ? ' on' : ''}` },
      h('small', { text: JEWEL_CAT_ONE[c] }),
      h('b', { text: on ? ITEMS[on.id].name : 'Nothing on' }),
      on ? h('button', { class: 'jw-off', 'data-nav': true, 'aria-label': `Take off the ${ITEMS[on.id].name}`, title: 'Take it off', onclick: () => off(c) }, icon('close')) : null);
  }));
}

// ---- the shop -------------------------------------------------------------------------------------

export function jewellerScreen(progress: Progress, close: () => void, saved: () => void, changed: () => void, startTab: string = 'ring', priceMult = 1): Screen {
  let tab: JewelCat | 'sell' = (JEWEL_CATS as string[]).includes(startTab) ? (startTab as JewelCat) : startTab === 'sell' ? 'sell' : 'ring';
  let sel = JEWEL_LIST.find((d) => d.cat === (tab === 'sell' ? 'ring' : tab))!.id;
  let finish: FinishId = JEWELS[sel].finishes[0];
  let sellSel: string | null = null;
  let confirmSell: string | null = null;
  return panelScreen('H. Sterling', progress, (msg, rebuild) => {
    const s = progress.save;
    const off = (c: JewelCat) => {
      const r = progress.unwear(JEWEL_SLOT[c]);
      if (r.ok) {
        changed();
        msg('Taken off. It’s in your pockets.');
      } else msg(r.reason, true);
    };
    const mine = jewelleryOwned(s);
    const forSale = mine.filter((x) => x.where === 'carried');
    const tabs = h('div', { class: 'prop-tabs' },
      ...JEWEL_CATS.map((c) => h('button', { class: `prop-tab${tab === c ? ' on' : ''}`, 'data-nav': true, text: JEWEL_CAT_LABELS[c], onclick: () => {
        tab = c;
        sel = JEWEL_LIST.find((d) => d.cat === c)!.id;
        finish = JEWELS[sel].finishes[0];
        rebuild();
      } })),
      h('button', { class: `prop-tab${tab === 'sell' ? ' on' : ''}`, 'data-nav': true, onclick: () => ((tab = 'sell'), rebuild()) },
        `Sell to Marcus${forSale.length ? ` (${forSale.length})` : ''}`));
    const rows: HTMLElement[] = [
      h('p', { class: 'hint jw-intro', text: 'What you buy goes in your pockets or bag (or round to the safe at home if you’ve no room), and you wear it from there. One of each on at a time: a ring, a watch, a chain, a bracelet, earrings and a grill.' }),
      wornStrip(progress, off),
      tabs,
    ];
    if (tab === 'sell') {
      rows.push(...sellBody(forSale.map((x) => x.st), mine.length - forSale.length, sellSel, (u) => ((sellSel = u), (confirmSell = null), rebuild()), (st) => {
        if (confirmSell !== st.uid) {
          confirmSell = st.uid;
          rebuild();
          return;
        }
        const r = sellJewel(progress, st.uid);
        confirmSell = null;
        if (r.ok) {
          saved();
          msg(`Sold back for ${money(r.amount)}. It’s in your pocket.`);
        } else msg(r.reason, true);
      }, confirmSell));
      return rows;
    }
    const d = JEWELS[sel];
    const price = Math.round(jewelPrice(d, finish) * priceMult);
    const list = h('div', { class: 'prop-list jw-list' }, ...JEWEL_LIST.filter((x) => x.cat === tab).map((x) => {
      const owned = mine.filter((m) => jewelOfItem(m.st.id)?.id === x.id);
      const wearing = owned.some((m) => m.where === 'worn');
      const item = h('button', { class: `prop-item${x.id === sel ? ' on' : ''}`, 'data-nav': true, onclick: () => ((sel = x.id), (finish = x.finishes[0]), rebuild()) },
        h('b', {}, x.name, wearing ? h('span', { class: 'jw-tag on', text: 'Wearing' }) : owned.length ? h('span', { class: 'jw-tag', text: `Owned${owned.length > 1 ? ` ×${owned.length}` : ''}` }) : tierLockFor(progress, rarityTier(x.rarity)) ? h('span', { class: 'jw-tag', text: 'SOON' }) : null),
        h('span', { text: `from ${money(Math.round(Math.min(...x.finishes.map((f) => jewelPrice(x, f))) * priceMult))} · ${RARITY_LABELS[x.rarity]}` }));
      item.style.setProperty('--rarity', RARITY_COLOURS[x.rarity]);
      return item;
    }));
    const ownedHere = ownedCount(s, d.id, finish);
    const have = progress.spendable();
    const lock = tierLockFor(progress, rarityTier(d.rarity));
    const buy = (wear: boolean) => {
      const r = buyJewel(progress, d.id, finish, priceMult);
      if (!r.ok) return msg(r.reason, true);
      if (wear && r.uid) {
        const w = progress.wear(r.uid, r.where === 'storage');
        changed();
        msg(w.ok ? `Bought and wearing the ${d.name}` : `Bought. ${w.reason}`, !w.ok);
      } else {
        saved();
        msg(r.where === 'storage' ? `Bought the ${d.name}. Your pockets were full, so it’s gone round to the safe at home.` : `Bought the ${d.name}. It’s in your pockets.`);
      }
    };
    const detail = h('div', { class: 'prop-detail jw-detail' },
      jewelSlot({ id: d.id, finish }),
      h('p', { class: 'jw-drag', text: 'Drag to turn it' }),
      h('h3', { text: d.name }),
      h('div', { class: 'jw-chips' }, chip(RARITY_LABELS[d.rarity], RARITY_COLOURS[d.rarity]), chip(FINISHES[finish].quality, FINISHES[finish].metal), d.stone ? chip(STONES[d.stone].name, STONES[d.stone].colour) : null),
      h('p', { class: 'hint', text: `${d.spec}. ${d.blurb}` }),
      bonusLine(d, finish),
      finishPicker(d, finish, (f) => ((finish = f), rebuild())),
      h('div', { class: 'jw-price' }, h('b', { text: money(price) }), ownedHere ? h('span', { class: 'jw-tag', text: `You own ${ownedHere} in ${FINISHES[finish].name.toLowerCase()}` }) : null, priceMult > 1 ? h('span', { class: 'jw-tag bad', text: 'Marcus remembers you: prices are up' }) : null),
      lock
        ? h('div', { class: 'row-actions' }, menuButton('SOON', () => msg(lock, true), `${SHOP_TIER_NAMES[rarityTier(d.rarity)]}: ${lock}`))
        : h('div', { class: 'row-actions' },
          menuButton(`Buy and wear`, () => buy(true), have < price ? `You’re ${money(price - have)} short` : `${money(price)}, on straight away`, 'primary'),
          menuButton(`Buy`, () => buy(false), 'Into your pockets')),
    );
    rows.push(h('div', { class: 'prop-shop' }, list, detail));
    return rows;
  }, close);
}

/** Your pieces on you that Marcus could buy back: the one picked on the turntable, with his offer. */
function sellBody(carried: ItemStack[], elsewhere: number, selUid: string | null, select: (uid: string) => void, sell: (st: ItemStack) => void, confirmSell: string | null): HTMLElement[] {
  const away = elsewhere ? h('p', { class: 'hint', text: `${elsewhere} more you’re wearing or keeping in the safe at home: take ${elsewhere > 1 ? 'them' : 'it'} off, or bring ${elsewhere > 1 ? 'them' : 'it'} with you, to sell.` }) : null;
  if (!carried.length)
    return [h('div', { class: 'inv-empty', text: 'No jewellery in your pockets to sell. Pieces you’re wearing have to come off first.' }), ...(away ? [away] : [])];
  const sel = carried.find((x) => x.uid === selUid) ?? carried[0];
  const look = jewelOfItem(sel.id)!;
  const d = JEWELS[look.id];
  const offer = jewellerOffer(sel);
  const cards = h('div', { class: 'jw-cards' }, ...carried.map((st) => {
    const l = jewelOfItem(st.id)!;
    const b = h('button', { class: `jw-card${st.uid === sel.uid ? ' on' : ''}`, 'data-nav': true, 'data-grid': true, onclick: () => select(st.uid) },
      h('i', { class: 'jw-dot' }),
      h('b', { text: ITEMS[st.id].name }),
      h('span', { text: `${FINISHES[l.finish].name}${st.stolen ? ' · stolen' : ''}${st.qty > 1 ? ` · ×${st.qty}` : ''}` }));
    (b.querySelector('.jw-dot') as HTMLElement).style.background = FINISHES[l.finish].metal;
    b.style.setProperty('--rarity', RARITY_COLOURS[d.rarity]);
    return b;
  }));
  const why = sel.stolen ? 'It’s hot: only the pawn shop will buy it' : !offer ? 'Not one of his: the pawn shop will take it' : `Marcus pays ${money(offer)}`;
  return [
    h('div', { class: 'prop-shop jw-box' },
      h('div', { class: 'jw-groups' }, cards, away),
      h('div', { class: 'prop-detail jw-detail' },
        jewelSlot(look),
        h('h3', { text: ITEMS[sel.id].name }),
        h('div', { class: 'jw-chips' }, chip(RARITY_LABELS[d.rarity], RARITY_COLOURS[d.rarity]), chip(FINISHES[look.finish].quality, FINISHES[look.finish].metal), d.stone ? chip(STONES[d.stone].name, STONES[d.stone].colour) : null, sel.stolen ? chip('Stolen', '#d81e1e') : null),
        h('p', { class: 'hint', text: `${d.spec}.` }),
        bonusLine(d, look.finish, sel.id),
        h('div', { class: 'row-actions' },
          menuButton(confirmSell === sel.uid && offer ? `Sell for ${money(offer)}: sure?` : 'Sell it back', () => sell(sel), why, confirmSell === sel.uid && offer ? 'danger' : 'quiet')),
      ),
    ),
  ];
}

/** What a piece does for you: its XP bonus and its buff, and anything of its own (Nan's lucky chain). */
function bonusLine(d: (typeof JEWELS)[string], finish: FinishId, itemId?: string): HTMLElement {
  const b = jewelBonus(d, finish);
  const own = (itemId ? ITEMS[itemId]?.stats ?? [] : []).map((m) => m.text).filter((t): t is string => !!t);
  return h('p', { class: 'jw-bonus' }, h('b', { text: b.xpText }), h('span', { text: ` · ${b.name}: ${[...b.stats.map((x) => x.text), ...own].join(', ')}` }));
}
