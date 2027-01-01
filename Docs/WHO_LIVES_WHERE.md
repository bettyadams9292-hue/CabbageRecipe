# Who lives where

What every street has to agree on: its houses, its gardens, its rooms, and what there is to find in them (Leeko, 31 December: the wealth and upkeep numbers decide belongings, valuables, garden and furniture, so a whole property tells one story). Colours, plates and kerbs are in `DISTRICT_VISUAL_IDENTITIES.md`; the houses in `BUILDING_REGISTER.md`.

**Money** runs 0 (nobody) to 5, **upkeep** 0 to 5. They are the middle of the district, not the rule. `Properties.cs` takes half from here and half from the kind of house, leans each street a little one way, then gives every household its own step: one in seven is well out on money, one in five on upkeep. So there is a proud house in every rough street and a neglected one in every good one. The numbers the game reads are `Resources/World/districts.txt`: change both together.

| District | Homes | Who | Money | Upkeep | Outside | Worth taking |
|---|---|---|---|---|---|---|
| Kirkgate | 1900s terraces and Victorian pairs | Shipyard and shop families, students at the town end | 3 | 3 | Yards, pots, washing lines; a few gardens out front | Mixed: telly, games console, a bit of gold |
| The Subway | Flats over shops | Renters, bar staff | 2 | 2 | None | Phones, trainers, cash in a tin |
| The Pit | Pit rows | Retired miners and their grown bairns | 2 | 4 | Allotment-minded: leeks, pigeons, a greenhouse | Medals, good tools, savings in the house |
| Hollins | Postwar semis and flats | Big families, council tenants | 2 | 2 | Trampoline, a broken fence, a car being mended | Consoles, bikes, tools |
| Deep Line | Postwar blocks by the line | Shift workers, people passing through | 1 | 2 | Concrete, a settee out the back | Little: a telly, tobacco |
| Dunc’s Territory | Postwar and eighties | Mixed; some doing better than they let on | 2 | 2 | Patchy, one or two immaculate | Cash, watches, things in the loft |
| Home Estate | Thirties semis, council semis | Families who never moved; where the game starts | 3 | 4 | Lawns, hedges, sheds, a pond or two | Ordinary: jewellery box, laptop, power tools |
| Saltmere Road | Edwardian terraces | Teachers, nurses, a doctor | 4 | 4 | Tiled paths, bay trees, climbers | Antiques, cameras, bikes |
| Ironbridge Fields | New houses | Young couples with a mortgage and a car on finance | 4 | 5 | Decking, artificial grass, new fences | New tellies, headphones, car keys by the door |
| Crown Heights | Thirties semis, and detached at the top end | Managers, small business owners, retired heads | 5 | 5 | Landscaped, patio sets, mature trees | Jewellery, golf clubs, wine, good watches |
| High Street | Flats over shops | Landlords’ tenants | 2 | 3 | None | Till money downstairs, little up |
| Back Alleys | Workshops, a few flats | Nobody you’d ask | 1 | 1 | None | Hidden, and not theirs |
| Old Market | Flats over shops | Market traders | 3 | 3 | Window boxes | Cash on market days |
| City Centre | Flats and offices | Young professionals | 4 | 4 | Balconies | Laptops, bikes, coffee machines |
| Neon Mile | Flats over bars | Night workers | 3 | 2 | None | Cash, sound gear |
| Leisure Park | Terraces at its edge | Families | 3 | 3 | Yards | Ordinary |
| Trading Estate | Works | Nobody lives there | 0 | 3 | Yards | Tools, metal, stock |
| Riverside Centre | Warehouse flats | Money that came in with the flats | 5 | 5 | Balconies, planters | Art, watches, electronics |
| Kingsway | Flats, offices | Single people, studios | 2 | 3 | None | Phones, consoles |
| Multi-storey | Offices | Nobody lives there | 0 | 2 | None | Office kit |
| Industrial Quarter | Workshops | Nobody lives there | 0 | 1 | None | Metal, tools |
| Canal Docks | Flats over shops, warehouses | Mixed: old dockers, new money | 3 | 3 | Pots by the water | Mixed |
| Abandoned Factory | None | Nobody, officially | 0 | 0 | Gone wild | Scrap, and what’s been left there |
| Hale House | Villas, and the big detached ones | The best-off in town | 5 | 5 | Walls, gates, gravel, fountains, a gardener | Safes, jewellery, art, car keys, wine |
| Ashby Moor | Pit rows, council houses | Retired miners, farm workers | 2 | 3 | Veg plots, hens | Tools, guns in a cabinet (Derek’s), savings |
| Northgate | Thirties and council | Families, retired | 3 | 4 | Tidy, hedged | Ordinary |
| Kingsbarrow | Villas, workshops | Comfortable and dull | 4 | 4 | Shrubs, garages | Jewellery, golf clubs, tools |
| Enterprise Way estate (new) | New-build detached and town houses | First-time buyers, a few rented out | 4 | 4 | Turf still taking, block drives, thin new hedges | New electricals, parcels in the porch |
| The village (new) | Stone cottages, farmhouse, barns | Three farming families and people who sold up in town | 4 | 4 | Cottage gardens, dry stone walls, log piles | Farm machinery, antiques, dogs that bark |

## Homes still to be stood (stage 4)
| Where | Types | Ground |
|---|---|---|
| Enterprise Way estate | `new.a`, `new.b`, `new.c` | the empty field the road ends in |
| Top of Crown Heights, round Hale House | `fine.a`, `fine.b`, `fine.c` | spare ground and dead ends first |
| Ironbridge Fields | `new.a` to `new.c` among the ones there | gaps only |
| The village | `vill.a`, `vill.b`, `vill.c`, with the chapel, a pub, a green | the country side |
