/**
 * Exports what the Unity port's core (Scripts/Game/Core, Areas, GameSession) reads of the web game's items and
 * progress: every item as items/items.ts defines it (ITEMS, with its computed clothing stats, use, wear, store…), the
 * loot tables (items/loot.ts), which jewellery look each item is (items/jewellery.ts jewelOfItem, with the piece's
 * category, rarity and stone, and the finishes), the bags (BAG_SLOTS), the kitchen's starter groceries
 * (home/recipes.ts STARTER_GROCERIES), the level curve (progress/catalogue.ts) and the upgrades, move unlocks and
 * style lessons it sells.
 *
 * Run from the web game's folder:
 *   npx tsx <HardGraft>/Tools/Export/exportItems.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportItems.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

const { ITEMS, BAG_SLOTS } = await mod('items/items.ts');
const { LOOT, lootTableFor } = await mod('items/loot.ts');
const { JEWELS, FINISHES, jewelOfItem } = await mod('items/jewellery.ts');
const { STARTER_GROCERIES } = await mod('home/recipes.ts');
const cat = await mod('progress/catalogue.ts');
const prog = await mod('progress/Progress.ts');
const { ARCHETYPES } = await mod('ai/archetypes.ts');
const chr = await mod('character/Character.ts');

/** JSON with functions and undefined dropped, cycles cut. */
function clean(v: unknown): unknown {
  const seen = new WeakSet();
  return JSON.parse(JSON.stringify(v, (_k, x) => {
    if (typeof x === 'function') return undefined;
    if (x instanceof Set) return [...x];
    if (x instanceof Map) return Object.fromEntries(x);
    if (x && typeof x === 'object') { if (seen.has(x)) return undefined; seen.add(x); }
    return x;
  }));
}

const items = clean(ITEMS) as Record<string, Record<string, unknown>>;
// Back-compatible flat fields the first port read.
for (const d of Object.values(items)) {
  d.weapon ??= null;
  d.questFlag ??= null;
  d.wearSlot = (d.wear as { slot?: string } | undefined)?.slot ?? null;
  d.unsellable = !!d.unsellable;
  d.boost = !!d.boost;
}
const lootFor: Record<string, string> = {};
for (const a of Object.keys(ARCHETYPES)) lootFor[a] = lootTableFor(a);
const jewelLooks: Record<string, unknown> = {};
for (const id of Object.keys(ITEMS)) {
  const look = jewelOfItem(id);
  const d = look ? JEWELS[look.id] : null;
  if (look && d) jewelLooks[id] = { id: look.id, finish: look.finish, cat: d.cat, rarity: d.rarity, stone: d.stone ?? null, name: d.name };
}
const levels: number[] = [];
for (let l = 1; l <= cat.LEVEL_CAP; l++) levels.push(cat.xpForNextLevel(l));
const upgrades: Record<string, unknown> = {};
for (const [id, u] of Object.entries(cat.UPGRADES as Record<string, any>)) {
  const costs: number[] = [];
  const mods: unknown[] = [];
  for (let r = 0; r <= u.maxRank; r++) { costs.push(u.cost(r)); mods.push(u.modifiers(r)); }
  upgrades[id] = { id, name: u.name, per: u.per, maxRank: u.maxRank, cost: costs, modifiers: mods };
}
const out = {
  items,
  loot: LOOT,
  lootFor,
  jewelLooks,
  finishes: clean(FINISHES),
  jewels: Object.fromEntries(Object.entries(JEWELS as Record<string, any>).map(([id, d]) => [id, { id, name: d.name, cat: d.cat, rarity: d.rarity, stone: d.stone ?? null, finishes: d.finishes, base: d.base }])),
  bagSlots: BAG_SLOTS,
  starterGroceries: STARTER_GROCERIES,
  xpForNextLevel: levels,
  levelCap: cat.LEVEL_CAP,
  baseInventorySlots: prog.BASE_INVENTORY_SLOTS,
  baseStorageSlots: prog.BASE_STORAGE_SLOTS,
  storageUpgrade: prog.STORAGE_UPGRADE,
  upgrades,
  moveUnlocks: clean(cat.MOVE_UNLOCKS),
  styleLessons: clean(cat.STYLE_LESSONS),
  difficulty: clean(cat.DIFFICULTY),
  levelBonus: cat.LEVEL_BONUS,
  backgrounds: clean(chr.BACKGROUNDS),
  creation: { base: chr.CREATION_BASE, points: chr.CREATION_POINTS, cap: chr.CREATION_CAP },
};
mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, 'items.json'), JSON.stringify(out));
console.log(`items.json: ${Object.keys(items).length} items, ${Object.keys(LOOT).length} loot tables, ${Object.keys(jewelLooks).length} jewellery looks, ${Object.keys(upgrades).length} upgrades`);
