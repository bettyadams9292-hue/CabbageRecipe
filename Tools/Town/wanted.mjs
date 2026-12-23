// Docs/BUILDINGS_WANTED.md (rows 1-29 kept as they were) and Docs/sloyd-queue-variety.tsv, from one list.
import { readFileSync, writeFileSync } from 'node:fs';
const old = readFileSync(process.argv[2], 'utf8').replace(/\r/g, ''), plan = JSON.parse(readFileSync('Logs/town/plan.json'));
const used = {}; for (const p of plan.ps) used[p.model] = (used[p.model] || 0) + 1; for (const i of [...plan.D.items, ...plan.D.gates]) used[i.m] = (used[i.m] || 0) + 1; for (const m of ['q5992fok', 'u3y87se0']) used[m] = Math.round(used[m] / 2);
const LIGHT = 'Muted, weathered, realistic colours, plain unmarked surfaces. Photorealistic, North East England, even flat daylight, real-world scale, game-ready.';
const TAIL = {
  building: 'The building stands alone, its walls ending flush at ground level, every side finished, with ordinary windows and a back door at the rear.',
  row: 'Both side walls are completely blank flat brick from front to back. The building stands alone, its walls ending flush at ground level, with ordinary windows and a back door at the rear.',
  object: 'One single object standing on its own, complete from every side, its base flat at ground level.',
  tree: 'One single tree, natural and slightly uneven, seen complete from every side, the trunk ending flush at ground level.',
  plant: 'One single plant, natural and slightly uneven, complete from every side, its stems ending flush at ground level.',
  panel: 'One straight section with flat square ends so that copies join in a line, the same on both faces, its base flat at ground level.' };
const BRICK = 'Fine brick courses at true size, dark window glass.';
let n = 29; const secs = []; const sec = (title, note, tail, poly, tex, rows) => secs.push({ title, note, tail, poly, tex, rows: rows.map(([name, size, shape, mat, t]) => ({ n: ++n, name, size, shape, mat, tail: t || tail, poly, tex })) });

// ------------------------------------------------------------------ colour versions
const RE = [
  ['q5992fok', 'SemiDetachedHouse', [['A', 'cream painted render all over, red clay roof tiles, white frames, bottle green doors'], ['B', 'dark brown brick downstairs, white pebbledash upstairs, brown roof tiles, white frames, navy doors'], ['C', 'pale buff brick, grey concrete roof tiles, brown window frames, burgundy doors'], ['D', 'red brick, the left house painted white, the right house left as brick, slate grey roof, one black door and one yellow door']]],
  ['u3y87se0', 'SemiDetachedHouse', [['A', 'orange-red brick downstairs, cream roughcast upstairs, red clay tiles, white frames, one red door and one blue door'], ['B', 'grey pebbledash all over, slate grey roof, white frames, white plastic doors'], ['C', 'brown brick, hung red clay tiles on the upstairs front, brown roof tiles, white frames, dark green doors'], ['D', 'pale yellow painted render, brown roof tiles, dark grey frames, dark grey doors']]],
  ['ja6te2kh', 'House', [['A', 'pale grey pebbledash, dark grey roof tiles, white frames, red door'], ['B', 'buff-brown brick, brown roof tiles, white frames, pale blue door'], ['C', 'brown brick downstairs, white boarding upstairs, grey roof tiles, white frames, orange-brown wood door'], ['D', 'new smooth cream render, dark grey roof tiles, grey frames, dark grey door']]],
  ['qfn6cfjv', 'VictorianTerraceHouse', [['A', 'dark sooty red brick, painted cream stone sills, Welsh slate roof, dark green door'], ['B', 'yellow-buff colliery brick, red brick window arches, slate roof, white frames, brown door'], ['C', 'front painted white, side and back red brick, slate roof, black door']]],
  ['o7qvar85', 'BrickTerracedHouse', [['A', 'yellow-buff colliery brick, slate roof, white frames, navy door'], ['B', 'dark brown-red brick, painted black sills, slate roof, white frames, red door'], ['C', 'front rendered in pale grey, red brick at the back, brown tile roof, white frames, white door']]],
  ['k6ilm3yo', 'VictorianTerraceHouse', [['A', 'dark plum brick, cream stone bay, slate roof, white sashes, black door'], ['B', 'orange-red brick, bay painted pale green, slate roof, cream sashes, dark green door'], ['C', 'front painted pale blue, white bay, slate roof, white sashes, navy door']]],
  ['dfcrutfw', 'TerracedHouse', [['A', 'dark red brick, white painted stone, slate roof, burgundy door'], ['B', 'buff brick, brown tile roof, white plastic frames, white door']]],
  ['1wziw98c', 'TerracedHouse, retextured', [['A', 'red-brown brick, cream stone, slate roof, dark blue door with a plain unmarked surface'], ['B', 'front painted cream, slate roof, white frames, dark red door with a plain unmarked surface']]],
  ['tyeutkk8', 'VictorianTerraceHouse', [['A', 'deep red brick, honey sandstone surrounds, slate roof, oxblood door'], ['B', 'pale buff brick, red brick bands, slate roof, white frames, sage green door']]],
  ['ypf7j95o', 'Cottage', [['A', 'the same boarded-up house lived in again: clean windows with white frames, brown brick, grey roof tiles, blue door']]],
  ['rx8tv15v', 'TownhouseFacade', [['A', 'the same house with a plain wall beside the door, red brick, cream surrounds, slate roof, dark green door']]],
  ['lfdzx988', 'BoxwoodShrub', [['A', 'dark glossy laurel green leaves'], ['B', 'yellow-green variegated leaves'], ['C', 'mid green leaves with small pink flowers']]] ];
const recol = RE.flatMap(([id, nm, vs]) => vs.map(([k, m]) => ({ n: ++n, name: `${nm.replace(/[^A-Za-z]/g, '').replace('retextured', '')}_${id}_${k}`, id, of: `${nm} \`${id}\``, mat: m })));

// ------------------------------------------------------------------ new buildings
sec('5. More houses', 'For the districts where two models carry whole streets.', 'building', '10k', '2k', [
  ['TerraceFlatFront', '5.0 x 8.2 x 8.0', 'Mid-terrace two-up two-down Victorian house, flat front, one window and a door downstairs, two windows upstairs, simple gabled slate roof, one chimney', 'Dark sooty red brick, painted stone sills, slate roof, white sash windows, dark green door', 'row'],
  ['PitCottage', '5.2 x 6.4 x 7.0', 'Low mid-terrace colliery cottage, one and a half storeys, one window and a door downstairs, one small gabled dormer in the roof, one big chimney', 'Yellow-buff colliery brick, red brick arches, slate roof, white frames, dark blue door', 'row'],
  ['PitTerraceStone', '5.4 x 7.8 x 7.5', 'Mid-terrace two-storey pit village house, flat front, square windows with heavy stone lintels, one chimney', 'Coursed honey-grey sandstone darkened by soot, slate roof, white frames, black door', 'row'],
  ['TerraceBayDormer', '5.4 x 9.4 x 8.5', 'Mid-terrace Victorian house, two-storey square bay window, door beside it under a stone arch, one gabled attic dormer, tall chimney', 'Red-orange brick, cream stone bay, slate roof, white sash windows, burgundy panelled door', 'row'],
  ['EdwardianTerraceGable', '5.8 x 9.2 x 9.0', 'Mid-terrace Edwardian house, ground-floor bay window, small timber gable over the upstairs window, recessed porch, one chimney', 'Smooth red brick, white painted timber gable and porch, slate roof, stained dark oak door', 'row'],
  ['AgedMinersHomes', '12.0 x 5.2 x 7.0', 'Pair of mirrored single-storey miners\' cottages, steep gabled roof, small gabled porch to each door, one shared chimney', 'Red brick with cream brick bands, slate roof, white frames, dark green doors'],
  ['SemiCouncil1950s', '12.6 x 7.8 x 7.5', 'Pair of mirrored 1950s council semi-detached houses, low-pitched gabled roof, wide windows, doors at the outer ends under flat concrete canopies, one shared chimney', 'Buff-brown brick, brown concrete tiles, white plastic frames, one red door and one green door'],
  ['SemiChalet1930s', '13.4 x 7.6 x 9.0', 'Pair of mirrored 1930s chalet semi-detached houses, long roof sweeping down low over the doors at each side, wide shallow bays, one shared chimney', 'Red-brown brick, cream render upstairs, red clay tiles, white frames, dark brown doors'],
  ['FourInABlock', '13.0 x 8.2 x 8.5', 'Block of four council cottage flats, two storeys, hipped roof, two doors at the front and one door on each side wall, even rows of windows, two chimneys', 'Grey pebbledash over a red brick base, brown tiles, white frames, blue doors'],
  ['BungalowPair', '14.0 x 5.2 x 8.0', 'Pair of mirrored 1960s semi-detached bungalows, shallow gabled roof, large picture windows, doors at the outer sides', 'Pale brown brick, white panels under the windows, brown tiles, white frames, one yellow door and one blue door'],
  ['Maisonettes1960s', '24.0 x 11.0 x 9.0', 'Four-storey block of 1960s council maisonettes, long open access balcony on the third floor, glazed stair at one end, flat roof', 'Brown brick, pale concrete balcony edges, coloured panels in faded blue, white frames'],
  ['ModernDetachedSmall', '7.4 x 8.2 x 8.0', 'Small detached 2000s house, gabled roof, one front bay window, small pitched canopy over the central door', 'Buff brick, dark grey tiles, white frames, dark red door'],
  ['ModernTownhouse', '5.0 x 10.2 x 9.0', 'Mid-terrace modern three-storey townhouse, garage door and front door downstairs, tall windows with a small metal balcony on the first floor, gabled roof', 'Red multi-coloured brick, cream render on the middle floor, grey tiles, grey frames, white garage door', 'row'],
  ['ModernApartments', '24.0 x 13.0 x 14.0', 'Four-storey 2000s apartment block, stepped front, stacked small balconies, glazed central entrance, shallow curved metal roof', 'Buff brick, white render and cedar panels, grey metal roof and frames'],
]);
sec('6. More shops and pubs', 'The town centre uses eight shop models for about 460 shops. Every sign board stays blank: the game writes the names.', 'building', '10k', '2k', [
  ['ShopVictorianThreeStorey', '6.2 x 11.5 x 10.0', 'Mid-row Victorian shop, three storeys, timber shopfront with a recessed door, blank sign board, two sash windows on each upper floor, ornate parapet', 'Red brick, cream stone trim, dark blue painted shopfront, blank cream sign board, slate roof', 'row'],
  ['ShopStoneGeorgian', '7.0 x 11.0 x 11.0', 'Mid-row Georgian town building, three storeys, plain stone front with tall sash windows, wide shop window and blank sign board downstairs', 'Honey-grey sandstone darkened by soot, black painted shopfront, blank black sign board, slate roof', 'row'],
  ['ShopArtDeco', '10.0 x 10.0 x 12.0', 'Mid-row 1930s art deco shop, two tall storeys, stepped parapet, long horizontal metal windows upstairs, wide glazed shopfront with a blank sign board', 'Cream glazed tiles, green metal frames, black tiled base', 'row'],
  ['Shop1960s', '8.0 x 8.0 x 12.0', 'Mid-row 1960s shop, two storeys, flat roof, large grid of windows upstairs, full-width glass shopfront under a flat concrete canopy with a blank sign board', 'Brown brick sides, pale concrete frame, faded turquoise panels, aluminium shopfront', 'row'],
  ['TakeawaySmall', '5.2 x 7.8 x 8.0', 'Small mid-row takeaway, two storeys, wide window and a door at one side, blank sign board, one window upstairs, metal flue at the back', 'Red brick painted white upstairs, stainless steel shopfront, blank red sign board, slate roof', 'row'],
  ['ParadeFlatsAbove', '20.0 x 9.0 x 10.0', '1950s shopping parade of four equal shops under one long flat canopy, blank sign boards, two storeys of flats above with small balconies', 'Red-brown brick, cream painted balconies, brown tiles, white frames'],
  ['BankCornerStone', '12.0 x 12.0 x 14.0', 'Grand Edwardian bank on a street corner, entrance across the cut-off corner, tall arched ground-floor windows, heavy cornice', 'Pale Portland stone, dark wood doors, slate roof, black railings under the windows'],
  ['CoopStore1900s', '16.0 x 12.0 x 14.0', 'Large Edwardian co-operative store, three storeys, three front gables, wide shop windows, clock face space left as a plain round stone', 'Red brick with cream terracotta bands, slate roof, dark green shopfronts, blank green sign boards'],
  ['PubVictorianCorner', '10.0 x 10.5 x 12.0', 'Victorian corner pub, two storeys, entrance across the corner, arched etched windows, small round corner turret, blank sign boards on both sides', 'Dark red brick, glossy green tiles downstairs, cream stone trim, slate roof, blank black sign boards'],
  ['PubCottage', '14.0 x 7.5 x 8.0', 'Old low village pub, two storeys, long whitewashed front, small windows, central porch, two end chimneys', 'White painted stone, black window frames and door, slate roof'],
  ['MarketHall', '30.0 x 10.0 x 22.0', 'Victorian covered market hall, brick walls with tall arches, iron and glass roof with a raised centre, three wide entrances', 'Red brick, cream stone arches, dark green ironwork, dull glass roof'],
  ['CinemaBingo', '18.0 x 13.0 x 28.0', '1930s cinema later used for bingo, tall stepped front, curved canopy over five glass doors, blank sign board', 'Red-brown brick, cream tiled front, faded red canopy, chrome door frames'],
]);
sec('7. Public buildings', 'One or two of each: these are the landmarks that make districts different.', 'building', '15k', '2k', [
  ['PrimarySchool1960s', '36.0 x 6.0 x 18.0', '1960s single-storey primary school, flat roofs at two heights, long bands of windows, taller hall block, glazed entrance', 'Brown brick, white window bands, faded blue and yellow panels'],
  ['CarnegieLibrary', '18.0 x 9.0 x 14.0', 'Edwardian public library, one tall storey, central arched entrance under a small dome, large windows each side', 'Red brick, pale stone entrance and bands, green copper dome, dark wood doors'],
  ['MethodistChapel', '10.0 x 10.0 x 16.0', 'Plain Victorian chapel, gabled front, tall round-arched windows, double doors at the top of three steps', 'Dark red brick, cream brick arches, slate roof, dark blue doors'],
  ['MinersWelfareHall', '16.0 x 9.0 x 14.0', 'Edwardian miners\' institute, two storeys, wide gabled front, central entrance with a small balcony, blank stone panel', 'Red brick, honey stone trim, slate roof, dark green doors'],
  ['PoliceStation1960s', '24.0 x 11.0 x 14.0', '1960s three-storey police station, flat roof, regular windows, glazed entrance under a flat canopy, garage doors at one end', 'Brown brick, concrete bands, dark blue panels'],
  ['HealthCentre', '24.0 x 5.5 x 16.0', '1990s single-storey health centre, big pyramid roof, wide sheltered entrance, low windows', 'Buff brick, blue metal trim, grey tiles'],
  ['FireStation', '22.0 x 8.0 x 14.0', '1950s fire station, three tall red folding doors, low offices beside them, square drill tower behind', 'Red-brown brick, red doors, white frames'],
  ['TrainStation', '28.0 x 9.0 x 10.0', 'Victorian railway terminus building, single storey with taller central gable, long iron and glass canopy along the front', 'Honey-grey sandstone, slate roof, cream and dark green ironwork'],
  ['CricketPavilion', '12.0 x 6.0 x 6.0', 'Small sports pavilion, covered veranda along the front, hipped roof, small clock-free turret, shuttered windows', 'White painted boards, green trim, red-brown tiles'],
  ['PublicToilets', '7.0 x 3.6 x 5.0', 'Small 1930s public toilet block, flat roof, two separate entrances, narrow high windows', 'Red brick, cream tiled band, dark green doors'],
]);
sec('8. Industry, docks and railway', 'For the quay, the trading estates, the pit and the line into Brack Station.', 'building', '10k', '2k', [
  ['WorkshopRow', '18.0 x 5.0 x 9.5', 'Row of three small joined brick workshops, sawtooth roof, each with a roller shutter and a side door', 'Sooty red brick, corrugated grey roof, shutters in faded blue, green and red'],
  ['WorkshopSingle', '13.0 x 5.2 x 9.5', 'Single brick workshop, gabled corrugated roof, one large sliding door, one small door, high metal windows', 'Painted white brick over red, rusty corrugated roof, dark green sliding door'],
  ['SteelShedLarge', '22.0 x 8.0 x 16.0', 'Large older steel shed, corrugated walls and roof, two tall sliding doors, strip rooflights, small brick office on one corner', 'Faded green corrugated metal with rust, brick base, grey roof'],
  ['TradeUnitModern', '22.0 x 7.5 x 16.0', 'Modern trade counter unit, flat metal box with a glazed corner entrance, one roller shutter, blank sign board', 'Dark grey metal cladding, orange trim, glass corner, blank white sign board'],
  ['CarGarageMOT', '16.0 x 6.0 x 14.0', 'Backstreet car repair garage, two open-height roller doors, small office with a window, gabled roof, blank sign board', 'White painted brick, blue doors, corrugated grey roof, blank blue sign board'],
  ['ShipyardShed', '40.0 x 20.0 x 26.0', 'Huge shipyard fabrication shed, very tall sliding doors at the front, sloping roof with vents, rows of high windows', 'Rusty grey-blue corrugated steel, dirty glass, brick base'],
  ['PitHeadgear', '12.0 x 22.0 x 10.0', 'Colliery winding tower, steel lattice legs, two large winding wheels at the top, small brick engine house at its foot', 'Dark red painted steel with rust, sooty brick'],
  ['Gasholder', '26.0 x 18.0 x 26.0', 'Old gasholder, round guide frame of iron columns and rings around a low round steel tank', 'Dull green iron with rust, grey-green tank'],
  ['SignalBox', '4.5 x 7.0 x 3.6', 'Railway signal box, brick lower floor, timber upper floor with windows all round, outside wooden steps, gabled roof', 'Red brick, cream and green timber, slate roof'],
  ['Substation', '4.2 x 3.2 x 3.6', 'Small brick electricity substation, flat concrete roof, double metal doors, vents', 'Brown brick, dark green metal doors'],
]);
// ------------------------------------------------------------------ green
sec('9. Trees', 'The town has only seven tree models for about 2,700 trees. Summer leaf, so they match. Keep crowns full and rounded with no single flat cards.', 'tree', '10k', '2k', [
  ['TreeSycamore', '11 x 14 x 11', 'Large mature sycamore tree, broad dense rounded crown, short thick trunk', 'Mid green leaves, grey-brown flaking bark'], ['TreeLimeStreet', '7 x 12 x 7', 'Tall street lime tree, neat oval crown starting 3 m up, straight trunk', 'Bright mid green leaves, dark grey bark'],
  ['TreeBirch', '5 x 10 x 5', 'Slender silver birch tree, light airy drooping crown', 'Small light green leaves, white peeling bark with black marks'], ['TreeBirchClump', '6 x 9 x 6', 'Clump of three thin silver birch trunks growing from one point, light joined crown', 'Small light green leaves, white bark with black marks'],
  ['TreeRowan', '4 x 6 x 4', 'Small rowan tree, upright open crown with clusters of berries', 'Fine green leaves, bunches of orange-red berries, smooth grey bark'], ['TreeHawthorn', '5 x 5 x 5', 'Old windswept hawthorn tree leaning slightly, twisted trunk, dense low crown', 'Small dark green leaves, a scatter of white blossom, rough brown bark'],
  ['TreeCherryBlossom', '5 x 5.5 x 5', 'Garden cherry tree in blossom, wide vase-shaped crown', 'Pale pink blossom, few bronze leaves, shiny red-brown bark'], ['TreeCopperBeech', '12 x 14 x 12', 'Large park copper beech tree, huge dense dome of leaves almost to the ground', 'Dark purple-red leaves, smooth grey bark'],
  ['TreeHorseChestnut', '11 x 13 x 11', 'Mature horse chestnut tree, heavy domed crown, low spreading branches', 'Large dark green leaves with upright white flower spikes, grey-brown bark'], ['TreeAsh', '9 x 14 x 9', 'Tall ash tree, open airy crown, forked trunk', 'Light green feathery leaves, pale grey ridged bark'],
  ['TreeWillow', '10 x 10 x 10', 'Weeping willow, long hanging branches reaching close to the ground', 'Pale yellow-green narrow leaves, deep brown bark'], ['TreeAlder', '5 x 9 x 5', 'Waterside alder tree, narrow cone-shaped crown, two trunks', 'Dark green round leaves, dark brown bark'],
  ['TreeScotsPine', '7 x 13 x 7', 'Mature Scots pine, tall bare trunk with a flat uneven crown at the top', 'Blue-green needles, orange-brown upper bark'], ['TreeHolly', '3 x 5 x 3', 'Holly tree, dense narrow cone down to the ground', 'Glossy dark green leaves, a few red berries'],
  ['TreeAppleGarden', '3.5 x 3.5 x 3.5', 'Small old garden apple tree, crooked trunk, low round crown', 'Mid green leaves, small red-green apples, lichen-covered bark'], ['TreeYoungStaked', '1.6 x 4 x 1.6', 'Newly planted young street tree, thin trunk tied to two wooden stakes, small crown', 'Fresh green leaves, pale wood stakes'],
  ['TreePollarded', '4 x 7 x 4', 'Pollarded street plane tree, thick trunk with knobbly cut branch ends and short leafy growth', 'Mid green leaves, patchy cream and grey bark'], ['TreeDead', '5 x 8 x 5', 'Dead bare tree with broken branches', 'Bleached grey-brown wood'],
]);
sec('10. Shrubs, hedges and flowers', 'One boxwood shrub is used about 6,800 times: this section changes the look of every garden. Please keep these low in triangles.', 'plant', '3k', '1k', [
  ['ShrubLaurel', '1.6 x 1.6 x 1.5', 'Dense rounded laurel bush', 'Large glossy dark green leaves'], ['ShrubHydrangea', '1.2 x 1.1 x 1.2', 'Hydrangea bush covered in round flower heads', 'Mid green leaves, faded blue and pink flowers'],
  ['ShrubRhododendron', '2.2 x 1.9 x 2.0', 'Wide rhododendron bush in flower', 'Dark green leaves, purple-pink flowers'], ['ShrubForsythia', '1.5 x 1.7 x 1.5', 'Loose arching forsythia bush in flower', 'Bright yellow flowers, thin brown stems, few green leaves'],
  ['ShrubFuchsia', '1.1 x 1.2 x 1.1', 'Arching fuchsia bush with hanging flowers', 'Small green leaves, red and purple flowers'], ['ShrubLavender', '0.7 x 0.6 x 0.7', 'Rounded lavender clump with upright flower spikes', 'Grey-green leaves, purple flowers'],
  ['ShrubRose', '1.0 x 1.2 x 1.0', 'Garden rose bush with open blooms', 'Dark green leaves, deep red roses'], ['ShrubPampas', '1.6 x 2.4 x 1.6', 'Pampas grass clump with tall feathery plumes', 'Pale green leaves, cream plumes'],
  ['ShrubBuddleia', '1.8 x 2.4 x 1.6', 'Wild leggy buddleia bush growing from waste ground', 'Grey-green leaves, purple flower spikes'], ['Gorse', '1.8 x 1.4 x 1.7', 'Dense spiky gorse bush', 'Dark green spines, yellow flowers'],
  ['Brambles', '2.4 x 1.0 x 1.8', 'Low spreading tangle of brambles', 'Dull green leaves, reddish stems, a few blackberries'], ['Nettles', '1.2 x 0.9 x 0.8', 'Patch of tall stinging nettles', 'Mid green jagged leaves'],
  ['Fern', '1.0 x 0.8 x 1.0', 'Large woodland fern', 'Fresh green fronds, a few brown'], ['GrassTuftLong', '0.8 x 0.6 x 0.7', 'Tuft of long uncut grass with seed heads', 'Green fading to straw'],
  ['WeedsPavement', '0.5 x 0.25 x 0.3', 'Small clump of weeds and dandelions as grows along a wall', 'Green leaves, two yellow flowers'], ['ReedsBank', '1.4 x 1.8 x 0.9', 'Clump of canal-side reeds and bulrushes', 'Green blades, brown bulrush heads'],
  ['IvyWallPanel', '2.0 x 2.0 x 0.25', 'Flat patch of ivy climbing a wall, uneven outline', 'Dark green leaves with paler veins'], ['HedgePrivet', '2.0 x 1.2 x 0.6', 'Neatly clipped straight privet hedge section', 'Fresh mid green small leaves', 'panel'],
  ['HedgeBeech', '2.0 x 1.7 x 0.7', 'Clipped straight beech hedge section', 'Mid green leaves with some copper-brown', 'panel'], ['HedgeConifer', '2.0 x 2.4 x 0.9', 'Tall straight conifer hedge section', 'Dark yellow-green soft foliage', 'panel'], ['HedgeWild', '3.0 x 1.9 x 1.4', 'Uneven field hedge section of mixed hawthorn and bramble', 'Mixed greens, small white flowers', 'panel'],
  ['FlowerBedMixed', '1.8 x 0.6 x 0.7', 'Low row of mixed garden bedding flowers', 'Red, white and yellow flowers over green leaves'], ['FlowerBedCouncil', '2.4 x 0.4 x 1.2', 'Neat park flower bed block, short flowers in tidy bands', 'Red and orange flowers, dark leaves, brown soil'], ['Daffodils', '0.8 x 0.4 x 0.6', 'Clump of daffodils', 'Yellow flowers, blue-green leaves'], ['VegetableRow', '2.0 x 0.5 x 0.6', 'Allotment row of cabbages and leeks', 'Blue-green cabbages, dark green leeks, brown soil'],
]);
// ------------------------------------------------------------------ gardens, edges, streets
sec('11. Gardens and yards', 'So that no two gardens on a street look alike.', 'object', '4k', '1k', [
  ['ShedPent', '1.9 x 2.0 x 1.3', 'Small garden shed with a single sloping roof, one door, one window', 'Weathered grey-brown boards, green felt roof'], ['ShedLarge', '3.0 x 2.4 x 2.4', 'Larger garden shed with double doors and a side window', 'Dark brown stained boards, black felt roof'], ['ShedPlastic', '1.8 x 2.0 x 1.6', 'Modern plastic garden shed with double doors', 'Grey-beige plastic'], ['Greenhouse', '1.9 x 2.1 x 2.5', 'Small aluminium greenhouse with a sliding door', 'Silver frame, slightly dirty glass'],
  ['GreenhouseHomemade', '2.2 x 2.0 x 2.6', 'Allotment greenhouse made from old window frames and boards', 'Mixed peeling white and green paint, dusty glass'], ['Summerhouse', '2.6 x 2.6 x 2.2', 'Small garden summerhouse with glazed double doors', 'Pale sage green painted wood, felt roof'], ['CoalBunker', '1.2 x 1.1 x 1.0', 'Old concrete coal bunker with a sloping lid', 'Stained grey concrete'], ['OuthouseBrick', '1.8 x 2.4 x 1.6', 'Small brick outhouse for a back yard, sloping roof, plank door', 'Red brick, slate roof, peeling green door'],
  ['Trampoline', '3.0 x 2.4 x 3.0', 'Round garden trampoline with a safety net', 'Black mat, blue padding, dark net'], ['PaddlingPool', '1.8 x 0.4 x 1.8', 'Round inflatable paddling pool', 'Faded blue and yellow plastic'], ['PatioSet', '2.2 x 0.9 x 2.2', 'Round garden table with four matching chairs', 'Dark green metal, slightly rusty'], ['GardenBenchWood', '1.5 x 0.9 x 0.6', 'Plain wooden garden bench', 'Silvery weathered wood'], ['SunLounger', '0.7 x 0.9 x 1.9', 'Folding sun lounger', 'White frame, faded striped fabric'],
  ['WashingLineLoaded', '3.6 x 1.9 x 0.4', 'Washing line between two posts with shirts, towels and sheets pegged on it', 'White, blue and faded red cloth, grey posts'], ['RaisedBed', '2.4 x 0.5 x 1.2', 'Wooden raised vegetable bed full of plants', 'Rough brown timber, dark soil, green vegetables'], ['CompostBin', '0.8 x 0.9 x 0.8', 'Plastic compost bin with a lid', 'Dark green plastic'], ['LogStore', '1.4 x 1.4 x 0.6', 'Small open log store filled with logs', 'Pale brown wood'], ['RabbitHutch', '1.2 x 1.0 x 0.6', 'Two-storey rabbit hutch', 'Honey-brown wood, wire mesh, green felt roof'], ['PigeonLoft', '3.6 x 2.6 x 2.2', 'North East pigeon loft, long shed with landing boards and small openings', 'Green and white striped boards, black felt roof'],
  ['GardenGnomes', '0.8 x 0.5 x 0.4', 'Group of three different garden gnomes', 'Red, blue and green paint, chipped'], ['PotsGroup', '0.9 x 0.7 x 0.6', 'Group of five mixed plant pots with small flowers', 'Terracotta and glazed blue pots, pink and white flowers'], ['OldBathPlanter', '1.7 x 0.8 x 0.8', 'Old white bath used as a planter, overgrown with flowers', 'Chipped white enamel, green leaves, yellow flowers'],
]);
sec('12. Boundaries and gates', 'Straight pieces the game repeats along each plot line. The town has about 140 km of fence and 100 km of wall, so ends must be square and flat.', 'panel', '1k', '1k', [
  ['FenceClosePlain', '1.83 x 1.8 x 0.1', 'Plain closeboard timber fence panel with a gravel board', 'Weathered brown-grey wood'], ['FenceWaney', '1.83 x 1.6 x 0.08', 'Overlapping wavy-edged timber fence panel', 'Orange-brown wood fading to grey'], ['FenceHitMiss', '1.83 x 1.8 x 0.12', 'Modern hit-and-miss vertical slat fence panel', 'Pale treated timber'], ['FenceConcretePost', '1.83 x 1.8 x 0.12', 'Timber fence panel set between grooved concrete posts', 'Brown wood, stained grey concrete'],
  ['WallBrickCoping', '2.0 x 0.75 x 0.24', 'Low red brick garden wall section with a flat stone coping', 'Red brick, grey stone coping'], ['WallBrickPierced', '2.0 x 0.9 x 0.2', '1960s garden wall section made of patterned open concrete blocks on a brick base', 'White painted blocks, brown brick'], ['WallYardBrick', '2.0 x 2.0 x 0.24', 'Tall Victorian back yard wall section with a rounded brick top', 'Old sooty red brick, patched mortar'], ['WallSandstone', '2.0 x 1.1 x 0.4', 'Rough coursed sandstone wall section with upright stones along the top', 'Honey-grey sandstone, moss'],
  ['RailingVictorian', '2.0 x 1.0 x 0.1', 'Iron railing section with spear tops on a low stone kerb', 'Glossy black iron, grey stone'], ['RailingPark', '2.0 x 1.2 x 0.08', 'Park bow-top railing section', 'Dark green painted metal'],
  ['GateDriveIron', '2.8 x 1.1 x 0.1', 'Pair of closed iron driveway gates with scroll tops', 'Black iron', 'object'], ['GateDriveWood', '2.8 x 1.2 x 0.1', 'Pair of closed timber driveway gates', 'Dark brown stained wood', 'object'], ['GateYardPlank', '0.95 x 1.9 x 0.08', 'Tall closed plank yard door with a frame and latch', 'Peeling dark green paint', 'object'], ['GateYardPlankBlue', '0.95 x 1.9 x 0.08', 'Tall closed plank yard door with a small arched top', 'Faded blue paint', 'object'], ['GateGardenPicket', '0.95 x 1.0 x 0.06', 'Low closed picket garden gate', 'White painted wood', 'object'], ['PierBrick', '0.45 x 1.3 x 0.45', 'Square brick gate pier with a stone cap', 'Red brick, grey stone cap', 'object'],
]);
sec('13. Streets, squares and parks', 'Signs stay blank or picture-only: the game adds lettering.', 'object', '4k', '1k', [
  ['LampVictorian', '0.6 x 4.5 x 0.6', 'Victorian-style lamp post with a four-sided lantern', 'Black iron, frosted glass'], ['LampConcrete', '0.5 x 6.5 x 1.6', '1960s concrete street lamp with a curved arm', 'Stained grey concrete, metal lantern'], ['BusStopPole', '0.5 x 2.8 x 0.2', 'Bus stop pole with a blank flag and a small timetable case', 'Grey pole, blank yellow flag'], ['BusShelterBrick', '3.6 x 2.6 x 1.6', 'Old brick bus shelter with an open front and a bench inside', 'Red-brown brick, flat concrete roof'],
  ['PillarBoxRed', '0.5 x 1.65 x 0.5', 'Traditional British cylindrical pillar box', 'Glossy red paint, black base'], ['SignGiveWay', '0.75 x 2.6 x 0.1', 'British upside-down triangle road sign on a pole', 'White triangle with a red border, blank centre, grey pole'], ['SignNoEntry', '0.6 x 2.6 x 0.1', 'British no entry road sign on a pole', 'Red disc with a white bar, grey pole'], ['SignFinger', '1.2 x 2.8 x 1.2', 'Town centre fingerpost with four blank arms', 'Black post, blank blue arms'],
  ['ZebraBeacon', '0.35 x 3.2 x 0.35', 'British zebra crossing beacon', 'Black and white striped pole, orange globe'], ['BollardIron', '0.25 x 1.0 x 0.25', 'Cast iron bollard', 'Black paint with a white band'], ['TelecomCabinet', '1.2 x 1.4 x 0.45', 'Large green broadband street cabinet', 'Dark green metal, scuffed'], ['TelegraphPole', '1.0 x 8.0 x 0.4', 'Wooden telegraph pole with a small top bracket and step pegs', 'Dark brown tarred wood'],
  ['BenchPark', '1.8 x 0.9 x 0.7', 'Park bench with cast iron ends and wooden slats', 'Black iron, brown wood'], ['BenchMemorial', '1.6 x 0.9 x 0.6', 'Solid oak memorial bench', 'Silvery oak'], ['BinPark', '0.6 x 1.0 x 0.6', 'Round park litter bin with a slatted outside', 'Brown wood slats, black metal'], ['Bandstand', '8.0 x 6.5 x 8.0', 'Eight-sided Victorian park bandstand with a raised floor and ornate roof', 'Cream and green ironwork, grey lead roof'],
  ['WarMemorial', '3.0 x 6.0 x 3.0', 'Stone cross war memorial on three steps', 'Pale weathered stone'], ['FountainPark', '4.0 x 3.0 x 4.0', 'Victorian stone park fountain with a round basin', 'Weathered grey stone, green stains'], ['ClimbingFrame', '4.0 x 2.8 x 3.5', 'Modern playground climbing frame with a slide', 'Blue and yellow metal, brown posts'], ['SpringRocker', '0.9 x 0.9 x 0.4', 'Playground spring rocker shaped like a duck', 'Yellow panel, blue spring'], ['BowlingGreenShelter', '4.0 x 2.6 x 1.8', 'Open-fronted wooden park shelter with a bench', 'Dark green boards, red tile roof'],
  ['Goalposts', '7.3 x 2.4 x 1.8', 'Full-size football goal with a net', 'White posts, white net'], ['Gravestones', '3.0 x 1.2 x 0.6', 'Row of three different old gravestones, slightly leaning', 'Weathered grey stone, moss'], ['StoneAngelGrave', '1.2 x 2.2 x 1.0', 'Victorian stone angel grave monument', 'Pale weathered stone, dark stains'], ['MarketStallFruit', '3.0 x 2.6 x 2.0', 'Market stall with a striped canopy and crates of fruit and vegetables', 'Green and white canopy, wooden crates'], ['CafeTables', '2.4 x 0.9 x 2.2', 'Pavement cafe table with two chairs', 'Black metal, wooden tops'],
]);
sec('14. River, canal, railway and yards', 'So the quay, canal and works don\'t stand empty.', 'object', '10k', '2k', [
  ['NarrowboatA', '2.1 x 2.6 x 15.0', 'British canal narrowboat moored, long low cabin with round windows', 'Dark green and red paint, black hull'], ['NarrowboatB', '2.1 x 2.5 x 12.0', 'Shabby canal narrowboat with logs and plants on the roof', 'Faded navy and cream paint, black hull'], ['TugBoat', '6.0 x 8.0 x 18.0', 'Old river tug boat', 'Red hull, white cabin, black funnel, rust'], ['FishingCoble', '2.2 x 1.8 x 8.0', 'Northumbrian coble, open wooden fishing boat with a high bow', 'Blue and white painted wood'], ['DockCrane', '8.0 x 24.0 x 12.0', 'Riverside dock crane on four tall legs with a long lifting arm', 'Faded blue-grey steel, rust'],
  ['CanalLockGate', '5.5 x 4.0 x 1.2', 'Pair of closed wooden canal lock gates with balance beams', 'Black tarred wood, white painted beam ends'], ['MooringBollard', '0.5 x 0.6 x 0.5', 'Cast iron quayside mooring bollard', 'Black iron, rust'], ['LobsterPots', '1.6 x 1.0 x 1.2', 'Stack of lobster pots with rope and floats', 'Blue rope, green net, orange floats'], ['ShippingContainerRed', '2.44 x 2.6 x 6.06', 'Closed 20-foot shipping container', 'Faded red corrugated steel, rust'], ['ShippingContainerBlue', '2.44 x 2.6 x 6.06', 'Closed 20-foot shipping container', 'Faded blue corrugated steel, rust'],
  ['Portacabin', '6.0 x 2.8 x 2.6', 'Site cabin with a door, two windows with mesh covers', 'Pale grey metal, dark blue trim'], ['ScrapHeap', '5.0 x 2.4 x 4.0', 'Heap of scrap metal and car parts', 'Rusty brown, dull silver, faded paint'], ['TimberStack', '4.0 x 1.4 x 1.4', 'Neat stack of long timber boards', 'Pale new wood'], ['CableDrum', '1.6 x 1.6 x 1.0', 'Large empty wooden cable drum', 'Weathered pale wood'], ['OilTank', '2.4 x 2.2 x 1.4', 'Outdoor fuel tank on brick supports', 'Dark green metal, stained'], ['TrainUnit', '2.8 x 3.8 x 20.0', 'Two-door diesel commuter train carriage with a driver\'s cab at one end', 'White and dark blue paint, black windows'], ['LevelCrossingBarrier', '6.0 x 1.4 x 0.6', 'Lowered railway level crossing barrier with its machine box', 'Red and white striped arm, grey box'],
]);
sec('15. Vehicles', 'About 2,200 cars are parked round the town. Each one here also helps the traffic.', 'object', '10k', '2k', [
  ['CarHatchbackSmall', '1.7 x 1.5 x 3.8', 'Small 2000s five-door hatchback', 'Silver paint, dark glass, black trim'], ['CarHatchbackOld', '1.65 x 1.4 x 3.9', 'Tired 1990s three-door hatchback', 'Faded red paint, rust spots, dark glass'], ['CarSaloon', '1.8 x 1.45 x 4.6', 'Ordinary 2000s four-door saloon', 'Dark blue paint, dark glass'], ['CarEstate', '1.8 x 1.5 x 4.7', 'Family estate car with roof rails', 'Dark green paint, dark glass'], ['CarSUV', '1.9 x 1.7 x 4.5', 'Modern family SUV', 'White paint, black trim, dark glass'], ['CarMPV', '1.8 x 1.65 x 4.4', 'Family people carrier', 'Grey-blue paint, dark glass'],
  ['TaxiSaloon', '1.8 x 1.6 x 4.6', 'Saloon taxi with a blank roof light', 'White paint, dark glass, blank yellow roof light'], ['VanSmall', '1.8 x 1.85 x 4.4', 'Small tradesman\'s van with a ladder on the roof', 'Plain white paint, dirty lower panels'], ['VanLarge', '2.0 x 2.5 x 5.9', 'Large high-roof delivery van', 'Plain dark blue paint, dark glass'], ['TipperTruck', '2.1 x 2.4 x 5.6', 'Small tipper truck with a caged back', 'White cab, rusty grey tipper body'], ['BinLorry', '2.5 x 3.4 x 9.5', 'British council bin lorry', 'White cab, dark green body, plain sides'], ['Caravan', '2.2 x 2.6 x 6.0', 'Touring caravan on its stand', 'Cream panels, brown stripe'], ['MobilityScooter', '0.65 x 1.2 x 1.3', 'Mobility scooter with a basket', 'Dark red plastic, black seat'],
]);

// ------------------------------------------------------------------ write
const cell = (r) => `| ${r.n} | ${r.name} | ${r.size} | ${r.shape} | ${r.mat} |`, H4 = '| # | Name | Size | Shape prompt | Texture prompt |\n|---|---|---|---|---|';
const from = old.indexOf('## 1. Houses'), to = old.indexOf('## Two more to retexture'); if (from < 0 || to < 0) throw new Error('old list not as expected');
const total = secs.reduce((a, s) => a + s.rows.length, 0), find = (nm) => { for (const s of secs) for (const r of s.rows) if (r.name === nm) return r; throw new Error(nm); }, ns = (...l) => l.map((x) => `${x} (${find(x).n})`).join(', ');
const first = ['Colour versions of the two semis, the post-war house and the pit terraces: ' + `rows ${recol[0].n} to ${recol[recol.length - 1].n}, in that order`, 'Rows 1 to 12, which you have already started', 'Houses: ' + ns('PitCottage', 'TerraceFlatFront', 'SemiCouncil1950s', 'FourInABlock', 'BungalowPair'), 'Shrubs: ' + ns('ShrubLaurel', 'ShrubHydrangea', 'ShrubRose', 'ShrubLavender', 'GrassTuftLong', 'HedgePrivet'), 'Trees: ' + ns('TreeSycamore', 'TreeLimeStreet', 'TreeBirch', 'TreeRowan', 'TreeCherryBlossom', 'TreeHawthorn'), 'Shops: ' + ns('ShopVictorianThreeStorey', 'ShopStoneGeorgian', 'Shop1960s', 'TakeawaySmall'), 'Works: ' + ns('SteelShedLarge', 'TradeUnitModern', 'WorkshopSingle')];
const md = `# Buildings, plants and props wanted

${29 + recol.length + total} rows. Nothing here holds up the build: the town is being made with the models we have, and each new one drops in when it's ready.

Rows 1 to 29 are unchanged, so your generation run keeps its numbers. Everything from row 30 is new.

## Do these first

The counts come from the finished town plan (${plan.ps.length.toLocaleString('en-GB')} properties).

| Model in use | Copies in town |
|---|---|
| The two semi-detached models | ${(used.q5992fok + used.u3y87se0).toLocaleString('en-GB')} pairs |
| House \`ja6te2kh\` (post-war and council streets) | ${used.ja6te2kh} |
| Pit terraces \`qfn6cfjv\` and \`o7qvar85\` | ${(used.qfn6cfjv + used.o7qvar85).toLocaleString('en-GB')} |
| BoxwoodShrub \`lfdzx988\` | ${used.lfdzx988.toLocaleString('en-GB')} |

${first.map((x, i) => `${i + 1}. ${x}.`).join('\n')}

## How to write the prompts

Your log showed that listing things to leave out ("no garden wall, no letters") made the generator add them. So every
prompt from row 30 says only what should be there. Each finished prompt is: **shape, size, ending, colours, light**.

| Kind | Ending to add after the shape and size |
|---|---|
${Object.entries({ building: 'Buildings', row: 'Mid-row houses and shops', object: 'Objects', tree: 'Trees', plant: 'Plants', panel: 'Fence, wall and hedge pieces' }).map(([k, v]) => `| ${v} | ${TAIL[k]} |`).join('\n')}

Then the texture prompt, then: *${LIGHT}* For buildings also add: *${BRICK}*

All of these are already joined up, one per line, in \`Docs/sloyd-queue-variety.tsv\`, in the same layout as your other queue files.

Sizes are width across the front x height x depth, in metres. For vehicles, boats and the train, depth is the length.

${old.slice(from, to).trim()}

## Colour versions of models we already have

Same shape, new texture. These are the safest way to add variety, because the shape is already right. Keep the original.

| # | Model | New colours |
|---|---|---|
${recol.map((r) => `| ${r.n} | ${r.of} | ${r.mat} |`).join('\n')}

Rows for \`1wziw98c\` and \`rx8tv15v\` also remove the number painted into the original picture.

${secs.map((s) => `## ${s.title}\n\n${s.note} Target ${s.poly.replace('k', ',000')} triangles, ${s.tex.replace('k', 'K')} texture.\n\n${H4}\n${s.rows.map(cell).join('\n')}`).join('\n\n')}

## Not needed

The game makes these itself, to fit each street: roads, kerbs, pavements, road markings, grass, water, house numbers, shop
names, street name lettering and bridges.

## When they're done

Export as FBX, textures included, and put them in a new folder called \`NEW_BUILDINGS\` inside \`HARD_GRAFT_ASSETS\`. Use the
names above so I can match each file to its row.
`;
writeFileSync('Docs/BUILDINGS_WANTED.md', md);
const tsv = ['N\tStatus\tSloydId\tPolycount\tTexture\tName\tSize\tPrompt\tResult'];
for (const r of recol) tsv.push([r.n, 'todo', '', '', '2k', r.name, '', `RETEXTURE of ${r.id}: ${r.mat[0].toUpperCase() + r.mat.slice(1)}. ${LIGHT}`, ''].join('\t'));
for (const s of secs) for (const r of s.rows) { const [w, h, d] = r.size.split(' x '), b = r.tail === 'building' || r.tail === 'row'; tsv.push([r.n, 'todo', '', r.poly, r.tex, r.name, r.size, `${r.shape}, ${w} m wide x ${h} m high x ${d} m deep. ${TAIL[r.tail]} ${r.mat}. ${b ? BRICK + ' ' : ''}${LIGHT}`, ''].join('\t')); }
writeFileSync('Docs/sloyd-queue-variety.tsv', tsv.join('\n') + '\n');
const nm = tsv.slice(1).map((l) => l.split('\t')[5]), num = tsv.slice(1).map((l) => +l.split('\t')[0]); console.log('rows', tsv.length - 1, 'numbers', num[0], '-', num[num.length - 1], 'in order', num.every((v, i) => v === 30 + i), 'duplicate names', nm.filter((x, i) => nm.indexOf(x) !== i)); console.log(secs.map((s) => `${s.title}: ${s.rows[0].n}-${s.rows[s.rows.length - 1].n}`).join('\n')); console.log(tsv[1], '\n', tsv[recol.length + 1]);
