# Dogs: where everything came from

Every source here may be used commercially and passed on.

| What | Source | Licence | What we changed |
|---|---|---|---|
| German Shepherd: body, skin textures, starting skeleton (`Resources/Dogs/german_shepherd`) | “German Shepherd” by 3dskillup.art, https://3dskillup.art/free-assets/german-shepherd/ | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Mouth cut open; lower jaw reshaped; teeth, gums, tongue, eyes and whiskers added; skin laid out again and repainted at 4K; jaw and tongue bones; puppy and snarl shapes; lower-detail versions; new coat colours; head rebuilt (`Source~/head.py`); all animations |
| Pit Bull, Rottweiler, Cane Corso, Malinois: bodies and starting textures (`Source~/bodies`) | The free dog models on mint.gg, https://mint.gg/free-3d-dog-models | CC0: free for commercial use, no credit needed | Put on the shared skeleton; mouths cut open and lined; teeth, tongue, eyes, eyelids, whiskers, toes, claws and nostrils made; laid out again and painted hair by hair at 4K; puppy, snarl, blink and breathing shapes; lower-detail versions; heads rebuilt; all animations |
| XL Bully, Staffie | The same Pit Bull body, given their own proportions and coats (`Source~/bodies.py`) | CC0 | As above |
| Fur, eyes, webbing, padding and metal pictures (`Resources/Dogs/fur`, `gear`) and the fur, eye and ground-height shaders | Made for Hard Graft (`Source~/strands.py`, `gear.py`, `Fur.shader`, `Eye.shader`, `GroundHeight.shader`) | Ours | |
| Training kit (ropes, sled and weights, poles, hurdles, tyre, tunnel, A-frame, dog walk, see-saw, ball, lure) and the wet-ground shader | Made for Hard Graft in code (`Scripts/Game/Dogs/Training`, `DogProps.cs`, `fur/Wet.shader`) | Ours | |
| Collar, harness, lead | Made for Hard Graft (`Source~/straps.py`, `DogLeadView.cs`) | Ours | |
| All dog animations | Made for Hard Graft (`Source~/doganim.py`) | Ours | |

**The game's credits must say:** “German Shepherd” by 3dskillup.art, licensed under CC BY 4.0, modified.

## Rebuilding a dog

The Blender scripts are in `Source~` (Unity ignores that folder). With Blender 5, for any breed in `bodies.py`, or `german_shepherd`:

    blender -b --python build.py -- <breed> <the shepherd's .blend> <out folder> <folder to keep <breed>.blend in>      (model, movements, straps)
    blender -b --python coat.py -- <breed> <the shepherd's 2048 maps> <that folder> <out folder> 4096                     (all its coats; a few minutes)
    blender -b --python strands.py -- <Resources/Dogs/fur>          and          gear.py -- <Resources/Dogs/gear>

A new coat is a line or two in `coats.py`. After changing a body's shape, run both: the coat is painted to fit the model.
