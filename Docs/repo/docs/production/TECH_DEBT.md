# Technical debt

Ranked by how much it slows down the work ahead. IDs match [AUDIT.md](AUDIT.md).

| ID | Debt | Cost of leaving it | Plan |
|---|---|---|---|
| P0-20 | `Game.ts`: 4,190 lines, ~20 responsibilities | Every feature touches it; merge conflicts between two people's Claudes | Extract systems into `src/controllers/` behind small host interfaces, as Metro, Police and Radio are |
| P0-21 | `LevelView.ts`: 5,536 lines | Visual work all lands in one file; slow to read | Builders per kind of level under one view |
| P0-22 | `World.ts`: 4,030 lines | Same, for gameplay | Systems beside the core simulation |
| P0-23 | Two stylesheets, the second overriding the first | Inconsistent screens, hard-to-find rules | Phase 6 design system |
| P0-04 | No lockfile | Builds can drift | CI `make_lockfile` run |
| P0-31 | Two places fetch outside `assetFetch` (`CityKit`, the human worker) | Outside the shared limit and timeouts | Route through `assetFetch` |
| P0-25 | Fallback paths kept (`?world=classic`, old character GLBs on Low, `mapUI.ts`) | Code to keep working that few use | Leeko to say which go |
| P0-24 | Repeated work-log entries in CLAUDE.md | Noise for every new session | Tidy once |
| — | Shot pages build differently from play (every set loaded, neighbours built at once) | Measurements on them overstate area-change costs | `&stream=real` and `&lazy=1` (PR 1) for benchmarks; visual tests keep the old way so pictures don't move |
