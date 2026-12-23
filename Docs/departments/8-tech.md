# Department 8: architecture, streaming, performance, validation

**Objective:** 60 fps at 1080p on this PC (RTX 3050 6 GB, i7-3770), a world that streams in without hitches, and one
command that says whether the project is sound. Measurements: `8-performance.md`.

## State (stages as in ARCHITECTURE.md)
| Piece | State |
|---|---|
| Mover field (`World/MoverField.cs`) | Compiled, Tested in edit mode (`WorldSelfTest.MoverFieldTest`) |
| Cell streamer (`World/CellStreamer.cs`, `WorldStreaming.cs`, `CellDigest.cs`) | Compiled, Tested in edit mode with made-up layers. Not run in Play Mode: no IWorldLayer exists yet |
| Performance probe (`Validation/PerfProbe.cs`, `Editor/Validation/ProbeRunner.cs`) | Run in Play Mode; one full run, disturbed by other sessions. Clean runs next |
| Validation in one command | Not started, except the self tests above |
| Windows build | Not started |
| Technical debt register | Started below |

## Tests and results
- Field against a plain list, 200 random rounds: identical. 300 movers report and ask: 0.14 ms a frame, 0 bytes.
- Streamer: longest step 1.6 ms on a 2 ms budget, 0 bytes idle, no reloading when pacing over a cell line, a cell
  rebuilt after a 900 m jump is identical. One cold first run had an 11.4 ms frame (probably JIT; not proven).

## Decisions and things learned
- Cells are 64 m and named by their south-west corner in metres; `Cells.Owns` is half open so nothing is built twice.
- Mover ids come from `MoverIds.New()`; Fighter ids would clash with cars.
- `GC.GetAllocatedBytesForCurrentThread` always returned 0 in this editor. Use the "GC Allocated In Frame" recorder,
  which counts every thread: take the least of several rounds.
- `AssetDatabase.Refresh()` during play reloads scripts and wipes the running game. ProbeRunner books Play Mode
  (Temp/hg-play.txt), blocks reloads and always releases both.
- `AssetDatabase.SaveAssets()` writes project settings too: use `SaveAssetIfDirty`.
- Other sessions' editor commands run inside our frames: the probe leaves those frames out and says how many.

## Technical debt register
| What | Evidence | Owner |
|---|---|---|
| Library models have no levels of detail | generateMeshLods 0 on all 888 FBX | 4 |
| StaticBatchingUtility.Combine at run time copies vertices | StreetBuilder.cs:245 (fix drafted by 3) | 3 |
| Generated meshes never destroyed | StreetKit.cs:253, BrackWorld.cs:403, BrackDressing.cs:89 | 3, 2, 4 |
| BrackWorld.Stream builds everything new in one frame, no budget | BrackWorld.cs Stream() | 2 (being replaced) |

## Next
1. Two clean runs at 1080p that agree within 10%, triangles by model, shadow cost, load time and slow frames traced.
2. The same after Department 3 removes Combine; then GPU Resident Drawer on a copy of the pipeline asset.
3. Windows build, measured with `-hgprobe out.json`.
4. The validator, including a check that ProjectSettings match git (UnityConnect is a known difference, the user's call).
