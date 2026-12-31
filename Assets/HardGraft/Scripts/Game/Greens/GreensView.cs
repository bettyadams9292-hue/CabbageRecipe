using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Green
{
    /// <summary>
    /// Draws what <see cref="Greens"/> holds: no GameObjects, one call for each model at each distance. A tree is every twig close to, fewer and
    /// broader sprays further off, then a picture of itself; bushes and small things sink out of sight where they'd be a few pixels. Whole
    /// 16 m blocks out of view are passed over, and the lists are only made again when you've moved or turned.
    /// </summary>
    [DefaultExecutionOrder(3010)]
    public sealed class GreensView : MonoBehaviour
    {
        /// <summary>Off for measuring what it costs.</summary>
        public static bool Off;
        /// <summary>How far each level goes, against usual: less on a slow machine or when memory's short.</summary>
        public static float Detail = 1;
        public static int Calls, Things; public static long Triangles;
        const float Sight = 400, ShadeTo = 95, Behind = 34; const int Batch = 500;

        /// <summary>One model at one distance: where they stand, and those near enough to cast a shadow kept apart.</summary>
        sealed class Heap { public Shapes.Level level; public readonly List<Matrix4x4> lit = new List<Matrix4x4>(), shades = new List<Matrix4x4>(); }
        sealed class Kind { public Shapes.Shape shape; public Heap[] heaps; public float near, some, mid, far, end; public bool picture, finer; }
        static Kind[] kinds; static string[] kindsOf; static readonly Plane[] sides = new Plane[6]; static readonly Matrix4x4[] some = new Matrix4x4[Batch];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Off = false; Detail = 1; kinds = null; kindsOf = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (FindAnyObjectByType<BrackWorld>() != null) new GameObject("Greens").AddComponent<GreensView>(); }

        Areas.AreaRuntime areas; Vector3 was; Quaternion looked; float asked; bool made;

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null || Off || Greens.Off || TownPlan.TownData.Load() == null) return; if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>(); if (areas != null && areas.InInterior) return;
            var t = cam.transform; if (!made || asked != Detail || (t.position - was).sqrMagnitude > 0.3f * 0.3f || Quaternion.Angle(t.rotation, looked) > 1.2f) { Sort(cam, 4, 3); was = t.position; looked = t.rotation; asked = Detail; made = true; }
            Show(null, was);
        }

        /// <summary>For a photograph in the editor, where nothing else draws it.</summary>
        public static void Picture(Camera cam) { if (Off || Greens.Off || TownPlan.TownData.Load() == null) return; Sort(cam, 1000, 0); Show(cam, cam.transform.position); }

        static void Ready()
        {
            if (kinds != null && kindsOf == Greens.Names && (kinds.Length == 0 || kinds[0].shape == null || kinds[0].shape.levels[0].mesh != null)) return; kindsOf = Greens.Names; kinds = new Kind[kindsOf.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                var s = Shapes.Get(kindsOf[i]); var k = kinds[i] = new Kind { shape = s }; if (s == null) continue; float high = Mathf.Max(s.size.y, s.size.x * 0.6f, s.size.z * 0.6f);
                k.picture = s.far != null; int n = s.levels.Length + (k.picture ? 1 : 0); k.heaps = new Heap[n]; for (int l = 0; l < n; l++) k.heaps[l] = new Heap { level = l < s.levels.Length ? s.levels[l] : s.far };
                // By how big it is on the screen: a wood's twigs stop counting at thirty metres, a barn's boards at sixty.
                k.finer = s.levels.Length > 3; k.near = k.finer ? Mathf.Clamp(high * 1.8f, 7, 20) : Mathf.Clamp(high * 2.4f, 9, s.still ? 60 : 30); k.some = Mathf.Clamp(high * 3.8f, 15, 46); k.mid = k.finer ? Mathf.Clamp(high * 8, 32, 96) : Mathf.Clamp(high * 6.5f, 24, s.still ? 150 : 74); k.far = k.picture ? Mathf.Clamp(high * 11, 60, 150) : Sight; k.end = k.picture || s.hedge || high > 4 ? Sight : Mathf.Clamp(high * 62, 38, 230);
            }
        }

        static void Sort(Camera cam, int most, float slack)
        {
            Ready(); foreach (var k in kinds) if (k.heaps != null) foreach (var h in k.heaps) { h.lit.Clear(); h.shades.Clear(); }
            GeometryUtility.CalculateFrustumPlanes(cam, sides); var eye = cam.transform.position; int x0 = Mathf.FloorToInt((eye.x - Sight) / Cells.Size), x1 = Mathf.FloorToInt((eye.x + Sight) / Cells.Size), z0 = Mathf.FloorToInt((eye.z - Sight) / Cells.Size), z1 = Mathf.FloorToInt((eye.z + Sight) / Cells.Size); float zoom = Mathf.Clamp(60f / Mathf.Max(10, cam.fieldOfView), 0.8f, 2.5f) * Detail; float turn = slack * Mathf.Deg2Rad;
            // The square you're in first, then outwards, and no more than a few new ones worked out at once.
            int cx = Mathf.FloorToInt(eye.x / Cells.Size), cz = Mathf.FloorToInt(eye.z / Cells.Size), rings = Mathf.CeilToInt(Sight / Cells.Size) + 1; watch.Restart(); bool late = false;
            for (int ring = 0; ring <= rings; ring++) for (int x = cx - ring; x <= cx + ring; x++) for (int z = cz - ring; z <= cz + ring; z++)
            {
                if (Mathf.Max(Mathf.Abs(x - cx), Mathf.Abs(z - cz)) != ring || x < x0 || x > x1 || z < z0 || z > z1) continue; if (late && !Greens.Known(x, z)) continue;
                var p = Greens.At(x, z); if (p == null) { continue; } if (most < 1000 && ring > 1 && watch.Elapsed.TotalMilliseconds > most) late = true;
                for (int b = 0; b < 16; b++)
                {
                    int from = b == 0 ? 0 : p.ends[b - 1], to = p.ends[b]; if (to == from) continue; var mid = p.mid[b]; float r = p.reach[b], away = Vector3.Distance(mid, eye); if (away - r > Sight) continue;
                    bool seen = true; float room = r + 1 + away * turn; for (int q = 0; q < 6 && seen; q++) seen = sides[q].GetDistanceToPoint(mid) > -room; bool shades = away - r < ShadeTo; if (!seen && away - r > Behind) continue;   // what's just out of view still throws its shadow in
                    for (int i = from; i < to; i++) Add(p.plants[i], eye, zoom, shades);
                }
            }
        }
        static readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        static void Add(in Greens.Plant q, Vector3 eye, float zoom, bool shades)
        {
            var k = kinds[q.kind]; if (k.heaps == null) return; float x = q.at.x - eye.x, z = q.at.z - eye.z, y = q.at.y - eye.y, d = Mathf.Sqrt(x * x + y * y + z * z), s = d / (zoom * q.scale); if (d > Sight || s > k.end) return;
            int models = k.shape.levels.Length, l = k.finer ? s < k.near ? 0 : s < k.some ? 1 : s < k.mid ? 2 : 3 : s < k.near ? 0 : s < k.mid ? 1 : 2; if (l >= models) l = models - 1; if (k.picture && s >= k.far) l = models; var h = k.heaps[l]; bool shade = shades && d < ShadeTo && l < models;
            if (l == models) { h.lit.Add(Matrix4x4.TRS(q.at, Quaternion.LookRotation(new Vector3(x, 0, z)), Vector3.one * q.scale)); return; }
            var m = q.place; float left = (k.end - s) / (k.end * 0.14f); if (left < 1 && k.end < Sight) { left = Mathf.Max(0.05f, left); m.m01 *= left; m.m11 *= left; m.m21 *= left; } (shade ? h.shades : h.lit).Add(m);
        }

        static void Show(Camera cam, Vector3 eye)
        {
            Calls = Things = 0; Triangles = 0; var all = new Bounds(eye, new Vector3(Sight * 2, 200, Sight * 2)); var close = new Bounds(eye, new Vector3(ShadeTo * 2 + 40, 120, ShadeTo * 2 + 40)); if (kinds == null) return;
            foreach (var k in kinds) if (k.heaps != null) foreach (var h in k.heaps) { Draw(h.level, h.shades, true, cam, close); Draw(h.level, h.lit, false, cam, all); }
        }
        static void Draw(Shapes.Level l, List<Matrix4x4> where, bool shades, Camera cam, Bounds within)
        {
            for (int from = 0; from < where.Count; from += Batch)
            {
                int n = Mathf.Min(Batch, where.Count - from); where.CopyTo(from, some, 0, n); Things += n;
                for (int k = 0; k < l.mats.Length; k++) { var p = new RenderParams(l.mats[k]) { camera = cam, worldBounds = within, receiveShadows = true, shadowCastingMode = shades ? ShadowCastingMode.On : ShadowCastingMode.Off, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off }; Graphics.RenderMeshInstanced(p, l.mesh, k, some, n); Calls++; Triangles += (long)l.mesh.GetIndexCount(k) / 3 * n; }
            }
        }
        /// <summary>What was drawn last, in words.</summary>
        public static string Said() => $"greens: {Things} plants, {Calls} calls, {Triangles / 1000} thousand triangles";
    }
}
