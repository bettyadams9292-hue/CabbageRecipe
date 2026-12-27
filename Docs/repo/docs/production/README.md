# Production overhaul (December 2026)

The working papers for the production quality overhaul: making Hard Graft cohesive, measurable and releasable
without adding features. One phase at a time, each in reviewable pull requests into `dev`; nothing merges without
Leeko's say-so.

| Document | What it holds | State |
|---|---|---|
| [AUDIT.md](AUDIT.md) | Phase Zero master audit: every finding with its evidence, severity and status | Phase Zero done (5 Dec) |
| [ROADMAP.md](ROADMAP.md) | The phases in order, what each will change, and what blocks what | Phase Zero done |
| [BENCHMARKS.md](BENCHMARKS.md) | Measured baselines per scene, and before/after numbers for each change | Baseline taken |
| [TECH_DEBT.md](TECH_DEBT.md) | Technical debt register (big files, duplicated systems, environment gaps) | Started |
| [LICENSING.md](LICENSING.md) | Commercial licensing register: every asset family, its source and whether it can be sold | Started (Phase 8 completes it) |
| [PROGRESS.md](PROGRESS.md) | One line per finding and its status, updated with every PR | Live |

Still to write, in the phase that needs them (and reusing what exists rather than repeating it):

| Document | Phase | Builds on |
|---|---|---|
| Asset production specification | 2 | `docs/assets/ASSET_STYLE_GUIDE.md`, `ASSET_TECH.md`, `BRIEF_COMMON.md` |
| Modular character specification | 3 | `docs/characters/ASSESSMENT.md` |
| UI design system | 6 | `src/ui/theme.css` tokens, the phone's design |
| World quality checklist | 5 | `docs/OVERHAUL_CHECKLIST.md`, `docs/LIVING_WORLD.md` |
| Economy balancing report | 7 | `docs/ECONOMY.md`, `tools/economy/model.ts` |
| Regression testing matrix | 8 | the 98 files in `tests/` |
| Standalone platform feasibility | 8 | nothing yet |

Earlier overhaul records stay where they are and are not repeated here: `docs/PRODUCTION_OVERHAUL.md` (the 28 Nov
pass: Metro timetable, save slots, GPU leaks), `docs/OVERHAUL_AUDIT.md` and `docs/OVERHAUL_CHECKLIST.md` (visual
overhaul), `docs/LIVING_WORLD.md`.

## Status words

Every finding has one: **Not started**, **Under investigation**, **Confirmed**, **In progress**, **Implemented**
(in a PR, not merged), **Verified** (merged and checked on `dev`), **Blocked** (and why), **Deferred** (and why).

## How measurements are taken here

This workspace has no GPU: the browser renders with SwiftShader, in software. So:

- **Counts mean the same anywhere**: draw calls, triangles, geometries, textures, people, DOM nodes, requests and
  bytes downloaded.
- **Main-thread milliseconds** (building a street, an area change) are real CPU time on this machine: good for
  before/after on the same machine, not a promise of what a phone does.
- **Frame rates are not measured here.** SwiftShader stalls for seconds at a time in `uniformMatrix4fv` and
  `bindTexture` (seen in the profiles), which a real GPU doesn't. Frame pacing needs a real iPhone, iPad and PC.

`tools/perf/bench.py` runs the representative scenes; `tools/perf/soak.py` laps areas for leaks;
`tools/perf/breakdown.py` splits a scene's draw calls.
