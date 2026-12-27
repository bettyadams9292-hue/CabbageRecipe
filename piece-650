# The economy

How money is meant to flow through Street Fight UK, and the targets the numbers are held to. Run `npx tsx tools/economy/model.ts` for the full report after changing any price or reward. `tests/economy.test.ts` fails if a change breaks a target.

## The shape of the game

| Stage | Where the money comes from | What it's for | Target |
| --- | --- | --- | --- |
| Story (estate to Hale House) | Fights, boss purses, boss loot | Training, your first styles, food and kit | £20k–£40k in total; covers training at least 1.2 times over |
| Towns 1–6 | Bigger fights and purses, stashes | The rest of your styles, a car, the grow business | £50k–£90k; the full business is affordable by the end |
| After the towns | The business, then rent | Property, cars, jewellery | First mansion in 20–40 hours; every property in 40–70 |

Today's model (19 Nov 2026) gives about £28k for the story and £66k for the towns. The first mansion comes about 28 hours after the towns, and every property about 51 hours after.

## Rules the numbers follow

- **Bosses pay mostly in cash.** Every purse is at least 90% of what its drops would sell for. The victory screen says what the loot is worth.
- **Jewellery is carried like anything else** (13 Dec 2026; it had its own box before). Each of H. Sterling's designs in each metal is an item (`jewelItemId` in `src/items/jewellery.ts`), and watches, chains and rings found as loot or dropped by bosses are real pieces from his range (`JEWEL_ITEMS`). They take a slot in your pockets or bag (none while worn), sell back to him at 45% when clean, and pawn at 85% of that (60% of it again if stolen: `pawnOffer` in `src/items/shops.ts`). Their item value equals the piece's price. Threads sells no jewellery.
- **The grow business pays back within 8 hours** at every size. `UNIT_VALUE` is £14 a unit.
- **Rent pays back in 11–17 hours.** A letting month is ten minutes of play, so yields (`YIELD` in `src/realty/catalogue.ts`) are 1.0–1.5% a month: well above real yields, on purpose.
- **House prices settle rather than compound.** Each tier drifts up towards a long-run level, from +15% (budget) to +38% (exclusive), over a few hundred months. On top of that there's a wobble that pulls back to the trend, kept within 0.75–1.8 times the starting price. Unchecked compounding used to double mansion prices in 30 hours, so saving for one was a moving target.
- **Mansions cost £650k–£1.25m** and the penthouse £480k. That's what a gated house costs in a northern town, and it's reachable on the income above.
- **Medicine is the fighter's heal; food is for hunger.** Food heals about 0.6 health per point of hunger it fills, and you can't eat at hunger 95 or more. Plasters (£3, +35, treats bruising) and first aid (£10, 60%, treats your worst injury) work whenever, and heal more per pound than any food.
- **Being nicked costs, but it can't ruin you.** The fine is 15% of the cash on you plus 5% of the bank, at least £25. It's capped at £500 + £100 a level, and never more than you have.
- **The casino is a place to spend money, never to make it.** Every game pays back less than it takes (`tests/economy.test.ts` works out each one). Slots return about 81%, roulette 97%, the prize draw about 78%, and the motor competition 75% (`HOUSE_RETURN`): its odds are set by the prize's value, so the Phantom is 1 in about 4,900.
- **Jobs pay like a few fights, for the trip.** An ordinary job pays about £70–£150 at level 1 (sort someone out £70 + £9 a level, getting something back £80, a delivery £50; a debt pays 30% of what's owed plus £20; a deal buys at £90 + £15 a level and sells at 1.55–1.8 times that), times 1.3 per point of a town's threat, times your standing with the contact (1, 1.15, 1.3, 1.5). A contact's own chain jobs pay 2–3 times as much and give an item. One job at a time and a walk or cab each way keep it below farming fights.
- **Dealing pays for the legwork.** Bulk off Kez makes about 1.4–1.6 times its price bagged up and sold at the base street price (weed £220 → about £357, coke £1,100 → £1,535, pills £350 → £492), less as a district's market softens (4% a sale, down to 60%) and more for coke out east. The grow's stock is worth about 2.5 times as much bagged up as sold by the unit. Opens after the Ratcatcher, with a £1,500 table to buy first.
- **Mugging is a few quid, never a living.** What you get is a roll on their pockets (`mugHaul` in `src/world/World.ts`): a wallet four times in five (£3–£25), a phone one time in four, worn jewellery almost never (12% for a cheap piece, 5% for gold, one piece at most), and sometimes nothing. Each mugging on a street in the last 15 minutes of play (`MUG_MEMORY`, `Progress.mugStreak`) cuts the haul (÷ 1 + 0.6 a mugging), raises the odds of empty pockets, and adds half again to the heat. A first mugging is worth about £15 at the pawn shop; seven in a row on one street come to well under £80 (`tests/mugging.test.ts`).
- **Only your biggest bag counts.** Shops won't sell you a bag no bigger than one you already own.

## Where the numbers live

| What | File |
| --- | --- |
| Boss purses and drops | `src/ai/bosses.ts` (story), `src/world/towns.ts` (towns) |
| Encounter rewards, stashes | `src/world/levels.ts`, `src/world/districts.ts`, `src/world/towns.ts` |
| Grunt cash drops | `cashDrop` in `src/ai/archetypes.ts`; loot tables in `src/items/loot.ts` |
| Item values, food and medicine | `src/items/items.ts`; shop stock and pawn rates in `src/items/shops.ts`; bar menu in `src/ui/hub.ts` |
| Jewellery | `src/items/jewellery.ts`, `src/items/jewelleryBox.ts` |
| Training, styles, techniques | `src/progress/catalogue.ts`, `src/training/styleGyms.ts` |
| Business | `src/business/catalogue.ts`, `src/business/production.ts` |
| Property market and rent | `src/realty/catalogue.ts`, `src/realty/portfolio.ts` |
| Businesses you own (lease, takings, running costs; about 13 h to pay back at normal staff, like rent) | `src/business/firms.ts` |
| Bail, court fines, settling up at the front counter | `src/progress/record.ts` |
| Bungs, Kerrigan's paperwork and favours, what you owe crew who bail you out | `src/progress/cops.ts` |
| Casino | `src/property/casino.ts` |
| Dealing: bulk prices, deals a lot, street prices, table costs, grow link | `DRUG_DEFS`, `TABLES`, `GROW_PER_BULK` in `src/business/dealing.ts` |
| Clothes tiers and stats, outfit buffs, jewellery XP bonus | `src/items/gearBonus.ts` (`XP_BONUS_CAP` 30%) |
| Jobs: pay, heat, standing, boards and chains | `jobPay`, `jobHeat`, `TIERS` in `src/jobs/jobs.ts`; chains in `src/jobs/contacts.ts` |
| The Arches fight club: ladder purses £150–£800 (buy-in 20%), title £3,000 and the belt, defences £1,000 + £400 each up to £5,000 every 3 nights (a night is 10 minutes of play) | `LADDER`, `CHAMPION`, `DEFENCE_*`, `NIGHT_SECONDS` in `src/fightclub/club.ts` |
| Cab fares (on the meter: £3.60 flag fall, £2.40 a mile, £5 minimum; about £5–£19 across town) | `CAB_FLAG`, `CAB_PER_MILE`, `CAB_MIN` in `src/ui/hub.ts`; distance `cabMiles` (`MAP_PER_MILE`, `ROAD_FACTOR`) in `src/map/worldMap.ts` |

## Police

`policeCosts` in `tools/economy/model.ts`, checked by `tests/economy.test.ts`:

- a first slip (one mugging, first arrest, level 1) costs less in bail than the Gaffer pays;
- the bail cap at any level is under a tenth of what the story and the towns pay;
- the court fine for a night in the cells is always less money than the bail;
- a bung at full heat with three officers is no dearer than the level-1 bail cap.
