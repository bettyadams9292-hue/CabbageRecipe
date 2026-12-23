# World rebuild, stage 11: final report

23 December 2026. The town's roads, plots, ground and parks are built and checked. It is not finished as art: a school, a
church and more kinds of building still need models. What is untested or incomplete is listed below.

## Inspected
- The old world, its code and what gameplay needs from it: `1-audit.md`.
- All 917 library models: sizes and doors measured, buildings and street pieces looked at: `2-assets.md`.
- The finished town: from the air in every district, on foot on the 54 game streets, and by the checks below.

## Redesigned
- The street network: 308 streets and 480 junctions. The 54 game streets kept their names and contents, and were moved to fit.
- Land use: every property has a plot, an address, a building line and boundaries. 7,160 properties in 14 kinds of neighbourhood.
- Back gardens, yards and back lanes, scaled to the house. Spare land is planted, parked on or worked.
- The south city, the works yards, the canal side and the fields round the town.

## Implemented
| | |
|---|---:|
| Properties / addresses | 7,160 / 7,397 |
| Walls, fences and hedges / gates | 38,424 / 6,572 |
| Garden, park and yard objects | 51,820 |
| Street lamps / street name signs | 1,824 / 331 |
| Parked cars | 2,535 |
| Bus stops / zebra crossings | 99 / 13 |

Also: kerbs, drains, road markings, double yellows on the main and shopping roads, parks, pitches, allotments, a churchyard,
car parks, container yards, a quay, long grass and scrub, moving traffic on the left, and the distant town out to the haze.

## Systems changed
- **Plan** (`Tools/Town/`): draws the whole town, checks it, and refuses to export if anything is wrong.
- **Town** (`Scripts/Game/Town/`): builds it in 64 m squares round the player.
- **Traffic** (`Scripts/Game/Traffic/`): lanes come from the plan; cars avoid parked cars and give way.
- **Street builder**: walled yards behind, joins to the town's roads, setts instead of a bare brown strip on the quays.
- **People**: each person is drawn as one mesh instead of about a dozen. They look the same.
- **Model import**: every heavy model now has lower-detail versions for distance. The code for this existed but had never been
  run on the models. The source FBX files were not changed.
- **Town check** (new, `Hard Graft > Town > Check the town`): 17 checks and a report. Click a finding to go there. It changes nothing.

## Assets reused
Every building, vehicle, tree and piece of street furniture comes from the library, except a drawn works unit and shed.
The town uses 30 building types and 62 garden, park and yard models. Fences and walls are made to length with generated textures.

## Assets needing repair
The faults are listed in `2-assets.md`. The main ones: smeared porches on both interwar semis, a torn canopy (2xcqk4jv), house
i8oy5h58 with debris attached, and no sound plain timber fence. Models still wanted: `../BUILDINGS_WANTED.md`.

## Tested
| Check | Result |
|---|---|
| Plan export | 0 problems |
| Town check in Unity | 17 of 17 clear. A fault of each kind was planted first, and all 17 were caught |
| Arrivals on the 54 game streets | none in the road, nothing left standing on a crossing road, no pavement shut |
| Traffic, five areas, 4 minutes each | 316 km, no car touched another, 4 waits over 45 s, 4 jams the game had to break |
| Traffic lanes | 3,633; 30 clip a kerb (worst 0.91 m); 9 are tighter than a car can turn |
| Controls, HUD, menus, map, phone, bag | all passed on the rerun |
| People walking and crossing | 6 of 6 on their own |

Three checks failed along the way and did not repeat:
- The camera came back 1.1 degrees off after closing the bag, once in 14 openings and closings of a screen.
- Nobody was walking in the city, because street thugs had started a fight and people had fled.
- Nobody was seen walking on the estate, once, straight after the menu tests. The cause was not found.

### Speed
Frames a second in the Unity editor, RTX 3050, 1920 x 1080. No standalone build was measured.

| View | Before | Now |
|---|---:|---:|
| Estate, eye level | 38 | 54 |
| Hollins houses, eye level | 35 | 54 |
| High street, eye level | 35 | 59 |
| Town centre, eye level | 30 | 53 |
| Over the rooftops | 34 | 56 |

## Incomplete
- **School and church**: the school uses office models and there is no church building, until models arrive.
- **Corners**: the 30 lanes above still cut a kerb slightly.
- **Five greens** are sealed in behind houses. They are planted as small woods, with no way in.
- **Not photographed up close**: the security post and the bike stand.
- **Seen and not fixed**: a doubled sign on one bank front, one bus shelter hard against a shopfront, wide zigzags at the zebras.
- **Clothes**: cuffs and hems are ragged up close and some trouser stripes are blotchy. Pictures from before the speed work show the same.
- **Not tested**: a fight in the road, saves carried over from before the rebuild, and a standalone build.
- **Indoors**: the camera and the dark home room still have faults from before the rebuild.
- **Game features not yet moved from the web game**: some phone apps, crew, training, tutorials, save slots, character creator, sound.

## Limits
- The town builds round the player, so arriving somewhere new takes a few seconds: 4.8 s in the editor for a 200 m circle.
- Past about 400 m the town is simple blocks, and haze hides everything beyond 700 m.
- A change to how models are processed needs `LibraryModels.GetVersion` raised. Unity then imports all 889 again, 10 to 15 minutes.
