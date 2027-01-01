# House security: what's in the world, and what's left for Derek

Leeko, 1 January 2027. The world side is made. **What the police do about it is yours, and nothing below is wired to your systems yet.** Nothing here edits your files.

## What the world does already

Every home has a security level worked out from how well off it is (`Security.Of(property)` in `Assets/HardGraft/Scripts/Game/Town/Security.cs`). Roughly:

| Well off | Working alarm | Cameras | Box on the wall with nothing in it |
|---|---|---|---|
| 1 | never | never | 1 in 20 |
| 2 | 1 in 14 | 1 in 50, one camera | 1 in 8 |
| 3 | 4 in 10 | 1 in 7, one camera | 1 in 5 |
| 4 | 17 in 20 | half, two or three | the odd one |
| 5 | always | nearly always, three or four | never |

- **You can see it from the street:** bell box, cameras, video doorbell, floodlight, warning plate. Some bell boxes are dummies.
- **Indoors:** a keypad in the hall, sensors high in the corners, a contact on the front door, and a camera recorder hidden in a bedroom, front room or dining room. The top houses have a little screen beside it.
- **The alarm sets itself** at night (23:00 to 06:00) and in working hours when they're out. About 1 day in 8 they forget.
- **Opening any outside door** of a house with its alarm set starts the keypad beeping (30 seconds, lamp only: no sound yet). Then the bell rings and its strobe flashes for 20 minutes. Conservatory doors count as the house's.
- **Cameras** know if they can see the player: distance, angle, and nothing solid in the way.
- **The recorder:** E pulls the hard drive out, the model changes to an empty bay, and whatever was filmed goes with it.
- If he was filmed, the house was broken into, and he gets 60 m away for 3 minutes **with the drive still in it**, the `Footage` event fires once.

## What to listen to

```csharp
using HardGraft.Game.TownPlan;

Security.Breached   += (plot, how) => { };  // alarm was set and a door (or window) opened; the 30 seconds start
Security.Rang       += plot => { };         // the bell's going: raise police activity here
Security.Stopped    += plot => { };         // code typed in, or it rang itself out
Security.Filmed     += plot => { };         // he's on camera, once a visit
Security.DriveTaken += plot => { };         // recorder emptied: no evidence. A drive item could go in the bag here
Security.Footage    += plot => { };         // he got away but the drive didn't: wanted level, a knock on the door later
Security.Ours        = plot => false;       // return true for a house the player owns, so his own door never sets it off
```

They're cleared every time play starts, so subscribe when your system starts up.

## What to call

- `Security.Code(plot, 1234)`: true if it's right, and the alarm stops. The right one is `Security.At(plot).kit.code`. Some are birth years, 1234, 2580 or 0000, so clues about the house could give them away.
- `Security.Breach(plot, "window")`: call this when a window's smashed or climbed through.
- `Security.At(plot)`: the alarm's stage, whether he's been filmed, whether the drive's still in.
- `Security.EyesOf(plot)` and `Security.Sees(eye, feet)`: where the cameras point, for smashing them or a cone on the map.
- Times to tune: `EntrySeconds`, `BellSeconds`, `GoneMetres`, `FootageSeconds`.

## Left for you

1. Typing the code: the keypad only says it wants four figures.
2. Police activity, and being caught later from footage.
3. Sounds: keypad beeps, bell, a camera's motor.
4. Smashing a camera or a bell box, cutting the phone line, foam in the bell.
5. Saving it: states last until the game's closed.
6. Multiplayer: states are on each machine. Breach, Code and Take want sending to everybody.

The models are `sec_*` and `home.sec_*` in `Resources/Plant`; the drive by itself is `home.sec_drive`.
