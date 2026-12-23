using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Buildings
{
    /// <summary>
    /// Builds the geometry of a run of buildings into one mesh with a submesh per material, textured in metres (a
    /// brick texture repeats at its real size whichever wall it is on). Boxes, wedges, gable and hipped roofs, panels.
    /// A row of houses ends up as one renderer: one draw call per material.
    /// </summary>
    public sealed class PartMesh
    {
        sealed class Sub { public readonly List<int> t = new List<int>(); public float tile = 1f; }

        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly Dictionary<Material, Sub> subs = new Dictionary<Material, Sub>();
        readonly List<Material> order = new List<Material>();

        /// <summary>A transform applied to everything added (the current house's place in the row).</summary>
        public Matrix4x4 frame = Matrix4x4.identity;

        public int Vertices => v.Count;

        Sub Of(Material m, float tile)
        {
            if (!subs.TryGetValue(m, out var s)) { subs[m] = s = new Sub { tile = Mathf.Max(0.05f, tile) }; order.Add(m); }
            return s;
        }

        /// <summary>A flat quad a→b→c→d (counter-clockwise seen from its front), UVs projected on its own plane in metres.</summary>
        public void Quad(Material m, float tile, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (m == null) return;
            var s = Of(m, tile);
            a = frame.MultiplyPoint3x4(a); b = frame.MultiplyPoint3x4(b); c = frame.MultiplyPoint3x4(c); d = frame.MultiplyPoint3x4(d);
            var nn = Vector3.Cross(b - a, d - a).normalized;
            if (nn.sqrMagnitude < 0.5f) nn = Vector3.Cross(c - b, a - b).normalized;
            // Project onto the plane: u along the quad's horizontal (or its a→b edge on a flat face), v up the slope.
            Vector3 ux = Mathf.Abs(nn.y) > 0.95f ? Vector3.right : Vector3.Cross(Vector3.up, nn).normalized;
            if (ux.sqrMagnitude < 0.5f) ux = (b - a).normalized;
            Vector3 vy = Vector3.Cross(nn, ux).normalized;
            float k = 1f / s.tile;
            int i = v.Count;
            foreach (var p in new[] { a, b, c, d })
            {
                v.Add(p); n.Add(nn);
                uv.Add(new Vector2(Vector3.Dot(p, ux) * k, Vector3.Dot(p, vy) * k));
            }
            s.t.Add(i); s.t.Add(i + 1); s.t.Add(i + 2);
            s.t.Add(i); s.t.Add(i + 2); s.t.Add(i + 3);
        }

        public void Tri(Material m, float tile, Vector3 a, Vector3 b, Vector3 c) => Quad(m, tile, a, b, c, c);

        /// <summary>An axis-aligned box from min to max. <paramref name="faces"/> leaves faces out: bits 1 −Z, 2 +Z, 4 −X, 8 +X, 16 top, 32 bottom.</summary>
        public void Box(Material m, float tile, Vector3 min, Vector3 max, int faces = 63)
        {
            Vector3 A(float x, float y, float z) => new Vector3(x, y, z);
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            if ((faces & 1) != 0) Quad(m, tile, A(x1, y0, z0), A(x0, y0, z0), A(x0, y1, z0), A(x1, y1, z0)); // -Z faces -Z
            if ((faces & 2) != 0) Quad(m, tile, A(x0, y0, z1), A(x1, y0, z1), A(x1, y1, z1), A(x0, y1, z1));
            if ((faces & 4) != 0) Quad(m, tile, A(x0, y0, z0), A(x0, y0, z1), A(x0, y1, z1), A(x0, y1, z0));
            if ((faces & 8) != 0) Quad(m, tile, A(x1, y0, z1), A(x1, y0, z0), A(x1, y1, z0), A(x1, y1, z1));
            if ((faces & 16) != 0) Quad(m, tile, A(x0, y1, z1), A(x1, y1, z1), A(x1, y1, z0), A(x0, y1, z0));
            if ((faces & 32) != 0) Quad(m, tile, A(x0, y0, z0), A(x1, y0, z0), A(x1, y0, z1), A(x0, y0, z1));
        }

        /// <summary>
        /// A gable roof over x0..x1 (ridge along X), eaves at y with the slopes running from z0 and z1 up to the ridge at
        /// ridgeY; overhang o at the eaves. Gable ends are walls (wall material), left out where <paramref name="ends"/> says
        /// (bit 1 the x0 end, 2 the x1 end) because a neighbour's party wall closes them.
        /// </summary>
        public void GableRoof(Material roof, float roofTile, Material wall, float wallTile, float x0, float x1, float z0, float z1, float y, float ridgeY, float o, int ends = 3, float verge = 0.05f)
        {
            float zm = (z0 + z1) / 2;
            float dy = ridgeY - y;
            float slope = dy / ((z1 - z0) / 2);
            float ye = y - o * slope;
            float xa = x0 - ((ends & 1) != 0 ? verge : 0), xb = x1 + ((ends & 2) != 0 ? verge : 0);
            // Front slope (faces -Z and up), back slope.
            Quad(roof, roofTile, new Vector3(xb, ye, z0 - o), new Vector3(xa, ye, z0 - o), new Vector3(xa, ridgeY, zm), new Vector3(xb, ridgeY, zm));
            Quad(roof, roofTile, new Vector3(xa, ye, z1 + o), new Vector3(xb, ye, z1 + o), new Vector3(xb, ridgeY, zm), new Vector3(xa, ridgeY, zm));
            // Undersides of the eaves overhang (soffits).
            if ((ends & 1) != 0) Tri(wall, wallTile, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, ridgeY, zm));
            if ((ends & 2) != 0) Tri(wall, wallTile, new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(x1, ridgeY, zm));
            // A ridge tile.
            Box(roof, roofTile, new Vector3(xa, ridgeY - 0.04f, zm - 0.12f), new Vector3(xb, ridgeY + 0.08f, zm + 0.12f), 16 | 1 | 2);
        }

        /// <summary>
        /// A hipped roof over the rectangle x0..x1, z0..z1 (ridge along X), eaves at y, ridge at ridgeY, overhang o. The
        /// hip at an end is left as a gable against a neighbour where <paramref name="ends"/> says (bit 1 x0, 2 x1): a
        /// semi-detached pair is hipped on its outer ends only.
        /// </summary>
        public void HipRoof(Material roof, float roofTile, Material wall, float wallTile, float x0, float x1, float z0, float z1, float y, float ridgeY, float o, int hipEnds = 3)
        {
            float zm = (z0 + z1) / 2, half = (z1 - z0) / 2;
            float slope = (ridgeY - y) / half;
            float ye = y - o * slope;
            float ra = (hipEnds & 1) != 0 ? x0 + half : x0;
            float rb = (hipEnds & 2) != 0 ? x1 - half : x1;
            if (rb < ra) { ra = rb = (x0 + x1) / 2; }
            float xa = x0 - ((hipEnds & 1) != 0 ? o : 0), xb = x1 + ((hipEnds & 2) != 0 ? o : 0);
            Vector3 fl = new Vector3(xa, ye, z0 - o), fr = new Vector3(xb, ye, z0 - o), bl = new Vector3(xa, ye, z1 + o), br = new Vector3(xb, ye, z1 + o);
            Vector3 ra3 = new Vector3(ra, ridgeY, zm), rb3 = new Vector3(rb, ridgeY, zm);
            Quad(roof, roofTile, fr, fl, ra3, rb3);
            Quad(roof, roofTile, bl, br, rb3, ra3);
            if ((hipEnds & 1) != 0) Tri(roof, roofTile, fl, bl, ra3);
            else Tri(wall, wallTile, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x0, ridgeY, zm));
            if ((hipEnds & 2) != 0) Tri(roof, roofTile, br, fr, rb3);
            else Tri(wall, wallTile, new Vector3(x1, y, z1), new Vector3(x1, y, z0), new Vector3(x1, ridgeY, zm));
            Box(roof, roofTile, new Vector3(ra - 0.02f, ridgeY - 0.04f, zm - 0.1f), new Vector3(rb + 0.02f, ridgeY + 0.07f, zm + 0.1f), 16 | 1 | 2);
        }

        /// <summary>A lean-to (mono-pitch) roof over x0..x1 from a wall at zHigh (height yHigh) down to zLow (yLow).</summary>
        public void LeanTo(Material roof, float tile, float x0, float x1, float zHigh, float yHigh, float zLow, float yLow, float o)
        {
            float dz = zLow - zHigh, k = o / Mathf.Abs(dz);
            float ye = yLow - (yHigh - yLow) * k, ze = zLow + Mathf.Sign(dz) * o;
            if (dz > 0) Quad(roof, tile, new Vector3(x0 - o, ye, ze), new Vector3(x1 + o, ye, ze), new Vector3(x1 + o, yHigh, zHigh), new Vector3(x0 - o, yHigh, zHigh));
            else Quad(roof, tile, new Vector3(x1 + o, ye, ze), new Vector3(x0 - o, ye, ze), new Vector3(x0 - o, yHigh, zHigh), new Vector3(x1 + o, yHigh, zHigh));
        }

        /// <summary>The mesh: one submesh per material, in the order first used, and the materials to match.</summary>
        public Mesh Build(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name };
            if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            var used = new List<Material>();
            foreach (var m in order) if (subs[m].t.Count > 0) used.Add(m);
            mesh.subMeshCount = used.Count;
            for (int i = 0; i < used.Count; i++) mesh.SetTriangles(subs[used[i]].t, i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            materials = used.ToArray();
            return mesh;
        }

        /// <summary>Put the mesh on a new child of <paramref name="parent"/>.</summary>
        public GameObject Emit(Transform parent, string name, bool shadows = true)
        {
            if (v.Count == 0) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = Build(name, out var mats);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
