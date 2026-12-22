# Department 1: feature map (repo src/ → Unity, true state)

States: **missing** · **implemented** (written, not compiling into the game) · **compiled** (in Assets, builds) · **tested**
(checked against the repo: its tests or a tsx-vs-C# trace) · **play-verified** (seen working in Play Mode).
Unity paths are under `Assets/HardGraft/Scripts/Game/` unless they say otherwise. Updated 22 Dec 2026.

| Repo module(s) | Unity file(s) | State | Depends on it / notes |
|---|---|---|---|
| core/Simulation, Rng, constants, EventBus; fighter/Fighter; combat/* (CombatSystem, Grapple, MoveData, Weapons, weaponMods); stats/* | Scripts/Sim/* | tested earlier (Tools/Parity harness written); re-run pending | everything that fights. Dept 5 edits movement only |
| ai/FighterAI, AttackTokens, archetypes, bosses; data/styles | Sim/FighterAI.cs, Resources/Data/{archetypes,bosses,styles,weapons}.json | tested earlier (same harness) | encounters, police, duels |
| ai/DummyBrain, TutorialBrain | — | missing | sparring with Mo, tutorial |
| core/TrainingMode | — | missing | practice screen |
| world/World (encounters, waves, bosses + phases, rewards, loot, cash, secrets, containers, breakables, KO clean-up, objective) | Areas/AreaRuntime*.cs | tested (edit-mode stepping) · play-verified earlier | crime, jobs, events |
| world/World (prompts, door hours, shop shut, gates & levers, kept boss loot, steerAround, projectiles, dropped/thrown weapons) | Areas/AreaRuntime.Loot.cs, .Hooks.cs | prompts + door hours compiled; gates/levers, kept boss loot, thrown weapons **missing** | |
| world/levels, districts, sideStreets, strip, LevelTypes, towns, interiors | LevelData.cs + Resources/Data/levels.json (Tools/Export/exportLevels.mts) | tested (export of the game's own data) | every area |
| world/gates (lockedMessage, gateNeeds) | Areas/AreaRuntime.Ways.cs (Lock, LockedMessage) | compiled, partly tested | seam locks |
| world/encounterScale, fightTuning | Areas/AreaRuntime.cs / .Fights.cs | tested (stepping); not yet tsx-traced | |
| world/clock, hours, daylight | Core/GameClock.cs (+ GameClockSystem, DaylightSystem) | **tested** (Tools/Parity/core.mts vs CoreChecks: identical) | HUD clock, doors, people, crime |
| world/waiting (fast-forward) | — | missing | sleep, waiting screen |
| progress/Progress (flags, cash, XP, upgrades, moves, styles, items, stash, wear, hold, use, sell, pay, heat, record, trips, shops, fighter build) | GameSession.cs | **tested** (core battery identical) | every system |
| progress/heat, record, reputation, finance, policeForce (numbers) | Core/ProgressTables.cs | **tested** (core battery) | crime, people, money |
| progress/resume, save/SaveStore | GameSession.SafeResume, Core/SaveStore.cs | tested (loads the user's hardgraft_save.json read-only, round trip) | |
| save/Settings, save/CharacterStore | — | missing | settings screen, difficulty |
| progress/cops | Crime/* | compiled (landed 22 Dec) | police |
| progress/phoneApps | — | missing | phone |
| items/items, loot | Areas/ItemData.cs + Resources/Data/items.json (exportItems.mts) | **tested** (loot rolls identical) | |
| items/Inventory, hotbar, gearBonus | Core/Inventory.cs, Hotbar.cs (HotbarSystem), GearBonus.cs | **tested** (battery); hotbar keys in play not yet play-verified | HUD hotbar |
| items/jewellery, jewelleryBox, shops, shopTiers | Money/Shops.cs etc. (looks in items.json) | compiled | money stream |
| condition/condition, home/needs | Core/Condition.cs | **tested** (battery); clocks that tick them (conditionClock, tickNeeds, HudModel.Needs) **missing** | HUD needs badges |
| home/recipes, supplies, activity, house | GameSession.PutInto/StockKitchen | starter kitchen tested; cooking, house activities **missing** | home |
| money/banking, atm; property/casino | Money/* | compiled (MoneyParity.cs not re-run) | |
| world/Police, Bail, custody, robbery; business/* | Crime/* | compiled; business **missing** | |
| world/Mugging, Dealing, Duels, Jobs, events, rumours, civilians, Pedestrians, streetFolk | People/* (Dept 6 bodies) | pedestrians compiled (Dept 6); mugging, dealing, duels, jobs, events, rumours **missing** | |
| jobs/*, companions/*, activities/* | — | missing | |
| training/gym, styleGyms, minigames; fightclub/club | — | missing | |
| property/*, realty/*, workshop, barber, tattoo | — | missing | |
| travel/*, map/*, controllers/MetroController, TravelController | — | missing | |
| radio/*, audio/* | — | missing | |
| tutorial/* | — | missing | |
| character/Character, Appearance | GameSession.PlayerCharacter, FinalAttributes; Look/* (Dept 5) | data compiled; creator screen **missing** | |
| ui/Hud, notifications, hub, outcome, screens, moveList | Hud.cs, UI/* | play-verified (HUD, title menu) | |
| ui/* other screens (inventory, profile, sheet, phone, saves, map, gym, jobs…) | — | missing | |
| input/InputManager | PlayerInput.cs (Dept 5) | play-verified | |
