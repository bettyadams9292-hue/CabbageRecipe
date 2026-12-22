# 7 Vehicles, parking and traffic

**Objective.** Cars parked and driving as in a north-eastern English town, for any ITownMap. Nothing goes into the real map
until the user approves the 2D plan (gate in ARCHITECTURE.md): everything runs on a hand-made test map.

## State (honest stages)
| Part | Files (Scripts/Game/Traffic, Assets/HardGraft/Traffic) | Stage |
|---|---|---|
| Vehicle library and bake | VehicleBake, VehicleLibrary, Vehicle.shader, Glow.shader, TrafficPreview | see "Results" |
| Lanes ready to drive | TrafficNet | Compiled |
| Where cars park, by hour | ParkingPlan | Compiled |
| Instanced drawing | CarRenderer | Compiled |
| Moving traffic | TrafficSim (in Drafts/traffic) | Compiled |
| Test map, soak, layer, game system | TestTown, TrafficSoak, ParkedCars, TrafficSystem | not written yet |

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

## Problems / requests
- Which side of a plot is the drive on? ParkingPlan.DriveSide guesses by plot index: needs agreeing with Depts 2, 3, 4.
- Dept 4: ParkingPlan.bays gives car-park bay positions to paint.

## Next
Test map, soak test, parked-car layer, game system, then pictures and Play Mode.
