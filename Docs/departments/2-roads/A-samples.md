# A · Real street networks measured (North Tyneside)

Street data © OpenStreetMap contributors, ODbL (openstreetmap.org/copyright). Fetched with the Overpass API
(overpass-api.de, three area queries: Wallsend–Howdon–Willington Quay, North Shields, Forest Hall–Longbenton–Benton),
cached in the session scratchpad; tools in `Drafts/roads-archive/tools/` (measure.mjs, samples.json). All sources were
reachable. Used for statistics and understanding only: nothing is copied street for street and no names are used.

Drawing: `A-samples.png` — 14 samples, each 500 × 500 m, all at one scale (bar = 100 m). Black: streets; red: back
lanes (service=alley); grey: other service roads; brown: footpaths; green dots: dead ends.

## Method (per 500 m square)
Streets = OSM residential/unclassified/living_street/tertiary/secondary/primary/trunk. Junction = street node of degree
≥ 3 (T = 3, cross = 4); staggered = two Ts ≤ 40 m apart on one street with side roads on opposite sides; dead end =
degree-1 street node with no service road or path carrying on, ≥ 25 m inside the square. Junction spacing = street
length between consecutive junctions. Run = length a street keeps within 20° of its heading. Grid share = share of
street+lane length within ±10° of the dominant bearing or its perpendicular; entropy of bearings (18 bins; 0 = one
direction, 4.17 = uniform). Blocks = faces enclosed by streets (not lanes) wholly inside the square: median oriented
length × depth. Limitations: OSM splits and tagging vary; block figures are unreliable where service roads/paths do
the enclosing (B2–B4, W6) and are blank where no face closed inside 500 m.

## Results
| id | type (observed) | junctions /km² | T share | cross share | staggered | dead ends /km² | junction spacing p25/med/p75 m | straight run med / p90 m | grid share | bearing entropy | street m/ha | back lane m/ha | service m/ha | footpath m/ha | block L × D m (med) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| W1 | older centre (Wallsend) | 152 | 0.66 | 0.34 | 4 | 20 | 44/56/72 | 42/281 | 0.57 | 2.55 | 233 | 106 | 83 | 51 | 151 × 60 |
| N1 | older centre (N. Shields) | 132 | 0.79 | 0.21 | 0 | 40 | 45/58/92 | 57/180 | 0.76 | 2.66 | 192 | 16 | 80 | 74 | 110 × 59 |
| W2 | terraces + lanes, two grids meeting | 160 | 0.88 | 0.13 | 7 | 52 | 40/55/85 | 85/240 | 0.65 | 2.86 | 199 | 94 | 42 | 109 | 107 × 55 |
| W3 | terraces + lanes (garden type) | 136 | 0.76 | 0.24 | 3 | 8 | 52/58/89 | 79/252 | 0.66 | 2.58 | 209 | 89 | 53 | 14 | 143 × 59 |
| W8 | tight terraces by the railway | 92 | 0.70 | 0.30 | 0 | 4 | 49/55/85 | 101/358 | 0.63 | 2.37 | 164 | 63 | 98 | 31 | 151 × 55 |
| N2 | terraces + lanes (N. Shields) | 92 | 0.83 | 0.17 | 2 | 40 | 57/72/154 | 44/243 | 0.77 | 2.53 | 160 | 50 | 39 | 1 | 247 × 71 |
| B1 | interwar (Forest Hall area) | 92 | 0.91 | 0.09 | 3 | 56 | 51/62/83 | 40/112 | 0.60 | 2.76 | 172 | 0 | 17 | 90 | 162 × 82 |
| W4 | interwar crescents (Howdon N) | 136 | 1.00 | 0.00 | 4 | 60 | 44/66/90 | 39/122 | 0.40 | 3.77 | 201 | 0 | 9 | 42 | 196 × 134 |
| W5 | estate round open greens | 84 | 0.86 | 0.14 | 0 | 56 | 53/72/117 | 37/142 | 0.70 | 2.84 | 164 | 0 | 16 | 64 | 167 × 79 |
| B2 | post-war: comb of closes off a distributor | 152 | 0.87 | 0.13 | 0 | 8 | 31/53/69 | 25/102 | 0.64 | 3.09 | 161 | 0 | 48 | 125 | (paths enclose) |
| B3 | modern: loop + many short closes | 148 | 1.00 | 0.00 | 3 | 132 | 43/54/70 | 26/84 | 0.51 | 3.64 | 185 | 0 | 19 | 94 | – |
| B4 | modern: closes with hammerheads | 104 | 1.00 | 0.00 | 9 | 92 | 27/45/62 | 31/85 | 0.77 | 2.49 | 149 | 0 | 5 | 148 | – |
| W7 | trading estate | 88 | 0.86 | 0.14 | 3 | 36 | 53/81/131 | 64/234 | 0.86 | 2.21 | 151 | 0 | 19 | 91 | 113 × 108 |
| W6 | riverside works | 12 | 1.00 | 0.00 | 0 | 0 | 16/21/25 | 23/106 | 0.60 | 3.01 | 73 | 0 | 90 | 15 | – |

## What the measurements say (→ B rules)
1. **T-junctions dominate everywhere** (66–100 %). Crossroads are a centre/terrace thing (13–34 %), almost absent in
   interwar, post-war and modern estates (0–14 %). Staggered pairs appear wherever two grids meet (W2: 7).
2. **Junctions every ~55–65 m** in every residential type (median 53–72 m); centre and terraces are the same spacing as
   estates — what differs is the *pattern*, not the density. Trading estates ~80 m, riverside works sparse.
3. **Straightness separates the eras.** Terraces run straight for 80–100 m (p90 240–360 m: long straight streets);
   interwar/post-war/modern streets bend within ~25–40 m (p90 85–140 m).
4. **Direction order:** terraces and centres are grids (grid share 0.57–0.77) but each parcel has its own angle — W2
   shows two grids at ~35° meeting with staggered Ts; interwar crescents are the most varied (entropy 3.77).
5. **Back lanes only in pre-1914 areas:** 50–106 m/ha in terraces and the centre, zero elsewhere. They run mid-block
   parallel to the streets, open at both ends onto cross streets.
6. **Dead ends are a later-20th-century signature:** 4–8 /km² in terraced grids, ~55–60 interwar/post-war (short
   closes), 90–130 modern (loops with many short closes). Footpaths rise the same way (modern 94–148 m/ha).
7. **Blocks:** terraces ~110–150 × 55–60 m (two rows back to back with a lane); centre 110–150 × 60; interwar
   160–200 × 80–135 (deep gardens, bigger blocks); trading ~110 × 110.
8. **Street density** 160–230 m/ha in all housing; trading ~150; riverside works ~70 (service roads do the work).
