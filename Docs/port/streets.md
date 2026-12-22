# Streets stream (Scripts/Game/Streets/**, Tools/Assets/doors.txt, Tools/Export/exportBrands.mts)

## Done
- StreetBuilder builds one side of a game street (near or far) from LevelData + HGAssetLibrary, following
  city/street.ts planStreet: pavement, kerb, double yellows, frontage kind by kind, lamps, trees, props, colliders.
- Door table: `Tools/Assets/doors.txt` (copy in `Resources/Data/doors.txt`, read by `DoorTable.cs`): every usable
  facade.*/building.* model's own street doors (x, width, height in its normalised front frame; d/s/e/g kinds),
  measured from orthographic front renders with a 0.5 m grid (scratchpad/streets/doors_*.png). Holed door parts
  (g20husr3, 8g8hgrhq) are marked and never used.
- Doors (StreetDoors.cs): FillWithDoors picks, mirrors and slides the building that takes each door exit so ITS
  OWN door stands on the exit's x, and fills the rest of the run round it (row model kept for terraces). Only a
  building with no door of its own (sheds, door-less towers) gets a door part, set into its wall with a frame and
  a step. Every way in gets a lit lantern over it (the game's lit doorway).
- Features (StreetFeatures.cs): containers with no prop standing for them (by kind), market stalls (built), cash
  hatch station, ATM set into the wall, bank front, level gates (`gate <id>`), subway steps (LevelView
  subwayEntrance), the lock-up (`lockup`, door on `lockup pivot`).
- Ground: `StreetGround` statics let the town drop in its tarmac/flag/kerb materials and set the kerb upstand
  (default 12 cm over roadY −0.08). Side-road mouths: the pavement stops square and the kerb returns into the
  side road; back-lane mouths keep the pavement running over a dropped kerb.

## Checking
- Edit-mode RunCommand builds streets into a temp object and renders PNGs to scratchpad/streets/.

## Next / open
- Shop interiors behind glass (library shop models' windows are opaque).
- The subway well needs a hole in BrackWorld's ground behind the building line to be seen down into.
