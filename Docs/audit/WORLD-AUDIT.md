# World audit and plan

31 December 2026, for `Docs/prompts/world-transformation.md`. Figures come from the project's own tests on Leeko's PC (Ryzen 5 3600, RTX 3060, 16 GB). "Not checked" means exactly that.

## 1. The big correction: the game is on URP, not HDRP

The brief says HDRP. The project uses URP 17.7 (Forward+) and has no HDRP package. Every shader in the world is written for URP: ground, buildings, windows, shopfronts, water, trees, weather, cars. Moving would mean rewriting them all and checking every material, and HDRP asks more of the graphics card. **Recommendation: stay on URP** and reach the same standard there. This is Leeko's decision.

## 2. White screens: cause found

- **What it looks like:** white patches across wet roads, moving as you turn. Repeated on the estate and High Street in sun after rain.
- **Cause:** 200 to 500 pixels in every view had no valid colour (NaN), in all five streets tested and every light. On wet roads, the reflection reads the last picture back, blurs those pixels over a wide area, and its limit turned them into the brightest value allowed.
- **Also:** the camera's own protection against such pixels was off, and there was no edge smoothing.
- **Changed:** surfaces no longer make such pixels when a model has a bad normal; the kept picture drops them; the reflection's ceiling is lower; the camera's protection and edge smoothing are on.
- **State: see PROGRESS.md for whether the repeat test has passed.** Which models have the bad normals is still to be listed.

## 3. What each area is like

| Area | What's there | What's wrong |
|---|---|---|
| Building the world | 308 streets from saved data, the same every time | Sound. Keep |
| Streaming | 64 m squares, about 25 layers, each with its own distance (64 to 380 m), a little work per frame | Exists and works. Crashes after leaving the start: **not reproduced yet**. No Unity crash in the last two logs |
| Memory | 8.4 GB on a walk on 26 Dec, down from 10.8 | Too much for a 16 GB PC with anything else open. The likeliest cause of crashes, not proved |
| Speed | 77 to 88 frames a second in four streets | 9,000 to 13,000 draw calls and 21 to 31 million triangles a view. Too heavy for weaker PCs |
| Hills | Whole-town height map; ground, walls and hedges bend, houses stand level on footings | Retaining walls, drives and steep garden edges need a close look on foot |
| Ground | Photographed surfaces, blended wear, potholes, puddles, leaves, moss, by district | The strongest part of the world. Patch edges can look cut out |
| Buildings | About 85 measured models plus older ones; whole windows; own shopfronts | Offices `xxjwcyov` still have the old moulded front. Some fascias are blank. Smooth, melted edges on some AI-made models |
| Signs | A brand or trade for each business | Boards were put across rows and flats that shouldn't have one. Changed 31 Dec, not looked at yet |
| Plants | Wind, autumn, clustering, by district | Trees are few in terraces |
| Water | River, canal, burn, ponds, own shader | No bed, weed or underwater view. No floating |
| Districts | 24, eight kinds | The kinds differ; districts of one kind look alike |

## 4. Order of work

1. Finish the white-screen repair and prove it. List the models with bad normals and mend them.
2. Crash hunt: travel the whole map with memory recorded, then cut memory to under 6 GB.
3. Signs, blank fascias and the old office fronts, street by street.
4. Hills on foot: walls, drives, steps, gardens.
5. District identity: each of the 24 gets its own mix.
6. Water: bed, edges, underwater.
7. Draw calls and triangles: merge distant blocks, lighter far models.
8. The seven benchmark scenes after every step.

No extra agents are needed yet: each step changes shared files, so one pair of hands is safer.
