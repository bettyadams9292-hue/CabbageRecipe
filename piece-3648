using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The signs drawn in Tools/Signs (brands.py, trades.py): each business's own logo, its emblem by itself ("@" and its name), an emblem for each trade ("@t5.1") and kind of place
    /// ("@k:phone.d"), and the lit words that hang in windows ("led:OPEN"). Cut into pieces that stand out from the board, with the light that spills round halo-lit ones.
    /// </summary>
    public static class Logos
    {
        public sealed class Logo
        {
            public string words; public int board, pattern; public Color? led; public bool dressed; public Color bg, fg, accent; public Rect box; internal Layer[] layers;
            /// <summary>What sort of board it goes on, and what's painted along it.</summary>
            public const int Tray = 0, Lightbox = 1, Slats = 2, Painted = 3, Checks = 1, Waves = 2, Arrows = 3, Slashes = 4, Hazard = 5;
        }
        internal sealed class Layer { public bool halo; public Color col, side; public float z, deep, glow, shine; public int[] ends, tri; public Vector2[] edge, face; public float[] lit; }
        static Dictionary<string, Logo> all;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => all = null;
        public static bool Has(string name) => Find(name) != null;
        public static Logo Find(string name)
        {
            if (all == null)
            {
                all = new Dictionary<string, Logo>(); var t = Resources.Load<TextAsset>("World/logos"); if (t == null) { Debug.LogWarning("[signs] Resources/World/logos.bytes missing: run Tools/Signs/bake.py"); return null; }
                using var r = new BinaryReader(new MemoryStream(t.bytes)); string S() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); Color C() { float a = r.ReadByte() / 255f, b = r.ReadByte() / 255f, c = r.ReadByte() / 255f; return new Color(a, b, c); } Vector2[] V(int n) { var v = new Vector2[n]; for (int i = 0; i < n; i++) v[i] = new Vector2(r.ReadInt16() / 4000f, r.ReadInt16() / 4000f); return v; } int[] T(int n) { var v = new int[n]; for (int i = 0; i < n; i++) v[i] = r.ReadUInt16(); return v; }
                int count = r.ReadInt32();
                for (int k = 0; k < count; k++)
                {
                    string name_ = S(); var l = new Logo { board = r.ReadByte(), pattern = r.ReadByte() }; if (r.ReadByte() == 1) l.led = C(); l.words = S(); l.dressed = r.ReadByte() == 1; if (l.dressed) { l.bg = C(); l.fg = C(); l.accent = C(); }
                    float x0 = r.ReadSingle(), y0 = r.ReadSingle(), x1 = r.ReadSingle(), y1 = r.ReadSingle(); l.box = Rect.MinMaxRect(x0, y0, x1, y1); l.layers = new Layer[r.ReadUInt16()];
                    for (int i = 0; i < l.layers.Length; i++)
                    {
                        var y = l.layers[i] = new Layer { halo = r.ReadByte() == 1 }; y.col = C(); if (y.halo) { y.z = r.ReadSingle(); y.glow = r.ReadSingle(); int v = r.ReadUInt16(), t3 = r.ReadUInt16(); y.edge = V(v); y.lit = new float[v]; for (int q = 0; q < v; q++) y.lit[q] = r.ReadByte() / 255f; y.tri = T(t3); continue; }
                        y.side = C(); y.z = r.ReadSingle(); y.deep = r.ReadSingle(); y.glow = r.ReadSingle(); y.shine = r.ReadSingle(); int e = r.ReadUInt16(), p = r.ReadUInt16(), t2 = r.ReadUInt16(); y.ends = T(e); y.edge = V(p); y.face = V(p); y.tri = T(t2);
                    }
                    all[name_] = l;
                }
            }
            return name != null && all.TryGetValue(name, out var o) ? o : null;
        }

        /// <summary>
        /// Put one up: its middle at <paramref name="u"/>, its foot at <paramref name="y"/> on a board whose face is at <paramref name="z"/>; <paramref name="tall"/> is the height of board it's drawn for.
        /// <paramref name="on"/>: the board's colour, which the light spilling round it fades into, and <paramref name="lit"/> how much the board itself glows. <paramref name="power"/>: how bright, against how it was designed.
        /// </summary>
        public static void Draw(Joinery j, Logo l, float u, float y, float z, float tall, Color on, float power = 1, float deep = 1, float lit = 0, bool plain = false)
        {
            if (l == null) return; float mid = l.box.center.x; float thick = Mathf.Clamp(tall / 0.6f, 0.45f, 1.25f) * deep; Vector3 P(Vector2 p, float d) => new Vector3(-(u + (p.x - mid) * tall), y + p.y * tall, d);
            foreach (var g in l.layers)
            {
                // From down the road: the faces only, one over another, just off the board and inside the real ones.
                if (plain) { if (g.halo) continue; float at = z + 0.001f + (g.z + g.deep) * thick * 0.4f; j.Ink(g.col, g.shine, Shine(g.glow) * power); int o = j.Count; foreach (var p in g.deep < 0.0015f ? g.edge : g.face) j.Point(P(p, at), Vector3.forward); for (int i = 0; i < g.tri.Length; i += 3) j.Tri(o + g.tri[i], o + g.tri[i + 1], o + g.tri[i + 2]); continue; }
                if (g.halo)
                {
                    int o = j.Count; float zz = z + 0.0035f + g.z * thick; for (int i = 0; i < g.edge.Length; i++) { float t = g.lit[i]; j.Ink(Color.Lerp(on, g.col, 0.55f * t), 0.4f, lit + g.glow * 0.42f * t * t * power); j.Point(P(g.edge[i], zz), Vector3.forward); }
                    for (int i = 0; i < g.tri.Length; i += 3) j.Tri(o + g.tri[i], o + g.tri[i + 1], o + g.tri[i + 2]); continue;
                }
                float z0 = z + g.z * thick, z1 = z0 + g.deep * thick; bool flat = g.deep < 0.0015f; if (flat) z1 = z0 + 0.0015f; j.Ink(g.col, g.shine, Shine(g.glow) * power); int b = j.Count; var top = flat ? g.edge : g.face; foreach (var p in top) j.Point(P(p, z1), Vector3.forward); for (int i = 0; i < g.tri.Length; i += 3) j.Tri(b + g.tri[i], b + g.tri[i + 1], b + g.tri[i + 2]);
                if (flat) continue; j.Ink(g.side, g.shine, Shine(g.glow) * power * 0.55f); float lip = z1 - Mathf.Min(g.deep * thick * 0.5f, 0.006f * tall); int start = 0;
                foreach (int end in g.ends)
                {
                    int n = end - start; for (int i = 0; i < n; i++)
                    {
                        int p = start + i, q = start + (i + 1) % n; Vector2 A = g.edge[p], B = g.edge[q], m = N(A, B), a = N(g.edge[start + (i + n - 1) % n], A), c = N(B, g.edge[start + (i + 2) % n]); a = Vector2.Dot(a, m) > 0.75f ? (a + m).normalized : m; c = Vector2.Dot(c, m) > 0.75f ? (c + m).normalized : m; Vector3 na = new Vector3(-a.x, a.y, 0), nb = new Vector3(-c.x, c.y, 0), f = Vector3.forward;
                        j.Quad(P(A, z0), P(B, z0), P(B, lip), P(A, lip), na, nb, nb, na); if (g.deep > 0.008f) j.Quad(P(A, lip), P(B, lip), P(g.face[q], z1), P(g.face[p], z1), (na + f).normalized, (nb + f).normalized, (nb + f).normalized, (na + f).normalized);
                    }
                    start = end;
                }
            }
        }
        /// <summary>As bright as it can be and still have a colour: past this everything turns white.</summary>
        static float Shine(float g) => g <= 1 ? g * 0.62f : 0.62f + (g - 1) * 0.22f;
        static Vector2 N(Vector2 a, Vector2 b) { var d = b - a; return new Vector2(d.y, -d.x).normalized; }
    }
}
