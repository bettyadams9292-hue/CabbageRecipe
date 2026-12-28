# Hard Graft: master GAME DESIGN SOURCE OF TRUTH, DEVELOPMENT STANDARDS & TECHNICAL REFERENCE
Document purpose: Permanent reference for all Hard Graft development, including world generation, characters, gameplay, vehicles, environments, animation, AI, missions, progression, optimisation and future expansion.
Applies to: Leeko, Derek and any other developer, AI agent or contributor working on Hard Graft.

## 1. THE PURPOSE OF THIS DOCUMENT
This document establishes the permanent development direction, design standards, technical expectations and intended mechanics for Hard Graft.
It is not a request to immediately implement every feature listed here.
It is not a list of tasks that must all be completed in one development session.
It is not permission to redesign the game, invent new gameplay or replace existing systems.
It exists as a shared reference that developers should consult whenever they work on any part of Hard Graft.
The purpose is to ensure that development remains consistent, that both developers understand what the game is intended to become, and that the same standards are followed without requiring the user to repeatedly explain the requirements.
Every task should be approached with an understanding of the wider game, its original identity, its existing mechanics and the intended quality standard.
For example:

* If Derek starts working on character animations, this document should inform the intended animation quality, character behaviour, movement requirements and gameplay context.
* If Leeko starts working on vehicle models, this document should inform the vehicle quality, UK authenticity, vehicle categories, environmental context and performance requirements.
* If Derek starts improving pedestrian AI, this document should inform the intended behaviour, realism and relationship between pedestrians and the existing game world.
* If Leeko starts improving buildings, this document should inform the North East architectural identity, material quality, geographical context and environmental standards.
* If either developer encounters an existing mechanic, they should understand whether it needs preserving, improving or extending rather than automatically replacing it.

The developers should be able to use this document as a reference independently, without needing the user to manually specify every design consideration for each individual task.

## 2. THE ORIGINAL 2D GAME IS THE CANONICAL SOURCE OF TRUTH
This is the most important principle in the entire document.
The original 2D Hard Graft game is the authoritative source for what Hard Graft actually is.
The 3D version is intended to become a more immersive, visually advanced and technically ambitious version of the same game.
It must remain the same game.
The original 2D version defines the established:

* Game identity.
* Storyline.
* Characters.
* Character relationships.
* Locations and important places.
* Quests.
* Missions.
* Objectives.
* Gameplay mechanics.
* Player abilities.
* Progression.
* Economy.
* Items.
* Activities.
* Interactions.
* Rules.
* Narrative events.
* Dialogue and established terminology.
* Overall tone and personality.

These are not elements to freely reinterpret.
They are the foundation upon which the 3D version is developed.
### 2.1 The original game must always be consulted
Whenever a developer works on a feature that relates to existing gameplay, story, characters, missions, quests, locations, interactions or mechanics, the original 2D game must be consulted.
This includes inspecting the actual game, its available source code, relevant scripts, assets, documentation and existing implementation where accessible.
Do not rely on assumptions about what the original game contains.
Do not rely solely on the developer’s recollection.
Do not invent a replacement because the original implementation is in 2D.
If the original game contains an established mechanic, understand what it does, how it works, why it exists and how the player experiences it before translating it into 3D.
If a feature is not understood, investigate it before making design decisions.
If the original implementation cannot be accessed or verified, identify that limitation rather than pretending to know what it contains.
### 2.2 No fabricated game content
Developers must not independently invent:

* New storylines.
* New characters.
* New quests.
* New missions.
* New factions.
* New locations with narrative significance.
* New character histories.
* New relationships.
* New gameplay rules.
* New progression systems.
* New objectives.
* New narrative events.

Unless the user explicitly authorises new content, the established 2D game remains the authority.
Technical improvements are encouraged. Changes to the actual identity and content of the game are not.
For example, improving an existing character’s animation is a technical and presentation improvement.
Inventing a new personality, backstory or storyline for that character is a game-design change and must not happen without authorisation.
### 2.3 Faithful 2D-to-3D translation
The objective is not to reproduce the original 2D presentation literally.
It is to preserve the original game’s actual mechanics and experience while translating them into a fully realised 3D environment.
This means:

* Existing 2D gameplay mechanics should have appropriate 3D implementations.
* Existing quests should retain their original objectives and narrative purpose.
* Existing characters should retain their established identities.
* Existing progression should remain consistent.
* Existing activities should remain recognisable.
* Existing interactions should retain their intended functionality.
* Existing rules should not be changed simply because the game now uses 3D.

Where a mechanic needs adapting for a 3D environment, the implementation can change, but the underlying gameplay purpose and behaviour must remain faithful.
The presentation can evolve. The game itself must remain Hard Graft.

## 3. HOW THIS DOCUMENT SHOULD BE USED DURING DEVELOPMENT
This document should function as a persistent development reference, not a one-off implementation instruction.
Whenever Leeko or Derek begins a new task, or continues an existing one, they should consider the relevant sections of this document before making implementation decisions.
The reference should be applied automatically.
The user should not have to repeat the same requirements every time a developer works on a related feature.
### 3.1 Task-reference process
When beginning a task:

1. Identify what the task is intended to achieve.
2. Identify which parts of this document are relevant.
3. Consult the original 2D game if the task relates to established game content or mechanics.
4. Inspect the existing 3D implementation.
5. Understand what has already been completed by either developer.
6. Establish the intended final behaviour and quality standard.
7. Work within the existing architecture.
8. Preserve working systems and improve them where appropriate.
9. Verify that the resulting implementation remains consistent with the original game.

This is a reference process, not a requirement to perform a complete project audit for every minor task.
The depth of inspection should be appropriate to the task.
### 3.2 Example: Derek starts a character animation task
If Derek begins working on character animations, he should not need the user to explain the animation requirements again.
He should automatically consult:

* The original 2D game to understand the character’s role and gameplay.
* This document’s character and animation standards.
* Existing character models and rigs.
* Existing movement and interaction mechanics.
* Existing animation controllers and gameplay dependencies.

He should then determine which animations are necessary to support the actual game.
The intended quality standard should already be understood:

* Properly modelled human characters.
* Correct proportions and established world scale.
* Convincing skeletal rigs.
* Natural movement.
* Proper animation transitions.
* Context-sensitive animations.
* Appropriate movement and interaction behaviour.
* No visibly broken deformation or clipping.

He should improve the existing animation system rather than inventing unrelated animations or rebuilding the character controller unnecessarily.
The user should not have to provide those requirements again.
### 3.3 Example: Leeko starts working on vehicles
Leeko should automatically consult:

* The established North East England setting.
* The existing vehicle library.
* Existing traffic and vehicle systems.
* The vehicle quality requirements.
* The intended mix of vehicles on British roads.
* Performance and rendering standards.

He should not create random vehicles that do not suit the setting or duplicate models that already exist.
### 3.4 Example: Derek starts working on quests
Derek must consult the original 2D game before changing or implementing quest content.
The original quest objectives, story context, characters and outcomes must be preserved.
He can improve the 3D presentation, interactions, mission systems and technical implementation, but cannot independently rewrite the quest or create an alternative storyline.

## 4. EXISTING PROJECT WORK MUST BE PRESERVED
Hard Graft is already under active development.
Leeko and Derek have already implemented mechanics, systems, assets and features.
This document must not be interpreted as an instruction to rebuild everything from scratch.
The intended approach is continuous improvement.
Every feature should be understood in terms of its existing implementation and its desired final standard.
Three implementation categories
Existing and working
Preserve it. Do not duplicate or restart it. If it already meets the required standard, there may be no reason to change it.
Existing but incomplete or below standard
Improve the current implementation. Retain working functionality and address the actual weaknesses.
Not yet implemented
Use this document and the original game as references to establish what is required. Add the feature only when it is appropriate and consistent with the game’s established design.
Preservation requirements

* No unnecessary rewrites.
* No unnecessary replacement of working systems.
* No duplicate mechanics.
* No destructive asset changes.
* No removal of existing functionality for convenience.
* No unnecessary changes to world scale.
* No overwriting completed work without understanding its dependencies.
* No assumptions that another developer’s work is disposable.

If replacing an existing implementation is genuinely necessary, the reason should be clear and the migration should preserve existing functionality wherever possible.

## 5. DEVELOPER RESPONSIBILITIES
### LEEKO — THE WORLD AND ITS ENVIRONMENT
Leeko is the primary developer responsible for the physical world.
This includes:

* Terrain and geographical layout.
* World generation.
* Roads and road networks.
* Buildings and architecture.
* Residential, commercial and industrial environments.
* Environmental assets.
* Street furniture and infrastructure.
* Vehicles and vehicle libraries.
* Traffic and vehicle behaviour.
* Weather and environmental effects.
* Lighting and rendering.
* World streaming.
* Environmental optimisation.

Leeko’s work should always reflect the established North East England setting and the existing geographical and gameplay requirements.
### DEREK — THE PEOPLE, ANIMALS AND GAMEPLAY
Derek is the primary developer responsible for the life and gameplay within the world.
This includes:

* Playable characters.
* Character modelling.
* Character customisation.
* Character rigs and animations.
* NPCs and pedestrians.
* Animal models and behaviour.
* AI systems.
* Combat.
* Missions and quests.
* Player progression.
* Interactions.
* Gameplay mechanics.
* Camera systems.
* Gameplay feedback.
* Future multiplayer gameplay architecture.

Derek’s work must always remain consistent with the original 2D game and its established mechanics.
### Shared responsibilities
Both developers should consider:

* Performance.
* Physics and collisions.
* World interaction.
* Navigation.
* Rendering compatibility.
* Animation integration.
* System dependencies.
* PC and console scalability.
* Testing and bug fixing.

Responsibility boundaries should be respected, with collaboration when integration requires it.

## 6. THE WORLD: NORTH EAST ENGLAND
The game world should represent a believable and detailed North East England environment.
Geographical inspiration includes:

* Newcastle upon Tyne.
* Wallsend.
* North Shields.
* Tynemouth.
* Howdon.
* Willington Quay.
* Forest Hall.
* Longbenton.
* Surrounding towns, suburbs, estates and industrial areas.

The world must reflect genuine British geography, architecture and infrastructure.
This includes:

* Correct UK road layouts.
* Left-hand traffic.
* Realistic T-junctions and roundabouts.
* Residential crescents and estates.
* Industrial estates.
* Terraced housing.
* Semi-detached properties.
* Detached homes.
* Flats and apartment buildings.
* Local shops.
* Commercial streets.
* Parks and open spaces.
* Industrial buildings.
* Bus infrastructure.
* British road signs and markings.
* Appropriate street furniture.
* Realistic property boundaries.

The world should feel geographically coherent rather than like a collection of unrelated procedural assets.
Existing world scale and established geographical decisions should be preserved.

## 7. VISUAL AND TECHNICAL QUALITY STANDARDS
This section establishes the intended quality of the 3D game.
It is a reference for evaluating and improving assets and systems as they are developed.
### 7.1 Models and assets
The target is highly detailed, convincing 3D assets.
Avoid:

* Primitive low-poly appearance.
* Cartoon-like models.
* Inflated geometry.
* Distorted proportions.
* Broken meshes.
* Poor UV mapping.
* Blurry or stretched textures.
* Generic materials.
* Unnatural deformation.
* Obvious procedural repetition.

When an asset looks broken, the underlying issue should be addressed.
Do not disguise bad geometry with lighting changes or cosmetic adjustments.
### 7.2 Materials and textures
Use appropriate combinations of:

* Albedo/base colour.
* Normal maps.
* Roughness maps.
* Metallic maps.
* Ambient occlusion.
* Surface imperfections.
* Detailed material variation.

Use 2K and 4K textures where justified by visual importance and viewing distance.
Texture resolution should be balanced against memory and performance.
### 7.3 Rendering and lighting
The intended visual techniques include:

* Physically Based Rendering.
* HDRI environment lighting.
* Soft directional shadows.
* Ambient occlusion.
* Normal mapping.
* Roughness mapping.
* ACES filmic tone mapping.
* Colour grading.
* Volumetric fog.
* Emissive lighting and controlled bloom.
* Fresnel effects.
* Reflections.
* Water caustics.
* God rays.

These are reference techniques for appropriate rendering improvements, not a requirement to force every effect into every scene.
### 7.4 Environmental effects
Where appropriate, the world should support:

* Rain.
* Wet surfaces.
* Puddles.
* Reflections.
* Fog.
* Wind.
* Atmospheric depth.
* Particles.
* Dynamic lighting conditions.
* Day and night presentation.

Effects should contribute to the atmosphere rather than exist simply because they are technically possible.

## 8. CHARACTER, ANIMATION AND ANIMAL STANDARDS
These standards apply whenever character or animal work is undertaken.
### 8.1 Human characters
The intended standard is realistic human models with:

* Correct anatomy.
* Consistent scale.
* Defined facial features.
* Realistic skin materials.
* Convincing eyes.
* Proper hair.
* Facial hair.
* Detailed clothing.
* Appropriate rigging.
* Natural deformation.

Character customisation should support the existing game’s design and include appropriate options for:

* Facial features.
* Eyes.
* Hairstyles.
* Hair colours.
* Facial hair.
* Skin appearance.
* Body proportions.
* Clothing.
* Accessories.

Existing customisation functionality should be improved rather than unnecessarily replaced.
### 8.2 Animation
Animation systems should support:

* Natural walking.
* Running.
* Turning.
* Standing.
* Sitting.
* Interactions.
* Combat.
* Context-sensitive movement.
* Appropriate transitions.
* Animation blending.
* IK where appropriate.
* Correct foot placement.
* Facial animation where supported.

Animation requirements should be derived from the actual gameplay and characters in the original game.
Do not invent unnecessary animations disconnected from the game.
### 8.3 Animals
Animals must have appropriate anatomy, models, materials, rigs and animations.
Dogs and other animals must not be reduced to primitive shapes simply to achieve basic movement.
Where suitable models or animation sets are unavailable, the asset should be researched or created to an appropriate standard.
Existing working animal systems should be preserved while their models, deformation and behaviour are improved.

## 9. GAMEPLAY AND AI STANDARDS
The original 2D game determines the actual gameplay requirements.
The following techniques establish how those mechanics may be implemented or improved in 3D.
Relevant systems include:

* Finite state machines.
* NavMesh pathfinding.
* Steering behaviours.
* Vision cones.
* Attack telegraphing.
* AI directors.
* Animation blending.
* Context-sensitive interactions.
* Object pooling.
* Collision and physics systems.
* Gameplay feedback.
* Progression systems.
* Difficulty balancing.

These techniques should be applied where they support established Hard Graft gameplay.
For example, a combat system should retain the original game’s combat rules while benefiting from improved 3D animation, feedback, responsiveness and presentation.
A mission system should preserve the original mission structure while using improved 3D navigation, interactions, animation and environmental presentation.

## 10. THE 60 GAME-DEVELOPMENT TECHNIQUES REFERENCE
The following techniques form the technical reference library for Hard Graft.
They should be considered whenever a related development task arises.
They are not a mandatory implementation checklist and do not override the original game’s design.
Visual realism

1. Procedural noise.
2. Normal mapping.
3. Roughness maps.
4. Ambient occlusion.
5. Soft directional shadows.
6. Subsurface scattering.
7. Planar reflections.
8. Water caustics.
9. Fresnel rim lighting.
10. Volumetric fog.
11. Emissive bloom.
12. ACES filmic tone mapping.

Lighting and effects

13. PBR materials.
14. HDRI environment maps.
15. Triplanar mapping.
16. GPU particles.
17. Decals.
18. God rays.
19. Colour grading and LUTs.
20. Cel shading, only where appropriate to a deliberate visual style.
21. Parallax scrolling, where appropriate.

Gameplay feel

22. Coyote time, only where relevant.
23. Jump buffering, only where relevant.
24. Variable jump height, only where relevant.
25. Acceleration curves.
26. Hit stop.
27. Trauma-based screen shake.
28. Squash and stretch, where appropriate.
29. Invincibility frames, where appropriate.
30. Forgiving hitboxes, where appropriate.

Camera

31. Camera look-ahead and dead zones.
32. Spring-arm camera.
33. Field-of-view kick.

AI and procedural systems

34. Finite state machines.
35. NavMesh pathfinding.
36. Steering behaviours.
37. Attack telegraphing.
38. Vision cones.
39. AI directors.
40. Seeded procedural generation.
41. Wave function collapse for suitable modular content.
42. Poisson disc sampling.

Player retention and progression

43. Core gameplay loop.
44. Onboarding.
45. Difficulty curve.
46. Dynamic difficulty adjustment.
47. Risk and reward.
48. Combo multiplier.
49. Loot tables with pity timers, where appropriate.
50. Meta progression.

Performance

51. Delta time.
52. Fixed timestep.
53. Object pooling.
54. Instanced meshes.
55. Level of Detail.
56. Texture and mesh compression.
57. Spatial partitioning.

Multiplayer preparation

58. Authoritative server architecture.
59. Client-side prediction.
60. Entity interpolation.

Each technique should be considered in context.
A technique should not be implemented simply because it appears in this list.
For example, platform-specific jumping mechanics are not automatically relevant to Hard Graft. Likewise, cel shading should not be introduced into a game whose established visual direction is realistic.
The reference exists to inform development decisions and improve the quality of relevant systems.

## 11. PERFORMANCE AND TECHNICAL FOUNDATIONS
Hard Graft is intended for PC and console.
The project should aim for stable performance, with 60 FPS as an important target where hardware and scene complexity permit.
Relevant considerations include:

* CPU utilisation.
* GPU utilisation.
* RAM usage.
* VRAM usage.
* Draw calls.
* Triangle counts.
* Texture memory.
* Physics calculations.
* AI update frequency.
* Object counts.
* Rendering overhead.
* Garbage collection.
* Scene loading.
* Asset streaming.

Appropriate optimisation techniques should be considered as part of normal development.
These include:

* LOD.
* Instancing.
* Object pooling.
* Mesh compression.
* Texture compression.
* Occlusion culling.
* Spatial partitioning.
* Efficient physics.
* Efficient AI updates.
* World streaming.

Optimisation must not unnecessarily compromise visual quality or remove established gameplay.

## 12. MULTIPLAYER AND FUTURE EXPANSION
Future multiplayer functionality is part of the broader development direction.
The project should be developed with awareness of:

* Authoritative server architecture.
* Client-side prediction.
* Entity interpolation.
* Networked character behaviour.
* Synchronisation.
* Replication.
* Future online progression.

However, the current implementation should not be unnecessarily complicated by premature multiplayer infrastructure.
The important principle is to avoid technical decisions that make future expansion unnecessarily difficult.
The original game’s mechanics and identity remain the authority regardless of whether a feature is experienced in single-player or multiplayer.

## 13. PROJECT PROTECTION AND CONTINUOUS DEVELOPMENT
All development should respect the existing Unity project.
The project is an ongoing body of work, and its progress must be protected.
The reference standards do not authorise unrestricted changes.
Development should follow these principles:

* Inspect relevant files and dependencies before modifying them.
* Preserve existing functionality.
* Use version control and safe checkpoints for significant changes.
* Avoid unnecessary changes outside the current task.
* Test affected systems.
* Verify visual results in Unity.
* Verify gameplay behaviour in context.
* Document significant changes.
* Identify unfinished work honestly.
* Maintain compatibility between Leeko’s and Derek’s systems.

If a task is interrupted, the next development session should be able to establish what was completed and safely continue without repeating or losing work.

## 14. THE AUTHORITY ORDER FOR DEVELOPMENT DECISIONS
When different sources of information or instructions appear to conflict, use the following order.
1. The original 2D Hard Graft game
The definitive source for the game’s identity, story, characters, quests, missions, mechanics, rules and established content.
2. Explicit decisions and instructions from the user
The authority for approved changes, new content, revised direction and exceptions.
3. The existing 3D Unity project
The authority for what has already been implemented, how the current systems work and what needs preserving.
4. This master development reference
The permanent guide for technical quality, intended standards, responsibilities, development principles and implementation approaches.
5. General game-development knowledge and external references
Useful for researching better techniques, assets and implementation methods, but never a reason to contradict the original game or established user decisions.
A technical recommendation must never silently become a change to Hard Graft’s game design.

## 15. FINAL PRINCIPLE
Hard Graft is one game.
The original 2D version establishes what that game is.
The 3D version brings the same game into a richer, more immersive and technically advanced environment.
The storyline does not become a different storyline.
The characters do not become different characters.
The quests do not become unrelated quests.
The gameplay does not become a different game.
The world, presentation, animations, models, rendering and technical implementation can evolve significantly, but the identity and established substance of Hard Graft must remain intact.
Leeko and Derek should use this document as a shared reference throughout development.
They should not wait for the user to repeat the requirements for every task.
They should consult the relevant standards automatically, understand the original game, inspect existing work and apply the appropriate improvements within their responsibilities.
The goal is not to build a different game that happens to share the Hard Graft name. The goal is to faithfully evolve the actual Hard Graft game into its full 3D form.
Preserve the game. Respect its source. Improve its execution. Never invent its identity.
