# Roadmap

The directive's eight phases, set against what the Phase Zero audit found. Each phase ships as one or more pull
requests into `dev`; none merges without Leeko's say-so. Finding IDs are in [AUDIT.md](AUDIT.md).

| Phase | Scope | First PRs | Blocked on |
|---|---|---|---|
| 0. Audit and baselines | This folder; `tools/perf/bench.py` | PR 1 | — |
| 1. Stability and performance | CI green (P0-01, P0-02); area changes (P0-10, P0-11); start-up downloads (P0-14); crowd spawning (P0-16); people's cost (P0-12) | PR 1: CI, keep the street, list home once. PR 2: start-up requests. PR 3: spawning | P0-12 partly on the new character models; P0-13 on a texture encoder; P0-17 on real devices |
| 2. Architecture | Split `Game.ts` (P0-20), `LevelView.ts` (P0-21), `World.ts` (P0-22) by system, tests unchanged | One system per PR: travel, house editor, gym, shops | — |
| 3. World and streets | Review against the directive's world list | After Phase 2's first splits | Leeko's priorities |
| 4. Combat and AI | Fight feel, enemy variety, balance (`docs/BALANCE.md`) | | |
| 5. Systems and economy | Economy model, jobs, businesses, police numbers (Open questions in CLAUDE.md) | | Leeko to check the police numbers |
| 6. UI and design system | One token set and components (P0-23) | | |
| 7. Audio and content | Re-record Kilowatt (P0-41); song terms (P0-42) | | Leeko: a paid ElevenLabs plan, the songs' terms |
| 8. Release readiness | Licensing (P0-40, P0-43), saves under failure, platform builds, device QA | | Hydroponics pack decision; hardware |

## Order and why

1. **CI first.** With tests red on `dev` since 3 December, nothing after `radio.test.ts` has been checked on CI;
   every later PR depends on a green run.
2. **The most common hitch next.** Walking out of a door onto the street you came from rebuilt it every time.
3. **Then structure**, because Phases 3–6 all touch `Game.ts`, `World.ts` or `LevelView.ts`, and smaller pieces
   make each of those safer to change.

## Approval boundaries (stop and ask)

- Any merge.
- Removing or replacing content, including the hydroponics pack.
- Character bodies, clothes, hair (Leeko: new models are coming).
- Engine changes beyond three.js upgrades within 0.x.
- Spending money (voice plan, encoders, hardware).
