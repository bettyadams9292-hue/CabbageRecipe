using System;
using System.Collections.Generic;
using HardGraft.Anim;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// How thick somebody really is, dressed as they are: measured off their own mesh, so that a big lad in a coat is kept further
    /// off than a slim one in a vest (<see cref="Flesh"/>). Their size as it's drawn, metres.
    /// </summary>
    public static class UmaFlesh
    {
        static readonly string[] Main = { "Hips", "LowerBack", "Spine", "Spine1", "Neck", "Head", "LeftShoulder", "RightShoulder", "LeftArm", "RightArm", "LeftForeArm", "RightForeArm", "LeftHand", "RightHand", "LeftUpLeg", "RightUpLeg", "LeftLeg", "RightLeg", "LeftFoot", "RightFoot" };

        /// <summary>`turn`: how the hips, the ribs and the head are turned, each as if stood straight it'd be nothing.</summary>
        public static Flesh.Build Measure(GameObject go, IDictionary<string, Transform> bones, Quaternion hips, Quaternion ribs, Quaternion head, out string said)
        {
            var b = new Flesh.Build(); said = ""; var of = new Dictionary<Transform, int>(); for (int i = 0; i < Main.Length; i++) if (bones.TryGetValue(Main[i], out var t)) of[t] = i;
            int Whose(Transform t) { while (t != null) { if (of.TryGetValue(t, out int k)) return k; t = t.parent; } return -1; }
            Transform T(string n) => bones.TryGetValue(n, out var t) ? t : null; foreach (var n in Main) if (T(n) == null) { said = "no " + n; return null; }
            var at = new List<Vector3>[Main.Length]; for (int i = 0; i < at.Length; i++) at[i] = new List<Vector3>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh; if (m == null || !m.isReadable) { said += "can't read " + r.name + "; "; continue; }
                var baked = new Mesh(); r.BakeMesh(baked, true); var v = baked.vertices; var to = r.transform.localToWorldMatrix; var w = m.boneWeights; var who = Array.ConvertAll(r.bones, Whose);
                for (int i = 0; i < v.Length && i < w.Length; i += 2) { int k = w[i].boneIndex0 < who.Length ? who[w[i].boneIndex0] : -1; if (k >= 0) at[k].Add(to.MultiplyPoint3x4(v[i])); }
                if (Application.isPlaying) UnityEngine.Object.Destroy(baked); else UnityEngine.Object.DestroyImmediate(baked);
            }
            static double Pick(List<float> l, float share, double none) { if (l.Count < 12) return none; l.Sort(); return l[Mathf.Clamp((int)(l.Count * share), 0, l.Count - 1)]; }
            // Round a limb: how far out its skin (or its sleeve) is a share of the way down it. A bit under the average of the two sides' outsides: flesh gives.
            double Round(string n, string next, float from, float till, double none, float share = 0.8f)
            {
                var l = new List<float>(); foreach (var s in new[] { "Left", "Right" })
                {
                    Vector3 a = T(s + n).position, c = next == "" ? a + (a - T(s + "ForeArm").position).normalized * 0.09f : T(s + next).position, d = c - a; float len = d.magnitude; d /= len;
                    foreach (var p in at[Array.IndexOf(Main, s + n)]) { float x = Vector3.Dot(p - a, d) / len; if (x >= from && x <= till) l.Add(Vector3.Cross(p - a, d).magnitude); }
                }
                return Pick(l, share, none);
            }
            b.upper = Round("Arm", "ForeArm", 0.25f, 0.6f, b.upper); b.elbow = Round("ForeArm", "Hand", 0.08f, 0.35f, b.elbow, 0.9f); b.wrist = Round("ForeArm", "Hand", 0.75f, 0.97f, b.wrist); b.wrist = Math.Min(b.wrist, 0.045);
            b.thigh = Round("UpLeg", "Leg", 0.2f, 0.45f, b.thigh, 0.9f); b.knee = Round("Leg", "Foot", 0.02f, 0.3f, b.knee); b.ankle = Round("Leg", "Foot", 0.75f, 0.95f, b.ankle, 0.7f);
            // A leg narrows a good way slower than from the top of it to the knee: what it is two thirds of the way down says how thick it ends.
            { double two = Round("UpLeg", "Leg", 0.6f, 0.76f, 0); if (two > 0) b.low = Math.Min(b.thigh, Math.Max(b.knee, b.thigh + (two - b.thigh) * 1.45)); double calf = Round("Leg", "Foot", 0.3f, 0.5f, 0); if (calf > 0) b.knee = Math.Min(b.knee * 1.15, Math.Max(b.knee, calf + (calf - b.ankle) * 0.6)); }
            // The trunk, a slab at a time: how wide, how deep, and where its middle is.
            void Slab(int i, string joint, Quaternion turn, string[] from, double up, double half, bool arms)
            {
                var j = joint == null ? (T("LeftUpLeg").position + T("RightUpLeg").position) / 2 : T(joint).position; var back = Quaternion.Inverse(turn); List<float> x = new List<float>(), z = new List<float>(); b.up[i] = up;
                foreach (var n in from) foreach (var p in at[Array.IndexOf(Main, n)]) { var q = back * (p - j); if (Mathf.Abs(q.y - (float)up) > half) continue; x.Add(Mathf.Abs(q.x)); if (Mathf.Abs(q.x) < 0.10f) z.Add(q.z); }
                double wide = Pick(x, 0.97f, b.wide[i] + b.thick[i]), lo = Pick(z, 0.06f, b.fwd[i] - b.thick[i]), hi = Pick(z, 0.94f, b.fwd[i] + b.thick[i]); b.thick[i] = Math.Min(0.2, (hi - lo) / 2); b.fwd[i] = (hi + lo) / 2; b.wide[i] = Math.Max(0.02, wide - b.thick[i]);
            }
            double back1 = Vector3.Distance(T("Spine").position, T("Neck").position); var trunk = new[] { "Hips", "LowerBack", "Spine", "Spine1", "LeftUpLeg", "RightUpLeg" }; var chest = new[] { "LowerBack", "Spine", "Spine1", "LeftShoulder", "RightShoulder" };
            Slab(0, null, hips, trunk, 0.02, 0.05, false); Slab(1, null, hips, trunk, 0.14, 0.05, false); Slab(2, "Spine", ribs, chest, back1 * 0.36, 0.05, false); Slab(3, "Spine", ribs, chest, back1 * 0.74, 0.05, false);
            // The waist, half way between the belly and the ribs: there'd be a gap a hand could lie in there.
            Slab(5, "Spine", ribs, new[] { "Hips", "LowerBack", "Spine", "Spine1" }, (back1 * 0.36 + 0.14 - Vector3.Distance(T("Spine").position, (T("LeftUpLeg").position + T("RightUpLeg").position) / 2)) / 2, 0.05, false);
            // Across the top of the back, up to the neck: only its back counts, the front's the chest's and the chin's.
            {
                var j = T("Spine").position; var back = Quaternion.Inverse(ribs); var z = new List<float>(); b.up[4] = back1 * 0.97; b.wide[4] = 0.05; foreach (var n in new[] { "Spine1", "LeftShoulder", "RightShoulder", "Neck" }) foreach (var p in at[Array.IndexOf(Main, n)]) { var q = back * (p - j); if (Mathf.Abs(q.y - (float)b.up[4]) < 0.05f && Mathf.Abs(q.x) < 0.08f) z.Add(q.z); }
                double lo = Pick(z, 0.1f, b.fwd[4] - b.thick[4]); b.thick[4] = 0.062; b.fwd[4] = lo + b.thick[4];
            }
            // Neck and head: not the hair, which gives.
            {
                Vector3 n = T("Neck").position; var back = Quaternion.Inverse(head); List<float> round = new List<float>(), x = new List<float>(), y = new List<float>(), z = new List<float>();
                foreach (var p in at[4]) { var q = back * (p - n); if (q.y > 0.01f && q.y < 0.09f) round.Add(new Vector2(q.x, q.z - 0.01f).magnitude); } b.neck = Pick(round, 0.5f, b.neck);
                foreach (var p in at[5]) { var q = back * (p - n); y.Add(q.y); if (q.y > 0.10f && q.y < 0.24f) { x.Add(Mathf.Abs(q.x)); z.Add(q.z); } }
                double top = Pick(y, 0.97f, 0.30); b.skull = Math.Min(0.105, Math.Max(0.075, Pick(x, 0.9f, b.skull))); b.headFwd = (Pick(z, 0.1f, -0.06) + Pick(z, 0.9f, 0.12)) / 2; b.headTall = 0.05; b.headUp = Math.Min(0.24, top - b.skull - b.headTall);
                // Nose, brow and chin.
                var nose = new List<float>(); foreach (var p in at[5]) { var q = back * (p - n); if (Mathf.Abs(q.x) < 0.03f && q.y > 0.07f && q.y < 0.22f && q.z > (float)b.headFwd) nose.Add(q.z); } b.faceFwd = Pick(nose, 0.93f, b.faceFwd + b.face) - b.face; b.brow = b.headUp + 0.045; b.chin = b.headUp - 0.045;
            }
            string N(double d) => (d * 100).ToString("0.0"); said += $"arm {N(b.upper)} {N(b.elbow)} {N(b.wrist)} hand {N(b.hand)} leg {N(b.thigh)} {N(b.knee)} {N(b.ankle)} trunk"; for (int i = 0; i < 4; i++) said += $" [{N(b.wide[i])} thick {N(b.thick[i])} up {N(b.up[i])} fwd {N(b.fwd[i])}]"; said += $" neck {N(b.neck)} skull {N(b.skull)} face {N(b.faceFwd)} {N(b.chin)} {N(b.brow)} low {N(b.low)} nape {N(b.fwd[4])} up {N(b.headUp)} fwd {N(b.headFwd)} waist [{N(b.wide[5])} thick {N(b.thick[5])} up {N(b.up[5])} fwd {N(b.fwd[5])}]";
            float D(string p, string q) => Vector3.Distance(T(p).position, T(q).position); said += $" | bones arm {N(D("LeftArm", "LeftForeArm"))} {N(D("LeftForeArm", "LeftHand"))} leg {N(D("LeftUpLeg", "LeftLeg"))} {N(D("LeftLeg", "LeftFoot"))} hips-spine {N(T("Spine").position.y - T("LeftUpLeg").position.y)} spine-neck {N(back1)} neck-head {N(D("Neck", "Head"))} shoulders {N(D("LeftArm", "RightArm"))} hips {N(D("LeftUpLeg", "RightUpLeg"))}";
            return b;
        }
    }
}
