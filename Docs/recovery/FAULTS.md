# Fault register

Recovery of 23 December 2026. Before: `Logs/recovery/before`, `before2`. After: `Logs/recovery/final2` (101 passed, 2 failed: F14 and F15).
Checkpoint before any repair: commit `62cdeab`, tag `recovery-start`.

Repeat the tests: with Unity out of Play Mode, call
`HardGraft.Game.Validation.RecoveryCheck.Run(folder, "input,people,light,hours,layout")` (input first).
It plays the game with its own keyboard, mouse and test saves, and writes `report.txt` and pictures to the folder.

"Confirmed" = seen in the running game and gone after the repair. "Suspected" = not proven.

| ID | System | Symptom, and how to see it | Cause | Where | Severity | Repair | Checked by | Status |
|---|---|---|---|---|---|---|---|---|
| F1 | Input, screens | P, B, I, M, Tab, H, G, the HUD's bag and phone buttons, and 7 menu lines did nothing | Confirmed: nothing answered those actions; the screens were never ported | `Shell/CoreScreens.cs` | Critical | One owner for them all. Plain working screens | input | Fixed (the screens are plain: see L1) |
| F2 | Mouse | The mouse couldn't be freed in play, so the HUD couldn't be clicked | Confirmed: the cursor was set in three places, none for this | `Core/ControlMode.cs` | Critical | One cursor manager. Hold Left Alt to free the mouse; the camera keeps still | input | Fixed |
| F3 | Input | A key pressed in a menu went off when it closed | Confirmed: presses kept being stored while paused | `PlayerInput.cs` | High | Nothing is stored while a screen is up | input | Fixed |
| F4 | Screens | Moves and Controls threw an error on opening | Confirmed: asked to scroll to a button outside the scrolling part | `UI/HudScreens.cs` | Medium | Scrolls only to what's inside | input | Fixed |
| F5 | Input | Heavy kick answered 4 of 5 presses | Not a fault: the game refuses a heavy when you're out of stamina, as on the web | `Sim/Fighter.cs` | none | The test rests the fighter between presses | input | Closed |
| F6 | People | Someone crossing a road slid over sideways, about 91 degrees off, not walking | Confirmed: their last position was overwritten in the same step, so they looked stood still | `People/Pedestrians.cs` | High | Position kept once | people | Fixed |
| F7 | Rendering | Flat, washed colour | Confirmed: the post profile was empty; the web uses ACES | `Scenes/Brack_Slice_Post.asset` | High | ACES, exposure +0.7 | light | Fixed |
| F8 | Rendering | Grey land to the horizon | Confirmed: the base ground was one flat grey colour | `BrackWorld.cs` | High | The project's own grass | light | Fixed |
| F9 | Rendering | Blank grey boxes standing as flats | Confirmed: `PlainBlock` when no model fits | `Streets/BlockFront.cs` | High | Brick and windows, painted in code | light | Fixed |
| F10 | Rendering | Shade near black by day | Confirmed: sky light about half the web's | `Scenes/Brack.unity` | High | Raised to the web's proportion; rooms kept as they were | light, hours | Improved |
| F11 | Rendering | Street lamps never lit; night near black | Confirmed: nothing used the clock's lamp value | `Streets/StreetLamp.cs`, `Core/GameClock.cs` | High | Heads glow, the six nearest light the ground | hours | Fixed |
| F12 | Layout | You arrived in the middle of the road | Confirmed | `BrackWorld.OffRoad` | High | Moved to the nearest clear pavement | layout | Fixed, 54 of 54 streets |
| F13 | Layout | Bins, bollards, cars and shelters in junctions | Confirmed: furniture follows the web's plan, which has no side roads | `BrackWorld.ClearOtherRoads` | High | Taken away when a street is laid | layout | Fixed, 187 things |
| F14 | Layout | 16 fronts and buildings stand on crossing roads | Confirmed: the street sits over a junction | town plan data | High | Move the street or the junction. Needs the approved 2D plan | layout | OPEN, needs rebuild |
| F15 | Layout | Parked vehicles and containers fill the pavement for 1 to 4 m on 7 streets | Confirmed | level data | Medium | Narrow or move them | layout | OPEN, repairable |
| F16 | People | On the second Play in a row, hair, hands and shoes were magenta | Confirmed: a cache kept materials Unity had destroyed. Hidden before, as each run followed a recompile | `Look/LookMaterials.cs` | High | Cache emptied at each start; every other cache checked | two plays with no recompile | Fixed |
| F17 | People | Once, on the estate, almost nobody moved for the 8 seconds measured (`final`) | Not known. Seen in the same run as F16; not seen in the two runs after | not known | Medium | none | people | WATCH |
| F18 | Rooms | Sky shows above the walls at home and the room is very dark (39% near black) | Not looked into. Seen in `final2/light-room.jpg` | not known | Medium | none | light | OPEN |


F14, by street: city 2 bank fronts; mill_lane 1; canal_towpath 1; t1d1 2; t2d1 2; t3d2 2; t4d1 2; t6d1 2; t6d2 2.
F15: chandlers_lane, t1d1, t1d4, t2d2, t3d4, t4d2, t5d1.

## Known limits

- L1: not ported from the web game: the phone's messages, jobs, cabs, CaliStore and GraftWiki; crew hiring and orders;
  the training ground; tutorials; changing save slot and backups; the character creator from the menu; sound.
- L2: lit windows at night only on the new brick blocks. The house models have their windows painted into one picture.
- L3: not tested: gamepad, touch, hover and pressed looks, parks and curved paths, a built (not editor) game.
- L4: the camera indoors fails its own test (known before the recovery). Speed was not measured again.
- L5: people's trouser hems and shoulders show small gaps.
- L6: there are no vehicles to drive in either game, so there is no vehicle control mode.
