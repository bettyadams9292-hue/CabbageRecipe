# Batch 1 audit (Sloyd status), 19 Dec 2026

Sources: `batch1-sheet.tsv` (rows 4–478, 475 assets), `hollins-sheet.tsv`, `sloyd-queue-batch1.tsv`, `sloyd-log-2026-12-16.md`, repo docs.
Check on the repo: **no Batch 1 Sloyd id appears anywhere in `repo/`** (CLAUDE.md, docs, code). The only mention of Sloyd is in CLAUDE.md work-log entries #137 and #212. So the ids come only from the sheet, the queue and the log. The Hollins sheet has no id column.

Cross-checks that passed: all 222 "done" queue ids and all 222 log ids are on the sheet, with the same asset name and the same good/usable/wrong result. The 8 queue "hold" rows are the 8 "To make" hair rows.

## 1. Rows per status family

| Status family | Rows |
|---|---|
| Made in Sloyd (good), id | 162 (140 in the 16 Dec log + 22 not in it) |
| Made in Sloyd (usable), id | 69 (66 in log + 3 not in it) |
| Made in Sloyd (wrong, needs redo), id | 16 (all in log) |
| Already made in Sloyd, id | 24 |
| Already made in Sloyd: X (no id) | 91 |
| In 3D now, id | 2 |
| Waiting: character track paused | 100 |
| Not generated: assembled in game | 3 (rows 4–6, street blocks; fine as is) |
| To make | 8 |
| **Total** | **475** |

## 2. Rows that are not finished

### 2a. "To make" (8): all hair, type "Still made in code"
413 Quiff, 414 Curly, 415 Cornrows, 416 Mohawk, 417 Ponytail, 418 Stubble, 419 Goatee, 420 Short beard.
Held in the queue (N 186–193). These are character hair, so they fall under the paused character track, but the sheet says "To make", not "Waiting". Related: row 412 Buzz cut was generated anyway and came out wrong (see 2b).

### 2b. "Made in Sloyd (wrong, needs redo)" (16)

| Row | Name | Id | Log reason |
|---|---|---|---|
| 68 | Roller shutter | 7x7sh83c | open box frame, no slatted shutter |
| 113 | Residential road tile | 9xuee767 | concrete cube, not a thin road square; or keep the code-built road |
| 130 | Kitchen open shelving | 6wu4qnm4 | tall bookcase with cupboard, not a low 1.4 × 0.9 m open shelf |
| 181 | Medium combination safe | 8xtsc6yc | street litter bin ("LITTER"), not a safe |
| 376 | Eggs | f54e2q2i | single speckled egg, no half-dozen box |
| 412 | Buzz cut | trf3gp2e | whole male head bust on a plinth, not a hair mesh (character track) |
| 426 | Landscape painting | ix0ww7gz | tartan wingback armchair |
| 428 | Framed gig poster | 0h2bz3aw | 682,057 tris (4k target ignored), lying flat, poster unreadable |
| 436 | Stairwell (garage floor) | ttwl1dxk | cream box with a window, no stairs |
| 446 | Interior room walls | bbfe7ot2 | closed cube with door and shelving, not an open wall piece |
| 447 | Interior back wall | b5kf9ej0 | sci-fi bulkhead door cube |
| 449 | City skyline (off-strip areas) | vcckf48r | small London diorama on an island; redo or use an image |
| 460 | Side-street junction mouth | rx8tv15v | single red-brick townhouse, no side-street gap (maybe keep as a house) |
| 462 | Street end sign | umenq9de | US-style green "W. 23 ST" sign, not UK; redo or retexture |
| 466 | Skyline backdrop | gocbjphc | single corner-shop building; skyline better as an image/skybox |
| 471 | Litter and weeds | csbkjeqj | single crisp packet only; usable as one litter piece |

### 2c. "Already made in Sloyd: X", no id (91 rows)

Outcome: **8 rows resolve to an id** on the sheet. **10 have only a partial candidate.** **73 have no id anywhere.** On the Hollins sheet, 37 of the X names are still **"to generate"** and 6 are **"build in code"**, so the "already made" claim looks wrong for those.
Hollins column below: D = done in Sloyd (no id given), G = to generate, C = build in code, — = not on the Hollins sheet. "Self" means X is the row's own name.

| Row | Name | X (as written) | Id found (where) | Hollins | Flag |
|---|---|---|---|---|---|
| 14 | Point block | Fairclough Court tower block (Hollins) | none | D | Poor match: Hollins calls Fairclough Court a *slab* block. The tower is "Council tower block (Hollins House 1-64)" (D). Row 12, Council slab block w9yzd0s3, is a slab too |
| 18 | Estate stairwell and bin store | Estate stair tower + communal bin store (Hollins) | none | G (same name) | Not made |
| 24 | Wall postbox | Lamp-post postbox (Terrace Walk), "use without the post" | none (on neither sheet) | — | Different mount. Row 23 Pillar postbox 4zkl8bl6 is another object |
| 27 | Bollard | Concrete bollard / Black steel bollard | none | G | Not made |
| 30 | Recycling bin | Wheelie bin (blue recycling) | none | G | Not made; row 39 also has no id |
| 32 | Street electrical cabinet | Electrical junction box (Hollins), "same green street cabinet" | none | — | No such Hollins row; nearest is "Electrical feeder pillar" (D). Row 78 (smashed box czuciyiy) is the broken version |
| 33 | Street name sign | Street name plate (Hollins) | **5w93yokq** (row 461) | C | OK; Hollins sheet out of date |
| 35 | Road sign | Road sign on post | none | G | Not made (same as row 120) |
| 37 | Wheelie bin (brown) | self | none | G | Circular, not made |
| 39 | Wheelie bin (blue) | self | none | G | Circular, not made |
| 40 | Park bench | Estate bench (Hollins) "came out as a timber-slat park bench" | none | G | Text says it was generated, but no id is recorded anywhere |
| 41 | Weathered pallet stack | Pallet (Hollins): stack copies | **aq3yi1vb** (row 439) | G | OK (stack made in game) |
| 42 | Black bin bags | self | none | "Rubbish bags pile" D | Circular |
| 43 | Tyre stack | Car tyre pile (Hollins) | none | G | Not made |
| 44 | UK utility access cover | Manhole cover (Hollins) | none | C | Code-built, not Sloyd |
| 45 | Street planter | Concrete planter (Hollins) | none | G | Not made |
| 46 | Oil drum | Rusty oil drum | none | — | No trace |
| 47 | Builder's skip | self | none | "Builder's skip (full)" G | Circular, not made |
| 50 | Supermarket trolley | Shopping trolley (Hollins) | none | D | |
| 53 | Sheffield bicycle stand | Sheffield cycle stand | none | D | |
| 54 | Trade waste bin | Commercial 1100L bin (Hollins) | none | D | |
| 55 | Timber pallet | Pallet | **aq3yi1vb** (row 439) | G | OK |
| 63 | Brick garden wall | Low brick front wall | none | "…with gate" G | Not made |
| 73 | Rainwater downpipe | Guttering and downpipe | candidate tfh1kl18 (row 470 Drainpipes, usable: "gutter with downpipes") | "Plastic guttering and downpipe" G | Use row 470? |
| 74 | Guttering | Guttering and downpipe | candidate tfh1kl18 (row 470) | G | as 73 |
| 75 | Up-and-over garage door | Up-and-over garage door + garage row | candidate eiq97w2s (row 17 Lock-up garage row) | "…door (open)" G | Only if the garage row's doors are enough; no separate door model |
| 76 | Alarm box | Burglar alarm box | none | G | Not made |
| 77 | Grey electrical junction box | Electrical junction box | none | — | Row 78 czuciyiy is the smashed version only |
| 82 | Wall lamp | Wall bulkhead light / back lane lamp | none | G | Not made |
| 90 | Litter bin (free-standing) | Litter bin | **5fpixb58** (rows 29, 89) | D | OK |
| 93 | Close-board fence | Close-board timber fence | **vn6v63mu** (row 175) | — | OK |
| 94 | Broad canopy shade tree | street tree / tree (earlier Sloyd) | none | "Street tree with tree grille" D | Loose match (tree with grille vs broad canopy) |
| 95 | Chain link fence run | Chain-link fence run + gate | none | "Chain-link fence run" D (no gate) | Row 177 5vn2w058 is the damaged version |
| 106 | Road drain | Road drain grate | none | D | |
| 107 | Kids BMX | Kids' BMX | none | "Abandoned kids' BMX" G | Not made |
| 111 | Playground roundabout | Roundabout | none | G | Not made |
| 114 | Wheelie bin | Wheelie bin (black) "in queue" | **alxebyvu** (row 36) | D | OK; "in queue" is stale |
| 115 | Dropped kerb | Kerb run with dropped kerb | none | C | Code-built |
| 120 | Road sign | Road sign on post | none | G | Not made (same as row 35) |
| 135 | Dressing table | Dressing table with mirror | none | G | Not made |
| 144 | Double bed | self | none | "Double bed (made)" G | Circular, not made |
| 149 | Commercial dumbbell rack | dumbbell rack (earlier Sloyd) | none | — | No trace |
| 156 | Olympic barbell | barbell (earlier Sloyd) | candidate s253r6a3 (row 158 Olympic barbell 40 kg, usable: bare bar) | — | |
| 157 | Loaded bumper-plate barbell | barbell with plates (earlier Sloyd) | none. Rows 158–166 exist, but the log says 158, 159 and 165 are bare bars with no plates | — | Probably not made |
| 170 | Professional four-rope boxing ring | boxing ring (earlier Sloyd) | none | — | No trace |
| 171 | Galvanised palisade fence | Palisade fence run | none | D | |
| 173 | Galvanised chain-link fence | chain-link fence (Hollins + earlier) | none | D | |
| 174 | Chain-link pedestrian gate | Chain-link fence run + gate | none | Hollins row has no gate; "Play area fence and gate" G | Gate may not exist |
| 176 | Damaged missing-board timber fence | Close-board timber fence (damaged) | none | G | Row 175 vn6v63mu is the undamaged fence |
| 187 | Barbell | barbell (earlier Sloyd) | candidate s253r6a3 (row 158) | — | |
| 189 | Dumbbell medium | dumbbell (earlier Sloyd) | none | — | Rows 188 large 75pfbu4x and 191 small sgxnvodv exist; no medium |
| 190 | Dumbbell rack | dumbbell rack (earlier Sloyd) | none | — | No trace |
| 193 | Flat bench | weight bench (earlier Sloyd) | none | — | No trace |
| 197 | Punch bag | hanging punch bag (earlier Sloyd) | none | — | No trace |
| 199 | Display cabinet | Pawn shop display cabinet | none | D | |
| 203 | Bathtub | bath (earlier Sloyd + Hollins) | none | "Bath with shower and screen" G | Not made in Hollins |
| 204 | Bed double | Double bed | none | G | Not made |
| 205 | Bedside table with a drawer | Bedside table | candidate ip0usxko (row 138 Bedside cabinet, good) | "…with lamp" G | |
| 207 | Kitchen cabinet | Kitchen base unit with worktop | none | G | Not made |
| 209 | Wall kitchen cupboard | Kitchen wall unit | candidate 236ydgrq (row 210 Double wall kitchen cupboard, good) | G | Double rather than single unit |
| 211 | Tall fridge freezer | Fridge-freezer | none | G | Not made |
| 212 | Kitchen microwave | Microwave | none | G | Not made |
| 213 | Kitchen sink | Kitchen sink unit | none | G | Not made |
| 214 | Kitchen stove | Freestanding gas cooker | none | G | Not made |
| 215 | Wall light | Wall bulkhead light | none | G | Not made |
| 217 | Doormat | self | none | only "Letters on the doormat" G | Circular |
| 218 | Table coffee | Coffee table | **ugdxisng** (row 133) | — | OK |
| 219 | Flat-screen TV | self | none; candidate 4xs38uql (row 442 Telly, usable, TV on stand) | "Second-hand flat-screen TV" D | Circular |
| 323 | Glass bottle | Glass bottle (weapon) | none | D | |
| 324 | Broken bottle | Broken bottle (earlier pass) | none | — | No trace |
| 361 | Chips | Takeaway box and chips | none | G | Not made |
| 363 | Energy drink | energy drink can (earlier Sloyd) | none | — | Rows 352 wxl55j3s / 360 kwydmbce are fizzy-drink cans |
| 364 | First aid kit | first aid kit (earlier Sloyd) | none | — | No trace |
| 398 | Pasta bake | plate of pasta (earlier Sloyd) | none | — | Different dish |
| 404 | Meal deal | self | none | "Sandwich pack" C | Circular; row 399 Ham and cheese sandwich 9not0ik7 is only the sandwich |
| 408 | Crisps | Bag of crisps | none | G | Not made |
| 421 | 65" wall TV | Large flat-screen TV | none | "…on stand" G | Not made; on a stand, not wall-mounted |
| 435 | Computer desk | Computer desk with monitor | none | "Gaming chair and desk" G | Not made |
| 437 | Boxing ring | boxing ring (earlier Sloyd) | none | — | Same as row 170 |
| 443 | Cardboard boxes | self | none | D | |
| 445 | Fence | Fences | none | — | Too vague (fence rows 93/110/171/175 all exist) |
| 451 | Parked car | Parked hatchback | none | D | |
| 452 | Parked van | Parked white van | none | D | |
| 453 | Abandoned car | Car on bricks / burnt-out car | none | Burnt-out car D, Car on bricks G | Half made |
| 456 | Hanging punch bag | hanging punch bag (earlier Sloyd) | none | — | Same as row 197 |
| 457 | Shelving unit | shelving with stock (earlier) + lock-up shelving (Hollins) | none | "Lock-up clutter shelving" G | |
| 459 | Lock-up garage (Estate King's) | Lock-up garage row | **eiq97w2s** (row 17) | D | OK |
| 465 | Gate in a fence | Fence gates | none | — | Vague; candidates: 125 Garden gate x3k6mmx4, 172 Lockable palisade gate vp2xcc5u, 179 Broken timber gate com85t0r |
| 467 | Kerb run | self | none | "Kerb run with dropped kerb" C | Code-built |
| 468 | Pavement section | Road and pavement section | none; candidate r72ufcnp (row 117 Pavement slab, usable) | "Road and pavement surfaces" C | Code-built |
| 469 | Road section | Road and pavement section | none | C | Row 113 road tile 9xuee767 is wrong |

### 2d. Odd or unresolved status text
- **14:** the name mixes "Fairclough Court" (a slab block on Hollins) with "tower block". It is unclear which model is meant.
- **24:** "use without the post": the source model is a lamp-post box and would need the post cut off. That model has no id.
- **40:** "came out as a timber-slat park bench": a generation happened, but its id isn't recorded, and Hollins still says "to generate".
- **41:** "stack copies": the stack is built in game from the row 439 pallet. Fine once noted.
- **114:** "in queue" is stale; row 36 Wheelie bin (black) has id alxebyvu.
- **324:** "Broken bottle (earlier pass)": no record of that pass or its id.
- **"(earlier Sloyd)", 18 rows:** 94, 149, 156, 157, 170, 173, 187, 189, 190, 193, 197, 203, 363, 364, 398, 437, 456, 457. These name models from an earlier Sloyd session with no id anywhere (not in the sheet, the Hollins sheet or the repo). Someone has to find the ids in the Sloyd library or remake the models.
- **Self-references, 10 rows:** 37, 39, 42, 47, 144, 217, 219, 443, 467, plus near-self 404 (Meal deal). X is the row's own name, so the status points nowhere.
- **Hollins sheet out of date:** 37 X names are still "to generate" there (listed in 2c). Batch 1 rows with ids, such as 23 Pillar postbox, 31 Red telephone kiosk, 48 Traffic cone, 112 Playground slide, 123 Telegraph pole, 220 Toilet, 221 Washing machine, 291 Football, 424 Heated towel rail, 425 Laundry basket and 439 Pallet, are also "to generate" on Hollins. Either the Hollins sheet needs updating, or the "already made" claims are wrong.
- **25 "Made in Sloyd (good/usable)" rows are not in the 16 Dec log or queue.** Their quality grade has no log behind it: 8, 9, 10, 12, 15, 19, 20, 21, 25, 26, 28, 34, 36, 38, 49, 51, 52, 57, 58, 59, 60, 61 (22 good) and 56, 62, 64 (3 usable). These are presumably the pre-16-Dec models (CLAUDE.md #212 counts only 222 rows for 16–17 Dec). They are in the review list in section 4.
- **65 Bay window pas9q2ds, 66 Sash window q4tmsxdd:** "In 3D now" is a status format used only here. These rows were not in the 16 Dec run.
- **Wrong rows with a "keep as something else" note:** 460 (good as a house), 466 (good as a corner shop), 471 (one crisp packet), 113 (keep the code road?). Each needs a decision.
- **Hair:** 8 "To make" rows and 412 Buzz cut sit in "Still made in code" under the paused character track, and their status doesn't say "Waiting".

### 2e. Duplicate ids
- **5fpixb58:** row 29 Litter bin (Street & architecture) and row 89 Litter bin (Interior & street kit). Row 90, "Litter bin (free-standing)", also points to it. Same object, so sharing makes sense.
- No other id is used twice.
- Same name with *different* ids, for information: 325 Apple tvzesbtb and 409 Apple wvj6s1nj. Two models of the same object; one is redundant.
- Same name, both without ids: 35/120 Road sign.

## 3. "Waiting: character track paused" (100 rows, 222–322 except 291 Football)
Not proposed for making (characters paused per house rules).
- **Body (4):** 246 Base human body, 247 Background human body (light), 248 Skin set (37 skins), 249 Eyes.
- **Hair and facial hair (14):** 273 Beard scruffy, 274 Beard viking, 275 Moustache viking, 276 Hair short messy, 277 Hair crop, 278 Hair swept, 279 Hair shaggy, 280 Hair bob, 281 Hair bob bangs, 282 Hair bobcut, 283 Hair bun, 284 Hair braid, 285 Hair long, 319 Afro.
- **Clothes (tops, bottoms, suits) (47):** 250 Polo shirt, 251 Tee male, 252 Tee female, 253 Tee tucked, 254 Jumper fisherman, 255 Vest top, 256 Camisole, 257 Cargo trousers, 258 Denim shorts, 259 Wool trousers, 286 Suit m, 287 Suit f, 288 Hoodie, 289 Tracksuit top, 290 Sweatshirt, 292 Bomber, 293 Puffer, 294 Leather, 295 Denim jacket, 296 Coat, 297 Hivis, 298 Vest, 299 Trackies, 300 Joggers, 301 Jeans, 302 Work trousers, 303 Fight shorts, 304 Shorts, 305 Tee, 306 Polo, 307 Shirt, 308 Jumper, 309 Quarter zip, 310 Gilet, 311 Windbreaker, 312 Harrington, 313 Chinos, 314 Cargo shorts, 315 Denim shorts, 268 Fight gloves, 269 Gloves short, 270 Socks low, 271 Socks high, 272 Face mask, 237 Face covering, 244 Leather belt, 222 Hand wraps.
- **Footwear (7):** 260 Plimsolls, 261 Ankle boots m, 262 Ankle boots f, 263 T bars, 320 Trainers, 321 Runners, 322 Hitops.
- **Headwear (17):** 224 Head guard, 225 Black cap, 226 Red cap, 227 Beanie, 229 Navy cap, 230 White cap, 231 Red beanie, 232 Grey beanie, 233 Bucket hat, 234 Black bucket hat, 235 Flat cap, 264 Flat cap, 265 Cloche hat, 316 Beanie, 317 Cap, 318 Bucket hat, 223 Gumshield.
- **Glasses and jewellery (11):** 228 Sunglasses, 236 Glasses, 266 Glasses library, 267 Glasses frames, 238 Lucky gold chain, 239 Silver chain, 240 Gold chain, 241 Digital watch, 242 Silver earring, 243 Signet ring, 245 The Scrap Yard title belt.

Total: 4 + 14 + 47 + 7 + 17 + 11 = 100.
Duplicated names within this group: Beanie 227/316, Bucket hat 233/318, Flat cap 235/264, Denim shorts 258/315.

## 4. Done rows not checked in the 16 Dec log (made earlier): 51 rows, 50 unique ids
The same list, without a header, is in `older-ids-batch1.tsv`.

```
7	By-law terrace	tyeutkk8
8	Bay-fronted terrace	k6ilm3yo
9	Terrace with attic dormers	qfn6cfjv
10	Street-corner local	vfkgffjv
11	End-of-terrace house	ja6te2kh
12	Council slab block	w9yzd0s3
13	Deck-access flats	93i6j12x
15	Victorian tenement	ykis2hnx
16	Estate shop parade	zfz07mol
17	Lock-up garage row	eiq97w2s
19	Inter-war semi	ji1y3hr1
20	Brick semi with dormers	i8oy5h58
21	Three-storey town house	9s4qsjg5
22	Pebble-dash semi pair	u3y87se0
23	Pillar postbox	4zkl8bl6
25	Timetable board	8h1nmzme
26	Street lamp	7kt11g9k
28	Railings	c46gx5uy
29	Litter bin	5fpixb58
31	Red telephone kiosk	bzujxbb8
34	Pedestrian crossing	12atqa08
36	Wheelie bin (black)	alxebyvu
38	Wheelie bin (green)	x8vi0erb
48	Traffic cone	jp5cdofe
49	Roadworks barrier	dmrv25xj
51	Timber crate	hyzjz418
52	Picnic table	m7t9zavy
56	UK traffic lights	iffafojl
57	Pay-and-display machine	abdkla9i
58	Cashpoint kiosk	n6bp4qy1
59	Community notice board	rwouytxx
60	Pavement café menu stand	3zmjiw4q
61	Sack truck	e9fxfyy7
62	Market stall	fwow837p
64	Victorian terraced front door	8g8hgrhq
65	Bay window	pas9q2ds
66	Sash window	q4tmsxdd
89	Litter bin	5fpixb58
112	Playground slide	js0ile8h
123	Telegraph pole	9zw3blh8
133	Coffee table	ugdxisng
175	Close-board timber fence	vn6v63mu
220	Toilet	7jxm7m6s
221	Washing machine	s6a2qies
291	Football	3k00k9v1
424	Heated towel rail	iv8xc3ro
425	Laundry basket	pwy56n1l
439	Pallet	aq3yi1vb
450	Tattoo bed	axmedzy2
458	Tattoo flash wall	qw2cxb8v
461	Street name plate	5w93yokq
```
