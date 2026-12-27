using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>Still water: the ponds, with a stone or a reedy edge, and the canal's locks (Resources/World/waters.txt, from Tools/Town/land.py). Drawn at its true height.</summary>
    public sealed class TownWater : IWorldLayer, ITrueHeight
    {
        public string Name => "town water"; public int Order => 13; public float Radius => 300; public void Unload(RectInt cell) { }
        struct Pond { public Vector2 at; public float rx, rz, turn, y; }
        struct Lock { public Vector2 a, b; public float up, low; }
        static List<Pond> ponds; static List<Lock> locks;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { ponds = null; locks = null; }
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
            Load(); foreach (var p in ponds) if (Cells.Owns(cell, new Vector3(p.at.x, 0, p.at.y))) { Still(p, parent); yield return null; }
            foreach (var l in locks) { var m = (l.a + l.b) / 2; if (Cells.Owns(cell, new Vector3(m.x, 0, m.y))) { Chamber(l, parent); yield return null; } }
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
            var pen = new MeshPen(); pen.Begin(new Vector3(p.at.x, 0, p.at.y)); const int N = 56; var ring = new Vector3[N]; float a0 = p.turn * Mathf.Deg2Rad; bool wild = p.at.x < -1000 || p.at.x > 1280; float seed = p.at.x * 0.13f;
            Vector3 Edge(float a, float out_) { float w = 1 + 0.07f * Mathf.Sin(a * 3 + seed) + 0.045f * Mathf.Sin(a * 5 + seed * 2.3f), u = Mathf.Cos(a) * p.rx * w * out_, v = Mathf.Sin(a) * p.rz * w * out_; return new Vector3(p.at.x + u * Mathf.Cos(a0) - v * Mathf.Sin(a0), 0, p.at.y + u * Mathf.Sin(a0) + v * Mathf.Cos(a0)); }
            var water = TownMaterials.Water; float y = p.y - 0.30f;
            for (int i = 0; i < N; i++) ring[i] = Edge(i * Mathf.PI * 2 / N, 1.04f) + Vector3.up * y;
            var mid = new Vector3(p.at.x, y, p.at.y); for (int i = 0; i < N; i++) pen.Ground(water, new[] { mid, ring[i], ring[(i + 1) % N] }, 3);
            if (!wild)
            {
                // A park's pond has a kerb of worn stone round it.
                var stone = TownMaterials.Get("Concrete"); for (int i = 0; i < N; i++) { var q0 = Edge(i * Mathf.PI * 2 / N, 1.05f); var q1 = Edge((i + 1) * Mathf.PI * 2 / N, 1.05f); var d = q1 - q0; float top = Mathf.Max(Land.At(q0.x, q0.z), p.y - 0.12f) + 0.05f; pen.Box(stone, new Vector3((q0.x + q1.x) / 2, y - 0.4f, (q0.z + q1.z) / 2), d.normalized, d.magnitude + 0.03f, top - y + 0.4f, 0.42f, i); }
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
            pen.Ground(TownMaterials.Water, new[] { V(-len / 2 - 0.4f, -half - 0.02f, wet + 0.012f), V(len / 2 - 1.2f, -half - 0.02f, wet + 0.012f), V(len / 2 - 1.2f, half + 0.02f, wet + 0.012f), V(-len / 2 - 0.4f, half + 0.02f, wet + 0.012f) }, 4);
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
    }
}
