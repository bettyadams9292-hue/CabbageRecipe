# Project dashboard (kept by the Project Director)

**RECOVERY (23 December 2026) replaces the department work below, which is stopped.** Faults, causes and results: [recovery/FAULTS.md](recovery/FAULTS.md). Who owns what: [recovery/DEPENDENCIES.md](recovery/DEPENDENCIES.md). The table below is how things stood before it.

Stages: Implemented · Compiled · Tested · Verified in Play Mode · Visually inspected · Integrated.

| # | Department | State now | Next acceptance test |
|---|---|---|---|
| 1 | Original game | Combat, areas, loot, HUD: integrated earlier. Title menu: seen in Play Mode. Clock/needs/hotbar/shops/bank/casino: compiled only. Police: compiled only. Training, jobs, creator, phone: not started | Every repo module listed with its true state; police play-tested |
| 2 | Roads & planning | Plan v1 REJECTED by the user: circular estates, generic geometry. Redesigning the rules from measured real street networks | User approves the 2D master plan and its three detail views. No 3D town work before that |
| 3 | Buildings | Doors: all 40 street exits rendered; the Director looked at 20. Most are right. Left: a dock door still doubled, flats entrance is an empty hole, CALIFAX sign twice, loose mesh pieces on the flats. Not in Play Mode | Those fixed and re-rendered, then Play Mode; then building parts on a test street (town map gated) |
| 4 | Streetscape | Library sizes corrected, catalogue of 331 roles: tested, integrated. Ground materials in progress | Tarmac, flags and kerb judged at eye level and from 40 m, dry and wet |
| 5 | Player | SPINNING FIXED: verified in Play Mode. Camera outdoors: passes on a test course (bins, lamp, car, corner, alley) at 60 and 25 fps, not yet rechecked on a real street. Camera indoors: FAILS (rises through the ceiling, loses the player, head hidden by door frames). The jog at walking speed matches the web game | Camera that stays inside the room and follows through doorways; then recheck on a real street; clothing and eye colours |
| 6 | People | Street people behave exactly as in the web game (12,960 samples, 0 different; rerun by the Director). Department 6 reports them and mugging VERIFIED in Play Mode on three streets. Weak: up to 38 ms stutter when a new person is made; they ignore side roads; mugging to a KO not checked | Stutter gone, 2 ms cost cut, walk-graph navigation on a test map |
| 7 | Vehicles and traffic | Test map only, soak run outside Unity: distributor-bend collision fixed at its cause (24 ten-minute runs: 2 collisions left, both on the south loop; 36 cars removed as stuck). Not verified in Play Mode, not joined to the game | South loop and jams; then parked cars, the traffic system and colliders; car paint faults |
| 8 | Performance and tools | VALID baseline (editor, 1920x1080, no fights, 3 runs, views checked by picture): typical frame 18 to 26 ms against 16.7. Leak: about 1 GB of meshes per lap, almost all combined street meshes. Arriving in the town centre freezes 1.9 to 3.3 s. 37 to 56 million triangles against a budget of 5 | Measure each fix alone: street meshes freed (3), then town pieces freed and building spread over frames (8), then lighter garden walls and far versions (4) |

Milestones: 1 understanding (in progress) · 2 stable foundations · 3 complete neighbourhood · 4 living world · 5 expansion · 6 polish.
