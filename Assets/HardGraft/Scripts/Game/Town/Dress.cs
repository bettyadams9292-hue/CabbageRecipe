using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What makes a room somebody's shop (Leeko, 1 January: "interiors feel 5/10"): a mat where you come in, the opening times by the door, posters for what they sell, a box half unpacked, boards over the aisles, and everything
    /// that's on a real ceiling. Done last, in whatever room's left, by the same rules as the furniture, so nobody's way is blocked. Models: Tools/Vehicles/workshop/dress.py.
    /// </summary>
    public static class Dress
    {
        public enum For { Food, Takeaway, Barber, Pets, Cars, Grow, Tools, Office, Other }
        static string[] Bills(For k) => k switch
        {
            For.Food => new[] { "cola", "crisp", "brew", "lotto", "clarts", "ale", "crisp", "gnome_s" }, For.Takeaway => new[] { "cola", "fight", "gig", "pizza", "doner", "chippy", "footy" }, For.Barber => new[] { "shave", "gig", "time", "fight", "footy" }, For.Pets => new[] { "scran_f", "fetch_f", "groom_f", "gnome_s", "scran_l" },
            For.Cars => new[] { "loud_l", "loud_f", "loud", "graft", "gym" }, For.Grow => new[] { "lamp_f", "feed_f", "lamp_l", "gig" }, For.Tools => new[] { "graft_f", "graft_l", "graft", "gnome_s", "ale" }, For.Office => new[] { "sofa_f", "time_f", "sun_f" }, _ => new[] { "sofa_f", "gig", "time_f", "lotto", "footy" }
        };
        static string Box(For k) => k switch { For.Pets => "pet", For.Grow => "grow", For.Tools or For.Cars => "tool", _ => "food" };
        /// <summary>Near enough to a place along a wall, for something hung at its own height.</summary>
        static Layout.Spot At(Layout l, string id, int side, float u, float tol = 0.8f) { float w = Plant.Size(id).x, from = side < 2 ? l.r.xMin : l.r.yMin, len = l.Length(side); return w <= 0 || len <= w ? default : l.Wall(id, side, Mathf.Clamp01((u - from - w / 2) / (len - w)), 0, 0, 0.004f, true, tol); }

        /// <summary>The part you're let into.</summary>
        public static void Front(Layout l, Skin skin, For what, float worn, bool grid)
        {
            var S = l.r; float size = S.width * S.height; var bills = Bills(what); int first = (int)(l.Rnd() * bills.Length); bool smart = worn < 0.4f, rough = worn > 0.62f;
            // By the door: something to wipe your feet on, when they're open, and who'll be watching you.
            foreach (var g in l.gaps.FindAll(q => q.door && q.side == 0)) { float u = (g.a + g.b) / 2; l.Mid(rough && l.Odds(0.5f) ? "shop.coir" : "shop.mat", new Vector2(u, S.yMax - 0.48f), 0, true); var n = At(l, l.Pick("shop.notes_a", "shop.notes_b", "shop.notes_c"), 0, g.a > S.center.x ? g.a - 0.45f : g.b + 0.45f); if (!n.ok) l.Hang(l.Pick("shop.notes_a", "shop.notes_b"), 1, 2, 3); }
            foreach (var g in l.gaps.FindAll(q => q.door && q.side != 0)) { float u = (g.a + g.b) / 2; At(l, "shop.exit", g.side, u, 0.3f); At(l, "shop.staffonly", g.side, g.a > (g.side < 2 ? S.center.x : S.center.y) ? g.a - 0.25f : g.b + 0.25f, 0.6f); break; }
            l.Any("shop.extinguisher", 1, 0, 0.2f, 0, 2, 3, 1); if (size > 14) l.Hang("shop.aidbox", -1, 1, 2, 3); for (int i = 0; i < (smart ? 1 : 2); i++) l.Hang("shop.conduit", -1, 1, 2, 3);
            int many = Mathf.Clamp(Mathf.RoundToInt(size / 9), 2, 7); for (int i = 0; i < many; i++) l.Hang("shop.post_" + bills[(first + i) % bills.Length], -1, (int)(l.Rnd() * 2.99f) + 1, 2, 3, 0); if (what is For.Food or For.Other && l.Odds(0.6f)) l.Hang("shop.cardsad", -1, 0, 2, 3); if (rough && l.Odds(0.5f)) l.Hang("shop.card_sale", -1, 0, 2, 3); else if (what is For.Food or For.Pets or For.Tools) l.Hang("shop.card_half", -1, 0, 2, 3); if (l.Odds(0.35f)) l.Hang("shop.staffad", -1, 1, 2, 3); if (what == For.Takeaway || what == For.Food && l.Odds(0.3f)) l.Hang("shop.flykiller", -1, 1, 2, 3);
            // On the floor, if there's the room: the delivery they're halfway through, the bin of things for a quid, a pallet of whatever's on offer.
            // High walls in a shed of a shop: pictures as big as a door.
            if (l.top - l.y > 3.3f) for (int i = 0; i < 4; i++) l.Hang("shop.post_" + (what switch { For.Pets => l.Pick("scran", "fetch", "groom"), For.Cars => "loud", For.Grow => l.Pick("lamp", "feed"), _ => "graft" }) + "_x", -1, 1 + i % 3, 1 + (i + 1) % 3, 1 + (i + 2) % 3);
            string b = Box(what); if (what is not (For.Barber or For.Office or For.Takeaway)) { for (int i = 0; i < (size > 40 ? 3 : size > 16 ? 1 : 0); i++) l.Any(l.Pick("shop.open_" + (b == "food" ? "crisp" : b), "shop.boxes_" + b), -1, 0, 0.7f); if (size > 30) for (int i = 0; i < 8; i++) { var at = new Vector2(l.Rnd(S.xMin + 1.2f, S.xMax - 1.2f), l.Rnd(S.yMin + 1.4f, S.yMax - 1.6f)); var c = l.Mid(what == For.Pets ? "trade.dump_toys" : b == "tool" ? "shop.dump_tool" : what == For.Other ? "home.coffeetable_b" : "shop.pallet_" + l.Pick("cola", "bean"), at, l.Rnd(-4, 4), false, 0.62f); if (c.ok) break; } }
            if (l.Odds(rough ? 0.45f : 0.18f)) for (int i = 0; i < 6; i++) if (l.Mid("shop.wetsign", new Vector2(l.Rnd(S.xMin + 0.6f, S.xMax - 0.6f), l.Rnd(S.yMin + 0.8f, S.yMax - 0.9f)), l.Rnd(0, 360), false, 0.30f).ok) break;
            Overhead(l, what, worn, grid);
        }
        /// <summary>The part you're not: cages in off the van, flattened boxes.</summary>
        public static void Back(Layout l, For what)
        {
            string b = Box(what); var c = l.Any("fit.rollcage", -1, 0, 0.3f); if (c.ok) l.Fill(c, "shop.cage_" + b, 0); l.Any("shop.boxes_" + b, -1, 0, 0.3f); l.Any("shop.cardboard", -1, 0, 0.1f); l.Any("shop.open_" + (b == "food" ? "crisp" : b), -1, 0, 0.2f); l.Hang("shop.conduit"); l.Hang("shop.extinguisher"); foreach (var g in l.gaps.FindAll(q => q.door && q.side == 1)) At(l, "shop.exit", 1, (g.a + g.b) / 2, 0.3f); Look(l, "shop.smoke", new Vector2(l.r.center.x + 0.4f, l.r.center.y + 0.3f), false);
        }
        static readonly List<Vector2> up = new List<Vector2>();
        static bool Look(Layout l, string id, Vector2 at, bool grid, float clear = 0.55f)
        {
            if (grid) { at.x = Mathf.Round(at.x / 0.6f) * 0.6f + 0.3f; at.y = Mathf.Round(at.y / 0.6f) * 0.6f + 0.3f; } var half = Plant.Size(id) / 2; if (at.x - half.x < l.r.xMin + 0.05f || at.x + half.x > l.r.xMax - 0.05f || at.y - half.z < l.r.yMin + 0.05f || at.y + half.z > l.r.yMax - 0.05f) return false; foreach (var q in up) if (Mathf.Abs(q.x - at.x) < clear + half.x && Mathf.Abs(q.y - at.y) < clear + half.z) return false; up.Add(at); return l.Ceiling(id, at, 0).ok;
        }
        static void Overhead(Layout l, For what, float worn, bool grid)
        {
            // Not through a lamp: where they are is asked of the room itself.
            up.Clear(); var S = l.r; var room = l.root.parent; if (room != null) foreach (var li in room.GetComponentsInChildren<Light>()) if (li.type == LightType.Spot) { var p = room.InverseTransformPoint(li.transform.position); up.Add(new Vector2(p.x, p.z)); } float high = l.top - l.y, size = S.width * S.height;
            if (high > 3.3f)
            {
                int ducts = Mathf.Clamp((int)(S.width / 7), 1, 3); for (int i = 0; i < ducts; i++) { float x = S.xMin + S.width * (i + 0.5f) / ducts + 0.9f; for (float z = S.yMin + 1.7f; z < S.yMax - 1.6f; z += 3.0f) if (x < S.xMax - 0.4f) l.Ceiling("shop.duct", new Vector2(x, z), 0); }
                string[] over = what switch { For.Pets => new[] { "shop.sign_scran", "shop.sign_treats", "shop.sign_beds" }, For.Cars => new[] { "shop.sign_tyres", "shop.sign_body", "shop.sign_noise" }, For.Grow => new[] { "shop.sign_feed", "shop.sign_lights", "shop.sign_pots" }, For.Tools => new[] { "shop.sign_hand", "shop.sign_power", "shop.sign_garden", "shop.sign_fixings" }, _ => new[] { "shop.sign_food", "shop.sign_house", "shop.sign_booze" } }; int n = Mathf.Min(over.Length, Mathf.Max(1, (int)(S.width / 2.6f))); for (int i = 0; i < n; i++) l.Ceiling(over[i], new Vector2(S.xMin + S.width * (i + 0.5f) / n, S.center.y + 0.9f), 0); l.Ceiling("shop.sign_tills", new Vector2(S.center.x + S.width * 0.22f, S.yMax - 1.9f), 0);
            }
            else if (worn < 0.55f) { for (int i = 0; i < Mathf.Clamp((int)(size / 14), 1, 4); i++) Look(l, l.Odds(0.4f) ? "shop.cassette" : "shop.vent", new Vector2(l.Rnd(S.xMin, S.xMax), l.Rnd(S.yMin, S.yMax)), grid, 0.45f); for (float x = S.xMin + 1.3f; x < S.xMax; x += 2.7f) for (float z = S.yMin + 1.3f; z < S.yMax; z += 2.9f) Look(l, "shop.sprinkler", new Vector2(x, z), false, 0.3f); Look(l, "shop.speaker", S.center + new Vector2(0.5f, 1.1f), false, 0.35f); }
            else { Look(l, "shop.vent", new Vector2(S.center.x, S.yMin + 0.9f), grid, 0.45f); if (high < 3.0f && S.width > 3.4f && l.Odds(0.45f)) for (float z = S.yMin + 1.0f; z < S.yMax - 0.4f; z += 1.9f) l.Ceiling("shop.bunting", new Vector2(S.center.x, z), 0); }
            Look(l, "shop.smoke", S.center + new Vector2(-0.4f, 0.5f), false, 0.3f); if (size > 40) Look(l, "shop.smoke", S.center + new Vector2(2.4f, -2.2f), false, 0.3f);
        }
    }
}
