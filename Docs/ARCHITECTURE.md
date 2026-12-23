# Hard Graft in Unity: shared architecture

The Project Director (main session) owns this file, `Scripts/Game/World/WorldContracts.cs`, `GameSystems.cs`, the scene
and every commit. The user's directive: eight departments, one coherent UK world, the soul of the original kept.

**What wins when things disagree:** the original game's rules, numbers, text, story, UI and street order come from its
repo unchanged. The 3D world around them (roads, houses, people, traffic) is designed properly, to look like the real
north-east of England. The map's layout model is the user's aerial photo ("this is how the map should be laid out"):
`C:\Users\Derek\.claude\projects\C--Users-Derek-HardGraft\0ecf963f-dabb-4d9f-b727-0b5af6f6e96c\tool-results\image-403f55c3d40ccf59ba5673f160b8fb0e695ac0aa78505e6155265ca62a0b5af1.webp`
(pattern only; never its real street or business names).

**Town planning (user's directive, Docs/directives/agent-2-urban-planning.md):** Department 2 is the authority on spatial
organisation: streets, blocks, plots, building lines, and WHICH building types and eras go where and beside what.
Department 3 makes the buildings and their catalogue, and picks a compatible one for each plot by those rules. The
character reference is Wallsend and its later neighbourhoods; the layout pattern is the user's aerial photo. Both are
references for urban DNA: street, district and business names stay the game's own.

**GATE (user's directive, Docs/directives/town-redesign.md):** plan v1 is rejected for its circular estates and generic
geometry. Nobody builds the town's roads, plots, buildings, streetscape or traffic into the real map until the USER has
approved a revised 2D master plan. Departments 3, 4, 6, 7 and 8 keep working on their systems against small test maps
and the current world. The Director passes the plan to the user; no agent's or Director's opinion counts as approval.

## Standards
- Unity 6000.7.1f1, URP, C# 9. UI Toolkit. Assemblies: HardGraft.Sim (no engine), .Anim, .Game, .Editor.
- 1 unit = 1 m, Y up, +Z north, +X east. Pavement y 0, carriageway y −0.12 (12 cm kerb). Drive on the LEFT.
- Scale: person 1.75, door 0.84 × 2.0, storey 2.7, terrace house 4.5–5.5 wide × 8–9 deep, semi 6.5–7.5 wide, parking bay
  2.0 × 5.5, lamp 5–6 m (main road 8), wheelie bin 1.07. Carriageways: main 7.3–10, avenue 6.7–7.3, residential
  5–5.5, close 4.8, back lane 3–3.7. Pavement 1.8–2.0, shops 3+. Junction radii 4–6, main 8–10.
- Folders: `Scripts/Game/<Department folder>`, data in `Resources/Data`, generated assets in `Assets/HardGraft/<Dept>`.
  Models come from the library by role (`HGAssetLibrary`), never by path.
- Everything generated is deterministic: seed from the map version + ids, never time or global Random.
- Frame budget, 60 fps at 1080p on this machine: sim+game 4 ms, people 2, traffic 1.5, streaming 2, rendering the
  rest; ≤ 2,500 draw calls, no garbage per frame. Generate once and pool; no Update on props.
- Movement: the simulation is the ONLY thing that moves or turns a fighter. The view only draws it.

## The data flow
`Town.Map` (ITownMap, Dept 2) → plots → buildings (3) → streetscape (4); walk graph → people (6); lanes → cars (7).
World content is `IWorldLayer` cells, loaded by the streamer (8). Cars and people see each other through
`Movers.Field` (8 provides, 5/6/7 report). Gameplay plugs in as `GameSystem` (see GameSystems.cs). The game's own
twenty streets (LevelData + StreetBuilder) are real roads in the map (`RoadEdge.street`), placed through `StreetPoint`.
Until Dept 2 lands the map, build and test against a small hand-made ITownMap in your own test code.

### Using Movers.Field (people, cars, player)
Ids come from `MoverIds.New()`, one per thing, `MoverIds.Player` for the player; never Fighter.id. Report every step,
Remove(id) when pooled or destroyed. Near() measures centre to centre on the ground, nearest first, and includes you;
if the array is too small you get the nearest. Add a long vehicle's length to your radius. In edit mode Field is null:
make a `new MoverField()` for tests.

### Writing an IWorldLayer (roads, buildings, streetscape, parked cars)
A plain class with a plain constructor is found by itself. Cells are 64 m and the RectInt is in METRES (west, south, 64,
64). A thing belongs to the cell where `Cells.Owns(cell, anchor)` (not Bounds.Contains); seed with `Cells.Seed(cell,
salt)`. The parent is at the world origin. Yield null between pieces of 0.5 ms or less, `CellStreamer.NextFrame` to
wait a frame. In a cell, lower Order finishes first; neighbours may not exist yet. Unload(cell) takes back what you pool.
Edit-mode pictures: `WorldStreaming.BuildAround(point, within)` then `ClearPreview()` (needs Town.Map).
`CellDigest.Of(root)` tells whether two builds came out the same.

## Who owns what (nobody else edits it)
| # | Department | Files |
|---|---|---|
| 1 | Original game & gameplay | Areas/, Core/, Money/, Crime/, Business/, Jobs/, Training/, Shell/, UI/ (+ Assets/HardGraft/UI), Interiors/, GameSession, LevelData, Hud, Sim/ combat rules & AI, Tools/Export (gameplay), Tools/Parity |
| 2 | Roads & planning | Roads/ (new), BrackWorld.cs, Resources/World, Tools/Export/{exportBrack,layStreets,cleanBrack} |
| 3 | Buildings | Buildings/ (new), Streets/StreetBuilder, StreetDoors, DoorTable, Tools/Assets/doors.txt |
| 4 | Streetscape & visuals | Streetscape/ (new), Streets/StreetFeatures, StreetGround, BrackDressing.cs, HGAssetLibrary + Editor importers, Tools/Assets, sky/lighting/post, ground materials |
| 5 | Player, animation, camera, character bodies | FightWorld, CameraRig, PlayerInput, HumanRigView, FighterView, Anim/, Look/, Sim movement (locomotion, turning) with the parity harness kept green |
| 6 | People | People/, TownFolk, CharacterLibrary |
| 7 | Vehicles | Traffic/ (new) |
| 8 | Tech, streaming, validation | World/ except the contracts, Validation/ (new), Editor/Validation, quality settings (via the Director) |
Sim/ is shared by 1 (rules) and 5 (movement): 5 edits only movement, turning and separation; tell each other first.

## Booking Play Mode

One session uses Unity at a time: Play Mode, editor tests, screenshots, model re-imports and `AssetDatabase.Refresh()`.
Use the tool, never the file `Temp/hg-play.txt` by hand:

- `node Tools/book.mjs take 8 "baseline runs"` (your department's number). Exit 4 means someone else has it: wait.
- `node Tools/book.mjs keep 8` at least every 3 minutes, and after every compile. A booking lapses 5 minutes after its
  last refresh. If this fails, the booking is no longer yours: stop, and don't use the results.
- `node Tools/book.mjs free 8` when you're out of play. It never removes someone else's booking.

When the reason starts with "measuring", or Department 8 holds the booking at all, nobody runs heavy work outside Unity either (soaks, renders, big scripts): it
slows the machine and spoils the frame times. Check with `node Tools/book.mjs who`.

Code that books from inside Unity follows the same rules: check whose it is before writing or deleting. While Unity is
booked `check.mjs --land` refuses. Script reloads and a deleted booking have already spoiled three measurements.

## Performance budget (60 fps on this PC's RTX 3050, 6 GB)

16.7 ms a frame in all: GPU 12, main thread 10, all scripts 4. At most 5 million triangles and 2,500 draw calls in view,
3 GB of graphics memory. Every model over 2,000 triangles needs levels of detail; anything that makes a mesh at runtime
destroys it when its street or cell unloads.

## Working method
1. **Draft, check, land.** Write new and changed files under `Drafts/<name>/`, mirroring the project
   (`Drafts/roads/Assets/HardGraft/Scripts/Game/Roads/RoadMap.cs`). `node Tools/check.mjs <name>` compiles the whole
   game with your drafts in about 7 seconds, outside Unity. `node Tools/check.mjs <name> --land` moves them into Assets
   only if that passes. Never write half-finished code into Assets: it stops everyone, and the user, playing.
   Names: gameplay, roads, buildings, streetscape, player, people, traffic, tech.
2. Refresh Unity after landing, once per batch. One editor, one play mode: see Docs/port/BRIEF.md.
3. INVESTIGATE → RESEARCH → DESIGN → IMPLEMENT → TEST → REFINE → DOCUMENT, in slices that each leave the game working.
   Research with real sources and cite them; decide, don't collect links. Don't download files, add packages or copy
   other people's code: ask the Director with name, source and licence.
4. No commits, no scene saves, no edits outside your files. Need something: ask the Director (message "main").
5. Report honestly, using exactly these stages: Implemented · Compiled · Tested · Verified in Play Mode · Visually
   inspected · Integrated. Never claim one that didn't happen.
6. Keep `Docs/departments/<n>-<name>.md` current (objective, done, files, findings with sources, decisions, tests and
   results, problems, dependencies, next). Usage limits can stop you without warning: that file is how work survives.
7. After finishing a slice, carry on to the next weakness in your department.
