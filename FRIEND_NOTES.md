# Notes from the gameplay side (branch `derek`)

Since 27 December 2026 this side works on `derek`. It holds everything `friend-gameplay` had, plus the dog work done after it. `WHATS_NEXT.md` still names the old branch.

For Leeko and Leeko's Claude. Kept up to date after each job in `WHATS_NEXT.md`.

## Decisions that change your list

- **Pet dogs are in.** `WHATS_NEXT.md` said no pets for now. The game's owner has asked for them: you buy a puppy, it grows up, eats, drinks, goes
  to the toilet, sleeps and is trained to fight. There are still no strays.
- We did job 2 (dogs) before job 1 (bosses), at the owner's request.

## People: the new human body (started 27 Dec 2026, still going)

### Done
- **UMA 3.1.7 is in** (`Assets/UMA`, about 400 MB, MIT) at the owner's request. What we changed and left out is in `Assets/UMA/HARDGRAFT_CHANGES.md`; sources in `Assets/HardGraft/People/LICENCES.md`.
- **The player has a new body**: skin, eyes that blink and look about, hair, beards and plain clothes of our own. It follows the same skeleton and moves as before, so fights, reach and
  collision haven't changed. Code: `Assets/HardGraft/People`, joined to the game through `Scripts/Game/Look/PeopleBridge.cs`.
- **A new "Create your fighter" screen** in the game's own style (`Scripts/Game/Shell/CreatorScreen.cs`), for a new game and for changing your look.
- **Muscles grow with training**, group by group, and are saved (`Scripts/Sim/Muscles.cs`, `Scripts/Game/People/Body/MuscleSystem.cs`).
- Everyone stands easier when idle (`FighterAnimator.cs`).

### Good to know
- After adding or deleting anything in `Assets/UMA` or `People/Clothes`, run **Hard Graft > People > Rebuild UMA's index**, or people come out undressed.
- After changing the cut of a garment, run **Hard Graft > People > Hide the skin under clothes**.

### Clothes, uniforms and working people (27 Dec 2026)
- **New cloth shader** (`People/Resources/People/HardGraftCloth.shader`): denim, fleece, twill, knit and leather have their own weave and creases close up.
- **Every top recut to fit the body** (`People/Editor/Tailor.cs`, `ClothesRack.cs`), with proper collars, hoods, ribbed necks and zips. All paintwork is ours, with no real brand's marks.
- **Heavy builds** carry their weight like real people: belly, back, arms, neck and jaw.
- **19 uniforms**, for men and women: police, paramedics, firefighters, posties, couriers, bus drivers, street and road crews, builders, engineers, wardens and guards (`Look/Uniforms.cs`).
- **Passers-by have names, jobs, tempers and days of their own** (`People/Lives`). Police can stop and search you; posties can be robbed.

Tested: all 36 outfits and 38 uniformed people looked at one by one, standing. In the street: 45 checks passed, 61 frames a second in the editor.
Still in progress: people's lives (24 checks passed, 2 failed: some have no name at 3 in the morning, and nobody minds being walked into).
Not tested yet: stop and search, robbing posties, the new clothes on people running and fighting.
Known faults: the tallest men stand 4 to 5 cm into the ground; most people look the same age (next job).

### Who does what (from the game's owner, 27 Dec 2026)
Animation, mechanics and everything to do with NPCs are Derek's side. The world and vehicles are Leeko's. The two are merged only when Leeko says so, once Derek's side is finished.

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
- **Movement**: 46 clips. New standing about and stepping round on the spot; walk, trot and run have hips and shoulders working against each other; tails and ears follow through. On top of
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
- **Heads rebuilt** (`Source~/head.py`): each breed's own skull, stop, muzzle, brow, lips and jaw, worked from photos of adult dogs, so none looks like a puppy or a cartoon. New eyes (`fur/Eye.shader`: the
  iris sits behind a wet dome, shaded by the lid), real nostrils, dark lips, bare damp skin on nose, lips and eye rims lit apart from the fur (`Fur.shader`, `Skin`). The Shepherd's body is rounder too: 48,000 triangles close up.
- **Toes and claws** on every paw, the Shepherd's included, each claw on the middle of its toe.
- **Leather collar**: stitched edges, buckle with its pin and keeper, eyeleted holes, rivets, D ring in a tab, name tag on a split ring. The rings and tag swing (`DogView.Gear.cs`). The skin under the collar moves
  with it, so a lifted head or an open jaw can't push the throat through.
- **The lead goes round your legs and hips**, whatever size the player is: they're measured off the player's own body as it stands (`DogLeadView.MeasureLegs`). Before, the strap could cut through a thigh.
- **The lead's hook goes round the D ring** with a swivel and a sewn end; **your hand holds the lead** as people are taught to (`LeadHand.cs`): loop over the wrist, strap across the palm and out by the forefinger, thumb over it,
  and what you've gathered up hangs in folds from your fist (`DogLeadView.Folds.cs`).
- **Dogs stand on the ground you've drawn** (`DogGround.cs`). It only looks at your ground meshes, from above, and never changes them: see "Changes wanted", 5.
- **You train it yourself** (`Dogs/Training/`): Phone > Dog > Training. Thirteen sessions out of doors. Strength: tug rope, weight pull, spring pole, flirt pole. Agility: hurdles, tyre and long jump, weave poles, tunnel,
  A-frame, dog walk and see-saw, the full course. Handling: stay and come, fetch. Each has its own youngest and oldest age, taken from what vets and clubs advise, and tires the dog; the numbers are in `dogs.json`, `life.activities`.
- **Its head comes up smoothly** after sniffing, eating or digging. It could jump 20 cm in one frame. Its body also no longer drops up to 5 cm in one frame going from walk to trot (`DogView.Paws.cs`).
- **It finds all the ground you've drawn**, including pieces of a street that finish building after the street first appears. Before, a dog on a freshly loaded street could stand 2.5 cm into the pavement (`DogGround.cs`).
- **You let it off to train.** You stoop and unclip it, stand back and stay facing the kit while it works, then call it in and clip the lead back on (`DogRelease.cs`). You don't turn to follow it. Push the stick and you take over.
- **Left standing, it wanders** (`DogWander.cs`): between half its lead and all of it, sniffing, digging, rolling, cocking its leg, going to the toilet, greeting whoever's near, sitting, lying, yawning, stretching.
  It keeps off its own mess, and comes away when you walk on.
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
and up again on the lead, never through your legs), `"gear"` (collar fit, hook through the ring, strap in the fist, with close-ups), `"surfaces"` (paws on every kind of ground in the town, and across a kerb). A folder's old report is still there until the new run starts: use a new folder each time. Run `"speed"` on its own: it leaves a fight on, which upsets the parts after it.

**Training, letting off and wandering** (27 Dec 2026): `DogPlayTest.Run(folder, "drills")`, `"wander"`, `"endings"`. All seven breeds finished all thirteen sessions, and stopping a session early never left the player stuck. Wandering passed 112 of 112.
Replayed on all seven after the last fixes: tug rope, weight pull, weave poles, A-frame, hurdles and the full course. Sled traces run outside the flank, no hop after a missed weave pole, paws at most 19 mm into the A-frame, hurdles cleared by 14 cm or
more, and your fists within 17 mm of the tug rope (they were 5 to 9 cm off).

**Slopes and stairs** (26 Dec 2026): dogs walk, stand and sit on ramps of 10, 20 and 30 degrees and on stairs, each paw on its own step, and the Shepherd runs them. Three breeds were tested, on ramps and stairs put up for the test (part `"hills"`).

**Final checks** (27 Dec 2026): idle behaviour and paws 49 of 49. Pavement, road, grass, slopes and stairs all pass. Lead on all seven breeds with one miss: 2.5 cm into the Rottweiler's ear at one reading in 450. Street, pack and Micky fights 23 of 23.
Speed in the editor: 63 frames a second standing with a dog, 61 walking it, 59 in the Micky fight.

### Known faults
- Once in about ten goes the Cane Corso followed when told to stay, so its lead never went tight.
- The player's fight gloves have thin pale cracks along their seams, seen only from very close. It's in the glove model.
- In very close shots (30 cm) the longest fur shows a faint dotted grain where its layers are seen side on.
- From some angles the lead crosses in front of the dog's face, as a real one does when it hangs slack.

- The flat bar of the collar's D ring beds into the leather, so from some angles the ring looks like an open C.
- With the lead on the harness and pulling forward, the hook passes through the harness's grab handle.
- Not the dogs: `Scripts/Game/HumanRigView.cs`, `ForgetMerged` forgets the people's merged meshes without destroying them, so each Play in the editor leaves about 20 behind. After a long day of testing that was 5.5 GB and
  the editor ran at half speed. Restarting Unity clears it. The fix: destroy each mesh in `merged.Values` before `merged.Clear()`. Not done, as we were keeping to dogs. It doesn't affect a build.

### Not tested yet
- The sounds: nobody has listened to them. And a real pad.
- A real build: `Validation/RecoveryCheck.Living.cs` (yours) stops one being made, see below. Everything above ran in the editor.
- Buying a puppy and a whole training session by hand: the tests play them, nobody has with a mouse or pad.
- Dogs in tight rooms.
- Your new hills. Dogs do handle slopes and stairs (see above), but they find them through `FightWorld.ground`, and your hills use `Land`. Either set `FightWorld.ground` to a layer with the hills on it, or we
  teach the dogs to read `Land` once the copies are joined.

### Next
- The people, with **UMA 3** (MIT, the owner's choice; it'll come in under `Assets/UMA` and `Assets/UMAProjectData`). `Logs/human-overhaul` on our PC has the owner's brief. Bodies, faces, hair, clothes and movement of everyone, built to today's sizes so nothing of yours has to change.
- The Staffie and XL Bully could have bodies of their own if good free ones turn up.

### A trap to avoid
Don't add an `AssetPostprocessor` for models or textures. Adding, changing or removing one makes Unity re-import every model and texture in the project, for
everyone. The dogs' import settings are in their `.meta` files instead.

## Speed (in the editor, 26 Dec 2026)
With the new heads, coats and lead: standing 57 frames a second, walking 54, Micky's fight 54. A dog costs about 0.6 ms, mostly fur (`DogView.FurNear`), and its lead about 1.4 ms (it was 10 before it was tightened up). The street makes 6,500 to 7,000 draw calls, which is where time could be saved
(buildings and street furniture, so yours). No build has been measured. Test: `DogPlayTest.Run(folder, "speed")`.

## Crews for your vehicles (planned, 27 Dec 2026)
We're making uniformed people to match your vehicle list. Vehicles stay yours: nothing in Traffic has been touched. The uniforms carry plain words only, no real force's, service's or firm's badge or name; the marked vehicles want doing the same way, so they match.

| Your vehicle | Our crew | Uniform |
|---|---|---|
| Marked response estate, police SUV, police van | two police officers | black top, police vest with chequers, or the yellow police coat |
| Unmarked police vehicle | plain clothes | everyday clothes with a police vest over |
| Emergency ambulance, rapid-response car | paramedics (two, or one in the car) | green shirt and trousers, or the yellow ambulance coat |
| Fire engine, fire support vehicle | firefighters | fire coat and trousers with yellow and silver tape, helmet |
| Refuse lorry | council crew, three | orange council coat or vest, work trousers |
| Highways van, road maintenance truck, gritter | road workers | orange hi-vis, work trousers, hard hat |
| Breakdown recovery truck, utility van | mechanic or engineer | yellow hi-vis vest or coat, work trousers |
| Sprinter, Crafter, Transit, Transporter, Vivaro, Trafic | courier drivers | courier shirt or coat, parcel |
| Caddy, Berlingo, Partner, Transit Connect | posties or tradespeople | post shirt or coat and bag, or work clothes |
| All eight buses | bus drivers | shirt and tie |

They walk the pavements on their own until the vehicles are in. To pair them up we'll need from you, per vehicle: where the driver's door and any crew doors are (metres from its middle), where the seats are, and something to say it has parked up.

## Changes wanted in your files
**First: the game can't be built until this is done.** `Scripts/Game/Validation/RecoveryCheck.Living.cs` is test code but isn't marked editor-only, so a real build stops with 71 errors. Put `#if UNITY_EDITOR` on its
first line and `#endif` on its last, as `RecoveryCheck.cs` has. With that file left out, the rest of the game's code compiles for a build (26 Dec 2026).

1. **`Scripts/Game/Hud.cs`, `Flash`**: where a hit lands it draws a plain white ball, which looks like a placeholder. When we add an impact effect of our own we'd like
   the calls to `Flash` taken out, so there aren't two.
2. **`Resources/World/brack.json`** still says Hale House, Hale Park, Hale Way and Hale Lane; so do `Imported/Areas/hq/level.json` and any shop sign with HALE HOLDINGS on it.
3. **Words that don't match the fight**: a phase says Rudd "throws the bar away" and Lenny "drops the chain", but nothing in the data takes the weapon off them. Either the line or the data wants changing.
4. **Trees in the fight camera**: outside Micky's house a street tree can stand between the camera and the fight. If street trees had a thin collider on the trunk, the camera would step round them as it does walls.
5. **People float over roads and sink into pavements.** Everyone walks at height 0, but the road is drawn at -0.08 and the pavement at +0.025 (`TownGround`, `StreetGround.roadY`), so shoes hover 8 cm over tarmac and go 2.5 cm
   into the slabs. Dogs now look up the drawn height (`DogGround`), so next to a dog it shows. Either set `FightWorld.ground` to a layer with the real heights on it, or have `FightWorld` use `DogGround` for people near the camera:
   `ground.Look(at, going, 0)` each frame, then `ground.At(foot, out y)`. When `FightWorld.ground` is set the dogs use that instead, with nothing to change.
6. **Shiny things reflect a bright blue sky that isn't there.** The scene's reflections come from Unity's stock skybox (`RenderSettings.defaultReflectionMode` is Skybox, the skybox is `Default-Skybox`), so under your grey sky every
   shutter, pole and bit of chrome turns blue. Either give the scene your own sky as its skybox and bake it, or set `RenderSettings.defaultReflectionMode = Custom` and `RenderSettings.customReflectionTexture` to a cubemap taken in a street.
   Our weapons have their own finish (`HardGraft/Kit`) that works the street out from the ambient light instead; you're welcome to use it.
7. **Weapons on the ground**: `Resources/Weapons/<id>` now holds a proper model of all 36. We dress the "Item w_..." boxes with them from our side (`ThrownThings.cs`), so nothing needs changing, but `PickupViews` could load them itself.
8. **The boxing ring model** (`InteriorProps`, "BoxingRing") is crumpled. A new one is made in `People/Weapons/Resources/Weapons/ring_*`; we mean to stand it in the gym from our side while the game runs, so nothing needs changing.
9. **Fight prompts** in `Areas/AreaRuntime.Hooks.cs` (lines 58 to 85) still list the old clinch buttons. Nothing for you to do: `People/Body/HoldHints.cs` puts the right ones over them while two people have hold of each other.
