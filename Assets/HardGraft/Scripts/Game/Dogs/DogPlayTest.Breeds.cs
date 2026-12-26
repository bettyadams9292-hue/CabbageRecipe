#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "breeds": every breed in turn, in the street: its own body, its coats, the right way up, on its feet, walking, barking, and as a puppy.</summary>
    public sealed partial class DogPlayTest
    {
        /// <summary>A picture of the dog with nobody standing in front of it.</summary>
        void Alone(DogView v, System.Action shoot)
        {
            var hidden = FindObjectsByType<HumanRigView>(FindObjectsInactive.Exclude).SelectMany(h => h.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
            foreach (var r in hidden) r.enabled = false;
            shoot();
            foreach (var r in hidden) if (r != null) r.enabled = true;
        }

        IEnumerator Breeds()
        {
            yield return Have(30); var tall = new System.Collections.Generic.Dictionary<string, float>();
            foreach (var kv in D.Data.breeds)
            {
                var b = kv.Value; Check(b.name + " has a body", DogView.Has(b)); if (!DogView.Has(b)) continue;
                D.Adopt(kv.Key, b.coats[0], "Rex"); D.Life.months = 30; D.Life.food = D.Life.water = D.Life.rest = 0.9f;
                yield return Until(() => D.PetView != null, 2); yield return Secs(1.2f);
                var v = D.PetView; if (v == null) { Check("  turns up", false); continue; }
                var skin = v.GetComponentsInChildren<SkinnedMeshRenderer>().First(x => x.name.EndsWith("_LOD0")); var baked = new Mesh(); skin.BakeMesh(baked, true);
                float low = 9, high = -9; foreach (var p in baked.vertices) { float y = v.transform.InverseTransformPoint(skin.transform.TransformPoint(p)).y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
                Destroy(baked); tall[kv.Key] = v.Height; Check("  stands on the ground", Mathf.Abs(low) < 0.03f && high < 1.05f, "lowest " + (low * 100).ToString("0.0") + " cm, top " + (high * 100).ToString("0") + " cm");
                foreach (var c in b.coats) Check("  " + c + " coat", Resources.Load<Texture2D>("Dogs/" + b.model + "/" + b.model + "_" + c) != null);
                Alone(v, () => { Shoot("breed-" + kv.Key, v, 2.4f, 0.45f, 1.2f, 30); Shoot("breed-" + kv.Key + "-face", v, 0.9f, 0.35f, 1.3f, 20, 0.62f); });
                yield return null; Check("  has fur", skin.sharedMaterials.Length > skin.sharedMesh.subMeshCount + 10, skin.sharedMaterials.Length + " materials, " + skin.sharedMesh.subMeshCount + " pieces");
                float shut = 0; yield return Until(() => (shut = Mathf.Max(shut, v.Lids)) > 0.8f, 8); Check("  blinks", shut > 0.8f, shut.ToString("0.00"));
                Press(Key.W); yield return Secs(1.4f); Alone(v, () => Shoot("breed-" + kv.Key + "-walk", v, 2.4f, 0.5f, 0.6f, 32)); Release(Key.W); yield return Secs(0.5f);
                D.Life.months = 2.5f; yield return Secs(0.8f); v = D.PetView; if (v != null) Alone(v, () => Shoot("breed-" + kv.Key + "-pup", v, 1.4f, 0.3f, 0.9f, 30, 0.35f)); yield return null;
            }
            Check("the sizes are in the right order", tall["staffie"] < tall["pit_bull"] && tall["pit_bull"] < tall["german_shepherd"] && tall["german_shepherd"] < tall["cane_corso"] * 1.05f, string.Join(", ", tall.Select(x => x.Key + " " + (x.Value * 100).ToString("0"))));
        }
    }
}
#endif
