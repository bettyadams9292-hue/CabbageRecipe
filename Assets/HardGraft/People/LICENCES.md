# People: where everything came from

| What | Source | Licence |
|---|---|---|
| Bodies, faces, skin, eyes, hair, beards, eyebrows, and the cut (mesh and fabric relief) of the clothes | UMA 3.1.7, https://github.com/umasteeringgroup/UMA/releases, in `Assets/UMA` | MIT (`Assets/UMA/LICENSE.md`, `CONTENT_LICENSE.md`) |
| Cloth, weave, creases, seams, words and stripes on every garment and shoe (`Clothes/hg_*`, `Resources/People/Fabric`) | Made for Hard Graft by `Source~/details.py`, `garments.py`, `shoes.py`, `fabric.py` and `cloth.py` | Ours |
| New cuts of garments (`hg_cut_*`) | Re-cut from UMA's sample garments by `Editor/Tailor.cs`; collars, hoods and neckbands are new | MIT (UMA), our changes |
| Hats, helmets, masks, hand wraps, jewellery, bags, belts, radios, badges, tattoos and scars | Drawn and built by the code in this folder | Ours |
| Code in this folder | Written for Hard Graft | Ours |
| Movement | The project's own captures and clips, already in the game. UMA's sample clips are not used: they aren't MIT | See the animation folder |

UMA's release carries a real clothing brand on its sample garments. Every one of those garments' pictures, recipes and
icons has been left out, and the brand's name moulded in the two shoe soles has been smoothed away. Don't copy
`Wearables` over from a fresh UMA download: that would bring them back.

## Movement and fighting (captured motion, turned into our own data files)

- **100STYLE Dataset**, Ian Mason, Sebastian Starke, Taku Komura. Licence CC BY 4.0. https://zenodo.org/records/8127870. Cut, retimed and fitted to our skeleton in `Resources/Anim/gait_mocap.json`.
- **CMU Graphics Lab Motion Capture Database**, in `Resources/Anim/fight_mocap.json` and `climb_mocap.json` (takes 01_12 and 127_26). "The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217." BVH conversion by Bruce Hahne, from github.com/una-dinosauria/cmu-mocap.
- **Universal Animation Library 2 (Standard)** by Quaternius, CC0, in `Resources/Anim/climb_mocap.json`: stepping up, the crouch and the landing. From https://opengameart.org/content/universal-animation-library-2. Cut by `Source~/climb.mjs`.

## Weapons and gym kit

- Some models and textures start from **Poly Haven** (https://polyhaven.com), licence CC0. The rest are made by `People/Source~/weapons`.
