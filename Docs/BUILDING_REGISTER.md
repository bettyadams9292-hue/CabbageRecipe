# Building register

One record for the rebuild (`Docs/prompts/building-refinement.md`). Old models are untouched: delete `Resources/Rebuilt/<id>.bytes` and the old one comes back.

**How each is done:** find real North East photographs of the front *and* the back first; measure the old model; write it in `Tools/Buildings/rebuild.py` with the parts in `kit.py`; picture it with `look.py`; put it in Unity; photograph the real street by day and night (Hard Graft > Audit > Photograph the list in the editor).
**Rules from Leeko (31 Dec):** nothing built blind; doors and windows where a real house has them, back and sides too; aged brick, never new; no two houses with the same grime; textured doors, frames and fittings; proper plumbing outside; rooms behind the glass, curtains drawn and lights on at night.

## Done
| id | What | In town | Reference |
|---|---|---|---|
| dfcrutfw | Bay terrace, red-brown brick, painted dressings | 292 | Back lanes at Burdon Terrace, Jesmond and Simpson/Spencer Terrace, Blucher (Geograph, Andrew Curtis); Bensham Tyneside flats study |
| 1wziw98c | Bay terrace, stock brick | 210 | Back lanes at Burdon Terrace, Jesmond and Simpson/Spencer Terrace, Blucher (Geograph, Andrew Curtis); Bensham Tyneside flats study |
| ns051 | Bay terrace, stone dressings | 117 | Back lanes at Burdon Terrace, Jesmond and Simpson/Spencer Terrace, Blucher (Geograph, Andrew Curtis); Bensham Tyneside flats study |
| ns052 | Bay terrace, sooty brick, dormer (not placed in town yet) | 0 | Back lanes at Burdon Terrace, Jesmond and Simpson/Spencer Terrace, Blucher (Geograph, Andrew Curtis); Bensham Tyneside flats study |
| xxjwcyov | Three-storey corner offices | 141 | 105 Howard Street, North Shields; former Lloyds, Gateshead |

## To rebuild, most used first
| id | In town | Kind of street |
|---|---|---|
| ns063 | 314 | pitrow |
| ns048 | 301 | edwardian, victorian, terrace |
| ns003 | 248 | council, postwar, interwar |
| ns246 | 237 | terrace, pitrow |
| tyeutkk8 | 205 | edwardian, victorian |
| ns008 | 203 | postwar |
| ns001 | 188 | interwar |
| ns002 | 182 | interwar |
| o7qvar85 | 180 | terrace, pitrow |
| ns004 | 163 | terrace, victorian |
| qfn6cfjv | 162 | terrace, pitrow, victorian |
| ns055 | 159 | edwardian, victorian |
| ns068 | 157 | council, postwar |
| ns042 | 153 | pitrow, victorian, terrace |
| ye9tf391 | 147 | offices, highstreet, shops |
| wp616slp | 137 | modern, villa, interwar |
| ns062 | 125 | terrace, pitrow |
| k6ilm3yo | 125 | victorian, edwardian |
| ns038 | 121 | council, postwar |
| ns039 | 120 | council, postwar |
| ns070 | 117 | council, postwar |
| ns043 | 116 | pitrow |
| ns045 | 115 | pitrow |
| ns007 | 108 | council, postwar |
| ns011 | 107 | interwar |
| ns031 | 102 | interwar |
| ji1y3hr1 | 101 | modern, interwar |
| 103qu7uv | 92 | modern, villa, interwar |
| q5992fok | 92 | interwar |
| ns030 | 90 | interwar |
| shed | 87 | works |
| ns245 | 85 | edwardian, victorian |
| ns027 | 75 | villa, interwar |
| unit | 75 | workshops |
| ns049 | 74 | edwardian, victorian, terrace |
| ns046 | 72 | pitrow, terrace |
| lj3vm7lz | 69 | highstreet, shops |
| uy0rfqr3 | 69 | highstreet, shops |
| 1g4et8iu | 67 | highstreet, shops |
| ns010 | 64 | modern |
| u3y87se0 | 62 | interwar |
| 21xr9lyi | 61 | highstreet, shops |
| 4byg2qcs | 59 | highstreet, shops |
| vfkgffjv | 55 | terrace, pitrow, victorian, edwardian |
| 1qjlcx68 | 55 | highstreet, shops |
| ns040 | 44 | council, postwar |
| ns251 | 40 | pitrow, victorian, terrace |
| ns247 | 38 | terrace, pitrow |
| ypf7j95o | 36 | council, postwar |
| ja6te2kh | 32 | council, postwar |
| ns005 | 31 | terrace, victorian |
| 4yptulcz | 31 | postwar |
| ns047 | 24 | terrace, pitrow |
| ns044 | 24 | pitrow, victorian, terrace |
| ns249 | 16 | villa, edwardian |
| ns009 | 14 | modern |
| ns012 | 14 | villa |
| rx8tv15v | 12 | villa |
| ns056 | 11 | edwardian, victorian |
| rl5wrk3s | 10 | offices |
| 38edw8ne | 10 | villa |
| kkm2fgkl | 7 | villa |
| 22j4dcdp | 7 | highstreet, shops |
| ns250 | 5 | victorian, pitrow, terrace |
| ns006 | 1 | terrace |
| ns050 | 1 | victorian |

## New types to add (Leeko agreed, 31 Dec 02:38)
Aim: 3 to 6 variants of each common model, then about 30 to 40 new types, each district with its own mix.
- **Flats:** 1960s towers (first: they change the skyline most), deck access, four-storey walk-ups, new riverside flats, warehouse conversions
- **Commercial:** 60s and 70s concrete and glass offices, Victorian banks, modern offices, retail park sheds, trade units, multi-storey car park
- **Everyday:** corner pub, working men's club, school, health centre, church and chapel, fire station, library, bus depot, supermarket, garage
- **Houses:** council semis, prefabs, 80s and 90s estate houses, bungalows, Tyneside flats with paired doors

## Rejected
- Offices, first back (31 Dec): one door and no windows, which no real building has. Redone from references.
