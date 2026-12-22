# D4 · Architectural adjacency specification

Plots carry `era`, `use`, `frontage`, `row`, `profile`; Department 3 picks a model compatible with them. These rules are
checked by the validator (section 14 "building types are not randomly distributed").

## Within a row (one block face)
- A **row** is a run of plots on one block face built together: one `era`, one style family, one setback, joined party
  walls for terraces. Department 3 must use ONE model family per row (tone may vary per house).
- Terrace rows: 4–30 houses, broken only at a ginnel or a street; no detached or semi inside a terrace row
  (directive 16). End-of-terrace may be a corner shop or pub (centre/terrace profiles, ≤ 1 per block corner).
- Semi rows: pairs; each pair one model mirrored; side passages 2.5–3.5 m between pairs.
- Detached rows: one family per row, side gaps ≥ 2 m (NMDC2 B.1.ii side offset ≥ 1 m from each boundary).

## Between rows / streets
| next to → | Vic terrace | Edw/garden terrace | Interwar semi | Post-war | Late suburb | Modern infill | Shops | Industry |
|---|---|---|---|---|---|---|---|---|
| Vic terrace | ✓ | ✓ | across a street or green only | across a road | ✗ | as a deliberate gap-site (≤ 1 row in 6) | ✓ (ends, high street) | across back lane / road |
| Edw/garden terrace | ✓ | ✓ | ✓ transition | across a road | ✗ | gap-site | ✓ | ✗ |
| Interwar semi | street/green | ✓ | ✓ | ✓ | ✓ | rare | local parade | ✗ |
| Post-war | road | road | ✓ | ✓ | ✓ | ✓ redevelopment | precinct | road |
| Late suburb | ✗ | ✗ | ✓ | ✓ | ✓ | ✓ | local centre | buffer |

"Across" = the two must be separated by a street, back lane, green or tree belt, never sharing a block face.

## Transitions (gradual, not random)
Centre → Type 2 terraces → Type 1 terraces → interwar → post-war/late suburb, outwards from the centre and the river,
as [NTDC-A 3.1.2, 3.12–3.13] describe. Neighbourhood edges follow streets, back lanes, rail, green corridors.
Exceptions are deliberate and recorded on the plot (`profile = "<id>:infill"`): one modern infill row per terrace
neighbourhood at most, on a corner or gap site.

## Commercial and civic
Shops only on Main/Shopping roads and at corners of terrace blocks; pubs on corners; civic (town hall, church, school,
library) on prominent plots facing a main road, green or square; flats/towers only in post-war, centre or
redevelopment plots; retail park and sheds only in retail_park/industry.
