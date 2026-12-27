/** Businesses you own (business/firms.ts). */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, sanitiseSave } from '../src/progress/Progress';
import { ARREARS_HOURS, buyFirm, buyRefusal, collectTill, FIRM_LIST, FIRMS, fitCctv, ownedFirm, rates, robChance, sellFirm, settleFirms, setStaff, RESALE } from '../src/business/firms';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const fresh = () => {
  const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  p.save.flags.boss_sully = true;
  p.save.bank = 'califax';
  p.save.cash.bank = 100000;
  p.save.cash.pocket = 0;
  p.save.playTime = 1000;
  p.enterDistrict('Hollins');
  return p;
};
const never = () => 0.99;

console.log('Businesses');
test('each pays back in about 13 hours at normal staff, like rent', () => {
  for (const d of FIRM_LIST) {
    const r = rates({ id: d.id, staff: 1 });
    const pay = d.price / (r.takings - r.costs);
    assert(pay > 11 && pay < 15, `${d.name}: ${pay.toFixed(1)} h`);
    const full = rates({ id: d.id, staff: 2 }), skel = rates({ id: d.id, staff: 0 });
    assert(full.takings - full.costs > r.takings - r.costs && skel.takings - skel.costs > 0, `${d.name}: staff steps`);
  }
});
test('buy only after Sully, with a bank, in its district, with the money', () => {
  const p = fresh();
  assert(buyRefusal(p, 'chippy')?.includes('High Street'), 'district');
  p.save.flags.boss_sully = false;
  assert(buyRefusal(p, 'launderette')?.includes('Sully'), 'flag');
  p.save.flags.boss_sully = true;
  p.save.bank = undefined;
  assert(buyRefusal(p, 'launderette')?.includes('bank'), 'bank');
  p.save.bank = 'califax';
  p.save.cash.bank = 100;
  assert(buyRefusal(p, 'launderette')?.includes('£18,000'), 'money');
  p.save.cash.bank = 20000;
  assert(buyFirm(p, 'launderette').ok && p.save.cash.bank === 2000, 'bought');
  assert(buyRefusal(p, 'launderette')?.includes('yours'), 'once');
});
test('the till fills with play, costs leave the bank, and it stops at full', () => {
  const p = fresh();
  buyFirm(p, 'launderette');
  const r = rates(ownedFirm(p, 'launderette')!);
  const bank0 = p.save.cash.bank;
  p.save.playTime += 30 * 60;
  settleFirms(p, never);
  const h = ownedFirm(p, 'launderette')!;
  assert(Math.abs(h.till - r.takings / 2) < 2, `till ${h.till} vs ${r.takings / 2}`);
  assert(Math.abs(bank0 - p.save.cash.bank - r.costs / 2) < 2, 'costs out');
  p.save.playTime += 3 * 3600;
  const news = settleFirms(p, never);
  assert(h.till === r.till, 'capped');
  assert(news.some((n) => n.kind === 'full'), 'told it is full');
  const got = collectTill(p, 'launderette');
  assert(got.ok && p.save.cash.pocket === Math.floor(r.till), 'emptied into pocket');
});
test('emptying the till is in person', () => {
  const p = fresh();
  buyFirm(p, 'launderette');
  p.save.playTime += 600;
  p.enterDistrict('High Street');
  const x = collectTill(p, 'launderette');
  assert(!x.ok && x.reason.includes('Hollins'), 'refused away');
});
test('no money in the bank: arrears, cleared from the till, then the lease is lost', () => {
  const p = fresh();
  p.save.cash.bank = 18000;
  buyFirm(p, 'launderette');
  const r = rates(ownedFirm(p, 'launderette')!);
  p.save.playTime += 3600;
  const n1 = settleFirms(p, never);
  assert(n1.some((n) => n.kind === 'arrears') && ownedFirm(p, 'launderette')!.arrears > 0, 'arrears');
  const owed = ownedFirm(p, 'launderette')!.arrears;
  const got = collectTill(p, 'launderette');
  assert(got.ok && ownedFirm(p, 'launderette')!.arrears === 0 && p.save.cash.pocket < r.till - owed + 2, 'cleared first');
  ownedFirm(p, 'launderette')!.till = 0;
  p.save.playTime += (ARREARS_HOURS + 1) * 3600;
  // Robbed tills would muddle it: the till holds its cap anyway, but nobody empties it.
  const n2 = settleFirms(p, never);
  assert(n2.some((n) => n.kind === 'lost') && !ownedFirm(p, 'launderette'), 'locks changed');
});
test('robbery: only with real money in, more on rough streets, CCTV halves it', () => {
  const p = fresh();
  buyFirm(p, 'launderette');
  const h = ownedFirm(p, 'launderette')!;
  h.till = 100;
  assert(robChance(h) === 0, 'small till safe');
  h.till = 1000;
  const rough = robChance(h);
  assert(fitCctv(p, 'launderette').ok && robChance(h) === rough / 2, 'cctv');
  p.enterDistrict('City Centre');
  p.save.cash.bank = 100000;
  buyFirm(p, 'tanning');
  const t = ownedFirm(p, 'tanning')!;
  t.till = 1000;
  assert(robChance(t) < rough / 2 + 1e-9, 'quieter in town');
  p.save.playTime += 600;
  const n = settleFirms(p, () => 0);
  assert(n.some((x) => x.kind === 'robbed'), 'robbed with bad luck');
});
test('staff, selling, and a save round trip', () => {
  const p = fresh();
  buyFirm(p, 'launderette');
  setStaff(p, 'launderette', 2);
  const back = JSON.parse(JSON.stringify(p.save));
  const s2 = sanitiseSave(back);
  assert(s2.firms?.owned[0]?.staff === 2, 'kept');
  const before = p.save.cash.bank;
  const x = sellFirm(p, 'launderette');
  assert(x.ok && p.save.cash.bank - before === Math.round(FIRMS.launderette.price * RESALE) && !ownedFirm(p, 'launderette'), 'sold');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
