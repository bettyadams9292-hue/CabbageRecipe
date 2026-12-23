# World rebuild, stage 1: audit

Checkpoint to go back to: commit `da39e8a`. Read-only inspection, checked against the code; nothing in the world was changed.

## What the town is now
- `BrackWorld.cs` and `BrackDressing.cs` build it from `Resources/World/brack.json`: 672 roads, 6,651 building lots, 54 game streets.
- The game's streets are built by `Streets/StreetBuilder` from level data. Buildings, streets and lamps stream in 64 m cells.
- Houses are placed on lots with no plot, address, garden or boundary behind them. That is why gardens and fences can't line up.

## What gameplay needs from it
Gameplay reaches the town only through `BrackWorld`: `StreetPoint`, `Placements`, `Ready`, `Stream`, `OffRoad`, `IsRoad`,
`PlanSize/PlanRoads/PlanShapes`, `playerStart/encounterSpot` and `PavementLines`. While these keep their meaning, every
street can move by data alone. Users: AreaFrame, AreaRuntime, MoneySystem, Pedestrians, CoreScreens (map), TownFolk,
PerfProbe, RecoveryCheck, WorldStreaming.

## Faults the rebuild must clear
- F14: 16 built things stand on crossing roads, on 10 game streets.
- F15: the pavement is shut on 7 of the 54 game streets.
- No house numbers, plots, gardens, boundaries, driveways or parks as designed places.
- Traffic code exists (`Traffic/`) but nothing feeds it a road network. The richer pedestrian code is still in `Drafts/people`.

## Built already and reusable
`World/WorldContracts.cs` (road, lane, walk, plot and block types), `World/CellStreamer`, `Streetscape/GroundMaterials`
(tarmac, flags, kerb, setts, grass, soil, gravel, concrete), `Traffic/`, and `Drafts/roads-plan` (town skeleton and street rules).

## Not re-tested in this audit
Speed (last frame medians 18-27 ms) and the indoor camera, which fails its own test.
