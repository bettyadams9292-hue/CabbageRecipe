# Hard Graft houses: quality log

One house at a time. A house is approved only after it has been inspected from every side, scored 9/10 or better in every
category, exported, and the exported file has been inspected. Anything that could not be inspected is marked "unverified".

**The 20 houses** are the residential rows of BUILDINGS_WANTED.md: 1 to 17, then 27, 28 and 29 (as Houses 18, 19 and 20).
The town buildings (rows 18 to 26) wait until these are done.

**Earlier results:** the first pass (sloyd-buildings-log.md) was judged to a lower standard. None of those models counts as
approved, including CouncilSemi1920s, which was marked "usable". They are kept in Sloyd for comparison.

## House 01: Semi1930sBay

- **Type:** pair of 1930s semis, shared hipped roof, two-storey curved bays, 13.2 x 8.5 x 8.5 m
- **Original generation:** vym0km19 (rejected: gabled, single-storey bays, chimneys at the ends)
- **Status:** approved in Sloyd (round 15); export unverified

| Round | Id | Defects found | Change made |
|---|---|---|---|
| Reference | fm3hbhmf (picture) | none | New route: approve a picture first, then turn it into 3D. Hipped roof, two-storey bow bays, arched porches, central chimney all correct |
| 1 | gmfl076f | 9,836 tris, 4k. Front, roof shape and proportions good. FAILS on: rear wall completely blank (no windows or doors); cream render fades into brick on the left side; ragged steps under the doors; chimney pots merged into a lump; brick on the back and sides smoother than on the front | First 3D version from the picture |
| 2 | rwee68xf | REJECTED (kept in Sloyd). Better: crisp windows on every side, separate chimney pots. Worse: no front doors, middle front window lost, back doors on the side walls, cream patches on one side, footprint nearly square instead of 13.2 x 8.5 | Edit Model on gmfl076f, rear openings sketched to scale, then Make 3D. **Lesson: Make 3D rebuilds the whole model, it is not a local fix.** Round 1 stays the best version |
| 3 | "SuburbanHouse - rear windows and back doors" (in agent chat piqy162f) | 10,823 tris, 27 parts. Rear wall now correct: 6 casements with sills and lintels, 2 half-glazed green doors, real recesses; front unchanged. STILL FAILS on: render fading into brick on one side wall; ragged front steps; lumpy chimney pots; 27 separate parts | Sloyd "Fix with Agent": local Blender operation on a copy of round 1, 0 AI credits, sizes given in metres |
| 4 | "SuburbanHouse - side wall, steps, chimney pots, finish" (agent chat) | 11,285 tris, 8 meshes. Steps, four chimney pots, scale and roof shape now right. FAILS on: patched side wall has a ragged cream strip under the eaves and visible patch edges; texture now reads 2048 instead of 4096; rear glass too light; brick on the plain walls smeary close up; greenish stain on the front roof slope below the chimney | Agent, 0 credits: side wall brick, two stone steps, four pots, 13.2 m scale, origin at ground centre |
| 5 | "SuburbanHouse - new brickwork, darker glass, roof stain fix" (agent chat) | EXPORT CHECKED in Blender: 13.2 x 8.37 m, origin and ground contact right, 11,803 tris, one object, all textures present. FAILS on: 12.05 m tall instead of 8.5; main maps 2048 (shrunk in round 4); triangular holes behind both front steps; torn seams at both rear corners; old brick strips round the side windows; ragged glass edges and specks on the bays | Agent, 0 credits: new brick on the three plain walls, darker glass, roof stain covered |
| 6 | "SuburbanHouse - height, steps, rear corners, side windows" (agent chat) | Agent measured 13.2 x 8.37 x 8.5 m, 11,979 tris, main maps 2048 (the brief asks for 2K). Proportions, side windows, steps, brick scale now right. Still visible: ragged dark line under both front doors, torn specks in some bay panes, thin dark line on one rear corner | Agent, 0 credits: height x 0.705, solid steps, corners rebuilt, new side windows |
| 7 | "SuburbanHouse - door thresholds, bay glass, rear corner" (agent chat) | 13.2 x 8.37 x 8.5 m, 12,002 tris. Thresholds clean, rear corners welded, metallic 0. Still visible: bay panes keep ragged edges and one white tear | Agent, 0 credits: thresholds, corner weld, glass clean-up |
| 8 | "SuburbanHouse - new bay windows and front glazing" (agent chat) | 13.2 x 8.37 x 8.5 m, 13,121 tris, main maps 2048. Checked in Sloyd from front, both bays, all corners, above and underneath (base closed). All windows now crisp with leaded top lights. Only fault left: ragged bits of the old step beside the new thresholds | Agent, 0 credits: bay, small front and fanlight windows rebuilt |
| 9 | "SuburbanHouse - porch floor clean-up" (agent chat) | 13.2 x 8.37 x 8.5 m, 13,124 tris, 10 meshes, main maps 2048. Checked in Sloyd: front, rear, both sides, front three-quarter, porches: no visible defects found. FAILS on: 31% over the brief target of 10,000 triangles | Agent, 0 credits: old step remains deleted, flat stone porch floors |
| 10 | "SuburbanHouse - decimated to 10k triangles" (agent chat) | NOT USED: 12,654 tris despite its name, 10 materials, 10,706 open edges (seams split, so the reducer stalled). Not inspected | Agent, 0 credits: reduction without welding first |
| 11 | "SuburbanHouse - welded and decimated to 10k triangles" (agent chat) | REJECTED: 11,600 tris, but the green door has dark squiggles at the bottom, both doors have torn glass panes, and there is a pale patch on the right hip. Round 9 stays the best version | Agent, 0 credits: seams welded, then reduced |
| 12 | "SuburbanHouse - roof, doors and base rebuilt to 10k" (agent chat) | 13.2 x 8.37 x 8.5 m, 10,576 tris, 13 meshes. Checked in Sloyd from all sides and above: roof slopes and hips clean, no gaps seen. FAILS on: new front doors flat and pale, panels hardly show, no frame down the sides, scraps of the old frame beside them | Agent, 0 credits: roof slopes, doors and base rebuilt, hidden faces removed |
| 13 | "SuburbanHouse - front door sets finished" (agent chat) | 13.2 x 8.37 x 8.5 m, 10,946 tris, 14 materials. Checked in Sloyd from all sides: frames, panels and green door right. FAILS on: oak door bright orange with regular stripes; stone steps in front of the doors no longer visible | Agent, 0 credits: complete door sets built |
| 14 | "SuburbanHouse - oak door texture and front steps" (agent chat) | 13.2 x 8.37 x 8.5 m, lowest point 0, 10,970 tris, 15 materials. Checked in Sloyd from all sides and all four corners at eye level: doors, steps, windows, roof right. FAILS on: ragged dark crack down both rear corners (full height) and the lower front right corner | Agent, 0 credits: natural oak, two stone steps |
| 15 | "SuburbanHouse - brick corner pieces and material merge" (agent chat piqy162f) | 13.2 x 8.37 x 8.5 m, 11,050 tris, 5 materials, main maps 2048. Checked in Sloyd: front and all four corners at eye level. No visible defects found | Agent, 0 credits: brick corner pieces, 15 materials cut to 5 |

**House 01 status (2026-12-23): APPROVED in Sloyd, round 15.** Scores: architecture 9, geometry 9, materials 9, texture 9, windows and doors 9, roof 9, polish 9. Unity readiness: UNVERIFIED until the export check at final delivery. Known limits: 11,050 triangles, 10% over the 10,000 target (automatic reduction damaged the doors and roof); the viewer counts 44 non-manifold edges, to be looked at in the export check. Round 15 was checked from all sides, all four corners and underneath.


## House 02: Semi1930sGable

- **Type:** pair of 1930s semis, two mock-Tudor front gables over two-storey square bays, doors at the outer ends, chimney at each end, 13.2 wide x 8.8 high x 8.5 deep m
- **Earlier try:** mfivh2pu (rejected: single-storey bays, broken back)
- **Status:** in progress

| Round | Id | Defects found | Change made |
|---|---|---|---|
| Reference | rg3zw184 (picture) | none: matches the row | Picture first, 0 credits |
| 1 | gdf4m94h | Front very good (gables, bays, doors, chimneys right; 9,999 tris). Rear broken: open hole, upper floor overhangs, no ground-floor windows or back doors. Front window frames melted. | Image-to-3D, 10k, 4k, Private, 0 credits |
| 2 | "02 Semi1930sGable", chat tcmrqpwt | Agent rebuilt it cleanly: exact 13.2 x 8.8 x 8.5, 4,642 tris, 2 materials, proper rear, straight frames. But cartoon-like red brick and tile, thin white lines on walls and roof, cream frames, barge boards poke through the gutter. | Fix with Agent, one full request: rear wall and openings, front frames, door sets, flat roof and base, corners, chimneys, exact size, 0 credits |
| 3 | "02 Semi1930sGable v2" | Brick, frames and leaded lights very good, white lines gone, 4,816 tris, 5 materials. Colours too pale (RGB written as linear), roof blotchy, valley between gables untidy, rear lintels missing, end walls blank. | Realistic brick and tile from the first model, white lines, gables, colours, lintels, downpipes, 0 credits |
| 4 | "02 Semi1930sGable v3" | Colours correct (read back 112,56,42; viewer lighting makes them look paler, check in Unlit), valley, side windows, pipes good, 5,785 tris, 6 materials. Lintels look like battlements, too many dark bricks, back doors plain, white strip under an eave, brick slivers at bay corners. | sRGB colours, tiled roof with ridge tiles, tidy valley, rear lintels, side windows, light weathering, 0 credits |
| 5 | "02 Semi1930sGable v4" | 5,955 tris, 6 materials, 13.2 x 8.8 x 8.501. Lintels, corner posts, doors, eaves, four corners, base all good. Brick and tile too shiny (pale reflections), rear sills mixed white and stone, bricks plain close up. | Proper soldier-course lintels, calmer brick, panelled doors, black eaves, bay corner posts, stronger tile rows, 0 credits |
| 6 | "02 Semi1930sGable v5" | 5,955 tris, 6 materials, roughness read back correct, sills match, no shine, all four corners clean. No visible geometry fault. Brick and tile look drawn rather than photographic up close: texture 8, so not approved yet. | Surface finish only: roughness, brick and tile grain, matching sills, 0 credits |
| 7 | none made | Agent says its Blender operations cannot load an image as a texture, and image making in chat may cost credits. Nothing made or spent. | Tried a photographic brick image as the wall texture |
| 8 | "02 Semi1930sGable v6" | Realistic grain close up, but brick blotchy and orange-red, roof tones clump like camouflage from 15 m. Too strong; v5 still the best overall. | Detailed procedural brick and tile recipe (uneven edges, cloud, mottle, grain, pits, recessed mortar), 0 credits |
| 9 | "02 Semi1930sGable v7" (failed, ignore) | Timed out in Sloyd after about 16 minutes; nothing lost. | Same recipe at about half strength, each tile its own tone, 0 credits |
| 10 | "02 Semi1930sGable v7b" | Roof and clay surface now right, reads as real brick from the street. Every second horizontal mortar joint missing (came in with v6), pale line down one bay corner. | Lighter: correct the v6 images instead of rebuilding them, 0 credits |
| 11 | "02 Semi1930sGable v8" | Bond now correct (24 courses, 8 bricks). Bricks about a third of real size on the walls, clay grain smeared vertically, lintels too bright. | Mortar layout rebuilt: 24 courses, 8 bricks, joints counted, 0 credits |
| 12 | "02 Semi1930sGable v9" | Walls now right: correct bond at real size from all four corners. Left: lintel bricks a third too thin, pale line down one bay corner. | UVs set to one 1.8 m repeat, round grain, lintels matched to walls, 0 credits |
| 13 | "02 Semi1930sGable v10" | Agent reported both fixed, but lintels are now smooth bands with no bricks. The bay "line" is only the angled face seen edge-on catching studio light; its brick is complete. | Lintel UVs to 75 mm pitch, bay corner line fixed, 0 credits |
| 14 | "02 Semi1930sGable v11" | APPROVED IN SLOYD. 13.2 x 8.8 x 8.501 m, 7,251 tris, 5 materials. Lintels are real upright bricks, walls right from all sides, roof and base clean. | Lintels as 75 mm quads, one whole wall brick each; less shine on brick and tile, 0 credits |

**Delivery rule (user, 2026-12-23):** no downloads per model. Everything is polished and checked inside Sloyd. When the full list is finished: export all, categorise, zip 16 models to a zip. The exported-file check for each model happens then.
**Method notes (apply to every house):** picture first, then image-to-3D (10k tris, 4k, Private, Enhance Image off), then fix
each side with Edit Model by turning to face it and sketching the change. Multi-view would do all four sides at once but costs 20
credits a go and only 10 of 50 are left this month, so it is not used.

**Which Sloyd tool does what (learned on House 01):**
- *Edit Model then Make 3D*: rebuilds the whole model. The preview picture is good, the result can lose parts that were right.
- *Edit Texture*: hand brush, heal and smudge only. Fine for small stains, not for windows.
- *Fix with Agent*: local changes to the existing mesh, always on a copy, 0 AI credits. Attach the model, give sizes in metres, say what must not change. First choice for targeted fixes.
- *Always give the Agent the height as well as the width.* Sloyd models are often too tall; House 01 came out 42% too tall and the viewer does not show it. Ask it to report width, depth, height, triangles, texture sizes and open edges.
- *Agent copies can shrink textures.* Say "keep the 4096 maps" from the first edit.
- *Look close up at steps, corners and eaves.* Holes there do not show in the all-round views.
- *Rebuild windows, do not clean them.* Generated panes keep ragged edges however they are smoothed; newly built frames and glass come out clean first time. Ask for all windows, doors, steps and corners to be rebuilt in the first Agent round, with sizes, to save rounds.
- *Watch the triangle count from the start.* Rebuilt windows and doors add about 3,000. The brief's target is 10,000 for houses, so ask for the reduction in the same round.
- *Sizes in the brief are width x height x depth.*
- *Weld before reducing.* Sloyd meshes come with every texture seam split; ask for "merge by distance" first or the reduction stalls.
- *Save triangles by rebuilding, not reducing.* Decimating damaged the doors and a hip; replacing roof slopes and base with flat geometry saved 2,500 triangles and looked better.
- *Check all four corners at eye level, close up, before approving.* The corner cracks on House 01 could not be seen in the straight-on views and were wrongly passed in rounds 7 to 9.

**HOUSE 02 APPROVED IN SLOYD: "02 Semi1930sGable v11"** (Agent chat tcmrqpwt), 14 rounds, 0 credits.

- Scores (my own judgement from the Sloyd viewer): appearance 9, geometry 9, materials 9, texture 9, windows and doors 9, roof 9, polish 9. Unity readiness: unverified until the final export.
- Main faults fixed: mesh rebuilt flat and at size, brick colour and shine, missing bed joints, brick scale, lintels.
- Check at export: 303 non-manifold edges (reported on v4, not measured since), the pale look of angled brick in Unity light, ridge tiles have collapsed UVs so show plain colour, the less-shine setting may not carry over to Unity.
- The black patch under the house in the viewer is the viewer's shadow, not part of the model (checked from below).

**Lessons from House 02 (faster route):**
- A full first request makes the Agent rebuild the house as clean flat geometry at the exact size, under 5,000 triangles. That beats repairing the image-to-3D mesh piece by piece: keep the picture and first model as the design, then ask for a clean rebuild.
- The Agent cannot open another model's texture. Ask for brick and tile by size, bond and colour.
- State colours as "final sRGB pixel values in the saved base colour image, read them back", or everything comes out pale.
- State roughness in the first request (brick 0.92, tile 0.90, stone 0.90, frames 0.55, glass 0.12) and soldier-course lintels as whole bricks; both cost House 02 a round.
- Limitation: the Agent cannot put a photo texture on a model. If the built-up brick is not good enough, the alternative is one shared photographic brick and tile set applied in Blender at the final export.
- Texture maths must be light: ask for fast vectorised numpy, no pixel loops, no renders. A heavy recipe timed out after 16 minutes.
- Always zoom right in on a plain wall and check the brick bond: House 02 lost every second bed joint and it only showed close up. Ask the Agent to count the joints. Two jobs at most run at once, shared with Leeko.
- When the brick image changes, the UV scale must be set again: 24 courses = 1.8 m = 0.5556 UV units per metre. Check by counting courses against a window: 1.5 m = 20 courses.
- Lintels: build them as a row of 75 mm quads, each mapped to one whole brick of the wall texture turned upright. Never trust the report alone: open the model and look.

## House 03: CouncilSemi1920s

Target 13.2 x 8.2 x 7.5 m (width x height x depth). Plain flat front, no bays, gabled grey slate roof, flat concrete canopies,
red door on the right home and white on the left, doors at the outer ends.

| Round | Version | Result | What was done |
|---|---|---|---|
| Reference | picture `d0sh48w7` | Good: right type, slate, canopies, brick lintels, two stacks with two pots each | New picture, 0 credits |
| 1 | first model `uf5ukem2` | Design base only: right shape, slate, canopies, door colours; 9,998 tris; wavy frames, blank doors | Image-to-3D, 10k, 4k, Private, 0 credits |
| 2 | "03 CouncilSemi1920s A" | 13.2 x 8.2 x 7.5 m first time, 5,136 tris, 4 materials. Shape clean from the front and all four corners. Front doors are plain slabs; brick and slate still flat colour. | Agent rebuild, step A: geometry, openings, UVs, flat colours, 4 materials, 0 credits. Step B will be the textures |
| 3 | "03 CouncilSemi1920s B" | 5,768 tris. Bond, lintels, slate, panelled doors right first time. Left: 12 materials, slate zigzag on gable roof edges, blank back doors, brick a little orange. | Step B: brick, slate, roughness, brick lintels, panelled front doors, 0 credits |
| 4 | "03 CouncilSemi1920s C" | 5,804 tris, 4 materials. All four faults fixed; no visible fault found. | 4 materials, plain dark roof edges, back door panels, browner brick, 0 credits |

**HOUSE 03 APPROVED IN SLOYD** (chat `wblx1k9w`, version "03 CouncilSemi1920s C", 4 rounds, 0 credits)

- 13.2 x 8.2 x 7.5 m (W x H x D), 5,804 triangles, 4 materials (Brick, Slate, Glass, Details), 2048 textures. Figures reported by Sloyd; triangles, texture size and mesh count also read in the viewer.
- Checked by eye: front, four corners, brick close-up, roof from above, base from below.
- Scores: architecture 9, geometry 9, materials 9, texture 9, windows and doors 9, roof 9, overall polish 9. Unity readiness: unverified.
- Check at export: UV seam at the back-left corner (courses line up), non-manifold edges (not measured), roughness and specular in Unity.

## House 04: TynesideFlats

Target 6.4 x 8.6 x 8.5 m (width x height x depth). One mid-terrace piece: blank flat party walls so copies join in a row,
one stone bay downstairs on the left, black and dark green doors side by side, two sash windows upstairs, half-width two-storey back offshoot.

| Round | Version | Result | What was done |
|---|---|---|---|
| Reference | picture `ewma05wv` | Good: twin doors with fanlights, stone bay, blank side wall, stack with four pots | New picture, 0 credits. Old first try `elekvylj` stays rejected |
| 1 | first model `kuo3ec0s` | Design base only: right form, canted stone bay, twin doors, fanlights; 9,988 tris; soft shapes | Image-to-3D, 10k, 4k, Private, 0 credits |
| 2 | "04 TynesideFlats A" (chat `ajmofjw1`) | 6.4 x 8.6 x 8.5 m first time, 1,879 tris, 4 materials. Shape right from every side, side walls blank and flush. Faults: flat front doors, flat sashes, pale glass, crowded offshoot windows, brick tone changing mid-brick | Agent rebuild, step A: geometry, flush blank party walls, openings, flat colours, 0 credits |
| 3 | "04 TynesideFlats B" | 2,467 tris, 4 materials; bond, slate, glass colour right. Faults: door panels still missing, glass far behind frame with brick between, brick flicker in offshoot lintels, brown ridge, pale gutter tops, back door against downpipe, 116 open edges | Step B: textures, door panels, sashes with depth, dark glass, offshoot windows moved, 0 credits |
| 4 | "04 TynesideFlats C" | 3,877 tris. Panels, windows, ridge, lintels, gutters, back door gap all fixed (the report wrongly said the panels were missing). Left: offshoot side window lintel runs into the gutter, pale wedge under that roof edge. Mesh still has 193 boundary and 271 non-manifold edges, no gap seen | Geometry fixes for all of the above, 0 credits |
| 5 | "04 TynesideFlats D" | 3,913 tris, 4 materials. Both faults fixed; no visible fault found | Offshoot window lowered, dark fascia and soffit, 0 credits |

**HOUSE 04 APPROVED IN SLOYD** (chat `ajmofjw1`, version "04 TynesideFlats D", 5 rounds, 0 credits)

- 6.4 x 8.6 x 8.5 m (W x H x D), 3,913 triangles, 4 materials (Brick, Slate, Glass, Details), 2048 textures. Size reported by Sloyd; triangles, texture size and mesh count also read in the viewer.
- Checked by eye: front, four corners, offshoot side, roof from above, base from below. Brick bond, one tone per brick, sash and glass checked close up on step D. Front door panels seen at corner distance only.
- Scores: architecture 9, geometry 9, materials 9, texture 9, windows and doors 9, roof 9, overall polish 9. Unity readiness: unverified.
- Check at export: open edges (step C reported 193 boundary and 271 non-manifold; not measured again on D), copies joining in a row, roughness and specular in Unity.
