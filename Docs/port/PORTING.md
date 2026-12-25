# Hard Graft: web game → Unity, everything

The rule: **identical to the repo** (`Desktop/HardGraft/street-fight-uk`). The only intended difference is the 3D open
world with a camera over your shoulder. Numbers, rules, text, prices, odds, layouts, keys and flow all come from the
TypeScript; nothing is re-imagined. Looks come from the asset library (HARD_GRAFT_ASSETS) and the game's own art.

**One exception: the final boss is Micky W, not Victor Hale (Leeko, 25 December 2026).** See "The final boss" in
`Docs/HANDOVER.md` before porting or finishing the boss fights.

## How a system is ported
1. Read the TypeScript and the repo's tests for it (`tests/*.test.ts`): they say exactly how it behaves.
2. Export its data tables to `Resources/Data/*.json` with a `Tools/Export/*.mts` script. Never retype data by hand.
3. Port the logic to C# with the same names and structure, and a comment naming the file it came from.
4. Plug it in as a `GameSystem` (GameSystems.cs): found by itself, ticked, saved, told about areas, stations, keys.
   Screens open with `Hud.Open(GameScreen)`. No edits to shared files.
5. Prove it: run the same inputs through the TypeScript (`npx tsx`) and the C#, and compare the numbers.
6. Record it in this folder: `Docs/port/<stream>.md`: done (file → file), how it was checked, what's left.

## Streams
| Stream | Covers (src/…) |
|---|---|
| town | roads, junctions, kerbs, markings, zones; map/network, city, world/daylight weather look |
| streets | street sides, doors, signs, stations' and containers' looks; city/*, world/streetTidy, gates |
| core | progress/Progress, world/clock, hours, condition, home/needs, items/*, hotbar, save slots, Settings |
| people | world/Pedestrians, streetFolk, civilians, jobs/*, companions/*, contacts, events, rumours, Mugging, reputation |
| training | training/*, styles, combat parity, fightclub, world/Duels, core/TrainingMode, PracticeScreen |
| crime | Police, heat, policeForce, record, custody, Bail, manhunt, business/* (dealing, basement, firms), robbery |
| money | items/shops, shopTiers, money/*, realty/*, property/*, home/house + placement, workshop, garage, casino, barber, tattoo, jewellery |
| travel | travel/*, MetroController, map screen and routes, streetBikes, parking, taxi |
| look | characters (creator, appearance, clothes, archetype and boss looks), hit effects, telegraphs, ambient clips |
| sound | audio/*, radio/* |
| shell | HUD, title, main menu, creator screen, settings, saves, tutorial/*, phone, every ui/* screen's shared look |
