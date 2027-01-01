using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What's in a garden shed or a lock-up. Six sorts of owner: tidy, handy, always mending a bike, never threw anything out, hardly uses it, and one or two with something they'd rather you didn't find.
    /// The same one every time in one game; another in another (<see cref="Properties.Save"/>).
    /// </summary>
    public static class Outhouses
    {
        static uint Seed(int who) => TownBuildings.Hash(who, 4177 + Properties.Save * 7907) | 1;
        public static void Shed(Transform root, Rebuilt.Openings has, int room, int who)
        {
            var q = has.rooms[room]; var l = new Layout(root, Rect.MinMaxRect(q.x0 + 0.03f, q.z0 + 0.03f, q.x1 - 0.03f, q.z1 - 0.03f), q.floor, q.top, Seed(who)); float a = 99, b = -99; foreach (var d in has.doors) { float x0 = d.hinge.x, x1 = x0 + d.along.x * d.w; a = Mathf.Min(a, Mathf.Min(x0, x1)); b = Mathf.Max(b, Mathf.Max(x0, x1)); } l.Door(0, a, b, 0.62f); float kind = l.Rnd();
            void Shelves(params string[] on) { var s = l.Wall("furn.shelf_small", 1, l.Odds(0.5f) ? 0 : 1); if (!s.ok) return; var at = new[] { 0.085f, 0.50f, 0.915f, 1.33f }; int k = 0; foreach (var id in on) { var b_ = Plant.Get(id)?.bounds; if (b_ == null || k >= at.Length) break; if (b_.Value.size.x < 0.74f && b_.Value.size.y < (k == 3 ? 0.3f : 0.38f)) l.Top(s, id, l.Rnd(-0.08f, 0.08f), 0, l.Rnd(-12, 12), at[k]); k++; } }
            if (kind < 0.30f) { var w = l.Wall("furn.bench_small", 1, 0.5f); l.Top(w, l.Pick("furn.toolbox", "furn.radio", "furn.paint", "furn.drill"), l.Rnd(-0.3f, 0.3f), 0, l.Rnd(-20, 20)); l.Wall("furn.gardentools", l.Pick(2, 3), 0.3f); l.Any("furn.wateringcan", 1, 0, 0, 2, 3); l.Any("furn.pots", 1, 0, 0, 3, 2); }
            else if (kind < 0.52f) { Shelves("furn.boxes", "furn.paint", "furn.toolbox", "furn.biscuittin"); int s = l.Pick(2, 3); if (!l.Wall("furn.mower", s, 0.5f).ok) l.Wall("furn.gardentools", s, 0.4f); l.Any("furn.compost", 0.5f, 0, 0, 5 - s, 1); l.Any("furn.pots", -1, 0, 0, 5 - s, 1); }
            else if (kind < 0.66f) { l.Mid(l.Pick("furn.bike", "furn.bike_old"), new Vector2(l.r.xMin + 0.38f, l.r.center.y), 0); Shelves("furn.toolbox", "furn.oil", "furn.radio"); l.Any("furn.jerrycan", 0, 0, 0, 1, 2); l.Any("furn.motorwheel", -1, 0, 0, 2, 1); }
            else if (kind < 0.80f) { Shelves("furn.telly", "furn.paint", "furn.biscuittin", "furn.biscuittin"); foreach (var id in new[] { "furn.boxes", "furn.suitcase", "furn.junkbox_open", "furn.deckchair", "furn.stepladder", "furn.gasbottle", "furn.reel", "furn.crate", "furn.bbq" }) l.Any(id, -1, 0, 0, 1, l.Pick(2, 3), 2, 3); }
            else if (kind < 0.95f) { l.Any("furn.gardentools", 0.5f, 0, 0, 1, 2, 3); if (l.Odds(0.6f)) l.Any("furn.compost", -1, 0, 0, 2, 3); if (l.Odds(0.5f)) l.Any("furn.stepladder", -1, 0, 0, 3, 2); if (l.Odds(0.5f)) l.Any("furn.bbq", -1, 0, 0, 2, 3); }
            else { var w = l.Wall("furn.bench_small", 1, 0.5f); l.Top(w, "trade.scales", 0.3f, 0, 15); l.Top(w, "furn.biscuittin", -0.25f, 0, 20); l.Any("furn.holdall", 0.3f, 0, 0, 2, 3); if (l.Odds(0.6f)) l.Any("trade.tent_s", 0, 0, 0, 2, 3); l.Any("furn.boxes", -1, 0, 0, 3, 2); }
            if (l.Odds(0.25f)) l.Any("furn.fishing", -1, 0, 0, 2, 3); if (l.Odds(0.3f)) l.Any("furn.reel", -1, 0, 0, 3, 2); Bulb(l, root, 0.55f);
        }
        public static void Lockup(Transform root, Rebuilt.Openings has, int room, int who)
        {
            const float t = Rooms.Wall; var q = has.rooms[room]; var l = new Layout(root, Rect.MinMaxRect(q.x0 + t, q.z0 + t, q.x1 - t, q.z1 - t), q.floor, Mathf.Min(q.top, q.floor + 2.1f), Seed(who * 7 + room)); bool front = true; foreach (var d in has.doors) { if (d.hinge.x < q.x0 || d.hinge.x > q.x1) continue; front = d.outward.z > 0; l.Door(front ? 0 : 1, d.hinge.x - d.w / 2, d.hinge.x + d.w / 2, 0.5f); } int back = front ? 1 : 0; float kind = l.Rnd();
            void Shelves(params string[] on) { var s = l.Wall("furn.shelving", back, l.Odds(0.5f) ? 0 : 1); if (!s.ok) s = l.Any("furn.shelf_small", 0, 0, 0, 2, 3); if (!s.ok) return; var at = new[] { 0.108f, 0.528f, 0.948f, 1.368f }; for (int k = 0; k < on.Length && k < 4; k++) l.Top(s, on[k], l.Rnd(-0.08f, 0.08f), 0, l.Rnd(-12, 12), at[k]); }
            if (kind < 0.28f) { l.Any("furn.toolchest", 0, 0, 0, back, 2, 3); var w = l.Any("furn.workbench", 0.5f, 0, 0, 2, 3, back); if (w.ok) { l.Top(w, "furn.drill", 0.2f, 0, 40); l.Top(w, "furn.oil", -0.5f, -0.1f, 10); } l.Hang("furn.pegboard", 0.5f, 3, 2, back); l.Any("furn.engine", -1, 0, 0, 3, 2); l.Any("furn.jack", -1, 0, 0, 2, 3); l.Any("furn.tyres", -1, 0, 0, back, 3, 2); l.Any("furn.jerrycan"); }
            else if (kind < 0.50f) { Shelves("furn.toolbox", "furn.oil", "furn.paint", "furn.radio"); l.Any("furn.bike", 0.5f, 0, 0, 2, 3); l.Mid(l.Pick("furn.bike", "furn.bike_old"), new Vector2(l.r.xMin + 0.4f, l.r.center.y), 0); l.Any("furn.motorwheel"); l.Any("furn.engine"); l.Any("furn.battery"); l.Hang("home.post_car"); }
            else if (kind < 0.74f) { Shelves("furn.boxes", "furn.telly", "furn.paint", "furn.biscuittin"); foreach (var id in new[] { "furn.freezer", "home.wardrobe_c", "home.drawers_a", "furn.boxes", "furn.suitcase", "furn.junkbox_open", "furn.stepladder", "home.pouffe", "furn.crate", "furn.deckchair", "furn.tyres", "home.hoover", "furn.boxes" }) l.Any(id, -1, 0, 0, back, 2, 3); }
            else if (kind < 0.90f) { l.Any("furn.boxes", -1, 0, 0, back, 2); if (l.Odds(0.6f)) l.Any("furn.tyres", -1, 0, 0, 3, back); if (l.Odds(0.5f)) l.Any("furn.stepladder", -1, 0, 0, 2, 3); if (l.Odds(0.4f)) l.Any("furn.gasbottle"); }
            else { l.Any("furn.safe", 0, 0, 0, back, 2); l.Any("furn.locker", 1, 0, 0, back, 3); l.Any("furn.locker", 1, 0, 0, back, 3); var w = l.Any("trade.trimbench", 0.5f, 0, 0, 2, 3, back); l.Top(w, "trade.scales", 0.4f); l.Top(w, "trade.package", -0.4f, 0, 15); l.Any("furn.holdall"); l.Any("furn.holdall"); l.Any("furn.freezer"); }
            Bulb(l, root, 0.8f);
        }
        /// <summary>One bare bulb.</summary>
        static void Bulb(Layout l, Transform root, float strong)
        {
            var at = new Vector3(l.r.center.x, l.top - 0.16f, l.r.center.y); var go = new GameObject("light"); go.transform.SetParent(root, false); go.transform.localPosition = at; var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = new Color(1f, 0.85f, 0.64f); li.range = 4.5f; li.intensity = strong; li.shadows = LightShadows.None; InteriorKit.NoShadows(InteriorKit.Sphere(root, "bulb", at, Vector3.one * 0.055f, InteriorKit.Glow(li.color, 1.5f)));
        }
    }
}
