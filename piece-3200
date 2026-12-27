HARD GRAFT – VEHICLE CUSTOMISATION FRAMEWORK

MASTER IMPLEMENTATION DIRECTIVE – CAR 1 AND ALL FUTURE VEHICLES

You are currently creating Vehicle 1 for Hard Graft. Before proceeding any further, I want to expand the vehicle requirements.

Car 1 must not be created as a single static, uncustomisable 3D model. It must be designed as the foundation of a complete, expandable vehicle customisation and modification system for Hard Graft.

We are building a serious open-world game. Players must eventually be able to purchase vehicles, take them to garages, modify their appearance, upgrade components, create personalised builds and save their customised vehicles.

The ambition is a premium open-world customisation experience comparable to the depth and presentation of GTA Online and modern dedicated car customisation games.

This is an implementation task, not a proposal. Inspect the existing Unity project, understand its current vehicle architecture, preserve existing functionality and implement this properly.

⸻

1. IMPORTANT: DO NOT THROW AWAY THE CURRENT CAR 1 WORK

You are already creating the first vehicle.

Do not abandon it, restart unnecessarily or replace good work without reason.

Instead:

* Audit the current Car 1 modelling progress.
* Identify which parts are currently separate meshes and which are joined.
* Restructure the model where necessary to support modular customisation.
* Preserve its dimensions, scale, proportions and existing quality.
* Ensure all future modifications are compatible with the existing vehicle’s geometry.
* Maintain compatibility with existing driving, traffic, spawning and vehicle interaction systems.

If the current model has already been constructed as one combined mesh, separate and organise its components properly in Blender before completing the asset.

Do not sacrifice visual quality to make the model modular.

2. MODULAR VEHICLE MODELLING – MANDATORY

Every vehicle must be constructed with interchangeable components.

The base vehicle should contain separate, properly named and organised parts.

At minimum:

Bodywork

* Main body shell.
* Bonnet.
* Front bumper.
* Rear bumper.
* Front grille.
* Rear diffuser.
* Doors.
* Mirrors.
* Spoiler attachment.
* Side skirts.
* Front splitter attachment.
* Wheel arches.
* Glass.
* Lights.
* Registration plate mounts.

Wheels

* Four individually positioned wheels.
* Separate tyres and rims.
* Brake discs.
* Brake callipers.
* Correct wheel pivots.
* Correct steering pivots on the front wheels.
* Correct rotation around the axle.
* Compatible attachment points for alternative wheel designs.

Exhaust

* Exhaust mounting points.
* Interchangeable exhaust tips.
* Compatible exhaust positioning.
* Correct alignment with the vehicle’s underside and rear bumper.

Interior

* Dashboard.
* Steering wheel.
* Seats.
* Centre console.
* Door cards.
* Instrument cluster.
* Gear selector.
* Pedals.
* Interior trim.

Lighting

* Headlights.
* Rear lights.
* Indicators.
* Brake lights.
* Reverse lights.

Customisation attachment points

Create properly named attachment points for all modifications, including:

* Front bumpers.
* Rear bumpers.
* Spoilers.
* Exhausts.
* Wheels.
* Splitters.
* Side skirts.
* Diffusers.
* Bonnet variations.
* Mirrors.
* Roof accessories.

Use consistent naming conventions across every vehicle.

The attachment points must be positioned accurately, not randomly.

3. PAINT AND MATERIAL CUSTOMISATION

Players must be able to change their vehicle’s colour without needing another 3D model.

Build the vehicle with properly separated paintable material zones.

The paint system must support:

* Any custom RGB or HEX colour.
* Metallic paint.
* Gloss paint.
* Matte paint.
* Satin paint.
* Pearlescent paint.
* Colour-shifting finishes where practical.
* Custom paint finishes.
* Separate body panel colours.
* Contrasting roof colours.
* Optional carbon-fibre finishes.
* Optional chrome and black trim.

Paint must look like actual automotive paint.

It must use appropriate physically based material properties, metallic response, smoothness, clearcoat and environment reflections compatible with the project’s actual Unity render pipeline.

Do not simply change a flat material colour.

The finished vehicle must look convincing in daylight, overcast weather, rain, at night and under artificial lighting.

4. WHEEL AND TYRE CUSTOMISATION

This is a major feature.

Players must be able to replace the wheels independently of the vehicle body.

Create a reusable wheel library.

Include different styles such as:

* Multi-spoke alloys.
* Mesh alloys.
* Deep-dish alloys.
* Split-spoke alloys.
* Five-spoke alloys.
* Concave alloys.
* Performance alloys.
* Steel wheels.
* Different finishes and colours.

Support:

* Different rim diameters.
* Different rim widths.
* Different tyre profiles.
* Different tyre widths.
* Different wheel offsets.
* Different tyre sidewalls.
* Different wheel colours.
* Different brake calliper colours.

The wheels must be correctly proportioned and physically positioned.

Changing wheels must not break steering, suspension, collision, wheel rotation or existing driving physics.

5. SUSPENSION AND STANCE CUSTOMISATION

Players must be able to change how their vehicles sit on the road.

Implement a system supporting:

* Standard factory ride height.
* Lowered suspension.
* Sports suspension.
* Adjustable coilovers.
* Raised suspension where appropriate.
* Wheel spacers.
* Track width adjustments.
* Adjustable camber where supported.

The visual wheel position must match the actual suspension configuration.

Do not merely lower the body mesh while leaving the wheels and physics in their original positions.

Prevent tyres clipping through wheel arches.

Ensure the vehicle remains driveable and behaves correctly after modification.

6. EXHAUST CUSTOMISATION AND SOUND

Exhaust modifications must change both the appearance and the sound of the vehicle.

Create interchangeable exhaust configurations, including:

* Standard factory exhaust.
* Sports exhaust.
* Performance exhaust.
* Twin exhaust.
* Dual exhaust.
* Quad exhaust.
* Different exhaust tip shapes.
* Different exhaust diameters.
* Different exhaust finishes.

Create a reusable exhaust audio configuration system.

The audio must support:

* Engine idle.
* Acceleration.
* High RPM.
* Gear changes where applicable.
* Deceleration.
* Throttle release.
* Exhaust pops and burbles where appropriate.
* Distance-based attenuation.
* Interior and exterior sound differences where supported.

Do not simply play a random sound when the exhaust is changed.

Exhaust configurations should reference compatible audio profiles and work with the existing engine audio architecture.

If suitable audio assets are not available, establish the architecture and clearly identify what remains to be sourced.

7. BODY KITS AND EXTERIOR MODIFICATIONS

Build a framework that allows different body components to be installed without rebuilding the vehicle.

Support:

* Front bumper alternatives.
* Rear bumper alternatives.
* Front splitters.
* Rear diffusers.
* Side skirts.
* Spoilers.
* Rear wings.
* Bonnet variations.
* Grilles.
* Mirrors.
* Roof accessories.
* Exhaust surrounds.
* Different headlight and rear-light variants where practical.

Every modification must fit the correct vehicle.

Do not use one generic bumper or spoiler across every vehicle if it visibly does not fit.

Each vehicle should have a compatibility list identifying which modifications it supports.

8. CUSTOM REGISTRATION PLATES

This is essential for Hard Graft.

Players must be able to personalise their vehicle registration.

Implement:

* Custom registration text.
* UK-style registration layouts.
* Appropriate front and rear plate formats.
* Correct plate positioning.
* Correct plate proportions.
* Different plate surrounds and holders.
* Persistent saving of the chosen registration.
* Proper display of the registration on the actual vehicle.

Registration text must be generated dynamically rather than requiring a unique texture or 3D model for every possible registration.

Use a suitable text-rendering or generated texture approach that remains sharp and readable.

Validate registration input and establish sensible character limits. Support the game’s fictional setting and do not imply that a player’s fictional registration is legally issued.

9. INTERIOR CUSTOMISATION

The vehicle must retain a properly modelled interior.

Where supported, provide customisation for:

* Seat materials.
* Seat colours.
* Dashboard trim.
* Steering wheel variants.
* Interior colour schemes.
* Gear selector variants.
* Interior accessories.

Do not compromise the interior quality just to prioritise exterior customisation.

The vehicle should remain enterable where the existing game supports entering vehicles.

10. UNITY CUSTOMISATION ARCHITECTURE

Do not create an individual customisation system for every vehicle.

Build a reusable, data-driven framework.

Investigate the existing project architecture before implementing it.

Use appropriate Unity systems, including ScriptableObjects where useful, to define:

VehicleDefinition

* Vehicle identifier.
* Vehicle prefab.
* Vehicle category.
* Compatible wheel modifications.
* Compatible body modifications.
* Compatible exhaust modifications.
* Compatible suspension configurations.
* Paintable material zones.
* Available interior modifications.
* Available performance upgrades.
* Default configuration.

VehicleModification

* Modification identifier.
* Display name.
* Description.
* Price.
* Compatible vehicle identifiers.
* Modification category.
* Prefab or material reference.
* Relevant installation settings.
* Relevant performance or audio data.

VehicleConfiguration

* Vehicle identifier.
* Selected paint colours.
* Paint finish.
* Selected wheels.
* Wheel size and offset.
* Suspension configuration.
* Exhaust configuration.
* Body kit components.
* Registration text.
* Interior modifications.
* Installed upgrades.

A vehicle configuration must be saved and restored.

The system must allow multiple individually customised vehicles belonging to the same player.

A player must not lose their customisation when:

* Leaving the garage.
* Entering or exiting the game.
* Reloading a save.
* Re-entering the vehicle.
* Changing another vehicle.

Do not store every possible vehicle combination as a separate prefab.

The system must assemble the selected modifications dynamically from reusable components.

11. GARAGE AND CUSTOMISATION INTERFACE

Prepare the underlying system so that a future garage interface can communicate with it.

The intended experience:

A player drives into a garage, selects their vehicle and enters a customisation environment.

They can rotate the vehicle, inspect it, preview modifications and see changes applied immediately.

The interface should eventually provide these categories:

1. Paint and finishes.
2. Wheels and tyres.
3. Suspension and stance.
4. Exhaust and sound.
5. Body kits.
6. Spoilers and wings.
7. Lights.
8. Registration plates.
9. Interior.
10. Performance upgrades.

The system must support:

* Live previews.
* Purchase confirmation.
* Modification pricing.
* Installation.
* Reverting changes before purchase.
* Saving the final configuration.

Do not build a superficial interface that does not actually modify the vehicle.

First build and verify the underlying functionality.

12. PERFORMANCE AND COMPATIBILITY

This is a large open-world Unity project.

Do not allow vehicle customisation to create unnecessary performance problems.

Requirements:

* Reusable meshes and materials where appropriate.
* Efficient material instances.
* No unnecessary runtime mesh duplication.
* Proper LOD support.
* Optimised wheel and body component rendering.
* Texture mipmaps.
* Avoid rendering detailed interiors when they cannot be seen.
* Efficient handling of modified parked and traffic vehicles.
* Avoid expensive runtime operations every frame.
* Preserve existing vehicle physics and traffic functionality.

Modified vehicles must work with the existing vehicle spawning system.

Unmodified traffic vehicles should not be forced to carry unnecessary customisation overhead.

The system must not break existing AI traffic or vehicle behaviour.

13. BUILD A WORKING PROTOTYPE WITH CAR 1

Do not simply create the framework and leave it untested.

Car 1 must become the first fully working customisable vehicle.

Demonstrate that the following actually work:

1. Change the paint colour.
2. Change between at least five distinct wheel designs.
3. Change wheel size.
4. Lower and raise suspension.
5. Install a different exhaust.
6. Change the exhaust audio profile.
7. Install a different spoiler.
8. Change the registration plate text.
9. Save the customised vehicle.
10. Reload it and verify that every modification remains.

All modifications must be visible on the actual vehicle inside the Unity game.

Test the vehicle driving after changes have been applied.

Check that the wheels steer, rotate and remain correctly positioned.

Check that no components disappear, clip through the body or become detached.

14. FUTURE VEHICLE LIBRARY

Car 1 establishes the standard for every subsequent vehicle.

Do not make the other vehicles incompatible with this system.

Every future vehicle must use the same underlying customisation architecture.

However, modifications must be vehicle-specific where necessary.

For example:

* A wheel design can be shared across several compatible vehicles.
* A paint system can be shared across the entire fleet.
* A particular spoiler may only fit certain hatchbacks.
* An exhaust may only fit a particular vehicle platform.
* A body kit must be designed around the correct vehicle geometry.

Do not force universal compatibility where it would look unrealistic.

15. DEVELOPMENT AND DELIVERY RULES

Work autonomously.

Do not stop after writing a plan.

Do not just create placeholder scripts, empty ScriptableObjects or non-functional menu elements and report the task as complete.

Actually implement the system.

Before making changes:

* Inspect the existing Unity project.
* Identify the current vehicle prefabs and scripts.
* Understand the existing driving and spawning architecture.
* Identify any existing save system.
* Identify the current rendering pipeline and material setup.
* Preserve all existing working functionality.

Then implement in sensible stages.

After each stage:

* Compile and resolve errors.
* Test the affected functionality.
* Check existing vehicle behaviour.
* Commit working changes where appropriate.
* Document what has actually been implemented.

Do not overwrite or delete existing working systems without a verified replacement.

If a feature depends on unavailable assets or external tools, implement the available infrastructure and clearly identify the remaining dependency. Never claim something works if it has not been tested.

⸻

FINAL ACCEPTANCE STANDARD

Car 1 must be more than a nice-looking static car.

It must be the first vehicle in a complete modular vehicle ecosystem.

The finished result must demonstrate a genuine working foundation for:

* Custom paint.
* Interchangeable wheels.
* Adjustable stance.
* Exhaust modifications and sounds.
* Body kits.
* Registration personalisation.
* Persistent vehicle configurations.
* Future garage customisation.
* Compatibility with every future vehicle.

Do not finish Car 1 as a single fixed model and expect someone else to retrofit all of this later.

Build the vehicle correctly now.

The objective is for Hard Graft players to develop their own identity through their cars. Two players should be able to own the exact same base vehicle but create completely different-looking builds.

That is the standard we are building towards.