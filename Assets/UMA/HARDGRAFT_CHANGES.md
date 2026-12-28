# UMA in Hard Graft

UMA 3.1.7 from https://github.com/umasteeringgroup/UMA/releases (MIT, see LICENSE.md and CONTENT_LICENSE.md).

Left out: Unity Store animation clips (Challenger, not MIT), Medieval clothing, elf and orc races, HDRP files, sample scenes,
tests, documentation, the Timeline tracks (they need a package the project doesn't use).

Changed from the release:
- Core/Editor/Scripts/ImportProcessor.cs: no longer adds tags to ProjectSettings.
- Core/Editor/Scripts/WelcomeToUMA.cs: no longer opens its set-up window by itself.
- InternalDataStore/InGame/Resources/UMASettings.asset: welcome window and toolbar off; ignore and keep tags are Unity's own.

Hard Graft's own people code is in Assets/HardGraft/People. Nothing of ours is in this folder.
- Left out: the Timeline tracks (Core/Timeline and their editors): the project has no Timeline package.
- UMA3/Textures/Fem_Eyes_base_desaturated.png: the painted blue iris made plain grey and its pupil widened (a blue ring showed round every pupil). Made by Assets/HardGraft/People/Source~/eye.py.
- UMA3/Wearables: all sample garments' pictures, overlays, recipes and icons left out (a real brand's name and prints). Kept: the
  garments' meshes and fabric relief that our own plain clothes (Assets/HardGraft/People/Clothes) are cut from, and all hair.
- UMA3/Wearables/Textures/shoe_low_white_NM.png, shoes_tall_black_NM.png: the brand's name in the sole made a plain panel.
- The two teenage faces: everyone in the game is an adult.
- UMA3/Textures: 22 skin relief maps (13 here, 9 in AlternateFaces) compressed to BC7 and no longer readable, to save memory: import settings only.
- InternalDataStore/InGame/Resources/AssetIndexer.asset: holds no references to the garments, so each loads when it's worn. After adding or
  re-cutting garments run the people job {"do":"letgo"} again. UMA's own build step puts the references back, so a built game still loads them all.
