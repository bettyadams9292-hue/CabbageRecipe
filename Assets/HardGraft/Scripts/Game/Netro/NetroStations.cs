using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;
using L = HardGraft.Game.TownPlan.Netro.Line;
using On = HardGraft.Game.TownPlan.Netro.On;

namespace HardGraft.Game.TownPlan
{
    /// <summary>Netro's printed things (Resources/World/NetroSigns.png, made by Tools/Netro/signs.py; the same layout in pixels, 4096 square).</summary>
    public static class NetroSigns
    {
        static readonly string[] names = { "Ironbridge", "Kingsbarrow", "Hetton Heap", "Enterprise Park", "Crown Heights", "Northgate", "Kielder", "Burn Dene", "Kirk Lane", "Brack Central", "South Bank", "Netro" };
        static Material mat, lit, mural;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { mat = null; lit = null; mural = null; }
        /// <summary>Each station's own enamel picture (Resources/World/NetroMurals.png, made by Tools/Netro/murals.py).</summary>
        public static Material Murals { get { if (mural == null) { mural = new Material(StreetKit.Lit) { name = "netro murals", hideFlags = global::HardGraft.Game.Made.Kept }; var t = Resources.Load<Texture2D>("World/NetroMurals"); if (t != null) t.anisoLevel = 8; mural.SetTexture("_BaseMap", t); mural.mainTexture = t; mural.SetFloat("_Smoothness", 0.72f); } return mural; } }
        public static bool Mural(string n, out Rect uv) { int i = System.Array.IndexOf(names, n); uv = i >= 0 && i < 10 ? Px(i % 2 * 2048, i / 2 * 768, 2048, 768) : default; return i >= 0 && i < 10; }
        public static Material Printed { get { if (mat == null) mat = Make(false); return mat; } }
        /// <summary>The same, lit from behind: name boards, the map, the ticket machine's screen.</summary>
        public static Material Glowing { get { if (lit == null) lit = Make(true); return lit; } }
        static Material Make(bool glow)
        {
            var t = Resources.Load<Texture2D>("World/NetroSigns"); if (t != null) { t.anisoLevel = 12; t.mipMapBias = -0.9f; } var m = new Material(StreetKit.Lit) { name = glow ? "netro signs, lit" : "netro signs", hideFlags = global::HardGraft.Game.Made.Kept }; m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetFloat("_Smoothness", 0.45f);
            if (glow) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", new Color(0.42f, 0.42f, 0.42f)); } return m;
        }
        public static Rect Px(float x, float y, float w, float h) => new Rect((x + 1) / 4096, 1 - (y + h - 1) / 4096, (w - 2) / 4096, (h - 2) / 4096);
        public static Rect Name(string n) { int i = System.Array.IndexOf(names, n); if (i < 0) i = 11; return Px(i % 2 * 2048, i / 2 * 176, 2048, 176); }
        /// <summary>A name board cut off after its name: how much of the strip a name this long needs.</summary>
        public static float NameWide(string n) => Mathf.Clamp01((230 + n.Length * 74f) / 2048);
        public static readonly Rect Map = Px(0, 1056, 2048, 1280), Mark = Px(2064, 1072, 480, 480), Totem = Px(2560, 1056, 256, 1024), Machine = Px(2816, 1056, 512, 1024), Help = Px(3328, 1056, 256, 512), Validator = Px(3584, 1056, 256, 512), Cctv = Px(3328, 1568, 512, 512);
        public static Rect Strip(int i) => Px(2048 + i % 2 * 1024, 2080 + i / 2 * 128, 1024, 128);
        public static Rect Poster(int i) => Px(i % 8 * 512, 2592 + i / 8 * 724, 512, 724);
    }

    /// <summary>
    /// The stations above ground: platforms cut to the trains, canopies, buildings to suit each place, footbridges, stairs, lifts, tickets,
    /// signs, seats and lights. Everything is set out from the middle of the platforms: a along the line, r to its right, y above the rails.
    /// </summary>
    public sealed class NetroStations : IWorldLayer, ITrueHeight
    {
        public string Name => "netro stations"; public int Order => 14; public float Radius => 320; public void Unload(RectInt cell) { }
        /// <summary>What sort of station each is, and which side its street is on (1: the right of the line).</summary>
        public enum Sort { Brick, Hall, Glass, Halt, Over, High }
        public static readonly Dictionary<string, (Sort sort, int street)> Kinds = new Dictionary<string, (Sort, int)>
        {
            ["Northgate"] = (Sort.Brick, -1), ["Kielder"] = (Sort.Hall, -1), ["Crown Heights"] = (Sort.Hall, -1), ["Enterprise Park"] = (Sort.Glass, -1), ["Kingsbarrow"] = (Sort.Glass, -1), ["Hetton Heap"] = (Sort.Brick, -1),
            ["Burn Dene"] = (Sort.Halt, 1), ["Ironbridge"] = (Sort.High, -1), ["Kirk Lane"] = (Sort.High, -1), ["Brack Central"] = (Sort.Over, -1),
        };
        const float P = Netro.Platform, E = Netro.Edge, B = Netro.Edge + Netro.Wide, HalfLong = 32f;

        MeshPen pen; Transform home; L l; int mid; Vector3 o, u, r; string name; System.Random rnd;
        Vector3 V(float a, float x, float y) { float i = Mathf.Clamp(mid + a / Netro.Step, 0, l.p.Length - 1.001f); int k = (int)i; return new Vector3(o.x, Mathf.Lerp(l.p[k].y, l.p[k + 1].y, i - k) + y, o.z) + u * a + r * x; }
        float G(float a, float x) { var q = o + u * a + r * x; return Land.At(q.x, q.z) - l.p[Mathf.Clamp(mid + Mathf.RoundToInt(a / Netro.Step), 0, l.p.Length - 1)].y; }

        // ---- colours
        static Material Ink => NetroSkin.Ink; static Material Cream => NetroSkin.Cream; static Material Orange => NetroSkin.Orange; static Material Teal => NetroSkin.Teal; static Material Heritage => NetroSkin.Heritage;
        /// <summary>A colour of each station's own, on its railings and shelter posts.</summary>
        static readonly Dictionary<string, Color> Accents = new Dictionary<string, Color> { ["Ironbridge"] = new Color(0.42f, 0.13f, 0.07f), ["Kingsbarrow"] = new Color(0.05f, 0.27f, 0.32f), ["Enterprise Park"] = new Color(0.10f, 0.22f, 0.38f), ["Crown Heights"] = new Color(0.33f, 0.06f, 0.10f), ["Kielder"] = new Color(0.07f, 0.21f, 0.16f), ["Burn Dene"] = new Color(0.13f, 0.26f, 0.12f), ["Kirk Lane"] = new Color(0.24f, 0.10f, 0.25f) };
        Material Accent => Accents.TryGetValue(name, out var c) ? NetroSkin.Paint(c) : kindNow == Sort.Brick ? Heritage : Ink;
        static Material Galv => NetroSkin.Galv; static Material Glass => NetroSkin.Glass; static Material Pave => TownMaterials.Flags; static Material Cast => NetroSkin.Cast; static Material Step => NetroSkin.Step;
        static Material Slate => NetroSkin.Slate; static Material Light => NetroSkin.Lamp; static Material Wood => ModelStock.Tint(TownMaterials.Get("Boards"), new Color(1.30f, 1.32f, 1.30f));

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            foreach (var line in Netro.Lines) foreach (var s in line.stops)
            {
                if (!Cells.Owns(cell, line.p[s.at])) continue; l = line; mid = s.at; name = s.name; o = l.p[mid]; u = l.u[mid]; r = l.r[mid]; home = new GameObject("station " + name).transform; home.SetParent(parent, false); home.position = Vector3.zero; rnd = new System.Random((int)TownBuildings.Hash(name.Length * 131 + name[0], 5)); NetroFloors.Start(name, o); if (!Kinds.TryGetValue(name, out var k)) k = (Sort.Halt, -1);
                kindNow = k.sort; pen = new MeshPen(); pen.Begin(new Vector3(o.x, 0, o.z)); foreach (int side in new[] { -1, 1 }) { Platform(side, k.sort); yield return null; }
                Print(); foreach (int side in new[] { -1, 1 }) { Furnish(side, k.sort, k.street); yield return null; }
                Print(); Street(k.sort, k.street, d); yield return null; Print();
            }
        }
        void Print() { var g = pen.Finish("station", home, ShadowCastingMode.On); if (g != null) g.GetComponent<OwnMesh>().draped = true; pen = new MeshPen(); pen.Begin(new Vector3(o.x, 0, o.z)); }

        // ------------------------------------------------------------------------------------------ tools
        void Box(Material m, float a, float x, float y, float la, float h, float lx) { if (m == Glass) Pane(a, x, y, la, h, lx); else pen.Soft(m, V(a, x, y), u, la, h, lx, a); }
        /// <summary>A sheet of glass, both faces, with what it reflects running on from one to the next.</summary>
        void Pane(float a, float x, float y, float la, float h, float lx) { bool along = la > lx; Vector3 p = V(a - (along ? la / 2 : 0), x - (along ? 0 : lx / 2), y), q = V(a + (along ? la / 2 : 0), x + (along ? 0 : lx / 2), y); float s = along ? a : x, w = along ? la : lx; pen.Face(Glass, p, q, q + Up * h, p + Up * h, new Vector2(s, 0.25f), new Vector2(s + w, 0.25f), new Vector2(s + w, 0.25f + h), new Vector2(s, 0.25f + h)); }
        /// <summary>A box that also stops you.</summary>
        void Hard(Material m, float a, float x, float y, float la, float h, float lx) { Box(m, a, x, y, la, h, lx); Stop(a, x, y, la, h, lx); }
        void Stop(float a, float x, float y, float la, float h, float lx) => NetroSolids.Block(home, "station", V(a, x, y), u, la, h, lx);
        /// <summary>Something to stand on: from one end to the other along the line, so wide across it.</summary>
        void Floor(float a0, float a1, float x, float y0, float y1, float wide) => NetroFloors.Add(name, V(a0, x, y0), V(a1, x, y1), wide);
        void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, float u0 = 0) { if (Vector3.Dot(Vector3.Cross(d - a, b - a), to) < 0) pen.Face(m, b, a, d, c, u0); else pen.Face(m, a, b, c, d, u0); }
        /// <summary>A strip along the platform between two lines, following the rails' own slope.</summary>
        void Run(Material m, float a0, float a1, float x0, float y0, float x1, float y1, Vector3 to) { for (float a = a0; a < a1 - 0.01f; a += 8) { float b = Mathf.Min(a1, a + 8); Quad(m, V(a, x0, y0), V(b, x0, y0), V(b, x1, y1), V(a, x1, y1), to, a); } }
        /// <summary>A printed face, facing <paramref name="to"/>: its middle, how wide and how high.</summary>
        void Sign(Rect uv, Vector3 mid, Vector3 to, float w, float h, bool lit = false, Material on = null)
        {
            var side = Vector3.Cross(to, Vector3.up).normalized * (w / 2); var up = Vector3.up * (h / 2); Vector3 a = mid - side - up, b = mid + side - up;   // left to right as you read it
            if (Vector3.Dot(Vector3.Cross(up, b - a), to) < 0) { side = -side; a = mid - side - up; b = mid + side - up; }
            pen.Face(on ?? (lit ? NetroSigns.Glowing : NetroSigns.Printed), a, b, b + up * 2, a + up * 2, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax));
        }
        /// <summary>The station's name on a dark board, read from both sides or one.</summary>
        void NameBoard(Vector3 mid, Vector3 to, float h, bool both, bool lit = true)
        {
            var uv = NetroSigns.Name(name); float f = NetroSigns.NameWide(name); uv.width *= f; float w = h * 2048 / 176f * f; pen.Soft(Ink, mid - Vector3.up * (h / 2 + 0.03f), Vector3.Cross(Vector3.up, to), w + 0.08f, h + 0.06f, 0.07f); Sign(uv, mid + to * 0.041f, to, w, h, lit); if (both) Sign(uv, mid - to * 0.041f, -to, w, h, lit);
        }
        void Poster(int i, Vector3 mid, Vector3 to, float h = 1.5f) { float w = h * 512 / 724f; pen.Soft(Ink, mid - Vector3.up * (h / 2 + 0.05f), Vector3.Cross(Vector3.up, to), w + 0.1f, h + 0.1f, 0.05f); if (i == 0) Sign(NetroSigns.Poster(0), mid + to * 0.03f, to, w, h); else Sign(Posters.Uv(Posters.At(Posters.Station, mid, (uint)i)), mid + to * 0.03f, to, w, h, false, Posters.Framed); }
        void Post(float a, float x, float y, float h, float w, Material m) => pen.Lathe(m, V(a, x, y), 10, w, 0, w, h);
        /// <summary>Railings: uprights, two rails, and bars between them.</summary>
        void Rail(Vector3 a, Vector3 b, float h = 1.15f, Material m = null, bool solid = true)
        {
            m ??= Accent; var v = b - a; float len = v.magnitude; if (len < 0.2f) return; v /= len; var flat = new Vector3(v.x, 0, v.z).normalized; int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f)); for (int i = 0; i <= n; i++) { var f = Vector3.Lerp(a, b, i / (float)n); pen.Soft(m, f, flat, 0.06f, h, 0.06f); if (Mathf.Abs(v.y) < 0.02f) pen.Soft(Galv, f, flat, 0.15f, 0.018f, 0.15f); }
            var bars = TownMaterials.Get("Railing"); var up = Vector3.up * (h - 0.14f); pen.Face(bars, a + Vector3.up * 0.08f, b + Vector3.up * 0.08f, b + up, a + up, new Vector2(0, 0), new Vector2(len, 0), new Vector2(len, 1), new Vector2(0, 1));
            pen.Soft(m, (a + b) / 2 + Vector3.up * (h - 0.05f), v, len, 0.05f, 0.07f); pen.Soft(m, (a + b) / 2 + Vector3.up * 0.08f, v, len, 0.04f, 0.05f); if (solid) NetroSolids.Block(home, "station rail", new Vector3((a.x + b.x) / 2, Mathf.Min(a.y, b.y), (a.z + b.z) / 2), flat, len, 1.5f + Mathf.Abs(a.y - b.y), 0.12f);
        }
        static Vector3 Up => Vector3.up;

        // ------------------------------------------------------------------------------------------ the platforms
        void Platform(int k, Sort sort)
        {
            var into = -r * k; Vector3 outward = r * k; bool high = l.on[mid] != On.Ground; float under = high ? 0.45f : 0;
            // Edge: a pale coping, warning studs, the orange line; then the walking surface.
            Run(NetroSkin.Coping, -HalfLong, HalfLong, k * E, P, k * (E + 0.42f), P, Up); Run(NetroSkin.Tactile, -HalfLong, HalfLong, k * (E + 0.42f), P, k * (E + 0.82f), P, Up); Run(NetroSkin.Yellow, -HalfLong, HalfLong, k * (E + 0.82f), P, k * (E + 0.90f), P, Up); Run(TownMaterials.Get("TarmacOld"), -HalfLong, HalfLong, k * (E + 0.90f), P, k * (E + 0.94f), P, Up); Run(sort == Sort.Brick || sort == Sort.Over ? Pave : TownMaterials.Get("TarmacOld"), -HalfLong, HalfLong, k * (E + 0.94f), P, k * B, P, Up);
            Run(Cast, -HalfLong, HalfLong, k * E, P - 0.2f, k * E, P, into); Run(Cast, -HalfLong, HalfLong, k * E, P - 0.2f, k * (E + 0.3f), P - 0.2f, Vector3.down); Run(sort == Sort.Brick ? TownMaterials.Get("BrickSoot") : Cast, -HalfLong, HalfLong, k * (E + 0.3f), high ? 0.1f : -0.8f, k * (E + 0.3f), P - 0.2f, into);
            if (high)
            {   // On the viaduct the deck widens to carry them.
                Run(Cast, -HalfLong, HalfLong, k * B, 0.42f, k * B, P, outward); Run(Cast, -HalfLong, HalfLong, k * B, 0.42f, k * 4.4f, -0.95f, Vector3.down); foreach (int e in new[] { -1, 1 }) Quad(Cast, V(e * HalfLong, k * E, P), V(e * HalfLong, k * B, P), V(e * HalfLong, k * B, 0.42f), V(e * HalfLong, k * 4.2f, -0.95f), u * e);
            }
            else for (float a = -HalfLong; a < HalfLong; a += 8) { float low = Mathf.Min(G(a, k * (B + 0.3f)), G(a + 8, k * (B + 0.3f))) - 0.8f; Quad(Cast, V(a, k * B, low), V(a + 8, k * B, low), V(a + 8, k * B, P), V(a, k * B, P), outward, a); }
            foreach (int e in new[] { -1, 1 })
            {
                if (high) { Rail(V(e * HalfLong, k * (E + 0.3f), P), V(e * HalfLong, k * B, P)); continue; }
                // A ramp off each end, with a barrier across it: staff only past here.
                float a0 = e * HalfLong, a1 = e * (HalfLong + 7); Quad(TownMaterials.Get("TarmacOld"), V(a0, k * E, P), V(a1, k * E, -0.55f), V(a1, k * (E + 1.6f), -0.55f), V(a0, k * (E + 1.6f), P), Up); foreach (float x in new[] { E, E + 1.6f }) Quad(Cast, V(a0, k * x, P), V(a1, k * x, -0.55f), V(a1, k * x, -0.9f), V(a0, k * x, -0.9f), x < 4 ? into : outward);
                Quad(Cast, V(a0, k * (E + 1.6f), P), V(a0, k * B, P), V(a0, k * B, -1.4f), V(a0, k * (E + 1.6f), -1.4f), u * e); Rail(V(a0, k * (E + 1.6f), P), V(a0, k * B, P)); Sign(NetroSigns.Strip(6), V(a0 - e * 0.06f, k * (E + 1.9f), P + 0.75f), -u * e, 2.4f, 0.3f);
            }
            // What you stand on, for feet and wheels.
            Stop(0, k * (E + B) / 2, high ? 0.4f : -0.8f, HalfLong * 2, high ? P - 0.4f : P + 0.8f, B - E); Floor(-HalfLong, HalfLong, k * (E + B) / 2, P, P, B - E + 0.2f); if (!high) foreach (int e in new[] { -1, 1 }) Floor(e * HalfLong, e * (HalfLong + 7), k * (E + 0.8f), P, -0.6f, 1.6f);
            // Along the back: railings, open where the way in is (Street puts those in), or a windbreak up on the viaduct.
        }

        // ------------------------------------------------------------------------------------------ what's on them
        void Furnish(int k, Sort sort, int street)
        {
            var into = -r * k; float back = B - 0.12f;
            // Shelter: glass-backed under a curved canopy, or iron and glass at the older stations. On the street side it's nearer the way in.
            float at = k == street ? -13 : -2; if (sort == Sort.Halt) Shelter(k, -12, 4); else if (sort == Sort.Brick) Awning(k, k == street ? -11 : -8, k == street ? 11 : 8); else if (sort == Sort.Over) Shelter(k, 13, 24); else Shelter(k, at - 9, at + 9);
            // Lights, with a name on every other one.
            for (int i = 0; i < 6; i++)
            {
                float a = -HalfLong + 5.5f + i * 10.6f; Post(a, k * back, P, 4.3f, 0.055f, Ink); Box(Ink, a, k * (back - 0.55f), P + 4.25f, 0.18f, 0.07f, 1.25f); Box(Light, a, k * (back - 0.8f), P + 4.225f, 0.14f, 0.025f, 0.6f); NetroSkin.Shine(home, V(a, k * (back - 0.8f), P + 4.15f)); Box(Ink, a, k * back, P, 0.22f, 0.03f, 0.22f);
                if (i % 2 == 0) { NameBoard(V(a + 1.9f, k * (back - 0.02f), P + 2.15f), into, 0.36f, false); }
            }
            // Which way the trains go, over the platform, and the next train's time under it.
            foreach (float a in new[] { -5.5f, 19f }) { Box(Ink, a, k * (B - 1.2f), P + 2.72f, 0.09f, 0.06f, 2.2f); foreach (int e in new[] { -1, 1 }) Sign(NetroSigns.Strip(k == 1 ? 0 : 1), V(a + e * 0.06f, k * (B - 1.3f), P + 2.95f), u * e, 2.1f, 0.26f, true); Box(Ink, a, k * (B - 1.3f), P + 2.8f, 0.1f, 0.3f, 2.14f); Post(a, k * back, P, 3.1f, 0.05f, Ink); }
            // Map, times and posters on the back wall.
            float m = k == street ? 27f : -27f; Panel(m, k, NetroSigns.Map, 2.4f, 1.5f, into); Poster(0, V(m - 2.1f, k * (back - 0.02f), P + 1.55f), into); int n = rnd.Next(1, 8); for (int i = 0; i < 3; i++) Poster(1 + (n + i * 2) % 7, V(-22f + i * 1.45f + (k == street ? 0 : 38), k * (back - 0.02f), P + 1.55f), into);
            Sign(NetroSigns.Cctv, V(m + 1.75f, k * (back - 0.06f), P + 1.75f), into, 0.55f, 0.55f);
            // Seats away from the shelter, bins, a help point, a camera at each end.
            foreach (float a in new[] { -18f, 9.5f, 23.5f }) if (sort != Sort.Halt || a != 9.5f) Seat(a, k * (back - 0.45f), into); foreach (float a in new[] { -15.6f, 14.2f }) Bin(a, k * (back - 0.3f));
            float hp = k == street ? 6.8f : 11f; Box(Teal, hp, k * (back - 0.1f), P, 0.42f, 1.75f, 0.2f); Sign(NetroSigns.Help, V(hp, k * (back - 0.21f), P + 1.32f), into, 0.40f, 0.8f, true);
            foreach (int e in new[] { -1, 1 }) { float a = e * (HalfLong - 1.2f); Post(a, k * back, P, 3.6f, 0.045f, Galv); Box(Cream, a - e * 0.2f, k * (back - 0.18f), P + 3.45f, 0.34f, 0.12f, 0.11f); Sign(NetroSigns.Strip(7), V(a, k * (back - 0.09f), P + 1.7f), into, 1.5f, 0.19f); }
            // The station's picture, over the seats; the next trains, on a board hung out from a post.
            float pic = k == street ? 20.6f : -20.2f; if (NetroSigns.Mural(name, out var art)) { const float w = 5.2f, h = 1.95f; Box(Ink, pic, k * (back - 0.01f), P + 0.98f, w + 0.12f, h + 0.12f, 0.07f); var c = V(pic, k * (back - 0.01f), P + 1.04f + h / 2) + into * 0.041f; var al = Vector3.Cross(into, Up).normalized; if (Vector3.Dot(Vector3.Cross(Up, al), into) < 0) al = -al; var o0 = c - al * w / 2 - Up * h / 2; pen.Face(NetroSigns.Murals, o0, o0 + al * w, o0 + al * w + Up * h, o0 + Up * h, new Vector2(art.xMin, art.yMin), new Vector2(art.xMax, art.yMin), new Vector2(art.xMax, art.yMax), new Vector2(art.xMin, art.yMax)); foreach (float q in new[] { -2.3f, 0, 2.3f }) Box(Ink, pic + q, k * (back + 0.04f), P, 0.07f, 3.0f, 0.07f); }
            foreach (float a in k == street ? new[] { -26.5f, 15.9f } : new[] { -26.5f, 26.5f })
            {
                float x = k * (B - 1.55f), y = P + 2.75f; Box(Ink, a, k * (B - 1.22f), P + 3.32f, 0.08f, 0.07f, 2.29f); foreach (float q in new[] { -0.75f, 0.75f }) Box(Ink, a, x + q, y + 0.24f, 0.04f, 0.35f, 0.04f); Box(Ink, a, x, y - 0.25f, 0.15f, 0.5f, 2.1f); var g = new GameObject("next trains"); g.transform.SetParent(home, false); var bd = g.AddComponent<NetroBoard>(); bd.stop = name; bd.side = k; bd.mid = o; bd.right = r;
                foreach (int e in new[] { -1, 1 }) { pen.Box(NetroWay.Black, V(a + e * 0.077f, x, y - 0.2f), r, 2.0f, 0.4f, 0.006f); var t = InteriorKit.Text(home, "", V(a + e * 0.085f, x, y), u * e, 0.105f, new Color(1f, 0.62f, 0.14f)); bd.faces.Add(t.GetComponent<TextMesh>()); }
            }
            // Starting signal at the end the trains leave by: keeping left, the right-hand track runs back down the line.
            float s = -k * (HalfLong + 1.2f); Post(s, k * (E + 1.0f), -0.6f, 4.2f, 0.06f, Galv); Box(NetroWay.Black, s, k * (E + 1.0f), 2.9f, 0.16f, 0.95f, 0.36f); pen.Lathe(StreetKit.Colour(new Color(0.95f, 0.10f, 0.06f), 0.2f, true), V(s - (-k) * 0.12f, k * (E + 1.0f), 3.12f), 10, 0.09f, 0, 0.09f, 0.05f, 0, 0.05f);
        }
        void Panel(float a, int k, Rect uv, float w, float h, Vector3 into) { float back = B - 0.14f; Box(Ink, a, k * back, P + 0.8f, w + 0.14f, h + 0.14f, 0.09f); Sign(uv, V(a, k * back, P + 0.87f + h / 2) + into * 0.052f, into, w, h, true); }
        void Seat(float a, float x, Vector3 into) { NetroSkin.Bench(pen, V(a, x, P), u, into, true); Stop(a, x, P, 2.5f, 0.9f, 0.45f); }
        void Bin(float a, float x) { NetroSkin.Bin(pen, V(a, x, P)); Stop(a, x, P, 0.4f, 1, 0.4f); }

        /// <summary>A long curved canopy on single posts, glass behind it and a light along the middle.</summary>
        void Shelter(int k, float a0, float a1)
        {
            var into = -r * k; float back = B - 0.35f; const int seg = 12; Vector2 C(int i, float t) { float f = i / (float)seg; return new Vector2(B + 0.05f - f * 3.35f, P + 2.55f + 0.62f * Mathf.Sin(Mathf.Lerp(0.15f, 2.2f, f)) - t); }
            for (int i = 0; i < seg; i++) { var p = C(i, 0); var q = C(i + 1, 0); Quad(Ink, V(a0, k * p.x, p.y), V(a1, k * p.x, p.y), V(a1, k * q.x, q.y), V(a0, k * q.x, q.y), Up); p = C(i, 0.09f); q = C(i + 1, 0.09f); Quad(Cream, V(a0, k * p.x, p.y), V(a1, k * p.x, p.y), V(a1, k * q.x, q.y), V(a0, k * q.x, q.y), Vector3.down); foreach (int e in new[] { 0, 1 }) { float a = e == 0 ? a0 : a1; var p1 = C(i, 0); var q1 = C(i + 1, 0); Quad(Orange, V(a, k * p1.x, p1.y - 0.13f), V(a, k * q1.x, q1.y - 0.13f), V(a, k * q1.x, q1.y + 0.02f), V(a, k * p1.x, p1.y + 0.02f), e == 0 ? -u : u); } }
            foreach (int i in new[] { 0, seg }) { var p = C(i, 0); Quad(Orange, V(a0, k * p.x, p.y - 0.13f), V(a1, k * p.x, p.y - 0.13f), V(a1, k * p.x, p.y + 0.02f), V(a0, k * p.x, p.y + 0.02f), i == 0 ? -into : into); }
            var li = C(6, 0.12f); Box(Light, (a0 + a1) / 2, k * li.x, li.y - 0.03f, a1 - a0 - 0.8f, 0.04f, 0.12f); int n = Mathf.Max(2, Mathf.RoundToInt((a1 - a0) / 3.6f));
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(a0 + 0.3f, a1 - 0.3f, i / (float)n); Post(a, k * back, P, 2.72f, 0.07f, Accent); var p = C(2, 0.12f); var q = C(10, 0.12f); pen.Soft(Ink, (V(a, k * p.x, p.y) + V(a, k * q.x, q.y)) / 2 - Vector3.up * 0.1f, (V(a, k * q.x, q.y) - V(a, k * p.x, p.y)).normalized, 2.3f, 0.1f, 0.08f); }
            // Glass panes over a cream kick panel; two of them hold a poster.
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(a0 + 0.3f, a1 - 0.3f, (i + 0.5f) / n), w = (a1 - a0 - 0.6f) / n - 0.16f; Box(Cream, a, k * back, P + 0.12f, w, 0.45f, 0.05f); if (i % 3 == 1) Poster(1 + rnd.Next(7), V(a, k * (back - 0.06f), P + 1.5f), into); else { Quad(Glass, V(a - w / 2, k * back, P + 0.6f), V(a + w / 2, k * back, P + 0.6f), V(a + w / 2, k * back, P + 2.4f), V(a - w / 2, k * back, P + 2.4f), into); Quad(Glass, V(a - w / 2, k * back, P + 0.6f), V(a + w / 2, k * back, P + 0.6f), V(a + w / 2, k * back, P + 2.4f), V(a - w / 2, k * back, P + 2.4f), -into); Box(Ink, a, k * back, P + 2.4f, w, 0.05f, 0.05f); }
                if (i % 2 == 0) Seat(a, k * (back - 0.42f), into);
            }
            Stop((a0 + a1) / 2, k * back, P, a1 - a0, 2.6f, 0.12f); NameBoard(V((a0 + a1) / 2, k * (B - 3.32f), P + 2.62f), into, 0.26f, false);
        }
        /// <summary>The old company's awning: a glazed slope on iron columns with brackets and a sawtooth valance.</summary>
        void Awning(int k, float a0, float a1)
        {
            var into = -r * k; var iron = Heritage; float hi = P + 4.0f, lo = P + 3.3f, x0 = B + 0.02f, x1 = E + 0.65f; float len = a1 - a0; int n = Mathf.RoundToInt(len / 3.6f);
            for (int i = 0; i < n * 3; i++) { float a = a0 + len * (i + 0.5f) / (n * 3), w = len / (n * 3) - 0.05f; var m = i % 3 == 1 ? Slate : Glass; foreach (var to in new[] { Up, Vector3.down }) Quad(m, V(a - w / 2, k * x0, hi), V(a + w / 2, k * x0, hi), V(a + w / 2, k * x1, lo), V(a - w / 2, k * x1, lo), to); Quad(iron, V(a - w / 2 - 0.05f, k * x0, hi + 0.02f), V(a - w / 2, k * x0, hi + 0.02f), V(a - w / 2, k * x1, lo + 0.02f), V(a - w / 2 - 0.05f, k * x1, lo + 0.02f), Up); }
            Box(iron, (a0 + a1) / 2, k * x1, lo - 0.12f, len, 0.16f, 0.1f); Box(iron, (a0 + a1) / 2, k * (E + 1.75f), P + 3.42f, len, 0.18f, 0.1f); Box(iron, (a0 + a1) / 2, k * x0, hi - 0.1f, len, 0.14f, 0.1f);
            for (float a = a0; a < a1 - 0.05f; a += 0.24f) { Vector3 p = V(a, k * x1, lo - 0.1f), q = V(a + 0.24f, k * x1, lo - 0.1f), t = V(a + 0.12f, k * x1, lo - 0.42f); foreach (var to in new[] { into, -into }) Quad(Cream, p, q, t, t, to); }
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0 + 0.4f, a1 - 0.4f, i / (float)n), x = k * (E + 1.75f); pen.Lathe(iron, V(a, x, P), 12, 0.17f, 0, 0.17f, 0.35f, 0.1f, 0.45f, 0.075f, 0.6f, 0.07f, 3.0f, 0.12f, 3.12f, 0.15f, 3.3f, 0.09f, 3.4f); Stop(a, x, P, 0.25f, 2.5f, 0.25f);
                foreach (int e in new[] { -1, 1 }) for (int q = 0; q < 5; q++) { float t0 = q / 5f * 1.57f, t1 = (q + 1) / 5f * 1.57f; Vector3 A(float t) => V(a + e * 0.75f * (1 - Mathf.Cos(t)), x, P + 2.65f + 0.75f * Mathf.Sin(t)); var v0 = A(t0); var v1 = A(t1); pen.Soft(iron, (v0 + v1) / 2 - Vector3.up * 0.03f, (v1 - v0).normalized, (v1 - v0).magnitude + 0.02f, 0.06f, 0.05f); }
                pen.Lathe(Light, V(a + 1.5f, x, P + 3.08f), 20, 0, 0, 0.07f, 0.012f, 0.125f, 0.05f, 0.15f, 0.11f, 0.14f, 0.18f, 0.09f, 0.24f); pen.Lathe(iron, V(a + 1.5f, x, P + 3.31f), 14, 0.1f, 0, 0.05f, 0.08f, 0.02f, 0.1f);
            }
        }

        // ------------------------------------------------------------------------------------------ the way in
        void Street(Sort sort, int k, TownData d)
        {
            switch (sort)
            {
                case Sort.Brick: OldHouse(k); Bridge(k, BridgeAt, TownMaterials.Get("BrickOld")); Backs(k, -10, 10); break;
                case Sort.Hall: TicketHall(k); Bridge(k, BridgeAt, null); Backs(k, -10, 10); break;
                case Sort.Glass: Pavilion(k); Bridge(k, BridgeAt, null); Backs(k, -7, 7); break;
                case Sort.Halt: Machines(k, 7.2f); Bridge(k, BridgeAt, null); Backs(k, 4.7f, 9.7f); break;
                case Sort.High: foreach (int side in new[] { -1, 1 }) Tower(side); break;
                case Sort.Over: Concourse(k, d); break;
            }
            Paths(d);
            // The sign you look for from the end of the street.
            float x = sort == Sort.Over ? 19.0f : sort == Sort.High ? 11.8f : 15.8f, at = sort == Sort.High ? -14 : 9.5f; if (sort is Sort.Brick or Sort.Hall or Sort.Glass && P - G(0, k * (B + 8)) <= 1.6f) { x = B + 13.6f; at = 5.5f; } float y = G(at, k * x); Box(Ink, at, k * x, y - 0.3f, 0.95f, 4.7f, 0.22f); Stop(at, k * x, y, 0.95f, 3, 0.25f); foreach (int e in new[] { -1, 1 }) Sign(NetroSigns.Totem, V(at, k * x + e * 0.115f, y + 2.45f), r * e, 0.9f, 3.6f, true);
        }
        /// <summary>Railings along the backs of the platforms, left open where you come in and where the footbridge stands.</summary>
        void Backs(int street, float w0, float w1)
        {
            foreach (int k in new[] { -1, 1 })
            {
                float a = -HalfLong; void To(float b) { while (a < b - 0.1f) { float e = Mathf.Min(b, a + 8); Rail(V(a, k * (B - 0.03f), P), V(e, k * (B - 0.03f), P)); a = e; } }
                if (k == street) { To(w0); a = w1; } To(BridgeAt - 11.3f); a = BridgeAt - 9.3f; To(BridgeAt + 5.05f); a = BridgeAt + 6.45f; To(HalfLong);
            }
        }
        const float BridgeAt = 22;

        void Machines(int k, float a)
        {
            // Two ticket machines under a hood, and the readers you touch on the way past.
            float x = k * (B + 1.5f); foreach (float q in new[] { -0.55f, 0.55f }) { Hard(Orange, a + q, x, P, 0.94f, 1.95f, 0.6f); Sign(NetroSigns.Machine, V(a + q, x - k * 0.305f, P + 0.98f), -r * k, 0.92f, 1.88f, true); } Box(Ink, a, x - k * 0.2f, P + 2.2f, 2.5f, 0.12f, 1.3f); Box(Ink, a, x + k * 0.24f, P + 1.9f, 2.3f, 0.32f, 0.12f); Box(Pave, a, k * (B + 1.1f), P - 0.5f, 5, 0.5f, 2.3f); Stop(a, k * (B + 1.1f), P - 0.5f, 5, 0.5f, 2.3f); Floor(a - 2.5f, a + 2.5f, k * (B + 1.1f), P, P, 2.5f); Readers(a - 1.8f, k * (B + 0.5f), 2, u);
        }
        void Readers(float a, float x, int n, Vector3 to) { for (int i = 0; i < n; i++) { float q = x + (i - (n - 1) / 2f) * 1.1f; Box(Ink, a, q, P, 0.12f, 1.5f, 0.24f); foreach (int e in new[] { -1, 1 }) Sign(NetroSigns.Validator, V(a + e * 0.065f, q, P + 1.24f), u * e, 0.23f, 0.46f, true); Stop(a, q, P, 0.15f, 1.5f, 0.25f); } }
        /// <summary>A ticket gate: three ways through between low cabinets, with glass flaps standing open.</summary>
        void Gates(float a, float x, float floor, int ways, Vector3 across, Vector3 through)
        {
            for (int i = 0; i <= ways; i++) { var p = V(a, x, floor) + across * ((i - ways / 2f) * 0.95f); pen.Soft(Galv, p, through, 1.45f, 0.98f, 0.22f); pen.Soft(Ink, p + Vector3.up * 0.98f, through, 1.45f, 0.05f, 0.24f); Sign(NetroSigns.Validator, p + Vector3.up * 0.82f - through * 0.73f, -through, 0.16f, 0.3f, true); pen.Soft(Glass, p + Vector3.up * 0.25f + across * 0.16f, through, 0.5f, 0.95f, 0.02f); NetroSolids.Block(home, "gate", p, through, 1.45f, 1.1f, 0.22f); }
        }

        /// <summary>Paving from each way in to the nearest pavement, laid on the ground: wide at the station, narrowing to a path.</summary>
        void Paths(TownData d)
        {
            foreach (var w in Netro.WaysIn(name))
            {
                float x = w.side * w.from, far = 0; var from = V(w.along, x, 0); var dir = new Vector2(r.x, r.z) * w.side; for (float t = 0; t < 46; t += 0.5f) if (Netro.OnStreet(d, new Vector2(from.x, from.z) + dir * t, -0.2f)) { far = t + 0.4f; break; } if (far == 0) far = 7;
                int n = Mathf.Max(1, Mathf.CeilToInt(far / 1.5f)); float W(float t) => Mathf.Lerp(w.half, 1.8f, Mathf.Clamp01(t / 8f)); Vector3 Q(float t, float s) { var p = V(w.along + s * W(t), x + w.side * t, 0); p.y = Land.At(p.x, p.z) + 0.045f; return p; }
                for (int i = 0; i < n; i++) for (int s = -2; s < 2; s++) { float t0 = far * i / n, t1 = far * (i + 1) / n; Quad(TownMaterials.Flags, Q(t0, s / 2f), Q(t0, (s + 1) / 2f), Q(t1, (s + 1) / 2f), Q(t1, s / 2f), Up); }
                // A lamp each side on a long one.
                for (float t = 9; t < far - 5; t += 14) { float lx = x + w.side * t, la = w.along + 2.3f, y = G(la, lx); pen.Lathe(Ink, V(la, lx, y - 0.1f), 10, 0.06f, 0, 0.05f, 4.2f); Box(Ink, la - 0.4f, lx, y + 4.05f, 0.9f, 0.07f, 0.16f); Box(Light, la - 0.55f, lx, y + 4.03f, 0.5f, 0.025f, 0.12f); Stop(la, lx, y, 0.15f, 3, 0.15f); }
            }
        }
        /// <summary>The paved ground in front of a station: flags inside a kerb, cycle stands, bollards and planting, on the side away from the slope.</summary>
        void Forecourt(int k, float x0, float half)
        {
            bool big = P - G(0, k * (x0 + 2)) > 1.6f; if (kindNow == Sort.Over) big = true; float deep = big ? 5.0f : 6.2f; if (big) half = 14; Vector3 Q(float a, float x) { var p = V(a, k * x, 0); p.y = Land.At(p.x, p.z) + 0.05f; return p; } int n = Mathf.RoundToInt(half * 2); float w = half * 2 / n; const int rows = 6;
            for (int i = 0; i < n; i++) for (int j = 0; j < rows; j++) { float a = -half + i * w, x = x0 - 0.05f + j * deep / rows; Quad(Pave, Q(a, x), Q(a + w, x), Q(a + w, x + deep / rows), Q(a, x + deep / rows), Up); }
            void Kerb(Vector3 a, Vector3 b) { var v = b - a; pen.Soft(NetroSkin.Precast, (a + b) / 2 - Up * 0.2f, v.normalized, v.magnitude - 0.008f, 0.23f, 0.125f); } for (int i = 0; i < n; i++) { float a = -half + i * w; if (Mathf.Abs(a + w / 2) > 3.4f) Kerb(Q(a, x0 + deep), Q(a + w, x0 + deep)); } foreach (int e in new[] { -1, 1 }) for (int j = 0; j < rows; j++) Kerb(Q(e * half, x0 + j * deep / rows), Q(e * half, x0 + (j + 1) * deep / rows));
            // Sheffield stands, in stainless tube.
            for (int i = 0; i < 4; i++) { float a = (big ? 7.0f : -half + 1.2f) + i * 0.95f, x1 = big ? 3.6f : 2.0f, x2 = x1 + 0.8f; if (!big && a > -3.4f) break; var m = NetroSkin.Stainless; Vector3 c0 = Q(a, x0 + x1), c1 = Q(a, x0 + x2); pen.Lathe(m, c0, 10, 0.025f, -0.05f, 0.025f, 0.62f); pen.Lathe(m, c1, 10, 0.025f, -0.05f, 0.025f, 0.62f); Vector3 last = c0 + Up * 0.61f; for (int q = 1; q <= 8; q++) { float t = q * Mathf.PI / 8; var next = Vector3.Lerp(c0, c1, (1 - Mathf.Cos(t)) / 2) + Up * (0.61f + 0.15f * Mathf.Sin(t)); pen.Box(m, (last + next) / 2 - Up * 0.025f, (next - last).normalized, (next - last).magnitude + 0.01f, 0.05f, 0.05f); last = next; } NetroSolids.Block(home, "cycle stand", (c0 + c1) / 2, r, 0.85f, 0.9f, 0.1f); }
            foreach (float a in new[] { -2.7f, -0.9f, 0.9f, 2.7f }) { var q = Q(a, x0 + deep + 0.2f); pen.Lathe(Ink, q, 14, 0.055f, -0.05f, 0.055f, 0.94f, 0.03f, 0.98f, 0, 0.985f); pen.Lathe(NetroSkin.Yellow, q, 14, 0.0565f, 0.80f, 0.0565f, 0.87f); NetroSolids.Block(home, "bollard", q, u, 0.13f, 1, 0.13f); }
            // Planters, clipped box in them.
            foreach (float a in big ? new[] { -6.5f, 5.2f } : new[] { -half + 1.4f, -4.6f }) { if (!big && a == -4.6f && half < 9) continue; var q = Q(a, x0 + (big ? deep - 0.6f : 0.6f)); pen.Soft(NetroSkin.Cast, q - Up * 0.1f, u, 1.9f, 0.62f, 0.62f); pen.Box(TownMaterials.Get("Soil"), q + Up * 0.40f, u, 1.76f, 0.125f, 0.48f); for (int i = 0; i < 4; i++) pen.Mound(TownMaterials.Get("HedgePrivet"), q + u * (-0.63f + i * 0.42f) + Up * 0.5f, i * 70, 0.33f, 0.27f, 0.42f, (c, sp) => (float)rnd.NextDouble()); NetroSolids.Block(home, "planter", q, u, 1.9f, 1, 0.62f); }
            Bin2(big ? Q(3.6f, x0 + deep - 0.5f) : Q(-3.5f, x0 + 4.6f));
        }
        Sort kindNow;
        void Bin2(Vector3 at) { NetroSkin.Bin(pen, at); NetroSolids.Block(home, "bin", at, u, 0.42f, 0.9f, 0.42f); }
        // ---------------------------------------------------------------- stairs, as public ones are built: easy risers, a landing at least every dozen, rails both sides
        /// <summary>
        /// Stairs down from the edge of a floor: risers of about 150 mm, deep treads with marked edges, level landings between flights, a guard
        /// and two handrails each side (one up the middle of a wide one), and ribbed warning paving top and bottom. Gives back where it lands.
        /// </summary>
        Vector3 Stair(Vector3 top, Vector3 dir, int n, float h, float wide, bool solid, float low, int most = 12, float going = 0.32f, Material guard = null)
        {
            guard ??= Accent; var side = Vector3.Cross(Up, dir).normalized; int flights = Mathf.Max(1, Mathf.CeilToInt(n / (float)most)), left = n; var at = top; var tube = NetroSkin.Stainless; var warn = ModelStock.Tint(NetroSkin.Coping, new Color(0.96f, 0.80f, 0.50f)); const float level = 1.5f;
            void Warn(Vector3 edge, Vector3 away) { Vector3 a = edge + away * 0.4f + Up * 0.012f - side * (wide / 2), b = a + side * wide; Quad(warn, a, b, b + away * 0.8f, a + away * 0.8f, Up); }
            void Tube(Vector3 a, Vector3 b) { var v = b - a; if (v.magnitude > 0.05f) pen.Box(tube, (a + b) / 2 - Up * 0.021f, v.normalized, v.magnitude, 0.042f, 0.042f); }
            void Hand(Vector3 a, Vector3 b, float s) { foreach (float y in new[] { 0.95f, 0.68f }) { var o = side * s + Up * y; Tube(a + o - dir * 0.3f, a + o); Tube(a + o, b + o); Tube(b + o, b + o + dir * 0.3f); } }
            Warn(top, -dir);
            for (int f = 0; f < flights; f++)
            {
                int q = Mathf.CeilToInt(left / (float)(flights - f)); left -= q; var a = at; var b = at + dir * ((q - 1) * going) - Up * ((q - 1) * h);
                for (int j = 0; j < q; j++)
                {
                    var e = a + dir * (j * going) - Up * (j * h); Quad(NetroSkin.Yellow, e - side * (wide / 2) + Up * 0.004f - dir * 0.05f, e + side * (wide / 2) + Up * 0.004f - dir * 0.05f, e + side * (wide / 2) + Up * 0.004f, e - side * (wide / 2) + Up * 0.004f, Up); Quad(NetroSkin.Yellow, e - side * (wide / 2) + dir * 0.004f - Up * 0.03f, e + side * (wide / 2) + dir * 0.004f - Up * 0.03f, e + side * (wide / 2) + dir * 0.004f, e - side * (wide / 2) + dir * 0.004f, dir);
                    if (j < q - 1) pen.Box(Step, e + dir * (going / 2) - Up * (2 * h + 0.03f), side, wide, h + 0.03f, going + 0.002f, j * 0.37f);
                }
                foreach (int s in new[] { -1, 1 })
                {
                    var w = side * (s * (wide / 2 + 0.06f)); if (solid)
                    {   // Cheek walls, thick enough to carry the guard.
                        Vector3 i0 = a + side * (s * wide / 2), i1 = b + side * (s * wide / 2), o0 = i0 + side * (s * 0.14f), o1 = i1 + side * (s * 0.14f), t = Up * 0.09f; Vector3 D(Vector3 p) => new Vector3(p.x, low, p.z); Quad(Cast, D(o0), D(o1), o1 + t, o0 + t, side * s); Quad(Cast, i0 - Up * (h + 0.1f), i1 - Up * (h + 0.1f), i1 + t, i0 + t, side * -s); Quad(Cast, i0 + t, i1 + t, o1 + t, o0 + t, Up); w = side * (s * (wide / 2 + 0.07f)) + Up * 0.06f;
                    }
                    else pen.Soft(guard, (a + b) / 2 + w - Up * 0.36f, (b - a).normalized, (b - a).magnitude + 0.1f, 0.36f, 0.09f);
                    Rail(a + w, b + w, 1.1f, guard, false); Hand(a, b, s * (wide / 2 - 0.05f));
                }
                if (wide > 2.9f) { Hand(a, b, 0); int c = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 1.4f)); for (int i = 0; i <= c; i++) pen.Soft(tube, Vector3.Lerp(a, b, i / (float)c), dir, 0.045f, 0.95f, 0.045f); }
                var foot = a + dir * ((q - 1) * going) - Up * (q * h); NetroFloors.Add(name, a, foot + dir * 0.25f, wide + 0.05f); if (solid && foot.y - low > 0.5f) NetroSolids.Block(home, "steps", new Vector3((a.x + foot.x) / 2, low, (a.z + foot.z) / 2), dir, (b - a).magnitude, foot.y - low - 0.05f, wide + 0.26f);
                at = foot; if (f == flights - 1) break;
                var mid = foot + dir * (level / 2); if (solid) { pen.Soft(Cast, new Vector3(mid.x, low, mid.z), dir, level + 0.02f, foot.y - low, wide + 0.28f); NetroSolids.Block(home, "landing", new Vector3(mid.x, low, mid.z), dir, level, foot.y - low, wide + 0.26f); Quad(Step, mid + Up * 0.003f - dir * level / 2 - side * wide / 2, mid + Up * 0.003f + dir * level / 2 - side * wide / 2, mid + Up * 0.003f + dir * level / 2 + side * wide / 2, mid + Up * 0.003f - dir * level / 2 + side * wide / 2, Up); }
                else { pen.Soft(Step, mid - Up * 0.24f, dir, level + 0.02f, 0.24f, wide + 0.02f); foreach (int s in new[] { -1, 1 }) { var c = mid + side * (s * (wide / 2 - 0.1f)); float g = Land.At(c.x, c.z) - 0.5f; if (foot.y - g > 0.6f) { pen.Soft(guard, new Vector3(c.x, g, c.z), dir, 0.2f, foot.y - 0.24f - g, 0.2f); pen.Soft(Cast, new Vector3(c.x, g, c.z), dir, 0.5f, 0.62f, 0.5f); NetroSolids.Block(home, "stair post", new Vector3(c.x, g, c.z), dir, 0.25f, foot.y - g - 0.3f, 0.25f); } } }
                foreach (int s in new[] { -1, 1 }) { var w = side * (s * (wide / 2 + 0.06f)); Rail(foot + w, foot + w + dir * level, 1.1f, guard, false); foreach (float y in new[] { 0.95f, 0.68f }) Tube(foot + side * (s * (wide / 2 - 0.05f)) + Up * y, foot + side * (s * (wide / 2 - 0.05f)) + Up * y + dir * level); }
                NetroFloors.Add(name, foot - dir * 0.05f, foot + dir * (level + 0.05f), wide + 0.05f); at = foot + dir * level;
            }
            Warn(at, dir); return at;
        }

        /// <summary>
        /// From a floor at y to the ground outside a door. A small drop gets one short flight straight out and a ramp that doubles back; a big one a
        /// terrace, stairs with landings along the front of the building, and a lift.
        /// </summary>
        void Doorstep(float a, float x, float y, int k, float wide)
        {
            float drop = y - G(a, x + k * 2f); if (drop < 0.05f) return; float w = wide / 2 + 0.3f; var face = r * k;
            void Deckk(float a0, float a1, float deep, float low) { Box(Cast, (a0 + a1) / 2, x + k * deep / 2, low, a1 - a0, y - low - 0.005f, deep); Quad(Pave, V(a0, x, y), V(a1, x, y), V(a1, x + k * deep, y), V(a0, x + k * deep, y), Up); Stop((a0 + a1) / 2, x + k * deep / 2, low, a1 - a0, y - low, deep); Floor(a0 - 0.1f, a1 + 0.1f, x + k * deep / 2, y, y, deep + 0.3f); }
            if (drop <= 0.35f)
            {   // Nearly level: a gentle fall across the full width, no step at all.
                float run = Mathf.Max(1.2f, drop * 14), end = y - drop; Quad(NetroSkin.Step, V(a - w, x, y), V(a + w, x, y), V(a + w, x + k * run, end + 0.05f), V(a - w, x + k * run, end + 0.05f), Up); foreach (int e in new[] { -1, 1 }) Quad(Cast, V(a + e * w, x, y - 0.6f), V(a + e * w, x + k * run, end - 0.4f), V(a + e * w, x + k * run, end + 0.05f), V(a + e * w, x, y), u * e); NetroFloors.Add(name, V(a, x - k * 0.3f, y), V(a, x + k * run, end), w * 2); return;
            }
            if (drop <= 1.6f)
            {
                const float deep = 1.7f; int n = Mathf.Max(1, Mathf.CeilToInt(drop / 0.155f)); float reach = deep; for (int t = 0; t < 3; t++) { reach = deep + (n - 1) * 0.35f; drop = y - G(a, x + k * reach) - 0.05f; n = Mathf.Max(1, Mathf.CeilToInt(drop / 0.155f)); }
                float low = y - drop - 0.7f; Deckk(a - w, a + w, deep, low); if (n == 1) return; Stair(V(a, x + k * deep, y), face, n, drop / n, wide, true, low, 12, 0.35f, Galv); Rail(V(a - w + 0.05f, x + k * 0.1f, y), V(a - w + 0.05f, x + k * deep, y), 1.1f, Galv);
                // The ramp: 1 in 15 at the most, there and back with a level turn, railed on both sides.
                float leg = Mathf.Max(1.5f, drop / 2 * 15), h1 = y - drop / 2, a0 = a + w, a1 = a0 + leg, a2 = a1 + 1.6f; const float rw = 1.5f; float x1 = x + k * (rw / 2 + 0.1f), x2 = x + k * (rw * 1.5f + 0.3f); float g2 = Mathf.Min(y - drop, G(a0, x2) + 0.05f);
                void Leg(float b0, float b1, float c, float y0, float y1) { foreach (int s in new[] { -1, 1 }) { float e = c + s * (rw / 2 + 0.04f); Quad(Cast, V(b0, e, low), V(b1, e, low), V(b1, e, y1 + 0.1f), V(b0, e, y0 + 0.1f), r * s); Quad(Cast, V(b0, e, y0 - 0.1f), V(b1, e, y1 - 0.1f), V(b1, e, y1 + 0.1f), V(b0, e, y0 + 0.1f), r * -s); Rail(V(b0, e, y0 + 0.08f), V(b1, e, y1 + 0.08f), 1.05f, Galv); foreach (float q in new[] { 0.95f, 0.68f }) { var p0 = V(b0, e - s * 0.07f, y0 + q); var p1 = V(b1, e - s * 0.07f, y1 + q); pen.Box(NetroSkin.Stainless, (p0 + p1) / 2, (p1 - p0).normalized, (p1 - p0).magnitude, 0.042f, 0.042f); } } Quad(NetroSkin.Step, V(b0, c - rw / 2, y0), V(b1, c - rw / 2, y1), V(b1, c + rw / 2, y1), V(b0, c + rw / 2, y0), Up); Floor(b0, b1, c, y0, y1, rw); }
                Leg(a0, a1, x1, y, h1); Leg(a1, a0, x2, h1, g2); float mx = (x1 + x2) / 2, mw = Mathf.Abs(x2 - x1) + rw + 0.1f; Box(Cast, (a1 + a2) / 2, mx, low, a2 - a1, h1 - low, mw); Stop((a1 + a2) / 2, mx, low, a2 - a1, h1 - low, mw); Floor(a1 - 0.1f, a2, mx, h1, h1, mw); Rail(V(a2 - 0.05f, x1 - k * rw / 2, h1), V(a2 - 0.05f, x2 + k * rw / 2, h1), 1.05f, Galv); Rail(V(a1, x2 + k * rw / 2, h1), V(a2, x2 + k * rw / 2, h1), 1.05f, Galv); Rail(V(a0 - 0.05f, x + k * (rw + 0.15f), y), V(a0 - 0.05f, x + k * deep, y), 1.1f, Galv);
            }
            else
            {
                const float deep = 2.7f, sw = 2.3f; float edge = a - w - 0.2f, xs = x + k * (deep / 2), foot = edge; int n = 1; for (int t = 0; t < 4; t++) { drop = y - G(foot, xs) - 0.05f; n = Mathf.CeilToInt(drop / 0.152f); int fl = Mathf.CeilToInt(n / 12f); foot = edge - ((n - fl) * 0.32f + (fl - 1) * 1.5f); }
                float low = Mathf.Min(G(foot, xs), Mathf.Min(G(a, x + k * deep), G(a + w + 2, xs))) - 0.7f, far = a + w + 0.4f; Deckk(edge, far, deep, low); Stair(V(edge, xs, y), -u, n, drop / n, sw, true, low);
                Rail(V(edge, x + k * (deep - 0.06f), y), V(far, x + k * (deep - 0.06f), y)); float lx = far + 1.17f; Lift(lx, xs, G(lx, x + k * (deep + 0.4f)) + 0.06f, y, new Vector2(0, k), new Vector2(-1, 0)); Quad(Cast, V(edge, x + k * deep + k * 0.012f, y - 0.42f), V(far, x + k * deep + k * 0.012f, y - 0.42f), V(far, x + k * deep + k * 0.012f, y - 0.30f), V(edge, x + k * deep + k * 0.012f, y - 0.30f), face); Quad(Orange, V(edge, x + k * (deep + 0.01f), y - 0.30f), V(far, x + k * (deep + 0.01f), y - 0.30f), V(far, x + k * (deep + 0.01f), y - 0.20f), V(edge, x + k * (deep + 0.01f), y - 0.20f), face); Sign(NetroSigns.Strip(3), V((edge + far) / 2, x + k * (deep + 0.016f), y - 0.9f), face, 2.6f, 0.325f, true);
            }
        }
        /// <summary>A wall along the line with openings: pairs of start and end (metres along) with sill and head heights.</summary>
        void Holed(Material m, float x, float a0, float a1, float y0, float y1, float thick, params float[] holes)
        {
            float a = a0; for (int i = 0; i + 3 < holes.Length; i += 4) { float h0 = holes[i], h1 = holes[i + 1], s = holes[i + 2], t = holes[i + 3]; if (h0 > a) { Box(m, (a + h0) / 2, x, y0, h0 - a, y1 - y0, thick); Stop((a + h0) / 2, x, y0, h0 - a, y1 - y0, thick); } if (s > y0) { Box(m, (h0 + h1) / 2, x, y0, h1 - h0, s - y0, thick); Stop((h0 + h1) / 2, x, y0, h1 - h0, 2.4f, thick); } if (t < y1) Box(m, (h0 + h1) / 2, x, t, h1 - h0, y1 - t, thick); a = h1; }
            if (a < a1) { Box(m, (a + a1) / 2, x, y0, a1 - a, y1 - y0, thick); Stop((a + a1) / 2, x, y0, a1 - a, y1 - y0, thick); }
        }
        void Window(float a, float x, float y, float w, float h, Material frame, int bars = 1) { Box(Glass, a, x, y, w, h, 0.03f); Box(frame, a, x, y, w, 0.07f, 0.12f); Box(frame, a, x, y + h - 0.07f, w, 0.07f, 0.12f); foreach (int e in new[] { -1, 1 }) Box(frame, a + e * (w / 2 - 0.035f), x, y, 0.07f, h, 0.12f); for (int i = 1; i <= bars; i++) Box(frame, a - w / 2 + w * i / (bars + 1), x, y, 0.05f, h, 0.09f); Box(frame, a, x, y + h * 0.62f, w, 0.05f, 0.09f); }

        // ---- the old company's house: brick, stone dressings, chimneys, a clock
        void OldHouse(int k)
        {
            var brick = TownMaterials.Get(name == "Northgate" ? "BrickWarm" : "BrickBuff"); var stone = TownMaterials.Stone; var iron = Heritage; float x0 = B + 0.2f, x1 = B + 6.4f, y0 = Mathf.Min(G(-9, k * x1), G(9, k * x1)) - 0.8f, top = P + 3.9f;
            Box(Cast, 0, k * (x0 + x1) / 2, y0, 19.6f, P - y0, x1 - x0); Stop(0, k * (x0 + x1) / 2, y0, 19.6f, P - y0, x1 - x0); Floor(-9.8f, 9.8f, k * (x0 + x1) / 2, P, P, x1 - x0 + 0.5f);
            // Front and back walls: a wide way through the middle, sash windows each side.
            foreach (float x in new[] { x0 + 0.17f, x1 - 0.17f }) { Holed(brick, k * x, -9.8f, 9.8f, P, top, 0.34f, -7.6f, -6.4f, P + 0.9f, P + 2.9f, -4.6f, -3.4f, P + 0.9f, P + 2.9f, -1.5f, 1.5f, P, P + 2.9f, 3.4f, 4.6f, P + 0.9f, P + 2.9f, 6.4f, 7.6f, P + 0.9f, P + 2.9f); foreach (float a in new[] { -7f, -4f, 4f, 7f }) { Window(a, k * x, P + 0.9f, 1.2f, 2, Cream); Box(stone, a, k * x, P + 0.78f, 1.5f, 0.12f, 0.5f); Box(stone, a, k * x, P + 2.9f, 1.5f, 0.28f, 0.42f); } Box(stone, 0, k * x, P + 2.9f, 3.5f, 0.34f, 0.46f); Box(stone, 0, k * x, top - 0.16f, 19.9f, 0.16f, 0.46f); }
            foreach (int e in new[] { -1, 1 }) { Hard(brick, e * 9.63f, k * (x0 + x1) / 2, P, 0.34f, top - P, x1 - x0); for (int q = 0; q < 8; q++) foreach (float x in new[] { x0, x1 }) Box(stone, e * 9.66f, k * x, P + q * 0.48f, q % 2 == 0 ? 0.44f : 0.32f, 0.26f, 0.42f); }
            // Roof: hips and slates, a gable over the way in, chimneys with pots.
            float mx = (x0 + x1) / 2, ov = 0.45f, rid = top + 2.3f; Vector3 A(float a, float x, float y) => V(a, k * x, y); Quad(Slate, A(-9.8f - ov, x1 + ov, top), A(9.8f + ov, x1 + ov, top), A(7f, mx, rid), A(-7f, mx, rid), Up + r * k); Quad(Slate, A(-9.8f - ov, x0 - ov, top), A(9.8f + ov, x0 - ov, top), A(7f, mx, rid), A(-7f, mx, rid), Up - r * k); foreach (int e in new[] { -1, 1 }) Quad(Slate, A(e * (9.8f + ov), x0 - ov, top), A(e * (9.8f + ov), x1 + ov, top), A(e * 7f, mx, rid), A(e * 7f, mx, rid), Up + u * e); Quad(Cream, A(-10.2f, x0 - ov, top - 0.01f), A(10.2f, x0 - ov, top - 0.01f), A(10.2f, x1 + ov, top - 0.01f), A(-10.2f, x1 + ov, top - 0.01f), Vector3.down); Box(Slate, 0, k * mx, rid - 0.06f, 14.1f, 0.14f, 0.22f);
            float gy = top + 2.0f; Quad(brick, A(-2.2f, x1 + 0.05f, top - 0.1f), A(2.2f, x1 + 0.05f, top - 0.1f), A(0, x1 + 0.05f, gy), A(0, x1 + 0.05f, gy), r * k); foreach (int e in new[] { -1, 1 }) { Quad(Slate, A(e * 2.6f, x1 + 0.3f, top - 0.25f), A(0, x1 + 0.3f, gy + 0.12f), A(0, mx, gy + 0.12f), A(e * 2.6f, mx + 0.6f, top - 0.25f), Up + u * e); var c0 = A(e * 2.5f, x1 + 0.2f, top - 0.3f); var c1 = A(0, x1 + 0.2f, gy); pen.Soft(stone, (c0 + c1) / 2, (c1 - c0).normalized, (c1 - c0).magnitude, 0.2f, 0.3f); }
            pen.Soft(Ink, A(0, x1 + 0.12f, top + 0.42f), u, 0.94f, 0.94f, 0.1f); var face = A(0, x1 + 0.18f, top + 0.89f); pen.Soft(Cream, face - Vector3.up * 0.4f, u, 0.8f, 0.8f, 0.04f); var h = System.DateTime.Now; foreach (var (ang, len) in new[] { (60f, 0.2f), (300f, 0.32f) }) { var dirn = u * Mathf.Sin(ang * Mathf.Deg2Rad) + Vector3.up * Mathf.Cos(ang * Mathf.Deg2Rad); pen.Soft(Ink, face + r * k * 0.03f + dirn * len / 2 - Vector3.up * 0.015f, dirn.normalized, len, 0.03f, 0.02f); }
            foreach (float a in new[] { -6.2f, 6.2f }) { Box(brick, a, k * mx, rid - 0.9f, 0.62f, 2.3f, 1.2f); Box(stone, a, k * mx, rid + 1.35f, 0.76f, 0.14f, 1.34f); foreach (float q in new[] { -0.36f, 0, 0.36f }) pen.Lathe(TownMaterials.Get("BrickRed"), V(a, k * mx + q, rid + 1.49f), 8, 0.12f, 0, 0.1f, 0.42f, 0.13f, 0.46f); }
            // Inside: a tiled hall with a ticket window, machines and gates.
            foreach (int e in new[] { -1, 1 }) Hard(Cream, e * 3.0f, k * mx, P, 0.16f, 3.2f, x1 - x0 - 0.5f); Box(Wood, -2.85f, k * mx, P + 0.95f, 0.12f, 0.12f, 1.6f); Sign(NetroSigns.Strip(3), V(-2.9f, k * mx, P + 2.45f), u, 1.9f, 0.24f, true); foreach (float q in new[] { -0.5f, 0.5f }) { Box(Orange, 2.7f, k * mx + q, P, 0.42f, 1.9f, 0.9f); Sign(NetroSigns.Machine, V(2.485f, k * mx + q, P + 0.96f), -u, 0.88f, 1.8f, true); } Box(Light, 0, k * mx, P + 3.1f, 4, 0.05f, 0.25f); Gates(0, k * (x0 + 1.2f), P, 2, u, -r * k);
            NameBoard(A(0, x1 + 0.1f, P + 3.3f), r * k, 0.34f, false); NameBoard(A(-5.5f, x0 - 0.06f, P + 3.3f), -r * k, 0.3f, false); Doorstep(0, k * x1, P, k, 3.4f);
            // Gutters and downpipes, panelled doors standing open, a lantern each side of them.
            foreach (float x in new[] { x0 - ov, x1 + ov }) { Box(iron, 0, k * (x + (x < mx ? -0.05f : 0.05f)), top - 0.1f, 20.6f, 0.11f, 0.12f); foreach (int e in new[] { -1, 1 }) { float px = x < mx ? x0 - 0.05f : x1 + 0.05f; pen.Lathe(iron, V(e * 9.3f, k * px, P - 0.5f), 10, 0.045f, 0, 0.045f, top - P + 0.3f); Box(iron, e * 9.3f, k * (x + px) / 2, top - 0.22f, 0.16f, 0.14f, ov + 0.1f); for (float y = 0.4f; y < 3.6f; y += 1.5f) Box(iron, e * 9.3f, k * px, P + y, 0.16f, 0.05f, 0.1f); } }
            foreach (int e in new[] { -1, 1 }) { Box(iron, e * 1.44f, k * (x1 - 0.95f), P + 0.02f, 0.06f, 2.7f, 1.2f); foreach (var (y, h2) in new[] { (0.2f, 0.75f), (1.1f, 1.35f) }) foreach (float q in new[] { -0.28f, 0.28f }) Box(NetroSkin.Paint(new Color(0.09f, 0.31f, 0.23f)), e * 1.405f, k * (x1 - 0.95f + q), P + y, 0.02f, h2, 0.42f); Box(iron, e * 2.2f, k * (x1 + 0.14f), P + 2.5f, 0.07f, 0.07f, 0.3f); Box(iron, e * 2.2f, k * (x1 + 0.3f), P + 2.42f, 0.24f, 0.05f, 0.24f); Box(Light, e * 2.2f, k * (x1 + 0.3f), P + 2.1f, 0.15f, 0.32f, 0.15f); Box(iron, e * 2.2f, k * (x1 + 0.3f), P + 2.06f, 0.2f, 0.04f, 0.2f); NetroSkin.Shine(home, V(e * 2.2f, k * (x1 + 0.4f), P + 2.3f)); }
            NetroSkin.Shine(home, V(0, k * mx, P + 3f)); Box(NetroSkin.Terrazzo, 0, k * mx, P, 5.8f, 0.012f, x1 - x0); Forecourt(k, x1, 10.5f);
        }

        // ---- the 1980s hall: cream panels under a deep dark lid
        void TicketHall(int k)
        {
            float x0 = B + 0.2f, x1 = B + 6.6f, mx = (x0 + x1) / 2, y0 = Mathf.Min(G(-9, k * x1), G(9, k * x1)) - 0.8f, top = P + 3.0f; Box(Cast, 0, k * mx, y0, 19, P - y0, x1 - x0); Stop(0, k * mx, y0, 19, P - y0, x1 - x0); Floor(-9.5f, 9.5f, k * mx, P, P, x1 - x0 + 0.5f);
            Holed(Cream, k * (x1 - 0.12f), -9.5f, 9.5f, P, top, 0.24f, -2.6f, 2.6f, P, P + 2.55f, 4.2f, 8.2f, P + 1.0f, P + 2.4f); Holed(Cream, k * (x0 + 0.12f), -9.5f, 9.5f, P, top, 0.24f, -2.6f, 2.6f, P, P + 2.55f); foreach (int e in new[] { -1, 1 }) Hard(Cream, e * 9.38f, k * mx, P, 0.24f, top - P, x1 - x0);
            for (float a = -9.5f; a <= 9.51f; a += 1.19f) if (Mathf.Abs(a) > 2.5f) Box(Galv, a, k * (x1 + 0.01f), P, 0.05f, top - P, 0.04f); foreach (float y in new[] { 0f, 0.42f }) foreach (int e in new[] { -1, 1 }) Box(y == 0 ? Ink : Orange, e * 6.05f, k * (x1 + 0.015f), P + y, 6.9f, y == 0 ? 0.42f : 0.1f, 0.03f); Window(6.2f, k * (x1 - 0.12f), P + 1.0f, 4, 1.4f, Ink, 3);
            // The lid, oversailing all round, with the name along it.
            Box(Ink, 0, k * mx, top, 21.6f, 1.25f, x1 - x0 + 2.6f); Box(Orange, 0, k * mx, top - 0.06f, 21.64f, 0.1f, x1 - x0 + 2.64f); Box(NetroSkin.Roof, 0, k * mx, top + 1.25f, 20.8f, 0.05f, x1 - x0 + 1.8f); Box(Galv, 5, k * mx, top + 1.3f, 2.2f, 0.9f, 1.5f); NameBoard(V(-4.6f, k * (x1 + 1.36f), top + 0.66f), r * k, 0.62f, false); Sign(NetroSigns.Mark, V(8.6f, k * (x1 + 1.325f), top + 0.62f), r * k, 0.95f, 0.95f, true); Quad(Cream, V(-10.8f, k * (x0 - 1.3f), top - 0.062f), V(10.8f, k * (x0 - 1.3f), top - 0.062f), V(10.8f, k * (x1 + 1.3f), top - 0.062f), V(-10.8f, k * (x1 + 1.3f), top - 0.062f), Vector3.down);
            foreach (float a in new[] { -1.6f, 1.6f }) Box(Light, a, k * mx, top - 0.12f, 0.2f, 0.06f, 5.5f); foreach (float a in new[] { -2.9f, 2.9f }) Hard(Cream, a, k * mx, P, 0.14f, top - P, x1 - x0 - 0.4f); foreach (float q in new[] { -1.4f, -0.4f, 0.6f }) { Box(Orange, 2.62f, k * (mx + q), P, 0.42f, 1.9f, 0.9f); Sign(NetroSigns.Machine, V(2.405f, k * (mx + q), P + 0.96f), -u, 0.88f, 1.8f, true); } Sign(NetroSigns.Map, V(-2.82f, k * mx, P + 1.6f), u, 2.6f, 1.625f, true); Gates(0, k * (x0 + 1.3f), P, 4, u, -r * k); Box(NetroSkin.Terrazzo, 0, k * mx, P, 5.6f, 0.012f, x1 - x0); Doorstep(0, k * x1, P, k, 5);
            // The lid is made of folded trays; the way in has a frame, and glass doors slid back behind the panels.
            for (float a = -9.6f; a < 10.6f; a += 2.4f) foreach (float x in new[] { x0 - 1.3f, x1 + 1.3f }) pen.Box(NetroSkin.Rubber, V(a, k * x, top + 0.03f), u, 0.014f, 1.2f, 0.012f); Box(Ink, 0, k * mx, top + 1.2f, 21.7f, 0.07f, x1 - x0 + 2.7f);
            foreach (float x in new[] { x0 + 0.12f, x1 - 0.12f }) { foreach (int e in new[] { -1, 1 }) { Box(Ink, e * 2.56f, k * x, P, 0.1f, 2.55f, 0.3f); float da = e * 1.95f; Box(Glass, da, k * x, P + 0.06f, 1.05f, 2.3f, 0.02f); foreach (float q in new[] { -0.53f, 0.53f }) Box(Ink, da + q, k * x, P + 0.02f, 0.05f, 2.4f, 0.05f); foreach (float y in new[] { 0.02f, 1.0f, 2.37f }) Box(Ink, da, k * x, P + y, 1.05f, 0.06f, 0.045f); } Box(Ink, 0, k * x, P + 2.47f, 5.2f, 0.1f, 0.3f); }
            foreach (float a in new[] { -8f, -4f, 0, 4f, 8f }) { Box(Light, a, k * (x1 + 0.75f), top - 0.085f, 0.24f, 0.03f, 0.24f); Box(Ink, a, k * (x1 + 0.75f), top - 0.08f, 0.32f, 0.02f, 0.32f); } NetroSkin.Shine(home, V(-4, k * (x1 + 0.75f), top - 0.2f)); NetroSkin.Shine(home, V(4, k * (x1 + 0.75f), top - 0.2f)); NetroSkin.Shine(home, V(0, k * mx, top - 0.25f)); Forecourt(k, x1, 10.5f);
        }

        // ---- the new ones: a glass box under a thin tilted roof
        void Pavilion(int k)
        {
            float x0 = B + 0.3f, x1 = B + 6.2f, mx = (x0 + x1) / 2, y0 = Mathf.Min(G(-6, k * x1), G(6, k * x1)) - 0.8f; float Roof(float x) => P + 3.2f + (x - x0) * 0.17f; Box(Cast, 0, k * mx, y0, 13, P - y0, x1 - x0); Stop(0, k * mx, y0, 13, P - y0, x1 - x0); Floor(-6.5f, 6.5f, k * mx, P, P, x1 - x0 + 0.7f);
            foreach (float x in new[] { x0, x1 }) foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) { float a = e * (2.4f + i * 1.5f), h = Roof(x) - P - 0.12f; Window(a, k * x, P + 0.05f, 1.46f, h, Ink, 0); } Stop(e * 3.9f, k * x, P, 4.5f, 3, 0.12f); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float x = x0 + 0.74f + i * 1.475f, h = Roof(x) - P - 0.3f; pen.Soft(Glass, V(e * 6.2f, k * x, P + 0.05f), r, 1.4f, h, 0.03f); pen.Soft(Ink, V(e * 6.2f, k * (x - 0.74f), P), r, 0.08f, h + 0.1f, 0.12f); if (i == 0) Stop(e * 6.2f, k * mx, P, 0.12f, 3, x1 - x0); }
            Vector3 A(float a, float x, float t) => V(a, k * x, Roof(x) + t); foreach (var (t, m, to) in new[] { (0.22f, NetroSkin.Roof, Up), (0f, Wood, Vector3.down) }) Quad(m, A(-7.6f, x0 - 1.6f, t), A(7.6f, x0 - 1.6f, t), A(7.6f, x1 + 2.2f, t), A(-7.6f, x1 + 2.2f, t), to); foreach (float x in new[] { x0 - 1.6f, x1 + 2.2f }) Quad(Orange, A(-7.6f, x, 0), A(7.6f, x, 0), A(7.6f, x, 0.22f), A(-7.6f, x, 0.22f), r * k * (x < mx ? -1 : 1)); foreach (int e in new[] { -1, 1 }) Quad(Orange, A(e * 7.6f, x0 - 1.6f, 0), A(e * 7.6f, x1 + 2.2f, 0), A(e * 7.6f, x1 + 2.2f, 0.22f), A(e * 7.6f, x0 - 1.6f, 0.22f), u * e);
            // Posts under the front of the roof, unless that's where the stairs go: then it cantilevers off the walls.
            if (P - G(0, k * (x1 + 2)) <= 1.6f) foreach (float a in new[] { -6.9f, 6.9f }) { Post(a, k * (x1 + 1.5f), G(a, k * (x1 + 1.5f)), Roof(x1 + 1.5f) - G(a, k * (x1 + 1.5f)), 0.09f, Ink); Stop(a, k * (x1 + 1.5f), 0, 0.25f, 3, 0.25f); }
            foreach (float a in new[] { -4f, 0, 4f }) pen.Soft(Light, V(a, k * mx, Roof(mx) - 0.1f), u, 2.2f, 0.05f, 0.14f); Box(Ink, -4.4f, k * mx, P, 0.2f, 2.3f, 2.9f); Sign(NetroSigns.Map, V(-4.29f, k * mx, P + 1.45f), u, 2.6f, 1.625f, true); foreach (float q in new[] { -0.5f, 0.5f }) { Box(Orange, 4.6f, k * mx + q, P, 0.5f, 1.9f, 0.9f); Sign(NetroSigns.Machine, V(4.345f, k * mx + q, P + 0.96f), -u, 0.88f, 1.8f, true); } Gates(0, k * (x0 + 1.4f), P, 3, u, -r * k); NameBoard(V(0, k * (x1 + 0.15f), P + 3.3f), r * k, 0.42f, false); Doorstep(0, k * x1, P, k, 3);
            Box(NetroSkin.Terrazzo, 0, k * mx, P, 12.2f, 0.012f, x1 - x0 - 0.1f); for (float a = -6.6f; a < 7; a += 3.3f) { var p0 = A(a, x0 - 1.4f, -0.02f); var p1 = A(a, x1 + 2.0f, -0.02f); pen.Soft(Ink, (p0 + p1) / 2 - Up * 0.2f, (p1 - p0).normalized, (p1 - p0).magnitude, 0.2f, 0.1f); }
            NetroSkin.Shine(home, V(-3, k * mx, Roof(mx) - 0.2f)); NetroSkin.Shine(home, V(3, k * mx, Roof(mx) - 0.2f)); NetroSkin.Shine(home, V(0, k * (x1 + 1.2f), Roof(x1) - 0.1f)); Forecourt(k, x1, 7.4f);
        }

        // ---- over the line: stairs and a lift each side
        const float Deck = 6.05f;
        void Bridge(int street, float a, Material brick)
        {
            var m = brick != null ? Heritage : Ink; float w = 2.4f, span = B + 2.6f; Box(Cast, a + 3.4f, 0, Deck - 0.35f, w, 0.35f, span * 2); NetroFloors.Add(name, V(a + 3.4f, -span, Deck), V(a + 3.4f, span, Deck), w);
            foreach (int e in new[] { -1, 1 }) { float x = a + 3.4f + e * w / 2; Vector3 p = V(x, -span, Deck), q = V(x, span, Deck); pen.Soft(m, (p + q) / 2 - Vector3.up * 0.55f, r, span * 2, 0.55f, 0.18f); if (e > 0) Rail(p, q, 1.5f, m); else { Rail(V(x, -B + 0.1f, Deck), V(x, B - 0.1f, Deck), 1.5f, m); } }
            NameBoard(V(a + 3.4f - w / 2 - 0.12f, 0, Deck - 0.28f), -u, 0.4f, false); NameBoard(V(a + 3.4f + w / 2 + 0.12f, 0, Deck - 0.28f), u, 0.4f, false);
            foreach (int k in new[] { -1, 1 })
            {
                // Stairs rise along the back of the platform to the deck: three flights of eleven.
                float x = k * (B + 1.2f); var deck = V(a + 2.68f, x, Deck); float rise = deck.y - V(a - 9.32f, x, P).y; Stair(deck, -u, 33, rise / 33, 2.1f, false, 0, 11, 0.30f, m); float foot = a - 9.32f; foreach (int e in new[] { -1, 1 }) { float lo = G(a + 2.9f, x + e * 0.95f) - 0.5f; Box(m, a + 2.9f, x + e * 0.95f, lo, 0.2f, Deck - 0.35f - lo, 0.2f); Stop(a + 2.9f, x + e * 0.95f, lo, 0.2f, Deck - lo, 0.2f); }
                Box(Pave, foot - 1.0f, x, P - 0.5f, 2.0f, 0.5f, 2.3f); Stop(foot - 1.0f, x, P - 0.5f, 2, 0.5f, 2.3f); Floor(foot - 2, foot, x, P, P, 2.5f); float lg = G(foot - 1, k * (B + 2.3f)) - 0.6f; Box(Cast, foot + 0.4f, k * (B + 1.15f), lg, 4.8f, P - 0.45f - lg, 2.25f); Sign(NetroSigns.Strip(2), V(foot - 0.35f, x, P + 2.6f), -u, 1.9f, 0.24f, true); Box(m, foot - 0.3f, x, P + 2.42f, 0.08f, 0.36f, 2.3f); foreach (int e in new[] { -1, 1 }) Box(m, foot - 0.3f, x + e * 1.15f, P, 0.1f, 2.8f, 0.1f);
                Lift(a + 5.75f, k * (B + 1.25f), P, Deck, new Vector2(0, -k), new Vector2(-1, 0));
            }
        }
        /// <summary>A glazed lift shaft, doors towards the platform and the bridge.</summary>
        void Lift(float a, float x, float low, float high, Vector2 lowDoor, Vector2 highDoor)
        {
            float g = Mathf.Min(G(a, x), low) - 0.6f, top = high + 3.0f; Box(Cast, a, x, g, 2.3f, low + 0.02f - g, 2.3f); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) Box(Ink, a + e * 1.06f, x + f * 1.06f, low, 0.16f, top - low, 0.16f);
            for (float y = low; y < top - 0.2f; y += 1.5f) { float h = Mathf.Min(1.44f, top - y); foreach (int e in new[] { -1, 1 }) { Box(Glass, a + e * 1.08f, x, y, 0.03f, h, 1.96f); Box(Glass, a, x + e * 1.08f, y, 1.96f, h, 0.03f); Box(Ink, a + e * 1.08f, x, y + h, 0.08f, 0.06f, 2.1f); Box(Ink, a, x + e * 1.08f, y + h, 2.1f, 0.06f, 0.08f); } }
            Box(Ink, a, x, top, 2.6f, 0.3f, 2.6f); Box(Orange, a, x, top - 0.08f, 2.62f, 0.08f, 2.62f); foreach (var (y, d) in new[] { (low, lowDoor), (high, highDoor) })
            {   // Two stainless leaves in a dark frame, a sill, a call button, the sign over them.
                var to = u * d.x + r * d.y; var al = Vector3.Cross(Up, to); var c = V(a, x, y) + to * 1.1f; foreach (int e in new[] { -1, 1 }) { pen.Soft(NetroSkin.Stainless, c + al * (e * 0.277f) + Up * 0.02f, al, 0.55f, 2.08f, 0.05f); pen.Soft(Ink, c + al * (e * 0.62f), al, 0.12f, 2.2f, 0.12f); } pen.Soft(Ink, c + Up * 2.1f, al, 1.36f, 0.42f, 0.12f); pen.Soft(Galv, c - Up * 0.01f + to * 0.06f, al, 1.2f, 0.025f, 0.2f); pen.Soft(Teal, c + al * 0.62f + to * 0.07f + Up * 1.0f, al, 0.09f, 0.22f, 0.03f); Sign(NetroSigns.Strip(4), c + to * 0.066f + Up * 2.31f, to, 1.3f, 0.1625f, true);
            }
            Box(Cream, a, x, low + 0.1f, 1.7f, 2.2f, 1.7f); Stop(a, x, low, 2.3f, top - low, 2.3f);
        }

        // ---- up on the viaduct or the bank: a stair tower and a lift from the street, each side, and a windbreak along the back
        void Tower(int k)
        {
            float x = k * (B + 1.3f), g = G(0, k * (B + 1.4f)), rise = P - g; var into = -r * k; if (rise < 0.4f) { Machines(k, 0); return; }
            // Glass along the back of the platform, and an opening at the stairhead.
            foreach (var (a0, a1) in new[] { (-HalfLong, -1.4f), (1.6f, 12f), (14.6f, HalfLong) }) { int c = Mathf.Max(1, Mathf.RoundToInt((a1 - a0) / 2.4f)); for (int i = 0; i < c; i++) { float w = (a1 - a0) / c, a = a0 + w * (i + 0.5f); Box(Glass, a, k * (B - 0.05f), P + 0.1f, w - 0.1f, 1.9f, 0.03f); Box(Ink, a - w / 2, k * (B - 0.05f), P, 0.08f, 2.05f, 0.1f); } Box(Ink, (a0 + a1) / 2, k * (B - 0.05f), P + 2.0f, a1 - a0, 0.07f, 0.1f); Box(Orange, (a0 + a1) / 2, k * (B - 0.05f), P + 0.98f, a1 - a0, 0.08f, 0.05f); Stop((a0 + a1) / 2, k * (B - 0.05f), P, a1 - a0, 2.2f, 0.12f); }
            // Down from the stairhead along the line, a landing every dozen steps.
            float at = -1.3f; Box(Cast, 0.1f, x, P - 0.3f, 2.8f, 0.3f, 2.4f); Quad(Pave, V(-1.3f, x - 1.2f, P + 0.004f), V(1.5f, x - 1.2f, P + 0.004f), V(1.5f, x + 1.2f, P + 0.004f), V(-1.3f, x + 1.2f, P + 0.004f), Up); Floor(-1.3f, 1.5f, x, P, P, 2.6f); int n = 12; for (int t = 0; t < 4; t++) { float d = P - G(at, x) - 0.05f; n = Mathf.CeilToInt(d / 0.155f); int fl = Mathf.CeilToInt(n / 12f); at = -1.3f - ((n - fl) * 0.30f + (fl - 1) * 1.5f); }
            var head = V(-1.3f, x, P); var ground = V(at, x, 0); Stair(head, -u, n, (head.y - Land.At(ground.x, ground.z) - 0.05f) / n, 2.2f, false, 0, 12, 0.30f, Ink);
            Box(Pave, at - 1.6f, x + k * 0.6f, G(at - 1.6f, x) - 0.35f, 3.2f, 0.4f, 4f); foreach (int e in new[] { -1, 1 }) { float lg = G(0, x + e) - 0.5f; foreach (float b in new[] { -1f, 1.2f }) { Box(Cast, b, x + e * 0.95f, lg, 0.4f, P - 0.3f - lg, 0.4f); Stop(b, x + e * 0.95f, lg, 0.4f, P - lg, 0.4f); } }
            // A roof over the stairhead, the lift, and the way in at the bottom: machines, readers, the name.
            Box(Ink, -1.2f, x, P + 2.9f, 6.6f, 0.16f, 3.2f); Box(Orange, -1.2f, x, P + 2.84f, 6.64f, 0.06f, 3.24f); foreach (float b in new[] { -4.2f, 1.7f }) foreach (int e in new[] { -1, 1 }) Post(b, x + e * 1.25f, b < 0 ? P - 2.0f : P, b < 0 ? 4.9f : 2.9f, 0.06f, Ink); Lift(13.3f, k * (B + 1.2f), g, P, new Vector2(0, k), new Vector2(0, -k)); Rail(V(1.5f, x + k * 1.18f, P), V(-1.3f, x + k * 1.18f, P)); Rail(V(1.5f, k * (B + 0.1f), P), V(1.5f, x + k * 1.18f, P));
            float gx = B + 2.9f, fy = G(8, k * gx); foreach (float b in new[] { 7.4f, 8.5f }) { float my = G(b, k * gx); Hard(Orange, b, k * gx, my - 0.1f, 0.94f, 2.05f, 0.6f); Sign(NetroSigns.Machine, V(b, k * (gx + 0.305f), my + 0.98f), r * k, 0.92f, 1.88f, true); } Box(Ink, 7.95f, k * (gx + 0.2f), fy + 2.2f, 2.8f, 0.14f, 1.5f); foreach (float b in new[] { 6.6f, 9.3f }) Post(b, k * (gx - 0.3f), fy - 0.2f, 2.45f, 0.05f, Ink); Box(Ink, 5.0f, k * gx, fy - 0.1f, 2.6f, 2.3f, 0.12f); Sign(NetroSigns.Map, V(5.0f, k * (gx + 0.065f), fy + 1.35f), r * k, 2.4f, 1.5f, true); Stop(5, k * gx, fy, 2.6f, 2.2f, 0.15f);
            if (rise > 5) NameBoard(V(0, k * (B + 0.06f), 0.1f), r * k, 0.75f, false); else NameBoard(V(-12f, k * (B + 0.06f), P + 1.45f), r * k, 0.6f, false);
        }

        // ---- Brack Central: the line in its cutting, the hall across the top of it at street level
        void Concourse(int k, TownData d)
        {
            float f = Mathf.Max(Deck + 0.1f, G(0, k * 17) + 0.1f), hw = 11f, hx = 12.5f, top = f + 4.2f; var brick = TownMaterials.Get("BrickSoot");
            // Floor on deep beams across the tracks, on walls behind the platforms.
            Box(Cast, 0, 0, f - 0.45f, hw * 2, 0.44f, hx * 2); Box(NetroSkin.Terrazzo, 0, 0, f - 0.02f, hw * 2 - 0.4f, 0.02f, hx * 2 - 0.4f); for (float a = -hw + 1; a <= hw; a += 3.3f) Box(NetroWay.Girder, a, 0, f - 1.0f + 0.12f, 0.35f, 0.45f, hx * 2); Floor(-hw, hw, 0, f, f, hx * 2);
            foreach (int s in new[] { -1, 1 }) { float lg = -1.2f; for (float a = -hw + 0.6f; a <= hw; a += 3.27f) { Box(Cast, a, s * (B + 0.35f), lg, 0.7f, f - 0.45f - lg, 0.7f); Stop(a, s * (B + 0.35f), lg, 0.7f, f - lg, 0.7f); } Box(Cast, 0, s * (hx - 0.4f), Mathf.Min(G(0, s * hx), f) - 3f, hw * 2, 3f + Mathf.Max(0, f - 0.45f - Mathf.Min(G(0, s * hx), f)), 0.8f); }
            // Walls: cream panels and long windows, brick ends, then the lid.
            foreach (int s in new[] { -1, 1 }) { Holed(Cream, s * (hx - 0.15f), -hw, hw, f, top, 0.3f, -9.4f, -5.2f, f + 0.9f, f + 2.9f, -3.2f, 3.2f, f, f + 2.8f, 5.2f, 9.4f, f + 0.9f, f + 2.9f); foreach (float a in new[] { -7.3f, 7.3f }) Window(a, s * (hx - 0.15f), f + 0.9f, 4.2f, 2, Ink, 3); foreach (int e in new[] { -1, 1 }) { Box(Ink, e * 7.1f, s * (hx + 0.01f), f, 7.8f, 0.45f, 0.04f); Box(Orange, e * 7.1f, s * (hx + 0.012f), f + 0.45f, 7.8f, 0.1f, 0.04f); } }
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 6; i++) { float x = -hx + 1.6f + i * 3.8f + 0.5f; pen.Soft(Glass, V(e * (hw - 0.12f), x + 1.2f, f + 0.9f), r, 3.0f, 2.2f, 0.03f); pen.Soft(Ink, V(e * (hw - 0.12f), x + 1.2f, f + 3.1f), r, 3.2f, 0.08f, 0.14f); pen.Soft(Ink, V(e * (hw - 0.12f), x - 0.35f, f + 0.9f), r, 0.1f, 2.2f, 0.14f); } Box(brick, e * (hw - 0.15f), 0, f, 0.3f, 0.9f, hx * 2 - 0.6f); Box(Cream, e * (hw - 0.15f), 0, f + 3.15f, 0.3f, top - f - 3.15f, hx * 2 - 0.6f); Stop(e * (hw - 0.15f), 0, f, 0.3f, 4, hx * 2 - 0.6f); }
            Box(Ink, 0, 0, top, hw * 2 + 2.8f, 1.5f, hx * 2 + 2.8f); Box(Orange, 0, 0, top - 0.07f, hw * 2 + 2.84f, 0.12f, hx * 2 + 2.84f); Box(NetroSkin.Roof, 0, 0, top + 1.5f, hw * 2 + 1.8f, 0.05f, hx * 2 + 1.8f); Quad(Cream, V(-hw, -hx, top - 0.075f), V(hw, -hx, top - 0.075f), V(hw, hx, top - 0.075f), V(-hw, hx, top - 0.075f), Vector3.down); for (float a = -hw + 3; a < hw; a += 4) Box(Light, a, 0, top - 0.16f, 0.22f, 0.07f, hx * 2 - 4); foreach (var (a, x) in new[] { (-6f, 4f), (3f, -5f) }) Box(Galv, a, x, top + 1.55f, 2.6f, 1.0f, 1.8f);
            for (float a = -hw; a < hw + 1.4f; a += 2.4f) foreach (int s in new[] { -1, 1 }) pen.Box(NetroSkin.Rubber, V(a, s * (hx + 1.4f), top + 0.04f), u, 0.014f, 1.45f, 0.012f); for (float x = -hx; x < hx + 1.4f; x += 2.4f) foreach (int e in new[] { -1, 1 }) pen.Box(NetroSkin.Rubber, V(e * (hw + 1.4f), x, top + 0.04f), r, 0.014f, 1.45f, 0.012f); foreach (float x in new[] { -8f, 0, 8f }) foreach (float a in new[] { -6f, 6f }) NetroSkin.Shine(home, V(a, x, top - 0.3f)); foreach (int s in new[] { -1, 1 }) { foreach (float a in new[] { -8f, -4f, 0, 4f, 8f }) Box(Light, a, s * (hx + 0.7f), top - 0.1f, 0.24f, 0.03f, 0.24f); NetroSkin.Shine(home, V(-5, s * (hx + 0.7f), top - 0.2f)); NetroSkin.Shine(home, V(5, s * (hx + 0.7f), top - 0.2f)); }
            // A lantern over the middle, so it's seen from the far end of Station Road.
            Box(Cream, 0, k * 7.5f, top + 1.5f, 3.2f, 4.2f, 3.2f); Box(Ink, 0, k * 7.5f, top + 5.7f, 3.5f, 0.3f, 3.5f); foreach (int e in new[] { -1, 1 }) { Sign(NetroSigns.Mark, V(0, k * 7.5f + e * 1.62f, top + 3.75f), r * e, 2.6f, 2.6f, true); Sign(NetroSigns.Mark, V(e * 1.62f, k * 7.5f, top + 3.75f), u * e, 2.6f, 2.6f, true); }
            foreach (int s in new[] { -1, 1 }) { NameBoard(V(s * k * -3.0f, s * (hx + 1.46f), top + 0.76f), r * s, 0.85f, false); Doorstep(0, s * hx, f, s, 6.4f); Forecourt(s, hx, 14); foreach (float a in new[] { -4.2f, 4.2f }) Post(a, s * (hx + 1.1f), G(a, s * (hx + 1.1f)), top - G(a, s * (hx + 1.1f)), 0.1f, Ink); }
            // Inside: gates across the middle, machines, a manned window, the big map, and stairs down to each platform.
            foreach (float q in new[] { -9.6f, -8.5f, -7.4f }) { Hard(Orange, q, k * (hx - 0.7f), f, 0.94f, 1.95f, 0.6f); Sign(NetroSigns.Machine, V(q, k * (hx - 1.005f), f + 0.98f), -r * k, 0.92f, 1.88f, true); } Hard(Cream, 8.6f, k * (hx - 2.6f), f, 4, 2.8f, 3.4f); Window(8.0f, k * (hx - 4.32f), f + 0.95f, 2, 1.2f, Ink, 1); Sign(NetroSigns.Strip(3), V(8.0f, k * (hx - 4.33f), f + 2.45f), -r * k, 2.2f, 0.27f, true); Sign(NetroSigns.Map, V(-hw + 0.35f, k * 5.5f, f + 1.9f), u, 3.6f, 2.25f, true); Gates(0, k * 6.2f, f, 5, u, -r * k); foreach (int e in new[] { -1, 1 }) { Rail(V(e * 2.6f, k * 6.2f, f), V(e * (hw - 0.4f), k * 6.2f, f), 1.2f, Ink); }
            foreach (int s in new[] { -1, 1 })
            {
                // Down along the platform's back wall, out from under the hall.
                float x = s * (B - 1.05f); int n = Mathf.CeilToInt((f - P) / 0.158f), fl = Mathf.CeilToInt(n / 12f); var head = V(hw - 0.3f, x, f); Stair(head, u, n, (head.y - V(hw - 0.3f + (n - fl) * 0.30f + (fl - 1) * 1.5f, x, P).y) / n, 1.9f, false, 0, 12, 0.30f, Ink);
                Sign(NetroSigns.Strip(s == 1 ? 0 : 1), V(hw - 0.5f, x, f + 2.75f), -u, 1.9f, 0.24f, true); Lift(-hw - 1.3f, s * (B + 1.15f), P, f, new Vector2(0, -s), new Vector2(1, 0));
                // The cutting's own wall behind the platform.
                for (float a = -HalfLong; a < HalfLong; a += 4) { float up = Mathf.Max(P + 0.4f, G(a + 2, s * (B + 4)) + 0.5f); if (up > P + 0.6f) { Box(brick, a + 2, s * (B + 0.25f), P - 0.6f, 4.02f, Mathf.Min(up, f - 1f) - P + 0.6f, 0.45f); Box(TownMaterials.Stone, a + 2, s * (B + 0.25f), Mathf.Min(up, f - 1f), 4.02f, 0.14f, 0.6f); } } Stop(0, s * (B + 0.25f), P, HalfLong * 2, 3, 0.5f);
            }
        }
    }
}
