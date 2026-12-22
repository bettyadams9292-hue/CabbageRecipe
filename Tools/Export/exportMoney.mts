/**
 * Exports what the money stream needs (shops, banking, property, homes, casino): the web game's own tables, as the
 * game holds them, and the inside of every property for sale as the game builds it (realty/world.ts), for
 * Scripts/Game/Money and Scripts/Game/Property.
 *
 * Run from the web game's folder:
 *   npx tsx <HardGraft>/Tools/Export/exportMoney.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 */
import { mkdirSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportMoney.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

const levels = await mod('world/levels.ts');
const items = await mod('items/items.ts');
const shops = await mod('items/shops.ts');
const tiers = await mod('items/shopTiers.ts');
const gear = await mod('items/gearBonus.ts');
const jew = await mod('items/jewellery.ts');
const barber = await mod('barber/barber.ts');
const tattoo = await mod('tattoo/tattoo.ts');
const look = await mod('character/Appearance.ts');
const atm = await mod('money/atm.ts');
const banking = await mod('money/banking.ts');
const cat = await mod('property/catalogue.ts');
const home = await mod('property/home.ts');
const state = await mod('property/state.ts');
const mods = await mod('property/carMods.ts');
const casino = await mod('property/casino.ts');
const realty = await mod('realty/catalogue.ts');
const realtyWorld = await mod('realty/world.ts');
const recipes = await mod('home/recipes.ts');
const supplies = await mod('home/supplies.ts');
const workshop = await mod('workshop/workshop.ts');
const wmods = await mod('combat/weaponMods.ts');
const pub = await mod('activities/pubGames.ts');
const venue = await mod('ui/venue.ts');
const decor = await mod('world/roomDecor.ts');
const sizes = await mod('world/decorSizes.ts');
const T = await mod('world/LevelTypes.ts');
const hub = await mod('ui/hub.ts').catch((e: Error) => (console.warn('hub.ts not loaded:', e.message), null));

const itemInfo: Record<string, unknown> = {};
for (const [id, d] of Object.entries(items.ITEMS as Record<string, any>))
  itemInfo[id] = { wear: d.wear, use: d.use, stats: d.stats, store: d.store, ingredient: d.ingredient, jobItem: d.jobItem, contraband: d.contraband, tier: tiers.itemShopTier(d) };

const jewels = jew.JEWEL_LIST.map((d: any) => ({
  ...d,
  tier: tiers.rarityTier(d.rarity),
  prices: Object.fromEntries(d.finishes.map((f: string) => [f, jew.jewelPrice(d, f)])),
  bonus: Object.fromEntries(d.finishes.map((f: string) => [f, gear.jewelBonus(d, f)])),
}));

const interiors: Record<string, unknown> = {};
for (const p of realty.PROPERTY_LIST)
  interiors[p.id] = {
    viewing: realtyWorld.buildPropertyInterior(p, 'viewing', false, '{PRICE}'),
    personal: realtyWorld.buildPropertyInterior(p, 'owner', true, ''),
  };

const tierTable = Object.fromEntries(Object.entries(tiers.PRICE_TIERS));
const out = {
  itemInfo,
  wearSlots: items.WEAR_SLOT_LABELS,
  rarity: { colours: items.RARITY_COLOURS, labels: items.RARITY_LABELS, tierOf: gear.TIER_OF, tierNames: gear.TIER_NAMES },
  shop: {
    stock: shops.SHOP_STOCK, pawnHatchRate: shops.PAWN_HATCH_RATE, pawnJewelShare: shops.PAWN_JEWEL_SHARE, pawnStolenShare: shops.PAWN_STOLEN_SHARE,
    tierNames: tiers.SHOP_TIER_NAMES, tierUnlock: tiers.SHOP_TIER_UNLOCK, priceTiers: tierTable,
    bar: hub?.BAR_MENU ?? null, stops: hub?.SHOP_STOPS ?? null, taxi: hub?.TAXI_STOPS ?? null,
  },
  themes: venue.VENUE_THEMES,
  jewellery: {
    list: jewels, finishes: jew.FINISHES, stones: jew.STONES, cats: jew.JEWEL_CATS, catLabels: jew.JEWEL_CAT_LABELS, catOne: jew.JEWEL_CAT_ONE, slots: jew.JEWEL_SLOT,
    pieces: jew.PIECE_ITEMS, items: jew.JEWEL_ITEMS, legacy: jew.LEGACY_LOOKS,
  },
  barber: { ...barber.BARBER, haircuts: barber.HAIRCUTS, beards: barber.BEARDS, colourNames: barber.COLOUR_NAMES, colourPrice: barber.COLOUR_PRICE, greys: barber.GREYS, minutes: barber.CHAIR_MINUTES,
    hairStyles: look.HAIR_STYLES, facialHair: look.FACIAL_HAIR, hairColours: look.HAIR_COLOURS },
  tattoo: { ...tattoo.STUDIO, slotNames: tattoo.SLOT_NAMES, slotOrder: tattoo.SLOT_ORDER, slots: look.TATTOO_SLOTS, designs: tattoo.DESIGNS, designOrder: look.TATTOO_DESIGNS, slotMult: tattoo.SLOT_MULT, laser: tattoo.LASER_PRICE, reink: tattoo.REINK_PRICE,
    inkNames: tattoo.INK_NAMES, inkColours: look.INK_COLOURS, minutes: tattoo.BED_MINUTES },
  labels: look.LABELS,
  appearance: { male: look.defaultAppearance('male'), female: look.defaultAppearance('female') },
  bank: { banks: atm.BANKS, sites: atm.ATM_SITES, payFee: atm.PAY_FEE, otherBankFee: atm.OTHER_BANK_FEE, max: atm.ATM_MAX, note: atm.NOTE, withdrawSteps: atm.WITHDRAW_STEPS, flag: atm.ATM_FLAG, pitch: banking.BANK_PITCH, branchOf: banking.BRANCH_OF,
    free: [...new Set(Object.values(levels.LEVELS as Record<string, any>).map((l) => l.district))].filter((d) => atm.atmFee(d) === 0) },
  property: {
    rooms: cat.ROOMS, roomIds: cat.ROOM_IDS, categories: cat.FURNITURE_CATEGORIES, furniture: cat.FURNITURE_LIST, finishes: cat.FINISH_LIST, defaultFinishes: cat.DEFAULT_FINISHES,
    carClasses: cat.CAR_CLASSES, cars: cat.CAR_LIST, bikeClasses: cat.BIKE_CLASSES, bikes: cat.BIKE_LIST, oldBikes: cat.OLD_BIKE_IDS, bikeSize: cat.BIKE_SIZE, garageSpaces: cat.GARAGE_SPACES, maxCars: cat.MAX_CARS,
    defaults: state.defaultProperty(), bikeHome: state.BIKE_HOME_SPOT, driveway: state.DRIVEWAY,
    mods: Object.fromEntries(cat.CAR_LIST.map((c: any) => [c.id, mods.MOD_CATS.map((m: any) => ({ id: m.id, name: m.name, options: m.options(c.id) }))])),
  },
  home: {
    fixtures: home.HOME_FIXTURES, walls: home.HOME_WALLS, containers: home.HOME_CONTAINERS, spots: home.HOUSE_SPOTS, worktop: home.WORKTOP_STAND, garage: home.GARAGE, prep: home.PREP, slots: home.GARAGE_SLOTS, bounds: home.HOME_BOUNDS,
    decor: decor.roomDecor('garage', 12.1, 22), decorSize: sizes.DECOR_SIZE, base: levels.HOME_BASE,
  },
  casino: { slotBets: casino.SLOT_BETS, tableBets: casino.TABLE_BETS, symbols: casino.SLOT_SYMBOLS, weights: casino.SLOT_WEIGHTS, pays: casino.SLOT_PAYS, draw: casino.DRAW_PRIZES, comp: casino.COMP_PRIZES, drawTicket: casino.DRAW_TICKET, compTicket: casino.COMP_TICKET, houseReturn: casino.HOUSE_RETURN },
  pub: { regulars: pub.REGULARS, visits: pub.DART_VISITS, darts: pub.DARTS_A_VISIT, pots: pub.POTS_TO_WIN },
  realty: { list: realty.PROPERTY_LIST, cats: realty.PROP_CATS, catLabels: realty.PROP_CAT_LABELS, tiers: realty.TIER_LABELS, quality: realty.QUALITY_LABELS, month: realty.MONTH, saleFee: realty.SALE_FEE, rentSteps: realty.RENT_STEPS, rentLabels: realty.RENT_STEP_LABELS },
  kitchen: { recipes: recipes.RECIPES, kinds: recipes.RECIPE_KIND_LABELS, cookAt: recipes.COOK_AT_LABELS, starter: recipes.STARTER_GROCERIES, shop: recipes.GROCERY_SHOP },
  supplies: supplies.SUPPLIES,
  workshop: { materials: workshop.MATERIAL_IDS, supplies: workshop.SUPPLIES, recipes: workshop.RECIPES, modKeys: wmods.MOD_KEYS, modLabels: wmods.MOD_LABELS, modLimits: wmods.MOD_LIMITS },
};
mkdirSync(outDir, { recursive: true });
const txt = JSON.stringify(out);
writeFileSync(join(outDir, 'money.json'), txt);
writeFileSync(join(outDir, 'property_interiors.json'), JSON.stringify(interiors));
console.log(`money.json: ${(txt.length / 1024) | 0} KB; ${cat.FURNITURE_LIST.length} pieces, ${jewels.length} jewels, ${realty.PROPERTY_LIST.length} properties`);
void T;
