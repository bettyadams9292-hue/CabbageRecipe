# Aesthetic directive

Approved by Leeko, 31 December 2026, 02:51: "this is exactly the style we are looking for, save this look as the aesthetic directive going forward."
**Everything built from now on is held up against these pictures:** `Docs/art/look/`. If it wouldn't sit in them unnoticed, it isn't finished. This wins over older notes on how the world should look.

The standard: Hylton Terrace (rebuilt bay terraces) and the corner offices.

## The rules
1. **Real first.** Find photographs of the real thing in the North East, front and back, before modelling. Write the reference in `Docs/BUILDING_REGISTER.md`.
2. **It has to make sense.** Every door leads somewhere, every room has a window, stairs have landing windows, bathrooms have small frosted ones over the soil pipe. Backs and sides get the same care as fronts.
3. **Nothing is new.** Brick is sooty and faded, stone has gone grey, paint is chalked, iron has rusted at the joints. No bright orange brick, no pure white. Buildings built since 1990 are cleaner, not clean.
4. **No two alike.** Grime, leaks, replaced bricks, slipped slates and door colours come from where a building stands. Neighbours never match.
5. **Made, not moulded.** Square edges, real reveals, true brick courses (75 mm). Sashes, sills, lintels, cornices and panels are geometry. Nothing lumpy, nothing low poly.
6. **Fixtures and fittings.** Textured doors with their ironmongery, sashes with horns and lifts, gutters on brackets, downpipes with swan necks, soil stacks, flues, wastes.
7. **Lived in.** Furnished rooms behind the glass. Curtains drawn and lights on as it gets dark, each household in its own time. Boarded-up houses: never lit, no curtains, no doors.
8. **British, and North East.** Never American, never generic. Signs only where a real one would be.
9. **Light.** Soft northern daylight, long shadows, muted colour. Warm windows against a blue night.

## How it's made
`Tools/Buildings` (`kit.py` parts, `surfaces.py` materials, `rebuild.py` the buildings), `Look/Building.shader` (ageing), `Look/LitWindow.shader` (glass and rooms). Use these before making anything new.
