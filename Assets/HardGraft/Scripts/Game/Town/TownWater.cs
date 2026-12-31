using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The water itself, over the ground's own flat sheet of it (TownGround): the river and its docks, the canal, the burn and the ponds
    /// (Resources/World/waters.txt, from Tools/Town/land.py), each with a bed under it to look down on, walls that go green and wet at the tide line,
    /// and what's been thrown in. The canal's locks too. <see cref="Look"/> says what water there is at a place, for whoever asks (Floating.WaterAt). Drawn at its true height.
    /// </summary>
    public sealed partial class TownWater : IWorldLayer, ITrueHeight
    {
        public string Name => "town water"; public int Order => 13; public float Radius => 380; public void Unload(RectInt cell) { }
        struct Pond { public Vector2 at; public float rx, rz, turn, y; }
        struct Lock { public Vector2 a, b; public float up, low; }
        static List<Pond> ponds; static List<Lock> locks;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { ponds = null; locks = null; soaked.Clear(); Shader.SetGlobalFloat(Own, 0); }
        static void Load()
        {
            if (ponds != null) return; ponds = new List<Pond>(); locks = new List<Lock>(); var t = Resources.Load<TextAsset>("World/waters"); if (t == null) return;
            foreach (var line in t.text.Split('\n')) { var f = line.Trim().Split(' '); if (f.Length < 7 || f[0] == "#") continue; float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture); if (f[0] == "pond") ponds.Add(new Pond { at = new Vector2(N(1), N(2)), rx = N(3), rz = N(4), turn = N(5), y = N(6) }); else if (f[0] == "lock") locks.Add(new Lock { a = new Vector2(N(1), N(2)), b = new Vector2(N(3), N(4)), up = N(5), low = N(6) }); }
        }

        /// <summary>Is this in or beside a pond?</summary>
        public static bool ByPond(Vector2 at, float within) { Load(); foreach (var p in ponds) if ((p.at - at).magnitude < Mathf.Max(p.rx, p.rz) * 1.2f + within) return true; return false; }
        public static bool ByPond(Vector2 at) { Load(); foreach (var p in ponds) { var d = at - p.at; float s = Mathf.Sin(p.turn * Mathf.Deg2Rad), c = Mathf.Cos(p.turn * Mathf.Deg2Rad), u = (d.x * c + d.y * s) / (p.rx * 1.18f), v = (d.y * c - d.x * s) / (p.rz * 1.18f); if (u * u + v * v < 1) return true; } return false; }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            Load(); foreach (var p in ponds) if (Cells.Owns(cell, new Vector3(p.at.x, 0, p.at.y))) { Still(p, parent); yield return null; Bottom(p, parent); yield return null; }
            foreach (var l in locks) { var m = (l.a + l.b) / 2; if (Cells.Owns(cell, new Vector3(m.x, 0, m.y))) { Chamber(l, parent); yield return null; } }
            var run = Running(cell, parent); while (run.MoveNext()) yield return run.Current;
        }

        /// <summary>Is there pond here, and how high does it stand? For squares the pond's own mesh doesn't belong to.</summary>
        public static bool InPond(Vector2 at, out float y)
        {
            Load(); y = 0; foreach (var p in ponds)
            {
                var d = at - p.at; if (d.sqrMagnitude > 1.7f * Mathf.Max(p.rx, p.rz) * Mathf.Max(p.rx, p.rz)) continue; float a0 = p.turn * Mathf.Deg2Rad, s = Mathf.Sin(a0), c = Mathf.Cos(a0), u = (d.x * c + d.y * s) / p.rx, v = (d.y * c - d.x * s) / p.rz, a = Mathf.Atan2(v, u), seed = p.at.x * 0.13f, w = 1 + 0.07f * Mathf.Sin(a * 3 + seed) + 0.045f * Mathf.Sin(a * 5 + seed * 2.3f);
                if (u * u + v * v < w * w * 1.02f) { y = p.y - 0.30f; return true; }
            }
            return false;
        }
        static void Still(Pond p, Transform parent)
        {
            // Its edge wanders, so it doesn't look stamped out.
            var pen = new MeshPen(); pen.Begin(new Vector3(p.at.x, 0, p.at.y)); const int N = 56; float a0 = p.turn * Mathf.Deg2Rad; bool wild = p.at.x < -1000 || p.at.x > 1280; float seed = p.at.x * 0.13f;
            Vector3 Edge(float a, float out_) { float w = 1 + 0.07f * Mathf.Sin(a * 3 + seed) + 0.045f * Mathf.Sin(a * 5 + seed * 2.3f), u = Mathf.Cos(a) * p.rx * w * out_, v = Mathf.Sin(a) * p.rz * w * out_; return new Vector3(p.at.x + u * Mathf.Cos(a0) - v * Mathf.Sin(a0), 0, p.at.y + u * Mathf.Sin(a0) + v * Mathf.Cos(a0)); }
            float y = p.y - 0.30f, wide = Mathf.Min(p.rx, p.rz); var sheet = new Sheet(new Vector3(p.at.x, 0, p.at.y));
            // Rings from the middle out, so the swell has something to bend; how far in from the edge each point is comes from how deep it is there.
            const int R = 7; sheet.Water(new Vector3(p.at.x, y, p.at.y), wide, 0.008f, 0.45f, Vector2.zero);
            for (int k = 1; k <= R; k++) for (int i = 0; i < N; i++) { float r = 1.04f * k / R; var q = Edge(i * Mathf.PI * 2 / N, r); float deep = y - Land.At(q.x, q.z); sheet.Water(new Vector3(q.x, y, q.z), Mathf.Clamp(deep * 2.5f, 0, Mathf.Max(0, 1.04f - r) * wide + 0.02f), 0.008f, 0.45f, Vector2.zero); }
            for (int i = 0; i < N; i++) { int o = (i + 1) % N; sheet.Tri(0, 1 + o, 1 + i); for (int k = 0; k < R - 1; k++) { int q = 1 + k * N; sheet.Tri(q + i, q + o, q + N + o); sheet.Tri(q + i, q + N + o, q + N + i); } }
            Cover.GroundLog.Note("pond", sheet.origin, TownMaterials.Water, sheet.v, sheet.tri); sheet.Finish("pond water", TownMaterials.Water, parent);
            if (!wild)
            {
                // A park's pond has a kerb of worn stone round it.
                var stone = TownMaterials.Get("Concrete"); for (int i = 0; i < N; i++) { var q0 = Edge(i * Mathf.PI * 2 / N, 1.05f); var q1 = Edge((i + 1) * Mathf.PI * 2 / N, 1.05f); var d = q1 - q0; float top = Mathf.Max(Land.At(q0.x, q0.z), p.y - 0.12f) + 0.05f; var to = new Vector3(p.at.x - q0.x, 0, p.at.y - q0.z).normalized; Wall(pen, Damp, q0 + to * 0.235f, q1 + to * 0.235f, y - 0.4f, y - 0.4f, y + 0.07f, y + 0.07f, to, i); pen.Box(stone, new Vector3((q0.x + q1.x) / 2, y - 0.4f, (q0.z + q1.z) / 2), d.normalized, d.magnitude + 0.03f, top - y + 0.4f, 0.42f, i); }
            }
            // What grows in it and round it is Cover/CoverMap.cs, Waterside.
            Done(pen.Finish("pond", parent, ShadowCastingMode.On));
            // You stop at the edge.
            for (int i = 0; i < N; i += 2) { var q0 = Edge(i * Mathf.PI * 2 / N, 1.0f); var q1 = Edge((i + 2) * Mathf.PI * 2 / N, 1.0f); Solid(parent, (q0 + q1) / 2 + Vector3.up * p.y, q1 - q0, 0.3f); }
        }

        static void Solid(Transform parent, Vector3 at, Vector3 along, float thick) { var go = new GameObject("water's edge"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at + Vector3.up * 0.9f, Quaternion.LookRotation(along)); go.AddComponent<BoxCollider>().size = new Vector3(thick, 2.4f, along.magnitude + 0.1f); }
        static void Done(GameObject go) { if (go != null && go.TryGetComponent<OwnMesh>(out var o)) o.draped = true; }

        /// <summary>A lock: the chamber standing full between stone sides, two pairs of gates with their balance beams, paddle gear and wing walls at the tail.</summary>
        static void Chamber(Lock l, Transform parent)
        {
            var pen = new MeshPen(); var c = (l.a + l.b) / 2; pen.Begin(new Vector3(c.x, 0, c.y)); var u2 = (l.b - l.a).normalized; var u = new Vector3(u2.x, 0, u2.y); var s = new Vector3(-u.z, 0, u.x); float len = (l.b - l.a).magnitude + 7; const float half = 2.35f, outer = 5.7f;
            var m = new Vector3(c.x, 0, c.y); var stone = TownMaterials.Stone; var cope = TownMaterials.Get("Concrete"); var oak = TownMaterials.Get("BoardsDark"); var white = TownMaterials.Get("White"); var iron = TownMaterials.Get("DarkIron"); float top = l.up + 0.06f, foot = l.low - 2f;
            foreach (int k in new[] { -1, 1 }) { pen.Box(stone, m + s * (k * (half + outer) / 2) + Vector3.up * foot, u, len, top - 0.18f - foot, outer - half); pen.Box(cope, m + s * (k * (half + outer) / 2) + Vector3.up * (top - 0.18f), u, len + 0.1f, 0.18f, outer - half + 0.12f); }
            float wet = l.up - 0.75f; Vector3 V(float a, float b, float y) => m + u * a + s * b + Vector3.up * y;
            // The chamber's own sheet lies level over the canal's, which falls away under it from one pound to the next.
            var full = new Sheet(new Vector3(c.x, 0, c.y)); const int across = 4, along = 12; float x0 = -len / 2 - 0.4f, x1 = len / 2 - 1.2f;
            for (int i = 0; i <= along; i++) for (int k = 0; k <= across; k++) { float b = Mathf.Lerp(-half - 0.02f, half + 0.02f, k / (float)across); full.Water(V(Mathf.Lerp(x0, x1, i / (float)along), b, wet + 0.012f), Mathf.Max(0, half - Mathf.Abs(b)), 0, 0.9f, Vector2.zero); }
            for (int i = 0; i < along; i++) for (int k = 0; k < across; k++) { int q = i * (across + 1) + k; full.Up(q, q + across + 1, q + across + 2, q + 1); }
            Cover.GroundLog.Note("lock", full.origin, TownMaterials.Water, full.v, full.tri); full.Finish("lock water", TownMaterials.Water, parent);
            foreach (int k in new[] { -1, 1 }) { var to = s * -k; Wall(pen, Weedy, V(x0, k * (half - 0.02f), 0), V(x1, k * (half - 0.02f), 0), wet - 0.6f, wet - 0.6f, wet + 0.10f, wet + 0.10f, to, 0); Wall(pen, Damp, V(x0, k * (half - 0.015f), 0), V(x1, k * (half - 0.015f), 0), wet + 0.10f, wet + 0.10f, wet + 0.34f, wet + 0.34f, to, 0); }
            foreach (int end in new[] { -1, 1 })
            {
                // Each pair meets in a point, upstream.
                float x = end * (len / 2 - 1.2f), low = end < 0 ? wet - 1.4f : foot + 0.4f, lean = 0.9f;
                foreach (int k in new[] { -1, 1 })
                {
                    var hinge = V(x, k * half, 0); var tip = V(x - lean, 0, 0); var d = (tip - hinge); float w = d.magnitude; d /= w; var mid = (hinge + tip) / 2;
                    pen.Box(oak, mid + Vector3.up * low, d, w, top + 0.12f - low, 0.14f); for (float y = Mathf.Max(low + 0.3f, wet - 0.6f); y < top; y += 0.62f) pen.Box(iron, mid + Vector3.up * y, d, w - 0.05f, 0.07f, 0.17f);
                    // The balance beam: black, its end white, over the lockside.
                    var beam = hinge - d * 1.55f + Vector3.up * (top + 0.75f); pen.Box(oak, beam, d, 4.0f, 0.26f, 0.26f); pen.Box(white, hinge - d * 3.3f + Vector3.up * (top + 0.745f), d, 0.55f, 0.27f, 0.27f); pen.Box(oak, hinge + Vector3.up * top, d, 0.22f, 0.8f, 0.22f);
                    pen.Box(white, mid + Vector3.up * (top + 0.95f), d, w, 0.05f, 0.05f); foreach (float t in new[] { 0.1f, 0.9f }) pen.Box(white, Vector3.Lerp(hinge, tip, t) + Vector3.up * (top + 0.1f), d, 0.05f, 0.88f, 0.05f);
                    var post = V(x + end * 0.4f, k * (half + 1.0f), top); pen.Box(iron, post, u, 0.24f, 0.95f, 0.2f); pen.Lathe(white, post + Vector3.up * 0.95f, 10, 0.05f, 0, 0.05f, 0.35f, 0, 0.35f);
                }
            }
            foreach (float a in new[] { -len * 0.22f, len * 0.2f }) foreach (int k in new[] { -1, 1 }) pen.Lathe(iron, V(a, k * (half + 0.45f), top), 12, 0.13f, 0, 0.11f, 0.30f, 0.16f, 0.36f, 0.14f, 0.44f, 0, 0.46f);
            // Wing walls past the tail gates: they open out to the canal's full width and come down with the bank.
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 last = V(len / 2 - 0.1f, k * (half + 0.3f), 0); const int n = 12;
                for (int i = 1; i <= n; i++)
                {
                    float x = len / 2 + i * 1.6f, off = Mathf.Lerp(half + 0.3f, 5.15f, Mathf.SmoothStep(0, 1, i / 4f)); var next = V(x, k * off, 0); var d = next - last; float w = d.magnitude; d /= w; var mid = (last + next) / 2; var back = mid + s * (k * 1.6f);
                    float up = Mathf.Clamp(Mathf.Max(Land.At(back.x, back.z), Land.At(mid.x, mid.z)) + 0.12f, l.low + 0.1f, top); pen.Box(stone, mid + Vector3.up * foot, d, w + 0.12f, up - 0.16f - foot, 0.55f); pen.Box(cope, mid + Vector3.up * (up - 0.16f), d, w + 0.14f, 0.16f, 0.68f); last = next;
                }
            }
            Done(pen.Finish("lock", parent, ShadowCastingMode.On));
            foreach (int k in new[] { -1, 1 }) Solid(parent, V(0, k * half, l.up), u * len, 0.25f);
        }

        // ------------------------------------------------------------------------------------------ what water there is, where
        /// <summary>The water at one place: metres in from its edge (less than 0: on land), how high it stands when it's still, its bed, how high the swell runs, how murky it is, and which way it flows (metres a second).</summary>
        public struct Stretch { public float shore, level, bed, sway, murk; public Vector2 flow; public bool river, canal, burn; public float quay; }   // quay: 1 where the wall goes straight down
        public const float Deepest = 2.05f;   // the far-off town's ground lies 3 m down (TownHorizon.Deep): the bed has to stay above it
        static readonly int Own = Shader.PropertyToID("_HGWaterOwn");
        const float Lip = 0.35f;   // how far the sheet runs on in under the banks

        static float Ease(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        /// <summary>Metres from the river's edge, less than 0 in it.</summary>
        static float River(TownData d, Vector2 p)
        {
            if (p.y > -480) return 1e9f; bool c = false; float e = 1e9f; var q = d.river;
            for (int i = 0, j = q.Length - 1; i < q.Length; j = i++) { if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) c = !c; e = Mathf.Min(e, TownData.SegDist(p, q[j], q[i], out _)); }
            return c ? -e : e;
        }
        static float Nearest(Vector2[] line, Vector2 p, out Vector2 at, out Vector2 way)
        {
            float best = 1e9f; at = p; way = Vector2.zero; for (int i = 1; i < line.Length; i++) { float r = TownData.SegDist(p, line[i - 1], line[i], out float t); if (r < best) { best = r; way = line[i] - line[i - 1]; at = line[i - 1] + way * Mathf.Clamp01(t); } }
            way = way.normalized; return best;
        }
        /// <summary>The running water, whatever crosses over it. Ponds and locks aside: <see cref="Look"/> knows those too.</summary>
        static Stretch At(TownData d, Vector2 p)
        {
            float fr = River(d, p), fc = Nearest(d.canal, p, out var cc, out _) - 5f, fb = Nearest(d.burn, p, out var cb, out var down) - 2.2f, w = Mathf.Min(fr, Mathf.Min(fc, fb)); var o = new Stretch { shore = -w }; if (w > 60) return o;
            o.river = fr < 0 || (fr <= fc && fr <= fb); o.canal = !o.river && fc <= fb; o.burn = !o.river && !o.canal; o.level = TownGround.WaterY + (o.river ? 0 : o.canal ? Land.Water(cc.x, cc.y) : Land.At(cb.x, cb.y));
            // Uneven on purpose: silt lies in banks, and the burn has pools.
            float slow = Mathf.PerlinNoise(p.x * 0.11f + 900, p.y * 0.11f + 900) - 0.5f, quick = Mathf.PerlinNoise(p.x * 0.53f + 400, p.y * 0.53f + 400) - 0.5f, deep = -1;
            if (o.river) o.quay = Ease(430, 470, p.x) * (1 - Ease(960, 1000, p.x));
            if (fr < 0 || o.river) { float x = Mathf.Max(0, -fr); deep = Mathf.Lerp(Mathf.Lerp(-0.12f, 1.95f, Ease(0, 13, x + slow * 5)), Mathf.Lerp(1.35f, 2f, Ease(0, 9, x)), o.quay) + (slow * 0.35f + quick * 0.10f) * Ease(0, 3, x); }
            if (fc < 0 || o.canal) { float x = Mathf.Max(0, -fc); deep = Mathf.Max(deep, Mathf.Lerp(0.42f, 1.35f, Ease(0, 2.4f, x)) + (slow * 0.30f + quick * 0.12f) * Ease(0, 1, x)); }
            if (fb < 0 || o.burn) { float x = Mathf.Max(0, -fb); deep = Mathf.Max(deep, Mathf.Lerp(-0.17f, 0.34f, Ease(0, 1.3f, x)) + (slow * 0.40f + quick * 0.16f) * Ease(0, 1, x)); }
            o.bed = o.level - Mathf.Min(deep, Deepest); float open = Ease(0, 12, -fr);
            o.sway = o.river ? 0.07f * Mathf.Lerp(0.25f, 1, open) : o.canal ? 0.008f : 0; o.murk = o.river ? 1 : o.canal ? 0.85f : 0.22f; o.flow = o.river ? new Vector2(0.30f * open, 0) : o.burn ? down * 0.75f : Vector2.zero; return o;
        }

        /// <summary>In a lock: 1 on its water, -1 on the stone round it, 0 neither.</summary>
        static int InLock(Vector2 p, out float level)
        {
            Load(); level = 0; foreach (var l in locks)
            {
                var v = l.b - l.a; float len = v.magnitude; v /= len; var o = p - (l.a + l.b) / 2; float along = Vector2.Dot(o, v), off = Mathf.Abs(o.x * v.y - o.y * v.x); len += 7; if (along < -len / 2 - 0.4f || along > len / 2 - 1.2f || off > 5.7f) continue;
                level = l.up - 0.75f + 0.012f; return off < 2.35f ? 1 : -1;
            }
            return 0;
        }

        /// <summary>What water is here (river, docks, canal, lock, burn or pond)? False on land. Cheap, and allocates nothing: ask as often as you like.</summary>
        public static bool Look(Vector2 p, out Stretch w)
        {
            w = default; var d = TownData.Load(); if (d == null || p.x < -1600 || p.x > 1600 || p.y < -845 || p.y > 1000) return false;
            if (InPond(p, out float y)) { w.level = y; w.bed = Land.At(p.x, p.y) + 0.05f; w.sway = 0.008f; w.murk = 0.45f; w.shore = (y - w.bed) * 2.5f; return w.shore > 0; }
            w = At(d, p); if (w.shore <= 0) return false; if (!w.canal) return true;
            int k = InLock(p, out float full); if (k < 0) return false; if (k > 0) { w.level = full; w.sway = 0; } return true;
        }

        // ------------------------------------------------------------------------------------------ drawing
        /// <summary>A mesh with its corners shared: the water (how far in, how it moves), or a bed under it.</summary>
        sealed class Sheet
        {
            public readonly Vector3 origin; public readonly List<Vector3> v = new List<Vector3>(); public readonly List<int> tri = new List<int>(); readonly List<Vector4> lap = new List<Vector4>(), tan = new List<Vector4>(); readonly List<Vector2> run = new List<Vector2>(), uv = new List<Vector2>(); readonly List<Vector3> n = new List<Vector3>();
            public Sheet(Vector3 origin) { this.origin = origin; }
            public int Water(Vector3 at, float shore, float sway, float murk, Vector2 flow) { v.Add(at - origin); lap.Add(new Vector4(1, shore, sway, murk)); run.Add(flow); return v.Count - 1; }
            /// <summary>A corner part way from one to another.</summary>
            public int Between(int a, int b, float t) { v.Add(Vector3.Lerp(v[a], v[b], t)); lap.Add(Vector4.Lerp(lap[a], lap[b], t)); run.Add(Vector2.Lerp(run[a], run[b], t)); return v.Count - 1; }
            public int Bed(Vector3 at, Vector3 normal) { v.Add(at - origin); n.Add(normal); tan.Add(new Vector4(1, 0, 0, -1)); uv.Add(new Vector2(at.x, at.z)); return v.Count - 1; }
            public void Tri(int a, int b, int c) { tri.Add(a); tri.Add(b); tri.Add(c); }
            /// <summary>Four corners, clockwise from above.</summary>
            public void Up(int a, int b, int c, int e) { Tri(a, b, c); Tri(a, c, e); }
            public void Finish(string name, Material m, Transform parent)
            {
                if (tri.Count == 0) return; var mesh = new UnityEngine.Mesh { name = name }; mesh.SetVertices(v); if (lap.Count > 0) { mesh.SetUVs(1, lap); mesh.SetUVs(2, run); } else { mesh.SetNormals(n); mesh.SetTangents(tan); mesh.SetUVs(0, uv); }
                mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); if (lap.Count > 0) { var b = mesh.bounds; b.Expand(new Vector3(0, 0.4f, 0)); mesh.bounds = b; Shader.SetGlobalFloat(Own, 1); } mesh.UploadMeshData(true);
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = origin; go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true;
                var own = go.AddComponent<OwnMesh>(); own.mesh = mesh; own.draped = true;
            }
        }

        static readonly Dictionary<string, Material> soaked = new Dictionary<string, Material>();
        /// <summary>One of the town's materials after years in or by the water: darker, greener, and shining wet.</summary>
        static Material Soak(string of, string name, Color c, float shine)
        {
            if (soaked.TryGetValue(name, out var m) && m != null) return m; m = new Material(TownMaterials.Get(of)) { name = name, hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true };
            foreach (string k in new[] { "_BaseColor", "_SecondColor" }) if (m.HasProperty(k)) m.SetColor(k, m.GetColor(k) * c); if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", shine); return soaked[name] = m;
        }
        static Material Weedy => Soak("Stone", "wet stone, weedy", new Color(0.27f, 0.32f, 0.18f), 0.58f); static Material Damp => Soak("Stone", "wet stone", new Color(0.47f, 0.46f, 0.40f), 0.62f);
        static Material Silt => Soak("Soil", "wet silt", new Color(0.70f, 0.62f, 0.44f), 0.42f); static Material Stones => Soak("Gravel", "wet gravel", new Color(0.56f, 0.52f, 0.40f), 0.50f);
        static Material Leaf => StreetKit.Colour(new Color(0.10f, 0.15f, 0.045f), 0.35f); static Material Rubber => StreetKit.Colour(new Color(0.04f, 0.04f, 0.038f), 0.30f); static Material Rope => StreetKit.Colour(new Color(0.34f, 0.29f, 0.19f), 0.10f);

        /// <summary>An upright face over the line from a to b, from one height to another at each end, facing <paramref name="toward"/>.</summary>
        static void Wall(MeshPen pen, Material m, Vector3 a, Vector3 b, float a0, float b0, float a1, float b1, Vector3 toward, float u)
        {
            Vector3 p = new Vector3(a.x, a0, a.z), q = new Vector3(b.x, b0, b.z), q1 = new Vector3(b.x, b1, b.z), p1 = new Vector3(a.x, a1, a.z); if ((q - p).sqrMagnitude < 1e-5f || a1 <= a0 || b1 <= b0) return;
            if (Vector3.Dot(Vector3.Cross(p1 - p, q - p), toward) < 0) { (p, q) = (q, p); (p1, q1) = (q1, p1); u = -u - (q - p).magnitude; } pen.Face(m, p, q, q1, p1, u, 0);
        }

        // ---- the cell being drawn: a corner every 2 m
        const int Side = Cells.Size / 2, Row = Side + 1; readonly Stretch[] here = new Stretch[Row * Row]; readonly float[] edge = new float[Row * Row]; readonly int[] put = new int[Row * Row], cut = new int[8]; readonly float[] fine = new float[9]; readonly Vector2[] cross = new Vector2[4];

        /// <summary>Metres from the nearest road or path that carries over the water here.</summary>
        static float Road(TownData d, RectInt cell, Vector2 p) { float e = 1e9f; foreach (int i in d.segsNear.In(cell)) { ref var g = ref d.segs[i]; e = Mathf.Min(e, TownData.SegDist(p, g.a, g.b, out _) - d.streets[g.street].Half); } foreach (int i in d.nodesNear.In(cell)) if (d.nodes[i].kind == TownData.Node.TurningHead) e = Mathf.Min(e, (p - d.nodes[i].p).magnitude - TownGround.HeadR - 1.8f); return e; }
        /// <summary>Less than 0 where there's open water.</summary>
        static float Open(TownData d, RectInt cell, Vector2 p) => Mathf.Max(-At(d, p).shore, -Road(d, cell, p));

        IEnumerator Running(RectInt cell, Transform parent)
        {
            var d = TownData.Load(); if (d == null || At(d, cell.center).shore < -47) yield break; bool any = false; int burns = 0, wets = 0;
            for (int j = 0; j < Row; j++) { for (int i = 0; i < Row; i++) { int o = j * Row + i; var p = new Vector2(cell.xMin + i * 2, cell.yMin + j * 2); here[o] = At(d, p); float f = edge[o] = Mathf.Max(-here[o].shore, -Road(d, cell, p)); if (f >= Lip) continue; any = true; wets++; if (here[o].burn) burns++; } if ((j & 3) == 3) yield return null; }
            if (!any) yield break; var at = new Vector3(cell.xMin, 0, cell.yMin); Vector3 P(int o, float y) => new Vector3(at.x + o % Row * 2, y, at.z + o / Row * 2);

            // The surface, run on a little way in under the banks so there's never a gap to see down.
            var top = new Sheet(at); for (int i = 0; i < put.Length; i++) put[i] = -1;
            int W(int o) { if (put[o] >= 0) return put[o]; var w = here[o]; return put[o] = top.Water(P(o, w.level), Mathf.Max(0, -edge[o]), w.sway, w.murk, w.flow); }
            for (int j = 0; j < Side; j++) for (int i = 0; i < Side; i++)
            {
                int o = j * Row + i, n = 0; if (edge[o] >= Lip && edge[o + 1] >= Lip && edge[o + Row] >= Lip && edge[o + Row + 1] >= Lip) continue;
                for (int k = 0; k < 4; k++)
                {
                    int a = Corner(o, k), b = Corner(o, (k + 1) & 3); bool ia = edge[a] < Lip, ib = edge[b] < Lip; if (ia) cut[n++] = W(a);
                    if (ia != ib) cut[n++] = top.Between(W(a), W(b), (Lip - edge[a]) / (edge[b] - edge[a]));
                }
                for (int k = 2; k < n; k++) top.Tri(cut[0], cut[k - 1], cut[k]);
            }
            top.Finish("water", TownMaterials.Water, parent); yield return null;

            // The bed.
            bool stony = burns * 2 > wets; var bed = new Sheet(at); for (int i = 0; i < put.Length; i++) put[i] = -1;
            int B(int o) { if (put[o] >= 0) return put[o]; int i = o % Row, j = o / Row; float e = here[i < Side ? o + 1 : o].bed - here[i > 0 ? o - 1 : o].bed, n = here[j < Side ? o + Row : o].bed - here[j > 0 ? o - Row : o].bed; return put[o] = bed.Bed(P(o, here[o].bed), new Vector3(-e / (i > 0 && i < Side ? 4 : 2), 1, -n / (j > 0 && j < Side ? 4 : 2)).normalized); }
            for (int j = 0; j < Side; j++) for (int i = 0; i < Side; i++) { int o = j * Row + i; if (Mathf.Min(Mathf.Min(edge[o], edge[o + 1]), Mathf.Min(edge[o + Row], edge[o + Row + 1])) < Lip) bed.Up(B(o), B(o + Row), B(o + Row + 1), B(o + 1)); }
            bed.Finish("water's bed", stony ? Stones : Silt, parent); yield return null;

            // Its walls: down to the bed, weedy where it's always wet, dark as far up as it laps.
            var pen = new MeshPen(); pen.Begin(at);
            for (int j = 0; j < Side; j++)
            {
                bool worked = false; for (int i = 0; i < Side; i++)
                {
                    int o = j * Row + i; float least = Mathf.Min(Mathf.Min(edge[o], edge[o + 1]), Mathf.Min(edge[o + Row], edge[o + Row + 1])), most = Mathf.Max(Mathf.Max(edge[o], edge[o + 1]), Mathf.Max(edge[o + Row], edge[o + Row + 1])); if (least > 1.5f || most < -1.5f) continue; worked = true;
                    var c = new Vector2(at.x + i * 2, at.z + j * 2); for (int b = 0; b < 3; b++) for (int a = 0; a < 3; a++) fine[b * 3 + a] = (a & 1) == 0 && (b & 1) == 0 ? edge[o + a / 2 + b / 2 * Row] : Open(d, cell, c + new Vector2(a, b));
                    for (int b = 0; b < 2; b++) for (int a = 0; a < 2; a++)
                    {
                        int q = b * 3 + a, n = 0; for (int k = 0; k < 4; k++) { int s = Small(q, k), e = Small(q, (k + 1) & 3); float fs = fine[s], fe = fine[e]; if (fs < 0 == fe < 0) continue; cross[n++] = c + Vector2.Lerp(new Vector2(s % 3, s / 3), new Vector2(e % 3, e / 3), fs / (fs - fe)); }
                        var toward = -new Vector3(fine[q + 1] + fine[q + 4] - fine[q] - fine[q + 3], 0, fine[q + 3] + fine[q + 4] - fine[q] - fine[q + 1]).normalized; for (int k = 0; k + 1 < n; k += 2) Bank(pen, d, cross[k], cross[k + 1], toward);
                    }
                }
                if (worked && (j & 1) == 1) yield return null;
            }

            // What lies on the bed and grows out of it.
            for (int j = 0; j < Side; j++)
            {
                for (int i = 0; i < Side; i++)
                {
                    int o = j * Row + i; if (edge[o] > -0.3f) continue; var w = here[o]; uint h = TownBuildings.Hash((cell.xMin / 2 + i) * 7349 + cell.yMin / 2 + j, 611); float r = (h & 1023) / 1023f, s = (h >> 10 & 255) / 255f; var p = P(o, w.bed) + new Vector3((h >> 18 & 63) / 63f - 0.5f, 0, (h >> 24 & 63) / 63f - 0.5f); float deep = w.level - w.bed;
                    if (r < (w.burn ? 0.34f : w.canal ? 0.05f : w.shore < 9 ? 0.13f : 0)) { float size = Mathf.Lerp(0.14f, w.burn ? 0.42f : 0.62f, s * s); Rock(pen, w.burn ? Damp : Weedy, p + Vector3.down * (size * 0.25f), size, h); }
                    else if (r > (w.burn ? 0.90f : w.canal ? 0.84f : w.shore < 6 ? 0.95f : 2) && deep > 0.2f) Weed(pen, p, Mathf.Min(deep * 0.85f, 0.35f + s * 0.6f), w.flow, h);
                }
                if ((j & 7) == 7) yield return null;
            }
            foreach (var step in Thrown(d, cell, parent, pen)) yield return step;
            foreach (var step in Afloat(d, cell, parent, pen)) yield return step;
            pen.Finish("water's edge", parent, ShadowCastingMode.Off);
        }
        /// <summary>A square's corners, clockwise from above.</summary>
        static int Corner(int o, int k) => k switch { 0 => o, 1 => o + Row, 2 => o + Row + 1, _ => o + 1 };
        static int Small(int q, int k) => k switch { 0 => q, 1 => q + 3, 2 => q + 4, _ => q + 1 };

        static void Bank(MeshPen pen, TownData d, Vector2 p, Vector2 q, Vector3 toward)
        {
            if ((p - q).sqrMagnitude < 1e-4f) return; Stretch a = At(d, p), b = At(d, q); float green = a.river ? 0.17f : a.canal ? 0.05f : 0.03f, dark = a.river ? 0.42f : a.canal ? 0.15f : 0.11f;
            // Wetter here, drier there; the same from both sides of a join.
            float Rag(Vector2 at) => (Mathf.PerlinNoise(at.x * 0.7f + 70, at.y * 0.7f + 70) - 0.5f) * dark * 0.7f; float rp = Land.At(p.x, p.y), rq = Land.At(q.x, q.y); Vector3 A = new Vector3(p.x, 0, p.y) + toward * 0.03f, B = new Vector3(q.x, 0, q.y) + toward * 0.03f; float u = Mathf.Abs(q.x - p.x) > Mathf.Abs(q.y - p.y) ? p.x : p.y, ga = a.level + green + Rag(p) * 0.5f, gb = b.level + green + Rag(q) * 0.5f;
            // Where the ground stands higher than the water's own level the ground's wall stops short, and this one makes it up.
            float da = Mathf.Max(Mathf.Min(a.level + dark + Rag(p), rp - 0.05f), rp - 0.78f), db = Mathf.Max(Mathf.Min(b.level + dark + Rag(q), rq - 0.05f), rq - 0.78f); ga = Mathf.Min(ga, da - 0.02f); gb = Mathf.Min(gb, db - 0.02f);
            Wall(pen, Weedy, A, B, Mathf.Min(a.bed, a.level - 0.1f) - 0.3f, Mathf.Min(b.bed, b.level - 0.1f) - 0.3f, ga, gb, toward, u); Wall(pen, Damp, A, B, ga, gb, da, db, toward, u);
            if (a.quay < 0.5f || a.shore > 0.6f || p.y < -700) return;
            // The quay: greenheart fenders to lie against, a ladder every so often, bollards along the top.
            float x0 = Mathf.Min(p.x, q.x), x1 = Mathf.Max(p.x, q.x), rim = Mathf.Min(rp, rq); var along = new Vector3(q.x - p.x, 0, q.y - p.y).normalized; bool Every(float step, float from, out Vector3 at) { float x = Mathf.Ceil((x0 - from) / step) * step + from; at = default; if (x < x0 || x >= x1 || x1 - x0 < 1e-3f) return false; float t = (x - p.x) / (q.x - p.x); at = Vector3.Lerp(A, B, t); return true; }
            var iron = TownMaterials.Get("DarkIron");
            if (Every(6.5f, 1.2f, out var f)) pen.Box(Soak("BoardsDark", "wet timber", new Color(0.55f, 0.53f, 0.44f), 0.45f), new Vector3(f.x, a.level - 1.1f, f.z) + toward * 0.11f, along, 0.26f, rim - 0.04f - a.level + 1.1f, 0.22f);
            if (Every(39f, 4.4f, out var l))
            {
                var foot = new Vector3(l.x, a.level - 1.1f, l.z) + toward * 0.14f; float high = rim - 0.02f - foot.y; foreach (int k in new[] { -1, 1 }) pen.Box(iron, foot + along * (k * 0.21f), along, 0.055f, high, 0.02f);
                for (float y = 0.15f; y < high - 0.08f; y += 0.28f) pen.Box(iron, foot + Vector3.up * y, along, 0.40f, 0.022f, 0.022f);
            }
            if (Every(19.5f, 8f, out var k0)) Bollard(pen, iron, k0 - toward * 0.42f);
        }
        static void Bollard(MeshPen pen, Material iron, Vector3 at) => pen.Lathe(iron, new Vector3(at.x, Land.At(at.x, at.z) - 0.02f, at.z), 16, 0.21f, 0, 0.21f, 0.05f, 0.13f, 0.08f, 0.115f, 0.30f, 0.18f, 0.36f, 0.185f, 0.41f, 0.13f, 0.46f, 0, 0.475f);

        /// <summary>A stone the water has had for a long time: rounded, no two alike.</summary>
        static void Rock(MeshPen pen, Material m, Vector3 at, float size, uint seed)
        {
            const int round = 9, high = 5; float k = (seed & 4095) * 0.37f; var turn = Quaternion.Euler((int)(seed >> 4 & 31) - 15, seed % 360, (int)(seed >> 9 & 31) - 15); var stretch = new Vector3(1, 0.52f + (seed >> 14 & 63) / 63f * 0.3f, 0.7f + (seed >> 20 & 63) / 63f * 0.25f);
            Vector3 Way(int i, int j) { float a = i % round * Mathf.PI * 2 / round, b = (j / (float)high - 0.5f) * Mathf.PI; return new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Sin(a)); }
            Vector3 On(Vector3 w) { float g = 0.80f + 0.42f * Mathf.PerlinNoise(w.x * 1.3f + k + 5, w.z * 1.3f + w.y * 0.9f + 5); return at + turn * Vector3.Scale(w, stretch) * (g * size); }
            Vector3 Face(Vector3 w) => (turn * new Vector3(w.x / stretch.x, w.y / stretch.y, w.z / stretch.z)).normalized;
            for (int j = 0; j < high; j++) for (int i = 0; i < round; i++) { Vector3 a = Way(i, j), b = Way(i + 1, j), c = Way(i + 1, j + 1), e = Way(i, j + 1); pen.Smooth(m, On(a), On(b), On(c), On(e), Face(a), Face(b), Face(c), Face(e), i * 0.4f * size + k, j * 0.6f * size); }
        }

        /// <summary>Weed: a few straps from one root, leaning the way the water goes.</summary>
        static void Weed(MeshPen pen, Vector3 root, float high, Vector2 flow, uint seed)
        {
            var lean = new Vector3(flow.x, 0, flow.y) * 0.9f; for (int k = 0; k < 5; k++)
            {
                float a = k * 1.257f + (seed & 255) * 0.02f, up = high * (0.65f + 0.35f * ((seed >> k * 3 & 7) / 7f)); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var side = new Vector3(-o.z, 0, o.x); Vector3 S(float t) => root + o * (0.05f + 0.20f * t * t * high) + lean * (t * t * high) + Vector3.up * (up * t * (1 - 0.18f * t));
                for (int i = 0; i < 3; i++) { float t0 = i / 3f, t1 = (i + 1) / 3f; Vector3 p = S(t0), q = S(t1), w0 = side * (0.021f * (1 - t0 * 0.35f)), w1 = side * (i == 2 ? 0.003f : 0.021f * (1 - t1 * 0.35f)); pen.Face(Leaf, p - w0, p + w0, q + w1, q - w1); pen.Face(Leaf, p + w0, p - w0, q - w1, q + w1); }
            }
        }

        // ------------------------------------------------------------------------------------------ what's been thrown in, and what floats
        static ModelStock.Model Stock(params string[] roles) { var lib = HGAssetLibrary.Load(); if (lib == null) return null; foreach (string r in roles) { var l = lib.Role(r); if (l.Count > 0) return ModelStock.Get(l[0].id); } return null; }
        static Transform Stand(ModelStock.Model m, Transform parent, Vector3 at, Quaternion turn, Color tint)
        {
            var go = new GameObject(m.id + " (water)"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); ModelStock.Put(m, go.transform, Vector3.zero, 0, Vector3.one, tint, ShadowCastingMode.Off); go.transform.SetPositionAndRotation(at, turn); return go.transform;
        }
        static void Tyre(MeshPen pen, Vector3 at) => pen.Lathe(Rubber, at, 22, 0.20f, 0.025f, 0.275f, 0, 0.305f, 0.03f, 0.31f, 0.095f, 0.305f, 0.16f, 0.275f, 0.19f, 0.20f, 0.165f, 0.19f, 0.095f, 0.20f, 0.025f);

        IEnumerable Thrown(TownData d, RectInt cell, Transform parent, MeshPen pen)
        {
            int left = 3; var slime = new Color(0.52f, 0.54f, 0.40f);
            for (int k = 0; k < 70 && left > 0; k++)
            {
                uint h = TownBuildings.Hash(cell.xMin * 31 + cell.yMin * 17 + k * 7919, 829); int o = (int)(h >> 5 & 31) * Row + (int)(h & 31); var w = here[o]; if (edge[o] > -0.7f || w.shore > 4.2f) continue; var p = P2(cell, o); if (InLock(p, out _) != 0) continue;
                // The canal gets most of it. The odd thing: most stretches have next to nothing.
                left -= w.canal ? 1 : 2; uint what = (h >> 10) % 100; var at = new Vector3(p.x, w.bed, p.y); float yaw = h >> 17 & 255, tip = (int)(h >> 25 & 31) - 16;
                if (what < 34) Tyre(pen, at + Vector3.down * 0.04f);
                else if (what < (w.river ? 38 : 49)) { var m = Stock("prop.trolley"); if (m != null) Stand(m, parent, at + Vector3.up * (0.16f + m.size.x * 0.32f), Quaternion.Euler(tip, yaw * 1.4f, 78 + tip), slime); yield return null; }
                else if (what < 64) { var m = Stock("prop.cone", "prop.traffic_cone"); if (m != null) Stand(m, parent, at + Vector3.up * 0.12f, Quaternion.Euler(74 + tip * 0.4f, yaw * 1.4f, 0), slime); yield return null; }
                else if (what < 74) Rock(pen, Weedy, at, 0.4f, h);
            }
        }
        static Vector2 P2(RectInt cell, int o) => new Vector2(cell.xMin + o % Row * 2, cell.yMin + o / Row * 2);

        // Tied up along the quay and off Riverside Walk: where along the river, and what colour they were painted.
        static readonly (float x, string hull, string trim)[] Cobles = { (-512, "#2f4a63", "#c9c3b2"), (-498, "#6d2f2a", "#c9c3b2"), (546, "#28503f", "#d3cdb9"), (603, "#c4bfae", "#31506b"), (611, "#31506b", "#c9c3b2"), (694, "#7a3a26", "#d3cdb9"), (838, "#3c3f41", "#b9a24a"), (921, "#2f4a63", "#b8432f") };
        static readonly (float x, float off)[] Buoys = { (-540, 19), (-455, 23), (-180, 26), (244, 21), (585, 24), (760, 27), (905, 22) };
        /// <summary>The river's north bank at an x: where it is, and which way it runs (east).</summary>
        static bool Brim(TownData d, float x, out Vector2 at, out Vector2 way)
        {
            for (int i = 1; i < d.river.Length; i++) { Vector2 a = d.river[i - 1], b = d.river[i]; if (b.x <= a.x || x < a.x || x >= b.x) continue; way = (b - a).normalized; at = Vector2.Lerp(a, b, (x - a.x) / (b.x - a.x)); return true; } at = way = Vector2.zero; return false;
        }
        IEnumerable Afloat(TownData d, RectInt cell, Transform parent, MeshPen pen)
        {
            foreach (var c in Cobles)
            {
                if (!Brim(d, c.x, out var e, out var u)) continue; var v = new Vector2(u.y, -u.x); bool quay = At(d, e + v).quay > 0.5f; var p = e + v * (quay ? 1.35f : 9f); if (!Cells.Owns(cell, new Vector3(p.x, 0, p.y))) continue; var w = At(d, p); if (w.shore < 0.8f || w.level - w.bed < 0.35f || Road(d, cell, p) < 4) continue;
                var paint = StreetKit.Hex(c.hull, Color.grey); var boat = Coble(StreetKit.Colour(paint, 0.38f), StreetKit.Colour(StreetKit.Hex(c.trim, Color.white), 0.38f), parent); float yaw = Mathf.Atan2(u.x, u.y) * Mathf.Rad2Deg; var at = new Vector3(p.x, w.level, p.y); boat.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); Floating.Add(boat, 0.22f, 1f);
                // Her painter: ashore to a bollard on the quay, or down to a sinker off the mud.
                var bow = at + new Vector3(u.x, 0, u.y) * 2.35f + Vector3.up * 0.62f; if (quay) { var b = e + u * 4.1f - v * 0.42f; var post = new Vector3(b.x, 0, b.y); Bollard(pen, TownMaterials.Get("DarkIron"), post); Line(pen, bow, new Vector3(b.x, Land.At(b.x, b.y) + 0.30f, b.y), 0.22f); } else Line(pen, bow, bow + new Vector3(u.x, 0, u.y) * 2.6f + Vector3.down * 1.9f, 0.1f);
                yield return null;
            }
            foreach (var b in Buoys)
            {
                if (!Brim(d, b.x, out var e, out var u)) continue; var p = e + new Vector2(u.y, -u.x) * b.off; if (!Cells.Owns(cell, new Vector3(p.x, 0, p.y)) || Road(d, cell, p) < 3) continue; var w = At(d, p); if (w.shore < 5) continue;
                var one = new MeshPen(); one.Begin(Vector3.zero); one.Lathe(StreetKit.Colour(new Color(0.60f, 0.20f, 0.06f), 0.30f), Vector3.zero, 22, 0, 0, 0.17f, 0.04f, 0.29f, 0.13f, 0.345f, 0.27f, 0.345f, 0.36f, 0.29f, 0.50f, 0.17f, 0.60f, 0.06f, 0.63f, 0.05f, 0.66f, 0, 0.66f); one.Lathe(Leaf, Vector3.zero, 22, 0.20f, 0.045f, 0.297f, 0.128f, 0.351f, 0.268f, 0.352f, 0.31f); var iron = TownMaterials.Get("DarkIron");
                foreach (int k in new[] { -1, 1 }) one.Box(iron, new Vector3(k * 0.055f, 0.62f, 0), Vector3.right, 0.022f, 0.13f, 0.022f); one.Box(iron, new Vector3(0, 0.74f, 0), Vector3.right, 0.132f, 0.022f, 0.022f);
                var go = one.Finish("buoy", parent, ShadowCastingMode.On); go.transform.position = new Vector3(p.x, w.level, p.y); Floating.Add(go.transform, 0.27f, 2.2f); yield return null;
            }
            // Bottles and cans, gathered by the wind into a corner of the canal, or along the quay.
            uint h = TownBuildings.Hash(cell.xMin * 13 + cell.yMin * 29, 977); if (h % 100 >= 38) yield break; int many = 2 + (int)(h >> 8 & 3), done = 0; Vector2 first = Vector2.zero;
            for (int k = 0; k < Row * Row && done < many; k++)
            {
                int o = (int)((h + (uint)k * 197) % (uint)(Row * Row)); if (edge[o] > -0.25f || edge[o] < -1.6f || here[o].burn || o % Row == Side || o / Row == Side) continue; var p = P2(cell, o); if (done > 0 && (p - first).sqrMagnitude > 49 || InLock(p, out _) != 0) continue; if (done == 0) first = p;
                uint g = TownBuildings.Hash(o + cell.xMin * 3 + cell.yMin, 983); p += new Vector2((g & 63) / 63f - 0.5f, (g >> 6 & 63) / 63f - 0.5f) * 0.4f; var m = Stock((g >> 12 & 1) == 0 ? "drinks.can" : "litter.bottle", "drinks.bottle", "litter.can"); done++; if (m == null) continue;
                var t = Stand(m, parent, new Vector3(p.x, here[o].level, p.y), Quaternion.Euler(86, g >> 13 & 511, 0), Color.white); Floating.Add(t, -0.004f, 3.5f); yield return null;
            }
        }

        /// <summary>A rope hanging between two places, seen from all sides.</summary>
        static void Line(MeshPen pen, Vector3 a, Vector3 b, float sag)
        {
            const int n = 7; const float r = 0.011f; var side = Vector3.Cross(Vector3.up, b - a).normalized * r; var up = Vector3.up * r; Vector3 S(int i) { float t = i / (float)n; return Vector3.Lerp(a, b, t) - Vector3.up * (4 * sag * t * (1 - t)); }
            for (int i = 0; i < n; i++) { Vector3 p = S(i), q = S(i + 1); pen.Face(Rope, p - up, q - up, q + up, p + up); pen.Face(Rope, q - up, p - up, p + up, q + up); pen.Face(Rope, p - side, q - side, q + side, p + side); pen.Face(Rope, q - side, p - side, p + side, q + side); }
        }

        /// <summary>
        /// A coble, the open boat of this coast, about five metres: high sharp bow, flat run aft to a raked stern. Bow to +Z, her keel at 0;
        /// she floats 0.22 m deep, and her bottom boards lie just over that, so there's never water showing inside her.
        /// </summary>
        static Transform Coble(Material hull, Material trim, Transform parent)
        {
            const int along = 16, round = 8; const float half = 2.55f, beam = 0.86f, floor = 0.29f; var wood = StreetKit.Colour(new Color(0.30f, 0.22f, 0.14f), 0.25f); var pen = new MeshPen(); pen.Begin(Vector3.zero);
            float Wide(float s) => beam * (s < 0.42f ? Mathf.Lerp(0.74f, 1, Mathf.Sin(s / 0.42f * Mathf.PI / 2)) : Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow((s - 0.42f) / 0.58f, 2.3f)), 0.85f)) + 0.012f;
            float Gunwale(float s) => 0.60f + 0.42f * Mathf.Pow(s, 2.6f) + 0.05f * (1 - s) * (1 - s); float Keel(float s) => 0.34f * Mathf.Pow(s, 7);
            Vector3 Skin(float s, float q, float into) { float a = q * Mathf.PI / 2, k = Keel(s) + into, x = (Wide(s) - into) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), 0.72f), y = Mathf.Lerp(k, Gunwale(s), Mathf.Pow(1 - Mathf.Cos(a), 0.92f)); return new Vector3(Mathf.Max(0, x), into > 0 ? Mathf.Max(y, floor) : y, (s - 0.5f) * 2 * half + 0.22f * s * (y - 0.3f) - (into > 0 && s > 0.98f ? 0.05f : 0)); }
            Vector3 Out(float s, float q) { const float e = 0.012f; var ds = Skin(Mathf.Min(1, s + e), q, 0) - Skin(Mathf.Max(0, s - e), q, 0); var dq = Skin(s, Mathf.Min(1, q + e), 0) - Skin(s, Mathf.Max(0, q - e), 0); var n = Vector3.Cross(dq, ds); if (n.x < 0) n = -n; return n.sqrMagnitude > 1e-12f ? n.normalized : Vector3.right; }
            foreach (int k in new[] { -1, 1 })
            {
                Vector3 M(Vector3 p) => new Vector3(p.x * k, p.y, p.z);
                for (int i = 0; i < along; i++)
                {
                    float s0 = i / (float)along, s1 = (i + 1) / (float)along;
                    for (int j = 0; j < round; j++)
                    {
                        // Her top strake is in the second colour; inside she's bare wood.
                        float q0 = j / (float)round, q1 = (j + 1) / (float)round; pen.Smooth(j == round - 1 ? trim : hull, M(Skin(s0, q0, 0)), M(Skin(s1, q0, 0)), M(Skin(s1, q1, 0)), M(Skin(s0, q1, 0)), M(Out(s0, q0)), M(Out(s1, q0)), M(Out(s1, q1)), M(Out(s0, q1)), s0 * 5, q0);
                        Vector3 a = M(Skin(s0, q0, 0.04f)), b = M(Skin(s1, q0, 0.04f)), c = M(Skin(s1, q1, 0.04f)), e = M(Skin(s0, q1, 0.04f)); Vector3 In(float s, float q, Vector3 at) => at.y <= floor + 0.002f ? Vector3.up : -M(Out(s, q)); if ((c - a).sqrMagnitude > 1e-6f && (e - b).sqrMagnitude > 1e-6f) pen.Smooth(wood, a, b, c, e, In(s0, q0, a), In(s1, q0, b), In(s1, q1, c), In(s0, q1, e), s0 * 5, q0);
                    }
                    Vector3 g0 = M(Skin(s0, 1, 0)) + new Vector3(k * 0.025f, 0.02f, 0), g1 = M(Skin(s1, 1, 0)) + new Vector3(k * 0.025f, 0.02f, 0), h0 = M(Skin(s0, 1, 0.055f)) + Vector3.up * 0.02f, h1 = M(Skin(s1, 1, 0.055f)) + Vector3.up * 0.02f; var up = Vector3.up; pen.Smooth(trim, g0, g1, h1, h0, up, up, up, up, s0 * 5, 0);
                    var side = Vector3.right * k; pen.Smooth(trim, g0 + Vector3.down * 0.05f, g1 + Vector3.down * 0.05f, g1, g0, side, side, side, side, s0 * 5, 0);
                }
                // The stern: flat, closed inside and out.
                for (int j = 0; j < round; j++) { float q0 = j / (float)round, q1 = (j + 1) / (float)round; Vector3 a = M(Skin(0, q0, 0)), b = M(Skin(0, q1, 0)), c = new Vector3(0, b.y, b.z), e = new Vector3(0, a.y, a.z), n = Vector3.back, f = Vector3.forward, t = f * 0.05f; pen.Smooth(j == round - 1 ? trim : hull, a, b, c, e, n, n, n, n, 0, q0); if (b.y > floor) pen.Smooth(wood, a + t, b + t, c + t, e + t, f, f, f, f, 0, q0); }
            }
            var across = Vector3.right; foreach (float s in new[] { 0.16f, 0.43f, 0.68f }) pen.Box(wood, new Vector3(0, 0.455f, (s - 0.5f) * 2 * half), across, (Wide(s) - 0.05f) * 1.84f, 0.035f, 0.21f);
            // Oars shipped along the thwarts.
            foreach (int k in new[] { -1, 1 }) { pen.Box(wood, new Vector3(k * 0.24f, 0.49f, -0.35f), Vector3.forward, 2.5f, 0.042f, 0.042f); pen.Box(trim, new Vector3(k * 0.24f, 0.495f, 1.08f), Vector3.forward, 0.55f, 0.02f, 0.125f); }
            return pen.Finish("coble", parent, ShadowCastingMode.On).transform;
        }

        // ------------------------------------------------------------------------------------------ the ponds' beds, and what grows on them
        /// <summary>Mud over the hollow the pond lies in, stones and weed in it, and in the parks water lilies, and one trolley.</summary>
        static void Bottom(Pond p, Transform parent)
        {
            const int N = 48, R = 11; float a0 = p.turn * Mathf.Deg2Rad, seed = p.at.x * 0.13f, y = p.y - 0.30f; bool wild = p.at.x < -1000 || p.at.x > 1280; var at = new Vector3(p.at.x, 0, p.at.y); var bed = new Sheet(at);
            Vector3 On(float a, float r) { float w = 1 + 0.07f * Mathf.Sin(a * 3 + seed) + 0.045f * Mathf.Sin(a * 5 + seed * 2.3f), u = Mathf.Cos(a) * p.rx * w * r, v = Mathf.Sin(a) * p.rz * w * r, x = p.at.x + u * Mathf.Cos(a0) - v * Mathf.Sin(a0), z = p.at.y + u * Mathf.Sin(a0) + v * Mathf.Cos(a0); return new Vector3(x, Land.At(x, z) + Mathf.Lerp(0.09f, 0.03f, r) + (Mathf.PerlinNoise(x * 0.5f + 800, z * 0.5f + 800) - 0.5f) * 0.05f * (1 - r), z); }
            bed.Bed(On(0, 0), Vector3.up); for (int k = 1; k <= R; k++) for (int i = 0; i < N; i++) { var q = On(i * Mathf.PI * 2 / N, k / (float)R); bed.Bed(q, Land.Normal(q.x, q.z)); }
            bool Under(int i) => bed.v[i].y < y + 0.10f; for (int i = 0; i < N; i++) { int o = (i + 1) % N; bed.Tri(0, 1 + o, 1 + i); for (int k = 0; k < R - 1; k++) { int q = 1 + k * N; if (Under(q + i) || Under(q + o) || Under(q + N + i) || Under(q + N + o)) bed.Up(q + i, q + o, q + N + o, q + N + i); } }
            bed.Finish("pond's bed", Silt, parent);

            var pen = new MeshPen(); pen.Begin(at); uint H(int k) => TownBuildings.Hash((int)(p.at.x * 3) + k * 7919, 419);
            for (int k = 0; k < 95; k++) { uint h = H(k); var q = On((h & 1023) / 1023f * 6.2832f, 0.2f + 0.76f * Mathf.Sqrt((h >> 10 & 1023) / 1023f)); float deep = y - q.y; if (deep < 0.08f) continue; if (k % 3 == 0) Rock(pen, Weedy, q + Vector3.down * 0.05f, 0.12f + (h >> 20 & 255) / 255f * 0.26f, h); else if (deep > 0.3f) Weed(pen, q, deep * (0.5f + (h >> 20 & 255) / 255f * 0.4f), Vector2.zero, h); }
            if (!wild)
            {
                Tyre(pen, On(2.1f, 0.55f) + Vector3.down * 0.05f); var cart = Stock("prop.trolley"); if (cart != null && p.at.x < 0) { var q = On(4.4f, 0.70f); Stand(cart, parent, q + Vector3.up * (0.10f + cart.size.x * 0.32f), Quaternion.Euler(8, 130, 74), new Color(0.52f, 0.54f, 0.40f)); }
                // Lilies: a few beds of them off the bank, their pads flat on the water and overlapping towards the middle.
                var pad = new[] { StreetKit.Colour(new Color(0.105f, 0.175f, 0.055f), 0.48f), StreetKit.Colour(new Color(0.15f, 0.20f, 0.06f), 0.45f), StreetKit.Colour(new Color(0.20f, 0.17f, 0.07f), 0.38f) }; var petal = StreetKit.Colour(new Color(0.80f, 0.78f, 0.72f), 0.25f); var heart = StreetKit.Colour(new Color(0.72f, 0.50f, 0.10f), 0.15f); var ring = new Vector3[15];
                for (int c = 0; c < 4; c++)
                {
                    uint b = H(500 + c); var mid = On(c * 1.571f + (b & 255) / 255f * 1.1f, 0.68f + (b >> 8 & 255) / 255f * 0.12f); int many = 26 + (int)(b >> 16 & 15);
                    for (int k = 0; k < many; k++)
                    {
                        uint h = H(1000 + c * 100 + k); float r = 2.3f * Mathf.Pow((h & 255) / 255f, 0.75f), a = k * 2.4f, size = 0.09f + (h >> 8 & 255) / 255f * 0.075f, turn = (h >> 16 & 255) / 40f; float x = mid.x + Mathf.Cos(a) * r, z = mid.z + Mathf.Sin(a) * r * 0.75f; if (y - Land.At(x, z) < 0.25f) continue; var o = new Vector3(x, y + 0.013f + k % 5 * 0.0022f, z);
                        // Round, with a slit in to the stalk.
                        ring[0] = o; for (int i = 0; i < 14; i++) { float g = turn + 0.17f + i / 13f * (Mathf.PI * 2 - 0.34f); ring[i + 1] = o + new Vector3(Mathf.Cos(g) * size, 0.0015f, Mathf.Sin(g) * size); } pen.Ground(pad[h % 11 == 0 ? 2 : (int)(h % 2)], ring, 15);
                        if (h % 9 != 4) continue; var f = o + Vector3.up * 0.012f; pen.Lathe(heart, f, 8, 0.020f, 0, 0.024f, 0.022f, 0, 0.028f);
                        for (int i = 0; i < 16; i++) { bool inner = i >= 9; float g = i * (inner ? 0.898f : 0.698f) + turn, lift = inner ? 1.1f : 0.55f, l = inner ? 0.050f : 0.064f; var w = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)); var s = new Vector3(-w.z, 0, w.x) * (l * 0.24f); Vector3 q0 = f + w * 0.016f, q1 = f + w * (0.016f + l * 0.55f) + Vector3.up * (l * 0.42f * lift), q2 = f + w * (0.016f + l) + Vector3.up * (l * lift); pen.Face(petal, q0 - s * 0.6f, q0 + s * 0.6f, q1 + s, q1 - s); pen.Face(petal, q0 + s * 0.6f, q0 - s * 0.6f, q1 - s, q1 + s); pen.Face(petal, q1 - s, q1 + s, q2 + s * 0.15f, q2 - s * 0.15f); pen.Face(petal, q1 + s, q1 - s, q2 - s * 0.15f, q2 + s * 0.15f); }
                    }
                }
            }
            pen.Finish("in the pond", parent, ShadowCastingMode.Off);
        }
    }
}
