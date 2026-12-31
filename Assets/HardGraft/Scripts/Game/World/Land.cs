using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using UnityEngine;

namespace HardGraft.Game.World
{
    /// <summary>A layer that puts everything at its true height itself.</summary>
    public interface ITrueHeight { }

    /// <summary>
    /// The lie of the land (Resources/World/land.bytes, made by Tools/Town/land.py): how high the ground is, everywhere in
    /// town. Everything is laid out flat, in plan, and the fights, traffic and people still reckon flat; this lifts what's
    /// drawn and what's solid onto the hills. Ground, walls and hedges bend to it; a house stands level, stepping with the
    /// slope on its own footings. Nothing under it (interiors are far off the map) or without a land file: 0.
    /// </summary>
    public static class Land
    {
        static ushort[] h; static float x0, z0, step, unit, low; static int nx, nz; static bool tried; static Vector3[] reach;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { h = null; tried = false; pads.Clear(); big = null; if (sheet != null) Object.DestroyImmediate(sheet); sheet = null; }

        static bool Ready()
        {
            if (h != null) return true; if (tried) return false; tried = true;
            var t = Resources.Load<TextAsset>("World/land"); if (t == null) return false; var b = t.bytes;
            using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(b)); int kind = r.ReadInt32(); if (kind != 0x4C414E44 && kind != 0x4C414E45) return false;
            x0 = r.ReadSingle(); z0 = r.ReadSingle(); nx = r.ReadInt32(); nz = r.ReadInt32(); step = r.ReadSingle(); unit = r.ReadSingle(); int head = 28; low = 0; if (kind == 0x4C414E45) { low = r.ReadSingle(); head = 32; }
            var a = new ushort[nx * nz]; System.Buffer.BlockCopy(b, head, a, 0, a.Length * 2);
            var l = new List<Vector3>(); var w = Resources.Load<TextAsset>("World/waters"); if (w != null) foreach (var line in w.text.Split('\n')) { var f = line.Trim().Split(' '); if (f.Length == 4 && f[0] == "reach") l.Add(new Vector3(N(f[1]), N(f[3]), N(f[2]))); }
            reach = l.ToArray(); h = a; return true;
            float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Metres above the river.</summary>
        public static float At(float x, float z)
        {
            if (!Ready()) return 0; float u = (x - x0) / step, v = (z - z0) / step; if (u > nx + 600 || v > nz + 600) return 0;   // an interior
            u = Mathf.Clamp(u, 0, nx - 1.001f); v = Mathf.Clamp(v, 0, nz - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * nx + i;
            return ((h[k] * (1 - u) + h[k + 1] * u) * (1 - v) + (h[k + nx] * (1 - u) + h[k + nx + 1] * u) * v) * unit + low;
        }
        public static float At(Vector3 p) => At(p.x, p.z);
        static Texture2D sheet; static readonly int Sheet = Shader.PropertyToID("_HGLand"), SheetAt = Shader.PropertyToID("_HGLandAt"), SheetSize = Shader.PropertyToID("_HGLandSize");
        /// <summary>Give the shaders the lie of the land, for what they stand on it themselves (Cover/Cover.shader).</summary>
        public static void Show()
        {
            if (!Ready()) { Shader.SetGlobalVector(SheetSize, Vector4.zero); return; } if (sheet == null) { sheet = new Texture2D(nx, nz, TextureFormat.R16, false, true) { name = "lie of the land", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = global::HardGraft.Game.Made.Kept }; sheet.SetPixelData(h, 0); sheet.Apply(false, true); }
            Shader.SetGlobalTexture(Sheet, sheet); Shader.SetGlobalVector(SheetAt, new Vector4(x0, z0, 1 / step, low)); Shader.SetGlobalVector(SheetSize, new Vector4(nx, nz, unit * 65535, step));
        }
        /// <summary>The level a canal's water keeps through a lock, whatever its banks do; elsewhere the ground's.</summary>
        public static float Water(float x, float z)
        {
            if (!Ready()) return 0; float best = 49, y = 0;
            for (int i = 1; i < reach.Length; i++)
            {
                Vector3 a = reach[i - 1], b = reach[i]; float ux = b.x - a.x, uz = b.z - a.z, l = ux * ux + uz * uz; if (l > 40 || l < 1e-4f) continue; float t = Mathf.Clamp01(((x - a.x) * ux + (z - a.z) * uz) / l);
                float dx = x - a.x - ux * t, dz = z - a.z - uz * t, r = dx * dx + dz * dz; if (r < best) { best = r; y = Mathf.Lerp(a.y, b.y, t); }
            }
            return best < 49 ? y : At(x, z);
        }
        /// <summary>How much it climbs going east, and going north, a metre.</summary>
        public static Vector2 Slope(float x, float z) => new Vector2(At(x + 2, z) - At(x - 2, z), At(x, z + 2) - At(x, z - 2)) / 4;
        public static Vector3 Normal(float x, float z) { var s = Slope(x, z); return new Vector3(-s.x, 1, -s.y).normalized; }
        /// <summary>Something on wheels, laid flat in plan: put on the ground and tipped with it.</summary>
        public static void Sit(ref Vector3 at, ref Quaternion turn)
        {
            if (!Ready()) return; var f = turn * Vector3.forward; var u = Normal(at.x, at.z); at.y += At(at.x, at.z); f = Vector3.ProjectOnPlane(f, u); if (f.sqrMagnitude > 1e-4f) turn = Quaternion.LookRotation(f, u);
        }

        // ------------------------------------------------------------------------------------------ houses
        /// <summary>A building's level: its floor is at its highest corner, so the ground never comes in at a door.</summary>
        public readonly struct Pad
        {
            public readonly Vector2 at, right, front; public readonly float hx, hz, up, low;
            public Pad(Vector2 at, float yaw, float hx, float hz)
            {
                this.at = at; float a = yaw * Mathf.Deg2Rad; front = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); right = new Vector2(front.y, -front.x); this.hx = hx; this.hz = hz; float hi = At(at.x, at.y), lo = hi;
                for (int i = 0; i < 4; i++) { var c = at + right * ((i & 1) == 0 ? hx - 0.3f : 0.3f - hx) + front * (i < 2 ? hz - 0.3f : 0.3f - hz); float y = At(c.x, c.y); hi = Mathf.Max(hi, y); lo = Mathf.Min(lo, y); }
                up = hi; low = lo;
            }
            /// <summary>How far outside its walls a point is (less than 0 inside).</summary>
            public float Out(float x, float z) { var d = new Vector2(x, z) - at; return Mathf.Max(Mathf.Abs(Vector2.Dot(d, right)) - hx, Mathf.Abs(Vector2.Dot(d, front)) - hz); }
        }
        static List<Pad> big;
        static readonly Dictionary<RectInt, List<Pad>> pads = new Dictionary<RectInt, List<Pad>>();
        public static Pad PadOf(TownData d, TownData.Plot p)
        {
            string id = d.models[p.model]; Vector3 s; if (TownBuildings.Drawn(id)) s = TownBuildings.WorksSize(id == "unit"); else { var m = ModelStock.Get(id); s = m != null ? m.size : new Vector3(6, 6, 8); }
            return new Pad(p.house, p.yaw, s.x / 2, s.z / 2);
        }
        public static List<Pad> PadsIn(RectInt cell)
        {
            if (pads.TryGetValue(cell, out var l)) return l; pads[cell] = l = new List<Pad>(); var d = TownData.Load(); if (d == null) return l;
            foreach (int i in d.plotsIn.In(cell)) if (d.plots[i].half != 2) l.Add(PadOf(d, d.plots[i]));
            // One of the big ones may reach in here from a square away (a school is seventy metres long): it's in the list of every square it touches.
            if (big == null) { big = new List<Pad>(); foreach (var p in d.plots) if (Estates.Is(d.models[p.model])) { var q = PadOf(d, p); if (q.hx > 12 || q.hz > 12) big.Add(q); } }
            foreach (var q in big) { float r = Mathf.Sqrt(q.hx * q.hx + q.hz * q.hz) + 2; if (cell.Contains(new Vector2Int(Mathf.FloorToInt(q.at.x), Mathf.FloorToInt(q.at.y)))) continue; float dx = Mathf.Max(cell.xMin - q.at.x, q.at.x - cell.xMax), dz = Mathf.Max(cell.yMin - q.at.y, q.at.y - cell.yMax); if (dx < r && dz < r) l.Add(q); }
            return l;
        }
        /// <summary>For something fixed to a house: that house's level (the ground's, where there isn't one).</summary>
        public static float Built(float x, float z)
        {
            if (!Ready()) return 0; float best = 1.6f, y = 0; bool got = false;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                var c = Cells.At(new Vector3(x + a * 14, 0, z + b * 14)); if (a != 0 || b != 0) { var here = Cells.At(new Vector3(x, 0, z)); if (c.Equals(here)) continue; }
                foreach (var p in PadsIn(c)) { float o = p.Out(x, z); if (o < best) { best = o; y = p.up; got = true; } }
            }
            return got ? y : At(x, z);
        }

        // ------------------------------------------------------------------------------------------ what's being built
        public enum How { Flat, Ground, House }
        /// <summary>How what's drawn now is lifted: set round a layer's work by the streamer.</summary>
        public static How now;
        static readonly HashSet<System.Type> onHouses = new HashSet<System.Type> { typeof(TownBuildings), typeof(TownWindows), typeof(TownWindowFrames), typeof(TownNumbers), typeof(TownShopSigns), typeof(TownShopfronts), typeof(TownShopFit), typeof(TownShopDetail) };
        public static How For(IWorldLayer l) => !Ready() ? How.Flat : l is ITrueHeight ? How.Flat : onHouses.Contains(l.GetType()) ? How.House : How.Ground;

        /// <summary>Lift what a layer has put under its parent since last time.</summary>
        public static void Drape(Transform root, ref int from, How how)
        {
            int n = root.childCount; if (how == How.Flat) { from = n; return; }
            for (; from < n; from++)
            {
                var t = root.GetChild(from); if (t.TryGetComponent<OwnMesh>(out var own) && own.draped) continue;
                var p = t.position; float y = how == How.House ? Built(p.x, p.z) : At(p.x, p.z); if (y != 0) t.position = new Vector3(p.x, p.y + y, p.z);
            }
        }

        // ------------------------------------------------------------------------------------------ bending
        static readonly List<float> hy = new List<float>(); static readonly List<int> cut = new List<int>(); static readonly Stack<(int, int, int, int)> todo = new Stack<(int, int, int, int)>(); static readonly Dictionary<long, int> mids = new Dictionary<long, int>();
        /// <summary>
        /// Bend a flat mesh over the land: long edges are cut where the ground between their ends isn't straight, by a rule
        /// that depends on the edge alone, so neighbours never part. The lists are changed in place; the matrix takes them to the world.
        /// </summary>
        public static void Bend(Matrix4x4 world, List<Vector3> v, List<Vector3> n, List<Vector4> t, List<Vector2> uv, List<int> tri, bool water = false)
        {
            if (!Ready() || tri.Count == 0) return; float At(float x, float z) => water ? Water(x, z) : Land.At(x, z); hy.Clear(); cut.Clear(); mids.Clear(); todo.Clear(); var up = world.inverse.MultiplyVector(Vector3.up);
            Vector3 W(int i) => world.MultiplyPoint3x4(v[i]);
            for (int i = 0; i < v.Count; i++) { var p = W(i); hy.Add(At(p.x, p.z)); }
            bool Split(int a, int b, out float len)
            {
                var p = W(a); var q = W(b); float dx = q.x - p.x, dz = q.z - p.z; len = dx * dx + dz * dz; if (len < 9) return false; if (len > 400) return true;
                float m = At((p.x + q.x) / 2, (p.z + q.z) / 2); if (Mathf.Abs(m - (hy[a] + hy[b]) / 2) > 0.012f) return true; if (len < 64) return false;
                float m1 = At(p.x + dx / 4, p.z + dz / 4), m2 = At(p.x + dx * 0.75f, p.z + dz * 0.75f); return Mathf.Abs(m1 - (hy[a] * 0.75f + hy[b] * 0.25f)) > 0.012f || Mathf.Abs(m2 - (hy[a] * 0.25f + hy[b] * 0.75f)) > 0.012f;
            }
            int Mid(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a; if (mids.TryGetValue(k, out int m)) return m; m = v.Count; mids[k] = m;
                v.Add((v[a] + v[b]) / 2); n.Add((n[a] + n[b]).normalized); if (t != null) { var s = (t[a] + t[b]) / 2; s.w = t[a].w; t.Add(s); } uv.Add((uv[a] + uv[b]) / 2); var p = W(m); hy.Add(At(p.x, p.z)); return m;
            }
            for (int i = 0; i < tri.Count; i += 3)
            {
                todo.Push((tri[i], tri[i + 1], tri[i + 2], 0));
                while (todo.Count > 0)
                {
                    var (a, b, c, deep) = todo.Pop();
                    // A sliver with its corners in a line would be cut for ever: it's left as it is.
                    if (deep >= 18 || Vector3.Cross(v[b] - v[a], v[c] - v[a]).sqrMagnitude < 4e-6f) { cut.Add(a); cut.Add(b); cut.Add(c); continue; }
                    deep++; bool ab = Split(a, b, out float l0), bc = Split(b, c, out float l1), ca = Split(c, a, out float l2); if (!ab) l0 = -1; if (!bc) l1 = -1; if (!ca) l2 = -1;
                    if (!ab && !bc && !ca) { cut.Add(a); cut.Add(b); cut.Add(c); continue; }
                    if (l0 >= l1 && l0 >= l2) { int m = Mid(a, b); todo.Push((a, m, c, deep)); todo.Push((m, b, c, deep)); } else if (l1 >= l2) { int m = Mid(b, c); todo.Push((a, b, m, deep)); todo.Push((a, m, c, deep)); } else { int m = Mid(c, a); todo.Push((a, b, m, deep)); todo.Push((m, b, c, deep)); }
                }
            }
            tri.Clear(); tri.AddRange(cut);
            for (int i = 0; i < v.Count; i++)
            {
                if (n[i].y > 0.5f) { var p = W(i); var s = Slope(p.x, p.z); n[i] = (n[i] - world.inverse.MultiplyVector(new Vector3(s.x, 0, s.y)) * n[i].y).normalized; }
                v[i] += up * hy[i];
            }
        }

        static bool[] done = new bool[4096];
        /// <summary>Lift each face of a mesh drawn on houses to its own house's level.</summary>
        public static void Raise(Vector3 origin, List<Vector3> v, List<int> tri)
        {
            if (!Ready()) return; if (done.Length < v.Count) done = new bool[v.Count * 2]; System.Array.Clear(done, 0, v.Count);
            for (int i = 0; i < tri.Count; i += 3)
            {
                int a = tri[i], b = tri[i + 1], c = tri[i + 2]; if (done[a] && done[b] && done[c]) continue;
                // A face's second triangle goes with its first.
                float y; if (done[a] || done[b] || done[c]) y = lastY; else { var m = (v[a] + v[b] + v[c]) / 3 + origin; y = Built(m.x, m.z); } lastY = y;
                Up(a); Up(b); Up(c); void Up(int k) { if (done[k]) return; done[k] = true; var p = v[k]; p.y += y; v[k] = p; }
            }
        }
        static float lastY;

        // ------------------------------------------------------------------------------------------ the game's own streets
        /// <summary>A street of the game's, laid flat from its level: bend its ground, lift everything on it, and put footings under its buildings.</summary>
        public static void Street(GameObject street)
        {
            if (!Ready()) return; var brick = TownMaterials.Get("BrickSoot");
            stood.Clear();
            // The buildings first: what's fixed to one (its sign, its shutter, its steps) goes up with it.
            for (int pass = 0; pass < 2; pass++) foreach (Transform holder in street.transform) foreach (Transform side in holder) foreach (Transform group in side)
            {
                if (group.name == "buildings" != (pass == 0)) continue;
                if (group.name == "ground") { foreach (var mf in group.GetComponentsInChildren<MeshFilter>()) Remake(mf); continue; }
                if (group.TryGetComponent<OwnMesh>(out var own)) { if (!own.draped) Lift(group, false, null); continue; }
                bool built = group.name == "buildings"; for (int i = group.childCount - 1; i >= 0; i--) Lift(group.GetChild(i), built, brick);
            }
        }
        struct Stood { public Vector3 at, u, f; public float w, d, y; }
        static readonly List<Stood> stood = new List<Stood>();
        static void Remake(MeshFilter mf)
        {
            var m = mf.sharedMesh; if (m == null || !m.isReadable) return; var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); m.GetVertices(v); m.GetNormals(n); m.GetUVs(0, uv); var tri = new List<int>(m.triangles);
            Bend(mf.transform.localToWorldMatrix, v, n, null, uv, tri); m.Clear(); if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds(); m.RecalculateTangents();
        }
        static void Lift(Transform t, bool building, Material footing)
        {
            Bounds b = default; bool any = false; void Grow(Bounds q) { if (any) b.Encapsulate(q); else { b = q; any = true; } }
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (r.bounds.size != Vector3.zero) Grow(r.bounds);
            foreach (var c in t.GetComponentsInChildren<BoxCollider>(true)) { var q = new Bounds(c.transform.TransformPoint(c.center), Vector3.zero); for (int i = 0; i < 8; i++) q.Encapsulate(c.transform.TransformPoint(c.center + Vector3.Scale(c.size / 2, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))); Grow(q); }
            var p = t.position;
            if (!any) { t.position = p + Vector3.up * At(p.x, p.z); return; }
            // A holder of many things along the street: each on its own.
            if (Mathf.Max(b.size.x, b.size.z) > 30 && t.childCount > 1 && t.GetComponent<Renderer>() == null) { for (int i = t.childCount - 1; i >= 0; i--) Lift(t.GetChild(i), building, footing); return; }
            float y = At(b.center.x, b.center.z), low = y; if (!building) foreach (var q in stood) { var o = b.center - q.at; if (Mathf.Abs(Vector3.Dot(o, q.u)) < q.w / 2 && Mathf.Abs(Vector3.Dot(o, q.f)) < q.d / 2 + 0.45f) { t.position = p + Vector3.up * q.y; return; } }
            bool foot = building && b.size.y > 2.2f && b.min.y < 0.4f;
            if (foot)
            {
                // Its own four corners, in its own frame (the street runs any way it likes).
                float hi = y; var size = b.size; var f = t.parent.forward; var u = t.parent.right; float ax = Mathf.Abs(u.x), az = Mathf.Abs(u.z), det = ax * ax - az * az, w = size.x, dd = size.z;
                if (Mathf.Abs(det) > 0.2f) { w = (size.x * ax - size.z * az) / det; dd = (size.z * ax - size.x * az) / det; }
                w = Mathf.Clamp(w, 1, 40); dd = Mathf.Clamp(dd, 1, 30);
                for (int i = -1; i <= 1; i += 2) for (int j = -1; j <= 1; j += 2) { var c = b.center + u * (i * w / 2) + f * (j * dd / 2); float q = At(c.x, c.z); hi = Mathf.Max(hi, q); low = Mathf.Min(low, q); }
                y = hi - 0.03f; stood.Add(new Stood { at = b.center, u = u, f = f, w = w, d = dd, y = y });
                if (y - low > 0.05f && footing != null)
                {
                    var pen = new MeshPen(); pen.Begin(Vector3.zero); pen.Box(footing, Vector3.zero, Vector3.right, w - 0.14f, y - low + 0.3f, Mathf.Max(0.5f, dd - 0.9f)); var go = pen.Finish("footing", t.parent, UnityEngine.Rendering.ShadowCastingMode.Off);
                    if (go != null) go.transform.SetPositionAndRotation(new Vector3(b.center.x, low - 0.28f, b.center.z), t.parent.rotation);
                }
            }
            t.position = p + Vector3.up * y;
        }
    }
}
