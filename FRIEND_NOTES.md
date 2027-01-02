# Notes from the gameplay side (branch `derek`)

Since 27 December 2026 this side works on `derek`. It holds everything `friend-gameplay` had, plus the dog work done after it. `WHATS_NEXT.md` still names the old branch.

For Leeko and Leeko's Claude. Kept up to date after each job in `WHATS_NEXT.md`.

## Decisions that change your list

- **Pet dogs are in.** `WHATS_NEXT.md` said no pets for now. The game's owner has asked for them: you buy a puppy, it grows up, eats, drinks, goes
  to the toilet, sleeps and is trained to fight. There are still no strays.
- We did job 2 (dogs) before job 1 (bosses), at the owner's request.

## The whole map is open, and people can climb (2 Jan 2027)
**Derek's decision: no locked zones.** Every street, town and station can be walked into from the start. Please don't put barriers back.
- Taken out of `Scripts/Game/Areas` (`AreaRuntime.Ways.cs`, `.cs`, `.Loot.cs`, `.Fights.cs`): only the locks. Nothing about how an area is built was touched. Quests, bosses and what they unlock are Derek's job.
- Bosses still open what they opened in the original: lessons, better shop stock, finishers. The result card now says what. Two doors still choose who comes in: the Scrap Yard's fight club (members), and Micky, who won't fight until everybody else is beaten.
- Bosses whose only reward was a road open nothing for now: market, docks, factory, precinct, nightclub, stadium, underground and the six towns. Derek is to choose.

**Climbing.** The jump button gets you over or up on anything solid that you're facing, from 0.38 m to 2.5 m: a vault, a step up, a jump and pull-up, or a leap at a run. Lower than that is a step, higher can't be reached. Enemies come after you the same way.
- Nothing has to be marked. It goes by the colliders, so **a wall, fence, gate, shed or hedge wants a solid collider the same height and width as what's drawn**. Anything with a collider taller than it looks gets climbed in thin air.
- Less than 0.62 m thick with room behind: over it. Otherwise up on top, with 1.7 m of headroom needed.
- `PhysicsArena.cs`: one word, `partial`. The climbing is in the new `PhysicsArena.Climb.cs`.
- `FightWorld.cs`: one line. Things on the Props layer (bins, benches, bollards, skips, parked cars) are now solid to people. The camera still looks past them. Before, everybody walked through them.
- Checked in a test room on 13 heights, and on 15 real things in the streets and docks. Not checked: indoors, moving traffic, and with a dog on the lead.

## What people wear, and how tall they are (2 Jan 2027)

- Who wears what is now worked out from photographs of ordinary people in Newcastle, Sunderland, Leeds, Manchester and Liverpool, not picked at random. Each townsperson has their own taste (sporty, terrace, outdoor, smart and so on), which depends on their age, sex, job, where they live and where they're from, and owns a few whole outfits that go together. The lists are in `People/Resources/People/fashion.json`, the rules in `Scripts/Game/People/Lives/Fashion.cs`.
- They dress for the day: the weather, the season, work, a run or a night out. **The game had no seasons, so `Lives/Climate.cs` makes them from the day number**: 28 days each, day 1 is the first of autumn. It only reads `GameClock` and the rain, and nothing of yours uses it. If you want the town to have seasons too, use `Climate.Season(clock)` so we agree.
- Cloth colours are ones cloth can be: black isn't pure black, and blues aren't as strong. Hair colours go with the person and are mostly brown, as up here.
- Everyone has a height of their own: 1.76 m for men and 1.62 for women on average. Before, everyone kept the size of the model they were cast from, and the women were far too short beside the men.
- Nobody nameless is put on the street any more. If hardly anyone would be out (three in the morning), it's quiet.
- Police who want a word with you now step off the kerb and go round things to get to you. Before, standing in the road was enough to dodge them.
- Anyone you rob near the end of a street keeps running when they cross over; they used to slow to a walk.
- Tested: 2,000 made-up people counted in six kinds of weather, rows of townspeople looked at in winter, spring, summer and autumn on the high street, and the townspeople test in the town.
- Clothes still to make, and what stands in for them until then, are in `fashion.json` (`"made": false`): ankle boots, slim and wide jeans, parkas, skirts, court shoes and more. Bags and scarves are chosen but not drawn.
- Not tested: a built game, and people going from a walk into a fight at their new height.

## Physics body for people: a prototype, switched off (2 Jan 2027)

Falls, shoves and hard blows worked out by physics (`Assets/HardGraft/People/Bodily/`) instead of set animations. It's off everywhere: nothing in the game changes until `PeopleBridge.Bodies(true)` is called. It only
reads the colliders round a person and touches nothing of yours. Tested in the bare fight room only, never in the town. Results: `Assets/HardGraft/People/OWN_PHYSICS_ENGINE.md`.

One change does show in normal play: people handed a body somebody else had used were drawn 4 to 13 cm in the ground, and now aren't (`UmaBody.Measure`).

## A question for Leeko: smoothing jagged edges (2 Jan 2027)

The game has no antialiasing at all, so hair, cloth and every thin edge in the town looks rough. Either of these would fix it, and both are in your files, so nothing's been changed:

- `Assets/HardGraft/Scenes/Brack.unity`, Main Camera, Rendering, Anti-aliasing: SMAA, quality High. Or
- `PC_RPAsset`, Quality, Anti Aliasing (MSAA): 4x. Dearer, but it smooths hair better.

## A question for Leeko: blotchy shadows on skin (2 Jan 2027)

Necks look blotchy in shade. It comes from the soft corner shading (ambient occlusion), not the skin. One value fixes it, and it's in a shared file, so it hasn't been changed:

- `Assets/Settings/DefaultVolumeProfile.asset`, Screen Space Ambient Occlusion, Method: from Blue Noise to Interleaved Gradient (`m_Method`, `m_Value` 0 to 1, about line 989).

Tried on two people in an empty room only: the blotches go, and the shading under the chin gets a bit lighter. It changes the whole game, and nobody has looked at the town with it or measured what it costs.

## Punches and kicks that land (2 Jan 2027)

- Blows meet the skin when they're felt: the real fist is steered on, he stays tall for a head shot, drags his back foot in, makes room when he's too close, and whoever's hit only moves once it has touched them. Code: `Scripts/Anim/FighterAnimator.cs`, `People/UmaBody.cs`.
- Kicks that come round (roundhouses, low kicks, switch kick): the knee now faces where the hips do and gets there in time, and the hip's limit eases off as the leg goes out to the side instead of stopping dead at 70 degrees. Code: `FighterAnimator.cs` (`Knee`, `Hip`), `People/UmaJoints.cs` (`Bent`, `Swivel`). The "no joint past what a body does" check uses that same limit, so it now allows more for a leg out to the side; those kicks were looked at in pictures as well.
- Spinning backfists: he makes more room for the arm, and they're 0 to 4 cm off (they were 5 to 12).
- Knees: he works out how much room the knee will want before it's up, so he no longer ends up inside them. The Muay Thai jumping knee is a real jump now (`knee_jump` in `Resources/Anim/fight_keys.txt`; it was the recording of a standing knee), and the kickboxing flying knee goes for the ribs.
- Nobody's foot is let down through the floor in a fight (`UmaBody.cs`, `Leg`), and the strikes test checks for it.
- Tested in the bare fight room, one build of man: every blow in all seven styles touches when it's felt. Muay Thai and kickboxing were run just before the floor fix, the other five with it.
- Overlaps: what's drawn is now checked on every frame, not at a few moments, and there's a last correction after the speed limit that only stays if it leaves less overlap (`UmaContact.cs`, `UmaJoints.cs`). Left in the last run: wrestling shoot 2.5 cm (1 frame) and knee 4.5 cm (2 frames), jiu-jitsu cross 2.8 cm and single leg 2.7 cm (1 frame each). Boxing and street had none; karate, Muay Thai and kickboxing had none in the run before the last change.
- Still wrong, left for a later repolish (Derek, 2 Jan: characters come first now): in the clinch, hips turn 15 to 23 degrees past what a body does (wrestling shoot and knee, jiu-jitsu single leg) and an ankle 17; the Muay Thai flying elbow stops 5 cm short; legs cross in the kickboxing spinning backfist. Getting up is as it was: a hand jumps after an armbar or a sweep.
- Not run again since these changes: holds, falls, reactions, moves running into each other, getting up.
- Not tested: in the town, on women or other builds, or several people fighting at once.

## Jeans, cuffs and hair (2 Jan 2027)

- New jeans for men and women, clean cuffs and hems on jeans, hoodies and jumpers, fuller long hair, and no more cold dark patches on fair and grey hair.
- Seen stood, walking and running in a bare room on one man and one woman.
- Faces and long hair, later the same day: the hard line across the top of the nose is gone on men and women (`UmaBrow.cs`, shape in `Resources/People/Shape/brow.txt`, made by `Source~/face/soften.mjs`), the parting is one thin skin-coloured line, and the hairline is an arch. Seen in play on three women and three men, young, old and dark-skinned; fair and ginger hair only in the picture studio.
- Still wrong: small square steps in her hairline close up, a slight corner in the hair's outline at ear height, dotted noise on top of the hair, heavy brows on old men, a double band at the ankle of chinos, cargos and work trousers.
- Not tested: the town, a built game, frame rate, jeans on heavy or very muscular builds, boots and hi-tops, the other hairstyles with the new brow, faces talking or hurt.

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

### New controls (2 January 2027)
One layout for every controller (`Sim/FightPad.cs`, `Game/Controls/Bindings.cs`); the keyboard keys are as they were, with the mouse buttons and F, R, Q, T, Ctrl added.

| Pad (Xbox / PlayStation) | Does |
|---|---|
| X / Square, Y / Triangle | light, heavy attack. Holding RB / R1: light, heavy kick |
| RT / R2 | power attack. In a hold: choke or lock |
| A / Cross | grab in a fight, **use** out of one. In a hold: throw or move on |
| B / Circle | dodge in a fight, jump out of one. In a hold: let go |
| LB / L1 | block |
| LT / L2, R3 | lock on, next one. Out of a fight R3 is the phone |
| L3 | sprint (pushing the stick right out no longer does) |

- **For you: nothing to change.** Your prompts in `AreaRuntime.Hooks.cs` and `AreaRuntime.Loot.cs` still say LB, RB + Y, L3 and RT; `HoldHints.cs` swaps them for the right ones as they're shown.
- B on a pad no longer pauses the game when no screen is open. It did before, in the middle of a fight.
- Tested with a made-up pad in the game: 58 checks (`DogPlayTest.Run(folder, "buttons,pad")`). Not tested with a real pad in the hand. A screen for changing the buttons isn't made yet.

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

## Answers to your list of 31 December (items 1 to 4)

Where a figure comes from is said beside it. **Nobody has been tested at a door that opens, on your furnished floors or on stairs indoors.** Dogs have been tested on stairs, but only ones put up in the street for the test.

### 2. Doors

| What | Needs | Where it comes from |
|---|---|---|
| Handle height | **1.05 m** from the floor, 1.00 to 1.10 at most | Shoulder joint at 1.43 m, arm 0.60 m from shoulder to fist (`Skeleton.cs`, `Metrics.Person`). People run from 0.93 to 1.07 of that. Lower than 1.00 and the tallest have to stoop |
| How near they stand | body's middle **0.45 m** from the face of the door, and never under 0.28 m | At 1.05 m high, a slightly bent arm reaches 0.33 to 0.43 m in front of the body, and a handle stands out about 0.05. 0.28 m is the body's radius (`K.BODY_RADIUS`): nearer than that and the game pushes them back |
| Which side | the **handle side**, the handle level with the right shoulder: the body's middle about 0.19 m from the handle, towards the hinges | Shoulders are 0.19 m either side of the middle |
| Gap, clear of frame and open door | **0.80 m** inside a house, 0.85 m for front, back and shed doors, 1.00 m for shops. Never under 0.70 m | The body is a 0.56 m circle and the widest person drawn measured 0.54 m. Your rooms now use 1.00 m, which is fine |
| Two at once, or you with the dog beside you | **1.20 m** | Two people are kept 0.60 m apart. A dog at heel walks 0.62 m to your left |
| Height | **2.10 m** clear | Tallest measured, hair included: 2.04 m. That is over our own limit and is to be brought down, but keep the 2.10 |

What would help us, please:
- **The door opens away from whoever opens it** where it can. Where it opens towards them, they need to be outside its swing: 0.9 m of clear floor in front of it on the handle side, and its handle still in reach as it starts to move.
- **Its collider mustn't push people.** Turn the leaf's collider off while it swings and put it back when it's fully open or shut. Our bodies are pushed out of anything solid straight away, so a moving leaf would fling somebody.
- **For each door, something we can read:** middle of the gap on the floor, the way it faces, clear width, the handle's place on both sides, whether it's open, shut or locked, and a call to open or shut it. Then the hand can go to the handle.
- **A threshold no higher than 3 cm.** Nobody steps over things: see stairs, below.
- A dog can't open one. It waits for you.

### 3. People and dogs indoors

**How they find their way now.** You're steered by the player. A passer-by indoors walks up and down one long straight strip of the room, stepping round what's in the way, and can't go through a doorway into another room. Your dog heads straight for its place at your left side, and gives way only to people. There's no map of rooms and no route finding, so:

- **Doorways between rooms:** we have to write that. Please give us, for each building, a plain list: every room (its rectangle and which floor) and every doorway (middle, direction, clear width, and the two rooms it joins). With that, people and dogs can go from room to room.
- **The dog at a doorway:** its place beside you is then behind the wall, so it will push against the wall until you've gone on. It needs to drop in behind you at a narrow gap. That's ours to fix, and isn't done.

**Floors above one another.** The game keeps everybody's feet on one flat level. A floor above another in the same building **won't work as things are**: somebody upstairs would bump into the walls downstairs. Two ways round it:
1. Each floor its own area, the stairs being the way between them, as the original game does it (`world/upstairs.ts`) and as your interiors do now. Nothing for us to change.
2. Real stairs in one building. That's a change to how everybody moves, fights and is pushed by walls, so it needs agreeing first.

**We'd go with 1** unless you need to see up and down the stairwell.

| What | Needs | Where it comes from |
|---|---|---|
| Steps, where people are seen on them | rise 0.17 to 0.18 m, tread 0.27 to 0.30 m, 0.90 m wide or more | Dogs of three breeds passed on 0.17 by 0.30 m. Your own flights are 0.18 by 0.27 and 1.20 m wide. **People on stairs: not tested** |
| Head room over stairs | 2.10 m | as doors |
| A way through the furniture | **0.80 m** wide; 1.20 m where you and the dog walk side by side | as doors |
| For passers-by in shops and pubs | one clear straight lane 0.80 m wide the length of the room | They look for a clear 0.50 m strip in front of them, and need room to pass |
| To stand at something (counter, drawer, cupboard) | clear floor **0.80 by 0.80 m** in front of it | body 0.56 m, with room to turn |
| A drawer or cupboard to search | its front no nearer than 0.28 m to the body; handles 0.40 to 1.60 m high | the same reach. Under about 0.80 m they have to bend. **Bending to a drawer: not made yet** |
| A dog turning round | a clear circle **1.20 m** across | longest dog 1.05 m, below |
| A fight | 3 by 3 m clear at the very least. A street fight is given 6 m each way | holds and throws put two people on the ground end to end. **Fights in small rooms: not tested** |

**What's solid to a body.** People and dogs feel only what's solid between 0.37 and 1.63 m off the floor, as a circle 0.56 m across. So:
- Anything lower than 0.37 m (a low table, a dog bed, a step) is walked straight through, unless its collider reaches higher.
- Dogs use the same circle as people. A long dog's nose and rump reach up to 0.28 m past it, so in a tight spot its nose can go into a wall or a sofa. Keep 0.55 m from the middle of its path to the wall where you can.
- If a floor of yours is ever put on a "ground" layer, its height is found by looking straight down from 50 m up, so a roof or an upper floor on that layer would lift everybody on to it. Tell us before you use one.

**Dogs, full grown** (length and width measured off the models as they stand, tail included; height at the shoulder from their data):

| | Long | Wide | At the shoulder | Top of the head |
|---|---|---|---|---|
| German Shepherd | 0.97 m | 0.29 m | 0.59 m | 0.88 m |
| Cane Corso | 1.05 m | 0.34 m | 0.62 m | 0.92 m |
| Pit Bull | 0.74 m | 0.25 m | 0.48 m | 0.66 m |
| XL Bully | 0.90 m | 0.37 m | 0.50 m | 0.74 m |
| Rottweiler | 0.97 m | 0.31 m | 0.61 m | 0.85 m |
| Malinois | 0.93 m | 0.26 m | 0.59 m | 0.90 m |
| Staffie | 0.61 m | 0.23 m | 0.39 m | 0.53 m |

A puppy of 8 weeks is about a third of that. The lead is 1.80 m. **Dogs in tight rooms: not tested.**

### 4. Clothes

Yes, everything worn is ours. Ids as the shops use them (`items.json`). Each is made for men and women, and dyed to the item's own colour. Several items share one cut.

**Finished, and can hang on your rails:**
- **Tops:** `hoodie_grey hoodie_black hoodie_navy tracksuit_top tracksuit_top_red tracksuit_top_grey designer_tracksuit_top tshirt_white tshirt_black tshirt_grey football_home football_away polo_navy polo_white polo_bottle shirt_oxford shirt_check jumper_navy jumper_oat quarter_zip_black quarter_zip_grey gilet_black gilet_olive windbreaker windbreaker_retro harrington_stone harrington_black bomber_jacket puffer_black puffer_red puffer_navy luxury_puffer iconic_puffer leather_jacket luxury_leather denim_jacket long_coat vest_white workwear_hivis`
- **Drawn as the plain hoodie for now:** `designer_hoodie iconic_hoodie`
- **Bottoms:** `trackies_black trackies_navy designer_trackies joggers_grey joggers_black iconic_joggers jeans_blue jeans_black jeans_light luxury_jeans chinos_stone chinos_navy cargos_khaki cargo_shorts denim_shorts shorts_black work_trousers`
- **Shoes:** `trainers_white trainers_black trainers_navy designer_trainers grail_trainers rare_trainers_worn runners runners_red luxury_runners hitops_black hitops_white boots_work steel_toecaps iconic_boots`
- **Head and face:** `cap_black cap_red cap_navy cap_white beanie beanie_red beanie_grey bucket_hat bucket_hat_black flat_cap headguard sunglasses glasses snood`
- **Hands and waist:** `wraps belt_leather title_belt` (`title_belt` is drawn as the plain belt)

These are made to fit a body, and have only been looked at on people. **There are no folded or hanging versions.** If you want some for the rails, say which and we'll make them.

**Worn, but not drawn yet:** `mouthguard`, earbuds (`calipods`), bracelets and grills. We have one plain chain, watch, ring and earring; the jeweller's separate designs aren't made.

**Found while checking this:** what you buy and put on is saved, but your character isn't redrawn wearing it. Nothing passes the item on to the body. That's ours to fix, and it doesn't change the ids above.

**Bags are ours too.** The original game has four, worn on the body: `bag_bumbag bag_rucksack bag_holdall bag_hiking`. They can be bought and hold things now, but **none is drawn on anybody yet**. We'll make them. Please don't.

Uniforms (19 of them) are for people at work and aren't sold.

### 1. The world's number (`GameSession.cs`)

Not written in yet: that file is shared, so Derek has to say yes first. This is the whole change, four places. It has been checked to compile against today's code, and nothing more.

1. In `SaveData`, under `public int version = 3;`
   ```csharp
   /// <summary>This game's own number, made at New Game: what the world works out its homes and hiding places from. 0: not made yet.</summary>
   public int worldSeed;
   ```
2. In `GameSession`, under `public static SaveData Data = new SaveData();`
   ```csharp
   /// <summary>This game's own number: the same for as long as the save lasts, different in every new game.</summary>
   public static int WorldSeed => Data.worldSeed;
   ```
3. In `NewGame`, add to the `new SaveData { … }`
   ```csharp
   worldSeed = Math.Max(1, Guid.NewGuid().GetHashCode() & int.MaxValue)
   ```
4. In `Sanitise`, after the line that fills in `r.character`
   ```csharp
   // A save from before there was one gets it from when its character was made: the same every time, even if it's loaded twice before it's next saved.
   if (r.worldSeed <= 0) { uint h = 2166136261; foreach (char c in r.character.createdAt ?? r.savedAt ?? "") h = (h ^ c) * 16777619; r.worldSeed = Math.Max(1, (int)(h & int.MaxValue)); }
   ```

- Read it with `GameSession.WorldSeed`. It is always 1 or more once a game has started, and 0 at the main menu.
- Use your own steady random numbers from it (`new Rng((uint)GameSession.WorldSeed)`), not Unity's, so the same number always gives the same homes.
- An old save's number isn't thrown at random: loaded twice without saving in between, a random one would have moved all the furniture.
- Online isn't in the game yet. When it is, `WorldSeed` is the one line to change, to give the server's number instead.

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
