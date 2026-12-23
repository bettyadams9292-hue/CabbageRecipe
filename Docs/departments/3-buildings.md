# Department 3: UK architecture and buildings

## Objective
British buildings at real scale on the game's streets and, once the user approves the 2D plan, on the town's plots.
Rows read as rows (joined party walls, one style per row), each house varies (door, windows, condition), backs and
sides are finished because players walk round them, and everything fits the performance budget.

## Files
- `Scripts/Game/Streets/StreetBuilder.cs`, `StreetDoors.cs`, `DoorTable.cs`, `OwnedMeshes.cs` – the game's twenty
  streets (library models along each side).
- `Tools/Assets/doors.txt` → copied to `Resources/Data/doors.txt` – each library building's own door(s).
- `Scripts/Game/Buildings/` – code-built buildings: `PartMesh` (one mesh per row, a submesh per material, UVs in
  metres), `BuildingMaterials` (shared generated textures: brick, slate, tile, stone, render), `Facade` (walls with real
  openings and joinery), `TerraceBuilder` (Victorian, Edwardian, post-war terraces), `BuildingCatalogue` (kinds tagged
  for the planners), `TestStreet` (hand-made plots for pictures; not the town).

## Done
- **Doors (user complaint).** I measured every usable facade/building model's own door from orthographic front renders
  with a 0.5 m grid (pictures: scratchpad/streets/doors_*.png). The figures scale with the model if Dept 4 rescales
  it. On a street, the building that holds each game exit is chosen, mirrored, slid and at most 15% narrowed so its own
  door stands on the exit. Signage models are never mirrored. Only buildings with no door get a frameless door part,
  never a holed one. Checked: all 40 door exits rendered at eye level (scratchpad/buildings/door_*.png, recheck_*.png).
- Narrow runs become gated ginnels instead of blank blocks. Short garage runs become brick lock-ups. The car park is
  built in code with a stair core. Bank front and cash machines are no longer built at the world origin.
- Performance: no StaticBatchingUtility.Combine (it copied every model's vertices per street). Generated meshes are
  owned and destroyed with their street, with a sweep for streets destroyed before they were ever active. Street
  furniture goes on the Props layer.

## Findings and sources
Consulted from my own knowledge, not fetched (no browsing in this session). Each one decides something in the code.
- Victorian by-law terraces, about 1875–1900: 4.5–5.5 m frontage, two storeys, about 8 m main range, a narrower
  two-storey rear offshoot paired back to back with the neighbour's, yards to a back lane. Doors often paired across
  the party wall. Slate roofs with stacks on the party walls; sliding sashes; single-storey canted bays from the
  1880s. Sources: S. Muthesius, *The English Terraced House* (Yale, 1982); Historic England, *Domestic 2: Town Houses*
  (selection guide, 2017).
- Tyneside: the same streets carry Tyneside flats (two front doors side by side per frontage). This is not built yet.
- Edwardian, 1900–14: wider frontages, front gardens behind low walls, two-storey bays, red brick with stone or
  painted dressings.
- Post-war council houses, 1945–65: plain brick, concrete tiles, wide steel or timber casements (most replaced by
  uPVC), a flat concrete canopy over the door, open front gardens. Source: the Dudley Report (*Design of Dwellings*,
  1944) and the Parker Morris standards (1961) for sizes.

## Decisions
- Rows are code-built so they join properly and fit their plots exactly. Library houses don't share heights, roof
  pitches or party walls, so they can't make a continuous terrace. They remain the quality reference and stay in use
  on the game's streets.
- Each row is one mesh (a draw call per material), plus a box-and-roof far version (LODGroup) and box colliders.

## Tests and results
- Doors: rendered and inspected (see Done).
- Terrace builder: compiles (check.mjs). Rendering the test street waits on landing: the land is held for Dept 8's
  before/after performance measurement.

## Problems and dependencies
- Dept 8 decides between the SRP batcher and the GPU Resident Drawer and measures before and after.
- Dept 2: the approved plan's plots (era, frontage, row ids) are the input. Nothing is placed on the town map until
  the user approves the plan.

## Next
1. Land, render the test street (eye level and air), fix what's wrong.
2. Interwar semis (hips, two-storey bays, side access, driveways). Shop parade with flats over. Post-war semis.
3. Tyneside flats, back lanes with yard doors. Then detached houses, flats, pubs, sheds with yards, and civic
   buildings.
