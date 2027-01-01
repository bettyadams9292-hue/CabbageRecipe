using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Tower blocks, walk-up flats and the like, stood on the open grass of the estates: added to the plan as it's read, so everything that looks after a building (its windows,
    /// its lights, its footings, the map, the view from a distance) looks after these too. Where they go is in Resources/World/estates.txt, worked out by Tools/Town/estates.py:
    /// clear ground only, with a path to the pavement. The buildings are made by Tools/Buildings/blocks.py. No line in the file, no block: nothing else in the plan is changed.
    /// </summary>
    public static class Estates
    {
        /// <summary>What kind of houses they are in the plan: nobody's garden, no number on the door.</summary>
        public const string Prof = "flats";
        /// <summary>A school, a church, a supermarket: nobody lives there.</summary>
        public const string Civic = "civic";
        public static bool Is(string model) => model != null && model.IndexOf('.') > 0 && !model.StartsWith("home.");
        /// <summary>The Lord's house has no strip lights in it, nor anybody's curtains.</summary>
        /// <summary>A shop with a building of its own, and what's on its shelves behind the glass (Look/LitWindow.shader): 0 food and everything, 1 pets, 2 growing, 3 cars and parts, 4 carpets and settees, 5 tools, 6 a pub. -1 if it's no shop.</summary>
        public static int Store(string m) => m == null ? -1 : m.StartsWith("pets.") ? 1 : m.StartsWith("tools.") ? 5 : m.StartsWith("pub.") ? 6 : m.StartsWith("grow.") || m == "retail.c" ? 2 : m.StartsWith("motors.") || m == "retail.a" ? 3 : m == "retail.b" || m == "retail.d" ? 4 : m is "shop.super" or "shop.petrol" || m.StartsWith("retail.") ? 0 : -1;
        public static bool Dim(string model) => model != null && model.StartsWith("church.");
        /// <summary>Built since plastic and aluminium: dark grey frames, not white wood.</summary>
        public static bool Modern(string model) => model is "office.glass" or "flats.river.a" or "flats.river.b" or "health.centre" or "shop.super" || model != null && (model.StartsWith("shed.a") || model.StartsWith("shed.d") || model.StartsWith("unit.a") || model.StartsWith("retail.") || model.StartsWith("flats.store"));

        static System.Collections.Generic.Dictionary<string, int> doneUp;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { doneUp = null; signs = null; }
        /// <summary>The same house done up differently since (Tools/Buildings/variants.py): a bit under half of the commoner ones. Every opening is where it was, so only the shell is changed.</summary>
        public static string DoneUp(string id, uint h)
        {
            doneUp ??= new Dictionary<string, int>(); if (!doneUp.TryGetValue(id, out int n)) { while (n < 6 && Resources.Load<TextAsset>("Rebuilt/" + id + "~" + (n + 1)) != null) n++; doneUp[id] = n; }
            if (n == 0) return id; bool estate = id is "ns009" or "ns010"; uint r = h % 100, whole = estate ? 25u : 55u; return r < whole ? id : id + "~" + (1 + (r - whole) * (uint)n / (100 - whole));
        }

        struct Words { public string text, face; public Vector3 at; public float cap, room, glow; public Color ink; }
        static Dictionary<string, List<Words>> signs;
        static void Read()
        {
            if (signs == null)
            {
                signs = new Dictionary<string, List<Words>>(); var t = Resources.Load<TextAsset>("World/signs"); if (t != null) foreach (var line in t.text.Split('\n'))
                {
                    if (line.Length < 5 || line[0] == '#') continue; var f = line.Trim().Split('|'); if (f.Length < 4) continue; var n = System.Array.ConvertAll(f[2].Split(' '), s => float.Parse(s, CultureInfo.InvariantCulture)); if (!signs.TryGetValue(f[0], out var l)) signs[f[0]] = l = new List<Words>();
                    l.Add(new Words { text = f[1], face = f[3], at = new Vector3(n[0], n[1], n[2]), cap = n[3], room = n[4], ink = new Color(n[5], n[6], n[7]), glow = n[8] });
                }
            }
        }
        /// <summary>Where its own front door is, from its middle (true if it's been told).</summary>
        static bool Door(string id, out Vector2 at) { Read(); at = default; if (!signs.TryGetValue(id, out var l)) return false; foreach (var w in l) if (w.text == "*door") { at = new Vector2(w.at.x, w.at.z); return true; } return false; }
        /// <summary>What's written on a building of ours, letter by letter on its own front (Resources/World/signs.txt). *office and *firm stand for a name of its own.</summary>
        public static bool Sign(TownData.Plot p, string id, Transform parent, System.Func<int, string> office, System.Func<int, string> firm)
        {
            Read(); if (!signs.TryGetValue(id, out var all)) return false; var j = new Joinery();
            foreach (var w in all) { if (w.text == "*door" || w.text.StartsWith("*put:")) continue; if (w.text == "*pub") { Board(j, Logos.Find("PUB." + Called(p.house)), w.at, w.cap, w.room); continue; } if (w.text == "*pubpic") { Hung(j, Logos.Find("PUBPIC." + Called(p.house)), w.at, w.cap); continue; } if (w.text.StartsWith("*own:")) { Board(j, Logos.Find(w.text.Substring(5)), w.at, w.cap, w.room); continue; } if (w.text == "*neon") { j.Ink(w.ink, 0.5f, 1.35f); j.Box(-w.at.x - w.room / 2, -w.at.x + w.room / 2, w.at.y - w.cap / 2, w.at.y + w.cap / 2, w.at.z, w.at.z + 0.045f, 0.012f); continue; } if (w.text.StartsWith("*board")) { Board(j, TownShopSigns.FirmBoard(p, w.text[6] - '0'), w.at, w.cap, w.room); continue; } var logo = Logos.Find(w.text); if (logo != null) { float tall = Mathf.Min(w.cap * 2.3f, w.room * 0.96f / logo.box.width); Logos.Draw(j, logo, -w.at.x, w.at.y - tall / 2, w.at.z, tall, logo.dressed ? logo.bg : Color.grey, 1, Mathf.Max(1, tall * 0.9f), 0); continue; } string text = w.text == "*office" ? office(0) : w.text.StartsWith("*firm") ? firm(w.text[5] - '0') : w.text; if (!string.IsNullOrEmpty(text)) Letters.Write(j, w.face, text, -w.at.x, w.at.y, w.at.z, w.cap, Mathf.Clamp(w.cap * 0.12f, 0.02f, 0.09f), w.room, w.ink, Color.Lerp(w.ink, Color.black, 0.45f), w.glow); }
            var go = j.Finish("name on the building", parent, false); if (go == null) return false; go.transform.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y), Quaternion.Euler(0, p.yaw, 0)); return true;
        }

        /// <summary>A pub's picture (Tools/Signs/pubs.py), hung out over the pavement: painted on both sides of one board, end on to the wall.</summary>
        static void Hung(Joinery j, Logos.Logo l, Vector3 at, float tall)
        {
            if (l == null) return; var was = j.turn; var from = was ?? Matrix4x4.identity; float w = l.box.width * tall / 2, h = tall / 2;
            foreach (float way in new[] { 90f, -90f }) { j.turn = from * Matrix4x4.TRS(at, Quaternion.Euler(0, way, 0), Vector3.one); j.Ink(Color.Lerp(l.bg, Color.black, 0.45f), 0.4f); j.Box(-w, w, -h, h, 0, 0.026f, 0.004f); Logos.Draw(j, l, 0, -h, 0.026f, tall, l.bg, 1, 1); foreach (float x in new[] { -0.6f, 0.6f }) { j.Ink(new Color(0.05f, 0.05f, 0.055f), 0.5f); j.Box(w * x - 0.008f, w * x + 0.008f, h, h + 0.10f, 0, 0.008f); } }
            j.turn = was;
        }

        /// <summary>A firm's own board, designed in Tools/Signs/firms.py: a folded tray, a light box, slats or a painted panel, the size its logo wants, on brackets off the wall.</summary>
        internal static void Board(Joinery j, Logos.Logo l, Vector3 at, float high, float room)
        {
            if (l == null) return; float tall = Mathf.Min(high * 0.80f, (room - 0.30f) / l.box.width), w = Mathf.Min(room, l.box.width * tall + 0.34f) / 2, h = Mathf.Min(high, tall / 0.80f) / 2, u = -at.x, y = at.y, z = at.z + 0.13f; var steel = new Color(0.62f, 0.63f, 0.64f); float a = u - w, b = u + w;
            switch (l.board)
            {
                case Logos.Logo.Lightbox: j.Ink(steel, 0.55f); j.Box(a, b, y - h, y + h, at.z, z - 0.006f, 0.010f); j.Ink(l.bg, 0.62f, 0.30f); j.Box(a + 0.03f, b - 0.03f, y - h + 0.03f, y + h - 0.03f, at.z, z, 0.003f); break;
                case Logos.Logo.Slats:
                    // Boards fixed side to side with a shadow between each, in the firm's own colour.
                    j.Ink(Color.Lerp(l.bg, Color.black, 0.75f), 0.3f); j.Box(a, b, y - h, y + h, at.z, z - 0.03f, 0.006f); int n = Mathf.Max(3, Mathf.RoundToInt(h * 2 / 0.19f)); for (int i = 0; i < n; i++) { float y0 = Mathf.Lerp(y - h, y + h, i / (float)n), y1 = Mathf.Lerp(y - h, y + h, (i + 1f) / n); j.Ink(Color.Lerp(l.bg, Color.black, (i * 37 % 5) * 0.018f), 0.35f); j.Box(a + 0.004f, b - 0.004f, y0 + 0.006f, y1 - 0.006f, at.z, z, 0.006f); } break;
                case Logos.Logo.Painted:
                    j.Ink(Color.Lerp(l.bg, Color.black, 0.25f), 0.45f); j.Box(a - 0.04f, b + 0.04f, y - h - 0.04f, y + h + 0.04f, at.z, z - 0.02f, 0.02f); j.Ink(l.bg, 0.45f); j.Box(a, b, y - h, y + h, at.z, z, 0.008f); j.Ink(l.accent, 0.5f); { const float m = 0.045f, t = 0.012f; j.Box(a + m, b - m, y - h + m, y - h + m + t, z - 0.01f, z + 0.002f, 0.001f); j.Box(a + m, b - m, y + h - m - t, y + h - m, z - 0.01f, z + 0.002f, 0.001f); j.Box(a + m, a + m + t, y - h + m, y + h - m, z - 0.01f, z + 0.002f, 0.001f); j.Box(b - m - t, b - m, y - h + m, y + h - m, z - 0.01f, z + 0.002f, 0.001f); } break;
                default: j.Ink(l.bg, 0.5f, 0.05f); j.Box(a, b, y - h, y + h, at.z, z, 0.012f); j.Ink(Color.Lerp(l.bg, l.accent, 0.8f), 0.5f); j.Box(a, b, y - h, y - h + 0.03f, at.z, z + 0.004f, 0.003f); break;
            }
            Logos.Draw(j, l, u, y - tall / 2, z, tall, l.bg, 1, Mathf.Max(1, tall));
            // Lamps on arms along the top, for the painted ones.
            if (l.board == Logos.Logo.Painted) { int k = Mathf.Max(2, Mathf.RoundToInt(w * 2 / 1.9f)); for (int i = 0; i < k; i++) { float x = Mathf.Lerp(a, b, (i + 0.5f) / k); j.Ink(new Color(0.05f, 0.05f, 0.055f), 0.5f); j.Box(x - 0.012f, x + 0.012f, y + h + 0.08f, y + h + 0.10f, at.z, at.z + 0.48f, 0.004f); j.Lathe(x, y + h - 0.06f, at.z + 0.48f, 10, 0.095f, 0, 0.085f, 0.03f, 0.03f, 0.10f, 0.012f, 0.17f, 0, 0.17f); } }
        }

        /// <summary>What a building stands out on its own pavement ('*put:' in Resources/World/signs.txt): a pub's barrels of shrubs and its hanging baskets, real plants all of them.</summary>
        public static void Outside(TownData d)
        {
            Read(); var names = new List<string>(d.names); var items = new List<TownData.Item>(d.items); foreach (var p in d.plots)
            {
                if (!signs.TryGetValue(d.models[p.model], out var all)) continue; float a = p.yaw * Mathf.Deg2Rad; var fwd = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var right = new Vector2(fwd.y, -fwd.x);
                foreach (var w in all) { if (!w.text.StartsWith("*put:")) continue; string id = w.text.Substring(5); int m = names.IndexOf(id); if (m < 0) { m = names.Count; names.Add(id); } items.Add(new TownData.Item { m = (ushort)m, p = p.house + right * w.at.x + fwd * w.at.z, yaw = p.yaw, s = w.cap }); }
            }
            d.names = names.ToArray(); d.items = items.ToArray();
        }

        /// <summary>Whose pub it is: some had to go just over the line from the district they serve (the last column of estates.txt).</summary>
        static readonly Dictionary<Vector2Int, string> called = new Dictionary<Vector2Int, string>(); static Vector2Int Spot(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
        static string Called(Vector2 p) => called.TryGetValue(Spot(p), out var n) ? n : DistrictIdentity.At(p).name;
        static readonly List<(Vector2 c, Vector2 right, Vector2 fwd, Vector2 half)> kept = new List<(Vector2, Vector2, Vector2, Vector2)>();
        /// <summary>Ground somebody looks after: round a pub or a hardware shop, and well out in front of it, so you can see it and walk up to it. Nothing wild grows there (Greens.Read asks).</summary>
        public static bool Covers(Vector2 p) { foreach (var k in kept) { var o = p - k.c; if (Mathf.Abs(Vector2.Dot(o, k.right)) < k.half.x + 6 && Vector2.Dot(o, k.fwd) is var z && z > -k.half.y - 4 && z < k.half.y + 12) return true; } return false; }

        public static void Place(TownData d, byte[] wild)
        {
            kept.Clear(); called.Clear();
            var t = Resources.Load<TextAsset>("World/estates"); if (t == null) return; float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            var plots = new List<TownData.Plot>(d.plots); var models = new List<string>(d.models); var profs = new List<string>(d.profs); var paths = new List<TownData.Path>(d.paths); byte prof = (byte)profs.IndexOf(Prof); if (profs.IndexOf(Prof) < 0) { prof = (byte)profs.Count; profs.Add(Prof); }
            int green = System.Array.IndexOf(d.kinds, "green"); var away = new Vector2(99999, 99999); int added = 0; var laid = new List<TownData.Surf>(d.surfs); var fresh = new List<TownData.Path>();
            int Kind(string id) { int m = models.IndexOf(id); if (m < 0) { m = models.Count; models.Add(id); } return m; }
            foreach (var line in t.text.Split('\n'))
            {
                if (line.Length < 5 || line[0] == '#') continue; var f = line.Split('|'); if (f.Length < 4) continue;
                if (f[0].Trim() == "swap")
                {
                    // Some of one kind of building in the plan are another, on the same ground: swap | old | new new new | how many in a hundred | streets (or *) | what sort of place (or *)
                    string was = f[1].Trim(); int w0 = models.IndexOf(was); if (w0 < 0) continue; var to = f[2].Trim().Split(' '); int share = int.Parse(f[3].Trim()); string only = f.Length > 4 ? f[4].Trim() : "*", sort = f.Length > 5 ? f[5].Trim() : "*"; var streets = only == "*" ? null : new HashSet<string>(only.Split(',')); byte pair = 0; bool did = false;
                    for (int i = 0; i < d.plots.Length; i++)
                    {
                        var p = plots[i]; if (p.half == 2 && did) { p.model = pair; plots[i] = p; did = false; continue; } did = false; if (p.model != w0 || p.half == 2 || streets != null && !streets.Contains(d.streets[p.street].name) || sort != "*" && d.profs[p.prof] != sort) continue;
                        uint h = TownBuildings.Hash(p.seed, 811); if (h % 100 >= share) continue; var now = to[(h / 100) % (uint)to.Length]; if (!Rebuilt.Has(now)) continue; p.model = pair = (byte)Kind(now); plots[i] = p; did = p.half == 1;
                    }
                    continue;
                }
                string id = f[0].Trim(); if (!Rebuilt.Has(id)) { Debug.LogWarning("[estates] no building " + id); continue; }
                var at = f[1].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); var c = new Vector2(F(at[0]), F(at[1])); float yaw = F(at[2]); int street = int.Parse(f[2].Trim()); if (street >= d.streets.Length) continue; var s = Rebuilt.Size(id);
                int m = Kind(id); bool lived = id.StartsWith("tower.") || id.StartsWith("flats."), yard = f.Length > 4 && f[4].Trim() == "yard"; byte sortOf = prof; if (!lived) { int c0 = profs.IndexOf(Civic); if (c0 < 0) { c0 = profs.Count; profs.Add(Civic); } sortOf = (byte)c0; } if (m > 255) { Debug.LogError("[estates] too many kinds of building"); return; }
                if (f.Length > 5) called[Spot(c)] = f[5].Trim(); float a = yaw * Mathf.Deg2Rad; var fwd = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var right = new Vector2(fwd.y, -fwd.x); float w = s.x / 2 + 2, l = s.z / 2 + 2; Vector2 Q(float x, float z) => c + right * x + fwd * z;
                plots.Add(new TownData.Plot { id = plots.Count, street = street, prof = sortOf, model = (byte)m, half = 0, no = 0, count = 1, house = c, yaw = yaw, set = 2, seed = (int)(TownBuildings.Hash((int)(c.x * 7 + c.y * 13), 77) & 0x7fffffff), row = 0x40000000 + added, f0 = Q(-w, l), f1 = Q(w, l), b1 = Q(w, -l), b0 = Q(-w, -l) }); added++;
                bool In(Vector2 p, float more) { var o = p - c; return Mathf.Abs(Vector2.Dot(o, right)) < s.x / 2 + more && Mathf.Abs(Vector2.Dot(o, fwd)) < s.z / 2 + more; }
                if (id.StartsWith("pub.") || id.StartsWith("tools.")) { kept.Add((c, right, fwd, new Vector2(s.x / 2, s.z / 2))); for (int i = 0; i < d.items.Length; i++) if (Covers(d.items[i].p)) d.items[i].p = away; }
                // Whatever was growing or standing there goes, and it's mown all round.
                for (int i = 0; i < d.items.Length; i++) if (In(d.items[i].p, 3)) d.items[i].p = away; for (int i = 0; i < d.flat.Length; i++) if (In(d.flat[i].p, 1)) d.flat[i].p = away; for (int i = 0; i < d.cars.Length; i++) if (In(d.cars[i].p, 3)) d.cars[i].p = away;
                if (yard) { for (int i = 0; i < d.lamps.Length; i++) if (In(d.lamps[i].p, 1)) d.lamps[i].p = d.lamps[i].over = away; for (int i = 0; i < laid.Count; i++) { var q = laid[i]; if (q.top == 1 && (In((q.a + q.c) / 2, 0.5f) || In(q.a, 0) || In(q.c, 0))) { q.a = q.b = q.c = q.d = away; laid[i] = q; } } }
                // A path that ran through where it stands stops short of it.
                for (int i = paths.Count - 1; i >= 0; i--)
                {
                    var q = paths[i].pts; bool through = false; float w0 = paths[i].w; for (int k = 1; k < q.Length && !through; k++) { float len = (q[k] - q[k - 1]).magnitude; if ((q[k] - c).magnitude > len + s.x + s.z) continue; int n = Mathf.Max(1, Mathf.CeilToInt(len)); for (int g = 0; g <= n && !through; g++) through = In(Vector2.Lerp(q[k - 1], q[k], g / (float)n), 0.3f); }
                    if (!through) continue; paths.RemoveAt(i); var piece = new List<Vector2>(); void End() { if (piece.Count > 1) paths.Add(new TownData.Path { w = w0, pts = piece.ToArray() }); piece.Clear(); }
                    for (int k = 1; k < q.Length; k++) { int n = Mathf.Max(1, Mathf.CeilToInt((q[k] - q[k - 1]).magnitude)); for (int g = k == 1 ? 0 : 1; g <= n; g++) { var v = Vector2.Lerp(q[k - 1], q[k], g / (float)n); if (In(v, 0.6f)) End(); else piece.Add(v); } } End();
                }
                int r = Mathf.CeilToInt(Mathf.Max(s.x, s.z) * 0.75f) + 12, ci = Mathf.FloorToInt(c.x - d.gx), cj = Mathf.FloorToInt(c.y - d.gz);
                for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++) { if (i < 0 || j < 0 || i >= d.gw || j >= d.gh || !In(new Vector2(i + d.gx + 0.5f, j + d.gz + 0.5f), 9)) continue; int k = j * d.gw + i; if (yard) { wild[k] = 0; continue; } string was = d.kinds[d.land[k]]; if (was is "field" or "green" or "none" or "gap" or "verge" or "common" or "canalside" or "service") { if (green >= 0) d.land[k] = (byte)green; wild[k] = 0; } }
                var way = new List<Vector2>(); foreach (var q in f[3].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)) { var xz = q.Split(','); way.Add(new Vector2(F(xz[0]), F(xz[1]))); }
                if (way.Count > 0) { way.Insert(0, Door(id, out var step) ? c + right * step.x + fwd * (step.y + 0.1f) : c + fwd * (s.z / 2 + 0.2f)); if (Door(id, out step) && way.Count > 1) way.Insert(1, c + right * step.x + fwd * (s.z / 2 + 1.5f)); foreach (var list in new[] { d.items, d.flat }) for (int i = 0; i < list.Length; i++) for (int k = 1; k < way.Count; k++) { var u = way[k] - way[k - 1]; float q = Mathf.Clamp01(Vector2.Dot(list[i].p - way[k - 1], u) / Mathf.Max(0.01f, u.sqrMagnitude)); if ((list[i].p - way[k - 1] - u * q).sqrMagnitude < 4) list[i].p = away; } var walk = new TownData.Path { w = 2.4f, pts = way.ToArray() }; paths.Add(walk); fresh.Add(walk); Pave(d, way, laid, wild); }
            }
            Gaps(d, fresh, 0, plots, d.plots.Length);
            d.plots = plots.ToArray(); d.models = models.ToArray(); d.profs = profs.ToArray(); d.paths = paths.ToArray(); d.surfs = laid.ToArray();
        }

        /// <summary>A tarmac path, in short lengths so it lies on the ground, and the grass cut either side of it.</summary>
        static void Pave(TownData d, List<Vector2> way, List<TownData.Surf> laid, byte[] wild)
        {
            int tar = System.Array.IndexOf(d.surfaces, "tarmac"); if (tar < 0) return; const float half = 1.0f;
            for (int i = 1; i < way.Count; i++)
            {
                var u = way[i] - way[i - 1]; float len = u.magnitude; if (len < 0.05f) continue; u /= len; var side = new Vector2(u.y, -u.x) * half; int n = Mathf.Max(1, Mathf.CeilToInt(len / 4)); float lap = i < way.Count - 1 ? half : 0;   // on past the corner, so there's no notch
                for (int k = 0; k < n; k++) { var a = way[i - 1] + u * (len * k / n); var b = way[i - 1] + u * (len * (k + 1) / n + (k == n - 1 ? lap : 0)); laid.Add(new TownData.Surf { m = (byte)tar, top = 1, a = a - side, b = a + side, c = b + side, d = b - side }); }
                for (float s = 0; s <= len; s += 0.5f) for (float x = -2.5f; x <= 2.5f; x += 0.5f) { var q = way[i - 1] + u * s + side * x; int gi = Mathf.FloorToInt(q.x - d.gx), gj = Mathf.FloorToInt(q.y - d.gz); if (gi >= 0 && gj >= 0 && gi < d.gw && gj < d.gh) wild[gj * d.gw + gi] = 0; }
            }
        }

        /// <summary>Hedges and fences the new paths and buildings run into are stopped short either side, so there's a way through.</summary>
        static void Gaps(TownData d, List<TownData.Path> paths, int first, List<TownData.Plot> plots, int firstPlot)
        {
            bool Hit(Vector2 p)
            {
                for (int k = first; k < paths.Count; k++) { var q = paths[k].pts; for (int i = 1; i < q.Length; i++) { var u = q[i] - q[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - q[i - 1], u) / Mathf.Max(0.01f, u.sqrMagnitude)); if ((p - q[i - 1] - u * t).sqrMagnitude < 1.7f * 1.7f) return true; } }
                for (int k = firstPlot; k < plots.Count; k++) { var b = plots[k]; Vector2 x = b.f1 - b.f0, z = b.b0 - b.f0, o = p - b.f0; float a = Vector2.Dot(o, x) / x.sqrMagnitude, c = Vector2.Dot(o, z) / z.sqrMagnitude; if (a > 0 && a < 1 && c > 0 && c < 1) return true; }
                return false;
            }
            var ends = new List<Vector2>(); for (int k = first; k < paths.Count; k++) ends.AddRange(paths[k].pts); for (int k = firstPlot; k < plots.Count; k++) ends.Add(plots[k].house); var away = new Vector2(99999, 99999); var more = new List<TownData.Bound>();
            for (int i = 0; i < d.bounds.Length; i++)
            {
                var b = d.bounds[i]; var mid = (b.a + b.b) / 2; float len = (b.b - b.a).magnitude; bool near = false; foreach (var e in ends) if ((e - mid).sqrMagnitude < (len / 2 + 70) * (len / 2 + 70)) { near = true; break; } if (!near) continue;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.4f)), from = -1; bool any = false; var runs = new List<(float, float)>();
                for (int k = 0; k <= n; k++) { bool hit = Hit(Vector2.Lerp(b.a, b.b, k / (float)n)); any |= hit; if (!hit && from < 0) from = k; if ((hit || k == n) && from >= 0) { int to = hit ? k - 1 : k; if (to - from >= 3) runs.Add((from / (float)n, to / (float)n)); from = -1; } }
                if (!any) continue; if (runs.Count == 0) { d.bounds[i].a = d.bounds[i].b = away; continue; }
                for (int k = 0; k < runs.Count; k++) { var c = b; c.a = Vector2.Lerp(b.a, b.b, runs[k].Item1); c.b = Vector2.Lerp(b.a, b.b, runs[k].Item2); if (k == 0) d.bounds[i] = c; else more.Add(c); }
            }
            if (more.Count > 0) { var all = new List<TownData.Bound>(d.bounds); all.AddRange(more); d.bounds = all.ToArray(); }
        }
    }
}
