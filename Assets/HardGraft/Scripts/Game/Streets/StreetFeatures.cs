using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The things on a street the game's prompts point at, drawn where the level puts them as LevelView draws them:
    /// what you can search (containers) where no prop already stands for it, the pawn shop's cash hatch, cash machines
    /// set into the wall, the bank's ground floor, the subway steps, the lock-up and the level's gates. Each is named
    /// after what it is ("container bins", "gate stairs_gate", "lockup door") so gameplay can find and move it.
    /// </summary>
    sealed partial class SideBuilder
    {
        Transform features;

        void Features()
        {
            features ??= Child("features");
            if (s.far) return;
            Containers();
            Stations();
            Gates();
            foreach (var e in s.exits) if (s.SubwayStairs(e) && KeepBuilding(e.x)) SubwayStairs(e.x, e.label);
            foreach (var c in s.level.containers ?? System.Array.Empty<LevelData.Container>())
                if (c.id == "lockup" && KeepBuilding(c.x)) Lockup(c.x);
        }

        // ---- containers ------------------------------------------------------------------------------------------

        static string[] PropsFor(string kind)
        {
            switch (kind)
            {
                case "bin": return new[] { "bin" };
                case "skip": return new[] { "skip", "dumpster" };
                case "car": return new[] { "car", "van", "abandoned_car", "homecar" };
                case "dumpster": return new[] { "dumpster", "skip" };
                case "crate": return new[] { "crates", "pallets", "cardboard", "container" };
                case "bag": return new[] { "rubbish_bags", "cardboard" };
                default: return new[] { "market_stall", "kiosk", "vending" };
            }
        }

        static string[] ContainerRoles(string kind)
        {
            switch (kind)
            {
                case "bin": return new[] { "prop.bin" };
                case "skip": return new[] { "prop.skip" };
                case "car": return new[] { "prop.car" };
                case "dumpster": return new[] { "prop.dumpster" };
                case "crate": return new[] { "prop.crates" };
                case "bag": return new[] { "prop.rubbish_bags" };
                default: return System.Array.Empty<string>();
            }
        }

        /// <summary>Anything you can search that no street prop already stands for gets its own thing, at its spot.</summary>
        void Containers()
        {
            foreach (var c in s.level.containers ?? System.Array.Empty<LevelData.Container>())
            {
                if (c.id == "lockup" || !KeepGround(c.x)) continue;
                bool covered = false;
                foreach (var p in s.props)
                    if (System.Array.IndexOf(PropsFor(c.kind), p.kind) >= 0 && Mathf.Abs(p.x - c.x) < LevelData.PropHalf(p).x + 1.0f) covered = true;
                if (covered) continue;
                var at = L(c.x, Mathf.Min(c.z, kerb > 0 ? kerb - 0.4f : c.z));
                var e = StreetKit.First(lib, StreetRng.Hash(s.id + ":container:" + c.id), ContainerRoles(c.kind));
                GameObject go;
                // Big things (a skip) stand back against the buildings, with room to walk past at the kerb.
                if (e != null && c.kind != "car" && kerb > 0 && e.size.x > 1.2f) at = L(c.x, Mathf.Max(back + e.size.z / 2 + 0.05f, Mathf.Min(c.z, kerb - 0.95f - e.size.z / 2)));
                if (e != null && c.kind == "car" && kerb > 0)
                {
                    // A parked car stands in the carriageway beside the kerb (about 0.25 m off the kerb face), on the
                    // road's surface: not half up on the pavement.
                    at = L(c.x, kerb + KerbDepth + 0.25f + e.size.x * 0.5f, RoadY);
                }
                if (e != null)
                {
                    go = StreetKit.Spawn(e, features, at, c.kind == "car" ? Quaternion.Euler(0, 90, 0) : ToRoad, 1f);
                    Box(features, "container solid", at, new Vector3(c.kind == "car" ? e.size.z : e.size.x, Mathf.Min(2f, e.size.y), c.kind == "car" ? e.size.x : e.size.z));
                }
                else if (c.kind == "locker") go = Lockers(at);
                else go = MarketStall(at, StreetRng.Hash(c.id));
                if (go != null) go.name = "container " + c.id;
            }
            // Market stalls the level puts as props (no library model for them yet): built here.
        }

        /// <summary>A market stall: a trestle of goods under a striped canopy on four poles.</summary>
        GameObject MarketStall(Vector3 at, uint seed)
        {
            var g = new GameObject("market stall");
            g.transform.SetParent(features, false);
            g.transform.localPosition = at;
            var r = new StreetRng(seed);
            var cloth = new[] { "#b3261e", "#1f4f8a", "#2a6a3a", "#d8a020" };
            var a = Hex(r.Pick(cloth));
            var pole = StreetKit.Colour(Hex("#3a3c40"), 0.4f);
            var wood = StreetKit.Colour(Hex("#8a6a44"), 0.2f);
            const float W = 2.4f, D = 1.1f;
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f })
                    Block(g.transform, "pole", new Vector3(sx * (W / 2 - 0.05f), 0, sz * (D / 2 - 0.05f)), new Vector3(0.05f, 2.2f, 0.05f), pole);
            Block(g.transform, "table", new Vector3(0, 0.82f, 0), new Vector3(W, 0.06f, D), wood);
            Block(g.transform, "skirt", new Vector3(0, 0.1f, -D / 2 + 0.02f), new Vector3(W, 0.72f, 0.02f), StreetKit.Colour(a * 0.8f, 0.2f));
            // Canopy in stripes, sloping to the front.
            for (int i = 0; i < 6; i++)
            {
                var stripe = Block(g.transform, "canopy", new Vector3(-W / 2 + W / 6 * (i + 0.5f), 2.2f, 0), new Vector3(W / 6, 0.04f, D + 0.4f), StreetKit.Colour(i % 2 == 0 ? a : Color.white, 0.3f));
                stripe.transform.localRotation = Quaternion.Euler(-8, 0, 0);
            }
            // Goods on the table: crates of produce, boxes.
            var goods = new[] { "#c8a020", "#7a9a3a", "#b3261e", "#d87a2a", "#6a4a8a" };
            for (int i = 0; i < 4; i++)
                Block(g.transform, "goods", new Vector3(-0.85f + i * 0.57f, 0.85f, -0.1f + (i % 2) * 0.2f), new Vector3(0.45f, 0.18f, 0.35f), StreetKit.Colour(Hex(goods[(int)((seed + i) % goods.Length)]), 0.3f));
            Box(g.transform, "stall solid", Vector3.zero, new Vector3(W, 1f, D));
            return g;
        }

        GameObject Lockers(Vector3 at)
        {
            var g = new GameObject("lockers");
            g.transform.SetParent(features, false);
            g.transform.localPosition = at;
            var steel = StreetKit.Colour(Hex("#5a6a7a"), 0.5f);
            for (int i = 0; i < 4; i++) Block(g.transform, "locker", new Vector3(-0.66f + i * 0.44f, 0, 0), new Vector3(0.42f, 1.8f, 0.5f), steel);
            Box(g.transform, "lockers solid", Vector3.zero, new Vector3(1.8f, 1.8f, 0.5f));
            return g;
        }

        // ---- stations --------------------------------------------------------------------------------------------

        void Stations()
        {
            foreach (var st in s.level.stations ?? System.Array.Empty<LevelData.Station>())
            {
                if (!KeepBuilding(st.x)) continue;
                if (st.id == "cash_hatch") CashHatch(st.x);
            }
        }

        /// <summary>A pawn shop's cash hatch: a small barred window with a steel tray, lit from inside, in the wall.</summary>
        void CashHatch(float x)
        {
            float wall = -back;
            var g = new GameObject("station cash_hatch");
            g.transform.SetParent(features, false);
            g.transform.localPosition = new Vector3(x, 0, wall);
            var steel = StreetKit.Colour(Hex("#8a9098"), 0.6f);
            Block(g.transform, "hatch frame", new Vector3(0, 0.95f, -0.04f), new Vector3(0.95f, 0.8f, 0.08f), StreetKit.Colour(Hex("#2a2c30"), 0.4f));
            Block(g.transform, "hatch glass", new Vector3(0, 1.05f, -0.09f), new Vector3(0.75f, 0.55f, 0.02f), StreetKit.Colour(new Color(1f, 0.85f, 0.55f), 0.8f, true));
            for (int i = -2; i <= 2; i++) Block(g.transform, "bar", new Vector3(i * 0.15f, 1.05f, -0.12f), new Vector3(0.02f, 0.55f, 0.02f), steel);
            Block(g.transform, "tray", new Vector3(0, 0.92f, -0.2f), new Vector3(0.6f, 0.04f, 0.3f), steel);
            ShopSigns.Board(g.transform, "CASH", Hex("#ffd200"), Hex("#c8102e"), new Vector3(0, 1.6f, -0.08f), 0.6f, 0.2f, 0.03f);
        }

        /// <summary>A cash machine set into the wall (the game builds them through the wall, never a kiosk).</summary>
        void AtmInWall(float x)
        {
            float wall = -back;
            var g = new GameObject("atm");
            g.transform.SetParent(features, false);
            g.transform.localPosition = new Vector3(x, 0, wall);
            Block(g.transform, "atm surround", new Vector3(0, 0.75f, -0.05f), new Vector3(0.75f, 1.25f, 0.1f), StreetKit.Colour(Hex("#2a2d33"), 0.5f));
            Block(g.transform, "atm screen", new Vector3(0, 1.38f, -0.11f), new Vector3(0.32f, 0.24f, 0.02f), StreetKit.Colour(new Color(0.45f, 0.75f, 1f), 0.8f, true));
            Block(g.transform, "atm keypad", new Vector3(0, 1.05f, -0.15f), new Vector3(0.36f, 0.05f, 0.14f), StreetKit.Colour(Hex("#b8bcc4"), 0.5f));
            ShopSigns.Board(g.transform, "CASH MACHINE", Hex("#1d4ea8"), Color.white, new Vector3(0, 1.72f, -0.08f), 0.7f, 0.14f, 0.03f);
        }

        /// <summary>A bank's ground floor (the game's bank_front): stone pilasters, glazed doors, its name over them.</summary>
        void BankFront(float x, float hx, string label)
        {
            float wall = -back;
            var g = new GameObject("bank front");
            g.transform.SetParent(features, false);
            g.transform.localPosition = new Vector3(x, 0, wall);
            var stone = StreetKit.Colour(Hex("#d8d0bc"), 0.3f);
            var glass = StreetKit.Colour(new Color(0.25f, 0.33f, 0.4f), 0.9f);
            float W = hx * 2;
            Block(g.transform, "plinth", new Vector3(0, 0, -0.08f), new Vector3(W, 0.5f, 0.16f), stone);
            Block(g.transform, "frieze", new Vector3(0, 3.0f, -0.1f), new Vector3(W, 0.6f, 0.2f), stone);
            int n = Mathf.Max(2, Mathf.RoundToInt(W / 1.6f));
            for (int i = 0; i <= n; i++) Block(g.transform, "pilaster", new Vector3(-W / 2 + W * i / n, 0, -0.1f), new Vector3(0.3f, 3.0f, 0.2f), stone);
            Block(g.transform, "glazing", new Vector3(0, 0.5f, -0.03f), new Vector3(W - 0.2f, 2.5f, 0.04f), glass);
            if (!string.IsNullOrEmpty(label))
                ShopSigns.Board(g.transform, label, Hex("#0f2a4a"), Hex("#e8dcb0"), new Vector3(0, 3.3f, -0.22f), Mathf.Min(W - 0.4f, 3.6f), 0.42f, 0.04f);
        }

        // ---- gates -----------------------------------------------------------------------------------------------

        /// <summary>The level's gates (a steel gate across the way, LevelView buildGate), shut: gameplay lifts "gate &lt;id&gt;".</summary>
        void Gates()
        {
            if (!(s.level.raw?["gates"] is JArray gates)) return;
            foreach (var t in gates)
            {
                if (!(t is JObject o)) continue;
                string id = (string)o["id"] ?? "gate";
                float x = (float?)o["x"] ?? 0, z0 = (float?)o["z0"] ?? -1, z1 = (float?)o["z1"] ?? 1;
                if (!KeepBuilding(x)) continue;
                var steel = StreetKit.Colour(Hex("#3a4048"), 0.5f);
                float len = Mathf.Abs(z1 - z0), zc = -(z0 + z1) / 2;
                var g = new GameObject("gate " + id);
                g.transform.SetParent(features, false);
                g.transform.localPosition = new Vector3(x, 0, zc);
                Block(g.transform, "rail", new Vector3(0, 2.26f, 0), new Vector3(0.08f, 0.08f, len), steel);
                Block(g.transform, "rail", new Vector3(0, 0.16f, 0), new Vector3(0.08f, 0.08f, len), steel);
                for (float z = -len / 2; z <= len / 2 + 0.01f; z += 0.14f) Block(g.transform, "bar", new Vector3(0, 0.2f, z), new Vector3(0.035f, 2.06f, 0.035f), steel);
                var bc = g.AddComponent<BoxCollider>();
                bc.center = new Vector3(0, 1.2f, 0);
                bc.size = new Vector3(0.12f, 2.4f, len);
                Block(features, "gate post", new Vector3(x, 0, -z0), new Vector3(0.15f, 2.6f, 0.15f), steel);
                Block(features, "gate post", new Vector3(x, 0, -z1), new Vector3(0.15f, 2.6f, 0.15f), steel);
            }
        }

        // ---- the subway steps ------------------------------------------------------------------------------------

        /// <summary>
        /// Steps down to the subway in the gap in the frontage (LevelView subwayEntrance): tiled walls with a blue band,
        /// black railings, yellow step nosings, a lit tunnel mouth, the SUBWAY sign (or the station's name) on a frame.
        /// </summary>
        void SubwayStairs(float x, string label)
        {
            const float W = 3.8f, len = 5.2f, drop = 3.0f;
            const int steps = 16;
            float stepW = W - 0.9f;
            float z0 = -back; // the top step, on the building line (local z grows into the buildings)
            var g = new GameObject("subway stairs");
            g.transform.SetParent(features, false);
            var concrete = StreetKit.Colour(Hex("#a7a49c"), 0.1f);
            var nosing = StreetKit.Colour(Hex("#d8b23a"), 0.4f);
            var tile = StreetKit.Colour(Hex("#e3dccb"), 0.5f);
            var band = StreetKit.Colour(Hex("#1f4fd1"), 0.5f);
            var rail = StreetKit.Colour(Hex("#17191c"), 0.5f);
            var lit = StreetKit.Colour(new Color(1f, 0.95f, 0.82f), 0.5f, true);
            for (int i = 0; i < steps; i++)
            {
                float tz = z0 + (i + 0.5f) * (len / steps);
                float ty = -(i + 1) * (drop / steps);
                Block(g.transform, "step", new Vector3(x, ty - 0.03f, tz), new Vector3(stepW, drop / steps + 0.03f, len / steps + 0.02f), concrete);
                Block(g.transform, "nosing", new Vector3(x, ty + drop / steps - 0.01f, tz - len / steps / 2 + 0.04f), new Vector3(stepW, 0.03f, 0.06f), nosing);
            }
            float zb = z0 + len;
            Block(g.transform, "landing", new Vector3(x, -drop - 0.2f, zb + 0.7f), new Vector3(stepW, 0.2f, 1.4f), concrete);
            Block(g.transform, "tunnel", new Vector3(x, -drop, zb + 1.5f), new Vector3(stepW + 0.1f, 2.6f, 0.2f), StreetKit.Colour(Hex("#07080b"), 0f));
            Block(g.transform, "tunnel light", new Vector3(x, -drop + 2.44f, zb + 1.3f), new Vector3(stepW, 0.12f, 0.3f), lit);
            foreach (float side in new[] { -1f, 1f })
            {
                float wx = x + side * (stepW / 2 + 0.12f);
                Block(g.transform, "wall", new Vector3(wx, -drop - 0.1f, z0 + (len + 1.6f) / 2), new Vector3(0.24f, drop + 1.1f, len + 1.6f), tile);
                Block(g.transform, "band", new Vector3(wx, -drop + 1.5f, z0 + (len + 1.6f) / 2), new Vector3(0.25f, 0.22f, len + 1.6f), band);
                for (int k = 0; k < 3; k++) Block(g.transform, "strip light", new Vector3(wx - side * 0.13f, -0.55f - k * 1.0f, z0 + 1.2f + k * 1.6f), new Vector3(0.05f, 0.08f, 0.9f), lit);
                for (float pz = z0 + 0.1f; pz <= z0 + len + 1.4f; pz += 0.9f) Block(g.transform, "railing post", new Vector3(wx, 1.0f, pz), new Vector3(0.05f, 1.0f, 0.05f), rail);
                Block(g.transform, "railing", new Vector3(wx, 1.97f, z0 + (len + 1.5f) / 2), new Vector3(0.06f, 0.06f, len + 1.3f), rail);
                Block(g.transform, "railing", new Vector3(wx, 1.42f, z0 + (len + 1.5f) / 2), new Vector3(0.04f, 0.04f, len + 1.3f), rail);
                // Paving beside the well out to the buildings either side.
                Slab(paveMat, paveTile, x + side * (stepW / 2 + 0.24f) - (side < 0 ? 0.7f : 0f), x + side * (stepW / 2 + 0.24f) + (side > 0 ? 0.7f : 0f), back - len - 1.6f, back);
                Box(features, "stair wall solid", new Vector3(wx, 0, z0 + (len + 1.6f) / 2), new Vector3(0.3f, 2f, len + 1.6f));
            }
            // The back of the well and a brick wall behind it, so the gap isn't a view into the block.
            Block(g.transform, "back wall", new Vector3(x, 0, zb + 2.6f), new Vector3(W + 0.2f, 4.5f, 0.3f), StreetKit.Colour(Hex("#7a4636"), 0.1f));
            Block(g.transform, "parapet", new Vector3(x, 0, zb + 1.6f), new Vector3(W, 1.1f, 0.25f), tile);
            // The frame over the top step carrying the sign.
            foreach (float side in new[] { -1f, 1f }) Block(g.transform, "frame", new Vector3(x + side * (stepW / 2 + 0.12f), 0, z0 - 0.05f), new Vector3(0.12f, 3.1f, 0.12f), rail);
            Block(g.transform, "frame", new Vector3(x, 3.04f, z0 - 0.05f), new Vector3(stepW + 0.4f, 0.12f, 0.12f), rail);
            string name = label != null && label.ToUpperInvariant().Contains("STATION") ? label.ToUpperInvariant().Replace("DOWN TO ", "") : "SUBWAY";
            ShopSigns.Board(g.transform, name, name == "SUBWAY" ? Hex("#1f4fd1") : Hex("#1d2230"), Color.white, new Vector3(x, 2.62f, z0 - 0.12f), stepW - 0.1f, (stepW - 0.1f) / (name == "SUBWAY" ? 4f : 6f), 0.04f, true);
        }

        // ---- the lock-up -----------------------------------------------------------------------------------------

        /// <summary>
        /// The boss-reward lock-up (LevelView buildLockup): a single brick garage in its gap in the frontage, its
        /// up-and-over door shut and padlocked ("lockup door", hung from "lockup pivot" at the top of the opening).
        /// </summary>
        void Lockup(float x)
        {
            const float W = 4.0f, D = 3.2f, H = 2.9f, dw = 2.6f, dh = 2.2f;
            var g = new GameObject("lockup");
            g.transform.SetParent(features, false);
            g.transform.localPosition = new Vector3(x, 0, -back);
            var brick = StreetKit.Colour(Hex("#9a6050"), 0.1f);
            var trim = StreetKit.Colour(Hex("#2a2c30"), 0.4f);
            float pier = (W - dw) / 2;
            foreach (float sx in new[] { -1f, 1f }) Block(g.transform, "pier", new Vector3(sx * (dw / 2 + pier / 2), 0, 0.15f), new Vector3(pier, H, 0.3f), brick);
            Block(g.transform, "lintel", new Vector3(0, dh, 0.15f), new Vector3(dw, H - dh, 0.3f), brick);
            Block(g.transform, "coping", new Vector3(0, H, 0.15f), new Vector3(W + 0.1f, 0.1f, 0.4f), trim);
            Block(g.transform, "roof", new Vector3(0, H - 0.08f, D / 2), new Vector3(W, 0.08f, D + 0.3f), StreetKit.Colour(Hex("#202124"), 0.1f));
            var block = StreetKit.Colour(Hex("#8e8c86"), 0.05f);
            Block(g.transform, "back wall", new Vector3(0, 0, D), new Vector3(W - 0.1f, H, 0.1f), block);
            foreach (float sx in new[] { -1f, 1f }) Block(g.transform, "side wall", new Vector3(sx * (W / 2 - 0.1f), 0, D / 2), new Vector3(0.1f, H, D), block);
            var pivot = new GameObject("lockup pivot").transform;
            pivot.SetParent(g.transform, false);
            pivot.localPosition = new Vector3(0, dh, -0.03f);
            var door = Block(pivot, "lockup door", new Vector3(0, -dh + 0.01f, 0), new Vector3(dw - 0.06f, dh - 0.02f, 0.05f), StreetKit.Colour(Hex("#9fb0a4"), 0.5f));
            door.AddComponent<BoxCollider>();
            Block(pivot, "handle", new Vector3(0, -dh + 0.42f, -0.04f), new Vector3(0.24f, 0.05f, 0.05f), trim);
            Block(pivot, "padlock", new Vector3(0, -dh + 0.07f, -0.05f), new Vector3(0.08f, 0.1f, 0.04f), StreetKit.Colour(Hex("#c9a227"), 0.6f));
            ShopSigns.Board(g.transform, "LOCK-UP 7", Hex("#e8e4dc"), Hex("#1a1a1a"), new Vector3(0, dh + 0.3f, -0.03f), 0.7f, 0.18f, 0.02f);
            Box(g.transform, "lockup piers solid", new Vector3(-(dw / 2 + pier / 2), 0, D / 2), new Vector3(pier, H, D));
            Box(g.transform, "lockup piers solid", new Vector3(dw / 2 + pier / 2, 0, D / 2), new Vector3(pier, H, D));
        }
    }
}
