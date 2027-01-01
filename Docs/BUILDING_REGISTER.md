# Building register

One record for the rebuild (`Docs/prompts/building-refinement.md`). Old models are untouched: delete `Resources/Rebuilt/<id>.bytes` and the old one comes back.

**How each is done:** find real North East photographs of the front *and* the back first; measure the old model; write it in `Tools/Buildings/rebuild.py` with the parts in `kit.py`; picture it with `look.py`; put it in Unity; photograph the real street by day and night (Hard Graft > Audit > Photograph the list in the editor).
**Rules from Leeko (31 Dec):** nothing built blind; doors and windows where a real house has them, back and sides too; aged brick, never new; no two houses with the same grime; textured doors, frames and fittings; proper plumbing outside; rooms behind the glass, curtains drawn and lights on at night.

## Done
Every model the town plan uses, 31 Dec 07:30 (Unity editor pictures by day and night; **not played, no fps or memory measured since**).
References: Geograph and Wikimedia Commons: back lanes at Burdon Terrace, Jesmond and Blucher; Tyneside flats at Benwell, Heaton and Wallsend; pit rows at Ashington and Pelton Fell; council semis; 105 Howard Street, North Shields. Widths: a house in a row is exactly as wide as its plot (`house()`).

| id | What | In town |
|---|---|---|
| ns063 | A pit cottage: one storey and an attic, as in the rows at Ashington and Pelton Fell. | 314 |
| ns048 | A plain-fronted terrace with one canted bay. | 301 |
| dfcrutfw | Bay terrace, red-brown brick, painted dressings | 292 |
| ns003 | A pair of council semis of the twenties: brick, casements, a flat hood over each door. | 248 |
| ns246 | Tyneside flats: a pair of doors, one flat over another, one window over both doors. | 237 |
| 1wziw98c | Bay terrace, stock brick | 210 |
| tyeutkk8 | Raised terraces with a garden and a stone bay under a slate cap. | 205 |
| ns008 | A seventies terrace: brown brick below, painted boards above, big panes and a porch right across. | 203 |
| ns001 | The thirties semi: two-storey bays, render above and brick below, a hipped roof, a round-headed porch. | 188 |
| ns002 | A thirties pair with half-timbered gables over square bays. | 182 |
| o7qvar85 | A tall plain terrace with a band between the floors. | 180 |
| ns004 | Tyneside flats with a bay for the one downstairs and a scullery wing. | 163 |
| qfn6cfjv | A narrow terrace with a gabled attic window and a bay. | 162 |
| ns055 | A variant of tyeutkk8 | 159 |
| ns068 | Council semis of the fifties: buff brick, wide casements, concrete tiles. | 157 |
| ns042 | A variant of qfn6cfjv | 153 |
| ye9tf391 | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 147 |
| xxjwcyov | Three-storey corner offices | 141 |
| wp616slp | A small double-fronted villa. | 137 |
| ns062 | Flat-fronted, straight on to the pavement. | 125 |
| k6ilm3yo | A variant of ns048 | 125 |
| ns038 | Pebbledashed post-war terraces. | 121 |
| ns039 | A variant of ns038 | 120 |
| ns070 | Cottage flats: four homes that look like a pair of houses. | 117 |
| ns051 | Bay terrace, stone dressings | 117 |
| ns043 | A variant of qfn6cfjv | 116 |
| ns045 | A variant of o7qvar85 | 115 |
| ns007 | A fifties council terrace. | 108 |
| ns011 | An interwar bungalow. | 107 |
| ns031 | A thirties council pair: brick below, pebbledash above, one tiled hood over both doors. | 102 |
| ji1y3hr1 | A small hipped house on its own. | 101 |
| q5992fok | A variant of ns031 | 92 |
| 103qu7uv | A terrace with a bay and a single storey across the back. | 92 |
| ns030 | A variant of ns031 | 90 |
| ns245 | A stone terrace with a canted bay. | 85 |
| ns027 | New houses in an old manner, as the builders do them now. | 75 |
| ns049 | A variant of ns048 | 74 |
| ns046 | A variant of o7qvar85 | 72 |
| uy0rfqr3 | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 69 |
| lj3vm7lz | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 69 |
| 1g4et8iu | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 67 |
| ns010 | New houses in an old manner, as the builders do them now. | 64 |
| u3y87se0 | A variant of ns031 | 62 |
| 21xr9lyi | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 61 |
| 4byg2qcs | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 59 |
| vfkgffjv | Shops: homes and stores over a shopfront. What's below `shop` at the front is the shopfront's own (ShopFit): (how high, half how wide). | 55 |
| 1qjlcx68 | Stucco, with a parapet; brick at the back, where nobody was meant to look. | 55 |
| ns040 | A variant of ns038 | 44 |
| ns251 | Empty, and boarded up: steel over every opening. | 40 |
| ns247 | Tyneside flats, the one downstairs with the bay. | 38 |
| ypf7j95o | Empty, and boarded up: steel over every opening. | 36 |
| ja6te2kh | A variant of ns038 | 32 |
| ns005 | A bay-fronted terrace with a scullery wing. | 31 |
| 4yptulcz | Deck-access flats of the sixties: a walkway along the front, a stair at the end. | 31 |
| ns047 | A variant of o7qvar85 | 24 |
| ns044 | A variant of qfn6cfjv | 24 |
| ns249 | A double-fronted end house with a bay each side of the door. | 16 |
| ns012 | A big Edwardian semi-villa. | 14 |
| ns009 | A detached house of the nineties: a garage under a rendered gable. | 14 |
| rx8tv15v | A tall Georgian front with stone to it, gables carried up as parapets. | 12 |
| ns056 | A variant of tyeutkk8 | 11 |
| rl5wrk3s | An office block of the eighties: brick with darker bands, aluminium windows, a glass way in. | 10 |
| 38edw8ne | A tall Georgian front with stone to it, gables carried up as parapets. | 10 |
| kkm2fgkl | A tall Georgian front with stone to it, gables carried up as parapets. | 7 |
| 22j4dcdp | The pub on the corner. | 7 |
| ns250 | A big Edwardian semi-villa. | 5 |
| ns050 | A variant of ns048 | 1 |
| ns006 | Stucco, with a parapet; brick at the back, where nobody was meant to look. | 1 |
| ns052 | Bay terrace, sooty brick, dormer | 0 |

**Works units** (`shed` 87, `unit` 75) are drawn by `TownBuildings.Works`, not models: looked at 31 Dec, brick and sheet match, left as they are.

## New types, in town
Made by `Tools/Buildings/blocks.py`, placed by `Town/Estates.cs` from `Resources/World/estates.txt` (`Tools/Town/estates.py` finds the room: open grass only, nothing knocked down).
| id | What | In town | From |
|---|---|---|---|
| tower.clad | 17 storeys, white render, coloured panels | 2 (Kielder Green) | Shieldfield, Newcastle (Paul Harrop, Geograph 8409587) |
| tower.brick | 15 storeys, brown brick, white balconies | 1 (Tennyson Close) | Riverside towers, Newcastle |
| tower.frame | 11 storeys, concrete frame, blue balconies | 2 (Coast Road, Rivet Close) | Tower blocks of Tyne and Wear, Wikimedia Commons |
| flats.walkup | 4 storeys, two stairs, balconies | 6 | Walk-up flats of the sixties |
| krai674m, w9yzd0s3, cspmewtp, g2e4tqqu, ykis2hnx | Towers and a tenement, 4 to 16 storeys | fight streets | As above |
| zfz07mol, ghdoa2as | Parade of six shops, flats over, deck at the back | fight streets | Sixties estate parades |
| dkktgfjd, eiq97w2s | Lock-up garages | fight streets | |

### Second batch, 31 Dec 10:15: the rest of the list
Made by `Tools/Buildings/public.py` (`home.prefab` by `variants.py`). Stood by themselves in `estates.txt`, or standing in for some of an older kind on the same plot (the `swap` lines). Names on them: `Resources/World/signs.txt`.
| id | What | In town | From |
|---|---|---|---|
| office.slab | Five-storey office of the sixties, concrete fins | 39 of the old corner offices | High Street offices, Tyneside |
| office.concrete, office.glass | Six floors on concrete legs; five of glass, "The Pinnacle" | 2 (Corporation Street) | As above |
| bank.a, bank.b | Victorian banks in sandstone: Lloyd's THC, Califax | 8 (high streets) | Bank fronts of the 1870s |
| retail.a to e | Retail sheds: Halfrauds, Carpetwrong, B&THC, Sofa So Good, Poundtown | 10 (Bypass Trade Park, Enterprise Way) | |
| trade.a, trade.b | Pairs of trade units, a firm's name on each | 30 | |
| park.decks | Multi-storey car park, "No Chance Parking" | 2 (Shambles Lane, Factory Yard) | Concrete multi-storeys, Wikimedia Commons |
| shop.super | Supermarket with an arcade and a clock: Dunne's Stores | 1 (Kingsbarrow) | |
| shop.petrol | Filling station: Dunne Motors | 1 (Kingsbarrow) | |
| bus.depot | Three spans, six doors, offices | 1 (Saltmere) | |
| fire.station | Sixties station, three red doors, drill tower | 1 (Market Yard) | Fire stations of Tyne and Wear, Wikimedia Commons |
| library.town | Red brick and stone, copper lantern | 1 (Exchange Yard) | Tyneside branch libraries |
| health.centre | 2005 style, curved roof | 1 (Hollins Lane) | |
| club.social | Working men's club of 1909 with its concert room | 1 (Kingsbarrow) | Excelsior Club, 1909, Wikimedia Commons |
| church.parish, church.chapel | Tower, nave and aisles; a Methodist chapel | 1 each (Kirk Lane, Kielder Green) | Methodist chapels of Tyne and Wear, Wikimedia Commons |
| school.board, school.new | Board school; seventies comprehensive | 1 each (Festival Road, Crown Heights) | |
| flats.river.a, .b | New riverside flats, glass balconies | 2 (Riverside and Quayside car parks) | |
| flats.store.a, .b | Warehouses turned into flats | 3 (Chandler's, Old Market, Canal Docks) | |
| flats.deck | Five floors of deck access | 2 (Alleys Yard, Kingsbarrow) | |
| home.prefab, .b | Post-war prefabs | 12 (Moor Lane) | |

**The same house done up differently** (`variants.py`, dealt out by `Estates.DoneUp`): 23 of the commonest models have 3 more versions each (rendered or pebbledashed, reroofed, other brick, rooflights, solar panels); about 45 in 100 of those houses have one. Every opening stays where it was. The 80s and 90s estate houses are versions of `ns009` and `ns010`.

**Where "From" is blank** there was no usable photograph to hand: they're from what such buildings are generally like, and worth checking against real ones first if any look wrong.

## Rejected
- Offices, first back (31 Dec): one door and no windows, which no real building has. Redone from references.

## Works units (1 January 2027)
Made by `Tools/Buildings/works.py`, put on the plan by the `swap` lines in `Resources/World/estates.txt`. They replace the 122 units that were drawn by code. Every one has shutters and doors that open and a room behind them; the firm's name is the plot's own.

| Model | Size | What it is | Taken from |
|---|---|---|---|
| `unit.a1` to `a3` | 13 x 9.5 m | Starter unit of the eighties: brick to 1.9 m, profiled sheet over, one 3.1 m shutter, rooflights | Agents' particulars for starter units on Team Valley: brick and block to about 1.8 m, 4 m eaves, 3 x 3 m shutter |
| `unit.b1` to `b3` | 13 x 9.5 m | Nursery factory of the thirties: brick, flat roof, glass lantern, long steel windows, streamlined doorway | Sitelines record of the Team Valley nursery factories (HER 7631) |
| `unit.c1` to `c3` | 13 x 9.5 m | Backstreet workshop: two brick gables, round vents, cement sheet roofs | General knowledge of the type; no single building |
| `shed.a1` to `a3` | 22 x 16 m | Steel portal factory, gable to the road, two 4.8 m shutters, two floors of office in the corner | Agents' particulars, Team Valley: 6 m eaves, 3.5 x 4.8 m shutters, brick to 2 m |
| `shed.b1` to `b3` | 22 x 16 m | Engineering works with a saw-toothed north-light roof | General knowledge of the type |
| `shed.c1` to `c3` | 22 x 16 m | Sixties factory: two-storey office front with banded windows and a hall behind | Particulars of a 1960s Team Valley factory with brick infill and cement cladding |
| `shed.d1` to `d3` | 22 x 16 m | This century's: flat panels, level parapet, glazed corner | Agents' particulars for recent trade units |

### New homes, 1 Jan 2027
Made by `Tools/Buildings/newhomes.py` through `houses.house`, with doors and rooms like the rest. Not stood in town yet (stage 4).
| id | What | Seen for it |
|---|---|---|
| new.a, new.b, new.c | Three-bed detached; three-storey pair; four-bed with the garage let in. Three more of each | Great Park, Killingworth |
| fine.a, fine.b, fine.c | Portico and double garage; thirties roughcast with tall chimneys; render, cedar and glass | Darras Hall, Gosforth, Tynemouth |
| vill.a, vill.b, vill.c | Stone cottage; farmhouse; barn conversion | villages and steadings of south Northumberland |

### The nine shops and what was added to the big ones, 1 Jan 2027
`Tools/Buildings/stores.py`. pets.a/b/c, motors.a/b/c, grow.a/b/c; more detail on retail.*, trade.*, shop.super, shop.petrol, bus.depot, health.centre, office.slab.
