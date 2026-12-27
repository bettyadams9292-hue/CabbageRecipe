using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>What swings on a dog's collar and harness: each D ring turns on its bar, toward the lead or down of its own weight; the tag hangs and jingles.</summary>
    public sealed partial class DogView
    {
        sealed class Swinger
        {
            public Transform bone; public (Transform t, Vector3 at, Vector3 outward, Vector3 bar, float w)[] on;
            /// <summary>In its own space: which way it reaches from its hinge, and along its bar.</summary>
            public Vector3 reach, bar; public float length; public bool free; public Vector3 end, last; public bool started; public float most;
        }
        readonly List<Swinger> swingers = new List<Swinger>();
        Swinger collarRing, harnessRing;
        /// <summary>The way the strap leaves the ring the lead's clipped to. Zero: nothing's clipped on.</summary>
        public Vector3 strapWay;
        /// <summary>Along the straight bar of the ring the lead's on: what the hook goes round lies this way.</summary>
        public Vector3 RingBar { get { var s = Harness ? harnessRing : collarRing; return s != null ? s.bone.TransformDirection(s.bar) : transform.forward; } }

        /// <summary>Stands it as its skin was fitted: the file has its bones a little way off that (16 mm down at the neck), and a ring measured
        /// there isn't where it's drawn. Gives back how they were.</summary>
        List<(Transform t, Vector3 at, Quaternion turn)> Fitted()
        {
            var to = new Dictionary<Transform, Matrix4x4>();
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones = s.bones; var bind = s.sharedMesh.bindposes; var at = s.transform.localToWorldMatrix;
                for (int i = 0; i < bones.Length && i < bind.Length; i++) if (bones[i] != null) to[bones[i]] = at * bind[i].inverse;
            }
            var were = new List<(Transform, Vector3, Quaternion)>();
            // From the root out, so none's moved again by the one it hangs from.
            foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (to.TryGetValue(t, out var m)) { were.Add((t, t.localPosition, t.localRotation)); t.SetPositionAndRotation(m.GetColumn(3), m.rotation); }
            return were;
        }

        void FindSwingers(System.Func<string, Transform> B, JObject info)
        {
            if (!(info["swing"] is JObject all)) return;
            foreach (var kv in all)
            {
                var b = B(kv.Key); if (b == model) continue;
                var s = new Swinger { bone = b, free = kv.Key == "tag" };
                string key = kv.Key == "ring" ? "collarRing" : kv.Key == "hring" ? "harnessRing" : null;
                Vector3 tip = key != null ? transform.TransformPoint(new Vector3(0, (float)info[key][1], (float)info[key][0])) : b.position + (Vector3.down + transform.forward * 0.12f).normalized * 0.035f * transform.lossyScale.x;
                var d = tip - b.position; s.length = d.magnitude; var outward = d.normalized; var bar = kv.Key == "ring" ? Vector3.Cross(outward, transform.right).normalized : transform.right;
                s.reach = b.InverseTransformDirection(outward); s.bar = b.InverseTransformDirection(bar); s.most = kv.Key == "ring" ? 82 : kv.Key == "hring" ? 88 : 80;
                var on = new List<(Transform, Vector3, Vector3, Vector3, float)>();
                foreach (var w in (JObject)kv.Value) { var t = B(w.Key); on.Add((t, t.InverseTransformPoint(b.position), t.InverseTransformDirection(outward), t.InverseTransformDirection(bar), (float)w.Value)); }
                s.on = on.ToArray(); swingers.Add(s); if (kv.Key == "ring") collarRing = s; else if (kv.Key == "hring") harnessRing = s;
            }
        }

        /// <summary>After everything else about it is posed.</summary>
        void SwingGear(float dt)
        {
            foreach (var s in swingers)
            {
                Vector3 at = Vector3.zero, outward = Vector3.zero, bar = Vector3.zero;
                foreach (var o in s.on) { at += o.t.TransformPoint(o.at) * o.w; outward += o.t.TransformDirection(o.outward) * o.w; bar += o.t.TransformDirection(o.bar) * o.w; }
                outward.Normalize(); bar = Vector3.ProjectOnPlane(bar, outward).normalized;
                float scale = transform.lossyScale.x * growth.size, len = s.length * scale;
                bool led = strapWay != Vector3.zero && s == (Harness ? harnessRing : collarRing);
                if (!s.started || (s.end - at).magnitude > len * 6) { s.end = s.last = at + (outward + Vector3.down * 0.4f).normalized * len; s.started = true; }
                // A weight on a stiff arm: it carries on, falls, rubs, and is held at its length.
                float step = Mathf.Clamp(dt, 0.0001f, 0.033f); int n = Mathf.Max(1, Mathf.CeilToInt(step / 0.008f)); float h = step / n;
                for (int i = 0; i < n; i++)
                {
                    var v = (s.end - s.last) * Mathf.Exp(-(s.free ? 5f : 11f) * h); s.last = s.end;
                    s.end += v + (led ? strapWay * 60 : Vector3.down * 9.81f) * h * h;
                    var d = s.end - at; if (!s.free) d = Vector3.ProjectOnPlane(d, bar);
                    if (d.sqrMagnitude < 1e-10f) d = outward * len;
                    s.end = at + Lift(d.normalized, outward, s.most) * len;
                }
                var way = (s.end - at).normalized; s.bone.position = at;
                // Its bar stays where the leather holds it; the rest turns round that.
                s.bone.rotation = Quaternion.LookRotation(s.free ? Vector3.ProjectOnPlane(bar, way).normalized : bar, way) * Quaternion.Inverse(Quaternion.LookRotation(s.bar, s.reach));
            }
        }

        /// <summary>No flatter to the neck than it can lie.</summary>
        static Vector3 Lift(Vector3 d, Vector3 outward, float most) { float a = Vector3.Angle(outward, d); return a <= most ? d : a > 179 ? Vector3.Slerp(outward, Vector3.Cross(outward, Vector3.right).normalized, most / 90f) : Vector3.Slerp(outward, d, most / a); }

        /// <summary>Stitched, waxed leather in a colour.</summary>
        public static Material Leather(Color c) => Lit("leather:" + ColorUtility.ToHtmlStringRGB(c), m => { Woven(m, "leather", new Color(c.r * 1.25f + 0.012f, c.g * 1.25f + 0.010f, c.b * 1.25f + 0.009f), 0.46f); m.SetFloat("_BumpScale", 1.1f); });
    }
}
