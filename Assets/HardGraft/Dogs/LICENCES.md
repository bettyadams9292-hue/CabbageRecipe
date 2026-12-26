# Dogs: where everything came from

Every source here may be used commercially and passed on.

| What | Source | Licence | What we changed |
|---|---|---|---|
| German Shepherd: body, skin textures, starting skeleton (`Resources/Dogs/german_shepherd`) | “German Shepherd” by 3dskillup.art, https://3dskillup.art/free-assets/german-shepherd/ | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Mouth cut open; lower jaw reshaped; teeth, gums and tongue added; jaw and tongue bones; puppy and snarl shapes; lower-detail versions; new coat colours; all animations |
| Collar, harness, lead | Made for Hard Graft (`Source~/straps.py`, `DogLeadView.cs`) | Ours | |
| All dog animations | Made for Hard Graft (`Source~/doganim.py`) | Ours | |

**The game's credits must say:** “German Shepherd” by 3dskillup.art, licensed under CC BY 4.0, modified.

## Rebuilding a dog

The Blender scripts are in `Source~` (Unity ignores that folder). With Blender 5:

    blender -b --python build.py -- german_shepherd <source .blend> <out folder>
    blender -b --python coats.py -- german_shepherd <source .blend> <its 2048 maps> <its 1024 maps> <out folder>
