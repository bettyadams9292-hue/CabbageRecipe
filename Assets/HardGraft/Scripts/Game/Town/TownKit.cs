using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// British street furniture made here to real sizes, for what the model library lacks or has wrong: ids "made.…",
    /// got through ModelStock like any other model (front to +Z, base at 0, metres). Sizes are in Docs/living-city/2-scale.md.
    /// </summary>
    public static class TownKit
    {
        static readonly Color Black = new Color(0.035f, 0.035f, 0.04f), Grey = new Color(0.20f, 0.22f, 0.23f), Galv = new Color(0.46f, 0.48f, 0.49f), White = new Color(0.86f, 0.86f, 0.83f), Red = new Color(0.62f, 0.06f, 0.05f), Yellow = new Color(0.80f, 0.55f, 0.05f);
        static Material Iron => StreetKit.Colour(Black, 0.42f);
        static Material Paint(Color c, float shine = 0.35f) => StreetKit.Colour(c, shine);
        static Material Signs => TownMaterials.Get("Signs");
        static Material Timber => TownMaterials.Get("Timber");

        /// <summary>A picture on the sign sheet: four across, four up, from the bottom left.</summary>
        public static Rect Cell(int col, int row) => new Rect(col * 0.25f + 0.002f, row * 0.25f + 0.002f, 0.246f, 0.246f);
        public static readonly Rect Flag = Cell(0, 3), Times = Cell(1, 3), NoThrough = Cell(2, 3), Twenty = Cell(3, 3), NoBalls = Cell(0, 2), Cctv = Cell(1, 2), Private = Cell(2, 2), PosterA = Cell(3, 2), PosterB = Cell(0, 1), PosterC = Cell(1, 1), DogFoul = Cell(2, 1), Watch = Cell(3, 1), RoadClosed = Cell(0, 0), Arrow = Cell(1, 0);

        public static readonly string[] All = { "made.shelter", "made.shelter.slim", "made.stop", "made.bollard.iron", "made.bollard.steel", "made.bollard.concrete", "made.bollard.verge", "made.bollard.timber", "made.barrier", "made.guardrail", "made.kneerail", "made.grit", "made.cycles", "made.pole", "made.cabinet.broadband", "made.cabinet.feeder", "made.pot.box", "made.pot.rose", "made.pot.lavender", "made.pot.laurel", "made.pot.hydrangea", "made.pub.tub", "made.pub.laurel", "made.pub.basket", "made.pub.table", "made.adpanel", "made.aboard", "made.trough", "made.bench.steel", "made.sign.nothrough", "made.sign.twenty", "made.sign.noballs", "made.sign.cctv", "made.sign.private", "made.sign.dog", "made.sign.watch", "made.sign.closed", "made.boulder" };

        public static ModelStock.Model Make(string id)
        {
            var p = new MeshPen(); p.Begin(Vector3.zero); string role = "made";
            switch (id)
            {
                case "made.shelter": Shelter(p, 3.9f, 1.30f, false); role = "street.bus_shelter"; break;
                case "made.shelter.slim": Shelter(p, 3.0f, 0.95f, true); role = "street.bus_shelter"; break;
                case "made.stop": Stop(p); role = "street.bus_stop"; break;
                case "made.bollard.iron": p.Lathe(Iron, Vector3.zero, 14, 0.105f, 0, 0.105f, 0.10f, 0.085f, 0.13f, 0.075f, 0.62f, 0.092f, 0.65f, 0.092f, 0.69f, 0.066f, 0.72f, 0.058f, 0.84f, 0.088f, 0.87f, 0.090f, 0.92f, 0.06f, 0.985f, 0, 1.0f); role = "prop.bollard"; break;
                case "made.bollard.steel": { p.Lathe(Paint(Galv, 0.62f), Vector3.zero, 14, 0.057f, 0, 0.057f, 0.985f, 0.045f, 1.0f, 0, 1.0f); p.Lathe(Paint(White, 0.5f), Vector3.zero, 14, 0.0585f, 0.80f, 0.0585f, 0.90f); role = "prop.bollard"; break; }
                case "made.bollard.concrete": p.Lathe(TownMaterials.Concrete, Vector3.zero, 10, 0.125f, 0, 0.115f, 0.82f, 0.09f, 0.88f, 0, 0.90f); role = "prop.bollard"; break;
                case "made.bollard.verge": { p.Lathe(Iron, Vector3.zero, 12, 0.075f, 0, 0.07f, 0.94f, 0.05f, 0.99f, 0, 1.0f); p.Lathe(Paint(White, 0.5f), Vector3.zero, 12, 0.0735f, 0.72f, 0.073f, 0.86f); p.Box(Paint(Red, 0.7f), new Vector3(0, 0.75f, 0.074f), Vector3.right, 0.05f, 0.08f, 0.006f); role = "prop.bollard"; break; }
                case "made.bollard.timber": { p.Box(Timber, Vector3.zero, Vector3.right, 0.15f, 0.86f, 0.15f, 0, true, false); Pyramid(p, Timber, 0.86f, 0.15f, 0.05f); role = "prop.bollard"; break; }
                case "made.barrier": Barrier(p); role = "street.barrier"; break;
                case "made.guardrail": Guard(p); role = "street.guardrail"; break;
                case "made.kneerail": { foreach (float x in new[] { -0.9f, 0.9f }) p.Box(Timber, new Vector3(x, 0, 0), Vector3.right, 0.1f, 0.38f, 0.1f); p.Box(Timber, new Vector3(0, 0.36f, 0), Vector3.right, 2.0f, 0.09f, 0.09f); role = "street.kneerail"; break; }
                case "made.grit": Grit(p); role = "street.grit_bin"; break;
                case "made.sign.nothrough": Plate(p, NoThrough, 0.45f, 0.45f, 2.1f); role = "street.sign"; break;
                case "made.sign.twenty": Plate(p, Twenty, 0.45f, 0.45f, 2.1f); role = "street.sign"; break;
                case "made.sign.noballs": Plate(p, NoBalls, 0.60f, 0.42f, 1.5f); role = "street.sign"; break;
                case "made.sign.cctv": Plate(p, Cctv, 0.30f, 0.30f, 2.1f); role = "street.sign"; break;
                case "made.sign.private": Plate(p, Private, 0.60f, 0.45f, 1.5f); role = "street.sign"; break;
                case "made.sign.dog": Plate(p, DogFoul, 0.30f, 0.30f, 1.6f); role = "street.sign"; break;
                case "made.sign.watch": Plate(p, Watch, 0.30f, 0.30f, 2.1f); role = "street.sign"; break;
                case "made.sign.closed": Plate(p, RoadClosed, 0.75f, 0.75f, 0.35f); role = "street.sign"; break;
                case "made.cycles":
                {
                    // Three Sheffield stands a metre apart: 0.75 m high, 0.7 m long, 48 mm tube.
                    var m = Paint(Galv, 0.6f); foreach (float z in new[] { -1f, 0f, 1f }) { foreach (float x in new[] { -0.33f, 0.33f }) p.Lathe(m, new Vector3(x, 0, z), 8, 0.024f, 0, 0.024f, 0.72f, 0.018f, 0.745f, 0, 0.75f); p.Box(m, new Vector3(0, 0.702f, z), Vector3.right, 0.66f, 0.048f, 0.048f); } role = "street.cycle_stands"; break;
                }
                case "made.pole":
                {
                    // A telegraph pole: 8.4 m out of the ground, climbing steps from above head height, the ring the house wires go to.
                    var dark = StreetKit.Colour(new Color(0.16f, 0.115f, 0.08f), 0.2f); p.Lathe(dark, Vector3.zero, 12, 0.135f, 0, 0.125f, 1.5f, 0.10f, 6f, 0.088f, 8.35f, 0, 8.42f);
                    for (int i = 0; i < 9; i++) p.Box(Paint(Galv, 0.4f), new Vector3((i & 1) == 0 ? 0.17f : -0.17f, 3.0f + i * 0.55f, 0), Vector3.right, 0.14f, 0.022f, 0.022f);
                    p.Lathe(Paint(Galv, 0.4f), new Vector3(0, 7.72f, 0), 12, 0.10f, 0, 0.17f, 0.01f, 0.17f, 0.05f, 0.10f, 0.06f); p.Box(Paint(Grey), new Vector3(0, 7.0f, 0.15f), Vector3.right, 0.22f, 0.32f, 0.11f); p.Box(Paint(Yellow, 0.3f), new Vector3(0, 2.2f, 0.125f), Vector3.right, 0.09f, 0.13f, 0.004f); role = "street.telegraph_pole"; break;
                }
                case "made.cabinet.broadband": Cabinet(p, new Color(0.045f, 0.13f, 0.085f), 0.80f, 1.45f, 0.45f); role = "street.cabinet"; break;
                case "made.cabinet.feeder": Cabinet(p, new Color(0.36f, 0.38f, 0.38f), 0.45f, 1.05f, 0.30f); role = "street.cabinet"; break;
                case "made.adpanel":
                {
                    // A free-standing poster panel: 1.2 by 1.75 m of poster in a frame, 2.6 m high in all.
                    p.Box(Paint(Grey), Vector3.zero, Vector3.right, 0.9f, 0.55f, 0.12f); p.Box(Paint(Grey, 0.5f), new Vector3(0, 0.55f, 0), Vector3.right, 1.34f, 2.05f, 0.16f); Ad(p, 0, 1); role = "street.advert"; break;
                }
                case "made.aboard":
                {
                    // A shop's A-board, a metre high.
                    foreach (int k in new[] { 1, -1 })
                    {
                        Vector3 a = new Vector3(-0.3f * k, 0.02f, 0.24f * k), b = new Vector3(0.3f * k, 0.02f, 0.24f * k), up = new Vector3(0, 0.98f, -0.22f * k); var f = StreetKit.Colour(new Color(0.05f, 0.05f, 0.055f), 0.3f); p.Face(f, b, a, a + up, b + up); p.Face(f, a - Vector3.forward * (0.02f * k), b - Vector3.forward * (0.02f * k), b + up - Vector3.forward * (0.02f * k), a + up - Vector3.forward * (0.02f * k));
                        var q = Vector3.forward * (0.004f * k); Vector3 a1 = Vector3.Lerp(a, b, 0.08f) + up * 0.08f + q, b1 = Vector3.Lerp(a, b, 0.92f) + up * 0.08f + q, u1 = up * 0.84f; p.Face(Signs, b1, a1, a1 + u1, b1 + u1, new Vector2(PosterC.xMin, PosterC.yMin), new Vector2(PosterC.xMax, PosterC.yMin), new Vector2(PosterC.xMax, PosterC.yMax), new Vector2(PosterC.xMin, PosterC.yMax));
                    }
                    role = "street.aboard"; break;
                }
                case "made.trough":
                {
                    // A timber trough of shrubs and flowers, as a town centre partnership puts out.
                    foreach (float z in new[] { -0.24f, 0.24f }) p.Box(Timber, new Vector3(0, 0.05f, z), Vector3.right, 1.5f, 0.5f, 0.05f); foreach (float x in new[] { -0.73f, 0.73f }) p.Box(Timber, new Vector3(x, 0.05f, 0), Vector3.forward, 0.46f, 0.5f, 0.05f); p.Box(TownMaterials.Get("Soil"), new Vector3(0, 0.30f, 0), Vector3.right, 1.42f, 0.18f, 0.44f, 0, false);
                    for (int i = 0; i < 4; i++) { int n = i; p.Mound(TownMaterials.Get("Hedge"), new Vector3(-0.54f + i * 0.36f, 0.46f, (i & 1) == 0 ? 0.04f : -0.05f), i * 57, 0.24f, 0.21f, 0.30f, (k, c) => TownBuildings.Hash(n * 131 + k * 31 + c, 79) % 100 / 100f); }
                    role = "prop.planter"; break;
                }
                case "made.bench.steel":
                {
                    // A backless steel bench, as in newer precincts: seat at 0.45 m.
                    var m = Paint(Galv, 0.6f); foreach (float x in new[] { -0.7f, 0.7f }) { p.Box(m, new Vector3(x, 0, 0), Vector3.forward, 0.42f, 0.42f, 0.06f); } for (int i = 0; i < 6; i++) p.Box(m, new Vector3(0, 0.42f, -0.2f + i * 0.08f), Vector3.right, 1.8f, 0.03f, 0.05f); role = "street.steel_bench"; break;
                }
                case "made.boulder": Boulder(p); role = "street.boulder"; break;
                case "made.pot.box": return Potted(p, id, Terracotta, 0.19f, 0.34f, "lfdzx988", 0.42f);
                case "made.pot.rose": return Potted(p, id, Paint(new Color(0.10f, 0.11f, 0.12f), 0.3f), 0.20f, 0.38f, "ns132", 0.46f);
                case "made.pot.lavender": return Potted(p, id, Terracotta, 0.17f, 0.27f, "ns131", 0.66f);
                case "made.pot.laurel": return Potted(p, id, Paint(new Color(0.42f, 0.43f, 0.42f), 0.15f), 0.23f, 0.42f, "ns126", 0.42f);
                case "made.pub.tub": return Barrel(p, id, "ns127", 0.56f);
                case "made.pub.table":
                {
                    // The picnic table every pub's had since 1985: five planks, a bench either side, and A-frames under it, gone silver.
                    for (int i = 0; i < 5; i++) p.Box(Timber, new Vector3(0, 0.70f, -0.296f + 0.148f * i), Vector3.right, 1.72f + (i % 2) * 0.012f, 0.038f, 0.138f); foreach (float s in new[] { 1f, -1f }) for (int i = 0; i < 2; i++) p.Box(Timber, new Vector3(0, 0.42f, s * (0.66f + 0.148f * i)), Vector3.right, 1.72f, 0.038f, 0.138f);
                    foreach (float x in new[] { -0.60f, 0.60f }) { p.Box(Timber, new Vector3(x, 0.345f, 0), Vector3.forward, 1.66f, 0.075f, 0.040f); p.Box(Timber, new Vector3(x, 0.625f, 0), Vector3.forward, 0.72f, 0.075f, 0.040f); foreach (float s in new[] { 1f, -1f }) for (int k = 0; k < 10; k++) { float q = (k + 0.5f) / 10; p.Box(Timber, new Vector3(x + 0.042f, 0.70f * q - 0.036f, s * Mathf.Lerp(0.66f, 0.24f, q)), Vector3.forward, 0.118f, 0.0715f, 0.040f); } }
                    role = "district.bench"; break;
                }
                case "made.pub.laurel": return Barrel(p, id, "ns126", 0.50f);
                case "made.pub.basket": return Hanging(p, id);
                case "made.pot.hydrangea": return Potted(p, id, Paint(new Color(0.16f, 0.24f, 0.36f), 0.55f), 0.21f, 0.34f, "ns127", 0.52f);
                default: if (id.StartsWith("made.sign.uk.")) { Traffic(p, id[13] - '0'); role = "street.sign"; break; } if (id.StartsWith("made.aboard.")) { Chalkboard(p, int.Parse(id.Substring(12))); role = "street.aboard"; break; } if (id.StartsWith("made.adpanel.")) { int k = int.Parse(id.Substring(13)); p.Box(Paint(Grey), Vector3.zero, Vector3.right, 0.9f, 0.55f, 0.12f); p.Box(Paint(Grey, 0.5f), new Vector3(0, 0.55f, 0), Vector3.right, 1.34f, 2.05f, 0.16f); Ad(p, k, k + 5); role = "street.advert"; break; } role = id.StartsWith("made.yard.") ? TownYard.Draw(p, id) : null; if (role == null) { Debug.LogWarning("[town] nothing made called " + id); return null; } break;
            }
            // Made again since (World/renewed.txt): the thing itself is a proper model, and only the pictures on it, a poster, a timetable, a sign's face, are still drawn here.
            string ours = Renewed.For(id) ?? (char.IsDigit(id[id.Length - 1]) && id.LastIndexOf('.') is int dot ? Renewed.For(id.Substring(0, dot)) : null); var mesh = ours != null ? Plant.Get(ours) : null; if (mesh == null) return p.Stock(id, role);
            p.Keep(m => m == Signs || m == Posters.Lit || m == Posters.Framed || m == Posters.Paper || m == chalk || m == traffic); var made = p.Stock(id, role) ?? new ModelStock.Model { id = id, entry = new HGAssetLibrary.Entry { id = id, name = id, role = role } }; made.parts.Insert(0, new ModelStock.Part { mesh = mesh, mats = Plant.Coats(mesh), at = Vector3.zero, scale = Vector3.one, turn = Quaternion.identity }); var all = mesh.bounds.size;
            if (id == "made.trough") { all.y = 0.85f; for (int i = 0; i < 5; i++) { var g = ModelStock.Get(i % 2 == 0 ? "ns127" : i == 1 ? "ns131" : "ns132"); if (g == null) continue; float k = i % 2 == 0 ? 0.36f : 0.46f; var at = new Vector3(-0.56f + i * 0.28f, 0.47f, (i & 1) == 0 ? 0.03f : -0.04f); var turn = Quaternion.Euler(0, i * 77, 0); foreach (var q in g.parts) made.parts.Add(new ModelStock.Part { mesh = q.mesh, mats = q.mats, at = turn * (q.at * k) + at, scale = q.scale * k, turn = turn * q.turn }); } }
            made.size = made.entry.size = all; return made;
        }

        static Material traffic;
        /// <summary>A traffic sign with the Department for Transport's own face (Resources/World/TrafficSigns.png, Open Government Licence: the backs are the row below):
        /// 0 give way, 1 zebra crossing ahead, 2 children, 3 parking. The plate is cut to its shape, 2.1 m up.</summary>
        static void Traffic(MeshPen p, int cell)
        {
            if (traffic == null) { traffic = new Material(StreetKit.Lit) { name = "traffic signs", hideFlags = global::HardGraft.Game.Made.Kept }; traffic.SetTexture("_BaseMap", Resources.Load<Texture2D>("World/TrafficSigns")); traffic.SetFloat("_Smoothness", 0.45f); traffic.SetFloat("_AlphaClip", 1); traffic.SetFloat("_Cutoff", 0.5f); traffic.EnableKeyword("_ALPHATEST_ON"); traffic.SetOverrideTag("RenderType", "TransparentCutout"); traffic.renderQueue = 2450; }
            float w = cell == 3 ? 0.50f : 0.64f, y = 2.05f, u0 = cell * 0.25f, u1 = u0 + 0.25f; p.Lathe(Paint(Grey, 0.4f), Vector3.zero, 10, 0.038f, 0, 0.038f, y + w * (cell == 0 ? 0.80f : 0.62f), 0, y + w * (cell == 0 ? 0.81f : 0.63f));
            foreach (int k in new[] { 1, -1 }) { float z = 0.044f + (k > 0 ? 0.006f : 0); Vector3 a = new Vector3(k * w / 2, y, z), b = new Vector3(-k * w / 2, y, z), up = Vector3.up * w; float v = k > 0 ? 0.5f : 0; p.Face(traffic, a, b, b + up, a + up, new Vector2(k > 0 ? u0 : u1, v), new Vector2(k > 0 ? u1 : u0, v), new Vector2(k > 0 ? u1 : u0, v + 0.5f), new Vector2(k > 0 ? u0 : u1, v + 0.5f)); }
            foreach (float q in new[] { 0.30f, 0.62f }) if (cell != 1 && cell != 2 || q < 0.5f) p.Box(Paint(Galv, 0.4f), new Vector3(0, y + w * q, 0.02f), Vector3.right, 0.10f, 0.03f, 0.045f);
        }

        static Material chalk;
        /// <summary>A shop's A-board, a metre high, chalked with what that trade has on (Resources/World/ShopBoards.png, eight across, three down: the last row's the pubs').</summary>
        static void Chalkboard(MeshPen p, int cell)
        {
            if (chalk == null) { chalk = new Material(StreetKit.Lit) { name = "chalkboards", hideFlags = global::HardGraft.Game.Made.Kept }; chalk.SetTexture("_BaseMap", Resources.Load<Texture2D>("World/ShopBoards")); chalk.SetFloat("_Smoothness", 0.12f); }
            float u0 = cell % 8 / 8f, u1 = u0 + 0.125f, v0 = 1 - (cell / 8 + 1) / 3f, v1 = v0 + 1 / 3f; var wood = TownMaterials.Get("Timber");
            foreach (int k in new[] { 1, -1 })
            {
                Vector3 a = new Vector3(-0.3f * k, 0.02f, 0.24f * k), b = new Vector3(0.3f * k, 0.02f, 0.24f * k), up = new Vector3(0, 0.98f, -0.22f * k), t = Vector3.forward * (0.024f * k); p.Face(wood, b, a, a + up, b + up); p.Face(wood, a - t, b - t, b + up - t, a + up - t); p.Face(wood, a, a - t, a + up - t, a + up); p.Face(wood, b - t, b, b + up, b + up - t); p.Face(wood, b + up, a + up, a + up - t, b + up - t);
                var q = Vector3.forward * (0.004f * k); Vector3 a1 = Vector3.Lerp(a, b, 0.06f) + up * 0.07f + q, b1 = Vector3.Lerp(a, b, 0.94f) + up * 0.07f + q, u = up * 0.88f; p.Face(chalk, b1, a1, a1 + u, b1 + u, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
            }
        }

        static Material Terracotta => Paint(new Color(0.50f, 0.24f, 0.15f), 0.12f);
        /// <summary>A pot by a doorstep: turned, with a rim, compost just below it, and one of the garden plants growing out of it.</summary>
        /// <summary>Half a whisky barrel, hooped and split, with a shrub in it: outside every pub there's ever been.</summary>
        static ModelStock.Model Barrel(MeshPen p, string id, string plant, float size)
        {
            const int n = 18; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var along = new Vector3(-o.z, 0, o.x); float drop = TownBuildings.Hash(i, 4107) % 100 / 100f * 0.012f; p.Box(Timber, o * 0.262f, along, 0.094f, 0.20f, 0.030f); p.Box(Timber, o * 0.285f + Vector3.up * 0.20f, along, 0.101f, 0.21f - drop, 0.030f); }
            var iron = Paint(new Color(0.13f, 0.10f, 0.085f), 0.22f); foreach (var (y, r) in new[] { (0.045f, 0.282f), (0.185f, 0.300f), (0.345f, 0.304f) }) p.Lathe(iron, Vector3.up * y, 24, r - 0.004f, 0, r, 0.002f, r, 0.034f, r - 0.004f, 0.036f); p.Lathe(TownMaterials.Get("Soil"), Vector3.zero, 20, 0.275f, 0.345f, 0.16f, 0.375f, 0, 0.385f); return Planted(p, id, (plant, size, new Vector3(0, 0.35f, 0), 0));
        }
        /// <summary>A hanging basket on its bracket: a wire cradle lined with moss, and flowers trailing over the edge. Its foot is the pavement under it.</summary>
        static ModelStock.Model Hanging(MeshPen p, string id)
        {
            const float y = 2.28f, z = 0.34f; var iron = Paint(new Color(0.05f, 0.05f, 0.055f), 0.4f); p.Box(iron, new Vector3(0, y + 0.36f, 0.006f), Vector3.right, 0.035f, 0.42f, 0.012f); p.Box(iron, new Vector3(0, y + 0.70f, z / 2), Vector3.right, 0.014f, 0.014f, z); p.Box(iron, new Vector3(0, y + 0.50f, z / 4), Vector3.right, 0.010f, 0.010f, z / 2);
            p.Lathe(TownMaterials.Get("Hedge"), new Vector3(0, y, z), 16, 0, 0, 0.10f, 0.02f, 0.165f, 0.08f, 0.195f, 0.17f, 0.17f, 0.18f, 0, 0.16f); foreach (var (h, r) in new[] { (0.06f, 0.150f), (0.12f, 0.184f), (0.17f, 0.200f) }) p.Lathe(iron, new Vector3(0, y + h, z), 20, r, 0, r + 0.005f, 0.003f, r, 0.006f); for (int i = 0; i < 3; i++) { float a = i * 2.094f + 0.5f; for (int k = 0; k < 6; k++) { float q = (k + 0.5f) / 6; p.Box(iron, new Vector3(Mathf.Cos(a) * 0.195f * (1 - q), y + 0.17f + 0.52f * q, z + Mathf.Sin(a) * 0.195f * (1 - q)), Vector3.right, 0.007f, 0.05f, 0.007f); } }
            return Planted(p, id, ("ns132", 0.30f, new Vector3(0.05f, y + 0.13f, z), 40), ("ns127", 0.24f, new Vector3(-0.07f, y + 0.12f, z + 0.05f), 170), ("ns131", 0.34f, new Vector3(0.02f, y + 0.12f, z - 0.06f), 280));
        }
        static ModelStock.Model Planted(MeshPen p, string id, params (string plant, float size, Vector3 at, float turn)[] with)
        {
            var m = p.Stock(id, "prop.planter"); if (m == null) return null; var all = m.size; foreach (var (plant, size, at, turn) in with) { var g = ModelStock.Get(plant); if (g == null) continue; var q = Quaternion.Euler(0, turn, 0); foreach (var part in g.parts) m.parts.Add(new ModelStock.Part { mesh = part.mesh, mats = part.mats, at = q * (part.at * size) + at, scale = part.scale * size, turn = q * part.turn }); all = Vector3.Max(all, new Vector3(g.size.x * size * 0.8f, at.y + g.size.y * size, g.size.z * size * 0.8f)); }
            m.size = m.entry.size = all; return m;
        }
        static ModelStock.Model Potted(MeshPen p, string id, Material clay, float r, float h, string plant, float size)
        {
            p.Lathe(clay, Vector3.zero, 18, r * 0.70f, 0, r * 0.90f, h * 0.80f, r, h * 0.80f, r, h, r * 0.88f, h, r * 0.86f, h * 0.88f); p.Lathe(Paint(new Color(0.07f, 0.05f, 0.04f), 0.05f), Vector3.zero, 18, r * 0.87f, h * 0.88f, 0, h * 0.90f);
            var m = p.Stock(id, "prop.planter"); var g = ModelStock.Get(plant); if (m == null || g == null) return m;
            foreach (var q in g.parts) m.parts.Add(new ModelStock.Part { mesh = q.mesh, mats = q.mats, at = q.at * size + Vector3.up * h * 0.84f, scale = q.scale * size, turn = q.turn });
            m.size = m.entry.size = new Vector3(Mathf.Max(r * 2, g.size.x * size * 0.8f), h * 0.84f + g.size.y * size, Mathf.Max(r * 2, g.size.z * size * 0.8f)); return m;
        }

        /// <summary>A steel street cabinet on its plinth: two doors, a lid that throws the rain off, vents.</summary>
        static void Cabinet(MeshPen p, Color c, float w, float h, float deep)
        {
            var m = Paint(c, 0.3f); var line = Paint(c * 0.45f, 0.2f); p.Box(TownMaterials.Concrete, Vector3.zero, Vector3.right, w + 0.08f, 0.06f, deep + 0.08f); p.Box(m, new Vector3(0, 0.06f, 0), Vector3.right, w, h - 0.12f, deep); p.Box(m, new Vector3(0, h - 0.06f, 0), Vector3.right, w + 0.05f, 0.06f, deep + 0.06f);
            float z = deep / 2 + 0.002f; if (w > 0.6f) p.Box(line, new Vector3(0, 0.12f, z), Vector3.right, 0.012f, h - 0.24f, 0.006f); p.Box(line, new Vector3(w * 0.12f, h * 0.55f, z + 0.01f), Vector3.right, 0.03f, 0.11f, 0.025f); for (int i = 0; i < 5; i++) p.Box(line, new Vector3(-w * 0.24f, h * 0.76f + i * 0.03f, z), Vector3.right, w * 0.28f, 0.01f, 0.006f);
        }

        static void Pyramid(MeshPen p, Material m, float y, float w, float h)
        {
            var top = new Vector3(0, y + h, 0); float k = w / 2; Vector3 a = new Vector3(-k, y, -k), b = new Vector3(k, y, -k), c = new Vector3(k, y, k), d = new Vector3(-k, y, k);
            p.Face(m, a, b, top, top); p.Face(m, b, c, top, top); p.Face(m, c, d, top, top); p.Face(m, d, a, top, top);
        }
        /// <summary>A sheet picture facing +Z at (x, y..y+h, z), as someone in front of it reads it.</summary>
        /// <summary>A poster each side of the panel, lit from behind, with the frame proud of it.</summary>
        static void Ad(MeshPen p, int front, int back)
        {
            var trim = Paint(new Color(0.10f, 0.11f, 0.12f), 0.6f); foreach (int s in new[] { 1, -1 }) { Picture(p, Posters.Uv(Posters.Street[(s > 0 ? front : back) % Posters.Street.Length]), 0, 0.72f, 1.2f, 1.70f, s * 0.083f, s < 0, Posters.Lit); foreach (int e in new[] { 1, -1 }) p.Box(trim, new Vector3(e * 0.625f, 0.67f, s * 0.088f), Vector3.right, 0.05f, 1.80f, 0.026f); foreach (float y in new[] { 0.67f, 2.42f }) p.Box(trim, new Vector3(0, y, s * 0.088f), Vector3.right, 1.20f, 0.05f, 0.026f); }
        }
        static void Picture(MeshPen p, Rect uv, float x, float y, float w, float h, float z, bool back = false, Material on = null)
        {
            float s = back ? -1 : 1; Vector3 a = new Vector3(x + s * w / 2, y, z), b = new Vector3(x - s * w / 2, y, z), up = Vector3.up * h;
            p.Face(on ?? Signs, a, b, b + up, a + up, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax));
        }
        static void Plate(MeshPen p, Rect uv, float w, float h, float y)
        {
            p.Lathe(Paint(Galv, 0.5f), Vector3.zero, 10, 0.038f, 0, 0.038f, y + h, 0, y + h + 0.01f);
            p.Box(Paint(Grey), new Vector3(0, y, 0.046f), Vector3.right, w, h, 0.008f); Picture(p, uv, 0, y, w, h, 0.0515f);
        }
        static void Stop(MeshPen p)
        {
            p.Lathe(Paint(Grey, 0.45f), Vector3.zero, 12, 0.075f, 0, 0.075f, 0.04f, 0.045f, 0.06f, 0.045f, 2.95f, 0, 2.97f);
            // The flag stands out along the pavement, read by the driver and by whoever walks up; the timetable faces the pavement.
            var c = Quaternion.Euler(0, 90, 0); p.Box(Paint(Grey), new Vector3(-0.29f, 2.42f, 0), Vector3.right, 0.46f, 0.50f, 0.03f);
            Picture(p, Flag, -0.29f, 2.43f, 0.44f, 0.48f, 0.0165f); Picture(p, Flag, -0.29f, 2.43f, 0.44f, 0.48f, -0.0165f, true);
            p.Box(Paint(Grey), new Vector3(0, 1.05f, -0.065f), Vector3.right, 0.34f, 0.50f, 0.04f); Picture(p, Times, 0, 1.08f, 0.29f, 0.44f, -0.0865f, true);
        }
        static void Shelter(MeshPen p, float w, float deep, bool slim)
        {
            const float high = 2.35f; var frame = Paint(new Color(0.055f, 0.075f, 0.085f), 0.5f); var glass = TownMaterials.Get("ClearGlass"); float zb = -deep / 2 + 0.05f, zf = deep / 2, x0 = w / 2 - 0.05f; int bays = slim ? 2 : 3;
            for (int i = 0; i <= bays; i++) p.Box(frame, new Vector3(-x0 + 2 * x0 * i / bays, 0, zb), Vector3.right, 0.08f, high, 0.08f);
            // The end panels stop short of the kerb side, so a wheelchair or a pram gets by.
            float end = slim ? 0.55f : 0.95f;
            foreach (int s in new[] { -1, 1 })
            {
                p.Box(frame, new Vector3(s * x0, 0, zb + end), Vector3.right, 0.06f, high, 0.06f);
                foreach (float y in new[] { 0.18f, 2.02f }) p.Box(frame, new Vector3(s * x0, y, zb + end / 2), Vector3.forward, end, 0.05f, 0.04f);
                if (s < 0 || slim) { p.Pane(glass, new Vector3(s * x0, 0.23f, zb), new Vector3(s * x0, 0.23f, zb + end), 1.79f); p.Pane(TownMaterials.Get("GlassMark"), new Vector3(s * x0, 1.42f, zb + 0.05f), new Vector3(s * x0, 1.42f, zb + end - 0.05f), 0.05f); }
                else
                {
                    // One end carries the adverts.
                    p.Box(frame, new Vector3(s * x0, 0.23f, zb + end / 2), Vector3.forward, end - 0.06f, 1.79f, 0.09f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float half = Mathf.Min(0.565f, end / 2 - 0.07f); Vector3 a = new Vector3(s * x0 + side * 0.047f, 0.32f, zb + end / 2 - side * half), b = a + new Vector3(0, 0, side * half * 2), up = Vector3.up * (half * 2 / 0.7074f); var uv = Posters.Uv(side > 0 ? "cola" : "sun");
                        p.Face(Posters.Lit, a, b, b + up, a + up, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax));
                    }
                }
            }
            for (int i = 0; i < bays; i++)
            {
                float a = -x0 + 2 * x0 * i / bays + 0.04f, b = -x0 + 2 * x0 * (i + 1) / bays - 0.04f;
                foreach (float y in new[] { 0.18f, 2.02f }) p.Box(frame, new Vector3((a + b) / 2, y, zb), Vector3.right, b - a, 0.05f, 0.04f);
                p.Pane(glass, new Vector3(a, 0.23f, zb), new Vector3(b, 0.23f, zb), 1.79f); p.Pane(TownMaterials.Get("GlassMark"), new Vector3(a, 1.42f, zb + 0.002f), new Vector3(b, 1.42f, zb + 0.002f), 0.05f);
            }
            // The roof falls a little to the back, with a lit fascia along the road.
            p.Box(frame, new Vector3(0, high, 0), Vector3.right, w, 0.07f, deep); p.Box(frame, new Vector3(0, high - 0.12f, zf - 0.02f), Vector3.right, w, 0.19f, 0.04f);
            float tw = 0.5f; p.Box(Paint(White, 0.3f), new Vector3(0, high - 0.02f, 0), Vector3.right, w - 0.3f, 0.02f, 0.12f);
            // The bench, 0.55 m up as they are, and the times on the back panel.
            float bw = slim ? 1.3f : 2.3f; p.Box(Paint(Red, 0.4f), new Vector3(slim ? 0.2f : 0.3f, 0.52f, zb + 0.26f), Vector3.right, bw, 0.035f, 0.24f); foreach (int s in new[] { -1, 1 }) p.Box(frame, new Vector3((slim ? 0.2f : 0.3f) + s * bw * 0.4f, 0, zb + 0.26f), Vector3.right, 0.05f, 0.52f, 0.05f);
            p.Box(frame, new Vector3(-x0 + 0.42f, 1.0f, zb + 0.03f), Vector3.right, tw + 0.04f, 0.80f, 0.03f); Picture(p, Times, -x0 + 0.42f, 1.03f, tw, 0.74f, zb + 0.0465f);
        }
        static void Barrier(MeshPen p)
        {
            // Red and white boards on two posts, as at the end of a stopped-up road.
            foreach (int s in new[] { -1, 1 }) p.Box(Paint(Galv, 0.4f), new Vector3(s * 0.85f, 0, -0.04f), Vector3.right, 0.08f, 1.05f, 0.08f);
            foreach (float y in new[] { 0.42f, 0.80f }) for (int i = 0; i < 8; i++) p.Box((i & 1) == 0 ? Paint(Red, 0.5f) : Paint(White, 0.5f), new Vector3(-1.05f + 0.3f * i, y, 0.015f), Vector3.right, 0.3f, 0.2f, 0.03f, 0, i == 0 || i == 7);
        }
        static void Guard(MeshPen p)
        {
            var m = Paint(Galv, 0.45f); foreach (int s in new[] { -1, 1 }) p.Box(m, new Vector3(s * 0.97f, 0, 0), Vector3.right, 0.05f, 1.05f, 0.05f);
            p.Box(m, new Vector3(0, 1.0f, 0), Vector3.right, 1.9f, 0.05f, 0.04f); p.Box(m, new Vector3(0, 0.15f, 0), Vector3.right, 1.9f, 0.04f, 0.03f);
            for (int i = 1; i < 18; i++) p.Box(m, new Vector3(-0.95f + i * 1.9f / 18, 0.19f, 0), Vector3.right, 0.014f, 0.81f, 0.014f, 0, true, false);
        }
        static void Grit(MeshPen p)
        {
            var m = Paint(Yellow, 0.4f); p.Box(m, Vector3.zero, Vector3.right, 0.98f, 0.52f, 0.62f);
            Vector3 a = new Vector3(0.52f, 0.52f, 0.34f), b = new Vector3(-0.52f, 0.52f, 0.34f), c = new Vector3(-0.52f, 0.80f, -0.34f), d = new Vector3(0.52f, 0.80f, -0.34f), e = new Vector3(0, 0, 0);
            p.Face(m, a, b, c, d); p.Face(m, new Vector3(-0.52f, 0.52f, -0.34f), new Vector3(0.52f, 0.52f, -0.34f), d, c); p.Face(m, new Vector3(0.52f, 0.52f, 0.34f), d, d, new Vector3(0.52f, 0.52f, 0.34f)); 
            p.Face(m, new Vector3(0.52f, 0.52f, 0.34f), new Vector3(0.52f, 0.52f, -0.34f), d, d); p.Face(m, new Vector3(-0.52f, 0.52f, -0.34f), new Vector3(-0.52f, 0.52f, 0.34f), c, c);
            p.Box(Iron, new Vector3(0, 0.50f, 0.345f), Vector3.right, 0.22f, 0.035f, 0.02f);
        }
        static void Boulder(MeshPen p) => p.Mound(TownMaterials.Get("Stone"), new Vector3(0, -0.08f, 0), 0, 0.55f, 0.42f, 0.62f, (k, c) => TownBuildings.Hash(k * 31 + c, 77) % 100 / 100f);
    }
}
