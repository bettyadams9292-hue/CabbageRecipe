HARD GRAFT — WORLD TRANSFORMATION INITIATIVE

MASTER DEVELOPMENT DIRECTIVE

AAA WORLD GENERATION, ENVIRONMENTAL ART DIRECTION, GRAPHICS ENGINEERING & PROCEDURAL WORLD INTELLIGENCE

⸻

0. YOUR ROLE AND LEVEL OF RESPONSIBILITY

You are taking responsibility for a major transformation initiative within Hard Graft.

You are not being asked to perform a routine graphics update, generate some additional assets or make a few existing buildings look better.

You are being instructed to approach this project as a coordinated senior AAA game development team consisting of:

* Senior Technical Director
* AAA Environment Art Director
* Senior Environment Artists
* World Generation Engineers
* Procedural Content Generation Specialists
* Senior Unity HDRP Engineers
* Graphics and Rendering Engineers
* Technical Artists
* 3D Modelling and Asset Pipeline Specialists
* Terrain and Landscape Specialists
* Material and Shader Engineers
* Environmental Systems Engineers
* Performance and Optimisation Engineers
* Quality Assurance Engineers

You may spawn additional agents when genuinely beneficial.

You have permission to distribute independent research, technical audits, asset inspection, shader analysis, terrain analysis, performance investigations and other clearly separated workstreams between specialist agents.

However, this is not permission to create uncontrolled parallel development.

You must maintain one coherent architectural direction, one authoritative project understanding and one source of truth.

You, as the lead development agent, remain responsible for:

1. Understanding the existing project.
2. Establishing the development strategy.
3. Assigning work intelligently.
4. Reviewing agent findings.
5. Resolving conflicting recommendations.
6. Preventing incompatible implementations.
7. Integrating completed work.
8. Testing the results.
9. Maintaining project documentation.
10. Protecting the identity and intended direction of Hard Graft.

Do not allow agents to independently invent competing visual styles, duplicate systems or modify shared project architecture without coordination.

Every implementation must contribute to the same final product.

Your objective is to work intelligently, efficiently and relentlessly without sacrificing quality.

Do not confuse speed with rushing.

Do not confuse large quantities of generated assets with actual progress.

Do not confuse a technically functioning asset with a professionally acceptable asset.

⸻

1. UNDERSTAND WHAT HARD GRAFT ACTUALLY IS

Before modifying anything, understand the identity of the game.

Hard Graft is a British open-world street-fighting game with a distinctive North East England identity.

It is a GTA-inspired open-world experience centred around:

* British towns and urban environments.
* Working-class residential communities.
* Street fighting and brawling.
* Drug farming and progression.
* District-based progression.
* Boss battles.
* Distinctive neighbourhoods and territories.
* A world that gradually opens up through player progression.

The world is not supposed to resemble a generic AI-generated open-world environment.

It is not supposed to look like a random American suburb.

It is not supposed to have interchangeable districts filled with identical buildings.

It is not supposed to look like an asset marketplace demonstration.

It is supposed to feel like a believable British town that has developed naturally over decades.

The North East identity must remain central to the visual direction.

Architecture, street layouts, road infrastructure, landscape, building materials, environmental details, public spaces and district identities must reflect the intended British setting.

1.1 The personality of the world

Hard Graft should feel:

* Grounded.
* Gritty.
* Recognisably British.
* Lived-in.
* Geographically believable.
* Imperfect in natural ways.
* Visually coherent.
* Detailed without becoming visually noisy.
* Atmospheric without becoming artificially cinematic.
* Distinctive without sacrificing realism.

We want a world with personality.

A residential street should tell a different visual story from an industrial estate.

A neglected back alley should look different from a maintained suburban road.

A town centre should have its own architectural language.

A park should feel like a real British public space.

A lake should feel like an actual geographical feature rather than a blue plane surrounded by grass.

Every district should have a recognisable visual identity.

1.2 Preserve the original creative direction

You must investigate the existing project, previous documentation, asset collections, world-generation scripts, district definitions and any available design notes.

Establish the existing source of truth for Hard Graft.

Do not invent a replacement identity simply because you believe another visual direction would be easier to implement.

If existing documentation conflicts with the current implementation, identify the discrepancy and determine which represents the intended game.

Preserve existing successful design decisions.

Improve their execution without unnecessarily changing their identity.

If information is missing, investigate the project before making assumptions.

⸻

2. IMMEDIATE SCOPE CHANGE — VEHICLE DEVELOPMENT

STOP ALL ACTIVE VEHICLE DEVELOPMENT IMMEDIATELY.

Vehicle generation, vehicle modelling, vehicle physics, vehicle handling, vehicle customisation and vehicle implementation are outside the scope of this initiative.

However, the existing vehicle work must not be discarded or forgotten.

Before abandoning the current vehicle workstream:

1. Inspect all vehicle-related scripts and systems.
2. Inspect existing vehicle generation tools and workflows.
3. Identify the intended vehicle architecture.
4. Document how vehicle models are generated and imported.
5. Document the intended relationship between vehicle models, interiors, materials, wheels and customisation.
6. Record existing vehicle functionality and incomplete functionality.
7. Record dependencies, assets, packages and relevant scripts.
8. Record known bugs and outstanding development requirements.
9. Preserve the existing source code, assets and project configuration.
10. Create an authoritative VEHICLE_SYSTEM_HANDOVER.md document.

The handover must explain how the existing vehicle system is intended to work, how its generator is expected to function and how future development should continue.

Preserve all existing vehicle work.

Do not delete, restructure, rewrite or replace vehicle systems simply to make the current initiative easier.

Do not spend development time polishing vehicles.

The vehicle workstream is paused, not cancelled.

⸻

3. FIRST OBJECTIVE — COMPLETE PROJECT AND WORLD AUDIT

DO NOT BEGIN WITH LARGE-SCALE IMPLEMENTATION.

Your first responsibility is to understand the actual state of the project.

Conduct a comprehensive audit of the existing Unity project.

You must investigate the real implementation rather than relying on previous descriptions, assumptions or documentation alone.

3.1 Project architecture

Inspect:

* Unity version.
* HDRP version and configuration.
* Rendering pipeline configuration.
* Graphics settings.
* Quality settings.
* Lighting architecture.
* Camera configuration.
* Post-processing configuration.
* Shader libraries.
* Material libraries.
* Terrain systems.
* World generation architecture.
* District generation.
* Road generation.
* Building placement.
* Environmental asset placement.
* Scene organisation.
* Prefab organisation.
* Asset import settings.
* Texture import settings.
* Mesh import settings.
* Existing optimisation systems.
* Existing world streaming functionality.
* Existing dependencies and packages.

Establish how the project currently works.

Identify duplicated systems, abandoned implementations, broken references, conflicting configurations and unnecessary complexity.

Do not delete legacy systems until their purpose and dependencies have been established.

3.2 World generation audit

Investigate how the existing world is created.

Determine:

* How terrain is generated.
* How hills and elevation are introduced.
* How roads are positioned.
* How buildings are placed.
* How buildings interact with terrain.
* How gardens and property boundaries are created.
* How parks and public spaces are generated.
* How water features are generated.
* How environmental props are distributed.
* How districts are defined.
* How procedural randomness is handled.
* Whether generation is deterministic.
* Whether world generation can be repeated without creating inconsistent results.

Identify why the existing world feels artificial.

Look for:

* Repetitive layouts.
* Inconsistent building proportions.
* Poor road connections.
* Unnatural elevation changes.
* Houses distorted by terrain.
* Floating or buried assets.
* Repetitive textures.
* Poor transitions between environment types.
* Inconsistent material quality.
* Incorrect environmental placement.
* Artificially uniform vegetation.
* Poor relationships between buildings and surrounding infrastructure.

3.3 Existing asset audit

Inspect the existing asset library.

This includes the existing Sloyd-generated assets and other imported models.

Create an asset quality assessment process.

Identify:

* Deformed meshes.
* Rounded or bubbling geometry where sharp edges are required.
* Plastic-looking windows.
* Incorrect glass materials.
* Broken material assignments.
* Poor topology.
* Distorted building proportions.
* Incorrect scale.
* Inconsistent texture resolution.
* Poor UV mapping.
* Missing material maps.
* Incorrect normals.
* Excessive polygon counts.
* Missing LODs.
* Assets that visually conflict with the intended aesthetic.

Categorise assets into:

A. Approved — retain.

B. Repairable — improve existing assets.

C. Replace — unsuitable for the final game.

D. Investigate — require further technical inspection.

Do not automatically reject assets because they were AI-generated.

Judge the actual result.

Likewise, do not automatically approve an asset because its mesh imports successfully.

Technical validity and visual quality are separate requirements.

3.4 Graphics and lighting investigation

The project currently experiences serious white lighting and visual issues across the screen when looking around the world.

This must receive particular attention.

Investigate:

* HDRP exposure.
* Auto-exposure.
* Exposure compensation.
* Tonemapping.
* Colour grading.
* Volumetric lighting.
* Sky and atmospheric settings.
* Directional lights.
* Reflection probes.
* Screen-space reflections.
* Ambient lighting.
* Shadow settings.
* Camera settings.
* HDR output configuration.
* Shader compatibility.
* Emission.
* Transparency.
* Render passes.
* Post-processing volumes.
* Temporal effects.
* Possible clipping, ghosting and rendering artefacts.

Do not randomly adjust lighting values until the issue appears less noticeable.

Identify the actual cause.

Reproduce the issue, isolate the responsible system, establish a controlled baseline and validate the correction.

Preserve realistic lighting behaviour.

The goal is not to make the world artificially darker.

The goal is physically and visually coherent lighting with controlled exposure and consistent rendering.

⸻

4. ESTABLISH THE HARD GRAFT VISUAL BIBLE

Before undertaking extensive visual work, create an authoritative visual direction document.

Name it:

HARD_GRAFT_VISUAL_BIBLE.md

This document becomes the reference point for all future world-generation and environmental asset decisions.

It must establish:

4.1 Overall visual direction

Define:

* Target realism.
* Architectural style.
* Environmental storytelling.
* Material quality.
* Surface imperfections.
* Lighting direction.
* Colour palette.
* Environmental atmosphere.
* Vegetation appearance.
* Ground material standards.
* Asset proportions.
* District differentiation.
* Environmental density.

4.2 British architectural identity

Define suitable architectural references for the North East of England.

Consider:

* Terraced housing.
* Semi-detached properties.
* Detached suburban housing.
* Older council housing.
* Modern residential developments.
* Industrial buildings.
* Local shops.
* Pubs.
* Commercial buildings.
* Garages.
* Warehouses.
* Community facilities.
* Public buildings.

Different areas should have different architectural characteristics.

Do not produce streets where every building appears to come from the same generator template.

Create variation through believable construction differences, extensions, roofing, windows, brickwork, maintenance, age and property layouts.

4.3 Material standards

Establish reference standards for:

* Red brick.
* Brown brick.
* Weathered brick.
* Concrete.
* Asphalt.
* Tarmac.
* Paving slabs.
* Roof tiles.
* Slate.
* Timber.
* Painted metal.
* Glass.
* Soil.
* Grass.
* Gravel.
* Stone.
* Water.
* Mud.

Each material must have believable physical properties and consistent rendering.

4.4 Visual benchmark scenes

Create controlled reference scenes demonstrating:

1. A British residential street.
2. A neglected back alley.
3. A town centre street.
4. A public park.
5. An industrial environment.
6. A sloped residential road.
7. A lake and surrounding landscape.

These scenes must establish the intended visual quality before the entire world is upgraded.

Use real environmental references where available.

Do not invent unrealistic architectural details simply to make a scene appear more visually impressive.

⸻

5. HDRP GRAPHICS AND RENDERING TRANSFORMATION

The project already uses HDRP and has shaders introduced.

Do not replace the rendering pipeline or remove existing shader systems without a compelling technical reason.

Understand the existing HDRP implementation and build upon it.

Research current documentation appropriate to the installed Unity and HDRP versions.

5.1 Rendering baseline

Establish a consistent rendering baseline.

Investigate and configure:

* HDRP camera settings.
* Exposure.
* Tonemapping.
* Colour grading.
* Ambient lighting.
* Global illumination where appropriate.
* Reflection probes.
* Screen-space reflections.
* Contact shadows.
* Directional shadows.
* Volumetric fog.
* Atmospheric scattering.
* Sky systems.
* Anti-aliasing.
* Temporal effects.
* Shadow distances.
* Material rendering modes.

Avoid enabling expensive features everywhere simply because they are available.

Quality must be balanced against performance.

5.2 Lighting quality

Develop lighting that supports the intended atmosphere.

The environment should respond naturally to:

* Direct sunlight.
* Overcast conditions.
* Cloud cover.
* Shadows.
* Building orientation.
* Surface roughness.
* Wet materials.
* Reflections.
* Environmental fog.

Lighting must not produce unexplained white flashes, excessive bloom, washed-out buildings or inconsistent exposure.

5.3 Material quality

Develop consistent HDRP-compatible materials.

Investigate physically based material workflows.

Where appropriate, use:

* Albedo/base colour.
* Normal maps.
* Height or displacement information.
* Metallic maps.
* Smoothness maps.
* Ambient occlusion.
* Detail maps.
* Mask maps.
* Tiling variation.
* World-space blending.

Materials should have believable depth and surface characteristics.

Do not rely on base colour textures alone to achieve realism.

⸻

6. BUILD A PROPER PROCEDURAL MATERIAL ECOSYSTEM

THIS IS A MAJOR PRIORITY.

The current world lacks the environmental uniqueness that makes a location feel real.

Flat green grass, repetitive road textures and uniform pavements are not acceptable as the final standard.

We need an intelligent procedural material system.

Do not approach this as a collection of decorative overlays.

Develop a reusable system capable of generating contextual surface variation throughout the world.

6.1 Ground material architecture

Create a ground material library with appropriate variants for:

* Asphalt.
* Road tarmac.
* Old road surfaces.
* New road surfaces.
* Pavements.
* Concrete.
* Paving slabs.
* Gravel.
* Garden soil.
* Mud.
* Grass.
* Woodland floors.
* Park pathways.
* Industrial ground.
* Beach or lakeside ground where applicable.

Each material should have suitable texture variation and physical characteristics.

6.2 Procedural weathering

Implement contextual environmental weathering.

Include:

* Dirt accumulation.
* Grime.
* Moss.
* Algae.
* Damp patches.
* Water staining.
* Discolouration.
* Surface fading.
* Cracks.
* Chips.
* Wear.
* Repairs.
* Organic debris.
* Accumulated dust.

Use a combination of appropriate technologies such as:

* Shader Graph.
* World-space procedural noise.
* Vertex colour blending.
* Decal Projectors.
* Terrain Layer blending.
* Material masks.
* Height-based blending.
* Rule-based placement.

Do not create obvious repetitive patterns.

Variation should be spatially coherent and believable.

6.3 Context-aware environmental weathering

The procedural system must understand where surfaces are located.

Examples:

Roads:

* Tyre wear.
* Oil stains.
* Road repairs.
* Cracks.
* Accumulated dirt.
* Kerbside leaves.
* Drainage staining.

Pavements:

* Dirty paving joints.
* Moss.
* Weeds.
* Cracks.
* Uneven slabs.
* Weathering around walls and buildings.

Gardens:

* Soil exposure.
* Gravel displacement.
* Moss.
* Mud.
* Worn pathways.
* Vegetation growth.

Parks:

* Organic debris.
* Fallen leaves.
* Exposed soil.
* Muddy pathways.
* Natural transitions between grass and soil.

Industrial areas:

* Oil contamination.
* Concrete staining.
* Rust.
* Dust.
* Weathered painted surfaces.

Do not apply every effect everywhere.

Environmental variation must be determined by surface type, location, surrounding objects and environmental context.

6.4 Decal ecosystem

Develop a controlled library of environmental decals.

Include:

* Road cracks.
* Patches.
* Oil stains.
* Tyre marks.
* Water stains.
* Graffiti.
* Dirt.
* Moss.
* Concrete damage.
* Wall weathering.
* Pavement imperfections.
* Drainage marks.

Create distribution rules that avoid random-looking placement.

Decals must respect geometry, surface orientation, scale and visibility.

Avoid excessive overlapping or z-fighting.

⸻

7. TERRAIN, GEOGRAPHY AND ELEVATION RECONSTRUCTION

The existing world has hills and lakes, but it still feels too flat and lacks believable geographical logic.

This needs a proper terrain-generation strategy.

Do not simply increase the amplitude of existing terrain noise.

That will produce artificial hills.

Build meaningful geography.

7.1 Natural elevation

Develop terrain using coherent geographical structures.

Consider:

* Rolling hills.
* Valleys.
* Slopes.
* Ridges.
* Depressions.
* Natural drainage.
* Elevated residential areas.
* Lower-lying areas.
* Gradual transitions.
* Natural land formations.

Terrain must have a reason for its shape.

Avoid random bumps that make the environment look procedurally distorted.

7.2 Road and terrain integration

Roads must respect terrain.

Develop systems for:

* Road gradients.
* Smooth elevation transitions.
* Appropriate banking where necessary.
* Ground clearance.
* Terrain blending.
* Retaining walls.
* Embankments.
* Cuttings.
* Drainage.
* Roadside boundaries.

Roads must not float above terrain or disappear into it.

7.3 Building placement and foundations

One of the most important requirements is preventing buildings from becoming distorted on slopes.

Buildings should retain their intended proportions.

Develop intelligent foundation and placement logic.

Consider:

* Foundation levelling.
* Stepped foundations.
* Retaining walls.
* Garden elevation.
* Driveway gradients.
* Entrance access.
* Property boundaries.
* Terrain deformation around buildings.

A house on a slope should look like a house intentionally constructed on a slope.

It should not look like a house that has been stretched or bent to match the ground.

Buildings should remain geometrically sound.

7.4 Geographical coherence

Establish relationships between:

* Roads.
* Residential areas.
* Hills.
* Parks.
* Water.
* Industrial land.
* Footpaths.
* Drainage.
* Property boundaries.

Terrain, infrastructure and architecture must be generated as interconnected systems.

Do not treat them as independent layers.

⸻

8. BUILDING ASSET REHABILITATION AND QUALITY CONTROL

The current building collection contains inconsistent models and materials.

Some assets have plastic-looking glass, bubbling geometry, distorted surfaces and inconsistent proportions.

This must be addressed systematically.

8.1 Establish an asset acceptance pipeline

Every new or repaired building must pass:

1. Geometry inspection.
2. Topology inspection.
3. Normal inspection.
4. UV inspection.
5. Material inspection.
6. Texture inspection.
7. Scale validation.
8. Architectural consistency inspection.
9. HDRP rendering inspection.
10. Performance inspection.

8.2 Geometry standards

Investigate and correct:

* Deformed walls.
* Uneven surfaces.
* Broken corners.
* Incorrect bevels.
* Unnecessary rounded edges.
* Distorted windows.
* Poor roof geometry.
* Floating components.
* Intersections.
* Mesh defects.
* Poor topology.

Do not automatically smooth geometry.

British buildings should have appropriate sharp edges, realistic construction details and believable imperfections.

8.3 Glass and windows

Plastic-looking glass must be eliminated.

Investigate realistic window construction.

Consider:

* Glass thickness where appropriate.
* Reflections.
* Transparency.
* Fresnel behaviour.
* Window frames.
* Recessed windows.
* Interior depth.
* Glass roughness.
* Correct HDRP material configuration.

Avoid excessive reflections or mirror-like windows.

8.4 Architectural consistency

Develop a controlled collection of approved architectural references.

New buildings must match the visual standard.

Introduce controlled variation in:

* Brick colour.
* Brick age.
* Window design.
* Roof materials.
* Extensions.
* Doors.
* Gutters.
* Chimneys.
* Property maintenance.
* Building dimensions.

Do not allow uncontrolled randomness to produce structurally implausible buildings.

8.5 Automated asset inspection

Investigate tools and workflows that can automatically detect obvious defects.

Where appropriate, implement:

* Mesh validation.
* Missing material detection.
* Scale checks.
* Polygon-count checks.
* UV checks.
* Texture resolution checks.
* LOD validation.
* Automated test renders.

Use automated checks to catch technical defects.

Visual inspection remains mandatory for subjective quality.

⸻

9. ENVIRONMENTAL DENSITY AND WORLD DRESSING

The world currently has 3D grass and stones, but these additions are masking deeper material and environmental problems.

Do not simply increase the quantity of props.

Develop an intelligent environmental dressing system.

9.1 Vegetation

Improve the existing 3D vegetation system.

Investigate:

* Grass density.
* Grass species variation.
* Height variation.
* Colour variation.
* Seasonal variation.
* Wind response.
* Terrain alignment.
* Distance-based density.
* Natural clustering.
* Transition between vegetation types.

Grass must not look like evenly distributed decorative tufts.

9.2 Ground detail

Introduce appropriate 3D environmental detail:

* Pebbles.
* Stones.
* Gravel.
* Small rocks.
* Leaves.
* Twigs.
* Branches.
* Mud.
* Exposed roots.
* Weeds.
* Organic debris.

Placement must be context-aware.

For example, gravel should appear in suitable paths, driveways and landscaped areas.

Tree roots should relate to nearby trees.

Leaves should collect naturally rather than appearing uniformly distributed.

9.3 Residential environmental detail

Develop believable residential environments.

Consider:

* Garden walls.
* Fences.
* Gates.
* Driveways.
* Wheelie bins.
* Drainpipes.
* Garden sheds.
* Paving.
* Garden furniture.
* Hedges.
* Bushes.
* Boundary walls.
* External utilities.
* House numbers.
* Satellite dishes.
* Utility boxes.

Scale and placement must be realistic.

Avoid duplicated arrangements across neighbouring properties.

9.4 Street infrastructure

Improve:

* Streetlights.
* Road signs.
* Traffic signs.
* Bus stops.
* Road markings.
* Drain covers.
* Manhole covers.
* Kerbs.
* Bollards.
* Utility cabinets.
* Telephone and electrical infrastructure.
* Roadside barriers.
* Street furniture.

All infrastructure should have appropriate dimensions, materials and positioning.

9.5 Environmental storytelling

Introduce evidence of human activity without introducing NPCs.

Examples:

* Worn pathways.
* Abandoned objects.
* Old posters.
* Weathered signage.
* Damaged fences.
* Repaired walls.
* Graffiti.
* Neglected gardens.
* Litter accumulation.
* Different property maintenance standards.
* Industrial wear.
* Used public spaces.

These details should communicate the personality and history of a location.

Avoid turning the entire game into an unnecessarily dirty environment.

Some streets should be maintained, others neglected.

Contrast is important.

⸻

10. WATER, LAKES AND UNDERWATER ENVIRONMENTS

The existing water implementation is currently too simplistic.

It must be upgraded from a flat texture-based representation into a convincing water environment.

10.1 Water surface

Investigate HDRP-compatible water solutions.

The final system should consider:

* Water depth.
* Surface reflections.
* Refraction.
* Transparency.
* Fresnel effects.
* Surface normals.
* Wave movement.
* Wind interaction.
* Shoreline transitions.
* Foam.
* Ripples.
* Depth-based colour.
* Appropriate underwater visibility.

Do not assume a particular water implementation is best before examining the existing project and available compatible technologies.

10.2 Water physics

Investigate appropriate physics for the existing game requirements.

Where necessary, implement:

* Floating behaviour.
* Buoyancy.
* Water interaction.
* Collision.
* Surface interaction.
* Object displacement.

Do not introduce expensive simulation where a convincing and efficient solution is sufficient.

10.3 Underwater environment

The world must have an actual underwater environment.

Develop:

* Underwater terrain.
* Depth transitions.
* Submerged rocks.
* Aquatic vegetation.
* Mud.
* Sediment.
* Shoreline materials.
* Natural underwater debris.
* Appropriate underwater lighting and visibility.

The underwater environment must match the surrounding geographical setting.

A lake in a British park should not resemble a tropical ocean.

⸻

11. LOD, WORLD STREAMING AND PERFORMANCE ARCHITECTURE

The current project has a serious performance problem.

Unity appears to be rendering too much of the world simultaneously, with crashes occurring after travelling away from the spawn area.

This is not an acceptable foundation for an open-world game.

You must investigate the actual causes before choosing an implementation.

11.1 LOD architecture

Establish suitable LOD systems for:

* Buildings.
* Trees.
* Vegetation.
* Environmental props.
* Street infrastructure.
* Rocks.
* Large structures.
* Terrain.

Use sensible transitions.

Avoid sudden visual popping.

Do not generate unnecessary high-detail geometry for distant objects.

11.2 World streaming

Investigate spatial partitioning and world streaming.

The system should support:

* Loading nearby world regions.
* Unloading distant regions.
* Asynchronous asset loading.
* Scene or chunk management.
* Memory budgeting.
* Terrain streaming.
* Environmental object streaming.
* Persistent world data where necessary.

The player should be able to move through the world without loading every asset into memory simultaneously.

11.3 Occlusion and visibility

Investigate:

* Occlusion culling.
* Frustum culling.
* Distance-based visibility.
* GPU instancing.
* Draw-call optimisation.
* Static batching where appropriate.
* Terrain visibility.
* Vegetation culling.

Do not enable systems blindly.

Measure whether they actually improve the project.

11.4 Performance profiling

Establish a repeatable performance benchmark.

Measure:

* CPU frame time.
* GPU frame time.
* Memory usage.
* Draw calls.
* Batches.
* Triangle counts.
* Texture memory.
* Shader compilation.
* Loading times.
* Frame stability.

Test the world at multiple distances from the spawn location.

The objective is a stable, scalable open world.

Do not sacrifice visual quality unnecessarily to achieve performance.

Find the correct balance.

⸻

12. DISTRICT IDENTITY AND ENVIRONMENTAL VARIATION

The world already has districts, but their visual differentiation is insufficient.

We need each district to feel like a distinct place.

Create a district visual identity framework.

Each district should have defined:

* Architectural characteristics.
* Building density.
* Road characteristics.
* Ground materials.
* Vegetation.
* Environmental props.
* Infrastructure.
* Colour characteristics.
* Weathering levels.
* Environmental storytelling.
* Geographical characteristics.

Do not simply assign different colour palettes to districts.

Their differences should be visible through actual architecture, geography, materials and infrastructure.

Preserve the existing district identities and progression structure.

Do not redesign gameplay progression as part of this initiative.

The focus is the physical world.

⸻

13. PROCEDURAL GENERATION MUST BECOME INTELLIGENT

The central principle of this initiative is that world generation must understand context.

Do not rely on uncontrolled randomness.

Develop systems that understand relationships.

Examples:

* Buildings should respect roads and terrain.
* Gardens should respect property boundaries.
* Pavements should connect naturally to buildings and roads.
* Drainage should respect elevation.
* Vegetation should respond to environmental conditions.
* Materials should reflect the location and surface type.
* Environmental debris should accumulate in believable places.
* Infrastructure should follow roads and settlements.
* Water should follow geographical formations.
* Asset density should respond to the type of environment.

Where possible, build reusable rule-based systems.

Use deterministic generation and saved seeds where appropriate.

The same world should be reproducible when using the same generation configuration.

Avoid generating a different world every time the project loads unless that is explicitly intended.

⸻

14. RESEARCH AND PROFESSIONAL DEVELOPMENT WORKFLOW

You are expected to research established professional game-development workflows.

Do not invent technical solutions when established approaches already exist.

Use appropriate primary sources, particularly:

* Unity documentation.
* HDRP documentation.
* Unity Graphics documentation.
* Shader Graph documentation.
* Unity Terrain documentation.
* Unity profiling and optimisation documentation.
* Official package documentation.
* Relevant technical demonstrations and established development references.

Research the correct implementation for the installed Unity version.

Do not blindly copy tutorials written for different rendering pipelines or outdated Unity versions.

Evaluate third-party packages before introducing them.

Consider:

* Compatibility.
* Licensing.
* Maintenance.
* Performance.
* Integration complexity.
* Dependencies.
* Long-term suitability.

Do not introduce unnecessary dependencies.

Document why significant technical decisions were made.

You must develop an understanding of the underlying systems rather than merely applying code generated from a prompt.

⸻

15. AGENT COORDINATION AND PARALLEL DEVELOPMENT

You are authorised to spawn additional agents when doing so materially improves the quality or speed of this initiative.

Suggested specialist assignments:

AGENT A — HDRP AND GRAPHICS AUDIT

Investigate lighting, exposure, shaders, materials and rendering problems.

AGENT B — TERRAIN AND GEOGRAPHY

Investigate terrain architecture, elevation, road integration and building foundations.

AGENT C — PROCEDURAL MATERIALS

Research and develop the ground-material and environmental weathering architecture.

AGENT D — BUILDING ASSET QUALITY

Audit generated buildings, inspect geometry and establish an asset rehabilitation workflow.

AGENT E — WORLD STREAMING AND OPTIMISATION

Investigate LOD, culling, chunk loading and memory management.

AGENT F — ENVIRONMENTAL WORLD DRESSING

Develop contextual vegetation, ground details, street infrastructure and environmental storytelling.

AGENT G — WATER ENVIRONMENTS

Investigate water rendering, physics, shorelines and underwater environments.

AGENT H — VISUAL ART DIRECTION

Establish references, district identity and the Hard Graft Visual Bible.

These are suggested responsibilities, not mandatory agent slots.

Use only as many agents as the available resources justify.

Do not create agents merely to increase activity.

Agents must not independently modify shared systems without coordination.

Research and independent audits can happen in parallel.

Shared architecture, integration and high-risk modifications require central control.

Require each agent to report:

1. What they inspected.
2. What they discovered.
3. The actual problem.
4. The proposed solution.
5. Dependencies.
6. Risks.
7. Expected performance implications.
8. Testing requirements.

Review findings before authorising implementation.

⸻

16. DEVELOPMENT ORDER AND EXECUTION PRIORITIES

Follow this order unless the initial audit identifies a critical dependency requiring a documented change.

PHASE 0 — PROJECT PRESERVATION

* Create a recoverable backup or version-control checkpoint.
* Inspect existing project structure.
* Preserve current functionality.
* Pause vehicle development.
* Complete the vehicle handover.
* Establish authoritative project documentation.

PHASE 1 — WORLD AUDIT

* Inspect world generation.
* Inspect existing assets.
* Inspect rendering.
* Inspect terrain.
* Inspect water.
* Inspect performance.
* Identify the root causes of the major problems.
* Establish a prioritised implementation plan.

PHASE 2 — VISUAL FOUNDATION

* Resolve white lighting issues.
* Establish HDRP rendering standards.
* Correct exposure and tonemapping.
* Validate shaders and materials.
* Establish visual benchmark scenes.

PHASE 3 — GEOGRAPHY

* Improve terrain.
* Introduce meaningful elevation.
* Correct road gradients.
* Improve building foundations.
* Correct geographical relationships.

PHASE 4 — MATERIAL ECOSYSTEM

* Develop procedural ground materials.
* Introduce contextual weathering.
* Improve asphalt and pavement.
* Develop environmental decals.
* Improve grass and soil variation.

PHASE 5 — ASSET QUALITY

* Audit buildings.
* Repair geometry.
* Improve materials.
* Correct proportions.
* Improve glass.
* Establish automated asset validation.

PHASE 6 — ENVIRONMENTAL DETAIL

* Improve vegetation.
* Introduce natural ground details.
* Improve street infrastructure.
* Develop residential details.
* Introduce environmental storytelling.

PHASE 7 — WATER

* Improve water surfaces.
* Develop shorelines.
* Add underwater environments.
* Implement appropriate water physics.

PHASE 8 — PERFORMANCE

* Implement LOD.
* Implement world streaming.
* Improve culling.
* Optimise assets.
* Profile performance.
* Test travel throughout the world.

PHASE 9 — WORLD-WIDE INTEGRATION

* Apply the established systems consistently.
* Improve district differentiation.
* Identify remaining visual inconsistencies.
* Validate the world as a complete environment.

⸻

17. QUALITY ASSURANCE — NO MORE ACCEPTING MEDIOCRITY

A major issue with the existing asset-generation workflow is that generated assets are sometimes accepted simply because they technically function.

That must stop.

Establish a strict quality gate.

Every major system must pass:

TECHNICAL VALIDATION

* Does it function?
* Does it compile?
* Does it introduce errors?
* Does it create missing references?
* Does it cause performance regressions?
* Does it work with existing systems?

VISUAL VALIDATION

* Does it look believable?
* Does it match the visual bible?
* Does it look consistent with surrounding assets?
* Are materials convincing?
* Is geometry clean?
* Is the scale correct?
* Does it look artificially generated?

WORLD VALIDATION

* Does it integrate naturally?
* Does it respect geography?
* Does it fit its district?
* Does it improve the environment?
* Does it create new inconsistencies?

PERFORMANCE VALIDATION

* Does it scale?
* Does it use appropriate LOD?
* Does it create unnecessary draw calls?
* Does it increase memory consumption excessively?
* Does it work at a distance?

Never mark an implementation complete simply because code has been written.

It must be tested.

Never claim visual improvements have been verified when you have not inspected the actual result.

If something cannot be visually inspected or tested, state that clearly.

⸻

18. DEVELOPMENT DOCUMENTATION AND SOURCE OF TRUTH

This initiative must not destroy the knowledge accumulated during previous development sessions.

Create or update a central documentation structure.

At minimum:

/Documentation/HardGraft/

* HARD_GRAFT_SOURCE_OF_TRUTH.md
* HARD_GRAFT_VISUAL_BIBLE.md
* WORLD_GENERATION_ARCHITECTURE.md
* HDRP_GRAPHICS_ARCHITECTURE.md
* TERRAIN_AND_GEOGRAPHY.md
* PROCEDURAL_MATERIAL_SYSTEM.md
* ENVIRONMENTAL_ASSET_STANDARDS.md
* WORLD_STREAMING_AND_LOD.md
* WATER_AND_ENVIRONMENT_SYSTEMS.md
* DISTRICT_VISUAL_IDENTITIES.md
* VEHICLE_SYSTEM_HANDOVER.md
* WORLD_TRANSFORMATION_PROGRESS.md
* TECHNICAL_DEBT_AND_KNOWN_ISSUES.md
* DEVELOPMENT_DECISION_LOG.md

Adapt the location if the repository already has an established documentation structure.

Do not create unnecessary duplicate documentation.

18.1 Source of truth

HARD_GRAFT_SOURCE_OF_TRUTH.md must explain:

* What Hard Graft is.
* Its core identity.
* Its intended setting.
* Its aesthetic.
* Its world-generation philosophy.
* Its district structure.
* Its technical architecture.
* Its existing systems.
* Its development boundaries.
* Its current priorities.
* Its non-negotiable design principles.

This document must protect the game’s identity throughout future development.

18.2 Progress tracking

WORLD_TRANSFORMATION_PROGRESS.md must record:

* Completed work.
* In-progress work.
* Outstanding work.
* Failed implementations.
* Known bugs.
* Technical dependencies.
* Performance findings.
* Validation results.
* Relevant file locations.
* Next recommended tasks.

Update it after every substantial implementation milestone.

A future development session must be able to understand exactly where this initiative stands without having to rediscover everything.

⸻

19. NON-NEGOTIABLE DEVELOPMENT RULES

1. Do not work on vehicles during this initiative.
2. Do not develop NPCs, character systems, combat or gameplay mechanics.
3. Do not replace the existing HDRP pipeline without a compelling, documented technical reason.
4. Do not discard existing successful systems.
5. Do not destroy or overwrite source assets without recoverable backups.
6. Do not make uncontrolled global changes.
7. Do not generate hundreds of low-quality assets and call it progress.
8. Do not introduce random environmental details without placement logic.
9. Do not use visual effects to conceal broken geometry.
10. Do not solve performance problems by unnecessarily reducing the entire game’s visual quality.
11. Do not leave untested systems integrated into the main project.
12. Do not introduce dependencies without evaluating them.
13. Do not invent project architecture without inspecting the actual implementation.
14. Do not sacrifice the North East British identity.
15. Do not create a generic AI-generated aesthetic.
16. Do not stop documenting decisions.
17. Do not report success without evidence.
18. Do not let parallel agents create competing implementations.
19. Do not perform large-scale destructive refactoring without a recoverable checkpoint.
20. Do not compromise visual quality simply to finish faster.

⸻

20. HOW TO WORK — INTELLIGENT, EFFICIENT AND THOROUGH

You have access to the existing repository, assets, tools and development environment.

Use them intelligently.

Before each significant task:

* Understand the existing implementation.
* Identify dependencies.
* Determine the actual problem.
* Research established solutions.
* Decide whether the change should be systemic or local.
* Identify risks.
* Establish how success will be measured.

During implementation:

* Work in logical stages.
* Use reusable architecture.
* Avoid unnecessary duplication.
* Validate changes.
* Monitor performance.
* Keep documentation current.
* Integrate changes carefully.

After implementation:

* Test.
* Inspect.
* Compare against the visual benchmark.
* Identify remaining weaknesses.
* Correct problems before proceeding.

Where possible, use small controlled test scenes before applying major changes across the entire world.

Do not regenerate the entire world simply because one subsystem needs improvement.

Preserve generation seeds and existing world data wherever possible.

Prioritise work according to dependencies and impact.

A graphics foundation should be established before undertaking a massive asset-polishing exercise.

A terrain architecture should be understood before correcting thousands of building placements.

A material system should be reusable before applying surface weathering throughout the world.

This is how we avoid wasting development resources.

⸻

21. FINAL OBJECTIVE — THE HARD GRAFT WORLD STANDARD

The end result should be a world that feels deliberately built rather than procedurally assembled.

When the player walks down a street, the buildings should feel like real British buildings.

The road should have convincing materials, imperfections and wear.

The pavements should have individual characteristics.

The gardens should have natural variation.

The terrain should have geographical purpose.

Hills should feel like part of the landscape.

Houses should sit naturally on their foundations.

Parks should have their own environmental ecosystems.

Lakes should have convincing water and underwater environments.

Buildings should look like they belong to the same game, while retaining individual architectural identities.

Districts should feel recognisably different.

The lighting should be coherent.

The world should perform efficiently.

Environmental detail should tell a story without needing an NPC to explain it.

The player should be able to stand still and look around, finding convincing environmental detail in every direction.

We are not attempting to make every surface perfectly clean or every building architecturally identical.

Realism comes from controlled inconsistency, believable construction, material variation, environmental history and coherent geographical relationships.

We want the world to have character.

We want it to feel like somewhere that existed before the player arrived and will continue to exist when the player leaves.

⸻

22. YOUR FIRST ACTIONS — BEGIN NOW

Read this entire master directive carefully.

Then inspect the existing project and establish its actual state.

Do not immediately start making sweeping changes.

Your first deliverables are:

1. A complete technical and visual world audit.
2. A clear assessment of the existing HDRP implementation.
3. An investigation into the white lighting problems.
4. An assessment of the terrain and geographical architecture.
5. An assessment of existing building and environmental assets.
6. An investigation into missing LOD and world streaming.
7. An assessment of existing procedural generation capabilities.
8. A vehicle development handover preserving its architecture and generator workflow.
9. The initial Hard Graft Visual Bible.
10. An authoritative source-of-truth document.
11. A prioritised implementation roadmap.
12. A list of any additional specialist agents required.

After the initial audit, begin implementation.

Do not spend the entire initiative writing documentation and planning.

The purpose of the audit is to make the subsequent implementation intelligent and effective.

Once the first critical findings have been established, start resolving the highest-impact problems.

Work continuously through the initiative, respecting dependencies and quality gates.

Do not wait for unnecessary approval between ordinary, reversible development tasks.

If a significant architectural decision could destroy existing functionality, stop and document the issue before proceeding.

If a technical limitation prevents a proposed solution, research an alternative.

If you discover a better professional approach, explain why it is better and incorporate it where appropriate.

Use agents when they genuinely help.

Keep the project coherent.

Protect the original vision.

Maintain the source of truth.

Most importantly, do not settle for something that merely looks slightly better.

We are raising the standard of the entire world.

HARD GRAFT MUST FEEL LIKE A REAL PLACE.

Not a collection of generated buildings.

Not a generic procedural map.

Not an AI asset showcase.

A distinctive, atmospheric, believable North East British open world with its own personality, geography, architecture and environmental identity.

Take this initiative seriously.

Think like experienced game developers.

Engineer like experienced technical artists.

Evaluate like an art director.

Test like a QA engineer.

And work like a team building a game they genuinely intend to be proud of.

BEGIN WITH THE AUDIT. THEN BUILD THE FOUNDATION. THEN TRANSFORM THE WORLD.