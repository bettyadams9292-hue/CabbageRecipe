<!-- The user's directive of 23 December 2026, word for word. It overrides earlier directives where they differ. -->

HARD GRAFT — CRITICAL PROJECT RECOVERY, GAMEPLAY STABILISATION & QUALITY AUDIT
PROJECT STATUS: STABILISATION REQUIRED
You are taking responsibility for recovering and stabilising the existing Hard Graft Unity project.
The previous development phase involved eight parallel agents working across the game, environment, assets, gameplay, rendering and systems.
Despite substantial development, the project currently has serious problems.
The game is not meeting its expected quality standard, and multiple fundamental systems are unreliable.
Your immediate priority is to make the existing game work correctly before attempting further expansion or visual improvements.
Do not treat this as another feature-development task.
Treat it as a professional game-development recovery operation.

1. IMMEDIATE RULES
Before making changes:

1. Inspect the entire existing Unity project.
2. Inspect the current Git branch and commit history.
3. Identify all changes made during the previous eight-agent development phase.
4. Identify which systems were modified by which agents.
5. Identify duplicate systems, conflicting implementations and unfinished integrations.
6. Check whether the project has compilation errors, runtime errors, warnings or broken references.
7. Preserve all existing project data and assets.
8. Create a recoverable checkpoint before modifying anything.

Do not blindly revert the entire project.
Do not blindly preserve broken changes either.
Compare the current implementation against previous working versions and determine what has regressed.
Do not overwrite working systems with newly written replacements simply because a replacement seems cleaner.
Preserve the original Hard Graft gameplay identity and functionality.
CRITICAL
Do not start building additional features.
Do not start another mass asset-generation process.
Do not expand the map.
Do not perform another blanket material or lighting overhaul.
First establish a reliable working baseline.

2. CREATE A COMPLETE PROJECT HEALTH AUDIT
Inspect the entire project, including:

* Unity scenes.
* GameObjects.
* Prefabs.
* Scripts.
* Input systems.
* UI systems.
* Character controllers.
* Animation controllers.
* NPC systems.
* Navigation systems.
* Vehicle systems.
* Camera systems.
* Rendering pipeline.
* Materials.
* Shaders.
* Lighting.
* Skyboxes.
* Volumes.
* Post-processing.
* Terrain.
* Roads.
* Paths.
* Parks.
* World-generation systems.
* Asset references.
* Build settings.

Create a fault register.
For every identified problem, record:

* Problem ID.
* Affected system.
* Symptoms.
* Reproduction steps.
* Likely cause.
* Confirmed cause where established.
* Related scripts and assets.
* Severity.
* Dependencies.
* Proposed repair.
* Validation procedure.
* Current status.

Separate confirmed defects from suspected causes.
Do not invent causes before inspecting the implementation.

3. GAMEPLAY INPUT AND CONTROL RECOVERY
The existing gameplay controls are unreliable.
Sometimes pressing controls does not produce the expected response.
This is a critical issue.
Inspect the entire input architecture.
Determine whether the project uses:

* Unity’s new Input System.
* Legacy Input Manager.
* Both systems.
* Custom input wrappers.
* Separate input action maps.

Identify any conflicts.
Inspect:

* Input action assets.
* Player input components.
* Action map activation.
* Input subscriptions.
* Event listeners.
* UI event handling.
* Input focus.
* Control state.
* Cursor state.
* Scene transitions.
* Pause state.
* Interaction state.

Look for:

* Duplicate listeners.
* Missing subscriptions.
* Actions that are disabled unexpectedly.
* Incorrect action maps.
* Input events being consumed by other systems.
* Scripts disabling input.
* Incorrect update modes.
* Controls that only work in certain states.
* Input handling that breaks after opening or closing UI.
* Incorrect references.
* Timing and lifecycle problems.

Create a reliable, centralised input architecture.
Do not create competing player input controllers.
Every control must have a clearly defined owner and expected behaviour.
Control validation
Test every existing player control individually.
Test combinations of controls.
Test repeated inputs.
Test input immediately after:

* Starting the game.
* Opening a menu.
* Closing a menu.
* Opening the phone.
* Closing the phone.
* Pausing.
* Unpausing.
* Entering a vehicle.
* Exiting a vehicle.
* Changing scenes.

Controls must work consistently.
Do not accept a control as fixed because it works once.

4. CRITICAL MOUSE, CAMERA AND HUD INTERACTION FIX
The current implementation has a serious desktop interaction problem.
The mouse is captured for player camera movement, but the player cannot reliably release it to interact with the phone and HUD.
The HUD was implemented around touch controls, and desktop mouse interaction has not been properly integrated.
This must be redesigned.
4.1 Separate gameplay look input from UI input
Implement proper input modes.
At minimum:
Gameplay mode

* Mouse controls camera look.
* Player movement works.
* Interaction controls work.
* Cursor is locked or captured as appropriate.

UI interaction mode

* Mouse becomes visible.
* Cursor is unlocked.
* Camera movement stops responding to mouse movement.
* HUD buttons can be clicked.
* Phone interface can be interacted with.
* Menus can receive pointer input.

Paused mode

* Gameplay input is suspended.
* Cursor is available.
* Pause menu receives input.

Vehicle mode

* Appropriate vehicle controls work.
* Camera behaviour is correct.
* HUD interaction remains available when requested.

4.2 Phone and HUD behaviour
When the player opens the phone:

1. Release the mouse cursor.
2. Stop camera look input.
3. Display the phone interface.
4. Allow normal mouse interaction.
5. Preserve appropriate gameplay state.
6. Close the phone through its designated control.
7. Restore gameplay input.
8. Restore camera control.
9. Ensure the player does not experience unexpected camera movement.

The same principle must apply to other interactive HUD elements.
Do not require the user to fight the camera to click a button.
4.3 Support mouse, keyboard and touch
Do not build a touch-only UI.
Support:

* Mouse.
* Keyboard.
* Touch where applicable.

Use appropriate input handling for each platform.
Buttons must have clear interaction states.
Test hover, pressed, released, disabled and selected states.
Ensure the EventSystem, input modules and canvas configuration are correct.
Avoid multiple competing EventSystems.
4.4 Create a proper cursor-state manager
Centralise cursor state.
Do not allow unrelated scripts to independently lock, unlock or hide the cursor without coordination.
The cursor manager must know the current gameplay state and UI state.
Prevent cursor locking from immediately overriding a UI interaction.
Prevent UI closing from leaving the mouse permanently visible or the camera permanently disabled.

5. CRITICAL RENDERING AND ENVIRONMENT COLOUR REGRESSION
The outdoor environment has become predominantly grey.
Previously, the world had more visible colour and material definition.
Investigate what changed.
Do not randomly adjust lighting until the environment looks better.
Identify the actual cause.
Inspect:

* Active render pipeline.
* URP/HDRP/Built-in configuration.
* Graphics settings.
* Quality settings.
* Active renderer.
* Shader compatibility.
* Material assignments.
* Missing shaders.
* Shader compilation errors.
* Base colour values.
* Texture references.
* Lighting settings.
* Directional light.
* Ambient lighting.
* Environment lighting.
* Skybox.
* Reflection probes.
* Fog.
* Volume profiles.
* Colour grading.
* Exposure.
* Tonemapping.
* Post-processing.
* Terrain materials.
* Scene overrides.

Investigate whether a rendering pipeline change, shader conversion, material replacement, volume change or lighting adjustment caused the problem.
5.1 Restore believable outdoor appearance
The environment must have natural colour and depth.
Restore appropriate:

* Sky colour.
* Daylight.
* Sun direction.
* Ambient light.
* Surface colour.
* Material response.
* Shadow quality.
* Environmental reflections.
* Atmospheric depth.

Avoid washed-out, desaturated or uniformly grey scenes.
Avoid excessive saturation and artificial colours too.
The objective is believable natural daylight and realistic British outdoor environments.
5.2 Material validation
Check representative examples of:

* Brick buildings.
* Grass.
* Trees.
* Roads.
* Pavements.
* Vehicles.
* Metal.
* Glass.
* Concrete.
* Roofs.
* Street furniture.

Confirm that materials are rendering correctly under the actual active pipeline.
Do not replace all materials unnecessarily.
If shaders are missing or incompatible, identify and repair them systematically.
5.3 Create a rendering benchmark scene
Create a controlled scene containing representative materials and objects.
Compare the existing scene against a known-good rendering setup.
Document any changes.
Do not alter the entire project’s rendering configuration without testing compatibility.

6. CHARACTER ANIMATION AND NPC MOVEMENT RECOVERY
Pedestrians are currently walking sideways.
This is unacceptable.
Investigate the entire animation and movement pipeline.
Inspect:

* Character model forward axis.
* Root bone orientation.
* Armature orientation.
* Import rotation.
* Animator configuration.
* Animation clips.
* Root motion.
* Character controller.
* Navigation agent.
* Movement direction.
* Transform rotation.
* Steering behaviour.
* Animation blend trees.
* Locomotion parameters.
* Rotation smoothing.

Determine whether the issue originates in the model, animation, navigation or movement code.
Do not randomly rotate every character model.
6.1 Correct character orientation
Establish one consistent forward-axis convention.
Ensure the character’s visual forward direction matches its movement direction.
Ensure navigation and animation agree on the direction of travel.
Prevent:

* Sideways walking.
* Backwards walking when moving forwards.
* Unnecessary spinning.
* Sudden rotations.
* Sliding.
* Incorrect facing direction.
* Feet moving independently of movement speed.

6.2 Correct pedestrian locomotion
Implement or repair:

* Idle.
* Walking.
* Running where supported.
* Turning.
* Starting movement.
* Stopping.
* Direction changes.
* Appropriate animation blending.

Movement speed must correspond to animation speed.
Characters should turn naturally towards their destination.
Do not allow navigation agents and animation root motion to fight each other.
6.3 NPC validation
Test pedestrians in:

* Straight streets.
* Curved streets.
* Junctions.
* Parks.
* Narrow paths.
* Crowded areas.
* Open spaces.

Check that they move naturally and do not:

* Walk sideways.
* Spin repeatedly.
* Get stuck unnecessarily.
* Walk through buildings.
* Walk through objects.
* Move unnaturally across grass or paths.
* Attempt to use impossible routes.


7. WORLD LAYOUT, PATHS AND PARKS
The current world still contains illogical environmental layouts.
Roads, paths, parks and pedestrian connections do not consistently make sense.
This needs a proper world-design audit.
Do not just add more paths.
Do not just move random trees and benches.
Understand how the spaces should function.
7.1 Audit pedestrian routes
Inspect every major pedestrian connection.
Check:

* Where the path begins.
* Where it ends.
* What it connects.
* Whether it crosses roads appropriately.
* Whether it passes through buildings or obstacles.
* Whether it follows a believable route.
* Whether it connects residential areas to useful destinations.
* Whether NPCs can navigate it.

Paths must have a purpose.
Avoid arbitrary lines across open spaces.
7.2 Park design
Parks must be designed as actual public spaces.
Consider:

* Entrances.
* Main paths.
* Secondary paths.
* Grass areas.
* Trees.
* Shrubs.
* Seating.
* Bins.
* Lighting.
* Play areas where appropriate.
* Open spaces.
* Boundaries.
* Connections to surrounding streets.

Do not scatter objects randomly.
Create believable British park layouts.
7.3 Road and path integration
Roads, pavements and pedestrian routes must connect correctly.
Check:

* Pavement continuity.
* Kerb transitions.
* Junction crossings.
* Path connections.
* Building entrances.
* Parking.
* Park entrances.
* Industrial access.
* Waterfront access.

The world must function as a connected physical environment.
7.4 Preserve the town’s intended identity
The town should reflect believable North East English urban development.
Do not turn it into a generic American city.
Do not default to giant circular estates or artificial road layouts.
Use real British street and neighbourhood patterns.
However, do not undertake another complete world redesign until the current geometry and generation systems have been audited.
First identify which existing systems can be repaired and which genuinely need reconstruction.

8. SCENE AND SYSTEM INTEGRATION AUDIT
Investigate whether the previous eight agents created incompatible or duplicated systems.
Look for:

* Duplicate controllers.
* Duplicate input managers.
* Duplicate UI managers.
* Duplicate EventSystems.
* Duplicate player prefabs.
* Conflicting animation systems.
* Multiple camera controllers.
* Multiple cursor managers.
* Competing navigation systems.
* Duplicate world generators.
* Inconsistent material libraries.
* Broken prefab references.
* Incorrect scene references.
* Outdated scripts still running.
* Unused replacement systems.

Create a dependency map.
Identify which systems communicate with one another and how.
Consolidate where necessary.
Do not delete existing functionality without establishing what depends on it.

9. TESTING AND REPRODUCTION
Every fix must be tested.
Create a repeatable test suite.
At minimum:
Gameplay

* Start game.
* Move.
* Look around.
* Interact.
* Open phone.
* Close phone.
* Open other HUD elements.
* Close menus.
* Pause.
* Resume.
* Enter vehicle.
* Exit vehicle.

Rendering

* Load outdoor environment.
* Check daylight.
* Check materials.
* Check skybox.
* Check shadows.
* Check terrain.
* Check vegetation.
* Check representative building materials.

Characters

* Spawn NPC.
* Walk NPC along a straight path.
* Turn NPC.
* Walk NPC through a junction.
* Walk NPC through a park.
* Check animation alignment.

Environment

* Follow major pedestrian paths.
* Check park entrances.
* Check road crossings.
* Check pavement continuity.
* Check navigation connectivity.
* Check building access.

Test repeatedly.
Record failures with screenshots and logs.
Do not claim something is fixed based solely on code inspection.

10. AGENT MANAGEMENT AND WORK OWNERSHIP
The previous eight-agent approach produced too many unresolved issues.
Do not allow all agents to make simultaneous changes across shared systems.
The main Claude instance is now the project director and integration authority.
Use agents selectively.
Assign exclusive file and subsystem ownership.
Recommended responsibilities:
Agent 1 — Project audit and Git history
Identify regressions, previous working versions and project dependencies.
Agent 2 — Gameplay input and UI
Repair controls, input maps, mouse capture, phone and HUD interaction.
Agent 3 — Rendering and materials
Investigate the grey outdoor environment and rendering regressions.
Agent 4 — Character movement and animation
Repair sideways walking, orientation, animation and NPC movement.
Agent 5 — World layout and navigation
Audit roads, paths, parks and pedestrian connectivity.
Agent 6 — Integration architecture
Identify duplicated systems, dependencies and incompatible implementations.
Agent 7 — Automated testing and validation
Create reproducible tests and verify all repairs.
Agent 8 — Independent review
Inspect completed work and identify remaining defects.
Agents must communicate through documented findings and agreed interfaces.
The project director must review and integrate changes.
Do not merge unvalidated work.
Do not allow one agent to silently overwrite another agent’s implementation.

11. RECOVERY MILESTONES
Work in this exact order.
Milestone 1 — Project baseline

* Project opens.
* Scenes load.
* Scripts compile.
* No critical missing references.
* Current defects documented.
* Git checkpoint created.

Milestone 2 — Gameplay recovery

* Controls work consistently.
* Mouse and keyboard function.
* Phone can be opened.
* HUD is clickable.
* Cursor state changes correctly.
* Menus do not break camera controls.

Milestone 3 — Rendering recovery

* Outdoor environment has believable colour.
* Materials render correctly.
* Lighting is consistent.
* Skybox and environment settings work.
* No widespread shader failures.

Milestone 4 — Character recovery

* Pedestrians face the correct direction.
* Walking animation matches movement.
* Turning works naturally.
* NPCs navigate without constant spinning or sideways movement.

Milestone 5 — Environment recovery

* Roads connect logically.
* Paths have meaningful destinations.
* Parks are coherent.
* Pedestrian navigation works.
* Environmental geometry is consistent.

Milestone 6 — Full regression testing
Retest everything.
Check that repairing one system has not broken another.
Milestone 7 — Final project report
Provide:

* Problems found.
* Confirmed causes.
* Changes made.
* Files modified.
* Tests performed.
* Tests passed.
* Tests failed.
* Remaining issues.
* Known limitations.

Do not claim full recovery until the validation suite passes.

FINAL DIRECTIVE
Hard Graft already has substantial work invested in it.
Do not throw away that work unnecessarily.
Do not keep adding systems on top of unstable foundations.
Do not disguise technical problems with cosmetic changes.
Do not declare success because the Unity project opens.
Your responsibility is to make the actual game reliable.
The player must be able to control the game.
The mouse must work properly with the HUD.
The environment must render correctly.
Characters must move naturally.
Roads, parks and pedestrian routes must make sense.
The different systems must work together.
Stabilise the game first. Prove that it works. Only then resume the larger AAA visual and world-development programme.
