using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>A Brack Metro station's colours (world/metroLevels.ts STATION_LOOK), set per station as it's built.</summary>
    internal static class MetroLook
    {
        internal static Color tile = InteriorKit.C("#cfc8b4");
        internal static Color band = InteriorKit.C("#2f6b3a");
    }

    /// <summary>The fittings built here (the library has none) and the goods the library stocks them with.</summary>
    internal sealed partial class InteriorWork
    {
        // ------------------------------------------------------------------ goods

        internal struct Good { public string name; public float size; public Good(string n, float s) { name = n; size = s; } }

        static Good[] G(params object[] a)
        {
            var l = new Good[a.Length / 2];
            for (int i = 0; i < l.Length; i++) l[i] = new Good((string)a[i * 2], System.Convert.ToSingle(a[i * 2 + 1]));
            return l;
        }

        static readonly Good[] Clothes = G("Sneaker", 0.3f, "HighTopSneaker", 0.3f, "Beanie", 0.22f, "Backpack", 0.42f, "BeltBag", 0.3f, "ClothingPile", 0.38f, "FannyPack", 0.3f, "DuffelBag", 0.5f);
        static readonly Good[] Hanging = G("Hoodie", 0.72f, "TShirt", 0.66f, "PufferJacket", 0.78f, "Parka", 0.9f, "JoggerPants", 0.95f, "CargoPants", 0.95f);
        static readonly Good[] Electronics = G("Television", 0.55f, "Boombox", 0.42f, "Laptop", 0.34f, "Headset", 0.2f, "Smartphone", 0.15f, "Keyboard", 0.44f, "Monitor", 0.5f, "RecordCrate", 0.34f, "CordlessDrill", 0.26f, "PowerTools", 0.36f, "SetTopBox", 0.3f, "DeskTelephone", 0.22f, "WristWatch", 0.08f);
        static readonly Good[] Jewels = G("WristWatch", 0.075f, "HoopEarring", 0.045f, "WristWatch", 0.075f);
        static readonly Good[] GymGoods = G("Dumbbell", 0.3f, "WeightPlate", 0.4f, "SportsWaterBottle", 0.25f, "StaminaShotBottle", 0.12f, "EnergyGelPacket", 0.12f, "InsulatedBottle", 0.26f, "EnergyDrinkCan", 0.12f);
        static readonly Good[] GrowGoods = G("PottedPlant", 0.35f, "PottedBasil", 0.25f, "PlasticBottle", 0.3f, "SqueezeBottle", 0.2f, "CardboardBox", 0.3f, "PlasticBottle", 0.3f);
        static readonly Good[] Salon = G("LotionBottle", 0.18f, "SqueezeBottle", 0.18f, "PlasticBottle", 0.22f, "ShowerCaddy", 0.25f);
        static readonly Good[] Bottles = G("BeerBottle", 0.25f, "SodaBottle", 0.3f, "WaterBottle", 0.25f, "PlasticBottle", 0.28f);
        static readonly Good[] Boxes = G("CardboardBox", 0.45f, "CardboardBoxes", 0.5f, "MovingBoxes", 0.55f, "TinBox", 0.25f, "FirstAidBox", 0.3f);
        static readonly Good[] BikeGoods = G("SportsWaterBottle", 0.25f, "Backpack", 0.4f, "PowerTools", 0.35f, "CordlessDrill", 0.25f, "InsulatedBottle", 0.25f);
        static readonly Good[] Homeware = G("Vase", 0.35f, "TableLamp", 0.45f, "Lantern", 0.3f, "DecorativeTinBox", 0.2f, "PottedPlant", 0.35f);

        Good[] ShelfGoods(string kind)
        {
            if (kind == "grow_shelf" || theme == "grow_shop") return GrowGoods;
            switch (theme)
            {
                case "pawn": return Electronics;
                case "jeweller": return Jewels;
                case "gym_store": return GymGoods;
                case "bike_shop": return BikeGoods;
                case "furniture_store": return Homeware;
                case "pub": case "basement": return Bottles;
            }
            if (L.id == "clothes_shop") return Clothes;
            if (L.id == "barber_shop" || L.id == "tattoo_studio") return Salon;
            return Boxes;
        }

        readonly Dictionary<string, HGAssetLibrary.Entry> goodCache = new Dictionary<string, HGAssetLibrary.Entry>();

        HGAssetLibrary.Entry GoodEntry(string name, int hash)
        {
            string key = name + "#" + (hash % 3);
            if (goodCache.TryGetValue(key, out var e)) return e;
            e = InteriorProps.Pick(lib, hash, name);
            goodCache[key] = e;
            return e;
        }

        /// <summary>A row of goods along x from x0 to x1 at height y, depth z (holder-local), no taller than maxH.</summary>
        void GoodsRow(Transform t, Good[] pool, float x0, float x1, float y, float z, float maxH, int seed, float yaw = 0f)
        {
            if (pool == null || pool.Length == 0 || x1 - x0 < 0.1f) return;
            // One line of stock per shelf (the same thing faced up), as a shop does it; the next shelf the next line.
            for (int attempt = 0; attempt < pool.Length; attempt++)
            {
                var g = pool[(seed + attempt) % pool.Length];
                var e = GoodEntry(g.name, seed);
                if (e == null) continue;
                float size = Mathf.Min(g.size, maxH);
                float big = Mathf.Max(e.size.x, Mathf.Max(e.size.y, e.size.z));
                if (big < 0.001f) continue;
                float s = size / big;
                // At its real size if the importer sized it (and it fits the shelf).
                if (!string.IsNullOrEmpty(e.role) && big <= g.size * 2.2f && e.size.y <= maxH && Mathf.Max(e.size.x, e.size.z) < 0.7f) s = 1f;
                // Keep it under the shelf above.
                if (e.size.y * s > maxH) s = maxH / e.size.y;
                float fw = Mathf.Max(0.05f, (yaw == 90f ? e.size.z : e.size.x) * s);
                float gap = Mathf.Max(0.025f, fw * 0.15f);
                int n = Mathf.Max(1, Mathf.FloorToInt((x1 - x0 + gap) / (fw + gap)));
                n = Mathf.Min(n, 14);
                float used = n * fw + (n - 1) * gap;
                float start = (x0 + x1) / 2 - used / 2 + fw / 2;
                for (int i = 0; i < n; i++)
                {
                    var go = HGAssetLibrary.Spawn(e, t, Vector3.zero, Quaternion.identity, s);
                    go.transform.localPosition = new Vector3(start + i * (fw + gap), y, z);
                    go.transform.localRotation = Quaternion.Euler(0, yaw + ((i * 7 + seed) % 5 - 2) * 2f, 0);
                    InteriorKit.NoShadows(go);
                }
                return;
            }
            // Nothing in the library yet: plain packs so the shelf isn't bare.
            var cols = new[] { "#c81010", "#1f4fa8", "#e8e4dc", "#2a8a3a", "#e8a020", "#1a1a1a" };
            for (float x = x0 + 0.08f; x < x1 - 0.06f; x += 0.16f)
            {
                float h = Mathf.Min(maxH, 0.14f + ((int)(x * 37 + seed) % 5) * 0.03f);
                InteriorKit.BoxC(t, "pack", new Vector3(x, y + h / 2, z), new Vector3(0.12f, h, 0.18f), InteriorKit.Mat(cols[((int)(x * 13) + seed) % cols.Length], 0.4f));
            }
        }

        // ------------------------------------------------------------------ procs

        internal float Proc(string proc, PC pc, float baseY, float modelH)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d;
            switch (proc)
            {
                case "none": return 0f;
                case "wallunits":
                {
                    // Kitchen wall units over the worktop.
                    var body = InteriorKit.Mat("#e4dfd2", 0.4f); var face = InteriorKit.Mat("#ddd6c4", 0.45f); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.5f)); float z0 = -d / 2, uh = 0.68f, uy = 1.5f + uh / 2;
                    InteriorKit.BoxC(t, "units", new Vector3(0, uy, z0 + 0.15f), new Vector3(w, uh, 0.3f), body); InteriorKit.BoxC(t, "cornice", new Vector3(0, uy + uh / 2 + 0.02f, z0 + 0.165f), new Vector3(w + 0.03f, 0.045f, 0.34f), face);
                    for (int i = 0; i < n; i++)
                    {
                        float dw = w / n, cx = -w / 2 + dw * (i + 0.5f); InteriorKit.BoxC(t, "door", new Vector3(cx, uy, z0 + 0.309f), new Vector3(dw - 0.008f, uh - 0.01f, 0.018f), face);
                        InteriorKit.BoxC(t, "door panel", new Vector3(cx, uy, z0 + 0.3185f), new Vector3(dw - 0.13f, uh - 0.13f, 0.003f), body); InteriorKit.BoxC(t, "handle", new Vector3(cx + (i % 2 == 0 ? 1 : -1) * (dw / 2 - 0.04f), uy - uh / 2 + 0.12f, z0 + 0.33f), new Vector3(0.012f, 0.11f, 0.02f), InteriorKit.Mat("#a8a59c", 0.7f, 0.9f));
                    }
                    return 0f;
                }
                case "washmirror":
                {
                    float z0 = -d / 2; InteriorKit.BoxC(t, "cabinet", new Vector3(0, 1.6f, z0 + 0.06f), new Vector3(0.56f, 0.62f, 0.12f), InteriorKit.Mat("#f1efe9", 0.5f));
                    foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "mirror", new Vector3(s * 0.139f, 1.6f, z0 + 0.122f), new Vector3(0.268f, 0.6f, 0.006f), InteriorKit.Mirror());
                    InteriorKit.BoxC(t, "glass shelf", new Vector3(0, 1.2f, z0 + 0.07f), new Vector3(0.5f, 0.012f, 0.12f), InteriorKit.Mat("#d2dcdc", 0.9f));
                    return 0f;
                }
                case "coachwall":
                {
                    float z0 = -d / 2; InteriorKit.BoxC(t, "board frame", new Vector3(0, 1.5f, z0 + 0.012f), new Vector3(1.0f, 0.72f, 0.024f), InteriorKit.Mat("#9a9c9e", 0.5f, 0.6f)); InteriorKit.BoxC(t, "board", new Vector3(0, 1.5f, z0 + 0.025f), new Vector3(0.94f, 0.66f, 0.004f), InteriorKit.Mat("#f3f4f2", 0.6f));
                    string[] lines = { "THIS WEEK", "MON  BAG 6 x 3", "WED  WEIGHTS", "FRI  SPAR MO", "NO CHIPS" }; for (int i = 0; i < lines.Length; i++) InteriorKit.Text(t, lines[i], new Vector3(0, 1.75f - i * 0.12f, z0 + 0.03f), Vector3.forward, i == 0 ? 0.075f : 0.06f, InteriorKit.C(i == 0 ? "#a02020" : "#22304a"), 0.85f);
                    return 0f;
                }
                case "garagebench":
                {
                    // A bench knocked up from timber, a vice on it, a pegboard of tools over it.
                    var timber = InteriorKit.Finish("boards", InteriorKit.C("#9a774c"), InteriorKit.C("#4a3420"), 0.2f); var steel = InteriorKit.Mat("#6d7276", 0.55f, 0.8f); var red = InteriorKit.Mat("#8e2a22", 0.4f);
                    InteriorKit.BoxC(t, "bench top", new Vector3(0, 0.89f, 0), new Vector3(w, 0.06f, d), timber); InteriorKit.BoxC(t, "bench shelf", new Vector3(0, 0.25f, 0), new Vector3(w - 0.12f, 0.03f, d - 0.1f), timber);
                    foreach (var sx in new[] { -1, 1 }) foreach (var sz in new[] { -1, 1 }) InteriorKit.BoxC(t, "leg", new Vector3(sx * (w / 2 - 0.06f), 0.43f, sz * (d / 2 - 0.06f)), new Vector3(0.08f, 0.86f, 0.08f), timber);
                    InteriorKit.BoxC(t, "vice", new Vector3(-w / 2 + 0.25f, 0.98f, d / 2 - 0.1f), new Vector3(0.13f, 0.12f, 0.1f), steel); InteriorKit.BoxC(t, "vice jaw", new Vector3(-w / 2 + 0.25f, 1.0f, d / 2 + 0.03f), new Vector3(0.13f, 0.08f, 0.05f), steel); InteriorKit.Cyl(t, "vice bar", new Vector3(-w / 2 + 0.17f, 0.96f, d / 2 + 0.09f), 0.008f, 0.16f, steel, Vector3.right);
                    InteriorKit.BoxC(t, "tool box", new Vector3(w * 0.22f, 1.0f, -0.03f), new Vector3(0.42f, 0.17f, 0.2f), red); InteriorKit.BoxC(t, "tool box handle", new Vector3(w * 0.22f, 1.11f, -0.03f), new Vector3(0.2f, 0.02f, 0.03f), steel);
                    foreach (var k in new[] { -0.5f, -0.2f, 0.35f }) InteriorKit.Cyl(t, "tin", new Vector3(k * w * 0.8f, 0.265f, 0), 0.09f, 0.19f, k < -0.4f ? steel : k < 0 ? red : InteriorKit.Mat("#d8d6cc", 0.4f));
                    float bz = -d / 2 + 0.01f; InteriorKit.BoxC(t, "pegboard", new Vector3(0, 1.55f, bz), new Vector3(w, 0.75f, 0.02f), InteriorKit.Mat("#b59a6e", 0.2f));
                    for (int i = 0; i < 7; i++) { float x = -w / 2 + 0.16f + i * (w - 0.3f) / 6, l = 0.2f + 0.05f * (i * 3 % 4); InteriorKit.BoxC(t, "tool", new Vector3(x, 1.78f - l / 2, bz + 0.025f), new Vector3(0.022f, l, 0.015f), steel); InteriorKit.BoxC(t, "grip", new Vector3(x, 1.78f - l - 0.04f, bz + 0.027f), new Vector3(0.032f, 0.1f, 0.022f), i % 2 == 0 ? red : timber); }
                    return 0.92f;
                }
                case "roundtable":
                {
                    // The library's round table has splits right through its top. A pub gets iron legs, a home a wooden pedestal.
                    bool iron = theme == "pub"; float r = Mathf.Max(0.42f, w / 2), h = 0.75f; var wood = InteriorKit.Finish("boards", InteriorKit.C(iron ? "#5a3520" : pc.p.colour ?? "#8a5a32"), InteriorKit.C("#2a180c"), 0.55f); var leg = iron ? InteriorKit.Mat("#1c1c1e", 0.45f, 0.6f) : InteriorKit.Mat(pc.p.colour ?? "#8a5a32", 0.4f);
                    InteriorKit.Cyl(t, "table top", new Vector3(0, h - 0.035f, 0), r, 0.035f, wood); InteriorKit.Cyl(t, "table edge", new Vector3(0, h - 0.05f, 0), r - 0.02f, 0.02f, leg); InteriorKit.Cyl(t, "column", new Vector3(0, 0.08f, 0), iron ? 0.035f : 0.055f, h - 0.13f, leg); InteriorKit.Cyl(t, "collar", new Vector3(0, h - 0.12f, 0), 0.12f, 0.07f, leg);
                    for (int i = 0; i < 4; i++) { var g = new GameObject("foot").transform; g.SetParent(t, false); g.localRotation = Quaternion.Euler(0, 45 + i * 90, 0); var b = InteriorKit.BoxC(g, "foot", new Vector3(0, 0.07f, r * 0.36f), new Vector3(0.05f, 0.05f, r * 0.75f), leg); b.transform.localRotation = Quaternion.Euler(9f, 0, 0); InteriorKit.BoxC(g, "toe", new Vector3(0, 0.015f, r * 0.7f), new Vector3(0.07f, 0.03f, 0.08f), leg); }
                    if (iron) { InteriorKit.Cyl(t, "beer mat", new Vector3(r * 0.4f, h, r * 0.2f), 0.048f, 0.003f, InteriorKit.Mat("#d8c890", 0.1f)); InteriorKit.Cyl(t, "beer mat", new Vector3(-r * 0.35f, h, -r * 0.3f), 0.048f, 0.003f, InteriorKit.Mat("#b03a2a", 0.1f)); if (pc.hash % 2 == 0) { InteriorKit.Cyl(t, "pint", new Vector3(r * 0.4f, h + 0.003f, r * 0.2f), 0.038f, 0.13f, InteriorKit.Mat("#b87a20", 0.8f)); InteriorKit.Cyl(t, "head", new Vector3(r * 0.4f, h + 0.133f, r * 0.2f), 0.038f, 0.014f, InteriorKit.Mat("#f2ead6", 0.2f)); } }
                    return h;
                }
                case "barflap": InteriorKit.BoxC(t, "flap", new Vector3(0, 0.52f, 0), new Vector3(w, 1.04f, d), InteriorKit.Mat("#2e1a0e", 0.4f)); InteriorKit.BoxC(t, "flap top", new Vector3(0, 1.07f, 0), new Vector3(w + 0.2f, 0.06f, d), InteriorKit.Mat("#3a1e0c", 0.8f)); return 1.1f;
                case "cellbunk":
                    InteriorKit.BoxC(t, "bunk", new Vector3(0, 0.24f, 0), new Vector3(w, 0.48f, d), InteriorKit.Finish("concrete", InteriorKit.C("#a8aaa4"), InteriorKit.C("#8a8c86"), 0.2f));
                    InteriorKit.BoxC(t, "mattress", new Vector3(0, 0.53f, 0.01f), new Vector3(w - 0.06f, 0.09f, d - 0.06f), InteriorKit.Mat("#24406a", 0.35f)); InteriorKit.BoxC(t, "pillow", new Vector3(-w / 2 + 0.25f, 0.6f, 0), new Vector3(0.36f, 0.07f, d - 0.16f), InteriorKit.Mat("#2c4c7c", 0.35f));
                    InteriorKit.BoxC(t, "blanket", new Vector3(w * 0.22f, 0.585f, 0.01f), new Vector3(w * 0.5f, 0.03f, d - 0.04f), InteriorKit.Finish("carpet", InteriorKit.C("#7a7c80"), Color.gray, 0.02f)); return 0.6f;
                case "plaindesk": Desk(t, w, d, 0.75f, "#8a8c88"); { var tel = InteriorProps.Find(lib, "DeskTelephone"); if (tel != null) Item(t, tel, new Vector3(w * 0.3f, 0.75f, 0), 0f, 0.2f); } return 0.75f;
                case "cinema":
                    InteriorKit.BoxC(t, "screen frame", new Vector3(0, 1.45f, -d / 2 + 0.03f), new Vector3(w, w * 0.5f, 0.05f), InteriorKit.Mat("#0c0c0e", 0.2f));
                    InteriorKit.BoxC(t, "screen", new Vector3(0, 1.45f, -d / 2 + 0.058f), new Vector3(w - 0.12f, w * 0.5f - 0.12f, 0.004f), InteriorKit.Glow(InteriorKit.C("#8a9ab0"), 0.55f));
                    foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "speaker", new Vector3(s * (w / 2 + 0.2f), 0.55f, 0.08f), new Vector3(0.22f, 1.1f, 0.28f), InteriorKit.Mat("#141416", 0.3f));
                    return 0f;
                case "swim":
                {
                    // Raised pool: a stone edge, tiled inside, the water just under the coping, steps in.
                    var stone = InteriorKit.Finish("bigtiles", InteriorKit.C("#cfc8ba"), InteriorKit.C("#a8a294"), 0.4f); var blue = InteriorKit.Finish("metro", InteriorKit.C("#7fc0cf"), InteriorKit.C("#d8ecef"), 0.7f);
                    foreach (var s in new[] { -1, 1 }) { InteriorKit.BoxC(t, "edge", new Vector3(s * (w / 2 - 0.15f), 0.27f, 0), new Vector3(0.3f, 0.54f, d), stone); InteriorKit.BoxC(t, "edge", new Vector3(0, 0.27f, s * (d / 2 - 0.15f)), new Vector3(w - 0.6f, 0.54f, 0.3f), stone); }
                    InteriorKit.BoxC(t, "pool floor", new Vector3(0, 0.03f, 0), new Vector3(w - 0.6f, 0.02f, d - 0.6f), blue);
                    InteriorKit.BoxC(t, "water", new Vector3(0, 0.44f, 0), new Vector3(w - 0.6f, 0.02f, d - 0.6f), InteriorKit.Mat(InteriorKit.C("#4fb0c4"), 0.95f, 0f, null, InteriorKit.C("#1a5a68") * 0.5f, 0.6f));
                    return 0.54f;
                }
                case "homebar":
                {
                    Counter(t, w, d, 1.08f, InteriorKit.Finish("panelling", InteriorKit.C("#4a2c18"), InteriorKit.C("#1a0e06"), 0.4f), InteriorKit.Mat("#1c1410", 0.8f));
                    InteriorKit.Cyl(t, "foot rail", new Vector3(-w / 2, 0.18f, d / 2 + 0.1f), 0.02f, w, InteriorKit.Mat("#c9a227", 0.8f, 1f), Vector3.right);
                    return 1.1f;
                }
                case "kitchen": return Kitchen(pc);
                case "tv": return Telly(pc);
                case "deskTop":
                {
                    if (house != null) return PublicCounter(pc);
                    float top = modelH > 0 ? modelH : 1.05f;
                    if (modelH <= 0) Counter(t, w, d, top, InteriorKit.Mat("#2a2a2e", 0.4f), InteriorKit.Mat("#e8e4dc", 0.6f));
                    var till = InteriorProps.Find(lib, "PosTerminal", "CashBox");
                    if (till != null) Item(t, till, new Vector3(w * 0.25f, top, -d * 0.1f), 180f, 0.32f);
                    return top;
                }
                case "computer_desk": return ComputerDesk(pc);
                case "workbench":
                {
                    float top = modelH > 0 ? modelH : 0.95f;
                    if (modelH <= 0) Desk(t, w, d, top, "#8a6a42");
                    var tools = new[] { "PowerTools", "CordlessDrill", "ClawHammer", "Crowbar" };
                    for (int i = 0; i < tools.Length; i++)
                    {
                        var e = InteriorProps.Find(lib, tools[i]);
                        if (e != null) Item(t, e, new Vector3(-w / 2 + 0.3f + i * (w - 0.6f) / 3f, top, 0), 15f * i, 0.3f);
                    }
                    // Pegboard of tools on the wall behind (the game's garage pegboard).
                    InteriorKit.BoxC(t, "pegboard", new Vector3(0, 1.65f, -d / 2 - 0.1f), new Vector3(Mathf.Min(2f, w), 0.9f, 0.03f), InteriorKit.Mat("#a8885a", 0.2f));
                    for (int i = 0; i < 6; i++) InteriorKit.BoxC(t, "tool", new Vector3(-0.8f + i * 0.32f, 1.65f, -d / 2 - 0.07f), new Vector3(0.05f, 0.3f + (i % 3) * 0.08f, 0.03f), InteriorKit.Mat(i % 2 == 1 ? "#2a2a2e" : "#c81010", 0.4f, 0.6f));
                    return top;
                }
                case "lamp":
                    if (modelH > 0 || pc.p.item == "wall_light") return Mathf.Max(0, modelH);
                    InteriorKit.Cyl(t, "base", Vector3.zero, 0.14f, 0.03f, InteriorKit.Mat("#2a2a2a", 0.5f, 0.7f));
                    InteriorKit.Cyl(t, "pole", Vector3.zero, 0.015f, 1.45f, InteriorKit.Mat("#2a2a2a", 0.5f, 0.7f));
                    InteriorKit.Cyl(t, "shade", new Vector3(0, 1.35f, 0), 0.18f, 0.28f, InteriorKit.Mat(InteriorKit.C("#e8dcc0"), 0.2f, 0f, null, InteriorKit.C("#ffd8a0") * 0.5f));
                    return 1.63f;
                case "mannequin":
                    if (modelH > 0) return modelH;
                    return Mannequin(pc);
                case "tattoo_bed":
                {
                    if (modelH <= 0)
                    {
                        Desk(t, w, d, 0.75f, "#1a1a1a");
                        InteriorKit.BoxC(t, "pad", new Vector3(0, 0.8f, 0), new Vector3(w, 0.1f, d), InteriorKit.Mat("#1a1a1c", 0.5f));
                    }
                    var cart = InteriorProps.Find(lib, "TattooCart", "UtilityCart");
                    if (cart != null) Item(t, cart, new Vector3(w / 2 + 0.45f, 0, 0.1f), 0f, 0.95f, true);
                    var lampE = InteriorProps.Find(lib, "FloorLamp");
                    if (lampE != null) Item(t, lampE, new Vector3(-w / 2 - 0.3f, 0, -0.1f), 0f, 1.6f, true);
                    return modelH > 0 ? modelH : 0.85f;
                }
                case "bust":
                {
                    float top = modelH > 0 ? modelH : 1.0f;
                    if (modelH <= 0) InteriorKit.BoxC(t, "pedestal", new Vector3(0, 0.5f, 0), new Vector3(0.4f, 1.0f, 0.4f), InteriorKit.Mat("#1a1a20", 0.6f));
                    var velvet = InteriorKit.Mat("#141418", 0.1f);
                    InteriorKit.Cyl(t, "neck", new Vector3(0, top, 0), 0.06f, 0.28f, velvet);
                    InteriorKit.Sphere(t, "shoulders", new Vector3(0, top + 0.05f, 0), new Vector3(0.3f, 0.12f, 0.16f), velvet);
                    var gold = InteriorKit.Mat(InteriorKit.C("#e8c040"), 0.85f, 1f, null, InteriorKit.C("#5a4010") * 0.3f);
                    for (int k = 0; k < 14; k++)
                    {
                        float a = Mathf.PI * (0.1f + 0.8f * k / 13f);
                        InteriorKit.Sphere(t, "link", new Vector3(Mathf.Cos(a) * 0.09f, top + 0.2f - Mathf.Sin(a) * 0.1f, 0.07f), Vector3.one * 0.022f, gold);
                    }
                    InteriorKit.BoxC(t, "glass", new Vector3(0, top + 0.2f, 0), new Vector3(0.38f, 0.4f, 0.38f), InteriorKit.Glass());
                    return top + 0.4f;
                }
                case "noticeboard":
                    if (modelH > 0) return 0f;
                    return Noticeboard(pc);
                case "speedball":
                    if (modelH > 0) return 0f;
                    InteriorKit.BoxC(t, "platform", new Vector3(0, 2.05f, 0), new Vector3(0.7f, 0.05f, 0.6f), InteriorKit.Mat("#5a3a22", 0.4f));
                    InteriorKit.Sphere(t, "ball", new Vector3(0, 1.85f, 0.1f), new Vector3(0.16f, 0.24f, 0.16f), InteriorKit.Mat("#7a1414", 0.6f));
                    return 0f;
                case "ring": if (modelH > 0) return modelH; return Ring(pc);
                case "bar": return Bar(pc);
                case "pool": return Pool(pc);
                case "slot": return Slot(pc);
                case "jukebox": return Jukebox(pc);
                case "dj": return Dj(pc);
                case "roulette": return Roulette(pc);
                case "blackjack": return Blackjack(pc);
                case "cage": return Cage(pc);
                case "podium": return Podium(pc);
                case "vehicle": return Vehicle(pc, 0f);
                case "shelving": return Shelving(pc, 2.0f, false);
                case "racking": return Shelving(pc, pc.spec != null && pc.spec.h > 0 ? pc.spec.h : 2.2f, true);
                case "rail": return Rail(pc);
                case "cabinet": return Cabinet(pc);
                case "glass_counter": return GlassCounter(pc);
                case "booth": return Booth(pc);
                case "barber_station": return BarberStation(pc);
                case "pole": return Pole(pc);
                case "flash": return Flash(pc);
                case "agent_window": return AgentWindow(pc);
                case "neon": return Neon(pc);
                case "dartboard": return Dartboard(pc);
                case "kegs": return Kegs(pc);
                case "mirror": return Mirror(pc);
                case "arcade": return Arcade(pc);
                case "cell": return Cell(pc);
                case "interview": return Interview(pc);
                case "lockers": return Lockers(pc);
                case "filing": return Filing(pc);
                case "mat": return Mat(pc, "#141416", null);
                case "dojo": return Dojo(pc);
                case "wrestling": return Wrestling(pc);
                case "dumbbells": return Dumbbells(pc);
                case "crates": return Crates(pc);
                case "pallets": return Pallets(pc);
                case "monitors": return Monitors(pc);
                case "stairwell": return Stairwell(pc);
                case "staircase": return Staircase(pc);
                case "tent": return Tent(pc);
                case "ledarray": return LedArray(pc);
                case "tower": return Tower(pc);
                case "bucket": return Bucket(pc);
            }
            return 0f;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// A desk for one with its computer on it: a clear top, drawers under one end, the tower under the other. It brings
        /// its own chair, so a floor plan never puts another there (the plan makers check). Homes get a wooden one.
        /// </summary>
        float ComputerDesk(PC pc)
        {
            var t = pc.t; float w = Mathf.Max(1.2f, pc.w), d = Mathf.Max(0.62f, pc.d), top = 0.74f; bool prints = pc.p.item == "policeFingerprintStation", den = theme == "home" || theme == "basement" || theme == "property"; int hash = pc.hash;
            var wood = den ? InteriorKit.Finish("boards", InteriorKit.C("#8a5f3a"), InteriorKit.C("#4a2f1a"), 0.35f) : InteriorKit.Mat("#d9d3c6", 0.4f); var edge = InteriorKit.Mat(den ? "#5e3f25" : "#8f8b82", 0.35f); var steel = InteriorKit.Mat(den ? "#2a2a2c" : "#a6a9ab", 0.5f, 0.6f); var box = InteriorKit.Mat(den ? "#7a5433" : "#c9c6be", 0.35f); var dark = InteriorKit.Mat("#1c1d1f", 0.45f);
            InteriorKit.BoxC(t, "desk top", new Vector3(0, top - 0.0125f, 0), new Vector3(w, 0.025f, d), wood); InteriorKit.BoxC(t, "desk edge", new Vector3(0, top - 0.0125f, d / 2 + 0.001f), new Vector3(w, 0.024f, 0.003f), edge);
            // Two legged frames, a rail between them, a panel at the back for your knees.
            foreach (var s in new[] { -1, 1 }) { foreach (var z in new[] { -1, 1 }) InteriorKit.BoxC(t, "leg", new Vector3(s * (w / 2 - 0.045f), (top - 0.025f) / 2, z * (d / 2 - 0.05f)), new Vector3(0.045f, top - 0.025f, 0.045f), steel); InteriorKit.BoxC(t, "leg rail", new Vector3(s * (w / 2 - 0.045f), top - 0.05f, 0), new Vector3(0.04f, 0.045f, d - 0.12f), steel); }
            InteriorKit.BoxC(t, "back panel", new Vector3(0, top - 0.2f, -d / 2 + 0.05f), new Vector3(w - 0.13f, 0.32f, 0.018f), box);
            int side = hash % 2 == 0 ? 1 : -1; float px = side * (w / 2 - 0.27f);
            InteriorKit.BoxC(t, "drawers", new Vector3(px, 0.33f, -0.02f), new Vector3(0.38f, 0.58f, d - 0.14f), box); for (int i = 0; i < 3; i++) { float dh = i == 0 ? 0.26f : 0.14f, y = i == 0 ? 0.18f : 0.39f + (i - 1) * 0.15f; InteriorKit.BoxC(t, "drawer", new Vector3(px, y, d / 2 - 0.085f), new Vector3(0.36f, dh, 0.014f), wood); InteriorKit.BoxC(t, "drawer pull", new Vector3(px, y + dh * 0.28f, d / 2 - 0.072f), new Vector3(0.12f, 0.012f, 0.016f), steel); }
            // The tower on the floor at the other end, its light on.
            var pcAt = new Vector3(-side * (w / 2 - 0.19f), 0.215f, -0.04f); InteriorKit.BoxC(t, "tower", pcAt, new Vector3(0.18f, 0.41f, 0.42f), dark); InteriorKit.BoxC(t, "tower face", pcAt + new Vector3(0, 0.09f, 0.212f), new Vector3(0.15f, 0.05f, 0.006f), InteriorKit.Mat("#3a3c40", 0.5f)); InteriorKit.BoxC(t, "power light", pcAt + new Vector3(0.05f, 0.16f, 0.213f), new Vector3(0.01f, 0.01f, 0.006f), InteriorKit.Glow(InteriorKit.C("#50b0ff"), 1.5f));
            // On the top: the screen at the back, keys and mouse in front of it, all flat on the wood.
            float mx = prints ? -w * 0.18f : 0; var mon = InteriorProps.Find(lib, "Monitor"); var kb = InteriorProps.Find(lib, "Keyboard"); var mouse = InteriorProps.Find(lib, "ComputerMouse");
            if (mon != null) Item(t, mon, new Vector3(mx, top, -d / 2 + 0.17f), 0f, 0.5f); else InteriorKit.BoxC(t, "monitor", new Vector3(mx, top + 0.25f, -d / 2 + 0.15f), new Vector3(0.55f, 0.34f, 0.04f), InteriorKit.Glow(InteriorKit.C("#5a8ac8"), 0.6f));
            if (kb != null) Item(t, kb, new Vector3(mx, top, d / 2 - 0.15f), 0f, 0.42f); InteriorKit.BoxC(t, "mouse mat", new Vector3(mx + 0.34f, top + 0.002f, d / 2 - 0.15f), new Vector3(0.2f, 0.004f, 0.18f), dark); if (mouse != null) Item(t, mouse, new Vector3(mx + 0.34f, top + 0.004f, d / 2 - 0.14f), 0f, 0.11f);
            if (prints)
            {
                // The print scanner: a grey case, its glass lit green.
                var at = new Vector3(w / 2 - 0.24f, top + 0.09f, 0); InteriorKit.BoxC(t, "scanner", at, new Vector3(0.32f, 0.18f, 0.34f), InteriorKit.Mat("#b8bcbf", 0.4f)); InteriorKit.BoxC(t, "scanner glass", at + new Vector3(0, 0.092f, 0.02f), new Vector3(0.22f, 0.006f, 0.22f), InteriorKit.Glow(InteriorKit.C("#58e08a"), 0.9f)); return top + 0.4f;
            }
            var paper = InteriorKit.Mat("#f2f1ec", 0.1f); var pad = InteriorKit.BoxC(t, "papers", new Vector3(-w / 2 + 0.17f, top + 0.006f, 0.05f), new Vector3(0.21f, 0.012f, 0.297f), paper); pad.transform.localRotation = Quaternion.Euler(0, 6 - hash % 13, 0);
            if (den) InteriorKit.Cyl(t, "mug", new Vector3(w / 2 - 0.13f, top, -0.12f), 0.04f, 0.095f, InteriorKit.Mat(hash % 3 == 0 ? "#b03a2a" : "#e8e4da", 0.6f));
            else { var tel = InteriorProps.Find(lib, "DeskTelephone"); if (tel != null) Item(t, tel, new Vector3(w / 2 - 0.15f, top, -0.1f), -12f, 0.2f); foreach (var y in new[] { 0f, 0.07f }) InteriorKit.BoxC(t, "tray", new Vector3(-w / 2 + 0.17f, top + 0.012f + y, -d / 2 + 0.16f), new Vector3(0.25f, 0.012f, 0.24f), dark); InteriorKit.BoxC(t, "tray papers", new Vector3(-w / 2 + 0.17f, top + 0.028f, -d / 2 + 0.16f), new Vector3(0.21f, 0.02f, 0.22f), paper); foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "tray post", new Vector3(-w / 2 + 0.17f + s * 0.12f, top + 0.05f, -d / 2 + 0.05f), new Vector3(0.01f, 0.08f, 0.01f), dark); }
            var chair = den ? InteriorProps.Find(lib, "GamingChair", "Chair") : InteriorProps.Find(lib, "SledBaseChair", "Chair"); if (chair != null) Item(t, chair, new Vector3(0, 0, d / 2 + (den ? 0.42f : 0.3f)), 180f, den ? 1.2f : 0.85f, true);
            return top + 0.45f;
        }

        /// <summary>A shop's own counter: front panels and top in its colours, a till, the odd thing by it. (The library's desk has another firm's name painted on it.)</summary>
        float PublicCounter(PC pc)
        {
            var t = pc.t; float w = pc.w, d = pc.d, h = 1.02f; bool desk = (pc.p.item ?? "").StartsWith("police"); string front, inset, top;
            switch (L.id)
            {
                case "clothes_shop": front = "#17181a"; inset = "#24262a"; top = "#e4e2dc"; break;
                case "barber_shop": front = "#3a2618"; inset = "#4a3222"; top = "#1c1a18"; break;
                case "tattoo_studio": front = "#1c1c1e"; inset = "#5a1a1c"; top = "#2a2a2c"; break;
                case "gym_store": front = "#1a1b1d"; inset = "#5a9a2c"; top = "#2c2e30"; break;
                case "grow_shop": front = "#8a6c46"; inset = "#a8875a"; top = "#d8d4c8"; break;
                case "furniture_shop": front = "#2a4a3a"; inset = "#34584a"; top = "#a87c4e"; break;
                case "car_dealer": front = "#d8dadc"; inset = "#1f4fa8"; top = "#2a2c30"; break;
                case "bike_shop": front = "#232427"; inset = "#d8651a"; top = "#3a3c40"; break;
                case "jeweller": front = "#15161b"; inset = "#20222c"; top = "#5a4422"; break;
                default: front = desk ? "#6d8296" : "#5a4028"; inset = desk ? "#8195a8" : "#6a4c30"; top = desk ? "#c9cdd0" : "#2e2a26"; break;
            }
            var fm = InteriorKit.Mat(front, 0.35f); var im = InteriorKit.Mat(inset, 0.35f); var tm = InteriorKit.Mat(top, 0.55f); if (desk) h = 1.1f;
            InteriorKit.BoxC(t, "counter", new Vector3(0, (h - 0.05f) / 2, 0), new Vector3(w, h - 0.05f, d), fm); InteriorKit.BoxC(t, "counter top", new Vector3(0, h - 0.025f, 0.02f), new Vector3(w + 0.06f, 0.05f, d + 0.08f), tm); InteriorKit.BoxC(t, "kick", new Vector3(0, 0.05f, d / 2 + 0.002f), new Vector3(w, 0.1f, 0.01f), InteriorKit.Mat("#111112", 0.3f));
            int n = Mathf.Max(2, Mathf.RoundToInt(w / 0.62f)); for (int i = 0; i < n; i++) InteriorKit.BoxC(t, "panel", new Vector3(-w / 2 + w * (i + 0.5f) / n, h * 0.53f, d / 2 + 0.006f), new Vector3(w / n - 0.09f, h * 0.68f, 0.014f), im);
            if (desk) { InteriorKit.BoxC(t, "screen", new Vector3(-w * 0.2f, h + 0.45f, 0.05f), new Vector3(w * 0.55f, 0.9f, 0.02f), InteriorKit.Glass(0.18f)); InteriorKit.BoxC(t, "screen rail", new Vector3(-w * 0.2f, h + 0.91f, 0.05f), new Vector3(w * 0.55f, 0.03f, 0.04f), InteriorKit.Mat("#8a8e92", 0.6f, 0.8f)); }
            var till = InteriorProps.Find(lib, desk ? "Monitor" : "PosTerminal", "CashBox"); if (till != null) Item(t, till, new Vector3(w * 0.27f, h, -d * 0.12f), 180f, desk ? 0.5f : 0.32f);
            var tel = InteriorProps.Find(lib, "DeskTelephone"); if (tel != null && (desk || pc.hash % 2 == 0)) Item(t, tel, new Vector3(w * 0.02f, h, -d * 0.15f), 180f, 0.2f);
            InteriorKit.BoxC(t, "papers", new Vector3(-w * 0.33f, h + 0.008f, -0.02f), new Vector3(0.21f, 0.015f, 0.29f), InteriorKit.Mat("#eceae4", 0.2f)); InteriorKit.BoxC(t, "card reader", new Vector3(w * 0.1f, h + 0.02f, d * 0.22f), new Vector3(0.08f, 0.035f, 0.15f), InteriorKit.Mat("#232528", 0.5f)); return h;
        }

        void Counter(Transform t, float w, float d, float h, Material body, Material top)
        {
            InteriorKit.BoxC(t, "counter body", new Vector3(0, (h - 0.04f) / 2, 0), new Vector3(w, h - 0.04f, d), body);
            InteriorKit.BoxC(t, "counter top", new Vector3(0, h - 0.02f, 0.02f), new Vector3(w + 0.04f, 0.04f, d + 0.06f), top);
            InteriorKit.BoxC(t, "kick", new Vector3(0, 0.05f, d / 2 - 0.02f), new Vector3(w - 0.02f, 0.1f, 0.06f), InteriorKit.Mat("#141414", 0.3f));
        }

        void Desk(Transform t, float w, float d, float h, string wood = "#6a4a2a")
        {
            var m = InteriorKit.Mat(wood, 0.35f);
            InteriorKit.BoxC(t, "desk top", new Vector3(0, h - 0.02f, 0), new Vector3(w, 0.04f, d), m);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                InteriorKit.BoxC(t, "leg", new Vector3(sx * (w / 2 - 0.04f), (h - 0.04f) / 2, sz * (d / 2 - 0.04f)), new Vector3(0.05f, h - 0.04f, 0.05f), m);
        }

        float Kitchen(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = Mathf.Max(pc.d, 0.6f), h = 0.9f;
            var e = InteriorProps.Pick(lib, pc.hash, "KitchenBaseCabinet");
            if (e != null && e.size.y > 0.1f)
            {
                float s = h / e.size.y;
                float cw = e.size.x * s;
                int n = Mathf.Max(1, Mathf.RoundToInt(w / cw));
                s *= Mathf.Min(1.2f, w / (n * cw));
                cw = e.size.x * s;
                for (int i = 0; i < n; i++)
                {
                    var go = HGAssetLibrary.Spawn(e, t, Vector3.zero, Quaternion.identity, s);
                    go.transform.localPosition = new Vector3(-w / 2 + cw * (i + 0.5f), 0, 0);
                    go.transform.localRotation = Quaternion.identity;
                }
                h = e.size.y * s;
            }
            else
            {
                Counter(t, w, d, h, InteriorKit.Mat("#e8e4dc", 0.5f), InteriorKit.Mat("#3a3a3e", 0.5f));
                for (float x = -w / 2 + 0.3f; x < w / 2; x += 0.6f) InteriorKit.BoxC(t, "door line", new Vector3(x + 0.3f, 0.45f, d / 2 + 0.005f), new Vector3(0.01f, 0.7f, 0.01f), InteriorKit.Mat("#a8a49c"));
            }
            // Laminate worktop, a sink with its tap, the kettle and the toaster.
            InteriorKit.BoxC(t, "worktop", new Vector3(0, h + 0.02f, 0.02f), new Vector3(w + 0.04f, 0.04f, d + 0.04f), InteriorKit.Finish("concrete", InteriorKit.C("#3a3a3e"), InteriorKit.C("#2a2a2e"), 0.6f));
            var steel = InteriorKit.Mat("#c8c8cc", 0.85f, 1f);
            // Rim, bowl (dark, so it reads as deep) and a ridged drainer beside it.
            InteriorKit.BoxC(t, "sink", new Vector3(w * 0.25f - 0.14f, h + 0.043f, 0.01f), new Vector3(0.86f, 0.008f, 0.44f), steel);
            InteriorKit.BoxC(t, "bowl", new Vector3(w * 0.25f, h + 0.0475f, 0.02f), new Vector3(0.4f, 0.002f, 0.34f), InteriorKit.Mat("#56595c", 0.6f, 0.7f)); InteriorKit.BoxC(t, "bowl floor", new Vector3(w * 0.25f, h + 0.049f, 0.02f), new Vector3(0.32f, 0.002f, 0.26f), InteriorKit.Mat("#85898c", 0.6f, 0.7f));
            InteriorKit.Cyl(t, "plughole", new Vector3(w * 0.25f, h + 0.0495f, 0.02f), 0.025f, 0.002f, InteriorKit.Mat("#1c1c1e", 0.4f));
            for (int i = 0; i < 6; i++) InteriorKit.BoxC(t, "ridge", new Vector3(w * 0.25f - 0.28f - i * 0.045f, h + 0.05f, 0.02f), new Vector3(0.012f, 0.007f, 0.33f), steel);
            InteriorKit.Cyl(t, "tap", new Vector3(w * 0.25f, h + 0.04f, -0.24f), 0.015f, 0.3f, steel);
            InteriorKit.Cyl(t, "spout", new Vector3(w * 0.25f, h + 0.32f, -0.24f), 0.012f, 0.15f, steel, Vector3.forward);
            var kettle = InteriorProps.Find(lib, "Kettle");
            var toaster = InteriorProps.Find(lib, "Toaster");
            if (kettle != null) Item(t, kettle, new Vector3(-w * 0.3f, h + 0.04f, -0.05f), 20f, 0.25f, true);
            if (toaster != null) Item(t, toaster, new Vector3(-w * 0.12f, h + 0.04f, -0.08f), 0f, 0.22f, true);
            return h + 0.06f;
        }

        float Telly(PC pc)
        {
            var t = pc.t;
            var stand = InteriorProps.Find(lib, "TvStand", "Sideboard");
            float top = 0f;
            if (stand != null)
            {
                float s = Mathf.Min(0.5f / Mathf.Max(0.1f, stand.size.y), Mathf.Max(pc.w, 1.0f) * 1.3f / Mathf.Max(0.1f, stand.size.x));
                var go = HGAssetLibrary.Spawn(stand, t, Vector3.zero, Quaternion.identity, s);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                top = stand.size.y * s;
            }
            else { Desk(t, Mathf.Max(pc.w, 1.0f), Mathf.Max(pc.d, 0.4f), 0.5f, "#2a2a2e"); top = 0.5f; }
            var tv = InteriorProps.Pick(lib, pc.hash, "Television");
            if (tv != null) Item(t, tv, new Vector3(0, top, 0), 0f, Mathf.Clamp(pc.w * 0.95f, 0.8f, 1.1f));
            else
            {
                InteriorKit.BoxC(t, "tv", new Vector3(0, top + 0.36f, 0), new Vector3(0.98f, 0.58f, 0.05f), InteriorKit.Mat("#0a0a0a", 0.8f));
                InteriorKit.BoxC(t, "screen", new Vector3(0, top + 0.36f, 0.026f), new Vector3(0.92f, 0.52f, 0.005f), InteriorKit.Glow(InteriorKit.C("#3a5a8a"), 0.5f));
                InteriorKit.BoxC(t, "foot", new Vector3(0, top + 0.03f, 0), new Vector3(0.3f, 0.06f, 0.2f), InteriorKit.Mat("#0a0a0a", 0.8f));
            }
            return top + 0.65f;
        }

        float Mannequin(PC pc)
        {
            var t = pc.t;
            var white = InteriorKit.Mat("#e8e4dc", 0.6f);
            InteriorKit.Cyl(t, "base", Vector3.zero, 0.18f, 0.02f, InteriorKit.Mat("#2a2a2e", 0.6f, 0.8f));
            InteriorKit.Cyl(t, "pole", Vector3.zero, 0.015f, 0.95f, InteriorKit.Mat("#c8c8cc", 0.8f, 1f));
            InteriorKit.Sphere(t, "hips", new Vector3(0, 1.0f, 0), new Vector3(0.3f, 0.2f, 0.17f), white);
            InteriorKit.Sphere(t, "torso", new Vector3(0, 1.3f, 0), new Vector3(0.32f, 0.5f, 0.17f), white);
            InteriorKit.Cyl(t, "neck", new Vector3(0, 1.55f, 0), 0.04f, 0.1f, white);
            InteriorKit.Sphere(t, "head", new Vector3(0, 1.72f, 0), new Vector3(0.18f, 0.24f, 0.2f), white);
            // Dressed in the shop's own stock.
            var top = InteriorProps.Pick(lib, pc.hash, "Hoodie", "PufferJacket", "TShirt", "Parka");
            if (top != null) Item(t, top, new Vector3(0, 1.02f, 0), 0f, 0.62f, true);
            return 1.85f;
        }

        float Noticeboard(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 0.7f), y0 = pc.wallY >= 0 ? pc.wallY : 1.0f;
            if (pc.wallY >= 0 && !pc.wallYIsBase) y0 = pc.wallY - 0.45f;
            if (y0 < 0.4f) y0 = 1.0f;
            float z = -pc.d / 2 + 0.03f;
            InteriorKit.BoxC(t, "frame", new Vector3(0, y0 + 0.45f, z), new Vector3(w, 0.9f, 0.03f), InteriorKit.Mat("#5a3a22", 0.4f));
            InteriorKit.BoxC(t, "cork", new Vector3(0, y0 + 0.45f, z + 0.017f), new Vector3(w - 0.08f, 0.82f, 0.005f), InteriorKit.Finish("carpet", InteriorKit.C("#b8885a"), InteriorKit.C("#a87848"), 0.05f));
            var cols = new[] { "#f4f2ec", "#f8e870", "#d8e8f8", "#f4f2ec", "#f8c8c8" };
            for (int i = 0; i < 6; i++)
            {
                float x = -w / 2 + 0.18f + (i % 3) * (w - 0.36f) / 2f;
                float y = y0 + 0.65f - (i / 3) * 0.38f;
                InteriorKit.BoxC(t, "card", new Vector3(x, y, z + 0.022f), new Vector3(0.21f, 0.28f, 0.004f), InteriorKit.Mat(cols[(i + pc.hash) % cols.Length], 0.1f));
            }
            if (theme == "estate_agent")
                InteriorKit.Sign(t, "TO LET", new Vector3(0, y0 + 0.97f, z + 0.03f), Vector3.forward, w, 0.12f, InteriorKit.C("#1a3a6a"), Color.white);
            return 0f;
        }

        float Ring(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d, h = 0.9f;
            InteriorKit.BoxC(t, "apron", new Vector3(0, h / 2, 0), new Vector3(w, h, d), InteriorKit.Mat("#1a1a2a", 0.3f));
            InteriorKit.BoxC(t, "canvas", new Vector3(0, h + 0.03f, 0), new Vector3(w + 0.3f, 0.06f, d + 0.3f), InteriorKit.Mat("#2a4a8a", 0.2f));
            var post = InteriorKit.Mat("#c8c8cc", 0.6f, 0.9f);
            var cols = new[] { InteriorKit.Mat("#c81010", 0.5f), InteriorKit.Mat("#1f4fa8", 0.5f), InteriorKit.Mat("#e8e4dc", 0.5f), InteriorKit.Mat("#e8e4dc", 0.5f) };
            int k = 0;
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
            {
                var c = new Vector3(sx * w / 2, h, sz * d / 2);
                InteriorKit.Cyl(t, "post", c, 0.05f, 1.45f, post);
                InteriorKit.BoxC(t, "pad", c + new Vector3(0, 0.75f, 0), new Vector3(0.18f, 1.1f, 0.18f), cols[k++]);
            }
            var rope = InteriorKit.Mat("#e8e4dc", 0.4f);
            foreach (var y in new[] { 0.45f, 0.85f, 1.25f })
            {
                InteriorKit.BoxC(t, "rope", new Vector3(0, h + y, d / 2), new Vector3(w, 0.04f, 0.04f), rope);
                InteriorKit.BoxC(t, "rope", new Vector3(0, h + y, -d / 2), new Vector3(w, 0.04f, 0.04f), rope);
                InteriorKit.BoxC(t, "rope", new Vector3(w / 2, h + y, 0), new Vector3(0.04f, 0.04f, d), rope);
                InteriorKit.BoxC(t, "rope", new Vector3(-w / 2, h + y, 0), new Vector3(0.04f, 0.04f, d), rope);
            }
            for (int i = 0; i < 4; i++) InteriorKit.BoxC(t, "step", new Vector3(w / 2 - 0.4f, h * (i + 0.5f) / 4f, d / 2 + 0.3f + (3 - i) * 0.25f), new Vector3(0.6f, h * (i + 1) / 4f, 0.25f), InteriorKit.Mat("#3a3a3e", 0.3f, 0.5f));
            return h + 1.45f;
        }

        // ------------------------------------------------------------------ pub

        float Bar(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d, h = 1.1f;
            var wood = InteriorKit.Finish("panelling", InteriorKit.C("#4a2a14"), InteriorKit.C("#2a1a0a"), 0.45f);
            var top = InteriorKit.Mat(InteriorKit.C("#3a1e0c"), 0.85f, 0.05f);
            var brass = InteriorKit.Mat(InteriorKit.C("#c9a227"), 0.85f, 1f);
            InteriorKit.BoxC(t, "bar front", new Vector3(0, (h - 0.06f) / 2, 0), new Vector3(w, h - 0.06f, d), wood);
            InteriorKit.BoxC(t, "bar top", new Vector3(0, h - 0.03f, 0.05f), new Vector3(w + 0.1f, 0.06f, d + 0.2f), top);
            InteriorKit.Cyl(t, "foot rail", new Vector3(-w / 2, 0.2f, d / 2 + 0.18f), 0.025f, w, brass, Vector3.right);
            // Beer pumps along the bar.
            for (float x = -w / 2 + 0.6f; x < w / 2 - 0.3f; x += 0.45f)
            {
                InteriorKit.Cyl(t, "pump", new Vector3(x, h, -0.05f), 0.035f, 0.22f, brass);
                InteriorKit.Cyl(t, "handle", new Vector3(x, h + 0.22f, -0.05f), 0.02f, 0.22f, InteriorKit.Mat("#1a0a04", 0.6f));
                InteriorKit.BoxC(t, "clip", new Vector3(x, h + 0.36f, -0.02f), new Vector3(0.06f, 0.07f, 0.01f), InteriorKit.Mat(new[] { "#c81010", "#e8c020", "#1f4fa8", "#2a8a3a" }[(int)((x + 10) * 3) % 4], 0.5f));
            }
            var glass = InteriorProps.Find(lib, "WineGlass");
            var beer = InteriorProps.Find(lib, "BeerBottle");
            if (glass != null) for (int i = 0; i < 3; i++) Item(t, glass, new Vector3(w / 2 - 0.3f - i * 0.15f, h, 0.15f), 0f, 0.17f, true);
            if (beer != null) Item(t, beer, new Vector3(-w / 2 + 0.25f, h, 0.18f), 0f, 0.24f, true);
            // Stools along the front.
            var stool = InteriorProps.Pick(lib, pc.hash, "BarStool");
            for (float x = -w / 2 + 0.7f; x < w / 2 - 0.4f; x += 1.1f)
                if (stool != null) Item(t, stool, new Vector3(x, 0, d / 2 + 0.45f), 0f, 0.77f, true);
                else InteriorKit.Cyl(t, "stool", new Vector3(x, 0, d / 2 + 0.45f), 0.18f, 0.75f, InteriorKit.Mat("#3a1e0c", 0.5f));
            // The back bar against the wall behind: shelves of optics and bottles over a mirror (LevelView.interior, pub).
            float toWall = pc.raw?["toWall"] != null ? (float)pc.raw["toWall"] : pc.p.z - back;
            if ((pc.dir.y > 0.5f || pc.raw?["toWall"] != null) && toWall > d / 2 + 0.6f)
            {
                float bz = -toWall + 0.2f;
                InteriorKit.BoxC(t, "back counter", new Vector3(0, 0.45f, bz + 0.1f), new Vector3(w, 0.9f, 0.45f), wood);
                InteriorKit.BoxC(t, "back top", new Vector3(0, 0.92f, bz + 0.1f), new Vector3(w + 0.04f, 0.04f, 0.5f), top);
                InteriorKit.BoxC(t, "mirror", new Vector3(0, 1.85f, bz - 0.1f), new Vector3(w - 0.4f, 0.9f, 0.02f), InteriorKit.Mat(InteriorKit.C("#a8b8c8"), 0.95f, 0.9f, null, InteriorKit.C("#4a3020") * 0.3f));
                var shelf = InteriorKit.Mat("#3a2010", 0.5f);
                foreach (var y in new[] { 1.5f, 2.05f })
                {
                    InteriorKit.BoxC(t, "optic shelf", new Vector3(0, y, bz - 0.0f), new Vector3(w - 0.3f, 0.04f, 0.26f), shelf);
                    GoodsRow(t, Bottles, -w / 2 + 0.3f, w / 2 - 0.3f, y + 0.02f, bz, 0.32f, pc.hash + (int)(y * 10));
                }
                GoodsRow(t, Bottles, -w / 2 + 0.3f, -0.4f, 0.94f, bz + 0.15f, 0.3f, pc.hash + 3);
                var fridge = InteriorProps.Find(lib, "BeverageCooler");
                if (fridge != null) Item(t, fridge, new Vector3(w / 2 - 0.5f, 0.0f, bz + 0.15f), 0f, 0.85f, true);
            }
            return h;
        }

        float Pool(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d, h = 0.8f;
            var wood = InteriorKit.Mat("#4a2a14", 0.5f);
            var felt = InteriorKit.Finish("carpet", InteriorKit.C("#1f6a3a"), InteriorKit.C("#1a5a30"), 0.05f);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                InteriorKit.BoxC(t, "leg", new Vector3(sx * (w / 2 - 0.25f), 0.33f, sz * (d / 2 - 0.2f)), new Vector3(0.16f, 0.66f, 0.16f), wood);
            InteriorKit.BoxC(t, "body", new Vector3(0, 0.71f, 0), new Vector3(w, 0.18f, d), wood);
            InteriorKit.BoxC(t, "bed", new Vector3(0, h, 0), new Vector3(w - 0.2f, 0.02f, d - 0.2f), felt);
            InteriorKit.BoxC(t, "cushion", new Vector3(0, h + 0.03f, d / 2 - 0.07f), new Vector3(w - 0.1f, 0.06f, 0.14f), wood);
            InteriorKit.BoxC(t, "cushion", new Vector3(0, h + 0.03f, -d / 2 + 0.07f), new Vector3(w - 0.1f, 0.06f, 0.14f), wood);
            InteriorKit.BoxC(t, "cushion", new Vector3(w / 2 - 0.07f, h + 0.03f, 0), new Vector3(0.14f, 0.06f, d - 0.1f), wood);
            InteriorKit.BoxC(t, "cushion", new Vector3(-w / 2 + 0.07f, h + 0.03f, 0), new Vector3(0.14f, 0.06f, d - 0.1f), wood);
            var black = InteriorKit.Mat("#050505", 0.2f);
            foreach (var px in new[] { -1f, 0f, 1f }) foreach (var pz in new[] { -1f, 1f })
                InteriorKit.Cyl(t, "pocket", new Vector3(px * (w / 2 - 0.12f), h + 0.005f, pz * (d / 2 - 0.12f)), 0.06f, 0.012f, black);
            string[] bc = { "#e8c020", "#c81010", "#e8c020", "#c81010", "#1a1a1a", "#e8c020", "#c81010" };
            for (int i = 0; i < bc.Length; i++)
                InteriorKit.Sphere(t, "ball", new Vector3(w * 0.22f + (i % 3) * 0.055f, h + 0.028f, -0.06f + (i / 3) * 0.055f + (i % 3) * 0.02f), Vector3.one * 0.052f, InteriorKit.Mat(bc[i], 0.85f));
            InteriorKit.Sphere(t, "cue ball", new Vector3(-w * 0.25f, h + 0.028f, 0), Vector3.one * 0.052f, InteriorKit.Mat("#f4f2ec", 0.85f));
            var cue = InteriorKit.Cyl(t, "cue", new Vector3(-w * 0.3f, h + 0.06f, d * 0.15f), 0.012f, 1.45f, InteriorKit.Mat("#c8a070", 0.5f), new Vector3(1f, 0.02f, 0.2f).normalized);
            InteriorKit.NoShadows(cue);
            // The light over the table.
            var shade = InteriorKit.Mat("#1f4a2a", 0.4f, 0.3f);
            InteriorKit.BoxC(t, "table light", new Vector3(0, H - 1.05f, 0), new Vector3(w * 0.7f, 0.15f, 0.35f), shade);
            InteriorKit.BoxC(t, "table light glow", new Vector3(0, H - 1.13f, 0), new Vector3(w * 0.68f, 0.01f, 0.3f), InteriorKit.Glow(InteriorKit.C("#fff0c8"), 2f));
            InteriorKit.Cyl(t, "chain", new Vector3(-w * 0.3f, H - 1.0f, 0), 0.008f, 1.0f, InteriorKit.Mat("#2a2a2a"));
            InteriorKit.Cyl(t, "chain", new Vector3(w * 0.3f, H - 1.0f, 0), 0.008f, 1.0f, InteriorKit.Mat("#2a2a2a"));
            return h + 0.06f;
        }

        float Slot(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Clamp(pc.w, 0.6f, 0.8f), d = Mathf.Clamp(pc.d, 0.5f, 0.7f);
            bool fruit = pc.p.kind == "fruit_machine";
            string[] accents = { "#c81010", "#1f4fa8", "#e8a020", "#7a2b8c", "#2a8a3a" };
            var accent = InteriorKit.C(accents[pc.hash % accents.Length]);
            var body = InteriorKit.Mat("#1a1a1e", 0.6f, 0.3f);
            InteriorKit.BoxC(t, "base", new Vector3(0, 0.45f, -0.05f), new Vector3(w, 0.9f, d - 0.1f), body);
            InteriorKit.BoxC(t, "deck", new Vector3(0, 0.92f, 0.05f), new Vector3(w, 0.06f, d), InteriorKit.Mat(accent, 0.6f, 0.4f));
            InteriorKit.BoxC(t, "cabinet", new Vector3(0, 1.3f, -0.12f), new Vector3(w, 0.8f, d - 0.24f), body);
            InteriorKit.BoxC(t, "screen", new Vector3(0, 1.25f, d / 2 - 0.235f), new Vector3(w - 0.12f, 0.5f, 0.01f), InteriorKit.Glow(fruit ? InteriorKit.C("#e8d070") : InteriorKit.C("#4a8ae8"), 1.1f));
            for (int i = 0; i < 3; i++) InteriorKit.BoxC(t, "reel", new Vector3(-0.18f + i * 0.18f, 1.25f, d / 2 - 0.228f), new Vector3(0.14f, 0.3f, 0.005f), InteriorKit.Mat("#f4f2ec", 0.6f));
            InteriorKit.BoxC(t, "topper", new Vector3(0, 1.82f, -0.12f), new Vector3(w, 0.24f, d - 0.24f), InteriorKit.Glow(accent, 1.4f));
            for (int i = 0; i < 4; i++) InteriorKit.BoxC(t, "button", new Vector3(-0.22f + i * 0.15f, 0.96f, 0.1f), new Vector3(0.08f, 0.03f, 0.06f), InteriorKit.Glow(InteriorKit.C(accents[(i + 1) % accents.Length]), 1.2f));
            InteriorKit.Text(t, fruit ? "FRUITS" : "JACKPOT", new Vector3(0, 1.82f, d / 2 - 0.235f), Vector3.forward, 0.12f, Color.white, w - 0.1f);
            return 1.95f;
        }

        float Jukebox(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Clamp(pc.w, 0.8f, 1.0f), d = Mathf.Clamp(pc.d, 0.5f, 0.65f);
            var wood = InteriorKit.Mat("#5a2a14", 0.7f);
            InteriorKit.BoxC(t, "body", new Vector3(0, 0.6f, 0), new Vector3(w, 1.2f, d), wood);
            var arch = InteriorKit.Cyl(t, "arch", new Vector3(0, 1.2f, -d / 2), w / 2, d, wood, Vector3.forward);
            arch.transform.localScale = new Vector3(w, d / 2, 0.6f);
            InteriorKit.BoxC(t, "glow left", new Vector3(-w / 2 + 0.05f, 0.75f, d / 2), new Vector3(0.06f, 1.2f, 0.04f), InteriorKit.Glow(InteriorKit.C("#ff6a2a"), 1.8f));
            InteriorKit.BoxC(t, "glow right", new Vector3(w / 2 - 0.05f, 0.75f, d / 2), new Vector3(0.06f, 1.2f, 0.04f), InteriorKit.Glow(InteriorKit.C("#ff6a2a"), 1.8f));
            InteriorKit.BoxC(t, "window", new Vector3(0, 1.1f, d / 2 + 0.005f), new Vector3(w - 0.25f, 0.35f, 0.01f), InteriorKit.Glow(InteriorKit.C("#ffd8a0"), 0.9f));
            InteriorKit.BoxC(t, "grille", new Vector3(0, 0.45f, d / 2 + 0.005f), new Vector3(w - 0.25f, 0.45f, 0.01f), InteriorKit.Mat("#c9a227", 0.7f, 1f));
            return 1.6f;
        }

        float Dj(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d;
            Counter(t, w, d, 1.05f, InteriorKit.Mat("#141416", 0.5f), InteriorKit.Mat("#1a1a1e", 0.7f, 0.4f));
            InteriorKit.BoxC(t, "led", new Vector3(0, 0.8f, d / 2 + 0.005f), new Vector3(w - 0.1f, 0.04f, 0.01f), InteriorKit.Glow(InteriorKit.C("#3ae8ff"), 2f));
            foreach (var sx in new[] { -0.45f, 0.45f })
            {
                InteriorKit.BoxC(t, "deck", new Vector3(sx, 1.08f, 0), new Vector3(0.45f, 0.05f, 0.36f), InteriorKit.Mat("#2a2a2e", 0.5f, 0.6f));
                InteriorKit.Cyl(t, "platter", new Vector3(sx, 1.105f, 0), 0.15f, 0.01f, InteriorKit.Mat("#0a0a0a", 0.8f));
            }
            InteriorKit.BoxC(t, "mixer", new Vector3(0, 1.09f, 0), new Vector3(0.3f, 0.07f, 0.36f), InteriorKit.Mat("#3a3a3e", 0.5f, 0.6f));
            foreach (var sx in new[] { -1f, 1f })
            {
                InteriorKit.BoxC(t, "speaker", new Vector3(sx * (w / 2 + 0.35f), 0.6f, 0), new Vector3(0.5f, 1.2f, 0.45f), InteriorKit.Mat("#141416", 0.3f));
                InteriorKit.Cyl(t, "cone", new Vector3(sx * (w / 2 + 0.35f), 0.45f, 0.225f), 0.17f, 0.01f, InteriorKit.Mat("#2a2a2e", 0.5f), Vector3.forward);
            }
            return 1.15f;
        }

        // ------------------------------------------------------------------ casino

        float Roulette(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d;
            var wood = InteriorKit.Mat("#4a2210", 0.6f);
            InteriorKit.BoxC(t, "pedestal", new Vector3(0, 0.38f, 0), new Vector3(w - 0.6f, 0.76f, d - 0.5f), wood);
            InteriorKit.BoxC(t, "rim", new Vector3(0, 0.82f, 0), new Vector3(w, 0.1f, d), wood);
            InteriorKit.BoxC(t, "felt", new Vector3(0, 0.875f, 0), new Vector3(w - 0.12f, 0.01f, d - 0.12f), InteriorKit.Finish("carpet", InteriorKit.C("#1a6a3a"), InteriorKit.C("#1a6a3a"), 0.05f));
            // The layout: a grid of red and black.
            for (int i = 0; i < 12; i++) for (int j = 0; j < 3; j++)
                InteriorKit.BoxC(t, "number", new Vector3(-0.05f + i * 0.08f, 0.882f, -0.12f + j * 0.12f), new Vector3(0.07f, 0.004f, 0.1f), InteriorKit.Mat(((i + j) & 1) == 0 ? "#b81818" : "#141414", 0.4f));
            float wx = -w / 2 + 0.45f;
            InteriorKit.Cyl(t, "bowl", new Vector3(wx, 0.87f, 0), 0.36f, 0.08f, wood);
            InteriorKit.Cyl(t, "wheel", new Vector3(wx, 0.95f, 0), 0.28f, 0.03f, InteriorKit.Mat("#141414", 0.6f));
            InteriorKit.Cyl(t, "turret", new Vector3(wx, 0.98f, 0), 0.05f, 0.08f, InteriorKit.Mat("#c9a227", 0.8f, 1f));
            return 1.0f;
        }

        float Blackjack(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d;
            var wood = InteriorKit.Mat("#4a2210", 0.6f);
            InteriorKit.BoxC(t, "pedestal", new Vector3(0, 0.38f, -0.1f), new Vector3(w * 0.5f, 0.76f, d * 0.4f), wood);
            var rim = InteriorKit.Cyl(t, "rim", new Vector3(0, 0.78f, 0), 0.5f, 0.1f, wood);
            rim.transform.localScale = new Vector3(w, 0.05f, d);
            var felt = InteriorKit.Cyl(t, "felt", new Vector3(0, 0.83f, 0), 0.5f, 0.02f, InteriorKit.Finish("carpet", InteriorKit.C("#1a6a3a"), InteriorKit.C("#1a6a3a"), 0.05f));
            felt.transform.localScale = new Vector3(w - 0.14f, 0.01f, d - 0.14f);
            InteriorKit.BoxC(t, "chip rack", new Vector3(0, 0.86f, -d / 2 + 0.2f), new Vector3(0.5f, 0.05f, 0.14f), InteriorKit.Mat("#2a2a2e", 0.5f, 0.6f));
            var chipCols = new[] { "#c81010", "#1f4fa8", "#2a8a3a", "#1a1a1a", "#e8e4dc" };
            for (int i = 0; i < 5; i++) InteriorKit.Cyl(t, "chips", new Vector3(-0.2f + i * 0.1f, 0.88f, -d / 2 + 0.2f), 0.02f, 0.05f, InteriorKit.Mat(chipCols[i], 0.5f));
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI * (0.15f + 0.7f * i / 4f);
                InteriorKit.BoxC(t, "card", new Vector3(Mathf.Cos(a) * w * 0.35f, 0.845f, Mathf.Sin(a) * d * 0.3f), new Vector3(0.06f, 0.003f, 0.09f), InteriorKit.Mat("#f4f2ec", 0.3f));
            }
            var stool = InteriorProps.Pick(lib, pc.hash, "BarStool", "Stool");
            if (stool != null) for (int i = 0; i < 3; i++)
                {
                    float a = Mathf.PI * (0.25f + 0.5f * i / 2f);
                    Item(t, stool, new Vector3(Mathf.Cos(a) * (w / 2 + 0.25f), 0, Mathf.Sin(a) * (d / 2 + 0.25f)), 0f, 0.7f, true);
                }
            return 0.9f;
        }

        float Cage(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d;
            Counter(t, w, d, 1.1f, InteriorKit.Mat("#2a0a0e", 0.5f), InteriorKit.Mat("#c9a227", 0.8f, 0.9f));
            var bar = InteriorKit.Mat("#c9a227", 0.8f, 1f);
            for (float x = -w / 2; x <= w / 2 + 0.01f; x += 0.12f) InteriorKit.Cyl(t, "bar", new Vector3(x, 1.1f, 0), 0.012f, 1.5f, bar);
            InteriorKit.BoxC(t, "rail", new Vector3(0, 2.6f, 0), new Vector3(w, 0.06f, 0.08f), bar);
            InteriorKit.BoxC(t, "back", new Vector3(0, 1.85f, -d / 2), new Vector3(w, 1.5f, 0.05f), InteriorKit.Mat("#1a0408", 0.5f));
            InteriorKit.Sign(t, "CASHIER", new Vector3(0, 2.85f, 0.05f), Vector3.forward, 1.6f, 0.3f, InteriorKit.C("#1a0408"), InteriorKit.C("#e8c040"), true);
            return 2.6f;
        }

        float Podium(PC pc)
        {
            var t = pc.t;
            float r = Mathf.Min(pc.w, pc.d) / 2;
            InteriorKit.Cyl(t, "turntable", Vector3.zero, r, 0.3f, InteriorKit.Mat("#e8e8ea", 0.8f, 0.2f));
            InteriorKit.Cyl(t, "glow", new Vector3(0, 0.29f, 0), r + 0.02f, 0.03f, InteriorKit.Glow(InteriorKit.C("#e8c040"), 1.6f));
            // The prize car, angled on its turntable.
            var e = InteriorProps.PickAny(lib, pc.hash, "Hatchback", "CompactSUV", "VintageSedan", "HatchbackCar");
            if (e != null)
            {
                var car = Item(t, e, new Vector3(0, 0.3f, 0), 30f, Mathf.Min(pc.w * 0.95f, 4.3f));
                if (car != null) foreach (var rr in car.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                InteriorBuilder.Used["prize_podium car"] = e.name;
            }
            InteriorKit.Sign(t, "WIN ME!", new Vector3(0, 2.3f, -0.4f), Vector3.forward, 1.4f, 0.35f, InteriorKit.C("#7a0a14"), InteriorKit.C("#ffe060"), true);
            return 1.8f;
        }

        // ------------------------------------------------------------------ showrooms

        float Vehicle(PC pc, float baseY)
        {
            var t = pc.t;
            string id = pc.p.item ?? "";
            bool plinth = pc.raw?["plinth"] != null && (bool)pc.raw["plinth"];
            float y = plinth ? 0.12f : 0f;
            string[] names;
            if (id.StartsWith("b"))
            {
                if (id.Contains("escooter")) names = id.Contains("standup") ? new[] { "KickScooter", "Scooter" } : new[] { "Scooter", "KickScooter" };
                else if (id.Contains("_mx") || id.Contains("supermoto") || id.Contains("sportbike") || id.Contains("cruiser")) names = new[] { "DirtBike", "Scooter" };
                else if (id.Contains("moped")) names = new[] { "Scooter", "DirtBike" };
                else if (id.Contains("mtb")) names = new[] { "MountainBike", "Bicycle" };
                else names = new[] { "Bicycle", "MountainBike" };
            }
            else names = new[] { "Hatchback", "CompactSUV", "VintageSedan", "HatchbackCar" };
            var e = InteriorProps.PickAny(lib, pc.hash, names);
            if (e == null)
            {
                InteriorKit.BoxC(t, "vehicle", new Vector3(0, y + 0.6f, 0), new Vector3(pc.w * 0.95f, 1.2f, pc.d * 0.9f), InteriorKit.Mat(pc.p.colour ?? "#7a1414", 0.7f, 0.4f));
                InteriorBuilder.Missing["vehicle:" + id] = 1;
                return y + 1.2f;
            }
            InteriorBuilder.Used["vehicle:" + id] = e.name;
            float h = PlaceModel(e, pc, InteriorProps.Mount.Floor, y, -1f, 0f, false);
            // The bike shop's stands under the bikes.
            if (theme == "bike_shop" && pc.p.z < 0)
            {
                var rack = InteriorProps.Find(lib, "BicycleRack");
                if (rack == null) InteriorKit.BoxC(t, "stand", new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.3f, 0.5f), InteriorKit.Mat("#2a2a2e", 0.4f, 0.8f));
            }
            return h;
        }

        // ------------------------------------------------------------------ shop fittings

        float Shelving(PC pc, float h, bool racking)
        {
            var t = pc.t;
            float w = pc.w, d = Mathf.Max(pc.d, 0.4f);
            // Away from every wall it's an island gondola: stocked both sides, the spine down its middle.
            bool island = house != null ? pc.raw?["island"] != null : !racking && pc.p.z - back > 1.2f && front - pc.p.z > 1.3f && pc.p.x - minX > 1.0f && maxX - pc.p.x > 1.0f;
            if (island) d = Mathf.Max(d, 0.8f);
            bool wood = theme == "pawn" || theme == "pub" || theme == "furniture_store";
            var frame = racking ? InteriorKit.Mat("#2a4a9a", 0.4f, 0.6f) : wood ? InteriorKit.Mat("#4a3420", 0.35f) : InteriorKit.Mat("#e8e8e8", 0.5f, 0.4f);
            var board = racking ? InteriorKit.Finish("boards", InteriorKit.C("#b89868"), InteriorKit.C("#6a5038"), 0.2f) : wood ? InteriorKit.Mat("#5a4028", 0.4f) : InteriorKit.Mat("#f4f4f4", 0.5f, 0.2f);
            if (island) h = Mathf.Min(h, 1.6f);
            if (!racking) InteriorKit.BoxC(t, "back", new Vector3(0, h / 2, island ? 0 : -d / 2 + 0.01f), new Vector3(w, h, 0.02f), frame);
            foreach (var sx in new[] { -1f, 1f })
            {
                if (racking)
                {
                    InteriorKit.BoxC(t, "upright", new Vector3(sx * (w / 2 - 0.03f), h / 2, d / 2 - 0.03f), new Vector3(0.06f, h, 0.06f), frame);
                    InteriorKit.BoxC(t, "upright", new Vector3(sx * (w / 2 - 0.03f), h / 2, -d / 2 + 0.03f), new Vector3(0.06f, h, 0.06f), frame);
                }
                else InteriorKit.BoxC(t, "side", new Vector3(sx * (w / 2 - 0.015f), h / 2, 0), new Vector3(0.03f, h, d), frame);
            }
            int levels = racking ? 3 : island ? 3 : 4;
            var goods = racking ? Boxes : ShelfGoods(pc.p.kind);
            float step = (h - 0.12f) / levels;
            float half = island ? d / 4 : 0f;
            for (int i = 0; i <= levels; i++)
            {
                float y = 0.1f + i * step;
                if (racking && i > 0) InteriorKit.BoxC(t, "beam", new Vector3(0, y - 0.05f, d / 2 - 0.03f), new Vector3(w, 0.08f, 0.04f), InteriorKit.Mat("#e86a10", 0.4f, 0.4f));
                InteriorKit.BoxC(t, "shelf", new Vector3(0, y, 0), new Vector3(w - 0.04f, 0.025f, d - 0.03f), board);
                if (i >= levels) continue;
                GoodsRow(t, goods, -w / 2 + 0.06f, w / 2 - 0.06f, y + 0.0125f, half, step - 0.06f, pc.hash + i * 3);
                if (island) GoodsRow(t, goods, -w / 2 + 0.06f, w / 2 - 0.06f, y + 0.0125f, -half, step - 0.06f, pc.hash + i * 3 + 1, 180f);
            }
            // Price strips on the shelf edges (shops).
            if (!racking && theme != "pawn")
                for (int i = 0; i < levels; i++)
                    foreach (var side in island ? new[] { 1f, -1f } : new[] { 1f })
                        InteriorKit.BoxC(t, "price strip", new Vector3(0, 0.08f + i * step, side * (d / 2 - 0.01f)), new Vector3(w - 0.04f, 0.035f, 0.005f), InteriorKit.Mat(L.id == "clothes_shop" ? "#1a1a1a" : theme == "grow_shop" ? "#2a8a3a" : "#e8c020", 0.4f));
            return h;
        }

        float Rail(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 1.0f), d = Mathf.Max(pc.d, 0.5f), h = 1.45f;
            var chrome = InteriorKit.Mat("#d8d8dc", 0.9f, 1f);
            foreach (var sx in new[] { -1f, 1f })
            {
                InteriorKit.Cyl(t, "upright", new Vector3(sx * w / 2, 0, 0), 0.016f, h, chrome);
                InteriorKit.BoxC(t, "foot", new Vector3(sx * w / 2, 0.015f, 0), new Vector3(0.05f, 0.03f, d), chrome);
            }
            InteriorKit.Cyl(t, "rail", new Vector3(-w / 2, h, 0), 0.014f, w, chrome, Vector3.right);
            // Garments hung side-on, as a shop hangs them; each rail its own two lines.
            HGAssetLibrary.Entry a = null, b = null;
            for (int k = 0; k < Hanging.Length && (a == null || b == null); k++)
            {
                var e = GoodEntry(Hanging[(pc.hash + k) % Hanging.Length].name, pc.hash);
                if (e == null) continue;
                if (a == null) a = e; else if (e != a) b = e;
            }
            float spacing = 0.16f;
            int n = Mathf.FloorToInt((w - 0.2f) / spacing);
            var cols = new[] { "#1a1a1a", "#e8e4dc", "#7a1414", "#1f2a44", "#3a5a3a", "#8a8478" };
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2 + 0.1f + spacing * (i + 0.5f);
                InteriorKit.BoxC(t, "hanger", new Vector3(x, h - 0.04f, 0), new Vector3(0.01f, 0.05f, 0.4f), InteriorKit.Mat("#2a2a2a", 0.4f));
                var e = (i / 3) % 2 == 0 ? a : (b ?? a);
                if (e != null)
                {
                    float big = e.size.y;
                    if (big < 0.001f) continue;
                    float gh = 0.75f;
                    float s = gh / big;
                    var go = HGAssetLibrary.Spawn(e, t, Vector3.zero, Quaternion.identity, s);
                    go.transform.localPosition = new Vector3(x, h - 0.06f - gh, 0);
                    go.transform.localRotation = Quaternion.Euler(0, 90f, 0);
                    InteriorKit.NoShadows(go);
                }
                else InteriorKit.BoxC(t, "garment", new Vector3(x, h - 0.45f, 0), new Vector3(0.05f, 0.75f, 0.48f), InteriorKit.Finish("carpet", InteriorKit.C(cols[(i / 3 + pc.hash) % cols.Length]), Color.black, 0.05f));
            }
            return h;
        }

        float Cabinet(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = Mathf.Max(pc.d, 0.45f), h = 1.95f;
            bool lux = theme == "jeweller";
            var body = InteriorKit.Mat(lux ? "#141418" : "#3a2a1a", 0.6f, lux ? 0.3f : 0f);
            var metal = InteriorKit.Mat(lux ? "#c9a227" : "#8a8a8e", 0.8f, 1f);
            InteriorKit.BoxC(t, "plinth", new Vector3(0, 0.18f, 0), new Vector3(w, 0.36f, d), body);
            InteriorKit.BoxC(t, "top", new Vector3(0, h - 0.06f, 0), new Vector3(w, 0.12f, d), body);
            InteriorKit.BoxC(t, "back", new Vector3(0, 1.1f, -d / 2 + 0.015f), new Vector3(w, 1.5f, 0.03f), lux ? InteriorKit.Finish("carpet", InteriorKit.C("#1a1a3a"), InteriorKit.C("#1a1a3a"), 0.05f) : body);
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                InteriorKit.BoxC(t, "post", new Vector3(sx * (w / 2 - 0.015f), 1.1f, sz * (d / 2 - 0.015f)), new Vector3(0.03f, 1.5f, 0.03f), metal);
            InteriorKit.BoxC(t, "glass front", new Vector3(0, 1.1f, d / 2 - 0.01f), new Vector3(w - 0.03f, 1.48f, 0.01f), InteriorKit.Glass());
            InteriorKit.BoxC(t, "glass side", new Vector3(-w / 2 + 0.01f, 1.1f, 0), new Vector3(0.01f, 1.48f, d - 0.03f), InteriorKit.Glass());
            InteriorKit.BoxC(t, "glass side", new Vector3(w / 2 - 0.01f, 1.1f, 0), new Vector3(0.01f, 1.48f, d - 0.03f), InteriorKit.Glass());
            InteriorKit.BoxC(t, "light", new Vector3(0, h - 0.125f, 0), new Vector3(w - 0.1f, 0.01f, d * 0.5f), InteriorKit.Glow(InteriorKit.C("#fff4e0"), 1.6f));
            var goods = ShelfGoods("display_cabinet");
            float[] ys = { 0.36f, 0.85f, 1.35f };
            for (int i = 0; i < ys.Length; i++)
            {
                if (i > 0) InteriorKit.BoxC(t, "glass shelf", new Vector3(0, ys[i], 0), new Vector3(w - 0.06f, 0.012f, d - 0.06f), InteriorKit.Glass(0.35f));
                GoodsRow(t, goods, -w / 2 + 0.08f, w / 2 - 0.08f, ys[i] + 0.006f, 0f, 0.42f, pc.hash + i * 5);
            }
            return h;
        }

        float GlassCounter(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = Mathf.Max(pc.d, 0.5f), h = 1.0f;
            bool lux = theme == "jeweller";
            var body = InteriorKit.Mat(lux ? "#141418" : "#2a2a2e", 0.6f, 0.3f);
            var metal = InteriorKit.Mat(lux ? "#c9a227" : "#a8a8ac", 0.8f, 1f);
            InteriorKit.BoxC(t, "base", new Vector3(0, 0.17f, 0), new Vector3(w, 0.34f, d), body);
            InteriorKit.BoxC(t, "deck", new Vector3(0, 0.35f, 0), new Vector3(w - 0.04f, 0.02f, d - 0.04f), lux ? InteriorKit.Finish("carpet", InteriorKit.C("#1a1a3a"), InteriorKit.C("#1a1a3a"), 0.05f) : InteriorKit.Mat("#e8e4dc", 0.4f));
            InteriorKit.BoxC(t, "glass", new Vector3(0, 0.66f, 0), new Vector3(w - 0.02f, 0.6f, d - 0.02f), InteriorKit.Glass());
            InteriorKit.BoxC(t, "glass top", new Vector3(0, h - 0.02f, 0), new Vector3(w, 0.02f, d), InteriorKit.Glass(0.3f));
            foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                InteriorKit.BoxC(t, "edge", new Vector3(sx * (w / 2 - 0.01f), 0.67f, sz * (d / 2 - 0.01f)), new Vector3(0.02f, 0.66f, 0.02f), metal);
            InteriorKit.BoxC(t, "strip light", new Vector3(0, 0.95f, -d / 2 + 0.06f), new Vector3(w - 0.1f, 0.01f, 0.03f), InteriorKit.Glow(InteriorKit.C("#fff4e0"), 1.6f));
            GoodsRow(t, ShelfGoods("glass_counter"), -w / 2 + 0.1f, w / 2 - 0.1f, 0.36f, 0f, 0.3f, pc.hash);
            return h;
        }

        float Booth(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 1.1f), d = Mathf.Max(pc.d, 1.1f), h = 2.2f;
            var panel = InteriorKit.Mat("#e8e4dc", 0.4f);
            InteriorKit.BoxC(t, "back", new Vector3(0, h / 2, -d / 2), new Vector3(w, h, 0.05f), panel);
            InteriorKit.BoxC(t, "side", new Vector3(-w / 2, h / 2, 0), new Vector3(0.05f, h, d), panel);
            InteriorKit.BoxC(t, "side", new Vector3(w / 2, h / 2, 0), new Vector3(0.05f, h, d), panel);
            InteriorKit.Cyl(t, "curtain rail", new Vector3(-w / 2, h - 0.05f, d / 2), 0.012f, w, InteriorKit.Mat("#c8c8cc", 0.8f, 1f), Vector3.right);
            InteriorKit.BoxC(t, "curtain", new Vector3(-w / 4, (h - 0.05f) / 2 + 0.05f, d / 2), new Vector3(w / 2, h - 0.2f, 0.04f), InteriorKit.Finish("carpet", InteriorKit.C("#1a1a1a"), Color.black, 0.05f));
            InteriorKit.BoxC(t, "mirror", new Vector3(0, 1.2f, -d / 2 + 0.03f), new Vector3(0.5f, 1.3f, 0.01f), InteriorKit.Mirror());
            InteriorKit.BoxC(t, "seat", new Vector3(w / 2 - 0.2f, 0.45f, 0), new Vector3(0.35f, 0.05f, 0.5f), InteriorKit.Mat("#5a3a22", 0.4f));
            return h;
        }

        float BarberStation(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = Mathf.Max(pc.d, 0.36f), h = 0.85f;
            Counter(t, w, d, h, InteriorKit.Mat(theme == "shop" && L.id == "tattoo_studio" ? "#1a1a1a" : "#2a2420", 0.5f), InteriorKit.Mat("#e8e4dc", 0.7f));
            GoodsRow(t, Salon, -w / 2 + 0.1f, w / 2 - 0.1f, h, -0.02f, 0.22f, pc.hash);
            // A drawer front or two and a hair dryer hook.
            InteriorKit.BoxC(t, "drawer", new Vector3(0, h - 0.18f, d / 2 + 0.003f), new Vector3(w - 0.1f, 0.2f, 0.005f), InteriorKit.Mat("#3a3430", 0.5f));
            return h;
        }

        float Pole(PC pc)
        {
            var t = pc.t;
            float y0 = pc.wallY >= 0 ? (pc.wallYIsBase ? pc.wallY : pc.wallY - 0.45f) : 1.4f;
            float z = -pc.d / 2 + 0.1f;
            var chrome = InteriorKit.Mat("#d8d8dc", 0.9f, 1f);
            InteriorKit.Sphere(t, "cap", new Vector3(0, y0 + 0.95f, z), Vector3.one * 0.12f, chrome);
            for (int i = 0; i < 9; i++)
                InteriorKit.Cyl(t, "stripe", new Vector3(0, y0 + i * 0.1f, z), 0.07f, 0.1f, InteriorKit.Glow(InteriorKit.C(i % 3 == 0 ? "#c81010" : i % 3 == 1 ? "#f4f2ec" : "#1f4fa8"), 0.6f));
            InteriorKit.Sphere(t, "base", new Vector3(0, y0, z), Vector3.one * 0.12f, chrome);
            InteriorKit.BoxC(t, "bracket", new Vector3(0, y0 + 0.45f, z - 0.07f), new Vector3(0.04f, 0.04f, 0.1f), chrome);
            return 0f;
        }

        float Flash(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 1.0f), z = -pc.d / 2 + 0.02f;
            var e = InteriorProps.Find(lib, "FramedTattooFlashSet");
            if (e != null && e.size.x > 0.01f)
            {
                // The flash set, repeated along the wall.
                float s = 0.9f / Mathf.Max(0.01f, e.size.y);
                float fw = e.size.x * s;
                int n = Mathf.Max(1, Mathf.FloorToInt(w / (fw + 0.1f)));
                for (int i = 0; i < n; i++)
                {
                    var go = HGAssetLibrary.Spawn(e, t, Vector3.zero, Quaternion.identity, s);
                    go.transform.localPosition = new Vector3(-w / 2 + (w / n) * (i + 0.5f), 1.25f, z + e.size.z * s / 2);
                    go.transform.localRotation = Quaternion.identity;
                }
                InteriorBuilder.Used["flash_wall"] = e.name;
                return 0f;
            }
            InteriorBuilder.Missing["flash_wall (built)"] = 1;
            var cols = new[] { "#c81010", "#2a8a3a", "#1f4fa8", "#e8a020", "#7a2b8c", "#1a1a1a" };
            for (int i = 0; i < 8; i++)
            {
                float x = -w / 2 + 0.2f + (i % 4) * (w - 0.4f) / 3f;
                float y = 1.95f - (i / 4) * 0.62f;
                InteriorKit.BoxC(t, "frame", new Vector3(x, y, z), new Vector3(0.5f, 0.55f, 0.03f), InteriorKit.Mat("#1a1a1a", 0.5f));
                InteriorKit.BoxC(t, "sheet", new Vector3(x, y, z + 0.016f), new Vector3(0.42f, 0.47f, 0.004f), InteriorKit.Mat("#f0e8d4", 0.2f));
                InteriorKit.Sphere(t, "design", new Vector3(x, y, z + 0.02f), new Vector3(0.22f, 0.25f, 0.005f), InteriorKit.Mat(cols[(i + pc.hash) % cols.Length], 0.3f));
            }
            return 0f;
        }

        float AgentWindow(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 1.6f);
            var wire = InteriorKit.Mat("#c8c8cc", 0.8f, 1f);
            InteriorKit.Cyl(t, "wire", new Vector3(-w / 2 + 0.2f, 0, 0), 0.004f, 2.4f, wire);
            InteriorKit.Cyl(t, "wire", new Vector3(w / 2 - 0.2f, 0, 0), 0.004f, 2.4f, wire);
            string[] prices = { "£185,000", "£92,500", "£240,000", "£650 pcm", "£135,000", "£875 pcm" };
            for (int i = 0; i < 6; i++)
            {
                float x = -w / 4 + (i % 2) * w / 2;
                float y = 1.95f - (i / 2) * 0.62f;
                var card = new GameObject("listing").transform;
                card.SetParent(t, false);
                card.localPosition = new Vector3(x, y, 0);
                InteriorKit.BoxC(card, "card", Vector3.zero, new Vector3(0.6f, 0.52f, 0.02f), InteriorKit.Glow(InteriorKit.C("#f4f2ec"), 0.35f));
                InteriorKit.BoxC(card, "photo", new Vector3(0, 0.07f, 0.012f), new Vector3(0.5f, 0.28f, 0.004f), InteriorKit.Mat(new[] { "#8a6a4a", "#9aa8b8", "#7a8a6a" }[i % 3], 0.3f));
                InteriorKit.Text(card, prices[(i + pc.hash) % prices.Length], new Vector3(0, -0.16f, 0.015f), Vector3.forward, 0.08f, InteriorKit.C("#1a3a6a"), 0.5f);
            }
            return 2.4f;
        }

        float Neon(PC pc)
        {
            var t = pc.t;
            float y = pc.wallY >= 0 ? pc.wallY : 2.0f;
            float z = -pc.d / 2 + 0.03f;
            var col = InteriorKit.C(pc.p.colour ?? "#ff3a8a");
            string text = !string.IsNullOrEmpty(pc.p.label) ? pc.p.label : theme == "pub" ? "POOL" : theme == "furniture_store" ? "HOME" : "KNOCKOUT";
            InteriorKit.BoxC(t, "backing", new Vector3(0, y, z), new Vector3(Mathf.Max(pc.w, 1.0f), 0.36f, 0.015f), InteriorKit.Mat(InteriorKit.C("#101014"), 0.9f, 0f, null, null, 0.6f));
            var tx = InteriorKit.Text(t, text, new Vector3(0, y, z + 0.02f), Vector3.forward, 0.26f, Color.Lerp(col, Color.white, 0.25f), Mathf.Max(pc.w, 1.0f) * 0.95f);
            InteriorKit.BoxC(t, "tube", new Vector3(0, y - 0.17f, z + 0.02f), new Vector3(Mathf.Max(pc.w, 1.0f) * 0.9f, 0.015f, 0.015f), InteriorKit.Glow(col, 3f));
            _ = tx;
            return 0f;
        }

        float Dartboard(PC pc)
        {
            var t = pc.t;
            float y = pc.wallY >= 0 ? (pc.wallYIsBase ? pc.wallY + 0.4f : pc.wallY) : 1.73f;
            if (y < 1.2f) y = 1.73f;
            float z = -pc.d / 2 + 0.02f;
            InteriorKit.BoxC(t, "cabinet", new Vector3(0, y, z), new Vector3(0.68f, 0.78f, 0.04f), InteriorKit.Mat("#3a2010", 0.5f));
            InteriorKit.Cyl(t, "board", new Vector3(0, y, z + 0.02f), 0.23f, 0.03f, InteriorKit.Mat("#141414", 0.3f), Vector3.forward);
            InteriorKit.Cyl(t, "ring", new Vector3(0, y, z + 0.05f), 0.17f, 0.004f, InteriorKit.Mat("#b81818", 0.4f), Vector3.forward);
            InteriorKit.Cyl(t, "ring", new Vector3(0, y, z + 0.054f), 0.15f, 0.004f, InteriorKit.Mat("#e8d8b0", 0.3f), Vector3.forward);
            InteriorKit.Cyl(t, "ring", new Vector3(0, y, z + 0.058f), 0.07f, 0.004f, InteriorKit.Mat("#1a6a3a", 0.4f), Vector3.forward);
            InteriorKit.Cyl(t, "bull", new Vector3(0, y, z + 0.062f), 0.015f, 0.004f, InteriorKit.Mat("#b81818", 0.4f), Vector3.forward);
            // The oche on the floor.
            InteriorKit.BoxC(t, "oche", new Vector3(0, 0.004f, z + 2.37f), new Vector3(0.6f, 0.008f, 0.04f), InteriorKit.Mat("#c9a227", 0.6f, 0.8f));
            return 0f;
        }

        float Kegs(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 0.9f), d = Mathf.Max(pc.d, 0.5f);
            var steel = InteriorKit.Mat("#b8bcc0", 0.75f, 1f);
            InteriorKit.BoxC(t, "rack", new Vector3(0, 0.06f, 0), new Vector3(w, 0.12f, d), InteriorKit.Mat("#3a3a3e", 0.4f, 0.6f));
            int n = Mathf.Max(1, Mathf.FloorToInt(w / 0.42f));
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2 + w / n * (i + 0.5f);
                InteriorKit.Cyl(t, "keg", new Vector3(x, 0.12f, 0), 0.19f, 0.58f, steel);
                InteriorKit.Cyl(t, "coupler", new Vector3(x, 0.7f, 0), 0.04f, 0.08f, InteriorKit.Mat("#1a1a1a", 0.5f));
                InteriorKit.Cyl(t, "line", new Vector3(x, 0.78f, 0), 0.008f, H - 0.9f, InteriorKit.Mat("#e8e4dc", 0.4f));
            }
            return 0.8f;
        }

        float Mirror(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 0.8f);
            float y0 = pc.wallY >= 0 ? pc.wallY : 0.2f;
            float h = Mathf.Min(pc.spec != null && pc.spec.h > 0 ? pc.spec.h : 2.0f, H - 0.3f - y0);
            if (y0 > 0.3f) h = Mathf.Min(h, 1.3f);
            float z = -pc.d / 2 + 0.02f;
            InteriorKit.BoxC(t, "frame", new Vector3(0, y0 + h / 2, z), new Vector3(w + 0.06f, h + 0.06f, 0.03f), InteriorKit.Mat("#2a2a2e", 0.5f, 0.6f));
            InteriorKit.BoxC(t, "glass", new Vector3(0, y0 + h / 2, z + 0.017f), new Vector3(w, h, 0.005f), InteriorKit.Mirror());
            return 0f;
        }

        float Arcade(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Clamp(pc.w, 0.6f, 0.75f), d = Mathf.Clamp(pc.d, 0.6f, 0.85f);
            var body = InteriorKit.Mat("#1a1a3a", 0.5f);
            InteriorKit.BoxC(t, "body", new Vector3(0, 0.8f, -0.1f), new Vector3(w, 1.6f, d - 0.2f), body);
            InteriorKit.BoxC(t, "panel", new Vector3(0, 0.95f, d / 2 - 0.15f), new Vector3(w, 0.08f, 0.3f), InteriorKit.Mat("#c81010", 0.5f));
            InteriorKit.BoxC(t, "screen", new Vector3(0, 1.3f, d / 2 - 0.3f), new Vector3(w - 0.12f, 0.45f, 0.01f), InteriorKit.Glow(InteriorKit.C("#4ae878"), 1.2f));
            InteriorKit.BoxC(t, "marquee", new Vector3(0, 1.62f, d / 2 - 0.3f), new Vector3(w, 0.16f, 0.02f), InteriorKit.Glow(InteriorKit.C("#ffb03a"), 1.6f));
            return 1.7f;
        }

        // ------------------------------------------------------------------ the police station

        float Cell(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d, h = Mathf.Min(2.9f, H - 0.05f);
            var wall = InteriorKit.Finish("paint", InteriorKit.C("#c8c8c0"), Color.gray, 0.15f);
            InteriorKit.BoxC(t, "cell back", new Vector3(0, h / 2, -d / 2 + 0.06f), new Vector3(w, h, 0.12f), wall);
            InteriorKit.BoxC(t, "cell side", new Vector3(-w / 2 + 0.06f, h / 2, 0), new Vector3(0.12f, h, d), wall);
            InteriorKit.BoxC(t, "cell side", new Vector3(w / 2 - 0.06f, h / 2, 0), new Vector3(0.12f, h, d), wall);
            var bars = InteriorKit.Mat("#3a3c40", 0.6f, 0.9f);
            for (float x = -w / 2 + 0.15f; x < w / 2 - 0.1f; x += 0.13f) InteriorKit.Cyl(t, "bar", new Vector3(x, 0, d / 2), 0.014f, h, bars);
            InteriorKit.BoxC(t, "bar rail", new Vector3(0, 1.1f, d / 2), new Vector3(w, 0.05f, 0.05f), bars);
            InteriorKit.BoxC(t, "bar rail", new Vector3(0, h - 0.05f, d / 2), new Vector3(w, 0.1f, 0.08f), bars);
            InteriorKit.BoxC(t, "cell bench", new Vector3(0, 0.25f, -d / 2 + 0.45f), new Vector3(w - 0.4f, 0.5f, 0.7f), InteriorKit.Mat("#8a8c88", 0.2f));
            InteriorKit.BoxC(t, "mattress", new Vector3(0, 0.53f, -d / 2 + 0.45f), new Vector3(Mathf.Min(1.9f, w - 0.5f), 0.06f, 0.6f), InteriorKit.Mat("#1f2a44", 0.2f));
            var toilet = InteriorProps.Find(lib, "Toilet");
            if (toilet != null) Item(t, toilet, new Vector3(w / 2 - 0.45f, 0, 0.2f), -90f, 0.75f, true);
            return h;
        }

        float Interview(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d, h = Mathf.Min(2.9f, H - 0.05f);
            var wall = InteriorKit.Finish("paint", InteriorKit.C("#8a9aa8"), Color.gray, 0.15f);
            InteriorKit.BoxC(t, "room back", new Vector3(0, h / 2, -d / 2 + 0.06f), new Vector3(w, h, 0.12f), wall);
            InteriorKit.BoxC(t, "room side", new Vector3(-w / 2 + 0.06f, h / 2, 0), new Vector3(0.12f, h, d), wall);
            InteriorKit.BoxC(t, "room side", new Vector3(w / 2 - 0.06f, h / 2, 0), new Vector3(0.12f, h, d), wall);
            // Front: a wall with a one-way window and a door.
            InteriorKit.BoxC(t, "front low", new Vector3(-0.5f, 0.5f, d / 2 - 0.06f), new Vector3(w - 1.0f, 1.0f, 0.12f), wall);
            InteriorKit.BoxC(t, "one-way glass", new Vector3(-0.5f, 1.65f, d / 2 - 0.06f), new Vector3(w - 1.0f, 1.3f, 0.04f), InteriorKit.Mat(InteriorKit.C("#3a4048"), 0.95f, 0.8f));
            InteriorKit.BoxC(t, "front high", new Vector3(-0.5f, (2.3f + h) / 2, d / 2 - 0.06f), new Vector3(w - 1.0f, h - 2.3f, 0.12f), wall);
            InteriorKit.BoxC(t, "door", new Vector3(w / 2 - 0.5f, 1.05f, d / 2 - 0.06f), new Vector3(0.9f, 2.1f, 0.05f), InteriorKit.Mat("#4a5a6a", 0.4f));
            InteriorKit.BoxC(t, "over door", new Vector3(w / 2 - 0.5f, (2.1f + h) / 2, d / 2 - 0.06f), new Vector3(1.0f, h - 2.1f, 0.12f), wall);
            Desk(t, 1.4f, 0.8f, 0.75f, "#8a8c88");
            var chair = InteriorProps.Pick(lib, pc.hash, "PlasticChair", "FoldingChair", "Chair");
            if (chair != null) { Item(t, chair, new Vector3(0, 0, 0.75f), 180f, 0.85f, true); Item(t, chair, new Vector3(0, 0, -0.75f), 0f, 0.85f, true); }
            var phone = InteriorProps.Find(lib, "DeskTelephone");
            if (phone != null) Item(t, phone, new Vector3(0.45f, 0.75f, 0), 0f, 0.2f);
            InteriorKit.Sign(t, "INTERVIEW 1", new Vector3(w / 2 - 0.5f, 2.2f, d / 2 + 0.01f), Vector3.forward, 0.7f, 0.12f, InteriorKit.C("#16243f"), Color.white);
            return h;
        }

        float Lockers(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = Mathf.Max(pc.d, 0.4f), h = 2.0f;
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.4f));
            float lw = w / n;
            for (int i = 0; i < n; i++)
            {
                float x = -w / 2 + lw * (i + 0.5f);
                InteriorKit.BoxC(t, "locker", new Vector3(x, h / 2, 0), new Vector3(lw - 0.01f, h, d), InteriorKit.Mat(i % 2 == 0 ? "#3a5a7a" : "#3a5a74", 0.45f, 0.6f));
                InteriorKit.BoxC(t, "vent", new Vector3(x, h - 0.25f, d / 2 + 0.002f), new Vector3(lw * 0.5f, 0.12f, 0.004f), InteriorKit.Mat("#1a2a3a", 0.3f));
                InteriorKit.BoxC(t, "handle", new Vector3(x + lw * 0.3f, 1.05f, d / 2 + 0.01f), new Vector3(0.02f, 0.12f, 0.02f), InteriorKit.Mat("#c8c8cc", 0.8f, 1f));
            }
            return h;
        }

        float Filing(PC pc)
        {
            var t = pc.t;
            float w = Mathf.Max(pc.w, 0.45f), d = Mathf.Max(pc.d, 0.6f), h = 1.35f;
            InteriorKit.BoxC(t, "cabinet", new Vector3(0, h / 2, 0), new Vector3(w, h, d), InteriorKit.Mat("#8a8c88", 0.4f, 0.6f));
            for (int i = 0; i < 4; i++)
            {
                float y = 0.17f + i * 0.33f;
                InteriorKit.BoxC(t, "drawer", new Vector3(0, y, d / 2 + 0.003f), new Vector3(w - 0.06f, 0.3f, 0.006f), InteriorKit.Mat("#9a9c98", 0.4f, 0.6f));
                InteriorKit.BoxC(t, "pull", new Vector3(0, y + 0.06f, d / 2 + 0.015f), new Vector3(0.14f, 0.025f, 0.02f), InteriorKit.Mat("#c8c8cc", 0.8f, 1f));
            }
            return h;
        }

        // ------------------------------------------------------------------ gyms

        float Mat(PC pc, string colour, string border)
        {
            var t = pc.t;
            InteriorKit.BoxC(t, "mat", new Vector3(0, 0.015f, 0), new Vector3(pc.w, 0.03f, pc.d), InteriorKit.Finish("resin", InteriorKit.C(colour), Color.black, 0.15f));
            if (border != null)
            {
                var b = InteriorKit.Mat(border, 0.2f);
                InteriorKit.BoxC(t, "border", new Vector3(0, 0.032f, pc.d / 2 - 0.1f), new Vector3(pc.w, 0.005f, 0.2f), b);
                InteriorKit.BoxC(t, "border", new Vector3(0, 0.032f, -pc.d / 2 + 0.1f), new Vector3(pc.w, 0.005f, 0.2f), b);
                InteriorKit.BoxC(t, "border", new Vector3(pc.w / 2 - 0.1f, 0.032f, 0), new Vector3(0.2f, 0.005f, pc.d), b);
                InteriorKit.BoxC(t, "border", new Vector3(-pc.w / 2 + 0.1f, 0.032f, 0), new Vector3(0.2f, 0.005f, pc.d), b);
            }
            InteriorKit.NoShadows(t.gameObject);
            return 0.03f;
        }

        float Dojo(PC pc)
        {
            var t = pc.t;
            Mat(pc, "#c81010", null);
            // Tatami: 0.9 × 1.8 mats in a running bond, inside a red border.
            float w = pc.w - 0.5f, d = pc.d - 0.5f;
            var a = InteriorKit.Finish("carpet", InteriorKit.C("#d8c890"), InteriorKit.C("#d8c890"), 0.1f);
            var b = InteriorKit.Finish("carpet", InteriorKit.C("#c8b880"), InteriorKit.C("#c8b880"), 0.1f);
            int k = 0;
            for (float z = -d / 2; z < d / 2 - 0.05f; z += 0.9f)
                for (float x = -w / 2 + ((k++ % 2) * 0.9f) - 0.9f; x < w / 2; x += 1.8f)
                {
                    float x0 = Mathf.Max(x, -w / 2), x1 = Mathf.Min(x + 1.8f, w / 2);
                    float z1 = Mathf.Min(z + 0.9f, d / 2);
                    if (x1 - x0 < 0.05f) continue;
                    InteriorKit.Box(t, "tatami", new Vector3(x0 + 0.005f, 0.03f, z + 0.005f), new Vector3(x1 - 0.005f, 0.05f, z1 - 0.005f), ((int)((x + 10) / 1.8f) + k) % 2 == 0 ? a : b);
                }
            InteriorKit.NoShadows(t.gameObject);
            return 0.05f;
        }

        float Wrestling(PC pc)
        {
            var t = pc.t;
            if (L.id == "fight_club")
            {
                // No club badge here: old judo mats gone brown, taped where they've split, a rope round them.
                for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) InteriorKit.BoxC(t, "mat", new Vector3((i - 1.5f) * pc.w / 4, 0.025f, (j - 1) * pc.d / 3), new Vector3(pc.w / 4 - 0.02f, 0.05f, pc.d / 3 - 0.02f), InteriorKit.Finish("resin", InteriorKit.C(new[] { "#4a2622", "#40302a", "#51302a", "#38302c" }[(i * 3 + j * 5) % 4]), Color.black, 0.12f));
                InteriorKit.BoxC(t, "tape", new Vector3(pc.w / 8, 0.052f, 0.3f), new Vector3(0.07f, 0.002f, pc.d * 0.6f), InteriorKit.Mat("#8a8a84", 0.3f)); InteriorKit.BoxC(t, "tape", new Vector3(-0.6f, 0.052f, -pc.d / 6), new Vector3(pc.w * 0.5f, 0.002f, 0.07f), InteriorKit.Mat("#8a8a84", 0.3f));
                foreach (var s in new[] { -1, 1 }) { InteriorKit.Cyl(t, "rope", new Vector3(-pc.w / 2 - 0.15f, 0.03f, s * (pc.d / 2 + 0.15f)), 0.03f, pc.w + 0.3f, InteriorKit.Mat("#a08a5c", 0.1f), Vector3.right); InteriorKit.Cyl(t, "rope", new Vector3(s * (pc.w / 2 + 0.15f), 0.03f, -pc.d / 2 - 0.15f), 0.03f, pc.d + 0.3f, InteriorKit.Mat("#a08a5c", 0.1f), Vector3.forward); }
                return 0.05f;
            }
            Mat(pc, "#1f4fa8", null);
            float r = Mathf.Min(pc.w, pc.d) / 2 - 0.2f;
            InteriorKit.Cyl(t, "circle", new Vector3(0, 0.03f, 0), r, 0.004f, InteriorKit.Mat("#e8e4dc", 0.3f));
            InteriorKit.Cyl(t, "inner", new Vector3(0, 0.034f, 0), r - 0.08f, 0.004f, InteriorKit.Mat("#c81010", 0.3f));
            InteriorKit.Cyl(t, "centre", new Vector3(0, 0.038f, 0), r * 0.75f, 0.004f, InteriorKit.Mat("#1f4fa8", 0.3f));
            InteriorKit.Cyl(t, "spot", new Vector3(0, 0.042f, 0), 0.4f, 0.004f, InteriorKit.Mat("#e8e4dc", 0.3f));
            InteriorKit.NoShadows(t.gameObject);
            return 0.05f;
        }

        float Dumbbells(PC pc)
        {
            var t = pc.t;
            var e = InteriorProps.Find(lib, "Dumbbell");
            float len = pc.p.item == "dumbbell_large" ? 0.42f : 0.34f;
            for (int i = 0; i < 2; i++)
            {
                if (e != null) Item(t, e, new Vector3((i - 0.5f) * 0.22f, 0, 0), 90f, len);
                else
                {
                    var m = InteriorKit.Mat("#2a2a2e", 0.5f, 0.7f);
                    InteriorKit.Cyl(t, "bar", new Vector3((i - 0.5f) * 0.22f, 0.07f, -len / 2), 0.015f, len, m, Vector3.forward);
                    InteriorKit.Cyl(t, "head", new Vector3((i - 0.5f) * 0.22f, 0.07f, -len / 2), 0.07f, 0.1f, m, Vector3.forward);
                    InteriorKit.Cyl(t, "head", new Vector3((i - 0.5f) * 0.22f, 0.07f, len / 2 - 0.1f), 0.07f, 0.1f, m, Vector3.forward);
                }
            }
            return 0.15f;
        }

        float Crates(PC pc)
        {
            var t = pc.t;
            var e = InteriorProps.Pick(lib, pc.hash, "WoodenCrate");
            float s = Mathf.Min(pc.w, pc.d) * 0.95f;
            int n = 1 + pc.hash % 2;
            // The second stands on the lid of the first, however tall the crate is.
            float lid = e != null ? e.size.y * s / Mathf.Max(0.01f, Mathf.Max(e.size.x, Mathf.Max(e.size.y, e.size.z))) : s;
            for (int i = 0; i <= n; i++)
            {
                var pos = new Vector3(i == 2 ? 0.05f : 0, i == 0 ? 0 : (i == 1 ? lid : 0), 0);
                if (i == 2) break;
                if (e != null) Item(t, e, pos, i * 11f, s);
                else InteriorKit.BoxC(t, "crate", pos + new Vector3(0, s / 2, 0), Vector3.one * s, InteriorKit.Finish("boards", InteriorKit.C("#a8885a"), InteriorKit.C("#5a4028"), 0.1f));
            }
            return s * 2;
        }

        float Pallets(PC pc)
        {
            var t = pc.t;
            var e = InteriorProps.Find(lib, "Pallet");
            float y = 0f;
            for (int i = 0; i < 3; i++)
            {
                if (e != null)
                {
                    var go = Item(t, e, new Vector3(0, y, 0), (i % 2) * 4f, Mathf.Max(pc.w, pc.d));
                    y += go != null ? Mathf.Max(0.1f, e.size.y * Mathf.Max(pc.w, pc.d) / Mathf.Max(e.size.x, Mathf.Max(e.size.y, e.size.z))) : 0.14f;
                }
                else
                {
                    InteriorKit.BoxC(t, "pallet", new Vector3(0, y + 0.07f, 0), new Vector3(pc.w, 0.14f, pc.d), InteriorKit.Finish("boards", InteriorKit.C("#b89868"), InteriorKit.C("#6a5038"), 0.1f));
                    y += 0.14f;
                }
            }
            var box = InteriorProps.Find(lib, "CardboardBoxStack", "CardboardBoxes", "CardboardBox");
            if (box != null) Item(t, box, new Vector3(0, y, 0), 0f, Mathf.Min(pc.w, pc.d) * 0.9f);
            return y + 0.5f;
        }

        float Monitors(PC pc)
        {
            var t = pc.t;
            var desk = InteriorProps.Find(lib, "Desk");
            float top = 0.76f;
            if (desk != null)
            {
                float s = Mathf.Min(0.76f / Mathf.Max(0.1f, desk.size.y), pc.w * 1.2f / Mathf.Max(0.1f, desk.size.x));
                var go = HGAssetLibrary.Spawn(desk, t, Vector3.zero, Quaternion.identity, s);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                top = desk.size.y * s;
            }
            else Desk(t, pc.w, pc.d, top);
            var mon = InteriorProps.Find(lib, "Monitor");
            for (int i = 0; i < 2; i++)
                if (mon != null) Item(t, mon, new Vector3((i - 0.5f) * 0.55f, top, -0.05f), (i - 0.5f) * -20f, 0.5f);
                else InteriorKit.BoxC(t, "monitor", new Vector3((i - 0.5f) * 0.55f, top + 0.25f, -0.05f), new Vector3(0.5f, 0.3f, 0.04f), InteriorKit.Glow(InteriorKit.C("#4ae878"), 0.6f));
            return top + 0.5f;
        }

        // ------------------------------------------------------------------ stairs as props

        float Stairwell(PC pc)
        {
            // The stairs down from home's garage: a hole in the floor (BuildFloor leaves it), a flight down, a rail round it.
            var t = pc.t;
            float w = pc.w, d = pc.d;
            int n = 12;
            float run = w / n, rise = 0.22f;
            var tread = InteriorKit.Mat("#6a665e", 0.15f);
            var side = InteriorKit.Finish("brick", InteriorKit.C("#8a7a6a"), InteriorKit.C("#6a665e"), 0.05f);
            for (int i = 0; i < n; i++)
            {
                float x0 = -w / 2 + i * run;
                InteriorKit.Box(t, "step", new Vector3(x0, -(i + 1) * rise - 0.2f, -d / 2), new Vector3(x0 + run, -(i + 1) * rise, d / 2), tread);
            }
            float deep = -(n + 1) * rise - 0.3f;
            InteriorKit.Box(t, "well", new Vector3(-w / 2 - 0.1f, deep, -d / 2 - 0.1f), new Vector3(w / 2 + 0.1f, -0.12f, -d / 2), side);
            InteriorKit.Box(t, "well", new Vector3(-w / 2 - 0.1f, deep, d / 2), new Vector3(w / 2 + 0.1f, -0.12f, d / 2 + 0.1f), side);
            InteriorKit.Box(t, "well", new Vector3(-w / 2 - 0.1f, deep, -d / 2), new Vector3(-w / 2, -0.12f, d / 2), side);
            InteriorKit.Box(t, "well", new Vector3(w / 2, deep, -d / 2), new Vector3(w / 2 + 0.1f, -0.12f, d / 2), side);
            var rail = InteriorKit.Mat("#2a2a2e", 0.5f, 0.7f);
            InteriorKit.BoxC(t, "rail", new Vector3(0, 0.95f, d / 2 + 0.03f), new Vector3(w, 0.05f, 0.05f), rail);
            InteriorKit.BoxC(t, "rail", new Vector3(-w / 2 - 0.03f, 0.95f, 0), new Vector3(0.05f, 0.05f, d), rail);
            for (float x = -w / 2; x <= w / 2 + 0.01f; x += w / 4) InteriorKit.BoxC(t, "baluster", new Vector3(x, 0.47f, d / 2 + 0.03f), new Vector3(0.04f, 0.95f, 0.04f), rail);
            InteriorKit.BoxC(t, "baluster", new Vector3(-w / 2 - 0.03f, 0.47f, -d / 2), new Vector3(0.04f, 0.95f, 0.04f), rail);
            return 1.0f;
        }

        float Staircase(PC pc)
        {
            // A flight up against the wall (the property's hall): steps rising along its width to the ceiling.
            var t = pc.t;
            float w = pc.w, d = pc.d;
            int n = Mathf.Max(6, Mathf.RoundToInt(H / 0.19f));
            float run = w / n, rise = H / n;
            var tread = InteriorKit.Finish("boards", InteriorKit.C("#7a5a3a"), InteriorKit.C("#2a1a0e"), 0.3f);
            var stringer = InteriorKit.Mat("#f0eee6", 0.4f);
            for (int i = 0; i < n; i++)
                InteriorKit.Box(t, "step", new Vector3(-w / 2 + i * run, 0, -d / 2), new Vector3(-w / 2 + (i + 1) * run, (i + 1) * rise, d / 2), i % 2 == 0 ? tread : tread, true);
            InteriorKit.Box(t, "stringer", new Vector3(-w / 2, 0, d / 2), new Vector3(w / 2, H, d / 2 + 0.04f), stringer);
            var rail = InteriorKit.BoxC(t, "handrail", new Vector3(0, H / 2 + 0.9f, d / 2 + 0.06f), new Vector3(Mathf.Sqrt(w * w + H * H), 0.05f, 0.05f), InteriorKit.Mat("#5a3a22", 0.5f));
            rail.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(H, w) * Mathf.Rad2Deg);
            return H;
        }

        // ------------------------------------------------------------------ the grow shop

        float Tent(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d, h = 2.0f;
            var black = InteriorKit.Finish("carpet", InteriorKit.C("#141414"), Color.black, 0.1f);
            var silver = InteriorKit.Mat("#d8dce0", 0.7f, 0.8f);
            InteriorKit.BoxC(t, "tent back", new Vector3(0, h / 2, -d / 2), new Vector3(w, h, 0.02f), black);
            InteriorKit.BoxC(t, "tent side", new Vector3(-w / 2, h / 2, 0), new Vector3(0.02f, h, d), black);
            InteriorKit.BoxC(t, "tent side", new Vector3(w / 2, h / 2, 0), new Vector3(0.02f, h, d), black);
            InteriorKit.BoxC(t, "tent top", new Vector3(0, h, 0), new Vector3(w, 0.02f, d), black);
            InteriorKit.BoxC(t, "lining", new Vector3(0, h / 2, -d / 2 + 0.015f), new Vector3(w - 0.04f, h - 0.04f, 0.01f), silver);
            InteriorKit.BoxC(t, "flap", new Vector3(-w / 2 + w * 0.2f, h / 2, d / 2), new Vector3(w * 0.4f, h, 0.02f), black);
            InteriorKit.BoxC(t, "grow light", new Vector3(0, h - 0.25f, 0), new Vector3(w * 0.7f, 0.04f, d * 0.6f), InteriorKit.Glow(InteriorKit.C("#c86aff"), 2.2f));
            var plant = InteriorProps.Find(lib, "PottedPlant", "PottedRubberPlant");
            for (int i = 0; i < 2; i++)
                if (plant != null) Item(t, plant, new Vector3((i - 0.5f) * w * 0.45f, 0, 0), i * 40f, 0.85f, true);
            var lgo = new GameObject("tent glow");
            lgo.transform.SetParent(t, false);
            lgo.transform.localPosition = new Vector3(0, h - 0.4f, 0.1f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 3.5f; l.intensity = 1.2f; l.color = InteriorKit.C("#c86aff"); l.shadows = LightShadows.None;
            return h;
        }

        float LedArray(PC pc)
        {
            var t = pc.t;
            float w = pc.w, d = pc.d;
            var frame = InteriorKit.Mat("#2a2a2e", 0.4f, 0.7f);
            foreach (var sx in new[] { -1f, 1f }) InteriorKit.BoxC(t, "stand", new Vector3(sx * w / 2, 0.9f, 0), new Vector3(0.04f, 1.8f, 0.04f), frame);
            InteriorKit.BoxC(t, "bar", new Vector3(0, 1.8f, 0), new Vector3(w, 0.05f, d * 0.8f), frame);
            for (int i = 0; i < 4; i++) InteriorKit.BoxC(t, "led bar", new Vector3(-w / 2 + w * (i + 0.5f) / 4, 1.76f, 0), new Vector3(0.06f, 0.02f, d * 0.8f), InteriorKit.Glow(InteriorKit.C("#e86aff"), 2.4f));
            var plant = InteriorProps.Find(lib, "PottedPlant");
            if (plant != null) Item(t, plant, Vector3.zero, 0f, 0.7f, true);
            return 1.85f;
        }

        float Tower(PC pc)
        {
            var t = pc.t;
            InteriorKit.Cyl(t, "tank", Vector3.zero, 0.22f, 0.3f, InteriorKit.Mat("#1a1a1a", 0.4f));
            InteriorKit.Cyl(t, "tower", new Vector3(0, 0.3f, 0), 0.08f, 1.5f, InteriorKit.Mat("#f4f4f0", 0.6f));
            var leaf = InteriorKit.Mat("#3a8a3a", 0.3f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.4f;
                InteriorKit.Sphere(t, "plant", new Vector3(Mathf.Cos(a) * 0.12f, 0.45f + i * 0.11f, Mathf.Sin(a) * 0.12f), new Vector3(0.14f, 0.1f, 0.14f), leaf);
            }
            return 1.8f;
        }

        float Bucket(PC pc)
        {
            var t = pc.t;
            InteriorKit.Cyl(t, "bucket", Vector3.zero, 0.2f, 0.38f, InteriorKit.Mat("#141414", 0.4f));
            InteriorKit.Cyl(t, "lid", new Vector3(0, 0.38f, 0), 0.21f, 0.03f, InteriorKit.Mat("#2a2a2a", 0.4f));
            var plant = InteriorProps.Find(lib, "PottedPlant", "PottedRubberPlant");
            if (plant != null) Item(t, plant, new Vector3(0, 0.3f, 0), 0f, 0.6f, true);
            else InteriorKit.Sphere(t, "plant", new Vector3(0, 0.7f, 0), new Vector3(0.5f, 0.6f, 0.5f), InteriorKit.Mat("#3a8a3a", 0.3f));
            return 0.95f;
        }

        // ------------------------------------------------------------------ the room's own dressing

        void Dress()
        {
            if (theme == "metro") return;
            var facing = new Vector3(0, 0, -1); // into the room from the back wall (local)
            float bz = -(back + 0.03f);
            string label = L.facades != null && L.facades.Length > 0 ? L.facades[0].label : null;
            // The shop's name on its back wall, as the game puts it (lit).
            if (theme != "home" && theme != "basement" && !string.IsNullOrEmpty(label))
            {
                var f0 = L.facades[0];
                float cx = (f0.x0 + f0.x1) / 2;
                Color bg, fg;
                switch (theme)
                {
                    case "pawn": bg = InteriorKit.C("#1a1a1a"); fg = InteriorKit.C("#ffd23d"); break;
                    case "grow_shop": bg = InteriorKit.C("#2a8a3a"); fg = Color.white; break;
                    case "car_showroom": bg = InteriorKit.C("#1f4fa8"); fg = Color.white; break;
                    case "bike_shop": bg = InteriorKit.C("#e86a10"); fg = InteriorKit.C("#111111"); break;
                    case "furniture_store": bg = InteriorKit.C("#2a4a3a"); fg = InteriorKit.C("#f0eee8"); break;
                    case "casino": bg = InteriorKit.C("#1a0408"); fg = InteriorKit.C("#e8c040"); break;
                    case "karate_dojo": bg = InteriorKit.C("#f0eee8"); fg = InteriorKit.C("#7a1414"); break;
                    case "jeweller": bg = InteriorKit.C("#0c0c10"); fg = InteriorKit.C("#e8c040"); break;
                    case "pub": bg = InteriorKit.C("#1a0a04"); fg = InteriorKit.C("#e8c040"); break;
                    default: bg = InteriorKit.C("#101012"); fg = Color.white; break;
                }
                float sw = Mathf.Clamp(label.Length * 0.17f + 0.6f, 2.4f, Mathf.Min(f0.x1 - f0.x0 - 2f, 8f));
                if (sw > 2f) InteriorKit.Sign(dress, label, new Vector3(cx, Mathf.Min(H - 0.45f, 2.85f), bz - 0.02f), facing, sw, 0.42f, bg, fg, true);
                // The Firm's room at the far end of the pub has its own board.
                if (L.facades.Length > 1 && !string.IsNullOrEmpty(L.facades[1].label))
                {
                    var f1 = L.facades[1];
                    InteriorKit.Sign(dress, L.facades[1].label, new Vector3((f1.x0 + f1.x1) / 2, Mathf.Min(H - 0.45f, 2.85f), bz - 0.02f), facing, Mathf.Min(f1.x1 - f1.x0 - 1.5f, 7f), 0.38f, InteriorKit.C("#2a1410"), InteriorKit.C("#e8c040"), true);
                }
            }
            // Dome cameras: one in a shop's corner, a row in the casino (LevelView.interior).
            if (theme != "home" && theme != "basement" && theme != "pub")
            {
                var cam = InteriorProps.Find(lib, "DomeSecurityCamera", "SecurityDomeCamera");
                var xs = new List<float>();
                if (theme == "casino") for (float x = minX + 3; x < maxX - 1; x += 6) xs.Add(x); else xs.Add(maxX - 1f);
                foreach (var x in xs)
                {
                    if (cam != null)
                    {
                        var go = HGAssetLibrary.Spawn(cam, dress, Vector3.zero, Quaternion.identity, 0.18f / Mathf.Max(0.01f, Mathf.Max(cam.size.x, cam.size.y)));
                        go.transform.localPosition = P(x, H - 0.18f, back + 0.4f);
                        go.transform.localRotation = Quaternion.Euler(0, 180f, 0);
                    }
                    else InteriorKit.Sphere(dress, "dome camera", P(x, H - 0.05f, back + 0.4f), new Vector3(0.14f, 0.1f, 0.14f), InteriorKit.Mat("#1a1a1a", 0.9f));
                }
            }
            // An exit sign over the way out and an extinguisher by it (shops, the pub, the casino).
            if (theme != "home" && L.exits != null)
            {
                var sign = InteriorProps.Find(lib, "EmergencyExitSign");
                var ext = InteriorProps.Find(lib, "FireExtinguisher");
                foreach (var e in L.exits)
                {
                    if (e == null || e.kind != "door" || ExitKind(e) != "door") continue;
                    var side = WallOf(e.x, e.z);
                    var inw = Inward(side);
                    var at = OnWall(side, side == Side.Left || side == Side.Right ? Mathf.Clamp(e.z, back + 0.8f, front - 0.8f) : e.x, -0.03f);
                    var rot = Facing(inw);
                    var pos = P(at.x, 2.35f, at.y);
                    if (sign != null)
                    {
                        var go = HGAssetLibrary.Spawn(sign, dress, Vector3.zero, Quaternion.identity, 0.35f / Mathf.Max(0.01f, sign.size.x));
                        go.transform.localPosition = pos;
                        go.transform.localRotation = rot;
                    }
                    else InteriorKit.Sign(dress, "EXIT", pos, rot * Vector3.forward, 0.4f, 0.15f, InteriorKit.C("#1a8a3a"), Color.white, true);
                    if (ext != null)
                    {
                        var side2 = new Vector2(-inw.y, inw.x);
                        var go = HGAssetLibrary.Spawn(ext, dress, Vector3.zero, Quaternion.identity, 0.6f / Mathf.Max(0.01f, ext.size.y));
                        go.transform.localPosition = P(at.x + side2.x * 0.95f + inw.x * 0.15f, 0, at.y + side2.y * 0.95f + inw.y * 0.15f);
                        go.transform.localRotation = rot;
                    }
                }
            }
            switch (theme)
            {
                case "home": DressHome(); break;
                case "pub":
                    // Wood panelling to dado height, a brass rail (LevelView.interior, pub).
                    GBox(dress, "dado", minX, maxX, 0.1f, 1.1f, back, back + 0.03f, InteriorKit.Finish("panelling", InteriorKit.C("#5a3218"), InteriorKit.C("#2a1a0a"), 0.4f));
                    GBox(dress, "dado rail", minX, maxX, 1.1f, 1.15f, back, back + 0.06f, InteriorKit.Mat(InteriorKit.C("#c9a227"), 0.8f, 1f));
                    GBox(dress, "dado", minX, maxX, 0.1f, 1.1f, front - 0.03f, front, InteriorKit.Finish("panelling", InteriorKit.C("#5a3218"), InteriorKit.C("#2a1a0a"), 0.4f));
                    break;
                case "boxing_gym":
                case "karate_dojo":
                case "wrestling_club":
                case "gym_store":
                {
                    string[] items = theme == "boxing_gym" ? new[] { "FIGHT NIGHT", "ABA CHAMPS 1994", "NO PAIN" } : theme == "karate_dojo" ? new[] { "RESPECT", "BELT GRADING", "DISCIPLINE" } : theme == "wrestling_club" ? new[] { "TAKEDOWN", "CLUB RULES", "GRAPPLE" } : new[] { "LIFT HEAVY", "HOME GYM SALE", "PUREGRAFT" };
                    float w = maxX - minX;
                    for (int i = 0; i < items.Length; i++)
                        InteriorKit.Sign(dress, items[i], new Vector3(minX + 2.2f + i * ((w - 4) / 2.6f), 1.95f, bz - 0.02f), facing, 0.9f, 0.6f, InteriorKit.C(i % 2 == 1 ? "#f0eee8" : "#1a1a1c"), InteriorKit.C(i % 2 == 1 ? "#7a1414" : "#e8c020"));
                    if (theme == "gym_store") GBox(dress, "dado", minX, maxX, 0f, 1.0f, back, back + 0.03f, InteriorKit.Mat("#1a1a1c", 0.5f));
                    break;
                }
                case "grow_shop":
                    GBox(dress, "green band", minX, maxX, 2.4f, 2.75f, back, back + 0.03f, InteriorKit.Mat("#2a8a3a", 0.5f));
                    GBox(dress, "demo corner", 8.8f, 13.8f, 0.1f, 2.3f, back, back + 0.02f, InteriorKit.Mat(InteriorKit.C("#2a1a3a"), 0.6f, 0f, null, InteriorKit.C("#3a1a5a") * 0.35f));
                    break;
                case "car_showroom":
                    GBox(dress, "brand stripe", minX, maxX, 2.1f, 2.6f, back, back + 0.03f, InteriorKit.Mat(InteriorKit.C("#1f4fa8"), 0.4f, 0f, null, InteriorKit.C("#1f4fa8") * 0.4f));
                    for (float x = minX + 5.6f; x < maxX - 2f; x += 5.2f)
                        InteriorKit.Sign(dress, new[] { "0% FINANCE", "PART EX", "12 MONTH MOT", "DRIVE AWAY" }[(int)(x / 5.2f) % 4], new Vector3(x, 3.3f, bz - 0.02f), facing, 1.5f, 0.9f, InteriorKit.C("#0a1830"), Color.white, true);
                    break;
                case "bike_shop":
                    for (int i = 0; i < 3; i++)
                        InteriorKit.Sign(dress, new[] { "MOTOCROSS", "ENDURO", "RACE READY" }[i], new Vector3(minX + 3 + i * 4, 3.45f, bz - 0.02f), facing, 2.2f, 0.55f, InteriorKit.C(new[] { "#e86a10", "#1a1a1a", "#1f4fa8" }[i]), Color.white);
                    break;
                case "casino":
                {
                    var gold = InteriorKit.Mat(InteriorKit.C("#c9a227"), 0.75f, 0.9f, null, InteriorKit.C("#5a4010") * 0.3f);
                    GBox(dress, "gold rail", minX, maxX, 0.97f, 1.03f, back, back + 0.05f, gold);
                    GBox(dress, "gold rail", minX, maxX, 2.57f, 2.63f, back, back + 0.05f, gold);
                    for (float x = minX + 2; x < maxX - 1; x += 3)
                        GBox(dress, "mirror panel", x - 0.6f, x + 0.6f, 1.1f, 2.5f, back, back + 0.02f, InteriorKit.Mat(InteriorKit.C("#3a2a2a"), 0.95f, 0.6f, null, InteriorKit.C("#5a2a1a") * 0.25f));
                    break;
                }
                case "furniture_store":
                    for (float x = maxX - 5f; x < maxX - 0.2f; x += 0.18f) GBox(dress, "slat", x - 0.05f, x + 0.05f, 0f, H, back, back + 0.05f, InteriorKit.Mat("#a87a4a", 0.4f));
                    break;
                case "pawn":
                {
                    // A wall of guitars and tellies for sale (LevelView.interior, pawn).
                    var guitar = InteriorProps.Find(lib, "AcousticGuitar");
                    var telly = InteriorProps.Find(lib, "Television", "Boombox");
                    int i = 0;
                    for (float x = minX + 1f; x < maxX - 4f; x += 1.1f, i++)
                    {
                        var e = i % 2 == 0 ? guitar : telly;
                        if (e == null) continue;
                        var go = Item(dress, e, P(x, i % 2 == 0 ? 1.85f : 2.35f, back + 0.15f), 180f, i % 2 == 0 ? 0.95f : 0.45f);
                        if (go != null && i % 2 == 0) go.transform.localRotation = Quaternion.Euler(0, 180f, 5f);
                    }
                    if (i % 2 == 1) { }
                    InteriorKit.BoxC(dress, "shelf", P((minX + maxX) / 2 - 2f, 2.33f, back + 0.15f), new Vector3(maxX - minX - 6f, 0.03f, 0.3f), InteriorKit.Mat("#3a2010", 0.4f));
                    break;
                }
                case "basement":
                    DressBasement();
                    break;
            }
            // Radiators under windows (homes) and a clock in every shop (homes have their own).
        }

        void DressHome()
        {
            if (L.facades == null) return;
            var rad = InteriorProps.Find(lib, "PanelRadiator");
            for (int i = 0; i < L.facades.Length; i++)
            {
                var f = L.facades[i];
                if (f.kind != "room") continue;
                bool live = f.label != "Garage" && f.label != "Gym";
                // Radiator under the window, switch and socket (LevelView.room).
                foreach (var h in holes[Side.Back])
                {
                    if (h.kind != "window" || h.c < f.x0 || h.c > f.x1 || !live) continue;
                    // Not where furniture stands against the wall under it (the bed under the bedroom window).
                    bool blocked = false;
                    if (L.props != null) foreach (var p in L.props)
                            if (p != null && p.kind != "decor" && (p.solid ?? true) && Mathf.Abs(p.x - h.c) < 0.9f && p.z < back + 1.2f) blocked = true;
                    if (blocked) continue;
                    if (rad != null) Item(dress, rad, P(h.c, 0.15f, back + 0.08f), 180f, Mathf.Min(1.2f, h.w));
                    else GBox(dress, "radiator", h.c - 0.5f, h.c + 0.5f, 0.15f, 0.75f, back, back + 0.08f, InteriorKit.Mat("#f4f2ec", 0.5f));
                }
                if (live)
                {
                    GBox(dress, "switch", f.x1 - 0.39f, f.x1 - 0.31f, 1.19f, 1.31f, back, back + 0.02f, InteriorKit.Mat("#f4f2ec", 0.5f));
                    GBox(dress, "socket", f.x0 + 0.43f, f.x0 + 0.57f, 0.28f, 0.36f, back, back + 0.02f, InteriorKit.Mat("#f4f2ec", 0.5f));
                }
                if (f.label == "Bathroom")
                {
                    // Mirror and shelf over the basin; tiles all round already.
                    if (L.props != null) foreach (var p in L.props)
                            if (p.kind == "basin" && p.x > f.x0 && p.x < f.x1)
                            {
                                GBox(dress, "mirror", p.x - 0.31f, p.x + 0.31f, 1.3f, 1.85f, back, back + 0.03f, InteriorKit.Mirror());
                                GBox(dress, "shelf", p.x - 0.31f, p.x + 0.31f, 1.22f, 1.25f, back, back + 0.12f, InteriorKit.Mat("#f4f2ec", 0.4f));
                            }
                }
                if (f.label == "Kitchen")
                {
                    // Wall cupboards over the worktop and a hood over the cooker.
                    var wc = InteriorProps.Find(lib, "WallCabinet");
                    var hood = InteriorProps.Find(lib, "RangeHood");
                    if (L.props != null) foreach (var p in L.props)
                        {
                            if (p.x < f.x0 || p.x > f.x1) continue;
                            if (p.kind == "counter")
                            {
                                if (wc != null) for (float x = p.x - 0.8f; x <= p.x + 0.81f; x += 0.8f) Item(dress, wc, P(x, 1.5f, back + 0.2f), 180f, 0.7f, true);
                                else GBox(dress, "wall cupboards", p.x - 1.2f, p.x + 1.2f, 1.45f, 2.15f, back, back + 0.35f, InteriorKit.Mat("#e8e4dc", 0.5f));
                            }
                            if (p.kind == "cooker")
                            {
                                if (hood != null) Item(dress, hood, P(p.x, 1.6f, back + 0.25f), 180f, 0.7f, true);
                                else GBox(dress, "hood", p.x - 0.35f, p.x + 0.35f, 1.6f, 1.75f, back, back + 0.5f, InteriorKit.Mat("#c8c8cc", 0.8f, 1f));
                            }
                        }
                }
                if (f.label == "Gym")
                {
                    GBox(dress, "gym mirror", (f.x0 + f.x1) / 2 - 2.7f, (f.x0 + f.x1) / 2 + 0.3f, 0.6f, 2.2f, back, back + 0.03f, InteriorKit.Mirror());
                    GBox(dress, "rubber floor", f.x0 + 0.1f, f.x1 - 0.1f, 0f, 0.012f, back, back + 2.0f, InteriorKit.Finish("resin", InteriorKit.C("#141416"), Color.black, 0.1f));
                }
                if (f.label == "Garage")
                {
                    // Shelf of boxes over the bench, oil stain, the bikes' spot.
                    GBox(dress, "shelf", 17.65f, 19.85f, 2.37f, 2.43f, back, back + 0.25f, InteriorKit.Mat("#2a2a2e", 0.5f, 0.5f));
                    var box = InteriorProps.Find(lib, "CardboardBox");
                    for (int k = 0; k < 3; k++)
                        if (box != null) Item(dress, box, P(18.05f + k * 0.7f, 2.43f, back + 0.15f), 180f + k * 7, 0.4f);
                    GBox(dress, "oil stain", 15f, 16.4f, 0f, 0.004f, 1.5f, 3.2f, InteriorKit.Mat(InteriorKit.C("#2a2826"), 0.6f, 0f, null, null, 0.6f));
                }
            }
        }

        void DressBasement()
        {
            var pipe = InteriorKit.Mat("#8a6a3a", 0.6f, 0.9f);
            InteriorKit.Cyl(dress, "pipe", P(minX, 2.15f, back + 0.12f), 0.03f, maxX - minX, pipe, Vector3.right);
            InteriorKit.Cyl(dress, "pipe", P(minX, 2.05f, back + 0.12f), 0.02f, maxX - minX, InteriorKit.Mat("#c8c8c8", 0.6f, 0.9f), Vector3.right);
            var fuse = InteriorProps.Find(lib, "ElectricityMeterBox", "UtilityBox", "JunctionBox");
            float fx = maxX - 1.6f;
            if (fuse != null) Item(dress, fuse, P(fx, 1.4f, back + 0.12f), 180f, 0.5f);
            else GBox(dress, "fuse board", fx - 0.3f, fx + 0.3f, 1.3f, 1.8f, back, back + 0.12f, InteriorKit.Mat("#d8d8d4", 0.4f));
            // A damp tide-mark low on the walls, a plinth of concrete.
            GBox(dress, "plinth", minX, maxX, 0f, 0.45f, back, back + 0.05f, InteriorKit.Finish("concrete", InteriorKit.C("#5a5650"), InteriorKit.C("#4a4640"), 0.05f));
            if (L.id == "fight_club")
                InteriorKit.Sign(dress, "THE SCRAP YARD", new Vector3((minX + maxX) / 2, 2.6f, -(back + 0.06f)), new Vector3(0, 0, -1), 5f, 0.6f, InteriorKit.C("#1a1a1a"), InteriorKit.C("#e8c020"));
        }

        // ------------------------------------------------------------------ the metro station

        void BuildMetro()
        {
            // render/metroStation.ts: stairs up at the left, the ticket hall, the platform with its edge, the track
            // pit and the far tunnel wall with the vault, roundels and the name frieze.
            string sid = L.id != null && L.id.StartsWith("metro_") ? L.id.Substring(6) : "";
            var looks = new Dictionary<string, string[]>
            {
                { "tanner_road", new[] { "#2f6b3a", "#cfc8b4" } }, { "high_street", new[] { "#b31f2b", "#d3ccb8" } }, { "market_square", new[] { "#1f3f8f", "#d5cfbf" } },
                { "canal_docks", new[] { "#0e6e73", "#cdc8b8" } }, { "riverside", new[] { "#c2741c", "#d4cdbd" } }, { "neon_mile", new[] { "#7a2b8c", "#c9c4b5" } }, { "deep_line", new[] { "#4a4f57", "#bdb6a4" } },
            };
            if (looks.TryGetValue(sid, out var look)) { MetroLook.band = InteriorKit.C(look[0]); MetroLook.tile = InteriorKit.C(look[1]); }
            const float EDGE = -1.95f, FAR = -5.0f, PIT = -1.15f, VAULT = 4.6f, HALL = 3.4f, GATE = 15.5f, P0 = 20f, P1 = 60f;
            float fz = front;
            var tiles = InteriorKit.Finish("metro", MetroLook.tile, InteriorKit.C("#8a8270"), 0.7f);
            var band = InteriorKit.Mat(MetroLook.band, 0.5f);
            var hallFloor = InteriorKit.Finish("bigtiles", InteriorKit.C("#8a8680"), InteriorKit.C("#5a5650"), 0.4f);
            var platform = InteriorKit.Finish("concrete", InteriorKit.C("#8a8884"), InteriorKit.C("#6a6864"), 0.15f);
            // Hall floor (x < GATE) and platform (to the edge).
            GBox(shell, "hall floor", minX - T, P0 - 1f, -0.12f, 0f, back, fz, hallFloor, true);
            GBox(shell, "platform", P0 - 1f, maxX + T, -0.12f, 0f, EDGE, fz, platform, true);
            // The edge: coping, the yellow line.
            GBox(shell, "coping", P0 - 1f, maxX + T, -0.1f, 0.01f, EDGE, EDGE + 0.3f, InteriorKit.Mat("#c8c4bc", 0.3f));
            GBox(shell, "yellow line", P0 - 1f, maxX + T, 0.011f, 0.014f, EDGE + 0.45f, EDGE + 0.55f, InteriorKit.Mat("#e8c020", 0.3f));
            InteriorKit.Text(shell, "MIND THE GAP", P((P0 + P1) / 2, 0.016f, EDGE + 0.8f), Vector3.up, 0.25f, Color.white).transform.localRotation = Quaternion.Euler(90, 0, 0);
            // The track pit: ballast, sleepers, running rails, the conductor rails.
            GBox(shell, "pit wall", P0 - 1f, maxX + T, PIT, 0f, EDGE - 0.1f, EDGE, InteriorKit.Mat("#4a4844", 0.2f), true);
            GBox(shell, "ballast", minX - T, maxX + T, PIT - 0.1f, PIT, FAR, EDGE, InteriorKit.Finish("concrete", InteriorKit.C("#5a5650"), InteriorKit.C("#3a3630"), 0.05f), true);
            var steel = InteriorKit.Mat("#a8a8ac", 0.8f, 1f);
            for (float x = P0 - 4f; x < maxX; x += 0.65f) GBox(shell, "sleeper", x, x + 0.25f, PIT, PIT + 0.1f, -4.3f, -2.7f, InteriorKit.Mat("#3a3430", 0.2f));
            foreach (var rz in new[] { -3.0f, -4.0f }) GBox(shell, "rail", P0 - 4f, maxX, PIT + 0.1f, PIT + 0.25f, rz - 0.04f, rz + 0.04f, steel);
            GBox(shell, "conductor rail", P0 - 4f, maxX, PIT + 0.15f, PIT + 0.28f, -2.45f, -2.37f, steel);
            // The far wall: tiles, the band, the frieze with the station's name, roundels, posters, curving into the vault.
            GBox(shell, "far wall", P0 - 4f, maxX + T, PIT, VAULT - 1.2f, FAR - T, FAR, tiles, true);
            GBox(shell, "far band", P0 - 4f, maxX, 2.3f, 2.6f, FAR, FAR + 0.03f, band);
            for (int i = 0; i < 10; i++)
            {
                float x = P0 + 2f + i * 4f;
                if (x > maxX - 1f) break;
                if (i % 2 == 0)
                {
                    var r = new GameObject("roundel").transform;
                    r.SetParent(shell, false);
                    r.localPosition = P(x, 1.55f, FAR + 0.03f);
                    r.localRotation = Facing(new Vector2(0, 1));
                    InteriorKit.Cyl(r, "ring", Vector3.zero, 0.5f, 0.02f, InteriorKit.Mat("#e8601c", 0.4f), Vector3.forward);
                    InteriorKit.Cyl(r, "disc", new Vector3(0, 0, 0.002f), 0.38f, 0.02f, InteriorKit.Mat(MetroLook.tile, 0.4f), Vector3.forward);
                    InteriorKit.BoxC(r, "bar", new Vector3(0, 0, 0.03f), new Vector3(1.3f, 0.22f, 0.02f), InteriorKit.Mat("#2a2a2e", 0.4f));
                    InteriorKit.Text(r, (L.facades != null && L.facades.Length > 0 ? L.facades[0].label : L.name) ?? "", new Vector3(0, 0, 0.045f), Vector3.forward, 0.12f, Color.white, 1.2f);
                }
                else
                {
                    GBox(shell, "poster", x - 0.7f, x + 0.7f, 0.8f, 2.1f, FAR, FAR + 0.03f, InteriorKit.Mat(new[] { "#c81010", "#1f4fa8", "#e8a020", "#2a8a3a" }[i % 4], 0.3f));
                    GBox(shell, "poster frame", x - 0.75f, x + 0.75f, 0.75f, 2.15f, FAR, FAR + 0.02f, InteriorKit.Mat("#2a2a2e", 0.5f, 0.5f));
                }
            }
            // The vault over the platform and track.
            for (int i = 0; i < 6; i++)
            {
                float a0 = i / 6f * Mathf.PI / 2, a1 = (i + 1) / 6f * Mathf.PI / 2;
                float rz = (fz - FAR) / 2, cz = (fz + FAR) / 2;
                float y0 = VAULT - 1.2f + Mathf.Sin(a0) * 1.2f, y1 = VAULT - 1.2f + Mathf.Sin(a1) * 1.2f;
                float z0 = FAR + (1 - Mathf.Cos(a0)) * 0.9f;
                GBox(shell, "vault", P0 - 4f, maxX + T, Mathf.Min(y0, y1), Mathf.Max(y0, y1) + 0.12f, z0, z0 + 0.9f, tiles);
                _ = rz; _ = cz;
            }
            GBox(shell, "vault top", P0 - 4f, maxX + T, VAULT, VAULT + 0.15f, FAR, fz + T, InteriorKit.Finish("metro", MetroLook.tile, InteriorKit.C("#8a8270"), 0.6f), true);
            GBox(shell, "platform wall", P0 - 4f, maxX + T, 0f, VAULT, fz, fz + T, tiles, true);
            GBox(shell, "platform band", P0 - 4f, maxX, 2.3f, 2.6f, fz - 0.03f, fz, band);
            // Tunnel mouths at both ends.
            GBox(shell, "tunnel", maxX - 0.05f, maxX + 0.5f, PIT - 0.1f, VAULT + 0.15f, FAR - T, EDGE, InteriorKit.Mat("#050505", 0.1f), true);
            GBox(shell, "end wall", maxX, maxX + T, 0f, VAULT, EDGE, fz, tiles, true);
            GBox(shell, "tunnel", P0 - 4.5f, P0 - 4f, PIT - 0.1f, VAULT + 0.15f, FAR - T, EDGE, InteriorKit.Mat("#050505", 0.1f), true);
            // The ticket hall: tiled walls, its ceiling, the band, the ticket machines and the line map.
            float stairC = minX + 2.2f;
            if (L.exits != null) foreach (var e in L.exits) if (e != null && e.kind == "door") stairC = Mathf.Clamp(e.x, minX + 0.8f, minX + 4f);
            GBox(shell, "hall back", minX - T, stairC - 0.8f, 0f, HALL, back - T, back, tiles, true);
            GBox(shell, "hall back", stairC + 0.8f, P0 - 4f, 0f, HALL, back - T, back, tiles, true);
            GBox(shell, "hall back", stairC - 0.8f, stairC + 0.8f, 2.3f, HALL, back - T, back, tiles, true);
            GBox(shell, "hall back band", minX, P0 - 4f, 2.3f, 2.6f, back, back + 0.03f, band);
            GBox(shell, "hall front", minX - T, P0 - 4f, 0f, HALL, fz, fz + T, tiles, true);
            GBox(shell, "hall front band", minX, P0 - 4f, 2.3f, 2.6f, fz - 0.03f, fz, band);
            GBox(shell, "hall ceiling", minX - T, P0 - 4f, HALL, HALL + 0.15f, back - T, fz + T, InteriorKit.Finish("plaster", InteriorKit.C("#d8d4cc"), Color.gray, 0.1f), true);
            GBox(shell, "hall to platform", P0 - 4.2f, P0 - 4f, HALL, VAULT, back - T, fz + T, tiles, true);
            GBox(shell, "hall to track", P0 - 4.2f, P0 - 4f, 0f, HALL, back - T, EDGE, tiles, true);
            for (int i = 0; i < 3; i++)
            {
                float x = 6f + i * 1.3f;
                GBox(shell, "ticket machine", x - 0.4f, x + 0.4f, 0f, 1.75f, back, back + 0.4f, InteriorKit.Mat("#2a2c30", 0.5f, 0.5f));
                GBox(shell, "ticket screen", x - 0.25f, x + 0.25f, 1.1f, 1.45f, back + 0.4f, back + 0.41f, InteriorKit.Glow(InteriorKit.C("#4a8ae8"), 0.9f));
            }
            GBox(shell, "line map", 10.6f, 13.6f, 1.0f, 2.1f, back, back + 0.03f, InteriorKit.Mat("#f4f2ec", 0.3f));
            for (int i = 0; i < 6; i++) GBox(shell, "line", 10.8f, 13.4f, 1.2f + i * 0.15f, 1.23f + i * 0.15f, back + 0.03f, back + 0.04f, InteriorKit.Mat(new[] { "#2f6b3a", "#b31f2b", "#1f3f8f", "#0e6e73", "#c2741c", "#7a2b8c" }[i], 0.4f));
            InteriorKit.Sign(shell, "TO TRAINS →", P(GATE, 2.8f, back + 0.04f), new Vector3(0, 0, -1), 1.8f, 0.3f, InteriorKit.C("#1f3f8f"), Color.white, true);
            // The stairs up to the street at the left (the exit), with WAY OUT over them.
            GBox(shell, "hall left", minX - T, minX, 0f, HALL, back - T, fz + T, tiles, true);
            if (L.exits != null)
                foreach (var e in L.exits)
                    if (e != null && e.kind == "door")
                    {
                        var h = new Hole { c = stairC, w = 1.6f, y0 = 0, y1 = 2.3f, kind = "up", exit = e };
                        Stairs(Side.Back, h, true);
                        InteriorKit.Sign(shell, "WAY OUT", P(h.c, 2.55f, back + 0.04f), new Vector3(0, 0, -1), 1.4f, 0.28f, InteriorKit.C("#e8c020"), InteriorKit.C("#1a1a1a"), true);
                    }
            // The departures board.
            InteriorKit.Sign(shell, "NEXT TRAIN  2 MIN", P(34.8f, 2.9f, back + 0.6f), new Vector3(0, 0, 1), 2.2f, 0.32f, InteriorKit.C("#0a0a0a"), InteriorKit.C("#ffb03a"), true);
            InteriorKit.Sign(shell, "NEXT TRAIN  2 MIN", P(34.8f, 2.9f, back + 0.6f), new Vector3(0, 0, -1), 2.2f, 0.32f, InteriorKit.C("#0a0a0a"), InteriorKit.C("#ffb03a"), true);
        }
    }
}
