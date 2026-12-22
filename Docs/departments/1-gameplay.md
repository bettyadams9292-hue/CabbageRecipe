# Department 1: original game DNA & gameplay

**Objective.** The original's rules, numbers, text and flow, exactly, in the 3D world. Feature map: `1-features.md`.

## Done (22 Dec 2026)
| Slice | Files | Stage |
|---|---|---|
| Clock, hours, daylight (+ HUD clock, sun and ambient by time) | Core/GameClock.cs | Tested (core battery) · Compiled into the game |
| Progress (all of Progress.ts but appearance) as GameSession, web field names | GameSession.cs | Tested (core battery) |
| heat, record, reputation, finance, police numbers | Core/ProgressTables.cs | Tested |
| Inventory, hotbar (+ HotbarSystem: keys 1–4, cooldown, boosters, HUD slots), gear bonuses | Core/Inventory.cs, Hotbar.cs, GearBonus.cs | Tested (data); hotbar in play not verified |
| Condition (injuries, HitLedger), needs | Core/Condition.cs | Tested (functions); not yet ticked by a system |
| Saves: three slots, backup, snapshot, checksums, .hgsave import/export, legacy file | Core/SaveStore.cs | Tested: loads the user's `hardgraft_save.json` read-only, untouched, round trip same |
| Door opening hours and robbed-shop shutters, prompts worded as Game.updatePrompt (incl. hold, finisher, get-up lines) | Areas/AreaRuntime.Loot.cs, .Hooks.cs | Compiled |
| Areas hooks the crime systems need (HereFrame, FightOn, ClearSpot, SpawnLad, Own, Disown, TakeOut, LeaveItem); Crime landed | Areas/AreaRuntime.Hooks.cs, Crime/* | Compiled |
| Trips: one Progress.tick per area change (was double-counted on doors), district entered, InHouse | Areas/AreaRuntime.cs | Compiled |
| Player fighter from the save: attributes, styles, ranks, unlocks, all modifiers | GameSession.ApplyCharacter/ApplyModifiers, AreaRuntime.ApplyProgressToPlayer | Compiled |

## Tests and results
- **Core battery**: `cd street-fight-uk && npx tsx <HardGraft>/Tools/Parity/core.mts . > expected.txt`; in Unity
  `HardGraft.Game.Core.CoreChecks.Run()` → actual.txt; diff. 22 Dec: 921 lines (clock ×15 readings, hours for every
  place at each, daylight, needs labels and a 12-step tick/eat run, injuries, overall condition grid, HitLedger, a new
  game's pockets/worn/kitchen/uids, XP to level 8, upgrades/moves/styles, pockets, hold/unhold/use/sell/pay, hotbar
  slot of every item, heat and record over 4 trips, bail/fine/settle, reputation, every jewel bonus, drip XP, 40
  outfits, 90 loot rolls, stack primitives): **all identical**.
- **User save**: copied to scratch first; `SaveStore.Load(1)` reads the legacy file only; contents kept (tin 40,
  meal deals ×2, chips, wraps worn #e2ddd2, flags, trips 1, uidSeq 4); a JSON round trip is identical; file untouched.

## Decisions
- GameSession is Progress over `GameSession.Data` (the GameSave). Other systems' blocks (police, metro, jobs…) are kept
  as read (`SaveData.extra`) until their system owns them; system state goes under `systems` (GameSystems).
- The first port's `hardgraft_save.json` is never deleted: clearing slot 1 sets it aside as `.bak`.
- Daylight look is a simple sun/ambient driver (`DaylightSystem`); Dept 4 can switch it off (`DaylightSystem.Enabled`).
- Loot rolls take doubles (as the game's rng), so rolls match bit for bit.

## Problems / open
- Crime systems landed but not play-tested.
- needs/condition clocks, waiting, settings, gates & levers, kept boss loot, dropped/thrown weapon pick-up still missing.

## Next
1. Needs and condition clocks (Game.conditionClock, tickNeeds, HudModel.Needs), waiting (world/waiting.ts), settings.
2. Crime: play-test police, bail, custody, robbery.
3. Combat parity harness green (run `bash Tools/Parity/run.sh <scratch> trace`).
4. Training, gyms, styles, fight club; jobs, companions, events; screens; homes; travel; radio.
