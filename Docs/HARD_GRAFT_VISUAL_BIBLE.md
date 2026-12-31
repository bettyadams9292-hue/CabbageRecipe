# Hard Graft Visual Bible

First edition, 31 December 2026. Part 1 is new. Part 2 is the style bible from the asset library, unchanged, so it's now saved on GitHub too. Names and other fixed facts are in `CANON.md`.

# Part 1: what every scene is judged against

## Light

- The pipeline is **URP 17.7, Forward+**. Every shader in the game is written for it.
- Daylight is soft and northern. No street has more than a thin line of pure white in it. If a patch bigger than a car goes white, something is broken: find it, don't darken the scene.
- Wet roads are the one place for strong reflections, and they show what's really across the street.
- Check changes to light with **Hard Graft > Validation > Look for white screens**. It should report no broken pixels.

## Districts

They differ by building, ground, upkeep and planting, not by a colour wash.

| Kind | Where | Buildings | Ground | Upkeep |
|---|---|---|---|---|
| Terrace | Kirkgate, The Subway, The Pit | Brick rows, Tyneside flats, paired doors | Flags patched with tarmac, setts in back lanes | Worn, lived in |
| Council | Hollins, Deep Line, Dunc's Territory | Plain post-war brick, low flats | Concrete, worn grass | Tired, some boarded up |
| Semi | Home Estate, Saltmere Road, Ironbridge Fields, Crown Heights | Interwar and modern semis | Block paving, verges, lawns | Looked after |
| Centre | High Street, Back Alleys, Old Market, City Centre, Neon Mile | Shops with flats over, stone corners | Flags, setts behind | Busy, grubby at the edges |
| Retail | Leisure Park, Trading Estate, Riverside Centre, Kingsway, Multi-storey | Sheds, precinct, mall | Tarmac, concrete | Plain, faded |
| Industrial and docks | Industrial Quarter, Canal Docks | Brick works, steel sheds, quays | Concrete, oil, setts | Hard-used, rust |
| Derelict | Abandoned Factory | Ruined works | Broken concrete, scrub | Left to go |
| Villa | Hale House | Large detached | Gravel, hedges | Immaculate |

## Signs

A business has one name, on its own front. A row of shops is a row of different businesses. Homes have no boards, and a block of flats has a small plate by its door.

## The seven benchmark scenes

Each is a fixed spot, photographed the same way after every change. A change that makes one worse doesn't go in.

1. Residential street: Hollins. 2. Back alley: The Back Alleys. 3. Town centre: The High Street. 4. Park: Victoria Park. 5. Industry: Canal Side Works. 6. Hill street: to be picked in the audit's terrain step. 7. Water: Riverside and the canal.

# Part 2: the style bible

Read this before choosing, downloading, making or placing any asset. If an asset disagrees with this document, the asset is wrong. If this document disagrees with the working game, the game wins and this document needs correcting.

## The world in one paragraph

Brack is a made-up working town on the River Tyne side of North East England. Everything in it should be believable in Newcastle, Gateshead, North Shields, South Shields, Wallsend, Tynemouth, Whitley Bay, Jarrow or Hebburn. It is photoreal, lived-in and a bit worn, with the dry humour coming from the people and the shop names, not from cartoon shapes.

## The five gates

Every asset passes these in order. Fail one and it stops there.

1. **Place.** Could it stand in one of those nine towns? Reject anything American, mainland European, Asian, tropical or desert.
2. **Architecture and surroundings.** Do its shape, size, windows, roof and materials match the street it is meant for?
3. **Look: ultra realistic only.** It must look photographed. See the realism rule below. No low poly, ever.
4. **Technical.** Complete, sensible triangle count, textures present, opens in Unity 6 with URP.
5. **Licence.** Commercial game use confirmed in writing at the source, and recorded.

| Decision | Meaning |
|---|---|
| APPROVED | Passes all five. Still has to be tried in Unity before it goes in a scene |
| CONDITIONAL | Could pass after a named change or check. Not placed until that is done |
| REJECTED | Fails a gate. The reason is logged so nobody downloads it again |
| UNVERIFIED | Licence not confirmed. Stays out of the game |

## The realism rule

Leeko set this on 24 December 2026: nothing low poly, stick with the aesthetic, ultra realistic.

- **Accept:** photo-scanned models, and hand-made models with real photographed or physically based textures and smooth, detailed shapes.
- **Reject:** low poly, flat-coloured, cartoon, toy-like, photos pasted on plain boxes, untextured shapes, and anything the maker labels low poly.
- **AI-made models:** assume they fail. They only pass if they hold up from two metres away at real size.
- **Triangle count is not the test.** A crate can be simple and look real. A 20,000 triangle house can still look like a model village.
- **Quality first, speed second.** Start from the detailed version and make lighter LODs for distance. Never start from a simple one.
- **Texture sharpness:** aim for about 512 pixels per metre on things the player can walk up to. 2K covers 4 metres.

## Look and finish

- Photoreal materials under grey, soft northern light.
- Town palette, for reference: `#101010` `#252525` `#414141` `#F1EDE8` `#D60912` `#85090D` `#A5A3A0`. It belongs to signs, branding and menus. Do not tint brick, slate or grass to match it.
- Strong colour comes from shopfronts, doors, vehicles, bins and signs. Big surfaces stay muted.
- Nothing is spotless and nothing is a ruin by default. Most things are 20 to 100 years old and still in use.

## Sizes in metres

One Unity unit is one metre. Check every import against this table, because free models are often the wrong size.

| Thing | Size |
|---|---|
| Door | 1.9 to 2.1 high |
| Storey, floor to floor | 2.6 to 3.0 |
| Terraced house plot | 4.2 to 7 wide |
| Half of a semi | 6.5 to 8 wide |
| Front fence or wall | 0.8 to 1.3 high |
| Side gate | 1.6 to 2.1 high |
| Pavement | 1.8 to 2.6 wide, 3 at shops |
| Kerb | 0.12 high |
| Two-way street | 5.5 wide |
| Main road | 7.3 wide |
| Back lane | 3.0 to 3.7 wide |
| Car | 4.1 to 4.7 long, 1.3 to 2.0 high |
| Van | 1.85 to 2.9 high |
| Midibus | 2.5 to 3.2 high |
| Bus shelter | 2.3 to 2.7 high |
| Lamp post | 5 to 6 high, 8 on main roads |
| Wheelie bin | 0.95 to 1.15 high |
| Post box | 1.4 to 1.75 high |
| Bollard | 0.6 to 1.2 high |
| Road sign | 2.1 to 3.2 high |

## Buildings

### Terraces and Tyneside flats

- Long, straight brick rows, two storeys, at the back of the pavement or behind a tiny yard.
- Tyneside flats look like a terrace but have **paired front doors**, one for each floor. This is the strongest local marker there is. No free model found so far has it, so build it from the scanned brick, slate, windows and doors in this library.
- Stone or painted lintels and sills. Bay windows on the better streets.
- Slate roofs, with chimney stacks on the party walls and rows of clay pots.
- Back yards with brick walls, a plank door and a back lane.

### Suburbs

- Interwar semis: hipped roofs, bay fronts, brick below and render above on some.
- Post-war council houses: plain brick, shallow roofs, front and rear gardens.
- Later estates: cul-de-sacs, drives, integral garages, buff or red brick.

### Shops and the centre

- Brick upper floors over timber or aluminium shopfronts, with a flat above.
- Roller shutters down at night.
- Sandstone or stone-dressed banks, pubs and civic buildings on corners.
- One 1960s or 1970s concrete precinct, rendered, reclad and tired.

### Industry and the docks

- Brick works with arched windows and tall stacks, next to plain steel sheds.
- Palisade fencing, concrete hardstanding, scrubby birch and buddleia at the edges.
- Stone and timber quays, big iron bollards, creels, nets and small working boats.

### Regional differences

| Place it echoes | What to notice |
|---|---|
| Wallsend | Mostly brick with stone dressings, slate, two to three storeys tight to the pavement, long straight terraces and Tyneside flats, a post-war shopping centre |
| North Shields | Dark red and purple-brown Georgian brick near the old square, crisper red Victorian brick elsewhere, a fish quay below a steep bank |
| Whitley Bay | Red brick, stone dressings, slate, big bay windows, seaside shops and guest houses |
| Tynemouth | Older stone and brick, slate and some pantiles, sash windows, grand terraces facing the sea |
| Jarrow and Hebburn | Shipyard terraces and post-war council estates, plain and orderly |
| Newcastle and Gateshead | Taller stone streets, railway viaducts, bridges, tower blocks and steep banks to the river |

## Materials

| Part | Use | Avoid |
|---|---|---|
| Brick | Red, dark red and plum for terraces. Buff or brown for later estates. Soot in the joints | Orange new-build everywhere, thin American brick, painted white lofts |
| Stone | Buff sandstone, darkened by soot | Honey Cotswold stone, white limestone |
| Roof | Blue-grey Welsh slate first. Clay pantile on some old coastal buildings. Concrete tile on estates | Spanish barrel tile, asphalt shingle, bright red roofs |
| Render | Off-white, cream or grey, streaked under sills | Adobe, stucco, bright Mediterranean colour |
| Pavement | Grey concrete flags, 600 x 450 or 600 x 600 mm, patched with tarmac | Large US concrete slabs with grooves |
| Road | Worn grey tarmac with patches, covers and trench scars | Clean black asphalt, yellow centre lines |
| Back lane | Setts, patched with tarmac, central drain | Gravel alleys |
| Metal | Galvanised steel, chipped paint, coastal rust | Heavy Mad Max rust on everything |

**Roughness starting points for URP** (check in the game's own light): dry brick and flags 0.85 to 0.95, tarmac 0.85, slate 0.6 to 0.75, painted timber 0.45 to 0.6, UPVC 0.3 to 0.4, glass 0.05 to 0.1. Wet ground drops to 0.15 to 0.4.

## Windows and doors

- White UPVC casements are the most common window today. Timber sashes survive on older and better streets.
- Front doors are panelled, often with a small fanlight. Colours: dark green, navy, maroon, black, white.
- Letterboxes, house numbers and a step. No screen doors, no porches with swing seats.
- Shopfronts: stall riser, recessed door, fascia sign, shutter box.

## Streets

- Drive on the left. Right-hand-drive vehicles. British plates, white at the front and yellow at the back.
- White centre lines, double yellow lines at the kerb, zig-zags at crossings.
- Zebra crossings with yellow beacons, and push-button crossings.
- Official British sign faces only. The set in this library comes from the Department for Transport.
- Overhead wires on timber poles in older streets. No poles crowded with transformers.
- Red pillar boxes, grey or green cabinets, wheelie bins, grit bins, bus shelters.
- Not here: yellow school buses, US fire hydrants, hanging traffic lights, parking meters on poles, mailboxes.

## Planting

- **Street and park trees:** lime, sycamore, ash, rowan, silver birch, cherry, oak, hawthorn, Scots pine.
- **Coast:** low, windswept hawthorn, marram grass, gorse. Few big trees near the sea.
- **Brownfield:** birch, buddleia, bramble, willowherb, nettles, ivy.
- **Gardens:** privet and box hedges, hydrangea, roses, daffodils in spring.
- **Never:** palms, cacti, agave, cypress avenues, olive trees, redwoods.
- Spring is late, autumn is short, winter trees are bare and wet.

## Clutter, density and wear

- Terraces and back lanes: dense. Bins, a skip, a mattress, bikes, cones, satellite dishes.
- High Street: medium. A-boards, benches, bins, cycle stands, bus shelters.
- Suburbs and parks: sparse and tidy.
- Industrial: large open yards with clusters of pallets, drums, pipes and containers.
- Wear follows water, hands and traffic: under sills, below gutters, at kerbs, round handles.
- The nearer the sea, the more rust, faded paint and salt bloom.

## Light and weather

- Default is bright overcast with soft shadows and cool sky light.
- Low sun for much of the year. Long evenings in June, dark by four in December.
- Wet streets are normal. Sea fret on the coast.
- Night: warm sodium in older streets, white LED on main roads, colour only on the Neon Mile.

## Netro

Netro is Brack's own metro. It may feel like a North East light-rail system, but it must never copy Tyne and Wear Metro's yellow M, its lettering, its map or its train livery.

- **Kit of parts:** coloured enamel wall panels, ribbed or bare concrete, brushed steel, plain round lights.
- **Colours:** Hard Graft red `#D60912` as the single accent on cream `#F1EDE8` and charcoal `#252525`.
- **Stations:** Tanner Road, High Street, Market Square, Canal Docks, Riverside, Neon Mile, Deep Line. Give each one a single identifying detail, such as a panel colour or tile pattern.
- **Trains:** two-car, light-rail width of about 2.65 m, sliding doors on both sides, overhead wire.
- **Platforms:** level boarding, tactile strip, white edge line, help point, ticket machine, simple canopy.
- **Surface sections:** ballast, palisade fence, graffiti, birch and bramble banks.

## Districts at a glance

| District | Character | Lead materials |
|---|---|---|
| Tanner Road and Home Estate | Terraces and post-war council houses | Red brick, slate, flags |
| Kirkgate | Terraces round a football ground | Red brick, corrugated steel |
| Hollins and the Gardens | Semis and later suburbs | Brick, render, hedges |
| High Street and Old Market | Victorian shops with flats above | Brick, stone, painted timber |
| City Centre and Market Square | Larger stone and post-war blocks | Sandstone, concrete, glass |
| Kingsway and Riverside | Precinct and covered mall | Concrete, tile, steel |
| Industrial Quarter and Trading Estate | Works and sheds | Dark brick, cladding, concrete |
| Canal Docks and the quays | Working waterside | Stone, timber, iron |
| Back Alleys | Yards, bins and shutters | Setts, brick, steel |
| Neon Mile | Bars and takeaways | Dark brick, neon, wet tarmac |
| Common and Allotments | Grass, sheds, Victorian park details | Timber, iron, native trees |
| Netro and Deep Line | Stations and tunnels | Enamel, concrete, steel |

## Checklist before anything goes in a scene

1. Read its row in the manifest: decision, reason, and changes needed.
2. Compare its size with the table above, standing next to the player.
3. View it from player height in daylight, rain and night.
4. Stand two metres away. If it does not look photographed, stop.
5. Check for foreign wording, plugs, sockets, plates, signs and left-hand drive.
6. Add LODs and simple collision.
7. Note the result in the manifest.

## Where this came from

The game's own documents and data in the CabbageRecipe project come first. Regional facts were checked against:

- North Tyneside Townscape and Landscape Character appendix: https://www.northtyneside.gov.uk/sites/default/files/2026-07/10%20Appendix%20-%20North%20Tyneside%20Townscape%20and%20Landscape%20Character.pdf
- Tynemouth Village Character Statement, North Tyneside Council
- Metro design guide, FaulknerBrowns: https://faulknerbrowns.com/projects/metro-design-guide
- Traffic sign images, Department for Transport: https://www.gov.uk/guidance/traffic-sign-images

Roughness values, texture sharpness, clutter levels, the Netro colours and train width are design choices or starting points made for this library. They were not taken from a source.
