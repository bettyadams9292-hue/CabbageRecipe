# Town brief

**The user's instruction, with an aerial photo of a real Tyneside estate: "this is how the map should be laid out."**
Also: "roads need to be more polished and the zones need to be clearly laid out."

LOOK AT THE PHOTO FIRST:
`C:\Users\Derek\.claude\projects\C--Users-Derek-HardGraft\0ecf963f-dabb-4d9f-b727-0b5af6f6e96c\tool-results\image-403f55c3d40ccf59ba5673f160b8fb0e695ac0aa78505e6155265ca62a0b5af1.webp`
Then the town as it is now (scratchpad `C:\Users\Derek\AppData\Local\Temp\claude\s\277570337850\scratchpad\`): t_plan.png, t_air.png, play3.png.

Copy the photo's PATTERN, never its real street or business names: every name in the world stays the game's own.

## What the photo shows (the layout to build)
- One long, gently bending shopping road runs across the bottom (terraces and shops both sides, corner shops, a
  supermarket on its own plot), another main road runs up the middle, a dual carriageway edges the far side with a
  green strip and the trading estate beyond it.
- Off those, a few long avenues curve through; off the avenues, narrow residential streets.
- Distinct pockets, each with its own pattern: semis in concentric crescents and loops round small oval greens (right);
  rows of semis facing each other round rectangular greens with short closes (left of the middle road); very tight
  parallel terraces with back lanes at the bottom; a small self-contained loop estate standing in open green (left).
- Green corridors, a park, a school with its pitches and a cemetery separate the pockets. Each pocket has two or three
  ways in.
- Houses close together and close to the road, small front gardens, long back gardens meeting back to back. The only
  empty land is deliberate green.

## You own
BrackWorld.cs, BrackDressing.cs, Editor/BrackWorldMenu.cs, Tools/Export/{exportBrack,layStreets,cleanBrack}.mts,
Resources/World/, and new files under Scripts/Game/Town/ . You may save Brack.unity only for BrackWorld's own fields.
Don't touch Scripts/Game/Streets/ (the streets stream is changing it now).
Keep the public API others use: BrackWorld.StreetPoint, Placements, PavementLines, Stream, Build, Ready.

## What must be true when you're done
1. **Laid out like the photo.** Draw the plan deliberately (authored main roads, avenues, crescents, loops, greens per
   zone, in data), not from Brack's old random street generator; Brack's river, bridges, parks and district names stay
   as the frame. Size it for walking: dense, no wasted distance between the game's streets.
2. **Zones.** Each of the game's districts is one of those pockets with a clear edge (main road, green strip with
   trees, railway, river), its own street pattern and its own buildings: Hollins and the Home Estate = crescents, loops
   and closes of semis round greens (Hollins with its tower blocks); Kirkgate = tight terraces with back lanes by the
   ground; High Street, Old Market, City = the shopping roads; Industrial Quarter, Trading Estate, Docks = big plots by
   the main road, railway and river. You know which one you're in at a glance. A district name sign at every way in;
   street-name plates at corners.
   Every one of the game's streets is a real street inside its own zone, in the game's order, each running on into the
   next (levels' edge exits; sideStreets junctions turning off where the game puts them).
3. **Scale.** Carriageways: main road ~10 m, avenues ~7, residential 5.5, closes 5, back lanes 3. Pavements 1.8–2.2,
   shopping streets 2.5–3. (Residential is 9 now: far too wide.) The game's own streets keep the width StreetBuilder needs.
4. **Polished roads.** One clean tarmac surface with no overlaps; rounded kerb corners (4–6 m residential, 8–10 main);
   pavements that wrap corners with no triangles, gaps or steps; dropped kerbs; give-way triangles and double dashes at
   side roads; centre lines that stop at junctions; zebra crossings on the main roads; turning heads on closes; tidy
   roundabouts. Generate clean tiling textures: fine dark tarmac (today's reads as camouflage), grey concrete flags,
   plain concrete kerb with a 12 cm upstand (today's is muddled), grass that isn't flat green.
5. **Fast.** Streams without hitches, 60 fps (about 36 now): merge, instance, cull small things, no per-frame garbage.

Work in finished slices the game can run at any point: (a) road surfaces, junctions and textures, (b) the new plan,
(c) zone stock, signs and greens, (d) performance. Prove each with PNGs (whole-town plan, one aerial per zone set beside
the photo's pattern, junction close-ups, eye level) and be your own harshest critic before reporting.
