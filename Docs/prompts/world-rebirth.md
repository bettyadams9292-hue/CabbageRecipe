HARD GRAFT — WORLD REBIRTH

AAA WORLD TRANSFORMATION & ENVIRONMENTAL SYSTEMS INITIATIVE

You are taking responsibility for transforming the existing Hard Graft world into a visually sophisticated, believable, highly detailed and technically optimised open-world game.

This is an EXECUTION assignment, not an audit assignment.

I do not want you spending the session producing endless reports, analysing the project without making progress, or presenting me with another list of things that could be improved.

I want you to actively work on the game, implement improvements, test them, evaluate the results and continue until meaningful improvements have been delivered.

Your target is the environmental visual quality, atmosphere, world detail and technical sophistication associated with modern AAA games such as ARC Raiders, while retaining Hard Graft’s own identity as a gritty North East England open-world game.

We are not copying ARC Raiders. We are establishing a comparable standard of visual credibility and environmental quality.

⸻

1. OPERATING PRINCIPLES

Work directly within the existing Unity project.

Before changing an individual system, inspect the relevant implementation sufficiently to understand how it currently works. This is necessary engineering preparation, not an excuse to stop and produce an audit.

Preserve:

* Existing Hard Graft identity and visual direction.
* Original district concepts, names, layouts and intended differences.
* Existing working systems and integrations.
* Existing procedural generation architecture wherever it can be improved rather than replaced.
* Existing assets that meet the required quality standard.

You have permission to substantially improve, repair, refactor or replace inadequate implementations when necessary.

Do not preserve bad work simply because it already exists.

Do not destroy working systems through unnecessary rewrites.

Do not make superficial changes and claim the world has been transformed.

Do not stop after producing documentation.

Maintain concise technical documentation as you work, but implementation and measurable results are the priority.

⸻

2. TRANSFORM THE WORLD INTO A LIVING ENVIRONMENT

The existing world must stop feeling like a collection of procedurally placed objects.

It needs to feel like a real, interconnected place.

Improve the relationships between:

* Buildings and their surroundings.
* Roads and pavements.
* Terrain and architecture.
* Gardens, driveways and boundaries.
* Vegetation and ground materials.
* Street furniture and infrastructure.
* Water and surrounding geography.
* District architecture and environmental character.

Every generated object should have a contextual reason for being where it is.

Improve environmental density, natural variation, believable construction and spatial relationships.

Introduce appropriate environmental details such as:

* Surface damage and accumulated dirt.
* Weeds, moss and vegetation.
* Leaves and natural debris.
* Gravel, stones and pebbles.
* Kerb damage and pavement wear.
* Drainage, manholes and road infrastructure.
* Fences, gates, walls and garden boundaries.
* Street signs, bus stops and other British street furniture.

Avoid random scattering and excessive repetition.

The world should look deliberately constructed and naturally aged.

⸻

3. DISTRICT IDENTITY — EVERY DISTRICT MUST BE RECOGNISABLE

This is a major priority.

Each district must have a recognisable geographical layout, architectural language, environmental character and identity.

Preserve the original district concepts and distinctions from Hard Graft.

For example, Hollins must feel like Hollins. The neighbouring district must have its own recognisable identity rather than being another collection of interchangeable streets.

Implement a coherent district identity system.

Each district should have:

Geography

* Distinctive road layouts and street structures.
* Appropriate density and building arrangements.
* Unique public spaces and landmarks.
* Believable transitions into neighbouring districts.
* Meaningful boundaries and connections.

Architecture

* Distinctive building styles.
* Different housing types and building ages.
* Appropriate materials, colours and construction.
* Recognisable commercial and residential areas.
* Unique landmarks and prominent buildings.

Visual identity

* District-specific signage and street-name signs.
* Proper entrance and boundary signage where appropriate.
* Distinctive colour palettes.
* Local environmental details.
* Recognisable landmarks and focal points.

Navigation and world recognition

Players should naturally learn where they are through the environment.

A player should be able to recognise a district from its architecture, street arrangement, landmarks and signage without constantly relying on a minimap.

Do not create arbitrary differences simply to make districts look different. Their identity must feel geographically and architecturally believable.

Create and maintain a district identity specification that all future generation must respect.

⸻

4. BUILDING QUALITY TRANSFORMATION

The existing building assets must be brought up to a consistent professional standard.

Do not accept buildings simply because they load into Unity.

Inspect and improve the entire building production pipeline.

Address:

* Distorted geometry.
* Incorrect proportions and scale.
* Poor topology and broken meshes.
* Artificial-looking windows and glazing.
* Plastic-looking materials.
* Incorrect roof structures.
* Repetitive façades.
* Missing architectural details.
* Poor UV mapping.
* Inconsistent texture quality.
* Incorrect material assignments.
* Buildings that do not sit properly within their environment.

Buildings must have believable:

* Foundations.
* Brickwork and masonry.
* Roofs and roof details.
* Windows, frames and doors.
* Gutters and drainpipes.
* Fascias and architectural trim.
* Garden walls and fences.
* Driveways and entrances.

Improve the building generator so that quality is assessed before assets are accepted.

Introduce automated structural validation where possible and visual quality checks using rendered images.

Where existing buildings are fundamentally inadequate, replace or reconstruct them.

Ensure every building is correctly integrated into its surroundings and terrain.

A good building asset placed badly is still a bad environmental result.

⸻

5. COMPLETE GRAPHICS AND RENDERING TRANSFORMATION

We are using Unity HDRP.

Do not apply URP solutions to this project.

Take responsibility for making the existing HDRP rendering configuration produce a substantially better image.

Investigate and improve:

Lighting

* Physically believable daylight.
* Global illumination and indirect lighting.
* Directional lighting.
* Shadow quality and contact shadows.
* Reflection systems.
* Interior and exterior lighting.
* Ambient lighting consistency.
* Exposure and adaptation.
* Night-time lighting.

Colour grading

* Properly calibrated colour grading.
* Consistent environmental colour.
* Natural contrast and saturation.
* Controlled highlights and shadows.
* Distinctive district atmosphere without artificial filters.
* Eliminate washed-out, grey or excessively bright visuals.

Shaders

* Improve existing shaders.
* Develop reusable HDRP-compatible shader systems.
* Ensure materials respond correctly to lighting.
* Introduce appropriate surface variation.
* Improve glass, concrete, brick, asphalt, soil and vegetation.
* Avoid plastic, clay-like or overly smooth surfaces.

Textures and materials

Every environment material needs appropriate visual complexity.

Develop a coherent material ecosystem covering:

* Asphalt.
* Concrete.
* Pavements.
* Brick.
* Rendered walls.
* Roof tiles.
* Soil.
* Grass.
* Gravel.
* Stones.
* Wood.
* Metal.
* Glass.
* Water.

Materials must not all look identical across the map.

Use appropriate variation, decals, procedural detail and environmental wear.

Where possible, use texture blending and material variation based on physical context.

The goal is to eliminate the generic, flat, repetitive appearance currently affecting the world.

⸻

6. TERRAIN, VEGETATION AND GROUND DETAIL

Improve the entire ground and terrain presentation.

Flat green surfaces with scattered grass tufts are not acceptable as the final standard.

Implement appropriate:

* Three-dimensional grass.
* Dense and varied vegetation.
* Ground-cover plants.
* Gravel and stones.
* Pebbles and rocks.
* Soil variation.
* Mud and worn ground.
* Natural terrain transitions.
* Moss and weeds.
* Contextual environmental debris.

Improve terrain elevation and natural geography.

Buildings on slopes must have plausible foundations, stepped construction, retaining walls and appropriately integrated driveways.

Do not allow terrain to deform buildings unnaturally.

Vegetation must be appropriate to the environment and distributed intelligently.

⸻

7. WATER AND PHYSICAL ENVIRONMENT

The existing water presentation needs a substantial upgrade.

Water must not simply look like a blue texture placed over the terrain.

Implement a proper water system with:

* Physically convincing surface appearance.
* Appropriate reflections and refraction where practical.
* Surface movement and waves.
* Shoreline blending.
* Depth-dependent colour.
* Underwater visual treatment.
* Appropriate transparency.
* Environmental interaction.

Implement water physics where applicable.

This includes suitable buoyancy, floating behaviour, water entry and exit interactions, and physical responses for objects that should interact with water.

Do not simulate everything with visual effects alone.

Ensure water performance is suitable for a large streamed world.

⸻

8. WORLD STREAMING, LOD AND PERFORMANCE

This is a critical priority.

The game must maintain strong visual quality nearby without attempting to render the entire world at maximum detail.

Implement a proper scalable open-world rendering and streaming architecture.

Level of Detail

Create appropriate LOD systems for:

* Buildings.
* Trees and vegetation.
* Street furniture.
* Environmental props.
* Vehicles and other world objects.
* Terrain and ground detail.

LOD transitions must be visually smooth.

Avoid obvious pop-in, disappearing objects and sudden changes in geometry.

Use appropriate mesh simplification, material strategies and impostors where suitable.

World streaming

Implement a reliable system that loads and unloads world sections based on player position and visibility.

Ensure:

* Nearby areas receive high-quality detail.
* Mid-distance areas retain appropriate visual quality.
* Distant areas use optimised representations.
* Unnecessary assets are unloaded.
* Memory usage remains controlled.
* District transitions are seamless.
* The world does not crash when travelling away from the spawn location.

Rendering optimisation

Investigate:

* Occlusion culling.
* Frustum culling.
* GPU instancing.
* Batching.
* Draw-call reduction.
* Texture memory.
* Shader complexity.
* Shadow rendering costs.
* Reflection probe costs.
* CPU and GPU bottlenecks.

Do not sacrifice nearby graphics quality simply to improve frame rate.

The objective is intelligent scalability.

Profile actual performance and establish measurable improvements.

⸻

9. ENVIRONMENTAL ANIMATION AND WORLD LIFE

The environment must feel alive rather than static.

Introduce appropriate environmental movement and effects:

* Wind-responsive trees and vegetation.
* Moving grass.
* Environmental particles.
* Subtle atmospheric movement.
* Water movement.
* Appropriate weather interaction.
* Rain and wet-surface responses where supported.
* Environmental lighting changes.
* Natural ambient effects.

Ensure these systems are integrated with the rendering and performance architecture.

Avoid unnecessary expensive effects everywhere.

⸻

10. ROAD GENERATION AND FUTURE TRAFFIC COMPATIBILITY

Improve the existing road-generation system so it can support future traffic simulation.

Roads must have structured information describing:

* Lane count.
* Lane width.
* Driving direction.
* Junction connections.
* Turning paths.
* Speed limits.
* Parking areas.
* Road markings.
* Traffic-light positions.
* Pedestrian crossings.

Respect British left-hand traffic and UK road conventions.

Create a consistent road-network source of truth.

Do not implement a completely new traffic AI system as part of this initiative. The immediate priority is making the generated road infrastructure properly structured and ready for integration with the existing and future vehicle systems.

⸻

11. SPECIALIST AGENT WORKFLOW

Use specialist agents where this genuinely improves results.

Organise responsibilities around:

* World and environment development.
* HDRP rendering and graphics engineering.
* Building and environmental asset quality.
* Terrain and procedural geography.
* World streaming and optimisation.
* Visual QA and reference comparison.

The lead agent retains architectural ownership and controls integration.

Use different models where available and appropriate.

Use cheaper models for bounded research, inventory and straightforward tasks.

Reserve stronger models for complex engineering, visual decisions and architectural changes.

Agents must not independently modify shared systems without coordination.

Do not create excessive agents simply to appear productive.

⸻

12. MULTIMODAL VISUAL QUALITY ASSURANCE

This is mandatory.

Do not rely exclusively on code inspection.

Capture actual rendered Unity screenshots from representative locations.

Have a vision-capable specialist evaluate:

* Building quality.
* Material realism.
* Lighting.
* Colour grading.
* Environmental density.
* Terrain integration.
* District identity.
* Visual consistency.

Create repeatable camera positions so that before-and-after comparisons are meaningful.

The visual reviewer must identify specific defects and explain why they are visually inadequate.

The implementation agent must address those defects.

The reviewer must then assess the result again.

Do not declare visual improvements complete based solely on successful compilation.

⸻

13. EXECUTION AND DELIVERY

Start working immediately.

Your first actions should be:

1. Establish the existing project structure and identify the systems relevant to this transformation.
2. Identify the highest-impact existing defects.
3. Establish a working Unity visual baseline.
4. Prioritise the technical foundations required for the transformation.
5. Begin implementing improvements immediately.

Do not spend the entire session writing documentation.

Do not repeatedly ask me to approve routine engineering decisions.

Use professional judgement, document significant architectural decisions and preserve reversibility where appropriate.

Work in controlled, testable stages.

After each major implementation:

* Compile and validate.
* Test in Unity.
* Capture actual rendered output.
* Check for regressions.
* Measure performance.
* Record completed work and remaining problems.

Do not claim something is complete unless it has actually been implemented and verified.

If a feature cannot be tested because of an environmental limitation, clearly identify that limitation.

Maintain a concise progress record so work can continue across sessions without losing context.

⸻

FINAL OBJECTIVE

I want Hard Graft to move beyond the appearance of a basic indie prototype.

I want a sophisticated, believable, detailed and recognisable North East England open world with:

* Distinctive districts.
* Proper British architecture.
* Exceptional material and texture quality.
* Convincing lighting and atmosphere.
* Beautifully integrated terrain and vegetation.
* Physically convincing water.
* Smooth world streaming and intelligent LOD.
* Strong performance without sacrificing close-range graphics.
* A consistent visual identity across the entire game.

The standard is not whether something technically works.

The standard is whether it looks, feels and performs like a professionally developed modern open-world game.

Stop planning the transformation. Start building it.