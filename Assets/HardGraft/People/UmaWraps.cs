using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Hand wraps, wound on as you'd wind them: one strip of cotton round the wrist, over the back of the hand, round the knuckles
    /// and back, each turn lying on whatever's already there, then once round the thumb, and fastened at the wrist. Skin shows where
    /// the strip doesn't go. It bends with the wrist and the thumb.
    /// </summary>
    public static partial class UmaKit
    {
        const float WIDE = 0.036f, THICK = 0.0009f;

        /// <summary>A strip that's been wound on.</summary>
        sealed class Cloth
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
            /// <summary>rows of points across the strip, laid end to end.</summary>
            public void Strip(List<Vector3[]> rows, float width, System.Func<int, Vector3> inside)
            {
                int m = rows[0].Length, b = v.Count; var q = new Vector3[rows.Count, m]; float len = 0;
                for (int i = 0; i < rows.Count - 1; i++) for (int j = 0; j < m - 1; j++)
                {
                    var c = Vector3.Cross(rows[i][j + 1] - rows[i][j], rows[i + 1][j] - rows[i][j]); if (Vector3.Dot(c, rows[i][m / 2] - inside(i)) < 0) c = -c;
                    q[i, j] += c; q[i + 1, j] += c; q[i, j + 1] += c; q[i + 1, j + 1] += c;
                }
                for (int i = 0; i < rows.Count; i++)
                {
                    if (i > 0) len += Vector3.Distance(rows[i][m / 2], rows[i - 1][m / 2]);
                    for (int j = 0; j < m; j++) { v.Add(rows[i][j]); n.Add(q[i, j].normalized); uv.Add(new Vector2(len / width, j / (m - 1f))); }
                }
                bool flip = Vector3.Dot(Vector3.Cross(rows[0][m / 2 + 1] - rows[0][m / 2], rows[1][m / 2] - rows[0][m / 2]), rows[0][m / 2] - inside(0)) < 0;
                for (int i = 0; i < rows.Count - 1; i++) for (int j = 0; j < m - 1; j++) { int a = b + i * m + j, c = a + m; if (!flip) t.AddRange(new[] { a, a + 1, c, c, a + 1, c + 1 }); else t.AddRange(new[] { a, c, a + 1, c, c + 1, a + 1 }); }
            }
        }

        /// <param name="sleeved">A sleeve that comes over the wrist is on: the turns right up under it are left out, or they come through it.</param>
        static void Wraps(Shape s, bool sleeved)
        {
            if (s.armOf == null || s.armSkin.Count == 0) return; var bones = s.armOf.bones; var binds = bones.Select(x => x != null ? x.worldToLocalMatrix * s.me.localToWorldMatrix : Matrix4x4.identity).ToArray();
            var cotton = new Cloth(); var tab = new Cloth(); Hand(s, "Left", cotton, tab); Hand(s, "Right", cotton, tab);
            if (sleeved) { Under(s, cotton); Under(s, tab); }
            // It moves as the skin under it moves: held the way the nearest skin is.
            // The skin sorted into centimetre boxes, so only what's near is looked at.
            var boxes = new Dictionary<(int, int, int), List<int>>(); (int, int, int) Box(Vector3 p) => (Mathf.FloorToInt(p.x * 60), Mathf.FloorToInt(p.y * 60), Mathf.FloorToInt(p.z * 60));
            for (int i = 0; i < s.armSkin.Count; i++) { var q = Box(s.armSkin[i].p); if (!boxes.TryGetValue(q, out var l)) boxes[q] = l = new List<int>(); l.Add(i); }
            BoneWeight Hold(Vector3 p)
            {
                var close = new List<int>(); var (bx, by, bz) = Box(p); for (int wide = 1; wide < 6 && close.Count < 3; wide++) { close.Clear(); for (int x = -wide; x <= wide; x++) for (int y = -wide; y <= wide; y++) for (int z = -wide; z <= wide; z++) if (boxes.TryGetValue((bx + x, by + y, bz + z), out var l)) close.AddRange(l); }
                if (close.Count < 3) for (int i = 0; i < s.armSkin.Count; i++) close.Add(i);   // a sleeve hides the skin there: the nearest there is
                int a = 0, b = 0, c = 0; float da = 9, db = 9, dc = 9; foreach (int i in close) { float d = (s.armSkin[i].p - p).sqrMagnitude; if (d < da) { c = b; dc = db; b = a; db = da; a = i; da = d; } else if (d < db) { c = b; dc = db; b = i; db = d; } else if (d < dc) { c = i; dc = d; } }
                var sum = new Dictionary<int, float>(); void Add(int i, float d) { float k = 1 / (d + 1e-6f); var w = s.armSkin[i].w; void One(int j, float x) { if (x > 0) { sum.TryGetValue(j, out var y); sum[j] = y + x * k; } } One(w.boneIndex0, w.weight0); One(w.boneIndex1, w.weight1); One(w.boneIndex2, w.weight2); One(w.boneIndex3, w.weight3); } Add(a, da); Add(b, db); Add(c, dc);
                var top = sum.OrderByDescending(x => x.Value).Take(4).ToList(); float all = top.Sum(x => x.Value); (int, float) G(int i) => i < top.Count ? (top[i].Key, top[i].Value / all) : (0, 0); var r = new BoneWeight(); (r.boneIndex0, r.weight0) = G(0); (r.boneIndex1, r.weight1) = G(1); (r.boneIndex2, r.weight2) = G(2); (r.boneIndex3, r.weight3) = G(3); return r;
            }
            void Put(Cloth c, string name, Material m)
            {
                if (c.v.Count == 0) return; var go = new GameObject(NAME + name) { layer = s.me.gameObject.layer, hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave }; go.transform.SetParent(s.me, false);
                var mesh = new Mesh { name = "kit", hideFlags = HideFlags.DontSave }; mesh.SetVertices(c.v); mesh.SetNormals(c.n); mesh.SetUVs(0, c.uv); mesh.SetTriangles(c.t, 0); mesh.RecalculateTangents(); var how = new BoneWeight[c.v.Count]; System.Threading.Tasks.Parallel.For(0, how.Length, i => how[i] = Hold(c.v[i])); mesh.boneWeights = how; mesh.bindposes = binds; mesh.RecalculateBounds();
                var r = go.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.bones = bones; r.rootBone = s.armOf.rootBone; r.sharedMaterial = m; r.updateWhenOffscreen = true; go.AddComponent<Scrap>();
            }
            Put(cotton, "wraps", Cotton()); Put(tab, "wrap tabs", Stuff("twill", new Color(0.05f, 0.05f, 0.055f)));
        }

        /// <summary>Leave out whatever is further up the forearm than a cuff needs to cover.</summary>
        static void Under(Shape s, Cloth c)
        {
            var arms = new[] { "Left", "Right" }.Select(x => (wrist: s.At(x + "Hand"), fore: (s.At(x + "Hand") - s.At(x + "ForeArm")).normalized)).ToArray();
            bool Up(int i) { var near = (c.v[i] - arms[0].wrist).sqrMagnitude < (c.v[i] - arms[1].wrist).sqrMagnitude ? arms[0] : arms[1]; return Vector3.Dot(c.v[i] - near.wrist, near.fore) < -0.012f; }
            var keep = new List<int>(); for (int i = 0; i < c.t.Count; i += 3) if (!(Up(c.t[i]) && Up(c.t[i + 1]) && Up(c.t[i + 2]))) { keep.Add(c.t[i]); keep.Add(c.t[i + 1]); keep.Add(c.t[i + 2]); }
            c.t.Clear(); c.t.AddRange(keep);
        }

        static void Hand(Shape s, string side, Cloth cotton, Cloth tab)
        {
            Vector3 el = s.At(side + "ForeArm"), wrist = s.At(side + "Hand"), mid = s.At(side + "HandFinger03_01"), index = s.At(side + "HandFinger04_01"), little = s.At(side + "HandFinger01_01"); mid = Vector3.Lerp(mid, (index + little) / 2, 0.4f);
            Vector3 fore = (wrist - el).normalized, palm = (mid - wrist).normalized, back = Vector3.Cross(palm, little - index).normalized; if (back.y < 0) back = -back; float knuckles = Vector3.Distance(mid, wrist), turn = Vector3.Dot(Vector3.Cross(palm, back), little - index) > 0 ? 1 : -1;
            // The arm and hand as a run of outlines, spanned the way cloth spans them.
            const float FROM = -0.085f, STEP = 0.004f; int count = Mathf.CeilToInt((knuckles + 0.012f - FROM) / STEP) + 1; const int A = 48; Vector3 t0 = s.At(side + "HandFinger05_01"), t1 = s.At(side + "HandFinger05_02"), d = (t1 - t0).normalized;
            // The ball of the thumb goes under it; the thumb itself doesn't.
            var near = s.arms.Where(p => (p - wrist).sqrMagnitude < 0.03f).Concat(s.thumbs.Where(p => (p - wrist).sqrMagnitude < 0.03f && Vector3.Dot(p - t0, d) < Vector3.Distance(t0, t1) * 0.3f)).ToList(); var rings = new float[count][]; var at = new Vector3[count]; var up = new Vector3[count]; var fwd = new Vector3[count];
            // Along the arm: which bit of skin is by which outline, so each looks only at its own.
            var slabs = new List<Vector3>[count + 8]; foreach (var p in near) { float a = Vector3.Dot(p - wrist, fore), c = Vector3.Dot(p - wrist, palm); int lo = Mathf.FloorToInt((Mathf.Min(a, c) - FROM - 0.012f) / STEP), hi2 = Mathf.CeilToInt((Mathf.Max(a, c) - FROM + 0.012f) / STEP); for (int i = Mathf.Max(0, lo); i <= hi2 && i < count; i++) (slabs[i] = slabs[i] ?? new List<Vector3>()).Add(p); }
            for (int i = 0; i < count; i++)
            {
                float a = FROM + i * STEP; up[i] = Vector3.Slerp(fore, palm, Mathf.SmoothStep(0, 1, (a + 0.02f) / 0.04f)); at[i] = wrist + (a < 0 ? fore : palm) * a; fwd[i] = Vector3.ProjectOnPlane(back, up[i]).normalized; rings[i] = Round(slabs[i] ?? near, at[i], up[i], fwd[i], 0.0065f, 0.062f, 0, A);
            }
            for (int i = 0; i < count; i++) for (int k = 0; k < A; k++) if (rings[i][k] <= 0.005f) for (int g = 1; g < count && rings[i][k] <= 0.005f; g++) rings[i][k] = Mathf.Max(i - g >= 0 ? rings[i - g][k] : 0, i + g < count ? rings[i + g][k] : 0);
            for (int pass = 0; pass < 2; pass++) for (int k = 0; k < A; k++) for (int i = 1; i < count - 1; i++) rings[i][k] = Mathf.Max(rings[i][k] - 0.0006f, (rings[i - 1][k] + 2 * rings[i][k] + rings[i + 1][k]) / 4);
            Vector3 On(float th, float a, float off)
            {
                float x = Mathf.Clamp((a - FROM) / STEP, 0, count - 1.001f); int i = Mathf.FloorToInt(x); float f = x - i; Vector3 P(int j) { float r = th * Mathf.Deg2Rad; return at[j] + (fwd[j] * Mathf.Cos(r) + Vector3.Cross(up[j], fwd[j]) * Mathf.Sin(r)) * (Of(rings[j], th) + off); } return Vector3.Lerp(P(i), P(i + 1), f);
            }
            // Where the middle of the strip is, turn by turn: the first half of each turn is over the back of the hand.
            float hi = knuckles - WIDE * 0.5f - 0.001f; (float t, float a)[] way = { (0, -0.056f), (1, -0.045f), (2, -0.031f), (3, -0.016f), (4, -0.001f), (5, 0.014f), (6, 0.034f), (7, 0.052f), (7.5f, hi), (8.5f, hi - 0.004f), (9.5f, hi - 0.001f), (10, hi - 0.007f), (10.5f, 0.004f), (11, -0.008f), (11.5f, hi - 0.012f), (12, hi - 0.012f), (12.5f, 0), (13, -0.012f), (14, -0.028f), (15, -0.04f), (15.9f, -0.046f) };
            float Along(float t) { for (int i = 1; i < way.Length; i++) if (t <= way[i].t) { float f = (t - way[i - 1].t) / (way[i].t - way[i - 1].t); return Mathf.Lerp(way[i - 1].a, way[i].a, way[i].t - way[i - 1].t < 0.6f ? Mathf.SmoothStep(0, 1, f) : f); } return way[way.Length - 1].a; }
            const int PER = 40, ACROSS = 7; int steps = Mathf.RoundToInt(way[way.Length - 1].t * PER); int cells = Mathf.CeilToInt((knuckles + 0.03f - FROM) / 0.003f); var pile = new float[PER, cells]; var lay = new float[steps + 1, ACROSS];
            float Where(int i, int j) => Along(i / (float)PER) + ((j / (ACROSS - 1f)) - 0.5f) * WIDE;
            int Cell(float a) => Mathf.Clamp(Mathf.RoundToInt((a - FROM) / 0.003f), 0, cells - 1);
            for (int i = 0; i <= steps; i++)
            {
                for (int j = 0; j < ACROSS; j++) lay[i, j] = pile[i % PER, Cell(Where(i, j))];
                // Cloth doesn't drop straight down off an edge.
                for (int j = 1; j < ACROSS; j++) lay[i, j] = Mathf.Max(lay[i, j], lay[i, j - 1] - 0.0011f); for (int j = ACROSS - 2; j >= 0; j--) lay[i, j] = Mathf.Max(lay[i, j], lay[i, j + 1] - 0.0011f);
                for (int c = Cell(Where(i, 0)); c <= Cell(Where(i, ACROSS - 1)); c++) pile[i % PER, c] = Mathf.Max(pile[i % PER, c], lay[i, Mathf.Clamp(Mathf.RoundToInt((c * 0.003f + FROM - Where(i, 0)) / WIDE * (ACROSS - 1)), 0, ACROSS - 1)] + THICK);
            }
            void Lay(Cloth into, int from, int to, float more, float grow)
            {
                var rows = new List<Vector3[]>(); var core = new List<Vector3>();
                for (int i = from; i <= to; i++)
                {
                    var row = new Vector3[ACROSS + 2]; float th = turn * (i / (float)PER * 360 - 90), c = Along(i / (float)PER);
                    for (int j = 0; j < ACROSS; j++)
                    {
                        float h = 0, k = 0; for (int g = -2; g <= 2; g++) { int q = i + g; if (q < 0 || q > steps) continue; float wt = 3 - Mathf.Abs(g); h += lay[q, j] * wt; k += wt; }
                        float pucker = 0.00022f * Mathf.Sin(i * 1.7f + j * 2.1f) + 0.0002f * Mathf.Sin(i * 0.61f - j * 3.3f); row[j + 1] = On(th, c + (j / (ACROSS - 1f) - 0.5f) * WIDE * grow, 0.0011f + h / k + THICK + more + pucker);
                    }
                    // The cut edge, down to what it lies on.
                    row[0] = On(th, c - 0.5f * WIDE * grow, 0.0004f + lay[i, 0] + more * 0.5f); row[ACROSS + 1] = On(th, c + 0.5f * WIDE * grow, 0.0004f + lay[i, ACROSS - 1] + more * 0.5f); rows.Add(row); int z = Mathf.Clamp(Mathf.RoundToInt((c - FROM) / STEP), 0, count - 1); core.Add(at[z]);
                }
                into.Strip(rows, WIDE, i => core[i]);
            }
            Lay(cotton, 0, steps, 0, 1); Lay(tab, steps - 7, steps, 0.0012f, 0.96f);

            // Round the thumb, just above where it joins.
            Vector3 face = Vector3.ProjectOnPlane(back, d).normalized, over = Vector3.Cross(d, face); float bit = Vector3.Distance(t0, t1); var th0 = s.thumbs.Concat(near).ToList();
            var slim = new float[7][]; for (int j = 0; j < 7; j++) slim[j] = Round(th0, Vector3.Lerp(t0, t1, 0.5f) + d * ((j / 6f - 0.5f) * 0.02f), d, face, 0.005f, 0.021f, 0.0125f, 24);
            var loop = new List<Vector3[]>(); for (int i = 0; i <= 52; i++)
            {
                float a = i / 32f * 360, r = a * Mathf.Deg2Rad, slip = (i / 52f - 0.5f) * 0.008f; var row = new Vector3[9];
                for (int j = 0; j < 9; j++) { int q = Mathf.Clamp(j - 1, 0, 6); float off = j == 0 || j == 8 ? 0.0003f : 0.0014f + (i > 32 ? THICK : 0) + 0.0002f * Mathf.Sin(i * 1.9f + j * 2); row[j] = Vector3.Lerp(t0, t1, 0.5f) + d * ((q / 6f - 0.5f) * 0.02f + slip) + (face * Mathf.Cos(r) + over * Mathf.Sin(r)) * (Of(slim[q], a) + off); }
                loop.Add(row);
            }
            cotton.Strip(loop, 0.02f, i => Vector3.Lerp(t0, t1, 0.5f));
        }

        static Material cotton;
        /// <summary>Off-white cotton: an open weave with a stitched edge, a little grubby.</summary>
        static Material Cotton()
        {
            if (cotton != null) return cotton; const int N = 256; var rnd = new System.Random(5); var speck = new float[N, N]; for (int x = 0; x < N; x++) for (int y = 0; y < N; y++) speck[x, y] = (float)rnd.NextDouble();
            float H(int x, int y)
            {
                x = (x + N) % N; y = Mathf.Clamp(y, 0, N - 1); float u = x / (float)N * Mathf.PI * 2, v = y / (float)N, over = Mathf.Sin(u * 32) * Mathf.Sin(v * Mathf.PI * 64), h = over * 0.45f + speck[x, y] * 0.35f; float edge = Mathf.Min(v, 1 - v);
                if (edge < 0.035f) h += 0.9f; else if (Mathf.Abs(edge - 0.06f) < 0.012f) h += Mathf.Sin(u * 20) > -0.2f ? 1.1f : -0.4f; h += 0.5f * Mathf.Sin(u * 2 + 5 * v) * Mathf.Sin(v * 9 + u) * 0.5f; return h;
            }
            var paint = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = NAME + "cotton", wrapMode = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 6, hideFlags = HideFlags.DontSave }; var bumps = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = NAME + "cotton bumps", wrapMode = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 6, hideFlags = HideFlags.DontSave }; var a = new Color[N * N]; var b = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float h = H(x, y), v = y / (float)N, grub = 0.05f * Mathf.PerlinNoise(x / 40f, y / 40f), k = 0.86f + 0.07f * Mathf.Clamp(h, -1, 1) - grub; if (Mathf.Min(v, 1 - v) < 0.02f) k *= 0.82f; a[y * N + x] = new Color(k, k * 0.965f, k * 0.89f, 1);
                var n = new Vector3(H(x - 1, y) - h, H(x, y - 1) - h, 1.5f).normalized; b[y * N + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
            }
            paint.SetPixels(a); paint.Apply(true); bumps.SetPixels(b); bumps.Apply(true);
            cotton = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = NAME + "cotton", hideFlags = HideFlags.DontSave }; cotton.SetTexture("_BaseMap", paint); cotton.EnableKeyword("_NORMALMAP"); cotton.SetTexture("_BumpMap", bumps); cotton.SetFloat("_BumpScale", 0.8f); cotton.SetFloat("_Smoothness", 0.04f); return cotton;
        }
    }
}
