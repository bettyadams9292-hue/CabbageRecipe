# Department 4: Environment, streetscape and visual quality

**Objective.** Every street, garden and open space in Brack dressed by rules from the town map, with models at real
size from the asset library, clean ground materials, and north-east England light by the game's clock and weather.

**Owns.** `Scripts/Game/Streetscape/` (new), `Streets/StreetFeatures.cs`, `StreetGround`, `BrackDressing.cs`,
`HGAssetLibrary` + `Scripts/Editor/AssetLibraryImporter.cs`, `Tools/Assets/*`, ground materials, sky, lighting, post.

## 1. Asset library (done)
- 888 Sloyd models imported (`Assets/HardGraft/Library`, gitignored) → `Resources/HGAssetLibrary.asset`: 918 entries
  (models + extra roles), 331 roles. Rerun: menu *Hard Graft/Assets/Import Everything* then *Rebuild Library*.
- Data: `Tools/Assets/roles.txt` (rules), `overrides.txt` (per-model yaw/size/usable from contact sheets),
  `catalogue.md` (generated: usable models per role with sizes), `README.md` (formats).
- Reference sizes follow Docs/ARCHITECTURE.md: person 1.75, doors 2.0, residential lamp 6.0 (main-road lamps: spawn
  with `fit` 8/6), wheelie bin 1.07, semi pair ridge 9.0 (6.6 m a half), terrace 8.5–9.5 (4.4–5.6 m a house).
- Fixes (round 2): CityBus scaled so its body is 2.55 m wide (2.86 over mirrors) → 7.5 m long, 2.5 m tall (the
  model is stubby; no proportions give 11.5 m and 2.55 m both). WineBottle r2dgkp0d is modelled lying down and the
  library has no pitch, so it is `litter.bottle_wine`, 0.30 m long, lying. Exit sign cj9173zp (flat) unusable:
  use jyahbdzi. ParkBench v61xpxen 1.60 × 0.93 × 0.88 (tall cast-iron ends). BrickTownhouse 9s4qsjg5 and Shrub
  3renrfqr unusable (stray fragments): use rx8tv15v / lfdzx988.
- Contact sheets (scratchpad `sheets/yaw_*.png`, `scale_*.png`) checked every world and interior model's front and
  scale next to a 1.8 m capsule and 6.5 m pole.

## Decisions
- One scale per model; per-use size differences (main-road lamps) go through `HGAssetLibrary.Spawn(fit)`.
- No pitch in the library contract: models modelled lying down are either used lying (litter) or unusable.

## Next
2. Ground materials. 3. Streetscape layer. 4. Light and look.
