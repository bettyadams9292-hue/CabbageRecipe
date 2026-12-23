# C — trial streets: Saltmere Road and Crown Heights

Drawings only. Nothing of the town map is landed or built in 3D. Tools: `Drafts/roads-plan/fabric.mjs` (the B rules
as patterns, plus plots and footprints), `trial.mjs` (draws a district beside a real sample and measures both),
`measure.mjs` (the same A measurements, now able to measure a plan inside a district outline).

Each drawing is two 500 × 500 m squares at the same scale (1.6 px/m). On the left is the Brack district: streets,
back lanes (red), plots (pale green outlines) and building footprints (brick). On the right is the real sample: its
streets and buildings, © OpenStreetMap contributors, ODbL. We take statistics from the samples only. No street is copied.
The figures for Brack are measured inside the district outline only, so the empty land around it does not water them down.

## Saltmere Road: garden terraces (`trial_saltmere.png`, beside W3)
How it was laid out (stage 2): the district is cut into fields 150–260 m wide, running back from the old roads,
and each field has its own side lines turned up to 12° (old field lines). Each field gets one straight grid at
its own angle. Long streets are 62–66 m apart with a back lane down the middle of every block. Cross streets
are one block long, set 100–170 m apart and staggered, so most meet the long streets as Ts. Plots are 5.5–7 m
wide and run from the back of the pavement to the back lane. Houses are set back 2–4 m behind front gardens,
are 9 m deep, and stand in continuous rows.

| | junctions/km² | T share | crossroads | ends/km² | junction spacing med | straight run med/p90 | grid share | bearing entropy | street m/ha | back lane m/ha | block L × D |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Brack Saltmere | 147 | 0.94 | 0.06 | 55 | 77 | 68 / 316 | 0.74 | 1.83 | 229 | 139 | 125 × 66 |
| W3 (real) | 136 | 0.76 | 0.24 | 12 | 58 | 79 / 252 | 0.66 | 2.58 | 209 | 89 | 143 × 59 |
| Range of terrace samples W2, W3, W8 (A-samples.md) | 92–136 | 0.70–0.89 | 0.11–0.30 | 12–59 | 52–58 | 79–101 / 252–358 | 0.63–0.73 | 2.37–2.58 | 164–209 | 63–121 | 102–151 × 55–59 |

Inside the range: T share, ends, straight runs and block length.
Slightly above it, and expected for garden terraces: block depth 66 (B rules allow 62–66 for gardens against
54–60 for plain terraces) and junction spacing 77. Garden streets are further apart.
Outside the range, and what I'll change:
- Junctions at 147/km² against 92–136, and street length at 229 m/ha against 164–209. Both come from the short
  stub streets where fields meet the burn and the canal. Fix: join the stubs end to end, or let them end on the
  boundary road.
- Back lanes at 139 m/ha against 63–121, because every block has one. Fix: leave the lane out of about a fifth
  of the blocks, as the real samples do at the ends of rows and in front-garden blocks.
- Bearing entropy at 1.83 against 2.37–2.58 (too regular): every field turns by a similar angle. Fix: widen the
  turn between fields and bend some field lines.
- Crossroads at 0.06 against 0.11–0.30. Fix: let a few cross streets run straight through.
Density is 39 dwellings/ha gross across the district, including its streets and open land. That suits
Edwardian terraces with gardens.

## Crown Heights: interwar (`trial_crown.png`, beside B1; also measured against W4)
How it was laid out (stage 4, no rings or circles): fields 200–340 m wide, each with its rows of streets
following the old road in long, shallow bends (3–9 m of swing over 320–480 m). Rows are 80–105 m apart, which
is two rows of long back gardens back to back. Cross streets run every 140–200 m, staggered between rows so
they meet as Ts. Short closes (30–42 m) go into the blocks. Rows stop short of the old lanes and meet them as Ts.
Plots are 6.5–8 m wide and 30–40 m deep, with semis in pairs and a 3.2 m side gap. Houses are set back 5–7 m.

| | junctions/km² | T share | crossroads | ends/km² | junction spacing med | straight run med/p90 | grid share | bearing entropy | street m/ha | block L × D |
|---|---|---|---|---|---|---|---|---|---|---|
| Brack Crown Heights | 120 | 0.82 | 0.16 | 45 | 61 | 37 / 158 | 0.59 | 3.15 | 140 | 136 × 31 |
| B1 (real) | 92 | 0.91 | 0.09 | 72 | 62 | 40 / 112 | 0.60 | 2.76 | 172 | 162 × 82 |
| W4 (real) | 136 | 1.00 | 0.00 | 60 | 66 | 39 / 122 | 0.40 | 3.77 | 201 | 196 × 134 |

Within range: junction density (between B1 and W4), junction spacing, straight runs, grid share, bearing entropy.
Outside range, and what I'll change:
- Crossroads at 0.16 are too many (real 0–0.09). Most of them are where the old lanes cross one another (Crown
  Lane, Bridge Lane, Station Road). Fix: stagger those, which also removes the five-way junction near the middle.
- Ends at 45/km² are too few (real 60–72). Fix: more closes, about one per block.
- Street length at 140 m/ha is low (real 172–201) and block depth 31 is far too shallow (real 82–134). The
  closes are cutting the blocks: the measure counts a close as splitting its block. I'll check this against how
  A counted the real samples before changing the layout.
Density is 17 dwellings/ha gross. Real interwar estates run at about 25–30 net, so this is plausible once the
open land is taken out.

## Open points for the reviewer
- Both trials sit on structure v4 (C-structure_v4.png). Its seven fixes are listed in C-structure.md.
- Footprints are drawn only as rows and semi pairs. Corner plots, shops at street ends and the school are not drawn yet.
