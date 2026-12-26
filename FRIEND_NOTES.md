# Notes from the gameplay side (branch `friend-gameplay`)

For Leeko and Leeko's Claude. Kept up to date after each job in `WHATS_NEXT.md`.

## Decisions that change your list

- **Pet dogs are in.** `WHATS_NEXT.md` said no pets for now. The game's owner has asked for them: you buy a puppy, it grows up, eats, drinks, goes
  to the toilet, sleeps and is trained to fight. There are still no strays.
- We did job 2 (dogs) before job 1 (bosses), at the owner's request.

## Job 1: bosses

### Done
- **Micky W is the last boss.** His name, his house and his firm are set in one file, `Assets/HardGraft/Resources/Data/micky.json`; run the three exporters after changing it.
  "Micky's House" and "Micky W Holdings" are stand-ins until you send the real names. All ids are unchanged (`the_boss`, `boss_final`, `hq`).
- **Order:** the road to the six later towns now wants what Hale's house used to want (Dunc's phone and the docks, precinct, nightclub and stadium bosses), and Micky's house wants
  the last town's boss, Cassius Thorne.
- **Old saves:** a save that had already beaten Hale keeps everything except that win, so Micky is still there to fight. It happens once.
- **The six town bosses were missing.** `exportCombatData.mts` ran before the towns were loaded, so they never reached `bosses.json`: their fights had no boss and couldn't be won. They're in now.
- **Every boss has his or her own body** (`Assets/HardGraft/Bosses`), built from the look in `bosses.json`. Micky and two others take their coat off when the fight says so.
  `Scripts/Game/Bosses/BossLooks.cs` puts it on over the passer-by `FightWorld` picks.
- **A result card** after each boss: what you won, which road it opened and what a shut road still needs (`BossStory.cs`).
- Painted name plates come up for FIGHT! and for every boss.
- **You see a boss change**: at each phase he squares up, there's a flash, dust, a sound, a shake and a short slow moment (`Feel/CombatFeel.cs`, `Told`). During a boss there are two message cards at
  most, and the phase name sits below them (`UI/HudFeed.cs`).

### Tested in the real game (26 Dec 2026)
`Hard Graft > Tests > Bosses`: the order and an old save, all six town bosses, and Micky's whole fight with his three phases, his crowbar and six dogs in waves. All passed.
The tests put bosses down with a shortcut near the end, so nobody has yet won these fights by hand: how hard they feel needs a person.

### Please check (we made these up)
- Micky's line when beaten, the text on his locked road, Thorne's reworded lines, and the looks of the six town bosses (`exportCombatData.mts`).
- `AreaRuntime.Fights.cs` gives the `hq/hale` fight a strength of 1.39, on top of Micky's own numbers. We left it.

## Fights: feel, camera and sound (part of jobs 3 and 5)

### Done
- **Sound**, new and separate: `Scripts/Game/Sound/` and `Assets/HardGraft/Sound` (licences in `LICENCES.md` there). The web game's own recordings, placed in the world: blows by weight, blocks,
  swings, clothes, footsteps, falls, parry and big-shot warnings, coins, doors, menus, your two songs and the boss's track, the night bed. Volumes follow Settings.
  To play one from anywhere: `Sounds.Play("punch_heavy", gain, at: position)`.
- **Impact**, `Scripts/Game/Feel/`: a knock and a short push of the camera on hits, the last blow of a fight in slow motion, pad rumble, sweat off a blow, dust under a fall, a red
  catch of light on a big shot being loaded up. "Screen shake" in Settings turns the camera's part off. No fight numbers changed.
- **Fight camera** (`CameraRig.cs`): stands off to one side so you don't cover your man, picks the side with room, no longer climbs overhead beside a wall, no longer goes up through the
  ceiling indoors, and ignores the unseen box round a shut road's barrier.

### Tested in the real game (26 Dec 2026)
`Hard Graft > Tests > Combat feel`: in a street, by a wall and indoors your man is in clear view 90% of the time or more. Nobody has listened to the mix yet: the test only knows that sound came out.

- **Movement** (`Scripts/Anim`, job 3): the foot on the ground is held where it lands instead of sliding (at a jog 60 cm/s of slide is now 4, at a run 126 is now 17); the toes no longer go into
  the floor; a run leaves the ground between steps; limbs turn the short way between poses (kicks used to spin a leg right round in one frame); stopping, squaring up, landing and getting up carry on from
  how the body was drawn; nobody sinks into the floor lying down; the trunk leans into a run, a start and a bend. Test: `DogPlayTest.Run(folder, "moves")` (also saves side-on picture strips).
  Movement acceptance and Camera acceptance both still pass.

- **Dogs**: barks, growls, snarls and whines (CC0). Your own dog now notices things (`Dogs/DogSenses.cs`): noises, people and cars going by, and somebody who means you harm, whom it stares and
  growls at from about 4 m further off than a fight starts, so watching the dog is a warning. It whines when it wants something. Test: `DogPlayTest.Run(folder, "senses")`.

## Menus and controller
- **Every menu works from a pad** (`UI/HudNav.cs`): stick or D-pad goes to whatever is that way on the page and repeats if held, LB / RB change tab, right stick scrolls, A chooses, B backs out.
  Arrow keys and WASD do the same. A line along the bottom says so while a pad is in use. Any screen built with `ScreenKit` gets this for nothing.
- Screens open on the first thing on the page, not on Back. A page that rebuilt itself while open could make its bottom button fire more than once per click: fixed.
- Pills were drawn as ovals and tab rows squashed on top of each other in the clothes shop and jeweller's: fixed. Long lists no longer run over the bottom row. White writing on red.
- **Settings**: overall, effects, street and music volume, and screen shake.
- Tested with a made-up pad pressing real buttons on 25 screens (`DogPlayTest.Run(folder, "pad")`, 35 checks). Not tested with a real pad in the hand.

### Not done
- House sounds (fridge, shower…): the home actions they belong to haven't been brought over from the web game yet. The radio and its songs, and voices.

## Street sounds and credits
- **Traffic can be heard** (`Sound/CarSounds.cs`): tyres and engine for the six nearest cars, changing with speed and as they pass. It only reads `Movers`; no traffic code was touched. Street volume in Settings.
- **Footsteps follow the ground** (`Sound/Ground.cs`): grass on greens (not on their paths), carpet or boards in some rooms, hard ground elsewhere. Kenney, CC0.
- **Credits** on the main menu (`Shell/CreditsScreen.cs`). The dogs' licence requires their line. Add to it when something new needs crediting.
- Tests: `DogPlayTest.Run(folder, "street")`, `"breeds"`, `"newgame"`. Nobody has listened to the cars yet.

## Job 2: dogs

### Done
- **Fighting rules** for seven breeds, in one file: `Assets/HardGraft/Dogs/Resources/Dogs/dogs.json`. German Shepherd (quick, goes for the arm), Cane Corso
  (heavy, hard to shift), Pit Bull (bites and holds; shake it off), XL Bully (charges and knocks you down), Rottweiler, Malinois and Staffie. They growl before every lunge, two attack
  at once at most, one holds on at most, and a beaten dog runs off. No dog is ever killed.
- **Packs**: `packs` in the same file says whose dogs join and at what health. It's set for `the_boss`, the last boss's id, which Micky W keeps. Any boss or
  archetype can be given dogs there with no code.
- **Your own dog**: Phone > Dog. Age, food, water, rest, toilet, cleanliness, health, love, trust, house training and fight training, all saved.
  Fight training starts at 6 months and is timing based; done badly it teaches little and costs trust. Until it's trained, trusts you and is loved enough, you drop the
  lead in a fight and it stands behind you barking.
- **The lead** is a simulated strap: it sags, tightens, goes round legs, drops and trails.
- **Dogs remodelled from scratch.** Six breeds have new bodies of their own (four CC0 bodies; XL Bully and Staffie share the Pit Bull's, with their own proportions). The Shepherd keeps his
  body. All seven have eyes that move and blink, eyelids, whiskers, nostrils, toes and claws, lips that open along their own line, teeth and tongue.
- **4K coats**, 23 of them, painted hair by hair to fit each body, and **real fur**: 16 layers of hairs close up, 5 further off, none far away (`Dogs/Resources/Dogs/fur/Fur.shader`;
  `DogView.FurNear` and `FurMid` set how many).
- **Movement**: 33 clips. New standing about and stepping round on the spot; walk, trot and run have hips and shoulders working against each other; tails and ears follow through. On top of
  that the game leans them into turns, tips them on slopes, and makes them breathe, blink and look about.
- **Paws hold the ground** (`DogView.Paws.cs`): a planted paw stays where it came down until its stride lifts it, the leg bending to reach and the body sinking to suit; it's put down where a turn
  is taking the dog, and picked up early if it's left too far behind. A sitting dog tips forward onto its front legs. `DogView.HoldPaws = false` shows the clips without it.
- **Collar, harness and lead remodelled**: stitched webbing, buckles, D rings, name tag, sliders, padded back plate with a grab handle, and a trigger clip on the lead.
- **Sitting, lying and sleeping rebuilt** (`Source~/hind.py`, `doganim.py`): rump on the ground, hocks flat, haunches that bulge as the leg folds, front legs straight under the chest, tail along the
  ground behind. Each breed is measured, so none sits like another. Asleep, its neck sinks between its shoulders and its chin rests on its paws.
- **It gets up and down properly**: sit, stand, lie and rise are clips of their own (`sitdown`, `situp`, `liedown`, `lieup`), it never slides along sat down, and it's up quickly when you set off.
- **Left alone it keeps itself busy** (`Dogs/DogIdle.cs`): sniffs about, scratches, shakes, stretches, sits, lies, rolls onto one hip, dozes, each with its own wait so none repeats straight away. A noise brings its
  ears round, then its head. It also notices other dogs, and goes round people instead of through them.
- **The lead keeps off the dog**: it goes round the dog's real shape (body, head, ears, front legs), measured off the model standing at rest. Your hand lets more run when it's caught
  round something, so it doesn't stretch. When it goes tight the dog's neck gives to it.
- **Short coats repainted**: darker along the back, paler underneath and inside the legs, no blotches. Lids sit over the eyes so none stares.
- To look at one without playing: `DogStudio.Round(folder, "pit_bull", "blue", "sit@0,walk@0.25")` gives six sides of each pose; or `HardGraft.Game.Dogs.DogStudio.Shoot(folder, "pit_bull", "blue", "side,face,close")`.

### Files
- Rules: `Scripts/Sim/Dogs.cs`, `DogLife.cs`, `DogLead.cs`, `DogChecks.cs`. Small changes in `Fighter.cs`, `Combat.cs`, `Simulation.cs`.
- Game: `Scripts/Game/Dogs/`. `FighterView.cs` can now be subclassed. `Shell/CoreScreens.cs` has a Dog tile on the phone.
- Models, data and licences: `Assets/HardGraft/Dogs/` (`Source~` holds the Blender scripts that build them).

### Tested in the real game (26 Dec 2026)
`Hard Graft > Tests > Dogs` plays the game in its own test save and writes `Logs/dogs/report.txt` and pictures. All its parts passed on the remodelled dogs: walking on the lead,
puppy to adult sizes, toilet, eating, drinking, sleeping, coming home, dropping the lead and barking, stepping in when trained, a pack of three, the pages, save and load, every breed
and coat (`"breeds"`), Micky's six dogs (`"micky"`). Part `"paws"` measures whether planted paws slide and whether they touch the ground, for every breed and a puppy: 1 to 5 cm/s
running round tight corners (about 100 without the hold), 1 walking or running straight, and sitting paws within 1 cm of the ground. It fails over 20 (15 in a straight line). 
Newer parts: `"idle"` (getting up and down, nothing snaps, what it does by itself), `"lead"` (clipped on, never through the dog, slack at heel, tight at the end), `"parade"` (every breed off, running, turning, stopping, sitting
and up again on the lead, never through your legs). A folder's old report is still there until the new run starts: use a new folder each time. Run `"speed"` on its own: it leaves a fight on, which upsets the parts after it.

### Known faults (being worked on)
- The lead can cut 3 to 4 cm through the Shepherd's upright ears for a moment as it turns (part `"lead"` fails on it about half the time). The other breeds pass.
- Once in about ten goes the Cane Corso followed when told to stay, so its lead never went tight.
- Next: closer detail for heads, fur, collars, the clip and how your hand holds the lead.

### Not tested yet
- A real build: `Validation/RecoveryCheck.Living.cs` (yours) stops one being made, see below. Everything above ran in the editor.
- Buying a puppy and the training game by hand. The pages open, but nobody has clicked through a whole session.
- Dogs in tight rooms.
- Slopes and stairs in the town itself: there aren't any yet. `FightWorld.ground` is empty, so everyone moves at height 0. Dogs are ready for them: part `"hills"` puts up ramps (10, 20, 30 degrees)
  and stairs for the test and takes them down again; three breeds walk them, the Shepherd runs them, and they stand and sit on them. When you have raised ground, give it a layer and set `FightWorld.ground` to it.

### Next
- The Staffie and XL Bully could have bodies of their own if good free ones turn up.

### A trap to avoid
Don't add an `AssetPostprocessor` for models or textures. Adding, changing or removing one makes Unity re-import every model and texture in the project, for
everyone. The dogs' import settings are in their `.meta` files instead.

## Speed (in the editor, 26 Dec 2026)
With the remodelled dogs: standing 58 frames a second, walking 59, Micky's fight 57 (66, 65 and 63 with the old ones); the slowest 1% take 24 to 45 ms. A dog costs 0.2 to 0.9 ms from run to run, mostly fur (`DogView.FurNear`). The street makes 6,500 to 7,000 draw calls, which is where time could be saved
(buildings and street furniture, so yours). No build has been measured. Test: `DogPlayTest.Run(folder, "speed")`.

## Changes wanted in your files
**First: the game can't be built until this is done.** `Scripts/Game/Validation/RecoveryCheck.Living.cs` is test code but isn't marked editor-only, so a real build stops with 71 errors. Put `#if UNITY_EDITOR` on its
first line and `#endif` on its last, as `RecoveryCheck.cs` has. With that file left out, the rest of the game's code compiles for a build (26 Dec 2026).

1. **`Scripts/Game/Hud.cs`, `Flash`**: where a hit lands it draws a plain white ball, which looks like a placeholder. When we add an impact effect of our own we'd like
   the calls to `Flash` taken out, so there aren't two.
2. **`Resources/World/brack.json`** still says Hale House, Hale Park, Hale Way and Hale Lane; so do `Imported/Areas/hq/level.json` and any shop sign with HALE HOLDINGS on it.
3. **Words that don't match the fight**: a phase says Rudd "throws the bar away" and Lenny "drops the chain", but nothing in the data takes the weapon off them. Either the line or the data wants changing.
4. **Trees in the fight camera**: outside Micky's house a street tree can stand between the camera and the fight. If street trees had a thin collider on the trunk, the camera would step round them as it does walls.
