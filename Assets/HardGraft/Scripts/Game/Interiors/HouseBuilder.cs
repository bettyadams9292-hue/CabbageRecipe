using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// A home built from its floor plan (Resources/Data/house_plans.json, made by Tools/Interiors/houses.py): rooms on one
    /// or two floors, walls with their doorways and windows, a real staircase and landing, skirting, doors, curtains,
    /// radiators and lights. Furniture is the plan's props, placed by InteriorProps as everywhere else.
    /// </summary>
    internal sealed partial class InteriorWork
    {
        const float In = 0.05f, Outer = 0.28f;
        JObject house;
        float rise;
        bool open;      // a public place: shopfronts, signs, no curtains
        Material trimMat;
        HouseLife life;
        readonly Dictionary<string, JObject> roomOf = new Dictionary<string, JObject>();
        readonly Dictionary<int, Transform> floorProps = new Dictionary<int, Transform>();

        static float F(JToken t, string k) => (float)t[k];

        GameObject RunHouse()
        {
            house = (JObject)L.raw["house"]; rise = F(house, "rise"); open = house["public"] != null; trimMat = InteriorKit.Mat((string)house["trim"] ?? "#f1efe8", 0.45f);
            life = root.gameObject.AddComponent<HouseLife>(); life.rise = rise; life.level = (int?)house["shared"]?["level"] ?? 0;
            foreach (JObject r in (JArray)house["rooms"]) roomOf[(string)r["id"]] = r;
            HouseFloors(); HouseWalls(); HouseStairs();
            foreach (JObject d in (JArray)house["doors"]) HouseDoor(d);
            foreach (JObject w in (JArray)house["windows"]) HouseWindow(w);
            BuildProps(); HouseDress(); if (L.id == "home") Ours("home.loft_hatchshut", PropFloor(new JObject { ["y"] = rise }), P(1.45f, H, 4.6f), 90); if (open) PublicDress(); if (house["shared"] != null) SharedLanding(); HouseLights();
            TownPlan.Skin.Over(root, shell, new Vector3(-999, -999, -999), new Vector3(999, 999, 999), new Vector2(9999, 9999), 0.4f); InteriorKit.Combine(shell); InteriorKit.Combine(dress);
            life.Now();
            return root.gameObject;
        }

        /// <summary>The holder for furniture on a floor.</summary>
        Transform PropFloor(JObject raw)
        {
            if (house == null) return props;
            float y = raw?["y"] != null ? (float)raw["y"] : 0; int f = Mathf.RoundToInt(y / rise);
            if (!floorProps.TryGetValue(f, out var t))
            {
                t = new GameObject("Floor " + f).transform; t.SetParent(props, false); t.localPosition = new Vector3(0, f * rise, 0); floorProps[f] = t;
            }
            return t;
        }

        Material RoomWall(string id)
        {
            if (id == null || !roomOf.TryGetValue(id, out var r)) return InteriorKit.Mat("#e9e6de", 0.1f);
            if (Custom((string)r["wall"], 0.08f) is Material own) return own;
            var fin = Finishes.Get((string)r["wall"]);
            if (fin == null) return InteriorKit.Mat("#e8dcc0", 0.1f);
            // Paint is its own colour (Finish multiplies a painted wall's colour by itself, which turns stone to near black).
            if (fin.pattern == "paint") return InteriorKit.Mat(Color.white, 0.07f, 0f, InteriorKit.Tex("plaster", fin.a, fin.b));
            return InteriorKit.Finish(fin.pattern, fin.a, fin.b, fin.pattern == "metro" ? 0.65f : 0.08f);
        }

        Material RoomFloor(JObject r)
        {
            string id = (string)r["floor"];
            if (id == "pubcarpet") return InteriorKit.Finish("casino", InteriorKit.C("#3c1c20"), InteriorKit.C("#27333a"), 0.03f);
            if (Custom(id, id != null && (id.StartsWith("boards") || id.StartsWith("resin")) ? 0.32f : 0.5f) is Material own) return own;
            if (id == "gym") return InteriorKit.Finish("resin", InteriorKit.C("#3b3c3e"), Color.black, 0.15f);
            if (id == "concrete") return InteriorKit.Finish("concrete", InteriorKit.C("#7a7874"), InteriorKit.C("#5a5854"), 0.12f);
            var fin = Finishes.Get(id);
            if (fin == null) return InteriorKit.Finish("boards", InteriorKit.C("#9a7a5a"), InteriorKit.C("#3a2a1a"), 0.35f);
            return InteriorKit.Finish(fin.pattern, fin.a, fin.b, fin.pattern == "carpet" ? 0.02f : fin.pattern == "boards" ? 0.32f : 0.5f);
        }

        /// <summary>A finish written out as pattern|colour|colour.</summary>
        static Material Custom(string s, float smooth)
        {
            if (s == null || s.IndexOf('|') < 0) return null; var f = s.Split('|'); Color a = InteriorKit.C(f[1]), b = InteriorKit.C(f[2]);
            if (f[0] == "paint") return InteriorKit.Mat(Color.white, 0.07f, 0f, InteriorKit.Tex("plaster", a, b));
            return InteriorKit.Finish(f[0], a, b, f[0] == "carpet" || f[0] == "casino" || f[0] == "brick" || f[0] == "stripes" ? 0.03f : f[0] == "metro" ? 0.6f : smooth);
        }

        /// <summary>The part of a floor that's cut away over the stairs.</summary>
        IEnumerable<Rect> Wells(int upper)
        {
            foreach (var t in (JArray)house["stairs"])
                if ((int)t["f"] == upper - 1) yield return Rect.MinMaxRect(F(t, "x0"), F(t, "z0") + 0.6f, F(t, "x1"), F(t, "z1"));
        }

        static List<Rect> Cut(Rect r, IEnumerable<Rect> holes)
        {
            var l = new List<Rect> { r };
            foreach (var h in holes)
            {
                var n = new List<Rect>();
                foreach (var q in l)
                {
                    if (!q.Overlaps(h)) { n.Add(q); continue; }
                    float x0 = Mathf.Max(q.xMin, h.xMin), x1 = Mathf.Min(q.xMax, h.xMax), z0 = Mathf.Max(q.yMin, h.yMin), z1 = Mathf.Min(q.yMax, h.yMax);
                    if (x0 > q.xMin) n.Add(Rect.MinMaxRect(q.xMin, q.yMin, x0, q.yMax));
                    if (x1 < q.xMax) n.Add(Rect.MinMaxRect(x1, q.yMin, q.xMax, q.yMax));
                    if (z0 > q.yMin) n.Add(Rect.MinMaxRect(x0, q.yMin, x1, z0));
                    if (z1 < q.yMax) n.Add(Rect.MinMaxRect(x0, z1, x1, q.yMax));
                }
                l = n;
            }
            l.RemoveAll(q => q.width < 0.005f || q.height < 0.005f);
            return l;
        }

        bool FloorAbove(int f) { foreach (var r in roomOf.Values) if ((int)r["f"] == f + 1) return true; return false; }

        string RoomAt(int f, float x, float z)
        {
            foreach (var r in roomOf.Values)
                if ((int)r["f"] == f) foreach (var q in (JArray)r["rects"]) if (x > (float)q[0] && x < (float)q[1] && z > (float)q[2] && z < (float)q[3]) return (string)r["id"];
            return null;
        }

        void HouseFloors()
        {
            var white = InteriorKit.Finish("plaster", InteriorKit.C((string)house["top"] == "steel" ? "#8a8c8e" : (string)house["top"] == "joists" ? "#5a4a3a" : "#efece4"), Color.gray, 0.04f);
            foreach (var r in roomOf.Values)
            {
                int f = (int)r["f"]; float y = f * rise; var m = RoomFloor(r);
                foreach (var q in (JArray)r["rects"])
                {
                    var a = Rect.MinMaxRect((float)q[0], (float)q[2], (float)q[1], (float)q[3]);
                    foreach (var p in Cut(a, Wells(f))) GBox(shell, "floor " + r["label"], p.xMin, p.xMax, f == 0 ? y - 0.12f : y - 0.05f, y, p.yMin, p.yMax, m, true);
                    foreach (var p in Cut(a, Wells(f + 1))) GBox(shell, "ceiling", p.xMin, p.xMax, y + H, y + H + 0.06f, p.yMin, p.yMax, white, true);
                }
            }
        }

        // ------------------------------------------------------------------ walls

        /// <summary>A box on a wall: along it a0..a1, across it c0..c1, height y0..y1.</summary>
        void Along(string ax, Transform t, string name, float a0, float a1, float c0, float c1, float y0, float y1, Material m, bool col = false)
        {
            if (a1 - a0 < 0.004f || y1 - y0 < 0.004f) return;
            if (ax == "x") GBox(t, name, a0, a1, y0, y1, c0, c1, m, col); else GBox(t, name, c0, c1, y0, y1, a0, a1, m, col);
        }

        void HouseWalls()
        {
            var walls = (JArray)house["walls"]; var plaster = InteriorKit.Mat("#ece9e1", 0.08f); var skirt = trimMat;
            foreach (JObject w in walls)
            {
                int f = (int)w["f"]; string ax = (string)w["ax"], A = (string)w["A"], B = (string)w["B"];
                float c = F(w, "c"), a0 = F(w, "a0"), a1 = F(w, "a1"), y = f * rise, top = y + (FloorAbove(f) ? rise : H + 0.06f);
                bool ends0 = true, ends1 = true;
                foreach (JObject o in walls)
                    if (o != w && (int)o["f"] == f && (string)o["ax"] == ax && Mathf.Abs(F(o, "c") - c) < 0.01f) { if (Mathf.Abs(F(o, "a1") - a0) < 0.01f) ends0 = false; if (Mathf.Abs(F(o, "a0") - a1) < 0.01f) ends1 = false; }
                var cuts = new List<Vector4>();
                foreach (var list in new[] { "doors", "windows" })
                    foreach (JObject d in (JArray)house[list])
                        if ((int)d["f"] == f && (string)d["ax"] == ax && Mathf.Abs(F(d, "c") - c) < 0.01f && F(d, "a") > a0 && F(d, "a") < a1)
                            cuts.Add(new Vector4(F(d, "a") - F(d, "w") / 2, F(d, "a") + F(d, "w") / 2, d["y0"] != null ? F(d, "y0") : 0, F(d, "y1")));
                cuts.Sort((p, q) => p.x.CompareTo(q.x));
                for (int side = -1; side <= 1; side += 2)
                {
                    string id = side < 0 ? A : B; bool outside = id == null;
                    var m = outside ? plaster : RoomWall(id); float th = outside ? Outer : In, ext = outside ? Outer : In - 0.001f;
                    float c0 = side < 0 ? c - th : c, c1 = side < 0 ? c : c + th, from = a0 - (ends0 ? ext : 0), end = a1 + (ends1 ? ext : 0);
                    void Skirt(float p, float q) { if (!outside) Along(ax, shell, "skirting", p, q, side < 0 ? c0 - 0.018f : c1, side < 0 ? c0 : c1 + 0.018f, y, y + 0.12f, skirt); }
                    float cur = from;
                    foreach (var h in cuts)
                    {
                        Along(ax, shell, "wall", cur, h.x, c0, c1, y, top, m, true); Skirt(cur < a0 ? a0 + In : cur, h.x - (h.z < 0.01f ? 0.07f : 0));
                        Along(ax, shell, "wall", h.x, h.y, c0, c1, y, y + h.z, m, true); if (h.z > 0.2f) Skirt(h.x, h.y);
                        Along(ax, shell, "wall", h.x, h.y, c0, c1, y + h.w, top, m, true);
                        cur = h.y;
                        if (h.z < 0.01f) { Along(ax, shell, "wall", cur, cur + 0.07f, c0, c1, y, top, m, true); cur += 0.07f; }
                    }
                    Along(ax, shell, "wall", cur, end, c0, c1, y, top, m, true); Skirt(cur < a0 ? a0 + In : cur, a1 - (ends1 ? In : 0));
                }
            }
        }

        // ------------------------------------------------------------------ stairs

        void HouseStairs()
        {
            var white = InteriorKit.Mat("#f1efe8", 0.4f); var wood = InteriorKit.Finish("boards", InteriorKit.C("#6a4426"), InteriorKit.C("#2a180c"), 0.45f);
            foreach (JObject t in (JArray)house["stairs"])
            {
                int n = (int)t["n"], f = (int)t["f"], open = (int)t["open"]; float x0 = F(t, "x0"), x1 = F(t, "x1"), z0 = F(t, "z0"), z1 = F(t, "z1"), y = f * rise, step = rise / n, go = (z1 - z0) / (n - 1);
                string hall = RoomAt(f, (x0 + x1) / 2, z1 - 0.2f), land = RoomAt(f + 1, (x0 + x1) / 2, z1 + 0.2f);
                var carpet = land != null ? RoomFloor(roomOf[land]) : wood;
                float edge = open > 0 ? x1 : x0, inn = open > 0 ? -1 : 1;   // the open side, and which way is on to the stair
                for (int i = 0; i < n - 1; i++)
                {
                    float za = z0 + i * go, top = y + (i + 1) * step;
                    GBox(shell, "stair", x0, x1, y, top - 0.02f, za, za + go, white);
                    GBox(shell, "tread", x0, x1, top - 0.03f, top, za - 0.025f, za + go, wood);
                    GBox(shell, "runner", x0 + 0.1f, x1 - 0.1f, top, top + 0.008f, za - 0.03f, za + go, carpet);
                    GBox(shell, "runner", x0 + 0.1f, x1 - 0.1f, top - step, top, za - 0.034f, za - 0.002f, carpet);
                    // The string's side keeps you off the open edge, stepping up with the flight.
                    Blocker("stair side", edge, edge + inn * 0.05f, y, top + 0.95f, za, za + go);
                    if (top - y > 0.5f) Blocker("under the stairs", x0, x1, y, top - 0.42f, za, za + go);
                    for (int k = 0; k < 2; k++) GBox(shell, "spindle", edge + inn * 0.02f, edge + inn * 0.052f, top, top + 0.8f + (k == 0 ? 0 : step / 2), za + go * (0.25f + 0.5f * k) - 0.016f, za + go * (0.25f + 0.5f * k) + 0.016f, white);
                }
                // String, handrail, newels.
                float len = Mathf.Sqrt((z1 - z0) * (z1 - z0) + (rise - step) * (rise - step)), ang = Mathf.Atan2(rise - step, z1 - z0) * Mathf.Rad2Deg;
                void Slope(string name, float up, float hgt, float wid, float x, Material m)
                {
                    var b = InteriorKit.BoxC(shell, name, P(x, y + step / 2 + (rise - step) / 2 + up, (z0 + z1) / 2), new Vector3(wid, hgt, len), m); b.transform.localRotation = Quaternion.Euler(ang, 0, 0);
                }
                Slope("handrail", 0.95f, 0.055f, 0.06f, edge + inn * 0.035f, wood);
                Slope("wall rail", 0.95f, 0.045f, 0.045f, (open > 0 ? x0 + 0.07f : x1 - 0.07f), wood);
                void Newel(float z, float ya, float yb) { GBox(shell, "newel", edge - 0.045f + inn * 0.035f, edge + 0.045f + inn * 0.035f, ya, yb, z - 0.045f, z + 0.045f, white); GBox(shell, "newel cap", edge - 0.06f + inn * 0.035f, edge + 0.06f + inn * 0.035f, yb, yb + 0.04f, z - 0.06f, z + 0.06f, wood); }
                Newel(z0 - 0.02f, y, y + 1.15f); Newel(z1 + 0.03f, y + rise - 0.3f, y + rise + 1.08f);
                // The end under the landing, and the edges of the well.
                GBox(shell, "stair end", x0, x1, y, y + H, z1 - 0.02f, z1 + 0.02f, RoomWall(hall)); Blocker("stair end", x0, x1, y, y + H - 0.45f, z1 - 0.05f, z1);
                float zw = z0 + 0.6f;
                if (t["cellar"] != null)
                {
                    // The cellar door, under the top of the flight.
                    var cd = new GameObject("Cellar door").transform; cd.SetParent(shell, false); cd.localPosition = P(edge, y, z1 - 0.5f); cd.localRotation = Facing(new Vector2(open, 0));
                    Leaf(cd, new Vector3(0, 0, 0.012f), 0, 0.7f, 1.84f, white, 1); var arch = InteriorKit.Mat("#e2dfd6", 0.4f);
                    foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(cd, "architrave", new Vector3(s * 0.385f, 0.95f, 0.012f), new Vector3(0.05f, 1.9f, 0.03f), arch); InteriorKit.BoxC(cd, "architrave", new Vector3(0, 1.885f, 0.012f), new Vector3(0.82f, 0.05f, 0.03f), arch);
                }
                GBox(shell, "well trim", x0, x1, y + H - 0.01f, y + rise - 0.002f, z1, z1 + 0.03f, white); GBox(shell, "well trim", x0, x1, y + H - 0.01f, y + rise - 0.002f, zw - 0.03f, zw, white);
                GBox(shell, "well trim", edge, edge - inn * 0.03f, y + H - 0.01f, y + rise - 0.002f, zw, z1, white);
                // Upstairs: a balustrade round the well.
                float yu = y + rise;
                void Rail(bool alongZ, float at, float p, float q)
                {
                    int k = Mathf.Max(1, Mathf.RoundToInt((q - p) / 0.115f));
                    for (int i = 1; i < k; i++) { float s = p + (q - p) * i / k; if (alongZ) GBox(shell, "spindle", at - 0.016f, at + 0.016f, yu, yu + 0.88f, s - 0.016f, s + 0.016f, white); else GBox(shell, "spindle", s - 0.016f, s + 0.016f, yu, yu + 0.88f, at - 0.016f, at + 0.016f, white); }
                    if (alongZ) { GBox(shell, "rail", at - 0.03f, at + 0.03f, yu + 0.88f, yu + 0.935f, p, q, wood); Blocker("balustrade", at - 0.03f, at + 0.03f, yu, yu + 1f, p, q); }
                    else { GBox(shell, "rail", p, q, yu + 0.88f, yu + 0.935f, at - 0.03f, at + 0.03f, wood); Blocker("balustrade", p, q, yu, yu + 1f, at - 0.03f, at + 0.03f); }
                }
                Rail(true, edge - inn * 0.02f, zw, z1);
                if (RoomAt(f + 1, (x0 + x1) / 2, zw - 0.12f) == land) { Rail(false, zw - 0.02f, x0, x1); Newel(zw - 0.02f, yu, yu + 1.08f); }
            }
        }

        void Blocker(string name, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var go = new GameObject("block " + name); go.transform.SetParent(shell, false); go.transform.localPosition = P((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
            go.AddComponent<BoxCollider>().size = new Vector3(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0));
        }

        // ------------------------------------------------------------------ doors and windows

        /// <summary>A holder on a wall at an opening, its +Z into the room on this side of it.</summary>
        Transform OnHouseWall(JObject o, int side, string name)
        {
            bool x = (string)o["ax"] == "x"; float c = F(o, "c"), a = F(o, "a");
            var t = new GameObject(name).transform; t.SetParent(shell, false);
            t.localPosition = P(x ? a : c, (int)o["f"] * rise, x ? c : a); t.localRotation = Facing(x ? new Vector2(0, side) : new Vector2(side, 0));
            return t;
        }

        string SideRoom(JObject o, int side) { bool x = (string)o["ax"] == "x"; float c = F(o, "c") + side * 0.1f, a = F(o, "a"); return x ? RoomAt((int)o["f"], a, c) : RoomAt((int)o["f"], c, a); }

        static bool Passage(JObject r) { var l = (string)r["label"]; return l == "Hallway" || l == "Landing"; }

        void HouseDoor(JObject d)
        {
            string kind = (string)d["kind"], A = SideRoom(d, -1), B = SideRoom(d, 1); float w = F(d, "w"), h = F(d, "y1");
            var white = trimMat;
            // The room it opens into: never the hall or landing if there's a choice.
            int into = A == null ? 1 : B == null ? -1 : kind == "flat" ? ((string)roomOf[B]["label"] == "Shared landing" ? -1 : 1) : Passage(roomOf[B]) && !Passage(roomOf[A]) ? -1 : 1;
            var t = OnHouseWall(d, into, "Door " + kind);
            bool outer = A == null || B == null; float back = outer ? -Outer : -In;
            // Lining and architrave (both sides of an inside door).
            foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "lining", new Vector3(s * (w / 2 - 0.012f), h / 2, (back + In) / 2), new Vector3(0.024f, h, In - back), white);
            InteriorKit.BoxC(t, "lining", new Vector3(0, h - 0.012f, (back + In) / 2), new Vector3(w, 0.024f, In - back), white);
            foreach (var z in outer ? new[] { In + 0.009f } : new[] { In + 0.009f, -In - 0.009f })
            {
                foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "architrave", new Vector3(s * (w / 2 + 0.03f), h / 2 + 0.03f, z), new Vector3(0.07f, h + 0.06f, 0.02f), white);
                InteriorKit.BoxC(t, "architrave", new Vector3(0, h + 0.03f, z), new Vector3(w, 0.07f, 0.02f), white);
            }
            if (kind == "arch") return;
            if (kind == "flat")
            {
                // Your own front door, stood open into the flat; its number is on the landing side.
                int hs = HingeSide(d, into); Leaf(t, new Vector3(hs * (w / 2 - 0.018f), 0, In - 0.004f), hs * 88f, w - 0.03f, h - 0.03f, FlatDoor(), hs); InteriorKit.BoxC(t, "threshold", new Vector3(0, 0.006f, 0), new Vector3(w, 0.012f, 0.12f), InteriorKit.Mat("#b9b6ae", 0.6f, 0.9f));
                DoorNumber(t, (string)d["no"], new Vector3(-hs * (w / 2 + 0.24f), 1.55f, -In - 0.012f), Vector3.back); return;
            }
            if (kind == "lift")
            {
                // Brushed steel leaves shut in a steel frame, the call plate lit, the floor shown over them.
                var st = InteriorKit.Mat("#a9adb0", 0.6f, 0.85f); var seam = InteriorKit.Mat("#2a2d30", 0.3f, 0.5f); InteriorKit.BoxC(t, "seam", new Vector3(0, h / 2, -0.075f), new Vector3(w, h, 0.01f), seam);
                foreach (var s in new[] { -1, 1 }) { InteriorKit.BoxC(t, "lift door", new Vector3(s * w / 4, h / 2, -0.05f), new Vector3(w / 2 - 0.006f, h - 0.02f, 0.03f), st); InteriorKit.BoxC(t, "lift frame", new Vector3(s * (w / 2 + 0.045f), h / 2 + 0.045f, In + 0.014f), new Vector3(0.1f, h + 0.09f, 0.035f), st); }
                InteriorKit.BoxC(t, "lift frame", new Vector3(0, h + 0.045f, In + 0.014f), new Vector3(w, 0.1f, 0.035f), st); InteriorKit.BoxC(t, "call plate", new Vector3(w / 2 + 0.19f, 1.1f, In + 0.006f), new Vector3(0.08f, 0.2f, 0.012f), st);
                InteriorKit.Cyl(t, "call button", new Vector3(w / 2 + 0.19f, 1.1f, In + 0.012f), 0.016f, 0.008f, InteriorKit.Glow(InteriorKit.C("#ffb040"), 1.6f), Vector3.forward);
                InteriorKit.Sign(t, house["shared"]?["level"]?.ToString() ?? "G", new Vector3(0, h + 0.2f, In + 0.012f), Vector3.forward, 0.22f, 0.13f, InteriorKit.C("#0c0d0e"), InteriorKit.C("#ff6a30"), true); Shut(t, w, h, -0.12f); return;
            }
            if (kind == "up" || kind == "down")
            {
                var hole = new Hole { c = 0, w = w, y0 = 0, y1 = h, kind = kind }; StairFlight(t.localPosition + t.localRotation * new Vector3(0, 0, back), t.localRotation * Quaternion.Euler(0, 180, 0), hole, kind == "up"); Shut(t, w, h, back - 0.75f); return;
            }
            if (kind == "shop") { ShopDoor(t, w, h); return; }
            if (kind == "plain") { Leaf(t, new Vector3(0, 0, -0.03f), 0, w - 0.05f, h - 0.03f, InteriorKit.Mat(open ? "#5a3a24" : "#f1efe8", 0.4f), 1); Shut(t, w, h, -0.12f); return; }
            if (kind == "cell")
            {
                // A steel cell door stood open: a hatch at eye height, a big lock.
                var g = new GameObject("cell door").transform; g.SetParent(t, false); g.localPosition = new Vector3(-w / 2 + 0.03f, 0, In); g.localRotation = Quaternion.Euler(0, -86, 0); var steel = InteriorKit.Mat("#4d6273", 0.45f, 0.4f); var dark = InteriorKit.Mat("#23282d", 0.5f, 0.6f);
                InteriorKit.BoxC(g, "leaf", new Vector3(w / 2, h / 2, 0), new Vector3(w - 0.04f, h - 0.02f, 0.06f), steel); foreach (var s in new[] { -1, 1 }) { InteriorKit.BoxC(g, "hatch", new Vector3(w / 2, 1.5f, s * 0.032f), new Vector3(0.36f, 0.16f, 0.01f), dark); InteriorKit.BoxC(g, "lock", new Vector3(w - 0.12f, 1.05f, s * 0.04f), new Vector3(0.12f, 0.24f, 0.03f), dark); foreach (var y in new[] { 0.35f, 1.0f, 1.85f }) InteriorKit.BoxC(g, "rib", new Vector3(w / 2, y, s * 0.033f), new Vector3(w - 0.1f, 0.03f, 0.008f), steel); }
                return;
            }
            if (kind == "shutter")
            {
                // Steel laths, their guides and the roll over the top (the library's shutter is a crumpled black sheet).
                var lath = InteriorKit.Mat("#8f9396", 0.45f, 0.35f); var dark = InteriorKit.Mat("#5c6063", 0.4f, 0.4f);
                InteriorKit.BoxC(t, "gap", new Vector3(0, h / 2, -0.15f), new Vector3(w, h, 0.01f), dark);
                for (float ly = 0.045f; ly < h; ly += 0.09f) { var b = InteriorKit.BoxC(t, "lath", new Vector3(0, ly, -0.12f), new Vector3(w - 0.06f, 0.08f, 0.02f), lath); b.transform.localRotation = Quaternion.Euler(6f, 0, 0); }
                foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "guide", new Vector3(s * (w / 2 - 0.04f), h / 2, -0.09f), new Vector3(0.07f, h, 0.07f), dark);
                InteriorKit.BoxC(t, "roll box", new Vector3(0, h + 0.02f, In + 0.13f), new Vector3(w + 0.3f, 0.3f, 0.3f), lath); InteriorKit.BoxC(t, "bottom bar", new Vector3(0, 0.04f, -0.1f), new Vector3(w - 0.08f, 0.08f, 0.05f), dark);
                Shut(t, w, h, -0.14f); return;
            }
            if (outer)
            {
                var e = kind == "front" ? InteriorProps.Find(lib, "CompositeDoor", "FrontDoor", "PanelDoor") : InteriorProps.Find(lib, "BackDoor", "HalfGlazedDoor", "CompositeDoor", "PanelDoor");
                if (e != null && e.size.y > 0.1f)
                {
                    var go = HGAssetLibrary.Spawn(e, t, Vector3.zero, Quaternion.identity, 1f); var s = new Vector3((w - 0.05f) / e.size.x, (h - 0.02f) / e.size.y, 1f) ;
                    go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(s.x, s.y, s.y)); go.transform.localPosition = new Vector3(0, 0, -0.08f); go.transform.localRotation = Quaternion.identity;
                }
                else Leaf(t, new Vector3(0, 0, -0.06f), 0, w - 0.05f, h - 0.03f, InteriorKit.Mat("#1d3a2a", 0.45f), 1);
                if (kind == "front") { InteriorKit.BoxC(t, "letter box", new Vector3(0, 1.0f, -0.02f), new Vector3(0.26f, 0.06f, 0.02f), InteriorKit.Mat("#c9a227", 0.8f, 1f)); InteriorKit.BoxC(t, "doormat", new Vector3(0, 0.008f, 0.55f), new Vector3(0.7f, 0.016f, 0.42f), InteriorKit.Finish("carpet", InteriorKit.C("#4a3c2c"), Color.black, 0.02f)); }
                if (d["no"] != null) DoorNumber(t, (string)d["no"], new Vector3(-w / 2 - 0.24f, 1.55f, In + 0.012f), Vector3.forward);
                Shut(t, w, h, -0.12f); return;
            }
            // An inside door stands open, back against the side it's hung on.
            int hang = HingeSide(d, into);
            Leaf(t, new Vector3(hang * (w / 2 - 0.018f), 0, In - 0.004f), hang * 88f, w - 0.03f, h - 0.03f, white, hang);
            // Light switch by the way in, on the handle's side.
            InteriorKit.BoxC(t, "switch", new Vector3(-hang * (w / 2 + 0.2f), 1.2f, In + 0.006f), new Vector3(0.085f, 0.085f, 0.012f), InteriorKit.Mat("#f8f7f2", 0.6f));
        }

        Material FlatDoor() { string[] c = { "#2f4a6a", "#6a2a26", "#2c4a38", "#3a3a3e" }; return InteriorKit.Mat((bool)house["shared"]["lift"] ? "#4a3222" : c[Hash(L.name) % c.Length], 0.45f); }

        void DoorNumber(Transform t, string no, Vector3 at, Vector3 way)
        {
            bool lift = (bool)house["shared"]["lift"]; InteriorKit.Sign(t, no, at, way, no.Length > 2 ? 0.28f : 0.16f, 0.14f, InteriorKit.C(lift ? "#1c1c1e" : "#e8e6de"), InteriorKit.C(lift ? "#d8c088" : "#1c1c1e"));
        }

        /// <summary>The landing outside a flat: council blocks get a gloss-painted dado, a floor number, a meter cupboard and a bell push; dearer ones a dado rail and wall lights. All have an extinguisher and the fire notice.</summary>
        void SharedLanding()
        {
            JObject r = null; foreach (var q in roomOf.Values) if ((string)q["label"] == "Shared landing") r = q; if (r == null) return;
            bool lift = (bool)house["shared"]["lift"]; string rid = (string)r["id"], level = house["shared"]["level"].ToString(); string[] gloss = { "#4a6a5a", "#7a3a34", "#3f5a78", "#6a6a4a" };
            var band = InteriorKit.Mat(gloss[Hash(L.name + "g") % gloss.Length], 0.72f); var line = InteriorKit.Mat("#1e2022", 0.4f); var red = InteriorKit.Mat("#b01c1c", 0.5f); JObject best = null; int bs = 0; float bl = 0, ba = 0;
            foreach (JObject w in (JArray)house["walls"])
                for (int side = -1; side <= 1; side += 2)
                {
                    if ((string)w[side < 0 ? "A" : "B"] != rid) continue; string ax = (string)w["ax"]; float wc = F(w, "c"), cur = F(w, "a0") + In, end = F(w, "a1") - In; var gaps = new List<Vector2>();
                    // Where the wall runs on past the end of the room behind it, so does the paint.
                    foreach (JObject o in (JArray)house["walls"]) if (o != w && (string)o["ax"] == ax && Mathf.Abs(F(o, "c") - wc) < 0.01f && (string)o[side < 0 ? "A" : "B"] == rid) { if (Mathf.Abs(F(o, "a1") - F(w, "a0")) < 0.01f) cur = F(w, "a0"); if (Mathf.Abs(F(o, "a0") - F(w, "a1")) < 0.01f) end = F(w, "a1"); }
                    foreach (JObject o in (JArray)house["doors"]) if ((string)o["ax"] == ax && Mathf.Abs(F(o, "c") - wc) < 0.01f && F(o, "a") > cur && F(o, "a") < end) gaps.Add(new Vector2(F(o, "a") - F(o, "w") / 2 - 0.07f, F(o, "a") + F(o, "w") / 2 + 0.07f));
                    bool win = false; foreach (JObject o in (JArray)house["windows"]) win |= (string)o["ax"] == ax && Mathf.Abs(F(o, "c") - wc) < 0.01f && F(o, "a") > cur && F(o, "a") < end;
                    gaps.Add(new Vector2(end, end + 1)); gaps.Sort((m, n) => m.x.CompareTo(n.x)); float top = win ? 0.88f : 1.15f; top = lift ? 0.9f : top;
                    foreach (var g in gaps)
                    {
                        float to = Mathf.Min(g.x, end);
                        if (to - cur > 0.04f)
                        {
                            float f0 = wc + side * In, f1 = wc + side * (In + 0.004f), f2 = wc + side * (In + (lift ? 0.03f : 0.006f));
                            if (!lift) Along(ax, dress, "gloss", cur, to, Mathf.Min(f0, f1), Mathf.Max(f0, f1), 0.12f, top, band);
                            Along(ax, dress, "dado", cur, to, Mathf.Min(f0, f2), Mathf.Max(f0, f2), top, top + (lift ? 0.05f : 0.025f), lift ? trimMat : line);
                            if (!win && to - cur > bl) { bl = to - cur; best = w; bs = side; ba = (cur + to) / 2; }
                        }
                        cur = Mathf.Max(cur, g.y); if (cur >= end) break;
                    }
                }
            if (best == null) return; bool x = (string)best["ax"] == "x"; float c = F(best, "c"); var t = new GameObject("landing wall").transform; t.SetParent(dress, false); t.localPosition = P(x ? ba : c, 0, x ? c : ba); t.localRotation = Facing(x ? new Vector2(0, bs) : new Vector2(bs, 0)); float edge = bl / 2;
            InteriorKit.Sign(t, "FLOOR " + level, new Vector3(0, 1.85f, In + 0.012f), Vector3.forward, 0.62f, 0.2f, InteriorKit.C(lift ? "#1c1c1e" : "#f2f0e8"), InteriorKit.C(lift ? "#d8c088" : "#1e2022"));
            // The fire things go at whichever end has no plant stood in front of it.
            float fe = 1; bool Taken(float at) { var w = t.localPosition + t.localRotation * new Vector3(at, 0, 0.35f); for (int i = 0; L.props != null && i < L.props.Length; i++) if ((new Vector2(L.props[i].x, L.props[i].z) - new Vector2(w.x, -w.z)).sqrMagnitude < 0.45f) return true; return false; }
            if (Taken(edge - 0.3f)) fe = -1; float fx = fe * (edge - 0.3f);
            InteriorKit.Sign(t, "FIRE ACTION", new Vector3(fx, 1.5f, In + 0.012f), Vector3.forward, 0.3f, 0.09f, InteriorKit.C("#1a56a8"), Color.white); InteriorKit.BoxC(t, "notice", new Vector3(fx, 1.3f, In + 0.006f), new Vector3(0.3f, 0.32f, 0.008f), InteriorKit.Mat("#f4f3ee", 0.3f));
            for (int i = 0; i < 5; i++) InteriorKit.BoxC(t, "notice line", new Vector3(fx - (i % 2) * 0.02f, 1.41f - i * 0.05f, In + 0.011f), new Vector3(0.22f - (i % 2) * 0.04f, 0.012f, 0.002f), InteriorKit.Mat("#50545a", 0.2f));
            var ext = InteriorProps.Find(lib, "FireExtinguisher"); if (ext != null) Item(t, ext, new Vector3(fx, 0.35f, In + 0.1f), 0, 0.5f, true); InteriorKit.BoxC(t, "alarm point", new Vector3(fx - fe * 0.32f, 1.35f, In + 0.02f), new Vector3(0.09f, 0.09f, 0.04f), red);
            if (lift || bl < 1.9f) return;
            // The electric meters' cupboard, painted with the wall.
            var cup = InteriorKit.Mat("#8d8f88", 0.4f); InteriorKit.BoxC(t, "meter cupboard", new Vector3(-fe * (edge - 0.5f), 1.5f, In + 0.07f), new Vector3(0.6f, 0.7f, 0.14f), cup); InteriorKit.BoxC(t, "cupboard gap", new Vector3(-fe * (edge - 0.5f), 1.5f, In + 0.142f), new Vector3(0.006f, 0.66f, 0.002f), line); InteriorKit.Sign(t, "DANGER 230V", new Vector3(-fe * (edge - 0.5f) - 0.15f, 1.7f, In + 0.144f), Vector3.forward, 0.2f, 0.06f, InteriorKit.C("#f0c020"), Color.black);
        }

        void Shut(Transform t, float w, float h, float z)
        {
            var go = new GameObject("shut"); go.transform.SetParent(t, false); go.transform.localPosition = new Vector3(0, h / 2, z); go.AddComponent<BoxCollider>().size = new Vector3(w, h, 0.16f);
        }

        /// <summary>Hang a door on the side nearer a corner, so it opens back against the wall.</summary>
        int HingeSide(JObject d, int into)
        {
            bool x = (string)d["ax"] == "x"; float c = F(d, "c") + into * 0.3f, a = F(d, "a"), w = F(d, "w") / 2; int f = (int)d["f"]; var id = SideRoom(d, into);
            float Clear(int s) { float k = w; while (k < 4 && (x ? RoomAt(f, a + s * k, c) : RoomAt(f, c, a + s * k)) == id) k += 0.1f; return k; }
            int near = Clear(-1) < Clear(1) ? -1 : 1;
            // The holder's own right: along +a or −a, by which way it faces.
            var right = Facing(x ? new Vector2(0, into) : new Vector2(into, 0)) * Vector3.right; float s0 = x ? right.x : -right.z;
            return near * (s0 > 0 ? 1 : -1);
        }

        /// <summary>A four-panel door leaf hung at a hinge, turned by an angle; dir: which way it runs from the hinge when shut.</summary>
        void Leaf(Transform t, Vector3 at, float angle, float w, float h, Material m, int hang)
        {
            var g = new GameObject("leaf").transform; g.SetParent(t, false); g.localPosition = at; g.localRotation = Quaternion.Euler(0, angle, 0);
            float mid = angle == 0 ? 0 : -hang * w / 2;
            InteriorKit.BoxC(g, "leaf", new Vector3(mid, h / 2 + 0.01f, 0), new Vector3(w, h, 0.036f), m);
            var line = InteriorKit.Mat(m.color * 0.86f, 0.35f); var brass = InteriorKit.Mat("#b9b6ae", 0.8f, 1f);
            foreach (var s in new[] { -1, 1 })
            {
                foreach (var px in new[] { -1, 1 }) foreach (var py in new[] { 0, 1 })
                {
                    float pw = w / 2 - 0.15f, ph = py == 0 ? h * 0.33f : h * 0.42f, cy = py == 0 ? 0.2f + ph / 2 : h - 0.13f - ph / 2; var c = new Vector3(mid + px * (pw / 2 + 0.05f), cy, s * 0.0185f);
                    InteriorKit.BoxC(g, "moulding", c, new Vector3(pw, ph, 0.002f), line); InteriorKit.BoxC(g, "panel", c + new Vector3(0, 0, s * 0.002f), new Vector3(pw - 0.05f, ph - 0.05f, 0.004f), m);
                }
                float hx = angle == 0 ? w / 2 - 0.07f : -hang * (w - 0.07f);
                InteriorKit.BoxC(g, "plate", new Vector3(hx, 1.0f, s * 0.021f), new Vector3(0.035f, 0.15f, 0.006f), brass);
                InteriorKit.BoxC(g, "handle", new Vector3(hx + (angle == 0 ? -0.05f : hang * 0.05f), 1.02f, s * 0.055f), new Vector3(0.115f, 0.018f, 0.018f), brass);
            }
        }

        void HouseWindow(JObject o)
        {
            int side = SideRoom(o, 1) != null ? 1 : -1; string id = SideRoom(o, side); if (id == null) return;
            string label = (string)roomOf[id]["label"]; bool frosted = (string)o["kind"] == "frosted"; float w = F(o, "w"), y0 = F(o, "y0"), y1 = F(o, "y1"), hh = y1 - y0, ym = (y0 + y1) / 2;
            if ((string)o["kind"] == "shopfront") { ShopWindow(o, side); return; }
            var t = OnHouseWall(o, side, "Window"); var frame = InteriorKit.Mat("#f3f2ee", 0.55f); float gz = -0.16f;
            InteriorKit.Pane(t, "glass", new Vector3(0, ym, gz), w, hh, life.Pane(frosted));
            foreach (var s in new[] { -1, 1 }) { InteriorKit.BoxC(t, "frame", new Vector3(s * (w / 2 - 0.035f), ym, gz), new Vector3(0.07f, hh, 0.07f), frame); InteriorKit.BoxC(t, "frame", new Vector3(0, s < 0 ? y0 + 0.035f : y1 - 0.035f, gz), new Vector3(w, 0.07f, 0.07f), frame); }
            int bays = Mathf.Max(1, Mathf.RoundToInt(w / 0.85f));
            for (int i = 1; i < bays; i++) InteriorKit.BoxC(t, "mullion", new Vector3(-w / 2 + w * i / bays, ym, gz), new Vector3(0.06f, hh, 0.06f), frame);
            if (!frosted && hh < 1.7f && label != "Shared landing") InteriorKit.BoxC(t, "transom", new Vector3(0, y1 - hh * 0.3f, gz), new Vector3(w, 0.05f, 0.06f), frame);
            InteriorKit.BoxC(t, "window board", new Vector3(0, y0 - 0.012f, -0.03f), new Vector3(w + 0.1f, 0.028f, 0.26f), frame);
            life.Window(t, new Vector3(0, ym, 0.35f), (int)o["f"], Mathf.Min(1.4f, w * hh * 0.6f));
            if (open && L.id != "pub_room") return;
            if (frosted || label == "Garage" || label == "Pool room" || label == "Conservatory" || label == "Garden room" || label == "Home gym" || label == "Gym" || label == "Shared landing") return;
            if (label == "Kitchen")
            {
                InteriorKit.BoxC(t, "blind", new Vector3(0, y1 - 0.12f, -0.03f), new Vector3(w - 0.04f, 0.3f, 0.01f), InteriorKit.Finish("carpet", InteriorKit.C("#8a9a8a"), Color.black, 0.02f)); InteriorKit.Cyl(t, "roller", new Vector3(-w / 2 + 0.02f, y1 - 0.02f, -0.03f), 0.022f, w - 0.04f, frame, Vector3.right); return;
            }
            // Curtains, pulled back, in folds, on a pole; one pair to a room.
            string[] cols = { "#6a2f2f", "#2f4058", "#5a5a48", "#7a6a55", "#3c4f48", "#8a7f72", "#54364a" }; var cloth = InteriorKit.Finish("carpet", InteriorKit.C(cols[Hash(L.name + id) % cols.Length]), Color.black, 0.02f); var fold = InteriorKit.Mat(cloth.color * 0.98f, 0.02f, 0, cloth.mainTexture as Texture2D);
            float low = y0 < 0.6f || label == "Living room" ? 0.04f : y0 - 0.12f, hi = Mathf.Min(H - 0.1f, y1 + 0.12f), full = Mathf.Clamp(w * 0.16f, 0.2f, 0.34f);
            foreach (var s in new[] { -1, 1 })
                for (int k = 0; k < 6; k++) InteriorKit.Cyl(t, "curtain", new Vector3(s * (w / 2 + 0.1f - full * (k + 0.5f) / 6 + 0.06f), low, In + 0.075f + (k % 2 == 0 ? 0.018f : -0.012f)), full / 6 * 0.72f, hi - low, fold);
            InteriorKit.Cyl(t, "pole", new Vector3(-w / 2 - 0.22f, hi + 0.015f, In + 0.08f), 0.014f, w + 0.44f, InteriorKit.Mat("#3a3a3a", 0.6f, 0.8f), Vector3.right);
            foreach (var s in new[] { -1, 1 }) InteriorKit.Sphere(t, "finial", new Vector3(s * (w / 2 + 0.23f), hi + 0.015f, In + 0.08f), Vector3.one * 0.045f, InteriorKit.Mat("#3a3a3a", 0.6f, 0.8f));
            // A radiator under it, if nothing stands there.
            if (y0 < 0.72f) return;
            bool x = (string)o["ax"] == "x"; float rx = x ? F(o, "a") : F(o, "c") + side * 0.3f, rz = x ? F(o, "c") + side * 0.3f : F(o, "a"); int f = (int)o["f"];
            for (int i = 0; L.props != null && i < L.props.Length; i++)
            {
                var p = L.props[i]; if (p.solid == false || Mathf.RoundToInt((float)(RawProp(i)["y"] ?? 0) / rise) != f) continue; var q = LevelData.PropHalf(p);
                if (Mathf.Abs(p.x - rx) < q.x + (x ? 0.5f : 0.25f) && Mathf.Abs(p.z - rz) < q.y + (x ? 0.25f : 0.5f)) return;
            }
            float rw = Mathf.Min(1.1f, w), rh = Mathf.Min(0.55f, y0 - 0.22f); var enamel = InteriorKit.Mat("#f4f3ee", 0.55f); var pipe = InteriorKit.Mat("#d9d7d0", 0.5f, 0.3f);
            InteriorKit.BoxC(t, "radiator", new Vector3(0, 0.14f + rh / 2, In + 0.055f), new Vector3(rw, rh, 0.05f), enamel); InteriorKit.BoxC(t, "radiator grille", new Vector3(0, 0.14f + rh, In + 0.05f), new Vector3(rw, 0.012f, 0.085f), enamel);
            for (float gx = -rw / 2 + 0.03f; gx < rw / 2 - 0.02f; gx += 0.04f) InteriorKit.BoxC(t, "rib", new Vector3(gx + 0.01f, 0.14f + rh / 2, In + 0.082f), new Vector3(0.022f, rh - 0.05f, 0.008f), enamel);
            foreach (var s in new[] { -1, 1 }) { InteriorKit.Cyl(t, "pipe", new Vector3(s * (rw / 2 + 0.035f), 0, In + 0.05f), 0.008f, 0.17f, pipe); InteriorKit.Cyl(t, "valve", new Vector3(s * (rw / 2 + 0.035f), 0.15f, In + 0.05f), 0.02f, s < 0 ? 0.09f : 0.05f, enamel); }
        }

        // ------------------------------------------------------------------ shops and other public places

        /// <summary>A glazed shop door (a pair, if it's wide), a kick plate, a pull, the closed sign turned round.</summary>
        void ShopDoor(Transform t, float w, float h)
        {
            var frame = InteriorKit.Mat("#2a2d31", 0.6f, 0.7f); int n = w > 1.3f ? 2 : 1; float lw = w / n; InteriorKit.Pane(t, "glass", new Vector3(0, h / 2, -0.13f), w - 0.06f, h - 0.06f, life.Pane(false));
            for (int i = 0; i < n; i++)
            {
                float cx = -w / 2 + lw * (i + 0.5f); foreach (var s in new[] { -1, 1 }) InteriorKit.BoxC(t, "stile", new Vector3(cx + s * (lw / 2 - 0.045f), h / 2, -0.11f), new Vector3(0.09f, h, 0.05f), frame);
                InteriorKit.BoxC(t, "rail", new Vector3(cx, 0.11f, -0.11f), new Vector3(lw, 0.22f, 0.05f), frame); InteriorKit.BoxC(t, "rail", new Vector3(cx, h - 0.05f, -0.11f), new Vector3(lw, 0.1f, 0.05f), frame);
                InteriorKit.Cyl(t, "pull", new Vector3(cx + (n == 2 ? (i == 0 ? 1 : -1) : 1) * (lw / 2 - 0.15f), 0.85f, -0.04f), 0.014f, 0.45f, InteriorKit.Mat("#c4c6c8", 0.8f, 1f));
            }
            InteriorKit.Sign(t, "CLOSED", new Vector3(-w / 2 + lw / 2, 1.5f, -0.1f), Vector3.forward, 0.3f, 0.13f, InteriorKit.C("#f4f2ec"), InteriorKit.C("#a01818"));
            InteriorKit.BoxC(t, "mat", new Vector3(0, 0.006f, 0.6f), new Vector3(w + 0.3f, 0.012f, 0.9f), InteriorKit.Finish("carpet", InteriorKit.C("#2c2c2e"), Color.black, 0.02f)); Shut(t, w, h, -0.12f);
        }

        /// <summary>Plate glass on a low wall, thin dark frames, a display ledge.</summary>
        void ShopWindow(JObject o, int side)
        {
            float w = F(o, "w"), y0 = F(o, "y0"), y1 = F(o, "y1"), hh = y1 - y0, ym = (y0 + y1) / 2; var t = OnHouseWall(o, side, "Shopfront"); var frame = InteriorKit.Mat("#2a2d31", 0.6f, 0.7f); InteriorKit.Pane(t, "glass", new Vector3(0, ym, -0.16f), w, hh, life.Pane(false));
            foreach (var s in new[] { -1, 1 }) { InteriorKit.BoxC(t, "frame", new Vector3(s * (w / 2 - 0.03f), ym, -0.14f), new Vector3(0.06f, hh, 0.07f), frame); InteriorKit.BoxC(t, "frame", new Vector3(0, s < 0 ? y0 + 0.03f : y1 - 0.03f, -0.14f), new Vector3(w, 0.06f, 0.07f), frame); }
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 1.9f)); for (int i = 1; i < n; i++) InteriorKit.BoxC(t, "mullion", new Vector3(-w / 2 + w * i / n, ym, -0.14f), new Vector3(0.05f, hh, 0.06f), frame);
            InteriorKit.BoxC(t, "ledge", new Vector3(0, y0 - 0.015f, 0.02f), new Vector3(w, 0.03f, 0.34f), trimMat); for (int i = 0; i < n; i++) life.Window(t, new Vector3(-w / 2 + w * (i + 0.5f) / n, ym, 0.6f), 0, 1.3f);
        }

        void PublicDress()
        {
            foreach (JObject s in (JArray)house["signs"])
            {
                var n = new[] { new Vector2(0, 1), new Vector2(-1, 0), new Vector2(0, -1), new Vector2(1, 0) }[(int)s["rot"]];
                InteriorKit.Sign(dress, (string)s["text"], P(F(s, "x") + n.x * 0.03f, F(s, "y"), F(s, "z") + n.y * 0.03f), new Vector3(n.x, 0, -n.y), F(s, "w"), F(s, "h"), InteriorKit.C((string)s["bg"]), InteriorKit.C((string)s["fg"]), (bool)s["glow"]);
            }
            string top = (string)house["top"]; var line = InteriorKit.Mat("#c9c7c0", 0.3f); var steel = InteriorKit.Mat("#4a4d50", 0.4f, 0.6f); var joist = InteriorKit.Finish("boards", InteriorKit.C("#6a5236"), InteriorKit.C("#3a2a18"), 0.1f); bool wood = theme == "pub" && L.id == "pub";
            foreach (var r in roomOf.Values)
            {
                var q = (JArray)((JArray)r["rects"])[0]; float a = (float)q[0], b = (float)q[1], c = (float)q[2], d = (float)q[3];
                if (top == "tiles") { for (float x = a + 0.6f; x < b - 0.05f; x += 0.6f) GBox(dress, "grid", x - 0.012f, x + 0.012f, H - 0.012f, H, c, d, line); for (float z = c + 0.6f; z < d - 0.05f; z += 0.6f) GBox(dress, "grid", a, b, H - 0.012f, H, z - 0.012f, z + 0.012f, line); }
                else if (top == "joists") for (float x = a + 0.3f; x < b; x += 0.45f) GBox(dress, "joist", x - 0.03f, x + 0.03f, H - 0.17f, H, c, d, joist);
                else if (top == "steel")
                {
                    for (float z = c + 1.6f; z < d - 0.6f; z += 3.2f) { GBox(dress, "beam web", a, b, H - 0.3f, H, z - 0.012f, z + 0.012f, steel); GBox(dress, "beam flange", a, b, H - 0.32f, H - 0.3f, z - 0.08f, z + 0.08f, steel); }
                    if (b - a > 7) InteriorKit.NoShadows(InteriorKit.Cyl(dress, "duct", P(a, H - 0.6f, c + (d - c) * 0.28f), 0.19f, b - a, InteriorKit.Mat("#9a9c9e", 0.55f, 0.8f), Vector3.right));
                }
                else foreach (var z in new[] { c + 0.09f, d - 0.09f }) GBox(dress, "coving", a, b, H - 0.09f, H, z - 0.04f, z + 0.04f, InteriorKit.Mat("#efece4", 0.2f));
                if (!wood) continue;
                // The pub: panelling to waist height and a rail over it, broken for the doors and windows.
                var pan = InteriorKit.Finish("panelling", InteriorKit.C("#4a2c18"), InteriorKit.C("#2a1a0a"), 0.35f); var rail = InteriorKit.Mat("#3a2010", 0.5f);
                foreach (JObject w in (JArray)house["walls"])
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if ((string)w[side < 0 ? "A" : "B"] != (string)r["id"]) continue; string ax = (string)w["ax"]; float wc = F(w, "c"), cur = F(w, "a0") + In, end = F(w, "a1") - In; var gaps = new List<Vector2>();
                        foreach (JObject o in (JArray)house["doors"]) if ((string)o["ax"] == ax && Mathf.Abs(F(o, "c") - wc) < 0.01f) gaps.Add(new Vector2(F(o, "a") - F(o, "w") / 2 - 0.07f, F(o, "a") + F(o, "w") / 2 + 0.07f)); gaps.Add(new Vector2(end, end + 1)); gaps.Sort((m, n) => m.x.CompareTo(n.x));
                        foreach (var g in gaps) { float to = Mathf.Min(g.x, end); if (to - cur > 0.05f) { float f0 = wc + side * In, f1 = wc + side * (In + 0.018f), f2 = wc + side * (In + 0.045f); Along(ax, dress, "panelling", cur, to, Mathf.Min(f0, f1), Mathf.Max(f0, f1), 0.12f, 0.88f, pan); Along(ax, dress, "dado rail", cur, to, Mathf.Min(f0, f2), Mathf.Max(f0, f2), 0.88f, 0.93f, rail); } cur = Mathf.Max(cur, g.y); if (cur >= end) break; }
                    }
            }
            // The way out: a running man over it, an extinguisher by it.
            var man = InteriorProps.Find(lib, "EmergencyExitSign"); var ext = InteriorProps.Find(lib, "FireExtinguisher"); if (L.id == "pub_room" || L.id == "basement" || L.id == "pub_cellar") return;
            foreach (JObject o in (JArray)house["doors"])
            {
                string k = (string)o["kind"]; if (k != "shop" && k != "front" && k != "up") continue; int side = SideRoom(o, 1) != null ? 1 : -1; var t = OnHouseWall(o, side, "exit"); if (man != null) Item(t, man, new Vector3(0, F(o, "y1") + 0.16f, In + 0.04f), 0, 0.34f); if (ext != null) Item(t, ext, new Vector3(F(o, "w") / 2 + 0.24f, 0.35f, In + 0.1f), 0, 0.5f, true); break;
            }
        }

        void PublicLight(JObject l)
        {
            float x = F(l, "x"), z = F(l, "z"); string fix = (string)l["fix"]; var c = InteriorKit.C((long)l["colour"]); float drop = fix == "chandelier" ? 0.85f : fix == "pendant" ? 0.75f : fix == "bulb" ? 0.5f : 0.45f;
            var go = new GameObject("light " + l["room"]); go.transform.SetParent(lights, false); go.transform.localPosition = P(x, H - drop, z); var lt = go.AddComponent<Light>(); lt.type = LightType.Point; lt.color = c; lt.range = F(l, "range") + (H - 2.8f) * 0.8f;
            lt.intensity = Mathf.Clamp(lt.range * 0.17f, 0.7f, 1.6f) * (theme == "pub" || theme == "casino" ? 1.35f : L.id == "fight_club" || theme == "basement" ? 1.25f : 1f) * (H > 3.5f ? 1.2f : 1f); shaded++; lt.shadows = shaded <= 6 && (bool)l["shade"] ? LightShadows.Soft : LightShadows.None; lt.shadowStrength = 0.65f; lt.shadowNearPlane = 0.25f; life.Add(lt, -1);
            string was = prof.fixture; prof.fixture = fix; Fixture(x, z, c); prof.fixture = was;
        }

        int shaded;

        // ------------------------------------------------------------------ the small things, and the lights

        void HouseDress()
        {
            var hood = InteriorProps.Find(lib, "RangeHood"); var plate = InteriorKit.Mat("#f8f7f2", 0.6f);
            for (int i = 0; L.props != null && i < L.props.Length; i++)
            {
                var p = L.props[i]; var raw = RawProp(i); float y = raw["y"] != null ? (float)raw["y"] : 0; var n = PropFacing(p, raw); var half = LevelData.PropHalf(p); float d = Mathf.Abs(n.y) > 0.5f ? half.y : half.x;
                var t = new GameObject("by " + p.kind).transform; t.SetParent(dress, false); t.localPosition = P(p.x - n.x * d, y, p.z - n.y * d); t.localRotation = Facing(n);
                if (open) continue;
                if (p.kind == "cooker" && hood != null) Item(t, hood, new Vector3(0, 1.55f, 0.24f), 0, 0.6f, false);
                if (p.kind == "counter") foreach (var s in new[] { -0.7f, 0.1f }) InteriorKit.BoxC(t, "socket", new Vector3(s, 1.12f, 0.004f), new Vector3(0.146f, 0.086f, 0.01f), plate);
                if (p.item == "tv_43" || p.item == "tv_65" || p.item == "bedside" || p.kind == "computer_desk") InteriorKit.BoxC(t, "socket", new Vector3(0.45f, 0.3f, 0.004f), new Vector3(0.146f, 0.086f, 0.01f), plate);
            }
        }

        void HouseLights()
        {
            if (!(L.raw["lights"] is JArray all)) return;
            foreach (JObject l in all)
            {
                if (open) { PublicLight(l); continue; }
                int f = (int)l["f"]; float x = F(l, "x"), z = F(l, "z"), y = f * rise; var c = InteriorKit.C((long)l["colour"]); string room = (string)l["room"];
                var go = new GameObject("light " + room); go.transform.SetParent(lights, false); go.transform.localPosition = P(x, y + H - 0.75f, z);
                var lt = go.AddComponent<Light>(); lt.type = LightType.Point; lt.color = c; lt.range = F(l, "range"); lt.intensity = Mathf.Clamp(lt.range * 0.2f, 0.7f, 1.7f); lt.shadows = LightShadows.Soft; lt.shadowStrength = 0.7f; lt.shadowNearPlane = 0.25f;
                bool stairs = room == "Hallway" || room == "Landing"; life.Add(lt, stairs ? -1 : f);
                string was = prof.fixture; prof.fixture = room == "Kitchen" || room == "Bathroom" || room == "En-suite" || room == "Store" || room == "Dressing room" || room == "Cinema room" || room == "Shared landing" ? "panel" : room == "Garage" || room == "Gym" || room == "Home gym" || room == "Pool room" ? "strip" : "pendant";
                if (prof.fixture == "pendant")
                {
                    // On a short flex: a house's ceiling is low, and you walk under this one.
                    prof.fixture = was; var t = new GameObject("pendant").transform; t.SetParent(dress, false); t.localPosition = P(x, y + H, z); var flex = InteriorKit.Mat("#e8e6e0", 0.3f);
                    InteriorKit.Cyl(t, "rose", new Vector3(0, -0.03f, 0), 0.05f, 0.03f, flex); InteriorKit.Cyl(t, "flex", new Vector3(0, -0.22f, 0), 0.004f, 0.2f, flex);
                    InteriorKit.Cyl(t, "shade", new Vector3(0, -0.42f, 0), 0.17f, 0.2f, InteriorKit.Mat(InteriorKit.C("#e6dcc8"), 0.1f, 0f, null, InteriorKit.C("#c8a878") * 0.35f)); InteriorKit.Sphere(t, "bulb", new Vector3(0, -0.42f, 0), Vector3.one * 0.07f, InteriorKit.Glow(Color.Lerp(c, Color.white, 0.6f), 2.2f)); InteriorKit.NoShadows(t.gameObject);
                    go.transform.localPosition = P(x, y + H - 0.55f, z); continue;
                }
                int at = dress.childCount; Fixture(x, z, c); prof.fixture = was;
                for (int i = at; i < dress.childCount; i++) dress.GetChild(i).localPosition += new Vector3(0, y, 0);
            }
        }
    }

    /// <summary>
    /// What changes in a house while you're in it: only the floor you're on (and the stairs) is lit, the windows go from
    /// daylight to dark with the clock.
    /// </summary>
    public sealed class HouseLife : MonoBehaviour
    {
        public float rise = 2.72f;
        /// <summary>How many floors up a flat is: from the third you look over the roofs.</summary>
        public int level;
        [Serializable] struct Lamp { public Light light; public int floor; public float full; }
        readonly List<Lamp> lamps = new List<Lamp>(), days = new List<Lamp>();
        Material clear, frosted;
        Texture2D byDay, byNight;

        /// <summary>What's out of the window, out of focus: the terrace over the road, the sky, the road. At night, its lit windows and a street lamp.</summary>
        static Texture2D Outside(bool day)
        {
            const int W = 48, T = 32; var px = new Color[W * T]; var r = new System.Random(7); var brick = new[] { new Color(0.47f, 0.33f, 0.28f), new Color(0.52f, 0.42f, 0.35f), new Color(0.42f, 0.3f, 0.27f), new Color(0.62f, 0.58f, 0.52f) };
            for (int y = 0; y < T; y++) for (int x = 0; x < W; x++)
            {
                int house = x / 12, ix = x % 12; int roof = 20 + (house % 2); Color c;
                if (y < 5) c = day ? new Color(0.36f, 0.37f, 0.38f) : new Color(0.05f, 0.045f, 0.05f);
                else if (y < 7) c = day ? new Color(0.55f, 0.54f, 0.51f) : new Color(0.07f, 0.06f, 0.06f);
                else if (y < roof)
                {
                    c = brick[house % 4]; bool win = (ix > 1 && ix < 5 || ix > 7 && ix < 11) && (y > 14 && y < 19 || ix > 5 && y > 8 && y < 13), door = ix > 1 && ix < 5 && y < 13; bool lit = (house + (y > 14 ? 1 : 0)) % 3 == 0;
                    if (day) { if (win) c = new Color(0.62f, 0.68f, 0.74f); if (door) c = new Color(0.25f, 0.3f, 0.3f); } else c = win && lit ? new Color(0.75f, 0.52f, 0.25f) : c * 0.09f;
                }
                else if (y < roof + 4) c = day ? new Color(0.33f, 0.34f, 0.38f) : new Color(0.03f, 0.03f, 0.045f);
                else { float up = (y - roof) / 12f; c = day ? Color.Lerp(new Color(0.86f, 0.9f, 0.94f), new Color(0.68f, 0.78f, 0.9f), up) : Color.Lerp(new Color(0.09f, 0.08f, 0.12f), new Color(0.03f, 0.04f, 0.08f), up); }
                if (!day && (x - 30) * (x - 30) + (y - 21) * (y - 21) < 3) c = new Color(1f, 0.72f, 0.36f);
                px[y * W + x] = c;
            }
            // Out of focus: a small blur, then stretched.
            for (int pass = 0; pass < 2; pass++) { var o = (Color[])px.Clone(); for (int y = 0; y < T; y++) for (int x = 0; x < W; x++) { Color s = Color.black; int n = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int yy = y + j; if (yy < 0 || yy >= T) continue; s += o[yy * W + (x + i + W) % W]; n++; } px[y * W + x] = s / n; } }
            for (int i = 0; i < px.Length; i++) px[i].a = 1; var t = new Texture2D(W, T, TextureFormat.RGBA32, false) { name = day ? "outside by day" : "outside by night", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; t.SetPixels(px); t.Apply(); return t;
        }

        float next;

        internal Material Pane(bool frost)
        {
            if (clear == null) { clear = new Material(InteriorKit.NightGlass()) { name = "window glass" }; frosted = new Material(InteriorKit.NightGlass()) { name = "frosted glass" }; byDay = Outside(true); byNight = Outside(false); var over = new Vector2(0, level >= 6 ? 0.55f : level >= 3 ? 0.35f : level > 0 ? 0.12f : 0); clear.SetTextureOffset("_BaseMap", over); if (clear.HasProperty("_EmissionMap")) clear.SetTextureOffset("_EmissionMap", over); }
            return frost ? frosted : clear;
        }

        internal void Add(Light l, int floor) => lamps.Add(new Lamp { light = l, floor = floor, full = l.intensity });

        internal void Window(Transform t, Vector3 at, int floor, float strength)
        {
            var go = new GameObject("daylight"); go.transform.SetParent(t, false); go.transform.localPosition = at;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = 4.2f; l.intensity = strength; l.color = new Color(0.82f, 0.9f, 1f); l.shadows = LightShadows.None; days.Add(new Lamp { light = l, floor = floor, full = strength });
        }

        void Update() { if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.25f; Now(); }

        public void Now() => Show(Mathf.RoundToInt(Storeys.Level / rise), DayNow());

        static float DayNow() { float m = Core.GameClock.minuteOfDay(GameSession.Clock) / 60f; return Mathf.Clamp01(Mathf.Min((m - 6.5f) / 1.5f, (19.5f - m) / 1.5f)); }

        /// <summary>Light a floor (−1: all of them) as it is with this much daylight.</summary>
        public void Show(int floor, float day)
        {
            foreach (var l in lamps) { bool on = l.floor < 0 || floor < 0 || l.floor == floor; if (l.light.enabled != on) l.light.enabled = on; l.light.intensity = l.full * Mathf.Lerp(1f, 0.62f, day); }
            foreach (var l in days) { bool on = day > 0.02f && (floor < 0 || l.floor == floor); if (l.light.enabled != on) l.light.enabled = on; l.light.intensity = l.full * day; }
            if (clear == null) return;
            var night = new Color(0.02f, 0.03f, 0.06f); var sky = new Color(0.78f, 0.86f, 0.95f);
            foreach (var m in new[] { clear, frosted })
            {
                bool fr = m == frosted; var c = Color.Lerp(fr ? new Color(0.1f, 0.12f, 0.15f) : night, sky, day);
                m.EnableKeyword("_EMISSION"); m.SetFloat("_Smoothness", fr ? 0.4f : 0.9f); if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0);
                if (fr) { m.SetColor("_BaseColor", c * 0.6f); m.SetColor("_EmissionColor", c * 0.75f); continue; }
                // Clear glass shows the street over the road: its day picture or its night one, as bright as it is out.
                bool light = day > 0.35f; m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.025f)); if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", light ? byDay : byNight); m.SetColor("_EmissionColor", Color.white * (light ? Mathf.Lerp(0.45f, 1.05f, day) : 0.9f));
            }
        }
    }
}
