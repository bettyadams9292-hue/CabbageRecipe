# World rebuild, stage 2: assets

917 models in `HGAssetLibrary`, 27 marked unusable, all scaled to metres with the front facing +Z. Source FBX files are never
changed. Sizes and doors were measured (`Resources/Data/doors.txt`); buildings, doors and 113 street and garden pieces were
rendered and looked at. Models wanted next: `Docs/BUILDINGS_WANTED.md`.

## Houses to use
| Kind | Models (id, width m) |
|---|---|
| Terrace | 1wziw98c 5.25, dfcrutfw 5.25, k6ilm3yo 5.26, tyeutkk8 5.34, o7qvar85 5.84, qfn6cfjv 4.91 |
| Council, 1970s | ja6te2kh 5.68, ypf7j95o 5.47 (boarded up), flats 4yptulcz 14.7 |
| Interwar semi | q5992fok and u3y87se0, 12.5 a pair |
| Detached | ji1y3hr1 6.4, 103qu7uv 6.6, 38edw8ne 6.7, wp616slp 6.9, kkm2fgkl 7.5, rx8tv15v 8.3 |

## Defects
| Model | Fault | What the town does |
|---|---|---|
| rx8tv15v | "27" plaque beside the door | covered by a number plate |
| 1wziw98c | brass number on the door | covered by a number plate |
| i8oy5h58 | debris attached at its side | not used |
| ykis2hnx | floating specks | not used |
| ij8izwn0 | yard wall stuck on, broken rear door | not used |
| q5992fok, u3y87se0 | smeared porch corners, front repeated on the back | used; backs kept out of view |
| iu291j0c | soft textures | used sparingly |
| 2xcqk4jv | torn canopy | not used |
| uls5zbyz | same house as ja6te2kh | not used |
| 9zw3blh8, o2dntxcc | American pole and town sign | not used |
| vn6v63mu, za8fniav | holes in the fence | not used as boundaries |
| 8v7wh8oq, gf2nb56e | shop fronts 0.8 m deep | only against a building |

## Gaps
- No sound plain timber fence: boundary fences and walls are made to the plot's length, with library textures.
- Most houses are 5,000-32,000 triangles: they need lower-detail versions at distance.
