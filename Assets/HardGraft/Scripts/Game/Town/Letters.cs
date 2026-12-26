using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The sign writer: letters that stand out from the board with a bevelled edge, in the typeface the brand book gives each business (heavy, serif, serifItalic, rounded, script,
    /// condensed, stencil, italic; "plain" for small print). The outlines were baked from open fonts by Tools/Signs/letters.py into Resources/World/letters.bytes.
    /// </summary>
    public static class Letters
    {
        sealed class Glyph { public float wide; public int[] ends, tri; public Vector2[] edge, face; }
        static Dictionary<string, Dictionary<char, Glyph>> faces;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => faces = null;

        static Dictionary<char, Glyph> Face(string name)
        {
            if (faces == null)
            {
                faces = new Dictionary<string, Dictionary<char, Glyph>>(); var t = Resources.Load<TextAsset>("World/letters"); if (t == null) return null;
                using var r = new BinaryReader(new MemoryStream(t.bytes)); int n = r.ReadInt32();
                for (int i = 0; i < n; i++)
                {
                    string s = Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16())); var all = faces[s] = new Dictionary<char, Glyph>(); int m = r.ReadInt32();
                    for (int k = 0; k < m; k++)
                    {
                        char c = (char)r.ReadUInt16(); var g = new Glyph { wide = r.ReadSingle() }; g.ends = new int[r.ReadUInt16()]; int v = r.ReadUInt16(); g.tri = new int[r.ReadUInt16()]; g.edge = new Vector2[v]; g.face = new Vector2[v];
                        for (int q = 0; q < g.ends.Length; q++) g.ends[q] = r.ReadUInt16(); for (int q = 0; q < v; q++) { g.edge[q] = new Vector2(r.ReadSingle(), r.ReadSingle()); g.face[q] = new Vector2(r.ReadSingle(), r.ReadSingle()); } for (int q = 0; q < g.tri.Length; q++) g.tri[q] = r.ReadUInt16(); all[c] = g;
                    }
                }
            }
            return faces.TryGetValue(name ?? "heavy", out var f) || faces.TryGetValue("heavy", out f) ? f : null;
        }

        /// <summary>As it would be painted: script and italic serif need small letters after the first, or they can't be read.</summary>
        public static string Suit(string face, string text)
        {
            if (!(face is "script" or "serifItalic" or "bread" or "caff" or "sharp" or "bloom" or "didone" or "pacific" or "brush" or "satin" or "spartan" or "pop")) return text; var b = new StringBuilder(text.Length); bool first = true;
            foreach (char c in text) { b.Append(first ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c)); first = !(char.IsLetterOrDigit(c) || c == '’' || c == '\'') ; }
            return b.ToString();
        }
        /// <summary>How wide a line comes out, with capitals one metre tall.</summary>
        public static float Measure(string face, string text, float gap = 0.03f) { var f = Face(face); return f == null || string.IsNullOrEmpty(text) ? 0 : Wide(f, Suit(face, text), gap); }
        static float Wide(Dictionary<char, Glyph> f, string text, float gap) { float w = 0; foreach (char c in text) if (f.TryGetValue(c, out var g) || f.TryGetValue(c == '’' ? '\'' : ' ', out g)) w += g.wide + gap; return w - gap; }

        /// <summary>
        /// Write a line, its middle at <paramref name="u"/>, <paramref name="y"/> on a board whose face is at <paramref name="z"/>. Capitals are <paramref name="cap"/> tall unless that's wider than
        /// <paramref name="room"/>: then they're condensed a little, and after that made smaller. Gives back how tall they came out.
        /// </summary>
        public static float Write(Joinery j, string face, string text, float u, float y, float z, float cap, float deep, float room, Color front, Color side, float glow = 0, float gap = 0.03f, bool plain = false)
        {
            var f = Face(face); if (f == null || string.IsNullOrEmpty(text)) return 0; text = Suit(face, text); float w = Wide(f, text, gap), sx = 1; if (w * cap > room) { sx = Mathf.Max(0.80f, room / (w * cap)); if (w * cap * sx > room) cap *= room / (w * cap * sx); }
            float x = u - w * cap * sx / 2, foot = y - cap / 2, bevel = Mathf.Min(deep * 0.45f, cap * 0.02f + 0.001f);
            foreach (char c in text)
            {
                if (!f.TryGetValue(c, out var g) && !f.TryGetValue(c == '’' ? '\'' : ' ', out g)) continue; float x0 = x; Vector3 E(int i) => new Vector3(-(x0 + g.edge[i].x * cap * sx), foot + g.edge[i].y * cap, 0); Vector3 I(int i) => new Vector3(-(x0 + g.face[i].x * cap * sx), foot + g.face[i].y * cap, z + (plain ? 0.001f + deep * 0.4f : deep));
                j.Ink(front, 0.42f, glow); int b = j.Count; for (int i = 0; i < g.face.Length; i++) j.Point(I(i), Vector3.forward); for (int i = 0; i < g.tri.Length; i += 3) j.Tri(b + g.tri[i], b + g.tri[i + 1], b + g.tri[i + 2]);
                if (plain) { x += (g.wide + gap) * cap * sx; continue; } j.Ink(side, 0.42f, glow * 0.6f); int start = 0;
                foreach (int end in g.ends)
                {
                    int n = end - start; var nrm = new Vector2[n]; for (int i = 0; i < n; i++) { var d = g.edge[start + (i + 1) % n] - g.edge[start + i]; nrm[i] = new Vector2(d.y / Mathf.Max(sx, 0.1f), -d.x).normalized; }
                    for (int i = 0; i < n; i++)
                    {
                        int p = start + i, q = start + (i + 1) % n; Vector2 m = nrm[i], a = nrm[(i + n - 1) % n], c1 = nrm[(i + 1) % n]; a = Vector2.Dot(a, m) > 0.7f ? (a + m).normalized : m; c1 = Vector2.Dot(c1, m) > 0.7f ? (c1 + m).normalized : m;
                        Vector3 A = E(p), B = E(q), na = new Vector3(-a.x, a.y, 0), nb = new Vector3(-c1.x, c1.y, 0), up = Vector3.forward; Vector3 At(Vector3 v, float d) { v.z = d; return v; }
                        j.Quad(At(A, z), At(B, z), At(B, z + deep - bevel), At(A, z + deep - bevel), na, nb, nb, na); j.Quad(At(A, z + deep - bevel), At(B, z + deep - bevel), I(q), I(p), (na + up).normalized, (nb + up).normalized, (nb + up).normalized, (na + up).normalized);
                    }
                    start = end;
                }
                x += (g.wide + gap) * cap * sx;
            }
            return cap;
        }
    }

    /// <summary>
    /// Shopfitting and signs drawn into one mesh with one material (Look/Shopfront.shader: the colour, the shine and whether it lights up are in the points), plus the glass
    /// and what's behind it. Across is u, to the right as you stand looking at the shop; z is out towards you.
    /// </summary>
    public sealed class Joinery
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> col = new List<Color>(); readonly List<Vector2> uv = new List<Vector2>(), fit = new List<Vector2>(); readonly List<int> tri = new List<int>(), glass = new List<int>(); readonly Dictionary<Material, List<int>> shown = new Dictionary<Material, List<int>>();
        Color ink; Vector2 how; static Material paint, pane;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => paint = pane = null;
        static Material Of(ref Material m, string shader) { if (m == null) { var s = Resources.Load<Shader>("Look/" + shader); if (s == null) return null; m = new Material(s) { name = shader, hideFlags = Made.Kept, enableInstancing = true }; m.SetTexture("_Noise", TownMaterials.Grass.GetTexture("_Noise")); } return m; }
        public int Count => v.Count;
        /// <summary>The paint from here on: colour, how shiny, and how much of it shines after dark.</summary>
        public void Ink(Color c, float shine = 0.35f, float glow = 0) { ink = c.linear; how = new Vector2(shine, glow); }
        /// <summary>Turned and moved from here on (null: square on again).</summary>
        public Matrix4x4? turn;
        public void Point(Vector3 p, Vector3 nrm, Vector2 t = default) { if (turn is Matrix4x4 q) { p = q.MultiplyPoint3x4(p); nrm = q.MultiplyVector(nrm); } v.Add(p); n.Add(nrm); col.Add(ink); uv.Add(t); fit.Add(how); }
        public void Tri(int a, int b, int c) => Tri(tri, a, b, c);
        void Tri(List<int> to, int a, int b, int c) { bool turn = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n[a] + n[b] + n[c]) < 0; to.Add(a); to.Add(turn ? c : b); to.Add(turn ? b : c); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd) { int k = v.Count; Point(a, na); Point(b, nb); Point(c, nc); Point(d, nd); Tri(tri, k, k + 1, k + 2); Tri(tri, k, k + 2, k + 3); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nrm) => Quad(a, b, c, d, nrm, nrm, nrm, nrm);
        static Vector3 P(float u, float y, float z) => new Vector3(-u, y, z);
        /// <summary>A length of timber, metal or stone with its front edges taken off so they catch the light. Its back is against something and isn't drawn.</summary>
        public void Box(float u0, float u1, float y0, float y1, float z0, float z1, float soft = 0.006f)
        {
            if (u1 - u0 < 0.001f || y1 - y0 < 0.001f) return; float b = Mathf.Min(soft, Mathf.Min(Mathf.Min(u1 - u0, y1 - y0) * 0.3f, (z1 - z0) * 0.5f)); Vector3 f = Vector3.forward, l = Vector3.right, up = Vector3.up; float zb = z1 - b;
            Quad(P(u0 + b, y0 + b, z1), P(u1 - b, y0 + b, z1), P(u1 - b, y1 - b, z1), P(u0 + b, y1 - b, z1), f);
            if (b > 0.0005f)
            {
                Quad(P(u0, y0, zb), P(u0 + b, y0 + b, z1), P(u0 + b, y1 - b, z1), P(u0, y1, zb), (f + l).normalized); Quad(P(u1 - b, y0 + b, z1), P(u1, y0, zb), P(u1, y1, zb), P(u1 - b, y1 - b, z1), (f - l).normalized);
                Quad(P(u0 + b, y1 - b, z1), P(u1 - b, y1 - b, z1), P(u1, y1, zb), P(u0, y1, zb), (f + up).normalized); Quad(P(u0, y0, zb), P(u1, y0, zb), P(u1 - b, y0 + b, z1), P(u0 + b, y0 + b, z1), (f - up).normalized);
            }
            Quad(P(u0, y0, z0), P(u0, y0, zb), P(u0, y1, zb), P(u0, y1, z0), l); Quad(P(u1, y0, zb), P(u1, y0, z0), P(u1, y1, z0), P(u1, y1, zb), -l); Quad(P(u0, y1, zb), P(u1, y1, zb), P(u1, y1, z0), P(u0, y1, z0), up); Quad(P(u0, y0, z0), P(u1, y0, z0), P(u1, y0, zb), P(u0, y0, zb), -up);
        }
        /// <summary>Something round, upright: pairs of radius and height from the foot.</summary>
        public void Lathe(float u, float y, float z, int sides, params float[] rh)
        {
            for (int k = 0; k + 3 < rh.Length; k += 2) { float r0 = rh[k], h0 = rh[k + 1], r1 = rh[k + 2], h1 = rh[k + 3]; var fall = new Vector2(h1 - h0, r0 - r1).normalized; for (int c = 0; c < sides; c++) { float a = c * Mathf.PI * 2 / sides, b = (c + 1) * Mathf.PI * 2 / sides; Vector3 D(float t) => new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t)); Vector3 o = P(u, y, z), da = D(a), db = D(b), up = Vector3.up, na = da * fall.x + up * fall.y, nb = db * fall.x + up * fall.y; Quad(o + da * r0 + up * h0, o + db * r0 + up * h0, o + db * r1 + up * h1, o + da * r1 + up * h1, na, nb, nb, na); } }
        }
        /// <summary>A sheet with both sides showing: canvas.</summary>
        public void Sheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { var nrm = Vector3.Cross(b - a, d - a).normalized; Quad(a, b, c, d, nrm); Quad(a, b, c, d, -nrm); }
        public void Glass(float u0, float u1, float y0, float y1, float z) { Ink(Color.white); int k = v.Count; var f = Vector3.forward; Point(P(u0, y0, z), f, new Vector2(0, 0)); Point(P(u1, y0, z), f, new Vector2(u1 - u0, 0)); Point(P(u1, y1, z), f, new Vector2(u1 - u0, y1 - y0)); Point(P(u0, y1, z), f, new Vector2(0, y1 - y0)); Tri(glass, k, k + 1, k + 2); Tri(glass, k, k + 2, k + 3); }
        /// <summary>A pane that isn't square on: from one edge to another.</summary>
        public void Glass(Vector3 a, Vector3 b, float high, Vector3 out_) { Ink(Color.white); int k = v.Count; var up = Vector3.up * high; float w = (b - a).magnitude; Point(a, out_, Vector2.zero); Point(b, out_, new Vector2(w, 0)); Point(b + up, out_, new Vector2(w, high)); Point(a + up, out_, new Vector2(0, high)); Tri(glass, k, k + 1, k + 2); Tri(glass, k, k + 2, k + 3); }
        public void Show(Material m, float u0, float u1, float y0, float y1, float z, Rect t) { if (!shown.TryGetValue(m, out var l)) shown[m] = l = new List<int>(); Ink(Color.white); int k = v.Count; var f = Vector3.forward; Point(P(u0, y0, z), f, new Vector2(t.xMin, t.yMin)); Point(P(u1, y0, z), f, new Vector2(t.xMax, t.yMin)); Point(P(u1, y1, z), f, new Vector2(t.xMax, t.yMax)); Point(P(u0, y1, z), f, new Vector2(t.xMin, t.yMax)); Tri(l, k, k + 1, k + 2); Tri(l, k, k + 2, k + 3); }

        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Plain { public Vector3 p; public uint n; public ulong c; public uint fit; }
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Mapped { public Vector3 p; public uint n; public ulong c; public Vector2 uv; public uint fit; }
        static readonly VertexAttributeDescriptor[] AsPlain = { new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float16, 2) },
            AsMapped = { AsPlain[0], AsPlain[1], AsPlain[2], new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), AsPlain[3] };
        Plain[] plain; Mapped[] mapped; Bounds box; bool packed;
        /// <summary>Everything that can be done away from the main thread: the points squeezed into 28 bytes each (36 where there's a picture or glass) instead of 56.</summary>
        public Joinery Pack()
        {
            if (packed) return this; packed = true; int k = v.Count; if (k == 0) return this; bool pictures = shown.Count > 0 || glass.Count > 0; if (pictures) mapped = new Mapped[k]; else plain = new Plain[k]; Vector3 lo = v[0], hi = v[0];
            static uint S(float x) => (uint)(byte)(sbyte)Mathf.RoundToInt(Mathf.Clamp(x, -1, 1) * 127); static ulong U(float x) => (ulong)Mathf.RoundToInt(Mathf.Clamp01(x) * 65535);
            for (int i = 0; i < k; i++)
            {
                var p = v[i]; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); var q = n[i]; uint nn = S(q.x) | S(q.y) << 8 | S(q.z) << 16; var a = col[i]; ulong cc = U(a.r) | U(a.g) << 16 | U(a.b) << 32 | 0xffffUL << 48; var f = fit[i]; uint ff = (uint)Mathf.FloatToHalf(f.x) | (uint)Mathf.FloatToHalf(f.y) << 16;
                if (pictures) mapped[i] = new Mapped { p = p, n = nn, c = cc, uv = uv[i], fit = ff }; else plain[i] = new Plain { p = p, n = nn, c = cc, fit = ff };
            }
            box.SetMinMax(lo, hi); return this;
        }
        /// <summary>Everything it needs from the main thread, asked for beforehand, so the drawing can be done on another one.</summary>
        public static void Ready() { Logos.Find(null); Letters.Measure("plain", "A"); TownShopfronts.Ready(); }

        /// <summary>Make it, in its parent's own measure (null if nothing was drawn).</summary>
        public GameObject Finish(string name, Transform parent, bool shadows = true)
        {
            var p = Of(ref paint, "Shopfront"); var g = Of(ref pane, "ShopGlass"); if (v.Count == 0 || p == null) return null; var mats = new List<Material>(); var sets = new List<List<int>>(); if (tri.Count > 0) { mats.Add(p); sets.Add(tri); } foreach (var kv in shown) { mats.Add(kv.Key); sets.Add(kv.Value); } if (glass.Count > 0 && g != null) { mats.Add(g); sets.Add(glass); }
            var m = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, subMeshCount = sets.Count }; Pack(); const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; if (mapped != null) { m.SetVertexBufferParams(v.Count, AsMapped); m.SetVertexBufferData(mapped, 0, 0, v.Count, 0, quiet); } else { m.SetVertexBufferParams(v.Count, AsPlain); m.SetVertexBufferData(plain, 0, 0, v.Count, 0, quiet); } for (int i = 0; i < sets.Count; i++) m.SetTriangles(sets[i], i, false); m.bounds = box; m.UploadMeshData(true);
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = mats.ToArray(); r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<OwnMesh>().mesh = m; return go;
        }
    }
}
