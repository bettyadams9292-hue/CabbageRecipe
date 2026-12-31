using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using HardGraft.Game.TownPlan;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;

namespace HardGraft.Game.World
{
    /// <summary>
    /// A street away, a square's lamps, gates, bins and bits are drawn as a few big meshes instead of a couple of hundred small ones: the
    /// same shapes in the same places with the same materials, put together away from the main thread, each at about a triangle to a dot and a
    /// half of the screen from where it takes over. Nothing is taken away: the things themselves only stop being drawn, and are drawn
    /// again before you're within <see cref="Back"/>, so whatever opens, moves or is picked up near you is the thing itself.
    /// </summary>
    public sealed class FarJoin
    {
        /// <summary>On: everything drawn one by one, as before. Works while playing.</summary>
        public static bool Off;
        public const float Away = 74, Back = 64;
        /// <summary>Something bigger than this is worth drawing by itself.</summary>
        public const int MostPoints = 6000;
        /// <summary>For the reports: squares joined now, things standing down, and the points in their place.</summary>
        public static int Squares, Things; public static long Points;

        // ------------------------------------------------------------------------------------------ shapes
        sealed class Shape { public Vector3[] v, n; public Vector4[] t; public Vector2[] uv; public Color32[] c; public int[][] tri; }
        static readonly Dictionary<Mesh, Shape> told = new Dictionary<Mesh, Shape>();
        static readonly Dictionary<(Mesh, int), Shape> read = new Dictionary<(Mesh, int), Shape>();
        static readonly Dictionary<Material, bool> plain = new Dictionary<Material, bool>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { Off = false; Squares = Things = 0; Points = 0; told.Clear(); read.Clear(); plain.Clear(); }

        /// <summary>The points of a mesh that was made here and can't be read back (MeshPen.Stock).</summary>
        public static void Remember(Mesh m, Vector3[] v, Vector3[] n, Vector4[] t, Vector2[] uv, int[][] tri) { if (Application.isPlaying) told[m] = new Shape { v = v, n = n, t = t, uv = uv, tri = tri }; }

        /// <summary>The nearest-looking level that's no finer than can be seen from <see cref="Back"/>, for something this big in the world.</summary>
        static int Level(Mesh m, Vector3 size)
        {
            if (m.lodCount < 2) return 0; float most = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), least = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), mid = size.x + size.y + size.z - most - least, want = Mathf.Clamp(most * mid * 150, 220, 4000);
            for (int l = 0; l < m.lodCount; l++) { long n = 0; for (int k = 0; k < m.subMeshCount; k++) n += m.GetLod(k, l).indexCount; if (n / 3 <= want) return l; }
            return m.lodCount - 1;
        }

        static Shape Of(Mesh m, Vector3 size)
        {
            if (told.TryGetValue(m, out var s)) return s; if (!m.isReadable) return null; int l = Level(m, size); if (read.TryGetValue((m, l), out s)) return s;
            var v = m.vertices; var n = m.normals; var t = m.tangents; var uv = m.uv; var c = m.colors32; var map = new int[v.Length]; for (int i = 0; i < map.Length; i++) map[i] = -1;
            var keep = new List<int>(); s = new Shape { tri = new int[m.subMeshCount][] };
            for (int k = 0; k < s.tri.Length; k++)
            {
                if (m.GetTopology(k) != MeshTopology.Triangles) return read[(m, l)] = null; var q = m.lodCount > 1 ? m.GetTriangles(k, l, true) : m.GetTriangles(k, true);
                for (int i = 0; i < q.Length; i++) { if (map[q[i]] < 0) { map[q[i]] = keep.Count; keep.Add(q[i]); } q[i] = map[q[i]]; } s.tri[k] = q;
            }
            if (keep.Count == 0 || keep.Count > MostPoints || n.Length != v.Length) return read[(m, l)] = null;
            T[] Pick<T>(T[] from) { if (from == null || from.Length != v.Length) return null; var to = new T[keep.Count]; for (int i = 0; i < to.Length; i++) to[i] = from[keep[i]]; return to; }
            s.v = Pick(v); s.n = Pick(n); s.t = Pick(t); s.uv = Pick(uv); s.c = Pick(c); return read[(m, l)] = s;
        }

        /// <summary>Solid, and looks the same whichever object it's part of (Worn.shader is told where each thing stood).</summary>
        static bool Plain(Material m)
        {
            if (m == null || m.shader == null) return false; if (plain.TryGetValue(m, out bool p)) return p; string s = m.shader.name;
            return plain[m] = m.renderQueue < 2900 && (s == "HardGraft/Worn" || s == "Universal Render Pipeline/Lit" || s == "Universal Render Pipeline/Simple Lit" || s == "Universal Render Pipeline/Unlit");
        }

        // ------------------------------------------------------------------------------------------ squares
        struct Piece { public Shape shape; public int part, set; public Matrix4x4 to; public ushort sx, sz; }
        /// <summary>One object to be: what's on one layer with shadows as far as each other's, a part for each material.</summary>
        sealed class Sheet { public int layer; public float reach; public readonly List<Material> mats = new List<Material>(); public readonly List<Piece> pieces = new List<Piece>(); public Dot[] dots; public int[][] tri; public Bounds box; }
        sealed class Entry
        {
            public Transform root; public RectInt cell; public string name; public bool lamps, far, gone, never; public int print;
            public MeshRenderer[] of; public bool[] cast, was; public List<Sheet> sheets; public Task work; public GameObject joined; public MeshRenderer[] shadows; public float[] reach; public long points;
        }
        readonly List<Entry> all = new List<Entry>(); Entry busy; int next;
        readonly List<MeshRenderer> some = new List<MeshRenderer>();

        /// <summary>Of a layer's squares, these are many small things that are much alike.</summary>
        public static bool Wants(IWorldLayer layer) => layer is TownLamps || layer is TownGates || layer is TownSmallThings;

        /// <summary>The things in one square, under one root. After ViewLimits, before ShadowReach: it notes which cast a shadow to begin with.</summary>
        public void Add(Transform root, RectInt cell, List<MeshRenderer> things, bool lamps, string name)
        {
            if (root == null) return; some.Clear();
            foreach (var r in things)
            {
                if (r == null || !r.enabled || r.forceRenderingOff || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || r.HasPropertyBlock()) continue;
                if (r.shadowCastingMode != ShadowCastingMode.On && r.shadowCastingMode != ShadowCastingMode.Off) continue; some.Add(r);
            }
            if (some.Count < 6) return; var e = new Entry { root = root, cell = cell, name = name, lamps = lamps, of = some.ToArray() }; e.cast = new bool[e.of.Length]; e.was = new bool[e.of.Length];
            for (int i = 0; i < e.of.Length; i++) e.cast[i] = e.of[i].shadowCastingMode == ShadowCastingMode.On; all.Add(e); some.Clear();
        }
        public void Remove(Transform root) { for (int i = all.Count - 1; i >= 0; i--) if (all[i].root == root) Drop(i); }
        void Drop(int i) { var e = all[i]; e.gone = true; if (e.far) Count(e, -1); e.far = false; all[i] = all[all.Count - 1]; all.RemoveAt(all.Count - 1); }
        static void Count(Entry e, int by) { Squares += by; Points += by * e.points; foreach (bool w in e.was) if (w) Things += by; }

        /// <summary>Each frame: whatever you're coming up to is itself again at once; one square at a time is put together behind you.</summary>
        public void Step(Vector3 eye)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var e = all[i]; if (e.root == null) { Drop(i); continue; } if (!e.far) continue; float d = Off ? 0 : Cells.Distance(e.cell, eye); if (d < Back) { Near(e); continue; }
                for (int k = 0; k < e.shadows.Length; k++) { bool on = e.shadows[k].shadowCastingMode == ShadowCastingMode.On, want = e.reach[k] > 0 && (ShadowReach.Off || d < e.reach[k] + (on ? 8 : 0)); if (on != want) e.shadows[k].shadowCastingMode = want ? ShadowCastingMode.On : ShadowCastingMode.Off; }
            }
            if (busy != null)
            {
                if (!busy.work.IsCompleted) return; var e = busy; busy = null; if (e.work.IsFaulted) { Debug.LogException(e.work.Exception); e.never = true; } e.work = null;
                if (!e.gone && !e.never && e.root != null && !Off && Cells.Distance(e.cell, eye) >= Back + 2) { Make(e); Far(e); } e.sheets = null; return;
            }
            if (Off) return;
            for (int n = Mathf.Min(24, all.Count); n > 0; n--)
            {
                if (next >= all.Count) next = 0; var e = all[next++]; if (e.far || e.never || Cells.Distance(e.cell, eye) <= Away) continue;
                int print = Print(e); if (e.joined != null && e.print == print) { Far(e); return; }
                if (Begin(e)) { e.print = print; busy = e; } else e.never = true; return;
            }
        }

        /// <summary>Where everything stands: a gate opened since last time, or a thing taken away, and it's put together again.</summary>
        static int Print(Entry e)
        {
            unchecked { int h = 17; foreach (var r in e.of) { if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) { h = h * 31 + 7; continue; } var m = r.localToWorldMatrix; h = h * 31 + m.m03.GetHashCode(); h = h * 31 + m.m13.GetHashCode(); h = h * 31 + m.m23.GetHashCode(); h = h * 31 + m.m00.GetHashCode(); h = h * 31 + m.m02.GetHashCode(); } return h; }
        }

        bool Begin(Entry e)
        {
            var sheets = new List<Sheet>(); var home = Matrix4x4.Translate(new Vector3(-e.cell.xMin, 0, -e.cell.yMin)); int joined = 0;
            for (int i = 0; i < e.of.Length; i++)
            {
                e.was[i] = false; var r = e.of[i]; if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue; var f = r.GetComponent<MeshFilter>(); var mesh = f != null ? f.sharedMesh : null; if (mesh == null) continue;
                var mats = r.sharedMaterials; if (mats.Length != mesh.subMeshCount) continue; bool ok = true; foreach (var m in mats) ok &= Plain(m); if (!ok) continue;
                var box = r.bounds; var shape = Of(mesh, box.size); if (shape == null) continue; float reach = e.cast[i] ? ShadowReach.Of(box, e.lamps) : 0; if (reach <= ShadowReach.Small && !ShadowReach.Off) reach = 0;
                Sheet s = null; foreach (var q in sheets) if (q.layer == r.gameObject.layer && q.reach == reach) { s = q; break; } if (s == null) sheets.Add(s = new Sheet { layer = r.gameObject.layer, reach = reach });
                var to = home * r.localToWorldMatrix; var at = r.transform.position; ushort sx = Mathf.FloatToHalf(Mathf.Floor(at.x * 0.5f)), sz = Mathf.FloatToHalf(Mathf.Floor(at.z * 0.5f));
                for (int k = 0; k < mats.Length; k++) { int set = s.mats.IndexOf(mats[k]); if (set < 0) { set = s.mats.Count; s.mats.Add(mats[k]); } s.pieces.Add(new Piece { shape = shape, part = k, set = set, to = to, sx = sx, sz = sz }); }
                e.was[i] = true; joined++;
            }
            if (joined < 4) return false; e.sheets = sheets; e.work = Task.Run(() => { foreach (var s in sheets) Draw(s); }); return true;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Dot { public Vector3 p; public short nx, ny, nz, nw; public sbyte tx, ty, tz, tw; public Color32 c; public Vector2 uv; public ushort sx, sz, own, none; }
        static readonly VertexAttributeDescriptor[] AsDot =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, VertexAttributeFormat.Float16, 4),
        };
        const ushort One = 0x3C00;   // 1, as half a float

        /// <summary>Away from the main thread: every piece where it stands. Only plain sums, nothing of Unity's own.</summary>
        static void Draw(Sheet s)
        {
            var dots = new List<Dot>(); var tri = new List<int>[s.mats.Count]; for (int k = 0; k < tri.Length; k++) tri[k] = new List<int>(); Vector3 lo = Vector3.one * float.MaxValue, hi = -lo; var map = new int[MostPoints];
            foreach (var q in s.pieces)
            {
                var g = q.shape; var m = q.to; var list = tri[q.set]; var t = g.tri[q.part]; for (int i = 0; i < g.v.Length; i++) map[i] = -1;
                Vector3 cx = m.GetColumn(0), cy = m.GetColumn(1), cz = m.GetColumn(2); bool turned = Vector3.Dot(Vector3.Cross(cx, cy), cz) < 0;
                // Faces turn by the inverse's transpose: the stretch divided out, not multiplied in.
                Vector3 ux = Vector3.Cross(cy, cz), uy = Vector3.Cross(cz, cx), uz = Vector3.Cross(cx, cy); if (turned) { ux = -ux; uy = -uy; uz = -uz; }
                for (int i = 0; i < t.Length; i++)
                {
                    int a = t[i]; if (map[a] >= 0) continue; map[a] = dots.Count; var p = m.MultiplyPoint3x4(g.v[a]); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); var n = g.n[a]; n = (ux * n.x + uy * n.y + uz * n.z).normalized;
                    var d = new Dot { p = p, nx = MeshPen.Short(n.x), ny = MeshPen.Short(n.y), nz = MeshPen.Short(n.z), tx = 127, tw = 127, c = g.c != null ? g.c[a] : new Color32(255, 255, 255, 255), uv = g.uv != null ? g.uv[a] : Vector2.zero, sx = q.sx, sz = q.sz, own = One };
                    if (g.t != null) { var w = g.t[a]; var u = (cx * w.x + cy * w.y + cz * w.z).normalized; d.tx = MeshPen.Byte(u.x); d.ty = MeshPen.Byte(u.y); d.tz = MeshPen.Byte(u.z); d.tw = (sbyte)(w.w < 0 != turned ? -127 : 127); }
                    dots.Add(d);
                }
                for (int i = 0; i + 2 < t.Length; i += 3) { list.Add(map[t[i]]); list.Add(map[t[turned ? i + 2 : i + 1]]); list.Add(map[t[turned ? i + 1 : i + 2]]); }
            }
            s.dots = dots.ToArray(); s.tri = new int[tri.Length][]; for (int k = 0; k < tri.Length; k++) s.tri[k] = tri[k].ToArray(); if (s.dots.Length > 0) s.box.SetMinMax(lo, hi);
        }

        void Make(Entry e)
        {
            if (e.joined != null) UnityEngine.Object.Destroy(e.joined);
            e.joined = new GameObject(e.name + " joined"); var top = e.joined.transform; top.SetParent(e.root, false); top.SetPositionAndRotation(new Vector3(e.cell.xMin, 0, e.cell.yMin), Quaternion.identity); e.points = 0;
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; var rs = new List<MeshRenderer>(); var reach = new List<float>();
            foreach (var s in e.sheets)
            {
                int n = s.dots.Length; if (n == 0) continue; var m = new Mesh { name = e.joined.name, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertexBufferParams(n, AsDot); m.SetVertexBufferData(s.dots, 0, 0, n, 0, quiet); m.subMeshCount = s.tri.Length;
                for (int k = 0; k < s.tri.Length; k++) m.SetTriangles(s.tri[k], k, false); m.bounds = s.box; m.UploadMeshData(true);
                var go = new GameObject("part") { layer = s.layer }; go.transform.SetParent(top, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = s.mats.ToArray(); r.shadowCastingMode = s.reach > 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                go.AddComponent<OwnMesh>().mesh = m; rs.Add(r); reach.Add(s.reach); e.points += n;
            }
            e.shadows = rs.ToArray(); e.reach = reach.ToArray();
        }

        static void Far(Entry e) { e.far = true; if (!e.joined.activeSelf) e.joined.SetActive(true); for (int i = 0; i < e.of.Length; i++) if (e.was[i] && e.of[i] != null) e.of[i].enabled = false; Count(e, 1); }
        static void Near(Entry e) { e.far = false; for (int i = 0; i < e.of.Length; i++) if (e.was[i] && e.of[i] != null) e.of[i].enabled = true; if (e.joined != null) e.joined.SetActive(false); Count(e, -1); }
    }
}
