# Can we build our own physical character engine?

1 January 2027. An assessment and a prototype plan; nothing in the game has changed. It answers the question put before buying PuppetMaster.

## Answer

**Yes, and it's the better choice for this game. Don't buy PuppetMaster yet.** This goes against the first recommendation (PHYSICAL_ANIMATION.md), which was made before anything was measured.

- The part PuppetMaster would give us (a body of joints that follows a pose, gives way when hit and comes back) turned out small: a 90-line trial on Unity's own physics already does it.
- The parts that will take most of the work are ours either way: stepping to keep balance, getting up, and grappling. PuppetMaster does none of them for a character posed by our code.
- Buying would save an estimated 2 to 4 hours out of roughly 11 to 19 of Claude's working time. It costs €41.40 before tax for each person who has the files, and the files can't go in the public repository.
- It stays as the fallback. If the prototype misses its marks below, buy it then; the rest of the game would only see one small interface, so nothing is wasted.

## What was measured

One throwaway script (`Editor/PhysicsTrial.cs`, menu Hard Graft > Physics trial): 15 rigidbodies and 14 ConfigurableJoints, sized from where our drawn bodies' joints are, driven 60 times a second at real poses recorded from our own fight code (boxing stance, five kickboxing blows, walking, running).

| Question | Result |
|---|---|
| Follows our poses, held firmly | furthest piece off by 1.0 cm on average standing, 2.4 walking, 5.0 running, 3.8 in blows; worst moment 21 cm, a foot in a spinning blow |
| Follows our poses, held loosely | 1.2 to 9.4 cm on average; worst moment 71 cm, a hand in a spinning backfist |
| Punch to the head (18 Ns) | head goes back 7 cm, back with the pose in 0.18 s |
| Push in the chest (90 Ns) | head goes back 21 cm, hips 3 cm, back in 0.27 s |
| Muscles only, nothing holding him up | **falls in 1.4 s**, and three times the strength doesn't help |
| Hard push, with what he aims at free to go with him | 90 / 180 / 300 Ns carry him 13 / 25 / 40 cm, leaning 17 / 30 / 47 degrees, and he stays up |
| Knocked out | lies still after 0.9 s; no stiff plank, no legs in the air. Head went 7.5 cm into the floor for a moment |
| One walks into another | chest shoved 47 cm; shins overlapped 5.5 cm at worst |
| Grip on a wrist, hauled back 65 cm, his feet fixed | **the grip comes 26 cm apart** |
| The same, his feet going with it | grip within 5.8 cm, hips dragged 75 cm |
| 12 knocked out in a heap | 0.85 ms a step, 1.3 cm of overlap at the end |

Cost on this PC (i7-3770), in the editor, each step:

| Bodies | Unity's physics | Our steering |
|---|---|---|
| 1 | 0.22 ms | 0.06 ms |
| 4 | 0.34 ms | 0.19 ms |
| 8 | 0.50 ms | 0.34 ms |
| 16 | 0.74 ms | 0.90 ms |
| 32 | 1.23 ms | 1.70 ms |

A frame at 60 a second has 16.7 ms.

**What the trial does not show.** It wasn't a UMA character on screen, only capsules with our body's measurements, and nobody has looked at it moving. It had no joint limits and its own limbs could pass through each other. The blows were pushes of a guessed size, not fists landing. "Free to go with him" stands in for real steps. PuppetMaster itself has not been tried, since we don't have it: what's said of it comes from its manual.

## The nine points

1. **Ragdoll from the UMA skeleton: straightforward.** Fifteen pieces placed on UMA's bones after a character is built, thickness from the measurements we already have (`UmaFlesh`, `Drawn`). Made again only if the body shape changes. Clothes follow the bones and need nothing.
2. **Driving it at our poses: works.** The trial shows a loose body lags in fast moves, so the drawn person should be our pose **plus what physics has changed**, not the physics body itself. Untouched, people then look exactly as they do now.
3. **Punches, kicks, pushes, collisions: works.** The fight rules go on deciding what hit and how hard. The blow becomes a push at the spot it landed, in its own direction, so an uppercut and a hook differ without a written reaction for each.
4. **Joint resistance: works.** Each joint has a strength that drops when hit and comes back. Styles, fitness and tiredness become numbers on it. Joint limits still need setting; we have the ranges from `UmaJoints`.
5. **Balance: physics alone won't do it, ours can.** Muscles alone fall over. When a push carries the body past its feet, our foot placement has to take a step there. PuppetMaster doesn't step either.
6. **Falling and getting up: falling is easy, getting up is the risk.** The fall replaces today's stiff knockouts. Getting up means blending from however he landed into our get-up, and that's the part most likely to need several goes.
7. **Grappling: possible, hardest.** A grip can be a real joint, and it holds if the one being dragged is allowed to move. Physics will stop bodies passing through each other better than hand-written poses. It won't think up a triangle choke: the holds we have remain what the bodies aim for.
8. **Many people: affordable.** Full bodies for you and whoever's near in a fight, a simple bumpable version close by, nothing for the rest. Eight full bodies cost under 1 ms here.
9. **Fits what we have: yes.** No Animator anywhere. It goes between our finished pose and the drawn UMA bones, where `UmaContact` works now, and would take over much of that job.

## Against PuppetMaster

Hours are estimates of Claude's working time including Unity test runs, not promises. Getting it to look right is the part that could overrun, and that's the same either way.

| Piece | Our own | With PuppetMaster |
|---|---|---|
| Body, following, blending back | 1.5 to 2.5 h | 1 h to fit it to UMA and our pose code |
| Hits, loosening, collisions | 1 to 1.5 h | about 0.5 h, its strongest part |
| Balance through our footwork | 1.5 to 2.5 h | the same, ours |
| Falls and getting up | 2 to 3 h | 1.5 to 2.5 h; it picks the moment and side, but the get-ups are ours |
| Grips and grappling | 3 to 6 h | the same, ours |
| Near, middle and far people | 1 to 1.5 h | about 0.5 h, it has modes |
| Making it look right | 1 to 2 h | 1 to 2 h |
| **Total** | **11 to 19 h** | **9 to 15 h** |

| | Our own | PuppetMaster |
|---|---|---|
| Money | none | €41.40 before tax per person (seen 1 January) |
| Leeko's PC and the public repository | works for everyone | the files can't be uploaded; without them Leeko's game has no physical reactions |
| Animator | not needed | its core can follow our poses; its falling behaviour needs an Animator blend tree |
| Proven | no, we find the faults | years of use by other games |
| When it goes wrong | we can change anything | we depend on its author |
| Long term | built around our fighting, holds and dogs | general purpose, bent to fit |

PuppetMaster's real advantage is being already debugged. That matters most in the first two rows, which the trial shows are the easy ones.

## Prototype plan: one UMA character

Its own test scene, switched off everywhere else. It stops after each step if the mark is missed.

| Step | What | Mark to pass |
|---|---|---|
| 1 | Body built from one real UMA man; follows standing, walking, running and a roundhouse | untouched, what's drawn is identical to today; no visible shake |
| 2 | Jab, hook, uppercut, body shot, teep and a shove, landed by the real fight code | each moves the right part the right way; no joint past its range; back in the fight within half a second |
| 3 | Shoves of three strengths, from four sides | light: sways; medium: steps and recovers; hard: goes down. Feet don't slide |
| 4 | Knocked down forwards, backwards and sideways; into a wall; off a kerb | never more than 2 cm into floor or wall; gets up with no jump over 8 cm in a frame |
| 5 | Cost in the game with 1, 4, 8 and 16 | under 2 ms a frame for 8 |

About 4 to 6 hours of Claude's time. You'd get short clips of each step next to how it looks now. Two-person holds come after that, because they need everything above first.

**When to buy PuppetMaster after all:** if step 1 or 2 isn't passed after a day's work, or step 4 can't be made to stop shaking or sinking.

## Prototype results, 2 January 2027

Built and run on a real UMA man in the bare fight room (`Assets/HardGraft/People/Bodily/`). Switched off everywhere else: nothing in the game changes until `PeopleBridge.Bodies(true)` is called. Run it with the play test parts `bodily:follow`, `bodily:blows`, `bodily:shoves`, `bodily:falls` and `bodily:cost`; `bodily:blows-old` films today's blows for comparison. Pictures: `Logs/physical-animation/prototype/` on Derek's PC.

All of this is one run on one version of the code (falls three times, shoves and blows twice). The run before it, same code, had four more rounds of blows and one of shoves, and passed too.

| Step | The mark | Measured | |
|---|---|---|---|
| 1 Following | untouched, drawn exactly as today | 0.000 cm different, never awake | met |
| | no visible shake when it's on | stood 0.2 cm off the pose at most, walking 1.9, running 4.6, roundhouse 10.7 for a frame | met stood and walking; not for a very fast kick |
| 2 Blows | no joint past its range | none in six rounds of seven blows | met |
| | back in the fight within half a second | every one | met |
| 3 Shoves | light sways, medium steps, hard goes down | all twelve, both times | met |
| | planted feet slide under 5 cm | 2.6 cm at most | met |
| 4 Falls | never more than 2 cm into floor, wall or kerb | 1.8 cm at most, 21 falls | met |
| | no jump over 8 cm in a frame getting up | 7.7 cm at most | met, not by much |
| 5 Cost | 8 people under 2 ms a frame | 1.64 ms at 60 frames a second; 2.25 at 30 | met at 60 |

**What it does better than today.** Falls: he folds, lands, slumps down a wall or over a kerb, lies still and gets up from wherever he ended up, instead of playing one of a few set falls. Shoves: he sways, steps to catch himself or goes down, depending on how hard. Kicked or shoved hard in a fight he backpedals and gets his feet under him, where today one leg is dragged out straight. An uppercut no longer ends in the splits. Planted feet stay planted (today a jab slides them 11 cm). The reaction to a punch comes from where the fist landed and which way it was going.

**What's still wrong or missing.**
- If he's hit and then throws a very fast kick straight after, the kicking leg can be up to 11 cm off for a frame.
- Lying on his side a leg can stay up in the air. Nothing makes it relax.
- Getting up off his back still uses today's get-up, which swings him up like a lever. The physics only brings him to it smoothly.
- A liver shot folds him less than it should.
- Body against body isn't done: one man doesn't yet knock into another, and holds switch it off.
- Only tried on one build of man, in an empty room, by the computer. Nobody has played with it yet, and it hasn't been near the town.
- The game draws nine people in full at most, so the plan's sixteen bodies can't happen. Nine was measured instead.

**Lessons.**
- A test has to cause the hard case, not wait for it: the ankle fault only showed when a shove happened to break his balance, and looked like bad luck for five runs.
- Aim a foot from where the shin is, not from where it should be.
- Feet can't be sent back to an animation that's in the middle of stumbling.
- Unity forgets which colliders may pass each other when they're switched off and on again.
- A limb brought back to a pose needs its joint limits let go, or it can stick on the wrong side of one.
- A get-up pose with a foot in the floor has to be lifted whole. Holding up only the foot loses to the rest of the leg.
- A UMA body handed from one person to another must be measured with its hips put back first, or its next owner stands in the ground.

**Recommendation.** Carry on with our own and don't buy PuppetMaster: none of the plan's reasons for buying it came up. Next: two people touching (bumping, falling on each other), then holds, then a get-up made for it. It should be played with by a person before it is switched on anywhere.
