# Handover: Hard Graft 3D

Written 23 December 2026, when work stopped part-way through the "Living City" polish. Updated 24 December: the five things in
"Start here" are done. The project compiles and has been play-tested since.

## 1. Set up

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once. One model (`houses1.fbx`, 189 MB) is stored that way.
2. Install Unity **6000.7.1f1** through Unity Hub, in its default folder. Another version will try to convert the project.
3. Clone to a short path. Some files have names 200 characters long and Windows stops at 260:

       git config --global core.longpaths true
       git clone https://github.com/bettyadams9292-hue/CabbageRecipe.git C:\HardGraft

   Expect more than 8 GB. Allow at least 40 GB free, as Unity builds its own copy of every model.
4. Add the folder in Unity Hub and open it. The first opening imports about 900 models and can take a long time. Let it finish.
5. If Unity says you have no access to the linked cloud project, carry on without it. The game doesn't use Unity's cloud.
6. Open `Assets/HardGraft/Scenes/Brack.unity` and press Play. The town isn't in the scene file: it is built round the
   player when the game runs, so the scene looks nearly empty until then.

To see part of the town without playing: move the Scene view there, then **Hard Graft > Town > Build round the scene view**.

For the command-line tools you also need Node (26 was used here) and Git Bash.

### Controls
| | |
|---|---|
| Move / run | WASD or arrows / double-tap |
| Use, open, talk | E |
| Light and heavy punch | J, I |
| Light and heavy kick | K, L |
| Grab, dodge, jump, swap style | U, Shift, C, Tab |
| Hotbar | 1 to 4 |
| Phone, bag, map, character, crew | P, B, M, H, G |
| Swap shoulder, zoom | middle mouse, Z |
| Free the mouse | hold Left Alt |
| Back or pause | Esc |
| Show why controls are off | F9 |

## 2. Start here

The five things left on 23 December were done on 24 December, tested in Unity:

1. **Park benches: people sit on them.** They were also floating at standing height: the step that lowers the hips was never moved
   over from the web game. `Mocap.ActivityClipPose` now brings them down till their feet reach the ground.
2. **Check the town: 27 of 27 clean.**
3. **The four bus stops with no route are gone** (99 stops are now 95). Each was on the way to a junction no bus can get through.
   They are listed as `NO_BUS` in `Tools/Town/street.mjs`. Nothing else in the plan moved.
4. **Traffic in the west: nothing touches a parked car.** But see the jam below.
5. **Bollards, shelters and the Kingsway entrance have been looked at** in the running game, two or so of each. They look right.

Next:

- **A traffic jam near (-1145, -80).** In the west traffic test 11 cars waited over 45 seconds and 7 jams had to be broken up.
- People on benches perch towards the front of the seat. The distance is the 0.15 in `TownSpot.Near`, `Walkway.cs`.
- The rest of the full test pass (section 5), a standalone build and the final report.

New menu items: **Hard Graft > Tests > Play test** (three of them), **Hard Graft > Traffic > Soak the west side** and
**Explain missed bus stops**.

## 3. The brief

The owner's instructions are in `Docs/directives/`, word for word. The live one is **`living-city.md`**. In short: the original
game's rules, text, numbers and identity never change; the world must look like a real British town at human scale;
"it compiles" is not proof, so check in the running game; and never use assets with unclear licences.

### Where each part stands
| Living City part | State |
|---|---|
| Human scale | Done. Sizes and the reasons: `living-city/2-scale.md`. Checked automatically |
| Materials | Done for ground and garden walls: `living-city/3-materials.md`. House brick, render and roofs still have little variety |
| Road endings and bollards | Done. 66 street ends: 47 turning heads, 7 yard lanes, 7 footpaths, 5 main roads at the map edge |
| Litter, graffiti, wear by district | Done |
| Gates and doors | Done and play-tested. 6,564 gates open, shut or are bolted. House doors can be knocked at, shops say "Locked" |
| Bins, garages, postboxes | Done and play-tested. They give a line of text only, and never items or money |
| Losing control in fights | Fixed. 600 simulated fights and the in-game fight test, none stuck |
| Bus stops | People queue, buses stop, people get on and off. Play-tested |
| Pedestrians | Window shopping, going into shops, walking in parks. Nobody walks sideways (0 of 2,806 samples) |
| Sitting on park benches | Done and play-tested |
| Weather and light | Done: fine, broken, overcast, drizzle, rain, mist; wet roads, lit lamps and headlights. The look of wet roads underfoot needs one more check |
| Full test pass and final report | **Not done** |

### Left to do from the brief
- Dogs: there is no dog model. Add one to `BUILDINGS_WANTED.md` or find one with a clear licence.
- Park entrances are open gateways with a bollard. None has a gate.
- More variety in house brick, render and roofs.
- The full test pass (section 5), a standalone build, and the final report. `living-city/1-audit.md` was never written.

## 4. The rest of the game

### Not yet moved from the web game
- Phone: messages, jobs, cabs, CaliStore, GraftWiki.
- Training ground, gyms, style gyms, mini-games, fight club, sparring, tutorials.
- Crew hiring and orders, companions, jobs, activities.
- Mugging, dealing, duels, street events, rumours, running businesses.
- Buying property, workshop, barber, tattoo. Cooking and home activities.
- Metro, taxis and other travel.
- Character creator from the menu, save slots and backups.
- Recorded sound and radio. The few sounds now are made in code (`StreetSounds`).

`departments/1-features.md` lists every web module and its Unity file. It dates from 22 December and is out of date in places:
several screens it calls missing were added since. `port/PORTING.md` says how to move a system over. You need the web game's own
source for that; it is not in this repo.

### Known faults
- Indoors: the home room is very dark, sky shows above its walls, and the camera is awkward in small rooms.
- 30 traffic lanes clip a kerb slightly, and 9 are tighter than a car can turn.
- Five greens are sealed behind houses with no way in.
- One bank front has its sign twice. One bus shelter stands hard against a shopfront. Zebra zigzags are too wide.
- The villas' front railings look melted, and the tall conifers have pale edges.
- The school uses office models, and there is no church. Models wanted, with prompts: `BUILDINGS_WANTED.md`.
- Clothes: ragged cuffs and hems up close.
- Once, on the estate, almost nobody walked for 8 seconds. Never repeated, cause unknown.
- Not tested: a fight in the road, saves from before the town was rebuilt, and any standalone build.
- **The web game has the fight lock-up too.** The cause is in its `Fighter.ts`, around lines 188, 439 to 443 and 492. Compare `Sim/Fighter.cs` here.

Older faults and their causes: `recovery/FAULTS.md`. The town rebuild's own report: `world/11-report.md`.

## 5. Testing

| What | How | Last result |
|---|---|---|
| Compiles | `node Tools/check.mjs` (after Unity has opened the project once) | OK on the final code |
| Town plan | `node Tools/Town/export.mjs`, faults in `Logs/town/plan-check.md` | 0 faults on the final plan |
| Town in Unity | **Hard Graft > Town > Check the town**, report in `Logs/town/qa.md` | 27 of 27 clean on 24 December |
| Fights | **Hard Graft > Fighting > Check control always comes back** | 0 of 600 stuck |
| Speed | **Hard Graft > Validation > Measure performance** | Below. Before the park people and new furniture |
| The game itself | `RecoveryCheck`, below | "living", "weather" and "combat": 26 of 26 on 24 December |

Frames a second in the editor, 1920 x 1080, RTX 3050: estate 64, Hollins 63, high street 66, town centre 65, rooftops 58.

`RecoveryCheck` plays the game with its own keyboard, mouse and test saves, then writes a report and pictures. Run it from
**Hard Graft > Tests**. Reports go to `Logs/recovery/`. To run other parts, add a menu item in
`Scripts/Editor/Validation/HandoverTools.cs`.

All its parts are `input,combat,people,light,hours,layout,streets,living,weather,fittings`. It is finished when `report.txt` ends with `END`.
Leave the keyboard and mouse alone while it runs. The full set has not been run since the Living City work began.

## 6. How it fits together

| Where | What |
|---|---|
| `Tools/Town/*.mjs` | Draws the whole town: streets, plots, gardens, parks, furniture. Writes `Resources/World/town.bytes` |
| `Assets/HardGraft/Scripts/Sim` | Fighting rules, straight from the web game. No Unity code |
| `Scripts/Game/Town` | Builds the town round the player in 64 m squares |
| `Scripts/Game/Streets` | The 54 streets where the game happens |
| `Scripts/Game/People`, `Traffic` | Pedestrians; cars and buses |
| `Scripts/Game/Core` | Clock, weather, saves, control modes |
| `Scripts/Game/Areas` | Encounters, loot, doors and prompts |
| `Assets/HardGraft/Library` | The models, with their textures |

- One unit is a metre, +Z is north, +X is east. Pavements are at height 0 and roads at -0.12.
- **Changing the town:** edit `Tools/Town/`, run `node Tools/Town/export.mjs`, go back to Unity and let it import. If you change what
  the exporter writes, change `TownData.Read` in the same order, or the town won't load. This was last done for park paths.
- **Changing code:** edit the scripts normally. `Tools/land.sh`, `built.sh`, `book.mjs` and the `Drafts/` folder were for several
  people sharing one Unity. You can ignore them.
- Don't let scripts recompile while the game is playing.
- New world layers and game systems are found by themselves if they implement `IWorldLayer` or extend `GameSystem`.
- `ARCHITECTURE.md` has the standards and speed budget. Its departments and approval gate are history.

## 7. Not in this repo

- **The web game's source.** The porting tools expect it. Point them at your copy with the `WEB` or `HARD_GRAFT_WEB` environment
  variable. Not needed to open, play or change the Unity game.
- **The original model downloads** (`HARD_GRAFT_ASSETS`). Everything imported so far is here. To import new models, change `SourceRoot`
  in `Scripts/Editor/AssetLibraryImporter.cs` to your folder.
- **Test reports and pictures** (`Logs/`). Run the tests to make your own.
- **The aerial photo** `ARCHITECTURE.md` points to. It guided the street layout, which is finished.

## 8. Working together

Everything goes to `main`. Pull before you start and push when something works. Scenes and `town.bytes` can't be merged, so agree who
is changing the town plan or a scene before you both do.
