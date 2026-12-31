# Vehicles: handover

**Paused on 31 December 2026 by Leeko. Not cancelled.** Nothing here is to be deleted or rewritten to suit other work. Briefs: `Docs/prompts/vehicle-realism.md`, `vehicle-customisation.md`, `vehicle-fleet.md`. Fleet list: `FLEET.md`.

## Two systems, not joined yet

**1. The traffic in the game now.** It works and stays as it is.

| Part | File, in `Assets/HardGraft/Scripts/Game` | Job |
|---|---|---|
| Baking | `Traffic/VehicleBake.cs` | Turns one-piece models into cars: cuts out wheels, finds paint, adds plates, makes LODs. Hard Graft > Traffic > Bake vehicles |
| Library | `Traffic/VehicleLibrary.cs` | Each baked vehicle: body, wheel, axles, lamps, plates. `Pack` stores a 7-letter plate |
| Drawing | `Traffic/CarRenderer.cs`, `Assets/HardGraft/Traffic/Vehicle.shader` | Draws every car together; paint, plate, wheels and lamps per car |
| Driving | `Traffic/TrafficSim.cs`, `TrafficNet.cs`, `TrafficSystem.cs` | Traffic on the map's lanes, 30 steps a second |
| Parked | `Traffic/ParkingPlan.cs`, `Town/TownCars.cs` | Where cars stand and when. Drawn within 220 m |

**2. The new cars, made in Blender.** Only Car 1, the family hatchback, exists. It has never been in Unity.

## How Car 1 is made

All in `Tools/Vehicles/workshop` (Python, numpy, scipy, shapely; `bpy` for pictures).

1. `hatch_body.py` measures the shape, and every panel is pressed onto that one surface (`press.py`).
2. `hatch_fit.py` adds glass, lamps and trim; `hatch_inside.py` and `upholstery.py` the cabin; `hatch_boot.py` the boot and roof lining; `hatch_doors.py` the doorways and door insides; `engine.py` the engine bay.
3. `rims.py` makes seven wheel designs at any size. `mods.py` makes exhausts, spoilers and body kits.
4. `screens.py` draws the dials and sat nav from the game's own map (`brack.py`). `symbols.py` draws the switch markings.
5. `python3 make_hatch.py` builds everything into `/tmp/parts.npz` in about 7 minutes.
6. `python3 look.py views samples paint` takes pictures. `OPEN=1` opens the doors, `LIT=DRL,HEAD,TAIL` lights the lamps.
7. In Blender, `assemble.py` and `finish.py` load `hatch_parts.npz` with materials and lights.

Parts are separate, named, and hinged at their real pivots. Fixing points have the same names on every car, so mods fit any of them. Axes: x right, y up, z forward, in metres. The driver sits at x +0.37.

## Where Car 1 stands

| Item | State |
|---|---|
| Body, cabin, boot, roof lining, engine bay | Built and looked at |
| Doorways, middle pillar, sills, seals, latches, door thickness | Built 27 Dec after Leeko found a panel across them. Looked at once |
| Front pillars | Redrawn: 49 mm at the roof, 98 mm at the bonnet. Looked at |
| Seat belts on the pillar, dash ends, rear latch | Fixed in the saved model. **Not looked at** |
| Rear lamps, amber indicator, number plate lamps | Looked at, good |
| Headlights | Beam and lamps looked at, good. Front indicators not looked at |
| Cabin lights, lit switches, sat nav and radio screen in the car | Made. **Not looked at in the car** |
| Under the boot floor; most wheels, exhausts and kits on the car | **Not looked at** |
| `Blender/vehicles.blend` | Older than `hatch_parts.npz`: load the parts again |
| Leeko's approval | **Not given.** No car goes in the game without it |

## Still to be built

- Export to Unity, LODs, and a car assembled from its configuration.
- `Tools/Vehicles/unity-pending/VehicleCustomisation.cs`: configurations, prices, try-on and undo, plates, saving under "garage". Never compiled. Move it into Assets only when it's worked on.
- Player driving: none in this copy. Engine sounds: no recordings.
- Mod names and prices should start from the original game's `carMods.ts` (see `CANON.md`).

## To carry on

Run `make_hatch.py`, look at everything marked "not looked at", compare with `Reference/family-hatch`, then show Leeko. After his yes: Unity, then the fleet in his order, Golf Mk5 type first.
