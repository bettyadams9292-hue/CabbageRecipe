# Benchmarks

All numbers here come from this workspace: headless Chromium drawing through **SwiftShader** (software WebGL) on a
cloud machine. They are good for **counts** (draw calls, triangles, geometries, textures, requests, bytes) and for
**main-thread milliseconds compared before and after on the same machine**. They are **not** frame rates a player
would see: SwiftShader stalls for seconds inside WebGL calls that a real GPU does in microseconds. Real frame rates
need runs on an iPhone, an iPad and a PC (finding P0-17).

Tool: `python3 tools/perf/bench.py` (serves from a local build on port 8765). `?shot=` pages expose
`window.__perf()` (renderer counts, heap) and `window.__realNow` (the real clock).

## Baseline: `dev` at `4289da1`, 5 December 2026

### Start-up

| | |
|---|---|
| Menu shown | 2.2 s after load (wall clock, SwiftShader) |
| Requests in the first 15 s on the menu | 588 |
| Bytes downloaded in the first 15 s | 35.7 MB |

### Scenes (settled, 844 × 390)

| Scene | Draw calls | Triangles | Geometries | Textures | People |
|---|---|---|---|---|---|
| Home (start of a new game) | 347 | 149k | 216 | 105 | 2 |
| High Street | 175 | 356k | 218 | 147 | 8 |
| Red Lion (pub) | 459 | 588k | 384 | 196 | 13 |
| Casino | 228 | 220k | | | |
| Boxing gym | 138 | 152k | | | |
| Police station | 135 | 137k | | | |
| Metro platform | 103 | 140k | | | 9 |
| Town 1, district 1 | 156 | 208k | | | |
| Hollins Estate | 165 | 228k | | | |
| Large fight (8 lads on the High Street) | 285 | 814k | | | 16 |
| Phone open on Maps | 149 | 315k | | | |

Phone opened in 104 ms. JS heap 130–283 MB across scenes.

### Area changes (main thread, CPU profile)

Entering the estate from the house: **0.40–0.75 s** each time, of which `LevelView.build` 360–510 ms (kit
street baking `Bucket.add` 142–167 ms, sign lettering `measureText` 60–66 ms), people built 73–134 ms, shader
precompile 76–88 ms. These were on shot pages, which build the districts next door at once; `&stream=real` (added
in PR 1) leaves that to the background budget as in play.

### Memory over transitions

Five laps of High Street → pub → estate: geometries 620 / 630 / 567 and textures 266 / 241 / 227 the same on every
lap after the first. **No leak.**

## PR 1: keep the street you left

Method: `&stream=real`, 320 × 180, four laps of home → estate → pub → High Street → casino → High Street, first lap
dropped; milliseconds are the synchronous part of `Game.enterArea` (the rest is spread over frames by the
scheduler). Median (max) over three laps.

| Arriving at | Keeping off (`&park=0`) | Keeping on |
|---|---|---|
| High Street, back from the casino | 238 (344) ms | **138 (292) ms** |
| Home | 35 (40) | 32 (44) |
| Estate | 64 (70) | 65 (69) |
| Red Lion | 47 (58) | 52 (58) |
| Casino | 43 (49) | 46 (50) |
| End of run: geometries / textures | 365 / 221 | 405 / 241 |

Stepping back out onto the street you came in from is about 100 ms (42%) quicker. The other moves in this loop
don't return to the kept street, so they're unchanged, as expected. The cost is one street kept in memory (+40
geometries, +20 textures here); it's dropped as soon as you arrive anywhere that isn't a room of that street.

## PR 1: list your home's models once

See [AUDIT.md](AUDIT.md) P0-11. In play the model sets never all finish loading (the trickle after start-up only
fetches pieces some level draws), so every visit home, to the basement or the estate built a throwaway `LevelView`
first to list its models. It's now skipped when the level and what you own haven't changed since it was listed.

Method: `&stream=real&lazy=1` (shot pages now load model sets the way play does with `&lazy=1`), 320 × 180, six laps
of home ↔ estate, first lap dropped; synchronous `Game.enterArea` ms, median (max) over five laps; the same build
with and without the change.

| Arriving at | Before | After |
|---|---|---|
| Home | 56 (110) ms | **34 (72) ms** |
| Estate | 13 (62) | 12 (26) |

Home is about 22 ms (40%) quicker to step into. The estate's listing build was too small to tell apart here (its
street is built later, in the background), so no claim is made for it.

## A crowd arriving (finding P0-16)

Method: `?debug`, a new game, the estate, `world.ambush(8, true)`, CPU profile for 10 s, the people worker built
as Vite builds it (the workspace's stand-in build now bundles it too).

| | Without the worker (old stand-in build) | With the worker (as shipped) |
|---|---|---|
| Main thread building the 8 (`addFighter`) | 676 ms (563 ms of it `computeHuman`) | **68 ms**, one person a frame |
| Biggest part | Cutting clothes to the body | Fitting jewellery (52 ms: chains shaped to each body) |

No stall in real play. The earlier 622 ms came from the test page having no worker.
