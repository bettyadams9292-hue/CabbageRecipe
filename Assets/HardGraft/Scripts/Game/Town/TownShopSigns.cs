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
            [Corner] = (3.10f, 0.50f, 0.80f),
        };
        /// <summary>The green corner shops stood without a name till 26 December: they're dealt theirs after all the others, whose names stay as they were.</summary>
        const string Corner = "vfkgffjv", Pub = "22j4dcdp";
        static readonly string[] Pubs = { "THE LAST SHIFT", "THE KEELMAN’S REST", "THE WHIPPET & CAP", "THE PIT PROP", "THE HOLLINS ARMS", "THE FERRY INN", "THE CANNY LAD", "THE LAMP ROOM" };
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
            foreach (bool corner in new[] { false, true }) foreach (var p in d.plots)
            {
                string id = d.models[p.model]; if (!Boards.ContainsKey(id) || corner != (id == Corner)) continue;
                if (!last.TryGetValue(p.street, out var l)) last[p.street] = l = new List<int>();
                bool chain = TownBuildings.Hash(p.seed, 31) % 100 < 45; int v = 0;
                for (uint k = 0; k < 24; k++) { v = chain ? (int)(TownBuildings.Hash(p.seed, 40 + k) % (uint)chains.Length) : -1 - (int)(TownBuildings.Hash(p.seed, 40 + k) % (uint)Trades.Length); if (!l.Contains(v)) break; }
                pick[p.id] = v; l.Add(v); if (l.Count > 11) l.RemoveAt(0);
            }
            return pick;
        }

        /// <summary>What a shop sells: a chain's name, or one of the trades (null if it isn't a shop). For its window and the board outside.</summary>
        public static string Trade(TownData d, TownData.Plot p) { if (!Names(d).TryGetValue(p.id, out int v)) return null; if (v < 0) return Trades[-1 - v]; var b = ShopSigns.For("shop", ShopSigns.Chains[v], null); return b.text; }

        /// <summary>The town's own shops, by trade in the order of Trades: what somebody round here would call it.</summary>
        static readonly string[][] Own =
        {
            new[] { "STOTTIE & SONS", "THE PROVING DRAWER", "CANNY BAKES", "THE UPPER CRUST" }, new[] { "THE CHOP SHOP", "MEAT YOUR MAKER", "PRIME SUSPECTS", "OFFAL GOOD" }, new[] { "READ ALL ABOUT IT", "THE PAPER ROUND", "CORNER NEWS", "EXTRA! EXTRA!" }, new[] { "SOAP OPERA", "DUDS & SUDS", "THE SPIN CYCLE", "WISHY WASHY" },
            new[] { "QUAY PHARMACY", "THE GOOD CHEMIST", "BRACK PHARMACY", "THE PILL BOX" }, new[] { "THE PIT PONY CAFE", "CANNY CUPPA", "THE BAIT CABIN", "PET’S CAFE" }, new[] { "A SCREW LOOSE", "NUTS & BOLTS", "KNOBS & KNOCKERS", "THE TOOL SHED" }, new[] { "PRESS HERE", "STAIN ALIVE", "CLEAN GETAWAY", "THE CREASE" },
            new[] { "PETAL PUSHERS", "FLORIST GUMP", "THE DAISY CHAIN", "BLOOMIN’ LOVELY" }, new[] { "FADE AWAY", "SHORT BACK & SIDES", "HAIR FORCE ONE", "A CUT BELOW" }, new[] { "EYE EYE PET", "FOR EYES", "SEE HERE", "THE SPEC SHOP" }, new[] { "PAWS FOR THOUGHT", "FINS & FEATHERS", "THE HAPPY HAMSTER", "SCALES & TAILS" },
            new[] { "SOLE TRADER", "WELL HEELED", "COBBLERS!", "THE LAST RESORT" }, new[] { "LEEK & SONS", "THE TOP BANANA", "PLOT 14 VEG", "TATIES & THAT" }, new[] { "INSIDE LEG", "STITCHED UP", "TAILOR MAID", "THE CUTTING ROOM" }, new[] { "THINKING OF YOUSE", "BITS & BOBS", "CARD SHARPS", "PRESENT COMPANY" },
            new[] { "GANNIN’ PLACES", "HOWAY HOLIDAYS", "TYNE TO GO", "AWAY WI’ YE" }, new[] { "DONER KNOW", "SHISH HAPPENS", "LAMB OF HOPE", "WRAP STAR" }, new[] { "PIZZA THE ACTION", "PARMO PALACE", "CRUST ALMIGHTY", "THE DOUGH BRO" }, new[] { "KNIT WITS", "THE BOBBIN BOX", "THE REEL THING", "SEW WHAT" },
        };
        static readonly string[] Family = { "DODDS", "HESLOP", "RUTTER", "OXLEY", "STOBBS", "HOLLINS", "CHARLTON-SMITH", "TULIP", "RIDLEY", "BLENKIN", "ROBSON", "MILBURN & CO", "ARKLE", "NIXON", "ELLIOT", "PURVIS", "TELFER", "HEDLEY", "YOUNGER", "BATEY" };
        static readonly string[] Short = { "BAKERY", "BUTCHER", "NEWS", "WASH", "PHARMACY", "CAFE", "HARDWARE", "CLEANERS", "FLOWERS", "BARBER", "OPTICIAN", "PETS", "SHOES", "FRUIT & VEG", "TAILOR", "CARDS", "TRAVEL", "KEBABS", "PIZZA", "SEWING" };

        static Dictionary<int, string> called; static TownData calledOf;
        /// <summary>What it says over the door. About a third have a name of their own, each used no more than twice in the town; most are a family's; a few go by their street.</summary>
        public static string Text(TownData d, TownData.Plot p)
        {
            var names = Names(d); if (!names.TryGetValue(p.id, out int mine)) return null; if (mine >= 0) return Trade(d, p);
            if (calledOf != d || called == null)
            {
                calledOf = d; called = new Dictionary<int, string>(); var used = new Dictionary<string, int>();
                foreach (bool corner in new[] { false, true }) foreach (var q in d.plots)
                {
                    if (!names.TryGetValue(q.id, out int v) || v >= 0 || corner != (d.models[q.model] == Corner)) continue; int t = -1 - v; uint roll = TownBuildings.Hash(q.seed, 61) % 100; string s = null;
                    if (roll < 40) for (uint k = 0; k < 4 && s == null; k++) { var o = Own[t][(TownBuildings.Hash(q.seed, 63) + k) % 4]; used.TryGetValue(o, out int n); if (n < 2) { used[o] = n + 1; s = o; } }
                    if (s == null && roll < 88) { string f = Family[TownBuildings.Hash(q.seed, 65) % (uint)Family.Length], what = Trades[t]; s = (TownBuildings.Hash(q.seed, 67) % 4) switch { 0 when f.IndexOf('&') < 0 => f + " & SON " + what, 1 => "J. " + f + " " + what, 2 when f.IndexOf('&') < 0 => f + "’S " + what, _ => f + " " + what }; }
                    called[q.id] = s ?? Road(d.streets[q.street].name) + " " + Trades[t];
                }
            }
            return called.TryGetValue(p.id, out var c) ? c : null;
        }

        /// <summary>How a shop in the town presents itself, for its front (ShopFit). False if it isn't one.</summary>
        public static bool Look(TownData d, TownData.Plot p, out ShopFit.Look look)
        {
            look = default; if (d.models[p.model] == Pub) { int n = 0; foreach (var q in d.plots) { if (q.id == p.id) break; if (d.models[q.model] == Pub) n++; } look = ShopFit.Pub(Pubs[n % Pubs.Length], TownBuildings.Hash(p.seed, 91)); return true; }
            if (!Names(d).TryGetValue(p.id, out int v)) return false; bool let = TownBuildings.Hash(p.seed, 421) % 100 < 7;
            if (v >= 0) look = ShopFit.Of(ShopSigns.For("shop", ShopSigns.Chains[v], null)); else { var (bg, fg) = Looks[TownBuildings.Hash(p.seed, 33) % (uint)Looks.Length]; look = ShopFit.Own(Text(d, p), -1 - v, TownShopfronts.Display(Trades[-1 - v]), bg, fg, Trades[-1 - v], TownBuildings.Hash(p.seed, 33)); }
            if (let) look.inside = 21; return true;
        }
        /// <summary>A local shop for a building on the fight streets that the game has no name for.</summary>
        /// <summary>A local shop by its name and its place in the list of trades.</summary>
        public static ShopFit.Look Trader(string text, int t, uint seed) => ShopFit.Own(text, t, TownShopfronts.Display(Trades[t]), Color.black, Color.white, Trades[t], seed);
        /// <summary>A name and colours for a building drawn by itself.</summary>
        public static ShopFit.Look Example(string id, uint seed) => id == Pub ? ShopFit.Pub(Pubs[seed % Pubs.Length], seed) : Local(seed);
        public static ShopFit.Look Local(uint seed) { int t = (int)(TownBuildings.Hash((int)seed, 81) % (uint)Trades.Length); var (bg, fg) = Looks[TownBuildings.Hash((int)seed, 83) % (uint)Looks.Length]; return ShopFit.Own(TownBuildings.Hash((int)seed, 85) % 2 == 0 ? Own[t][TownBuildings.Hash((int)seed, 87) % 4] : Family[TownBuildings.Hash((int)seed, 89) % (uint)Family.Length] + "’S " + Trades[t], t, TownShopfronts.Display(Trades[t]), bg, fg, Trades[t], seed); }

        /// <summary>A sign hung out over the pavement on an iron bracket, read from both ways along the street.</summary>
        static void Hanging(TownData d, TownData.Plot p, int v, Color bg, Color fg, float x, float y, float face, Transform parent)
        {
            string text = v < 0 ? Short[-1 - v] : ShopSigns.For("shop", ShopSigns.Chains[v], null).text; if (text.Length > 11) return;
            var root = new GameObject("hanging sign").transform; root.SetParent(parent, false); var turn = Quaternion.Euler(0, p.yaw, 0); root.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y) + turn * new Vector3(x, y, face + 0.52f), turn * Quaternion.Euler(0, 90, 0));
            var mark = Logos.Find("@" + text);
            if (mark != null)
            {
                // Its emblem, both sides, on a board of its own colour.
                var j = new Joinery(); foreach (bool turned in new[] { false, true }) { j.turn = turned ? Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) : (Matrix4x4?)null; j.Ink(bg, 0.5f); j.Box(-0.30f, 0.30f, -0.30f, 0.22f, 0, 0.028f, 0.008f); float k = 0.44f / Mathf.Max(mark.box.width, mark.box.height); Logos.Draw(j, mark, 0, -0.04f - mark.box.center.y * k, 0.028f, k, bg, 0.6f, 0.4f); } j.turn = null; j.Finish("emblem", root, false);
            }
            else { ShopSigns.Board(root, text, bg, fg, Vector3.zero, 0.74f, 0.42f, 0.05f); var other = ShopSigns.Board(root, text, bg, fg, new Vector3(0, 0, 0.0255f), 0.74f, 0.42f, 0.002f); other.transform.localRotation = Quaternion.Euler(0, 180, 0); }
            var iron = StreetKit.Colour(new Color(0.03f, 0.03f, 0.035f), 0.4f);
            foreach (var (at, size) in new[] { (new Vector3(0.07f, 0.27f, 0), new Vector3(0.94f, 0.03f, 0.03f)), (new Vector3(-0.3f, 0.235f, 0), new Vector3(0.015f, 0.06f, 0.015f)), (new Vector3(0.3f, 0.235f, 0), new Vector3(0.015f, 0.06f, 0.015f)), (new Vector3(0.53f, 0.20f, 0), new Vector3(0.03f, 0.30f, 0.10f)) })
            { var bar = GameObject.CreatePrimitive(PrimitiveType.Cube); bar.name = "bracket"; Object.DestroyImmediate(bar.GetComponent<Collider>()); bar.transform.SetParent(root, false); bar.transform.localPosition = at; bar.transform.localScale = size; bar.GetComponent<MeshRenderer>().sharedMaterial = iron; }
        }

        /// <summary>Who has the offices: cut into the frieze over the arches.</summary>
        static readonly string[][] Offices =
        {
            new[] { "TULIP & HESLOP SOLICITORS", "ARKLE NIXON LAW", "PURVIS & BATEY SOLICITORS" }, new[] { "TELFER ACCOUNTANTS", "YOUNGER & CO ACCOUNTANTS", "TALLY & SUM" }, new[] { "FERRYSIDE HOUSE", "GANTRY CHAMBERS", "STAITHES HOUSE" }, new[] { "KIELDER INSURANCE", "HEDLEY RECORDS", "BRACK MUTUAL" },
            new[] { "ELLIOT ESTATE AGENTS", "HOWAY HOMES", "MILBURN LETTINGS" }, new[] { null, (string)null, null }, new[] { "BRACK DENTAL", "THE TOOTH HURTS", "QUAY DENTAL" }, new[] { "HOUSING ADVICE CENTRE", "BRACK COUNCIL", "CITIZENS’ OFFICE" },
        };
        /// <summary>Which of the eight office rooms is behind the glass (TownShopfronts), so the name and the room agree.</summary>
        public static int Office(TownData.Plot p) => (int)(TownBuildings.Hash(p.seed, 71) % 8);

        /// <summary>"HIGH STREET EAST" is HIGH ST, "MARKET LANE" is MARKET LANE: what a shop would call its road.</summary>
        static string Road(string s) { s = s.ToUpperInvariant(); foreach (var e in new[] { " EAST", " WEST", " NORTH", " SOUTH" }) if (s.EndsWith(e)) s = s.Substring(0, s.Length - e.Length); return s.EndsWith(" STREET") ? s.Substring(0, s.Length - 4) : s.EndsWith(" ROAD") ? s.Substring(0, s.Length - 2) : s; }

        /// <summary>Made-up firms: a family or place name and what they do.</summary>
        static readonly string[] Who = { "HOLLINS", "TANPIT", "R. DODDS & SON", "STAITHES", "J. RUTTER", "COLLIERY LANE", "GANTRY", "M. HESLOP", "BRACK", "KIELDER", "T. OXLEY", "FERRYSIDE", "P. STOBBS", "BASIN ST" }, What = { "JOINERY", "TYRES & EXHAUSTS", "FABRICATION", "PALLETS", "MOT & SERVICE", "PLASTICS", "SCAFFOLDING", "COLD STORE", "PRINT", "GLASS", "HAULAGE", "PLANT HIRE", "METALS", "UPHOLSTERY", "PLUMBING SUPPLIES" };
        const int Firms = 30;
        /// <summary>Which of the thirty firms (Tools/Signs/firms.py) has this unit; one in eleven is to let. Next door is never the same firm.</summary>
        /// <summary>Which firm's board a works unit has (Tools/Signs/firms.py, in order), or -1 for one that's to let.</summary>
        public static int FirmNumber(TownData.Plot p, int which) { uint h = TownBuildings.Hash(p.seed, 35 + (uint)which); return h % 11 == 0 ? -1 : (p.id * 7 + which * 11 + (int)(h % 3)) % Firms; }
        public static Logos.Logo FirmBoard(TownData.Plot p, int which) { uint h = TownBuildings.Hash(p.seed, 35 + (uint)which); return h % 11 == 0 ? Logos.Find("firm.let") : Logos.Find("firm." + (p.id * 7 + which * 11 + (int)(h % 3)) % Firms); }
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
                if (Estates.Is(id)) { if (p.half != 2 && Estates.Sign(p, id, parent, _ => { var l = Offices[Office(p)]; return l[TownBuildings.Hash(p.seed, 77) % (uint)l.Length]; }, i => { uint h = TownBuildings.Hash(p.seed, 35 + (uint)i); return h % 9 == 0 ? "UNIT TO LET" : Who[(h >> 4) % (uint)Who.Length] + " " + What[(h >> 12) % (uint)What.Length]; })) yield return null; continue; }
                if (id == "xxjwcyov")
                {
                    var l = Offices[Office(p)]; string who = l[TownBuildings.Hash(p.seed, 77) % (uint)l.Length]; if (who == null) continue; var stone = new GameObject("office name").transform; stone.SetParent(parent, false); stone.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y), Quaternion.Euler(0, p.yaw + 180, 0));
                    ShopSigns.Board(stone, who, new Color(0.60f, 0.53f, 0.43f), new Color(0.13f, 0.11f, 0.09f), new Vector3(0, ModelFix.Y(id, 4.90f), -3.735f), Mathf.Min(7.4f, 0.27f * who.Length + 0.8f), 0.34f, 0.05f, false, false, null, "serif"); yield return null; continue;
                }
                if (!names.TryGetValue(p.id, out int v) || !Boards.TryGetValue(id, out var b)) continue; var m = ModelStock.Get(id); if (m == null) continue; bool shop = ModelFix.Shop(id);
                string text; Color bg, fg; bool stripe = false; Color? accent = null;
                if (v >= 0) { var brand = ShopSigns.For("shop", ShopSigns.Chains[v], null); text = brand.lower ? brand.text.ToLowerInvariant() : brand.text; bg = brand.bg; fg = brand.fg; stripe = brand.stripe; accent = brand.accent; }
                else { text = Text(d, p); (bg, fg) = Looks[TownBuildings.Hash(p.seed, 33) % (uint)Looks.Length]; }
                var root = new GameObject("shop sign").transform; root.SetParent(parent, false); root.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y), Quaternion.Euler(0, p.yaw + 180, 0));   // a board reads from its −Z side
                if (!shop && TownBuildings.Hash(p.seed, 73) % 100 < 38) Hanging(d, p, v, bg, fg, m.size.x * (TownBuildings.Hash(p.seed, 75) % 2 == 0 ? 0.40f : -0.40f), b.y + b.h / 2 + 0.42f, m.size.z / 2 - 0.12f, parent);
                if (shop) { yield return null; continue; }   // its name is on its own fascia
                ShopSigns.Board(root, text, bg, fg, new Vector3(0, b.y, -m.size.z / 2 + 0.08f), m.size.x * b.wide, b.h, 0.18f, false, stripe, accent);
                yield return null;
            }
        }
    }
}
