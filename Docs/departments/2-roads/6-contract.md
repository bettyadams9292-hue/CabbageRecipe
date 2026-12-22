# D6 · Integration contract (WorldContracts.cs, ITownMap + ITownFabric)

Department 2 provides (read-only, `Town.Map`, also `ITownFabric` on the same object):
- **Roads**: nodes (kind, outline with rounded kerbs, reason for every End), edges (class, centre line trimmed to the
  junction mouth, width, paveL/paveR, speed, priority at each end, KerbRuns for parking/yellows/dropped kerbs/bus stop,
  `street` = game level id).
- **Lanes** (Dept 7): left-hand lane centre lines 1/4 of the carriageway in from each kerb, turns through junctions as
  separate lanes with `yieldTo` from the priority rules, one-way respected.
- **Walks** (Dept 6): pavement centre lines both sides, footpaths, crossings at junction mouths (dropped kerbs) and
  zebras (flag), joined at WalkNodes.
- **Plots** (Dept 3): outline (front-left first, clockwise), front point at the back of the pavement, facing, width,
  depth, setback (building line), row + index, number (odd one side, even the other), corner, driveway, backLane,
  era, frontage, use, block, profile, seed.
- **Blocks / Profiles** (Dept 3, 4): UrbanBlock outlines and their plots; NeighbourhoodProfile per id.
- **OpenLand** (Dept 4): greens, parks, squares, car parks, pitches, verges, tree belts, riverbank — each with kind.
- **Zones**: outline, profile character, ways in (point + facing) for district signs (Dept 4).

Department 3 provides back: per `PlotUse × Era × Frontage` a list of catalogue models with frontage width range and depth,
so plots can be cut to sizes that exist (until then plots use the profile ranges). Department 4: ground materials into
the slots on `RoadMeshes` (carriageway, footway, kerb, marking, verge). Department 7/6: no data back; report problems
with node/edge ids. Department 8: streams `IWorldLayer` cells; RoadMeshes is built per cell from `Town.Map`.
