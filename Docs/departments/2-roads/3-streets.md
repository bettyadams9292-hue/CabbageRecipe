# D3 · Street design specification

## Hierarchy [NMDC2 M.1.iii; MfS 2, 7; directive 5.1]
| class (RoadClass) | role | c'way | footway | radius | speed | frontage access | markings |
|---|---|---|---|---|---|---|---|
| Main (primary distributor) | links districts, bus route | 7.3 (dual: 2 × 7.3 + 3 central reserve) | 2.0, 3.0+ at shops | 8–10 | 30 mph | limited | centre line, give-way at side roads, zebra/signals at centres, double yellows near junctions |
| Avenue (secondary distributor) | links neighbourhoods to main roads | 6.7 | 2.0 (+ verge 1.5 where interwar) | 6 | 30 | yes | centre line |
| Residential (local access) | serves frontages | 5.0–5.8 by profile | 1.8–2.0 | 4–6 | 20 | yes | none; give-way at the parent road |
| Close (cul-de-sac, tertiary) | small groups, intentional end | 4.8 | 1.8 | 4 | 20 | yes | turning head |
| BackLane | rear access, bins, garages | 3.0–3.7, no kerbs | – | 3 | walking | rear | none |
| Shopping (high street) | place first | 6.0–7.3 | 3.0+ | 6 | 20 | yes | loading bays |
| Footpath | links, greens | 2.0–3.0 | – | – | – | – | – |

## Rules taken from the sources
- Footway: residential minimum unobstructed width 2 m [MfS 6.3.22]; shopping streets wider ("additional width …
  adjacent to … schools and shops") → 3 m.
- Carriageway: 4.8 m min for a two-way street, typical minor street cross-section 2 m / 4.8–5.5 m / 2 m with 0.3 m
  margins [MfS Fig 7.2; Newhall case: c'way 4.8–8.8, footway ≥ 1.5, front gardens 1.5–3, frontage-to-frontage ≥ 10.5].
- Corner radii small at side roads to keep the pedestrian desire line [MfS 6.3.12]; 4 m in a residential example
  [MfS p35 table]; main roads 8–10 (Architecture standards). Dropped kerbs + tactile at every side-road junction, not on
  the curve [MfS 6.3.12].
- Junction spacing 60 m same side / 30 m opposite side on residential streets [MfS p35 table]; validator minimum 15 m
  between nodes, warns under 30.
- Speed: residential design speed 20 mph; links straighter than ~70 m need a calming feature (bend, junction, build-out,
  table) [MfS 7.4.2–7.4.3] → straight residential links are broken every ≤ 70 m.
- Culs-de-sac only at the tertiary level [NMDC2 M.1.i]; must have a turning head kept clear [MfS 7.10.2] and a footpath
  onward where possible [MfS 6.3.11 keep pedestrian connectivity through breaks]. A "broken grid with the occasional
  cul-de-sac" is the recommended pattern [MfS 4.5.4].
- Perimeter blocks: public fronts, private backs [MfS 4.5.2; NMDC2 B.2.i]; indicative depths: perimeter 40–50 m, terrace
  block 25–30, mews block 60–70 [NMDC2 Fig 34].
- Building line coverage from 100 % (dense urban) to 45 % (low-density residential) [NMDC2 Fig 41].
- Front parking needs a 6 m setback [NMDC2 M.3.i] → a Driveway frontage only where setback ≥ 6; otherwise parking is
  on-street (terraces, [AfW] "on street parking continues to be accommodated").
- Parallel bays 2.0 m [MfS p35, Fig 8.20]; 2.0–2.2 by directive 6.1.
- Footway surfacing: natural grey pre-cast concrete flags 600 × 450 [MfS p35 example]; kerb upstand 12 cm (directive
  0.10–0.125; project standard).
- Lighting: columns 25–35 m apart residential (directive 6.1), 5–6 m high, 8 m main roads; at the back of the footway,
  staggered.

## Cross-sections (left to right, by profile)
terrace_tight: house | 1.8 footway | 0.12 kerb | 5.0 c'way (cars parked one side, informal) | kerb | 1.8 | house.
terrace_garden: house | 3 garden + low wall/railings | 2.0 | 5.8 (parked both sides) | 2.0 | wall | 3 | house.
interwar: house | 6 garden + hedge | 1.8 | 1.5 grass verge + trees | 5.5 | verge | 1.8 | hedge | house.
postwar: house | 5 open lawn | 1.8 | 5.5 | 1.8 | lawn | house; garage courts behind.
suburb_late: house | 6 drive | 1.8 | 5.5 (close 4.8) | 1.8 | drive | house.
centre: shopfront | 3.0+ | 7.3 | 3.0+ | shopfront; loading bays, double yellows.

## Junctions
Every road end is a node. Kinds: Tee (side road gives way: double broken line + triangle), Cross (avoided in housing,
allowed in grids), Bend, MiniRoundabout (avenue/avenue), Roundabout (main/main), TurningHead (closes: hammerhead 17 ×
5 or bulb r 7), End only for "gate"/"level edge"/"close" with a reason. Kerb lines meet in arcs of the class radius;
pavements wrap the corner at constant width; dropped kerbs at the tangent points.
