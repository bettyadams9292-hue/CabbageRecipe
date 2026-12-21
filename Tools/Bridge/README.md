# The asset bridge

Hard Graft's look is made by the web game's own code: the city and Polyfork kits (`kit.bin`), the MakeHuman people
(`body.bin` and the clothing proxies), the code-built props, and the shopfronts, signs and posters drawn on canvases.
Rather than remake any of it, the bridge runs the web game in a browser and exports what it builds to glTF, which
Unity imports with glTFast. The web game's repo is not changed.

## Start it

From this repo (the app's preview uses `.claude/launch.json`, name `hardgraft-bridge`):

    node C:/Users/Derek/Desktop/HardGraft/street-fight-uk/node_modules/vite/bin/vite.js --config Tools/Bridge/vite.bridge.config.mjs

Set `HARD_GRAFT_WEB` to the web game's folder if it isn't the Desktop clone. The web game needs `npm install` once.
The server listens on http://127.0.0.1:5199 only.

## Export

Open `http://localhost:5199/?shot=area&id=<area id>` and, in the page's console:

    await __bridge.exportArea()     // Assets/HardGraft/Imported/Areas/<id>/<id>.glb and level.json
    await __bridge.exportPeople()   // Assets/HardGraft/Imported/People/<id>/<name>_<n>.glb and .json

Every area, in the background (progress on `__bridgeProgress`):

    const { LEVELS } = await import('/src/world/levels.ts');
    __bridge.exportAll(Object.keys(LEVELS));            // add { people: true } for who's standing there too

`Imported/` is generated (about 1.5 GB) and kept out of git: re-export after the web game changes.

## What comes over

- **Areas**: everything `LevelView` draws for the area (buildings, shopfronts with their brand art, props, lights'
  fittings), textures embedded as PNG, plus the area's `LevelDef` (exits, encounters, stations, pickups) as JSON.
  Parked cars faded by the side-on camera are put back solid first. Every area material is saved double-sided
  (`doubleSided.mjs`): the side-on game never shows the back of a facade, the open world does. For areas exported
  before that, run `node Tools/Bridge/doubleSided.mjs` once and let Unity reimport.
- **People**: each person's `CharacterRig` at rest: the animator's 13 joints (hips, spine, head, shoulders, elbows,
  hips, knees, feet) and the 67-bone MakeHuman skeleton under them, with every skinned part (body, clothes, hair,
  eyes) and the numbers the animator needs (`metrics`, `hipsRest`).

glTF is right-handed and Unity left-handed: glTFast mirrors x on import, so a street's x runs the other way in Unity.
