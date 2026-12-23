# What depends on what

One owner each. Don't add a second.

| Job | Owner | Used by |
|---|---|---|
| Reading keys, mouse, pad | `PlayerInput` | `FightWorld`, `CameraRig`, `Hud`, `HotbarSystem`, `AreaRuntime` |
| The cursor, and who has the mouse | `Core/ControlMode` | `PlayerInput` (each frame), `Hud` (when a screen opens or closes) |
| Screens over the game | `Hud` (`UI/HudScreens.cs`), a stack | every system that opens a `GameScreen` |
| Menu keys and HUD buttons | `GameSystems.Action`: `CoreScreens`, then `CrimeSystem` (bail), `MainMenu` (quit), `CameraRig` (zoom), `AreaRuntime` (save) | `PlayerInput`, `Hud` |
| Hour, sun, sky, fog, lamps, lit windows | `DaylightSystem` | `StreetLamp`, `BlockFront` |
| Colour and exposure | `Brack_Slice_Post.asset`, one global volume | the one camera |
| Where streets go | `BrackWorld` with `brack.json` | `StreetBuilder`, `AreaRuntime` |
| What a street is made of | `StreetBuilder`, `StreetFeatures` | `BrackWorld` |
| Where people walk | `Pedestrians` on `Walkway` | `MoverField` |
| Saves | `SaveStore` through `GameSession` | everything |

Read outside `PlayerInput`: `BankScreens` (cash machine digits), and `HudScreens` when no `PlayerInput` exists.

Found in the scene: 1 camera, 1 audio listener, 1 UI document, no EventSystem (UI Toolkit needs none), no missing
scripts, no broken shaders, no empty material slots. No second player controller, input reader or cursor owner is left.

Built but not joined to the game: traffic, the doubled fight simulation, the town redesign plan.
