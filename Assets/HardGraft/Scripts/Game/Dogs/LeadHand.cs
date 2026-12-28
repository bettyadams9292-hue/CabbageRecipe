using System.Collections.Generic;
using HardGraft.Game.Look;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// A hand holding a dog lead the way people are taught to: the loop over the wrist, the strap across the palm and out
    /// through closed fingers beside the forefinger, the thumb folded down over them. Works out where the strap runs from
    /// the hand's own bones and skin, once; after that it's fixed to the hand. The wrist turns to the pull.
    /// </summary>
    public sealed class LeadHand
    {
        public readonly Transform lower, wrist;
        readonly Transform twist;
        readonly Transform[,] f = new Transform[5, 3];
        readonly List<(Transform t, Quaternion rest, Quaternion grip)> pose = new List<(Transform, Quaternion, Quaternion)>();
        readonly Quaternion wristRest, twistRest;
        /// <summary>The strap from where the loop's sewn, round the wrist and through the fist to where it leaves it; and the way its face looks. In the wrist's own space.</summary>
        public Vector3[] path, face;
        /// <summary>Along the row of knuckles to the thumb side, out to the fingers, and out of the palm: in the wrist's own space.</summary>
        public Vector3 along, away, palm;
        /// <summary>Which of those points are the sewn end of the loop, where the strap is double.</summary>
        public int sewnFrom, sewnTo;
        /// <summary>The little-finger side of the fist, where what you've gathered up hangs out. In the wrist's own space.</summary>
        public Vector3 tail;
        public bool Ready => path != null;
        const float APART = 0.0045f;

        public LeadHand(Transform body, Transform lower, Transform wrist, string side)
        {
            this.lower = lower; this.wrist = wrist; wristRest = wrist.localRotation;
            twist = wrist.parent != lower ? wrist.parent : null; if (twist != null) twistRest = twist.localRotation;
            foreach (var t in wrist.GetComponentsInChildren<Transform>(true))
                for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) if (t.name == "finger" + (i + 1) + "-" + (j + 1) + side) f[i, j] = t;
            foreach (var t in f) if (t == null) return;
            var was = new Dictionary<Transform, Quaternion>(); foreach (var t in f) was[t] = t.localRotation;
            Axes(); Thumb(was);
            foreach (var t in f) { pose.Add((t, was[t], t.localRotation)); }
            Lay(body);
            foreach (var t in f) t.localRotation = was[t];
        }

        /// <summary>The same, on the hand people see: the body worn over the rig has its own, a different shape.</summary>
        public LeadHand(HandGrip hand, Transform body)
        {
            lower = hand.forearm; wrist = hand.wrist; wristRest = wrist.localRotation; var was = new Quaternion[15]; var on = hand.On(GripShape.Strap);
            for (int n = 0; n < 15; n++) { f[n / 3, n % 3] = hand.f[n]; was[n] = hand.f[n].localRotation; hand.f[n].localRotation = on.q[n]; }
            along = hand.along; away = hand.away; palm = hand.palm; through = (on.at, on.turn * Vector3.up); Lay(body);
            for (int n = 0; n < 15; n++) hand.f[n].localRotation = was[n];
        }
        /// <summary>The line through the closed fist that the strap follows, if the hand knows it.</summary>
        readonly (Vector3 at, Vector3 way)? through;

        Vector3 L(Transform t) => wrist.InverseTransformPoint(t.position);
        void Axes()
        {
            along = (L(f[1, 0]) - L(f[4, 0])).normalized;
            away = Vector3.ProjectOnPlane((L(f[2, 0]) + L(f[3, 0])) / 2, along).normalized;
            palm = Vector3.Cross(along, away); if (Vector3.Dot(palm, L(f[2, 1]) - L(f[2, 0])) < 0) palm = -palm;
        }

        /// <summary>The thumb folds down over the first two fingers, out of the strap's way.</summary>
        void Thumb(Dictionary<Transform, Quaternion> was)
        {
            // Over the middle bones of the first two fingers, on their outside.
            Vector3 a = (L(f[1, 1]) + L(f[1, 2])) / 2, b = (L(f[2, 1]) + L(f[2, 2])) / 2;
            var to = Vector3.Lerp(a, b, 0.55f) + palm * 0.019f - away * 0.004f;
            var end = (f[0, 2].position - f[0, 1].position).normalized * 0.024f * wrist.lossyScale.x; var tip = f[0, 2].InverseTransformPoint(f[0, 2].position + end);
            for (int k = 0; k < 14; k++)
                for (int j = 2; j >= 0; j--)
                {
                    var t = f[0, j]; Vector3 now = f[0, 2].TransformPoint(tip) - t.position, want = wrist.TransformPoint(to) - t.position;
                    var q = Quaternion.FromToRotation(now, want); q.ToAngleAxis(out float deg, out var axis); if (deg > 180) deg -= 360;
                    t.rotation = Quaternion.AngleAxis(Mathf.Clamp(deg, -5, 5) * (j == 0 ? 0.7f : 1), axis) * t.rotation;
                    // No further than a thumb goes, or it comes out through a glove.
                    t.localRotation = Quaternion.RotateTowards(was[t], t.localRotation, j == 0 ? 26 : j == 1 ? 30 : 42);
                }
        }

        void Lay(Transform body)
        {
            float k = wrist.lossyScale.x; if (k <= 0) k = 1;
            // The hollow of each closed finger, little finger to first.
            var hollow = new Vector3[4]; for (int i = 0; i < 4; i++) hollow[3 - i] = (L(f[i + 1, 0]) + L(f[i + 1, 1]) + L(f[i + 1, 2]) + L(f[i + 1, 0]) * 0.62f) / 4;
            if (through.HasValue) for (int i = 0; i < 4; i++) hollow[i] = through.Value.at + through.Value.way * Vector3.Dot(hollow[i] - through.Value.at, through.Value.way);
            tail = hollow[0] - along * 0.010f;
            // Round the heel of the hand, as thick as it is there, sleeve or glove and all.
            const int N = 28; var c = away * 0.020f + (L(f[2, 0]) - away * Vector3.Dot(L(f[2, 0]), away)) * 0.2f; var far = new float[N];
            foreach (var s in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!s.enabled) continue;
                var m = new Mesh(); s.BakeMesh(m, true); var to = wrist.worldToLocalMatrix * s.transform.localToWorldMatrix; var v = m.vertices; var bw = s.sharedMesh.isReadable ? s.sharedMesh.boneWeights : null; var bones = s.bones; bool[] mine = null;
                // Only what goes with this arm: a hand hanging down is up against a coat or a hip.
                if (bw != null && bw.Length == v.Length && bones.Length > 0) { mine = new bool[bones.Length]; for (int b = 0; b < bones.Length; b++) mine[b] = bones[b] != null && bones[b].IsChildOf(lower); }
                for (int n0 = 0; n0 < v.Length; n0++)
                {
                    if (mine != null && !mine[bw[n0].boneIndex0]) continue; var p0 = v[n0];
                    var p = to.MultiplyPoint3x4(p0) - c; float y = Vector3.Dot(p, away); if (y < -0.014f || y > 0.012f) continue;
                    float x = Vector3.Dot(p, palm), z = Vector3.Dot(p, along), r = Mathf.Sqrt(x * x + z * z); if (r > 0.075f) continue;
                    int a = Mathf.RoundToInt(Mathf.Atan2(z, x) / (2 * Mathf.PI) * N + N) % N; far[a] = Mathf.Max(far[a], r);
                }
                if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m);
            }
            for (int i = 0; i < N; i++) if (far[i] <= 0) { float a = far[(i + N - 1) % N], b = far[(i + 1) % N]; far[i] = Mathf.Max(a, b, 0.024f); }
            for (int n = 0; n < 3; n++) { var g = (float[])far.Clone(); for (int i = 0; i < N; i++) far[i] = Mathf.Max(g[i], (g[(i + N - 1) % N] + 2 * g[i] + g[(i + 1) % N]) / 4); }
            var pts = new List<Vector3>(); var ups = new List<Vector3>();
            // From the palm side, by the little finger, all the way round and just outside where it began.
            int from = Mathf.RoundToInt(N * (-0.10f)) + N;
            for (int i = 0; i <= N; i++)
            {
                int a = (from - i + 2 * N) % N; float w = a * 2 * Mathf.PI / N; var o = palm * Mathf.Cos(w) + along * Mathf.Sin(w);
                float loose = 0.0035f + 0.004f * i / N; pts.Add(c + o * (far[a] + loose) + away * (0.010f * (i / (float)N))); ups.Add(o);
            }
            var last = pts[pts.Count - 1]; int sewn = pts.Count - 1;
            var into = hollow[0] - along * 0.019f + palm * 0.004f;
            pts.Add(Vector3.Lerp(last, into, 0.5f) + palm * 0.003f - along * 0.003f); ups.Add(palm); int ends = pts.Count - 1;
            pts.Add(into); ups.Add(palm);
            foreach (var h in hollow) { pts.Add(h); ups.Add(palm); }
            pts.Add(hollow[3] + along * 0.018f); ups.Add(palm);
            // Rounded off.
            var p3 = new List<Vector3>(); var u3 = new List<Vector3>(); const int S = 3;
            for (int i = 0; i < pts.Count - 1; i++)
                for (int j = 0; j < S; j++)
                {
                    float t = j / (float)S; Vector3 a = pts[Mathf.Max(0, i - 1)], b = pts[i], d = pts[i + 1], e = pts[Mathf.Min(pts.Count - 1, i + 2)];
                    p3.Add(0.5f * (2 * b + (d - a) * t + (2 * a - 5 * b + 4 * d - e) * t * t + (3 * b - a - 3 * d + e) * t * t * t)); u3.Add(Vector3.Slerp(ups[i], ups[i + 1], t));
                }
            p3.Add(pts[pts.Count - 1]); u3.Add(palm);
            path = p3.ToArray(); face = u3.ToArray(); sewnFrom = sewn * S - 2; sewnTo = ends * S + 1;
        }

        /// <summary>Where the strap comes out of the fist.</summary>
        public Vector3 Out => Ready ? wrist.TransformPoint(path[path.Length - 1]) : wrist.position;
        public Vector3 Along => wrist.TransformDirection(along);

        Vector3 way;
        /// <summary>Back to how the animation has it: nothing else puts these bones back.</summary>
        public void Rest() { wrist.localRotation = wristRest; if (twist != null) twist.localRotation = twistRest; foreach (var p in pose) p.t.localRotation = p.rest; }
        /// <summary>Close the hand on it by `w`, and turn it so the strap leaves toward `to`: the forearm rolls, then the wrist gives a little.</summary>
        public void Hold(float w, Vector3 to, float pull, float dt)
        {
            foreach (var p in pose) p.t.localRotation = Quaternion.Slerp(p.rest, p.grip, w);
            if (!Ready || to == Vector3.zero) return;
            way = way == Vector3.zero ? to.normalized : Vector3.Slerp(way, to.normalized, 1 - Mathf.Exp(-9 * dt));
            var arm = (wrist.position - lower.position).normalized;
            Vector3 a = Vector3.ProjectOnPlane(Along, arm), b = Vector3.ProjectOnPlane(way, arm); float sure = Mathf.Clamp01(b.magnitude * 2.5f);
            float roll = Mathf.Clamp(Vector3.SignedAngle(a, b, arm), -48, 48) * w * sure;
            if (twist != null) { twist.rotation = Quaternion.AngleAxis(roll * 0.5f, arm) * twist.rotation; roll *= 0.5f; }
            wrist.rotation = Quaternion.AngleAxis(roll, arm) * wrist.rotation;
            var give = Quaternion.FromToRotation(Along, way); give.ToAngleAxis(out float deg, out var axis); if (deg > 180) { deg = 360 - deg; axis = -axis; }
            wrist.rotation = Quaternion.AngleAxis(Mathf.Min(deg, Mathf.Lerp(10, 26, pull)) * w, axis) * wrist.rotation;
        }
    }
}
