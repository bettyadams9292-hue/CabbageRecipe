# Progress: The Real World Immersion Project

The brief is `prompt1.md`. Rules on top of it: `CLAUDE.md` (who does what, and how work is saved), work alone, finish one thing before the next,
nothing is "done" until it has been tested in Play mode.

## Checking rule (Leeko, 24 Dec 19:35 and 19:39)
**World production first. No routine gameplay tests and no launching the game after a batch.** Check with: compile and Console, the town
check, and photographs in the editor (Hard Graft > Audit > Photograph the list in the editor, no game). Editor pictures are never
presented as player pictures. Full test only when movement, camera, collision or navigation changes, at a big milestone, or if he asks.
After each batch: pictures to Leeko, local commit, this file, straight on to the next.

## The brief now
**World transformation** (`Docs/prompts/world-transformation.md`, 31 Dec 2026). Start at `Docs/HARD_GRAFT_SOURCE_OF_TRUTH.md`. Check `Docs/CANON.md` before naming or writing anything a player can see. The master directive of 24 Dec still holds under it.
Models: no model goes in without being looked at and judged; how is in `Docs/audit/ASSET-LIBRARY.md`.

**Agents:** Leeko allowed several on 31 Dec 13:01 (memory/LOD, countryside, layout); all of those have finished and none is running. The tree brief (13:27) says one agent, no helpers. Stay on **URP** (his order; the briefs say HDRP). Buildings: `Docs/BUILDING_REGISTER.md`.
Briefs of 31 Dec, whole, in `Docs/directives/`: countryside, vegetation, spatial-logic, tree-realism, pet-shops-and-garages, shops-interiors-dead-ends-rebuild, world-items, enterable-and-burglary-ready.

**The look is set:** `Docs/AESTHETIC_DIRECTIVE.md` (approved 31 Dec 02:51). Hold everything against it.

## Next step
**STOPPED HERE, 1 January 2027, 21:45, at Leeko's request (usage run out). Start from this list next time he says continue. The eight stages are unchanged: this is stage 6, nearly done, then 7, then 8.**
Saved on his PC only, nothing uploaded. Everything below "Done" is in the project and compiles.

*Left in stage 6 (insides):*
- [ ] **Unity froze at 21:37** in the last play test, just after the supermarket's door had been walked through and shut. The loop breaker stopped the game inside the pedestrians' step-round-things code (`CivilianBrain.planDetour`, old code, not changed today), and Unity never came back. Not known whether that code was the cause or only where it happened to be. It had not happened in the other five runs today. Find out first: run the doors test with `home-` in `Logs/recovery/only.txt`, and watch for it in ordinary play.
- [ ] Finish that run: council, modern, villa, Edwardian and Victorian homes all passed (in, searched, up and down the stairs, out); the supermarket's last steps and any homes after it were not reached.
- [ ] **Speed and memory test, whole map tour: due at the end of stage 6, NOT run.** Compare with 1 Jan 04:57: 76 frames a second on average, slowest 52.
- [ ] Butchers' back door (model 1qjlcx68, plots 931, 4319, 4415) blocked by the counter.
- [ ] Narrow flats (ns246, ns247) have no bed.
- [ ] Inside doors: shutting one has not been tried in the running game, only built.
- [ ] Searching: safes stay shut; big things (tellies, bikes, tools) can't be taken, the game has no items for them; nobody notices you doing it.
- [ ] Pubs: hiring teammates isn't wired to the 28 open pubs. Hardware shops: nothing can be bought or used yet.
- [ ] Supermarket tills and front still thin. Home wall pictures still to come. Alarm box missing where a house has no clear wall for it.
- [ ] Gym, jeweller and tattoo parlour are fitted out but no town plot is one yet. Write the list of which shops open.
- [ ] Fire station and bus depot floors are empty until stage 8 gives them engines and buses.
- [ ] Old objects not remade yet: yard trailer and cabin, concrete planter (axej90cx), stone benches (zgd1clbw, hdig1uy1), noticeboard (rwouytxx), pergola (v7gkrdxs), basketball courts (pwr3fxs2), old garages ns013 and ns014 inside, market stall and skip on fight streets.
- [ ] Picture of a fight street with the remade bins: not taken yet.

*Small things left from earlier stages:* 14 stiles can be walked through; brown patch near (1205,-406); parking lines near the Neon Mile garage; pub carpets; grounds of pub.f; Neon Mile and Hale House slow on the first lap; the five `customizer_base` models; stage 5's report.

*Then:* **stage 7**, the whole world district by district, Home Estate first, by day, dusk, night and rain, pictures of each. **Stage 8**, the vehicles with all their customising parts (spoilers, bumpers, tinted windows, bonnets and the rest), a picture of each to Leeko.

**Leeko, 1 Jan 2027, 11:56 to 13:57 (all part of stage 6 unless it says otherwise):**
- **A pub open in every district**, because teammates are hired in pubs. *Made and standing: 28, all with doors, a bar room and a cellar. Twelve buildings in five sorts, own name, own painted sign, wallpaper and carpet that differ. Hiring itself isn't wired to them: that's the original game's pub screen, still to join up.*
- **A hardware chain, SPANNERS**: tools, bolt cutters, mowers, the things a shed has, later used for getting into sheds, for burglary and for mowing the garden. *Three shops made and standing (Home Estate, Trading Estate, by the Neon Mile). Buying and using the tools: not made.*
- **Shop interiors were "5/10 for immersion"**: every one to match the world directive. *Every shop's walls, floor, ceiling, light, stock and clutter done again; the supermarket (Dunne's Stores) opens now. Still thin: the supermarket's tills and front.*
- **Every poster everywhere** to the same standard as the signs. *28 adverts and 3 menus photographed from our own models and printed; on shop walls, pubs, shelters, billboards, Netro. Home pictures still to come.*
- **"Remember not to sway from the world's aesthetic"**: no plain or low poly models. Judge a thing stood in the street in Unity, never from a workshop preview.
- **"One of the pubs is sat around a massive empty grey parking lot"**: twelve pubs and a shop had been stood on the fight streets' ground (land kind `game`), which looks bare in editor pictures and is full of buildings in the game. All moved. **Never build on `game` ground, nor facing it.** Check with the same test before placing anything.

**Leeko, 1 Jan 2027 02:15 to 02:30, the new build site:** it must look still under development: finished streets, half built houses, shells, in real build order and rows, roads and pavements unfinished too. First machines and containers refused ("too low poly, dont look nothing like the ones we are generating"). The standard is now the plant workshop (`Tools/Vehicles/workshop/yard.py`, `digger.py`): same paint, glass, wear and detail as the cars. "same workflow, design and directive for everything that makes up a real new build site, all fencing, barriers, markings, street furniture, it must feel like an actual working living breathing new build site".
  - Machines: digger, telehandler, dumper, roller. Containers: stacked cabins, store, skip, silo, toilet, generator, bowser. Edge: mesh fencing, hoarding, gates, water and chapter barriers, cones, pedestrian walkway. Signs: site board, sales flags, safety board, road signs, speed limit, plot boards, marker paint, spray marks. Street: lamp columns (some bagged, some stumps), gullies, manholes proud, ducts, kerbs bedded. Stock: bricks, blocks, trusses, timber, tiles, insulation, windows, pipes, sand, stone, spoil.
  - Life: washing-down bay, mud on the road, tyre tracks, puddles, cones round an open trench, mixer running, radio at the cabin, lights on in the cabins on winter afternoons. People are Derek's side.

**Leeko, 1 Jan 2027 02:13:** work down the stages until every one is finished, polished and tested; then go straight on to the vehicle list (stage 8) without waiting to be told. Each vehicle as worked out before, and with its customising parts as real fitted pieces: spoilers, bumpers, tinted windows, bonnets and the rest, since players will buy them for their own cars. He still gets a picture of each.

**Running order, put right 31 Dec 19:30 at Leeko's request: "order it in a way that it's efficient and best fitting for world development". It replaces every earlier order. When the PC is on and he says "continue", start at stage 1 and go straight through.**
Why this way round: faults are cleared and speed measured before anything's added; doors come before the buildings that need them; everything that moves the ground happens together, so the planting is made again once; items and furniture come before the rooms they go in; the long look at everything, by day and night, happens once, at the end.
His words, all in `Docs/directives/`: shops-interiors-dead-ends-rebuild, world-items, enterable-and-burglary-ready, pet-shops-and-garages (all 2026-12-31). Counts are from the project's own files.
**Derek's systems, files and GitHub aren't our concern** (Leeko 19:22): he's been told what's needed. All we take from his side is what's written below about dogs and dog gear. He hasn't had any of the new world yet. Nothing here waits for him: until his save number exists, use a fixed number of our own in its place.
**After every stage:** compile, console, pictures to Leeko, this file, local commit. **Speed and memory test in the running game** at the end of stages 1, 4, 6 and 7, always the same map tour, so any slowing is caught in the stage that caused it.

### Stage 1. Clear the decks (short)
- [x] Put these notes in the project; see that Unity opens and compiles.
- [x] *Cured 31 Dec: it was the flat stand-in water sheet of cell (0,-704), one corner of it not hidden (`Look/Water.shader`).* **Tilted ribbon across the road at -73,-434 looking to -79,-462** (picture j_a) is STILL there: the curtain fix did not cure it. Find what it is.
- [x] *Played, stopped, "nothing is magenta".* **Pink things:** the cause was fixed at 13:19 (materials made while running were thrown away when play stopped). Not proven: play, stop, photograph, and run "Find anything magenta", then the same while playing.
- [x] *Done: `Core/SkyMirror.cs`.* Shiny things reflect Unity's stock bright blue sky: give the scene our own sky, or a picture of the street, to reflect. Then the look of the lighting in the game after the 13:19 change (`Render/Grade.cs`, `Core/Weather.cs`).
- [x] *Photographed, right.* **Look at the last parcel** (in Unity, compiled or not is in `Logs/git/session.txt`; never photographed): the layout corrections (`Town/Corrections.cs`, `Resources/World/corrections.txt`; `Corrections.Off` for a before picture) and the planting made again round them. Places to photograph: rivet 775,431 to 752,455; coast road -1088,793 to -1105,742; Kielder -688,548 to -722,541; health centre -851,297 to -818,300; club -1092,188 to -1082,206; Kingsbarrow 758,-78 to 795,-60; Saltmere 24,206 to 60,204; leisure -420,-134 to -460,-130; Park View garages -338,408 to -322,370; Crown school 403,711 to 398,680. Look at kerbs and tarmac height at the new entrances. `python3 Tools/Town/layout.py check` must stay clean.
- [ ] **Trees, still to check:** close up at 1 to 3 m, street trees and parks in town, the change between levels, dusk, night, rain; town trees are now swapped at `ModelStock.Get` (`ModelStock.OldTrees` puts the old ones back). Large lone trees at 60 to 100 m are still a little chunky. The far pictures (`far.png`) were made again from the new trees: not yet seen.
- [ ] *Run 31 Dec 23:59, no ground missing anywhere, but 250 to 300 MB more and 10 to 20% fewer frames than at 12:38. Not a fair test: the list of when houses go lighter had noughts in it for 25 common houses, so their old models were drawn, and our own new designs had no rule at all and were drawn near-version at every distance. Both put right 1 Jan (`Rebuilt.Curve`). Run again 1 Jan 00:52: 76 fps on average at the stops (83 at 12:38, 68 in the spoilt run), never under 52; 200 MB more memory and 350 MB more graphics than at 12:38; frames with something missing within 40 m 706 against 123, never the ground. Left to win back: tonight's fuller trees (`Resources/Greens`) and the sky reflection.* **The big memory and speed test in the game** with everything on: run "Write down when the houses go lighter" once (Hard Graft > Town), then the map tour; compare with this morning's (2.6 to 2.7 GB allocated, 3.1 GB graphics, 60 to 128 fps at stops, 0 frames with ground missing). Flip the new switches at Home Estate one at a time: `ShadowReach.Off`, `FarJoin.Off`, `CellDetail.ThingsOff`, `MeshPen.PlainPoints`, `Rebuilt.Heavy`, `BrackWorld.LayTogether`, `WorldStreaming.OldPace`, `GreensView.Off`. More to try: thinner outer ring of ground cover; SSAO after opaque only with pictures side by side.
- [ ] Small faults: floating grey panels near (60,220) seen from there towards (20,280); magenta pond water in 26 Dec pictures; 14 stiles can be walked through; one field at -1064,-497 has no gate; old `leaf.*.png` of plants in `Resources/Greens` on the PC are no longer used and can go (oak, ash, beech, birch, sycamore, haw, rowan, alder, willow, hazel, elder, sloe, holly, briar, pine, gorse).

### Stage 2. Doors, and a way in
First because every building after this uses it, and because it's the riskiest part: better to find out now than after 600 homes.
Whole brief: `Docs/directives/enterable-and-burglary-ready-2026-12-31.txt` (Leeko 19:06). These rules hold for stages 2 to 7.
- **Doors.** On the rebuilt houses the door is part of the wall and can't open; all of them come from one shared function (`Tools/Buildings/rebuild.py`, `door`, used by `houses.py`), so it's changed once and the models made again. Each door: a real opening, a leaf of its own with its hinge as the pivot, frame, hinges, handle, lock, letterbox; room to open; a named spot to stand at. Same for back doors, garages, shops and works units. No doors painted on. The front must look exactly as it does now with the door shut.
- **One record per property,** by its plot number, the same on every machine: address, type, floor plan, furnishing, which doors, which places can be searched. Players' own state (owner, locks, what's been taken) is kept apart from it, for later. The inside is made from the plot number and the save's own number together.
- **Inside and outside agree:** the same walls, windows and doors in the same places, floors at the right height, no gaps.
- **Rooms are made when somebody goes in and thrown away when they leave.** Nobody walking down the street pays for them. In multiplayer each property is its own copy of the inside, not a copy of the world.
- **Every object says what it is:** decoration, container to search, valuable, for sale, household, collectable, can be picked up, can be sold. Real things point to their entry in `items.json`. The game already has containers and loot tables from the original (`Areas/AreaRuntime.Loot.cs`, `loot` and `lootFor` in `items.json`): fit in with those, don't make a second system.
- **Things are where people keep them:** drawers, cupboards, shelves, tool chests, lockers, boxes, and hiding places that make sense. Nothing valuable lying about on the floor.
- [x] The shared house door changed, every house made again from it (1 Jan; 184 models, 478 doors; shut they look as they did). Semi pairs have a door colour each; railings and iron gates take their district's colour, with a few households' own (`TownBoundaries.Ironwork`). Hale House: with its names, in stage 4.
- [x] *Done 1 Jan; the camera goes to his eyes in a shed or a lock-up, there is no room behind him (`CameraRig.ThroughHisEyes`). No lock on them yet, by plan.* **Sheds.** 2,921 garden sheds in two models, solid at present. Keep how they look now; make them hollow with a proper hinged door, hasp and lock, boarded walls and floor, a window you can see through, a light. The 36 blocks of lock-up garages the same way.
- [x] Going in and out: rooms made on the way in, thrown away on the way out, one record per property. (`Town/Doorways.cs`, `Rooms.cs`, `Properties.cs`, `Rebuilt.Doors.cs`. 418 homes open, up to 25 a district, chosen by the save number; all sheds, lock-ups and works units built from models.)
- [ ] **Leeko, 1 Jan 00:55: windows.** A home you can go into shows its own real room through its windows, never a painted one; and every painted window scene everywhere must look like the inside of a real room (`Look/LitWindow.shader`, `TownWindows.cs`). **Not until the furniture is in** (Leeko 00:57): built and switched off, `Doorways.LookIn`; stage 6 turns it on. The painted ones are then made from the furnished rooms, so near and far agree.
- [x] *Proved 1 Jan 01:12: 45 checks, none failed (Hard Graft > Tests > Play test (doors)); three in ten shops open, 08:00 to 18:00, until stage 6 says which (`Properties.ShopsOpen`). A door takes 0.3 to 4 ms to open.* **Prove it in the running game with bare rooms, no furniture:** one shed, one terrace, one shop, one lock-up, one works unit. In and out, no gaps, nothing to get stuck on, speed in the street unchanged. Nothing else is built on this until it works.

### Stage 3. The rest of the buildings
All made with doors that open. Work out the floor plan while each is drawn, so the inside fits when stage 6 gets there. The long check of all 103 types already rebuilt is in stage 7, not here.
- [x] *Done 1 Jan: 21 models of seven kinds (`Tools/Buildings/works.py`, `Docs/BUILDING_REGISTER.md`), all with shutters and doors that open.* **122 works units** were drawn by code (77 sheds, 45 units; `TownBuildings.Works`): the only buildings in the town plan that aren't rebuilt models. Real references first, several types each, same rules as the houses.
- [x] *Done 1 Jan (`Tools/Buildings/stores.py`, the `_more` functions): pipes, lamps, rails, trolleys, cash machines, a price sign, roof vents; slab ends have floor bands, cast panels and a stair window.* Blank side walls of `office.slab` (39 of them); the types built without proper references: retail, trade, supermarket, petrol, depot, health centre.
- [x] *Built and standing 1 Jan: Fairclough Road (parade), Staithes Road and Staithes Yard, and the car parks behind the Neon Mile. Glass doors on the big ones don't open yet (stage 6).* **Nine new shops: three pet shops, three garages, three hydroponics shops.** One of each in the first, middle and last district (agreed by Leeko): **Home Estate** (1 of 20), **Trading Estate** (13), **Neon Mile** (18). They must climb with the district, in building and sign as well as stock:

| | Home Estate: rough | Trading Estate: decent | Neon Mile: superstore |
|---|---|---|---|
| Building | Tatty little shop, one window, faded sign, shutter that sticks | Trade unit with a proper front, car park, clean sign | Big glass front, lit letters, neon, the best shop on the street |
| **Pets at Hyem** (pets) | Every breed of dog Derek is making; beginner leads and training gear | More equipment, accessories | The best of everything, and all the other two sell |
| **Arnold Shark** (garage) | Buy vehicles; basic customising | More options | Every customising option there is |
| **B&THC** (hydroponics) | Beginner growing gear | Better gear | The best gear, and all the other two sell |

- Names: Pets at Hyem is new (Leeko asked for one to be made up, 31 Dec); Arnold Shark and B&THC are from the original game, and both are already on the Trading Estate, so those two are rebuilt as the middle ones. Original logos, same quality as the other shops' signs.
- [ ] Each opens when its district does. Online: whole map open, so all nine are.
- [x] *Done 1 Jan: `Docs/WHO_LIVES_WHERE.md`, money and upkeep for every district and what each means indoors and out.* Who lives where.
- [x] *Made 1 Jan: nine types, `Tools/Buildings/newhomes.py` (new-build, well-off, village). They need standing in town: stage 4.* Missing house types.
- [ ] The five `customizer_base` garage models in the library aren't used: look at them before building new.

### Stage 4. Finish the ground
Everything that moves land, together: then `Tools/Town/greens.py` is run once, not after each job.
- [x] *Done 1 Jan.* Stand the new shops and works units in their places, with yards, parking and a way in.
- [x] *Done 1 Jan (`Tools/Town/level.py`, run after `land.py`): ground dug level for 177 sites a vehicle goes into. Steps over 15 cm at the front: 110 before, 31 now, worst 58 cm; those are hard against a sloping street and want a ramp.*
- [x] *Done 1 Jan: each shut for its own reason, with Brack Council's boards (`homes.py`, `ends`).* Four main roads stop at the edge of the map: High Street West (-1500,-108), Coast Road at both ends (-1500,770 and 1420,790), Saltmere Turnpike (1420,-145). Each needs a reason to stop and something beyond it: roadworks and a diversion, a closed level crossing, a flood gate, the road running on into the distance.
- [x] *Done 1 Jan: half a bridge, fenced, "opens 2030".* Brack Bypass stops over the river (1288,-640): an unfinished flyover with barriers, cones and a site compound; or carry it over.
- [x] *Done 1 Jan: Keelman's Reach, the estate being built (`Tools/Town/homes.py`, `Town/Homesteads.cs`, `Town/Plant.cs`, `Tools/Vehicles/workshop`). Photographed in the editor, not yet walked round in the game.* Enterprise Way ended in an empty field.
- [x] *Done 1 Jan, photographed.* **Otter Bank**, a private road through the trees past the dead end of Lock Road (two big houses; the canal left no room for more). **Nether Brack**, the village off the Coast Road: Front Lane, Green Row, 14 homes, a chapel, a green with its cross, the Canny Ewe. Ironbridge Fields' gaps were filled by Keelman's Reach.
- [x] *Done 1 Jan: buffer stops; the other ends run underground or over the river bridge, and look right.* Railway: the depot line stops at (-1400,-386), 120 m short of the map edge: buffer stops, sidings, a shed, a fence. Look at both ends of the underground line, (237,-610) and (-262,-374), and where the south line leaves the map (about -1100,-700).
- [x] *Looked at 1 Jan: five run into car parks, garages or yards laid since; Hood Street's and Blandford Street's end in bollards on the green, as they should.* Seven back lanes and yards with no turning head: Hood Street and Blandford Street back lanes; Factory, Riverside, Alleys and Staithes yards; Park View Garages. A gate, bins, a wall, a loading bay: whatever that yard is for.
- [ ] Look at every end from eye level. The 47 cul-de-sacs with turning heads are meant, and stay.
- [x] *1 Jan: Hale House stays as the name of an old house and its district; the gatepost says so. "Victor Hale" as the boss is in `levels.json`, `bosses.json`, `people.json`: Derek's side.* The old "Hale" names in the world: `Resources/World/brack.json`, `Imported/Areas/hq/level.json`, shop signs. The boss is Micky W.
- [x] *Done 1 Jan.* `python3 Tools/Town/layout.py check`, then the planting made again, once.
- [ ] Walk-up check of all the new buildings. **The outside of the world is then finished.**

- [x] *1 Jan: a concrete ramp, solid, at every shutter or garage door left above the ground (`TownFootings.Ramps`).* 31 yards still had a step.
- [ ] The old level streets (class Game): `StreetBuilder` already stands rebuilt houses, shops, offices and towers in them; 1 Jan its warehouses too (`StreetKit.Ours`). Look at them in the running game (Hard Graft > Validation > Photograph the fight streets), not in editor pictures, which don't show them.

### Stage 5. Everything you can buy, own or see on a shelf
(Whole brief: `Docs/directives/world-items-2026-12-31.txt`, Leeko 17:01)
**No interior starts until this is done:** made, checked, sorted by shop and by where it sits. A list alone doesn't count as done.
- **No clothing. It's all Derek's** (Leeko 17:40): characters, NPCs, dogs and UMA 3, which the clothes have to fit. That means clothes, shoes, hats, gloves, glasses and anything else worn, and the 72 clothing items and worn accessories already in `items.json`: don't model, change or add any.
  - Clothes shops still get their building, sign and room: rails, shelves, tills, mirrors, changing rooms. The stock on the rails is Derek's, put in when he has it.
  - Dogs: bowls, beds, food, toys, brushes, carriers and packets are ours. Dog coats and how a collar, lead or harness sits on the dog are Derek's.
  - Watches and jewellery: the piece in its box or cabinet is ours; how it's worn is Derek's.
- **What we need from Derek's side, already read off his branch, so there's no need to go back:** German Shepherd 36 kg £900, Cane Corso 48 kg £1,600, Pit Bull 27 kg £700, XL Bully 55 kg £1,400, Rottweiler 46 kg £1,300, Malinois 29 kg £1,500, Staffie 17 kg £500. Bought as puppies, they grow up: beds, bowls and carriers in several sizes. Collars, harnesses and leads: his are leather and stitched webbing with buckles and D rings; the ones on our shelves match. Kit for his thirteen kinds of training, for the shops to sell: tug rope, weight pull, spring pole, flirt pole, hurdles, tyre and long jump, weave poles, tunnel, A-frame, dog walk and see-saw, fetch toys.
- [ ] **What there is now.** `Resources/Data/items.json` has 463 items: 230 accessories, 72 clothes, 43 groceries and bits, 36 weapons, 34 food and drink, 29 watches, jewellery and phones, 11 quest, 8 collectables. Check each for a proper model and icon, and sort into: fine; needs improving; no model; missing. Also go through the original game (`street-fight-uk`: `src/items`, `src/business`, `src/property`, `src/city`, `src/companions`).
- [ ] **Research once, for both this stage and the next:** photographs of real UK shops and homes, trade by trade and room by room: what's on the shelves, what furniture there is, how it's laid out, how worn it is. Write down what was looked at. Corner shop: chiller, crisps and sweets, lottery stand, till behind a screen, tobacco cupboard. Chippy: range, menu board, tiled wall. Terrace front room: gas fire and surround, settee, sideboard, radiator, carpet. Kitchen: fitted units, kettle and toaster, washing machine under the worktop, UK sockets. Nothing American.
- [ ] **Names are British puns of our own**, so you can still tell what the thing is. Original names stay as they are. No real brands. New ones go in `Docs/CANON.md`.
- [ ] **One catalogue:** the shelf model, the icon and the inventory item are the same entry. Extend `items.json` rather than start a second one: id, name, type, text, model, icon, size, weight, price, which shops, stack, use, variants, and where it can sit (shelf, counter, cabinet, wall, floor, fridge, stockroom).
- [ ] What each shop sells is part of the same catalogue, so new animals, parts and gear are lines added, not code. Only dogs now; more animals are coming.
- [ ] **Make them in batches, in the order the rooms need them, with pictures to Leeko after each:**
  1. [x] Shop fittings and stockroom: 13 fittings (`fit.*`, `fittings.py`), 57 packets, tins and bottles of our own brands (`it.*`, `goods.py`, labels `goods_art.py`) and 11 sets of ready-filled shelves (`it.stock.*`). Made and seen in Unity 1 Jan.
  2. [x] Made and seen in Unity 1 Jan: 45 things (`furn.*`, `sheds.py`), nine of them also made open for searching (`_open`). Sheds and lock-ups: tools, bikes and motorbike parts, paint tins, mowers, boxes of household things, electronics, collectables, and hidden stashes and packages.
  3. [x] Made and seen in Unity 1 Jan: 141 things (`home.*`, `home.py`, prints `home_art.py`), three kitchens, beds, bathrooms, front room, hall; cupboards, drawers, fridge, wardrobes also made open. Home furniture, kitchens, bathrooms, household things, toiletries, decorations: the biggest batch, and every home needs it.
  4. [x] Corner shop and food shops (in batch 1 and `trade2.py`). Made 1 Jan.
  5. [x] B&THC, Pets at Hyem, Arnold Shark: 131 things (`trade.*`, `trade.py`, labels `trade_art.py`). Made and seen in Unity 1 Jan. The display bumper is plain: stage 8 makes real ones.
  6. [x] (`trade2.py`, 63 things, with 7) Takeaways, pubs, phones and electronics, watches and jewellery (in the cabinet, not worn).
  7. [x] Everything else, collectables, offices and public buildings.
- [ ] **Furniture is the real gap.** The library has 7 sofas, 10 chairs, 6 armchairs, 3 beds, 2 desks, 1 table, 4 counters and next to no shop fittings. Batches 1 and 3. Made in Blender the way the buildings were: aged, several of each, no two rooms alike.
- [ ] Different shapes, not one model in ten colours.
- [ ] For the brief on burglary: each entry also says whether it's valuable, can be picked up or sold; and storage that can be searched is made to open (drawers, cupboards, tool chests, lockers, boxes, tins).
- [ ] Shared materials and packed label sheets, lighter versions further off, one room's stock loaded at a time. No paid generation without Leeko's say-so.
- [ ] Finish with the report the brief asks for.

**B&THC in full** (Leeko: must have everything that makes sense, and it must be placeable in the player's basement or attic to run a farm at home)
- The original game already had this business: `src/business/catalogue.ts` (24 or so pieces in three tiers with prices, size and floor or wall), `basement.ts` (four stages of basement), `production.ts`, `render/props/HydroLibrary.ts`. Keep its names, prices and tiers. **Tier 1 = Home Estate, tier 2 = Trading Estate, tier 3 = Neon Mile.**

| | Already in the original | To add |
|---|---|---|
| Room | Tents in five sizes, walk-in room, drying shelves, cabinet, trimming bench, racking | Propagator, heat mat, mylar sheeting, drip trays, drying net and lines |
| Light | LED, CMH and HPS lamps, bar light | Bulbs, reflectors, ballast, hangers, timers, clone light |
| Air | Extractors with carbon filters in three sizes, clip fan, air con, climate controller | Ducting, clamps, inline fan, humidifier, dehumidifier, smell control |
| Seeds | Four strains: Blueberry Auto, Northern Lights, Skunk #1, Amnesia Haze | Seed packets and display; more strains with pun names, some only in the later shops |
| Soil and pots | None | Light and all-mix soil, coco, clay pebbles, perlite, rockwool cubes, plugs; plastic and fabric pots, saucers |
| Feeds and chemicals | "Better nutrients" as an upgrade only | Grow and bloom feeds, root booster, cal-mag, pH up and down, cleaner, pest sprays, sticky traps: our own labels |
| Water | "Auto-watering" as an upgrade only | Cans, sprayers, reservoir, pump, drippers, air stones, deep-water buckets, flood tray |
| Measuring | Temperature and humidity monitor | pH and feed meters, jugs, syringes, pocket magnifier, scales |
| Harvest | None | Snips, trim tray, gloves, jars, humidity packs, bags, vacuum sealer, grinder |
| Security and power | CCTV, monitors, alarm, safe, steel door, electrics | Extension reels, contactor, padlocks |

- [ ] Plants at every stage, from seedling to hanging to dry, a look for each strain, and healthy or neglected.
- It's a game, not a manual: kit that looks right, our own labels, simple made-up numbers for feeding and growing.

### Stage 6. Interiors
- **Homes: 20 to 30 a district** (Leeko 19:11), about 400 to 600 over the 20 districts; fewer where there are hardly any houses (docks, trading estate, underground). The rest stay locked, with the room behind the glass as now.
  - **Different in every new game,** so nobody can learn the spots: which homes are open, the furnishing, what's worth taking and where it's hidden all come from a number made when the save is started. Within one save a house stays as it was. In multiplayer the number belongs to the server, so everyone sees the same.
  - **What's in them varies a lot:** from nothing worth having to loads, leaning on the district but not decided by it, so a rough street can hide a good one and a posh house can be bare.
  - A set of floor plans to fit each house type, and enough furniture and layouts that no two open homes in a district look alike. The 21 homes with their own plans keep them and are always there.
  - Since any house can be picked, every house of those types gets the opening door.
- **Sheds: all 2,921 can be entered, in single player and multiplayer.** Several layouts (tidy, workshop, biker's, hoarder's, nearly empty, something hidden), and what's in them comes from the same number. Most are ordinary.
- **Every building open in single player? Not promised.** Leeko wants it only if it's certain not to cost speed and each inside is different. Can't be known until it's measured. Built so the number per district is one setting. When the first homes are in and tested in the running game, try it higher; if speed, memory and variety all hold, show him the figures and ask. Until then, 20 to 30.
- **Not every shop and office** (Leeko 15:19): enough to make the world feel alive. To walk into: every corner shop and food shop, every shop from the original game, the nine new shops, the public buildings that matter, a few offices. The rest keep the room behind the glass. Count them by trade first and write the list here; a guess to start from is one shop in five and one office in twenty.
- Now: 21 public places and 21 homes.
- [ ] In this order, quickest win first, each kind walked into in the running game before the next is started:
  1. [x] *1 Jan: six sorts of owner (`Outhouses.cs`), walked into in the running game.* Sheds and lock-ups: small rooms, everywhere at once.
  2. *1 Jan: working for every house type that opens, not just one (`Homes.cs`, `Layout.cs`, `Furnished`): rooms, stairs, upstairs, inside doors, furnished by who lives there, how well off and how well kept, different in each new game. `Doorways.LookIn` is on. The narrow flats, inside doors and searching: done the same evening.* One home, complete, as the pattern: shown to Leeko before the rest are made. Then homes by age and money: pit row, terrace, council, flat, villa.
  3. *1 Jan: every kind the street shops come in is fitted out (`Shops.cs`): corner shop, off-licence, pound shop, chemist, bakery, butcher, greengrocer, cafe, kebab, pizza, chip shop, launderette, barber, hardware, pets, phones and pawn, estate agent, bookies, furniture, to let; gym, jeweller and tattoo written but none stands on a town plot yet. 269 open: all the food and corner shops, half the rest (`Shops.Share`). Not opened: clothes (Derek's), cards, opticians, florists, nails, tailors, pubs on corners.* One corner shop, complete, shown to Leeko. Then the food shops.
  4. The nine new shops, three interiors each kind, climbing from rough to superstore like their fronts.
  5. The original game's shops and the 21 places there are now, brought up to the same standard.
  6. Works units, offices, public buildings. *Done 1 Jan (parish church shut), walked into in the running game.*
- [ ] A furniture set of its own for each trade that can be walked into. Floor plans that fit the outside: stock rooms and toilets, stairs where there's an upstairs.
- [x] *Done 1 Jan, both walked into in the running game.* **Basement:** at home. In the game now as a plain room at 14 Tanner Road. **Attic:** there isn't one in either game: it needs a room, a hatch and ladder, sloping roof, joists and insulation. Same pieces fit both; low headroom decides what goes up there.
- The growing itself (placing, planting, harvesting) is a game system and Derek's. The pieces are made ready for it.
- [ ] **Before interiors count as done, walk into five in the running game:** a shed, a house, a shop, a garage and one other business. In and out, doors in the right place, no gaps, right size, lit, nothing to get stuck on, searchable places sensible, speed in the street unchanged. This is one of the few things that does need the game running.

### Stage 7. The whole world, district by district
- [ ] Home Estate first, then in the order the game opens them. For each: every building type in it (all 103 rebuilt types get their second look here, against `Docs/AESTHETIC_DIRECTIVE.md`), ground, planting, street things, signs, shop fronts, rooms behind the glass, light; by day, dusk, night and rain. Fix as it goes. Pictures of each to Leeko before the next.
- [ ] When joining up with Derek's work, and not before: people stand at height 0 on his side, so shoes float over roads (`FightWorld.ground` needs our real heights); thin colliders on street tree trunks for his fight camera.

### Stage 8. Vehicles, last of all
- [ ] Vehicle models and custom parts start **only when the world is polished and every building and interior is finished** (Leeko 15:19). Until then the garages have their buildings, interiors and stock list, and no working customiser. Start from `Vehicles/VehicleCustomisation.cs` and `Docs/vehicles/VEHICLE_SYSTEM_HANDOVER.md`; Leeko approves each vehicle.

**Vehicles are paused** (Leeko, 31 Dec): `Docs/vehicles/VEHICLE_SYSTEM_HANDOVER.md`.
Earlier left-overs: Netro depot sidings and "Board the train"; district palettes; signs of life.
Derek is on GitHub's `derek` branch: people, dogs, fighting, bosses, their animation, sound, menus and controller. **Don't edit those, and
don't bring his branch or `main` into `leeko` until he and Leeko decide to merge** (how: `CLAUDE.md`).

## Needed from Derek
Nothing we wait for. He's been told what's wanted: `WHATS_NEXT.md` on his branch, section "Added by Leeko, 31 December 2026". Leave his files, systems and GitHub alone (Leeko 19:22). What we use of his about dogs is in stage 5.

## Shared files changed since the upload of 27 Dec 02:34
- `.gitattributes`: line endings for the double-click files and scripts. Nothing else.
- 31 Dec: `Assets/Settings/PC_RPAsset.asset` and `PC_Renderer.asset` (shadow distance and map, HDR grading, softer SSAO); `Scripts/Game/CameraRig.cs` (indoors only).
- 31 Dec, 12:30 to 14:15: `Scripts/Game/BrackWorld.cs`, `HGAssetLibrary.cs`, `HGModelRef.cs` (streets laid in pieces, lighter models). `Brack.unity`, `levels.json`, `town.bytes`, `GameSession.cs`, `Hud.cs`, project settings: not touched.
- 1 Jan: `LevelData.cs` (reads `loft.json`), `Areas/AreaRuntime.cs`, `Money/Wallet.cs`, `Core/ConditionSystem.cs` (one line each: the loft is home).

## Development log

### 31 Dec 2026, 12:30 to 14:15: countryside, trees, layout, lag
**Seen in editor photographs (not in the running game) unless it says otherwise.**
- **Tests first:** map tour in the game on a fresh Unity: 0 frames with ground missing, memory 2.6 to 2.7 GB plus 3.1 GB graphics. The 6 GB of this morning was the editor's leftovers. Indoor camera: 114,264 views, none outside.
- **Countryside over the whole map** (`Scripts/Game/Greens`, `Resources/World/greens.bytes`, made by `Tools/Town/greens.py`): about 55 fields, 14 woods, the dene, 4 farms, 12 km of hedge, 73,000 plants and props. 30 farm and wood props (`Tools/Trees/farm.py`).
- **Crop fields are bare earth** (Leeko 13:57): clods, stones, furrows, thin green rows, cabbages in drills; more fields ploughed. Grass only on pasture, hay, rough fields and margins.
- **Every tree, bush and hedge made again** (Leeko 13:27, "paper-like"). Causes: leaves drawn twice life size and enlarged with distance, dead flat cards, stretched bark, and light turned inside out on the back of each card. Now: leaves of 18 sorts modelled as curled leaves on real twigs at true size (`Tools/Trees/sprays.py`), folded curved sprays, more branching, roots, four levels plus a far picture (`greens.py`, `far.py`), bark per sort with moss, `Look/Living.shader`. The town's street and park trees use them too.
- **Layout put right** (Leeko 13:09): 397 lines in `corrections.txt`, each with its reason. No roads moved, 11 of 6,895 buildings. Plans checked by eye; not yet seen in Unity.
- **Lag:** seven changes, each with its own switch (see Next step 4). Compiled, not measured.
- **Pink things, stretched curtains, lighting:** see Next step 3, 5, 7.

- **31 Dec 10:15, every building on the list made and in town, compiled, photographed in the editor by day and night:**
  - 30 new types (offices, banks, retail sheds, trade units, multi-storeys, supermarket, filling station, bus depot, fire station, library, health centre, club, church, chapel, two schools, riverside flats, warehouse flats, deck access, prefabs) and 69 done-up versions of 23 common houses. All in the register.
  - Placed by `Tools/Town/estates.py`: clear, nearly level ground, away from the Netro, a path from the door to a road or path. Nothing knocked down; some old offices, sheds, units and bungalows became new kinds on the same plot.
  - Fixed on the way: glass missing from big buildings (their windows were lifted to the wrong ground height more than 14 m from the middle, `Land.PadsIn`), a block of flats under the Netro, a club on a 7 m slope, paths that stopped short of doors.
  - **Toured in the running game (10:10 to 10:22, finished, 0 errors, no memory gained from first lap to last):** 24 districts, typical 77 fps, slowest stop 56 (before, 31 Dec 02:01: 80 and 58). Worst single pause 0.3 s (before: 4.8 s). 32 frames with ground missing near the camera (before: 40).
  - **Memory: 9.9 GB at its highest (before 6.5).** Meshes are up about 0.3 to 0.4 GB. The other 3 GB or so was already held when the tour began, after some hundreds of editor photographs, so it looks like the editor's, not the game's. **To prove it: close Unity, open it, tour first thing.**
  - **Not checked:** walking up to the new buildings, whether you can bump into every one of them properly, cars finding their way round them.
- **31 Dec 07:30, every building in the town plan rebuilt, compiled, photographed in the editor by day and night, not played:**
  - All the plan's houses, shops, offices and the pub (see the register), each with a front, sides and back that make sense, and the shopfronts of 26 Dec fitted into the new shops.
  - New: 5 tower blocks and 6 walk-up flats on open greens (`Estates.cs`), with lit rooms at night. Nothing was knocked down.
  - Hedges made again: one kind to a garden, real leaf sprays, rounded ends (`TownBoundaries.cs`, `MeshPen.Spray`). Garden walls in the same brick as their house. Paving darker and trodden. Less moss on roofs.
  - Fixed on the way: chimneys floating over hipped roofs (Leeko, 06:53); all 65 checked against their roofs. The parcel tool now reloads scripts, or Unity went on using the old models.
  - **Fight streets:** they only pick rebuilt buildings now (`StreetKit.Buildings`); a mirrored house's new walls turn over with its windows (`StreetBuilder.PlaceUnit`); 5 towers, 2 parades and 2 rows of lock-ups made for them; same trodden paving as the town (`GroundMaterials.Install`). Photographed in the running game in 11 streets, dry and wet, at 07:36 (before the paving change).
  - Hedges and fences open where a new block's path goes through (`Estates.Gaps`).
  - **Measured (07:34, five views, same test as 01:31):** fps 77, 77, 86, 83, 88 (before: 78, 77, 86, 80, 87). Memory 7.6 to 7.8 GB (before: 5.7 to 5.9). Only about 0.4 GB of that is the new meshes and surfaces; the rest is graphics memory not explained yet. The editor had made many photographs first, so measure again straight after opening Unity before drawing conclusions.
  - **Not checked:** walking about in it, fps and memory over the whole map, going up to the new blocks' doors.
- **31 Dec 02:50, buildings rebuilt (r4 to r8), compiled, photographed in the editor by day and night, not played:**
  - 5 models made again from real references (760 buildings in town): see the register. Clean geometry, 3 levels of detail, 12 shared surfaces, every house aged by where it stands. Front and back doors take their own colours.
  - Outside: gutters on brackets, downpipes with swan necks, soil stacks with branches, boiler flues, overflows, yard steps.
  - Windows, all over town (`LitWindow.shader`): furnished front rooms, bedrooms, kitchens, frosted bathrooms and halls; sun falling in; doubled reflections; painted, worn frames with horns and lifts. Each household draws its curtains in its own time at dusk (`_HGCurtains`, set in `BlockFront.Windows`); some rooms are lit only by the telly.
- **31 Dec 02:00, world pass (six areas, before the one-agent rule), compiled, toured in the game:** district identities and landmarks, water, ground, plants and wind, lighting, memory watch and view limits, indoor camera. Tour after: finished, no crash, saves unchanged; peak 6,516 MB allocated (before 6,366); stops average 82 fps, travel 43. The stops moved between the two tours, so they can't be compared directly. Indoor camera: 197 of 114,264 views outside the building before, 0 after.
- **31 Dec 01:30, world transformation begun; vehicles paused:**
  - **White screens:** cause found with a new test (`PerfProbe.White.cs`): every view had 200 to 500 pixels with no valid colour, and the wet-road mirror spread them and burnt them white. Changed: safe normals in ten shaders, `Look/Keep.shader` cleans the kept picture, lower ceiling in `Mirror.hlsl`, camera protection and edge smoothing (`Render/PictureSafety.cs`). **Not compiled or tested yet: Unity was minimised.**
  - **Signs** (Leeko: none above houses): `StreetBuilder.Solid` hung one board across any row where some buildings had no shopfront. Now only a business with no front of its own gets a board; flats, back doors and "NO ENTRY" get a small plate. **Not compiled or looked at.**
  - The new shopfronts of 26 Dec are all still in: compared with that day's pictures.
  - Leaves blowing about logged 162 errors in one play session: mended (`Blown.cs`), compiled.
  - The project is URP, not HDRP as the brief says. Left alone; see the audit.
  - Car 1: real doorways, new front pillars, amber indicators, lit switches, sat nav from the game's own map, Cali Labs FM 42.0. Saved in `Tools/Vehicles`; what has and hasn't been looked at is in the handover.
- **27 Dec 03:15, the move to `leeko` (no game changes):**
  - `CLAUDE.md` holds the new rules. "Switch to leeko" (once) and "Save my work to GitHub" (end of every session) are in the project folder; what they do is in `Tools/Git`. Tested 36 ways on a pretend project here, **not yet run on this PC**.
  - Unity's Hard Graft > Audit > Save a local commit used to change the branch to `real-world-immersion`, which would have put old files back. It now saves only on `leeko` and never changes branch (`HandoverTools.cs`). **Not compiled yet**: Unity is closed.
- **27 Dec 02:15, stopped safely at Leeko's request. Car 1's boot and roof lining (Blender only, Unity not touched):**
  - `hatch_boot.py`: load floor over a spare wheel, side trims, ribbed sill and latch, painted frame with its seal, split seat boards, shelf, gas struts that follow the tailgate, tailgate trim; shaped lining, visors with mirrors, console, grab handles, rear lamp, back belts. 154 modelled parts. Boot and roof looked at in daylight and good; under the boot floor not looked at yet.
  - Lamps are on separate circuits (daylight strips, dipped, main, tail, brake, indicators by side, reverse, number plate, cabin) in `finish.py` `lights()`. The British dipped pattern was right in a bare test; its brightness on the car is still to be checked.
- **27 Dec 02:00, Car 1 rebuilt as separate parts (Blender only; nothing in Unity changed, Unity closed):**
  - 134 modelled parts and 24 fixing points, each named and on its own hinge or hub: panels, glass, lamps, cabin, engine bay, wheels, tyres, brakes, exhaust, skirts, splitter, diffuser. Doors, boot and bonnet open. Fixing points use the same names for every vehicle to come.
  - Wheel shop (`rims.py`): seven designs, any diameter and width. Also 5 exhausts, 4 spoilers, 3 each of splitters, skirts and diffusers, all measured to this car. Looked at so far: the standard car, a street build and a race build. The rest have not been looked at on the car.
  - `VehicleCustomisation.cs` (configurations, what fits what, prices, trying on and undoing, plates, saving under "garage") is written but **not compiled or tested**. It is kept outside Assets so it can't stop the project building.
  - Not there yet: exhaust sound (the project has no engine recordings) and driving (there is no player driving in this copy, so changes to handling have nothing to act on until the friend's work is merged).
- **26 Dec 22:55, wet streets, worn paint, memory:**
  - **Memory:** 10.8 GB held in the game down to 8.4; graphics 6.1 down to 4.8; textures 4.3 down to 1.9 (`perf-20261226-2246.json`, saves unchanged, no errors). The 74 exported people carried 1,025 pictures, 68 of them
    different: `Editor/PeopleSlim.cs` (Hard Graft > People > Share their textures) writes each once, compressed, and a prefab for each person that uses them (`Imported/PeopleShared`), and points the scene's list and
    HGPeople at those. The exported files are untouched. **Run it again after gathering people or after merging the friend's scene.**
  - **Speed:** estate 78, Hollins 78, high street 88, town centre 82, rooftops 82; the 60-second walk 77 with no hitches at all (it had one of 503 ms after the new signs went on).
  - **Shopfronts** are drawn on another thread (`Joinery.Pack`, `StreetShopFit`), at 28 bytes a point, with the solid lettering only within 60 to 85 m.
  - **Wet roads mirror the street** (`Scripts/Render/WetMirror.cs`, `Look/Mirror.hlsl`): the last finished picture is looked up along the reflected ray. 0.4 ms a frame in the rain, nothing when it's dry.
  - **Road paint** scuffs, flakes and cracks (`Streetscape/RoadPaint.shader`), more where the district's let go.
  - The American van is never put out; blank moulded hanging signs cut off the green corner shops.
- **26 Dec 22:00, shop signs (Leeko: "their logo not just font"):**
  - `Tools/Signs/studio.py` (drawing kit), `brands.py` (37 logos and emblems), `trades.py` (20 trades, 16 other kinds, 80 named shops, 18 lit window words), `bake.py` -> `World/logos.bytes` (345 signs), read by
    `Town/Logos.cs`. All original artwork, open-licence typefaces. Change a design, run `python3 Tools/Signs/bake.py`.
  - `ShopFit`: trays, light boxes, battens, LED lines, checks/waves/hazard/slashes, projecting signs, words lit in the window, opening hours, the emblem on the glass.
  - `Hard Graft > Town > Draw the shop signs` draws any of them by day and by night (`Logs/look/signs.txt` -> `Logs/signs`).
  - Windows and doors: `Tools/Shops/windows.py` 24-40. Nothing meant for the window shows through a door any more.
- **26 Dec 20:50, proportions, shopfronts, memory:**
  - **Speed** (`perf-20261226-2038.json`, saves unchanged, no errors): estate 80 (68 at 19:55), Hollins 78 (68), high street 83 (77), town centre 81 (73), rooftops 85 (76). The 60-second walk averages 79, with
    two hitches of 192 and 125 ms still to look into.
  - **Memory:** 968 models are fetched when first needed instead of all together (`HGModelRef`, `ModelIndex`; the library file itself untouched). Editor at rest: 6.6 GB down to 2.6, graphics 8.3 down to 4.5.
    On the walk in the game: 10.8 GB held in all, 6.2 of it graphics.
  - **Proportions:** terraces with 1.6 m front doors, over-tall shop floors and offices corrected; whole window openings measured (`ModelFix`, `Tools/Town/whole.py`).
  - **Shopfronts:** nine shop models have their moulded front cut out and a new one built in, with raised lettering in nine open-licence typefaces (`ShopFit`, `Letters`).
- **26 Dec 20:10, wear, autumn, wind and light:**
  - **Speed** (`perf-20261226-1955.json`, saves unchanged): town centre 73 (65 at 18:59; slowest frames 24 ms down to 15), estate 68 (73), Hollins 68 (71), high street 77 (77),
    rooftops 76 (72). By-the-wall leaves and weeds are only drawn in metres that have a wall (`CoverMap` bit 0x8000); window frames in 3D only within 84 m, painted on beyond.
  - **Wear:** `Look/Worn.shader` on metal, painted wood and plastic (rust, faded paint, green on wood, dirt), by how the district's kept. Potholes in the road (`Ground.shader`),
    more where it's run down, water in them after rain.
  - **Shop windows** for 2xcqk4jv and 4byg2qcs. gocbjphc is too blurred to use and is skipped; 22j4dcdp and vfkgffjv are pubs, whose windows were there.
  - **Autumn** (`Core/Season.cs`, `Look/Living.shader`): trees turn a week apart, yellow, gold and russet, evergreens don't; far trees match (`Distant.shader`); more leaves lie about.
    Trees and hedges lean and shiver in the wind. Leaves, paper and wrappers blow about round the player (`Cover/Blown.cs`): compiled and ran, **not yet seen in a picture**.
  - **Lighting audit** (seven places, dawn to wet night). Editor pictures now use the game's own sun, sky and weather (`DaylightSystem.LightFor`, `WeatherSystem.Dull`). Put right:
    **street lamps on the hills shone from under the ground** (the light's place was fixed before the lamp was set on the land), so most streets were dark at night, in the game too;
    lamps now light 24 near you, not 12, and wider; overcast and rain were brighter than a fine day; wet trees went white; ponds stayed blue under grey sky (`Look/Water.shader`);
    shadows jumped at dawn and dusk when sun and moon changed over. Night seen in editor pictures only so far.
- **26 Dec 19:00, things that join up** (Leeko's three notes: bays lit in one face only, doubled-up props, gates and fences joined to nothing):
  - **Windows made new** on the older house models: frame, two sashes, glazing bars, sill and full panes, drawn over the smeared ones baked in
    (`TownWindows.Window`; openings in `Resources/World/windows.txt`, written by `Tools/Town/windows.py` from `windows-measured.txt`). Bays are written out face by
    face from a scan (`BayMeasure.cs`, Hard Graft > Town > Find bay side windows): one room behind all three. The models themselves are untouched.
  - **Everything in the plan meets something** (`Tools/Town/join.py`, from house outlines measured off the models, `outlines.txt`): 416 gates slid to the wall of
    their house, 1,210 gaps beside gates closed, 43 gates to nowhere and 280-odd loose bits of fence taken out, 3,600 wall and fence ends run on, cut back or closed.
    A gate taken out keeps its number with width 0, so saves still match.
  - **Fight streets:** the far pavement has its own things now, not a mirror image (`StreetSide.Across`); lamps stand turn about; one town sign to a street; fences and
    passage gates reach the buildings either side (`edges.txt`, `Meet`) and turn the corner where there's none. Palisade, mesh, boards, yard walls, gates, shed shutters,
    lock-ups and trees are the town's own now, not the wobbly library ones; shops with glass have their window displays.
  - Leaves, grit, cigarette ends and scraps gather along the gutters (`CoverMap`, the gutter pass).
  - One skip to a yard (`Tools/Town/thin.py`). Order to run after a new plan: quayrail, join, thin, then windows.
  - Speed (`perf-20261226-1859.json`, 0 errors, saves unchanged): estate 73, Hollins 71, high street 77, **town centre 65 (80 at 18:03, look into it next)**,
    rooftops 72, walking 72 frames a second. Shop fronts still black, their glass never measured: 22j4dcdp, 2xcqk4jv, 4byg2qcs, gocbjphc, vfkgffjv.
  - `SkyMirror.cs`: the sky cube the glass, wet ground and walls mirror.
  - New: Hard Graft > Validation > Photograph the fight streets in the game (about 3 minutes).
- **26 Dec 18:00, living world, first pass** (the prompt is `Docs/prompts/living-world.md`; editor pictures and one run of the game):
  - Windows (`Look/LitWindow.shader`, `TownWindows`): by day as well as by night. A room worked out behind each, curtains, nets, blinds or nothing,
    the sky and the roofs opposite in the glass, each pane a shade out of true, sun flashes, dirt by how the house is kept, rain beads and runs.
  - Outsides (`Look/Building.shader`, `ModelStock.Outside`): every town house and fight-street building. Next door never quite matches; damp, splash,
    rain streaks, re-pointed patches, moss on north roofs; by age of building and district; darkens and shines when wet.
  - Ground (`Ground.shader`): loose surfaces laid in slid six-sided pieces so nothing repeats; hairline cracks, chewing gum, spills, oil; puddles only
    where it's level, with ripples and a damp rim, last to dry. New `_HGRain` beside `_HGWet`.
  - Underfoot (`Cover`): cigarette ends, scraps, bottle tops, grit by walls, and now and then what a dog left on a verge.
  - Benchmark route: `Docs/art/benchmark.txt`, Hard Graft > Audit > Photograph the benchmark route. Same 26 views each time, dry, raining, after rain, night.
- **26 Dec 17:25, the speed test was looking from under the hills.** Its cameras took no account of the land's height, so today's earlier eye-level figures
  (1446, 1527, 1716) are not what a player sees. Mended; `perf-20261226-1722.json` is the first true one: 77 to 89 frames a second, 91 to 107 with the
  ground cover switched off, no errors.
- **26 Dec 17:15, reeds, beds and the map check (editor pictures):** `Cover/CoverPlants.cs`: reeds with bulrushes and rushes at the water's edge, front
  beds by the sort of garden (lavender, cranesbill, hostas, ferns, bedding, roses, foxgloves), vegetables in rows on the allotments. 90 more places
  looked at, right across the map. Put right: name boards and give-way signs standing in the road where streets meet at a slant (`TownGround.Kerb`),
  no wall where Brack Bypass runs out over the river (`Tools/Town/quayrail.py`), brambles on mown lawns, great flat leaves along the hedge tops, open
  gates lost in hedges, gravestones that looked like bits of wall (now five shapes, some leaning), reeds in the middle of ponds, soil in the playgrounds.
  The game's own fight streets don't show in editor pictures, so they can only be looked at in the game.
- **26 Dec 15:40, ground tuned and measured:** `Logs/perf-20261226-1446.json` before, `-1527.json` after. Estate 94 to 88 frames a second, Hollins 92
  to 87, high street 114 to 88, town centre 101 to 91, rooftops 109 to 94, 60 s walk 104 to 91; graphics card 4 to 6.5 ms before, 5 to 9 after. No errors.
  Bare earth and roots under trees, soft edges between sorts of ground, grey granite ballast, tended allotments.
- **26 Dec 15:40, a leak in the editor:** meshes made for photographs were never let go (`OwnMesh` didn't run outside play), some gigabytes a day.
  Mended, and each photo report now says how much memory is held. It only affected the editor, not the game.
- **26 Dec 15:20, the ground made real (editor pictures; game launched once for the "before" figures only):** `Scripts/Game/Cover`.
  `GroundLog` takes down every triangle of ground as it's drawn, so `CoverMap` knows what each quarter metre is (14 kinds), how it's kept (by plot
  and district), what falls on it from trees and hedges and how near a wall it is. `GroundCover` draws grass blades, gravel, ballast, odd stones,
  soil, leaves, twigs, bark, clover, daisies, dandelions, meadow flowers, grass in ear and weeds straight from the graphics card, one call for each
  sort and distance, no GameObjects; brambles, rocks and tree roots stand by themselves and cast shadows. Every piece is modelled in
  `CoverModels` and finds its own place in `Resources/Cover/Cover.shader`, always the same one. The old grass cards and bramble lumps are gone.
- **26 Dec 14:50, Netro finished off:** passengers, live departure boards, a mural and accent colour for each station; the gap in the cab roof and
  beside the doors closed, departure boards hung properly, line maps readable, Kirk Lane's bank cut back so its way in is level.
- **26 Dec 14:46, first launch since the hills and Netro:** no errors, saves untouched, 92 to 114 frames a second, graphics 4.3 to 6.5 ms.
- **26 Dec 14:05, Netro brought up to the town's standard (editor pictures, not played):** sixteen textured surfaces of its own
  (`Tools/Netro/surfaces.py`, then Hard Graft/Town/Make Netro materials): shuttered concrete, granite ballast, yellow tactile, ribbed copings,
  glazed tile, terrazzo, slate, seat cloth and so on; `Netro/NetroSkin.cs` hands them out. Boxes have eased edges (`MeshPen.Soft`), curves are
  smooth (`MeshPen.Smooth`). Glass carries a painted reflection, because the sky's own is a blank white, even at night. Station lamps join the
  street lamps' pool after dark. **Stairs** (Leeko: "too steep"): one builder for all of them, `NetroStations.Stair`: risers about 150 mm, treads
  300 to 350, never more than 12 between landings, guards, two handrails a side, marked edges, ribbed paving top and bottom; doors over 1.6 m up get
  a terrace, stairs along the front and a lift, lower ones a flight and a 1 in 15 ramp. Footbridge stairs could not be reached (a railing ran
  across them): opened. Hetton Heap's door was 1 m below the ground outside: bank dug back in `netro.py`. The seven underground stations rebuilt
  (`Netro/NetroBelow.cs`, sizes and people in levels.json from `Tools/Netro/below.py`): longer (62 to 84 m) and wider, trains come and go.
- **26 Dec 13:35, Netro above ground (editor pictures, not played):** a 6.7 km loop round the town and a second line over the river, almost all
  above ground, tunnel only under the middle. `Netro/NetroLine.cs` reads the route; `NetroWay.cs` draws track, viaducts on split piers,
  plate girder bridges, the teal truss over the river, abutments, tunnel mouths, masts, wires, fences; `NetroStations.cs` ten stations of
  six sorts (brick house, 1980s hall, glass pavilion, halt, high stairs, the hall over the cutting at Brack Central) with canopies,
  footbridges, lifts, gates, machines and signs; `NetroTrains.cs` five-car trains with real interiors, sliding doors and a timetable
  worked out from the line; `NetroFloors.cs` what you can stand on. Our own name, mark, colours, map and posters
  (`Tools/Netro/signs.py`; Archivo type, Open Font Licence). Trees, hedges, cars and grass on the line are cleared as the plan is read.
- **26 Dec 12:45, hills switched on and seen (editor pictures, not played):** river 0 m to about 40 m, half of all streets under 2.7%, the
  steepest about 10% (High Street West, down into the dene and out again). Burn Dene is a proper valley. Four ponds clear of paths, pitches
  and trees. Eleven canal locks with gates, balance beams and wing walls; the water stays level through them. A far bank across the river
  with terraces. Fixed: the ground ran out of memory in four places (slivers cut for ever in `Land.Bend`), lock sides standing up like a
  cliff, a pond laid over a path and a goal. To go flat again, take `land.bytes`, `waters.txt` and `netro.txt` out of `Resources/World`.
- **24 Dec 23:00, hills (switched off, not seen, not played):** `Land.cs` gives the ground its height and every street, house, gate, car,
  person and hedge sits on it; `TownWater.cs` draws four ponds and eleven canal locks. By the numbers: river 0 m to about 35 m, half of
  all streets under 2.4%, the steepest 9.5% (Staith Street). Compiles clean. Metro reference looked at in the browser: `Docs/NETRO.md`.
- **24 Dec 23:00, desks and chairs (Leeko's report), landings, gate locks:** every computer desk used the library's `DeskWorkstation`, a bench
  for two with a divider down the middle, so the computer stood on the divider; and each desk brings its own chair, so a chair placed by
  hand stood inside it. All 10 computer desks are now a single desk built in `InteriorFittings.ComputerDesk` (wooden at home). `houses.py`
  and `places.py` now fault any plan that puts something in a desk's own chair. Estate agents sit behind their desks, chairs for you in front.
  The 10 flats and apartments open onto a shared landing (`houses.py` shared(), `HouseBuilder.SharedLanding`): next door's front door, stairs
  up and down, or a lift in the dearer blocks; you leave by the stairs or lift. High flats look over the roofs. Every gate has a lock state
  (`GateLocks`: Unlocked, Lockable, Locked, Always, Restricted), saved with the game, with one hook (`Allowed`) for keys and ownership;
  none is locked yet, and the side gates that were bolted now open. Checked in the editor, not played: older saves' gates, the landings' exits.
- **24 Dec 22:40, public places (21: pub, its cellar and upstairs room, 11 shops, casino, three gyms, police station, fight club, basement):**
  each was one long strip. Every one now has a laid-out plan (`Tools/Interiors/places.py` writes `public_plans.json`): counters with room
  behind, stock rooms, changing cubicles, a snug and a back room in the pub, a custody corridor with a cell. Shop windows look onto a
  street, by day or night. 30 named staff and contacts stand or sit at their places (`InteriorPeople.cs`; nobody was drawn before).
  Every station, till, pickup and exit kept. Rejected: the library reception desk (reads INK FLOW), the round table (split top), the
  storage bench, the full-height booth. Checked in the editor: every room, use and exit reached in all 21, pictures looked at.
  **Not played:** staff, the cell, the pub and cellar fights, the camera indoors. Delete `public_plans.json` to go back.
- **24 Dec 21:50, homes (your own house and all 20 for sale):** each was a corridor-like row of rooms 7.4 m deep. Every one now has a
  floor plan of its own on a believable footprint (`Tools/Interiors/houses.py` writes `house_plans.json`; plans drawn to `Logs/interiors`):
  terraces with stairs in the hall, back room and offshoot kitchen; a semi with three bedrooms; detached houses and mansions round a stair
  hall; flats on one level. Real stairs, landings and balustrades you walk up (`Storeys.cs` gives the flat sim its floors), doors, curtains,
  radiators, daylight at the windows by the clock, only your own floor lit. 14 Tanner Road keeps every station, save key and exit: gym in
  the back bedroom, garage off the kitchen, cellar door under the stairs. Before this, every house for sale opened on 9 Tanner Road.
  Seven broken library models set aside (`InteriorProps.Spoilt`). Signs indoors no longer show through walls. Checked without the game:
  **Hard Graft > Audit > Walk every home** (every room, every use, every exit reached in all 21) and **Photograph the rooms in the list**.
  Not yet played: climbing the stairs and the camera on them. The original level data is untouched; delete `house_plans.json` to go back.
- **24 Dec 21:20, boundaries (whole map: 5,511 hedges, 9,614 fences, 13,000 walls):** privet, beech and leylandii with loose growth on top,
  close-board, waney-lap and hit-and-miss fences on gravel boards with timber or concrete posts, saddle copings on yard walls, brick piers
  on low front walls, cock-and-hen stone walls, 131 new iron bollards. Leaves and panels taken at true size off models 143, 144, 145, 174,
  175 and laid along the plan's exact lines (whole 2 m models would not fit the plots). Rejected: 177 and 179 (blurred brick), 180's face
  (its top was kept as an idea), 173 (same as the boards we have). 24 zebra, 66 give way, school and parking signs placed and looked at.
- **24 Dec 21:00, shopping streets and road signs (whole map):** 24 shop and office windows built as small lit rooms and rendered
  (`Tools/Shops/windows.py`: needs Blender's Python and a font; `ShopDisplays.png`) in place of flat drawn ones; independents named by the
  town (a third with a name of their own, each at most twice, most a family's); hanging signs on 38 in 100; chalkboards by trade
  (`ShopBoards.png`); offices named over the arches, with the room to match; empty shops say To Let. Red blister paving at all 14 zebra
  crossings. Traffic signs with the Department for Transport's own faces (`TrafficSigns.png`, Open Government Licence v3.0, from the
  library's sign-faces): give way, zebra ahead, children by schools, parking.
- **24 Dec 20:20, industrial areas (all 162 works plots, whole map):** the yards were bare concrete. Each now holds what its firm deals in
  (tyres, scaffold tubes and boards, tanks, pallets, trailers, gas cages, stillages; `Tools/Town/yards.mjs`, `TownYard.cs`), about 1,300
  things, with the way round from the gate kept clear. Sheds and units have gutters, downpipes, shutter housings and guides, door posts,
  rooflights, vents or a flue, a fire door and extractor at the back. Drawn here because the library's pallets, skip and forklift are in
  its Removed_Not_Realistic folder. Straw-coloured oblongs on open yards replaced by brambles. Commit 13c334ba carries an old title.
- **24 Dec 20:00, walls, yards and gardens (whole map):** photographed brick, sandstone, setts, boards, steel sheet and shutters from the
  library in place of the drawn ones, at true size; duller lawns; 491 garages behind drives with nothing across their doors; 196
  conservatories; outdoor pots for the indoor plants. Town check 27 of 27, looked at in the editor. "Make surface library" sets these
  materials; "Make materials" would put the old drawn ones back, so run the first after the second.

## Done and tested
- **Phase 1:** every street photographed in the running game: 511 sheets, 8 views each, `Logs/look/1-start/<sort of street>/`.
  In about the last 150, the first two views look at the ground (the player had been knocked out in the game); the other six are fine.
- Reference library started: `Docs/audit/REFERENCES.md`.
- **Traffic jam in the west:** cars waiting over 45 s went from 11 to 0, jams broken from 7 to 1.
- **Town check:** 27 of 27 clean with the 16 new park, school and cemetery gates in.
- **Street lights:** the light and its glow now sit in the lantern, found from each model's own shape. On main roads they were
  about 0.6 m too far out and 0.2 m too high, with the lantern itself dark. Columns on main roads are half as thick as they were.
  White light nearly everywhere, as in North Tyneside; a few streets still orange.
- **Lit windows:** 1,266 panes measured on 31 buildings. Rooms come on and go off by the hour; none by day.
- **Shop windows:** 16 painted displays, matched to the name over the door, lit in opening hours.
- **Gates (Phase 4):** walled, fenced or hedged fronts without a gate went from 1,748 to none left to add: the last 18 were corner shops, which now open
  straight onto the pavement. 9,119 gates, none in the wrong place, blocked or opening over a pavement. New kinds: flat-topped iron, slatted, framed, steel
  for works. Front gates 1.0 to 1.15 m, side gates as high as their fence, works 2.0 m to match the palisade. The melted gate is
  cut out of two house models as the game loads them; the model files are untouched. Every home's access: `Logs/town/garden-access.csv`.
- **Paving** laid square to its street and its house.
- Play test after the gates: 26 passed, 0 failed (24 Dec).
- **Street furniture (Phase 5):** see `Docs/audit/STREET-FURNITURE.md`. Telegraph poles with wires to the houses, green cabinets, grit
  bins, cycle stands, planters, boards outside shops. 3,842 pieces checked, none in the road or in the way.
- **Pavements** outside shops were 1.9 m, as on a house street: now 2.6 m, 3.2 m on the high street, 2.4 m at offices.
- **Lamps:** 95 more, filling dark stretches; none put within 13 m of another.
- **Melted slabs** on two shop models cut off as the game loads them, with clean stone steps instead.
- **Accidents (Phases 6 and 7):** people hit by a car or run into by you stagger or fall by how hard it was, lie clear of walls, get
  up shaken; someone nearby goes to help; drivers brake, wait and use the horn. Nobody was left on the ground.
- **Comparison reports (Phase 2):** 14, one for each sort of street, in `Docs/audit/compare/`.
- Town check with the new plan: 27 of 27 clean.
- **Full play test, 24 Dec 16:28: 139 passed, 4 failed.** The four were single tries that depend on luck (someone sitting down
  within 25 seconds, one car, one run at somebody); three had passed in earlier runs. The tests now get several tries; being run again.
- Tests run again after that: people and accidents 22 of 22, the living town 16 of 16.
- **Performance (24 Dec, 1080p, RTX 3060, in the editor):** 85 to 104 frames a second standing in five places, 101 on a one-minute
  walk from the estate to the market, worst single frame 38 ms, no errors. `Logs/perf-20261224-1648.json`. No earlier figure from this PC to
  compare with. The tool now runs without Node, which this PC doesn't have.
- **Batch 2 (24 Dec):** boarded-up houses are properly empty (298 of them: dark, no bins, washing, toys, cars, phone wire, and nobody
  answers); kerbs and pavements ease into the game's own streets over 7 m instead of jogging; street trees where houses have gardens,
  stone gate piers at villas, firms' names on works; For Sale boards, scaffolding, skips, and bins out on each street's bin day.
  Town check 27 of 27. Full play test: 141 passed, 2 failed, both from people starting too far off when you arrive on a street.
  Fixed (they may start from 25 m for the first two seconds); the people section then passed 9 of 9. Weeds on the eased pavement and a
  skip across a garden path fixed after the pictures: compiled and town-checked, not looked at yet.
- Quality dashboard (Hard Graft > Audit), 24 Dec: scale, properties, roads and performance find nothing wrong; no front garden without a
  gate; no dark gap on a street with houses.
- People on park benches have their feet on the ground. Four bus stops no bus could reach are gone.

- **New buildings (24 Dec, evening):** all 84 new Sloyd models opened, measured and looked at: 69 approved, 15 rejected or held with
  reasons. 41 houses now stand in the streets: Tyneside flats, pit cottages, sooty and plum terraces, stone bays, 1930s and council
  pairs, four-in-a-blocks, bungalows, a corner shop. Shapes and colours in use went from 30 to 70; the commonest house from 1,025
  copies to 314. A street is the work of one to three builders; the odd house is painted or rendered. Boarded-up houses 298 to 76, singly.
  Import corrects glare on flat glass and inside-out roofs and gables. Doors, numbers and lit windows measured for every new shape.
- **Trees and gardens:** 6,258 trees of four lumpy models (846 bright red maples) replaced by eleven British ones grown for the game
  (`Tools/Trees/grow.py`); shrubs in gardens are laurel, hydrangea, rhododendron, rose, lavender, forsythia.
- Checked: town check 27 of 27; photographs front and back, day and night; 86 to 96 frames a second in five places, 93 on the walk
  (`Logs/perf-20261224-1922.json`). Memory in the editor is up from about 12 to 15.5 GB: look again after a restart of Unity.
- Last full play test before the new rule: 144 passed, 2 failed, left for when play is worked on again: in a very shallow front garden
  "Knock" is offered instead of "Shut the gate" behind you; nobody happened to turn at a horn.

## Made, not yet tested
- Bench seat moved back so nobody perches on the front edge.
- Person-for-scale view (Hard Graft > Audit).

## Problems found in the pictures, still to do
1. Done: whole rows of boarded-up council houses are gone.
2. Corporation Street dropped to 32 frames a second in one reading at night. Look again.

## Decisions made
- **1 January 2027, 17:20. Conservatories fitted to the houses.** `Tools/Town/conservatories.py` reads each house's own back wall and places every one where the back door is inside it, no window is cut and no pipe runs through it: four widths, a lean-to where a hipped roof would cut a door or window, the wall in the house's own rear brick. The house under one is a version of itself (`<id>c`, `houses.py` CONS) with the soil pipe, flue or kitchen window moved for it. 197 built; where a house couldn't take one it went to another house near by. `Town/Renewed.cs` reads `World/conservatories.txt`.
- **17:20. Door gaps.** French doors, shop pairs and single shop doors now meet at the middle and the sill, with a cover bead and a weather bar on the French ones.
- **17:20. Old library objects remade** (`Tools/Vehicles/workshop/street.py`, mapped in `World/renewed.txt`, drawn through `Renewed.For`): bins, airers, swings, picnic tables, pallets, barbecues, grit bins, trade bins, benches, litter bins, drums, tyres, crates, rubbish bags, playground kit, and everything in the works yards (`made.yard.*`). The old ones are still there: take a line out of `renewed.txt` to get one back.
- **20:55. Every trade has a shop.** New fittings in `Tools/Vehicles/workshop/counters.py` and `counters2.py`: baker's counter, dryers, phone cases, butcher's rail, estate agent's wall, then dry cleaner, optician, cards and gifts, nail bar, travel agent, florist (the town's own flowers) and a dentist (seen through the window only). Half of each open, as with the rest (`Shops.Share`). Clothes and sports shops are still pictures: clothing is Derek's.
- **Later on 1 Jan. Works units and public buildings have insides.** `Town/Works.cs` fits all 152 works units by trade (16 trades, `machines.py`, 39 machines). `Town/Halls.cs` fits the five retail sheds (car parts, carpets, garden, settees, pound shop), banks, chapel, social club, library, fire station, bus depot, both schools, health centre, petrol station shop and offices (`halls.py`, 25 fittings). Each has its own ceiling height, walls and floor, and its doors open. Rooms take numbers from 330. The parish church stays shut: its only room is the tower. The fire station and depot floors are left clear for the engines and buses, which come with stage 8. Rooms of one building lead into each other (`Halls.Ways`, cut through the brickwork in `public.py`). Every kind walked into, through and out of in the running game.
- **The two leaves of a pair of doors are one opening** (`Rooms.cs`): the white post between them on public buildings has gone, and a bead covers the line where they meet.
- **Windows one above another were each plastered over by the other.** Put right in `Rooms.cs`; it showed in the fire station.
- **The loft (`Interiors/AtticBuilder.cs`, `Resources/Data/loft.json`, models in `Tools/Vehicles/workshop/loft.py`).** Area `attic`: up a ladder from the landing at 14 Tanner Road. Counts as being at home. The middle is clear for growing; nothing can be grown there yet, that's the growing system. The basement has a boiler, freezer, workbench, chair, locker and boxes as well.
- **Searching (`Town/Rummage.cs`).** In homes, sheds, lock-ups, works units and public buildings, not in shops. Uses the original loot tables (`drawers`, `cupboard`, `wardrobe_loot`, `locker`, `crate`, `bin`) and the game's own pockets and save; how much there is goes by who lives there. Small things lying about can be taken if the game has an item for them. Tellies, bikes and other big things can't be taken yet: the game has no items for them. Safes stay shut. Nobody notices you at it yet: that's police and people.
- **Inside doors swing and shut**, and are solid when shut.
- **Narrow one-floor flats (ns246, ns247) have a bathroom** and a passage past it. There's no room left for a bed: the settee has to do.
- **Gave up for now: the back door of three butchers** (model 1qjlcx68, plots 931, 4319, 4415) is blocked by the counter. Tried twice.
- **20:30. What's behind a shut shop's glass is now our own shop**, photographed in Unity (*Audit > Photograph the shop windows*, then `Tools/Shops/sheets.py`). Run both again after changing the fittings.
- **19:10. Fight streets use the remade bins, skips, crates and so on** (`HGAssetLibrary.Spawn` asks `Renewed.For`).
- **18:45. The rest of the street furniture remade** (`street.py` K3): bus shelters and stops, bollards, guard and knee rails, cycle stands, cabinets, poster panels, telegraph poles, sign posts, A-boards, road barriers, planters, trolleys. `TownKit.Make` keeps the pictures (posters, timetables, sign faces) and swaps what they're on. Every pub has a proper chalkboard (`World/pubboards.txt`, last row of `ShopBoards.png`).
- **Next:** shop windows that aren't enterable still show painted scenes (`ShopDisplays.png`); the plainer shop interiors (bakery, launderette, phone shop, furniture, empty bookies walls) want more in them; `made.yard.trailer`, `made.yard.cabin` and the basketball court (pwr3fxs2) are the last old objects outdoors.
- **17:20. Gaps in homes.** A window in an offshoot cut a hole in the kitchen wall in front of it (3 kinds of house); `Rooms.cs` leaves that wall whole now.

- **1 January 2027, 16:04. Houses have alarms and cameras on the same 1 to 5 as their wealth** (Leeko). Bell boxes, cameras, doorbells, keypads, sensors, and a recorder whose drive comes out. World side only: `Town/Security.cs`, with events for Derek in `Docs/SECURITY_FOR_DEREK.md`. Firms are ours: Nebby Security, Canny Lock, Howay Safe, Dinger.
- **1 January 2027, 15:47 to 16:01. Conservatories made again** (Leeko): nine sorts, each on a wall in its own house's brick, moved over the house's back door, and at a house you can get into the doors open, so it's another way in (`Town/Renewed.cs`, `Tools/Buildings/conservatory.py`, `Tools/Vehicles/workshop/garden.py`). Every other low library model outdoors goes the same way, through `World/renewed.txt`.
- **1 January 2027, 15:50. No pillar in a pair of open doors; steps by the drop.** Shop doorways have no window frame across them, and every door on a slope gets as many 17 cm steps as it needs (`TownFootings.Ways`).

- **1 January 2027, evening. Insides at the right size.** The stairs in the enterable houses start up to 2.35 m in from the front door and the boxed-in ones were hidden behind a papered wall at the end of the lobby: they're open now, with the walls done up either side of them. The front room goes round the lobby instead of through it, so there's always a settee. Coats on the hooks. Twelve house types are up to 2.8 m deeper at the back (`World/deeper.txt`, `Deeper.cs`), only where the yard has room. Pubs have gents' and ladies' rooms, booths, chairs, a screen by the door, a telly, and a marked place for everyone to sit (`Seat.cs`: `Seat.Nearest`, for Derek's people to use). Allotments grow the farm fields' soil and veg.
- **1 Jan, afternoon (Leeko, 14:28 to 15:04).** *Car parks*: every one laid out again by `Tools/Town/carparks.py` (bays 2.5 x 4.8 square to a 6 m aisle, rows square to the street, never diagonal, none over about 50 spaces; nothing between a car park and the building it serves); the spare tarmac became lock-ups, allotments, ball courts, play areas, works yards and greens. Written to `World/carparks.txt`, read by `Homesteads.Later` after corrections. *Allotments* use the farm fields' own ploughed earth, clods, cabbages, leeks, potatoes and beans. *Pub grounds*: `Tools/Town/pubgrounds.py` -> `World/grounds.txt`. *Inside houses*: most old models were only 4 m deep, so the houses themselves now go up to 2.8 m further back into their yards (`houses.py` DEEP, `World/deeper.txt`, `Town/Deeper.cs`), fronts unchanged; stairs start up to 2.35 m in from the front door; ceilings downstairs up to 2.75 m; the indoor camera takes in more. A house with no yard to spare keeps the shallow model (id + `s`) and stays shut.
- **1 Jan, pubs.** Names and pictures in `Tools/Signs/pubs.py`, buildings in `Tools/Buildings/pubs.py` (a f g h corner locals, b l roadhouses, c i k estate pubs, d the inn, e j town bars), places in `Resources/World/estates.txt`, whose last column says which district a pub serves: a few stand just over the line because their own district is all fight street. The village's pub is the third house down Front Lane, rebuilt as an inn. Plants outside are the town's own real ones (`TownKit`: made.pub.*), never modelled lumps.
- **1 Jan, SPANNERS** took over ground near the other chains; its big shop is on Quayside Road, a minute from the Neon Mile, because the Mile itself has no free plot.
- **1 Jan, prints.** Label and poster sheets are forced to 4096 by `PrintImporter`; they had been coming in at half size, which is why they looked soft.
- **1 Jan, a shop opens by what it sells,** not by what its street is down as (`Doorways.Trade`, from the name over the door). The running game showed shops among houses saying "Knock". "Hard Graft > Validation > Check every shop inside (no game)" walks all of them and makes a sheet of each kind.
- **1 Jan, the window of a shop is boarded in behind,** so from inside the front wall is solid with posters on it, and from the street you see the painted display. Seeing right through would mean taking the displays out: for stage 7 if Leeko wants it.
- **1 Jan, rooms are planned, not modelled.** `Homes.Of` divides up any house from its outside walls, doors and windows, the way houses of that shape really are. `Layout` stands things in a room and refuses anything that would block the way between its doors. "Hard Graft > Validation > Check every home inside (no game)" walks four households through each type; "Audit > Photograph the rooms (no game)" makes a sheet from `Logs/look/rooms.txt`.
- **1 Jan, a catalogue of its own for made things:** `Resources/Data/stock.json` (438 things, written by `Tools/Items/stock.py`, read by `Interiors/Stock.cs`), not lines added to `items.json`. That file is exported from the original game and checked against it. An entry in the new one names its `items.json` item where there is one.
- **1 Jan, taken off the list of homes that open** (`World/homes.txt`): 4yptulcz and ns004 (a room 1.2 m wide inside) and rx8tv15v (too shallow for a settee and a way past it).
- **1 Jan 2027, the end-of-stage-4 speed test** (whole map tour, 04:57): finished, no errors, average 76 frames a second, slowest 52. Before the new ground: 76.3 at 00:52. Two places dropped on the first lap only (Neon Mile 75 to 54, Hale House 75 to 65): still to be looked into. Graphics memory read high (5,025 MB), but the game's own textures and meshes were no bigger; the rest is what the editor was holding.
- **1 Jan 2027, things indoors have their own finish:** the plant shader with `_Indoor` on: no mud, rust or rain, smoother paint, wood stays varnished. Anything whose id starts `fit.`, `it.`, `furn.` or `home.` gets it (`Plant.Indoors`). Printed faces take their shade from light baked in the workshop, so a tin at the back of a shelf is dark.
- **1 Jan 2027, `_open` models:** a cupboard, drawer, safe, case or fridge that can be searched is two models, shut and open; the game swaps one for the other. Simpler and lighter than moving parts on every drawer in town.
- Furniture comes a few ways each (`_a`, `_b`, `_c`) so a house can be made up by how well off it is.
- **1 Jan, where things went.** The village is on the field south of the Coast Road, west of West Lane North; nobody's street was moved for it. Names made up: Nether Brack, Front Lane, Green Row, Otter Bank, the Canny Ewe, Brack Council Highways.
- **1 Jan, the building site.** It tells its own order: sold plots and turf at the gate, then roofs, first lifts, footings, and bare stone at the back. New roads have no old cracks in them, and the 20 mph sign isn't up yet. Nothing from the old kit is left in the world.
- **1 Jan, the nine shops** stand where there was spare ground: a strip of verge on Fairclough Road, scrub at the foot of Staithes Road and the dead end of Staithes Yard, and two half empty car parks behind the Neon Mile. Signs in three grades (`CLIMB` in `Tools/Signs/firms.py`), lit tubes as `*neon`, a named board as `*own:`.
- **1 Jan, shop windows.** Retail sheds, the supermarket and the filling station showed office desks. They show a shop floor by what they sell (`Estates.Store`, LitWindow sort 4), until stage 6 puts the real rooms in.
- **1 Jan, ground.** `land-natural` keeps the land as it was; `level.py` always starts from that, so it can be run again.
- **1 Jan, Leeko: the works signs had gone back to how the original game's looked.** Anything big enough to have a sign now has a designed one, never its name spelled out: thirty made-up firms (`Tools/Signs/firms.py`, two to a trade, each its own emblem, lettering, colours and kind of board) hung by `Estates.Board`, one unit in eleven to let; Dunne's, Califax and Lloyd's THC have logos as well; `ShopSigns.Board` and `Estates.Sign` look for a logo before they spell anything out. New buildings: write `*board0` in the model's signs.
- **1 Jan, doors.** A shut door is still part of its building, so a street costs what it did. Within 6 m its steps can be stood on; within 2.6 m the leaf, the wall without it and the room are got ready, a piece a frame; E hangs it. All put back once you have gone. Each building is one record (`Properties`), its door known by plot and number, with a place for locks (`Doorways.Allowed`) and nothing behind it.
- **1 Jan, Leeko: garage doors opened inwards and would have crushed what was inside.** They now kick out at the foot and run back under the roof.
- **1 Jan, Leeko: could not see inside a shed.** In sheds and lock-ups, and in a doorway with a wall behind him, the camera moves to his eyes and back out again when there is room.
- **1 Jan, Leeko: shutters could be seen through from inside.** They have backs now.
- **1 Jan, Leeko: cul-de-sac pavements pinched to nothing where the circle opens.** The back of the pavement goes round the same corner as the kerb (`TownGround.Mouth`).
- **1 Jan, two front doors side by side on one terrace** are a Tyneside pair: left is the downstairs flat, right the stairs to the one above. A wall stands between them; the stairs are stage 6.
- **1 Jan, a house's solid block** was as big as its bays and steps, so doors set back between bays could not be reached. Buildings that open have a way cut up to each door.

- **1 Jan, painted windows:** nets hid the room in half the homes, and factories had bedroom lampshades. Nets are fewer and can be seen through, works windows are offices. Stage 6 makes the painted ones from the real furnished rooms.
- **1 Jan, small faults seen:** the fanlight over a shop's side door shows an empty building behind it.

## Decisions for Leeko
- Working men's club moved from behind Kingsbarrow Arcade (no way to it) to the end of Welfare Close. Happy with that?
- Enterprise Way ends in an empty field: plots to let? The fire station still comes out on a narrow back lane. Two schools share each school site. Brack Bypass stops over the river at the map edge.
- The words on the new district boards are made up (e.g. "They dug it. We live on it"): `Docs/DISTRICT_VISUAL_IDENTITIES.md`. Are they all right?
- **Corner shops:** 55 had no name, so they've been given one from the game's own lists. Shops that already had a name keep it. Pubs in the town get invented names (`Pubs` in `TownShopSigns.cs`): change any you like.
- **The year:** sixty game days, no bare winter. A new game opens in late September; the trees are at their brightest around day 18. Change it in `Core/Season.cs` (`Year`, `Height`).
- Most of the 30 staff indoors wear passer-by bodies, because only a few (Kez, Dodgy Del, Nails, Bev Okafor) have exported models of
  their own. Export the rest from the browser game and they'll be used by name.
- Roof terraces in the penthouse, Linden House and the Glasshouse are garden rooms for now (indoors has no outside yet). Garage and gym at 14 Tanner Road
  moved: gym upstairs at the back, garage behind the kitchen, basement through the door under the stairs.
1. Commits go on a local branch, `real-world-immersion`, so `main` stays as downloaded. (Replaced 27 Dec: work is on `leeko`, see `CLAUDE.md`. Don't switch branch to undo things.)
2. The new buildings have come and are in. Older house models stay where they still look right.
3. Dogs are in after all (Leeko, 25 Dec): Micky W's, several breeds. His friend is making them.
3a. **Leeko's rule, 24 Dec:** boarded-up, derelict and abandoned houses are never lit and never have curtains, a working door or anything lived-in.
4. Shop displays, windows and new street furniture are drawn by the game's own code or painted for it, so there are no licences to check.
