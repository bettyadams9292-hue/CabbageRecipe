# Phase Zero: master production audit

Fresh audit of `dev` at `4289da1` (merge of #180), 5 December 2026. Earlier audits (`docs/PRODUCTION_OVERHAUL.md`,
`docs/OVERHAUL_AUDIT.md`, `docs/OVERHAUL_CHECKLIST.md`) were read first; their closed items were re-checked rather
than assumed, and are not repeated unless something has regressed.

How things were measured, and what the numbers can and can't say, is in [README.md](README.md). The scene numbers
are in [BENCHMARKS.md](BENCHMARKS.md).

## 1. What the game is now

| | |
|---|---|
| Source (`src/`, TypeScript and CSS) | 345 `.ts` files, 93,846 lines, 5.2 MB including data tables |
| Tests | 98 files in `tests/`, 16,912 lines; 96 run by `npm test` (`balance.ts` is a script, `assetRegister.ts` writes a doc) |
| Tools | `tools/`: economy model, fight tuning, perf scripts, asset pipelines (Python and TypeScript) |
| Shipped files (`public/`) | 152 MB: audio 72 MB (179 MP3), models 51 MB (298 GLB, 43 `.bin`), art 14 MB, textures 12 MB, icons 3.7 MB |
| Images | 1,252 WebP (no KTX2 or Basis anywhere); 487 in the texture library, 121 inside models |
| Runtime dependencies | `three` 0.170 only. Dev: TypeScript, Vite 6, tsx, `@types/three`, `meshoptimizer` |
| Lockfile | none (`package-lock.json` absent; CI has a job to make one) |
| Controllers taken out of `Game.ts` | `MetroController`, `PoliceController`, `RadioController` (`src/controllers/`) |

### Largest files

| File | Lines | Size | Note |
|---|---|---|---|
| `src/render/LevelView.ts` | 5,536 | 305 KB | Builds every kind of level: streets, rooms, props, signs, shutters, the Metro, the lock-up. 116 methods |
| `src/ui/theme.css` | 4,368 | | The design system plus every screen's overrides, layered on `styles.css` (1,194) |
| `src/Game.ts` | 4,190 | 190 KB | 125 methods over about 20 responsibilities (below) |
| `src/world/World.ts` | 4,030 | 193 KB | 151 methods: the simulation of an area and everything that happens in it |
| `src/render/approved/sources/streetLibrary.ts` | 1,798 | | Code-built approved street furniture |
| `src/city/street.ts` | 1,322 | | Street planner |
| `src/progress/Progress.ts` | 1,221 | | The save's API |

What `Game.ts` still does itself (from its method list): menus and the creator studio; pause and settings; saving;
area changes, streaming and seams; the hotbar; the house and its editor; furniture placing; gym sessions and drills;
stairs and bikes; cabs, driving and Run there; the map; crew orders; shops (clothes, barber, tattoo, robbery); the
fight club; banking nudges; reputation; jobs; benches and waiting; street folk and dealers; music; the touch
controls' visibility; the KO photo; the frame loop.

## 2. Checks run

| Check | Result here | On CI (`dev`) |
|---|---|---|
| `npx tsc --noEmit` | 93 errors, **all from this workspace's missing packages**: `@types/three` isn't installed here (77 × TS7016, 12 × TS7006 that follow from it, 2 × TS2882 for CSS imports, 2 consequential). No other errors | Passes (the type-check step is green) |
| `npm test` (96 suites) | All pass | **Fails since 3 Dec 21:06** (P0-01) |
| Production build (`vite build`) | Can't run here: Vite isn't installed and there's no network. An esbuild stand-in (`/home/claude/sfbuild.sh`) builds and runs the game | Not reached since 3 Dec (the job stops at Tests) |
| Phone check (`npm run phone`, 8 screen sizes) | Can't run here (`@playwright/test` not installed) | **Failed on every run from 28 Nov to 3 Dec**; skipped since (P0-02) |
| Visual regression | Owner refreshes baselines | Failing since 23 Nov: baselines out of date (P0-03) |

## 3. Findings

Severity: **Critical** (stops release or hides breakage), **High** (players feel it, or it blocks a phase),
**Medium**, **Low**. Complexity: S (hours), M (a day or two), L (a week), XL (more).

### Build, CI and tests

| ID | Subsystem | Sev | Evidence | Now | Expected | Fix | Cx | Verify | Status |
|---|---|---|---|---|---|---|---|---|---|
| P0-01 | CI tests | Critical | CI job log, runs since 3 Dec 21:06: `FAIL the generated audio table matches the files on disk: Command failed: python3 tools/radio/scan.py`. The runner image has no `ffprobe`/`ffmpeg`; `npm test` stops at the first failing suite, so every suite after `radio` hasn't run on CI since | The check that matters is red on `dev`; later suites unchecked | Green | Install ffmpeg in the CI job before the tests | S | CI run on the PR | Implemented (PR 1) |
| P0-02 | CI phone check | High | Hidden behind earlier failures since 28 Nov. #181: the layer-chip count and `window.sfuk`. Then on 8 of 8 sizes: the check hadn't caught up with the phone after #172–#174 (the Maps list under the sheet's peek, the bank's Open on its row, Surf reopening where it was left with no Back of its own, Settings now the phone's own), and it pressed while the phone was still sliding and growing between apps, so taps landed on the map or the wrong icon. Each step played by hand at four sizes: no fault in the game found | Red | Green | Spec caught up; presses wait for the phone's animations and a still box; apps measured once still | M | CI phone jobs (Chromium and WebKit, 8 sizes each) | Implemented (PR 2) |
| P0-03 | Visual regression | Medium | Compare step failing since 23 Nov | Red | Baselines that match the approved look | Owner runs `update_baselines` after looking at the report | S | CI | Blocked: owner action |
| P0-04 | Dependencies | High | No `package-lock.json`; CI runs `npm install`, so each run can get different minor versions | Builds not reproducible | Locked | Run CI with `make_lockfile` and merge its PR | S | CI uses `npm ci` | Blocked: needs a run from GitHub (no network here) |
| P0-05 | Build here | Low | Vite, `@types/three`, `meshoptimizer` and `@playwright/test` aren't installed in this workspace | Partial type check, stand-in build, no phone check here | Same as CI | Nothing in the repo; CI is the reference | — | — | Noted |

### Performance and memory

| ID | Subsystem | Sev | Evidence | Now | Expected | Fix | Cx | Verify | Status |
|---|---|---|---|---|---|---|---|---|---|
| P0-10 | Area changes | High | CPU profile, entering the estate from the house: 0.40–0.75 s of main thread, 360–510 ms of it `LevelView.build` (kit street baking `Bucket.add` 142–167 ms, canvas sign text `measureText` 60–66 ms). The street is rebuilt from scratch every time you step out of a door onto it, including your own front door | A visible freeze on the most common transition | Stepping back onto the street you just left reuses it | Keep the street you left (one), reuse it if unchanged | M | Main-thread time per entry, before and after; no leak over laps | Implemented (PR 1) |
| P0-11 | Area changes | Medium | `Game.enterArea`: for home, the basement and the estate, while `everySetSettled()` is false, a whole `LevelView` is built and thrown away to list which models it uses. In play the trickle only loads pieces some static level draws (property 15 of 24, gym 9 of 16, hydro 10 of 15 aren't), so the sets never all settle and this ran on every visit | An extra build on every entry to those three areas | Built once per level and save shape | List again only when the level or what you own changes (`recordLevel` key) | S | `&lazy=1&stream=real`: home 56 → 34 ms median; estate no measurable change | Implemented (PR 1) |
| P0-12 | Rendering | Medium | Bench: the pub draws 459 calls and 588k triangles with 13 people; a fight of 8 lads on the High Street 814k triangles; people are 36–40k triangles each | People dominate busy scenes | Within the device budget (to set in Phase 1 with real hardware) | The agreed plan: merge each person's parts into one mesh, a lighter body for those not fighting (blocked on Leeko's character work for anything that changes the models) | L | Triangles and draws per scene | Confirmed; part blocked |
| P0-13 | Textures | High | 1,252 WebP decoded to uncompressed RGBA on the GPU; the texture library alone would be ~612 MB with mips if all were resident (scenes keep 105–265 textures) | Memory heavy on phones | GPU-compressed textures (KTX2/Basis) with WebP fallback | Encode with `toktx`/`basisu` and load through `KTX2Loader` (its transcoder is already in `three`) | L | Texture memory per scene | Blocked: no encoder in this workspace and no network |
| P0-14 | Start-up | Medium | Bench: on the menu the game makes 588 requests and downloads 35.7 MB in the first 15 s | Heavy before you've pressed anything | Only what the menu and first area need until you start | Review the 20-second trickle and the songs (Phase 1, later PR) | M | Requests and MB in the first 15 s | Implemented (part): the streets' and boss songs load when first wanted (36.5 → 32.5 MB in the menu's first 15 s); the rest is what the first area needs, loaded behind the menu on purpose |
| P0-15 | Memory | Low | Five laps of High Street, pub, estate: geometries 620/630/567 and textures 266/241/227 the same each lap after the first; heap moves with GC (237–364 MB) | No leak found | — | — | — | Re-run each PR | Verified (no leak) |
| P0-16 | Spawning | Low | Shot page, eight lads spawned at once: 622 ms of `syncFighters` over seven frames. That page's stand-in build had no people worker, so everyone was built on the main thread. With the worker (as Vite builds it), eight lads cost 68 ms of `addFighter` in all, one person a frame, 52 ms of it fitting their jewellery (a chain shaped to each body) | No stall in real play; a few ms a frame while a crowd arrives | — | Nothing needed now. If phones show it: fit jewellery in the background budget after the person appears | S | CPU profile with the worker, `ambush(8)` on the estate | Verified (no stall) |
| P0-17 | Frame rate | — | SwiftShader stalls of 3.1–3.7 s inside `uniformMatrix4fv` and `bindTexture` during play | Can't tell here | Real numbers | Device runs (iPhone, iPad, PC) | — | — | Blocked: needs hardware |

### Architecture and debt

| ID | Subsystem | Sev | Evidence | Now | Expected | Fix | Cx | Verify | Status |
|---|---|---|---|---|---|---|---|---|---|
| P0-20 | `Game.ts` | High | 4,190 lines, 125 methods, ~20 responsibilities (section 1) | Hard to change one system without reading the rest | Systems behind small host interfaces, as Metro, Police and Radio already are | Extract one system per PR, with tests that don't move: travel (cabs, drive, Run there), the house editor, gym sessions, shops | L | Same tests pass; `Game.ts` smaller | In progress: travel out into `TravelController` (#188, 4,190 → 4,010 lines); the placement editor and Edit home into `PlacementController` (#189, 4,010 → 3,819); gym sessions and drills into `TrainingController` (3,819 → 3,718); the studio shops (clothes, barber, tattoo) into `StudioShopsController` (3,718 → 3,602); every station's screen into `StationsController` (3,602 → 3,396); the world's event handlers into `WorldEventsController` (3,396 → 3,148). `LevelView.ts`: the code-built props by kind of place into `render/props/built/` (5,555 → 4,212). `World.ts`: pedestrians into `world/Pedestrians.ts` (4,030 → 3,753); sparring, lessons, challenges and the fight club into `world/Duels.ts` (3,753 → 3,624); the rival dealer and the punters into `world/Dealing.ts` (3,624 → 3,550); jobs into `world/Jobs.ts` (3,550 → 3,417); the police into `world/Police.ts` (3,417 → 3,405); mugging into `world/Mugging.ts` (3,405 → 3,304); pussying out into `world/Bail.ts` (3,304 → 3,241) |
| P0-21 | `LevelView.ts` | High | 5,536 lines; every level kind built in one class | Every visual change touches one huge file | Builders per kind (street, room, Metro, props) under one view | Split by builder, keeping the `build()` generator | L | Same pictures (visual tests), same counts | Not started |
| P0-22 | `World.ts` | Medium | 4,030 lines, 151 methods | — | Systems (folk, dealers, jobs set-up, police, events) beside the core sim | Extract as `World` grows | L | Tests | In progress: pedestrians (`Pedestrians.ts`), duels and the fight club (`Duels.ts`), the drug trade (`Dealing.ts`), jobs (`Jobs.ts`), the police (`Police.ts`), mugging (`Mugging.ts`), pussying out (`Bail.ts`) |
| P0-23 | CSS | Medium | `styles.css` + `theme.css` = 5,562 lines, the theme overriding the base screen by screen | Hard to keep consistent | One token set and components (Phase 6 design system) | Phase 6 | L | Screens at both sizes | Not started |
| P0-24 | Docs | Low | CLAUDE.md's work log has several entries twice (#149 / UI passes 3–5, lock-up, bank logos) | Noise | Each once | Tidy | S | — | Not started |
| P0-25 | Old paths | Low | `?world=classic`, the old character GLBs on Low graphics, `mapUI.ts` beside the phone's Maps | Code kept for fallbacks | Known and tested, or removed | List and decide per path (owner) | M | — | Not started |

### Security and reliability

| ID | Subsystem | Sev | Evidence | Now | Expected | Fix | Cx | Verify | Status |
|---|---|---|---|---|---|---|---|---|---|
| P0-30 | HTML | Low | 21 `innerHTML` uses: all built from the game's own data (SVG maps, icons); one in `main.ts` puts an error message into the fatal-error card | Low risk | Text only for messages | Use `textContent` for the error | S | — | Not started |
| P0-31 | Network | Low | No external URLs fetched; every asset is same-origin through `assetFetch`, except `CityKit` and the human worker, which call `fetch` directly | Bypasses the shared limit and timeouts | All through `assetFetch` | Route them through it | S | Request log | Not started |
| P0-32 | Saves | — | `SaveStore`: slots, backups, snapshots, checksums, validated import (`parseImport`), tests in `tests/saves.test.ts` | Good | — | Phase 8 checks interrupted writes and storage-full | — | — | Verified (tests pass) |

### Licensing (Phase 8 completes this; first pass in [LICENSING.md](LICENSING.md))

| ID | Subsystem | Sev | Evidence | Status |
|---|---|---|---|---|
| P0-40 | Hydroponics pack | Critical for sale | Its licence forbids redistribution; it's in the public repo by Leeko's choice | Confirmed: needs replacing or a licence before sale |
| P0-41 | Kilowatt's voice | High for sale | Recorded on the ElevenLabs free plan (CLAUDE.md, CaliLabs FM) | Confirmed: re-record on a paid plan |
| P0-42 | Songs | Unknown | Leeko's songs; whether they were made with Suno and on which plan isn't recorded | Needs Leeko's answer |
| P0-43 | Folders with no notice | Medium | No CREDITS/SOURCES file in `public/models/shop`, `audio/radio`, `art/banks`, `art/menu`, `art/metro`, `art/radio`, `art/titles`, `icons/hg`, `icons/items`, `anim` (Rokoko and Mixamo clips) | Confirmed: owner art needs only a line saying so; the mocap needs its terms recorded |

## 4. Systems confirmed present

Everything the directive lists in section 4 is in the code and has tests, apart from the platform work (Phase 8).
Systems it doesn't list that are also there: the Arches fight club, street dealers and dealing, the grow, the tattoo
studio and barber, shifts, pub games, businesses (leases), rumours, the lock-up, waiting and the fast-forward, the
Metro timetable, encounter scaling, Run there with ambushes, the KO photo, boss challenges.

## 5. What can't be checked from here

Frame rates and frame pacing on real devices (P0-17); the production build and the phone check (CI is the reference,
once P0-01 and P0-02 are fixed); anything that needs downloading (texture encoders, the lockfile).
