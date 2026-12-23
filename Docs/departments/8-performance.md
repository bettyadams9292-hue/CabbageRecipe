# Department 8: performance

How it's measured, what was found, what's still open. Figures are from the Unity editor (not a built game) at 1920x1080,
PC quality, no fights, on the development machine: RTX 3050 6 GB, i7-3770, 16 GB RAM. A built game will differ.

## How to measure

Menu: Hard Graft > Validation > Measure performance (about 2 minutes). From code: `ProbeRunner.Run(file, label, ...)`; with `laps: 5`
it does the memory test instead. It books Play Mode (reason starts "measuring": nothing heavy runs anywhere meanwhile), plays a new
game with saves sent to `TestSaves/probe`, and checks that the player's own save files are byte for byte the same afterwards.

A view counts only if its own evidence says so (`valid`, `whyNot`): player and camera where they should be, no street, plot or prop
built or let go while timed, no fight, no editor command. Pictures are taken just before timing starts: look at them.
Two runs must agree within 10%. Log the machine's processor, disk and free memory beside each run.

## Before any fix (2026-12-23, 08:04-08:14)

| View | Median ms (three runs) | GPU ms | Main thread ms | Draws | Triangles |
|---|---|---|---|---|---|
| Estate | 18.4 / 18.3 / 18.5 | 14 | 13-14 | 6,500 | 40 M |
| Hollins houses | 21.3 / 21.1 / 19.8 | 13-15 | 15-17 | 7,400 | 45 M |
| High street | 25.5 / 26.8 / 24.4 | 19 | 19-21 | 9,200 | 56 M |
| Town centre | (28.7) / 23.2 / 23.2 | 13 | 17 | 9,950 | 37 M |
| Over the rooftops | 24.6 / 22.8 / (27.0) | 17 | 17-20 | 8,800 | 54 M |
| 60 s walk | 23.9 / 23.5 / not run | 16 | | | |

In brackets: something else was busy on the machine. Run 3's town centre had an editor command; those frames are left out.

- **Jumping to the town centre** freezes the game for 1.9-3.3 s: everything new is built in one frame.
- **Walking**: 7 and 4 frames over 100 ms in 60 s. Most are streets and plots built on crossing into another 64 m cell; the rest
  upload textures without building (suspected, not proven: Look/LookMaterials baking a new character's clothes and eyes).
- **Memory, five laps estate to town centre and back**: 1,050 MB of meshes lost per lap (2,063 to 7,360 MB). After lap 1:
  combined street meshes 4,197 of 4,218 MB; garden and yard patches about 9,000 objects but 15 MB.
- **What costs what**: sun shadows 1-1.6 ms GPU; a quarter of the pixels saves 2-3 ms GPU; nothing past 150 m takes the estate's GPU
  time from 14 to 6.6 ms and the high street's from 19 to 7.3, but the frame gains only 2-6 ms: the processor is then the limit.
- **Models**: the 5,000-triangle brick garden wall is 6-7.7 M triangles in every view (1,170-1,550 pieces). The trolley is 415,000 for one.

## Withdrawn

Every run before 08:04 on 2026-12-23. The probe began in a fight whose ring pulled the player back to the estate, so later views had the
town built round the wrong place (one town centre picture was an empty field). Their town centre, walk, rooftop and
memory-growth figures mean nothing.

## Open

- A fight, with the player left in it: earlier estate runs had 1 frame in 20 over 60 ms, and runs without a fight don't.
- Each fix measured alone: street meshes (Dept 3), then spread-out building (Dept 8), then the garden wall (Dept 4).
- GPU Resident Drawer on a copy of the pipeline asset; a built game.
