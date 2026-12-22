# D5 · Procedural town-generation architecture

Data first, deterministic (seed = map version + ids). Files under `Scripts/Game/Roads/` (Department 2).

| Level | Made by | Data | Output |
|---|---|---|---|
| 1 Town | authored | `Resources/World/town_plan.json`: river, rail, main roads & avenues (hand-drawn polylines), greens, neighbourhood polygons with profile ids, the twenty game streets' runs and the side streets | — |
| 2 Neighbourhood | authored + profile | each neighbourhood: profile id, street-pattern seed lines (axis, avenue curves, loop/crescent outlines drawn by hand) | `Zone` |
| 3 Street network | `TownPlanner.Streets` from the pattern: grid (terraces: parallel streets at the profile's block depth, back lanes between), loops/crescents (interwar), estate roads + closes (post-war/late), all snapped to the authored roads | `RoadNode`, `RoadEdge` |
| 4 Blocks | faces of the road graph (planar, lanes included) inside each neighbourhood | `UrbanBlock` |
| 5 Plots | split each block face along its frontage by the profile's plot widths; depth to the block's middle line (or back lane); rows per face | `Plot` (outline, row, number, era, frontage, setback) |
| 6 Buildings | Department 3 reads Plots + Profiles | — |
| 7 Private space | Department 3/4 from plot outline + frontage + setback | — |
| 8 Detail | Department 4 from KerbRuns, OpenLand, plots | — |
| 9 Navigation | `RoadMap`: lanes (left-hand, turns, priority), walk graph (pavements, crossings, footpaths) | `Lane`, `WalkEdge` |
| 10 Validation | `TownValidator` (editor menu + method), plus PNGs | report |

Game streets: each of the twenty is an authored straight run on a main road in strip order (`RoadEdge.street`); their
frontages are built by StreetBuilder; `BrackWorld.StreetPoint`/`Placements` derive from the same data. Side streets
leave their main street at the game's x.

## The town (plan_v1.png)
River along the south with riverside works; railway on embankment north of it (the Metro edge); the long bending main
road runs W→E; the town centre round its middle with High Street, the square and the shopping precinct; the spine road
N–S; garden terraces north of the centre, tight terraces south; interwar crescents and greens north-west; post-war
estates north and east with towers; late suburbs north-east; the dual carriageway on the east edge with the trading
estate beyond; a village green and park north of the centre; green corridors (old waggonways) between pockets.
