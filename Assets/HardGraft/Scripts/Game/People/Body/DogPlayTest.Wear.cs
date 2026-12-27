#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "wear": every hat, mask, pair of glasses and hand wrap, on men and women, in the real street: stood, walking, running, squared up and being hit. Each has to be there, and stay where it's worn.</summary>
    public sealed partial class DogPlayTest
    {
        /// <summary>How far each piece's middle is from the bone it's worn on, seen from that bone: it mustn't change as they move.</summary>
        static Dictionary<string, Vector3> Fixed(IDictionary<string, Transform> b)
        {
            var o = new Dictionary<string, Vector3>(); foreach (var r in b["Hips"].root.GetComponentsInChildren<Renderer>()) { if (!r.name.StartsWith("kit ") || r is SkinnedMeshRenderer) continue; o[r.name] = r.transform.parent.InverseTransformPoint(r.transform.TransformPoint(r.GetComponent<MeshFilter>().sharedMesh.bounds.center)); } return o;
        }

        IEnumerator Wear()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            var sets = new (string name, string body, string hair, string beard, string top, string colour, string[] wears, int pieces)[]
            {
                ("cap", "male", "crop", "stubble", "hoodie", "#1f2a44", new[] { "cap", "chain" }, 4), ("beanie", "male", "crop", "full_beard", "jacket", "#7a1f26", new[] { "beanie", "glasses" }, 2), ("bucket", "male", "buzz", "none", "tshirt", "#6b6f4a", new[] { "bucket_hat", "sunglasses", "watch" }, 6),
                ("flat", "male", "crop", "stubble", "shirt", "#6b5d4a", new[] { "flat_cap", "earring" }, 3), ("snood", "male", "crop", "full_beard", "hoodie", "#1b1d22", new[] { "snood", "sunglasses" }, 2), ("ring", "male", "crop", "stubble", "tshirt", "#9b1c1c", new[] { "headguard", "wraps" }, 5),
                ("fcap", "female", "long", "none", "tshirt", "#b9bcc2", new[] { "cap", "earring" }, 4), ("fbucket", "female", "ponytail", "none", "hoodie", "#22252b", new[] { "bucket_hat", "wraps" }, 2), ("fsnood", "female", "long", "none", "tshirt", "#7a2f45", new[] { "beanie", "snood" }, 1),
            };
            foreach (var s in sets)
            {
                var look = PeopleBridge.Mine(); look.body = s.body; look.hair = s.hair; look.facialHair = s.beard; look.top = s.top; look.topColour = "#5a5f66"; look.headColour = s.colour; look.accessories = s.wears.ToList(); PeopleBridge.Keep(look);
                yield return Secs(2.2f); yield return Until(() => PeopleBridge.Body?.Invoke(Mine) != null, 15); var b = PeopleBridge.Body?.Invoke(Mine); if (b == null) { Check(s.name + ": a body", false); continue; }
                var was = Fixed(b); Check($"{s.name}: all on", was.Count >= s.pieces, $"{was.Count} of {s.pieces}: {string.Join(", ", was.Keys.Select(x => x.Substring(4)))}");
                if (s.wears.Contains("wraps") || s.wears.Contains("snood")) Check(s.name + ": the cloth's on", b["Hips"].root.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.name == (s.wears.Contains("wraps") ? "kit wraps" : "kit snood")));
                You(s.name + "-face", 0.5f, 0.03f, 1.0f, 1.55f, 28, 700, 850); You(s.name + "-back", -0.55f, 0.12f, -1.0f, 1.55f, 28, 700, 850); You(s.name + "-full", 1.2f, 0.05f, 3.3f, 0.95f, 34, 700, 850);
                Press(Key.W); if (s.name == "ring" || s.name.StartsWith("f")) Press(Key.LeftShift); yield return Secs(1.1f); You(s.name + "-move", 1.3f, 0.05f, 0.9f, 1.35f, 38, 700, 850); Release(Key.LeftShift); Release(Key.W); yield return Secs(0.6f);
                var now = Fixed(b); float slip = was.Where(x => now.ContainsKey(x.Key)).Select(x => Vector3.Distance(x.Value, now[x.Key])).DefaultIfEmpty(0).Max(); Check(s.name + ": nothing slips when moving", now.Count == was.Count && slip < 0.002f, $"{slip * 1000:0.0} mm");
                if (s.name != "ring" && s.name != "fbucket") continue;
                var foe = Lad(2.2f); yield return Secs(1.2f); You(s.name + "-guard", 1.0f, 0.02f, 1.0f, 1.4f, 34, 700, 850); You(s.name + "-guard-side", -1.3f, 0.02f, 0.3f, 1.4f, 34, 700, 850);
                for (int i = 0; i < 2; i++) { P.vitals.health = P.vitals.MaxHealth; Press(i == 0 ? Key.J : Key.K); yield return null; yield return null; Release(Key.J); Release(Key.K); yield return Secs(0.17f); You(s.name + "-hit" + i, 1.3f, 0.02f, 0.9f, 1.35f, 38, 700, 850); yield return Secs(0.5f); } ctx.areas.TakeOut(foe); yield return Secs(1);
            }
        }
    }
}
#endif
