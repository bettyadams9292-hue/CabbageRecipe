# Hard Graft: rules for every session on Leeko's part

Agreed by Leeko, 27 Dec 2026. These replace any older branch rules in this repo. `PROGRESS.md` is the work list: read it first.

## Where work goes
- Leeko's work goes to the branch **`leeko`**, and only there. Derek's is on `derek`.
- Never bring `derek`, `friend-gameplay` or `main` into `leeko`. The two parts are merged only when Leeko and Derek decide to.
- The repo is **public**: no passwords or keys, and no bought files we aren't allowed to share.

## Every session
**Start:** check the folder is on `leeko`, save anything unsaved, check GitHub's `leeko` hasn't moved on, read `PROGRESS.md`.

**During:** small, clear saves. Keep every `.meta` file with its asset. Move or rename assets only inside Unity. Build on what's there, and don't replace finished work without showing Leeko.

**End:** check it compiles, update `PROGRESS.md` (done, tested, not tested, next), save, send to `leeko`, then check GitHub shows the same version. Say honestly what was tested in the running game and what wasn't.

**How to send:** if you can run Git on this PC, run `bash Tools/Git/save-work.sh`. If you can't, write what was done in `Logs/git/session.txt` (first line: a short title) and ask Leeko to double-click **`Save my work to GitHub.cmd`**. What happened is in `Logs/git/save-log.txt`; read it before saying the work is on GitHub. It sends in pieces of about 25 MB, leaves out keys, zips and files over 100 MB, and stops if `leeko` on GitHub has work this PC hasn't got. Files over 100 MB need Git LFS.

## Who does what
- **Leeko:** world, town, streets, buildings, roads, Netro, interiors, ground, vehicles, shops, weather and lighting.
- **Derek:** people and NPCs (all of it), dogs, fighting, bosses, fight and dog animation, sound, menus and controller. **Don't edit these.** If the world needs something from his side, write the file and the change wanted in `PROGRESS.md` under "Needed from Derek".
- **Shared:** `Brack.unity`, `levels.json`, `town.bytes`, `GameSession.cs`, `Hud.cs` and project settings. Keep changes small and list each one in `PROGRESS.md` under "Shared files changed".

## Keep it easy to merge
- Derek's dogs and people will need ground height from this map. Keep it coming from the shared functions (`Land.At`, `Storeys.At`, `NetroFloors.At`). If one is renamed or changed, say so in `PROGRESS.md`.
- Don't rename or move anything in `People`, `Sim` or `Anim`: Derek builds on them.

## Never
- Push to `main`, `derek` or any other branch, unless Leeko has asked for a merge.
- Force-push, rewrite history or delete branches.
- Reset, clean, stash or throw away work.
- Move, delete or upload anything in `HARD_GRAFT_ASSET_LIBRARY`. It isn't in Git, and its 8 Sloyd zips can't be fetched again by its downloader.

## When Leeko asks for a merge
1. Check `leeko` and `derek` are both fully pushed.
2. Work in a separate copy of the project, never in his working folder. Make a new branch, `joining`, from `leeko` and bring `derek` into it.
3. Keep Leeko's world. Join `levels.json` value by value. Never pick one side of a whole file. Leave out `Docs/repo`, a copy of the web game uploaded by mistake.
4. Tick off every file from both sides, so nothing is lost.
5. Test in Unity on this PC, including dogs and people on hills and stairs, old saves, speed and a real built game.
6. Leeko and Derek both play it. Only when both say yes does it go to `main`.

## The look (Leeko, 31 Dec 2026)
Read `Docs/AESTHETIC_DIRECTIVE.md` before making or changing anything that can be seen.
