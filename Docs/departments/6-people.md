# 6 People: pedestrians and the human world

**Objective.** The people about look alive: who's out by place and hour, walking real routes on the pavements, crossing
like people do, stopping, chatting, queueing, reacting to trouble. 60 people within 2 ms a frame on average, no frame
over 4 ms, no steady garbage (agreed with Dept 8, 23 December).

## State (honest stages)
| Part | Files (Scripts/Game/People unless said) | Stage |
|---|---|---|
| The original's street people | CivilianBrain, Pedestrians, Walkway, PeopleData, PeopleLooks, PeopleLibrary, FolkUI | Integrated. Brain Tested against the web game; Verified in Play Mode on 3 streets |
| Mugging on Dept 1's rules | Mugging | Integrated. Handing over and squaring up Verified in Play Mode; a fight to a knockout with loot is NOT |
| Characters made ahead, posing by distance | Pedestrians (Drafts/people) | Compiled. Not landed, never run |
| Walk-graph navigation | Nav/WalkGraph, Nav/Walkers (Drafts/people) | Tested headless. Nothing in the game uses it yet |
| Test town with pavements, soak | Nav/WalkTown, Nav/WalkSoak, Tools/PeopleNav (Drafts/people) | Tested |
| PeopleCheck in the test save folder | PeopleCheck | The old check, made save-safe, is in Assets (landed 23 December 07:50; not run since). The fuller check (60 people, fight, addict) is in Drafts/people with the drawing code it measures: Compiled, never run |

Book first: `node Tools/book.mjs take 6 "why"`, `keep 6` every 3 minutes, `free 6` after. PeopleCheck doesn't book for itself.

## Findings
- Making a character: the first costs about 320 ms (clips, shaders, code), later ones 1.3-2.6 ms (measured in the
  editor, 22 December, before Dept 5's look materials were added to HumanRigView.Create: measure again).
- A pose costs about 0.1 ms, nearly all of it in FighterAnimator. The old code gave anyone coming back into view eight
  poses in one frame, so a turn of the camera cost about 1 ms a person.
- FighterAnimator.Update takes steps of at most 0.05 s and reads speed from distance over at most 0.1 s: pose someone
  less than 20 times a second and they seem to sprint. Pedestrians.Pose shows it the matching distance instead, so far
  legs move slower than they should beyond 45 m. A longer step in the animator (Dept 5) would cure that.

## Decisions
- **Walk graph and steering, not NavMesh.** The graph is already the truth for pavements and crossings; a NavMesh knows
  walkable ground, not kerbs, gaps in traffic or which side to pass, and would have to be rebuilt as cells stream. This
  is reasoned, not measured: building and path costs of NavMesh have not been timed.
- People only move the way they face (limited turning and acceleration); nudges from others and pavement edges together
  are at most 22 mm a step, so feet can't visibly slide.
- Steering tries 9 headings at 3 speeds and scores by time to collision. That people act on projected time to collision,
  and hardly beyond 3 s, is from Karamouzas, Skinner and Guy 2014 (https://link.aps.org/doi/10.1103/PhysRevLett.113.238701).
  The scoring itself is our own, not their formula.
- Crossing: stop at the kerb, look, go when the gap is long enough, straight over (Highway Code rule 7); watch for
  vehicles turning in (8); at a zebra, once what's coming can stop (19):
  https://www.gov.uk/guidance/the-highway-code/rules-for-pedestrians-1-to-35
- Walking pace 1.15-1.6 m/s is our own estimate. UK crossings are timed for 1.2 m/s
  (https://www.trl.co.uk/uploads/trl/documents/PPR700%20-%20Review%20of%20pedestrian%20walking%20speeds.pdf); no source found for pavements.

## Tests
- `bash Tools/PeopleParity/run.sh <scratch>`: 12,960 samples and 1,600 rolls, 0 different (also re-run by the Director).
- `bash Tools/PeopleNav/run.sh <scratch> 10 60` (in Drafts/people until landed): PASS, 23 December, seeds
  1-4 and 101-104, each 10 simulated minutes with about 60 people (never fewer than 51) and 12-40 stand-in cars. Nobody on
  tarmac away from a crossing, off the pavement, inside another person, a post or a moving car, stuck, sliding, spinning, or
  appearing or vanishing in view. Closest moving car 0.14 m: no contact, but tighter than a person would like.
  The judge excuses people running from a fight, and for 3 s after, from the tarmac rule; none needed it.
  0.07-0.17 ms a step (30 steps a second). Single steps up to 70 ms were seen with two soaks running at once; the same
  seeds run twice are slow at different steps, so that is the PC, not the walkers (steps slow in both runs: up to 0.5 ms).
  Outside Unity, walking only: drawing the people is not in these times.
- The same with Dept 7's TrafficSim: `run.sh <scratch> <minutes> <people> <seed offset> traffic` (it refuses while someone
  is measuring). Short runs only so far (3 minutes, seeds 1-4): FAIL. One person hit by a bus that TrafficSim.Populate put
  down 4 m from them (reported to Dept 7; the soak now keeps new cars away from people crossing), one stuck for 8 s, and
  cars at the junction by (51, -11) standing up to 202 s for a person: a standoff, cause being traced. No parked cars yet.
- Play Mode, 22 December, old drawing code: 18 people 1.99 ms a frame, worst 37.8 (high street); 10 people 0.33, worst
  2.6 (estate); 18 people 2.06, worst 23.4 (city). None inside anything solid or each other.

## Problems
- On the current map people still walk straight over side roads: the new navigation needs a town map (Town.Map).
- People and TrafficSim together don't pass yet: see Tests.

## Dependencies
- Dept 1: SaveStore.UseTestSaves (landed 15059f8); hooks PeopleGlue.AddictOffer, SellDeal, RepMoved. Dept 5: HumanRigView,
  FighterAnimator. Dept 7: TestTown, TrafficNet (the test town is built on them), Movers. Dept 8: play slot after its runs.

## Next
1. When Play Mode is free: land the draft, run PeopleCheck (timing standing and turning, 60 people, a mugging to a
   knockout, the addict screen), look at the pictures.
2. A GameSystem that draws Walkers with the pooled characters once Town.Map exists; time it at 60.
3. The levels' own people standing at their stations. 4. NavMesh costs measured. 5. The soak with TrafficSim passing, then with parked cars.
