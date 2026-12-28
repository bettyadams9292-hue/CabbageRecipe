using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>What weapons and tools are made of, and the shapes the training kit never needed: blades, boards and anything cut from a flat outline.</summary>
    public sealed partial class KitMesh
    {
        // ------------------------------------------------------------ shapes

        void Tri(List<int> t, int a, int b, int c, Vector3 o) { bool right = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), at.MultiplyVector(o)) > 0; t.Add(a); t.Add(right ? b : c); t.Add(right ? c : b); }
        void Quad(List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud) { int k = Add(a, na, ua); Add(b, nb, ub); Add(c, nc, uc); Add(d, nd, ud); var o = na + nb + nc + nd; Tri(t, k, k + 1, k + 2, o); Tri(t, k, k + 2, k + 3, o); }

        /// <summary>Turned round y from pairs of radius and height, with every corner just taken off so it catches the light.</summary>
        public KitMesh Lathe(Material m, float tile, int seg, params float[] rh)
        {
            var p = new List<Vector2>(); int c = rh.Length / 2; Vector2 P(int i) => new Vector2(rh[i * 2], rh[i * 2 + 1]);
            for (int i = 0; i < c; i++)
            {
                if (i == 0 || i == c - 1) { p.Add(P(i)); continue; }
                Vector2 a = P(i - 1) - P(i), b = P(i + 1) - P(i); if (Vector2.Angle(a, b) > 158) { p.Add(P(i)); continue; }
                float ea = Mathf.Min(0.0012f, a.magnitude * 0.18f), eb = Mathf.Min(0.0012f, b.magnitude * 0.18f); p.Add(P(i) + a.normalized * ea * 2.4f); p.Add(P(i) + a.normalized * ea); p.Add(P(i) + b.normalized * eb); p.Add(P(i) + b.normalized * eb * 2.4f);
            }
            return Turned(m, p.ToArray(), seg, tile);
        }

        /// <summary>Lofted up y through closed rings of (x, z) with the same number of points: flat sides, sharp edges. A blade, a handle's scales, a bat.</summary>
        public KitMesh Loft(Material m, float tile, params (float y, Vector2[] ring)[] s)
        {
            var t = For(m); int n0 = s[0].ring.Length;
            for (int i = 0; i < s.Length - 1; i++) for (int j = 0; j < n0; j++)
            {
                int k = (j + 1) % n0; Vector3 V(int q, int w) => new Vector3(s[q].ring[w].x, s[q].y, s[q].ring[w].y);
                Vector3 N(int q) { int lo = Mathf.Max(0, q - 1), hi = Mathf.Min(s.Length - 1, q + 1); var o = Vector3.Cross(V(q, k) - V(q, j) + (V(lo, k) - V(lo, j) + V(hi, k) - V(hi, j)) * 0.01f, V(hi, j) + V(hi, k) - V(lo, j) - V(lo, k)).normalized; var mid = Vector2.zero; foreach (var x in s[q].ring) mid += x; mid /= n0; var e = (V(q, j) + V(q, k)) / 2; return o.x * (e.x - mid.x) + o.z * (e.z - mid.y) < 0 ? -o : o; }
                Vector3 a = V(i, j), b = V(i, k), c = V(i + 1, k), d = V(i + 1, j), n1 = N(i), n2 = N(i + 1); float run = 0; for (int q = 0; q < j; q++) run += Vector2.Distance(s[0].ring[q], s[0].ring[q + 1]); float wide = Vector2.Distance(s[0].ring[j], s[0].ring[k]);
                Quad(t, a, b, c, d, n1, n1, n2, n2, new Vector2(run, s[i].y) / tile, new Vector2(run + wide, s[i].y) / tile, new Vector2(run + wide, s[i + 1].y) / tile, new Vector2(run, s[i + 1].y) / tile);
            }
            for (int end = 0; end < 2; end++)
            {
                var r = s[end == 0 ? 0 : s.Length - 1]; var o = end == 0 ? Vector3.down : Vector3.up; var mid = Vector2.zero; foreach (var x in r.ring) mid += x; mid /= n0; int c = Add(new Vector3(mid.x, r.y, mid.y), o, mid / tile), k = v.Count;
                foreach (var x in r.ring) Add(new Vector3(x.x, r.y, x.y), o, x / tile); for (int j = 0; j < n0; j++) Tri(t, c, k + j, k + (j + 1) % n0, o);
            }
            return this;
        }

        /// <summary>Cut from an outline in x and y, from z0 to z1, its edges just eased.</summary>
        public KitMesh Plate(Material m, float tile, float z0, float z1, float ease, params Vector2[] o)
        {
            var t = For(m); float area = 0; int c = o.Length; for (int i = 0; i < c; i++) area += o[i].x * o[(i + 1) % c].y - o[(i + 1) % c].x * o[i].y; if (area < 0) Array.Reverse(o);
            var out_ = new Vector2[c]; var inn = new Vector2[c]; for (int i = 0; i < c; i++) { var d = (o[(i + 1) % c] - o[i]).normalized; out_[i] = new Vector2(d.y, -d.x); }
            for (int i = 0; i < c; i++) { Vector2 a = out_[(i + c - 1) % c], b = out_[i], q = (a + b).normalized; inn[i] = o[i] - q * (ease / Mathf.Max(0.5f, Vector2.Dot(q, b))); }
            Vector3 At(Vector2 p, float z) => new Vector3(p.x, p.y, z);
            for (int i = 0; i < c; i++)
            {
                int k = (i + 1) % c; Vector3 n1 = out_[i], lo = (n1 + Vector3.back).normalized, hi = (n1 + Vector3.forward).normalized; float w = Vector2.Distance(o[i], o[k]); Vector2 u0 = new Vector2(0, 0), u1 = new Vector2(w, 0) / tile, u2 = new Vector2(w, z1 - z0) / tile, u3 = new Vector2(0, z1 - z0) / tile;
                Quad(t, At(o[i], z0 + ease), At(o[k], z0 + ease), At(o[k], z1 - ease), At(o[i], z1 - ease), n1, n1, n1, n1, u0, u1, u2, u3);
                Quad(t, At(inn[i], z0), At(inn[k], z0), At(o[k], z0 + ease), At(o[i], z0 + ease), lo, lo, lo, lo, u0, u1, u1, u0); Quad(t, At(inn[i], z1), At(inn[k], z1), At(o[k], z1 - ease), At(o[i], z1 - ease), hi, hi, hi, hi, u0, u1, u1, u0);
            }
            // The faces, an ear at a time.
            var left = new List<int>(); for (int i = 0; i < c; i++) left.Add(i); int kf = v.Count; foreach (var p in inn) Add(At(p, z0), Vector3.back, p / tile); int kb = v.Count; foreach (var p in inn) Add(At(p, z1), Vector3.forward, p / tile);
            float Turn(Vector2 a, Vector2 b, Vector2 d) => (b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x);
            for (int guard = 0; left.Count > 2 && guard < 4000; guard++)
            {
                bool cut = false;
                for (int i = 0; i < left.Count && !cut; i++)
                {
                    int a = left[(i + left.Count - 1) % left.Count], b = left[i], d = left[(i + 1) % left.Count]; if (left.Count > 3 && Turn(inn[a], inn[b], inn[d]) <= 1e-10f) continue; bool clear = true;
                    foreach (int q in left) if (q != a && q != b && q != d && Turn(inn[a], inn[b], inn[q]) > 0 && Turn(inn[b], inn[d], inn[q]) > 0 && Turn(inn[d], inn[a], inn[q]) > 0) { clear = false; break; }
                    if (!clear) continue; Tri(t, kf + a, kf + b, kf + d, Vector3.back); Tri(t, kb + a, kb + b, kb + d, Vector3.forward); left.RemoveAt(i); cut = true;
                }
                if (!cut) break;
            }
            return this;
        }

        /// <summary>One flat face with nothing behind it.</summary>
        public KitMesh Plate2(Material m, float tile, float z, Vector2[] o, Vector3 facing)
        {
            var t = For(m); int k = v.Count; var mid = Vector2.zero; foreach (var p in o) mid += p; mid /= o.Length; int c = Add(new Vector3(mid.x, mid.y, z), facing, mid / tile); foreach (var p in o) Add(new Vector3(p.x, p.y, z), facing, p / tile);
            for (int i = 0; i < o.Length; i++) Tri(t, c, k + 1 + i, k + 1 + (i + 1) % o.Length, facing); return this;
        }

        /// <summary>Put what comes next somewhere else, and back again when it's done.</summary>
        public KitMesh Set(Vector3 p, Quaternion q, Action<KitMesh> go) { var was = at; at = at * Matrix4x4.TRS(p, q, Vector3.one); go(this); at = was; return this; }

        /// <summary>The mesh and what it's drawn with, without an object: for things there are many of.</summary>
        public (Mesh mesh, Material[] mats) Bake(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.subMeshCount = mats.Count; for (int i = 0; i < mats.Count; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateTangents(); mesh.RecalculateBounds(); return (mesh, mats.ToArray());
        }

        // ------------------------------------------------------------ stuff. A picture covers `tile` metres; u is round or across, v is along.

        /// <summary>Noise that joins up with itself, finer one way than the other.</summary>
        static float Drag(float u, float v, int nu, int nv, float seed)
        {
            float H(int x, int y) => Hash(((x % nu) + nu) % nu + seed * 17.3f, ((y % nv) + nv) % nv + seed * 5.1f); float a = u * nu, b = v * nv; int i = Mathf.FloorToInt(a), j = Mathf.FloorToInt(b); a -= i; b -= j; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b);
            return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), a), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), a), b);
        }
        static string Key(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static Color Solid(Color c) { c.a = 1; return c; }

        /// <summary>Wood, its grain along v: `shine` for varnish, `worn` for a plank off a skip.</summary>
        public static Material Wood(Color c, float shine = 0.35f, float worn = 0.3f) => Lit($"wood {Key(c)} {shine:0.00} {worn:0.00}", Color.white, shine, 0, Drawn($"wood {Key(c)} {worn:0.00}", 512, 512, (u, w) =>
        {
            float wave = u + 0.018f * Mathf.Sin(w * 2 * Mathf.PI + 4 * Drag(u, w, 3, 2, 1)), rings = Drag(wave, w, 22, 2, 3), fine = Drag(wave, w, 150, 6, 5), pore = Mathf.Clamp01((Drag(u, w, 230, 22, 7) - 0.74f) * 4), stain = Mathf.Clamp01((Drag(u, w, 6, 5, 9) - 0.55f) * 2.4f) * worn, scratch = Mathf.Clamp01((Drag(u + w * 0.12f, w, 90, 3, 11) - 0.93f) * 16) * worn;
            var d = c * (0.80f + 0.26f * rings + 0.12f * fine) * (1 - 0.34f * pore * Mathf.Clamp01(1.25f - c.grayscale * 1.3f)); d = Color.Lerp(d, d * new Color(0.60f, 0.56f, 0.52f), stain); return Solid(Color.Lerp(d, c * 1.18f + new Color(0.05f, 0.04f, 0.03f), scratch * 0.6f));
        }), Bumps($"wood {worn:0.00}", 512, 512, 1.3f, (u, w) => 0.5f * Drag(u + 0.018f * Mathf.Sin(w * 2 * Mathf.PI), w, 150, 6, 5) - 0.3f * Mathf.Clamp01((Drag(u, w, 230, 22, 7) - 0.74f) * 4) + worn * 0.8f * Drag(u, w, 14, 9, 4)), 0.7f);

        /// <summary>Bare metal that's been used: brushed along v, dulled, and rusting where `rust` says.</summary>
        public static Material Metal(Color c, float shine = 0.55f, float rust = 0) => Lit($"metal {Key(c)} {shine:0.00} {rust:0.00}", Color.white, shine * (1 - 0.6f * rust), Mathf.Lerp(0.88f, 0.25f, rust), Drawn($"metal {Key(c)} {rust:0.00}", 512, 512, (u, w) =>
        {
            float brush = Drag(u, w, 200, 5, 2), dull = Drag(u, w, 7, 6, 4) * 0.6f + Drag(u, w, 23, 19, 6) * 0.4f, r = Mathf.Clamp01((Drag(u, w, 9, 8, 8) * 0.55f + Drag(u, w, 41, 37, 3) * 0.45f - (1 - rust * 0.95f)) * 5 + rust * 0.5f), nick = Mathf.Clamp01((Drag(u + w * 0.3f, w, 60, 40, 12) - 0.95f) * 18);
            var d = c * (0.84f + 0.10f * brush + 0.14f * dull); d = Color.Lerp(d, new Color(0.27f, 0.125f, 0.06f) * (0.6f + 0.8f * Drag(u, w, 70, 66, 5)), rust > 0 ? r : 0); return Solid(Color.Lerp(d, c * 1.2f, nick * 0.6f));
        }), Bumps($"metal {rust:0.00}", 512, 512, 1, (u, w) => 0.12f * Drag(u, w, 200, 5, 2) + 0.35f * Drag(u, w, 17, 15, 6) + rust * 0.9f * Drag(u, w, 70, 66, 5) - 0.5f * Mathf.Clamp01((Drag(u + w * 0.3f, w, 60, 40, 12) - 0.95f) * 18)), 0.5f);

        /// <summary>Hot-dip zinc: scaffold and signposts, dull with a bloom of spangles.</summary>
        public static Material Zinc => Lit("zinc", Color.white, 0.42f, 0.75f, Drawn("zinc", 512, 512, (u, w) =>
        {
            float best = 9, shade = 0; const int n = 26; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { int x = Mathf.FloorToInt(u * n) + i, y = Mathf.FloorToInt(w * n) + j; float hx = Hash((x + n) % n, (y + n) % n), hy = Hash((x + n) % n + 40, (y + n) % n + 9), d = new Vector2(x + hx - u * n, y + hy - w * n).sqrMagnitude; if (d < best) { best = d; shade = Hash(hx * 91, hy * 37); } }
            float dirt = Mathf.Clamp01((Drag(u, w, 6, 5, 3) - 0.5f) * 1.6f); return Solid(Color.Lerp(new Color(0.60f, 0.62f, 0.645f) * (0.86f + 0.22f * shade), new Color(0.33f, 0.31f, 0.28f), dirt * 0.45f));
        }), Bumps("zinc", 256, 256, 1, (u, w) => 0.4f * Drag(u, w, 26, 26, 1) + 0.3f * Drag(u, w, 60, 60, 2)), 0.4f);

        /// <summary>Paint over steel, chipped to the metal with rust round the chips.</summary>
        public static Material Chipped(Color c, float gone = 0.35f) => Lit($"chipped {Key(c)} {gone:0.00}", Color.white, 0.48f, 0.12f, Drawn($"chipped {Key(c)} {gone:0.00}", 512, 512, (u, w) =>
        {
            float q = Drag(u, w, 13, 9, 3) * 0.5f + Drag(u, w, 47, 41, 7) * 0.35f + Drag(u, w, 110, 100, 5) * 0.15f, edge = 0.80f - gone * 0.42f, bare = Mathf.Clamp01((q - edge) * 30), ring = Mathf.Clamp01((q - edge + 0.022f) * 30) - bare, fade = Drag(u, w, 5, 4, 9);
            var d = Color.Lerp(c * (0.86f + 0.22f * fade), new Color(0.25f, 0.13f, 0.07f), ring * 0.85f); return Solid(Color.Lerp(d, new Color(0.36f, 0.34f, 0.33f) * (0.8f + 0.4f * Drag(u, w, 90, 90, 2)), bare));
        }), Bumps($"chipped {gone:0.00}", 512, 512, 1.6f, (u, w) => -Mathf.Clamp01((Drag(u, w, 13, 9, 3) * 0.5f + Drag(u, w, 47, 41, 7) * 0.35f + Drag(u, w, 110, 100, 5) * 0.15f - (0.80f - gone * 0.42f)) * 30) * 0.5f + 0.2f * Drag(u, w, 60, 60, 1)), 0.7f);

        /// <summary>A house brick: fired clay, pitted, sandy, scorched in places.</summary>
        public static Material Clay => Lit("clay", Color.white, 0.06f, 0, Drawn("clay", 512, 512, (u, w) =>
        {
            float g = Hash(Mathf.Floor(u * 512), Mathf.Floor(w * 512)), a = Drag(u, w, 7, 7, 2), b = Drag(u, w, 37, 37, 5), pit = Mathf.Clamp01((Drag(u, w, 64, 64, 9) - 0.76f) * 6), burn = Mathf.Clamp01((Drag(u, w, 4, 4, 8) - 0.58f) * 3), salt = Mathf.Clamp01((Drag(u, w, 11, 9, 6) - 0.72f) * 4);
            var d = Color.Lerp(new Color(0.50f, 0.215f, 0.14f), new Color(0.62f, 0.31f, 0.205f), a * 0.7f + b * 0.3f) * (0.86f + 0.24f * g); d = Color.Lerp(d, new Color(0.23f, 0.12f, 0.10f), burn * 0.55f); d = Color.Lerp(d, new Color(0.74f, 0.66f, 0.58f), salt * 0.35f); return Solid(d * (1 - 0.5f * pit));
        }), Bumps("clay", 512, 512, 2.6f, (u, w) => 0.35f * Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256)) + 0.8f * Drag(u, w, 37, 37, 5) - 1.3f * Mathf.Clamp01((Drag(u, w, 64, 64, 9) - 0.76f) * 6)), 1);
        public static Material Mortar => Lit("mortar", Color.white, 0.04f, 0, Drawn("mortar", 256, 256, (u, w) => Solid(new Color(0.66f, 0.63f, 0.57f) * (0.72f + 0.2f * Drag(u, w, 40, 40, 3) + 0.2f * Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256))))), Bumps("mortar", 256, 256, 2.4f, (u, w) => Drag(u, w, 60, 60, 4) + 0.4f * Hash(Mathf.Floor(u * 128), Mathf.Floor(w * 128))), 1);

        /// <summary>Tape or a cord wound round a handle; or ribbed rubber.</summary>
        public static Material Wound(Color c, int turns = 9, float slant = 1) => Lit($"wound {Key(c)} {turns} {slant:0}", Color.white, 0.16f, 0, Drawn($"wound {Key(c)} {turns} {slant:0}", 256, 256, (u, w) => { float s = Mathf.Repeat(w * turns + u * slant, 1), lip = Mathf.Clamp01(s * 9) * Mathf.Clamp01((1 - s) * 14), dirt = Drag(u, w, 5, 7, 2); return Solid(c * (0.55f + 0.45f * lip) * (0.78f + 0.3f * dirt) * (0.92f + 0.14f * Hash(Mathf.Floor(u * 256), Mathf.Floor(w * 256)))); }),
            Bumps($"wound {turns} {slant:0}", 256, 256, 2, (u, w) => { float s = Mathf.Repeat(w * turns + u * slant, 1); return Mathf.Clamp01(s * 7) * Mathf.Clamp01((1 - s) * 16) + 0.12f * Hash(Mathf.Floor(u * 128), Mathf.Floor(w * 128)); }), 1);

        /// <summary>Moulded plastic, a bit scuffed.</summary>
        public static Material Plastic(Color c, float shine = 0.45f) => Lit($"plastic {Key(c)} {shine:0.00}", Color.white, shine, 0, Scuffs("plastic" + Key(c), c, 0.35f), Bumps("plastic", 256, 256, 1, (u, w) => 0.3f * Drag(u, w, 90, 90, 2)), 0.3f);
        /// <summary>Bristles or cotton strands, along v.</summary>
        public static Material Strands(Color c) => Lit("strands " + Key(c), Color.white, 0.05f, 0, Drawn("strands " + Key(c), 256, 256, (u, w) => { float a = Drag(u, w, 64, 3, 2), b = Drag(u, w, 128, 9, 5); return Solid(c * (0.42f + 0.5f * a + 0.25f * b)); }), Bumps("strands", 256, 256, 3, (u, w) => Drag(u, w, 64, 3, 2) + 0.4f * Drag(u, w, 128, 9, 5)), 1);

        /// <summary>Bottle glass: you see through it, darker at its edges.</summary>
        public static Material Glass(Color c)
        {
            string key = "glass " + Key(c); if (made.TryGetValue(key, out var m) && m != null) return m; c.a = 0.62f; m = Lit(key, c, 0.94f, 0);
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 1); m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 2990; return m;
        }
        /// <summary>Chalk, card, anything with no shine to it.</summary>
        public static Material Matt(Color c) => Lit("matt " + Key(c), Color.white, 0.04f, 0, Scuffs("matt" + Key(c), c, 0.4f));
        /// <summary>A switched-off screen.</summary>
        public static Material Screen => Lit("screen", new Color(0.018f, 0.022f, 0.026f), 0.92f, 0);
        public static Material Lamp => Lit("torch lens", new Color(0.86f, 0.86f, 0.80f), 0.95f, 0.1f);
    }
}
