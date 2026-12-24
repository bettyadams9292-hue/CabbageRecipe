using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The names over the shops: the game's own chains, and between them local trades called after their street. The same
    /// shop always has the same name, and no two within a few doors share one.
    /// </summary>
    public sealed class TownShopSigns : IWorldLayer
    {
        public string Name => "town shop signs"; public int Order => 21; public float Radius => 150;
        public void Unload(RectInt cell) { }

        /// <summary>Each shop model's blank board: how high its middle is, how tall, and how much of the front it fills.</summary>
        static readonly Dictionary<string, (float y, float h, float wide)> Boards = new Dictionary<string, (float, float, float)>
        {
            ["1qjlcx68"] = (3.62f, 0.56f, 0.76f), ["21xr9lyi"] = (3.62f, 0.52f, 0.80f), ["4byg2qcs"] = (3.34f, 0.66f, 0.94f), ["lj3vm7lz"] = (3.10f, 0.50f, 0.82f),
            ["uy0rfqr3"] = (3.10f, 0.46f, 0.76f), ["1g4et8iu"] = (3.68f, 0.62f, 0.76f), ["ye9tf391"] = (3.72f, 0.54f, 0.80f), ["ns006"] = (2.90f, 0.46f, 0.60f),
        };
        static readonly string[] Trades = { "BAKERY", "BUTCHERS", "NEWS", "LAUNDERETTE", "PHARMACY", "CAFE", "HARDWARE", "DRY CLEANERS", "FLORIST", "BARBERS", "OPTICIANS", "PETS", "SHOE REPAIRS", "GREENGROCER", "TAILORS", "CARDS & GIFTS", "TRAVEL", "KEBABS", "PIZZA", "SEWING CENTRE" };
        static readonly (Color bg, Color fg)[] Looks =
        {
            (new Color(0.10f, 0.22f, 0.16f), new Color(0.93f, 0.88f, 0.70f)), (new Color(0.45f, 0.08f, 0.10f), Color.white), (new Color(0.08f, 0.14f, 0.30f), Color.white), (new Color(0.90f, 0.87f, 0.78f), new Color(0.12f, 0.12f, 0.12f)),
            (new Color(0.07f, 0.07f, 0.08f), new Color(0.92f, 0.80f, 0.45f)), (new Color(0.12f, 0.38f, 0.42f), Color.white), (new Color(0.85f, 0.62f, 0.12f), new Color(0.08f, 0.08f, 0.08f)), (new Color(0.36f, 0.18f, 0.36f), Color.white),
        };

        static TownData of; static Dictionary<int, int> pick;
        /// <summary>Which name each shop has: a chain (0 and up) or a trade (−1 and down), dealt out along the street.</summary>
        static Dictionary<int, int> Names(TownData d)
        {
            if (of == d && pick != null) return pick;
            of = d; pick = new Dictionary<int, int>(); var chains = ShopSigns.Chains; var last = new Dictionary<int, List<int>>();
            foreach (var p in d.plots)
            {
                if (!Boards.ContainsKey(d.models[p.model])) continue;
                if (!last.TryGetValue(p.street, out var l)) last[p.street] = l = new List<int>();
                bool chain = TownBuildings.Hash(p.seed, 31) % 100 < 45; int v = 0;
                for (uint k = 0; k < 24; k++) { v = chain ? (int)(TownBuildings.Hash(p.seed, 40 + k) % (uint)chains.Length) : -1 - (int)(TownBuildings.Hash(p.seed, 40 + k) % (uint)Trades.Length); if (!l.Contains(v)) break; }
                pick[p.id] = v; l.Add(v); if (l.Count > 11) l.RemoveAt(0);
            }
            return pick;
        }

        /// <summary>What a shop's sign says (null if it has none), for what goes in its window.</summary>
        public static string Text(TownData d, TownData.Plot p) { if (!Names(d).TryGetValue(p.id, out int v)) return null; if (v < 0) return Trades[-1 - v]; var b = ShopSigns.For("shop", ShopSigns.Chains[v], null); return b.text; }

        /// <summary>"HIGH STREET EAST" is HIGH ST, "MARKET LANE" is MARKET LANE: what a shop would call its road.</summary>
        static string Road(string s) { s = s.ToUpperInvariant(); foreach (var e in new[] { " EAST", " WEST", " NORTH", " SOUTH" }) if (s.EndsWith(e)) s = s.Substring(0, s.Length - e.Length); return s.EndsWith(" STREET") ? s.Substring(0, s.Length - 4) : s.EndsWith(" ROAD") ? s.Substring(0, s.Length - 2) : s; }

        /// <summary>Made-up firms: a family or place name and what they do.</summary>
        static readonly string[] Who = { "HOLLINS", "TANPIT", "R. DODDS & SON", "STAITHES", "J. RUTTER", "COLLIERY LANE", "GANTRY", "M. HESLOP", "BRACK", "KIELDER", "T. OXLEY", "FERRYSIDE", "P. STOBBS", "BASIN ST" }, What = { "JOINERY", "TYRES & EXHAUSTS", "FABRICATION", "PALLETS", "MOT & SERVICE", "PLASTICS", "SCAFFOLDING", "COLD STORE", "PRINT", "GLASS", "HAULAGE", "PLANT HIRE", "METALS", "UPHOLSTERY", "PLUMBING SUPPLIES" };
        /// <summary>The firm's name over the door of a unit or across the front of a shed; one in nine is standing empty and to let.</summary>
        static void Firm(TownData d, TownData.Plot p, bool small, Transform parent)
        {
            uint h = TownBuildings.Hash(p.seed, 35); bool let = h % 9 == 0; var size = TownBuildings.WorksSize(small); string text = let ? "UNIT TO LET" : Who[(h >> 4) % (uint)Who.Length] + " " + What[(h >> 12) % (uint)What.Length]; var (bg, fg) = let ? (new Color(0.93f, 0.93f, 0.90f), new Color(0.62f, 0.10f, 0.10f)) : Looks[(h >> 20) % (uint)Looks.Length];
            var root = new GameObject("works sign").transform; root.SetParent(parent, false); root.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y), Quaternion.Euler(0, p.yaw + 180, 0));
            if (small) ShopSigns.Board(root, text, bg, fg, new Vector3(3.0f, 3.02f, -size.z / 2 - 0.05f), let ? 3.4f : 5.4f, 0.72f); else ShopSigns.Board(root, text, bg, fg, new Vector3(0, 5.08f, -size.z / 2 - 0.05f), let ? 5f : 10.5f, 0.74f);
        }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; var names = Names(d);
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; string id = d.models[p.model]; if (TownBuildings.Drawn(id) && p.half != 2) { Firm(d, p, id == "unit", parent); yield return null; continue; }
                if (!names.TryGetValue(p.id, out int v) || !Boards.TryGetValue(id, out var b)) continue; var m = ModelStock.Get(id); if (m == null) continue;
                string text; Color bg, fg; bool stripe = false; Color? accent = null;
                if (v >= 0) { var brand = ShopSigns.For("shop", ShopSigns.Chains[v], null); text = brand.lower ? brand.text.ToLowerInvariant() : brand.text; bg = brand.bg; fg = brand.fg; stripe = brand.stripe; accent = brand.accent; }
                else { text = Road(d.streets[p.street].name) + " " + Trades[-1 - v]; (bg, fg) = Looks[TownBuildings.Hash(p.seed, 33) % (uint)Looks.Length]; }
                var root = new GameObject("shop sign").transform; root.SetParent(parent, false); root.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y), Quaternion.Euler(0, p.yaw + 180, 0));   // a board reads from its −Z side
                ShopSigns.Board(root, text, bg, fg, new Vector3(0, b.y, -m.size.z / 2 + 0.08f), m.size.x * b.wide, b.h, 0.18f, false, stripe, accent);
                yield return null;
            }
        }
    }
}
