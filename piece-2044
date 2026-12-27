# Progress

## Phase Zero: done (5 December 2026)

Audit ([AUDIT.md](AUDIT.md)), baselines ([BENCHMARKS.md](BENCHMARKS.md)), roadmap, technical debt and a first
licensing pass. Benchmark tool: `tools/perf/bench.py`.

## Phase One, PR 1: #181, merged 5 December

| Item | Finding | Status | Evidence |
|---|---|---|---|
| CI installs ffmpeg for the radio table check | P0-01 | Done | "Type check, tests, build" green on PR #181 |
| Phone check: map layers, `window.sfuk` | P0-02 | Partly | CI now reaches the app checks and fails on four newer issues (AUDIT P0-02): PR 2 |
| Keep the street you left and reuse it | P0-10 | Implemented, measured | High Street back from the casino 238 → 138 ms median |
| List home's models once per save shape | P0-11 | Implemented, measured | Home 56 → 34 ms median; estate unchanged |
| `&stream=real` and `&lazy=1` measure play's own loading | — | Implemented | Used for both numbers above |

## Phase One, PR 2: #182, phone check

| Item | Finding | Status | Evidence |
|---|---|---|---|
| Phone check caught up with the phone (#172–#174) | P0-02 | Implemented | Every step played by hand at 390×700, 844×390, 820×1180, 1280×720 |
| Presses wait until the phone stops moving | P0-02 | Implemented | WebKit 8 of 8 sizes; Chromium 7 of 8, then the last fixed (see the PR's run) |

## Waiting on Leeko

- Visual baselines: Actions → CI → `update_baselines`.
- Lockfile: Actions → CI → `make_lockfile`.
- Licensing questions in [LICENSING.md](LICENSING.md).
- A real-device run (iPhone in portrait first) for frame rates.
