// Netro (Leeko, 26 Dec 2026): the seven stations under the town centre. Signs from Tools/Netro/signs_below.py, sizes in levels.json from Tools/Netro/below.py.
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// A station below ground: steps down from the street, a ticket hall with gates, and a platform in a vaulted tube, cut to the same
    /// five-car trains as the ones outside. One plan, seven looks. x runs from the street end to the far tunnel, z towards the track, y up from the platform.
    /// </summary>
    public sealed class NetroBelow
    {
        public const float X0 = 20, X1 = 84, Middle = 52, Rails = 3.41f, Down = -Netro.Platform;
        const float XW = -35, XE = 124, ZB = -3.7f, ZE = 1.95f, ZF = 5.3f, YB = Down - 0.40f, SP = 2.6f, Rise = 2.3f, CZ = 0.8f, HW = 4.5f, ZH = 2.15f, HallHigh = 3.4f, Bore = 1.6f, Gate = 14;
        enum Skin { Tile, Enamel, Brick, Neon, Rings }
        sealed class Look { public Skin skin; public Color wall, band, vault; public string label; }
        static Color C(string h) => InteriorKit.C(h);
        static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            ["high_street"] = new Look { skin = Skin.Tile, wall = C("#e6dfcb"), band = C("#b31f2b"), vault = C("#e2ddd0"), label = "High Street" },
            ["tanner_road"] = new Look { skin = Skin.Enamel, wall = C("#dcdfd0"), band = C("#2f6b3a"), vault = C("#d9d8cc"), label = "Tanner Road" },
            ["market_square"] = new Look { skin = Skin.Tile, wall = C("#e4e6e6"), band = C("#1f3f8f"), vault = C("#dadcdc"), label = "Market Square" },
            ["canal_docks"] = new Look { skin = Skin.Brick, wall = C("#8a5a48"), band = C("#0e6e73"), vault = C("#b9b5aa"), label = "Canal Docks" },
            ["riverside"] = new Look { skin = Skin.Enamel, wall = C("#e9dfc6"), band = C("#c2741c"), vault = C("#e0d9c6"), label = "Riverside" },
            ["neon_mile"] = new Look { skin = Skin.Neon, wall = C("#232638"), band = C("#c22e9a"), vault = C("#2b2e42"), label = "Neon Mile" },
            ["deep_line"] = new Look { skin = Skin.Rings, wall = C("#a9a79f"), band = C("#4a4f57"), vault = C("#9b9992"), label = "Deep Line" },
        };
        static readonly string[] Names = { "High Street", "Tanner Road", "Market Square", "Canal Docks", "Riverside", "Neon Mile", "Deep Line" };
        static readonly HashSet<string> Loop = new HashSet<string> { "Tanner Road", "Market Square", "Canal Docks" }, Cross = new HashSet<string> { "High Street", "Tanner Road", "Riverside", "Neon Mile", "Deep Line" };

        static Material printed, lit;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { printed = null; lit = null; }
        static Material Print(bool glow)
        {
            ref var m = ref printed; if (glow) m = ref lit; if (m != null) return m; var t = Resources.Load<Texture2D>("World/NetroBelow"); m = new Material(StreetKit.Lit) { name = "netro below" + (glow ? ", lit" : ""), hideFlags = global::HardGraft.Game.Made.Kept }; m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetFloat("_Smoothness", 0.45f);
            if (glow) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", new Color(0.55f, 0.55f, 0.55f)); } return m;
        }
        static Rect Px(float x, float y, float w, float h) => new Rect((x + 1) / 2048, 1 - (y + h - 1) / 2048, (w - 2) / 2048, (h - 2) / 2048);
        static Rect LineOf(bool loop) => Px(0, loop ? 1232 : 1488, 2048, 256); static Rect Strip(int i) => Px(i % 2 * 1024, 1744 + i / 2 * 128, i == 2 ? 420 : i == 0 ? 480 : 540, 128);

        readonly Transform shell, lamps; readonly Look k; readonly System.Random rnd; MeshPen pen; readonly List<TextMesh> boards = new List<TextMesh>();
        NetroBelow(Transform s, Transform l, string id) { shell = s; lamps = l; if (!Looks.TryGetValue(id, out k)) k = Looks["tanner_road"]; rnd = new System.Random(id.Length * 977 + (id.Length > 0 ? id[0] : 1)); }

        public static void Build(string id, Transform root, Transform shell, Transform lamps)
        {
            var was = Land.now; Land.now = Land.How.Flat;
            try
            {
                var b = new NetroBelow(shell, lamps, id); b.Start(); b.Hall(); b.Done("hall"); b.Start(); b.Steps(); b.Done("steps");
                // In lengths, so each is lit by the lamps near it.
                for (int i = 0; i < 4; i++) { b.Start(); b.Tube(X0 + i * 16, X0 + i * 16 + 16); b.Furnish(i); b.Done("platform " + i); }
                b.Start(); b.Ends(); b.Track(); b.Done("tunnel"); b.Solids(); b.Lamps();
                var t = root.gameObject.AddComponent<NetroTube>(); t.Set(b.boards, Loop.Contains(b.k.label), b.k.label);
            }
            finally { Land.now = was; }
        }
        void Start() { pen = new MeshPen(); pen.Begin(Vector3.zero); }
        void Done(string name) { var g = pen.Finish(name, shell, ShadowCastingMode.Off); if (g != null) g.transform.localPosition = Vector3.zero; }

        // ---- tools
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Material Ink => NetroSkin.Ink; static Material Cream => NetroSkin.Cream; static Material Orange => NetroSkin.Orange; static Material Teal => NetroSkin.Teal; static Material Galv => NetroSkin.Paint(new Color(0.60f, 0.61f, 0.62f)); static Material Dark => NetroSkin.Paint(new Color(0.06f, 0.06f, 0.065f)); static Material Black => StreetKit.Colour(new Color(0.004f, 0.004f, 0.005f), 0f);
        static Material Lamp => NetroSkin.Lamp; static Material Glass => NetroSkin.Get("GlassBelow"); static Material Grey => NetroSkin.Step; static Material Soot => ModelStock.Tint(NetroSkin.Get("Cast"), new Color(0.36f, 0.35f, 0.33f));
        static Material Tinted(string n, Color c) => ModelStock.Tint(NetroSkin.Get(n), c);
        Material Paving => Tinted("Terrazzo", k.skin == Skin.Neon ? new Color(0.42f, 0.43f, 0.50f) : k.skin == Skin.Rings ? new Color(0.78f, 0.78f, 0.78f) : new Color(1.0f, 0.99f, 0.96f));
        Material Wall => k.skin == Skin.Tile ? Tinted("Tile", k.wall) : k.skin == Skin.Brick ? TownMaterials.Get("BrickRed") : k.skin == Skin.Rings ? Tinted("Cast", new Color(1f, 0.99f, 0.96f)) : NetroSkin.Paint(k.wall);
        Material Upper => k.skin == Skin.Brick ? Tinted("Tile", C("#e6e1d2")) : Wall; Material Band => k.skin == Skin.Tile || k.skin == Skin.Brick ? Tinted("Tile", k.band) : k.skin == Skin.Neon ? StreetKit.Colour(k.band * 0.42f, 0.6f, true) : NetroSkin.Paint(k.band); Material Vault => k.skin == Skin.Rings || k.skin == Skin.Brick ? Tinted("Cast", new Color(0.95f, 0.94f, 0.91f)) : NetroSkin.Paint(k.vault);
        void Q(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, float u0 = 0, float v0 = 0) { if (Vector3.Dot(Vector3.Cross(d - a, b - a), to) < 0) pen.Face(m, b, a, d, c, -u0, v0); else pen.Face(m, a, b, c, d, u0, v0); }
        /// <summary>A box by its middle at the foot: long in x, high, deep in z.</summary>
        void Box(Material m, float x, float y, float z, float lx, float h, float lz) { pen.Soft(m, V(x, y, z), Vector3.right, lx, h, lz, x - lx / 2); if (y > 1.6f) Q(m, V(x - lx / 2, y, z - lz / 2), V(x + lx / 2, y, z - lz / 2), V(x + lx / 2, y, z + lz / 2), V(x - lx / 2, y, z + lz / 2), Vector3.down); }
        void Stop(float x0, float x1, float y0, float y1, float z0, float z1) { var g = new GameObject("solid"); g.transform.SetParent(shell, false); g.transform.localPosition = V((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2); g.AddComponent<BoxCollider>().size = V(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0)); }
        void Sign(Material m, Rect uv, Vector3 mid, Vector3 to, float w, float h)
        {
            var side = Vector3.Cross(to, Vector3.up).normalized * (w / 2); var up = Vector3.up * (h / 2); Vector3 a = mid - side - up, b = mid + side - up; if (Vector3.Dot(Vector3.Cross(up, b - a), to) < 0) { side = -side; a = mid - side - up; b = mid + side - up; }
            pen.Face(m, a, b, b + up * 2, a + up * 2, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax));
        }
        void Outside(Rect uv, Vector3 mid, Vector3 to, float w, float h, bool glow = false) => Sign(glow ? NetroSigns.Glowing : NetroSigns.Printed, uv, mid, to, w, h);
        void Name(Vector3 mid, Vector3 to, float h) { int i = System.Array.IndexOf(Names, k.label); float f = NetroSigns.NameWide(k.label), w = h * 2048 / 176f * f; var uv = Px(0, i * 176, 2048 * f, 176); pen.Soft(Ink, mid - Vector3.up * (h / 2 + 0.03f) , Vector3.right, w + 0.08f, h + 0.06f, 0.06f); Sign(Print(true), uv, mid + to * 0.034f, to, w, h); }
        void Poster(int i, Vector3 mid, Vector3 to, float h) { float w = h * 512 / 724f; pen.Soft(Galv, mid - Vector3.up * (h / 2 + 0.05f), Vector3.Cross(Vector3.up, to), w + 0.1f, h + 0.1f, 0.05f); if (i == 0) Outside(NetroSigns.Poster(0), mid + to * 0.03f, to, w, h); else Sign(Posters.Lit, Posters.Uv(Posters.At(Posters.Station, mid + Vector3.right * k.label.Length, (uint)i)), mid + to * 0.03f, to, w, h); }
        void Panel(Rect uv, Material m, Vector3 mid, Vector3 to, float w, float h) { pen.Soft(Ink, mid - Vector3.up * (h / 2 + 0.05f), Vector3.right, w + 0.1f, h + 0.1f, 0.06f); Sign(m, uv, mid + to * 0.034f, to, w, h); }
        void Rod(Material m, Vector3 a, Vector3 b, float w) { var v = b - a; pen.Soft(m, (a + b) / 2 - Vector3.up * (w / 2), v.normalized, v.magnitude, w, w); }
        void Hang(int strip, float x, float z, float y, float to, float h) { var uv = Strip(strip); float w = h * uv.width / uv.height; pen.Soft(Ink, V(x, y - h / 2 - 0.03f, z), Vector3.forward, w + 0.08f, h + 0.06f, 0.07f); Sign(Print(true), uv, V(x + to * 0.04f, y, z), V(to, 0, 0), w, h); foreach (int e in new[] { -1, 1 }) pen.Lathe(Ink, V(x, y + h / 2, z + e * w * 0.4f), 6, 0.012f, 0, 0.012f, 1.2f); }

        /// <summary>A wall along the station: skirting, panels or tiles, the station's band, more wall over it.</summary>
        void Along(float z, float to, float x0, float x1, float high, float gap0 = 0, float gap1 = 0, float gapHigh = 0)
        {
            var n = V(0, 0, to); void Row(Material m, float y0, float y1) { if (gap1 > gap0 && y0 < gapHigh) { Part(m, x0, gap0, y0, y1); if (y1 > gapHigh) Part(m, gap0, gap1, gapHigh, y1); Part(m, gap1, x1, y0, y1); } else Part(m, x0, x1, y0, y1); } void Part(Material m, float a, float b, float y0, float y1) { if (b - a > 0.01f && y1 > y0) Q(m, V(a, y0, z), V(b, y0, z), V(b, y1, z), V(a, y1, z), n, a, y0); }
            Row(Ink, 0, 0.16f); Row(Wall, 0.16f, 1.30f); Row(k.skin == Skin.Brick ? Ink : Wall, 1.30f, 1.36f); Row(Upper, 1.36f, 2.10f); Row(Band, 2.10f, 2.36f); Row(Upper, 2.36f, high);
            // Panels are bolted up side by side; the joints show.
            if (k.skin != Skin.Tile) for (float x = Mathf.Ceil(x0 / 1.28f) * 1.28f; x < x1; x += k.skin == Skin.Rings ? 2.56f : 1.28f) if (!(x > gap0 && x < gap1)) Q(StreetKit.Colour(k.wall * 0.45f, 0.2f), V(x - 0.007f, k.skin == Skin.Brick ? 1.36f : 0.16f, z + to * 0.004f), V(x + 0.007f, k.skin == Skin.Brick ? 1.36f : 0.16f, z + to * 0.004f), V(x + 0.007f, high, z + to * 0.004f), V(x - 0.007f, high, z + to * 0.004f), n);
        }

        // ------------------------------------------------------------------------------------------ the tube
        static Vector2 Arch(float t) => new Vector2(CZ + HW * Mathf.Cos(t), SP + Rise * Mathf.Sin(t)); static float Over(float z) { float q = (z - CZ) / HW; return SP + Rise * Mathf.Sqrt(Mathf.Max(0, 1 - q * q)); }
        void Tube(float x0, float x1)
        {
            // Underfoot: paving, the warning line, studs, a pale coping; then the drop to the track.
            Q(Paving, V(x0, 0, ZB), V(x1, 0, ZB), V(x1, 0, 1.04f), V(x0, 0, 1.04f), Vector3.up, x0); Q(NetroSkin.Yellow, V(x0, 0, 1.04f), V(x1, 0, 1.04f), V(x1, 0, 1.12f), V(x0, 0, 1.12f), Vector3.up); Q(NetroSkin.Tactile, V(x0, 0, 1.12f), V(x1, 0, 1.12f), V(x1, 0, 1.53f), V(x0, 0, 1.53f), Vector3.up, x0); Q(NetroSkin.Coping, V(x0, 0, 1.53f), V(x1, 0, 1.53f), V(x1, 0, ZE), V(x0, 0, ZE), Vector3.up, x0);
            Q(Grey, V(x0, -0.2f, ZE), V(x1, -0.2f, ZE), V(x1, 0, ZE), V(x0, 0, ZE), Vector3.forward, x0); Q(Grey, V(x0, -0.2f, ZE), V(x1, -0.2f, ZE), V(x1, -0.2f, ZE - 0.3f), V(x0, -0.2f, ZE - 0.3f), Vector3.down, x0); Q(Soot, V(x0, YB, ZE - 0.3f), V(x1, YB, ZE - 0.3f), V(x1, -0.2f, ZE - 0.3f), V(x0, -0.2f, ZE - 0.3f), Vector3.forward, x0);
            Along(ZB, 1, x0, x1, SP); Along(ZF, -1, x0, x1, SP); Q(Soot, V(x0, YB, ZF), V(x1, YB, ZF), V(x1, 0, ZF), V(x0, 0, ZF), Vector3.back, x0);
            // Overhead: the vault in flat panels, with ribs; closer together and deeper where it's bare rings.
            const int n = 24; for (int i = 0; i < n; i++) { var a = Arch(i * Mathf.PI / n); var b = Arch((i + 1) * Mathf.PI / n); Vector3 In(Vector2 p) => V(0, (SP - p.y) / (Rise * Rise), (CZ - p.x) / (HW * HW)).normalized; pen.Smooth(Vault, V(x0, a.y, a.x), V(x1, a.y, a.x), V(x1, b.y, b.x), V(x0, b.y, b.x), In(a), In(a), In(b), In(b), x0, i * 0.4f); }
            bool rings = k.skin == Skin.Rings; float every = rings ? 1.6f : 4f, wide = rings ? 0.34f : 0.16f, deep = rings ? 0.13f : 0.06f; var rib = rings ? Vault : k.skin == Skin.Brick ? Grey : k.skin == Skin.Neon ? Ink : StreetKit.Colour(k.vault * 0.82f, 0.35f);
            for (float x = x0 + every / 2; x < x1; x += every)
            {
                for (int i = 0; i < n; i++) { var a = Arch(i * Mathf.PI / n); var b = Arch((i + 1) * Mathf.PI / n); Vector2 In(Vector2 p) => p + (new Vector2(CZ, SP - 0.4f) - p).normalized * deep; Vector2 c = In(a), e = In(b); var mid = (a + b) / 2; var inward = V(0, SP - 0.3f - mid.y, CZ - mid.x); Q(rib, V(x - wide / 2, c.y, c.x), V(x + wide / 2, c.y, c.x), V(x + wide / 2, e.y, e.x), V(x - wide / 2, e.y, e.x), inward); foreach (int s in new[] { -1, 1 }) Q(rib, V(x + s * wide / 2, a.y, a.x), V(x + s * wide / 2, b.y, b.x), V(x + s * wide / 2, e.y, e.x), V(x + s * wide / 2, c.y, c.x), V(s, 0, 0)); }
                foreach (var (z, s) in new[] { (ZB, 1), (ZF, -1) }) if (rings || k.skin == Skin.Brick) Box(rib, x, z > 0 ? YB : 0, z + s * deep / 2, wide, SP - (z > 0 ? YB : 0), deep);
            }
            // Neon round every third rib.
            if (k.skin == Skin.Neon) for (float x = x0 + 4; x < x1; x += 8) for (int i = 0; i < n; i++) { var a = Arch(i * Mathf.PI / n); var b = Arch((i + 1) * Mathf.PI / n); Rod(StreetKit.Colour(Mathf.RoundToInt(x / 8) % 2 == 0 ? k.band : C("#22b8d8"), 0.2f, true), V(x, a.y - 0.1f, Mathf.Lerp(a.x, CZ, 0.025f)), V(x, b.y - 0.1f, Mathf.Lerp(b.x, CZ, 0.025f)), 0.045f); }
            // One long light the length of the platform, and a cove over the far wall.
            Box(Ink, (x0 + x1) / 2, 3.78f, -0.5f, x1 - x0, 0.12f, 0.34f); Box(Lamp, (x0 + x1) / 2, 3.755f, -0.5f, x1 - x0 - 0.1f, 0.024f, 0.2f); for (float x = x0 + 2; x < x1; x += 4) foreach (float q in new[] { -0.6f, -0.4f }) pen.Lathe(Ink, V(x, 3.88f, q), 6, 0.012f, 0, 0.012f, Over(q) - 3.9f); Box(Ink, (x0 + x1) / 2, 2.68f, ZF - 0.12f, x1 - x0, 0.1f, 0.2f); Box(Lamp, (x0 + x1) / 2, 2.655f, ZF - 0.12f, x1 - x0 - 0.1f, 0.024f, 0.09f);
        }

        void Furnish(int bay)
        {
            float x = X0 + bay * 16; Vector3 f = Vector3.forward, b = Vector3.back; float at = ZB + 0.05f, far = ZF - 0.05f;
            // The name down both walls, where you see it from a train.
            Name(V(x + 8, 1.78f, far), b, 0.5f); Name(V(x + 3.2f, 1.86f, at), f, 0.34f); Name(V(x + 12.4f, 1.86f, at), f, 0.34f);
            int n = rnd.Next(1, 8); foreach (float q in new[] { 2.2f, 3.9f, 12.2f, 13.9f }) Poster(1 + n++ % 7, V(x + q, 1.12f, far), b, 1.5f); foreach (float q in new[] { 6.0f, 7.5f }) Poster(1 + n++ % 7, V(x + q, 1.28f, at), f, 1.3f);
            // Seats under the names, a bin, and one thing of use in each length.
            foreach (float q in new[] { 3.2f, 12.4f }) Seats(x + q); Bin(x + 5.0f);
            switch (bay)
            {
                case 0: Panel(NetroSigns.Map, NetroSigns.Glowing, V(x + 9.6f, 1.42f, at), f, 1.76f, 1.1f); break;
                case 1: Help(x + 9.2f); Outside(NetroSigns.Cctv, V(x + 10.0f, 1.6f, at), f, 0.5f, 0.5f); break;
                case 2: Panel(LineOf(Loop.Contains(k.label)), Print(true), V(x + 9.7f, 1.5f, at), f, 2.4f, 0.3f); if (Loop.Contains(k.label) && Cross.Contains(k.label)) Panel(LineOf(false), Print(true), V(x + 9.7f, 1.1f, at), f, 2.4f, 0.3f); break;
                default: Door(x + 9.8f, at, f); break;
            }
            // Next train, on both faces; the way out; a camera.
            float s = x + (bay == 0 ? 11 : 8); if (bay != 3) Board(s); if (bay % 2 == 1) Hang(1, x + 2, -1.6f, 2.75f, 1, 0.24f); if (bay == 0) Hang(1, x + 1.4f, -1.2f, 3.2f, 1, 0.3f); pen.Lathe(Ink, V(x + 14.5f, 3.3f, -2.2f), 10, 0, 0, 0.09f, 0.04f, 0.1f, 0.12f, 0.03f, 0.13f, 0.03f, Over(-2.2f) - 3.3f);
            Outside(NetroSigns.Strip(5), V(x + 10.6f, 2.23f, far), b, 1.6f, 0.2f);
        }
        void Seats(float x) { NetroSkin.Bench(pen, V(x, 0, ZB + 0.33f), Vector3.right, Vector3.forward, false); Stop(x - 1.25f, x + 1.25f, 0, 0.9f, ZB, ZB + 0.58f); }
        void Bin(float x, float z = ZB + 0.3f) { NetroSkin.Bin(pen, V(x, 0, z)); Stop(x - 0.22f, x + 0.22f, 0, 1, z - 0.22f, z + 0.22f); }
        void Help(float x) { Box(Teal, x, 0, ZB + 0.1f, 0.42f, 1.75f, 0.2f); Outside(NetroSigns.Help, V(x, 1.32f, ZB + 0.205f), Vector3.forward, 0.40f, 0.8f, true); Stop(x - 0.21f, x + 0.21f, 0, 1.75f, ZB, ZB + 0.2f); }
        void Door(float x, float z, Vector3 to) { float s = to.z; Box(Ink, x, 0, z, 1.08f, 2.14f, 0.1f); Box(StreetKit.Colour(new Color(0.34f, 0.37f, 0.40f), 0.35f), x, 0.02f, z + s * 0.02f, 0.92f, 2.04f, 0.09f); Box(Galv, x, 0.05f, z + s * 0.068f, 0.86f, 0.22f, 0.006f); Box(Galv, x + 0.36f, 0.98f, z + s * 0.09f, 0.14f, 0.03f, 0.04f); Sign(Print(false), Strip(3), V(x, 1.55f, z + s * 0.072f), to, 0.55f, 0.13f); }
        void Board(float x)
        {
            const float z = -0.9f, y = 2.78f; pen.Soft(Ink, V(x, y - 0.24f, z), Vector3.forward, 2.3f, 0.48f, 0.14f); foreach (int e in new[] { -1, 1 }) { pen.Lathe(Ink, V(x, y + 0.24f, z + e * 0.8f), 6, 0.014f, 0, 0.014f, Over(z) - y - 0.2f); pen.Soft(Black, V(x + e * 0.072f, y - 0.2f, z), Vector3.forward, 2.2f, 0.4f, 0.006f); var t = InteriorKit.Text(shell, "", V(x + e * 0.08f, y, z), V(e, 0, 0), 0.12f, new Color(1f, 0.62f, 0.14f)); boards.Add(t.GetComponent<TextMesh>()); }
        }

        // ------------------------------------------------------------------------------------------ the ends, the tunnels and the track
        static float BoreAt(float z) { float q = (z - Rails) / Bore; return Mathf.Abs(q) >= 1 ? -9 : 2.35f + 1.65f * Mathf.Sqrt(1 - q * q); }
        void Ends()
        {
            foreach (var (x, to) in new[] { (X0, 1f), (X1, -1f) })
            {
                var zs = new List<float> { ZB, ZF, Rails - Bore, Rails - Bore + 0.001f, Rails + Bore, Rails + Bore - 0.001f, ZE, ZE + 0.001f, -3.2f, -3.199f, 1.0f, 1.001f }; for (int i = 1; i < 30; i++) zs.Add(Mathf.Lerp(ZB, ZF, i / 30f)); for (int i = 1; i < 12; i++) zs.Add(Rails - Bore * Mathf.Cos(i * Mathf.PI / 12)); zs.Sort();
                float Foot(float z) { float b = BoreAt(z); if (b > -5) return b; if (to > 0 && z > -3.2f && z < 1.0f) return 2.75f; return z > ZE ? YB : 0; }
                for (int i = 0; i + 1 < zs.Count; i++) { float a = zs[i], b = zs[i + 1], m = (a + b) / 2; if (b - a < 0.0005f) continue; float fa = BoreAt(m) > -5 ? Mathf.Max(2.35f, BoreAt(a)) : Foot(m), fb = BoreAt(m) > -5 ? Mathf.Max(2.35f, BoreAt(b)) : Foot(m); Q(Upper, V(x, fa, a), V(x, fb, b), V(x, Over(b), b), V(x, Over(a), a), V(to, 0, 0), a, fa); }
                // A ring of the station's colour round the tunnel mouth, and the tunnel beyond.
                for (int i = 0; i < 14; i++) { float a = i * Mathf.PI / 14, b = (i + 1) * Mathf.PI / 14; Vector3 P(float t, float r) => V(x + to * 0.02f, 2.35f + (1.65f + r) * Mathf.Sin(t), Rails + (Bore + r) * Mathf.Cos(t)); Q(Band, P(a, 0), P(b, 0), P(b, 0.16f), P(a, 0.16f), V(to, 0, 0)); }
                float end = to > 0 ? XW : XE, back = -to; for (float q = 0; q < Mathf.Abs(end - x) - 0.1f; q += 8)
                {
                    float x0 = x + back * q, x1 = x + back * Mathf.Min(q + 8, Mathf.Abs(end - x)); foreach (int s in new[] { -1, 1 }) Q(Soot, V(x0, YB, Rails + s * Bore), V(x1, YB, Rails + s * Bore), V(x1, 2.35f, Rails + s * Bore), V(x0, 2.35f, Rails + s * Bore), V(0, 0, -s), q);
                    for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 P(float X, float t) => V(X, 2.35f + 1.65f * Mathf.Sin(t), Rails + Bore * Mathf.Cos(t)); var mid = (P(x0, a) + P(x0, b)) / 2; Q(Soot, P(x0, a), P(x1, a), P(x1, b), P(x0, b), V(0, 1.8f - mid.y, Rails - mid.z), q); }
                    Box(Dark, (x0 + x1) / 2, 1.0f, Rails + Bore - 0.05f, 8, 0.05f, 0.1f); Box(Dark, (x0 + x1) / 2, 1.25f, Rails + Bore - 0.05f, 8, 0.05f, 0.1f); if (q > 5) Box(Lamp, (x0 + x1) / 2, 2.2f, Rails + Bore - 0.06f, 0.3f, 0.08f, 0.05f);
                }
                Q(Black, V(end, YB, Rails - 2), V(end, YB, Rails + 2), V(end, 4.2f, Rails + 2), V(end, 4.2f, Rails - 2), V(to, 0, 0));
                // No further along the platform than this.
                if (to < 0) { Outside(NetroSigns.Strip(6), V(x - 0.03f, 1.5f, -0.2f), Vector3.left, 2.4f, 0.3f); }
            }
        }
        void Track()
        {
            var steel = StreetKit.Colour(new Color(0.50f, 0.49f, 0.48f), 0.7f); Q(Soot, V(XW, YB, ZE - 0.3f), V(XE, YB, ZE - 0.3f), V(XE, YB, ZF), V(XW, YB, ZF), Vector3.up); foreach (int s in new[] { -1, 1 }) { Box(steel, (XW + XE) / 2, Down - 0.16f, Rails + s * 0.75f, XE - XW, 0.16f, 0.07f); Box(Dark, (XW + XE) / 2, Down - 0.17f, Rails + s * 0.75f, XE - XW, 0.03f, 0.15f); }
            for (float x = X0 - 14; x < X1 + 20; x += 0.72f) Box(Grey, x, YB, Rails, 0.26f, 0.24f, 2.3f); Box(Dark, (XW + XE) / 2, YB, Rails, XE - XW, 0.02f, 0.4f); Box(steel, (XW + XE) / 2, 3.80f, Rails, XE - XW, 0.09f, 0.05f); for (float x = X0 + 2; x < X1; x += 4) pen.Lathe(Ink, V(x, 3.89f, Rails), 6, 0.02f, 0, 0.02f, Over(Rails) - 3.88f);
        }

        // ------------------------------------------------------------------------------------------ the ticket hall
        void Hall()
        {
            Q(Paving, V(0, 0, ZB), V(X0, 0, ZB), V(X0, 0, ZH), V(0, 0, ZH), Vector3.up); Along(ZH, -1, 0, X0, HallHigh); Along(ZB, 1, 0, X0, HallHigh);
            // The end walls: one with the steps coming down through it, one open to the platform.
            void End(float x, float to, float z0, float z1, float high) { void R(Material m, float a, float b, float y0, float y1) { if (b > a && y1 > y0) Q(m, V(x, y0, a), V(x, y0, b), V(x, y1, b), V(x, y1, a), V(to, 0, 0), a, y0); } foreach (var (m, y0, y1) in new[] { (Ink, 0f, 0.16f), (Wall, 0.16f, 1.36f), (Upper, 1.36f, 2.1f), (Band, 2.1f, 2.36f), (Upper, 2.36f, HallHigh) }) { R(m, ZB, z0, y0, y1); R(m, z1, ZH, y0, y1); if (y1 > high) R(m, z0, z1, Mathf.Max(y0, high), y1); } }
            End(0, 1, -2.0f, 0.4f, 2.7f); End(X0 - 0.3f, -1, -3.2f, 1.0f, 2.75f); foreach (float z in new[] { -3.2f, 1.0f }) Q(Ink, V(X0 - 0.3f, 0, z), V(X0, 0, z), V(X0, 2.75f, z), V(X0 - 0.3f, 2.75f, z), V(0, 0, z < 0 ? 1 : -1)); Q(Ink, V(X0 - 0.3f, 2.75f, -3.2f), V(X0, 2.75f, -3.2f), V(X0, 2.75f, 1.0f), V(X0 - 0.3f, 2.75f, 1.0f), Vector3.down);
            // A slatted ceiling with two runs of light in it.
            Q(StreetKit.Colour(k.vault * 0.5f, 0.1f), V(0, HallHigh, ZB), V(X0, HallHigh, ZB), V(X0, HallHigh, ZH), V(0, HallHigh, ZH), Vector3.down); var slat = StreetKit.Colour(k.vault * 0.92f, 0.45f); for (float z = ZB + 0.1f; z < ZH; z += 0.2f) Box(slat, X0 / 2, HallHigh - 0.09f, z, X0, 0.05f, 0.13f); foreach (float z in new[] { -2.3f, 0.8f }) { Box(Ink, X0 / 2, HallHigh - 0.13f, z, X0 - 1, 0.06f, 0.24f); Box(Lamp, X0 / 2, HallHigh - 0.145f, z, X0 - 1.2f, 0.024f, 0.14f); }
            // Tickets.
            for (int i = 0; i < 4; i++) { float x = 5.4f + i * 1.02f; Box(Orange, x, 0, ZH - 0.3f, 0.94f, 1.95f, 0.6f); Outside(NetroSigns.Machine, V(x, 0.98f, ZH - 0.605f), Vector3.back, 0.92f, 1.88f, true); } Box(Ink, 6.93f, 1.95f, ZH - 0.35f, 4.1f, 0.42f, 0.7f); Sign(Print(true), Strip(2), V(6.93f, 2.16f, ZH - 0.705f), Vector3.back, 1.1f, 0.335f); Stop(4.9f, 8.95f, 0, 2.2f, ZH - 0.6f, ZH);
            Panel(NetroSigns.Map, NetroSigns.Glowing, V(11.0f, 1.45f, ZH - 0.05f), Vector3.back, 1.92f, 1.2f); Poster(0, V(12.75f, 1.45f, ZH - 0.05f), Vector3.back, 1.2f); Poster(2, V(3.9f, 1.4f, ZH - 0.05f), Vector3.back, 1.3f); Name(V(2.4f, 2.62f, ZB + 0.05f), Vector3.forward, 0.32f);
            // The kiosk, shut: a counter, a shutter pulled down, yesterday's bills. Then the way through for staff.
            Box(Ink, 7.6f, 0, ZB + 0.2f, 4.4f, 1.0f, 0.4f); Box(Galv, 7.6f, 1.0f, ZB + 0.24f, 4.5f, 0.05f, 0.52f); for (int i = 0; i < 13; i++) Box(StreetKit.Colour(new Color(0.60f, 0.61f, 0.63f), 0.45f), 7.6f, 1.06f + i * 0.09f, ZB + 0.12f, 4.2f, 0.075f, 0.05f + (i % 2) * 0.012f); Box(Teal, 7.6f, 2.24f, ZB + 0.3f, 4.5f, 0.36f, 0.6f); InteriorKit.Text(shell, "Platform Pasties", V(7.6f, 2.42f, ZB + 0.61f), Vector3.forward, 0.22f, new Color(0.96f, 0.94f, 0.88f)); InteriorKit.Text(shell, "Back at half six. Don't bang on the shutter.", V(7.6f, 1.7f, ZB + 0.16f), Vector3.forward, 0.075f, new Color(0.08f, 0.08f, 0.1f)); Stop(5.4f, 9.85f, 0, 2.2f, ZB, ZB + 0.5f);
            Door(11.6f, ZB + 0.05f, Vector3.forward); Poster(5, V(3.9f, 1.4f, ZB + 0.05f), Vector3.forward, 1.3f); Bin(4.6f); Bin(12.7f); Help(17.2f); Outside(NetroSigns.Cctv, V(18.2f, 1.6f, ZB + 0.02f), Vector3.forward, 0.5f, 0.5f); Poster(6, V(16.4f, 1.4f, ZH - 0.05f), Vector3.back, 1.3f); Poster(1, V(17.8f, 1.4f, ZH - 0.05f), Vector3.back, 1.3f);
            // Gates right across, five ways through.
            for (int i = 0; i < 6; i++)
            {
                float z = -3.43f + i * 1.06f; Box(Galv, Gate, 0, z, 1.6f, 0.98f, 0.2f); Box(Ink, Gate, 0.98f, z, 1.6f, 0.05f, 0.22f); Stop(Gate - 0.8f, Gate + 0.8f, 0, 1.05f, z - 0.1f, z + 0.1f); foreach (int e in new[] { -1, 1 }) { Outside(NetroSigns.Validator, V(Gate + e * 0.806f, 0.72f, z), V(e, 0, 0), 0.18f, 0.36f, true); if (i < 5) { bool go = i != 2; Box(StreetKit.Colour((e < 0) == (i > 2) || !go ? new Color(0.1f, 0.85f, 0.3f) : new Color(0.95f, 0.12f, 0.08f), 0.2f, true), Gate + e * 0.7f, 1.03f, z, 0.1f, 0.012f, 0.1f); } }
                if (i < 5) Q(Glass, V(Gate - 0.25f, 0.2f, z + 0.13f), V(Gate + 0.25f, 0.2f, z + 0.13f), V(Gate + 0.25f, 1.25f, z + 0.13f), V(Gate - 0.25f, 1.25f, z + 0.13f), Vector3.forward);
            }
            Hang(0, Gate - 0.4f, -0.8f, 2.75f, -1, 0.34f); Hang(1, Gate + 0.4f, -0.8f, 2.75f, 1, 0.34f);
        }
        /// <summary>The way out: two flights of ten between tiled walls, a landing between, up to where the daylight comes round the corner.</summary>
        void Steps()
        {
            const float z0 = -2.0f, z1 = 0.4f, first = -0.9f, run = 0.32f, rise = 0.153f, rest = 1.6f, hi = 2.7f; const int each = 10; float mid = first - (each - 1) * run, half = each * rise, top = mid - rest - (each - 1) * run, up = 2 * half, end = top - 2.4f; var tube = NetroSkin.Stainless; var warn = Tinted("Coping", new Color(0.96f, 0.80f, 0.50f));
            Q(Paving, V(first, 0, z0), V(0, 0, z0), V(0, 0, z1), V(first, 0, z1), Vector3.up); Q(Paving, V(mid - rest, half, z0), V(mid, half, z0), V(mid, half, z1), V(mid - rest, half, z1), Vector3.up); Q(Paving, V(end, up, z0), V(top, up, z0), V(top, up, z1 + 3), V(end, up, z1 + 3), Vector3.up);
            foreach (var (x, y) in new[] { (first, 0f), (mid - rest, half) }) for (int i = 0; i < each; i++) { float a = x - i * run, b = y + (i + 1) * rise; Q(Grey, V(a, b - rise, z0), V(a, b - rise, z1), V(a, b, z1), V(a, b, z0), Vector3.right); if (i < each - 1) Q(Grey, V(a - run, b, z0), V(a, b, z0), V(a, b, z1), V(a - run, b, z1), Vector3.up); Q(NetroSkin.Yellow, V(a - 0.055f, b + 0.003f, z0), V(a, b + 0.003f, z0), V(a, b + 0.003f, z1), V(a - 0.055f, b + 0.003f, z1), Vector3.up); Q(NetroSkin.Yellow, V(a + 0.003f, b - 0.03f, z0), V(a + 0.003f, b - 0.03f, z1), V(a + 0.003f, b, z1), V(a + 0.003f, b, z0), Vector3.right); }
            Q(warn, V(-0.45f, 0.004f, z0), V(-0.45f, 0.004f, z1), V(0.3f, 0.004f, z1), V(0.3f, 0.004f, z0), Vector3.up); Q(warn, V(top - 0.45f, up + 0.004f, z0), V(top - 0.45f, up + 0.004f, z1), V(top - 1.25f, up + 0.004f, z1), V(top - 1.25f, up + 0.004f, z0), Vector3.up);
            // Along the foot of the walls: level, up, level, up, level. The ceiling keeps above it.
            var line = new[] { (0f, 0f), (first, 0f), (mid, half), (mid - rest, half), (top, up), (end, up) };
            for (int i = 0; i + 1 < line.Length; i++)
            {
                var (xa, ya) = line[i]; var (xb, yb) = line[i + 1]; bool land = i == line.Length - 2; foreach (var (z, to) in new[] { (z0, 1f), (z1, -1f) })
                {
                    if (land && to < 0) continue; var t = V(0, 0, to); Q(Wall, V(xb, Mathf.Min(ya, yb), z), V(xa, ya, z), V(xa, ya + hi, z), V(xb, yb + hi, z), t, xb, yb); Q(Band, V(xb, yb + 2.1f, z + to * 0.006f), V(xa, ya + 2.1f, z + to * 0.006f), V(xa, ya + 2.3f, z + to * 0.006f), V(xb, yb + 2.3f, z + to * 0.006f), t); if (land) continue;
                    foreach (float h in new[] { 0.95f, 0.68f }) Rod(tube, V(xa, ya + h, z + to * 0.09f), V(xb, yb + h, z + to * 0.09f), 0.042f); for (int q = 0; q <= 2; q++) { float f = q / 2f, x = Mathf.Lerp(xa, xb, f), y = Mathf.Lerp(ya, yb, f) + 0.90f; pen.Soft(tube, V(x, y, z + to * 0.045f), Vector3.forward, 0.09f, 0.03f, 0.03f); }
                }
                Q(Vault, V(xa, ya + hi, z0), V(xb, yb + hi, z0), V(xb, yb + hi, land ? z1 + 3 : z1), V(xa, ya + hi, land ? z1 + 3 : z1), Vector3.down); if (!land) Rod(Lamp, V(Mathf.Lerp(xa, xb, 0.2f), Mathf.Lerp(ya, yb, 0.2f) + hi - 0.05f, (z0 + z1) / 2), V(Mathf.Lerp(xa, xb, 0.8f), Mathf.Lerp(ya, yb, 0.8f) + hi - 0.05f, (z0 + z1) / 2), 0.09f);
            }
            Q(Wall, V(end, up, z0), V(end, up, z1 + 3), V(end, up + hi, z1 + 3), V(end, up + hi, z0), Vector3.right); Q(Wall, V(top, up, z1), V(top, up, z1 + 3), V(top, up + hi, z1 + 3), V(top, up + hi, z1), Vector3.left); Q(StreetKit.Colour(new Color(0.78f, 0.88f, 1f), 0.1f, true), V(end, up, z1 + 3), V(top, up, z1 + 3), V(top, up + hi, z1 + 3), V(end, up + hi, z1 + 3), Vector3.back);
            Poster(7, V(end + 0.04f, up + 1.45f, -0.8f), Vector3.right, 1.3f); Hang(1, 0.25f, -0.8f, 2.95f, 1, 0.34f); Stop(-1.4f, -1.0f, 0, 2.6f, z0, z1); foreach (float z in new[] { z0 - 0.1f, z1 + 0.1f }) Stop(-1.2f, 0, 0, 2.6f, z - 0.1f, z + 0.1f);
        }
        void Solids()
        {
            Stop(-1.4f, X1, -0.3f, 0, ZB, ZE); Stop(0, X1, 0, 4, ZB - 0.3f, ZB); Stop(0, X0, 0, 4, ZH, ZH + 0.3f); Stop(X0, X1, 0, 4, ZE, ZE + 0.2f); Stop(X1, X1 + 0.3f, 0, 4, ZB, ZE); Stop(-0.3f, 0, 0, 3, ZB, -2.0f); Stop(-0.3f, 0, 0, 3, 0.4f, ZH); Stop(X0 - 0.3f, X0, 0, 3, ZB, -3.2f); Stop(X0 - 0.3f, X0, 0, 3, 1.0f, ZE + 0.2f);
        }
        void Lamps()
        {
            void L(float x, float y, float z, float range, float power, Color c) { var g = new GameObject("light"); g.transform.SetParent(lamps, false); g.transform.localPosition = V(x, y, z); var l = g.AddComponent<Light>(); l.type = LightType.Point; l.range = range; l.intensity = power; l.color = c; l.shadows = LightShadows.None; }
// Down from the light troughs, with a little thrown back up at the vault.
            void D(float x, float y, float z, float power, Color c) { var g = new GameObject("downlight"); g.transform.SetParent(lamps, false); g.transform.localPosition = V(x, y, z); g.transform.localRotation = Quaternion.Euler(90, 0, 0); var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 156; l.innerSpotAngle = 90; l.range = 13; l.intensity = power; l.color = c; l.shadows = LightShadows.None; }
            var warm = new Color(1f, 0.955f, 0.88f); bool neon = k.skin == Skin.Neon; float p = neon ? 16 : k.skin == Skin.Rings ? 24 : 24; for (int i = 0; i < 8; i++) { D(X0 + 4 + i * 8, 3.72f, -0.5f, p, warm); L(X0 + 8 + i * 8, 2.4f, 1.0f, 10, neon ? 7f : 3f, neon ? i % 2 == 0 ? k.band : C("#22b8d8") : warm); }
            foreach (float x in new[] { 3f, 8f, 13f, 18f }) { D(x, HallHigh - 0.18f, -2.3f, p * 0.5f, warm); D(x, HallHigh - 0.18f, 0.8f, p * 0.5f, warm); } L(10, 1.8f, -0.8f, 12, 3, warm); L(-2.4f, 2.6f, -0.8f, 6, 3, warm); L(-5.6f, 4.0f, -0.8f, 6, 3, warm); L(-9.6f, 5.2f, 1.0f, 7, 5f, new Color(0.8f, 0.9f, 1f));
        }
    }

    /// <summary>Runs the trains through a station below ground, and its next-train boards.</summary>
    public sealed class NetroTube : MonoBehaviour
    {
        const float Every = 95, In = 14, Wait = 24, Speed = 14; NetroTrains.Loose train; List<TextMesh> boards; string first, second; float from; int said = -1; public bool Standing { get; private set; }
        public void Set(List<TextMesh> b, bool loop, string stop)
        {
            boards = b; first = loop ? "Loop, clockwise" : stop == "Deep Line" ? "South Bank" : "Deep Line"; second = stop == "Tanner Road" ? "Deep Line" : first; train = new NetroTrains.Loose(transform); from = Application.isPlaying ? Time.time - Every + 22 : 0; Show(Application.isPlaying ? Every - 22 : In + 10);
        }
        void Update() { if (train != null) Show(Mathf.Repeat(Time.time - from, Every)); }
        /// <summary>The station as it is this many seconds after a train first shows in the tunnel.</summary>
        public void Show(float t)
        {
            float d, leave = t - In - Wait; if (t < In) d = Speed * (In - t) - (In * In - t * t) / 2 + 0; else d = leave < 0 ? 0 : -leave * leave * 0.45f; if (t < In) { float q = In - t; d = q * q / 2; }
            bool here = d > -112; float open = Mathf.Clamp01(Mathf.Min((t - In - 1.2f) / 1.6f, (In + Wait - 3f - t) / 1.6f)); Standing = open > 0.9f; train.Show(here); if (here) train.Put(new Vector3(NetroBelow.Middle + d, NetroBelow.Down, NetroBelow.Rails), Vector3.left, open);
            float due = t < In ? 0 : leave < 0 ? 0 : Every - t + In; int mins = Mathf.CeilToInt(due / 60), key = (t < In + Wait ? 100 : 0) + mins; if (key == said) return; said = key;
            string now = t < In + Wait ? first + "   now" : first + "   " + mins + (mins == 1 ? " min" : " mins"); string next = second + "   " + (mins + 2) + " mins"; foreach (var b in boards) if (b != null) b.text = "1  " + now + "\n1  " + next;
        }
    }
}
