using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>A line drawn through points worked out each frame: a tug rope with a knot and a tassel at each end, a trace, or a thin cord.</summary>
    public sealed class DogRope : MonoBehaviour
    {
        const int SIDES = 12;
        Mesh mesh; Vector3[] v, n; Vector2[] uv; int rings; float radius, twist; bool cotton;
        Transform[] knots;
        /// <summary>The line as it's drawn now. (The tests read it.)</summary>
        public Vector3[] Line { get; private set; }
        public float Length { get { float l = 0; for (int i = 1; Line != null && i < Line.Length; i++) l += Vector3.Distance(Line[i], Line[i - 1]); return l; } }

        public static DogRope Create(string name, Transform parent, float radius, Material m, int rings, bool cotton)
        {
            var r = new GameObject(name).AddComponent<DogRope>(); r.transform.SetParent(parent, true); r.radius = radius; r.rings = rings; r.cotton = cotton; r.twist = radius * 6.2f;
            r.v = new Vector3[rings * (SIDES + 1)]; r.n = new Vector3[r.v.Length]; r.uv = new Vector2[r.v.Length]; r.Line = new Vector3[rings];
            r.mesh = new Mesh { name = "dog rope" }; r.mesh.MarkDynamic(); r.mesh.vertices = r.v; var t = new List<int>();
            for (int i = 0; i < rings - 1; i++) for (int j = 0; j < SIDES; j++) { int a = i * (SIDES + 1) + j, b = a + 1, c = a + SIDES + 1, d = c + 1; t.AddRange(new[] { a, b, c, b, d, c }); }
            r.mesh.SetTriangles(t, 0); r.gameObject.AddComponent<MeshFilter>().sharedMesh = r.mesh; r.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (cotton) { r.knots = new Transform[2]; for (int i = 0; i < 2; i++) r.knots[i] = Knot(r.transform, radius, m); }
            return r;
        }

        /// <summary>An overhand knot pulled tight, and the ends of the strands frayed out past it. It points along +z.</summary>
        static Transform Knot(Transform parent, float r, Material m)
        {
            var k = new KitMesh(); float R = r * 1.25f;
            // The rope goes round itself: two turns of it, one leaning each way.
            for (int s = 0; s < 2; s++) { float lean = s == 0 ? 0.55f : -0.5f, off = s == 0 ? -0.55f : 0.6f; k.Pipe(m, KitMesh.Arc(26, u => { float a = u * Mathf.PI * 2; return new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, (off + Mathf.Sin(a + s) * lean) * r); }, true), r * 0.92f, 12, true, false, r * 6.2f); }
            var rnd = new System.Random(7); float Q(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 46; i++)
            {
                float a = Q(0, Mathf.PI * 2), o = Mathf.Sqrt(Q(0, 1)) * r * 0.75f, spread = Q(0.5f, 1.5f), len = Q(2.4f, 3.8f) * r, bend = Q(-0.5f, 0.5f) * r;
                Vector3 p0 = new Vector3(Mathf.Cos(a) * o, Mathf.Sin(a) * o, r * 1.0f), way = new Vector3(Mathf.Cos(a) * spread * 0.45f, Mathf.Sin(a) * spread * 0.45f, 1);
                k.Pipe(m, KitMesh.Arc(5, u => p0 + way * (len * u) + new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0) * (bend * u * u)), r * 0.11f, 5, false, true, r * 6.2f, u => 1 - 0.45f * u);
            }
            return k.Make("knot", parent).transform;
        }

        /// <summary>Draw it through these points, evenly stepped.</summary>
        public void Through(IList<Vector3> p, Vector3 face)
        {
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); transform.localScale = Vector3.one;
            float total = 0; for (int i = 1; i < p.Count; i++) total += Vector3.Distance(p[i], p[i - 1]);
            float step = total / (rings - 1), run = 0; int k = 0; float left = 0, seg = p.Count > 1 ? Vector3.Distance(p[1], p[0]) : 0;
            for (int i = 0; i < rings; i++)
            {
                float want = i * step; while (k < p.Count - 2 && want > run + seg) { run += seg; k++; seg = Vector3.Distance(p[k + 1], p[k]); }
                left = seg > 1e-6f ? Mathf.Clamp01((want - run) / seg) : 0;
                Vector3 a = p[Mathf.Max(0, k - 1)], b = p[k], c = p[Mathf.Min(p.Count - 1, k + 1)], d = p[Mathf.Min(p.Count - 1, k + 2)];
                Line[i] = 0.5f * (2 * b + (c - a) * left + (2 * a - 5 * b + 4 * c - d) * left * left + (3 * b - a - 3 * c + d) * left * left * left);
            }
            var up = face; float along = 0;
            for (int i = 0; i < rings; i++)
            {
                var d = (Line[Mathf.Min(rings - 1, i + 1)] - Line[Mathf.Max(0, i - 1)]).normalized; if (d == Vector3.zero) d = Vector3.forward;
                up = Vector3.ProjectOnPlane(up, d).normalized; if (up == Vector3.zero) up = Vector3.ProjectOnPlane(Vector3.right, d).normalized; var s = Vector3.Cross(d, up); if (i > 0) along += Vector3.Distance(Line[i], Line[i - 1]);
                for (int j = 0; j <= SIDES; j++)
                {
                    float w = j / (float)SIDES, a = w * Mathf.PI * 2, r = radius; var o = up * Mathf.Cos(a) + s * Mathf.Sin(a); int q = i * (SIDES + 1) + j;
                    if (cotton) r *= 0.80f + 0.26f * Mathf.Abs(Mathf.Sin(Mathf.PI * Mathf.Repeat((w - along / twist) * 3, 1)));
                    v[q] = Line[i] + o * r; n[q] = o; uv[q] = new Vector2(along / twist, w);
                }
            }
            mesh.vertices = v; mesh.normals = n; mesh.uv = uv; mesh.RecalculateTangents(); mesh.RecalculateBounds();
            if (knots != null)
            {
                knots[0].SetPositionAndRotation(Line[0], Quaternion.LookRotation(Line[0] - Line[Mathf.Min(3, rings - 1)] + Vector3.up * 1e-5f)); knots[1].SetPositionAndRotation(Line[rings - 1], Quaternion.LookRotation(Line[rings - 1] - Line[Mathf.Max(0, rings - 4)] + Vector3.up * 1e-5f));
            }
        }

        /// <summary>From a to b with this much rope between them: straight if it's tight, hanging if it isn't, never under the ground.</summary>
        public static void Hang(List<Vector3> into, Vector3 a, Vector3 b, float length, float ground, int count = 12)
        {
            float d = Vector3.Distance(a, b), sag = length > d ? Mathf.Sqrt(0.375f * length * (length - d)) : 0;
            for (int i = 0; i <= count; i++) { float t = i / (float)count; var p = Vector3.Lerp(a, b, t) + Vector3.down * (sag * 4 * t * (1 - t)); p.y = Mathf.Max(p.y, ground); into.Add(p); }
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
