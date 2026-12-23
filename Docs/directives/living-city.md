HARD GRAFT — THE LIVING CITY
MASTER WORLD POLISH, REALISM, INTERACTIVITY AND GAMEPLAY DIRECTIVE
PROJECT: Hard Graft
ENGINE: Unity
AGENT: Claude Opus 5.6
RESPONSIBILITY: Complete ownership of world improvement, implementation, integration and verification.

THE OBJECTIVE
You have already completed the initial major world reconstruction and have continued working on mapology and street design.
The results are a foundation, but they are not the finished product.
The town is beginning to look like a proper environment, but it still lacks the scale accuracy, environmental authenticity, material quality, functional detail and living-world behaviour required for a genuinely immersive open-world game.
Your next assignment is to take the ENTIRE CITY through an intensive professional quality and realism pass.
I do not want a few additional assets scattered around.
I do not want cosmetic improvements that look good in screenshots but fail when the player interacts with them.
I want a complete, functioning, believable North East England town.
Think about the environmental quality and immersion of a professionally developed open-world game.
Every street, building, bus stop, pavement, garden, vehicle, pedestrian, gate, sign, piece of rubbish and environmental object must feel as though it belongs in the same physical world.
The world must be built to human scale, designed around human interaction and populated with believable activity.
You have complete ownership of achieving this.
Do not delegate to subagents.
Do not stop at a plan.
Do not repeatedly ask me for approval on routine implementation decisions.
Use your judgement, research, create assets, obtain suitable assets, write tools, modify systems and implement everything necessary.
You have permission to access the project and its development resources, use available asset creation tools, generate original assets, source appropriately licensed assets and build new systems.
Work autonomously, but protect the existing project and gameplay.

PART 1 — THE HUMAN SCALE STANDARD
THIS IS ONE OF THE MOST IMPORTANT REQUIREMENTS OF THE ENTIRE ASSIGNMENT.
Currently, objects such as bus stops and other street furniture do not consistently look correctly scaled against a human character.
This must be corrected across the entire world.
Do not independently scale individual assets until they look approximately right.
Establish a single authoritative real-world measurement standard.
1.1 Establish the master human reference
Inspect the actual player character mesh, skeleton, capsule, animations and gameplay camera.
Determine the actual physical height and proportions of the character.
Use this as the primary reference for all environmental measurements.
Establish a documented world-scale standard:

* Unity units represent metres.
* One metre in Unity represents one metre in the intended physical world.
* Player height must correspond to realistic human proportions.
* Character capsule dimensions must match the actual playable character.
* Character feet must sit correctly on the ground.
* Doorways must accommodate characters naturally.
* Stairs must have realistic dimensions.
* Handrails must sit at appropriate heights.
* Furniture must have realistic dimensions.
* Street furniture must be correctly proportioned.
* Vehicles must be realistic relative to people and buildings.

Do not change the player’s scale simply to make incorrectly scaled assets look acceptable.
Correct the underlying assets and their placement.
1.2 Create a human-scale reference library
Create a reusable scale reference system containing:

* Standing human.
* Sitting human.
* Standard doorway.
* Internal door.
* Shop entrance.
* Bus shelter.
* Bus stop pole.
* Bench.
* Public bin.
* Wheelie bin.
* Streetlight.
* Traffic sign.
* Bollard.
* Fence.
* Garden gate.
* Brick wall.
* Kerb.
* Pavement.
* Road lane.
* Vehicle.
* Bus.
* Car park bay.
* Staircase.
* Handrail.

Use credible UK measurements and manufacturer dimensions where available.
Document estimated dimensions where exact measurements cannot be established.
1.3 Audit every important environmental asset
Inspect mesh bounds, pivots, orientation and actual visual dimensions.
Do not trust transform scale values.
A model with a scale of 1 can still be incorrectly proportioned.
Check:

* Mesh dimensions.
* Root transforms.
* Child transforms.
* Prefab scaling.
* Collider dimensions.
* Ground contact.
* Visual proportions.
* Relationship to the player.
* Relationship to adjacent structures.

Create a central asset-scale correction system where practical.
Do not destructively modify source FBX files.
Preserve original assets and use corrected prefabs or documented import settings.
1.4 Global scale verification
Audit every district.
The same bus stop must not be a different physical size in different neighbourhoods.
The same fence type must maintain consistent dimensions.
Roads, pavements, buildings, vehicles, streetlights, signs and furniture must all follow the same measurement standard.
Create automated scale validation tools.
Flag assets with suspicious dimensions.
Flag objects whose colliders do not match their visual dimensions.
Flag floating, buried or incorrectly grounded objects.
Acceptance criterion: When the player stands beside any ordinary object in the town, its proportions must look physically believable.

PART 2 — ROAD ENDINGS, BOLLARDS AND STREET COMPLETION
The road network has improved, but every street must now be inspected for completeness.
Roads must never simply stop without a believable physical or geographical reason.
Where roads terminate, create appropriate endings.
Examples:

* Residential cul-de-sac turning heads.
* Proper pedestrian-only continuations.
* Bollard-protected pedestrian routes.
* Private access restrictions.
* Industrial service entrances.
* Road barriers where appropriate.
* Landscaped turning areas.
* Controlled vehicle access.

2.1 Bollards
Create a proper bollard placement system.
Use realistic British street bollards.
Include appropriate combinations of:

* Traditional black metal bollards.
* Removable access bollards.
* Fixed steel bollards.
* Decorative heritage bollards.
* Modern pedestrian-protection bollards.
* Reflective bollards where appropriate.

Bollards must:

* Have realistic dimensions.
* Be correctly spaced.
* Sit properly on the ground.
* Have appropriate materials.
* Prevent vehicles from entering restricted pedestrian areas.
* Preserve wheelchair and pedestrian access where required.
* Not obstruct pavements unnecessarily.

Do not put bollards everywhere.
Use them where their presence makes sense.
2.2 Inspect every road ending
Create a report of all road endpoints.
Determine whether each endpoint is:

* Connected to another road.
* A legitimate cul-de-sac.
* A private entrance.
* A pedestrian connection.
* An industrial access point.
* An intentional restricted route.

Correct every unexplained road termination.

PART 3 — REAL MATERIALS AND HIGH-QUALITY SURFACES
The current environment needs substantially better materials.
I specifically want proper grass, proper concrete, convincing asphalt and varied surface materials.
Do not solve this by applying a single repeated texture to large areas.
Do not make the entire city look like it has been constructed using a handful of repeating materials.
3.1 Grass
Grass must look like real British urban and residential grass.
Create or obtain suitable materials and assets.
Include:

* Residential lawn grass.
* Public park grass.
* Verges.
* Rough grass.
* Overgrown grass.
* Woodland ground cover.
* Dry or worn grass.
* Muddy grass.
* Grass around buildings and boundaries.

Use appropriate combinations of:

* High-quality tiling textures.
* Detail maps.
* Normal maps.
* Variation masks.
* Vertex colours.
* Decals.
* Instanced grass geometry.
* Procedural variation where appropriate.

Grass should vary naturally.
Avoid obvious repeating patterns, identical patches and large flat green surfaces.
Residential lawns should look maintained to varying degrees.
Some gardens should be immaculate.
Others should be slightly neglected.
Public spaces should have realistic maintenance variation.
3.2 Concrete and pavements
Create convincing UK pavement materials.
Use variations such as:

* Traditional concrete slabs.
* Concrete flags.
* Paving blocks.
* Tarmac footpaths.
* Worn concrete.
* Repaired pavement sections.
* Kerb stones.
* Dropped kerbs.
* Textured tactile paving.
* Older uneven paving.
* Modern replacement paving.

Include appropriate normal and roughness detail.
Pavements must not look like one uninterrupted repeating grey texture.
Use varied geometry, surface variation and occasional repairs.
3.3 Roads
Roads need convincing asphalt.
Include:

* Newer asphalt.
* Older worn tarmac.
* Patched road surfaces.
* Utility repairs.
* Drainage details.
* Manhole covers.
* Road markings.
* Faded markings.
* Pothole repairs where appropriate.
* Road-edge variation.

Use decals and material blending to avoid repetitive visual patterns.
3.4 Buildings
Inspect brickwork, render, roofing, windows, doors and metalwork.
Introduce realistic material variation.
Buildings should have appropriate weathering and signs of age.
Do not make every brick building identical.
Do not make all windows look like opaque plastic.
Ensure materials remain compatible with the existing rendering pipeline.
3.5 Material optimisation
Create reusable material libraries.
Avoid excessive material duplication.
Use atlases and shared materials where appropriate.
Use texture resolution based on viewing distance.
Preserve visual quality at normal gameplay camera height.
Do not introduce expensive shader effects without performance testing.

PART 4 — A REAL LIVING CITY
The town currently needs to feel substantially more occupied and lived in.
It must not feel like a freshly generated environment that nobody has ever used.
Create a convincing environmental storytelling system.
The world should communicate that people live, work, travel, shop, maintain properties and use public spaces.
4.1 Street-level environmental details
Introduce appropriate environmental objects throughout the city:

* Litter.
* Paper.
* Crisp packets.
* Drinks cans.
* Plastic bottles.
* Cardboard.
* Cigarette ends.
* Cigarette packets.
* Food packaging.
* Fallen leaves.
* Small rubbish piles.
* Overflowing bins.
* Wheelie bins.
* Recycling containers.
* Delivery packaging.
* Old posters.
* Damaged posters.
* Graffiti.
* Faded signage.
* Utility covers.
* Drainage grates.
* Electrical cabinets.
* Telephone infrastructure.
* Cable boxes.
* Street signs.
* Road signs.
* Advertising boards.
* Benches.
* Planters.
* Broken paving.
* Roadside debris.

These must be contextually placed.
Do not randomly scatter hundreds of objects.
Create environmental placement rules.
For example:

* Litter accumulates naturally around busy commercial areas.
* Residential streets have occasional rubbish and bins.
* Bus stops may have nearby discarded packaging.
* Industrial areas have appropriate debris and service materials.
* Parks have bins, benches and occasional litter.
* Back alleys can be messier than maintained residential front streets.

The town should have different cleanliness levels depending on district identity.
4.2 Environmental storytelling
Create signs of everyday life:

* Washing on clothes lines.
* Garden furniture.
* Children’s toys in gardens.
* Footballs.
* Plant pots.
* Garden hoses.
* Wheelie bins awaiting collection.
* Recycling bins.
* Delivery crates.
* Shop stock.
* Outdoor seating.
* Pub furniture.
* Commercial waste areas.
* Garage equipment.
* Construction materials.
* Garden maintenance equipment.
* Noticeboards.
* Community posters.
* Abandoned or neglected objects where appropriate.

Every object should help tell the story of the location.
Do not make the environment excessively dirty.
This is a lived-in British town, not a rubbish dump.
4.3 District-specific environmental identity
Different areas must have different levels of maintenance, architectural age and activity.
Historic areas, residential estates, commercial streets and industrial districts should not share identical environmental dressing.
Create a district identity profile controlling:

* Surface condition.
* Building maintenance.
* Litter density.
* Vegetation.
* Street furniture.
* Graffiti frequency.
* Traffic density.
* Pedestrian density.
* Lighting.
* Environmental clutter.


PART 5 — GATES, DOORS AND PHYSICAL INTERACTION
The world must be more than a visual background.
Objects that logically should be interactive must be capable of being interacted with.
Gates are a particularly important priority.
5.1 Functional gates
Residential garden gates must be functional wherever appropriate.
Implement a reusable gate interaction system.
Gates should:

* Open.
* Close.
* Rotate around the correct hinge.
* Have correct opening limits.
* Respect collision.
* Avoid clipping through walls.
* Have believable opening speeds.
* Have suitable interaction prompts.
* Play appropriate sound effects.
* Maintain their state while the player is nearby.
* Return to an appropriate state where gameplay design requires it.

Some gates should open inward, others outward, depending on their physical arrangement.
Do not use one generic rotation direction for every gate.
Ensure the gate hinge and pivot are correctly configured.
5.2 Doors
Create an interaction framework for suitable environmental doors.
Examples:

* Residential entrances.
* Shop entrances.
* Rear doors.
* Garage doors.
* Industrial doors.
* Public building entrances.
* Park gates.

Not every building needs an accessible interior.
However, where a door is intended to be interactive, it must work.
Locked doors should communicate that they are locked.
Accessible doors should have sensible opening and closing behaviour.
5.3 Other interactable objects
Where suitable, support interactions with:

* Bins.
* Vehicle doors.
* Park gates.
* Street furniture.
* Shop entrances.
* Garage equipment.
* Public facilities.
* Environmental objects.

Create a shared interaction architecture rather than writing a separate unrelated system for every object.
Interactions must respect existing gameplay controls and prompts.

PART 6 — PLAYER INPUT AND GAMEPLAY RELIABILITY
THIS IS A CRITICAL GAMEPLAY BUG AND MUST BE INVESTIGATED.
During playtesting, there are occasions when player input stops functioning.
For example:

* The player cannot fight.
* The player cannot perform actions.
* Combat input becomes unresponsive.
* Controls appear to stop working.

This is unacceptable.
Do not assume this is an environmental problem.
Investigate the entire gameplay input pipeline.
6.1 Diagnose the actual cause
Inspect:

* Unity Input System configuration.
* Input action maps.
* Player controller.
* Combat controller.
* Player state machine.
* Animation state transitions.
* Attack locks.
* Stun states.
* Knockdown states.
* Interaction states.
* UI input handling.
* Pause handling.
* Cursor locking.
* Focus changes.
* Time scale.
* Coroutine completion.
* Animation events.
* Event subscriptions.
* Input enabling/disabling.
* Component activation.
* Death and respawn logic.
* Scene transitions.

Find the actual root cause.
Do not hide the problem with arbitrary input resets.
6.2 Input state management
Implement reliable centralised input-state handling where appropriate.
Every system that temporarily disables player controls must have a clear reason and a guaranteed restoration path.
Prevent:

* Input action maps remaining disabled.
* Combat input remaining locked.
* Stale player states.
* Unfinished coroutines.
* Animation events failing to restore control.
* UI retaining gameplay input.
* Interactions leaving the player permanently locked.
* Paused time remaining active unintentionally.

Add appropriate debug information.
When input becomes unavailable, the system should identify why.
6.3 Combat verification
Test:

* Light attacks.
* Heavy attacks.
* Combos.
* Blocking.
* Dodging.
* Movement during combat.
* Target changes.
* Attack interruption.
* Hit reactions.
* Knockdowns.
* Recovery.
* Enemy encounters.
* Returning to free movement.

Verify that player controls recover correctly after every state transition.
Do not change the intended combat design unnecessarily.
Preserve the existing mechanics.
Acceptance criterion: no reproducible permanent player-input lock during normal gameplay.

PART 7 — MAKE THE WORLD FEEL OCCUPIED
The town must have believable activity.
Create or improve a living-world simulation.
7.1 Pedestrian behaviour
NPCs should have believable destinations and behaviours.
They should:

* Walk along pavements.
* Visit shops.
* Enter parks.
* Wait at bus stops.
* Walk between neighbourhoods.
* Cross roads safely.
* Stop and interact where appropriate.
* Avoid obstacles.
* Avoid collisions.
* Avoid walking through fences.
* Avoid entering private gardens without a reason.
* Turn naturally.
* Face their movement direction.
* Use appropriate animations.

Fix the existing sideways-walking problem.
Character rotation must correspond to actual movement direction.
7.2 NPC variation
Create natural variations in:

* Walking speed.
* Appearance.
* Clothing.
* Age representation where appropriate.
* Behaviour.
* Destination.
* Idle activities.
* Route choice.

Avoid identical NPCs walking in identical patterns.
7.3 Everyday activity
Create contextual activities.
Examples:

* People waiting at bus stops.
* People entering and leaving shops.
* People walking dogs.
* People sitting on park benches.
* People talking in appropriate public spaces.
* People standing outside shops.
* People using outdoor seating.
* People walking along residential streets.

Use the existing game systems wherever possible.
Do not create elaborate systems that consume resources without adding meaningful immersion.

PART 8 — TRAFFIC AND PUBLIC TRANSPORT
Traffic must behave as part of the same physical world.
8.1 Vehicles
Verify:

* Left-hand traffic.
* Lane alignment.
* Junction navigation.
* Turning radii.
* Vehicle dimensions.
* Vehicle-ground contact.
* Collision handling.
* Parking.
* Traffic density.
* Vehicle spacing.
* Stopping distances.
* Pedestrian avoidance.
* Road restrictions.

Vehicles must never drive through buildings, gardens or fences.
8.2 Bus stops
Bus stops are a priority for human-scale correction.
They must be properly proportioned against:

* The player.
* Nearby pedestrians.
* Pavements.
* Road widths.
* Buses.
* Kerbs.

Include realistic shelter dimensions, seating, signage and accessibility arrangements.
Bus stops should be located where a real bus service would reasonably stop.
Where practical, introduce bus routes, stopping behaviour and waiting passengers.
8.3 Parking
Verify residential, commercial and public parking.
Cars must not be randomly placed.
Driveways must lead to actual property entrances.
Parking bays must fit the vehicles.
Disabled bays must have appropriate dimensions and access arrangements.

PART 9 — THE STREET MUST FEEL REAL
Conduct a street-by-street review.
Every street should feel deliberately constructed.
Inspect:

* Kerbs.
* Pavements.
* Driveway transitions.
* Road markings.
* Streetlights.
* Drainage.
* Signs.
* Bollards.
* Bus stops.
* Parking.
* Building frontages.
* Garden boundaries.
* Street furniture.
* Vegetation.
* Litter.
* Road surface condition.

Introduce natural imperfections.
Avoid excessive symmetry.
Avoid identical lamp-post spacing everywhere.
Avoid repeating the same fence, tree, garden and material arrangement.
The result should resemble a real North East England town, not a polished architectural demonstration.
Use Wallsend, North Shields, Tynemouth, Howdon, Willington Quay and Newcastle as continuing visual references.

PART 10 — WEATHER, LIGHTING AND ATMOSPHERE
Inspect the existing lighting and atmospheric systems.
Improve the town’s environmental presentation without damaging the rendering pipeline.
Create a believable lighting experience.
Consider:

* Overcast North East England daylight.
* Cloudy skies.
* Soft sunlight.
* Wet weather.
* Rain-darkened roads.
* Damp pavement surfaces.
* Evening lighting.
* Streetlights.
* Shopfront illumination.
* Residential windows.
* Headlights.
* Atmospheric fog where appropriate.

Materials must respond properly to different weather conditions.
Wet asphalt should not look like a mirror.
Grass should not become unnaturally glossy.
Windows should have believable reflections.
Lighting must remain readable during gameplay.
Do not introduce excessive bloom, fog or cinematic effects that obscure gameplay.
Preserve performance.

PART 11 — ASSET CREATION AND ACQUISITION
You have permission to obtain or create assets as necessary.
Do not let limitations in the existing asset library dictate the quality of the final world.
If an important asset is missing, find or create it.
Potential sources include:

* Existing project assets.
* Quaternius.
* Kenney.
* Poly Haven.
* Sketchfab assets with suitable licences.
* CGTrader assets with suitable licences.
* Unity Asset Store.
* Original Blender modelling.
* Procedural mesh generation.
* AI-assisted asset generation.
* Existing licensed texture libraries.

Check licensing and commercial-use permissions before integration.
Do not use assets with unclear licensing.
Do not introduce incompatible assets without testing.
Asset priorities
Create or source high-quality assets for:

* Grass.
* Concrete.
* Asphalt.
* Pavement slabs.
* Kerbs.
* Bollards.
* Litter.
* Street clutter.
* Bus shelters.
* Street signs.
* Garden gates.
* Fences.
* Walls.
* Bins.
* Benches.
* Streetlights.
* Road markings.
* Utility infrastructure.
* Residential garden objects.
* Commercial street furniture.

Create assets at the correct real-world scale.
Maintain a consistent art direction.
Do not mix wildly different visual styles.

PART 12 — TECHNICAL QUALITY AND PERFORMANCE
This is an open-world environment.
Do not achieve visual quality by destroying performance.
Inspect the actual hardware and target performance requirements where available.
Implement suitable:

* LODs.
* Occlusion culling.
* Frustum culling.
* GPU instancing.
* Static batching where appropriate.
* Shared materials.
* Texture atlases.
* Efficient colliders.
* Spatial organisation.
* Object pooling.
* Distance-based environmental detail.
* NPC density management.
* Traffic density management.
* Efficient vegetation.
* Navigation optimisation.

Avoid excessive independent GameObjects.
Avoid unnecessary Update loops.
Avoid expensive runtime mesh generation where static geometry is appropriate.
Do not introduce unnecessary physics calculations.
Create profiling reports.
Measure performance before and after major changes.
Preserve the existing rendering pipeline.

PART 13 — BUILD WORLD VALIDATION TOOLS
Create or improve Unity Editor tools for automated quality assurance.
The tools should inspect:

1. Incorrectly scaled assets.
2. Incorrect human-to-object proportions.
3. Floating objects.
4. Buried objects.
5. Buildings intersecting roads.
6. Buildings outside property plots.
7. Fences crossing pavements.
8. Walls crossing roads.
9. Gates with incorrect pivots.
10. Gates blocked by colliders.
11. Duplicate house numbers.
12. Missing addresses.
13. Disconnected pavements.
14. Disconnected roads.
15. Unfinished road endpoints.
16. Missing bollards at intended restricted access points.
17. Missing materials.
18. Missing textures.
19. Repeated material patterns.
20. Unexplained empty plots.
21. Incorrect colliders.
22. NPC navigation failures.
23. Traffic navigation failures.
24. Objects with inappropriate LOD configuration.

Reports must identify the exact object, prefab or location.
Do not automatically modify the world destructively.
Provide reversible correction workflows.

PART 14 — REQUIRED EXECUTION ORDER
Do not jump randomly between unrelated improvements.
Work in the following order.
PHASE 1 — AUDIT THE CURRENT IMPLEMENTATION
Inspect the actual latest Unity project and current Git state.
Identify what has already been implemented in mapology and street design.
Do not rebuild working systems without reason.
Identify outstanding defects.
Create a recoverable checkpoint.
PHASE 2 — MASTER SCALE CORRECTION
Establish the player as the human-scale reference.
Audit the major asset categories.
Correct the scale of the entire environment.
Prioritise buildings, doors, vehicles, roads, bus stops, street furniture, gates, fences and signs.
PHASE 3 — MATERIAL AND SURFACE RECONSTRUCTION
Improve grass, concrete, pavement, asphalt, brickwork and environmental materials.
Eliminate obvious repetitive textures.
Test the materials in actual Unity lighting.
PHASE 4 — STREET COMPLETION
Inspect every road.
Correct road endings.
Add appropriate bollards, barriers and pedestrian connections.
Complete pavements, kerbs, drainage and street furniture.
PHASE 5 — LIVING ENVIRONMENT
Add contextually appropriate litter, street clutter, garden details, environmental storytelling and district-specific variations.
PHASE 6 — INTERACTIVITY
Implement functional gates, doors and other appropriate environmental interactions.
Verify pivots, collision, prompts, sounds and state restoration.
PHASE 7 — GAMEPLAY RELIABILITY
Investigate and fix the player-input lock issue.
Test combat and all relevant player states.
PHASE 8 — LIVING WORLD SYSTEMS
Improve pedestrian activity, traffic, bus stops, public transport and everyday NPC behaviours.
PHASE 9 — LIGHTING AND ATMOSPHERE
Improve weather response, daylight, evening lighting and environmental presentation.
PHASE 10 — FULL WORLD QUALITY ASSURANCE
Inspect the whole town.
Use actual gameplay testing.
Correct defects.
Profile performance.
Repeat until the acceptance criteria are met.

PART 15 — VISUAL AND FUNCTIONAL ACCEPTANCE CRITERIA
The final world must satisfy all of the following.
Scale

* Every major object has believable human proportions.
* The player character is the authoritative scale reference.
* Bus stops look like actual bus stops beside a human.
* Buildings and doors are correctly proportioned.
* Street furniture is consistent across districts.

Environment

* Grass looks convincing.
* Concrete looks convincing.
* Roads look convincing.
* Pavements have variation.
* Textures do not have obvious repetitive patterns.
* Buildings have believable materials.
* The town has environmental imperfections.

Street design

* Road endings are intentional.
* Bollards and barriers are appropriately placed.
* Pavements connect properly.
* Street furniture is integrated.
* No unexplained empty development spaces remain.

Interactivity

* Gates open and close correctly.
* Doors function where intended.
* Interactions do not break player controls.
* Collision behaves correctly.
* Interaction prompts are consistent.

Gameplay

* Player input remains reliable.
* Combat works.
* Player controls recover after interruptions.
* NPCs use pedestrian routes.
* Traffic follows the road network.
* Vehicles respect the environment.

Immersion

* The town feels lived in.
* Streets have individual identities.
* Residential areas feel occupied.
* Commercial areas feel active.
* Parks feel like genuine public spaces.
* Environmental details communicate everyday life.

Performance

* No unnecessary object explosion.
* No significant avoidable performance regressions.
* LOD and culling are configured appropriately.
* Navigation remains efficient.


PART 16 — HOW YOU MUST WORK
You are Opus 5.6.
Use your full capabilities.
Research real-world references.
Inspect the entire repository.
Use the Unity project directly.
Write scripts.
Build Editor tools.
Create Blender assets.
Generate textures.
Source licensed assets.
Use procedural geometry where appropriate.
Use available external resources when they genuinely improve the result.
Do not limit yourself to the existing asset collection.
Do not assume that a missing asset means a feature cannot be implemented.
Do not stop because a task is substantial.
Do not substitute a document for implementation.
Do not create visual demonstrations that are disconnected from the actual playable world.
Do not claim success based on code compiling alone.
Use the actual Unity scene, Game view, player character and gameplay systems to verify changes.
Keep the project under version control.
Make changes in recoverable stages.
Preserve existing functionality.
Where something cannot be completed because of a genuine technical limitation, document the limitation precisely and continue with everything else.

FINAL INSTRUCTION
I want Hard Graft to feel like a real place.
I want to walk down a street and believe that people live there.
I want to see properly scaled bus stops, realistic pavements, convincing grass, concrete, brickwork, streetlights and buildings.
I want to see rubbish near a bus stop, wheelie bins outside houses, garden gates that actually open, different types of gardens, worn roads, realistic street furniture, believable public spaces and streets with individual identities.
I want the environment to have the imperfections and details of a real North East England town.
I want pedestrians to behave naturally.
I want vehicles to use the roads properly.
I want the player to be able to interact with the environment without gameplay controls randomly failing.
I want the town to feel occupied, connected, functional and immersive.
Do not aim for a town that merely looks good from above. Build a town that looks convincing when the player walks through it.
The standard is not whether an individual asset looks good.
The standard is whether the entire environment makes physical, geographical, visual and gameplay sense.
You own the result.
Begin with an audit of the latest implementation, identify the remaining defects, and then execute the complete reconstruction and polish programme.
Do not stop after producing the audit.
Do not stop after producing the plan.
Do not stop after making the first improvements.
Continue until the entire world has received its quality pass and has been tested.
At the end, provide a factual report of what was actually implemented, what was tested, what remains incomplete and any known issues.
BUILD THE LIVING CITY.
