using System.Collections.Generic;
using System.Runtime.InteropServices;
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
        /// <summary>A piece of rough ground: its corners at their own heights, lit each their own way.</summary>
        public void Shaped(Material m, Vector3[] q, Vector3[] n, int count) { if (count < 3) return; var p = Of(m); int b = p.v.Count; Ground(m, q, count); for (int i = 0; i < count; i++) { p.n[b + i] = n[i]; var t = new Vector3(1, -n[i].x / Mathf.Max(0.2f, n[i].y), 0).normalized; p.t[b + i] = new Vector4(t.x, t.y, t.z, -1); } }
        /// <summary>The same, laid square to a line: courses run along <paramref name="u"/>, counted from <paramref name="from"/>.</summary>
        public void Ground(Material m, Vector3[] q, int count, Vector2 from, Vector2 u)
        {
            if (count < 3) return; var p = Of(m); int b = p.v.Count; Ground(m, q, count); var t = new Vector4(u.x, 0, u.y, -1);
            for (int i = 0; i < count; i++) { float x = q[i].x - from.x, z = q[i].z - from.y; p.uv[b + i] = new Vector2(x * u.x + z * u.y, -x * u.y + z * u.x); p.t[b + i] = t; }
        }
        public void Ground(Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float y, Vector2 from, Vector2 u)
        {
            four[0] = new Vector3(a.x, y, a.y); four[1] = new Vector3(b.x, y, b.y); four[2] = new Vector3(c.x, y, c.y); four[3] = new Vector3(d.x, y, d.y); Ground(m, four, 4, from, u);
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
        /// <summary>A spray of leaves: a card about <paramref name="c"/>, lit as part of the round thing it grows on rather than as a flat sheet.</summary>
        public void Spray(Material m, Vector3 c, Vector3 right, Vector3 up, Vector3 light, Rect uv)
        {
            var p = Of(m); int k = p.v.Count; p.v.Add(c - right - up - origin); p.v.Add(c + right - up - origin); p.v.Add(c + right + up - origin); p.v.Add(c - right + up - origin); var t = right.normalized; var tt = new Vector4(t.x, t.y, t.z, -1);
            for (int i = 0; i < 4; i++) { p.n.Add(light); p.t.Add(tt); }
            p.uv.Add(new Vector2(uv.xMin, uv.yMin)); p.uv.Add(new Vector2(uv.xMax, uv.yMin)); p.uv.Add(new Vector2(uv.xMax, uv.yMax)); p.uv.Add(new Vector2(uv.xMin, uv.yMax)); p.i.Add(k); p.i.Add(k + 2); p.i.Add(k + 1); p.i.Add(k); p.i.Add(k + 3); p.i.Add(k + 2);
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

        /// <summary>A face with its own normal at each corner, for curves: which way round doesn't matter, the normals say where outside is.</summary>
        public void Smooth(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, float u0 = 0, float v0 = 0)
        {
            if (Vector3.Dot(Vector3.Cross(c - a, b - a) + Vector3.Cross(d - a, c - a), na + nb + nc + nd) < 0) { (a, b) = (b, a); (c, d) = (d, c); (na, nb) = (nb, na); (nc, nd) = (nd, nc); u0 = -u0; }
            var p = Of(m); int k = p.v.Count; var along = (b - a).sqrMagnitude > 1e-9f ? (b - a).normalized : (c - d).normalized; float up = ((d - a).magnitude + (c - b).magnitude) / 2; var t = new Vector4(along.x, along.y, along.z, -1); float l0 = Vector3.Dot(b - a, along), s = Vector3.Dot(d - a, along), e = Vector3.Dot(c - a, along);
            p.v.Add(a - origin); p.v.Add(b - origin); p.v.Add(c - origin); p.v.Add(d - origin); p.n.Add(na); p.n.Add(nb); p.n.Add(nc); p.n.Add(nd); for (int i = 0; i < 4; i++) p.t.Add(t); p.uv.Add(new Vector2(u0, v0)); p.uv.Add(new Vector2(u0 + l0, v0)); p.uv.Add(new Vector2(u0 + e, v0 + up)); p.uv.Add(new Vector2(u0 + s, v0 + up));
            p.i.Add(k); p.i.Add(k + 2); p.i.Add(k + 1); p.i.Add(k); p.i.Add(k + 3); p.i.Add(k + 2);
        }
        /// <summary>The same box with its edges taken off, so they catch the light. Thin ones stay sharp.</summary>
        public void Soft(Material m, Vector3 foot, Vector3 u, float length, float height, float thick, float u0 = 0, bool ends = true, bool top = true, float v0 = 0)
        {
            float least = Mathf.Min(length, Mathf.Min(height, thick)); if (least < 0.018f || !ends || !top) { Box(m, foot, u, length, height, thick, u0, ends, top, v0); return; }
            float b = Mathf.Clamp(least * 0.16f, 0.003f, 0.022f); var side = Vector3.Cross(Vector3.up, u).normalized; float L = length / 2, T = thick / 2; Vector3 P(float x, float y, float z) => foot + u * x + Vector3.up * y + side * z; var n = Vector3.up; var cu = Vector3.Cross(side, Vector3.up).normalized; if (Vector3.Dot(cu, u) < 0) cu = -cu; var top1 = Vector3.Cross(u, side).normalized; if (top1.y < 0) top1 = -top1; float h = height - b;
            foreach (int s in new[] { -1, 1 })
            {
                var ns = side * s; var ne = cu * s; Face2(m, P(-(L - b), 0, s * T), P(L - b, 0, s * T), P(L - b, h, s * T), P(-(L - b), h, s * T), ns, u0 + b, v0); Face2(m, P(s * L, 0, -(T - b)), P(s * L, 0, T - b), P(s * L, h, T - b), P(s * L, h, -(T - b)), ne, 0, v0);
                Smooth(m, P(-(L - b), h, s * T), P(L - b, h, s * T), P(L - b, height, s * (T - b)), P(-(L - b), height, s * (T - b)), ns, ns, top1, top1, u0, v0 + h); Smooth(m, P(s * L, h, -(T - b)), P(s * L, h, T - b), P(s * (L - b), height, T - b), P(s * (L - b), height, -(T - b)), ne, ne, top1, top1, 0, v0 + h);
                foreach (int e in new[] { -1, 1 }) { var nz = side * e; Vector3 a = P(s * (L - b), 0, e * T), c = P(s * L, 0, e * (T - b)), a1 = P(s * (L - b), h, e * T), c1 = P(s * L, h, e * (T - b)), t = P(s * (L - b), height, e * (T - b)); Smooth(m, a, c, c1, a1, nz, ne, ne, nz, u0, v0); Smooth(m, a1, c1, t, t, nz, ne, top1, top1, u0, v0 + h); }
            }
            Face2(m, P(-(L - b), height, -(T - b)), P(L - b, height, -(T - b)), P(L - b, height, T - b), P(-(L - b), height, T - b), top1, u0 + b, 0);
        }
        void Face2(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, float u0, float v0) { if (Vector3.Dot(Vector3.Cross(d - a, b - a), to) < 0) Face(m, b, a, d, c, -u0 - (b - a).magnitude, v0); else Face(m, a, b, c, d, u0, v0); }

        /// <summary>Something turned on a lathe: pairs of radius and height from the foot up.</summary>
        public void Lathe(Material m, Vector3 foot, int sides, params float[] rh)
        {
            var p = Of(m); int rings = rh.Length / 2;
            for (int k = 0; k + 1 < rings; k++)
            {
                float r0 = rh[k * 2], h0 = rh[k * 2 + 1], r1 = rh[k * 2 + 2], h1 = rh[k * 2 + 3]; var fall = new Vector2(h1 - h0, r0 - r1).normalized; int b = p.v.Count;
                for (int c = 0; c <= sides; c++)
                {
                    float a = c * Mathf.PI * 2 / sides, s = Mathf.Sin(a), o = Mathf.Cos(a); var n = new Vector3(s * fall.x, fall.y, o * fall.x); var t = new Vector4(o, 0, -s, -1);
                    p.v.Add(foot + new Vector3(s * r0, h0, o * r0) - origin); p.v.Add(foot + new Vector3(s * r1, h1, o * r1) - origin); p.n.Add(n); p.n.Add(n); p.t.Add(t); p.t.Add(t); p.uv.Add(new Vector2(a * r0, h0)); p.uv.Add(new Vector2(a * r0, h1));
                }
                for (int c = 0; c < sides; c++) { int q = b + c * 2; p.i.Add(q); p.i.Add(q + 2); p.i.Add(q + 1); p.i.Add(q + 1); p.i.Add(q + 2); p.i.Add(q + 3); }
            }
        }
        /// <summary>A sheet standing from a to b, seen from both sides (its material must not cull).</summary>
        public void Pane(Material m, Vector3 a, Vector3 b, float high) => Face(m, a, b, b + Vector3.up * high, a + Vector3.up * high);

        /// <summary>Only what's drawn in these from here on: the rest is thrown away.</summary>
        public void Keep(System.Func<Material, bool> wanted) { foreach (var q in parts) if (!wanted(q.Key)) { var p = q.Value; p.v.Clear(); p.n.Clear(); p.t.Clear(); p.uv.Clear(); p.i.Clear(); } }
        /// <summary>What was drawn, as a model for ModelStock.</summary>
        public ModelStock.Model Stock(string id, string role)
        {
            var mesh = Mesh(id, out var mats); if (mesh == null) return null; Remember(mesh, mats); mesh.hideFlags = global::HardGraft.Game.Made.Kept; var b = mesh.bounds;
            var m = new ModelStock.Model { id = id, size = b.size, entry = new HGAssetLibrary.Entry { id = id, name = id, role = role, size = b.size } };
            m.parts.Add(new ModelStock.Part { mesh = mesh, mats = mats.ToArray(), at = Vector3.zero, scale = Vector3.one, turn = Quaternion.identity }); return m;
        }

        /// <summary>Its points, for joining many of them together a street away (World/FarJoin.cs): the mesh itself can't be read back.</summary>
        void Remember(UnityEngine.Mesh mesh, List<Material> mats)
        {
            int total = 0; foreach (var m in mats) total += parts[m].v.Count; if (total > World.FarJoin.MostPoints) return;
            var v = new Vector3[total]; var n = new Vector3[total]; var t = new Vector4[total]; var uv = new Vector2[total]; var tri = new int[mats.Count][]; int at = 0;
            for (int k = 0; k < mats.Count; k++) { var p = parts[mats[k]]; p.v.CopyTo(v, at); p.n.CopyTo(n, at); p.t.CopyTo(t, at); p.uv.CopyTo(uv, at); var q = tri[k] = p.i.ToArray(); for (int i = 0; i < q.Length; i++) q[i] += at; at += p.v.Count; }
            World.FarJoin.Remember(mesh, v, n, t, uv, tri);
        }

        /// <summary>Make the object (null if nothing was drawn).</summary>
        public GameObject Finish(string name, Transform parent, ShadowCastingMode shadows, bool receive = true, Matrix4x4? toWorld = null)
        {
            // On the hills: bent to the ground, or each face at its house's level (World/Land.cs).
            var how = toWorld.HasValue ? World.Land.How.Ground : World.Land.now;
            if (how != World.Land.How.Flat) foreach (var kv in parts) { var q = kv.Value; if (q.i.Count == 0) continue; if (how == World.Land.How.House) World.Land.Raise(origin, q.v, q.i); else World.Land.Bend(toWorld ?? Matrix4x4.Translate(origin), q.v, q.n, q.t, q.uv, q.i, kv.Key == TownMaterials.Water); }
            foreach (var kv in parts) Cover.GroundLog.Note(name, origin, kv.Key, kv.Value.v, kv.Value.i);
            var mesh = Mesh(name, out var mats); if (mesh == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false); go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); r.shadowCastingMode = shadows; r.receiveShadows = receive;
            var own = go.AddComponent<OwnMesh>(); own.mesh = mesh; own.draped = how != World.Land.How.Flat;
            return go;
        }
        UnityEngine.Mesh Mesh(string name, out List<Material> mats)
        {
            int total = 0; mats = new List<Material>();
            foreach (var m in order) if (parts[m].i.Count > 0) { mats.Add(m); total += parts[m].v.Count; }
            if (total == 0) return null;
            if (!PlainPoints) return Squeezed(name, mats, total);
            var v = new List<Vector3>(total); var n = new List<Vector3>(total); var t = new List<Vector4>(total); var uv = new List<Vector2>(total);
            foreach (var m in mats) { var p = parts[m]; v.AddRange(p.v); n.AddRange(p.n); t.AddRange(p.t); uv.AddRange(p.uv); }
            var mesh = new UnityEngine.Mesh { name = name, indexFormat = total > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = mats.Count };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(t); mesh.SetUVs(0, uv);
            int at = 0; for (int k = 0; k < mats.Count; k++) { var p = parts[mats[k]]; mesh.SetTriangles(p.i, k, false, at); at += p.v.Count; }
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        // ---- the same points in fewer bytes
        /// <summary>On: points as they used to be kept, 48 bytes each, for a before-and-after measure.</summary>
        public static bool PlainPoints;
        /// <summary>A point in 32 bytes: its place and picture in full, which way it faces to a thirty-thousandth, the way its picture runs to a hundredth.</summary>
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Dot { public Vector3 p; public short nx, ny, nz, nw; public sbyte tx, ty, tz, tw; public Vector2 uv; }
        static readonly VertexAttributeDescriptor[] AsDot =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };
        // Kept from one mesh to the next, so that drawing a cell leaves no rubbish behind it. Main thread only.
        static Vector3[] places = new Vector3[4096], faces = new Vector3[4096]; static Vector4[] runs = new Vector4[4096]; static Vector2[] pictures = new Vector2[4096]; static Dot[] dots = new Dot[4096];
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => PlainPoints = false;
        internal static short Short(float x) { x = x < -1 ? -1 : x > 1 ? 1 : x; return (short)(x * 32767f + (x < 0 ? -0.5f : 0.5f)); }
        internal static sbyte Byte(float x) { x = x < -1 ? -1 : x > 1 ? 1 : x; return (sbyte)(x * 127f + (x < 0 ? -0.5f : 0.5f)); }

        UnityEngine.Mesh Squeezed(string name, List<Material> mats, int total)
        {
            if (places.Length < total) { int room = Mathf.NextPowerOfTwo(total); places = new Vector3[room]; faces = new Vector3[room]; runs = new Vector4[room]; pictures = new Vector2[room]; dots = new Dot[room]; }
            int at = 0, most = 0; foreach (var m in mats) { var p = parts[m]; p.v.CopyTo(places, at); p.n.CopyTo(faces, at); p.t.CopyTo(runs, at); p.uv.CopyTo(pictures, at); at += p.v.Count; most = Mathf.Max(most, p.v.Count); }
            float x0 = float.MaxValue, y0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, z1 = float.MinValue;
            for (int i = 0; i < total; i++)
            {
                ref var d = ref dots[i]; var p = places[i]; var n = faces[i]; var t = runs[i]; d.p = p; d.uv = pictures[i];
                if (p.x < x0) x0 = p.x; if (p.x > x1) x1 = p.x; if (p.y < y0) y0 = p.y; if (p.y > y1) y1 = p.y; if (p.z < z0) z0 = p.z; if (p.z > z1) z1 = p.z;
                d.nx = Short(n.x); d.ny = Short(n.y); d.nz = Short(n.z); d.nw = 0; d.tx = Byte(t.x); d.ty = Byte(t.y); d.tz = Byte(t.z); d.tw = (sbyte)(t.w < 0 ? -127 : 127);
            }
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            // Each material's points are counted from its own first one, so it's the biggest part that decides, not the sum.
            var mesh = new UnityEngine.Mesh { name = name, indexFormat = most > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertexBufferParams(total, AsDot); mesh.SetVertexBufferData(dots, 0, 0, total, 0, quiet); mesh.subMeshCount = mats.Count;
            at = 0; for (int k = 0; k < mats.Count; k++) { var p = parts[mats[k]]; mesh.SetTriangles(p.i, k, false, at); at += p.v.Count; }
            var box = new Bounds(); box.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); mesh.bounds = box; mesh.UploadMeshData(true); return mesh;
        }
    }

    /// <summary>A mesh made for one object goes when it goes: outside play too, or every photograph of the town would leave its meshes behind.</summary>
    [ExecuteAlways] public sealed class OwnMesh : MonoBehaviour
    {
        [System.NonSerialized] public UnityEngine.Mesh mesh;
        /// <summary>Already made to the lie of the land.</summary>
        [System.NonSerialized] public bool draped;
        void OnDestroy() { if (mesh == null) return; if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh); }
    }
}
