HARD GRAFT – VEHICLE ASSET OVERHAUL & VISUAL QUALITY TRANSFORMATION

WORLD GENERATION / WORLD POLISH DIRECTIVE – PRIORITY TASK

PRIMARY OBJECTIVE

The existing vehicle system in Hard Graft already exists. Cars, traffic, road markings, vehicle spawning and associated world systems are already implemented.

DO NOT REBUILD THESE SYSTEMS. DO NOT REPLACE WORKING FUNCTIONALITY.

The problem is the visual quality of the existing vehicle assets.

The current vehicles look substantially worse than the newly polished world. Their geometry, wheels, lighting, shaders and materials are letting down screenshots and compromising the overall presentation of the game.

Your responsibility is to transform the existing vehicle library into a professional-quality collection of realistic vehicles that visually belong in the finished Hard Graft environment.

This is an asset-quality and integration task, not a traffic-system development task.

The finished vehicles must look as though they belong in a modern, highly detailed, professionally produced open-world game.

⸻

PHASE 1 – COMPLETE EXISTING VEHICLE AUDIT

Before making changes, inspect the entire Unity project and identify:

* Every existing vehicle model.
* Every vehicle prefab.
* Every vehicle mesh and submesh.
* Every wheel mesh and wheel pivot.
* Existing steering and wheel rotation implementations.
* Existing vehicle shaders and materials.
* Headlight and rear-light implementations.
* Existing light sources and emissive materials.
* Vehicle LOD configurations.
* Existing vehicle spawning and placement references.
* Existing traffic integration and dependencies.
* Existing vehicle textures and their resolutions.

Inspect the vehicles in the actual game environment, not just in the Unity asset browser.

Identify precisely why the current vehicles look poor.

Pay particular attention to:

1. Low-quality or badly proportioned body meshes.
2. Wheels that look unnatural, oversized, undersized or incorrectly positioned.
3. Wheels that rotate around incorrect pivot points.
4. Wheels that turn incorrectly when steering.
5. Wheels that visibly clip through arches or bodywork.
6. Poor-quality tyres and rims.
7. Headlights that look like flat white textures or disconnected glowing objects.
8. Rear lights that do not integrate with the vehicle geometry.
9. Materials that look plastic, excessively shiny, flat or inconsistent.
10. Textures that are blurry, stretched, distorted or unsuitable for close-up viewing.
11. Vehicles that look completely different in quality from the surrounding environment.

Produce a prioritised internal audit and immediately proceed to fixing the problems.

Do not spend excessive time documenting problems instead of solving them.

⸻

PHASE 2 – REPLACE OR REMODEL THE VEHICLE ASSETS

This is the most important part of the task.

Inspect every existing vehicle and determine whether it can realistically be brought up to the required standard.

If it cannot, replace it with a significantly better model.

Source suitable professionally modelled 3D vehicles from legitimate sources, use available modelling tools, or create new models where necessary.

Prioritise:

* Realistic vehicle proportions.
* Detailed bodywork.
* Accurate body panels.
* Proper wheel arches.
* Realistic windows and glass.
* Correctly modelled headlights and rear lights.
* Detailed bumpers and grilles.
* Door handles and mirrors.
* Windscreen wipers.
* Realistic tyres and rims.
* Detailed interiors visible through the windows.
* Properly modelled trim and exterior details.

Do not accept low-poly placeholder-looking vehicles as finished assets.

Avoid models with distorted geometry, poor topology, broken surfaces, stretched textures or artificial-looking proportions.

The visual quality must be consistent across the entire existing vehicle library.

Do not just improve one showcase car while leaving the rest of the traffic looking terrible.

⸻

PHASE 3 – COMPLETELY FIX WHEELS AND STEERING VISUALS

The current wheel appearance and turning behaviour are particularly poor.

Treat this as a dedicated technical and visual correction.

Every vehicle must have:

* Properly modelled individual wheels.
* Realistic tyre sidewalls and tread.
* Detailed rims and spokes.
* Correct wheel positioning.
* Correct wheel proportions.
* Correctly centred wheel pivots.
* Correct wheel rotation axes.
* Correct steering pivots for front wheels.
* Proper alignment with the vehicle body.

Verify that:

1. Wheels rotate correctly as vehicles move.
2. Front wheels steer naturally.
3. Rear wheels remain correctly aligned unless the vehicle design requires otherwise.
4. Wheels do not rotate around strange or incorrect axes.
5. Wheels do not clip through bodywork.
6. Wheels remain visually connected to the vehicle.
7. Steering angles are realistic and proportional.
8. Wheels look correct from front, side, rear and three-quarter camera angles.
9. Tyres maintain believable contact with the road.

Pay special attention to the difference between wheel rotation and steering rotation. They must work together without producing unnatural movement.

Do not simply rotate the entire wheel object around an incorrectly positioned pivot.

Inspect the existing traffic implementation and preserve its expected component references and behaviour when correcting the hierarchy.

⸻

PHASE 4 – HEADLIGHTS, REAR LIGHTS AND UNITY LIGHTING INTEGRATION

The existing headlights are not good enough.

They must look like actual vehicle lighting rather than white blobs or glowing textures.

Rebuild the lighting presentation to work with the current Unity rendering pipeline, lighting setup and world shaders.

Requirements:

Front headlights

* Properly modelled headlight housings.
* Realistic lenses and internal detailing.
* Correct emissive materials.
* Properly positioned light sources.
* Realistic illumination on nearby surfaces.
* Appropriate beam direction and spread.
* Natural colour temperature.
* Consistent appearance with the game’s existing lighting.

Rear lights

* Properly modelled rear light assemblies.
* Realistic red emissive materials.
* Functional brake-light illumination where supported.
* Appropriate indicator lighting.
* Correct positioning and intensity.

Additional lighting

* Reverse lights.
* Indicators.
* Daytime running lights where appropriate.
* Fog lights where appropriate.

IMPORTANT:

Do not introduce lighting that clashes with the existing Unity world.

Inspect the current rendering pipeline, shader system, exposure, post-processing, colour grading and environmental lighting before implementing anything.

Use the correct shader approach for the project’s actual rendering pipeline.

Ensure emissive materials look convincing without becoming excessively bright or appearing as flat neon graphics.

Avoid excessive real-time lights on every vehicle.

Use an efficient lighting strategy that maintains visual quality without destroying performance.

Where appropriate, use emissive materials for distance and real light sources only where their illumination is visually necessary.

Test headlights at night, in darkness, in street-lit environments and during daylight.

The headlights must visibly illuminate the road and nearby surfaces when appropriate.

⸻

PHASE 5 – COMPLETE VEHICLE MATERIAL AND SHADER OVERHAUL

The existing vehicle materials do not match the polished visual quality of the world.

This needs correcting across every vehicle.

Inspect and improve:

* Vehicle paint.
* Metallic paint.
* Clearcoat appearance.
* Glass.
* Windscreens.
* Tyres.
* Rubber seals.
* Plastic bumpers.
* Chrome.
* Metal trim.
* Interior materials.
* Headlight lenses.
* Rear light lenses.
* Number plates.

Vehicle paint must have convincing reflections and surface response.

Avoid:

* Plastic-looking paint.
* Excessively reflective bodywork.
* Flat, lifeless colours.
* Incorrect metallic values.
* Overly glossy tyres.
* Artificial-looking glass.
* Bright white or pink shader errors.
* Missing textures.
* Materials that look different from the surrounding world.

Use consistent PBR material standards.

The vehicles should look like they were developed for the same game world as the newly polished buildings, roads, street furniture and environmental assets.

Use 4K textures for hero-quality assets where justified, with proper mipmapping, texture streaming and sensible texture reuse.

Do not blindly assign 4K textures to everything if this creates unnecessary memory pressure.

Quality and performance must be balanced intelligently.

⸻

PHASE 6 – VEHICLE LIBRARY QUALITY AND VARIETY

Retain the existing vehicle categories and expand them where necessary.

Ensure the world has a believable mixture of:

* Small city cars.
* Hatchbacks.
* Family cars.
* Saloons.
* Estates.
* SUVs.
* Older everyday British cars.
* Modern vehicles.
* Electric vehicles.
* Delivery vans.
* Commercial vehicles.
* Taxis.
* Buses.
* Police vehicles.
* Ambulances.
* Fire engines.

Avoid repetitive traffic.

Introduce natural variations in:

* Paint colours.
* Vehicle age.
* Wheel designs.
* Vehicle condition.
* Exterior trim.
* Commercial liveries.

Vehicles should look appropriate for the different areas of the Hard Graft world.

Residential streets should not look like luxury car showrooms.

Industrial areas should have appropriate commercial vehicles.

Town centres should have a believable mixture of traffic.

Maintain the existing vehicle spawning and population systems.

Only adjust asset references or configuration where required to introduce the improved vehicles.

⸻

PHASE 7 – LOD, OPTIMISATION AND PERFORMANCE

Hard Graft is a large Unity open-world project.

Vehicle improvements must not make the game unnecessarily expensive to render.

Implement or improve:

* Proper LOD0, LOD1 and LOD2 vehicle meshes.
* Appropriate LOD transition distances.
* Efficient material usage.
* Texture mipmapping.
* Texture streaming where supported.
* Shared materials where appropriate.
* Optimised mesh geometry.
* Efficient lighting.
* Appropriate shadow settings.
* Sensible reflection and probe usage.
* Occlusion and visibility optimisation where appropriate.

Close vehicles must look detailed.

Distant vehicles must retain convincing silhouettes and lighting without rendering unnecessary geometry.

Do not remove important visual details simply to reduce polygon counts.

Do not introduce hundreds of expensive real-time lights.

Profile the result and identify performance regressions.

The objective is to improve visual quality while maintaining a playable, efficient world.

⸻

PHASE 8 – DIRECT INTEGRATION INTO THE EXISTING WORLD

This work is not complete when new vehicle models have merely been imported.

Every improved vehicle must be properly integrated into the existing Unity world.

Requirements:

* Update the existing vehicle prefabs.
* Preserve necessary scripts and component references.
* Preserve traffic system compatibility.
* Preserve existing spawning functionality.
* Ensure correct vehicle scale.
* Ensure correct wheel positioning.
* Ensure correct materials.
* Ensure lighting works in the actual environment.
* Ensure vehicle LODs work.
* Ensure vehicles appear correctly on roads.
* Ensure parked vehicles look convincing.
* Ensure the world generator can continue using the improved assets.

Do not create a separate vehicle showcase scene and leave the actual game using the old models.

The real world must use the improved assets.

⸻

PHASE 9 – VISUAL TESTING AND QUALITY CONTROL

Test the improved vehicles in the actual Hard Graft environment.

Do not judge quality solely from a modelling viewport.

Capture and inspect:

* Front three-quarter views.
* Rear three-quarter views.
* Side profiles.
* Close-up wheel views.
* Night-time headlights.
* Rear lighting.
* Vehicles under street lighting.
* Vehicles in daylight.
* Vehicles at different distances.
* Multiple vehicles together in traffic.
* Parked vehicles on residential streets.

Compare the vehicles against the quality of the surrounding polished environment.

If the vehicles still look like obvious low-quality assets, the task is not finished.

Fix remaining problems rather than simply reporting them.

Check for:

* Broken materials.
* Missing textures.
* Incorrect pivots.
* Misaligned wheels.
* Lighting inconsistencies.
* LOD popping.
* Visual clipping.
* Rendering errors.
* Performance problems.

⸻

PHASE 10 – FINAL COMPLETION STANDARD

The task is only considered complete when:

1. The existing vehicle library has been audited.
2. Poor-quality vehicle models have been replaced or properly remodelled.
3. Vehicle proportions and geometry meet the required standard.
4. Wheels look realistic and rotate correctly.
5. Steering and wheel pivots work correctly.
6. Headlights and rear lights visually integrate with the Unity lighting system.
7. Vehicle materials match the polished world.
8. Textures are detailed and correctly configured.
9. LODs and optimisation are implemented.
10. The improved vehicles are integrated into the actual world generator.
11. Existing traffic and spawning functionality still works.
12. The finished vehicles have been visually tested in the real environment.

STRICT DEVELOPMENT RULES

* Do not rebuild systems that already work.
* Do not remove existing functionality.
* Do not break the other developer’s traffic or gameplay implementation.
* Do not replace existing assets with equally poor alternatives.
* Do not use primitive placeholder geometry as a finished solution.
* Do not claim a model has been improved without actually implementing the improvement.
* Do not stop after producing a plan or audit.
* Do not leave old vehicle prefabs referenced by the world generator.
* Do not sacrifice visual quality for convenience.
* Do not make unnecessary changes to unrelated world systems.

If an asset source is unavailable, find an alternative. If a model requires fixing, fix it. If a shader is incompatible, adapt it to the existing rendering pipeline.

Work autonomously through the phases, prioritising the most visually damaging problems first.

Commit work in manageable stages, verify Unity compilation and preserve all existing project functionality.

FINAL CREATIVE DIRECTION

Hard Graft is intended to be a believable, gritty, highly detailed open-world representation of North East England.

The vehicles are part of the visual identity of the world.

They should not look like generic game props, cheap marketplace imports or disconnected assets from another project.

They should look like real cars you would see parked outside houses in Wallsend, driving through North Shields, sitting outside shops in Newcastle or parked on an industrial estate in Howdon.

We are not looking for a slightly better version of the existing cars. We are looking for a complete transformation in vehicle visual quality.

The finished result must be screenshot-worthy, cohesive with the polished world and suitable for a commercially released PC and console game.