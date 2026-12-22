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

## 2. Ground materials (done, first pass)
- `Scripts/Editor/GroundTextureGenerator.cs`: menu *Hard Graft/Streetscape/Generate Ground Materials* (about 1 min)
  writes `Assets/HardGraft/Streetscape/Ground/Textures/*` and `Streetscape/Resources/Ground/<Surface>.mat`. All procedural
  (tiling value + cellular noise), deterministic, no downloaded art.
- Surfaces (`GroundMaterials.Surface`): Tarmac (2 m fine repeat, aggregate chips in dark binder), Flags (600 mm,
  8 × 8 = 4.8 m, 2048 px, joints, bevels, odd cracked/stained flag), BlockPaving (200 × 100 stretcher bond, muted
  brindle), Kerb (915 mm units), Setts (100 × 200 granite courses, mossy joints), Grass (olive mix, straw, clover,
  small bare patches), Soil, Gravel, Concrete (4 m saw-cut bays, broom finish).
- Repetition: each has a grey "macro" map in URP Lit's detail slot (`_DETAIL_MULX2`, linear) at 29–41 m with low
  noise, repairs (tarmac: rectangular patches with sealed edges), cracks, oil and gum stains, damp patches.
- **Contract for Dept 2 (and anyone meshing ground):** `GroundMaterials.Get(Surface)`; UV0 = world metres on the
  ground (x east, y north); kerbs: u along the kerb, v across the top / up the face (−0.12…0). The material scales
  itself. `GroundMaterials` also installs itself into `StreetGround` (tile 1) before the scene loads, so the game's
  own streets get flags, kerbs, setts, concrete yards and grass gardens.
- Checked: test street rendered at eye level, across the kerb, and from 40 m, dry and wet (scratchpad
  `streetscape/ground_*.png`). Wet here is only a smoothness/darkening test; the real wet look comes with weather (4).

## Decisions
- One scale per model; per-use size differences (main-road lamps) go through `HGAssetLibrary.Spawn(fit)`.
- No pitch in the library contract: models modelled lying down are either used lying (litter) or unusable.

## Next
2. Ground materials. 3. Streetscape layer. 4. Light and look.
