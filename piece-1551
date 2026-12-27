/**
 * Jewellery you own (Leeko, 13 Dec 2026): every piece is an item, like anything else you carry. It sits in your
 * pockets or your bag, or in the safe at home, and you wear it in its own slot (one ring, one watch, one chain,
 * one bracelet, a pair of earrings, one grill). A piece you're wearing is on you, not in a slot: take it off and
 * it goes back in your pockets, or the safe at home. The jeweller's range is `jewelItemId(design, finish)`
 * (items/items.ts makes them); loot pieces and the high street's plain ones are their own items.
 *
 * Sell the jeweller's own pieces back to him; the pawn shop takes anything, stolen too, for less (items/shops.ts
 * `pawnOffer`). Stolen pieces are still yours to wear, but the police take them if you're booked in.
 *
 * This file was the jewellery box, the one place jewellery lived from 5 Dec. The box is gone: older saves' pieces
 * come out of it (`emptyJewelleryBox`), worn ones still on.
 */
import { rarityTier, tierLockFor } from './shopTiers';
import type { CharacterAppearance } from '../character/Appearance';
import type { GameSave, Progress, PurchaseResult } from '../progress/Progress';
import { record } from '../progress/finance';
import { ITEMS } from './items';
import type { ItemStack } from './Inventory';
import { FINISHES, JEWEL_CATS, JEWEL_CAT_ONE, JEWEL_SLOT, JEWELS, jewelBuyback, jewelItemId, jewelOfItem, jewellersPiece, jewelPrice, type FinishId, type JewelCat, type JewelLook } from './jewellery';

/** A piece in the old jewellery box (saves from 5 to 13 Dec 2026). */
export interface OwnedJewel {
  uid: string;
  id: string;
  finish: FinishId;
  paid: number;
  at: number;
  stolen?: boolean;
  /** The item it came in as (a signet ring from a job, Nan's lucky chain). */
  from?: string;
}

/** The old jewellery box, kept in the save's shape so older saves load; empty once its pieces are out. */
export interface JewellerySave {
  owned: OwnedJewel[];
  worn: Partial<Record<JewelCat, string>>;
  unseen: string[];
  seq: number;
}

/** No more than this many pieces read from an old save's box. */
export const MAX_JEWELS = 200;

export function defaultJewellery(): JewellerySave {
  return { owned: [], worn: {}, unseen: [], seq: 1 };
}

export function sanitiseJewellery(raw: unknown): JewellerySave {
  const out = defaultJewellery();
  if (!raw || typeof raw !== 'object') return out;
  const r = raw as Partial<JewellerySave>;
  const uids = new Set<string>();
  if (Array.isArray(r.owned))
    for (const o of r.owned.slice(0, MAX_JEWELS)) {
      if (!o || typeof o.uid !== 'string' || !o.uid || o.uid.length > 32 || uids.has(o.uid)) continue;
      const d = JEWELS[o.id];
      if (!d || !d.finishes.includes(o.finish)) continue;
      uids.add(o.uid);
      const paid = typeof o.paid === 'number' && Number.isFinite(o.paid) && o.paid >= 0 ? Math.round(o.paid) : jewelPrice(d, o.finish);
      const at = typeof o.at === 'number' && Number.isFinite(o.at) && o.at >= 0 ? o.at : 0;
      const from = typeof o.from === 'string' && ITEMS[o.from] ? o.from : undefined;
      out.owned.push({ uid: o.uid, id: o.id, finish: o.finish, paid, at, ...(o.stolen === true ? { stolen: true } : {}), ...(from ? { from } : {}) });
    }
  if (r.worn && typeof r.worn === 'object')
    for (const c of JEWEL_CATS) {
      const uid = (r.worn as Record<string, unknown>)[c];
      const piece = typeof uid === 'string' ? out.owned.find((o) => o.uid === uid) : undefined;
      if (piece && JEWELS[piece.id].cat === c) out.worn[c] = piece.uid;
    }
  return out;
}

/**
 * Take every piece out of an old save's jewellery box. What was on stays on (in its own slot); the rest goes in
 * your pockets and bag while there's room, then the safe at home (however full: nothing is lost). Stolen stays
 * stolen; a piece that came in as an item (Nan's lucky chain) is that item again. Does nothing once done.
 */
export function emptyJewelleryBox(p: Progress): void {
  const s = p.save;
  const box = s.jewellery;
  if (!box.owned.length) return;
  const worn = new Set(Object.values(box.worn));
  for (const o of box.owned) {
    const id = o.from && ITEMS[o.from] ? o.from : jewelItemId(o.id, o.finish);
    if (!ITEMS[id]) continue;
    const st = p.newStack(id, 1, o.stolen ? { stolen: true } : {});
    const slot = ITEMS[id].wear?.slot ?? JEWEL_SLOT[JEWELS[o.id].cat];
    if (worn.has(o.uid) && !s.worn[slot]) {
      s.worn[slot] = st;
      continue;
    }
    const left = p.pocket(st);
    if (left) intoSafe(p, left);
  }
  s.jewellery = defaultJewellery();
}

/** Into the safe at home whatever its size (nothing you own is ever thrown away). */
function intoSafe(p: Progress, st: ItemStack): void {
  p.save.storage.push(st);
}

/** Which of the jeweller's designs an item is, if it's jewellery at all. */
export function lookOf(st: Pick<ItemStack, 'id'>): JewelLook | undefined {
  return jewelOfItem(st.id);
}

/** Every jewellery item you've got, wherever it is: on you, in your pockets and bag, in the safe. */
export function jewelleryOwned(save: GameSave): { st: ItemStack; where: 'worn' | 'carried' | 'safe' }[] {
  const out: { st: ItemStack; where: 'worn' | 'carried' | 'safe' }[] = [];
  for (const c of JEWEL_CATS) {
    const st = save.worn[JEWEL_SLOT[c]];
    if (st && jewelOfItem(st.id)) out.push({ st, where: 'worn' });
  }
  for (const st of save.inventory) if (jewelOfItem(st.id)) out.push({ st, where: 'carried' });
  for (const st of save.storage) if (jewelOfItem(st.id)) out.push({ st, where: 'safe' });
  return out;
}

/** How many of this design (in this finish) you own, wherever they are. */
export function ownedCount(save: GameSave, id: string, finish?: FinishId): number {
  return jewelleryOwned(save).filter(({ st }) => {
    const l = jewelOfItem(st.id);
    return l && l.id === id && (!finish || l.finish === finish);
  }).reduce((n, x) => n + x.st.qty, 0);
}

const fail = (reason: string): PurchaseResult => ({ ok: false, reason });

/**
 * Buy one: cash on you first, then the card. It goes in your pockets or bag; with no room it's sent round to
 * the safe at home, like anything else bought with full pockets.
 */
export function buyJewel(p: Progress, id: string, finish: FinishId, priceMult = 1): PurchaseResult & { uid?: string; where?: 'pocket' | 'storage' } {
  const d = JEWELS[id];
  if (!d) return fail('They don’t sell that.');
  const lock = tierLockFor(p, rarityTier(d.rarity));
  if (lock) return fail(lock);
  if (!d.finishes.includes(finish)) return fail(`It doesn’t come in ${FINISHES[finish]?.name.toLowerCase() ?? 'that'}.`);
  const price = Math.round(jewelPrice(d, finish) * priceMult);
  if (!p.pay(price)) return fail(`You need £${price.toLocaleString('en-GB')}. Cash on you first, then your card.`);
  const st = p.newStack(jewelItemId(id, finish));
  record(p.save.finance, p.save.playTime, 'jewellery', `Bought ${d.name} (${FINISHES[finish].name.toLowerCase()})`, -price);
  const left = p.pocket(st);
  if (left) {
    intoSafe(p, left);
    return { ok: true, uid: left.uid, where: 'storage' };
  }
  // pocket() may have joined it to a stack you already had: find the one it's in.
  const carried = p.save.inventory.find((x) => x.uid === st.uid) ?? p.save.inventory.find((x) => x.id === st.id && !x.stolen);
  return { ok: true, uid: carried?.uid, where: 'pocket' };
}

/** What H. Sterling pays for one of his own pieces: 45% of today's price (nothing for stolen gear or the high street's). */
export function jewellerOffer(st: Pick<ItemStack, 'id' | 'stolen'>): number {
  const l = jewellersPiece(st.id);
  return l && !st.stolen ? jewelBuyback(JEWELS[l.id], l.finish) : 0;
}

/** Sell one from your pockets back to the jeweller. Not while you're wearing it, and not if it's stolen. */
export function sellJewel(p: Progress, uid: string): { ok: true; amount: number } | { ok: false; reason: string } {
  const s = p.save;
  const st = s.inventory.find((x) => x.uid === uid);
  if (!st) return { ok: false, reason: Object.values(s.worn).some((w) => w?.uid === uid) ? 'Take it off first.' : 'It’s not on you.' };
  if (!jewellersPiece(st.id)) return { ok: false, reason: 'Marcus only buys his own range. The pawn shop will take it.' };
  if (st.stolen) return { ok: false, reason: 'Marcus won’t touch it: it’s hot. The pawn shop will.' };
  const amount = jewellerOffer(st);
  if (st.qty > 1) st.qty--;
  else s.inventory = s.inventory.filter((x) => x.uid !== uid);
  s.cash.pocket += amount;
  record(s.finance, s.playTime, 'jewellery', `Sold ${ITEMS[st.id].name} back to the jeweller`, amount);
  return { ok: true, amount };
}

/** What's on, for drawing: whatever jewellery item is in each kind's slot. */
export function wornLooks(save: GameSave): Partial<Record<JewelCat, JewelLook>> {
  const out: Partial<Record<JewelCat, JewelLook>> = {};
  for (const c of JEWEL_CATS) {
    const st = save.worn[JEWEL_SLOT[c]];
    const look = st ? jewelOfItem(st.id) : undefined;
    if (look && JEWELS[look.id]?.cat === c) out[c] = look;
  }
  return out;
}

/** Fold what you're wearing into how you look. The lighter character models get the nearest plain accessory. */
export function applyJewellery(a: CharacterAppearance, save: GameSave): void {
  const looks = wornLooks(save);
  a.jewellery = looks;
  const flag = (x: CharacterAppearance['accessories'][number]) => {
    if (!a.accessories.includes(x)) a.accessories.push(x);
  };
  if (looks.ring) flag('ring');
  if (looks.watch) flag('watch');
  if (looks.necklace) {
    flag('chain');
    // Yellow and rose metals draw as the gold chain on the classic rigs.
    a.chainColour = ['gold9', 'gold18', 'rose', 'twotone'].includes(looks.necklace.finish) ? 'gold' : 'silver';
  }
}

export { JEWEL_CAT_ONE };
