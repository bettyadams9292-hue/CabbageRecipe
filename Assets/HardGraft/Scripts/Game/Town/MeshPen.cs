using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>Draws a cell's walls, ground and so on into one mesh, a part for each material.</summary>
    public sealed class MeshPen
    {
        sealed class Part { public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector4> t = new List<Vector4>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> i = new List<int>(); }
        readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();
        readonly List<Material> order = new List<Material>();
        Vector3 origin;
        static readonly Vector4 East = new Vector4(1, 0, 0, -1);

        public void Begin(Vector3 at) { origin = at; foreach (var p in parts.Values) { p.v.Clear(); p.n.Clear(); p.t.Clear(); p.uv.Clear(); p.i.Clear(); } }
        Part Of(Material m) { if (!parts.TryGetValue(m, out var p)) { parts[m] = p = new Part(); order.Add(m); } return p; }

        /// <summary>A flat piece of ground (any convex outline, either way round), textured in world metres.</summary>
        public void Ground(Material m, Vector3[] q, int count)
        {
            if (count < 3) return;
            var p = Of(m); int b = p.v.Count; float area = 0;
            for (int i = 0; i < count; i++) { var a = q[i]; var c = q[(i + 1) % count]; area += a.x * c.z - c.x * a.z; p.v.Add(a - origin); p.n.Add(Vector3.up); p.t.Add(East); p.uv.Add(new Vector2(a.x, a.z)); }
            for (int i = 2; i < count; i++) { p.i.Add(b); if (area < 0) { p.i.Add(b + i - 1); p.i.Add(b + i); } else { p.i.Add(b + i); p.i.Add(b + i - 1); } }
        }
        readonly Vector3[] four = new Vector3[4];
        public void Ground(Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float y)
        {
            four[0] = new Vector3(a.x, y, a.y); four[1] = new Vector3(b.x, y, b.y); four[2] = new Vector3(c.x, y, c.y); four[3] = new Vector3(d.x, y, d.y);
            Ground(m, four, 4);
        }

        /// <summary>A flat four-cornered face: a, b along its bottom as you look at it from outside left to right, c above b, d above a.</summary>
        public void Face(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var p = Of(m); int k = p.v.Count;
            var along = (b - a).normalized; var n = Vector3.Cross(d - a, b - a).normalized;
            float w = Vector3.Dot(Vector3.Cross(n, along), d - a) >= 0 ? 1 : -1;
            var t = new Vector4(along.x, along.y, along.z, w);
            p.v.Add(a - origin); p.v.Add(b - origin); p.v.Add(c - origin); p.v.Add(d - origin);
            for (int i = 0; i < 4; i++) { p.n.Add(n); p.t.Add(t); }
            p.uv.Add(ua); p.uv.Add(ub); p.uv.Add(uc); p.uv.Add(ud);
            p.i.Add(k); p.i.Add(k + 2); p.i.Add(k + 1); p.i.Add(k); p.i.Add(k + 3); p.i.Add(k + 2);
        }
        /// <summary>A card of leaves or grass: lit as the ground under it is, whichever way it faces.</summary>
        public void Card(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv)
        {
            var p = Of(m); int k = p.v.Count; p.v.Add(a - origin); p.v.Add(b - origin); p.v.Add(c - origin); p.v.Add(d - origin);
            for (int i = 0; i < 4; i++) { p.n.Add(Vector3.up); p.t.Add(East); }
            p.uv.Add(new Vector2(uv.xMin, uv.yMin)); p.uv.Add(new Vector2(uv.xMax, uv.yMin)); p.uv.Add(new Vector2(uv.xMax, uv.yMax)); p.uv.Add(new Vector2(uv.xMin, uv.yMax));
            p.i.Add(k); p.i.Add(k + 2); p.i.Add(k + 1); p.i.Add(k); p.i.Add(k + 3); p.i.Add(k + 2);
        }
        /// <summary>A rough mound of leaves: rings of points, ragged by <paramref name="rag"/>(ring, spoke), textured in metres.</summary>
        public void Mound(Material m, Vector3 at, float yaw, float rx, float rz, float high, System.Func<int, int, float> rag)
        {
            const int spokes = 9, rings = 3; var p = Of(m); int b = p.v.Count; var turn = Quaternion.Euler(0, yaw, 0);
            for (int k = 0; k <= rings; k++) for (int c = 0; c <= spokes; c++)
            {
                float a = c * Mathf.PI * 2 / spokes, up = k * Mathf.PI / 2 / rings, g = k == rings ? 1 : 0.72f + 0.5f * rag(k, c % spokes), flat = Mathf.Cos(up) * g; var o = new Vector3(Mathf.Cos(a) * rx * flat, high * Mathf.Sin(up) * (k == rings ? 0.9f : g) - (k == 0 ? 0.08f : 0), Mathf.Sin(a) * rz * flat);
                p.v.Add(at + turn * o - origin); p.n.Add((turn * new Vector3(o.x / rx, 0.55f + o.y / high, o.z / rz)).normalized); p.t.Add(East); p.uv.Add(new Vector2(a * (rx + rz) / 2, up * high * 1.2f) + new Vector2(at.x, at.z));
            }
            for (int k = 0; k < rings; k++) for (int c = 0; c < spokes; c++) { int q = b + k * (spokes + 1) + c, w = q + spokes + 1; p.i.Add(q); p.i.Add(w); p.i.Add(w + 1); p.i.Add(q); p.i.Add(w + 1); p.i.Add(q + 1); }
        }
        /// <summary>A face textured in metres: along its bottom from u0, up from v0.</summary>
        public void Face(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0 = 0, float v0 = 0)
        {
            var along = (b - a).normalized; var up = Vector3.Cross(along, Vector3.Cross(d - a, b - a).normalized);
            Vector2 U(Vector3 q) => new Vector2(u0 + Vector3.Dot(q - a, along), v0 + Mathf.Abs(Vector3.Dot(q - a, up)));
            Face(m, a, b, c, d, U(a), U(b), U(c), U(d));
        }

        /// <summary>A box standing on <paramref name="foot"/>, long along <paramref name="u"/>; sides from <paramref name="u0"/> in metres so runs carry on.</summary>
        public void Box(Material m, Vector3 foot, Vector3 u, float length, float height, float thick, float u0 = 0, bool ends = true, bool top = true, float v0 = 0)
        {
            var side = Vector3.Cross(Vector3.up, u); var e = u * (length / 2); var s = side * (thick / 2); var h = Vector3.up * height;
            Vector3 a = foot - e - s, b = foot + e - s, c = foot + e + s, d = foot - e + s;
            Face(m, b, a, a + h, b + h, new Vector2(u0 + length, v0), new Vector2(u0, v0), new Vector2(u0, v0 + height), new Vector2(u0 + length, v0 + height));
            Face(m, d, c, c + h, d + h, new Vector2(u0, v0), new Vector2(u0 + length, v0), new Vector2(u0 + length, v0 + height), new Vector2(u0, v0 + height));
            if (ends) { Face(m, a, d, d + h, a + h, 0, v0); Face(m, c, b, b + h, c + h, 0, v0); }
            if (top) Face(m, d + h, c + h, b + h, a + h, u0, 0);
        }

        /// <summary>Make the object (null if nothing was drawn).</summary>
        public GameObject Finish(string name, Transform parent, ShadowCastingMode shadows, bool receive = true)
        {
            int total = 0; var mats = new List<Material>();
            foreach (var m in order) if (parts[m].i.Count > 0) { mats.Add(m); total += parts[m].v.Count; }
            if (total == 0) return null;
            var v = new List<Vector3>(total); var n = new List<Vector3>(total); var t = new List<Vector4>(total); var uv = new List<Vector2>(total);
            foreach (var m in mats) { var p = parts[m]; v.AddRange(p.v); n.AddRange(p.n); t.AddRange(p.t); uv.AddRange(p.uv); }
            var mesh = new UnityEngine.Mesh { name = name, indexFormat = total > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = mats.Count };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(t); mesh.SetUVs(0, uv);
            int at = 0; for (int k = 0; k < mats.Count; k++) { var p = parts[mats[k]]; mesh.SetTriangles(p.i, k, false, at); at += p.v.Count; }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); r.shadowCastingMode = shadows; r.receiveShadows = receive;
            go.AddComponent<OwnMesh>().mesh = mesh;
            return go;
        }
    }

    /// <summary>A mesh made for one object goes when it goes.</summary>
    public sealed class OwnMesh : MonoBehaviour
    {
        [System.NonSerialized] public UnityEngine.Mesh mesh;
        void OnDestroy() { if (mesh == null) return; if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    }
}
