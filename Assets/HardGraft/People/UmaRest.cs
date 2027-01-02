using System.Collections.Generic;
using UMA;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// A face with nothing on its mind. UMA's is built with the brows drawn down and together, so everybody looked angry: this lets
    /// them up again by a millimetre or two, and no two people by the same. The skin hangs on the "Adjust" bones.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UmaRest : MonoBehaviour
    {
        /// <summary>For trying it: how much of it there is.</summary>
        public static float Much = 1;
        readonly Dictionary<Transform, (Vector3 was, Vector3 put)> set = new Dictionary<Transform, (Vector3, Vector3)>();

        public static void On(UMAData d, string who)
        {
            if (d == null || d.skeleton == null) return; if (!d.TryGetComponent<UmaRest>(out var r)) r = d.gameObject.AddComponent<UmaRest>(); r.Settle(d, who);
        }

        void Settle(UMAData d, string who)
        {
            Transform B(string n) { var g = d.skeleton.GetBoneGameObject(UMAUtils.StringToHash(n)); return g != null ? g.transform : null; }
            Transform l = B("LeftEye"), r = B("RightEye"), nose = B("NoseTop"), lip = B("LipsInferior"); if (l == null || r == null || nose == null || lip == null) { UmaCloth.Tell?.Invoke("no resting face: bones missing; "); return; }
            // The build may or may not have put the bones back: what we did last time is never done twice.
            foreach (var kv in set) if (kv.Key != null && (kv.Key.localPosition - kv.Value.put).sqrMagnitude < 1e-12f) kv.Key.localPosition = kv.Value.was; set.Clear();
            Vector3 right = (r.position - l.position).normalized, up = nose.position - lip.position; up = (up - right * Vector3.Dot(up, right)).normalized; float size = (r.position - l.position).magnitude / 0.064f * 0.001f * Much;
            float Own(int k) { uint h = 2166136261; foreach (char c in (who ?? "") + k) h = (h ^ c) * 16777619; return (h % 9973) / 9973f - 0.5f; }
            void Go(string n, float out_, float high) { foreach (var s in new[] { -1, 1 }) { var t = B((s < 0 ? "Left" : "Right") + n + "Adjust"); if (t == null) continue; var was = t.localPosition; t.position += (right * (s * out_) + up * high) * size; set[t] = (was, t.localPosition); } }
            float brow = 1 + Own(1) * 0.5f;
            Go("EyebrowLow", 0.7f * brow, 2.0f * brow); Go("EyebrowMiddle", 0.1f, 1.1f * brow); Go("EyebrowUp", 0, -0.3f + Own(2) * 0.5f);
            UmaCloth.Tell?.Invoke($"resting face {set.Count} bones, a millimetre is {size * 1000:0.00}, up {up}; "); Go("Lips", 0.3f, 0.7f + Own(3) * 0.8f); Go("UpperLid", 0, 0.15f + Own(4) * 0.5f);
        }
    }
}
