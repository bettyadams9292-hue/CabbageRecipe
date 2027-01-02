# One physical character framework: what was compared and what was picked

**Overtaken the same day by [OWN_PHYSICS_ENGINE.md](OWN_PHYSICS_ENGINE.md):** measured, a body of our own does the part PuppetMaster was picked for, so it is now the fallback and not the choice. The comparison below still stands.

1 January 2027. The briefs are Derek's. Nothing below has been bought or installed yet.

## What we have

- Every person's pose comes from our own code (`Scripts/Anim/FighterAnimator.cs`), worked out in `LateUpdate` on a hidden skeleton and put on the UMA one (`People/UmaBody.cs`). Unity's Animator is switched off on every UMA person.
- Already there and kept: foot planting and steps, slopes, leaning into turns, aiming blows, hand grips, joint limits, looking at things, 60-a-second fight rules, AI, navigation, clothes, muscle.
- Missing: any physics on a body at all. No person has a rigidbody, a joint or a ragdoll. Reactions, falls and get-ups are written sequences, and bodies are kept out of each other by a solver of ours.

So the gap is the physics layer, not the pose layer.

## Compared

Prices are as seen on 1 January 2027, before tax, and some are sale prices.

| | What it is | Fits how we pose people? | Unity 6 / URP | Price seen | Verdict |
|---|---|---|---|---|---|
| **PuppetMaster 1.5** (RootMotion) | A physics body that follows whatever pose the character's in, gives way when hit, falls, gets up | Yes, by its manual: it reads the pose each frame, has a hook just before, and builds ragdolls at run time. Still to be proved on UMA | Listed for 6000.0 and 6000.4, URP | €41.40 (half price; €82.80) | **Picked** |
| **Final IK 2.5** (RootMotion) | Full-body, look, aim, grounding IK | Yes, needs no Animator | Same | €41.40 (half price; €82.80) | Not now: our own IK already does feet, hands and aim. Look again for grappling |
| **Unity Animation Rigging** | Free IK constraints | Poorly: it runs in the Animator, which we don't use, and our pose would overwrite it. No physics | Ships for Unity 6 | Free | No |
| **Active Ragdoll Creator 3.0** (Qsama) | Physics body with balance, stumbles, falls, get-ups, physics LOD | Poorly: it follows an Animator and needs Animation Rigging | 6000.3 | €26.22 | Fallback. Closest feature list, but version 3 is from September 2026 and there are four reviews |
| **Self-Balancing Active Ragdoll 1.1.5** (Frost Punch) | Physics body that walks by itself | No: it brings its own walk and controller | 6000.3 | €9.19 (half price) | No: about 5-6 people at once by its own write-up, poor on stairs |
| **Despair Physics 1.0** (Phased Array) | Not explained on the page we could read | Unknown | Lists only 2022.3 | €110.41 | No: days old, no reviews, no manual found |

## What PuppetMaster won't do

It isn't Euphoria. It doesn't decide to take a step to save itself; reviewers say its "stagger" is a stumble into a fall. Steps to keep balance come from the foot code we already have, fed by how far the physics body's been pushed.

## How it goes together

```
sim (rules, AI, moves) -> FighterAnimator (pose) -> UMA skeleton -> physics layer -> what's drawn
                                 ^                                      |
                                 +------ pushed this far, off balance --+
```

- The physics layer sits behind one small interface of ours. Without the package the game compiles and plays as it does now.
- Levels: **full** for the player and whoever's fighting near them; **kinematic** (can be bumped, wakes on a knock) for people close by; **off** for everyone else.
- Behaviour profiles are data: build, strength, balance, how quickly someone gets up, how much they guard themselves.

## Licence

These are "Extension Assets": one seat for each person with the package's files, two computers a seat. They can ship inside the built game. **This repository is public, so a bought package's files must never be committed.** They stay on the owner's PC, ignored by git.

## Not checked

No package has been run on a UMA person here. The cost of a physics body per person hasn't been measured here yet.

## Sources

[PuppetMaster](https://assetstore.unity.com/packages/tools/physics/puppetmaster-48977), [its manual](http://root-motion.com/puppetmasterdox/html/index.html), [Final IK](https://assetstore.unity.com/packages/tools/animation/final-ik-14290), [Animation Rigging](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/index.html), [Active Ragdoll Creator](https://assetstore.unity.com/packages/tools/physics/active-ragdoll-creator-universal-character-242757), [Self-Balancing Active Ragdoll](https://assetstore.unity.com/packages/tools/animation/self-balancing-active-ragdoll-370608), [a write-up of it](https://jettelly.com/blog/self-balancing-active-ragdoll-in-unity-breakdown-of-an-upcoming-tool), [Despair Physics](https://assetstore.unity.com/packages/tools/physics/despair-physics-424524), [store terms](https://unity.com/legal/as-terms), [seats](https://support.unity.com/hc/en-us/articles/208601846).
