# Asset library tables

`Assets/HardGraft/Scripts/Editor/AssetLibraryImporter.cs` reads these to build `Assets/HardGraft/Resources/HGAssetLibrary.asset`
(menu **Hard Graft/Assets/Rebuild Library**; **Import World Categories** / **Import Everything** bring the FBX in from
`Desktop/HardGraft/HARD_GRAFT_ASSETS` first, skipping what is already imported).

- `roles.txt`: one rule a line, `category|regex on the catalogue name|role|dim|metres|also-roles|off:note`. First match wins.
  `dim` is the reference measure the model is scaled by: `height` (y), `width` (x, across the front), `depth` (z),
  `long` (larger of x and z), `max`. `also-roles` adds the same model under more roles (a car is `prop.car` and `vehicle.car`).
  No `|` inside a regex (it is the separator): write one alternative a line.
- `overrides.txt`: per-model fixes from the contact sheets, `sloyd_id|yaw|role|dim|metres|usable(yes/no)|note`; blank = keep.
  Yaw turns the model so its front (front door, shopfront, bonnet, bench seat, lamp arm) looks down +Z.

Import: each model goes to `Assets/HardGraft/Library/<group>/<category>/<zip>/<id>_<name>/` with its embedded textures
written to `Textures/` beside it. Materials are rebuilt as URP Lit from the FBX material description: base colour + normal
map, metallic 0, smoothness 0.15 (buildings, parts, fences, gardens, nature) / 0.25 (street furniture) / 0.45 (vehicles) /
0.3 (the rest), no emission. Textures are capped at 2048 (buildings) / 1024 (everything else); `*normal*` import as normal
maps, metallic/roughness maps linear.
