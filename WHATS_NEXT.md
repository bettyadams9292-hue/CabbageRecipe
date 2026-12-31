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

## Added by Leeko, 31 December 2026
From Leeko, lead tech: jobs to do, after whatever is half finished. Nothing above has been changed. Seen from `FRIEND_NOTES.md` (28 December): the seven breeds,
raising and training a dog, UMA 3 and the clothes are already in, so they aren't asked for again. Stay on `derek`; nothing is merged until Leeko says.

### Do first: the world is waiting on these
1. **Save number.** In `GameSession.cs`, make one random whole number at New Game, keep it in the save and read it back on load. Online: one per server, the same for every player.
   Call it `WorldSeed`, readable from anywhere. An old save without one gets one the first time it loads. The world uses it to work out which homes open, how they're furnished
   and where things are hidden, so every new game is different. Keep the change small: that file is shared.
2. **Doors.** Doors that open are about to be made for the houses, every shed and the shops. Write down what your characters need: how near they stand and on which side, handle height, width of the gap.
3. **People indoors.** What NPCs and dogs need to find their way round a room: doorway width, stairs, clear floor. (Your notes say dogs in tight rooms aren't tested yet.)

### Then
4. **Clothes stay yours**, and anything else that's worn: shoes, hats, gloves, glasses. Leeko's side makes none. Clothes shops will be built with empty rails for yours. Write down the ids of
   what's finished, and whether bags are yours too.
5. **Pink hair and glasses.** In `LookMaterials.Fix` and `LookMaterials.Run`, any material made while the game runs needs `hideFlags` that keep it, or it can turn pink after play stops.
   Skip this if UMA has replaced that code.

### Later, when the new shops and their stock are in
6. **Pet shops.** Leeko's side is building three, called **Pets at Hyem**: Home Estate, Trading Estate, Neon Mile. Buying a dog moves into them. The first sells every breed you've made, with beginner leads and
   training gear; the second has more equipment and accessories; the last has the best of everything and all that the others sell. Leeko's side makes the shops and the things on the shelves. How a collar, lead, harness or
   coat sits on the dog, and what the gear does, are yours. More kinds of animal come after dogs, so leave room for them.
7. **Growing at home.** Placing gear in the player's basement or attic, planting, growing, harvesting, selling. The original game has it to work from: `src/business/` in `street-fight-uk`
   (`catalogue.ts`, `basement.ts`, `production.ts`). Three **B&THC** shops sell the gear, same districts, beginner to best. Leeko's side makes the shops and every model.
8. **Burglary.** Breaking in, searching, stealing, selling on, owning property. Not yet. Every shed and 20 to 30 homes a district will be open to go into, with drawers and cupboards ready to search.

Put your answers to 2, 3 and 4 in `FRIEND_NOTES.md`. "Changes wanted in your files" there has been read and is on Leeko's list.
