# What needs doing now

Updated 25 December 2026, for the Claude working with Leeko's friend. If anything here differs from `Docs/HANDOVER.md`, this file wins.

**Asked "what needs done now?"** Read this file, then `FRIEND_NOTES.md` on the `friend-gameplay` branch if it exists, then that branch's
latest commits. Say in a few plain lines what is done, what is next and what is waiting on Leeko. Then start the first unfinished job.

## Before touching anything
Leeko has two days of world work on his PC that is **not on GitHub yet** (his internet is down). Don't clash with it.
- Work on a branch called `friend-gameplay`, made from the latest `main`. Push only to that branch.
- Don't push or merge to `main` until Leeko says his work is up.

## Jobs, in order (check what already exists first)

### 1. Bosses
- Port the web game's boss mechanics to 3D in `Assets/HardGraft/Scripts/Sim`.
- In the 3D game the final boss is **Micky W**, not Victor Hale. The free web game keeps Hale. Who Micky is: `Docs/HANDOVER.md`,
  "The final boss". The questions asked there are answered here.
- Micky W is the **very last boss**. Any town or boss that comes after Hale in the web game comes before Micky here, so his fight and his
  house move to the end.
- Hale House and Hale Holdings are renamed too, title art included. The new names aren't picked: use "Micky's House" and "Micky W Holdings"
  as stand-ins, each set in one place so it is easy to change.
- Hale is in `bosses.json` (`the_boss`), `levels.json` and `brands.json`, which are written by `Tools/Export` (`exportCombatData.mts`,
  `exportLevels.mts`, `exportBrands.mts`). Make the change there or straight after, or the next export brings him back.
- Keep every id, so saves still work. Test an old save against the new boss order.

### 2. Dogs
Dogs are in the game now. This replaces any older note that says no dogs.
- **Breeds, each its own model:** German Shepherd, Cane Corso, Pit Bull and XL Bully to start with. Then more of the same kind, such as
  Rottweiler, Staffordshire Bull Terrier and Belgian Malinois. Each needs the right build, head, ears, tail and coat for its breed, never
  one dog recoloured. Give each breed a few coat colours.
- **Look:** realistic. Nothing low poly or cartoonish. Collars and harnesses as separate pieces.
- **Files:** a new folder, `Assets/HardGraft/Dogs`. Rigged, with lower-detail versions. Every source must be licensed for commercial use;
  write the source and licence of each in `Assets/HardGraft/Dogs/LICENCES.md`.
- **Animation:** idle, walk, run, growl, bark, lunge, bite and hold, hit, knocked down, back off.
- **Each breed fights differently,** with its numbers in one data file. For example: German Shepherd fast, circles and goes for the arm;
  Cane Corso heavy and hard to shift; Pit Bull bites and hangs on; XL Bully charges and knocks you down.
- **In Micky's fight** they join in on his side, with a mix of breeds over the fight. Clear warning before every lunge. The player can
  dodge, block or shake one off. Limit how many attack at once (start with two).
- Beaten dogs run off whimpering. No gore and no killing dogs.
- Build it so other enemies can have a dog later. No strays or pet dogs around town for now.

### 3. Fight animation
Punches, blocks, hit reactions, knockdowns: `FighterAnimator.cs`, `Poses.cs`, `Skeleton.cs`, `FighterView.cs`.

### 4. Menus and phone
`Scripts/Game/Shell`, `Scripts/Game/UI`, and the screens in `Scripts/Game/Money` and `Scripts/Game/Crime`.

### 5. Sound
A new, separate system in new files, dogs included. Only audio licensed for commercial use.

### 6. Controller support
Every menu fully usable on a pad.

## Do not edit
Leeko has changed these, or is about to. Paths are inside `Assets/HardGraft` unless they say otherwise.
- `Scripts/Game`: `Town`, `Streets`, `Streetscape`, `Interiors`, `World`, `Traffic`, `Areas`, `People`, `Buildings`, `Validation`
- `Scripts/Editor`
- `BrackWorld.cs`, `BrackDressing.cs`, `FightWorld.cs`, `PhysicsArena.cs`, `LevelData.cs`, `Hud.cs`, `GameClock.cs`, `Weather.cs`,
  `CrimeSystem.cs`, `Mocap.cs`
- `Resources/World`, `Resources/Look`, `Streetscape`, `Library`, `Imported`, `Materials`
- `Resources/Data/house_plans.json` and `public_plans.json` (not on GitHub yet; don't create files with these names)
- In the project folder: `Tools` (except the three export files named above), `Docs`, `PROGRESS.md`, `ProjectSettings`, `Packages`
- Scenes, lighting and render settings

No work on Netro (the metro), hills, roads, buildings, street furniture or lighting.

**If a job needs a change in one of those,** don't make it. Write the file and the exact change in `FRIEND_NOTES.md` and Leeko will add it.

## As you go
- Small commits. Don't reformat, rename or move existing files.
- Keep `FRIEND_NOTES.md` (project folder, on your branch) up to date after each job: done, tested, not tested, next, and changes wanted
  from Leeko.

## Waiting on Leeko
- The real names for Micky's house and his firm.
