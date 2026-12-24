# Ground and wall surfaces

All made by **Hard Graft/Streetscape/Make surface library** (`GroundLibrary.cs`); change a line there and run it again.

Each ground surface is two photographs, a sound one and a worn one, mixed by the shader `HardGraft/Ground` by how the district is kept (`TownDistrict`) and by large soft noise, so no tile repeats in sight. Rain darkens it and gives it a sheen (`_HGWet`).

| Surface | Where |
|---|---|
| Tarmac, TarmacNew, TarmacOld | main roads, new estates, footpaths and old lanes; patches of repair |
| Flags, Concrete, BlockPaving, Setts | pavements by district, yards, drives, old lanes |
| GrassLawn, Grass, GrassRough, GrassWorn | gardens, parks, commons and verges, worn corners |
| Woodland, Soil, Gravel | woods, beds and allotments, paths and yards |
| BrickRed, BrickSoot, BrickBuff, BrickOld, BrickWarm | garden and yard walls: one brick to a street, by its sort of house |

## Where the photographs came from

Files named `ph_*` are from [Poly Haven](https://polyhaven.com), licence **CC0** (public domain, no credit required): asphalt_01, asphalt_02, asphalt_04, clean_asphalt, granular_concrete, leafy_grass, sparse_grass, grass_ground, withered_grass, brown_mud_leaves_01, forest_leaves_03, forest_ground_04, gravel_floor_02, mixed_brick_wall, brick_wall_006, red_brick_03, brick_wall_10, factory_brick, sandstone_blocks_05, weathered_planks, box_profile_metal_sheet (greyed), painted_metal_shutter (slats deepened). `ph_wet_setts` is PavingStones115B from [ambientCG](https://ambientcg.com), also CC0. The rest are the project's own or drawn by code (signs, litter, graffiti, glass).
