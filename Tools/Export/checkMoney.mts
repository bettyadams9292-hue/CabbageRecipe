/**
 * The money stream's parity check: the web game's shops, jeweller, barber, tattooist, banks, casino and pub games put
 * through the same inputs as Scripts/Game/Money/MoneyParity.cs, one line each, to compare as text.
 *   npx tsx <HardGraft>/Tools/Export/checkMoney.mts <street-fight-uk> <out.txt>      (from the web game's folder)
 */
import { writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
const [srcRoot, outFile] = process.argv.slice(2);
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);
const { ITEMS } = await mod('items/items.ts');
const S = await mod('items/shops.ts');
const T = await mod('items/shopTiers.ts');
const J = await mod('items/jewellery.ts');
const B = await mod('items/jewelleryBox.ts');
const Ba = await mod('barber/barber.ts');
const Ta = await mod('tattoo/tattoo.ts');
const L = await mod('character/Appearance.ts');
const { createCharacter, emptyAllocation } = await mod('character/Character.ts');
const { Progress, newSave } = await mod('progress/Progress.ts');
const A = await mod('money/atm.ts');
const K = await mod('money/banking.ts');
const C = await mod('property/casino.ts');
const G = await mod('activities/pubGames.ts');

let seed = 0;
const rng = () => {
  seed = (seed + 0x6d2b79f5) >>> 0;
  let t = seed;
  t = Math.imul(t ^ (t >>> 15), t | 1);
  t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
};
const out: string[] = [];
const P = (...a: unknown[]) => out.push(a.map((x) => (typeof x === 'number' ? String(Math.round(x * 1e9) / 1e9) : x === undefined || x === null ? 'null' : String(x))).join('|'));
const R = (r: any) => (r.ok ? 'ok' : r.reason);
let p: any;
const fresh = (pocket: number, bank: number, id: string | null) => {
  p = new Progress(newSave(createCharacter({ name: 'A', appearance: L.defaultAppearance('male'), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.cash.pocket = pocket; p.save.cash.bank = bank; if (id) p.save.bank = id;
};
const M = () => P('money', p.save.cash.pocket, p.save.cash.bank, p.save.cash.tin);

fresh(0, 0, null);
for (const id of Object.keys(ITEMS).sort()) { const d = ITEMS[id]; P('item', id, S.shopPrice(d, 1), S.shopPrice(d, 1.25), S.pawnOffer(d, {}), S.pawnOffer(d, { stolen: true }), T.itemShopTier(d), T.tierLock(p, d)); }
for (const flag of [null, 'boss_sully', 'boss_dunc']) {
  fresh(300, 5000, 'califax');
  if (flag) p.set(flag);
  for (const id of S.SHOP_STOCK) { const r = S.buyItem(p, id, 1.1); P('buy', id, R(r), r.where); }
  M(); P('slots', p.save.inventory.length, p.save.storage.length, p.inventoryCap);
}
for (const j of J.JEWEL_LIST) for (const f of j.finishes) P('jewel', j.id, f, J.jewelPrice(j, f), J.jewelBuyback(j, f));
fresh(500, 90000, 'lloyds'); p.set('boss_dunc');
for (const j of J.JEWEL_LIST) { const r = B.buyJewel(p, j.id, j.finishes[0], 1); P('jbuy', R(r), r.where); }
for (const st of [...p.save.inventory]) { const r = B.sellJewel(p, st.uid); P('jsell', st.id, R(r), r.amount ?? 0); }
M();
for (const l of p.save.finance.ledger.slice(-5)) P('led', l.kind, l.what, l.amount);
fresh(40, 10000, 'califax'); p.save.clock = 480;
const look = () => p.save.character.appearance;
for (const h of L.HAIR_STYLES) for (const g of [0, 0.35, 0.75]) { const c = { ...Ba.cutOf(look()), hair: h, greying: g, hairColour: L.HAIR_COLOURS[(h.length * 3) % L.HAIR_COLOURS.length] }; const r = Ba.getCut(p, c); P('cut', h, g, R(r), r.total ?? 0, r.minutes ?? 0); }
for (const b of L.FACIAL_HAIR) { const r = Ba.getCut(p, { ...Ba.cutOf(look()), facialHair: b }); P('beard', b, R(r), r.total ?? 0, r.minutes ?? 0); }
for (const s of Ta.SLOT_ORDER) for (const d of L.TATTOO_DESIGNS) {
  const w = Ta.inkOf(look()); w.tattoos[s] = d; w.inkColour = L.INK_COLOURS[(d.length + s.length) % 5];
  const q = Ta.quote(Ta.inkOf(look()), w); const r = Ta.getInk(p, w);
  P('ink', s, d, R(r), r.total ?? 0, r.minutes ?? 0, q.lines.map((l: any) => l.label + l.price).join(';'));
}
M(); P('clock', p.save.clock); const clock = p.save.clock;
for (const mine of [null, 'califax', 'lloyds']) for (const machine of ['califax', 'lloyds']) for (const dist of ['High Street', 'City Centre', 'Home Estate']) for (const n of [0, 5, 10, 200, 500, 510]) {
  fresh(20, 505, mine); const r = A.withdraw(p, n, dist, machine); P('atm', mine, machine, dist, n, R(r), r.fee ?? 0, p.save.cash.pocket, p.save.cash.bank);
}
fresh(75, 0, null);
P(R(K.branchDeposit(p, 10, 'califax')));
P(K.chooseBank(p, 'califax'), K.chooseBank(p, 'califax'));
P(R(K.branchDeposit(p, 50, 'lloyds')), R(K.branchDeposit(p, 50, 'califax')), R(K.branchWithdraw(p, 900, 'califax')), R(K.branchWithdraw(p, 1, 'califax')));
p.credit(12.5); M();
p.save.area = 'home'; p.inHouse = true; P(p.toTin(30), p.fromTin(500)); p.save.area = 'estate'; p.inHouse = false; P(p.toTin(30)); M();
for (const n of ['A', 'Derek', 'Mo O’Neil', 'Zoë']) P(K.accountNumber(n, 'califax'), K.accountNumber(n, 'lloyds'));
for (const l of p.save.finance.ledger) P('led', l.kind, l.what, l.amount);
seed = 42; fresh(200000, 0, null); p.save.clock = clock;
for (let i = 0; i < 400; i++) { const r = C.playSlots(p, C.SLOT_BETS[i % 4], rng); P('slot', r.detail.reels.join(''), r.win); }
const kinds = ['red', 'black', 'odd', 'even', 'low', 'high', 'dozen', 'number'];
for (let i = 0; i < 400; i++) { const k = kinds[i % 8]; const v = k === 'dozen' ? 1 + (i % 3) : i % 37; const r = C.playRoulette(p, { kind: k, dozen: v, number: v }, C.TABLE_BETS[i % 5], rng); P('rou', r.detail.number, r.detail.colour, r.win); }
for (let i = 0; i < 300; i++) {
  const h = C.dealBlackjack(p, C.TABLE_BETS[i % 5], rng).detail;
  if (i % 4 === 0) C.doubleDown(p, h);
  while (!h.done && C.handValue(h.player).total < 12 + (i % 7)) C.hit(p, h);
  C.stand(p, h);
  const t = (c: any[]) => c.map((x) => x.rank + x.suit).join(' ');
  P('bj', t(h.player), t(h.dealer), h.outcome, h.win);
}
for (let i = 0; i < 200; i++) { p.save.trips = i; P('draw', C.playPrizeDraw(p, rng).win, C.prizeName(C.compPrize(i)), C.compOdds(C.compPrize(i))); }
// The garage emptied each time, so a win is always the motor.
for (let i = 0; i < 1500; i++) { p.save.trips = 5; p.save.property.cars = []; p.save.property.bikes = []; const r = C.playCompetition(p, rng); if (r.detail.won) P('comp', i, r.detail.cashInstead ? 'cash' : 'won'); }
const cs = p.save.property.casino; P('night', cs.staked, cs.won, cs.plays, cs.biggestWin, cs.prizes.length); M();
for (const g of G.REGULARS) {
  P(g.name, G.stakeUp(p, g), G.stakeUp(p, g));
  for (let i = 0; i < 40; i++) { const s = G.dartScore(G.regularDart(g, rng)); P('dart', s.score, s.label, G.regularVisit(g, i % 8, rng)); }
  p.save.clock += 1440; P(G.stakeUp(p, g)); G.payOut(p, g);
}
for (let i = -100; i <= 100; i++) P(G.dartScore(i / 100).score, G.potted(i / 100, false), G.potted(i / 100, true));
M();
writeFileSync(outFile, out.join('\n') + '\n');
console.log(out.length, 'lines');
