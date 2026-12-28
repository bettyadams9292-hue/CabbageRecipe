using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Builds training kit out of pipe, planks, turned and bent shapes, with rounded edges and real thicknesses, one mesh with a part for each material.</summary>
    public sealed partial class KitMesh
    {
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector3> n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Material> mats = new List<Material>(); readonly List<List<int>> tris = new List<List<int>>();
        /// <summary>Everything added is placed by this first.</summary>
        public Matrix4x4 at = Matrix4x4.identity;

        List<int> For(Material m) { int i = mats.IndexOf(m); if (i < 0) { mats.Add(m); tris.Add(new List<int>()); i = mats.Count - 1; } return tris[i]; }
        int Add(Vector3 p, Vector3 normal, Vector2 t) { v.Add(at.MultiplyPoint3x4(p)); n.Add(at.MultiplyVector(normal).normalized); uv.Add(t); return v.Count - 1; }

        /// <summary>A pipe along points. `shape` changes how far out it is by (angle, length along), as in a rope's strands.</summary>
        public KitMesh Pipe(Material m, IList<Vector3> p, float r, int sides = 14, bool closed = false, bool caps = true, float tile = 1, Func<float, float> width = null)
        {
            var t = For(m); int count = p.Count, from = v.Count; var up = Vector3.up; float run = 0; int rings = closed ? count + 1 : count;
            var first = (p[1] - p[0]).normalized; if (Mathf.Abs(Vector3.Dot(first, up)) > 0.95f) up = Vector3.forward;
            for (int i = 0; i < rings; i++)
            {
                int k = i % count; var d = closed ? p[(k + 1) % count] - p[(k + count - 1) % count] : p[Mathf.Min(count - 1, k + 1)] - p[Mathf.Max(0, k - 1)];
                d.Normalize(); up = Vector3.ProjectOnPlane(up, d).normalized; var s = Vector3.Cross(d, up); if (i > 0) run += Vector3.Distance(p[k], p[(i - 1) % count]);
                float q = r * (width != null ? width(i / (rings - 1f)) : 1);
                for (int j = 0; j <= sides; j++) { float a = j * Mathf.PI * 2 / sides; var o = up * Mathf.Cos(a) + s * Mathf.Sin(a); Add(p[k] + o * q, o, new Vector2(run / tile, j / (float)sides * (2 * Mathf.PI * r / tile))); }
            }
            int w = sides + 1;
            for (int i = 0; i < rings - 1; i++) for (int j = 0; j < sides; j++) { int a = from + i * w + j, b = a + 1, c = a + w, e = c + 1; t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(e); t.Add(c); }
            if (!closed && caps) for (int end = 0; end < 2; end++)
            {
                int k = end == 0 ? 0 : count - 1; var d = end == 0 ? (p[0] - p[1]).normalized : (p[count - 1] - p[count - 2]).normalized; int ring = from + (end == 0 ? 0 : (rings - 1) * w), mid = Add(p[k], d, Vector2.zero), start = v.Count;
                for (int j = 0; j <= sides; j++) { v.Add(v[ring + j]); n.Add(at.MultiplyVector(d).normalized); uv.Add(new Vector2(j, 1) * 0.02f); }
                for (int j = 0; j < sides; j++) { t.Add(mid); t.Add(start + (end == 0 ? j + 1 : j)); t.Add(start + (end == 0 ? j : j + 1)); }
            }
            return this;
        }
        public KitMesh Bar(Material m, Vector3 a, Vector3 b, float r, int sides = 14, float tile = 1) => Pipe(m, new[] { a, Vector3.Lerp(a, b, 0.004f / Mathf.Max(0.01f, Vector3.Distance(a, b))), b }, r, sides, false, true, tile);

        /// <summary>A box with its edges taken off.</summary>
        public KitMesh Box(Material m, Vector3 mid, Vector3 size, float bevel = 0.004f, Quaternion? turn = null, float tile = 1)
        {
            var was = at; at = at * Matrix4x4.TRS(mid, turn ?? Quaternion.identity, Vector3.one); var t = For(m); var h = size / 2; bevel = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.9f);
            var inner = h - Vector3.one * bevel;
            // Six faces, twelve sloped edges, eight corners.
            for (int axis = 0; axis < 3; axis++) for (int side = -1; side <= 1; side += 2)
            {
                int u = (axis + 1) % 3, w = (axis + 2) % 3; var o = Vector3.zero; o[axis] = side; int k = v.Count;
                for (int c = 0; c < 4; c++) { var p = Vector3.zero; p[axis] = h[axis] * side; float a = c == 1 || c == 2 ? 1 : -1, b = c >= 2 ? 1 : -1; p[u] = inner[u] * a; p[w] = inner[w] * b; Add(p, o, new Vector2(p[u] + mid[u], p[w] + mid[w]) / tile); }
                t.AddRange(side > 0 ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            for (int axis = 0; axis < 3; axis++) for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2)
            {
                int u = (axis + 1) % 3, w = (axis + 2) % 3; Vector3 ou = Vector3.zero, ow = Vector3.zero; ou[u] = a; ow[w] = b; int k = v.Count; var slope = (ou + ow).normalized;
                for (int c = 0; c < 4; c++) { var p = Vector3.zero; p[axis] = inner[axis] * (c == 1 || c == 2 ? 1 : -1); bool onU = c < 2; p[u] = (onU ? h[u] : inner[u]) * a; p[w] = (onU ? inner[w] : h[w]) * b; Add(p, slope, new Vector2(p[axis], bevel) / tile); }
                var facing = Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]); bool right = Vector3.Dot(facing, at.MultiplyVector(slope)) > 0;
                t.AddRange(right ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            for (int x = -1; x <= 1; x += 2) for (int y = -1; y <= 1; y += 2) for (int z = -1; z <= 1; z += 2)
            {
                var o = new Vector3(x, y, z).normalized; int k = v.Count;
                Add(new Vector3(h.x * x, inner.y * y, inner.z * z), o, default); Add(new Vector3(inner.x * x, h.y * y, inner.z * z), o, default); Add(new Vector3(inner.x * x, inner.y * y, h.z * z), o, default);
                bool right = Vector3.Dot(Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]), at.MultiplyVector(o)) > 0; t.AddRange(right ? new[] { k, k + 1, k + 2 } : new[] { k, k + 2, k + 1 });
            }
            at = was; return this;
        }

        /// <summary>Turned round the y axis: (radius, height), bottom to top.</summary>
        public KitMesh Turned(Material m, Vector2[] p, int seg = 32, float tile = 1, Func<float, float, float> wobble = null)
        {
            var t = For(m); int from = v.Count; float run = 0;
            for (int i = 0; i < p.Length; i++)
            {
                if (i > 0) run += Vector2.Distance(p[i], p[i - 1]); var d = (p[Mathf.Min(p.Length - 1, i + 1)] - p[Mathf.Max(0, i - 1)]).normalized;
                for (int s = 0; s <= seg; s++) { float a = s / (float)seg * Mathf.PI * 2, r = p[i].x * (wobble != null ? wobble(a, i / (p.Length - 1f)) : 1); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Add(o * r + Vector3.up * p[i].y, o * d.y + Vector3.down * d.x, new Vector2(s / (float)seg * 2 * Mathf.PI * Mathf.Max(0.02f, p[i].x) / tile, run / tile)); }
            }
            int w = seg + 1; for (int i = 0; i < p.Length - 1; i++) for (int s = 0; s < seg; s++) { int a = from + i * w + s, b = a + w; t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1); }
            return this;
        }

        /// <summary>Any surface you can write down: a point for each (u, w), both 0..1.</summary>
        public KitMesh Skin(Material m, Func<float, float, Vector3> f, int nu, int nw, float tu = 1, float tw = 1)
        {
            var t = For(m); int from = v.Count; const float e = 0.0015f;
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nw; j++)
            {
                float u = i / (float)nu, w = j / (float)nw; var o = Vector3.Cross(f(u, w + e) - f(u, w - e), f(u + e, w) - f(u - e, w)); Add(f(u, w), o.normalized, new Vector2(u * tu, w * tw));
            }
            int q = nw + 1; for (int i = 0; i < nu; i++) for (int j = 0; j < nw; j++) { int a = from + i * q + j, b = a + 1, c = a + q, d = c + 1; t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); }
            return this;
        }

        public GameObject Make(string name, Transform parent)
        {
            var mesh = new Mesh { name = "kit " + name }; if (v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = mats.Count; for (int i = 0; i < mats.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = mats.ToArray(); g.AddComponent<KitTidy>().mesh = mesh;
            return g;
        }

        public static Vector3[] Arc(int count, Func<float, Vector3> f, bool closed = false) { var p = new Vector3[count]; for (int i = 0; i < count; i++) p[i] = f(i / (closed ? count : count - 1f)); return p; }

        // ------------------------------------------------------------ what it's made of

        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        static Material Lit(string key, Color c, float smooth, float metal, Texture2D map = null, Texture2D bump = null, float depth = 1)
        {
            if (made.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "kit " + key, color = c }; m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (map != null) m.SetTexture("_BaseMap", map); if (bump != null) { m.SetTexture("_BumpMap", bump); m.SetFloat("_BumpScale", depth); m.EnableKeyword("_NORMALMAP"); }
            return made[key] = m;
        }
        static readonly Dictionary<string, Texture2D> drawn = new Dictionary<string, Texture2D>();
        /// <summary>A picture worked out point by point (it has to join up with itself), and the bumps to go with it.</summary>
        static Texture2D Drawn(string key, int w, int h, Func<float, float, Color> f)
        {
            if (drawn.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = key, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; var p = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) p[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            t.SetPixels(p); t.Apply(true, true); return drawn[key] = t;
        }
        static Texture2D Bumps(string key, int w, int h, float strong, Func<float, float, float> f)
        {
            if (drawn.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, true, true) { name = key, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 }; var p = new Color[w * h]; var z = new float[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) z[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float dx = (z[y * w + (x + 1) % w] - z[y * w + (x + w - 1) % w]) * strong, dy = (z[(y + 1) % h * w + x] - z[(y + h - 1) % h * w + x]) * strong; var q = new Vector3(-dx, -dy, 1).normalized;
                p[y * w + x] = new Color(q.x * 0.5f + 0.5f, q.y * 0.5f + 0.5f, q.z * 0.5f + 0.5f, q.x * 0.5f + 0.5f);
            }
            t.SetPixels(p); t.Apply(true, true); return drawn[key] = t;
        }
        /// <summary>Noise that joins up with itself.</summary>
        static float Noise(float u, float v, float n, float seed) { float a = Mathf.PerlinNoise(u * n + seed, v * n + seed), b = Mathf.PerlinNoise((u - 1) * n + seed + 0, v * n + seed), c = Mathf.PerlinNoise(u * n + seed, (v - 1) * n + seed), d = Mathf.PerlinNoise((u - 1) * n + seed, (v - 1) * n + seed); return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v); }
        static float Hash(float x, float y) => Mathf.Repeat(Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.547f, 1);

        static Texture2D Scuffs(string key, Color c, float wear) => Drawn("scuff " + key, 256, 256, (u, w) => { float a = Noise(u, w, 6, 3) * 0.6f + Noise(u, w, 23, 9) * 0.4f, s = Mathf.Clamp01((a - 0.52f) * 5) * wear; var d = Color.Lerp(c, c * 0.72f + new Color(0.07f, 0.06f, 0.045f), s); d.a = 1; return d; });
        static Texture2D Orange => Bumps("paint", 128, 128, 1.1f, (u, w) => Noise(u, w, 14, 5) * 0.6f + Noise(u, w, 31, 2) * 0.4f);
        /// <summary>Powder-coated or plastic, with some use on it.</summary>
        public static Material Paint(Color c) { string k = ColorUtility.ToHtmlStringRGB(c); return Lit("paint " + k, Color.white, 0.46f, 0, Scuffs(k, c, 0.5f), Orange, 0.35f); }
        public static readonly Color WHITE = new Color(0.86f, 0.86f, 0.84f), BLUE = new Color(0.05f, 0.17f, 0.46f), YELLOW = new Color(0.90f, 0.66f, 0.05f), RED = new Color(0.66f, 0.06f, 0.05f), DARK = new Color(0.055f, 0.058f, 0.065f);
        /// <summary>A board's painted, rubber-gritted top.</summary>
        public static Material Grit(Color c)
        {
            string k = ColorUtility.ToHtmlStringRGB(c);
            return Lit("grit " + k, Color.white, 0.12f, 0, Drawn("grit " + k, 256, 256, (u, w) => { float g = Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256)), a = Noise(u, w, 5, 1); var d = c * (0.72f + 0.42f * g) * (0.88f + 0.24f * a); d.a = 1; return d; }), Bumps("grit", 256, 256, 1.6f, (u, w) => Hash(Mathf.Floor(u * 128), Mathf.Floor(w * 128)) * 0.6f + Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256)) * 0.4f));
        }
        public static Material Rubber => Lit("rubber", Color.white, 0.24f, 0, Drawn("rubber", 256, 256, (u, w) => { float a = Noise(u, w, 7, 4), g = Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256)); var d = new Color(0.042f, 0.042f, 0.044f) * (0.8f + 0.5f * a + 0.15f * g) + new Color(0.03f, 0.027f, 0.021f) * Mathf.Clamp01(a * 2 - 0.9f); d.a = 1; return d; }), Bumps("rubber", 256, 256, 1.0f, (u, w) => Noise(u, w, 40, 6)));
        public static Material Steel => DogView.Metal;
        public static Material Iron => Lit("iron", new Color(0.13f, 0.13f, 0.135f), 0.38f, 0.65f, null, Orange, 0.7f);
        /// <summary>Tunnel cloth: tight PVC over a wire, creased between the hoops.</summary>
        public static Material Cloth(Color c) { string k = ColorUtility.ToHtmlStringRGB(c); var m = Lit("cloth " + k, Color.white, 0.40f, 0, Scuffs("cloth" + k, c, 0.7f), Bumps("creases", 256, 256, 2.4f, (u, w) => Mathf.Pow(Noise(u, w, 5, 8), 1.4f) + 0.5f * Mathf.Abs(Noise(u, w, 11, 3) - 0.5f)), 1); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; return m; }
        /// <summary>Cotton rope: three strands twisted together, one of them dyed. Along its length is u, and once round is v.</summary>
        public static Material Rope(Color dyed) => Lit("rope " + ColorUtility.ToHtmlStringRGB(dyed), Color.white, 0.10f, 0, Drawn("rope " + ColorUtility.ToHtmlStringRGB(dyed), 256, 256, (u, w) =>
        {
            float s = Mathf.Repeat((w - u) * 3, 3), inside = Mathf.Repeat(s, 1), dip = Mathf.Sin(Mathf.PI * inside), fibre = 0.86f + 0.14f * Mathf.Sin((inside * 9 + u * 40) * 2 * Mathf.PI) + 0.10f * (Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256)) - 0.5f);
            var c = s < 1 ? dyed : new Color(0.80f, 0.76f, 0.66f); c *= fibre * Mathf.Lerp(0.42f, 1, Mathf.Sqrt(dip)); c.a = 1; return c;
        }), Bumps("rope", 256, 256, 2.2f, (u, w) => { float inside = Mathf.Repeat((w - u) * 3, 1); return Mathf.Sin(Mathf.PI * inside) * 0.35f + 0.10f * Mathf.Sin((inside * 9 + u * 40) * 2 * Mathf.PI); }));
        public static Material Lure => Lit("lure", new Color(0.62f, 0.30f, 0.10f), 0.05f, 0, null, Bumps("fleece", 128, 128, 3, (u, w) => Noise(u, w, 18, 2) + 0.4f * Hash(Mathf.Floor(u * 64), Mathf.Floor(w * 64))));
        public static Material Felt => Lit("felt", Color.white, 0.06f, 0, Drawn("felt", 128, 128, (u, w) => { float a = Hash(Mathf.Floor(u * 128), Mathf.Floor(w * 128)), b = Noise(u, w, 9, 3); var c = new Color(0.68f, 0.80f, 0.14f) * (0.74f + 0.22f * a + 0.2f * b); c.a = 1; return c; }), Bumps("felt", 128, 128, 2, (u, w) => Hash(Mathf.Floor(u * 128), Mathf.Floor(w * 128))));
    }

    /// <summary>A mesh made as it was needed goes when what it's on goes.</summary>
    public sealed class KitTidy : MonoBehaviour { public Mesh mesh; void OnDestroy() { if (mesh != null) Destroy(mesh); } }
}
