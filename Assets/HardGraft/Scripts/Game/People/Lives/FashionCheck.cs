#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// Dresses a made-up town and holds it against what the street photographs show. No scene, no bodies: a second or two.
    /// What's judged is what's really drawn (Item.Id), not what somebody was meant to have on.
    /// </summary>
    public static class FashionCheck
    {
        static readonly string[] DISTRICTS = { "estate", "residential", "city", "high_street", "market", "precinct", "residential", "industrial", "docks", "estate" };
        public static List<Fashion.Closet> Town(int n, string district = null)
        {
            var o = new List<Fashion.Closet>(); var jobs = Person.Jobs.ToList(); double all = jobs.Sum(x => x.share);
            for (int i = 0; i < n; i++)
            {
                double R(string w) => PeopleData.hash01("check:" + i + ":" + w); double q = R("job") * all; var j = jobs[0]; foreach (var x in jobs) { j = x; q -= x.share; if (q <= 0) break; }
                o.Add(Fashion.For(50000 + i, R("sex") < 0.5, j.lo + (int)((j.hi - j.lo) * R("age")), j.id, district ?? DISTRICTS[(int)(R("where") * DISTRICTS.Length)]));
            }
            return o;
        }
        public static (string report, int failed) Run(int n = 2000)
        {
            Fashion.Forget(); var s = new StringBuilder(); int failed = 0; var d = Fashion.Data; void Check(string what, bool ok, string how) { if (!ok) failed++; s.AppendLine((ok ? "ok     " : "FAILED ") + what + ": " + how); }
            // A name the drawing doesn't know is quietly drawn as something else, so every one of them has to be on its list.
            var can = JObject.Parse(Resources.Load<TextAsset>("People/look_options").text)["options"]; var drawn = d.garments.Values.Select(g => g.made ? g : d.garments[g.near]).Distinct().ToList();
            bool Known(Fashion.Garment g) => g.made && ((JArray)(can[g.slot == "legs" ? "bottoms" : g.slot == "shoes" ? "shoes" : "tops"])).Any(x => (string)x == (g.worn ?? g.id)); var lost = drawn.Where(g => !Known(g)).Select(g => g.id).ToList();
            Check("everything can be drawn as what it is", lost.Count == 0, lost.Count == 0 ? drawn.Count + " garments" : string.Join(", ", lost));
            string P(double x) => (x * 100).ToString("0") + "%"; var town = Town(n); var wants = new Dictionary<string, int>(); int seenAll = 0;
            var days = new[] { ("winter", 3.0, 0f), ("wet winter", 4, 0.4f), ("spring", 10, 0), ("summer", 19, 0), ("wet summer", 15, 0.4f), ("autumn", 11, 0) };
            string Group(Fashion.Closet c) => (c.woman ? "women " : "men ") + new[] { "13-17", "18-24", "25-34", "35-49", "50-64", "65+" }[c.band];
            string Top(IEnumerable<string> l, int k) { var g = l.GroupBy(x => x).OrderByDescending(x => x.Count()).ToList(); double t = g.Sum(x => x.Count()); return string.Join(", ", g.Take(k).Select(x => x.Key + " " + P(x.Count() / t))); }
            foreach (var (season, feels, rain) in days)
            {
                var on = town.Select(c => (c, w: Fashion.Dress(c, 1, feels, rain))).ToList(); s.AppendLine().AppendLine($"## {season}, feels {feels} degrees");
                foreach (var g in on.GroupBy(x => Group(x.c)).OrderBy(g => g.Key)) s.AppendLine($"{g.Key} ({g.Count()}): {Top(g.Select(x => x.w.top.Id), 5)} | {Top(g.Select(x => x.w.legs.Id), 4)} | {Top(g.Select(x => x.w.shoes.Id), 3)}");
                double Of(Func<(Fashion.Closet c, Fashion.Worn w), bool> f) => on.Count(f) / (double)on.Count; double Dark = Of(x => x.w.top.colour is "black" or "navy" or "charcoal" or "khaki" or "olive" or "indigo"); s.AppendLine("top colours: " + Top(on.Select(x => x.w.top.colour), 9));
                foreach (var x in on) foreach (var i in new[] { x.w.top, x.w.legs, x.w.shoes }) { seenAll++; if (!i.wants.made) { wants.TryGetValue(i.wants.id, out int k); wants[i.wants.id] = k + 1; } }
                if (feels < 5) { Check("a winter crowd's in coats and jackets", Of(x => x.w.layer is "coat" or "jacket") > 0.85, P(Of(x => x.w.layer is "coat" or "jacket"))); Check("nobody's in a tee, vest or shorts in the cold", !on.Any(x => x.w.top.Id is "tshirt" or "vest" or "football" or "polo" || x.w.legs.Id.Contains("shorts")), Top(on.Where(x => x.w.top.worn.layer == "base").Select(x => x.w.top.Id).DefaultIfEmpty("nobody"), 3)); Check("most of it dark", Dark is > 0.65 and < 0.92, P(Dark)); Check("a bright coat's one in twenty to one in eight", Of(x => d.accents.Contains(x.w.top.colour)) is > 0.03 and < 0.125, P(Of(x => d.accents.Contains(x.w.top.colour)))); }
                if (feels > 18) { Check("nobody's in a winter coat in the warm", !on.Any(x => x.w.layer == "coat"), on.Count(x => x.w.layer == "coat").ToString()); Check("some are in shorts", Of(x => x.w.legs.Id.Contains("shorts")) is > 0.08 and < 0.45, P(Of(x => x.w.legs.Id.Contains("shorts")))); }
                int Loud(Fashion.Worn w) => new[] { w.top, w.legs, w.shoes }.Select(i => i.colour).Where(d.accents.Contains).Distinct().Count(); Check("one loud colour at most", !on.Any(x => Loud(x.w) > 1), on.Count(x => Loud(x.w) > 1).ToString());
                double sets = Of(x => x.w.top.Id is "tracksuit" or "hoodie" && x.w.legs.Id is "trackies" or "joggers" && x.w.top.colour == x.w.legs.colour); Check("matching sets are the few", sets < 0.15, P(sets));
                Check("fewer in tracksuit bottoms and joggers than jeans and trousers", Of(x => x.w.legs.Id is "trackies" or "joggers") < Of(x => x.w.legs.Id is "jeans" or "chinos"), P(Of(x => x.w.legs.Id is "trackies" or "joggers")) + " against " + P(Of(x => x.w.legs.Id is "jeans" or "chinos")));
                var twins = on.GroupBy(x => x.c.woman + x.w.Sign).Max(g => g.Count()) / (double)on.Count; Check("no one outfit's everywhere", twins < 0.05, P(twins) + " in the commonest");
                Check("no man's in women's clothes off the rack", !on.Any(x => !x.c.woman && x.w.legs.Id == "leggings"), "");
            }
            var old = town.Where(c => c.band == 5).ToList(); var young = town.Where(c => c.band == 1).ToList(); double Sport(List<Fashion.Closet> l) => l.Count(c => Fashion.Dress(c, 2, 6, 0).legs.Id is "trackies" or "joggers" or "cargos") / (double)l.Count;
            Check("the old aren't dressed like the young", Sport(old) < 0.12 && Sport(young) > 0.2, P(Sport(old)) + " against " + P(Sport(young)) + " in joggers, trackies and cargos"); Check("but it's not a uniform", old.Select(c => Fashion.Dress(c, 2, 6, 0).top.Id).Distinct().Count() >= 5, Top(old.Select(c => Fashion.Dress(c, 2, 6, 0).top.Id), 8));
            string Fam(IEnumerable<Fashion.Closet> l) => Top(l.Select(c => c.family), 7); var est = Town(n, "estate"); var cit = Town(n, "city"); s.AppendLine().AppendLine("estate: " + Fam(est)).AppendLine("town centre: " + Fam(cit)).AppendLine("from: " + Top(town.Select(c => c.origin), 5));
            Check("an estate's sportier than the centre", est.Count(c => c.family == "sport") > cit.Count(c => c.family == "sport") * 1.6, est.Count(c => c.family == "sport") + " against " + cit.Count(c => c.family == "sport"));
            var again = Town(200); Check("the same people own the same clothes every time", again.Select(c => Fashion.Dress(c, 5, 8, 0).Sign).SequenceEqual(Town(200).Select(c => Fashion.Dress(c, 5, 8, 0).Sign)), "200 people"); double other = again.Count(c => Fashion.Dress(c, 6, 8, 0).Sign != Fashion.Dress(c, 7, 8, 0).Sign) / 200.0; Check("they change their clothes", other > 0.45, P(other) + " in something else the next day"); double coats = again.Average(c => Enumerable.Range(10, 14).Select(x => { var w = Fashion.Dress(c, x, 2, 0); return w.top.Id + w.top.colour; }).Distinct().Count()); Check("but not their coat", coats < 3.2, coats.ToString("0.0") + " different in a fortnight of cold days");
            int clash = 0, street = 0; for (int i = 0; i + 30 <= town.Count; i += 30) { var near = new HashSet<string>(); foreach (var c in town.Skip(i).Take(30)) { street++; if (!near.Add(Fashion.Dress(c, 30, 4, 0, null, near.Contains).Sign)) clash++; } } Check("nobody near in the very same thing", clash < street * 0.004, clash + " of " + street + ", thirty to a street");
            foreach (var (k, t) in new[] { ("office", 8.0), ("site", 5), ("run", 8), ("night_out", 5), ("shopfloor", 15) }) { var l = town.Where(c => c.kits.ContainsKey(k)).Select(c => Fashion.Dress(c, 3, t, 0, k)).ToList(); s.AppendLine($"{k} at {t}: {Top(l.Select(w => w.top.Id), 5)} | {Top(l.Select(w => w.legs.Id), 4)} | {Top(l.Select(w => w.shoes.Id), 3)}"); }
            s.AppendLine("hats in winter: " + Top(town.Select(c => Fashion.Dress(c, 4, 3, 0).hat ?? "none"), 5)).AppendLine().AppendLine("## Wanted and not made, of everything worn"); foreach (var w in wants.OrderByDescending(x => x.Value)) s.AppendLine($"{w.Key} {w.Value / (double)seenAll * 100:0.0}%");
            return (s.ToString(), failed);
        }
    }
}
#endif
