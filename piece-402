# Sloyd: first Agent message for a brick house

Send this as one message with no line breaks (Enter sends). Swap the parts in [brackets].
Written after House 02, where each of these points cost a round when it was left out.

## Message

This model is the design reference. Rebuild it as clean, flat, game-ready geometry named "[NN Name]", as a new copy, original kept. Blender operations only, 0 credits, no image generation, no renders, fast vectorised numpy for textures; stop and tell me if anything would use credits.

SIZE: exactly [W] m wide, [H] m high including chimney pots, [D] m deep including steps and canopies. One object, origin at ground centre, under 10,000 triangles, at most 6 materials, 2048 textures.

FORM: [house form, bays, roof, chimneys]. All walls flat and vertical, closed all round, flat level base, no gaps. FRONT: [windows and doors]. REAR: [windows and back doors: separate frame, glazed top half, recessed lower panel, handle, stone step]. ENDS: [small windows]. No ground, garden, fence, letters or numbers.

DETAIL: white window frames 6 cm wide with sills; front doors with four raised 2 cm panels, handle and letter plate; black gutters front and rear with downpipes; dark soffits and fascias; ridge tiles.

BRICK: 2048 x 2048 repeat with exactly 8 bricks across and 24 courses up, plain stretcher bond. All 24 horizontal joints present, about 11 pixels thick; vertical joints one course high, moved half a brick on every other course. UVs 0.5556 per metre in both directions, so one repeat is 1.8 m, a course is 75 mm and a brick 225 mm. Courses level, starting at the ground and lined up round corners. Fine round clay grain at 6 percent, small tone change from brick to brick, no blotches, no dark or bright odd bricks.

LINTELS over [rear, side and front] openings: a row of separate upright quads, each 75 mm wide and 225 mm high, each mapped to one whole brick of the wall texture turned 90 degrees with half a joint on each side.

ROOF: [slate / tile] in level rows with a clear shadow line under each row; each tile its own tone within 7 percent, no clumps. Small roofs match the main roof.

COLOURS as final sRGB pixel values saved in the base colour image, read back: [brick average], mortar 122,112,98, [roof average], frames 226,226,220, glass 30,35,40, timber and gutters 36,33,31, stone 150,144,132, pots 150,84,58, [doors].

ROUGHNESS: brick and roof 0.95 with specular 0.15, stone 0.90, timber 0.75, frames 0.55, doors 0.45, glass 0.12; metallic 0 except handles.

CHECK BEFORE FINISHING: 24 joints up and 8 across in the brick image; UV density on three walls; brick in the middle and mortar on both edges of a lintel quad; size; triangles; materials; both average colours. Report these and anything imperfect.

## Then look at the model, never only at the report

1. Front, both ends, rear, four eye-level corners, roof, underside.
2. Zoom right in on a plain wall: is the bond right, with every joint there?
3. Count courses against a window: 1.5 m is 20 courses.
4. Zoom on a lintel and a front door.
5. The studio light makes angled walls look pale; compare in "Unlit" before calling it a fault.

## Send it in two steps

The Agent has a length limit for one operation and quietly condenses a long request (found on House 03). So:

- **A:** geometry, sizes, openings, lintel quads, UVs, flat colours. Four materials: Brick, Roof, Glass, and Details (one colour sheet with a flat swatch of at least 128 px for each other colour). Check the shape.
- **B:** brick, roof and roughness textures, once A is right.

Two jobs at most run at once on the shared account. If both slots are full, the Agent says so and nothing runs: look in My Stuff, wait for one to finish, then say "retry". Never cancel a job that is not ours.

Say these in step B too (each cost House 03 a round): merge back to exactly 4 materials, with all plain colours on the Details sheet; roof edge and underside faces use the plain dark timber swatch, never slate; back doors get a raised lower panel; brick average 114,64,50.

From House 04, say in step A: window frame, sashes and glass sit together 8 cm back in the opening (else the glass lands far behind the frame with brick between); lintels and sills stand 2 cm in front of the wall (else brick flickers through); 20 cm of brick between any lintel and a gutter, 15 cm between a door frame and a downpipe; gutters dark on every face.
The report can also be wrong the other way: on 04 C it said the door panels were missing when they were there.

## Lessons from 24 December (rows 5 to 13)
- Start from an approved building: open it, Fix with Agent, and say "The result must contain ONLY the new building". No picture or 3D generation needed. Most rows take 2 to 4 rounds.
- Keep the message under 2,000 characters, with no line breaks, and finish with an end marker such as "End of A13."
- Colours: "plain sRGB pixel values written directly, no linear conversion, base colour factor white". Without it, dark paint comes out pale or black.
- Brick: "one base colour times a single random number, the same for all three channels". Mortar must differ clearly from the brick.
- Glass: "one opaque dark colour 30,35,40, roughness 0.12, metallic 0", or it comes out pale blue.
- Lintels: say they take their tones from the wall bricks, or they come out bright orange.
- Eaves: white fascia first, then the dark gutter fully in front of it. Allow 15 cm outside the listed size for gutters.
- Ask in the first message for ridge tiles, lead flashing, gutters front and rear, rear lintels, and a step at each door.
- Do not trust the Agent's list of what is missing. It has reported gutters, ledges and ridge tiles as absent when they were there. Look at the model.
- Roof edge: "the tiles cover the fascia top completely and overhang the middle of the gutter, no white visible from above". Rows 15 and 16 both showed a white line there.
- Downpipes: "2 cm off the wall with brackets, joined to the gutter by a swan neck". Otherwise they hang in the air under the gutter.
- Slates: "courses parallel to the eaves, long side pointing down the slope". A single-slope roof came out with them sideways.
- Weathering: ask for soft, feathered edges. Rust came out as a zigzag band and moss as square blocks.
- See-through or multi-coloured parts: say "no vertex colours, use a base colour image". Unity ignores vertex colours on standard materials.
- When recolouring to a new scheme, say "each part on its own right swatch, read the colour back". Row 28 came out with every stone, frame and door near-black.
- Dormers: give the window size and say it fills most of the front. Otherwise the window comes out tiny.
- Bay windows: say "closed underneath, brick base with no gap".
