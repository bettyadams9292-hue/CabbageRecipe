# Batch 1 redo notes

Companion to `redo-queue-batch1.tsv`. The queue has 87 generation lines replacing 73 old models: 15 logged "wrong" and 58 "usable" with a real defect. Every line has a prompt. This file lists the rows I recommend **not** regenerating, or regenerating only as a fallback.

## Skipped: keep as is (usable, only a small fix needed in game)

| N | Asset | Old id | Why it is fine |
|---|---|---|---|
| 46 | Bathroom shelf | p4c4ymif | Right object and materials. It is only a bit tall and slim, so scale it to 0.75 x 1.0 m in game. |
| 107 | Bread | 89m8y2ur | A good crusty loaf. The listed size (0.44 x 0.04 x 0.37 m) is a typo, so scale it to about 0.25 m long. |
| 118 | Fish | dkrwjmmd | A good trout. It only needs rotating to lie flat. |
| 120 | Leek | 5klr7qs8 | A good leek. It only needs a different orientation and length. |
| 157 | Onions | 1ecpdt63 | Reads as a net of onions. The onions blur into the net slightly, which won't show at 6–9 m. |
| 175 | Sausage and mash | ekv9guak | Ready-meal tray with sausages and mash. Peas being faint is a nitpick. |
| 177 | Steak and potatoes | j1tm80dg | Steak and roast potatoes are clear. Faint mushrooms are a nitpick. |
| 215 | Concrete pillar | vgdicnuf | Good stained column. Add the graffiti tags as decals in game, because Sloyd text and tags come out garbled. |
| 209 | Telly (whole) | 4xs38uql | The whole TV is fine (rotate it to face front). Only the broken states were added (209.1 and 209.2). |
| 185 | Buzz cut | trf3gp2e | A character row: paused by the house rules. It needs a hair-only prompt later. |

## Better made another way (prompt kept in the queue only as a fallback)

- **Olympic barbells 40–200 kg (N 67–75).** The old models are good bare bars. Loaded bars are better built in code from one bare bar plus the plate models: 2.5/5/10/15/25 plates (after redo) and the 20 kg plate, which was logged good. That gives exact loads, colours and scale, and no tangled geometry. Consider keeping one bare bar (e.g. s253r6a3, rotated if needed) and skipping all nine regenerations. Loads used in the prompts, on a 20 kg bar, per side:
  - 40 kg: one 10 kg
  - 60 kg: one 20 kg
  - 80 kg: 25 + 5 kg
  - 100 kg: 25 + 15 kg
  - 120 kg: 2 x 25 kg
  - 140 kg: 2 x 25 + 10 kg
  - 160 kg: 2 x 25 + 20 kg
  - 180 kg: 3 x 25 + 5 kg
  - 200 kg: 3 x 25 + 15 kg
- **Olympic plates (N 61–66).** The fault is only the embossed "20 KG". The new prompts ask for plain faces so the weight can come from colour or a texture label. If retexturing in a 3D tool is easy, that beats regenerating.
- **Residential road tile (32) and Pavement slab (34).** A flat textured plane in code tiles perfectly and costs almost nothing. The code-built road already exists. Regenerate only if you want baked-in potholes and patches.
- **Room shell (220), Interior room walls (211, 211.1), Interior back wall (212), Basement walls (213).** Sloyd keeps closing these into boxes. In code, a room shell is five planes with PBR textures (plaster, wallpaper, brick, floorboards) plus skirting and coving strips, and it can be any size. Recommend code for 220. The flat-panel prompts for 211–213 are worth one try. If any comes back boxed, go to code.
- **City skyline (214) and Skyline backdrop (221).** Both are best as a painted or rendered night skyline image (a layered parallax strip or skybox) behind the street. The prompts give single distant buildings for a code-assembled skyline as a fallback: tower block, tower crane, church spire, office tower. The old corner-shop model (gocbjphc) and the townhouse (rx8tv15v) are decent buildings. Keep them as buildings, not as skyline or junction pieces.
- **Side-street junction mouth (217).** The "gap" is just leaving buildings out in the level code. All that's needed is a corner wall piece and a name plate (217.1), with the street name added as a texture or decal in code. Sloyd text is unreliable.
- **Street end sign (218).** Ask for the blank UK sign and add destination text as a texture in code.
- **Litter and weeds (223).** Mixed litter can't come from one prompt. The plan is:
  - Keep the old crisp packet (csbkjeqj) as one litter piece.
  - Add a crushed can (223), a weed tuft (223.1) and a leaf drift (223.2).
  - Do cigarette butts and scattered leaves as ground decals in code.
- **Breakable crate, chair and table (206–208).** Sloyd won't split a model into pieces. Each has a whole model, a debris or broken-half model, and a single broken plank or leg that code can instance several times as physics pieces. If the debris pile comes back as one welded lump, use it only as a static "after" prop and rely on the single-piece models for physics.
- **Sagging chain-link fence (80).** Real see-through mesh at 10k tris isn't possible. Whatever comes back, the mesh needs an alpha-cutout chain-link texture applied in game. The new prompt aims to get clean posts and rails and a single thin mesh sheet to put that texture on.

## Size notes (listed sizes that are wrong in the sheet)

- **Kitchen breakfast bar (100) and Kitchen cabinet drawer (101):** the listed sizes (about 0.43 m) are from the old Kenney models. The prompts use real UK sizes: bar about 1.2 x 0.95 x 0.6 m, base unit about 0.5 x 0.9 x 0.6 m.
- **Cheese (114):** listed 0.68 m. The prompt uses a real 0.12 m wedge.
- **Mushroom (125):** a supermarket punnet at about the listed size, which reads better than a single 5 cm mushroom.
- **Watermelon (134):** the listed shape is tall and thin. The prompt uses a real oval melon lying on its side.
- **Framed gig poster (198):** the last run ignored the 4k target (682k tris). Check the slider is at 4k and check the triangle count before accepting.
