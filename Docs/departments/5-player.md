# Department 5: player, animation, camera, character bodies

## Objective
Character movement that looks and feels natural in 3D: no spinning, swirling or unnatural turning. The original's
fighting rules and numbers stay exact (Tools/Parity stays green). The camera never steers movement. Then Look/: people
built at run time from appearance.

Files owned: FightWorld, CameraRig, PlayerInput, HumanRigView, FighterView, Anim/, Look/, Sim movement/turning,
Game/Player/, Editor/Player/.

## Root cause of the spinning (proven 2026-12-22)
Repro: the real sim and FighterAnimator, stepped at 60 Hz with scripted camera-relative input. Each rendered frame
logs the sim's fwd yaw against the drawn yaw.
1. **Unstable turn spring (main cause).** `FighterAnimator.TurnTo` integrated a critically damped spring with explicit
   Euler (step = min(dt, 1/30), w = rate·1.15). In combat mode (an enemy within 7 m, a busy state, or a weapon in hand)
   the rate is 24, so w = 27.6. At 1/30 s the damping factor is 1 − 2·w·step = −0.84, so the turn speed flips sign
   every frame.
   - At 25 fps, walking past an idle enemy: the sim turned smoothly at 46°/s while the drawn yaw jumped ±180° (4487°/s,
     41 turn reversals in 3 s).
   - The same scenarios at 60 fps were stable.
2. **Two facing authorities.**
   - Roaming, the animator faced its own smoothed velocity (walkYaw, rate 11). In combat it faced the sim's fwd, and
     the 7 m "combat" flag flipped between them.
   - The sim's fwd snaps on a frame (a reversal is 10800°/s, leaving the 6 m range up to 134° in one tick).
3. **Camera assist.** CameraRig's fight assist turned the camera while a direction was held. Input is camera-relative,
   so the player circled.

## Decisions
- **The sim decides facing; the view only draws it.** The sim keeps the original rule (facing set on the frame). I tried
  a sim-side roaming turn rate, but parity regressed (5353 → 5339 scenarios identical), because the original snaps
  facing in states that also happen out of combat (target KO'd, combat timed out). So natural turning lives in the
  drawing.
- **The drawn facing follows the sim's facing (or yawOverride)** on a critically damped spring solved in closed form
  (Game Programming Gems 4, "Critically Damped Ease-In/Ease-Out Smoothing", the same as Unity's SmoothDamp). It's
  stable at any dt, has a hard per-frame rate cap (|Δ| ≤ maxRate·dt) and doesn't overshoot.
  - In a fight (vitals.IsInCombat or a non-walk state): T 0.045 s, 25 rad/s.
  - Roaming: T 0.065–0.105 s (longer at speed), 14 rad/s still falling to 8 rad/s at a sprint. A reversal (> 120°)
    keeps 14 rad/s.
  - yawOverride (put somewhere): T 0.12 s, 9 rad/s.
  - Teleports (> 1.2 m in a frame) arrive already facing the new way.
- **Camera:** the fight-framing assist only acts when there's no move input and no look input for 0.6 s.
- **Movers.Field:** FightWorld reports the player after every Sim.Step (MoverIds.Player) and removes it on destroy.

## Tests
- `Hard Graft/Tests/Movement acceptance` (Game/Player/MovementAcceptance.cs, Editor/Player/MovementMenu.cs) drives the
  real PlayerInput through virtual keyboard and pad devices, the sim and the animator, as FightWorld does, at 60, 30,
  25 and 20 fps.
- Scenarios:
  - 8 directions, walking and running
  - reversals, walking and running
  - stop and start
  - a stick circle and the circle's path error
  - the camera turning while W is held
  - rest drift
  - walking past an idle enemy
  - squared-up strafing out of range, out of a fight and in one
  - walking into a wall at 45°
  - an area change (teleport)
- Every scenario checks:
  - drawn rate ≤ 1500°/s
  - zero turn reversals while the input is unchanged
  - error beyond lag ≤ 2°. A smooth follow trails a steadily turning target by w·T, so the allowed error is
    |sim turn rate|·0.105 s plus 2°. After a step of more than 20° in the sim's facing it allows 4·T to settle.
- Result 2026-12-22: 113/113 PASS. The worst roaming turn is 802°/s, the worst fight turn 1432°/s, 0 reversals; the
  circle path error averages 7–9°.
- Parity (`bash Tools/Parity/run.sh <scratch>`): doubles 5353/5360, floats 5118/5360, the same as before this work.
  The 7 double diffs (brain/boss) predate it.

## Camera (2026-12-23)
Problem seen in Play Mode: Cinemachine Avoid Obstacles treated bins and lamp posts on Default as walls, so walking back
past them put the camera inside the head, or lost the player entirely.
- **CameraRig solves the whole pose itself** (Third Person Follow is switched off at start and only read for its
  numbers); the CinemachineCamera carries the pose. The rig owns yaw and pitch; it never steers movement.
- **What counts as solid:** Counts(c) is walls, floors, ceilings and roofs. Excluded:
  - the Props layer (slot 8, approved by the Director)
  - thin things, at most 1 m across (posts, bins)
  - low small things, under 1.9 m tall and under 6 m across (parked cars, benches)
- **Search order:** this shoulder level; the other shoulder level; then lifting over him in steps of 12–64°. Backed
  into a corner of a room (wall behind, ceiling above), it swings the rig yaw round him to the nearest clear side,
  at 90°/s at most.
- **Distances:** MIN_FRAME is 2.6 m (about 70% of a 55° picture for a 1.8 m man); MIN_HEAD is 1 m.
- **Easing:** the arm comes in quickly and goes out slowly. The shoulder and lift ease. The pose actually drawn is
  re-checked, and a cut is taken rather than show a wall. When pulled in, the camera aims progressively at his middle.
- **Follow lag:** smoothing never trails more than 0.4 m.
- **Tests:** "Hard Graft/Tests/Camera acceptance" (Game/Player/CameraAcceptance.cs) builds a course 6 km away and runs
  it at 60 and 25 fps. Every frame it checks that head and feet are on screen, he fills at most 70% of the picture,
  the camera stays at least 1 m from his head and outside walls, and his head isn't hidden.
  - Course: open road (keeps 3.4 m+ while he walks and sprints towards it), back past bins / lamp / parked car, along
    a wall and round its corner, a 2.5 m alley along and across, back to a wall with the camera turned all round,
    and a small room with a ceiling.
  - Result: all pass before the room scenarios were added. The room scenarios came after the in-game check showed a
    ceiling problem (thin ceilings used to be ignored); they're in Drafts/player and still to be run.
- **Known:**
  - Looking across a 2.5 m alley gives a top-down view in which he is small (8% of the picture).
  - The test's bins, lamp and car are on Default, which proves the size rule; Props makes it simpler once Depts 3 and
    4 use it.

## Combat parity
- The 7 web/Unity diffs were 1-ulp seeds.
- Boxer 5: the run speed was multiplied in a different order. My draft of Fighter.cs fixes it with the web game's
  order and scalar ease/knock when the motion is on the line.
- The other 6: .NET Math.Sin/Cos differs from V8. Dept 1 is adding JsMath (fdlibm port) for FighterAI. I'll then
  switch V2.FromYaw to it.

## Status (stages)
- Turn fix, tests, camera assist, Movers report: Implemented · Compiled · Tested (edit mode).
- Play Mode check: waiting for a slot. Dept 8 (a413d31ecfb3408cc) will message when play mode is free. Don't run Unity
  commands while they measure.

## Next
1. Play Mode check with PNG sequences.
2. Stride matched to speed (no foot slide); ground alignment, kerbs and steps; sliding along walls (the sim's arena
   clamp already slides).
3. Look/: garment dye shader (HumanBuilder.ts dyed(): luminance over mean × garment colour; hand wraps show bright
   blue), irisColour(); run-time characters from appearance with clothes and LODs, for Depts 1 and 6.

## Earlier work (controls parity)
PlayerInput is a full port of InputManager.ts. It provides:
- `OnMenu`, `MenuPressed`, `OnUse` / `UsePressed`, `OnHotbar` / `TakeHotbar`
- `CancelPress`, `Flush`, `Rumble`, `MoveHeld`
- the pad's Back swap on release and Back+X/Y/A/B hotbar, D-pad movement, 280 ms sprint timing
