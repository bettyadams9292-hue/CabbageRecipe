# Hard Graft: The Real World Immersion Project

**MASTER STREET-BY-STREET AUDIT, ENVIRONMENT ART DIRECTION, WORLD MECHANICS AND EXTREME POLISH**

**Agent:** Claude Opus 5.6

**Project:** Hard Graft

**Scope:** Entire 3D town, all districts, streets, properties, environmental assets, NPCs, pedestrians, traffic and world interactions.

**This is a continuation of the previous world reconstruction directives.**

The town has improved substantially. Weather, clouds, additional buildings, mapology and street design have been implemented. The current result is approximately 40% of the quality I ultimately expect.

The foundations are improving, but the environment still needs a much more sophisticated professional polish.

You are now responsible for taking the town from a reasonably developed 3D environment to a convincing, immersive and functioning representation of a real North East England town.

This is not another exercise in adding random assets.

This is a professional environment art direction, visual comparison, correction and world simulation assignment.

## 1. CHANGE YOUR APPROACH: BECOME THE ENVIRONMENT ART DIRECTOR

Your previous improvements have primarily involved building up the world.

Now I want you to inspect it as though you are an environment art director responsible for shipping a commercially successful open-world game.

You must actively look at the world.

Do not rely exclusively on scripts, hierarchy inspection, prefab names or code.

You must see what the player actually sees.

You must examine the town at normal gameplay height, from the actual player camera, and at different positions along every important street.

Look for the things that make a generated environment look generated.

Examples:

- Streetlights positioned incorrectly.
- Street furniture that looks too large or too small.
- Identical gardens repeated along a street.
- Buildings with no convincing relationship to their surroundings.
- Empty pavements.
- Missing street signs.
- Poorly positioned bins.
- Repetitive vegetation.
- Incorrect gate proportions.
- Unconvincing boundaries.
- Poor road transitions.
- Missing kerb details.
- Inconsistent paving.
- Incorrectly positioned lighting.
- Streets with no sense of everyday life.
- NPCs that look like game characters rather than actual people.
- Objects that exist visually but have no physical functionality.

Do not simply ask whether a street contains enough assets.

Ask whether it looks like somewhere people genuinely live.

## 2. THE STREET PHOTOGRAPHY AND REAL-WORLD COMPARISON SYSTEM

**THIS IS A MANDATORY PART OF THE ASSIGNMENT.**

I want you to develop a systematic process for visually auditing the entire town.

### 2.1 Photograph every street

Capture actual images from the Unity environment.

Do not use artificially staged marketing screenshots as a substitute.

For every street, capture multiple perspectives:

- Street-level view looking in one direction.
- Street-level view looking in the opposite direction.
- View from a pavement.
- View looking towards a junction.
- View looking down the street.
- View showing the building frontages.
- View showing street furniture and infrastructure.
- Elevated view showing how the street connects to its surroundings.

For residential streets, also capture:

- Front gardens.
- Property boundaries.
- Gates.
- Driveways.
- Rear access.
- Rear gardens where accessible.

For commercial streets, capture:

- Shopfronts.
- Pavements.
- Street furniture.
- Signage.
- Parking.
- Pedestrian activity.

For parks, capture:

- Entrances.
- Paths.
- Seating.
- Landscaping.
- Boundaries.
- Activity areas.

Create a structured photographic audit directory.

Organise screenshots by district and street.

Use consistent capture settings where practical so that comparisons are meaningful.

### 2.2 Build a real-world reference library

Research real streets in:

- North Shields.
- Wallsend.
- Tynemouth.
- Howdon.
- Willington Quay.
- Forest Hall.
- Longbenton.
- Newcastle upon Tyne.

Use actual street-level photography, aerial imagery, public mapping, planning references and other legitimate visual references.

Find comparable real streets for each type of environment.

For example:

- Compare a Victorian terrace street against an actual Victorian terrace street in North Shields.
- Compare an interwar estate against a real North East interwar estate.
- Compare a local shopping parade against a real local shopping parade.
- Compare an industrial street against an actual industrial area.
- Compare a modern housing development against a real modern UK development.

Do not compare everything against one attractive street.

Find references that match the architectural and geographical identity of each district.

Respect website access conditions and asset/image licensing. Reference photography is for analysis, not permission to redistribute copyrighted assets.

### 2.3 Create visual comparison reports

For each audited street, create a comparison containing:

- Unity environment photograph
- Real-world reference photograph
- What is different
- What is missing
- What looks artificial
- What is incorrectly scaled
- What needs repositioning
- What needs replacing
- What needs creating
- Implementation completed
- Post-implementation photograph

Use side-by-side comparisons.

Annotate screenshots where useful.

Identify precise problems rather than writing generic comments such as “needs more detail”.

For example:

“Streetlight is positioned 1.4 metres behind the kerb, whereas the reference uses a pavement-side position. The lantern is also displaced from the supporting bracket. Move the pole and correct the light source alignment.”

The measurements in examples must be verified in the actual scene rather than assumed.

### 2.4 Create a repeatable inspection cycle

The workflow is:

**INSPECT → PHOTOGRAPH → COMPARE → IDENTIFY → PRIORITISE → IMPLEMENT → PHOTOGRAPH AGAIN → VERIFY.**

Repeat this until the street reaches an acceptable quality.

Do not inspect a street once, make three changes and declare it finished.

## 3. STREET FURNITURE — A SUBSTANTIAL EXPANSION

The town needs substantially more variety and realistic street infrastructure.

Inspect every street and determine what would genuinely exist there.

Create or source additional assets where needed.

Consider:

- Different styles of streetlights.
- Traditional lantern streetlights.
- Modern LED streetlights.
- Wall-mounted lights.
- Bollards.
- Reflective bollards.
- Pedestrian barriers.
- Benches.
- Public bins.
- Recycling bins.
- Bus shelters.
- Bus stop poles.
- Bus timetables.
- Street nameplates.
- Road signs.
- Traffic signs.
- Pedestrian crossing equipment.
- Utility cabinets.
- Telephone cabinets.
- Electrical cabinets.
- Drainage covers.
- Manhole covers.
- Cycle stands.
- Planters.
- Public noticeboards.
- Advertising boards.
- Telephone infrastructure.
- Parking meters where appropriate.
- Traffic signal equipment.
- Street-side railings.
- Guardrails.
- Litter bins.
- Dog waste bins.
- Community information signs.

Do not put everything on every street.

Different street types need different furniture.

A residential terrace should not look like a town-centre shopping street.

An industrial estate should not have the same furniture as a historic high street.

Create street-furniture profiles for each district and road classification.

### 3.1 Street furniture positioning

All furniture must be placed intelligently.

Consider:

- Pavement width.
- Kerb position.
- Pedestrian clearance.
- Accessibility.
- Road visibility.
- Property entrances.
- Driveways.
- Junction sightlines.
- Existing street infrastructure.

Nothing should obstruct pedestrian movement unnecessarily.

Nothing should float, intersect buildings or sit at arbitrary angles.

## 4. STREETLIGHTS — CORRECT THE ACTUAL LIGHTING GEOMETRY

There is an existing defect with the streetlights.

The light sources are not properly aligned with the actual illuminated bulb or lantern geometry.

Some appear to be positioned away from the visible light-emitting part of the model.

This must be investigated and corrected throughout the world.

### 4.1 Inspect the actual streetlight models

For each streetlight type, inspect:

- Mesh geometry.
- Lantern position.
- Bulb position.
- Bracket orientation.
- Pivot.
- Root transform.
- Light component.
- Light direction.
- Light range.
- Intensity.
- Colour temperature.
- Shadows.
- Night-time visibility.

The light must originate from the actual illuminated section of the physical model.

Do not simply position a Point Light near the top of a pole and assume it is correct.

Where the model has an internal bulb position, use it.

Where it does not, establish the correct location through visual inspection and geometry.

### 4.2 Correct streetlight placement

Inspect every streetlight in the world.

Ensure:

- The base sits on the pavement or intended mounting surface.
- The pole has appropriate height.
- The lantern is above the correct area.
- The light does not appear detached from the model.
- The illumination spreads naturally.
- Light spacing is appropriate.
- Lights do not overlap excessively.
- Residential and commercial streets use appropriate lighting types.

Avoid putting streetlights at arbitrary equal intervals regardless of street geometry.

### 4.3 Night-time verification

Capture each representative street at night.

Check that:

- The actual lantern looks illuminated.
- The ground beneath it receives light.
- The light source does not appear to float.
- There are no unexplained bright patches.
- There are no completely dark gaps where lighting should exist.
- Windows and shopfronts contribute to the atmosphere.

Preserve performance through sensible light counts, baking, probes or other suitable rendering techniques.

## 5. GATES — COMPLETE PROPERTY ACCESS RECONSTRUCTION

**This is a high-priority requirement.**

Every appropriate residential front garden and rear garden must have a properly designed and functioning gate.

At present, some gates are oversized, incorrectly proportioned or simply do not look like they belong to the property.

This must be comprehensively corrected.

### 5.1 Audit every residential property

Inspect the complete property, not just the building frontage.

Identify:

- Front garden.
- Rear garden.
- Side passage.
- Front boundary.
- Rear boundary.
- Side boundaries.
- Access routes.
- Gate positions.
- Fence positions.
- Wall positions.

Every enclosed garden that requires access must have an appropriate gate.

Where a property has no enclosed front garden, do not invent a pointless gate.

Where a rear garden has access through a rear lane, provide a suitable rear gate.

Where a side passage provides rear access, provide a correctly positioned side gate.

### 5.2 Remove inappropriate baked-in gates

Some building assets may contain gates as part of their baked-in geometry.

Where these are oversized, badly positioned or visually inconsistent, replace them.

Investigate the best method for each asset:

- Remove the gate mesh from the model if safely possible.
- Hide the relevant mesh renderer if the gate is a separate child object.
- Use a material or mesh correction if appropriate.
- Modify the prefab using a non-destructive override.
- If necessary, create a corrected derivative asset.

Preserve the original FBX.

Do not damage the surrounding walls or property geometry.

Do not leave an obvious empty hole where a gate used to be.

Replace the gate with a properly sized gate that matches the architecture.

### 5.3 Gate scale

Gates must be designed around human dimensions.

Consider:

- Gate height.
- Gate width.
- Hinge position.
- Frame thickness.
- Handle position.
- Clearance.
- Opening angle.
- Wall height.
- Fence height.
- Player character proportions.

A gate must look like something a real person could comfortably open.

Do not make every gate identical.

Use different designs:

- Timber garden gates.
- Traditional metal gates.
- Metal-framed timber gates.
- Simple side-access gates.
- Traditional wrought-iron gates.
- Modern garden gates.
- Rear-lane gates.

Match the gate design to the property.

### 5.4 Every gate must work

Create a complete reusable gate system.

Each gate must:

- Open and close.
- Rotate around the actual hinge.
- Have correct opening direction.
- Have appropriate interaction range.
- Have a working interaction prompt.
- Have believable movement speed.
- Use appropriate sounds.
- Respect physical collision.
- Avoid clipping through the surrounding fence.
- Allow the player through.
- Preserve its state sensibly.

Check every gate in the town.

Create an automated report identifying residential plots without required front or rear gate access.

## 6. COMPLETE HUMAN-SCALE AND PROPORTION AUDIT

Continue the previous master-scale directive.

The player character remains the authoritative physical reference.

Inspect all environmental objects against the actual playable character.

Pay particular attention to:

- Gates.
- Fences.
- Walls.
- Bus stops.
- Bus shelters.
- Benches.
- Bins.
- Streetlights.
- Signs.
- Bollards.
- Doors.
- Windows.
- Vehicles.
- Park furniture.
- Commercial entrances.

Do not make everything larger to appear more detailed.

Do not make everything smaller to fit into the available space.

Use real dimensions.

Where possible, use actual manufacturer specifications and UK design guidance.

Check the model visually in the scene.

Create a visual scale-reference mode in the Unity Editor that can display a human reference model beside selected assets.

Flag incorrect assets and fix them.

## 7. NPCS — MAKE THE PEOPLE FEEL ALIVE

**This is another major priority.**

The town must not feel like buildings with identical walking characters scattered between them.

NPCs must feel like people occupying a real town.

Their movement, animations, reactions and activities must be believable.

### 7.1 Animation library expansion

Inspect all existing NPC models, animation controllers, animation clips, rigs and movement systems.

Identify missing animations.

Source, create or obtain suitable additional animations.

Use suitable animation packs, motion-capture resources, Blender, Unity animation tools or other available resources.

Check commercial-use licensing.

Build a consistent animation library.

Include:

**Movement**

- Normal walking.
- Slow walking.
- Fast walking.
- Jogging.
- Running.
- Turning.
- Stopping.
- Starting.
- Looking around.
- Standing idle.

**Social activities**

- Talking.
- Gesturing.
- Laughing.
- Arguing.
- Waving.
- Using a phone.
- Looking at a phone.
- Smoking.
- Sitting.
- Standing in groups.

**Environmental interactions**

- Opening gates.
- Opening doors.
- Entering buildings.
- Exiting buildings.
- Sitting on benches.
- Standing at bus stops.
- Waiting.
- Using public facilities.
- Picking something up.
- Putting something down.
- Carrying objects.

**Reactions**

- Being startled.
- Dodging.
- Falling.
- Stumbling.
- Recovering.
- Reacting to loud noises.
- Reacting to nearby vehicles.
- Reacting to the player.
- Reacting to collisions.

**Combat and injury**

- Hit reactions.
- Staggering.
- Falling.
- Knockdowns.
- Getting up.
- Limping.
- Protecting themselves.
- Being knocked off balance.

Do not just collect animation files.

Integrate them into actual animation controllers and behaviour systems.

### 7.2 Correct animation orientation

Eliminate sideways walking and unnatural movement.

Ensure:

- Characters face their travel direction.
- Foot placement matches movement speed.
- Turning is smooth.
- Stopping is natural.
- Starting movement is natural.
- Animations blend correctly.
- Root motion and navigation do not fight one another.
- Characters do not slide across the pavement.

Use appropriate animation blending and state transitions.

### 7.3 NPC activity and schedules

Give NPCs believable reasons to be in the world.

Examples:

- Residents walking around their neighbourhood.
- People visiting local shops.
- People waiting for buses.
- People sitting in parks.
- People walking dogs.
- People entering and leaving businesses.
- Groups talking.
- People walking home.
- People crossing streets.
- People standing outside commercial premises.

Create sensible activity profiles.

Vary pedestrian density by:

- District.
- Time of day.
- Weather.
- Location.
- Road type.
- Commercial activity.

Avoid identical movement loops.

Do not create excessive NPCs simply to increase population.

Prioritise convincing behaviour over raw numbers.

## 8. TRAFFIC INCIDENTS AND NPC REACTIONS

The world must support believable reactions to environmental events.

For example, a pedestrian being struck by a vehicle must not simply continue walking as though nothing happened.

Create a coherent collision and reaction system.

When a vehicle hits an NPC:

- Detect the collision using appropriate physical logic.
- Determine the impact direction and severity.
- Trigger a suitable animation.
- Apply appropriate physics or ragdoll behaviour where appropriate.
- Prevent the NPC from continuing its normal walking animation.
- Enter a suitable recovery or injured state.
- Ensure nearby NPCs can react.
- Ensure the NPC does not become permanently stuck in an animation.
- Restore navigation and behaviour only when appropriate.

Do not create exaggerated or unrealistic reactions for every minor contact.

Use different responses based on impact severity.

Include suitable animation blending and recovery.

Make sure collisions do not cause characters to fly through the air unnaturally.

### 8.1 Other world reactions

Introduce contextual responses to:

- Nearby vehicle horns.
- Sudden vehicle movements.
- Player running towards pedestrians.
- Nearby fighting.
- Loud environmental sounds.
- Vehicles mounting kerbs.
- Nearby accidents.
- Weather changes where appropriate.

The world should react naturally rather than remain completely indifferent.

Preserve existing combat and crime gameplay.

## 9. MAKE THE STREETS FEEL OCCUPIED AND UNIQUE

Conduct a complete street-by-street environmental dressing pass.

Every street needs a distinctive combination of assets and activity.

Look for opportunities to add:

- Different styles of benches.
- Bus shelters.
- Bus timetables.
- Street signs.
- Road signs.
- Different lamp designs.
- Utility infrastructure.
- Public bins.
- Wheelie bins.
- Commercial waste.
- Litter.
- Posters.
- Graffiti.
- Outdoor seating.
- Delivery crates.
- Shop displays.
- Planters.
- Garden furniture.
- Washing lines.
- Bicycles.
- Parked vehicles.
- Roadside objects.
- Advertising boards.
- Noticeboards.
- Traffic equipment.

Use environmental storytelling.

A takeaway should have different surrounding details from a residential street.

A pub should feel different from a convenience shop.

A back lane should feel different from a main road.

A park should feel different from a residential green.

Avoid repeating the same environmental arrangement.

## 10. PROPERTY AND GARDEN COMPLETENESS

Audit every residential plot.

Check front and rear gardens individually.

Ensure:

- Correct building footprint.
- Appropriate front boundary.
- Correct rear boundary.
- Functional gates.
- Correct fence heights.
- Proper side access.
- Sensible garden paths.
- Appropriate vegetation.
- Realistic garden furniture.
- Appropriate maintenance levels.

Introduce more variety.

Some gardens should be well maintained.

Some should be ordinary family gardens.

Some should be untidy.

Some should have sheds.

Some should have patios.

Some should have extensions.

Some should have children’s toys.

Some should have washing lines.

Some should have bins.

Some should have outdoor seating.

Do not repeat identical garden layouts.

## 11. ENVIRONMENTAL SURFACE AND MATERIAL QUALITY

Continue improving:

- Grass.
- Concrete.
- Tarmac.
- Brickwork.
- Roofs.
- Pavements.
- Kerbs.
- Walls.
- Fences.
- Metalwork.
- Glass.
- Wood.

Introduce real material variation.

Remove obvious repeating patterns.

Use surface damage, wear, dirt, repairs and environmental variation appropriately.

Make sure materials look convincing from the player’s camera height.

Do not introduce a completely different art style.

Maintain a cohesive visual identity throughout the city.

## 12. WORLD MECHANICS AND INTERACTIVITY

The town must function as well as look convincing.

Audit all world systems.

Include:

- Gates.
- Doors.
- Pedestrian navigation.
- Traffic navigation.
- Vehicle parking.
- Collision.
- Environmental interactions.
- Bus stop behaviour.
- NPC activities.
- Public-space usage.
- Player interactions.

Every interaction must have a proper lifecycle.

An NPC must not become stuck after interacting with a bench.

A gate must not become permanently locked after opening.

A pedestrian must not remain in a collision state forever.

A vehicle must not become stuck against an invisible collider.

An interaction must not leave player controls disabled.

Inspect the existing systems before modifying them.

Preserve existing gameplay functionality.

## 13. PROFESSIONAL ENVIRONMENT QA DASHBOARD

Create a Unity Editor environment-quality dashboard.

It should allow the entire town to be inspected systematically.

Include categories for:

**Visual inspection**

- Streets photographed.
- Reference comparisons completed.
- Streets requiring further work.
- Missing environmental details.
- Repeated asset arrangements.

**Scale**

- Incorrectly scaled objects.
- Gate dimensions.
- Street furniture dimensions.
- Human-scale validation.

**Lighting**

- Misaligned light sources.
- Incorrect lantern positions.
- Missing night-time illumination.
- Excessive lighting overlap.

**Properties**

- Missing front gates.
- Missing rear gates.
- Incorrect boundaries.
- Inaccessible rear gardens.
- Incorrect fence placement.

**NPCs**

- Missing animations.
- Incorrect orientation.
- Navigation failures.
- Stuck states.
- Collision reaction failures.

**Roads**

- Unfinished road endings.
- Missing street infrastructure.
- Disconnected pavements.
- Incorrect vehicle routes.

**Performance**

- Excessive draw calls.
- Expensive lights.
- Excessive NPCs.
- Unnecessary GameObjects.
- LOD problems.

The dashboard should provide clear, actionable results.

Where possible, allow selecting a reported object directly in the Unity hierarchy.

Do not automatically make destructive changes.

## 14. EXECUTION PRIORITIES

Follow this order.

### PHASE 1 — COMPLETE WORLD INSPECTION

Inspect the current latest Unity implementation.

Capture screenshots of every street and district.

Create the street reference library.

Identify the biggest remaining quality problems.

### PHASE 2 — VISUAL REFERENCE COMPARISON

Compare actual in-game streets with similar real-world North East England streets.

Create detailed street-by-street reports.

### PHASE 3 — SCALE AND POSITIONING

Correct human proportions.

Correct oversized gates.

Correct street furniture.

Correct bus stops.

Correct streetlight geometry and light source placement.

### PHASE 4 — PROPERTY COMPLETENESS

Audit all front and rear gardens.

Replace inappropriate baked-in gates.

Install correctly scaled functional gates.

Correct fencing and access.

### PHASE 5 — STREET FURNITURE AND ENVIRONMENTAL DETAIL

Add missing infrastructure, variation, litter, street objects and environmental storytelling.

### PHASE 6 — NPC ANIMATION AND BEHAVIOUR

Expand animation libraries.

Correct movement.

Introduce activities, reactions and natural behaviours.

### PHASE 7 — WORLD REACTION MECHANICS

Implement collisions, traffic incidents, NPC reactions and recovery states.

### PHASE 8 — FULL WORLD INTEGRATION

Ensure every system works together.

### PHASE 9 — COMPLETE VISUAL REINSPECTION

Photograph all streets again.

Compare the improved versions with the original screenshots and real-world references.

Identify remaining problems.

Continue correcting them.

### PHASE 10 — GAMEPLAY AND PERFORMANCE VERIFICATION

Test the actual game.

Walk through the town.

Interact with gates and doors.

Observe NPCs.

Observe traffic.

Test collisions.

Test night-time lighting.

Check performance.

Do not mark untested features as complete.

## 15. IMPORTANT IMPLEMENTATION RULES

- Do not delegate to subagents.
- Do not stop at planning.
- Do not assume a system works because its code compiles.
- Do not use screenshots as a substitute for functioning mechanics.
- Do not add random assets just to increase density.
- Do not scale assets by guesswork.
- Do not make every street look identical.
- Do not create oversized gates.
- Do not leave residential gardens without appropriate access.
- Do not leave broken baked-in gates in place.
- Do not leave detached or misaligned streetlight illumination.
- Do not leave NPCs with incomplete animation states.
- Do not let NPCs continue walking after serious collision events.
- Do not break existing player controls or combat.
- Do not destructively overwrite original source assets.
- Do not sacrifice performance unnecessarily.
- Do not silently change the rendering pipeline.
- Do not claim that an entire district has been audited if only a few screenshots have been inspected.
- Use Git checkpoints.
- Preserve existing functionality.
- Make changes in reversible stages.

## 16. FINAL ACCEPTANCE STANDARD

I want to be able to walk through any district and feel as though I am walking through a real North East England town.

I want streets to have their own personalities.

I want street furniture to look correctly sized and positioned.

I want gates to match their houses, have believable dimensions and actually work.

I want streetlights to illuminate from the correct physical location.

I want front and rear gardens to feel complete.

I want pavements to look realistic.

I want NPCs to move, interact, react and behave naturally.

I want the world to react when things happen.

I want traffic and pedestrians to coexist naturally.

I want the environment to feel occupied, imperfect and authentic.

I want the difference between a screenshot of the game and a photograph of a comparable real street to become increasingly difficult to identify at normal gameplay viewing distances.

The world must not merely contain realistic assets.

The relationships between the assets must also be realistic.

A correctly sized bus stop in the wrong place is still wrong.

A realistic gate that cannot open is still incomplete.

A streetlight with a working light component in the wrong position is still defective.

An NPC with a good walking animation who walks sideways is still defective.

A beautifully textured street with no meaningful activity is still lifeless.

Judge the entire experience.

## FINAL DIRECTIVE

Take ownership of the entire Hard Graft environment.

Become the person who walks every street, studies every building frontage, examines every garden, checks every streetlight, watches every pedestrian and identifies every detail that makes the world feel artificial.

Use actual visual evidence.

Compare the game against real places.

Find the missing details yourself.

Create or acquire whatever is necessary.

Implement the improvements.

Return to the Unity environment and inspect your work again.

Repeat this process.

I am not asking for another 10% of random improvements.

I am asking for a fundamental increase in the overall quality of the world.

Build a town that feels real when you walk through it, not just when you look at it from above.

Execute the complete assignment, verify the results and provide a factual final report.

**DO NOT STOP AT THE PLAN. DO NOT STOP AT THE FIRST PASS. KEEP INSPECTING, COMPARING, CORRECTING AND POLISHING UNTIL THE ENTIRE WORLD MEETS THE REQUIRED STANDARD.**
