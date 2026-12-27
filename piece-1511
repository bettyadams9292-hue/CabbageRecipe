# Proportions and shopfronts: what was wrong, and what was done

The brief is `Docs/prompts/world-proportion.md` (26 December). Everything is measured against **the player: 1.775 m tall**, in square-on drawings with a metre grid
(Hard Graft > Town > Draw front elevations; the player stands beside each building). Sizes aimed for: door leaf 1.95-2.1 m, floor to floor 2.5-3.0 m, shop fascia board 0.56-0.62 m deep with
its foot about 2.75 m up, shopfront 3.35-3.6 m in all. The library's own models are never changed: corrections are made to the copy that stands in the town (`Scripts/Game/Town/ModelFix.cs`).
"Seen" says where the result has been looked at.

## Batch 1 (26 December)

| Building | In the town | Problem | Cause | Correction | Reusable | Seen | Still to do |
|---|---|---|---|---|---|---|---|
| Bay terraces dfcrutfw, 1wziw98c, ns051, ns052 | 619 | Front door 1.60-1.63 m tall, 0.9 m off the ground | Modelled small, then scaled by its roof | Storeys set by bands: doors now 1.87 m, step 0.55 m, roof and width as they were | Yes, `Heights` | Editor: drawing and street | Brick courses at the very foot are squashed by 40% |
| Garden terraces tyeutkk8, ns055, ns056 | 375 | Door 1.55 m, a metre off the ground; tiny windows upstairs | The same; windows measured short | The same (door 1.90 m); whole windows | Yes | Editor: drawing and street | |
| Brick terraces o7qvar85, ns045-047; kkm2fgkl; semis ns030, ns031, q5992fok, u3y87se0 | 744 | A small window inside a bigger one | Only part of each window's glass was measured | Whole openings (`Tools/Town/whole.py`) | Yes | Editor: drawings | |
| Edwardian detached ns012 | 14 | Curtains in the front door | Door measured as a window | Taken out | - | Editor: drawing | |
| Shops ye9tf391, 1g4et8iu, 1qjlcx68, 21xr9lyi | 330 | Ground floor 4.1-4.45 m, doors about 3 m; smeared moulded fronts, a box for a sign | Modelled shopfronts | Ground floor to 3.5-3.6 m; front cut out and built new | Yes, `ShopFit` | Editor: drawing and street | |
| Shop lj3vm7lz | 69 | Upper floors 2.1 m apart | Scaled to a height with one storey too many | Upper floors to 2.55 m; new front | Yes | Editor: drawing and street | |
| Shops uy0rfqr3, 4byg2qcs, 2xcqk4jv | 128 | The same smeared fronts; 2xcqk4jv had a white lump over its sign and black windows upstairs | Modelled shopfronts | New fronts, windows upstairs | Yes | Editor: drawing and street (2xcqk4jv: drawing) | |
| Corner shops vfkgffjv | 55 | No name at all, net curtains in the shop window | Taken for a house when windows were measured | Named and given a trade; new front | Yes | Editor: drawing and street | |
| Offices xxjwcyov | 141 | Doors about 3 m tall under a 5.6 m ground floor | Modelled so | Piers lowered, arches kept: doors 2.25 m, ground floor 4.7 m; whole windows | Yes | Editor: drawing and street | Its own proper front doors; the stone is a bit soft; too many of the one building |
| Every other sign (units, offices, street furniture) | all | A box with a small blurred picture of the words | `ShopSigns.Board` | A tray with folded edges and raised letters, in the brand book's own typeface | Yes | Part: offices | Looked at one by one |

## Looked at and right as they are
ns001-005, ns007-011, ns038-040, ns042-044, ns048-050, ns062, ns063, ns068, ns070, ns245-247, ns249-251, 103qu7uv, 38edw8ne, ji1y3hr1, k6ilm3yo, qfn6cfjv, rx8tv15v, wp616slp, 4yptulcz: doors 1.95-2.1 m, floors 2.4-2.9 m.

## Batch 2 (26 December, evening): every business its own front

| What | Problem | Correction | Seen | Still to do |
|---|---|---|---|---|
| The 37 designed brands (Doner Dynasty, Curruptys, Abra Kebabra ...) | A typeface on a coloured board | A logo each, drawn from scratch (`Tools/Signs/brands.py`): emblem, lettering, and how the sign is made (tray, light box, timber battens, painted), LED lines, patterns | Drawn one by one, day and night (20 of them), some in the street | JD Streets and the other clothes shops share one window |
| The 80 named local shops and the families' | The same | Twenty trade emblems, three colour schemes a trade, signwriter's lettering (`trades.py`) | Design sheets, all; street, some | |
| Windows | Bookies, gyms, off-licences, nail bars, tattooists, jewellers, pound shops and sofa shops had another trade's window | Eight new scenes (`ShopDisplays2`), a public bar (`PubWindow`) | Editor | |
| Doors | The window display showed through the door as well | A view of the way in: mat, clear floor, counter (`ShopDoors`, eight kinds) | Editor: drawing and street | |
| Pubs 22j4dcdp | Gibberish moulded name and hanging signs | Cut away; new front, name, corner boards for the bar and the lounge, lamps | Editor: drawing and street | |
| Offices rl5wrk3s | Entrance a black slab; ground-floor windows smeared | Glazed doors with the reception behind; framed windows | Editor: street | |
| Grocery ny9fcu0w, parades zfz07mol and ghdoa2as, house i8oy5h58 | Door 2.8 m; flats 1.4 m high; a dead bush and half a metre of mud moulded on | Storeys and doors set right, scraps cut off | Editor: drawing | The parades and the house aren't used in the town or the fight streets at present |
| Street cabinets | Stood against shop windows | By the kerb on shopping streets | Editor: street | |

## Batch 3 (26 December, late evening)

| What | Problem | Correction | Seen | Still to do |
|---|---|---|---|---|
| JD Streets, Firm Direct, Shorts Direct | A tailor's window | A sports shop's: trainers on a lit wall, tracksuits, a sale sign (`ShopSports`) | Editor: drawing and street | |
| Corner shop ns006 | Old plain front, name as a flat strip | New front the full width, the cut-off corner made up | Editor: drawing | See it in its street |
| Grocery ny9fcu0w | A blank purple board | New front over the shop half; the blank rendered wall kept | Editor: drawing | See it in its street |
| Every shopfront | 330 to 540 MB of extra meshes, and the hitches when walking doubled | Points squeezed to half the size; solid lettering only within 60 to 85 m, its face alone beyond; drawn off the main thread | Measured: see PROGRESS | |

## Measured and right as they are: streets and insides (26 December, 22:50)
- **Roads** (kerb to kerb, each pavement): main 7.3 m and 2.6; avenues 6.7 and 2.2; residential 5.5 and 1.9; closes 4.8 and 1.8; back lanes 3.2. These are the usual British sizes.
- **Boundaries:** low garden walls 0.75 m, pickets 0.9, hedges 1.15, garden fences 1.6-1.8, yard walls 1.6-2.1, palisade 1.9-2.4. **Gates:** 0.8-1.1 m on foot, 2.4-3.0 m for a drive.
- **Plots:** terraces 6.2 m wide and 17.5 deep in the middle of the range, set back 2.8 m.
- **Insides:** house ceilings 2.5 m, floor to floor 2.72, thirteen risers of 21 cm; shops 2.9-3.5 m; windows 0.9 to 2.15 m up; shop glass 0.45 to 2.5 m. They agree with the corrected fronts.
  The stairs climb at 45 degrees, a little steeper than a new house's 42: left alone, as changing them would change how you walk them.

## Still to do
- **Streets one by one**: lamp posts against buildings, and a close look along each.
