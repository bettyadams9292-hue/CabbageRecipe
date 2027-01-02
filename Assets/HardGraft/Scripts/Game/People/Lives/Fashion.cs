using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// What people wear and why (People/Resources/People/fashion.json has every garment, whole outfit and likelihood; this only reads it).
    /// Nobody's dressed garment by garment: each has a taste, from their age, where they live, where they're from and their work, and owns
    /// a few whole outfits that suit it. Each day they put one of those on, for the weather and what they're doing.
    /// </summary>
    public static class Fashion
    {
        // ---------------------------------------------------------------- the data
        public sealed class Garment
        {
            public string id, slot, layer, near, fit, sex, colours, brand; public bool made = true, work; [JsonProperty("as")] public string worn;
            public double[] temp = { -50, 50 }, tier = { 1, 3 }; public double pop = 1, formal, rain;
            public bool Right(double t, double give = 0) => t >= temp[0] - give && t <= temp[1] + give;
        }
        public class Cut { public string[] mid, hot, jacket, coat, legs, shorts, shoes; public double match; public bool dark; public bool own_coat; }
        public sealed class Look : Cut { public string id, name, fam, sex; public double[] ages; }
        public sealed class Origin { public double share, hardy; public Dictionary<string, double> lean; }
        public sealed class Trade { public double tier = 1.6; public string kit; public Dictionary<string, double> lean; }
        public sealed class Extra { public bool made = true; public double[] m, f, temp = { -50, 50 }; }
        public sealed class Book
        {
            public int[] bands; public Dictionary<string, string> colours; public HashSet<string> accents; public Dictionary<string, Dictionary<string, double>> palettes;
            public Dictionary<string, Garment> garments; public Dictionary<string, Dictionary<string, double[]>> families; public Dictionary<string, Dictionary<string, double>> districts;
            public Dictionary<string, Origin> origins; public Dictionary<string, Trade> trades; public List<Look> looks; public Dictionary<string, Dictionary<string, Cut>> kits; public Dictionary<string, Extra> extras;
        }
        static Book book;
        public static Book Data
        {
            get
            {
                if (book != null) return book; var t = Resources.Load<TextAsset>("People/fashion"); if (t == null) return null;
                var o = JObject.Parse(t.text); foreach (var k in new[] { "districts", "origins", "extras" }) (o[k] as JObject)?.Remove("note");
                var b = o.ToObject<Book>(); foreach (var g in b.garments) g.Value.id = g.Key; return book = b;
            }
        }
        public static void Forget() => book = null;
        public static int Band(int age) { int n = 0; for (int i = 0; i < Data.bands.Length; i++) if (age >= Data.bands[i]) n = i; return n; }

        // ---------------------------------------------------------------- somebody's wardrobe
        /// <summary>One thing they own: what it's meant to be, what there is to draw it with, and its colour.</summary>
        public sealed class Item { public Garment wants, worn; public string colour; public string Hex => Data.colours[colour]; public string Id => worn.worn ?? worn.id; }
        public sealed class Outfit { public string id, name; public Item mid, hot, jacket, coat, legs, shorts, shoes; }
        public sealed class Closet
        {
            public int id, age, band; public bool woman; public string job, district, origin, family, second; public double tier, hardy, loud;
            public List<Outfit> outfits = new List<Outfit>(); public Dictionary<string, Outfit> kits = new Dictionary<string, Outfit>(); public List<string> extras = new List<string>(); public string hat;
            /// <summary>Which of them they've on today, once it's settled: the same all day, whoever they're seen next to.</summary>
            internal int day = -1, on;
            internal double Roll(string what) => PeopleData.hash01("person:" + id + ":" + what);
        }
        /// <summary>What they've on now.</summary>
        public sealed class Worn
        {
            public string outfit, layer, hat, hatColour; public Item top, legs, shoes; public List<string> extras = new List<string>(); public double feels;
            public string Sign => top.Id + top.colour + "/" + legs.Id + legs.colour + "/" + shoes.Id + shoes.colour;
        }

        static T Draw<T>(IEnumerable<(T what, double w)> from, double roll)
        {
            var l = from.Where(x => x.w > 0).ToList(); if (l.Count == 0) return default; double q = roll * l.Sum(x => x.w);
            foreach (var x in l) if ((q -= x.w) <= 0) return x.what; return l[l.Count - 1].what;
        }
        static double Of(Dictionary<string, double> d, string k) => d != null && k != null && d.TryGetValue(k, out var v) ? v : 1;

        public static Closet For(int id, bool woman, int age, string job, string district)
        {
            var b = Data; var c = new Closet { id = id, woman = woman, age = age, job = job, district = district, band = Band(age) }; string sex = woman ? "f" : "m";
            c.origin = Draw(b.origins.Select(o => (o.Key, o.Value.share)), c.Roll("origin")); var from = b.origins[c.origin]; b.trades.TryGetValue(job ?? "", out var trade); b.districts.TryGetValue(district ?? "", out var lives);
            c.tier = Math.Max(1, Math.Min(3, (trade?.tier ?? 1.7) + (c.Roll("money") - 0.5) * 1.2)); c.loud = c.Roll("loud") * (age > 50 ? 0.8 : 1);
            c.hardy = from.hardy + (c.Roll("hardy") - 0.5) * 4 + (age < 30 ? 1 : age > 62 ? -2.5 : 0);
            double Taste(string f, double[] w) => w[c.band] * Of(lives, f) * Of(from.lean, f) * Of(trade?.lean, f);
            var fams = b.families[sex]; c.family = Draw(fams.Select(f => (f.Key, Taste(f.Key, f.Value))), c.Roll("family"));
            c.second = Draw(fams.Select(f => (f.Key, f.Key == c.family ? 0 : Taste(f.Key, f.Value))), c.Roll("second")) ?? c.family;
            var had = new HashSet<string>(); Outfit first = null;
            for (int i = 0; i < 4; i++)
            {
                string fam = i == 2 ? c.second : c.family; double W(Look l, string f) => l.sex == sex && l.fam == f ? l.ages[c.band] : 0;
                var l = Draw(b.looks.Select(x => (x, had.Contains(x.id) ? 0 : W(x, fam))), c.Roll("look" + i)) ?? Draw(b.looks.Select(x => (x, W(x, c.family))), c.Roll("again" + i)); if (l == null) continue;
                had.Add(l.id); var o = Put(c, l, "o" + i, first); o.id = l.id; o.name = l.name; c.outfits.Add(o); first ??= o;
            }
            foreach (var k in new[] { trade?.kit, "run", age < 50 ? "night_out" : null }) if (k != null) { var cut = b.kits[k][sex]; var o = Put(c, cut, k, cut.own_coat ? first : null); o.id = k; o.name = k; if (cut.own_coat) { o.jacket = first.jacket; o.coat = first.coat; } c.kits[k] = o; }
            foreach (var e in b.extras) if (c.Roll("has:" + e.Key) < (woman ? e.Value.f : e.Value.m)[c.band]) c.extras.Add(e.Key);
            c.hat = Colour(c, "hat", "hat", null, false, out _); return c;
        }

        /// <summary>A whole outfit, chosen together: one loud thing in it at most, nothing the same shade top and bottom but black or a set, and the coat and shoes they already have if they go.</summary>
        static Outfit Put(Closet c, Cut l, string key, Outfit have)
        {
            var b = Data; bool accent = false; var o = new Outfit();
            Garment G(string[] ids, string slot)
            {
                if (ids == null || ids.Length == 0) return null;
                return Draw(ids.Select(i => b.garments[i]).Select(g => (g, g.pop * (c.tier >= g.tier[0] - 0.3 && c.tier <= g.tier[1] + 0.3 ? 1 : 0.15))), c.Roll(key + ":" + slot));
            }
            Item I(Garment g, string slot, params Item[] not)
            {
                if (g == null) return null; var worn = g.made ? g : b.garments[g.near];
                string col = Colour(c, g.colours, key + ":" + slot, not.Where(x => x != null && x.colour != "black").Select(x => x.colour).ToHashSet(), accent || g.slot != "top", out bool loud, l.dark); accent |= loud;
                return new Item { wants = g, worn = worn, colour = col };
            }
            var legs = G(l.legs, "legs"); o.legs = I(legs, "legs"); var coat = G(l.coat, "coat"); var jacket = G(l.jacket, "jacket");
            // A coat's worn for years: the one they've got does for anything it goes with.
            o.coat = have?.coat != null && l.coat != null && l.coat.Contains(have.coat.wants.id) ? have.coat : I(coat, "coat", o.legs); if (o.coat != null && b.accents.Contains(o.coat.colour)) accent = true;
            o.jacket = have?.jacket != null && l.jacket != null && l.jacket.Contains(have.jacket.wants.id) && have.jacket.colour != o.legs.colour ? have.jacket : I(jacket, "jacket", o.legs);
            o.mid = I(G(l.mid, "mid"), "mid", o.legs, o.coat, o.jacket); o.hot = I(G(l.hot, "hot"), "hot", o.legs); o.shorts = I(G(l.shorts, "shorts"), "shorts", o.hot);
            if (o.mid != null && o.mid.wants.id is "tracksuit" or "hoodie" && legs?.id is "trackies" or "joggers" && c.Roll(key + ":set") < l.match) o.legs = new Item { wants = o.legs.wants, worn = o.legs.worn, colour = b.palettes[legs.colours].ContainsKey(o.mid.colour) || b.palettes["sport"].ContainsKey(o.mid.colour) ? o.mid.colour : o.legs.colour };
            o.shoes = have?.shoes != null && l.shoes.Contains(have.shoes.wants.id) ? have.shoes : I(G(l.shoes, "shoes"), "shoes"); return o;
        }
        static string Colour(Closet c, string palette, string key, HashSet<string> not, bool quiet, out bool loud, bool dark = false)
        {
            var b = Data; if (c.woman && b.palettes.ContainsKey(palette + "_f")) palette += "_f"; var p = b.palettes[palette];
            double W(string n, double w) => (not != null && not.Contains(n) ? 0 : w) * (b.accents.Contains(n) ? quiet || dark ? 0 : c.loud > 0.75 ? 4 : c.loud < 0.4 ? 0.2 : 1 : 1) * (dark ? n is "black" or "navy" or "charcoal" or "washed_black" or "indigo" ? 1 : 0.1 : 1);
            string got = Draw(p.Select(x => (x.Key, W(x.Key, x.Value))), c.Roll("colour:" + key)) ?? p.Keys.First(); loud = b.accents.Contains(got); return got;
        }

        // ---------------------------------------------------------------- getting dressed
        /// <summary>
        /// What they'd put on for how it feels out and how wet it is. `kit`: dressed for work, a run or a night out. `seen`: is somebody stood near
        /// already in just that? Then it's another of theirs. Once picked it's what they're in all day.
        /// </summary>
        public static Worn Dress(Closet c, int day, double feels, float rain, string kit = null, Func<string, bool> seen = null)
        {
            Outfit own = kit != null && c.kits.TryGetValue(kit, out var k) ? k : null; double D(string what) => c.Roll("day" + day + ":" + what);
            if (own != null) return On(c, own, kit, feels, rain, D);
            bool settled = c.day == day; int first = settled ? c.on : (int)(D("outfit") * c.outfits.Count); Worn w = null, best = null; int at = first, all = c.outfits.Count;
            // Each of theirs as it is, then under another of their coats.
            for (int i = 0; i < all * all; i++) { int n = settled ? first : (first + i) % all + i / all * all; w = On(c, Mixed(c, n), null, feels, rain, D); if (best == null) { best = w; at = n; } if (settled || seen == null || !seen(w.Sign)) { best = w; at = n; break; } }
            c.day = day; c.on = at; return best;
        }
        static Outfit Mixed(Closet c, int n) { int all = c.outfits.Count, by = n / all; var o = c.outfits[n % all]; if (by == 0) return o; var p = c.outfits[(n % all + by) % all]; bool Goes(Item x) => x != null && !(x.worn.id == "denim" && x.colour == o.legs.colour); return new Outfit { id = o.id, name = o.name, mid = o.mid, hot = o.hot, legs = o.legs, shorts = o.shorts, shoes = o.shoes, jacket = Goes(p.jacket) ? p.jacket : o.jacket, coat = p.coat ?? o.coat }; }
        static Worn On(Closet c, Outfit o, string kit, double feels, float rain, Func<string, double> D)
        {
            // How cold it is to them: some are in shirt sleeves in March, and nobody wraps up for a night out.
            double t = feels + c.hardy + (kit == "night_out" ? 5 : kit == "run" ? 6 : 0); bool wet = rain > 0.08f; Item top = null;
            var order = t >= 17 ? new[] { o.hot, o.mid, o.jacket } : t >= 12.5 ? new[] { o.mid, o.jacket, o.hot } : t >= 7.5 ? new[] { o.jacket, o.coat, o.mid } : feels > 0 && D("thin") < (c.band < 3 ? 0.35 : 0.12) ? new[] { o.jacket, o.coat, o.mid } : new[] { o.coat, o.jacket, o.mid };
            if (wet && t < 20 && D("hood") > 0.12) { var dry = new[] { o.jacket, o.coat }.Where(x => x != null && x.worn.rain >= 0.5 && x.worn.Right(t, 5)).OrderByDescending(x => x.worn.rain).FirstOrDefault(); if (dry != null) order = new[] { dry }.Concat(order).ToArray(); }
            foreach (double give in new[] { 2.0, 5, 99 }) { top = order.FirstOrDefault(x => x != null && x.worn.Right(t, give)); if (top != null) break; }
            var legs = o.legs; if (t >= 18.5 && o.shorts != null && top == o.hot && D("shorts") < (kit == "run" ? 0.9 : (c.woman ? 0.25 : 0.45) * (c.band == 5 ? 0.3 : 1))) legs = o.shorts;
            var w = new Worn { outfit = o.id, top = top, legs = legs, shoes = o.shoes, feels = feels, layer = top == o.coat ? "coat" : top == o.jacket ? "jacket" : top == o.mid ? "mid" : "hot", hatColour = Data.colours[c.hat] };
            foreach (var e in c.extras)
            {
                var x = Data.extras[e]; bool hat = e is "beanie" or "cap" or "bucket_hat" or "flat_cap"; if (feels < x.temp[0] || feels > x.temp[1] || hat && (w.hat != null || kit is "night_out" or "office") || D("with:" + e) > 0.85) continue;
                if (hat) w.hat = e; w.extras.Add(e);
            }
            return w;
        }
    }
}
