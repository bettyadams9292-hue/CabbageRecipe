# Progress: The Real World Immersion Project

The brief is `prompt1.md`. Rules on top of it: `CLAUDE.md` (who does what, and how work is saved), finish one thing before the next,
nothing is "done" until it has been tested in Play mode.

## Checking rule (Leeko, 24 Dec 19:35 and 19:39)
**World production first. No routine gameplay tests and no launching the game after a batch.** Check with: compile and Console, the town
check, and photographs in the editor (Hard Graft > Audit > Photograph the list in the editor, no game). Editor pictures are never
presented as player pictures. Full test only when movement, camera, collision or navigation changes, at a big milestone, or if he asks.
After each batch: pictures to Leeko, local commit, this file, straight on to the next.

## The brief now
**World transformation** (`Docs/prompts/world-transformation.md`, 31 Dec 2026). Start at `Docs/HARD_GRAFT_SOURCE_OF_TRUTH.md`. Check `Docs/CANON.md` before naming or writing anything a player can see. The master directive of 24 Dec still holds under it.
Models: no model goes in without being looked at and judged; how is in `Docs/audit/ASSET-LIBRARY.md`.

**Agents: one, the lead, working alone** (Leeko, 31 Dec 19:48: "keep it with one agent and be efficient, only ever push to two agents if you ever really need it"). This is the rule in force; several at once used up his allowance that day. A second only when a job truly can't be done well without it, say why first, one at a time, small and with a clear end. Stay on **URP** (his order; the briefs say HDRP). Buildings: `Docs/BUILDING_REGISTER.md`.
Briefs of 31 Dec, whole, in `Docs/directives/`: countryside, vegetation, spatial-logic, tree-realism, pet-shops-and-garages, shops-interiors-dead-ends-rebuild, world-items, enterable-and-burglary-ready.

**The look is set:** `Docs/AESTHETIC_DIRECTIVE.md` (approved 31 Dec 02:51). Hold everything against it.

## Next step
**Running order, put right 31 Dec 19:30 at Leeko's request: "order it in a way that it's efficient and best fitting for world development". It replaces every earlier order. When the PC is on and he says "continue", start at stage 1 and go straight through.**
**Approved by Leeko 31 Dec 19:53: don't restructure, restart or replace it.** His additions of that time are written into stages 2, 5, 6 and 7.
**Neighbourhoods that tell you where you are** (Leeko 20:33, `Docs/directives/residential-diversity-2026-12-31.txt`): not a stage of its own; its parts are marked (N) in stages 2 to 7.
**Leeko 20:37: happy with the approach and the places suggested.** Two things hold throughout:
- **Go ahead without asking** (Leeko 20:43: "You have my approval to proceed autonomously with the improvements, provided you follow the established world visual directive and preserve existing quality"). This lifts the stop he'd put on moving houses at 20:37, and every "wait for Leeko" in stages 1 to 7. The who-lives-where sheet and the plan drawing are still made, for our own planning and the record. Pictures still go to him as things are finished; work carries on without an answer. How to decide: look at real North East places first, follow `Docs/AESTHETIC_DIRECTIVE.md`, wasted ground before anything standing, keep what works, write down every significant change and why under "Decisions made" below.
- **Still his alone, always ask:** spending money or credits; anything going to GitHub (he uploads with his own shortcut); deleting or moving anything in the asset library; Derek's side; security settings on his PC; each vehicle in stage 8.
- **Never trade quality or anything that works for speed.** Before a change to something that already works, a picture and a switch or copy to go back to.
Why this way round: faults are cleared and speed measured before anything's added; doors come before the buildings that need them; everything that moves the ground happens together, so the planting is made again once; items and furniture come before the rooms they go in; the long look at everything, by day and night, happens once, at the end.
His words, all in `Docs/directives/`: shops-interiors-dead-ends-rebuild, world-items, enterable-and-burglary-ready, pet-shops-and-garages, plan-clarification, residential-diversity (all 2026-12-31). Counts are from the project's own files.
**Derek's systems, files and GitHub aren't our concern** (Leeko 19:22): he's been told what's needed. All we take from his side is what's written below about dogs and dog gear. He hasn't had any of the new world yet. Nothing here waits for him: until his save number exists, use a fixed number of our own in its place.
**After every stage:** compile, console, pictures to Leeko, this file, local commit. **Speed and memory test in the running game** at the end of stages 1, 4, 6 and 7, always the same map tour, so any slowing is caught in the stage that caused it.

### Working without waste
One agent, straight through the stages in order. His allowance is what runs out first, so:
- Batch the changes, then one trip into Unity, one set of pictures. No trip for a single small fix.
- Pictures on one sheet, only of what changed. Read only the part of a file or log that's needed.
- While Unity imports or the workspace renders, get the next job ready instead of waiting.
- Try one before making a hundred: one door, one shed, one unit, one shelf, looked at, then the rest by script.
- Save locally and update this file at the end of every job, not just every stage, so running out never loses anything.
- The one place a second agent may earn its keep: fresh eyes on the doors in stage 2, before they go on everything.

### Stage 1. Clear the decks (short)
- [x] Notes in the project; Unity opens and compiles (31 Dec 23:09).
- [x] **Tilted ribbon, cured 31 Dec 23:56.** It was in the game too. The flat stand-in water sheet of a river square 250 m off (`TownGround`) is meant to hide when the real river is there; one corner didn't. `Look/Water.shader` now hides all of it or none.
- [x] **Pink things: proven cured** (31 Dec 23:38): played, stopped, "Find anything magenta" finds nothing.
- [ ] Shiny things reflect Unity's stock bright blue sky: give the scene our own sky, or a picture of the street, to reflect. Then the look of the lighting in the game after the 13:19 change (`Render/Grade.cs`, `Core/Weather.cs`).
- [ ] **Look at the last parcel** (in Unity, compiled or not is in `Logs/git/session.txt`; never photographed): the layout corrections (`Town/Corrections.cs`, `Resources/World/corrections.txt`; `Corrections.Off` for a before picture) and the planting made again round them. Places to photograph: rivet 775,431 to 752,455; coast road -1088,793 to -1105,742; Kielder -688,548 to -722,541; health centre -851,297 to -818,300; club -1092,188 to -1082,206; Kingsbarrow 758,-78 to 795,-60; Saltmere 24,206 to 60,204; leisure -420,-134 to -460,-130; Park View garages -338,408 to -322,370; Crown school 403,711 to 398,680. Look at kerbs and tarmac height at the new entrances. `python3 Tools/Town/layout.py check` must stay clean.
- [ ] **Trees, still to check:** close up at 1 to 3 m, street trees and parks in town, the change between levels, dusk, night, rain; town trees are now swapped at `ModelStock.Get` (`ModelStock.OldTrees` puts the old ones back). Large lone trees at 60 to 100 m are still a little chunky. The far pictures (`far.png`) were made again from the new trees: not yet seen.
- [ ] **The big memory and speed test in the game** with everything on: run "Write down when the houses go lighter" once (Hard Graft > Town), then the map tour; compare with this morning's (2.6 to 2.7 GB allocated, 3.1 GB graphics, 60 to 128 fps at stops, 0 frames with ground missing). Flip the new switches at Home Estate one at a time: `ShadowReach.Off`, `FarJoin.Off`, `CellDetail.ThingsOff`, `MeshPen.PlainPoints`, `Rebuilt.Heavy`, `BrackWorld.LayTogether`, `WorldStreaming.OldPace`, `GreensView.Off`. More to try: thinner outer ring of ground cover; SSAO after opaque only with pictures side by side.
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
- [ ] The shared house door changed, every house made again from it. Same trip: semi pairs sharing a door colour, railing colours, Hale House, so the houses are only made again once.
- [ ] **Sheds.** 2,921 garden sheds in two models, solid at present. Keep how they look now; make them hollow with a proper hinged door, hasp and lock, boarded walls and floor, a window you can see through, a light. The 36 blocks of lock-up garages the same way.
- [ ] Going in and out: rooms made on the way in, thrown away on the way out, one record per property.
- [ ] One door system for every kind of property (houses, all 2,921 sheds, lock-ups, shops, works units): hinge, spot to stand, collision open and shut, opens and closes in the game, knows which property it belongs to. Room is left for locked, owner and who's allowed in, but none of that is built.
- [ ] (N) The property record also carries two numbers, set once and used by everything after: **how well off** (1 to 5) and **how well kept** (1 to 5). They come from the street, with a few houses out of step on every street. House, garden, rooms and valuables all read the same two, so they tell the same story. Not the same thing: a proud pit terrace is poor and spotless, a big old villa can be rich once and falling down.
  - What reads them: front and garden, garden things, furniture, belongings, and what's worth taking. One lookup, so nothing in a property can disagree with the rest, and burglary can use it later.
  - **They set the odds, not the answer.** Each property also has its own character, made from its plot number: who lives there (young family, pensioner, students, couple with no kids, hoarder, keen gardener, does up cars, just moved in, let by a landlord), so two houses with the same numbers still differ. Dear houses aren't all alike; plenty of working-class homes are immaculate, and some rich ones are let go.
  - What's worth taking can go against the look now and then: a plain house with a jewellery box, a big one mortgaged to the hilt with nothing in it.
- [ ] **A door isn't done because its model exists.** Done means opened, walked through, shut behind, and out again, in the running game.
- [ ] **Prove it in the running game with bare rooms, no furniture:** one shed, one terrace, one shop, one lock-up, one works unit. In and out, no gaps, nothing to get stuck on, speed in the street unchanged. Nothing else is built on this until it works.

### Stage 3. The rest of the buildings
All made with doors that open. Work out the floor plan while each is drawn, so the inside fits when stage 6 gets there. The long check of all 103 types already rebuilt is in stage 7, not here.
- [ ] **122 works units** are still drawn by code (77 sheds, 45 units; `TownBuildings.Works`): the only buildings in the town plan that aren't rebuilt models. Real references first, several types each, same rules as the houses.
- [ ] (N) **First, one sheet: who lives where.** Each of the 27 named areas in `Docs/DISTRICT_VISUAL_IDENTITIES.md`: kind of homes, age, how close together, plot size, how well off, how well kept, garden style, what it borders. Worked out from the map as it is, not made up fresh. Kept in `Docs/` as the record.
- [ ] (N) **House types that are missing.** Now: 1,252 between the wars, 1,196 Victorian, 1,021 pit rows, 895 post-war, 833 terraces, 388 Edwardian, 208 council, 140 modern, 84 villas, 18 blocks of flats; 6,035 homes, only 224 of them villas or modern. To make, from real North East references: executive detached with a double garage (three or four); big detached, 1900s to 1930s (two or three); 1960s to 1990s semis, link-detached and bungalows; new-build detached, semi and town house; maisonettes over shops or in a block; village cottages and a farmhouse or two; one or two proper country houses. Different shapes, roofs, windows and doors, not new colours.
- [ ] Blank side walls of `office.slab` (39 of them); the types built without proper references: retail, trade, supermarket, petrol, depot, health centre.
- [ ] **Nine new shops: three pet shops, three garages, three hydroponics shops.** One of each in the first, middle and last district (agreed by Leeko): **Home Estate** (1 of 20), **Trading Estate** (13), **Neon Mile** (18). They must climb with the district, in building and sign as well as stock:

| | Home Estate: rough | Trading Estate: decent | Neon Mile: superstore |
|---|---|---|---|
| Building | Tatty little shop, one window, faded sign, shutter that sticks | Trade unit with a proper front, car park, clean sign | Big glass front, lit letters, neon, the best shop on the street |
| **Pets at Hyem** (pets) | Every breed of dog Derek is making; beginner leads and training gear | More equipment, accessories | The best of everything, and all the other two sell |
| **Arnold Shark** (garage) | Buy vehicles; basic customising | More options | Every customising option there is |
| **B&THC** (hydroponics) | Beginner growing gear | Better gear | The best gear, and all the other two sell |

- Names: Pets at Hyem is new (Leeko asked for one to be made up, 31 Dec); Arnold Shark and B&THC are from the original game, and both are already on the Trading Estate, so those two are rebuilt as the middle ones. Original logos, same quality as the other shops' signs.
- [ ] Each opens when its district does. Online: whole map open, so all nine are.
- [ ] The five `customizer_base` garage models in the library aren't used: look at them before building new.

### Stage 4. Finish the ground
Everything that moves land, together: then `Tools/Town/greens.py` is run once, not after each job.
- [ ] Stand the new shops and works units in their places, with yards, parking and a way in.
- [ ] Four main roads stop at the edge of the map: High Street West (-1500,-108), Coast Road at both ends (-1500,770 and 1420,790), Saltmere Turnpike (1420,-145). Each needs a reason to stop and something beyond it: roadworks and a diversion, a closed level crossing, a flood gate, the road running on into the distance.
- [ ] Brack Bypass stops over the river (1288,-640): an unfinished flyover with barriers, cones and a site compound; or carry it over.
- [ ] Enterprise Way ends in an empty field: "plots to let", kerbs and lamps laid, weeds coming through.
- [ ] Railway: the depot line stops at (-1400,-386), 120 m short of the map edge: buffer stops, sidings, a shed, a fence. Look at both ends of the underground line, (237,-610) and (-262,-374), and where the south line leaves the map (about -1100,-700).
- [ ] Seven back lanes and yards with no turning head: Hood Street and Blandford Street back lanes; Factory, Riverside, Alleys and Staithes yards; Park View Garages. A gate, bins, a wall, a loading bay: whatever that yard is for.
- [ ] Look at every end from eye level. The 47 cul-de-sacs with turning heads are meant, and stay.
- [ ] The old "Hale" names in the world: `Resources/World/brack.json`, `Imported/Areas/hq/level.json`, shop signs. The boss is Micky W.
- [ ] (N) **Where they go.** Good places to look first: the empty field at Enterprise Way (a new-build estate, part finished, which also cures that dead end); the edge of Crown Heights and the villas round Hale House for the well-off detached; Ironbridge Fields for more modern; a small village on the country side of the map. Wide plots, drives and verges for the well-off; tight streets stay tight. Mixed streets where two areas meet. As few houses moved as possible, and no road moved without a reason. Drawn on a plan first, for the record.
  - **All four places approved by Leeko (20:39): "make them utilise dead ends, dead space, or space that doesn't make sense."** So new homes fill ground that's wasted now before anything standing is touched. Before the plan drawing, go over the whole map and list that ground: the road, lane and rail ends below; empty fields inside the town; green nobody would use; oversized car parks (18 are mostly bare tarmac); gaps between estates; odd corners behind shops. For each: how big, what's round it, what would really be there. Not all of it becomes houses: some wants a play park, allotments, garages, a corner shop, a wood, or a fenced-off bit of waste ground. Real greens, parks, the dene, farmland and the new woods stay.
  - It goes on the same plan drawing: wasted ground marked, and what's proposed on each piece.
  - **The new-build estate and the village have to belong, not just sit there.** Joined to the roads around them at both ends where they can be, with a reason to be where they are.
  - *Estate:* a spine road and closes off it, a bus stop, a pond for the drains, a small play park, a corner shop or parade, sales flags and a site compound where it isn't finished, the old field hedge left along one edge, a path through to the older streets next to it.
  - *Village:* grown up along an old road round a green or a crossroads: pub, church or chapel, shop with a post box, phone box, bus stop, village hall, allotments, farm at the end of the lane, stone walls and hedges, houses of every age, a few 1970s bungalows. Pit village or farm village: whichever the land round it suits.
  - Real North East villages and estates looked at first. Names in the town's own style, checked against `Docs/CANON.md`, added there, and told to Leeko.
  - Edges fade: older houses, a garage, a paddock or a football field between one kind of place and the next.
- [ ] (N) **Gardens.** Now ten kinds of thing, most with one model: sheds, clothes dryers, picnic tables, BBQs, swing, water butt, rocking horse, slide, roundabout, seesaw; and the same mix behind every house. Made here, not in stage 5, so that gardens are laid once:
  - Well off: rattan sofas, dining set, parasol, built-in cooking, fountain, sculpture, big pots, topiary, lighting, stone paving, composite deck, summer house, hot tub, electric gates.
  - Ordinary: plastic and wooden sets, trampoline, paddling pool, goal, washing line and whirligig, greenhouse, cold frame, compost bin, gnomes, bird table, hose, hanging baskets.
  - Run down: broken fence panels, long grass, old settee, mattress, rusted BBQ, bikes in bits, builder's bags, trampoline with no net.
  - New estate: block paving, thin new lawn, young trees tied to stakes, pebbles, close-boarded fence.
  - Pit rows and terraces: back yards, not gardens: bins, pots, a line across the yard, pigeon loft, allotment things.
- [ ] (N) Boundaries, drives and front gardens to match: hedge, wall, railings, posts and chain, picket, close board, broken panels; tarmac, flags, block paving, gravel, two strips of concrete. Mature trees where there's money, or where nobody's touched it for thirty years.
- [ ] `python3 Tools/Town/layout.py check`, then the planting made again, once.
- [ ] Walk-up check of all the new buildings. **The outside of the world is then finished.**

### Stage 5. Everything you can buy, own or see on a shelf
(Whole brief: `Docs/directives/world-items-2026-12-31.txt`, Leeko 17:01)
**No interior starts until this is done:** made, checked, sorted by shop and by where it sits. A list alone doesn't count as done.
- **No clothing. It's all Derek's** (Leeko 17:40): characters, NPCs, dogs and UMA 3, which the clothes have to fit. That means clothes, shoes, hats, gloves, glasses and anything else worn, UMA 3 and its textures, all weapons, and the 72 clothing items and worn accessories already in `items.json`: don't model, change or add any.
  - Clothes shops still get their building, sign and room: rails, shelves, tills, mirrors, changing rooms. The stock on the rails is Derek's, put in when he has it.
  - Dogs: bowls, beds, food, toys, brushes, carriers and packets are ours. Dog coats and how a collar, lead or harness sits on the dog are Derek's.
  - Watches and jewellery: the piece in its box or cabinet is ours; how it's worn is Derek's.
- **What we need from Derek's side, already read off his branch, so there's no need to go back:** German Shepherd 36 kg £900, Cane Corso 48 kg £1,600, Pit Bull 27 kg £700, XL Bully 55 kg £1,400, Rottweiler 46 kg £1,300, Malinois 29 kg £1,500, Staffie 17 kg £500. Bought as puppies, they grow up: beds, bowls and carriers in several sizes. Collars, harnesses and leads: his are leather and stitched webbing with buckles and D rings; the ones on our shelves match. Kit for his thirteen kinds of training, for the shops to sell: tug rope, weight pull, spring pole, flirt pole, hurdles, tyre and long jump, weave poles, tunnel, A-frame, dog walk and see-saw, fetch toys.
- [ ] **What there is now.** `Resources/Data/items.json` has 463 items: 230 accessories, 72 clothes, 43 groceries and bits, 36 weapons, 34 food and drink, 29 watches, jewellery and phones, 11 quest, 8 collectables. Check each for a proper model and icon, and sort into: fine; needs improving; no model; missing. Also go through the original game (`street-fight-uk`: `src/items`, `src/business`, `src/property`, `src/city`, `src/companions`).
- [ ] **Research once, for both this stage and the next:** photographs of real UK shops and homes, trade by trade and room by room: what's on the shelves, what furniture there is, how it's laid out, how worn it is. Write down what was looked at. Corner shop: chiller, crisps and sweets, lottery stand, till behind a screen, tobacco cupboard. Chippy: range, menu board, tiled wall. Terrace front room: gas fire and surround, settee, sideboard, radiator, carpet. Kitchen: fitted units, kettle and toaster, washing machine under the worktop, UK sockets. Nothing American.
- [ ] **Names are British puns of our own**, so you can still tell what the thing is. Original names stay as they are. No real brands. New ones go in `Docs/CANON.md`.
- [ ] **One catalogue:** the shelf model, the icon and the inventory item are the same entry. Extend `items.json` rather than start a second one: id, name, type, text, model, icon, size, weight, price, which shops, stack, use, variants, and where it can sit (shelf, counter, cabinet, wall, floor, fridge, stockroom).
- [ ] What each shop sells is part of the same catalogue, so new animals, parts and gear are lines added, not code. Only dogs now; more animals are coming.
- [ ] The catalogue serves shops and burglary alike: searchable storage, valuables, household possessions, shed contents, drug stashes and concealed packages, collectables. What's already in `items.json` keeps its id and meaning; only add to it.
- **No motorbikes or any other vehicle in stages 1 to 7** (Leeko 19:53): they come with the vehicle generator afterwards. Some shed and lock-up layouts just leave clear floor by the door, big enough for a bike or a car, so one can stand there later.
- [ ] **Make them in batches, in the order the rooms need them, with pictures to Leeko after each:**
  1. Shop fittings and stockroom: shelves, counters, tills, chillers, racks. Every shop uses these.
  2. Sheds and lock-ups: tools, pushbikes, paint tins, mowers, boxes of household things, electronics, collectables, and hidden stashes and packages.
  3. Home furniture, kitchens, bathrooms, household things, toiletries, decorations: the biggest batch, and every home needs it.
     (N) In five levels, from cheap and worn to expensive, with its own shapes at each, not one sofa in five colours: kitchens, bathrooms, flooring, lighting, curtains, pictures, tellies, beds, tables, toys.
  4. Corner shop and food shops.
  5. B&THC (list below), then Pets at Hyem, then Arnold Shark.
  6. Takeaways, pubs, phones and electronics, watches and jewellery (in the cabinet, not worn).
  7. Everything else, collectables, offices and public buildings.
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
- Each open property has rooms laid out like a real one, places to search, its own furniture and possessions, and keeps to its own record, so searching, stealing, owning, locking and remembering what's been taken can be added later without touching the rooms. None of those is built here. Houses, sheds, lock-ups and businesses alike.
- (N) Rooms follow the same two numbers as the outside: a big kitchen and art on the walls at Crown Heights; a lived-in family semi; dated wallpaper and an old gas fire where nobody's decorated since 1985. What there is to steal leans the same way but isn't decided by it.
- "All relevant" homes means the 20 to 30 a district agreed at 19:11; every shed and lock-up.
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
  1. Sheds and lock-ups: small rooms, everywhere at once.
  2. One home, complete, as the pattern: checked hard against the references and shown to Leeko, then the rest without waiting. Then homes by age and money: pit row, terrace, council, flat, villa.
  3. One corner shop, complete, checked and shown the same way. Then the food shops.
  4. The nine new shops, three interiors each kind, climbing from rough to superstore like their fronts.
  5. The original game's shops and the 21 places there are now, brought up to the same standard.
  6. Works units, offices, public buildings.
- [ ] A furniture set of its own for each trade that can be walked into. Floor plans that fit the outside: stock rooms and toilets, stairs where there's an upstairs.
- [ ] **Basement:** at home. In the game now as a plain room at 14 Tanner Road. **Attic:** there isn't one in either game: it needs a room, a hatch and ladder, sloping roof, joists and insulation. Same pieces fit both; low headroom decides what goes up there.
- The growing itself (placing, planting, harvesting) is a game system and Derek's. The pieces are made ready for it.
- [ ] **Before interiors count as done, walk into five in the running game:** a shed, a house, a shop, a garage and one other business. In and out, doors in the right place, no gaps, right size, lit, nothing to get stuck on, searchable places sensible, speed in the street unchanged. This is one of the few things that does need the game running.

### Stage 7. The whole world, district by district
- [ ] In every district, go into a sample in the running game: two or three sheds, two or three homes, a lock-up if there is one, and two businesses. Same standard inside as out: door, layout, light, detail, places to search, speed. A fault found in one is looked for in all of its kind.
- [ ] (N) **The drive test.** Go from one side of the map to the other and photograph each area from the same height. With the signs covered, can you tell which is well off, which is an old terrace, which is new and which is neglected? If two look the same, fix them. Nothing cartoonish: every street has to look like somewhere people really live.
- [ ] (N) **The street test.** Stand in one street of each kind: no two houses side by side the same in front, garden and clutter, and at least one that breaks the pattern.
- [ ] Home Estate first, then in the order the game opens them. For each: every building type in it (all 103 rebuilt types get their second look here, against `Docs/AESTHETIC_DIRECTIVE.md`), ground, planting, street things, signs, shop fronts, rooms behind the glass, light; by day, dusk, night and rain. Fix as it goes. Pictures of each to Leeko as they're finished.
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

## Decisions made (stage, what, why, what it was before)
- 31 Dec, late (stage 1). **Trees:** nothing in a street, a park or a field hangs below head height now (`under` in `Tools/Trees/greens.py`): low boughs are bent up, not cut off. More, smaller boughs far off, twigs kept further out so no spray floats by itself, bark goes dark in rain instead of white, trees on the horizon have trunks (`TownHorizon.Tree`). **Fields:** the gorse and thorn left standing in fields put under the plough are gone (530 plants); the one field nobody can reach (-1064,-497) is left as meadow, so it needs no gate. **Wet grass** no longer mirrors buildings. **Shiny things** mirror our own sky, not Unity's blue one, in play (`SkyMirror`). The "floating grey panels" at (60,220) were never a fault: that spot is inside the bus depot. The pond isn't magenta.
- 31 Dec. For finding out what something in a picture is: name a shot `anything@0.31,0.30` (across and up, 0 to 1) in `Logs/look/list.txt` and `Logs/photos/report.txt` names what's drawn there. `anything!cars` (cover, greens, trains, folk, litter) leaves those out.
Nothing yet: starts with stage 1.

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
