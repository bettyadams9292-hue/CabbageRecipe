# Buildings, plants and props wanted

244 rows. Nothing here holds up the build: the town is being made with the models we have, and each new one drops in when it's ready.

Rows 1 to 29 are unchanged, so your generation run keeps its numbers. Everything from row 30 is new.

## Do these first

The counts come from the finished town plan (6,113 properties).

| Model in use | Copies in town |
|---|---|
| The two semi-detached models | 627 pairs |
| House `ja6te2kh` (post-war and council streets) | 721 |
| Pit terraces `qfn6cfjv` and `o7qvar85` | 1,272 |
| BoxwoodShrub `lfdzx988` | 6,801 |

1. Colour versions of the two semis, the post-war house and the pit terraces: rows 30 to 61, in that order.
2. Rows 1 to 12, which you have already started.
3. Houses: PitCottage (63), TerraceFlatFront (62), SemiCouncil1950s (68), FourInABlock (70), BungalowPair (71).
4. Shrubs: ShrubLaurel (126), ShrubHydrangea (127), ShrubRose (132), ShrubLavender (131), GrassTuftLong (139), HedgePrivet (143).
5. Trees: TreeSycamore (108), TreeLimeStreet (109), TreeBirch (110), TreeRowan (112), TreeCherryBlossom (114), TreeHawthorn (113).
6. Shops: ShopVictorianThreeStorey (76), ShopStoneGeorgian (77), Shop1960s (79), TakeawaySmall (80).
7. Works: SteelShedLarge (100), TradeUnitModern (101), WorkshopSingle (99).

## How to write the prompts

Your log showed that listing things to leave out ("no garden wall, no letters") made the generator add them. So every
prompt from row 30 says only what should be there. Each finished prompt is: **shape, size, ending, colours, light**.

| Kind | Ending to add after the shape and size |
|---|---|
| Buildings | The building stands alone, its walls ending flush at ground level, every side finished, with ordinary windows and a back door at the rear. |
| Mid-row houses and shops | Both side walls are completely blank flat brick from front to back. The building stands alone, its walls ending flush at ground level, with ordinary windows and a back door at the rear. |
| Objects | One single object standing on its own, complete from every side, its base flat at ground level. |
| Trees | One single tree, natural and slightly uneven, seen complete from every side, the trunk ending flush at ground level. |
| Plants | One single plant, natural and slightly uneven, complete from every side, its stems ending flush at ground level. |
| Fence, wall and hedge pieces | One straight section with flat square ends so that copies join in a line, the same on both faces, its base flat at ground level. |

Then the texture prompt, then: *Muted, weathered, realistic colours, plain unmarked surfaces. Photorealistic, North East England, even flat daylight, real-world scale, game-ready.* For buildings also add: *Fine brick courses at true size, dark window glass.*

All of these are already joined up, one per line, in `Docs/sloyd-queue-variety.tsv`, in the same layout as your other queue files.

Sizes are width across the front x height x depth, in metres. For vehicles, boats and the train, depth is the length.

## 1. Houses: most needed

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 1 | Semi1930sBay | 13.2 x 8.5 x 8.5 | Pair of mirrored 1930s semi-detached houses with one shared hipped roof, a two-storey curved bay window on each outer side, front doors side by side in the middle under small arched porches, one shared central chimney | Red-brown brick downstairs, cream pebbledash upstairs, red clay roof tiles, white window frames with leaded top lights, one dark green door and one oak door |
| 2 | Semi1930sGable | 13.2 x 8.8 x 8.5 | Pair of mirrored 1930s semi-detached houses, each with a front gable over a two-storey square bay, doors on the outer sides under a flat canopy, chimney at each end | Dark red brick, black and white mock-Tudor timber in the gables, brown clay roof tiles, white frames, one navy door and one burgundy door |
| 3 | CouncilSemi1920s | 13.2 x 8.2 x 7.5 | Pair of plain mirrored council semi-detached houses, simple gabled roof, flat front with no bays, evenly spaced windows, doors on the outer sides under small flat concrete canopies, two chimneys | Plain orange-red brick, grey slate roof, white plastic window frames, one red door and one white door |
| 4 | TynesideFlats | 6.4 x 8.6 x 8.5 | One mid-terrace bay of Victorian Tyneside flats: two front doors side by side in the middle, one bay window downstairs, two windows upstairs, plain flat side walls so copies join in a row, two-storey lean-to at the back over half the width | Warm red-orange brick, pale sandstone lintels and sills, Welsh slate roof, white sash windows, one black door and one dark green door |
| 5 | TerraceEndGable | 5.6 x 8.5 x 8.5 | End house of a Victorian terrace: flat plain wall on the left side, full brick gable with two small windows on the right side, ground-floor bay window, door beside it, chimney on the gable, two-storey lean-to at the back | Red-orange brick, painted stone sills, Welsh slate roof, white sash windows, dark blue panelled door |
| 6 | CornerShopVictorian | 7.0 x 9.0 x 9.0 | Victorian corner shop at the end of a terrace, shop door set across the cut-off corner, shop windows on both street sides, two windows upstairs on each side, plain flat left side wall, blank sign board above the windows | Red brick upstairs, dark green painted timber shopfront, blank cream sign board, slate roof |
| 7 | CouncilTerrace1950s | 6.0 x 7.8 x 7.5 | One mid-terrace house from a 1950s council estate, low-pitched gabled roof, wide windows, door under a flat concrete canopy with a small frosted window beside it, plain flat side walls so copies join in a row | Pale buff-brown brick, brown concrete roof tiles, white plastic frames, pale blue door |
| 8 | Terrace1970s | 5.6 x 7.4 x 8.0 | One mid-terrace 1970s house, shallow gabled roof, large picture window, flat porch across the front, plain flat side walls so copies join in a row | Dark brown brick downstairs, white horizontal cladding upstairs, dark grey concrete tiles, brown frames, orange-brown door |
| 9 | ModernDetachedGarage | 8.6 x 8.4 x 9.0 | Modern detached family house with a built-in single garage on the left, front gable over the garage, porch over the door, windows either side | Light red multi-coloured brick, small panels of cream render, dark grey flat roof tiles, white frames, black door, white garage door |
| 10 | ModernSemi | 10.6 x 8.4 x 9.2 | Pair of modern mirrored semi-detached houses, simple steep gabled roof, doors in the middle under small pitched canopies, tall narrow windows | Buff-yellow brick with a red brick band, dark grey roof tiles, grey window frames, one sage green door and one grey door |
| 11 | Bungalow | 10.0 x 5.4 x 8.5 | Detached 1950s bungalow, hipped roof, bay window on one side, central door in a recessed porch, one chimney | Red-brown brick base, cream render above, brown clay tiles, white frames, dark green door |
| 12 | DetachedEdwardian | 9.5 x 9.5 x 9.5 | Large detached Edwardian villa, two-storey bay under a gable on one side, timber porch over the door, steep roof, two tall chimneys | Deep red brick, cream stone window surrounds, white timber gable and porch, slate roof, dark red door |

## 2. Garages and parts for the backs of houses

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 13 | GarageBrickSingle | 3.2 x 3.3 x 5.8 | Detached single garage, gabled roof, up-and-over door filling the front, a small side door and side window | Red-brown brick, brown concrete tiles, white ribbed metal garage door |
| 14 | GarageConcreteSingle | 2.9 x 2.4 x 5.2 | Prefabricated concrete panel single garage, nearly flat roof, up-and-over door filling the front | Grey pebble-finish concrete panels, corrugated grey roof, faded blue metal door with rust at the bottom |
| 15 | GarageDouble | 5.6 x 3.8 x 5.8 | Modern detached double garage, pyramid roof, two up-and-over doors with a brick pillar between | Light red multi-coloured brick, dark grey tiles, two white garage doors |
| 16 | RearOffshoot | 2.6 x 5.6 x 3.8 | Two-storey brick extension for the back of a Victorian terrace, sloping single-pitch roof, one door and one window on the long side, blank flat wall where it joins the house | Red-orange brick, slate roof, white frames, dark green back door |
| 17 | Conservatory | 3.6 x 2.8 x 3.0 | White-framed lean-to conservatory, low brick base, glass on three sides, double doors at the front, open flat side where it joins the house | White plastic frames, red brick base, pale translucent roof |

## 3. Town buildings

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 18 | ParishChurch | 14 x 22 x 30 | Victorian parish church with a square tower at the front corner, long nave with a steep roof, pointed arched windows, arched wooden doors | Weathered honey-grey sandstone darkened by soot, slate roof, dark stained glass, oak doors with iron hinges |
| 19 | BoardSchool | 32 x 11 x 14 | Victorian board school, two storeys, three front gables, very tall windows, small bell turret, two separate entrances | Dark red brick with pale stone bands, slate roof, white frames, dark blue doors |
| 20 | FlatsThreeStorey | 24 x 9.5 x 10 | Post-war block of council flats, three storeys, two entrances with glazed stairwells, small balconies, shallow roof | Brown brick, white panels under the windows, grey roof tiles, white frames, grey metal entrance doors |
| 21 | IndustrialUnit | 18 x 7.5 x 25 | Modern trading-estate unit, low-pitched roof, big roller shutter, office door and windows at one front corner | Pale grey ribbed metal cladding, dark blue trim, brick base wall, dark blue shutter |
| 22 | BrickWarehouse | 22 x 15 x 16 | Victorian dockside warehouse, four storeys, rows of small arched windows, loading doors up the middle with a hoist beam at the top | Sooty dark red brick, stone sills, slate roof, faded green loading doors |
| 23 | Supermarket | 30 x 7 x 24 | Medium-sized 1990s supermarket, low wide brick box, glazed entrance with a pitched canopy, blank sign board over it, loading door at the back | Orange-red brick, grey metal roof, white-framed glass, blank white sign board |
| 24 | Pub1930s | 16 x 9.5 x 12 | Large detached 1930s roadside pub, steep hipped roof, two front bays, two entrances, tall chimneys, blank sign board across the front | Cream render over a red brick ground floor, black timber details, red clay tiles, dark brown doors, blank black sign board |
| 25 | SocialClub | 20 x 5.5 x 14 | 1960s working men's club, single storey, flat roof, wide double doors under a concrete canopy, narrow high windows, blank sign board | Brown brick, white painted canopy, grey felt roof, dark red double doors, blank sign board |
| 26 | MetroEntrance | 9 x 5 x 7 | Small 1980s metro station entrance building, flat roof with deep edges, wide open front with stairs going down, blank sign board | Cream panels, dark brown brick, yellow edge band, black frames, blank sign board |

## 4. Replacements for three faulty models

| # | Replaces | Size | Fault | Shape prompt | Texture prompt |
|---|---|---|---|---|---|
| 27 | House `i8oy5h58` | 6.8 x 8.5 x 6.7 | Broken pieces floating beside it | Detached Victorian brick house, bay window downstairs, small pitched porch over the door, two roof dormers, one chimney | Orange-red brick, slate roof, white sash windows, grey-blue door |
| 28 | BrickTenementBuilding `ykis2hnx` | 11.4 x 13 x 10.5 | Small bits floating around it | Four-storey Victorian tenement, flat front, even rows of sash windows, two front doors, chimneys at both ends | Dark brown sooty brick, pale stone sills, slate roof, brown doors |
| 29 | BrickCottageDiorama `ij8izwn0` | 5.9 x 8.5 x 6.0 | Has a yard wall stuck on, and no front door | Small end-of-row Victorian cottage, one window and a door downstairs, two windows upstairs, one chimney | Mottled red-brown brick, slate roof, white frames, dark green door |

## Colour versions of models we already have

Same shape, new texture. These are the safest way to add variety, because the shape is already right. Keep the original.

| # | Model | New colours |
|---|---|---|
| 30 | SemiDetachedHouse `q5992fok` | cream painted render all over, red clay roof tiles, white frames, bottle green doors |
| 31 | SemiDetachedHouse `q5992fok` | dark brown brick downstairs, white pebbledash upstairs, brown roof tiles, white frames, navy doors |
| 32 | SemiDetachedHouse `q5992fok` | pale buff brick, grey concrete roof tiles, brown window frames, burgundy doors |
| 33 | SemiDetachedHouse `q5992fok` | red brick, the left house painted white, the right house left as brick, slate grey roof, one black door and one yellow door |
| 34 | SemiDetachedHouse `u3y87se0` | orange-red brick downstairs, cream roughcast upstairs, red clay tiles, white frames, one red door and one blue door |
| 35 | SemiDetachedHouse `u3y87se0` | grey pebbledash all over, slate grey roof, white frames, white plastic doors |
| 36 | SemiDetachedHouse `u3y87se0` | brown brick, hung red clay tiles on the upstairs front, brown roof tiles, white frames, dark green doors |
| 37 | SemiDetachedHouse `u3y87se0` | pale yellow painted render, brown roof tiles, dark grey frames, dark grey doors |
| 38 | House `ja6te2kh` | pale grey pebbledash, dark grey roof tiles, white frames, red door |
| 39 | House `ja6te2kh` | buff-brown brick, brown roof tiles, white frames, pale blue door |
| 40 | House `ja6te2kh` | brown brick downstairs, white boarding upstairs, grey roof tiles, white frames, orange-brown wood door |
| 41 | House `ja6te2kh` | new smooth cream render, dark grey roof tiles, grey frames, dark grey door |
| 42 | VictorianTerraceHouse `qfn6cfjv` | dark sooty red brick, painted cream stone sills, Welsh slate roof, dark green door |
| 43 | VictorianTerraceHouse `qfn6cfjv` | yellow-buff colliery brick, red brick window arches, slate roof, white frames, brown door |
| 44 | VictorianTerraceHouse `qfn6cfjv` | front painted white, side and back red brick, slate roof, black door |
| 45 | BrickTerracedHouse `o7qvar85` | yellow-buff colliery brick, slate roof, white frames, navy door |
| 46 | BrickTerracedHouse `o7qvar85` | dark brown-red brick, painted black sills, slate roof, white frames, red door |
| 47 | BrickTerracedHouse `o7qvar85` | front rendered in pale grey, red brick at the back, brown tile roof, white frames, white door |
| 48 | VictorianTerraceHouse `k6ilm3yo` | dark plum brick, cream stone bay, slate roof, white sashes, black door |
| 49 | VictorianTerraceHouse `k6ilm3yo` | orange-red brick, bay painted pale green, slate roof, cream sashes, dark green door |
| 50 | VictorianTerraceHouse `k6ilm3yo` | front painted pale blue, white bay, slate roof, white sashes, navy door |
| 51 | TerracedHouse `dfcrutfw` | dark red brick, white painted stone, slate roof, burgundy door |
| 52 | TerracedHouse `dfcrutfw` | buff brick, brown tile roof, white plastic frames, white door |
| 53 | TerracedHouse, retextured `1wziw98c` | red-brown brick, cream stone, slate roof, dark blue door with a plain unmarked surface |
| 54 | TerracedHouse, retextured `1wziw98c` | front painted cream, slate roof, white frames, dark red door with a plain unmarked surface |
| 55 | VictorianTerraceHouse `tyeutkk8` | deep red brick, honey sandstone surrounds, slate roof, oxblood door |
| 56 | VictorianTerraceHouse `tyeutkk8` | pale buff brick, red brick bands, slate roof, white frames, sage green door |
| 57 | Cottage `ypf7j95o` | the same boarded-up house lived in again: clean windows with white frames, brown brick, grey roof tiles, blue door |
| 58 | TownhouseFacade `rx8tv15v` | the same house with a plain wall beside the door, red brick, cream surrounds, slate roof, dark green door |
| 59 | BoxwoodShrub `lfdzx988` | dark glossy laurel green leaves |
| 60 | BoxwoodShrub `lfdzx988` | yellow-green variegated leaves |
| 61 | BoxwoodShrub `lfdzx988` | mid green leaves with small pink flowers |

Rows for `1wziw98c` and `rx8tv15v` also remove the number painted into the original picture.

## 5. More houses

For the districts where two models carry whole streets. Target 10,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 62 | TerraceFlatFront | 5.0 x 8.2 x 8.0 | Mid-terrace two-up two-down Victorian house, flat front, one window and a door downstairs, two windows upstairs, simple gabled slate roof, one chimney | Dark sooty red brick, painted stone sills, slate roof, white sash windows, dark green door |
| 63 | PitCottage | 5.2 x 6.4 x 7.0 | Low mid-terrace colliery cottage, one and a half storeys, one window and a door downstairs, one small gabled dormer in the roof, one big chimney | Yellow-buff colliery brick, red brick arches, slate roof, white frames, dark blue door |
| 64 | PitTerraceStone | 5.4 x 7.8 x 7.5 | Mid-terrace two-storey pit village house, flat front, square windows with heavy stone lintels, one chimney | Coursed honey-grey sandstone darkened by soot, slate roof, white frames, black door |
| 65 | TerraceBayDormer | 5.4 x 9.4 x 8.5 | Mid-terrace Victorian house, two-storey square bay window, door beside it under a stone arch, one gabled attic dormer, tall chimney | Red-orange brick, cream stone bay, slate roof, white sash windows, burgundy panelled door |
| 66 | EdwardianTerraceGable | 5.8 x 9.2 x 9.0 | Mid-terrace Edwardian house, ground-floor bay window, small timber gable over the upstairs window, recessed porch, one chimney | Smooth red brick, white painted timber gable and porch, slate roof, stained dark oak door |
| 67 | AgedMinersHomes | 12.0 x 5.2 x 7.0 | Pair of mirrored single-storey miners' cottages, steep gabled roof, small gabled porch to each door, one shared chimney | Red brick with cream brick bands, slate roof, white frames, dark green doors |
| 68 | SemiCouncil1950s | 12.6 x 7.8 x 7.5 | Pair of mirrored 1950s council semi-detached houses, low-pitched gabled roof, wide windows, doors at the outer ends under flat concrete canopies, one shared chimney | Buff-brown brick, brown concrete tiles, white plastic frames, one red door and one green door |
| 69 | SemiChalet1930s | 13.4 x 7.6 x 9.0 | Pair of mirrored 1930s chalet semi-detached houses, long roof sweeping down low over the doors at each side, wide shallow bays, one shared chimney | Red-brown brick, cream render upstairs, red clay tiles, white frames, dark brown doors |
| 70 | FourInABlock | 13.0 x 8.2 x 8.5 | Block of four council cottage flats, two storeys, hipped roof, two doors at the front and one door on each side wall, even rows of windows, two chimneys | Grey pebbledash over a red brick base, brown tiles, white frames, blue doors |
| 71 | BungalowPair | 14.0 x 5.2 x 8.0 | Pair of mirrored 1960s semi-detached bungalows, shallow gabled roof, large picture windows, doors at the outer sides | Pale brown brick, white panels under the windows, brown tiles, white frames, one yellow door and one blue door |
| 72 | Maisonettes1960s | 24.0 x 11.0 x 9.0 | Four-storey block of 1960s council maisonettes, long open access balcony on the third floor, glazed stair at one end, flat roof | Brown brick, pale concrete balcony edges, coloured panels in faded blue, white frames |
| 73 | ModernDetachedSmall | 7.4 x 8.2 x 8.0 | Small detached 2000s house, gabled roof, one front bay window, small pitched canopy over the central door | Buff brick, dark grey tiles, white frames, dark red door |
| 74 | ModernTownhouse | 5.0 x 10.2 x 9.0 | Mid-terrace modern three-storey townhouse, garage door and front door downstairs, tall windows with a small metal balcony on the first floor, gabled roof | Red multi-coloured brick, cream render on the middle floor, grey tiles, grey frames, white garage door |
| 75 | ModernApartments | 24.0 x 13.0 x 14.0 | Four-storey 2000s apartment block, stepped front, stacked small balconies, glazed central entrance, shallow curved metal roof | Buff brick, white render and cedar panels, grey metal roof and frames |

## 6. More shops and pubs

The town centre uses eight shop models for about 460 shops. Every sign board stays blank: the game writes the names. Target 10,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 76 | ShopVictorianThreeStorey | 6.2 x 11.5 x 10.0 | Mid-row Victorian shop, three storeys, timber shopfront with a recessed door, blank sign board, two sash windows on each upper floor, ornate parapet | Red brick, cream stone trim, dark blue painted shopfront, blank cream sign board, slate roof |
| 77 | ShopStoneGeorgian | 7.0 x 11.0 x 11.0 | Mid-row Georgian town building, three storeys, plain stone front with tall sash windows, wide shop window and blank sign board downstairs | Honey-grey sandstone darkened by soot, black painted shopfront, blank black sign board, slate roof |
| 78 | ShopArtDeco | 10.0 x 10.0 x 12.0 | Mid-row 1930s art deco shop, two tall storeys, stepped parapet, long horizontal metal windows upstairs, wide glazed shopfront with a blank sign board | Cream glazed tiles, green metal frames, black tiled base |
| 79 | Shop1960s | 8.0 x 8.0 x 12.0 | Mid-row 1960s shop, two storeys, flat roof, large grid of windows upstairs, full-width glass shopfront under a flat concrete canopy with a blank sign board | Brown brick sides, pale concrete frame, faded turquoise panels, aluminium shopfront |
| 80 | TakeawaySmall | 5.2 x 7.8 x 8.0 | Small mid-row takeaway, two storeys, wide window and a door at one side, blank sign board, one window upstairs, metal flue at the back | Red brick painted white upstairs, stainless steel shopfront, blank red sign board, slate roof |
| 81 | ParadeFlatsAbove | 20.0 x 9.0 x 10.0 | 1950s shopping parade of four equal shops under one long flat canopy, blank sign boards, two storeys of flats above with small balconies | Red-brown brick, cream painted balconies, brown tiles, white frames |
| 82 | BankCornerStone | 12.0 x 12.0 x 14.0 | Grand Edwardian bank on a street corner, entrance across the cut-off corner, tall arched ground-floor windows, heavy cornice | Pale Portland stone, dark wood doors, slate roof, black railings under the windows |
| 83 | CoopStore1900s | 16.0 x 12.0 x 14.0 | Large Edwardian co-operative store, three storeys, three front gables, wide shop windows, clock face space left as a plain round stone | Red brick with cream terracotta bands, slate roof, dark green shopfronts, blank green sign boards |
| 84 | PubVictorianCorner | 10.0 x 10.5 x 12.0 | Victorian corner pub, two storeys, entrance across the corner, arched etched windows, small round corner turret, blank sign boards on both sides | Dark red brick, glossy green tiles downstairs, cream stone trim, slate roof, blank black sign boards |
| 85 | PubCottage | 14.0 x 7.5 x 8.0 | Old low village pub, two storeys, long whitewashed front, small windows, central porch, two end chimneys | White painted stone, black window frames and door, slate roof |
| 86 | MarketHall | 30.0 x 10.0 x 22.0 | Victorian covered market hall, brick walls with tall arches, iron and glass roof with a raised centre, three wide entrances | Red brick, cream stone arches, dark green ironwork, dull glass roof |
| 87 | CinemaBingo | 18.0 x 13.0 x 28.0 | 1930s cinema later used for bingo, tall stepped front, curved canopy over five glass doors, blank sign board | Red-brown brick, cream tiled front, faded red canopy, chrome door frames |

## 7. Public buildings

One or two of each: these are the landmarks that make districts different. Target 15,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 88 | PrimarySchool1960s | 36.0 x 6.0 x 18.0 | 1960s single-storey primary school, flat roofs at two heights, long bands of windows, taller hall block, glazed entrance | Brown brick, white window bands, faded blue and yellow panels |
| 89 | CarnegieLibrary | 18.0 x 9.0 x 14.0 | Edwardian public library, one tall storey, central arched entrance under a small dome, large windows each side | Red brick, pale stone entrance and bands, green copper dome, dark wood doors |
| 90 | MethodistChapel | 10.0 x 10.0 x 16.0 | Plain Victorian chapel, gabled front, tall round-arched windows, double doors at the top of three steps | Dark red brick, cream brick arches, slate roof, dark blue doors |
| 91 | MinersWelfareHall | 16.0 x 9.0 x 14.0 | Edwardian miners' institute, two storeys, wide gabled front, central entrance with a small balcony, blank stone panel | Red brick, honey stone trim, slate roof, dark green doors |
| 92 | PoliceStation1960s | 24.0 x 11.0 x 14.0 | 1960s three-storey police station, flat roof, regular windows, glazed entrance under a flat canopy, garage doors at one end | Brown brick, concrete bands, dark blue panels |
| 93 | HealthCentre | 24.0 x 5.5 x 16.0 | 1990s single-storey health centre, big pyramid roof, wide sheltered entrance, low windows | Buff brick, blue metal trim, grey tiles |
| 94 | FireStation | 22.0 x 8.0 x 14.0 | 1950s fire station, three tall red folding doors, low offices beside them, square drill tower behind | Red-brown brick, red doors, white frames |
| 95 | TrainStation | 28.0 x 9.0 x 10.0 | Victorian railway terminus building, single storey with taller central gable, long iron and glass canopy along the front | Honey-grey sandstone, slate roof, cream and dark green ironwork |
| 96 | CricketPavilion | 12.0 x 6.0 x 6.0 | Small sports pavilion, covered veranda along the front, hipped roof, small clock-free turret, shuttered windows | White painted boards, green trim, red-brown tiles |
| 97 | PublicToilets | 7.0 x 3.6 x 5.0 | Small 1930s public toilet block, flat roof, two separate entrances, narrow high windows | Red brick, cream tiled band, dark green doors |

## 8. Industry, docks and railway

For the quay, the trading estates, the pit and the line into Brack Station. Target 10,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 98 | WorkshopRow | 18.0 x 5.0 x 9.5 | Row of three small joined brick workshops, sawtooth roof, each with a roller shutter and a side door | Sooty red brick, corrugated grey roof, shutters in faded blue, green and red |
| 99 | WorkshopSingle | 13.0 x 5.2 x 9.5 | Single brick workshop, gabled corrugated roof, one large sliding door, one small door, high metal windows | Painted white brick over red, rusty corrugated roof, dark green sliding door |
| 100 | SteelShedLarge | 22.0 x 8.0 x 16.0 | Large older steel shed, corrugated walls and roof, two tall sliding doors, strip rooflights, small brick office on one corner | Faded green corrugated metal with rust, brick base, grey roof |
| 101 | TradeUnitModern | 22.0 x 7.5 x 16.0 | Modern trade counter unit, flat metal box with a glazed corner entrance, one roller shutter, blank sign board | Dark grey metal cladding, orange trim, glass corner, blank white sign board |
| 102 | CarGarageMOT | 16.0 x 6.0 x 14.0 | Backstreet car repair garage, two open-height roller doors, small office with a window, gabled roof, blank sign board | White painted brick, blue doors, corrugated grey roof, blank blue sign board |
| 103 | ShipyardShed | 40.0 x 20.0 x 26.0 | Huge shipyard fabrication shed, very tall sliding doors at the front, sloping roof with vents, rows of high windows | Rusty grey-blue corrugated steel, dirty glass, brick base |
| 104 | PitHeadgear | 12.0 x 22.0 x 10.0 | Colliery winding tower, steel lattice legs, two large winding wheels at the top, small brick engine house at its foot | Dark red painted steel with rust, sooty brick |
| 105 | Gasholder | 26.0 x 18.0 x 26.0 | Old gasholder, round guide frame of iron columns and rings around a low round steel tank | Dull green iron with rust, grey-green tank |
| 106 | SignalBox | 4.5 x 7.0 x 3.6 | Railway signal box, brick lower floor, timber upper floor with windows all round, outside wooden steps, gabled roof | Red brick, cream and green timber, slate roof |
| 107 | Substation | 4.2 x 3.2 x 3.6 | Small brick electricity substation, flat concrete roof, double metal doors, vents | Brown brick, dark green metal doors |

## 9. Trees

The town has only seven tree models for about 2,700 trees. Summer leaf, so they match. Keep crowns full and rounded with no single flat cards. Target 10,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 108 | TreeSycamore | 11 x 14 x 11 | Large mature sycamore tree, broad dense rounded crown, short thick trunk | Mid green leaves, grey-brown flaking bark |
| 109 | TreeLimeStreet | 7 x 12 x 7 | Tall street lime tree, neat oval crown starting 3 m up, straight trunk | Bright mid green leaves, dark grey bark |
| 110 | TreeBirch | 5 x 10 x 5 | Slender silver birch tree, light airy drooping crown | Small light green leaves, white peeling bark with black marks |
| 111 | TreeBirchClump | 6 x 9 x 6 | Clump of three thin silver birch trunks growing from one point, light joined crown | Small light green leaves, white bark with black marks |
| 112 | TreeRowan | 4 x 6 x 4 | Small rowan tree, upright open crown with clusters of berries | Fine green leaves, bunches of orange-red berries, smooth grey bark |
| 113 | TreeHawthorn | 5 x 5 x 5 | Old windswept hawthorn tree leaning slightly, twisted trunk, dense low crown | Small dark green leaves, a scatter of white blossom, rough brown bark |
| 114 | TreeCherryBlossom | 5 x 5.5 x 5 | Garden cherry tree in blossom, wide vase-shaped crown | Pale pink blossom, few bronze leaves, shiny red-brown bark |
| 115 | TreeCopperBeech | 12 x 14 x 12 | Large park copper beech tree, huge dense dome of leaves almost to the ground | Dark purple-red leaves, smooth grey bark |
| 116 | TreeHorseChestnut | 11 x 13 x 11 | Mature horse chestnut tree, heavy domed crown, low spreading branches | Large dark green leaves with upright white flower spikes, grey-brown bark |
| 117 | TreeAsh | 9 x 14 x 9 | Tall ash tree, open airy crown, forked trunk | Light green feathery leaves, pale grey ridged bark |
| 118 | TreeWillow | 10 x 10 x 10 | Weeping willow, long hanging branches reaching close to the ground | Pale yellow-green narrow leaves, deep brown bark |
| 119 | TreeAlder | 5 x 9 x 5 | Waterside alder tree, narrow cone-shaped crown, two trunks | Dark green round leaves, dark brown bark |
| 120 | TreeScotsPine | 7 x 13 x 7 | Mature Scots pine, tall bare trunk with a flat uneven crown at the top | Blue-green needles, orange-brown upper bark |
| 121 | TreeHolly | 3 x 5 x 3 | Holly tree, dense narrow cone down to the ground | Glossy dark green leaves, a few red berries |
| 122 | TreeAppleGarden | 3.5 x 3.5 x 3.5 | Small old garden apple tree, crooked trunk, low round crown | Mid green leaves, small red-green apples, lichen-covered bark |
| 123 | TreeYoungStaked | 1.6 x 4 x 1.6 | Newly planted young street tree, thin trunk tied to two wooden stakes, small crown | Fresh green leaves, pale wood stakes |
| 124 | TreePollarded | 4 x 7 x 4 | Pollarded street plane tree, thick trunk with knobbly cut branch ends and short leafy growth | Mid green leaves, patchy cream and grey bark |
| 125 | TreeDead | 5 x 8 x 5 | Dead bare tree with broken branches | Bleached grey-brown wood |

## 10. Shrubs, hedges and flowers

One boxwood shrub is used about 6,800 times: this section changes the look of every garden. Please keep these low in triangles. Target 3,000 triangles, 1K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 126 | ShrubLaurel | 1.6 x 1.6 x 1.5 | Dense rounded laurel bush | Large glossy dark green leaves |
| 127 | ShrubHydrangea | 1.2 x 1.1 x 1.2 | Hydrangea bush covered in round flower heads | Mid green leaves, faded blue and pink flowers |
| 128 | ShrubRhododendron | 2.2 x 1.9 x 2.0 | Wide rhododendron bush in flower | Dark green leaves, purple-pink flowers |
| 129 | ShrubForsythia | 1.5 x 1.7 x 1.5 | Loose arching forsythia bush in flower | Bright yellow flowers, thin brown stems, few green leaves |
| 130 | ShrubFuchsia | 1.1 x 1.2 x 1.1 | Arching fuchsia bush with hanging flowers | Small green leaves, red and purple flowers |
| 131 | ShrubLavender | 0.7 x 0.6 x 0.7 | Rounded lavender clump with upright flower spikes | Grey-green leaves, purple flowers |
| 132 | ShrubRose | 1.0 x 1.2 x 1.0 | Garden rose bush with open blooms | Dark green leaves, deep red roses |
| 133 | ShrubPampas | 1.6 x 2.4 x 1.6 | Pampas grass clump with tall feathery plumes | Pale green leaves, cream plumes |
| 134 | ShrubBuddleia | 1.8 x 2.4 x 1.6 | Wild leggy buddleia bush growing from waste ground | Grey-green leaves, purple flower spikes |
| 135 | Gorse | 1.8 x 1.4 x 1.7 | Dense spiky gorse bush | Dark green spines, yellow flowers |
| 136 | Brambles | 2.4 x 1.0 x 1.8 | Low spreading tangle of brambles | Dull green leaves, reddish stems, a few blackberries |
| 137 | Nettles | 1.2 x 0.9 x 0.8 | Patch of tall stinging nettles | Mid green jagged leaves |
| 138 | Fern | 1.0 x 0.8 x 1.0 | Large woodland fern | Fresh green fronds, a few brown |
| 139 | GrassTuftLong | 0.8 x 0.6 x 0.7 | Tuft of long uncut grass with seed heads | Green fading to straw |
| 140 | WeedsPavement | 0.5 x 0.25 x 0.3 | Small clump of weeds and dandelions as grows along a wall | Green leaves, two yellow flowers |
| 141 | ReedsBank | 1.4 x 1.8 x 0.9 | Clump of canal-side reeds and bulrushes | Green blades, brown bulrush heads |
| 142 | IvyWallPanel | 2.0 x 2.0 x 0.25 | Flat patch of ivy climbing a wall, uneven outline | Dark green leaves with paler veins |
| 143 | HedgePrivet | 2.0 x 1.2 x 0.6 | Neatly clipped straight privet hedge section | Fresh mid green small leaves |
| 144 | HedgeBeech | 2.0 x 1.7 x 0.7 | Clipped straight beech hedge section | Mid green leaves with some copper-brown |
| 145 | HedgeConifer | 2.0 x 2.4 x 0.9 | Tall straight conifer hedge section | Dark yellow-green soft foliage |
| 146 | HedgeWild | 3.0 x 1.9 x 1.4 | Uneven field hedge section of mixed hawthorn and bramble | Mixed greens, small white flowers |
| 147 | FlowerBedMixed | 1.8 x 0.6 x 0.7 | Low row of mixed garden bedding flowers | Red, white and yellow flowers over green leaves |
| 148 | FlowerBedCouncil | 2.4 x 0.4 x 1.2 | Neat park flower bed block, short flowers in tidy bands | Red and orange flowers, dark leaves, brown soil |
| 149 | Daffodils | 0.8 x 0.4 x 0.6 | Clump of daffodils | Yellow flowers, blue-green leaves |
| 150 | VegetableRow | 2.0 x 0.5 x 0.6 | Allotment row of cabbages and leeks | Blue-green cabbages, dark green leeks, brown soil |

## 11. Gardens and yards

So that no two gardens on a street look alike. Target 4,000 triangles, 1K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 151 | ShedPent | 1.9 x 2.0 x 1.3 | Small garden shed with a single sloping roof, one door, one window | Weathered grey-brown boards, green felt roof |
| 152 | ShedLarge | 3.0 x 2.4 x 2.4 | Larger garden shed with double doors and a side window | Dark brown stained boards, black felt roof |
| 153 | ShedPlastic | 1.8 x 2.0 x 1.6 | Modern plastic garden shed with double doors | Grey-beige plastic |
| 154 | Greenhouse | 1.9 x 2.1 x 2.5 | Small aluminium greenhouse with a sliding door | Silver frame, slightly dirty glass |
| 155 | GreenhouseHomemade | 2.2 x 2.0 x 2.6 | Allotment greenhouse made from old window frames and boards | Mixed peeling white and green paint, dusty glass |
| 156 | Summerhouse | 2.6 x 2.6 x 2.2 | Small garden summerhouse with glazed double doors | Pale sage green painted wood, felt roof |
| 157 | CoalBunker | 1.2 x 1.1 x 1.0 | Old concrete coal bunker with a sloping lid | Stained grey concrete |
| 158 | OuthouseBrick | 1.8 x 2.4 x 1.6 | Small brick outhouse for a back yard, sloping roof, plank door | Red brick, slate roof, peeling green door |
| 159 | Trampoline | 3.0 x 2.4 x 3.0 | Round garden trampoline with a safety net | Black mat, blue padding, dark net |
| 160 | PaddlingPool | 1.8 x 0.4 x 1.8 | Round inflatable paddling pool | Faded blue and yellow plastic |
| 161 | PatioSet | 2.2 x 0.9 x 2.2 | Round garden table with four matching chairs | Dark green metal, slightly rusty |
| 162 | GardenBenchWood | 1.5 x 0.9 x 0.6 | Plain wooden garden bench | Silvery weathered wood |
| 163 | SunLounger | 0.7 x 0.9 x 1.9 | Folding sun lounger | White frame, faded striped fabric |
| 164 | WashingLineLoaded | 3.6 x 1.9 x 0.4 | Washing line between two posts with shirts, towels and sheets pegged on it | White, blue and faded red cloth, grey posts |
| 165 | RaisedBed | 2.4 x 0.5 x 1.2 | Wooden raised vegetable bed full of plants | Rough brown timber, dark soil, green vegetables |
| 166 | CompostBin | 0.8 x 0.9 x 0.8 | Plastic compost bin with a lid | Dark green plastic |
| 167 | LogStore | 1.4 x 1.4 x 0.6 | Small open log store filled with logs | Pale brown wood |
| 168 | RabbitHutch | 1.2 x 1.0 x 0.6 | Two-storey rabbit hutch | Honey-brown wood, wire mesh, green felt roof |
| 169 | PigeonLoft | 3.6 x 2.6 x 2.2 | North East pigeon loft, long shed with landing boards and small openings | Green and white striped boards, black felt roof |
| 170 | GardenGnomes | 0.8 x 0.5 x 0.4 | Group of three different garden gnomes | Red, blue and green paint, chipped |
| 171 | PotsGroup | 0.9 x 0.7 x 0.6 | Group of five mixed plant pots with small flowers | Terracotta and glazed blue pots, pink and white flowers |
| 172 | OldBathPlanter | 1.7 x 0.8 x 0.8 | Old white bath used as a planter, overgrown with flowers | Chipped white enamel, green leaves, yellow flowers |

## 12. Boundaries and gates

Straight pieces the game repeats along each plot line. The town has about 140 km of fence and 100 km of wall, so ends must be square and flat. Target 1,000 triangles, 1K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 173 | FenceClosePlain | 1.83 x 1.8 x 0.1 | Plain closeboard timber fence panel with a gravel board | Weathered brown-grey wood |
| 174 | FenceWaney | 1.83 x 1.6 x 0.08 | Overlapping wavy-edged timber fence panel | Orange-brown wood fading to grey |
| 175 | FenceHitMiss | 1.83 x 1.8 x 0.12 | Modern hit-and-miss vertical slat fence panel | Pale treated timber |
| 176 | FenceConcretePost | 1.83 x 1.8 x 0.12 | Timber fence panel set between grooved concrete posts | Brown wood, stained grey concrete |
| 177 | WallBrickCoping | 2.0 x 0.75 x 0.24 | Low red brick garden wall section with a flat stone coping | Red brick, grey stone coping |
| 178 | WallBrickPierced | 2.0 x 0.9 x 0.2 | 1960s garden wall section made of patterned open concrete blocks on a brick base | White painted blocks, brown brick |
| 179 | WallYardBrick | 2.0 x 2.0 x 0.24 | Tall Victorian back yard wall section with a rounded brick top | Old sooty red brick, patched mortar |
| 180 | WallSandstone | 2.0 x 1.1 x 0.4 | Rough coursed sandstone wall section with upright stones along the top | Honey-grey sandstone, moss |
| 181 | RailingVictorian | 2.0 x 1.0 x 0.1 | Iron railing section with spear tops on a low stone kerb | Glossy black iron, grey stone |
| 182 | RailingPark | 2.0 x 1.2 x 0.08 | Park bow-top railing section | Dark green painted metal |
| 183 | GateDriveIron | 2.8 x 1.1 x 0.1 | Pair of closed iron driveway gates with scroll tops | Black iron |
| 184 | GateDriveWood | 2.8 x 1.2 x 0.1 | Pair of closed timber driveway gates | Dark brown stained wood |
| 185 | GateYardPlank | 0.95 x 1.9 x 0.08 | Tall closed plank yard door with a frame and latch | Peeling dark green paint |
| 186 | GateYardPlankBlue | 0.95 x 1.9 x 0.08 | Tall closed plank yard door with a small arched top | Faded blue paint |
| 187 | GateGardenPicket | 0.95 x 1.0 x 0.06 | Low closed picket garden gate | White painted wood |
| 188 | PierBrick | 0.45 x 1.3 x 0.45 | Square brick gate pier with a stone cap | Red brick, grey stone cap |

## 13. Streets, squares and parks

Signs stay blank or picture-only: the game adds lettering. Target 4,000 triangles, 1K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 189 | LampVictorian | 0.6 x 4.5 x 0.6 | Victorian-style lamp post with a four-sided lantern | Black iron, frosted glass |
| 190 | LampConcrete | 0.5 x 6.5 x 1.6 | 1960s concrete street lamp with a curved arm | Stained grey concrete, metal lantern |
| 191 | BusStopPole | 0.5 x 2.8 x 0.2 | Bus stop pole with a blank flag and a small timetable case | Grey pole, blank yellow flag |
| 192 | BusShelterBrick | 3.6 x 2.6 x 1.6 | Old brick bus shelter with an open front and a bench inside | Red-brown brick, flat concrete roof |
| 193 | PillarBoxRed | 0.5 x 1.65 x 0.5 | Traditional British cylindrical pillar box | Glossy red paint, black base |
| 194 | SignGiveWay | 0.75 x 2.6 x 0.1 | British upside-down triangle road sign on a pole | White triangle with a red border, blank centre, grey pole |
| 195 | SignNoEntry | 0.6 x 2.6 x 0.1 | British no entry road sign on a pole | Red disc with a white bar, grey pole |
| 196 | SignFinger | 1.2 x 2.8 x 1.2 | Town centre fingerpost with four blank arms | Black post, blank blue arms |
| 197 | ZebraBeacon | 0.35 x 3.2 x 0.35 | British zebra crossing beacon | Black and white striped pole, orange globe |
| 198 | BollardIron | 0.25 x 1.0 x 0.25 | Cast iron bollard | Black paint with a white band |
| 199 | TelecomCabinet | 1.2 x 1.4 x 0.45 | Large green broadband street cabinet | Dark green metal, scuffed |
| 200 | TelegraphPole | 1.0 x 8.0 x 0.4 | Wooden telegraph pole with a small top bracket and step pegs | Dark brown tarred wood |
| 201 | BenchPark | 1.8 x 0.9 x 0.7 | Park bench with cast iron ends and wooden slats | Black iron, brown wood |
| 202 | BenchMemorial | 1.6 x 0.9 x 0.6 | Solid oak memorial bench | Silvery oak |
| 203 | BinPark | 0.6 x 1.0 x 0.6 | Round park litter bin with a slatted outside | Brown wood slats, black metal |
| 204 | Bandstand | 8.0 x 6.5 x 8.0 | Eight-sided Victorian park bandstand with a raised floor and ornate roof | Cream and green ironwork, grey lead roof |
| 205 | WarMemorial | 3.0 x 6.0 x 3.0 | Stone cross war memorial on three steps | Pale weathered stone |
| 206 | FountainPark | 4.0 x 3.0 x 4.0 | Victorian stone park fountain with a round basin | Weathered grey stone, green stains |
| 207 | ClimbingFrame | 4.0 x 2.8 x 3.5 | Modern playground climbing frame with a slide | Blue and yellow metal, brown posts |
| 208 | SpringRocker | 0.9 x 0.9 x 0.4 | Playground spring rocker shaped like a duck | Yellow panel, blue spring |
| 209 | BowlingGreenShelter | 4.0 x 2.6 x 1.8 | Open-fronted wooden park shelter with a bench | Dark green boards, red tile roof |
| 210 | Goalposts | 7.3 x 2.4 x 1.8 | Full-size football goal with a net | White posts, white net |
| 211 | Gravestones | 3.0 x 1.2 x 0.6 | Row of three different old gravestones, slightly leaning | Weathered grey stone, moss |
| 212 | StoneAngelGrave | 1.2 x 2.2 x 1.0 | Victorian stone angel grave monument | Pale weathered stone, dark stains |
| 213 | MarketStallFruit | 3.0 x 2.6 x 2.0 | Market stall with a striped canopy and crates of fruit and vegetables | Green and white canopy, wooden crates |
| 214 | CafeTables | 2.4 x 0.9 x 2.2 | Pavement cafe table with two chairs | Black metal, wooden tops |

## 14. River, canal, railway and yards

So the quay, canal and works don't stand empty. Target 10,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 215 | NarrowboatA | 2.1 x 2.6 x 15.0 | British canal narrowboat moored, long low cabin with round windows | Dark green and red paint, black hull |
| 216 | NarrowboatB | 2.1 x 2.5 x 12.0 | Shabby canal narrowboat with logs and plants on the roof | Faded navy and cream paint, black hull |
| 217 | TugBoat | 6.0 x 8.0 x 18.0 | Old river tug boat | Red hull, white cabin, black funnel, rust |
| 218 | FishingCoble | 2.2 x 1.8 x 8.0 | Northumbrian coble, open wooden fishing boat with a high bow | Blue and white painted wood |
| 219 | DockCrane | 8.0 x 24.0 x 12.0 | Riverside dock crane on four tall legs with a long lifting arm | Faded blue-grey steel, rust |
| 220 | CanalLockGate | 5.5 x 4.0 x 1.2 | Pair of closed wooden canal lock gates with balance beams | Black tarred wood, white painted beam ends |
| 221 | MooringBollard | 0.5 x 0.6 x 0.5 | Cast iron quayside mooring bollard | Black iron, rust |
| 222 | LobsterPots | 1.6 x 1.0 x 1.2 | Stack of lobster pots with rope and floats | Blue rope, green net, orange floats |
| 223 | ShippingContainerRed | 2.44 x 2.6 x 6.06 | Closed 20-foot shipping container | Faded red corrugated steel, rust |
| 224 | ShippingContainerBlue | 2.44 x 2.6 x 6.06 | Closed 20-foot shipping container | Faded blue corrugated steel, rust |
| 225 | Portacabin | 6.0 x 2.8 x 2.6 | Site cabin with a door, two windows with mesh covers | Pale grey metal, dark blue trim |
| 226 | ScrapHeap | 5.0 x 2.4 x 4.0 | Heap of scrap metal and car parts | Rusty brown, dull silver, faded paint |
| 227 | TimberStack | 4.0 x 1.4 x 1.4 | Neat stack of long timber boards | Pale new wood |
| 228 | CableDrum | 1.6 x 1.6 x 1.0 | Large empty wooden cable drum | Weathered pale wood |
| 229 | OilTank | 2.4 x 2.2 x 1.4 | Outdoor fuel tank on brick supports | Dark green metal, stained |
| 230 | TrainUnit | 2.8 x 3.8 x 20.0 | Two-door diesel commuter train carriage with a driver's cab at one end | White and dark blue paint, black windows |
| 231 | LevelCrossingBarrier | 6.0 x 1.4 x 0.6 | Lowered railway level crossing barrier with its machine box | Red and white striped arm, grey box |

## 15. Vehicles

About 2,200 cars are parked round the town. Each one here also helps the traffic. Target 10,000 triangles, 2K texture.

| # | Name | Size | Shape prompt | Texture prompt |
|---|---|---|---|---|
| 232 | CarHatchbackSmall | 1.7 x 1.5 x 3.8 | Small 2000s five-door hatchback | Silver paint, dark glass, black trim |
| 233 | CarHatchbackOld | 1.65 x 1.4 x 3.9 | Tired 1990s three-door hatchback | Faded red paint, rust spots, dark glass |
| 234 | CarSaloon | 1.8 x 1.45 x 4.6 | Ordinary 2000s four-door saloon | Dark blue paint, dark glass |
| 235 | CarEstate | 1.8 x 1.5 x 4.7 | Family estate car with roof rails | Dark green paint, dark glass |
| 236 | CarSUV | 1.9 x 1.7 x 4.5 | Modern family SUV | White paint, black trim, dark glass |
| 237 | CarMPV | 1.8 x 1.65 x 4.4 | Family people carrier | Grey-blue paint, dark glass |
| 238 | TaxiSaloon | 1.8 x 1.6 x 4.6 | Saloon taxi with a blank roof light | White paint, dark glass, blank yellow roof light |
| 239 | VanSmall | 1.8 x 1.85 x 4.4 | Small tradesman's van with a ladder on the roof | Plain white paint, dirty lower panels |
| 240 | VanLarge | 2.0 x 2.5 x 5.9 | Large high-roof delivery van | Plain dark blue paint, dark glass |
| 241 | TipperTruck | 2.1 x 2.4 x 5.6 | Small tipper truck with a caged back | White cab, rusty grey tipper body |
| 242 | BinLorry | 2.5 x 3.4 x 9.5 | British council bin lorry | White cab, dark green body, plain sides |
| 243 | Caravan | 2.2 x 2.6 x 6.0 | Touring caravan on its stand | Cream panels, brown stripe |
| 244 | MobilityScooter | 0.65 x 1.2 x 1.3 | Mobility scooter with a basket | Dark red plastic, black seat |
| 245 | Forklift | 1.15 x 2.1 x 3.2 | Counterbalance forklift truck with an open cab and lowered forks | Yellow body, black mast, worn paint |
| 246 | VendingMachine | 0.9 x 1.83 x 0.8 | Glass-fronted snack vending machine | Dark red cabinet, black trim, coloured packets behind glass |
| 247 | SecurityHut | 2.0 x 2.45 x 2.0 | Small security gatehouse hut with windows on every side and a flat roof | Pale grey panels, blue trim, scuffed |

## Not needed

The game makes these itself, to fit each street: roads, kerbs, pavements, road markings, grass, water, house numbers, shop
names, street name lettering and bridges.

## When they're done

Export as FBX, textures included, and put them in a new folder called `NEW_BUILDINGS` inside `HARD_GRAFT_ASSETS`. Use the
names above so I can match each file to its row.
