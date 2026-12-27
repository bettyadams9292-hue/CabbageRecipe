/**
 * Jewellery is carried like anything else (Leeko, 13 Dec 2026; it had its own box from 7 Dec): every piece, however
 * it came (bought, found on the floor, a job's reward, mugged off someone, lifted in a robbery), is an item in your
 * pockets or bag, or the safe at home, and is worn in its own slot, where it takes no pocket. It can be sold: the
 * jeweller's own pieces back to him if they're clean, anything to the pawn shop (stolen for less). Old saves' box
 * empties into your pockets and the safe, still on if it was on.
 */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, sanitiseSave, type GameSave } from '../src/progress/Progress';
import { ITEMS } from '../src/items/items';
import { JEWEL_ITEMS, JEWEL_SLOT, LEGACY_LOOKS, JEWELS, jewelBuyback, jewelItemId, jewelOfItem } from '../src/items/jewellery';
import { sellJewel, wornLooks } from '../src/items/jewelleryBox';
import { pawnOffer } from '../src/items/shops';
import { book, stolenValue } from '../src/world/custody';

let passed = 0;
let failed = 0;
function test(name: string, fn: () => void): void {
  try {
    fn();
    passed++;
    console.log(`  ok   ${name}`);
  } catch (e) {
    failed++;
    console.log(`  FAIL ${name}\n       ${(e as Error).message}`);
  }
}
function assert(c: unknown, msg: string): asserts c {
  if (!c) throw new Error(msg);
}
const fresh = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
const jewelIds = [...Object.keys(JEWEL_ITEMS), ...Object.keys(LEGACY_LOOKS)];
const last = (p: Progress) => p.save.inventory[p.save.inventory.length - 1];
const slotOf = (id: string) => JEWEL_SLOT[JEWELS[jewelOfItem(id)!.id].cat];

console.log('Jewellery: carried like anything else');

test('every jewellery item, clean or stolen, goes in your pockets and takes a slot', () => {
  for (const id of jewelIds) {
    for (const stolen of [false, true]) {
      const p = fresh();
      const n = p.save.inventory.length;
      const left = p.giveItem(id, 1, stolen ? { stolen: true } : {});
      assert(!left, `${id}: nothing left over`);
      assert(p.save.inventory.length === n + 1 && last(p).id === id && !!last(p).stolen === stolen, `${id}${stolen ? ' (stolen)' : ''}: in your pockets`);
      assert(ITEMS[id].wear?.slot === slotOf(id), `${id}: worn in its own slot`);
    }
  }
});

test('with no room in your pockets it stays where it is', () => {
  const p = fresh();
  for (let i = 0; i < 99 && p.save.inventory.length < p.inventoryCap; i++) p.giveItem('w_bat');
  const left = p.giveItem('ring_gold');
  assert(left && left.id === 'ring_gold' && !p.save.inventory.some((x) => x.id === 'ring_gold'), 'left over, not squeezed in');
});

test('found or stolen, it can be worn, it shows on you, and on it takes no slot', () => {
  const p = fresh();
  p.giveItem('chain_cuban', 1, { stolen: true });
  const st = last(p);
  const used = p.save.inventory.length;
  assert(p.wear(st.uid).ok && p.save.worn.neck?.uid === st.uid, 'wearing a stolen chain');
  assert(p.save.inventory.length === used - 1, 'its slot is free');
  assert(wornLooks(p.save).necklace?.id === JEWEL_ITEMS.chain_cuban.id, 'drawn on the character');
  assert(p.unwear('neck').ok && p.save.inventory.some((x) => x.uid === st.uid), 'off again, back in your pockets');
});

test('sold: his own clean pieces to the jeweller, anything to the pawn shop (stolen for less), never while worn', () => {
  const p = fresh();
  p.giveItem('ring_gold');
  const clean = last(p);
  const look = jewelOfItem('ring_gold')!;
  const cash = p.save.cash.pocket;
  const r = sellJewel(p, clean.uid);
  assert(r.ok && p.save.cash.pocket === cash + jewelBuyback(JEWELS[look.id], look.finish), 'the jeweller pays his buyback');
  p.giveItem('ring_gold', 1, { stolen: true });
  const hot = last(p);
  assert(!sellJewel(p, hot.uid).ok, 'the jeweller won’t touch a stolen ring');
  assert(pawnOffer(ITEMS.ring_gold, hot) < pawnOffer(ITEMS.ring_gold, { stolen: false }), 'hot gear fetches less at the pawn shop');
  p.giveItem('ring_signet');
  assert(!sellJewel(p, last(p).uid).ok, 'the high street’s signet ring isn’t his to buy back');
  p.wear(hot.uid);
  assert(!p.sell(hot.uid, 1, 10).ok, 'not while it’s on');
  p.unwear('finger');
  const before = p.save.cash.pocket;
  const offer = pawnOffer(ITEMS.ring_gold, hot);
  assert(p.sell(hot.uid, 1, offer).ok && p.save.cash.pocket === before + offer && !p.save.inventory.some((x) => x.uid === hot.uid), 'the pawn shop buys it');
});

test('a piece bought from the jeweller pawns for less than he pays back', () => {
  const id = jewelItemId('n_cuban_8', 'gold18');
  assert(pawnOffer(ITEMS[id], {}) < jewelBuyback(JEWELS.n_cuban_8, 'gold18'), 'the pawnbroker takes his cut');
});

test('booked in: stolen jewellery, carried or worn, is taken with the rest; clean pieces and the safe stay', () => {
  const p = fresh();
  p.giveItem('watch_gold', 1, { stolen: true });
  const hot = last(p);
  p.wear(hot.uid);
  p.giveItem('chain_cheap');
  const clean = last(p);
  p.save.storage.push(p.newStack('ring_diamond', 1, { stolen: true }));
  assert(stolenValue(p) >= ITEMS.watch_gold.value, 'counted in what the stolen goods are worth');
  const b = book(p);
  assert(b.seized >= 1 && p.save.police.seized.some((x) => x.id === 'watch_gold' && x.stolen), 'in the property store as the watch it was');
  assert(!p.save.worn.wrist, 'off your wrist');
  assert(p.save.inventory.some((x) => x.uid === clean.uid), 'the clean chain stays');
  assert(p.save.storage.some((x) => x.id === 'ring_diamond'), 'what’s in the safe at home stays');
});

test('a piece with stats of its own keeps them when worn (Nan’s lucky chain)', () => {
  const p = fresh();
  p.wearNew('lucky_chain');
  assert(p.save.worn.neck?.id === 'lucky_chain', 'on, in the neck slot');
  const mods: { id: string; add?: number }[] = [];
  const fake = { stats: { removeModifiersFrom() {}, addModifier(m: { id: string; add?: number }) { mods.push(m); }, maxPoise: 0 }, poise: 0 };
  p.applyModifiers(fake as never);
  assert(mods.some((m) => m.id.startsWith('gear_neck') && m.add === 3), '+3 Technique');
});

test('old saves: the jewellery box empties into your pockets and the safe, what was on still on, once', () => {
  const p0 = fresh();
  const s = p0.save;
  s.worn.mouth = p0.newStack('mouthguard');
  s.jewellery.owned.push(
    { uid: 'j1', id: 'n_rope_3', finish: 'gold9', paid: 0, at: 0, from: 'chain_gold' },
    { uid: 'j2', id: 'w_diamond_bezel', finish: 'steel', paid: 0, at: 0, from: 'watch_diver', stolen: true },
    { uid: 'j3', id: 'r_halo', finish: 'white', paid: 1000, at: 0 },
    { uid: 'j4', id: 'g_top6', finish: 'gold9', paid: 800, at: 0 },
  );
  s.jewellery.worn = { necklace: 'j1', grill: 'j4' };
  for (let i = 0; i < 6; i++) s.storage.push(p0.newStack('w_bat'));
  const p = new Progress(sanitiseSave(JSON.parse(JSON.stringify(s)) as GameSave)!);
  assert(!p.save.jewellery.owned.length, 'the box is empty');
  assert(p.save.worn.neck?.id === 'chain_gold', 'the chain is still on, as the item it came as');
  assert(p.save.worn.mouth?.id === 'mouthguard', 'the gumshield stays in; the grill it shared the slot with comes out');
  const all = [...p.save.inventory, ...p.save.storage];
  assert(all.some((x) => x.id === 'watch_diver' && x.stolen), 'stolen stays stolen');
  assert(all.some((x) => x.id === jewelItemId('r_halo', 'white')) && all.some((x) => x.id === jewelItemId('g_top6', 'gold9')), 'every piece kept');
  const again = new Progress(sanitiseSave(JSON.parse(JSON.stringify(p.save)) as GameSave)!);
  assert(JSON.stringify(again.save.inventory.map((x) => x.id)) === JSON.stringify(p.save.inventory.map((x) => x.id)), 'loading again changes nothing');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
