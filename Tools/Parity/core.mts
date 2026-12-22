/**
 * Core parity, web game side: runs a fixed battery of inputs through the web game's clock, hours, daylight, needs,
 * condition, inventory, hotbar, gear bonuses, loot, heat, record, reputation and Progress, and prints one line per
 * result. Scripts/Game/Core/CoreChecks.cs prints the same lines from the C# port; Tools/Parity/core.sh diffs them.
 *
 *   cd <street-fight-uk> && npx tsx <HardGraft>/Tools/Parity/core.mts > expected.txt
 */
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';

const root = process.argv[2] ?? '.';
const mod = (p: string) => import(pathToFileURL(resolve(root, 'src', p)).href);
const clock = await mod('world/clock.ts');
const hours = await mod('world/hours.ts');
const day = await mod('world/daylight.ts');
const needs = await mod('home/needs.ts');
const cond = await mod('condition/condition.ts');
const inv = await mod('items/Inventory.ts');
const hot = await mod('items/hotbar.ts');
const gear = await mod('items/gearBonus.ts');
const { ITEMS } = await mod('items/items.ts');
const { JEWELS } = await mod('items/jewellery.ts');
const loot = await mod('items/loot.ts');
const heat = await mod('progress/heat.ts');
const rec = await mod('progress/record.ts');
const rep = await mod('progress/reputation.ts');
const { newSave, Progress } = await mod('progress/Progress.ts');
const { createCharacter, emptyAllocation } = await mod('character/Character.ts');
const { defaultAppearance } = await mod('character/Appearance.ts');

const out: string[] = [];
const f6 = (n: number) => (Object.is(n, -0) ? 0 : n).toFixed(6);
const put = (k: string, v: unknown) => out.push(`${k}=${typeof v === 'number' ? f6(v) : v === null || v === undefined ? 'null' : String(v)}`);

// ---- clock, hours, daylight
put('CLOCK_RATE', clock.CLOCK_RATE);
const clocks = [0, 59.5, 360, 479, 480, 725.5, 1080, 1260, 1319.99, 1439.9, 1440, 2000, 10000, 23456.7, 100000];
for (const c of clocks) {
  put(`clock ${c}`, [clock.minuteOfDay(c), clock.dayOf(c), clock.hourOf(c), clock.period(c), clock.timeText(c), clock.dayName(c), clock.shortClock(c), clock.minutesUntil(c, 7), clock.minutesUntil(c, 12), clock.clubNight(c), clock.durationText(c / 7)].join('|'));
  const d = day.daylight(c);
  put(`day ${c}`, [f6(d.sun), f6(d.golden), f6(d.lamps), f6(d.windows), f6(day.crowdShare(c, 'nightlife')), f6(day.crowdShare(c, 'estate'))].join('|'));
  for (const a of Object.keys(hours.HOURS)) put(`hours ${a} ${c}`, [hours.isOpenAt(a, c), hours.shutText(a, c), hours.minutesToOpen(a, c), hours.minutesToClose(a, c), hours.hoursText(a)].join('|'));
}
put('ride', [0, 0.5, 1.2, 3.3, 10].map((m) => clock.rideMinutes(m)).join('|'));

// ---- needs
for (const k of needs.NEED_KEYS) for (let v = 0; v <= 100; v += 5) { const l = needs.needLabel(k, v); put(`need ${k} ${v}`, [l.label, l.urgency, f6(l.bar), l.colour].join('|')); }
{
  const n = needs.defaultNeeds();
  for (let i = 0; i < 12; i++) {
    needs.tickNeeds(n, 37.5, { home: i % 3 === 0, fighting: i % 4 === 1 });
    if (i % 5 === 2) needs.eat(n, { fill: 20 + i, diet: 10 * i, energy: i, bladder: i % 2 ? 5 : 0 });
    put(`needs ${i}`, needs.NEED_KEYS.map((k: string) => f6(n[k])).join('|') + '|' + needs.needsModifierKey(n) + '|' + needs.overallNeeds(n));
  }
}

// ---- condition
for (const part of cond.INJURY_PARTS) for (const s of [1, 2, 3]) { const i = { part, severity: s, left: 0 }; put(`injury ${part} ${s}`, `${cond.injuryName(i)}|${cond.injuryEffect(i)}`); }
for (const h of [0.1, 0.3, 0.5, 0.7, 0.95]) for (const sevs of [[], [1], [2], [3], [1, 1, 1]]) for (const fat of [0, 30, 60, 80]) {
  const c = { injuries: sevs.map((s, k) => ({ part: ['head', 'arm', 'leg'][k], severity: s, left: 10 })) };
  put(`overall ${h} ${sevs.join(',')} ${fat}`, cond.overallCondition(h, c, fat));
}
{
  const c = cond.defaultCondition();
  const led = new cond.HitLedger();
  led.record('high', 40, false); led.record('mid', 25, false); led.record('low', 12, true); led.record('high', 30, false);
  led.knockedOut = true;
  const got = led.settle(c, 120);
  put('ledger', got.map((i: any) => `${i.part}:${i.severity}:${i.left}`).join(',') + '|' + c.injuries.map((i: any) => cond.injuryName(i)).join(','));
  put('heal', cond.healOverTime(c, 200, 1).join(',') + '|' + f6(cond.timeToHeal(c)) + '|' + cond.conditionModifiers(c, 60).map((m: any) => `${m.id}:${m.stat ?? m.flat}:${m.mul ?? m.add}`).join(','));
}

// ---- progress: a new game, then things done to it
const p = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
const s = p.save;
const stacks = (l: any[]) => l.map((x) => `${x.uid}:${x.id}:${x.qty}:${x.hits ?? ''}:${x.colour ?? ''}`).join(',');
put('new inv', stacks(s.inventory));
put('new worn', Object.entries(s.worn).map(([k, v]: any) => `${k}=${v.uid}:${v.id}`).join(','));
put('new pantry', stacks(s.pantry.fridge) + '/' + stacks(s.pantry.cupboard));
put('new cash', `${s.cash.pocket}|${s.cash.bank}|${s.cash.tin}|${s.uidSeq}|${s.storageCap}|${s.trainingPoints}|${s.clock}|${s.area}|${s.entry}|${s.discovered.join(',')}`);
for (const x of [50, 120, 400, 1000, 5000]) { const lv = p.addXp(x, true); put(`xp ${x}`, `${lv}|${s.level}|${s.xp}|${s.trainingPoints}`); }
p.save.cash.pocket = 500;
put('upgrade', ['health', 'health', 'power', 'technique'].map((u) => { const r = p.buyUpgrade(u); return r.ok ? 'ok' : r.reason; }).join('|') + `|${s.cash.pocket}|${s.trainingPoints}`);
put('move', ['specials', 'finishers'].map((m) => { const r = p.buyMove(m); return r.ok ? 'ok' : r.reason; }).join('|') + `|${s.cash.pocket}`);
put('style', ['boxing', 'kickboxing', 'nonsense'].map((m) => { const r = p.learnStyle(m); return r.ok ? 'ok' : r.reason; }).join('|') + `|${s.cash.pocket}`);
// pockets
s.inventory = [];
const give = (id: string, q: number) => { const l = p.giveItem(id, q); return l ? `${l.id}x${l.qty}` : '-'; };
put('give', [give('plasters', 7), give('w_bottle', 1), give('can_of_pop', 9), give('chips', 2), give('kebab', 1)].join('|') + '|' + stacks(s.inventory));
put('space', ['plasters', 'can_of_pop', 'kebab', 'w_bottle'].map((id) => p.spaceFor(id)).join('|'));
put('hold', (p.hold(s.inventory.find((x: any) => x.id === 'w_bottle').uid).ok) + '|' + (s.held?.id ?? '') + '|' + stacks(s.inventory));
put('unhold', p.unhold().ok + '|' + stacks(s.inventory));
put('use', JSON.stringify(p.use(s.inventory.find((x: any) => x.id === 'plasters').uid)) + '|' + f6(s.needs.hunger));
put('sell', p.sell(s.inventory.find((x: any) => x.id === 'can_of_pop').uid, 3, 0.5).ok + `|${s.cash.pocket}|${s.pawn.itemsSold}|${s.pawn.earned}`);
put('pay', [p.pay(30), p.pay(10000), p.canAfford(5)].join('|') + `|${s.cash.pocket}`);
// hotbar
for (const d of Object.values(ITEMS) as any[]) { const sl = hot.slotFor(d); if (sl) put(`slot ${d.id}`, sl); }
for (const slot of hot.HOTBAR_SLOTS) { const v = hot.hotbarView(s, slot); put(`hotbar ${slot}`, `${v.stack?.id ?? ''}|${v.count}|${v.inHand?.id ?? ''}|${hot.hotbarChoices(s, slot).join(',')}|${hot.cycleHotbar(s, slot)}`); }
// heat and record
p.enterDistrict('High Street');
p.addHeatOf({ police: 30, street: 12 });
p.gangProvoked();
p.addHeatOf({ gang: 10 }, 'Hollins');
p.logCrime('mugging'); p.logCrime('assault'); p.logCrime('robbery', 'Hollins');
for (let i = 0; i < 4; i++) { p.tick(); put(`tick ${i}`, `${s.trips}|${s.heat}|${JSON.stringify(s.districtHeat)}|${p.wanted}`); }
put('charges', rec.chargesFor(s.record, 'High Street').map((e: any) => e.crime).join(',') + '|' + rec.bailPrice(rec.chargesFor(s.record, 'High Street'), 1, 120, 3) + '|' + rec.courtFine(355) + '|' + rec.settlePrice(s.record, 'High Street', 40));
for (const r of [-60, -20, 0, 20, 50, 80]) put(`rep ${r}`, `${rep.tierOf(r)}|${rep.repPrice(r)}|${rep.greeting(r, 'Dave Smith', 0.4)}`);
// gear
for (const [id, d] of Object.entries(JEWELS) as any[]) for (const fin of d.finishes.slice(0, 2)) { const b = gear.jewelBonus(d, fin); put(`jewel ${id} ${fin}`, `${f6(b.xp)}|${b.name}|${b.stats.map((x: any) => x.text).join(',')}`); }
const pieces = Object.entries(JEWELS).slice(0, 7).map(([id, d]: any) => ({ id, finish: d.finishes[0] }));
for (let n = 0; n <= 7; n++) put(`xpbonus ${n}`, f6(gear.xpBonusOf(pieces.slice(0, n))));
const clothes = Object.values(ITEMS).filter((d: any) => d.wear && ['top', 'bottoms', 'shoes'].includes(d.wear.slot)) as any[];
const tops = clothes.filter((d) => d.wear.slot === 'top'), bots = clothes.filter((d) => d.wear.slot === 'bottoms'), shs = clothes.filter((d) => d.wear.slot === 'shoes');
for (let i = 0; i < 40; i++) {
  const t = tops[(i * 7) % tops.length], b = bots[(i * 5) % bots.length], sh = shs[(i * 3) % shs.length];
  put(`outfit ${t.id} ${b.id} ${sh.id}`, gear.outfitBuffs({ top: t, bottoms: b, shoes: sh }).map((x: any) => `${x.id}:${x.stats.map((y: any) => y.text).join('+')}`).join(','));
}
// loot, with a fixed generator (LCG: a game's own rng is seeded the same way on both sides)
let seed = 12345;
const rng = () => { seed = (Math.imul(seed, 1103515245) + 12345) >>> 0; return seed / 4294967296; };
for (const t of Object.keys(loot.LOOT)) for (let i = 0; i < 6; i++) { const r = loot.rollLoot(t, rng); put(`loot ${t} ${i}`, `${r.cash}|${r.items.map((x: any) => `${x.id}x${x.qty}`).join(',')}`); }
// inventory primitives
{
  const list: any[] = [];
  let u = 100;
  const nu = () => `u${u++}`;
  const r1 = inv.addStack(list, 3, { uid: 'a', id: 'plasters', qty: 12 }, nu);
  const r2 = inv.addStack(list, 3, { uid: 'b', id: 'can_of_pop', qty: 4 }, nu);
  const t1 = inv.takeStack(list, list[0].uid, 2, nu);
  put('stacks', `${r1 ? `${r1.uid}:${r1.qty}` : '-'}|${r2 ? `${r2.uid}:${r2.qty}` : '-'}|${t1.uid}:${t1.qty}|${stacks(list)}|${inv.spaceFor(list, 3, { id: 'plasters' })}`);
}
// waiting
const waiting = await mod('world/waiting.ts');
for (const c of [480, 725, 1100, 1350, 2000]) put(`waits ${c}`, waiting.waitChoices(c).map((w: any) => `${w.id}:${w.label}:${w.minutes}`).join(','));
{
  const q = new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
  for (const m of [60, 600, 960, 30, 2000]) {
    const r = waiting.waitFor(q, m, m % 120 === 0);
    put(`wait ${m}`, `${r.ok}|${r.ok ? r.minutes : 0}|${r.ok ? r.text : r.reason}|${r.stopped ?? 'null'}|${f6(q.save.clock)}|` + needs.NEED_KEYS.map((k: string) => f6(q.save.needs[k])).join('|'));
  }
}
put('ff', [10, 60, 300, 960].map((m) => f6(waiting.ffSeconds(m))).join('|'));
console.log(out.join('\n'));
