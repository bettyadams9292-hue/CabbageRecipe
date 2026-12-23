# 7 Vehicles, parking and traffic

**Objective.** Cars parked and driving as in a north-eastern English town, for any ITownMap. Nothing goes into the real map
until the user approves the 2D plan (gate in ARCHITECTURE.md): everything runs on a hand-made test map.

## State (honest stages), 23 December
| Part | Files (Scripts/Game/Traffic, Assets/HardGraft/Traffic) | Stage |
|---|---|---|
| Vehicle library and bake | VehicleBake, VehicleLibrary, Vehicle.shader, Glow.shader, TrafficPreview | Baked, looked at; paint faults left (below) |
| Lanes, parking plan, simulation, test map, soak | TrafficNet, ParkingPlan, TrafficSim, TestTown, TrafficSoak | Older version landed; latest fixes are in Drafts/traffic: compiled, tested outside Unity only |
| Instanced drawing | CarRenderer | Compiled, never run |
| Parked cars in the world, traffic in the game, colliders | ParkedCars, TrafficSystem (drafts) | Written, not compiled |

Nothing here has been verified in Play Mode or joined to the game.

## Tests
Soak: 10 simulated minutes, 41+ cars, people crossing without looking, judged from outlines and wheels. It runs outside
Unity (`node Tools/traffic-soak/run.mjs 24 --drafts`; it refuses, or stops, while someone measures in Unity), about 2 s a run.
24 seeds, 4 simulated hours, 3,191 km: 2 collisions (both on the tight south-loop bend), 0 parked cars touched, 0 junction
conflicts, 0 people reached, 0.2 s off the road, 0 s on the wrong side; 9,747 give-way lines crossed, 3,294 waited (about
14 s), 19 made priority traffic brake hard; 36 cars taken away stuck; 588 went after waiting 30 s without priority.
Distributor bend: closest pass 0.10 m. Cause: oncoming cars kept in only once level with the parked cars. Putting that back
(12 seeds) brings touches there back in 7 runs of 12. The separate rule for wide pairs made no measurable difference.

## Findings
- 18 vehicle models, each ONE welded mesh, 5-40k triangles, wheels not separate. The bake cuts wheels out by geometry,
  closes the arches, finds the paint, adds plates, makes levels with Unity's MeshLodUtility. 13 used; left out: American
  van, burnt-out car, car on bricks, robot, hatchback with white-painted windows, duplicate SUV.
- Library bus is a midibus, 2.55 x 7.5 x 2.5 m (body kit hatch 1e1jsi75 is kept rare: 0.4% parked, 0.6% driving).
- The original has no moving traffic and no running-over: cars are scenery and "search the car" containers; travel by car
  or cab is a menu; bikes are scenery. So cars here always stop, and never hurt anyone.
- Static cars in today's world come from BrackDressing / StreetFeatures / StreetBuilder (roles prop.car, prop.van).

## Decisions and sources
- Car following: IDM, Treiber/Hennecke/Helbing 2000; parameter ranges https://traffic-simulation.de/info/info_IDM.html
- Highway Code (gov.uk): 103, 182 signals; 163 parked cars on your side: give way; 170, 172, 174, 180, 185 junctions;
  195 zebras; 239, 240, 243 (10 m from junctions), 244 pavement parking, 248, 250 facing at night.
- Critical gap is our own estimate (3.2 s, plus the time really needed to clear). US HCM base values found: follow-up
  2.2-4.0 s; no UK figures found. Not a sourced number.
- Colours: black 20.3%, black+grey+blue 55.5% (SMMT Motorparc 2025, from search results); the rest is estimated.
- Plates: N?yy ???, with an I or Q in the last three letters. Sources agree I and Q aren't issued there, so none is real.

## Since then (23 December, later)
- Who goes is now decided before entering single file: a car goes in only if it can stand clear at the far end, counting
  everyone ahead who will stop there too; nobody gives way to a car that couldn't get out. 24 seeds: 0 collisions, 0 parked
  cars touched, 0 conflicts, 0 people reached; waits over a minute 18 (were 156), removed as stuck 3 (were 36). Aim: 0 and 0.
- Written, not run yet: drivers let someone in who has stood 12 s at their line; people standing still behind the kerb
  no longer hold a car (standoff traced by Dept 6: car and pedestrian each waiting for the other).
- Plot.driveSide (drafted in WorldContracts): the plan says which side the drive is on; ParkingPlan's old rule is only a fallback.

## Problems / requests
- Dept 4: ParkingPlan.bays gives car-park bay positions to paint.

- Jams: some seeds still lock up for a while (worst: 58 waits over a minute, 10 cars taken away).
- Paint: grey patches on the red hatchback, an unpainted band along the people carrier, a two-tone coupe, a line through the
  crossover's front plate. A window-line change is in VehicleBake but has not been baked.
- Before the next bake: check what mesh.triangles returns on a mesh with a LOD chain (Dept 4 is adding them).

## Next
Land the drafts and repeat the soak in Unity, eye-level picture, south-loop bend, jams, then the parked-car layer and the
game system with colliders, on the test map only.
