using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HardGraft.People
{
    /// <summary>
    /// What's worn that isn't clothes: hats, glasses, a snood, a headguard, a chain, a watch, a ring, an earring, a belt.
    /// UMA has none, so each is made here, cut to the body it's for: its own skull, neck, wrist and waist are measured
    /// with whatever it's got on, and the piece is hung on the bone it moves with. Hand wraps are a strip of cloth really wound on, each turn over the last (UmaWraps.cs).
    /// A mouthguard can't be seen with your mouth shut, so there's nothing made for it.
    /// </summary>
    public static partial class UmaKit
    {
        const string NAME = "kit ";
        static readonly string[] Hats = new[] { "cap", "beanie", "bucket_hat", "flat_cap", "headguard" }.Concat(Uniforms.Hats).ToArray();
        static readonly string[] Made = Hats.Concat(new[] { "sunglasses", "glasses", "snood", "chain", "watch", "ring", "earring", "belt", "wraps" }).Concat(Uniforms.Kit).ToArray();
        /// <summary>For the people tools: what was measured.</summary>
        public static Action<string> Tell;
        static readonly string[] Trousers = { "chinos", "jeans", "joggers", "leggings", "shorts", "cargos", "bottoms", "trackies" };
        public static string Hat(Appearance a) => a.accessories == null ? null : Hats.FirstOrDefault(a.accessories.Contains);

        // ------------------------------------------------------------------ the body, measured
        sealed class Shape
        {
            public Transform me; public IDictionary<string, Transform> b; public SkinnedMeshRenderer armOf; public readonly List<(Vector3 p, BoneWeight w)> armSkin = new List<(Vector3, BoneWeight)>();
            public readonly List<Vector3> thumbs = new List<Vector3>(); public readonly List<(SkinnedMeshRenderer r, int[] at, Vector3[] is_, int[] tris)> locks = new List<(SkinnedMeshRenderer, int[], Vector3[], int[])>();
            public readonly List<Vector3> head = new List<Vector3>(), neck = new List<Vector3>(), arms = new List<Vector3>(), hair = new List<Vector3>(), tops = new List<Vector3>(), legs = new List<Vector3>();
            public readonly List<(Vector3 a, Vector3 b, Vector3 c)> chest = new List<(Vector3, Vector3, Vector3)>();
            public Vector3 At(string n) => b.TryGetValue(n, out var t) && t != null ? me.InverseTransformPoint(t.position) : Vector3.zero;
            // The skull as seen from its middle: how far to the skin (and the hair over it) each way.
            public Vector3 mid; public float top; const int A = 60, P = 40; readonly float[,] skin = new float[A, P], over = new float[A, P];

            /// <summary>`hands`, `trunk`: measure those too (they take the longest: only for what goes on them).</summary>
            public static Shape Of(IDictionary<string, Transform> b, Transform me, bool hands = true, bool trunk = true)
            {
                var s = new Shape { me = me, b = b }; float neck = s.At("Neck").y; var bake = new Mesh(); Vector3 lh = s.At("LeftHand"), rh = s.At("RightHand"); bool Near(Vector3 p) => (p - lh).sqrMagnitude < 0.03f || (p - rh).sqrMagnitude < 0.03f;
                foreach (var r in me.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (r.sharedMesh == null || r.name.StartsWith(NAME)) continue; r.BakeMesh(bake, true); var to = me.worldToLocalMatrix * r.transform.localToWorldMatrix; var v = bake.vertices; for (int i = 0; i < v.Length; i++) v[i] = to.MultiplyPoint3x4(v[i]);
                    var m = r.sharedMaterials; BoneWeight[] bw = null; bool[] thumb = null;
                    for (int k = 0; k < bake.subMeshCount && k < m.Length; k++)
                    {
                        if (m[k] == null) continue; string n = m[k].name; var t = bake.GetTriangles(k);
                        var into = n.Contains("UDIM1001") ? s.head : n.Contains("UDIM1003") ? s.neck : n.Contains("UDIM1005") ? s.arms : n.Contains("Hair") ? s.hair : null;
                        if (into == s.arms && !hands) into = null;
                        if (into != null)
                        {
                            var uses = t.Distinct().ToArray(); if (into == s.hair) s.locks.Add((r, uses, uses.Select(i => v[i]).ToArray(), t));
                            if (into == s.arms) { bw = bw ?? r.sharedMesh.boneWeights; thumb = thumb ?? r.bones.Select(x => x != null && x.name.Contains("HandFinger05")).ToArray(); foreach (int i in uses) { (bw.Length > i && thumb[bw[i].boneIndex0] ? s.thumbs : s.arms).Add(v[i]); if (bw.Length > i && Near(v[i])) s.armSkin.Add((v[i], bw[i])); } s.armOf = r;
                                for (int i = 0; i < t.Length; i += 3)
                                {
                                    Vector3 p = v[t[i]], q = v[t[i + 1]], w = v[t[i + 2]]; if (!Near(p)) continue; var to2 = bw.Length > t[i] && thumb[bw[t[i]].boneIndex0] ? s.thumbs : s.arms; int cut = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((p - q).magnitude, (q - w).magnitude, (w - p).magnitude) / 0.005f), 1, 5);
                                    for (int x = 0; x <= cut; x++) for (int z = 0; z <= cut - x; z++) to2.Add(p + (q - p) * (x / (float)cut) + (w - p) * (z / (float)cut));
                                }
                            }
                            else foreach (int i in uses) into.Add(v[i]);
                        }
                        if (!trunk || n.Contains("Hair") || n.Contains("Eye") || n.Contains("Mouth")) continue;
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            Vector3 p = v[t[i]], q = v[t[i + 1]], w = v[t[i + 2]];
                            if (p.y > neck - 0.3f && p.y < neck + 0.06f && p.z > -0.25f && Mathf.Abs(p.x) < 0.2f) s.chest.Add((p, q, w));
                            if ((n.Contains("UDIM1004") || Trousers.Any(n.Contains)) && p.y < neck - 0.3f && Mathf.Abs(p.x) < 0.3f) { s.legs.Add(p); }
                            else if (n.Contains("hg_") && p.y < neck - 0.3f && Mathf.Abs(p.x) < 0.2f) s.tops.Add(p);
                        }
                    }
                }
                Object.DestroyImmediate(bake); if (s.head.Count == 0) return null;
                // The scalp and the back of the skull are the neck's piece, not the head's.
                var skull = s.head.Concat(s.neck).ToList(); s.top = skull.Max(p => p.y); float y = s.top - 0.1f; var band = skull.Where(p => Mathf.Abs(p.y - y) < 0.02f && Mathf.Abs(p.x) < 0.03f).ToList(); if (band.Count < 2) return null;
                s.mid = new Vector3(0, y, (band.Min(p => p.z) + band.Max(p => p.z)) / 2);
                s.Fill(s.skin, skull, null); s.Fill(s.over, s.hair.Concat(skull), s.skin); return s;
            }
            public string Say()
            {
                var o = new System.Text.StringBuilder($"top {top:0.000} mid {mid.y:0.000} {mid.z:0.000} head {head.Count} hair {hair.Count} neck {neck.Count} eye {At("LeftEye"):F3} neckbone {At("Neck"):F3} head y {head.Min(p => p.y):0.000}..{head.Max(p => p.y):0.000} z {head.Min(p => p.z):0.000}..{head.Max(p => p.z):0.000} hair y {(hair.Count > 0 ? hair.Max(p => p.y) : 0):0.000}");
                foreach (float th in new[] { 0f, 10, 45, 90, 180 }) { o.Append("\n" + th + ":"); for (int p = -50; p <= 90; p += 10) o.Append($" {R(th, p, false) * 1000:0}/{R(th, p) * 1000:0}"); } return o.ToString();
            }
            void Fill(float[,] to, IEnumerable<Vector3> from, float[,] least)
            {
                foreach (var p in from)
                {
                    var d = p - mid; float r = d.magnitude; if (r < 0.03f) continue; float th = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ph = Mathf.Asin(d.y / r) * Mathf.Rad2Deg; if (ph < -58) continue;
                    int i = Mathf.FloorToInt((th + 360) / 360 * A) % A, j = Mathf.Clamp(Mathf.FloorToInt((ph + 60) / 150 * P), 0, P - 1); to[i, j] = Mathf.Max(to[i, j], r);
                }
                for (int pass = 0; pass < 12; pass++) for (int i = 0; i < A; i++) for (int j = 0; j < P; j++)
                    if (to[i, j] == 0) { float s = 0; int n = 0; for (int x = -1; x < 2; x++) for (int q = -1; q < 2; q++) { int jj = j + q; if (jj < 0 || jj >= P) continue; float v = to[(i + x + A) % A, jj]; if (v > 0) { s += v; n++; } } if (n > 1) to[i, j] = s / n; }
                if (least != null) for (int i = 0; i < A; i++) for (int j = 0; j < P; j++) to[i, j] = Mathf.Clamp(to[i, j], least[i, j], least[i, j] + 0.007f);
                var tmp = new float[A, P];
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < A; i++) for (int j = 0; j < P; j++) { float s = 0, n = 0; for (int x = -1; x < 2; x++) for (int q = -1; q < 2; q++) { int jj = Mathf.Clamp(j + q, 0, P - 1); float w = x == 0 && q == 0 ? 2 : 1; s += to[(i + x + A) % A, jj] * w; n += w; } tmp[i, j] = Mathf.Max(s / n, to[i, j] - 0.0015f); }
                    Array.Copy(tmp, to, tmp.Length);
                }
                // All ways round meet at the crown.
                for (int j = P - 4; j < P; j++) { float s = 0; for (int i = 0; i < A; i++) s += to[i, j] / A; for (int i = 0; i < A; i++) to[i, j] = Mathf.Lerp(to[i, j], s, (j - P + 5) / 4f); }
            }
            /// <summary>How far out the head goes that way: degrees round from the front, degrees up.</summary>
            public float R(float th, float ph, bool withHair = true)
            {
                var g = withHair ? over : skin; float x = ((th % 360) + 360) % 360 / 360 * A - 0.5f, y = Mathf.Clamp((ph + 60) / 150 * P - 0.5f, 0, P - 1.001f); int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; i = (i + A) % A;
                return Mathf.Lerp(Mathf.Lerp(g[i, j], g[(i + 1) % A, j], u), Mathf.Lerp(g[i, j + 1], g[(i + 1) % A, j + 1], u), v);
            }
            public static Vector3 Way(float th, float ph) { th *= Mathf.Deg2Rad; ph *= Mathf.Deg2Rad; return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Sin(ph), Mathf.Cos(th) * Mathf.Cos(ph)); }
            /// <summary>On the head, so far off it.</summary>
            public Vector3 On(float th, float ph, float off, bool withHair = true) => mid + Way(th, ph) * (R(th, ph, withHair) + off);
        }

        /// <summary>A band of points round an axis: how far out they go each way, spanning the hollows as cloth or a strap does.</summary>
        static float[] Round(IEnumerable<Vector3> pts, Vector3 at, Vector3 up, Vector3 fwd, float half, float most, float or, int n = 48)
        {
            var o = new float[n]; var right = Vector3.Cross(up, fwd).normalized; fwd = Vector3.Cross(right, up).normalized;
            foreach (var p in pts) { var d = p - at; if (Mathf.Abs(Vector3.Dot(d, up)) > half) continue; float x = Vector3.Dot(d, right), z = Vector3.Dot(d, fwd), r = Mathf.Sqrt(x * x + z * z); if (r > most) continue; int i = Mathf.FloorToInt((Mathf.Atan2(x, z) / Mathf.PI / 2 + 1) * n) % n; o[i] = Mathf.Max(o[i], r); }
            // Pulled tight: each point is at least where the straight line between its neighbours goes.
            for (int pass = 0; pass < 3; pass++) for (int i = 0; i < n; i++) for (int k = 1; k <= n / 6; k++)
            {
                float a = o[(i - k + n) % n], b = o[(i + k) % n]; if (a <= 0 || b <= 0) continue; float ang = k * Mathf.PI * 2 / n, line = 2 * a * b * Mathf.Cos(ang) / (a + b); if (line > o[i]) o[i] = line;
            }
            for (int i = 0; i < n; i++) if (o[i] <= 0) o[i] = or;
            var s = new float[n]; for (int pass = 0; pass < 2; pass++) { for (int i = 0; i < n; i++) s[i] = (o[(i - 1 + n) % n] + 2 * o[i] + o[(i + 1) % n]) / 4; for (int i = 0; i < n; i++) o[i] = Mathf.Max(s[i], o[i] - 0.0008f); }
            return o;
        }
        static float Of(float[] r, float th) { float x = ((th / 360 % 1) + 1) % 1 * r.Length - 0.5f; int i = Mathf.FloorToInt(x); float u = x - i; i = (i + r.Length) % r.Length; return Mathf.Lerp(r[i], r[(i + 1) % r.Length], u); }

        // ------------------------------------------------------------------ making things
        sealed class Piece
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
            /// <summary>A sheet of points, u by w, facing the way `face` says (from a point on it). `loop`: its ends meet.</summary>
            public Piece Sheet(int nu, int nw, bool loop, Func<float, float, Vector3> at, Func<Vector3, Vector3> face, float tileU = 20, float tileW = 6)
            {
                var p = new Vector3[nu + 1, nw + 1]; for (int i = 0; i <= nu; i++) for (int j = 0; j <= nw; j++) p[i, j] = i == nu && loop ? p[0, j] : at(i / (float)nu, j / (float)nw);
                // Where a crown closes, it closes on one point.
                bool shut = false; if (loop && nw > 3) { var mid = Vector3.zero; for (int i = 0; i < nu; i++) mid += p[i, nw] / nu; float far = 0; for (int i = 0; i < nu; i++) far = Mathf.Max(far, (p[i, nw] - mid).magnitude); float wide = 0; for (int i = 0; i < nu; i++) wide = Mathf.Max(wide, (p[i, nw / 2] - p[0, nw / 2]).magnitude); if (far < 0.010f && wide > 0.06f) { shut = true; for (int i = 0; i <= nu; i++) { p[i, nw] = mid; p[i, nw - 1] = Vector3.Lerp(p[i, nw - 1], new Vector3(p[i, nw - 1].x, mid.y, p[i, nw - 1].z), 0.6f); } } }
                var q = new Vector3[nu + 1, nw + 1]; float sum = 0;
                for (int i = 0; i < nu; i++) for (int j = 0; j < nw; j++)
                {
                    var c = Vector3.Cross(p[i, j + 1] - p[i, j], p[i + 1, j] - p[i, j]) + Vector3.Cross(p[i + 1, j] - p[i + 1, j + 1], p[i, j + 1] - p[i + 1, j + 1]);
                    q[i, j] += c; q[i + 1, j] += c; q[i, j + 1] += c; q[i + 1, j + 1] += c; sum += Vector3.Dot(c, face((p[i, j] + p[i + 1, j + 1]) / 2));
                }
                if (shut) { var all = Vector3.zero; for (int i = 0; i <= nu; i++) all += q[i, nw]; for (int i = 0; i <= nu; i++) q[i, nw] = all; }
                float flip = sum < 0 ? -1 : 1; if (loop) for (int j = 0; j <= nw; j++) q[0, j] = q[nu, j] = q[0, j] + q[nu, j]; int b = v.Count;
                for (int i = 0; i <= nu; i++) for (int j = 0; j <= nw; j++) { v.Add(p[i, j]); n.Add((q[i, j] * 1e7f).normalized * flip) /* tiny ones too: Unity calls anything under a hundredth of a millimetre nothing */; uv.Add(new Vector2(i / (float)nu * tileU, j / (float)nw * tileW)); }
                for (int i = 0; i < nu; i++) for (int j = 0; j < nw; j++)
                {
                    int a = b + i * (nw + 1) + j, c = a + nw + 1; if (flip > 0) t.AddRange(new[] { a, a + 1, c, c, a + 1, c + 1 }); else t.AddRange(new[] { a, c, a + 1, c, c + 1, a + 1 });
                }
                return this;
            }
            /// <summary>A round wire along a path.</summary>
            public Piece Wire(IList<Vector3> path, float r, bool loop, int sides = 8)
            {
                int m = path.Count; var frame = new (Vector3 x, Vector3 y)[m]; var last = Vector3.zero;
                for (int i = 0; i < m; i++) { var d = (path[loop ? (i + 1) % m : Mathf.Min(m - 1, i + 1)] - path[loop ? (i - 1 + m) % m : Mathf.Max(0, i - 1)]).normalized; var x = Vector3.ProjectOnPlane(last == Vector3.zero ? (Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right) : last, d).normalized; last = x; frame[i] = (x, Vector3.Cross(d, x)); }
                int nu = loop ? m : m - 1; var middle = path; return Sheet(sides, nu, true, (u, w) => { int i = Mathf.RoundToInt(w * nu) % m; float a = u * Mathf.PI * 2; return middle[i] + (frame[i].x * Mathf.Cos(a) + frame[i].y * Mathf.Sin(a)) * r; }, p => { float best = 9; var c = Vector3.zero; foreach (var z in middle) { float e = (z - p).sqrMagnitude; if (e < best) { best = e; c = z; } } return p - c; });
            }
            public Piece Hoop(Vector3 at, Vector3 axis, float radius, float r, int around = 24, int sides = 8, float stretch = 1, Vector3 along = default)
            {
                var x = along == default ? Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized : along.normalized; var y = Vector3.Cross(axis.normalized, x).normalized; var path = new List<Vector3>();
                for (int i = 0; i < around; i++) { float a = i * Mathf.PI * 2 / around; path.Add(at + x * (Mathf.Cos(a) * radius * stretch) + y * (Mathf.Sin(a) * radius)); }
                return Wire(path, r, true, sides);
            }
            public Piece Ball(Vector3 at, float r, float squash = 1, Vector3 axis = default) { var q = axis == default ? Quaternion.identity : Quaternion.FromToRotation(Vector3.up, axis); return Sheet(14, 8, true, (u, w) => at + q * Vector3.Scale(Shape.Way(u * 360, -90 + w * 180), new Vector3(1, squash, 1)) * r, p => p - at); }
            /// <summary>A flat tin: a disc with an edge.</summary>
            public Piece Disc(Vector3 at, Vector3 axis, float r, float thick)
            {
                var q = Quaternion.FromToRotation(Vector3.up, axis.normalized); var prof = new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r, 0), new Vector2(r, thick * 0.8f), new Vector2(r * 0.93f, thick), new Vector2(r * 0.93f, thick), new Vector2(0, thick) };
                for (int k = 0; k < prof.Length - 1; k++) { if (prof[k] == prof[k + 1]) continue; var a = prof[k]; var c = prof[k + 1]; Sheet(28, 1, true, (u, w) => { var z = Vector2.Lerp(a, c, w); float g = u * Mathf.PI * 2; return at + q * new Vector3(Mathf.Cos(g) * z.x, z.y, Mathf.Sin(g) * z.x); }, p => p - at - axis.normalized * thick * 0.4f); }
                return this;
            }
            public string Wrong { get { int i = v.FindIndex(q => float.IsNaN(q.x + q.y + q.z) || float.IsInfinity(q.x + q.y + q.z)); return i < 0 ? null : "point " + i + " of " + v.Count + " is nowhere"; } }
            public Mesh Mesh() { var m = new Mesh { name = "kit", hideFlags = HideFlags.DontSave }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateTangents(); m.RecalculateBounds(); return m; }
        }

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>(); static readonly Dictionary<string, Texture2D> weaves = new Dictionary<string, Texture2D>();
        static Material Stuff(string kind, Color c)
        {
            string key = kind + ColorUtility.ToHtmlStringRGB(c); if (mats.TryGetValue(key, out var m) && m != null) return m;
            var (smooth, metal, bump) = kind switch { "metal" => (0.66f, 0.72f, 0f), "plastic" => (0.72f, 0f, 0f), "lens" => (0.95f, 0.3f, 0f), "leather" => (0.42f, 0f, 0.35f), "knit" => (0.05f, 0f, 1f), "tweed" => (0.04f, 0f, 1f), "fleece" => (0.03f, 0f, 0.5f), _ => (0.1f, 0f, 0.7f) };
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = NAME + key, color = c, hideFlags = HideFlags.DontSave }; if (metal < 0.2f) { float k = kind == "tweed" ? 1.5f : 1; m.color = new Color(Mathf.Min(c.r * k, 0.8f), Mathf.Min(c.g * k, 0.8f), Mathf.Min(c.b * k, 0.8f)); } if (kind == "tweed" || kind == "fleece") m.SetTexture("_BaseMap", Fleck(kind)); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (bump > 0) { m.EnableKeyword("_NORMALMAP"); m.SetTexture("_BumpMap", Weave(kind)); m.SetFloat("_BumpScale", bump); }
            return mats[key] = m;
        }
        /// <summary>Twill, knit or grain, as bumps.</summary>
        static Texture2D Weave(string kind)
        {
            if (weaves.TryGetValue(kind, out var t) && t != null) return t; const int N = 128; var rnd = new System.Random(3); var grain = new float[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) grain[i, j] = (float)rnd.NextDouble();
            float H(int x, int y)
            {
                x = (x + N) % N; y = (y + N) % N; float u = x / (float)N, v = y / (float)N;
                if (kind == "knit") { float s = Mathf.Abs(Mathf.Repeat(u * 8, 1) - 0.5f) * 2; return Mathf.Abs(Mathf.Sin((v * 16 + s * 0.5f) * Mathf.PI)) * 0.7f + (1 - s) * 0.5f + grain[x, y] * 0.15f; }
                if (kind == "leather") { float s = 0; for (int a = -1; a < 2; a++) for (int b = -1; b < 2; b++) s += grain[(x + a + N) % N / 3, (y + b + N) % N / 3]; return s / 9 * 1.5f; }
                if (kind == "fleece") return grain[x, y] * 0.5f + grain[x / 3, y / 3] * 0.5f;
                if (kind == "tweed") { float way = Mathf.Abs(Mathf.Repeat(u * 4, 1) - 0.5f) * 2; return Mathf.Sin((v * 12 + way * 1.5f) * Mathf.PI * 2) * 0.45f + grain[x, y] * 0.7f; }
                return Mathf.Sin((u + v) * 16 * Mathf.PI * 2) * 0.5f + grain[x, y] * 0.35f;
            }
            t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = NAME + kind, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave, anisoLevel = 4 }; var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { var n = new Vector3(H(x - 1, y) - H(x + 1, y), H(x, y - 1) - H(x, y + 1), 1.6f).normalized; px[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1); }
            t.SetPixels(px); t.Apply(true); return weaves[kind] = t;
        }

        /// <summary>Herringbone with flecks in it, or the mottle of brushed fleece: light and dark, to be coloured.</summary>
        static Texture2D Fleck(string kind)
        {
            string key = kind + " paint"; if (weaves.TryGetValue(key, out var t) && t != null) return t; const int N = 128; var rnd = new System.Random(9); t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = NAME + key, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave, anisoLevel = 4 }; var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float g = (float)rnd.NextDouble(); if (kind == "fleece") { float f = 0.86f + 0.14f * g; px[y * N + x] = new Color(f, f, f, 1); continue; }
                float way = Mathf.Abs(Mathf.Repeat(x / (float)N * 4, 1) - 0.5f) * 2, line = Mathf.Sin((y / (float)N * 12 + way * 1.5f) * Mathf.PI * 2), k = 0.72f + 0.2f * line + 0.3f * (g - 0.5f); var c = new Color(k, k, k, 1); float s = (float)rnd.NextDouble(); if (s > 0.985f) c = new Color(1, 0.86f, 0.62f, 1); else if (s < 0.012f) c = new Color(0.62f, 0.72f, 0.9f, 1); px[y * N + x] = c;
            }
            t.SetPixels(px); t.Apply(true); return weaves[key] = t;
        }

        static void Hang(Shape s, string bone, string name, Piece p, Material m)
        { string wrong = p.Wrong; if (wrong != null) Debug.LogWarning("[HG] kit " + name + " on " + bone + ": " + wrong);
            if (!s.b.TryGetValue(bone, out var on) || on == null) return;
            var go = new GameObject(NAME + name) { layer = s.me.gameObject.layer, hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave }; go.transform.SetParent(s.me, false); go.transform.SetParent(on, true);
            go.AddComponent<MeshFilter>().sharedMesh = p.Mesh(); go.AddComponent<MeshRenderer>().sharedMaterial = m; go.AddComponent<Scrap>();
        }
        /// <summary>Takes its mesh with it when it goes.</summary>
        sealed class Scrap : MonoBehaviour { void OnDestroy() { var f = GetComponent<MeshFilter>(); var k = GetComponent<SkinnedMeshRenderer>(); var m = f != null ? f.sharedMesh : k != null ? k.sharedMesh : null; if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } } }

        // ------------------------------------------------------------------ putting it on
        /// <summary>Take off whatever kit it has and put on what this look wears. The body must be stood as UMA holds it.</summary>
        public static void Put(IDictionary<string, Transform> b, Transform me, Appearance a)
        {
            foreach (var t in me.GetComponentsInChildren<Transform>(true).Where(x => x.name.StartsWith(NAME)).ToList()) { t.SetParent(null); if (Application.isPlaying) Object.Destroy(t.gameObject); else Object.DestroyImmediate(t.gameObject); }
            // UMA's hair bobble is leopard-print. A plain black one.
            foreach (var r in me.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains("Scrunchie")) { m.SetTexture("_BaseMap", Plain()); if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.035f, 0.035f, 0.04f)); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0); }
            // The hair's own swell, in case it had a hat on before.
            foreach (var r in me.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in r.sharedMaterials) if (m != null && m.name.Contains("Hair") && m.HasProperty("_Displace")) m.SetFloat("_Displace", a != null && a.hair == "crop" ? 0.009f : 0.005f);   // the crop lies so close the scalp shows through it
            if (a?.accessories == null || !a.accessories.Any(Made.Contains)) return;
            var watch = System.Diagnostics.Stopwatch.StartNew(); bool Has(string x) => a.accessories.Contains(x); var s = Shape.Of(b, me, Has("wraps") || Has("watch") || Has("ring"), Has("chain") || Has("snood") || Has("belt") || Uniforms.Kit.Any(Has)); if (s == null) return; Tell?.Invoke($"measuring took {watch.ElapsedMilliseconds} ms\n" + s.Say());
            var cloth = UmaLook.Hex(a.headColour, "#2b2e35"); string hat = Hat(a);
            if (Has("wraps")) { watch.Restart(); Wraps(s, a.top is "hoodie" or "jumper"); Tell?.Invoke($"wraps took {watch.ElapsedMilliseconds} ms"); } watch.Restart();
            if (hat == "beanie") Beanie(s, cloth); else if (hat == "cap") Cap(s, cloth); else if (hat == "bucket_hat") Bucket(s, cloth); else if (hat == "flat_cap") Flat(s, UmaLook.Hex(a.headColour, "#4a4038")); else if (hat == "headguard") Guard(s, UmaLook.Hex(a.headColour, "#9b1c1c"));
            if (Has("snood")) Snood(s, UmaLook.Hex(a.headColour, "#1b1d22"), Has("sunglasses") || Has("glasses"), hat != null);
            if (Has("sunglasses")) Glasses(s, true, hat == "beanie"); else if (Has("glasses")) Glasses(s, false, hat == "beanie");
            var metal = a.chainColour == "silver" ? new Color(0.82f, 0.83f, 0.85f) : new Color(0.95f, 0.72f, 0.32f);
            if (Has("chain")) Chain(s, metal); if (Has("watch")) Watch(s); if (Has("ring")) Ring(s, metal); if (Has("earring")) Earring(s, metal, a.body == "female"); if (Has("belt")) Belt(s); Work(s, a, hat); Tell?.Invoke($"the rest took {watch.ElapsedMilliseconds} ms");
        }

        // ------------------------------------------------------------------ hats
        static float Front(float th) => Mathf.Max(0, Mathf.Cos(th * Mathf.Deg2Rad));
        /// <summary>A brow line: so high at the front, the sides and the back, in degrees up from the middle of the head.</summary>
        static float Line(float th, float front, float side, float back) { float c = Mathf.Cos(th * Mathf.Deg2Rad); return c > 0 ? Mathf.Lerp(side, front, c * c) : Mathf.Lerp(side, back, c * c); }
        static Vector3 Out(Shape s, Vector3 p) => p - s.mid;

        /// <summary>A crown from its edge to the top, turned in under itself at the edge.</summary>
        static Piece Crown(Shape s, Func<float, float> edge, Func<float, float, float> off, int around, int rows, Func<Vector3, Vector3> mould = null)
        {
            mould = mould ?? (p => p);
            Vector3 At(float th, float w) { float e = edge(th); return mould(s.On(th, Mathf.Lerp(e, 90, w), off(th, w))); }
            return new Piece().Sheet(around, rows, true, (u, w) => At(u * 360, w), p => Out(s, p), 26, 8)
                .Sheet(around, 3, true, (u, w) => { float th = u * 360, e = edge(th); return Vector3.Lerp(At(th, 0), s.On(th, e + 7, 0.0008f), w); }, p => -Out(s, p) + Vector3.down * 0.2f, 26, 1);
        }

        /// <summary>Hair lies down under a hat and comes out from below it: nothing of it may stand above `off` over the skull past the edge.</summary>
        static void Press(Shape s, Func<float, float> edge, float off) => Tuck(s, p =>
        {
            var d = p - s.mid; float r = d.magnitude; if (r < 0.04f) return (1, s.mid, 9, 1); float th = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ph = Mathf.Asin(d.y / r) * Mathf.Rad2Deg;
            return (1 - Mathf.SmoothStep(0, 1, (edge(th) - ph - 9) / 21), s.mid, s.R(th, ph) + off - 0.0015f, 1);
        }, true);

        /// <summary>Hair goes under cloth. For a point: how far it's held (1, it's under it; 0, it's free), where the cloth is measured out from, how far out hair may be there,
        /// and how much of the cloth there goes with the head and not the neck. Long hair is gathered `up` to a height.</summary>
        static void Tuck(Shape s, Func<Vector3, (float hold, Vector3 from, float most, float head)> look, bool hat, float up = float.MinValue)
        {
            foreach (var g in s.locks.GroupBy(l => l.r))
            {
                // UMA's hair shader swells it by half a centimetre as it's drawn. Not under a hat.
                if (hat) foreach (var m in g.Key.sharedMaterials) if (m != null && m.name.Contains("Hair") && m.HasProperty("_Displace")) m.SetFloat("_Displace", 0);
                var mesh = g.Key.sharedMesh; if (mesh == null || !mesh.isReadable) continue; var v = mesh.vertices; var w = mesh.boneWeights; var binds = mesh.bindposes; var bones = g.Key.bones; int count = v.Length; var was = new Vector3[count]; var to = new Vector3[count]; var held = new bool[count]; var mine = new List<int>(); var seen = new bool[count];
                foreach (var (_, at, now, _) in g) for (int i = 0; i < at.Length; i++)
                {
                    int q = at[i]; if (!seen[q]) { seen[q] = true; mine.Add(q); }
                    var p = was[q] = now[i]; if (p.y < up) p.y = up + 0.012f * Mathf.Repeat(q * 0.618f, 1); to[q] = p; var (hold, from, most, _) = look(p); float r = (p - from).magnitude; if (hold > 0 && r > most) to[q] = from + (p - from) * (Mathf.Lerp(r, most, hold) / r);
                }
                // A lock is long and straight between its corners: draw in the free ones till none of it cuts out through the cloth.
                foreach (int q in mine) held[q] = look(to[q]).hold >= 0.999f;
                var cross = new HashSet<(int, int)>(); foreach (var (_, _, _, t) in g) for (int i = 0; i < t.Length; i++) { int a = t[i], b = t[i % 3 == 2 ? i - 2 : i + 1]; if (held[a] != held[b]) cross.Add(a < b ? (a, b) : (b, a)); }
                // Only those with an end that moved last time round are looked at again.
                var moved = new int[count];
                for (int pass = 1; pass <= 10; pass++)
                {
                    bool any0 = false;
                    foreach (var (a, b) in cross) if (pass == 1 || moved[a] >= pass - 1 || moved[b] >= pass - 1) for (int q = 1; q < 6; q++)
                    {
                        float f = q / 6f; var p = Vector3.Lerp(to[a], to[b], f); var (hold, from, most, _) = look(p); float r = (p - from).magnitude; if (hold < 0.999f || r <= most + 0.0002f) continue; var pull = (p - from) * ((r - most) / r / (f * f + (1 - f) * (1 - f))); to[a] -= pull * (1 - f); to[b] -= pull * f; moved[a] = moved[b] = pass; any0 = true;
                    }
                    if (!any0) break;
                }
                // What's under it moves as it does.
                int head = Array.FindIndex(bones, x => x != null && x.name == "Head"), neck = Array.FindIndex(bones, x => x != null && x.name == "Neck"); if (head < 0 || neck < 0) continue; var by = new Matrix4x4[bones.Length]; for (int q = 0; q < bones.Length; q++) by[q] = bones[q] != null ? s.me.worldToLocalMatrix * bones[q].localToWorldMatrix * binds[q] : Matrix4x4.identity; bool any = false;
                // Wholly the head's is by far the commonest: that one's turned round once.
                var headBack = by[head].inverse;
                foreach (int e in mine)
                {
                    var (k, _, _, share) = look(to[e]); if (k <= 0 && (to[e] - was[e]).sqrMagnitude < 1e-10f) continue; any = true;
                    if (k >= 0.999f && share >= 0.999f) { w[e] = new BoneWeight { boneIndex0 = head, weight0 = 1 }; v[e] = headBack.MultiplyPoint3x4(to[e]); continue; }
                    var bw = w[e] = Mix(Mix(w[e], neck, k), head, k * share); var all = new Matrix4x4(); Matrix4x4 m0 = by[bw.boneIndex0], m1 = by[bw.boneIndex1], m2 = by[bw.boneIndex2], m3 = by[bw.boneIndex3]; for (int q = 0; q < 16; q++) all[q] = m0[q] * bw.weight0 + m1[q] * bw.weight1 + m2[q] * bw.weight2 + m3[q] * bw.weight3;
                    v[e] = all.inverse.MultiplyPoint3x4(to[e]);
                }
                foreach (var (_, at, now, _) in g) for (int i = 0; i < at.Length; i++) now[i] = to[at[i]];
                // A bobble's inside the hat: out of sight.
                if (hat) for (int k = 0; k < mesh.subMeshCount && k < g.Key.sharedMaterials.Length; k++) if (g.Key.sharedMaterials[k] != null && g.Key.sharedMaterials[k].name.Contains("Scrunchie")) { foreach (int i in mesh.GetTriangles(k)) { w[i] = new BoneWeight { boneIndex0 = head, weight0 = 1 }; v[i] = by[head].inverse.MultiplyPoint3x4(s.mid); } any = true; }
                if (!any) continue;
                // New weights may change how the mesh is laid out: the renderer has to take it up again or the card is left reading it the old way (and draws nothing).
                var shapes = new float[mesh.blendShapeCount]; for (int q = 0; q < shapes.Length; q++) shapes[q] = g.Key.GetBlendShapeWeight(q);
                g.Key.sharedMesh = null; mesh.vertices = v; mesh.boneWeights = w; g.Key.sharedMesh = mesh; for (int q = 0; q < shapes.Length; q++) if (shapes[q] != 0) g.Key.SetBlendShapeWeight(q, shapes[q]);
            }
        }

        static Texture2D plain;
        static Texture2D Plain() { if (plain != null) return plain; plain = new Texture2D(2, 2) { name = NAME + "plain", hideFlags = HideFlags.DontSave }; plain.SetPixels(Enumerable.Repeat(new Color(0.05f, 0.05f, 0.055f, 1), 4).ToArray()); plain.Apply(); return plain; }

        /// <summary>So much of it handed over to one bone.</summary>
        static BoneWeight Mix(BoneWeight w, int bone, float k)
        {
            var sum = new Dictionary<int, float> { [bone] = k }; void One(int j, float x) { if (x > 0) { sum.TryGetValue(j, out var y); sum[j] = y + x * (1 - k); } } One(w.boneIndex0, w.weight0); One(w.boneIndex1, w.weight1); One(w.boneIndex2, w.weight2); One(w.boneIndex3, w.weight3);
            var top = sum.OrderByDescending(x => x.Value).Take(4).ToList(); float all = Mathf.Max(1e-6f, top.Sum(x => x.Value)); (int, float) G(int i) => i < top.Count ? (top[i].Key, top[i].Value / all) : (0, 0); var r = new BoneWeight(); (r.boneIndex0, r.weight0) = G(0); (r.boneIndex1, r.weight1) = G(1); (r.boneIndex2, r.weight2) = G(2); (r.boneIndex3, r.weight3) = G(3); return r;
        }

        static void Beanie(Shape s, Color c)
        {
            float Edge(float th) => Line(th, 14, -13, -26); Press(s, Edge, 0.0035f);
            Hang(s, "Head", "beanie", Crown(s, Edge, (th, w) =>
            {
                float rib = Mathf.Abs(Mathf.Sin(th * Mathf.Deg2Rad * 30)), cuff = w < 0.32f ? Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(w, 0.32f - w) / 0.04f)) : 0;
                return 0.0035f + cuff * 0.0042f + rib * 0.001f * (1 - w * w) + 0.007f * Mathf.SmoothStep(0, 1, (w - 0.3f) / 0.45f) + 0.0012f * Mathf.Sin(th * Mathf.Deg2Rad * 3 + 1) * Mathf.Sin(w * Mathf.PI);
            }, 240, 48), Stuff("knit", c));
        }

        /// <summary>A stiff peak, sewn in under the front edge: a crescent, bent down at its sides.</summary>
        static void Peak(Shape s, Func<float, float> edge, float half, float reach, float dip, float curl, Material m, string name)
        {
            Vector3 At(float u, float w)
            {
                float th = (u - 0.5f) * 2 * half, q = (u - 0.5f) * 2, len = reach * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(q), 2.6f))); var from = s.On(th, edge(th) + 3.2f, -0.0015f);
                var way = Vector3.Lerp(Vector3.forward, Shape.Way(th, 0), 0.3f).normalized; return from + way * ((len + 0.007f) * w) + Vector3.down * (dip * w * w * len / reach + curl * q * q * w * len);
            }
            const float T = 0.0034f; var p = new Piece().Sheet(56, 12, false, At, x => Vector3.up, 8, 3).Sheet(56, 12, false, (u, w) => At(u, w) + Vector3.down * T, x => Vector3.down, 8, 3)
                .Sheet(56, 4, false, (u, w) => At(u, 1) + Vector3.down * (T * w) + (At(u, 1) - At(u, 0.9f)).normalized * (0.0016f * Mathf.Sin(w * Mathf.PI)), x => x - s.mid, 8, 0.2f);
            // Two rows of stitching.
            foreach (float row in new[] { 0.93f, 0.8f }) { var line = new List<Vector3>(); for (int i = 2; i <= 54; i++) line.Add(At(i / 56f, row) + Vector3.up * 0.0001f); p.Wire(line, 0.0005f, false, 5); }
            Hang(s, "Head", name, p, m);
        }

        static void Cap(Shape s, Color c)
        {
            float Edge(float th) => Line(th, 15, 1, -14); var cloth = Stuff("twill", c); Press(s, Edge, 0.0045f);
            float Off(float th, float w)
            {
                float near = Mathf.Abs(Mathf.Repeat(th + 30, 60) - 30), seam = Mathf.Exp(-near * near / 4f) * 0.0012f * (1 - w), band = w < 0.17f ? 0.0006f : 0;
                return 0.0048f + band + 0.0085f * Mathf.Sin(Mathf.Clamp01(w * 1.1f) * Mathf.PI * 0.62f) * (0.5f + 0.5f * Front(th)) - seam;
            }
            var crown = Crown(s, Edge, Off, 180, 34);
            crown.Ball(s.On(0, 90, Off(0, 1) + 0.0005f), 0.006f, 0.55f); Hang(s, "Head", "cap", crown, cloth);
            Peak(s, Edge, 60, 0.068f, 0.012f, 0.42f, cloth, "cap peak");
            // Eyelets, one to a panel.
            var holes = new Piece(); for (int i = 0; i < 6; i++) { float th = i * 60 + 30; float w = Mathf.InverseLerp(Edge(th), 90, 54); var at = s.On(th, 54, Off(th, w) + 0.0002f); holes.Hoop(at, Out(s, at), 0.0028f, 0.0007f, 14, 5); } Hang(s, "Head", "cap eyelets", holes, cloth);
        }

        static void Bucket(Shape s, Color c)
        {
            float Edge(float th) => Line(th, 14, 1, -9); var cloth = Stuff("twill", c); float lid = s.top + 0.0085f, drop = 0.0135f; Press(s, Edge, 0.005f);
            Vector3 Rim(float th) => s.On(th, Edge(th), 0.006f);
            const float IN = 0.79f; float Wrinkle(float th, float w) => (0.0018f * Mathf.Sin(th * Mathf.Deg2Rad * 4 + 3 * w) + 0.0011f * Mathf.Sin(th * Mathf.Deg2Rad * 7 - 5 * w + 1)) * Mathf.Sin(w * Mathf.PI);
            // Sides leaning in to a seam, then a separate flat lid sewn on, just domed by the head under it.
            Vector3 Side(float th, float w)
            {
                var r = Rim(th); var d = r - s.mid; d.y = 0; float x = Mathf.Lerp(1, IN, w) + 0.045f * Mathf.Sin(w * Mathf.PI), h = Mathf.Lerp(r.y, lid - drop, w); var p1 = new Vector3(s.mid.x, h, s.mid.z) + d * x + d.normalized * Wrinkle(th, w);
                // Never inside the head, or what hair's flattened on it.
                var q = p1 - s.mid; float rr = q.magnitude, least = s.R(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg, Mathf.Asin(q.y / rr) * Mathf.Rad2Deg) + 0.0058f; return rr < least ? s.mid + q / rr * least : p1;            }
            Vector3 Lid(float th, float w) { var e = Side(th, 1); var o = new Vector3(s.mid.x, 0, s.mid.z); var f = new Vector3(e.x, 0, e.z) - o; float g = 1 - w; return o + f * g + Vector3.up * (lid - drop + drop * Mathf.Sqrt(1 - g * g * g)); }
            // The brim: steeply down and out, dipping and lifting a little as it goes round.
            Vector3 Brim(float th, float w) { var r = Rim(th); var d = r - s.mid; d.y = 0; return r + d.normalized * (0.043f * w + 0.004f * w * w) + Vector3.down * (0.037f * w - 0.004f * Mathf.Sin(w * Mathf.PI)) + Vector3.up * ((0.0035f * Mathf.Sin(th * Mathf.Deg2Rad * 2 + 0.6f) + 0.002f * Mathf.Sin(th * Mathf.Deg2Rad * 5)) * w * w); }
            var p = new Piece().Sheet(96, 20, true, (u, w) => Side(u * 360, w), x => Out(s, x), 26, 5).Sheet(96, 12, true, (u, w) => Lid(u * 360, w), x => Vector3.up, 14, 4)
                .Sheet(96, 10, true, (u, w) => Brim(u * 360, w), x => Vector3.up + Out(s, x).normalized * 0.3f, 26, 3).Sheet(96, 10, true, (u, w) => Brim(u * 360, w) + Vector3.down * (0.0028f * Mathf.Min(1, w * 4)), x => Vector3.down, 26, 3)
                .Sheet(96, 2, true, (u, w) => Brim(u * 360, 1) + Vector3.down * (0.0028f * w) + Shape.Way(u * 360, 0) * (0.0012f * Mathf.Sin(w * Mathf.PI)), x => Shape.Way(Mathf.Atan2(x.x - s.mid.x, x.z - s.mid.z) * Mathf.Rad2Deg, 0), 26, 0.2f);
            foreach (float row in new[] { 0.16f, 0.32f, 0.48f, 0.64f, 0.8f, 0.95f }) { var line = new List<Vector3>(); for (int i = 0; i < 96; i++) line.Add(Brim(i * 3.75f, row)); p.Wire(line, 0.00045f, true, 5); }
            // The seams: round the lid, and where the brim's sewn on.
            foreach (float at in new[] { 1f, 0f }) { var line = new List<Vector3>(); for (int i = 0; i < 96; i++) line.Add(Side(i * 3.75f, at)); p.Wire(line, at > 0 ? 0.0011f : 0.0009f, true, 6); }
            var holes = new Piece(); foreach (float th in new[] { 78f, 94, 266, 282 }) { var a = Side(th, 0.42f); holes.Hoop(a, Shape.Way(th, 0), 0.003f, 0.0008f, 16, 5); }
            Hang(s, "Head", "bucket hat", p, cloth); Hang(s, "Head", "bucket eyelets", holes, Stuff("metal", new Color(0.5f, 0.48f, 0.42f)));
        }

        static void Flat(Shape s, Color c)
        {
            float Edge(float th) => Line(th, 17, 4, -13); var cloth = Stuff("tweed", c); Press(s, Edge, 0.004f);
            // Swells out from the band and hangs over it, most at the front where it's sewn down to the peak; then one low
            // sweep up to its highest, which is well back.
            float over(float th) => 0.012f + 0.017f * Mathf.Pow(Front(th), 1.6f) - 0.004f * Mathf.Pow(Front(th + 180), 2); var crown = new Vector3(s.mid.x, s.top + 0.0095f, s.mid.z - 0.018f);
            Vector3 At(float th, float w)
            {
                var e = s.On(th, Edge(th), 0.0045f); var d = e - s.mid; d.y = 0; var o = d.normalized; float f = Front(th); var b = e + o * over(th) + Vector3.up * Mathf.Lerp(0.017f, 0.0085f, f);
                if (w < 0.2f) { float a = w / 0.2f * Mathf.PI / 2; return new Vector3(Mathf.Lerp(e.x, b.x, Mathf.Sin(a)), Mathf.Lerp(e.y, b.y, 1 - Mathf.Cos(a)), Mathf.Lerp(e.z, b.z, Mathf.Sin(a))); }
                float g = (w - 0.2f) / 0.8f * Mathf.PI / 2, x = Mathf.Cos(g), y = Mathf.Pow(Mathf.Sin(g), Mathf.Lerp(0.92f, 1f, f)); var p = new Vector3(Mathf.Lerp(crown.x, b.x, x), Mathf.Lerp(b.y, crown.y, y), Mathf.Lerp(crown.z, b.z, x));
                p += (o * 0.6f + Vector3.up * 0.8f) * ((0.0013f * Mathf.Sin(th * Mathf.Deg2Rad * 5 + 4 * w) + 0.0009f * Mathf.Sin(th * Mathf.Deg2Rad * 8 - 6 * w)) * Mathf.Sin((w - 0.2f) / 0.8f * Mathf.PI));
                // Never inside the head.
                var q = p - s.mid; float r = q.magnitude, th2 = Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg, ph = Mathf.Asin(q.y / r) * Mathf.Rad2Deg, least = s.R(th2, ph) + 0.0045f; return r < least ? s.mid + q / r * least : p;
            }
            var piece = new Piece().Sheet(144, 44, true, (u, w) => At(u * 360, w), x => Out(s, x), 26, 9).Sheet(144, 2, true, (u, w) => Vector3.Lerp(At(u * 360, 0), s.On(u * 360, Edge(u * 360) + 6, 0.0008f), w), x => -Out(s, x) + Vector3.down * 0.2f, 26, 1);
            // The seam from back to front, over the top.
            foreach (float m in new[] { 28f, -28f }) { var line = new List<Vector3>(); for (int i = 0; i <= 30; i++) { float w = 0.12f + i / 30f * 0.72f; line.Add(At(180 - m * (1 + w * 0.6f), w)); } piece.Wire(line, 0.0006f, false, 5); }
            Hang(s, "Head", "flat cap", piece, cloth); Peak(s, Edge, 58, 0.053f, 0.013f, 0.34f, cloth, "flat cap peak");
        }

        static void Guard(Shape s, Color c)
        {
            var hide = Stuff("leather", c); var dark = Stuff("leather", new Color(0.05f, 0.05f, 0.055f)); Press(s, th => 6, 0.003f);
            static float Roll(float w, float at) => Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(1 - Mathf.Clamp01(Mathf.Min(w, 1 - w) / at), 2)));
            // A thick band round the brow.
            var band = new Piece().Sheet(144, 24, true, (u, w) => { float th = u * 360, back = Front(th + 180); return s.On(th, Mathf.Lerp(Mathf.Lerp(12, -4, back), 45, w), 0.0015f + Roll(w, 0.24f) * (0.0185f - 0.004f * back)); }, x => Out(s, x), 20, 3);
            foreach (float w in new[] { 0.2f, 0.8f }) { var line = new List<Vector3>(); for (int i = 0; i < 120; i++) { float th = i * 3, back = Front(th + 180); line.Add(s.On(th, Mathf.Lerp(Mathf.Lerp(12, -4, back), 45, w), 0.0015f + Roll(w, 0.24f) * (0.0185f - 0.004f * back) + 0.0003f)); } band.Wire(line, 0.0006f, true, 5); }
            // Each side one pad, open round the ear, coming forward over the cheekbone.
            var outline = new[] { (50f, 17f), (56, 6), (56, -5), (47, -15), (37, -23), (34, -33), (40, -44), (58, -51), (90, -51), (125, -43), (168, -32), (174, -10), (174, 17) }; var ear = new Vector2(97, -17); const int N = 96; var far = new float[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2 / N; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); far[i] = 20;
                for (int j = 0; j < outline.Length; j++) { var p = new Vector2(outline[j].Item1, outline[j].Item2) - ear; var q = new Vector2(outline[(j + 1) % outline.Length].Item1, outline[(j + 1) % outline.Length].Item2) - ear; var e = q - p; float k = d.x * e.y - d.y * e.x; if (Mathf.Abs(k) < 1e-5f) continue; float t = (p.x * e.y - p.y * e.x) / k, v = (p.x * d.y - p.y * d.x) / k; if (t > 0 && v >= 0 && v <= 1) far[i] = t; }
            }
            for (int pass = 0; pass < 2; pass++) { var z = (float[])far.Clone(); for (int i = 0; i < N; i++) far[i] = (z[(i + N - 1) % N] + 2 * z[i] + z[(i + 1) % N]) / 4; }
            foreach (float m in new[] { 1f, -1f })
            {
                Vector3 Pad(float u, float w)
                {
                    float a = u * Mathf.PI * 2; int i = Mathf.RoundToInt(u * N) % N; var hole = new Vector2(Mathf.Cos(a) * 13, Mathf.Sin(a) * 19); var rim = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far[i]; var at = ear + Vector2.Lerp(hole, rim, w); float dist = (rim - hole).magnitude;
                    return s.On(m * at.x, at.y, 0.0015f + Roll(w, Mathf.Clamp(9 / dist, 0.16f, 0.45f)) * 0.0185f);
                }
                var pad = new Piece().Sheet(N, 26, true, Pad, x => Out(s, x), 14, 5); foreach (float w in new[] { 0.16f, 0.86f }) { var line = new List<Vector3>(); for (int i = 0; i < N; i++) { var p = Pad(i / (float)N, w); line.Add(p + Out(s, p).normalized * 0.0003f); } pad.Wire(line, 0.0006f, true, 5); } Hang(s, "Head", "headguard side", pad, hide);
                var rimmed = new List<Vector3>(); for (int i = 0; i < 48; i++) { var p = Pad(i / 48f, 0.045f); rimmed.Add(p); } Hang(s, "Head", "headguard ear", new Piece().Wire(rimmed, 0.0024f, true, 8), dark);
            }
            // Open on top, held by two straps crossing.
            var straps = new Piece(); foreach (float turn in new[] { 0f, 90f }) foreach (bool under in new[] { false, true })
                straps.Sheet(48, 4, false, (u, w) => { float a = Mathf.Lerp(-52, 52, u) * Mathf.Deg2Rad, x = (w - 0.5f) * 0.3f; var d = Quaternion.Euler(0, turn, 0) * new Vector3(x, Mathf.Cos(a), Mathf.Sin(a)).normalized; float th = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, ph = Mathf.Asin(d.y) * Mathf.Rad2Deg; return s.On(th, ph, under ? 0.001f : 0.0042f + (turn > 0 ? 0.0012f : 0) + 0.0006f * Mathf.Sin(w * Mathf.PI)); }, x => under ? -Out(s, x) : Out(s, x), 10, 1);
            Hang(s, "Head", "headguard straps", straps, dark); Hang(s, "Head", "headguard", band, hide);
            // The strap, under the chin from side to side.
            var mid = new Vector3(0, s.mid.y - 0.05f, s.mid.z + 0.024f); var r = Round(s.head.Concat(s.neck).Concat(s.hair.Where(p => p.y < s.mid.y - 0.06f)), mid, Vector3.forward, Vector3.down, 0.013f, 0.13f, 0.07f); var right = Vector3.Cross(Vector3.forward, Vector3.down);
            Vector3 P(float th, float off, float z) { float a = th * Mathf.Deg2Rad; return mid + (Vector3.down * Mathf.Cos(a) + right * Mathf.Sin(a)) * (Of(r, th) + off) + Vector3.forward * z; }
            Hang(s, "Head", "chin strap", new Piece().Sheet(48, 6, false, (u, w) => P(-92 + 184 * u, 0.003f + 0.001f * Mathf.Sin(w * Mathf.PI), (w - 0.5f) * 0.02f), x => x - mid, 20, 1).Sheet(48, 1, false, (u, w) => P(-92 + 184 * u, 0.001f, (w - 0.5f) * 0.02f), x => mid - x, 20, 1), Stuff("leather", new Color(0.05f, 0.05f, 0.055f)));
        }

        static void Snood(Shape s, Color c, bool shades, bool hat)
        {
            var head = s.At("Head"); float nose = s.At("NoseMiddle").y - (shades ? 0.005f : 0), low = s.At("Neck").y - 0.03f, nape = head.y + 0.035f;  var pts = s.head.Concat(s.neck).ToList(); var throat = s.At("Neck");
            const int Rows = 16; var ring = new float[Rows + 1][]; var y = new Func<float, float, float>((th, w) => Mathf.Lerp(Mathf.Lerp(nape, nose, Mathf.SmoothStep(0, 1, (Mathf.Cos(th * Mathf.Deg2Rad) + 0.35f) / 1.1f)), low + 0.046f * Mathf.SmoothStep(0, 1, (0.45f - Mathf.Cos(th * Mathf.Deg2Rad)) / 0.9f), w));
            var mids = new Vector3[Rows + 1];
            for (int j = 0; j <= Rows; j++) { float w = j / (float)Rows, h = Mathf.Lerp(nose, low, w); mids[j] = new Vector3(0, h, Mathf.Lerp(s.mid.z, throat.z, w)); }
            float Wide(float th, float h) { float best = 0; for (int j = 0; j <= Rows; j++) { ring[j] = ring[j] ?? Round(pts, mids[j], Vector3.up, Vector3.forward, 0.012f, Mathf.Lerp(0.15f, 0.082f, Mathf.SmoothStep(0, 1, (j / (float)Rows - 0.35f) / 0.5f)), 0.062f); } float x = Mathf.Clamp01((nose - h) / (nose - low)) * Rows; int i = Mathf.Min(Rows - 1, Mathf.FloorToInt(x)); best = Mathf.Lerp(Of(ring[i], th), Of(ring[i + 1], th), x - i); return best; }
            Vector3 At(float u, float w)
            {
                float th = u * 360, h = y(th, w), x = Mathf.Clamp01((nose - h) / (nose - low)); float g = th * Mathf.Deg2Rad, slack = Mathf.SmoothStep(0, 1, (w - 0.3f) / 0.45f), a1 = Mathf.Sin(w * 17 + Mathf.Sin(g + 0.7f) * 2.2f + Mathf.Sin(g * 2) * 0.9f), a2 = Mathf.Sin(w * 11 - Mathf.Sin(g * 1.0f + 2) * 2.6f + 1);
                // Tight over the nose and cheeks; bagging in soft uneven rolls round the neck.
                float fold = Mathf.Lerp(0.0009f, 0.0052f, slack) * (0.6f * a1 + 0.5f * a2) + 0.005f * slack; var d = Shape.Way(th, 0);
                return new Vector3(0, h, Mathf.Lerp(s.mid.z, throat.z, x)) + d * (Wide(th, h) + 0.0062f + fold);
            }
            var piece = new Piece().Sheet(120, 60, true, At, p => new Vector3(p.x, 0, p.z - throat.z), 20, 8).Sheet(96, 1, true, (u, w) => { var p = At(u, 0); var d = Shape.Way(u * 360, 0); return p - d * (0.004f * w) + Vector3.down * (0.004f * w); }, p => Vector3.up, 20, 0.3f);
            // Hair and beard go under it, and out from the bottom if they're long.
            Tuck(s, q =>
            {
                float x = Mathf.Clamp01((nose - q.y) / (nose - low)); var o = new Vector3(0, q.y, Mathf.Lerp(s.mid.z, throat.z, x)); var d = q - o; float th = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, top = y(th, 0), over = q.y - top + 0.002f, under = low - q.y;
                return (Mathf.Min(1 - Mathf.SmoothStep(0, 1, over / 0.045f), 1 - Mathf.SmoothStep(0, 1, under / 0.08f)), o, Wide(th, Mathf.Clamp(q.y, low, nose)) + (hat ? 0.0022f : -0.0028f), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(low + 0.02f, head.y + 0.02f, q.y)));
            }, false, s.At("Neck").y + 0.03f);
            // Half on the head and half on the neck, so it turns as cloth does.
            if (!s.b.TryGetValue("Head", out var hb) || !s.b.TryGetValue("Neck", out var nb)) return;
            var go = new GameObject(NAME + "snood") { layer = s.me.gameObject.layer, hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave }; go.transform.SetParent(s.me, false); var m = piece.Mesh(); var v = m.vertices; var bw = new BoneWeight[v.Length];
            for (int i = 0; i < v.Length; i++) { float k = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(low + 0.02f, head.y + 0.02f, v[i].y)); bw[i] = new BoneWeight { boneIndex0 = 0, weight0 = k, boneIndex1 = 1, weight1 = 1 - k }; }
            m.boneWeights = bw; m.bindposes = new[] { hb.worldToLocalMatrix * s.me.localToWorldMatrix, nb.worldToLocalMatrix * s.me.localToWorldMatrix };
            var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = m; r.bones = new[] { hb, nb }; r.rootBone = hb; r.sharedMaterial = Stuff("fleece", c); r.updateWhenOffscreen = true; go.AddComponent<Scrap>();
        }

        // ------------------------------------------------------------------ glasses
        static void Glasses(Shape s, bool dark, bool under)
        {
            Vector3 l = s.At("LeftEye"), r = s.At("RightEye"); var eye = (l + r) / 2; float half = Mathf.Abs(l.x - r.x) / 2, wide = dark ? 0.0245f : 0.0225f, tall = dark ? 0.0188f : 0.0165f;
            // Clear of the lashes, the brow and the cheek, and resting on the nose.
            float ahead = eye.z; foreach (var p in s.head) if (Mathf.Abs(p.y - eye.y) < tall && Mathf.Abs(Mathf.Abs(p.x) - half) < wide * 0.9f) ahead = Mathf.Max(ahead, p.z - Mathf.Max(0, Mathf.Abs(p.y - eye.y) - 0.012f) * 0.4f);
            ahead += 0.0045f; float y0 = eye.y - 0.003f; var frame = new Piece(); var glass = new Piece(); float side = 0; foreach (var p in s.head.Concat(s.neck)) if (Mathf.Abs(p.y - eye.y) < 0.02f && Mathf.Abs(p.z - s.mid.z) < 0.03f && Mathf.Abs(p.x) < 0.085f) side = Mathf.Max(side, Mathf.Abs(p.x));
            Vector3 Bow(float x, float y) => new Vector3(x, y, ahead - x * x * 3.2f + (y - y0) * -0.06f);
            foreach (float m in new[] { -1f, 1f })
            {
                Vector3 Rim(float a, float k) { float c = Mathf.Cos(a), q = Mathf.Sin(a); const float e = 0.62f; return Bow(m * (half + 0.001f) + Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) * wide * k * (1 + 0.07f * q), y0 + Mathf.Sign(q) * Mathf.Pow(Mathf.Abs(q), e) * tall * k * (q < 0 ? 1.04f : 0.94f)); }
                var loop = new List<Vector3>(); for (int i = 0; i < 40; i++) loop.Add(Rim(i * Mathf.PI * 2 / 40, 1)); frame.Wire(loop, dark ? 0.0021f : 0.0015f, true);
                if (dark) glass.Sheet(18, 12, false, (u, w) => { float x = (u * 2 - 1) * 0.999f, a = Mathf.Pow(1 - Mathf.Pow(Mathf.Abs(x), 3.2f), 1 / 3.2f), y = (w * 2 - 1) * a; return Bow(m * (half + 0.001f) + x * wide * (1 + 0.07f * y), y0 + y * tall * (y < 0 ? 1.04f : 0.94f)) + Vector3.forward * (0.0014f * (1 - x * x) * (1 - y * y)); }, p => Vector3.forward);
                // The arm: back along the temple, over the ear and down behind it.
                float ear = s.mid.z - 0.004f; var hinge = Bow(m * (half + wide + 0.002f), y0 + tall * 0.45f); var arm = new List<Vector3> { hinge, hinge + new Vector3(m * 0.0035f, 0, -0.004f) }; float to = side + (under ? -0.003f : 0.0025f), up = eye.y + 0.012f;
                for (int i = 1; i <= 8; i++) { float w = i / 8f; arm.Add(new Vector3(m * Mathf.Lerp(Mathf.Abs(hinge.x) + 0.0035f, Mathf.Max(to, Mathf.Abs(hinge.x) * 0.98f), Mathf.Sqrt(w)), Mathf.Lerp(hinge.y, up, w), Mathf.Lerp(hinge.z - 0.004f, ear, w))); }
                var end = arm[arm.Count - 1]; for (int i = 1; i <= 4; i++) { float w = i / 4f; arm.Add(end + new Vector3(-m * 0.004f * w, -0.024f * w * w, -0.022f * w)); } frame.Wire(arm, dark ? 0.0019f : 0.0014f, false);
            }
            var bridge = new List<Vector3>(); for (int i = 0; i <= 8; i++) { float w = i / 8f * 2 - 1; bridge.Add(Bow(w * (half - wide + 0.001f), y0 + tall * (0.35f + 0.25f * (1 - w * w))) + Vector3.forward * (0.0025f * (1 - w * w))); } frame.Wire(bridge, dark ? 0.002f : 0.0015f, false);
            Hang(s, "Head", "glasses", frame, Stuff(dark ? "plastic" : "metal", dark ? new Color(0.03f, 0.03f, 0.035f) : new Color(0.16f, 0.14f, 0.13f))); if (dark) Hang(s, "Head", "lenses", glass, Stuff("lens", new Color(0.025f, 0.027f, 0.032f)));
        }

        // ------------------------------------------------------------------ jewellery
        static void Chain(Shape s, Color c)
        {
            var n = s.At("Neck"); float front = n.y - 0.11f; const int N = 90; var path = new List<Vector3>();
            // Lying on whatever's there: from outside, in towards the neck, at the height it hangs to.
            float Hit(Vector3 from, Vector3 to)
            {
                var d = to - from; float best = -1; foreach (var (a, b, e) in s.chest)
                {
                    Vector3 e1 = b - a, e2 = e - a, h = Vector3.Cross(d, e2); float k = Vector3.Dot(e1, h); if (Mathf.Abs(k) < 1e-10f) continue; float f = 1 / k; var q = from - a; float u = f * Vector3.Dot(q, h); if (u < 0 || u > 1) continue; var g = Vector3.Cross(q, e1); float v = f * Vector3.Dot(d, g); if (v < 0 || u + v > 1) continue; float t = f * Vector3.Dot(e2, g); if (t > 0 && t < 1 && (best < 0 || t < best)) best = t;
                }
                return best;
            }
            Vector3 Lie(float th)
            {
                float a = Mathf.Abs(Mathf.DeltaAngle(0, th)), side = Mathf.SmoothStep(0, 1, (a - 32) / 34); var d = Shape.Way(th, 0);
                // Down the front it hangs to a height; round the neck it rests on what's below it.
                float y = Mathf.Lerp(front, n.y - 0.02f, Mathf.Pow(Mathf.Clamp01(a / 70), 1.9f)); var o = new Vector3(0, y, n.z); float t = Hit(o + d * 0.24f, o); var hang = o + d * (t < 0 ? 0.09f : Mathf.Min(0.24f * (1 - t), Mathf.Lerp(0.2f, 0.1f, side)));
                float r = Mathf.Lerp(0.078f, 0.062f, (a - 60) / 120); var p = new Vector3(0, n.y, n.z) + d * r; float h = Hit(p + Vector3.up * 0.07f, p + Vector3.down * 0.1f); var rest = h < 0 ? p : p + Vector3.up * (0.07f - 0.17f * h); return Vector3.Lerp(hang, rest, side);
            }
            var pts = new Vector3[N]; for (int i = 0; i < N; i++) pts[i] = Lie(i * 360f / N);
            for (int pass = 0; pass < 4; pass++) { var z = (Vector3[])pts.Clone(); for (int i = 0; i < N; i++) pts[i] = (z[(i - 1 + N) % N] + 2 * z[i] + z[(i + 1) % N]) / 4; }
            // Never under the cloth: out to it if it's sunk in, seen from inside the neck.
            for (int i = 0; i < N; i++) { var o = new Vector3(0, pts[i].y - 0.05f, n.z); var d = pts[i] - o; float t = Hit(o + d * 1.5f, pts[i]); if (t > 0) pts[i] = o + d * 1.5f + (pts[i] - o - d * 1.5f) * t; path.Add(pts[i] + d.normalized * 0.002f); }
            // Links, every other one on its side.
            float all = 0; for (int i = 0; i < N; i++) all += Vector3.Distance(path[i], path[(i + 1) % N]); int links = Mathf.RoundToInt(all / 0.0062f / 2) * 2; var p = new Piece(); float gone = 0; int at = 0; float step = all / links;
            for (int k = 0; k < links; k++)
            {
                float want = k * step; while (at < N - 1 && gone + Vector3.Distance(path[at], path[(at + 1) % N]) < want) { gone += Vector3.Distance(path[at], path[(at + 1) % N]); at++; }
                Vector3 a = path[at], b = path[(at + 1) % N], d = (b - a).normalized, here = a + d * (want - gone), outward = Vector3.ProjectOnPlane(new Vector3(here.x, 0.06f, here.z - n.z), d).normalized, axis = k % 2 == 0 ? outward : Vector3.Cross(d, outward);
                axis = (axis + outward * (k % 2 == 0 ? 0 : 0.7f)).normalized; p.Hoop(here, axis, 0.0029f, 0.00095f, 10, 5, 1.5f, d);
            }
            Hang(s, "Spine1", "chain", p, Stuff("metal", c));
        }

        static void Watch(Shape s)
        {
            Vector3 el = s.At("LeftForeArm"), h = s.At("LeftHand"), up = (h - el).normalized, at = h - up * 0.012f, knuckle = s.At("LeftHandFinger03_01"), back = Vector3.Cross(knuckle - h, s.At("LeftHandFinger01_01") - s.At("LeftHandFinger04_01")).normalized; if (back.y < 0) back = -back; back = Vector3.ProjectOnPlane(back, up).normalized;
            var r = Round(s.arms, at, up, back, 0.008f, 0.05f, 0.028f, 36); var right = Vector3.Cross(up, back);
            Vector3 P(float th, float off, float along) { float a = th * Mathf.Deg2Rad; return at + (back * Mathf.Cos(a) + right * Mathf.Sin(a)) * (Of(r, th) + off) + up * along; }
            var strap = new Piece().Sheet(48, 8, true, (u, w) => { float a = w * Mathf.PI * 2; return P(u * 360, 0.0022f + Mathf.Cos(a) * 0.0013f, Mathf.Sin(a) * 0.0088f); }, p => { var d = p - at; d -= up * Vector3.Dot(d, up); return p - (at + d.normalized * (d.magnitude > 0.02f ? Of(r, 0) + 0.002f : 0.03f)); }, 14, 1);
            Hang(s, "LeftForeArm", "watch strap", strap, Stuff("leather", new Color(0.055f, 0.05f, 0.05f)));
            var face = P(0, 0.001f, 0); Hang(s, "LeftForeArm", "watch", new Piece().Disc(face, back, 0.0185f, 0.0085f).Hoop(face + back * 0.0085f, back, 0.0165f, 0.0014f, 32).Ball(face + back * 0.004f + right * 0.0195f, 0.0024f), Stuff("metal", new Color(0.8f, 0.81f, 0.83f)));
            var dial = new Piece().Disc(face + back * 0.0082f, back, 0.0155f, 0.0007f); Hang(s, "LeftForeArm", "watch face", dial, Stuff("plastic", new Color(0.03f, 0.035f, 0.05f)));
            var hands = new Piece(); for (int i = 0; i < 12; i++) { var d = Quaternion.AngleAxis(i * 30, back) * up; hands.Wire(new[] { face + back * 0.0091f + d * 0.0118f, face + back * 0.0091f + d * 0.0139f }, 0.0005f, false, 5); }
            hands.Wire(new[] { face + back * 0.0093f, face + back * 0.0093f + Quaternion.AngleAxis(-60, back) * up * 0.0078f }, 0.0006f, false, 5).Wire(new[] { face + back * 0.0094f, face + back * 0.0094f + Quaternion.AngleAxis(48, back) * up * 0.0115f }, 0.0005f, false, 5); Hang(s, "LeftForeArm", "watch hands", hands, Stuff("plastic", new Color(0.9f, 0.9f, 0.88f)));
        }

        static void Ring(Shape s, Color c)
        {
            Vector3 a = s.At("RightHandFinger02_01"), b = s.At("RightHandFinger02_02"), d = (b - a).normalized, at = Vector3.Lerp(a, b, 0.62f); var x = Vector3.Cross(d, Vector3.up).normalized; var r = Round(s.arms, at, d, x, 0.004f, 0.0125f, 0.0088f, 16); var y = Vector3.Cross(d, x);
            var p = new Piece().Sheet(32, 8, true, (u, w) => { float th = u * 360, g = w * Mathf.PI * 2, k = Of(r, th) + 0.0008f + Mathf.Cos(g) * 0.0009f; return at + (x * Mathf.Cos(th * Mathf.Deg2Rad) + Vector3.Cross(d, x) * Mathf.Sin(th * Mathf.Deg2Rad)) * k + d * (Mathf.Sin(g) * 0.0026f); }, q => { var z = q - at; z -= d * Vector3.Dot(z, d); return q - (at + z.normalized * 0.0095f); });
            Hang(s, "RightHandFinger02_01", "ring", p, Stuff("metal", c));
        }

        static void Earring(Shape s, Color c, bool both)
        {
            foreach (float m in both ? new[] { -1f, 1f } : new[] { -1f })
            {
                // The lobe: down the ear's outside edge to where it stops.
                var ear = s.head.Where(p => p.x * m > 0 && Mathf.Abs(p.z - s.mid.z) < 0.04f && p.y < s.mid.y + 0.04f && p.y > s.mid.y - 0.075f).ToList(); if (ear.Count == 0) continue; var tip = ear.OrderByDescending(p => p.x * m).First(); var lobe = tip; float x = tip.x * m;
                for (float y = tip.y; y > tip.y - 0.06f; y -= 0.0035f) { var row = ear.Where(p => Mathf.Abs(p.y - y) < 0.003f).ToList(); if (row.Count == 0) continue; var o = row.OrderByDescending(p => p.x * m).First(); if (o.x * m < x - 0.0085f) break; x = o.x * m; lobe = o; }
                var at = lobe + Vector3.up * 0.003f; var p2 = new Piece().Hoop(at + Vector3.down * 0.0058f, new Vector3(0.35f * m, 0, 1).normalized, 0.0062f, 0.00095f, 24, 7).Ball(at + new Vector3(m * 0.0012f, 0.0002f, 0), 0.0016f); Hang(s, "Head", "earring", p2, Stuff("metal", c));
            }
        }

        static void Belt(Shape s)
        {
            var hip = (s.At("LeftUpLeg") + s.At("RightUpLeg")) / 2; var at = new Vector3(0, hip.y + 0.082f, s.At("Hips").z); if (s.tops.Any(p => p.y < at.y - 0.02f)) return; var r = Round(s.legs, at, Vector3.up, Vector3.forward, 0.018f, 0.26f, 0.15f);
            Vector3 P(float th, float off, float y) => at + Shape.Way(th, 0) * (Of(r, th) + off) + Vector3.up * y;
            Hang(s, "Hips", "belt", new Piece().Sheet(96, 10, true, (u, w) => { float g = w * Mathf.PI * 2; return P(u * 360, 0.0012f + Mathf.Cos(g) * 0.0018f, Mathf.Sin(g) * 0.017f); }, p => { var d = p - at; d.y = 0; return p - (at + d.normalized * (d.magnitude - 0.001f)) + d.normalized * 0.001f; }, 40, 2), Stuff("leather", UmaLook.Hex("#3a2414")));
            var f = P(0, 0.004f, 0); var loop = new List<Vector3>(); foreach (var (x, y) in new[] { (-1f, -1f), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0) }) loop.Add(f + new Vector3(x * 0.022f, y * 0.02f, 0)); Hang(s, "Hips", "buckle", new Piece().Wire(loop, 0.0022f, true).Wire(new[] { f, f + new Vector3(0.024f, 0, 0.001f) }, 0.0017f, false), Stuff("metal", new Color(0.78f, 0.75f, 0.68f)));
        }
    }
}
