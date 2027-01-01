using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The inside of a shop you can go into, fitted out for what it sells: a till where you'd see it from the door, shelves round the walls and down the middle, a stockroom behind where there's the depth for one.
    /// The same every time in one game. What a shop is comes from the name over its door (TownShopfronts' cells), so what's in it is what it says it is.
    /// </summary>
    public static class Shops
    {
        public const int Corner = 2, Let = 21, Kebab = 101, Pizza = 102, Chippy = 103;
        /// <summary>What kind of shop: a cell of TownShopfronts, or one of the three takeaways. -1 if there's nothing to put in it yet (clothes are Derek's; cards, opticians, florists, nails and the like aren't made).</summary>
        public static int Kind(in ShopFit.Look look)
        {
            string t = ((look.text ?? "") + " " + (look.logo?.words ?? "")).ToUpperInvariant(); int k = look.inside; if (k == Let) return Let; if (k == 14) return t.Contains("PIZZA") ? Pizza : t.Contains("KEBAB") || t.Contains("DONER") || t.Contains("ABRA") ? Kebab : Chippy; if (k == 8) return t.Contains("GREENG") || t.Contains("FRUIT") || t.Contains("VEG") ? 8 : -1; if (k == 6) return t.Contains("SHOE") ? -1 : 6;
            return k is 0 or 1 or 2 or 3 or 4 or 5 or 9 or 11 or 15 or 20 or TownShopfronts.Bookies or TownShopfronts.Gym or TownShopfronts.Sofas or TownShopfronts.Booze or TownShopfronts.Jeweller or TownShopfronts.Pounds or TownShopfronts.Tattoo ? k : -1;
        }
        /// <summary>How many of each kind open: every corner shop and food shop, half of the rest (Leeko, 31 December 15:19).</summary>
        public static float Share(int kind) => kind < 0 ? 0 : kind is Corner or 0 or 1 or 8 or 5 or Kebab or Pizza or Chippy or TownShopfronts.Booze ? 1 : kind == Let ? 0.15f : 0.5f;
        /// <summary>The walls: a colour for each trade.</summary>
        public static Color Walls(int kind, uint seed) => InteriorKit.C(kind switch { 1 or Chippy => "#dfe0da", Kebab => "#d8c9a6", Pizza => "#d9b58e", 0 => "#e0cfae", 9 => "#c9ccc6", TownShopfronts.Jeweller => "#4b2f3a", TownShopfronts.Bookies => "#3f5a72", TownShopfronts.Tattoo => "#54504e", TownShopfronts.Gym => "#8c9194", 5 => "#c3cdb4", 11 => "#bcd0cf", 15 => "#cfd3d8", _ => (seed % 3) switch { 0 => "#d9d2c2", 1 => "#d3d8d4", _ => "#ddd6bd" } });

        /// <summary>How much use it's had and how little's been spent on it: some shops are let go, some are somebody's pride and joy, whatever they sell.</summary>
        public static float Worn(int kind, uint seed) { float luck = (TownBuildings.Hash((int)seed, 5201) % 1000) / 1000f, w = 0.22f + 0.66f * luck; return Mathf.Clamp01(w + (kind is Kebab or Chippy or 3 or TownShopfronts.Bookies or Let ? 0.15f : kind is TownShopfronts.Jeweller or 15 or 20 ? -0.18f : 0)); }
        static bool Old(int kind, uint seed) => TownBuildings.Hash((int)seed, 5207) % 100 < 45 && kind is not (15 or 20);
        /// <summary>Its ceiling: tiles hung from a grid, or the plaster that was always there.</summary>
        public static Material Overhead(Skin skin, int kind, uint seed) => (skin.old = Old(kind, seed)) ? skin.Of(Skin.K.Plaster, kind is Kebab or Chippy ? "#cfc2a0" : "#d8d3c6", null, 1, 1, 0, 0, 0.08f) : skin.Of(Skin.K.Ceiling, "#d9dad4", null, 0.6f, 0.6f, 0.024f, 0, 0.06f);
        public static void Fit(Transform root, Transform shell, Skin skin, Rebuilt.Room q, List<Layout.Gap> gaps, int kind, uint seed, float top)
        {
            const float t = Rooms.Wall; var I = Rect.MinMaxRect(q.x0 + t, q.z0 + t, q.x1 - t, q.z1 - t); float y = q.floor; seed |= 1; var front = gaps.Find(g => g.door && g.side == 0); float door = front.door ? (front.a + front.b) / 2 : I.center.x, back = 0;
            // ---- the stockroom: a wall across with a doorway in it, on the side the back door is
            var S = I; if (I.height > 6.4f && I.width > 2.6f && kind is not (TownShopfronts.Gym or Let))
            {
                back = Mathf.Clamp(I.height * 0.24f, 1.9f, 3.0f); float at = I.yMin + back; var b = gaps.Find(g => g.door && g.side == 1); bool right = b.door ? (b.a + b.b) / 2 > I.center.x : seed % 2 == 0; float m = right ? I.xMax - 0.62f : I.xMin + 0.62f; var paint = skin.Like("plaster", "#" + ColorUtility.ToHtmlStringRGB(Walls(kind, seed)), null, 0.14f, "#3b3631"); var trim = InteriorKit.Mat("#dcd8cc", 0.35f);
                void Wall(float a, float c, float lo, float hi) { if (c - a > 0.01f) InteriorKit.Box(shell, "stockroom wall", new Vector3(a, lo, at - 0.05f), new Vector3(c, hi, at + 0.05f), paint, true); } Wall(I.xMin, m - 0.42f, y, top); Wall(m + 0.42f, I.xMax, y, top); Wall(m - 0.42f, m + 0.42f, y + 2.02f, top); foreach (float x in new[] { m - 0.45f, m + 0.42f }) InteriorKit.Box(shell, "frame", new Vector3(x, y, at - 0.062f), new Vector3(x + 0.03f, y + 2.05f, at + 0.062f), trim); InteriorKit.Box(shell, "frame", new Vector3(m - 0.45f, y + 2.02f, at - 0.062f), new Vector3(m + 0.45f, y + 2.06f, at + 0.062f), trim);
                S = Rect.MinMaxRect(I.xMin, at + 0.05f, I.xMax, I.yMax); var s = new Layout(Holder(root, "stockroom"), Rect.MinMaxRect(I.xMin, I.yMin, I.xMax, at - 0.05f), y, top, seed * 31 + 7); foreach (var g in gaps) if (g.side == 1) Hole(s, g); s.Door(0, m - 0.42f, m + 0.42f, 0.7f); Stock(s, kind); Dress.Back(s, Of(kind)); var extra = new Layout.Gap { side = 1, a = m - 0.42f, b = m + 0.42f, lo = y - 1, hi = y + 2.02f, door = true }; gaps = gaps.FindAll(g => g.side != 1); gaps.Add(extra); Lamp(s, 0.8f, 4.5f);
            }
            var l = new Layout(Holder(root, "shop floor"), S, y, top, seed * 17 + 3); foreach (var g in gaps) Hole(l, g); var (covering, a_, b_) = kind switch { 1 or Kebab or Chippy or Pizza or 3 => ("tiles", "#b5b1a6", "#8f8b80"), 5 or 0 or 9 => ("check", "#c9c4b6", "#3d4144"), TownShopfronts.Jeweller or TownShopfronts.Bookies or 20 => ("carpet", "#3c4657", "#333c4b"), TownShopfronts.Sofas or 15 or TownShopfronts.Tattoo => ("boards", "#8a6a48", "#6f5338"), TownShopfronts.Gym => ("resin", "#2c2e31", "#26282b"), _ => ("bigtiles", "#a9a698", "#98958a") };
            if (kind != Let) InteriorKit.Box(shell, "floor covering", new Vector3(S.xMin, y, S.yMin), new Vector3(S.xMax, y + 0.005f, S.yMax), skin.Like(covering, a_, b_, covering is "carpet" ? 0.02f : 0.35f));
            if (kind is 1 or Kebab or Chippy or Pizza or 0) foreach (bool e in new[] { false, true }) if (!gaps.Exists(g => g.side == (e ? 2 : 3))) InteriorKit.Box(shell, "tiled wall", new Vector3(e ? S.xMax - 0.008f : S.xMin, y, S.yMin), new Vector3(e ? S.xMax : S.xMin + 0.008f, y + 1.45f, S.yMax), skin.Like(kind == 1 ? "tiles" : "metro", kind == Kebab ? "#8f2f26" : "#d6d5cc", "#8f8c80", 0.7f));
            int till = door > S.center.x ? 3 : 2, other = till ^ 1; // the till's across from the door
            switch (kind)
            {
                case Corner: case TownShopfronts.Booze: case TownShopfronts.Pounds: case 4: Grocer(l, kind, till, other); break;
                case 0: case 1: case 8: case 5: Food(l, kind, till, other); break;
                case Kebab: case Pizza: case Chippy: Takeaway(l, kind); break;
                case 3: for (int i = 0; i < 9; i++) l.Wall("trade.washers", i % 2 == 0 ? 2 : 3, 0, 0, 0.5f); l.Mid("trade.waitchairs", S.center, 90, false, 0.05f); l.Mid("trade.waitchairs", S.center + Vector2.up * 1.8f, 90, false, 0.05f); l.Wall("trade.vending", 1, 0.5f); l.Any("furn.boxes"); l.Hang("home.clock"); l.Hang("trade.noticeboard", -1, 2, 3, 0); break;
                case 9: case TownShopfronts.Tattoo: Barber(l, kind, till, other); break;
                case 6: Hardware(l, till, other); break;
                case 11: Pets(l, till, other); break;
                case 15: for (int i = 0; i < 4; i++) l.Wall("trade.techwall", i % 2 == 0 ? other : till, 0.3f, 0, 0.4f, 0.015f, true); for (int i = 0; i < 3; i++) l.Mid("trade.phonetable", new Vector2(S.center.x, S.yMin + 1.3f + i * 2.1f), 90, false, 0.45f); l.Any("trade.watchcase", -1, 0, 0.5f, 1, other, till); l.Any("trade.phonetable", 0.5f, 0, 0.5f, other, 1); Till(l, till, false); l.Any("trade.watchcase", -1, 0, 0.4f, 1, 0, other); foreach (var id in new[] { "home.telly_big", "home.hifi", "home.console", "home.laptop" }) { var k = l.Any("home.sideboard", -1, 0, 0.4f, other, 1, 0, till); if (!k.ok) break; l.Top(k, id, -0.35f); l.Top(k, l.Pick("home.telly_small", "home.hifi", "home.laptop"), 0.4f); } l.Hang("trade.cctv", 1, 1, 2); break;
                case 20: for (int i = 0; i < 3; i++) { int s = i % 2 == 0 ? till : other; float z = S.yMin + 1.2f + i * 1.9f, x = s == 2 ? S.xMax - 1.25f : S.xMin + 1.25f; var k = l.Mid("trade.officedesk", new Vector2(x, z), s == 2 ? 270 : 90, false, 0.02f); if (k.ok) l.Mid("trade.officechair", new Vector2(x + (s == 2 ? 0.78f : -0.78f), z), s == 2 ? 270 : 90); } l.Any("trade.waitchairs", 1, 0, 0.3f, other, till); l.Any("trade.filing", -1, 0, 0.3f, 1, 2, 3); l.Any("trade.filing", -1, 0, 0.3f, 1, 2, 3); l.Any("trade.copier", -1, 0, 0.3f, 1, 2, 3); l.Any("trade.watercooler", -1, 0, 0.2f); l.Hang("trade.noticeboard", -1, 2, 3, 1); l.Hang("trade.noticeboard", -1, 2, 3, 1); l.Hang("trade.whiteboard", -1, 1, 2, 3); l.Any("home.plant", 1, 0, 0, 0, 2, 3); break;
                case TownShopfronts.Bookies: Till(l, 1, false); for (int i = 0; i < 5; i++) l.Wall("trade.bookies", other, 0.15f + i * 0.2f, 0, 0.6f); l.Hang("trade.betscreens", 0.5f, till); l.Hang("trade.betscreens", 0.9f, till, other); for (int i = 0; i < 2; i++) { var k = l.Mid("trade.pubtable", new Vector2(S.center.x + (till == 2 ? 0.9f : -0.9f), S.yMin + 2.4f + i * 1.7f), 0, false, 0.3f); if (k.ok) foreach (int e in new[] { -1, 1 }) l.Mid("home.stool", new Vector2(k.at.x, k.at.z + e * 0.62f), l.Rnd(0, 90)); } l.Any("trade.cashpoint", 1, 0, 0.5f, 0, till, other); l.Hang("home.clock", -1, 1); break;
                case TownShopfronts.Gym: Till(l, till, false); foreach (var id in new[] { "trade.dumbbells", "trade.weightbench", "trade.weightbench", "trade.dumbbells", "trade.vending", "trade.watercooler" }) l.Any(id, -1, 0, 0.4f, other, 1, till); for (int i = 0; i < 3; i++) l.Mid("trade.weightbench", new Vector2(S.center.x, S.yMin + 1.5f + i * 2.3f), 90, false, 0.5f); l.Mid("trade.punchbag", new Vector2(S.xMin + 1, S.yMin + 1), 0, false, 0.5f); l.Hang("home.mirror", 0.3f, other); l.Hang("home.mirror", 0.7f, other); l.Hang("home.clock"); l.Hang("home.post_box"); break;
                case TownShopfronts.Sofas: Till(l, till, false); foreach (var id in new[] { "home.settee3_b", "home.settee3_a", "home.bed_double_c", "home.wardrobe_b", "home.settee2_b", "home.armchair_b", "home.sideboard", "home.bed_double_a", "home.bookcase_b", "home.drawers_b", "home.armchair_c" }) l.Any(id, -1, 0, 0.35f, other, 1, till, 0); for (int i = 0; i < 3; i++) { var at = new Vector2(S.center.x, S.yMin + 1.6f + i * 2.2f); l.Mid(l.Pick("home.table_b", "home.coffeetable_b", "home.armchair_a"), at, l.Odds(0.5f) ? 0 : 90, false, 0.5f); } foreach (var id in new[] { "home.standardlamp", "home.mirror", "home.pic_abst_a", "home.pic_abst_b", "home.pic_sea" }) if (id == "home.standardlamp") l.Any(id, 0); else l.Hang(id); break;
                case TownShopfronts.Jeweller: Till(l, 1, false); for (int i = 0; i < 6; i++) { var k = l.Wall("trade.watchcase", i % 2 == 0 ? other : till, 0.1f + 0.3f * (i / 2), 0, 0.55f); l.Top(k, l.Pick("trade.bust", "trade.coins", "trade.bust"), 0, 0, 0, 0.95f); } l.Any("furn.safe", -1, 0, 0.3f, 1); l.Any("home.armchair_c", -1, 0, 0.4f, 0, other); l.Hang("trade.cctv", 1, 1, 2); l.Hang("home.mirror_hall"); break;
                case Let: foreach (var id in new[] { "furn.stepladder", "furn.boxes", "furn.paint", "furn.boxes", "furn.crate", "fit.counter", "fit.wallbay", "furn.suitcase" }) if (l.Odds(0.75f)) l.Any(id, -1, 0, 0.3f); break;
            }
            // The back of the window is boarded in, as it is in a shop with a display in it: what goes on that side of the boards.
            if (kind != Let) { l.Hang("trade.noticeboard", -1, 0); foreach (var id in kind == TownShopfronts.Gym || kind == TownShopfronts.Bookies || kind == 9 ? new[] { "home.post_box", "home.post_ball" } : kind == 11 ? new[] { "trade.pet_post", "trade.pet_post" } : new[] { "home.pic_bridge", "home.post_band" }) l.Hang(id, -1, 0); }
            l.Hang("home.fusebox", 1, 1, 2, 3); bool old = skin.old; Skin.Tubes(shell, S, y, top, old ? 2.9f : 2.6f, old ? 0 : 1, kind is 0 or 5 or TownShopfronts.Jeweller or TownShopfronts.Tattoo ? new Color(1f, 0.90f, 0.74f) : new Color(0.94f, 0.97f, 1f), 1.9f, skin.Wear, seed);
            if (kind != Let) Dress.Front(l, skin, Of(kind), skin.Wear, !old);
        }
        static Dress.For Of(int kind) => kind switch { Kebab or Pizza or Chippy => Dress.For.Takeaway, 9 or TownShopfronts.Tattoo or TownShopfronts.Gym or TownShopfronts.Bookies or 3 => Dress.For.Barber, 11 => Dress.For.Pets, 6 => Dress.For.Tools, 20 => Dress.For.Office, Corner or 0 or 1 or 4 or 5 or 8 or TownShopfronts.Booze or TownShopfronts.Pounds => Dress.For.Food, _ => Dress.For.Other };
        static Transform Holder(Transform root, string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }
        static void Hole(Layout l, Layout.Gap g) { if (g.door) l.Door(g.side, g.a, g.b, 0.85f); else l.gaps.Add(g); }
        static void Lamp(Layout l, float strong, float far) { if (strong <= 0) return; var go = new GameObject("light"); go.transform.SetParent(l.root, false); go.transform.localPosition = new Vector3(l.r.center.x, l.top - 0.2f, l.r.center.y); var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(0.92f, 0.96f, 1f); li.range = far; li.intensity = strong; li.shadows = LightShadows.None; }

        // ------------------------------------------------------------------------------------------ pieces
        /// <summary>The counter with somebody's room to stand behind it, the till on it, and the cupboard on the wall. Near the front if it's on a side wall.</summary>
        internal static Layout.Spot Till(Layout l, int side, bool smokes, bool glass = false)
        {
            var S = l.r; bool wide = side < 2; float len = wide ? S.width : S.height; Layout.Spot c = default; string big = glass ? "fit.counter" : "fit.counter_plain", small = glass ? "fit.counter_small" : "fit.counter_small_plain";
            foreach (var (id, half, off) in new[] { (big, 0.95f, 1.27f), (small, 0.56f, 1.10f) }) for (int k = 0; k < 7 && !c.ok; k++)
            {
                if (len < half * 2 + 0.05f) break; float u = wide ? S.center.x + (k % 2 == 0 ? 1 : -1) * 0.25f * k : S.yMax - half - 0.30f - 0.30f * k; var at = side == 0 ? new Vector2(u, S.yMax - off) : side == 1 ? new Vector2(u, S.yMin + off) : side == 2 ? new Vector2(S.xMax - off, u) : new Vector2(S.xMin + off, u); float d = off - 0.38f; var behind = side == 1 ? new Rect(u - half, S.yMin, half * 2, d) : side == 0 ? new Rect(u - half, S.yMax - d, half * 2, d) : side == 2 ? new Rect(S.xMax - d, u - half, d, half * 2) : new Rect(S.xMin, u - half, d, half * 2);
                if (!l.Free(behind)) continue; c = l.Mid(id, at, Layout.Yaw(side)); if (c.ok) { l.Keep(behind); float w = ((wide ? u - S.xMin : u - S.yMin) - half) / Mathf.Max(0.01f, len - half * 2); if (smokes) l.Wall("fit.tobacco", side, w, 1.0f, 0, 0.015f, true, 0.6f); else l.Wall("trade.noticeboard", side, w, 0, 0, 0.015f, true, 1); }
            }
            if (!c.ok) c = l.Any(small, 1, 0, 0.3f, side, side ^ 1, 1, 0); if (c.ok) { l.Top(c, "fit.till", c.b.size.x > 1.5f ? 0.35f : -0.1f); if (c.b.size.x > 1.5f && l.Odds(0.7f)) l.Top(c, "shop.counter_b", -0.06f, 0.08f, l.Rnd(0, 360)); } return c;
        }
        /// <summary>Two metres of wall shelving, both bays filled.</summary>
        static bool Bay(Layout l, int side, float want, string a, string b) { var s = l.Wall("fit.wallbay", side, want, 0, 0.65f); if (!s.ok) return false; l.Fill(s, Full(l, a), -0.5f); l.Fill(s, Full(l, b), 0.5f); Stores.Offers(l, s); return true; }
        /// <summary>By the name of what's on it: one of the ways it's been stacked.</summary>
        static string Full(Layout l, string of) => of.StartsWith("trade.", StringComparison.Ordinal) || of.StartsWith("shop.", StringComparison.Ordinal) ? of : "it.stock." + of + (l.Odds(0.5f) ? "_b" : "");
        static bool Aisle(Layout l, Vector2 at, float yaw, params string[] of) { var s = l.Mid("fit.gondola", at, yaw, false, 0.42f); if (!s.ok) return false; for (int i = 0; i < 4; i++) l.Fill(s, Full(l, of[(i + (int)(l.Rnd() * of.Length)) % of.Length]), i % 2 == 0 ? -0.5f : 0.5f, i < 2 ? 0 : 180); if (l.Odds(0.6f)) l.Fill(s, "shop.offers_mid", 0, l.Odds(0.5f) ? 0 : 180); Stores.Ends(l, s, of[0].StartsWith("trade.", StringComparison.Ordinal) ? "trade.fill_petsend" : of[0].StartsWith("shop.", StringComparison.Ordinal) ? "shop.fill_toolend" : l.Pick("it.stock.end_a", "it.stock.end_b")); return true; }
        static void Stock(Layout l, int kind)
        {
            bool food = kind is Corner or 0 or 1 or 4 or 5 or 8 or Kebab or Pizza or Chippy or TownShopfronts.Booze or TownShopfronts.Pounds; for (int i = 0; i < 2; i++)
            {
                var s = l.Any("fit.racking", i, 0, 0.5f, 1, 2, 3); if (!s.ok) s = l.Any("furn.shelving", -1, 0, 0.4f, 1, 2, 3); if (!s.ok) break; bool big = s.id == "fit.racking"; var at = big ? new[] { 0.153f, 0.733f, 1.313f } : new[] { 0.108f, 0.528f, 0.948f, 1.368f }; foreach (float up in at) foreach (float x in big ? new[] { -0.44f, 0.44f } : new[] { 0f }) { string id = kind switch { 6 => l.Pick("furn.toolbox", "furn.paint", "furn.oil", "furn.jerrycan"), 11 => l.Pick("trade.kib_stack", "trade.carrier_s", "furn.paint"), _ => l.Pick("furn.crate", "furn.paint", "furn.crate", "home.toybox") }; if (food) id = l.Pick("furn.crate", "trade.pizzaboxes", "trade.subbox"); if (l.Odds(0.8f)) l.Rest(s, id, x, 0, up, 0.52f); }
            }
            if (food) l.Any("fit.rollcage", -1, 0, 0.3f); l.Any("furn.boxes", -1, 0, 0.1f); l.Any("furn.boxes", -1, 0, 0.1f); if (kind is Kebab or Pizza or Chippy or 1) l.Any("furn.freezer", -1, 0, 0.4f); if (l.Odds(0.5f)) l.Any("furn.safe", 1, 0, 0.3f); l.Any("furn.locker", 0, 0, 0.3f); l.Any("furn.stepladder"); l.Any("home.bin"); l.Hang("home.coathooks"); l.Hang("home.clock");
        }

        // ------------------------------------------------------------------------------------------ trades
        static void Grocer(Layout l, int kind, int till, int other)
        {
            var S = l.r; bool booze = kind == TownShopfronts.Booze, chemist = kind == 4, pound = kind == TownShopfronts.Pounds; var c = Till(l, till, !chemist && !pound, !chemist); if (c.ok && c.b.size.x > 1.5f) { if (!chemist) l.Fill(c, "it.stock.sweets", 0); l.Top(c, l.Pick("shop.counter_a", "shop.counter_c"), -0.52f); }
            if (!chemist) { var m = l.Wall("fit.multideck", 1, 0.5f, 0, 0.7f); if (!m.ok) m = l.Any("fit.multideck", 0, 0, 0.7f, other, till); l.Fill(m, "it.stock.chiller", 0); for (int i = 0; i < (booze ? 3 : 1); i++) { var f = l.Any("fit.drinks", 0, 0, 0.6f, 1, other, till); l.Fill(f, "it.stock.fridge", 0); } }
            string A() => booze ? "wall_booze" : chemist ? "wall_house" : pound ? l.Pick("wall_house", "wall_food", "wall_house") : l.Pick("wall_food", "wall_food", "wall_house", "wall_booze"); foreach (int side in new[] { other, till, 1, 0 }) for (int i = 0; i < 6; i++) if (!Bay(l, side, 0, A(), A())) break;
            if (!booze && !chemist) { var n = l.Any("fit.newsrack", 1, 0, 0.5f, other, 0, till); var ice = l.Any("fit.icecream", 1, 0, 0.5f, other, 0, till); l.Fill(ice, "it.stock.frozen", 0); }
            // Down the middle: as many runs as leave room to pass with a basket.
            var mix = booze ? new[] { "crisps", "crisps", "tins" } : chemist ? new[] { "clean" } : pound ? new[] { "clean", "crisps", "tins" } : new[] { "tins", "crisps", "cupboard", "clean" }; for (float x = S.xMin + 1.45f; x < S.xMax - 1.3f; x += 0.15f) for (float z = S.yMin + 1.95f; z < S.yMax - 1.3f; z += 0.15f) Aisle(l, new Vector2(x, z), 90, mix);
            l.Any("fit.baskets", 1, 0, 0, 0, other, till); l.Hang("trade.cctv", 1, 1, other);
        }
        static void Food(Layout l, int kind, int till, int other)
        {
            var S = l.r;
            if (kind == 1) { bool tiny = S.width * S.height < 12; if (tiny) Till(l, other, false); Layout.Spot b = l.Mid("trade.butcher", new Vector2(till == 2 ? S.xMax - 0.95f : S.xMin + 0.95f, S.center.y), 0); if (!b.ok) b = l.Any("trade.butcher", 0.5f, 0, 0.6f, till, 1, other); if (!tiny) Till(l, other, false); if (tiny && !b.ok) l.Any("trade.breadrack", 0.5f, 0, 0.3f); var f = l.Any("fit.drinks", 0, 0, 0.6f, other, 1); l.Fill(f, "it.stock.fridge", 0); l.Any("furn.freezer", -1, 0, 0.4f, 1, other, till); l.Hang("home.clock", -1, 1, 2, 3); return; }
            var t = Till(l, kind == 5 ? 1 : till, false);
            if (kind == 0) { for (int i = 0; i < 4; i++) l.Any("trade.breadrack", -1, 0, 0.5f, till, 1, other); l.Top(t, "trade.chips", -0.5f); var f = l.Any("fit.drinks", 0, 0, 0.6f, other, 1); l.Fill(f, "it.stock.fridge", 0); Tables(l, 2, other); }
            if (kind == 8) { for (int i = 0; i < 6; i++) l.Any("trade.vegstand", -1, 0, 0.6f, other, 1, till, 0); for (float z = S.yMin + 1.6f; z < S.yMax - 1.4f; z += 0.3f) l.Mid("trade.vegstand", new Vector2(S.center.x, z), 90, false, 0.45f); l.Any("trade.breadrack", -1, 0, 0.5f); l.Any("furn.crate"); l.Any("furn.crate"); }
            if (kind == 5) { var f = l.Any("fit.drinks", 0, 0, 0.6f, 1, other, till); l.Fill(f, "it.stock.fridge", 0); l.Any("trade.breadrack", 1, 0, 0.5f, 1, till); l.Top(t, "home.kettle", -0.3f); l.Top(t, "home.toaster", -0.65f); Tables(l, 8, other); l.Hang("home.pic_sea"); l.Hang("home.pic_bridge"); l.Hang("home.clock"); }
        }
        /// <summary>Tables and chairs wherever there's room for them.</summary>
        static void Tables(Layout l, int many, int side)
        {
            var S = l.r; for (float z = S.yMax - 1.3f; z > S.yMin + 1.2f && many > 0; z -= 0.25f) foreach (float x in side == 2 ? new[] { S.xMax - 0.75f, S.xMin + 0.75f, S.center.x } : new[] { S.xMin + 0.75f, S.xMax - 0.75f, S.center.x })
            { if (many <= 0) break; var k = l.Mid("home.table_a", new Vector2(x, z), 90, false, 0.25f); if (!k.ok) k = l.Mid("trade.pubtable", new Vector2(x, z), 0, false, 0.45f); if (!k.ok) continue; many--; float e = k.b.extents.x * (k.yaw == 90 ? 1 : 0.9f) + 0.27f; foreach (int s in new[] { 1, -1 }) l.Mid("home.chair_a", new Vector2(x, z + s * e), s > 0 ? 180 : 0); if (l.Odds(0.5f)) l.Top(k, "trade.chips", 0.1f); }
        }
        static void Takeaway(Layout l, int kind)
        {
            // Everything's across the back: what's cooked against the wall, somebody's room to work, the counter, and you.
            var S = l.r; float z = Mathf.Max(S.yMin + 2.05f, S.yMin + S.height * 0.42f); string across = kind == Chippy ? "trade.chipcounter" : "trade.servery"; var gap = l.gaps.Find(g => g.door && g.side == 1); bool leftOpen = gap.door && (gap.a + gap.b) / 2 < S.center.x; Layout.Spot c = default;
            foreach (string id in new[] { across, "trade.servery", "fit.counter_plain", "fit.counter_small_plain" }) { if (c.ok) break; for (int k = 0; k < 4 && !c.ok; k++) { float w = Plant.Get(id).bounds.size.x, x = leftOpen ? S.xMax - w / 2 - 0.02f : S.xMin + w / 2 + 0.02f; c = l.Mid(id, new Vector2(x, z + 0.2f * k), 0); } }
            if (!c.ok) Till(l, leftOpen ? 2 : 3, false); // a shop no bigger than a bus shelter: a short counter at the side
            if (c.ok) { float left = S.width - c.b.size.x; if (left > 0.75f + 1.9f + 0.1f) { float x = leftOpen ? S.xMax - c.b.size.x - 1.0f : S.xMin + c.b.size.x + 1.0f; var q = l.Mid("fit.counter_plain", new Vector2(x, c.at.z), 0); l.Top(q, "fit.till", 0.3f); } else l.Rest(c, "fit.till", c.b.extents.x - 0.45f, 0, c.b.size.y > 1.4f ? 0.93f : 0.93f, 9); }
            if (kind == Pizza) { var o = l.Any("trade.pizzaoven", 0.5f, 0, 0.5f, 1, 2, 3); l.Any("trade.grill", -1, 0, 0.4f, 1, 2, 3); l.Any("fit.racking", 0, 0, 0.4f, 1, 2, 3); } else if (kind == Kebab) { l.Any("trade.kebabspit", 0.5f, 0, 0.5f, 1); l.Any("trade.kebabspit", 0.7f, 0, 0.5f, 1); l.Any("trade.grill", 0.2f, 0, 0.5f, 1, 2, 3); } else { l.Any("trade.grill", 0.3f, 0, 0.5f, 1); l.Any("furn.freezer", 0, 0, 0.4f, 1, 2, 3); }
            string menu = kind == Chippy ? "trade.menu_chippy" : kind == Pizza ? "trade.menu_pizza" : "trade.menu_kebab"; if (!l.Hang(menu, 0.2f, 1).ok) l.Hang(menu, 0.2f, 2, 3); if (!l.Hang(menu, 0.8f, 1).ok) l.Hang(menu, 0.5f, 3, 2); float front = c.ok ? c.at.z + 0.6f : S.center.y; l.Zone(Rect.MinMaxRect(S.xMin, front, S.xMax, S.yMax), 1); var f = l.Any("fit.drinks", 0, 0, 0.6f, 2, 3); l.Fill(f, "it.stock.fridge", 0); l.Any("trade.waitchairs", 0.5f, 0, 0.3f, 2, 3, 0); if (S.yMax - front > 2.6f) Tables(l, 2, 2); l.Any("trade.bandit", 1, 0, 0.4f, 0, 2, 3); l.Any("home.bin", 1, 0, 0, 0, 2, 3); l.Hang("home.post_ball", -1, 2, 3); l.Hang("home.clock", -1, 2, 3); l.Whole();
        }
        static void Barber(Layout l, int kind, int till, int other)
        {
            var S = l.r; int n = 0; for (int i = 0; i < 5; i++) { var s = l.Wall("trade.barberstation", other, 0.05f + i * 0.24f, 0, 0.2f); if (!s.ok) continue; float x = other == 2 ? S.xMax - 1.15f : S.xMin + 1.15f; l.Mid("trade.barberchair", new Vector2(x, s.at.z), other == 2 ? 90 : 270); n++; }
            l.Any("trade.reception", 1, 0, 0.3f, till, 1); for (int i = 0; i < 2; i++) l.Any("trade.waitchairs", -1, 0, 0.35f, till, 0, 1); l.Any("trade.watercooler", -1, 0, 0.2f, 1, till); l.Any("home.coathooks"); l.Hang("home.coathooks", -1, till, 1); for (int i = 0; i < 3; i++) l.Hang(l.Pick("home.post_band", "home.post_box", "home.post_ball", "home.post_car"), -1, till, 1); l.Hang("home.clock", -1, 1, till); l.Any("home.plant", 1, 0, 0, 0, till);
        }
        static void Hardware(Layout l, int till, int other)
        {
            var S = l.r; Till(l, till, false); string A() => l.Pick("shop.fill_tool_a", "shop.fill_tool_b", "shop.fill_tool_c"); foreach (int side in new[] { other, 1, till }) for (int i = 0; i < 5; i++) if (!Bay(l, side, 0, A(), A())) break;
            for (float z = S.yMin + 1.9f; z < S.yMax - 1.7f; z += 0.25f) Aisle(l, new Vector2(S.center.x, z), 90, "shop.fill_toolmid_a", "shop.fill_toolmid_b"); foreach (var id in new[] { "furn.mower", "furn.gardentools", "furn.stepladder", "furn.compost", "furn.bbq", "furn.gasbottle", "furn.toolchest", "furn.jack" }) l.Any(id, -1, 0, 0.3f); l.Hang("furn.pegboard", -1, till, other); l.Hang("furn.pegboard", -1, till, other);
        }
        static void Pets(Layout l, int till, int other)
        {
            var S = l.r; var c = Till(l, till, false); l.Top(c, "trade.brush", -0.5f); string A() => l.Pick("trade.fill_pets_a", "trade.fill_pets_b", "trade.fill_pets_c"); foreach (int side in new[] { other, till, 1 }) for (int i = 0; i < 4; i++) if (!Bay(l, side, 0, A(), A())) break;
            foreach (var id in new[] { "trade.collarstand", "trade.kib_stack", "trade.tagmachine", "trade.kib_stack", "trade.kennel" }) l.Any(id, -1, 0, 0.4f, other, 1, till, 0); for (float z = S.yMin + 1.5f; z < S.yMax - 1.3f; z += 0.3f) l.Mid(l.Pick("trade.kib_stack", "trade.carrier_l", "trade.dogbed_l", "trade.dogbed_m"), new Vector2(S.center.x, z), 90, false, 0.5f); l.Hang("trade.pet_post", -1, till, 1, other);
        }
    }
}
