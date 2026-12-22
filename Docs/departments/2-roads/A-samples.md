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
20 squares (W2 and N2 re-measured on their terrace part only: 260 m and 240 m squares). `ends` = every street end
(closes included, even where a service road or path carries on); `blind` = ends where nothing carries on.

| id | type (observed) | junctions /km² | T share | cross share | staggered | ends /km² | blind /km² | junction spacing p25/med/p75 m | straight run med/p90 m | grid share | bearing entropy | street m/ha | back lane m/ha | service m/ha | footpath m/ha | block L × D m |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| W1 | older centre (Wallsend) | 152 | 0.66 | 0.34 | 4 | 28 | 20 | 44/56/72 | 42/281 | 0.57 | 2.55 | 233 | 106 | 83 | 51 | 151 × 60 |
| W2 | terraces (terrace part only) (Wallsend) | 133 | 0.89 | 0.11 | 3 | 59 | 59 | 29/52/81 | 92/288 | 0.73 | 2.44 | 200 | 121 | 39 | 111 | 102 × 59 |
| W3 | terraces (Wallsend) | 136 | 0.76 | 0.24 | 3 | 12 | 8 | 52/58/89 | 79/252 | 0.66 | 2.58 | 209 | 89 | 53 | 14 | 143 × 59 |
| W4 | interwar crescents (Howdon N) | 136 | 1 | 0 | 4 | 60 | 60 | 44/66/90 | 39/122 | 0.4 | 3.77 | 201 | 0 | 9 | 42 | 196 × 134 |
| W5 | estate greens (Howdon NW) | 84 | 0.86 | 0.14 | 0 | 56 | 56 | 53/72/117 | 37/142 | 0.7 | 2.84 | 164 | 0 | 16 | 64 | 167 × 79 |
| W6 | riverside works (Willington Quay) | 12 | 1 | 0 | 0 | 0 | 0 | 16/21/25 | 23/106 | 0.6 | 3.01 | 73 | 0 | 90 | 15 | 50 × 50 |
| W7 | trading estate (Howdon E) | 88 | 0.86 | 0.14 | 3 | 48 | 36 | 53/81/131 | 64/234 | 0.86 | 2.21 | 151 | 0 | 19 | 91 | 113 × 108 |
| W8 | tight terraces (Wallsend S) | 92 | 0.7 | 0.3 | 0 | 12 | 4 | 49/55/85 | 101/358 | 0.63 | 2.37 | 164 | 63 | 98 | 31 | 151 × 55 |
| B1 | interwar (Forest Hall) | 92 | 0.91 | 0.09 | 3 | 72 | 56 | 51/62/83 | 40/112 | 0.6 | 2.76 | 172 | 0 | 17 | 90 | 162 × 82 |
| B2 | post-war (Longbenton) | 152 | 0.87 | 0.13 | 0 | 68 | 8 | 31/53/69 | 25/102 | 0.64 | 3.09 | 161 | 0 | 48 | 125 | 37 × 26 |
| B3 | modern (Benton E) | 148 | 1 | 0 | 3 | 140 | 132 | 43/54/70 | 26/84 | 0.51 | 3.64 | 185 | 0 | 19 | 94 | – |
| B4 | modern (Benton SE) | 104 | 1 | 0 | 9 | 92 | 92 | 27/45/62 | 31/85 | 0.77 | 2.49 | 149 | 0 | 5 | 148 | 49 × 20 |
| N1 | older centre (North Shields) | 132 | 0.79 | 0.21 | 0 | 44 | 40 | 45/58/92 | 57/180 | 0.76 | 2.66 | 192 | 16 | 80 | 74 | 110 × 59 |
| N2 | terraces (terrace part only) (North Shields) | 0 | 0 | 0 | 0 | 17 | 17 | 57/238/247 | 20/238 | 0.9 | 1.38 | 177 | 161 | 0 | 4 | 247 × 60 |
| P2 | post-war (by layout) (Howdon S) | 152 | 1 | 0 | 2 | 104 | 84 | 40/56/82 | 23/95 | 0.41 | 3.68 | 183 | 0 | 34 | 46 | 136 × 65 |
| P3 | post-war (by layout) (Benton E) | 132 | 1 | 0 | 1 | 100 | 100 | 19/58/75 | 23/121 | 0.47 | 3.73 | 170 | 0 | 13 | 201 | 25 × 25 |
| I2 | industrial (Benton rail) | 40 | 1 | 0 | 0 | 12 | 0 | 16/30/39 | 24/162 | 0.37 | 3.22 | 67 | 0 | 104 | 88 | 37 × 19 |
| I3 | industrial (Howdon E) | 68 | 1 | 0 | 2 | 32 | 32 | 22/35/63 | 15/103 | 0.45 | 3.53 | 109 | 0 | 42 | 77 | 55 × 46 |
| R2 | riverside (North Shields) | 28 | 1 | 0 | 0 | 8 | 8 | 46/69/145 | 42/150 | 0.44 | 3.57 | 77 | 0 | 30 | 54 | 57 × 53 |
| R3 | riverside (Wallsend W) | 4 | 1 | 0 | 0 | 0 | 0 | 0/0/0 | 27/237 | 0.32 | 2.82 | 18 | 0 | 60 | 0 | – |

## What the measurements say (ranges, by type, from the part of each square that is that type)
Numbers are spreads to vary within, not targets: a plan that hits every median and still looks generated has failed.
1. **T-junctions dominate:** 66–89 % in centres and terraces, 86–100 % in every 20th-century type. Crossroads: centres
   21–34 %, terraces 11–30 %, interwar/post-war/modern 0–14 % (mostly 0). Staggered pairs where grids meet or a
   distributor takes side roads both sides (W2 3, B4 9).
2. **Junction spacing ~50–70 m in all housing** (medians 45–72); trading/industrial 30–80 with few junctions per km²
   (40–88); riverside works hardly any public junctions (4–28 /km²).
3. **Street ends (closes):** terraces vary: 12 /km² (W3, W8) where the grid is whole, 59 where terrace streets are cut
   by the railway, a works or later redevelopment (W2 terrace part); centres 28–44 (service courts, pedestrianised
   pieces). Interwar 60–72, post-war 56–104 (B2 has 68 closes though only 8 are blind: service drives and paths carry
   on from them — the comb), modern 92–140. The rule counts closes as closes.
4. **Straightness separates the eras:** terraces run straight 80–100 m (p90 250–360 m); centres 42–57 (p90 180–280);
   interwar/post-war/modern 23–40 (p90 85–140).
5. **Back lanes by type:** terraces 63–161 m/ha; centres 16–106 (lanes behind the shop rows on one side only in N1);
   none in interwar, post-war, modern, industrial or riverside.
6. **Direction order:** terrace grid share 0.63–0.90 (one direction per parcel), centres 0.57–0.76, interwar/post-war
   0.40–0.70 with entropy up to 3.8 (curving), industrial 0.37–0.86.
7. **Blocks:** terraces ~100–150 × 55–60 m (N2: 250 × 60 where no cross street), centres 110–150 × 60, interwar
   160–200 × 80–135, trading ~110 × 110; post-war/modern blocks are enclosed by paths and service drives as much as
   streets (figures unreliable).
8. **Street density:** housing 150–230 m/ha; industrial 67–150 (plus 40–104 of service roads); riverside 18–77.

## What the drawing shows (to reach the rules)
- Old through-roads run right across the squares and everything hangs off them (W1, W3, W8, N1, B1).
- Terrace parcels change angle at those roads (W1, W2, W3).
- The railway cuts streets off on both sides (W8, P2, N1).
- Interwar curves are pieces of bends joined to straight roads, never full rings round a green (W4, B1).
- Streets stop at green space with footpaths carrying on (W5, B2, P3).
- Riverside works have almost no public streets: private service roads behind gates (W6, R2, R3).
- Small samples (W2/N2 parts) undercount junctions near their edges; the full squares are kept for comparison.
