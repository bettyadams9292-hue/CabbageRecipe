# Project dashboard (kept by the Project Director)

Stages: Implemented · Compiled · Tested · Verified in Play Mode · Visually inspected · Integrated.

| # | Department | State now | Next acceptance test |
|---|---|---|---|
| 1 | Original game | Combat, areas, loot, HUD: integrated earlier. Title menu: seen in Play Mode. Clock/needs/hotbar/shops/bank/casino: compiled only. Police: compiled only. Training, jobs, creator, phone: not started | Every repo module listed with its true state; police play-tested |
| 2 | Roads & planning | Plan v1 REJECTED by the user: circular estates, generic geometry. Redesigning the rules from measured real street networks | User approves the 2D master plan and its three detail views. No 3D town work before that |
| 3 | Buildings | Doors: all 40 street exits rendered; the Director looked at 20. Most are right. Left: a dock door still doubled, flats entrance is an empty hole, CALIFAX sign twice, loose mesh pieces on the flats. Not in Play Mode | Those fixed and re-rendered, then Play Mode; then building parts on a test street (town map gated) |
| 4 | Streetscape | Library sizes corrected, catalogue of 331 roles: tested, integrated. Ground materials in progress | Tarmac, flags and kerb judged at eye level and from 40 m, dry and wet |
| 5 | Player | Spinning: fixed and TESTED by script (Department 5: 113 of 113 checks at 60, 30, 25 and 20 fps; the Director's rerun raised no failure). NOT yet verified in Play Mode | Play Mode check with pictures, after Department 8's measurement; then hand wraps, eyes and the runtime look |
| 6 | People | Street people behave exactly as in the web game (12,960 samples, 0 different; rerun by the Director). Department 6 reports them and mugging VERIFIED in Play Mode on three streets. Weak: up to 38 ms stutter when a new person is made; they ignore side roads; mugging to a KO not checked | Stutter gone, 2 ms cost cut, walk-graph navigation on a test map |
| 7 | Vehicles | Static parked cars only | Cars drive the lane graph on the left and give way |
| 8 | Performance | First full run (disturbed, so rough): 42 to 63 ms a frame, about 16 to 24 fps; the target is 60. Causes confirmed in code: no levels of detail, meshes copied per street, generated meshes never freed | A clean run, then the fixes measured one at a time |

Milestones: 1 understanding (in progress) · 2 stable foundations · 3 complete neighbourhood · 4 living world · 5 expansion · 6 polish.
