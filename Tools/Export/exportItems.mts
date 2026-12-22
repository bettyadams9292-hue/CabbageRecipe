/**
 * Exports the web game's items (items/items.ts ITEMS: the fields the areas and the inventory read) and its loot
 * tables (items/loot.ts LOOT, lootTableFor), plus the level curve (progress/catalogue.ts) and the bag slots, for the
 * Unity port's area runtime (Scripts/Game/Areas) and GameSession.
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

const { ITEMS } = await mod('items/items.ts');
const { LOOT, lootTableFor } = await mod('items/loot.ts');
const { xpForNextLevel, LEVEL_CAP } = await mod('progress/catalogue.ts');
const inv = await mod('items/Inventory.ts').catch(() => ({}));
const prog = await mod('progress/Progress.ts');

const items: Record<string, unknown> = {};
for (const [id, d] of Object.entries(ITEMS as Record<string, any>)) {
  items[id] = {
    name: d.name, text: d.text, category: d.category, rarity: d.rarity, value: d.value, stack: d.stack, icon: d.icon, colour: d.colour,
    weapon: d.weapon ?? null, questFlag: d.questFlag ?? null, wearSlot: d.wear?.slot ?? null, unsellable: !!d.unsellable, boost: !!d.boost,
  };
}
const archetypes = ['thug', 'hothead', 'runner', 'hooded', 'bruiser', 'defender', 'tooled', 'knifeman', 'casual', 'boxer', 'kickboxer', 'grappler', 'security', 'enforcer', 'police'];
const lootFor: Record<string, string> = {};
for (const a of archetypes) lootFor[a] = lootTableFor(a);
const levels: number[] = [];
for (let l = 1; l <= LEVEL_CAP; l++) levels.push(xpForNextLevel(l));
const out = {
  items,
  loot: LOOT,
  lootFor,
  xpForNextLevel: levels,
  levelCap: LEVEL_CAP,
  baseInventorySlots: prog.BASE_INVENTORY_SLOTS,
  bagSlots: (await mod('items/items.ts')).BAG_SLOTS ?? {},
};
mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, 'items.json'), JSON.stringify(out));
console.log(`items.json: ${Object.keys(items).length} items, ${Object.keys(LOOT).length} loot tables`);
