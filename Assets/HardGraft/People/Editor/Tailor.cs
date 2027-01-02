using System;
using System.Collections.Generic;
using System.Linq;
using UMA;
using UnityEditor;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Alters UMA's cuts (MIT) into ones it doesn't have: a neckline taken down, sleeves shortened or taken out, a hem
    /// taken up, a jogger's cuff let out to an open leg, and a real folded collar put on. Clothes come out as slots of
    /// their own (Clothes/hg_cut_*.asset), so UMA's stay as they are. Points are as UMA keeps them: z up, facing -y.
    /// </summary>
    public sealed class Tailor
    {
        readonly List<Vector3> p, n; readonly List<Vector4> t; readonly List<Vector2> uv; readonly List<BoneWeight1[]> w = new List<BoneWeight1[]>(); List<int> tri; readonly bool female;
        readonly List<(int a, int b, float k)> from = new List<(int, int, float)>();

        Tailor(UMAMeshData m, int sub, bool female)
        {
            this.female = female; int c = m.vertices.Length; p = m.vertices.ToList(); n = m.normals.ToList(); t = m.tangents != null && m.tangents.Length == c ? m.tangents.ToList() : Enumerable.Repeat(new Vector4(1, 0, 0, 1), c).ToList(); uv = m.uv.ToList(); tri = m.submeshes[sub].GetBaseTriangles().ToList();
            for (int i = 0, at = 0; i < c; i++) { int k = m.ManagedBonesPerVertex[i]; w.Add(m.ManagedBoneWeights.Skip(at).Take(k).ToArray()); at += k; from.Add((i, i, 0)); }
        }

        int Between(int a, int b, float k)
        {
            p.Add(Vector3.Lerp(p[a], p[b], k)); n.Add(Vector3.Lerp(n[a], n[b], k).normalized); var q = Vector4.Lerp(t[a], t[b], k); q.w = t[a].w; t.Add(q); uv.Add(Vector2.Lerp(uv[a], uv[b], k)); from.Add((a, b, k));
            var sum = new Dictionary<int, float>(); foreach (var x in w[a]) sum[x.boneIndex] = x.weight * (1 - k); foreach (var x in w[b]) { sum.TryGetValue(x.boneIndex, out var o); sum[x.boneIndex] = o + x.weight * k; }
            w.Add(Tidy(sum)); return p.Count - 1;
        }
        static BoneWeight1[] Tidy(Dictionary<int, float> sum)
        {
            var l = sum.OrderByDescending(x => x.Value).Take(4).Where(x => x.Value > 0.001f).ToList(); float all = l.Sum(x => x.Value); return l.Select(x => new BoneWeight1 { boneIndex = x.Key, weight = x.Value / all }).ToArray();
        }

        /// <summary>Cuts away wherever <paramref name="f"/> is over nought, leaving a clean edge.</summary>
        void Cut(Func<Vector3, float> f)
        {
            var d = p.Select(f).ToList(); var made = new Dictionary<(int, int), int>(); var keep = new List<int>();
            int Edge(int a, int b) { var key = a < b ? (a, b) : (b, a); if (!made.TryGetValue(key, out int i)) { i = Between(key.Item1, key.Item2, d[key.Item1] / (d[key.Item1] - d[key.Item2])); made[key] = i; } return i; }
            for (int i = 0; i < tri.Count; i += 3)
            {
                var q = new List<int>();
                for (int k = 0; k < 3; k++) { int a = tri[i + k], b = tri[i + (k + 1) % 3]; if (d[a] <= 0) q.Add(a); if (d[a] <= 0 != d[b] <= 0) q.Add(Edge(a, b)); }
                for (int k = 2; k < q.Count; k++) { keep.Add(q[0]); keep.Add(q[k - 1]); keep.Add(q[k]); }
            }
            tri = keep;
        }

        // Along the arm, the same way Source~/details.py reckons it: 0 at the shoulder seam.
        float Arm(Vector3 v)
        {
            Vector2 a = female ? new Vector2(.165f, 1.555f) : new Vector2(.195f, 1.525f), b = female ? new Vector2(.61f, 1.21f) : new Vector2(.595f, 1.215f), d = (b - a).normalized; float x0 = female ? .165f : .19f, z0 = female ? 1.425f : 1.36f, ax = Mathf.Abs(v.x);
            return ax > x0 - .03f && v.z > z0 - .03f - (ax - x0) * .9f ? Vector2.Dot(new Vector2(ax, v.z) - a, d) : -1;
        }

        // ------------------------------------------------------------------ necks
        /// <summary>A line round the neck: how far out from the middle of it, and how high, at the front, the side and the back.</summary>
        struct Ring
        {
            public Vector2 f, s, b; public Ring(float fr, float fz, float sr, float sz, float br, float bz) { f = new Vector2(fr, fz); s = new Vector2(sr, sz); b = new Vector2(br, bz); }
            public Vector2 At(float a) => ((f + b) / 2 + s) / 2 + (f - b) / 2 * Mathf.Cos(a) + ((f + b) / 2 - s) / 2 * Mathf.Cos(2 * a);
            /// <summary>The same, further out by one and up by the other.</summary>
            public Ring By(float r, float z) { var o = this; var d = new Vector2(r, z); o.f += d; o.s += d; o.b += d; return o; }
        }
        const float MID = .03f;
        static Vector3 Pt(float a, Vector2 q) => new Vector3(Mathf.Sin(a) * q.x, MID - Mathf.Cos(a) * q.x, q.y);
        static (float a, Vector2 q) Polar(Vector3 v) => (Mathf.Atan2(v.x, MID - v.y), new Vector2(new Vector2(v.x, v.y - MID).magnitude, v.z));

        /// <summary>Opened round the neck along that ring. Cut on a slant that crosses the cloth squarely whether it's lying on the shoulder or standing at the throat, then the edge drawn onto the ring itself, and the cloth round about eased after it.</summary>
        void Neckline(Ring r)
        {
            int was = p.Count; Cut(v => { var (a, q) = Polar(v); var o = r.At(a); return v.z < 1.45f ? -1 : q.y - o.y - (q.x - o.x); });
            var used = new HashSet<int>(tri); var rim = used.Where(i => { if (p[i].z < 1.5f) return false; var (a, q) = Polar(p[i]); var o = r.At(a); return Mathf.Abs(q.y - o.y - (q.x - o.x)) < 2e-4f; }).ToList(); if (rim.Count < 12) throw new Exception("no edge to the neck: " + rim.Count);
            var by = rim.Select(i => { var (a, q) = Polar(p[i]); return (at: p[i], a, d: Pt(a, r.At(a)) - p[i]); }).ToList(); var on = new HashSet<int>(rim); var to = new Dictionary<int, Vector3>();
            foreach (int i in used)
            {
                if (p[i].z < 1.5f) continue; if (on.Contains(i)) { var (a, _) = Polar(p[i]); to[i] = Pt(a, r.At(a)); continue; }
                float near = by.Min(x => (x.at - p[i]).magnitude); if (near > .10f) continue; var sum = Vector3.zero; float all = 0; foreach (var x in by) { float k = Mathf.Exp(-((x.at - p[i]).sqrMagnitude - near * near) / .0006f); sum += x.d * k; all += k; } to[i] = p[i] + sum / all * (1 - Mathf.SmoothStep(0, 1, near / .10f));
            }
            foreach (var kv in to) p[kv.Key] = kv.Value; Clear(v => v.z > 1.45f && Mathf.Abs(v.x) < .24f, .008f, on, r); Normals(v => v.z > 1.5f); Section(r);
        }

        // ------------------------------------------------------------------ the body underneath
        /// <summary>The body a race's clothes go over, as it's really built, in the same space the patterns are kept in.</summary>
        sealed class Skin
        {
            readonly List<(Vector3 a, Vector3 b, Vector3 c, Vector3 mid, float r)> tris = new List<(Vector3, Vector3, Vector3, Vector3, float)>(); public string said = "";
            static readonly Dictionary<bool, Skin> made = new Dictionary<bool, Skin>(); public static void Forget() => made.Clear();
            public static Skin Of(bool female) { if (!made.TryGetValue(female, out var s)) made[female] = s = new Skin(female); return s; }
            Skin(bool female)
            {
                var race = UMAAssetIndexer.Instance.GetAsset<RaceData>(female ? "Human Female 3.0" : "Human Male 3.0"); if (race == null || !UMARigRestPose.TryFromRace(race, out var rig, out var why)) throw new Exception("no body to fit to");
                // The built body stands y up; the patterns lie z up. Which way round they're turned is read off the points themselves.
                var bodies = UMA.Editors.UMAMeshHideAutoGenerator.CollectBodySlots(race, rig); float best = 9; Func<Vector3, Vector3> to = null;
                foreach (int sx in new[] { 1, -1 }) foreach (int sy in new[] { 1, -1 })
                {
                    Func<Vector3, Vector3> m = v => new Vector3(v.x * sx, v.z * sy, v.y); float sum = 0; int c = 0;
                    foreach (var b in bodies) { var raw = b.BaseSlot.meshData.vertices; if (raw.Length != b.Positions.Length) continue; for (int i = 0; i < raw.Length; i += 7) { sum += (raw[i] - m(b.Positions[i])).magnitude; c++; } } if (c > 0 && sum / c < best) { best = sum / c; to = m; }
                }
                if (to == null || best > .06f) throw new Exception("the body doesn't match its pattern: " + best);
                foreach (var b in bodies) foreach (var l in b.Triangles) for (int i = 0; i + 2 < l.Length; i += 3) { Vector3 x = to(b.Positions[l[i]]), y = to(b.Positions[l[i + 1]]), z = to(b.Positions[l[i + 2]]), mid = (x + y + z) / 3; if (mid.z < .70f || !b.BaseSlot.slotName.Contains("UDIM100")) continue; tris.Add((x, y, z, mid, Mathf.Max((x - mid).magnitude, (y - mid).magnitude, (z - mid).magnitude))); }
                for (int i = 0; i < tris.Count; i++) { var q = tris[i]; var lo = Cell(Vector3.Min(q.a, Vector3.Min(q.b, q.c))); var hi = Cell(Vector3.Max(q.a, Vector3.Max(q.b, q.c))); for (int x = lo.x; x <= hi.x; x++) for (int y = lo.y; y <= hi.y; y++) for (int z = lo.z; z <= hi.z; z++) { var c = new Vector3Int(x, y, z); if (!grid.TryGetValue(c, out var l)) grid[c] = l = new List<int>(); l.Add(i); } }
                // All facing out: the middle of the neck and chest is inside.
                int yes = 0; foreach (var q in tris) if (Vector3.Dot(Vector3.Cross(q.b - q.a, q.c - q.a), q.mid - new Vector3(0, .02f, q.mid.z)) > 0) yes++; if (yes * 2 < tris.Count) for (int i = 0; i < tris.Count; i++) { var q = tris[i]; tris[i] = (q.a, q.c, q.b, q.mid, q.r); }
                said = (female ? "her" : "his") + " body: " + tris.Count + " triangles, " + (best * 1000).ToString("0.0") + " mm off the pattern on average";
            }
            /// <summary>How far outside the skin a point is (less than nought: inside), and which way is out.</summary>
            public float Over(Vector3 v, out Vector3 way) => Over(v, out way, out _);
            public float Over(Vector3 v, out Vector3 way, out Vector3 at)
            {
                float best = 9; at = v; var up = Vector3.up; var o = Cell(v);
                for (int r = 0; r < 9 && best > (r - 1) * SIZE; r++)
                    for (int x = -r; x <= r; x++) for (int y = -r; y <= r; y++) for (int z = -r; z <= r; z++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Max(Mathf.Abs(y), Mathf.Abs(z))) != r || !grid.TryGetValue(o + new Vector3Int(x, y, z), out var l)) continue;
                        foreach (int i in l) { var q = tris[i]; if ((q.mid - v).magnitude - q.r > best) continue; var c = Closest(v, q.a, q.b, q.c); float d = (c - v).magnitude; if (d < best) { best = d; at = c; up = Vector3.Cross(q.b - q.a, q.c - q.a).normalized; } }
                    }
                way = up; return Vector3.Dot(v - at, up) >= 0 ? best : -best;
            }
            const float SIZE = .03f; readonly Dictionary<Vector3Int, List<int>> grid = new Dictionary<Vector3Int, List<int>>(); static Vector3Int Cell(Vector3 v) => Vector3Int.FloorToInt(v / SIZE);
            /// <summary>How far along the arm the wrist is: where the arm's thinnest, past the elbow.</summary>
            public float Wrist(Func<Vector3, float> arm)
            {
                var lo = new Vector3[40]; var hi = new Vector3[40]; for (int i = 0; i < 40; i++) { lo[i] = Vector3.one * 9; hi[i] = -Vector3.one * 9; } foreach (var q in tris) { if (q.mid.x < .3f) continue; int i = Mathf.FloorToInt((arm(q.mid) - .36f) / .01f); if (i < 0 || i >= 40) continue; lo[i] = Vector3.Min(lo[i], q.mid); hi[i] = Vector3.Max(hi[i], q.mid); }
                float best = 9; int at = -1; for (int i = 1; i < 39; i++) { if (hi[i].x < 0) continue; float w = hi[i].y - lo[i].y; if (w < best && i < 30) { best = w; at = i; } } return at < 0 ? .5f : .36f + at * .01f + .005f;
            }
            static Vector3 Closest(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 ab = b - a, ac = c - a, ap = p - a; float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap); if (d1 <= 0 && d2 <= 0) return a; var bp = p - b; float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp); if (d3 >= 0 && d4 <= d3) return b;
                float vc = d1 * d4 - d3 * d2; if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3)); var cp = p - c; float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp); if (d6 >= 0 && d5 <= d6) return c;
                float vb = d5 * d2 - d1 * d6; if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6)); float va = d3 * d6 - d5 * d4; if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
                float k = 1 / (va + vb + vc); return a + ab * (vb * k) + ac * (vc * k);
            }
        }
        string note = "";
        /// <summary>
        /// Taken in to the body: what stands off further than it should comes most of the way back, folds and all, and the
        /// sleeve's let down to the wrist. How far off, in metres, the body of it, the sleeve and the cuff should sit; and how much of the spare's kept.
        /// </summary>
        void Fit(float body, float sleeve, float cuff, float spare, bool full = true)
        {
            var skin = Skin.Of(female); var used = new HashSet<int>(tri).ToList(); float end = used.Max(i => Arm(p[i])), wrist = skin.Wrist(Arm), more = full ? Mathf.Clamp(wrist + .034f - end, -.03f, .09f) /* to the root of the thumb, as a sleeve hangs with the arm down */ : 0; Vector2 a0 = female ? new Vector2(.165f, 1.555f) : new Vector2(.195f, 1.525f), b0 = female ? new Vector2(.61f, 1.21f) : new Vector2(.595f, 1.215f), dir = (b0 - a0).normalized;
            Vector3Int K(int i) => Vector3Int.RoundToInt(p[i] * 20000); var key = used.ToDictionary(i => i, K); var pts = key.Values.Distinct().ToDictionary(k => k, k => (Vector3)k / 20000f); var near = pts.Keys.ToDictionary(k => k, k => new HashSet<Vector3Int>()); for (int i = 0; i < tri.Count; i++) { var x = key[tri[i]]; var y = key[tri[i % 3 == 2 ? i - 2 : i + 1]]; if (x != y) { near[x].Add(y); near[y].Add(x); } }
            foreach (var k in pts.Keys.ToList()) { var v = pts[k]; float t = Arm(v); if (t > .12f) { float s = more * Mathf.SmoothStep(0, 1, (t - .12f) / (end - .12f)); v.x += Mathf.Sign(v.x) * dir.x * s; v.z += dir.y * s; pts[k] = v; } }
            float Want(Vector3 v) { float t = Arm(v); float on = Mathf.SmoothStep(0, 1, (t + .02f) / .08f), w = Mathf.Lerp(body + Mathf.Lerp(.004f, .026f, Mathf.InverseLerp(-.02f, .07f, v.y)) * Mathf.SmoothStep(0, 1, (1.13f - v.z) / .10f) /* over the seat of the trousers; not at the sides, where the hands hang */, Mathf.Lerp(sleeve, cuff, Mathf.Clamp01((t - .10f) / Mathf.Max(end + more - .12f, .05f))), on); return w; }
            var move = new Dictionary<Vector3Int, Vector3>(); float before = 0, after = 0;
            foreach (var kv in pts) { float d = skin.Over(kv.Value, out var up, out var at), want = Want(kv.Value); before += d; move[kv.Key] = d > want ? Vector3.ClampMagnitude((at - kv.Value).normalized * (d - want) * (1 - spare), .06f) : Vector3.zero; }
            for (int pass = 0; pass < 8; pass++) { var next = new Dictionary<Vector3Int, Vector3>(); foreach (var kv in move) { var sum = Vector3.zero; foreach (var q in near[kv.Key]) sum += move[q]; next[kv.Key] = near[kv.Key].Count > 0 ? kv.Value * .4f + sum / near[kv.Key].Count * .6f : kv.Value; } move = next; }
            foreach (var k in pts.Keys.ToList()) { var v = pts[k] + move[k]; for (int pass = 0; pass < 2; pass++) { float d = skin.Over(v, out var up), least = Want(v) * Mathf.Lerp(.6f, 1, Mathf.InverseLerp(1.13f, 1.05f, v.z)); if (d < least) v += up * (least - d); } after += skin.Over(v, out _); pts[k] = v; }
            foreach (int i in used) p[i] = pts[key[i]]; Normals(v => true); note += $"; taken in from {before / pts.Count * 1000:0} to {after / pts.Count * 1000:0} mm off the body, sleeve {more * 1000:+0;-0} mm to the wrist at {wrist:0.000}";
        }
        /// <summary>Over the shoulders it lies just so far off the skin, no more and no less: what's worn on top of a shirt.</summary>
        void Lie(float off, Ring edge, float rim)
        {
            var skin = Skin.Of(female); foreach (int i in new HashSet<int>(tri)) { var v = p[i]; float on = Mathf.SmoothStep(0, 1, (v.z - 1.34f) / .08f); if (on <= 0) continue; float d = skin.Over(v, out var up, out var at); p[i] = Vector3.Lerp(v, at + (d > .002f ? (v - at).normalized : up) * off * Mathf.Lerp(rim, 1, Near(v, edge)), on); }
            // Right by the neck it lies closer, or the corner stands up when the arm comes down.
            float Near(Vector3 v, Ring r) { var (a, q) = Polar(v); return Mathf.SmoothStep(0, 1, (q - r.At(a)).magnitude / .05f); } Normals(v => v.z > 1.30f);
        }
        /// <summary>Nowhere nearer the skin than that.</summary>
        void Proud(float least)
        {
            var skin = Skin.Of(female); int n = 0; foreach (int i in new HashSet<int>(tri)) for (int pass = 0; pass < 2; pass++) { float d = skin.Over(p[i], out var up); if (d < least) { p[i] += up * (least - d); if (pass == 0) n++; } } note += "; " + n + " points brought off the skin";
        }
        /// <summary>No cloth nearer the skin than that: whatever's sunk in or lying on it is brought out, and what's round about with it.</summary>
        void Clear(Func<Vector3, bool> where, float want, HashSet<int> leave, Ring ring)
        {
            var skin = Skin.Of(female); var at = new HashSet<int>(tri).Where(i => where(p[i])).ToList(); int moved = 0; float worst = 9, edge = 9, edgeAt = 0;
            foreach (int i in leave) { float d = skin.Over(p[i], out _); if (d < edge) { edge = d; edgeAt = Polar(p[i]).a * 57.3f; } }
            for (int pass = 0; pass < 3; pass++) foreach (int i in at)
            {
                if (leave.Contains(i)) continue; float d = skin.Over(p[i], out var way); if (pass == 0) worst = Mathf.Min(worst, d);
                // Right by the edge it has only as much room as the edge has.
                var (a, q) = Polar(p[i]); float need = Mathf.Min(want, .004f + (q - ring.At(a)).magnitude * .35f); if (d < need) { p[i] += way * (need - d); if (pass == 0) moved++; }
            }
            note += $"; {skin.said}; {moved} points brought out, the deepest {worst * 1000:0.0} mm; the edge {edge * 1000:0.0} mm at {edgeAt:0}";
        }

        /// <summary>The cloth's own outline at every bearing round the neck, for things to lie on.</summary>
        const int N = 73; List<(Vector2 a, Vector2 b)>[] outline; int[] rimAt;
        void Section(Ring r)
        {
            outline = new List<(Vector2, Vector2)>[N]; rimAt = new int[N]; var used = new HashSet<int>(tri).Where(i => p[i].z > 1.5f && Mathf.Abs(p[i].x) < .25f).ToList();
            for (int k = 0; k < N; k++)
            {
                float a = 2 * Mathf.PI * k / (N - 1); var o = new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0); var side = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); var l = outline[k] = new List<(Vector2, Vector2)>(); var c = new Vector3(0, MID, 0);
                for (int i = 0; i < tri.Count; i += 3)
                {
                    Vector3 x = p[tri[i]] - c, y = p[tri[i + 1]] - c, z = p[tri[i + 2]] - c; if (Mathf.Max(x.z, y.z, z.z) < 1.5f) continue; float dx = Vector3.Dot(x, side), dy = Vector3.Dot(y, side), dz = Vector3.Dot(z, side); if (dx > 0 && dy > 0 && dz > 0 || dx < 0 && dy < 0 && dz < 0) continue;
                    var hit = new List<Vector2>(); void E(Vector3 u, Vector3 v, float du, float dv) { if (du > 0 == dv > 0) return; var q = Vector3.Lerp(u, v, du / (du - dv)); float out_ = Vector3.Dot(q, o); if (out_ > 0) hit.Add(new Vector2(out_, q.z)); } E(x, y, dx, dy); E(y, z, dy, dz); E(z, x, dz, dx); if (hit.Count == 2) l.Add((hit[0], hit[1]));
                }
                var at = Pt(a, r.At(a)); rimAt[k] = used.OrderBy(i => (p[i] - at).sqrMagnitude).First();
            }
        }
        /// <summary>The place on the cloth that far from a point of the ring, down and away from the neck.</summary>
        Vector2 Down(int k, Vector2 from, float far)
        {
            Vector2 best = Vector2.zero; float low = 9; foreach (var (a, b) in outline[k]) { Vector2 d = b - a, m = a - from; float A = d.sqrMagnitude, B = 2 * Vector2.Dot(m, d), C = m.sqrMagnitude - far * far, D = B * B - 4 * A * C; if (A < 1e-12f || D < 0) continue; foreach (int sg in new[] { -1, 1 }) { float t = (-B + sg * Mathf.Sqrt(D)) / (2 * A); if (t < -.02f || t > 1.02f) continue; var q = a + d * t; float s = q.y - q.x * .4f; if (s < low) { low = s; best = q; } } }
            return low < 9 ? best : from + new Vector2(.6f, -.8f) * far;
        }

        /// <summary>Rows of points round the neck made into cloth: each bearing's row runs from the inside of the garment to the outside or the other way, and it's drawn from both sides.</summary>
        void Sheet(int cols, int rows, Func<int, int, Vector3> at, Func<int, int, Vector2> tex, Func<int, int> goes, bool closed)
        {
            int start = p.Count; for (int i = 0; i < cols; i++) for (int k = 0; k < rows; k++) { int g = goes(i); p.Add(at(i, k)); n.Add(Vector3.zero); t.Add(new Vector4(0, 0, 1, 1)); uv.Add(tex(i, k)); w.Add(w[g]); from.Add((g, g, 0)); }
            int I(int i, int k) => start + i * rows + k; var sum = new Vector3[cols * rows];
            for (int i = 0; i + 1 < cols; i++) for (int k = 0; k + 1 < rows; k++) { int a = I(i, k), b = I(i, k + 1), c = I(i + 1, k), d = I(i + 1, k + 1); var q = Vector3.Cross(p[b] - p[a], p[c] - p[a]) + Vector3.Cross(p[d] - p[b], p[c] - p[b]); foreach (int x in new[] { a, b, c, d }) sum[x - start] += q; }
            if (closed) for (int k = 0; k < rows; k++) { var q = sum[k] + sum[(cols - 1) * rows + k]; sum[k] = sum[(cols - 1) * rows + k] = q; }
            for (int i = 0; i < sum.Length; i++) { n[start + i] = sum[i].normalized; int c = i / rows; var along = p[I(Mathf.Min(c + 1, cols - 1), i % rows)] - p[I(Mathf.Max(c - 1, 0), i % rows)]; along = Vector3.ProjectOnPlane(along, n[start + i]).normalized; t[start + i] = new Vector4(along.x, along.y, along.z, 1); }
            int back = p.Count; for (int i = 0; i < sum.Length; i++) { p.Add(p[start + i] - n[start + i] * .0006f); n.Add(-n[start + i]); t.Add(t[start + i]); uv.Add(uv[start + i]); w.Add(w[start + i]); from.Add(from[start + i]); }
            bool outward = Outward; for (int i = 0; i + 1 < cols; i++) for (int k = 0; k + 1 < rows; k++) { int a = I(i, k), b = I(i, k + 1), c = I(i + 1, k), d = I(i + 1, k + 1), o = back - start; if (outward) { tri.AddRange(new[] { a, b, c, b, d, c }); tri.AddRange(new[] { a + o, c + o, b + o, b + o, c + o, d + o }); } else { tri.AddRange(new[] { a, c, b, b, c, d }); tri.AddRange(new[] { a + o, b + o, c + o, b + o, d + o, c + o }); } }
        }
        /// <summary>The strip of the pattern at its right edge that sewn-on neck pieces are cut from.</summary>
        static Vector2 Strip(float across, float along) => new Vector2(.892f + .075f * across, Mathf.Lerp(.30f, .62f, along));

        /// <summary>Just cut away round the neck, that far out, and lower at the front by so much.</summary>
        void Round(Ring r, float front) => Cut(v => { var (a, q) = Polar(v); var o = r.At(a); return v.z < 1.40f ? -1 : q.y - o.y + front * (1 + Mathf.Cos(a)) / 2 - (q.x - o.x); });

        /// <summary>A ribbed band round the neck: from the edge of the cloth up to the skin, thick, and turned in at the top.</summary>
        void Band(Ring outer, Ring inner, float thick)
        {
            const int M = 8; Neckline(outer);
            Sheet(N, M, (i, k) =>
            {
                float a = 2 * Mathf.PI * i / (N - 1); Vector2 o = outer.At(a), u = inner.At(a), d = (u - o).normalized, up = new Vector2(-d.y, d.x); if (up.x < 0) up = -up;
                var q = k switch { 0 => o - d * .005f - up * .0025f, 1 => o - d * .001f + up * thick * .5f, 2 => Vector2.Lerp(o, u, .3f) + up * thick, 3 => Vector2.Lerp(o, u, .75f) + up * thick, 4 => u + d * thick * .4f + up * thick * .6f, 5 => u + d * thick * .4f - up * thick * .3f, 6 => u - up * thick, _ => Vector2.Lerp(o, u, .3f) - up * thick * 1.6f }; return Pt(a, q);
            }, (i, k) => Strip(k / (M - 1f), i / (N - 1f)), i => rimAt[i], true);
        }

        static float Bell(float a, float hard) => Mathf.Pow(Mathf.Clamp01((1 - Mathf.Cos(a)) / 2), hard); // nought at the throat, one at the nape
        /// <summary>How far out the neck itself comes at that bearing and height, so nothing round it is drawn inside it.</summary>
        float[] Throat(float up, float room)
        {
            var skin = Skin.Of(female); var o = new float[N]; for (int k = 0; k < N; k++) { float a = 2 * Mathf.PI * k / (N - 1), r = .035f; while (r < .115f && skin.Over(Pt(a, new Vector2(r, up)), out _) < room) r += .002f; o[k] = r < .115f ? r : 0; }
            var s = new float[N]; for (int k = 0; k < N; k++) { float sum = 0; for (int j = -3; j <= 3; j++) sum += o[((k + j) % (N - 1) + (N - 1)) % (N - 1)]; s[k] = Mathf.Max(sum / 7, o[k]); } return s;
        }

        /// <summary>A zip-up collar standing round the neck: two layers with something in them, rolled over at the top, meeting at the zip.</summary>
        void Stand(Ring r, float high, float thick)
        {
            Neckline(r); const int M = 11; Vector2 Top(float a) => r.At(a) + new Vector2(.002f, high * (1 - .20f * Mathf.Pow(Mathf.Clamp01(Mathf.Cos(a)), 2)));
            var at = new[] { 0f, .35f, .7f, 1f }.Select(h => (h, Throat(r.s.y + high * h, .004f))).ToArray();
            float In(int i, float h) { int k = h < .35f ? 0 : h < .7f ? 1 : 2; return Mathf.Lerp(at[k].Item2[i], at[k + 1].Item2[i], Mathf.InverseLerp(at[k].h, at[k + 1].h, h)); }
            Sheet(N, M, (i, k) =>
            {
                float a = 2 * Mathf.PI * i / (N - 1); Vector2 o = r.At(a), t = Top(a), way = new Vector2(1, 0); float h = k switch { 0 => 0, 1 => .06f, 2 => .3f, 3 => .6f, 4 => .88f, 5 => 1.02f, 6 => 1.02f, 7 => .88f, 8 => .55f, 9 => .2f, _ => -.12f };
                var c = Vector2.LerpUnclamped(o, t, h); float want = In(i, Mathf.Clamp01(h)) + thick * .5f; if (c.x < want && h > .1f) c.x = Mathf.Lerp(c.x, want, Mathf.InverseLerp(.1f, .3f, h));
                float side = k == 0 ? .15f : k < 5 ? .5f + .35f * Mathf.Sin(h * Mathf.PI) : k == 5 ? .28f : k == 6 ? -.28f : -.5f; var q = c + way * thick * side; if (k == 0) q.y -= .004f; return Pt(a, q);
            }, (i, k) => Strip(k / (M - 1f), i / (N - 1f)), i => rimAt[i], true);
        }

        /// <summary>The part of the pattern hoods are cut from: the empty corner at its top right, at the same scale as the rest.</summary>
        static Vector2 Corner(float across, float along) => new Vector2(Mathf.Lerp(.888f, .997f, across), Mathf.Lerp(.64f, .995f, along));
        /// <summary>A hood, down: up off the neckline, over a soft edge, and hanging in a bag between the shoulders. At the throat its two ends cross.</summary>
        void Hood(Ring r, float bag)
        {
            Neckline(r); const int M = 19, LIP = 6, END = 15; var room = Throat(r.s.y + .015f, .006f);
            Sheet(N, M, (i, k) =>
            {
                float a = 2 * Mathf.PI * i / (N - 1), B = Bell(a, 1.5f), P = Bell(a, 5), F = Bell(a + Mathf.PI, 6); Vector2 o = r.At(a); float fold = Mathf.Sin(a * 5 + .6f) * .6f + Mathf.Sin(a * 9 - 1.1f) * .4f;
                var lip = o + new Vector2(-.004f + .026f * B, .013f + .028f * B - .012f * F); lip.x = Mathf.Max(lip.x, room[i] - .002f + .004f * B); if (k < LIP) { float s = k / (LIP - 1f); var q = Vector2.Lerp(o + new Vector2(-.001f, -.006f), lip, s); q.x -= .006f * B * Mathf.Sin(s * Mathf.PI); return Pt(a, q); }
                float len = .017f + .010f * F + bag * (.72f * B + .28f * P); int c = i; Vector2 end = Down(c, o, len) + new Vector2(.45f, .9f).normalized * .003f;
                if (k <= END)
                {
                    float u = (k - LIP + 1f) / (END - LIP + 1f); var top = lip + new Vector2(.003f + .013f * B, .002f + .001f * B); float round = Mathf.Sin(Mathf.Min(1, u * 1.08f) * Mathf.PI); var q = Vector2.Lerp(top, end, Mathf.SmoothStep(0, 1, u) * .5f + u * .5f); q += new Vector2(.80f, .60f) * ((.0025f + .040f * B) * Mathf.Pow(Mathf.Max(0, round), .7f) + fold * .0045f * B * Mathf.Sin(u * Mathf.PI));
                    var lie = Down(c, o, Mathf.Clamp((q - o).magnitude, .004f, len)); if (u > .3f && q.y < lie.y + .003f) q.y = lie.y + .003f; return Pt(a, q);
                }
                float v = (k - END) / (M - 1f - END); return Pt(a, Vector2.Lerp(end, Down(c, o, len * .55f), v) + new Vector2(.45f, .9f).normalized * .0015f); // tucked back under itself
            }, (i, k) => Corner(k / (M - 1f), i / (N - 1f)), i => rimAt[i], true);
        }

        /// <summary>A neckline left as it is, but laid on the skin; and the rest of it kept off.</summary>
        void Seat(float off, float want)
        {
            var many = new Dictionary<(Vector3Int, Vector3Int), int>(); Vector3Int K(int i) => Vector3Int.RoundToInt(p[i] * 20000); int Cmp(Vector3Int a, Vector3Int b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y != b.y ? a.y.CompareTo(b.y) : a.z.CompareTo(b.z);
            for (int i = 0; i < tri.Count; i++) { var a = K(tri[i]); var b = K(tri[i % 3 == 2 ? i - 2 : i + 1]); var key = Cmp(a, b) < 0 ? (a, b) : (b, a); many.TryGetValue(key, out int c); many[key] = c + 1; }
            var edge = new HashSet<Vector3Int>(many.Where(x => x.Value == 1).SelectMany(x => new[] { x.Key.Item1, x.Key.Item2 })); var used = new HashSet<int>(tri).Where(i => p[i].z > 1.30f).ToList(); var rim = new HashSet<int>(used.Where(i => edge.Contains(K(i)) && Mathf.Abs(p[i].x) < .135f && p[i].z > 1.42f)); if (rim.Count < 8) throw new Exception("no neck to seat: " + rim.Count);
            var skin = Skin.Of(female); var by = rim.Select(i => { float d = skin.Over(p[i], out var way); return (at: p[i], d: way * (off - d)); }).ToList(); var to = new Dictionary<int, Vector3>(); float most = by.Max(x => x.d.magnitude);
            foreach (int i in used) { float near = by.Min(x => (x.at - p[i]).magnitude); if (near > .07f) continue; var sum = Vector3.zero; float all = 0; foreach (var x in by) { float k = Mathf.Exp(-((x.at - p[i]).sqrMagnitude - near * near) / .0002f); sum += x.d * k; all += k; } to[i] = p[i] + sum / all * (1 - Mathf.SmoothStep(0, 1, near / .07f)); }
            foreach (var kv in to) p[kv.Key] = kv.Value; int moved = 0; float worst = 9;
            for (int pass = 0; pass < 3; pass++) foreach (int i in used) { if (rim.Contains(i) || Mathf.Abs(p[i].x) > .28f || p[i].z < 1.38f) continue; float d = skin.Over(p[i], out var way); if (pass == 0) worst = Mathf.Min(worst, d); if (d < want) { p[i] += way * (want - d); if (pass == 0) moved++; } }
            Normals(v => v.z > 1.38f); note += $"; {rim.Count} points of neckline seated, the furthest from {most * 1000:0.0} mm; {moved} brought out, the deepest {worst * 1000:0.0} mm";
        }

        /// <summary>A shirt's collar: a stand up off the neckline, and a leaf folded over it and down onto the shoulders, open at the front with a point either side.</summary>
        void Collar(Ring r, float stand, float fall, float point, float gap)
        {
            Neckline(r); const int ROWS = 15, INNER = 5; float last = N - 1;
            float A(int i) => Mathf.Lerp(gap, 2 * Mathf.PI - gap, i / last); float Front(float a) => Mathf.Pow(Mathf.Clamp01(Mathf.Cos(a)), 2.2f); int Col(float a) => Mathf.Clamp(Mathf.RoundToInt(a / (2 * Mathf.PI) * (N - 1)), 0, N - 1);
            // The stand is lower at the front than round the back, as they're cut.
            Vector2 Top(float a) => r.At(a) + new Vector2(-.004f - .003f * Front(a), stand * (1 - .22f * Front(a)));
            Sheet(N, ROWS, (i, k) =>
            {
                float a = A(i); if (k < INNER) a = Mathf.Lerp(Mathf.Lerp(-.012f, 2 * Mathf.PI + .012f, i / last), a, Mathf.Pow(k / (INNER - 1f), 3)); /* the stand is done up at the bottom, whatever the leaf does */ Vector2 q0 = r.At(a), top = Top(a); if (k < INNER) { float s = k / (INNER - 1f); return Pt(a, Vector2.Lerp(q0 + new Vector2(-.0015f, -.007f), top, s) + new Vector2(.0022f * Mathf.Sin(s * Mathf.PI), 0)); }
                // Over the fold, then down to where it lies: the ends are cut on a slant, so the points reach out and forward.
                float f = Front(a), len = fall + point * f, u = Mathf.Clamp01((k - INNER) / (ROWS - 1f - INNER)); float swing = (a < Mathf.PI ? 1 : -1) * f * .20f, b = a + swing * u; int c = Col(b); var cloth = Down(c, r.At(b), len * (1 - .0f)); var fold = Top(b) + new Vector2(.0045f, .0005f); if (k == INNER) return Pt(a, top + new Vector2(.0018f, .0022f));
                var end = cloth + new Vector2(.45f, .9f).normalized * .0045f; var q = Vector2.Lerp(fold, end, u); q += new Vector2(.75f, .65f) * (.005f * Mathf.Sin(u * Mathf.PI)); // it rolls, it isn't creased flat
                var lie = Down(c, r.At(b), Mathf.Max(.004f, (q - r.At(b)).magnitude)); if (u > .25f && q.y < lie.y + .0045f && (q - r.At(b)).magnitude < len + .02f) q.y = lie.y + .0045f; return Pt(b, q);
            }, (i, k) => Strip(k / (ROWS - 1f), i / last), i => rimAt[Col(A(i))], false);
        }
        /// <summary>Whether this mesh's triangles, by the right-hand rule, face the way its normals do.</summary>
        bool Outward { get { int yes = 0; for (int i = 0; i < 300 && i + 2 < tri.Count; i += 3) if (Vector3.Dot(Vector3.Cross(p[tri[i + 1]] - p[tri[i]], p[tri[i + 2]] - p[tri[i]]), n[tri[i]]) > 0) yes++; return yes > 50; } }

        /// <summary>A gathered ankle let out: from <paramref name="top"/> down the leg keeps its width and drops to <paramref name="hem"/>.</summary>
        void Open(float top, float hem)
        {
            float lo = p.Min(v => v.z); var used = new HashSet<int>(tri);
            foreach (int side in new[] { -1, 1 })
            {
                var leg = used.Where(i => p[i].x * side > 0 && p[i].z < top + .10f).ToList(); Vector2 C(float z, float h) { var l = leg.Where(i => Mathf.Abs(p[i].z - z) < h).ToList(); return l.Count == 0 ? Vector2.zero : new Vector2(l.Average(i => p[i].x), l.Average(i => p[i].y)); }
                Vector2 c1 = C(top + .03f, .03f); float r1 = leg.Where(i => Mathf.Abs(p[i].z - top - .03f) < .03f).Average(i => (new Vector2(p[i].x, p[i].y) - c1).magnitude);
                var was = leg.ToDictionary(i => i, i => p[i]);
                foreach (int i in leg)
                {
                    var v = was[i]; if (v.z > top) continue; float k = (top - v.z) / (top - lo); var b = leg.Where(j => Mathf.Abs(was[j].z - v.z) < .015f).ToList(); var c = new Vector2(b.Average(j => was[j].x), b.Average(j => was[j].y)); float r = b.Average(j => (new Vector2(was[j].x, was[j].y) - c).magnitude);
                    var q = new Vector2(v.x, v.y) - c; float now = q.magnitude, want = Mathf.Lerp(now, now * Mathf.Max(1, r1 * .97f / Mathf.Max(r, .01f)), Mathf.SmoothStep(0, 1, k * 3)); want = Mathf.Lerp(want, r1 * .97f, Mathf.Clamp01(k * 1.5f) * .95f); q = q.normalized * want;
                    p[i] = new Vector3(c.x + q.x, c.y + q.y, Mathf.Lerp(top, hem, k));
                }
            }
            Normals(v => v.z < top + .02f);
        }
        /// <summary>
        /// Fitted under what's worn over it, between two heights: nowhere wider than the narrowest of them there, less a margin, and (for a
        /// shoe) gone altogether once it's well up inside. Each leg by itself, or the hips all as one. Goes by the real cloth, direction by direction. A shoe's instep, well out in front of the leg, is left be; so is the front of the hips.
        /// </summary>
        void Within(string[] over, float lo, float hi, float margin, bool legs, float cut, string skin = null)
        {
            const int N = 32; const float H = .012f; int rows = Mathf.CeilToInt((hi - lo) / H) + 1; var used = new HashSet<int>(tri).ToList();
            foreach (int side in legs ? new[] { -1, 1 } : new[] { 0 })
            {
                bool Mine(Vector3 v) => side == 0 || v.x * side > 0; var pts = new List<(Vector3 v, int g)>();
                for (int g = 0; g < over.Length; g++)
                {
                    var a = ClothesMaker.Find<SlotDataAsset>(over[g]); if (a == null) throw new Exception("no " + over[g]); var m = a.meshData; var q = m.submeshes[a.subMeshIndex].GetBaseTriangles();
                    for (int i = 0; i < q.Length; i += 3) { Vector3 x = m.vertices[q[i]], y = m.vertices[q[i + 1]], z = m.vertices[q[i + 2]]; if (!Mine((x + y + z) / 3) || Mathf.Min(x.z, y.z, z.z) > hi || Mathf.Max(x.z, y.z, z.z) < lo || !legs && Mathf.Abs(x.x) > .26f) continue; for (int b = 0; b <= 4; b++) for (int c = 0; b + c <= 4; c++) pts.Add(((x * b + y * c + z * (4 - b - c)) / 4, g)); }
                }
                var mid = new Vector2((pts.Min(o => o.v.x) + pts.Max(o => o.v.x)) / 2, (pts.Min(o => o.v.y) + pts.Max(o => o.v.y)) / 2); if (legs) { var up = pts.Where(o => o.v.z > hi - .05f).ToList(); mid = new Vector2(up.Average(o => o.v.x), up.Average(o => o.v.y)); }
                int Way(Vector3 v) => ((int)Mathf.Floor((Mathf.Atan2(v.x - mid.x, -(v.y - mid.y)) / (2 * Mathf.PI) + 1) * N)) % N; float Out(Vector3 v) => (new Vector2(v.x, v.y) - mid).magnitude;
                // The hem's height each way round (the highest of them), and how wide it is inside at each height (the narrowest).
                var hem = new float[over.Length, N]; var r = new float[over.Length, N, rows]; for (int k = 0; k < N; k++) { for (int g = 0; g < over.Length; g++) { hem[g, k] = 9; for (int j = 0; j < rows; j++) r[g, k, j] = 9; } }
                foreach (var (v, g) in pts) { int k = Way(v), j = Mathf.Clamp(Mathf.RoundToInt((v.z - lo) / H), 0, rows - 1); hem[g, k] = Mathf.Min(hem[g, k], v.z); r[g, k, j] = Mathf.Min(r[g, k, j], Out(v)); }
                float One(int g, int k) { float h = hem[g, k]; return h > 8 ? Mathf.Min(hem[g, (k + 1) % N], hem[g, (k + N - 1) % N]) : h; } float Hem(int k) { float most = lo; for (int g = 0; g < over.Length; g++) { float h = One(g, k); if (h < 8) most = Mathf.Max(most, h); } return most; }
                float R(int g, int k, float z) { float least = 9; for (int dk = -1; dk <= 1; dk++) for (int dj = -1; dj <= 1; dj++) { int j = Mathf.RoundToInt((z - lo) / H) + dj; if (j >= 0 && j < rows) least = Mathf.Min(least, r[g, (k + dk + N) % N, j]); } return least; }
                // Nor any further in than the foot it goes on: the skin would be out through the shoe.
                const int M = 64; const float L = .004f; var foot = new float[M, Mathf.CeilToInt((hi - lo) / L) + 1]; int Turn(Vector3 v) => ((int)Mathf.Floor((Mathf.Atan2(v.x - mid.x, -(v.y - mid.y)) / (2 * Mathf.PI) + 1) * M)) % M; int High(float z) => Mathf.Clamp(Mathf.RoundToInt((z - lo) / L), 0, foot.GetLength(1) - 1);
                if (skin != null)
                {
                    var m = ClothesMaker.Find<SlotDataAsset>(skin).meshData; var q = m.submeshes[0].GetBaseTriangles();
                    for (int i = 0; i < q.Length; i += 3) { Vector3 x = m.vertices[q[i]], y = m.vertices[q[i + 1]], z = m.vertices[q[i + 2]]; if (!Mine((x + y + z) / 3) || Mathf.Min(x.z, y.z, z.z) > hi || Mathf.Max(x.z, y.z, z.z) < lo) continue; for (int b = 0; b <= 6; b++) for (int c = 0; b + c <= 6; c++) { var v = (x * b + y * c + z * (6 - b - c)) / 6; if (v.z >= lo && v.z <= hi) foot[Turn(v), High(v.z)] = Mathf.Max(foot[Turn(v), High(v.z)], Out(v)); } }
                }
                foreach (int i in used) for (int g = 0; g < over.Length; g++) { var v = p[i]; if (!Mine(v) || v.z < lo || v.z > hi) continue; int k = Way(v); float h = One(g, k); if (h > 8) continue; float z = Mathf.Max(v.z, h), most = R(g, k, z) - margin, now = Out(v); if (skin != null && foot[Turn(v), High(v.z)] > 0) most = Mathf.Max(most, foot[Turn(v), High(v.z)] + .002f); if (most > 8 || most < .01f || now <= most) continue; float c = Mathf.SmoothStep(0, 1, (v.z - (h - .012f)) / .016f); c *= legs ? 1 - Mathf.SmoothStep(0, 1, (now - most - .018f - .016f * Mathf.Clamp01((mid.y - v.y) / Mathf.Max(now, .01f)) /* further in at the front, where the laces are */) / .03f) : Mathf.SmoothStep(0, 1, (v.y - mid.y) / .04f); if (c <= 0) continue; float s = Mathf.Lerp(now, most, c) / now; p[i] = new Vector3(mid.x + (v.x - mid.x) * s, mid.y + (v.y - mid.y) * s, v.z); }
                if (cut > 0) { var c0 = Enumerable.Range(0, N).Select(Hem).ToArray(); Cut(v => { if (!Mine(v) || v.z < lo) return -1; float a = (Mathf.Atan2(v.x - mid.x, -(v.y - mid.y)) / (2 * Mathf.PI) + 1) * N - .5f; int k = (int)Mathf.Floor(a); float inside = 9; for (int g = 0; g < over.Length; g++) inside = Mathf.Min(inside, R(g, k % N, Mathf.Max(v.z, One(g, k % N) > 8 ? v.z : One(g, k % N)))); return Mathf.Min(v.z - Mathf.Lerp(c0[k % N], c0[(k + 1) % N], a - k) - cut, inside > 8 ? 1 : inside + .010f - Out(v)); }); used = new HashSet<int>(tri).ToList(); }
            }
            Normals(v => v.z > lo && v.z < hi);
        }
        /// <summary>The top of a shoe drawn in round the ankle, from nothing at <paramref name="from"/> up to no wider than <paramref name="wide"/>.</summary>
        void Under(float from, float to, float wide)
        {
            var used = new HashSet<int>(tri); float top = used.Max(i => p[i].z);
            foreach (int side in new[] { -1, 1 })
            {
                var foot = used.Where(i => p[i].x * side > 0).ToList(); var neck = foot.Where(i => p[i].z > top - .02f).ToList(); var c = new Vector2(neck.Average(i => p[i].x), neck.Average(i => p[i].y));
                foreach (int i in foot) { var v = p[i]; if (v.z <= from) continue; float k = Mathf.SmoothStep(0, 1, (v.z - from) / (to - from)); var q = new Vector2(v.x, v.y) - c; float r = q.magnitude; if (r < 1e-5f) continue; float want = Mathf.Min(r, Mathf.Lerp(Mathf.Max(r, wide), wide, k)); q *= want / r; p[i] = new Vector3(c.x + q.x, c.y + q.y, v.z); }
            }
            Normals(v => v.z > from - .01f);
        }
        /// <summary>Taken in against the body over a height, so what's worn over it stays outside.</summary>
        void In(float from, float to, float by) { var at = Enumerable.Range(0, p.Count).Select(i => p[i] - new Vector3(n[i].x, n[i].y, 0) * by * Mathf.SmoothStep(0, 1, (p[i].z - from) / (to - from))).ToList(); for (int i = 0; i < at.Count; i++) p[i] = at[i]; }
        void Normals(Func<Vector3, bool> where)
        {
            var sum = new Dictionary<Vector3Int, Vector3>(); Vector3Int K(int i) => Vector3Int.RoundToInt(p[i] * 5000); float s = Outward ? 1 : -1;
            for (int i = 0; i < tri.Count; i += 3) { var c = s * Vector3.Cross(p[tri[i + 1]] - p[tri[i]], p[tri[i + 2]] - p[tri[i]]); for (int k = 0; k < 3; k++) { var key = K(tri[i + k]); sum.TryGetValue(key, out var o); sum[key] = o + c; } }
            for (int i = 0; i < p.Count; i++) if (where(p[i]) && sum.TryGetValue(K(i), out var c) && c.sqrMagnitude > 1e-14f) n[i] = c.normalized;
        }

        /// <summary>Points nothing uses any more dropped, and everything written into the slot.</summary>
        void Into(SlotDataAsset a)
        {
            var m = a.meshData; var used = tri.Distinct().OrderBy(i => i).ToArray(); var to = new Dictionary<int, int>(); for (int i = 0; i < used.Length; i++) to[used[i]] = i; int was = m.vertices.Length; T[] Pick<T>(IList<T> l) => used.Select(i => l[i]).ToArray();
            m.vertices = Pick(p); m.normals = Pick(n); m.tangents = Pick(t); m.uv = Pick(uv); m.uv2 = m.uv3 = m.uv4 = null; m.colors32 = null; m.boneWeights = null; m.vertexCount = used.Length;
            m.ManagedBonesPerVertex = used.Select(i => (byte)w[i].Length).ToArray(); m.ManagedBoneWeights = used.SelectMany(i => w[i]).ToArray();
            if (m.blendShapes != null) foreach (var b in m.blendShapes) foreach (var f in b.frames)
            {
                Vector3[] Re(Vector3[] d) { if (d == null || d.Length != was) return null; Vector3 At(int i) => i < was ? d[i] : Vector3.Lerp(At(from[i].a), At(from[i].b), from[i].k); return used.Select(At).ToArray(); }
                f.deltaVertices = Re(f.deltaVertices); f.deltaNormals = Re(f.deltaNormals); f.deltaTangents = Re(f.deltaTangents);
            }
            m.submeshes = new[] { new SubMeshTriangles(tri.Select(i => to[i]).ToArray()) }; m.subMeshCount = 1; a.subMeshIndex = 0; m.SlotName = a.slotName;
        }

        static readonly string[] LEGS = { "hg_cut_jeans_slot", "hg_cut_open_slot", "male_sportpants_grey_slot" }, HERLEGS = { "hg_cut_jeans_f_slot", "sportwear_pants_granit_slot" }, TOPS = { "male_jacket_hive_slot", "male_hoodie_grey_slot" };
        /// <summary>name, the slot it's cut from, a woman's, and what's done to it.</summary>
        static readonly (string name, string from, bool female, Action<Tailor> work)[] List =
        {
            ("hg_cut_low", "male_jacket_hive_slot", false, s => { s.Fit(.016f, .012f, .006f, .42f); s.Stand(HIS.By(.008f, .002f), .046f, .005f); }),
            ("hg_cut_low_f", "jacket_hive.001_slot", true, s => { s.Fit(.016f, .012f, .006f, .42f); s.Stand(HERS.By(.008f, .002f), .042f, .005f); }),
            ("hg_cut_tall", "male_jacket_hive_slot", false, s => { s.Fit(.020f, .015f, .009f, .50f); s.Stand(HIS.By(.014f, .003f), .058f, .010f); }), ("hg_cut_tall_f", "jacket_hive.001_slot", true, s => { s.Fit(.020f, .015f, .009f, .50f); s.Stand(HERS.By(.014f, .003f), .054f, .010f); }),
            ("hg_cut_hood", "male_jacket_hive_slot", false, s => { s.Fit(.018f, .013f, .005f, .45f); s.Hood(HIS.By(.012f, -.004f), .150f); }), ("hg_cut_hood_f", "jacket_hive.001_slot", true, s => { s.Fit(.018f, .013f, .005f, .45f); s.Hood(HERS.By(.012f, -.004f), .135f); }),
            ("hg_cut_tee", "male_tshirt_white_slot", false, s => s.Seat(.0015f, .004f)), ("hg_cut_tee_f", "tshirt_turquoise_slot", true, s => s.Seat(.0015f, .004f)),
            ("hg_cut_vest", "male_tanktop_yellow_slot", false, s => s.Seat(.0015f, .005f)), ("hg_cut_vest_f", "tanktop_yellow_slot", true, s => s.Seat(.0015f, .005f)),
            ("hg_cut_crew", "male_jacket_hive_slot", false, s => { s.Fit(.014f, .010f, .004f, .38f); s.Band(HIS.By(.017f, -.012f), HIS, .0035f); }), ("hg_cut_crew_f", "jacket_hive.001_slot", true, s => { s.Fit(.014f, .010f, .004f, .38f); s.Band(HERS.By(.016f, -.012f), HERS, .0032f); }),
            ("hg_cut_crew_thin", "male_jacket_hive_slot", false, s => { s.Fit(.014f, .010f, .004f, .38f); s.Band(HIS.By(.017f, -.012f), HIS, .0035f); }), ("hg_cut_crew_thin_f", "jacket_hive.001_slot", true, s => { s.Fit(.014f, .010f, .004f, .38f); s.Band(HERS.By(.016f, -.012f), HERS, .0032f); }),
            ("hg_cut_collar", "male_jacket_hive_slot", false, s => { s.Fit(.013f, .010f, .005f, .36f); s.Collar(HIS.By(.003f, .002f), .034f, .050f, .024f, .06f); }), ("hg_cut_collar_f", "jacket_hive.001_slot", true, s => { s.Fit(.013f, .010f, .005f, .36f); s.Collar(HERS.By(.003f, .002f), .030f, .044f, .022f, .07f); }),
            ("hg_cut_short", "male_jacket_hive_slot", false, s => { s.Fit(.012f, .014f, .014f, .36f, false); s.Sleeve(.19f); s.Collar(HIS.By(.004f, 0), .028f, .044f, .020f, .12f); }), ("hg_cut_short_f", "jacket_hive.001_slot", true, s => { s.Fit(.012f, .014f, .014f, .36f, false); s.Sleeve(.17f); s.Collar(HERS.By(.004f, 0), .025f, .038f, .018f, .13f); }),
            ("hg_cut_armour", "male_jacket_hive_slot", false, s => { s.Fit(.020f, .02f, .02f, .5f, false); s.Lie(.024f, HIS.By(.040f, -.026f), .05f); s.Round(HIS.By(.040f, -.026f), .020f); s.Armhole(-.006f); s.Cut(v => 1.075f - v.z); }), ("hg_cut_armour_f", "jacket_hive.001_slot", true, s => { s.Fit(.020f, .02f, .02f, .5f, false); s.Lie(.024f, HERS.By(.038f, -.026f), .05f); s.Round(HERS.By(.038f, -.026f), .020f); s.Armhole(-.006f); s.Cut(v => 1.185f - v.z); }),
            ("hg_cut_tabard", "male_jacket_hive_slot", false, s => { s.Fit(.023f, .02f, .02f, .55f, false); s.Lie(.027f, HIS.By(.030f, -.022f), .3f); s.Round(HIS.By(.030f, -.022f), 0); s.Cut(v => v.y < .01f ? v.z - 1.50f - Mathf.Abs(v.x) * 2.0f : -1); s.Armhole(.012f); }), ("hg_cut_tabard_f", "jacket_hive.001_slot", true, s => { s.Fit(.023f, .02f, .02f, .55f, false); s.Lie(.027f, HERS.By(.030f, -.022f), .3f); s.Round(HERS.By(.030f, -.022f), 0); s.Cut(v => v.y < .01f ? v.z - 1.52f - Mathf.Abs(v.x) * 2.0f : -1); s.Armhole(.012f); }),
            ("hg_hair_receding", "Hair_LeftPart_slot", false, s => s.Thin(c => Back(c, -.058f, -.018f, .35f))),
            ("hg_hair_thinning", "Hair_VeryShort_slot", false, s => s.Thin(c => Back(c, -.034f, .012f, .8f) * (c.z > 1.93f ? .6f : 1))),
            ("hg_hair_horseshoe", "Hair_VeryShort_slot", false, s => s.Thin(c => { float top = Mathf.Lerp(1.902f, 1.918f, Up(.06f, .12f, c.y)); return Up(top + .012f, top - .008f, c.z) * Up(-.034f, -.02f, c.y); })),
            ("hg_cut_open", "male_sportpants_alt_black_slot", false, s => s.Open(.36f, .045f)),
            // Jeans and chinos are cut from scratch (Source~/clothes/pattern.py, sewn in by CutMaker); these only make the slots for it to fill.
            ("hg_cut_jeans", "male_sportpants_alt_black_slot", false, s => s.Open(.36f, .045f)), ("hg_cut_jeans_f", "sportwear_pants_granit_slot", true, s => { }),
            ("hg_cut_chinos", "male_sportpants_alt_black_slot", false, s => s.Open(.36f, .045f)), ("hg_cut_chinos_f", "sportwear_pants_granit_slot", true, s => { }),
            // Shoes as they are under a trouser leg, and shorts as they are under a jacket: drawn in where they're covered.
            ("hg_cut_shoe_in", "male_shoe_low_white.001_slot", false, s => s.Within(LEGS, .03f, .32f, .006f, true, .03f)), ("hg_cut_shoe_in_f", "shoe_low_white_slot", true, s => s.Within(HERLEGS, .03f, .32f, .006f, true, .03f, "UMA30_Body_UDIM1004_slot")),
            ("hg_cut_boot_in", "male_shoes_tall_slot", false, s => s.Within(LEGS, .03f, .32f, .006f, true, .03f)), ("hg_cut_boot_in_f", "shoes_tall_white_slot", true, s => s.Within(HERLEGS, .03f, .32f, .006f, true, .03f, "UMA30_Body_UDIM1004_slot")),
            ("hg_cut_shorts", "male_shorts_white_slot", false, s => { s.Within(TOPS, .80f, 1.16f, .006f, false, 0); s.Proud(.0065f); }),
        };
        // ------------------------------------------------------------------ hair
        /// <summary>Hair is thousands of loose locks: each stays or goes whole, by how thick it still grows where it stands.</summary>
        void Thin(Func<Vector3, float> thick)
        {
            var at = Enumerable.Range(0, p.Count).ToArray(); int Find(int i) { while (at[i] != i) i = at[i] = at[at[i]]; return i; } var same = new Dictionary<Vector3Int, int>();
            foreach (int i in new HashSet<int>(tri)) { var k = Vector3Int.RoundToInt(p[i] * 20000); if (same.TryGetValue(k, out int o)) at[Find(i)] = Find(o); else same[k] = i; }
            for (int i = 0; i < tri.Count; i += 3) { at[Find(tri[i])] = Find(tri[i + 1]); at[Find(tri[i + 1])] = Find(tri[i + 2]); }
            var sum = new Dictionary<int, (Vector3 s, int n)>(); foreach (int i in new HashSet<int>(tri)) { int r = Find(i); sum.TryGetValue(r, out var q); sum[r] = (q.s + p[i], q.n + 1); }
            var stay = new HashSet<int>(); foreach (var kv in sum) { var c = kv.Value.s / kv.Value.n; double roll = Math.Abs(Math.Sin(c.x * 9187.3 + c.y * 5231.7 + c.z * 7717.1) * 43758.5453) % 1; if (roll < thick(c)) stay.Add(kv.Key); }
            var keep = new List<int>(); for (int i = 0; i < tri.Count; i += 3) if (stay.Contains(Find(tri[i]))) { keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); } tri = keep; note += $"; {stay.Count} of {sum.Count} locks left";
        }
        static float Up(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// <summary>Gone back at the temples first, the middle of the front holding out longest, and wearing thin at the crown.</summary>
        static float Back(Vector3 c, float middle, float temple, float crown)
        {
            float x = Mathf.Abs(c.x), line = Mathf.Lerp(middle, temple, Up(.012f, .055f, x)), k = c.z > 1.878f ? Up(line - .006f, line + .016f, c.y) : 1; float d = new Vector2(c.x, c.y - .055f).magnitude; return k * (c.z > 1.94f ? 1 - crown * Up(.062f, .028f, d) : 1);
        }

        /// <summary>Where the neck comes up out of the shoulders, on the cut itself.</summary>
        static readonly Ring HIS = new Ring(.066f, 1.656f, .067f, 1.700f, .081f, 1.722f), HERS = new Ring(.052f, 1.668f, .057f, 1.702f, .083f, 1.722f);
        static float M(Vector3 v) => v.z - 1.690f - (v.y - .02f) * .42f;
        static float W(Vector3 v) => v.z - 1.705f - (v.y - .02f) * .42f;
        /// <summary>No sleeve: cut in a curve from the point of the shoulder to under the arm.</summary>
        void Armhole(float wide = 0) => Cut(v => Mathf.Abs(v.x) - wide - (female ? .138f + Mathf.Max(0, 1.50f - v.z) * 1.15f : .160f + Mathf.Max(0, 1.44f - v.z) * 1.15f));
        void Sleeve(float at) => Cut(v => Arm(v) - at);

        /// <summary>Every cut, or only those whose name has <paramref name="only"/> in it.</summary>
        public static string Make(string dir, string only = null)
        {
            var said = new List<string>(); Skin.Forget();
            foreach (var (name, src, f, work) in List)
            {
                if (only != null && !name.Contains(only)) continue;
                try
                {
                    var was = ClothesMaker.Find<SlotDataAsset>(src); if (was == null) { said.Add(name + ": no " + src); continue; } var path = dir + name + "_slot.asset"; var made = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(path); bool fresh = made == null;
                    if (fresh) made = UnityEngine.Object.Instantiate(was); else EditorUtility.CopySerialized(was, made); made.name = name + "_slot"; made._oldSlotName = name + "_slot";
                    var s = new Tailor(made.meshData, made.subMeshIndex, f); int before = s.tri.Count / 3; work(s); s.Into(made); if (fresh) AssetDatabase.CreateAsset(made, path); else EditorUtility.SetDirty(made);
                    UMAAssetIndexer.Instance.EvilAddAsset(typeof(SlotDataAsset), made); said.Add($"{name} {before}->{s.tri.Count / 3} triangles, {made.meshData.vertexCount} points{s.note}");
                }
                catch (Exception e) { said.Add(name + ": " + e.Message + " " + e.StackTrace?.Split('\n')[0]); }
            }
            AssetDatabase.SaveAssets(); return string.Join("\n", said);
        }
    }
}
