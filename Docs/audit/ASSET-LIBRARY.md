# The new asset library: what was found, looked at and decided

24 December 2026. Two finds in `HARD_GRAFT_ASSET_LIBRARY`, beside the project. Originals are never changed; the game uses corrected copies.

## How a new model gets into the game

1. Look at it: front, back, and from two metres at the front door. Measure it. (Not its name, not its texture sheet.)
2. Ask the nine questions in Part 1 of the directive. If it fails, write the reason here and leave it on the shelf.
3. Add a line to `Tools/Assets/intake.txt`. Unity: **Hard Graft > Assets > Bring in the approved new models**. The report is `Logs/library/intake.txt`.
4. A house also needs its doors (`Tools/Town/doors.txt`), lit windows (`Resources/World/windows.txt`) and a place in a street (`Tools/Town/houses.mjs`). Then **Hard Graft > Town > Find number plate places** and **Check the town**.
5. Photograph it standing on a real street, day and night, before calling it done.

Corrections the importer makes when a line asks: `flat` (panes and walls shaded flat), `turn` (inside-out faces turned), `cut` and `both` (leaves), `tree`.

## 1. New Sloyd models (8 zips, 84 models, all opened, measured and looked at)

**69 approved, 15 rejected or held.**

| No. | Model | Size (m) | Triangles | Where it goes | Note |
|---|---|---|---:|---|---|
| 001 | Semi1930sBay | 13.2 x 8.5 x 8.37 | 11,026 | Interwar estates |  |
| 002 | Semi1930sGable | 13.2 x 8.8 x 8.5 | 7,251 | Interwar estates |  |
| 003 | CouncilSemi1920s | 13.2 x 8.2 x 7.5 | 5,804 | Council and postwar estates |  |
| 004 | TynesideFlats | 6.4 x 8.6 x 8.5 | 3,913 | Terraces, Victorian streets | turned, flat shading |
| 005 | TerraceEndGable | 5.6 x 8.5 x 8.5 | 2,310 | Right-hand end of 004 rows |  |
| 006 | CornerShopVictorian | 7.0 x 9.0 x 9.0 | 7,034 | Corner shop |  |
| 007 | CouncilTerrace1950s | 6.0 x 7.8 x 7.5 | 7,192 | Council and postwar estates |  |
| 008 | Terrace1970s | 5.6 x 7.4 x 8.0 | 1,468 | Postwar estates |  |
| 009 | ModernDetachedGarage | 8.73 x 8.4 x 9.03 | 5,135 | Modern closes |  |
| 010 | ModernSemi | 10.6 x 8.4 x 9.2 | 3,372 | Modern closes |  |
| 011 | Bungalow | 10.0 x 6.2 x 8.5 | 4,213 | Interwar estates |  |
| 012 | DetachedEdwardian | 9.5 x 11.0 x 9.5 | 5,588 | Villas |  |
| 013 | GarageBrickSingle | 3.68 x 3.3 x 6.09 | 1,682 | Not placed yet |  |
| 014 | GarageConcreteSingle | 3.1 x 2.4 x 5.4 | 3,369 | Not placed yet |  |
| 015 | GarageDouble | 6.19 x 3.81 x 6.3 | 3,989 | Not placed yet |  |
| 016 | RearOffshoot | 2.94 x 5.6 x 3.89 | 2,158 | Not placed yet |  |
| 017 | Conservatory | 3.6 x 2.8 x 3.17 | 3,310 | Not placed yet |  |
| 027 | VictorianDetached | 6.8 x 10.11 x 6.7 | 4,509 | Villas, interwar |  |
| 030 | SemiDetachedHouse_CreamRender | 10.0 x 6.8 x 6.8 | 17,948 | Same shape as q5992fok, other colours |  |
| 031 | SemiDetachedHouse_DarkBrickWhitePebbledash | 10.0 x 6.8 x 6.8 | 17,948 | Same shape as q5992fok, other colours |  |
| 038 | TerraceHouse_GreyPebbledash | 5.68 x 8.5 x 5.81 | 19,734 | Same shape as ja6te2kh, other colours |  |
| 039 | TerraceHouse_BuffBrown | 5.68 x 8.5 x 5.65 | 20,000 | Same shape as ja6te2kh, other colours |  |
| 040 | TerraceHouse_WhiteUpstairs | 5.68 x 8.5 x 5.81 | 19,734 | Same shape as ja6te2kh, other colours |  |
| 042 | VictorianTerrace_SootyRed | 5.17 x 10.0 x 6.22 | 19,998 | Same shape as qfn6cfjv, other colours |  |
| 043 | VictorianTerrace_YellowBuff | 5.17 x 10.0 x 6.22 | 19,998 | Same shape as qfn6cfjv, other colours |  |
| 044 | VictorianTerrace_WhiteFront | 5.17 x 10.0 x 6.22 | 19,998 | Same shape as qfn6cfjv, other colours |  |
| 045 | BrickTerrace_YellowBuff | 4.92 x 8.0 x 5.31 | 20,000 | Same shape as o7qvar85, other colours |  |
| 046 | BrickTerrace_DarkBrownRed | 4.92 x 8.0 x 5.31 | 20,000 | Same shape as o7qvar85, other colours |  |
| 047 | BrickTerrace_GreyRender | 4.92 x 8.0 x 5.31 | 20,000 | Same shape as o7qvar85, other colours |  |
| 048 | VictorianTerrace_Plum | 4.95 x 8.0 x 5.16 | 19,999 | Same shape as k6ilm3yo, other colours |  |
| 049 | VictorianTerrace_OrangeRedGreenBay | 4.95 x 8.0 x 5.16 | 19,999 | Same shape as k6ilm3yo, other colours |  |
| 050 | VictorianTerrace_PaleBlue | 4.95 x 8.0 x 5.16 | 19,999 | Same shape as k6ilm3yo, other colours |  |
| 051 | BayTerrace_DarkRed | 5.56 x 9.0 x 6.7 | 20,000 | Same shape as 1wziw98c, other colours |  |
| 052 | BayTerrace_Buff | 5.56 x 9.0 x 6.7 | 20,000 | Same shape as 1wziw98c, other colours |  |
| 055 | GardenTerrace_DeepRed | 5.66 x 9.0 x 7.28 | 19,995 | Same shape as tyeutkk8, other colours |  |
| 056 | GardenTerrace_BuffRedBands | 5.66 x 9.0 x 7.28 | 19,995 | Same shape as tyeutkk8, other colours |  |
| 062 | TerraceFlatFront | 5.0 x 9.1 x 8.64 | 2,632 | Terraces, pit rows |  |
| 063 | PitCottage | 5.2 x 6.4 x 7.0 | 8,038 | Pit rows |  |
| 068 | SemiCouncil1950s | 12.6 x 8.75 x 7.5 | 6,552 | Council and postwar estates | 496 inside-out triangles turned, flat shading |
| 070 | FourInABlock | 13.88 x 9.25 x 9.02 | 5,308 | Council and postwar estates | 1,046 inside-out triangles turned, flat shading |
| 126 | ShrubLaurel | 1.6 x 1.6 x 1.5 | 3,000 | Gardens |  |
| 127 | ShrubHydrangea | 1.2 x 1.05 x 1.2 | 3,000 | Gardens |  |
| 128 | ShrubRhododendron | 2.2 x 1.9 x 2.0 | 3,000 | Gardens |  |
| 129 | ShrubForsythia | 1.5 x 1.7 x 1.5 | 1,912 | Gardens |  |
| 131 | ShrubLavender | 0.68 x 0.6 x 0.69 | 5,158 | Gardens |  |
| 132 | ShrubRose | 1.0 x 1.15 x 1.0 | 2,844 | Gardens |  |
| 133 | ShrubPampas | 1.55 x 2.4 x 1.55 | 5,166 | Not placed yet |  |
| 137 | Nettles | 1.17 x 0.88 x 0.79 | 7,990 | Not placed yet |  |
| 139 | GrassTuftLong | 0.79 x 0.58 x 0.69 | 2,798 | Not placed yet |  |
| 141 | ReedsBank | 1.4 x 1.8 x 0.9 | 2,114 | Not placed yet |  |
| 143 | HedgePrivet | 2.0 x 1.2 x 0.6 | 1,972 | Leaves used on privet hedges |  |
| 144 | HedgeBeech | 2.0 x 1.7 x 0.7 | 1,972 | Leaves used on beech hedges |  |
| 145 | HedgeConifer | 2.0 x 2.4 x 0.9 | 1,972 | Leaves used on leylandii |  |
| 149 | Daffodils | 0.8 x 0.39 x 0.59 | 2,800 | Not placed yet |  |
| 173 | FenceClosePlain | 1.83 x 1.8 x 0.06 | 288 | Not used: same as the boards in use |  |
| 174 | FenceWaney | 1.83 x 1.6 x 0.08 | 888 | Panel used on waney fences |  |
| 175 | FenceHitMiss | 1.83 x 1.75 x 0.08 | 228 | Panel used on hit-and-miss fences |  |
| 177 | WallBrickCoping | 2.0 x 0.75 x 0.28 | 76 | Not used: brick is blurred |  |
| 179 | WallYardBrick | 2.0 x 2.0 x 0.24 | 48 | Not used: brick is blurred |  |
| 180 | WallSandstone | 2.0 x 1.1 x 0.4 | 852 | Not used: face blurred; its cock-and-hen top was copied |  |
| 188 | PierBrick | 0.45 x 1.3 x 0.45 | 382 | Not used: piers drawn in each wall's own brick |  |
| 193 | PillarBoxRed | 0.5 x 1.65 x 0.5 | 3,962 | Not placed yet |  |
| 198 | BollardIron | 0.25 x 1.0 x 0.25 | 3,696 | High street, villa and Victorian bollards |  |
| 245 | TerraceStoneBay | 5.6 x 9.1 x 8.9 | 2,496 | Victorian and Edwardian streets |  |
| 246 | TynesideFlatsPlain | 6.4 x 8.75 x 8.72 | 3,410 | Terraces, pit rows |  |
| 247 | TynesideFlatsEnd | 6.79 x 8.75 x 8.97 | 3,492 | Right-hand end of 246 rows |  |
| 249 | TerraceDoubleFront | 9.0 x 8.83 x 9.07 | 4,022 | Edwardian streets, villas |  |
| 250 | TerraceCornerSplay | 7.78 x 8.72 x 8.69 | 4,900 | Residential corners |  |
| 251 | TerraceBoardedUp | 5.0 x 8.55 x 8.5 | 3,400 | One boarded-up house here and there |  |

### Rejected or held

| No. | Model | Why |
|---|---|---|
| 028 | BrickTenement | Four-storey brick tenement: not a North East street house. Held for converted flats in the centre |
| 029 | BrickCottage | Roof far too tall for a cottage (9.7 m), missing brick faces |
| 032 | SemiDetachedHouse_BuffBrick | Right-hand porch melted: no door in it |
| 033 | SemiDetachedHouse_WhiteHalfBrickHalf | One front door is a black blob |
| 034 | SemiDetachedHouse_OrangeRedCream | Right-hand porch melted |
| 035 | SemiDetachedHouse_GreyPebbledash | Both porches melted, doors gone |
| 036 | SemiDetachedHouse_HungTiles | Right-hand porch melted |
| 037 | SemiDetachedHouse_PaleYellow | Porches melted; windows are flat grey boards |
| 041 | TerraceHouse_Cream | Back wall and a window covered in torn patches |
| 053 | BayTerrace_RedBrown | Front door smeared with dark streaks |
| 054 | BayTerrace_CreamBay | Bright orange brick, not a colour the North East built in |
| 057 | Cottage | Front windows have lost their frames; same shape as the boarded-up council house |
| 058 | Townhouse | Same model as the townhouse already in the game |
| 071 | BungalowPair | Good model, but its doors are on the end walls and the town needs a front door. Held for sheltered housing |
| 248 | TerraceThreeStorey | Roof picture has striped gaps. Held for a repaint |

## 2. The downloaded library (708 files on disk, 197 more need Kurt's own Fab or Epic account)

The manifest marks 615 as approved. That was decided from descriptions and file checks. Looking at the 702 preview pictures shows that **for nearly every prop the picture is its flat texture sheet, not the object**, so nobody has yet seen its shape. Those count as *not yet seen*, not approved.

| Category | On disk |
|---|---:|
| Materials And Textures | 304 |
| Roads And Streets | 131 |
| Interiors | 110 |
| Props | 57 |
| Vegetation | 46 |
| Architectural Systems | 22 |
| Parks And Recreation | 21 |
| Buildings | 16 |
| Netro | 1 |

- 3D models among them: **240**, all to be opened before use. Surfaces and pictures (brick, slate, tarmac, setts, leaks, leaves) were judged from their pictures.
- **Surfaces worth using first:** Road012 to 015 (patched tarmac), AsphaltDamage sets, PavingStones115 (wet setts) and 070, TactilePaving002 and 006, RoofingTiles003, roof_slates_03, Leaking001 to 009 (stains under sills), ChewingGum, GraffitiSet001, sign-faces.zip (UK traffic signs), Bark001/006/014, LeafSet012/028/029.
- **Do not use:** Road010 and RoadLines with yellow centre lines, the walking-man road marking (American); box_profile red, CorrugatedSteel in pink, sky blue and orange; concrete_panels shingles; clay_roof_tiles_02 (Mediterranean pantile); wall patterns with toy-like bright bricks (brick_4, Bricks029).
- **No trees:** the six native trees have a picture each but no model; the library's own check removed them as not realistic.

## 3. Grown for the game

Eleven British trees (lime x2, silver birch x2, oak x2, ash, sycamore, hawthorn, rowan with berries, purple plum) grown by `Tools/Trees/grow.py` from the library's CC0 bark and leaf photographs, 4,200 to 6,300 triangles each. They replaced 6,258 trees of four lumpy models, 846 of them bright red Japanese maples. A street keeps to one sort. The clipped ball shrub in every garden is now laurel, hydrangea, rhododendron, rose, lavender, forsythia or, still, sometimes the ball.

## 4. What it did to the town

| | Before | After |
|---|---:|---:|
| House and shop shapes and colours in use | 30 | 70 |
| Copies of the commonest house | 1,025 | 314 |
| Boarded-up houses | 298 | 76 |
| Tyneside flats (two doors side by side) | 0 | 438 buildings |
