using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>What somebody's out for just now, and where it takes them.</summary>
    public sealed class Errand
    {
        /// <summary>work (going in) | home | shop | lunch | pub | sit | stroll | run | bus | visit | round (at work out here) | smoke</summary>
        public string kind = "stroll";
        /// <summary>Where they're making for; null: nowhere in particular.</summary>
        public Vector3? to;
        /// <summary>A door they go in at, once they're there.</summary>
        public bool door;
        public override string ToString() => kind;
    }

    /// <summary>
    /// Somebody who lives in Brack: the same face, name, age, job, home, hours, clothes and temper every time you see them.
    /// Everything here comes from their number, so nobody has to be saved; what's passed between you and them is Townsfolk's.
    /// </summary>
    public sealed class Person
    {
        public int id; public PersonLook look; public string name, surname; public int age;
        /// <summary>What they do: one of the jobs out on the street (Workers), or one of the Trades below.</summary>
        public string job; public bool street; public string calls;
        /// <summary>0 to 1: would they stand up to you; do they stop and talk; do they ring the police; do they stare; how quick they lose their rag.</summary>
        public double brave, warm, honest, nosy, temper;
        /// <summary>How quick they get about, against anybody's walk.</summary>
        public double legs = 1;
        /// <summary>Their shift, and the days they're off (Monday 0).</summary>
        public int from, to; public bool[] off = new bool[7];
        public Vector3 home, work; public string homeArea, workArea; public bool workDoor;
        /// <summary>What they do with themselves: sit | shop | pub | run | phone | stroll | bet | smoke.</summary>
        public string habit; public bool smokes, fearsDogs, lovesDogs, night;
        public Person mate;
        public bool Woman => look.Female; public string Full => name + " " + surname;
        public string He => Woman ? "she" : "he"; public string Him => look.Him;
        double Roll(string what) => PeopleData.hash01("person:" + id + ":" + what);

        // ---------------------------------------------------------------- what there is to be
        sealed class Trade { public string id, calls; public double share; public int from, to; public bool door = true, weekends; public string wear; public int lo = 18, hi = 66; }
        static Trade T(string id, string calls, double share, int from, int to, string wear, bool weekends = false, int lo = 18, int hi = 66, bool door = true) => new Trade { id = id, calls = calls, share = share, from = from, to = to, wear = wear, weekends = weekends, lo = lo, hi = hi, door = door };
        static readonly Trade[] Trades =
        {
            T("office", "works in an office", 9, 9, 17, "smart"), T("shop", "works in a shop", 9, 9, 18, "plain", true), T("nurse", "a nurse", 4, 7, 19, "plain", true, 22), T("nights", "works nights at the warehouse", 5, 22, 30, "warm", true),
            T("teacher", "a teacher", 3, 8, 16, "smart", false, 24), T("carer", "a carer", 4, 7, 15, "plain", true, 20), T("mechanic", "a mechanic", 4, 8, 17, "work"), T("barber", "cuts hair", 3, 9, 18, "sharp", true), T("bar", "works behind a bar", 5, 16, 25, "plain", true, 19, 55),
            T("cook", "a cook", 4, 10, 22, "plain", true), T("cleaner", "a cleaner", 4, 4, 10, "plain", false, 20), T("student", "at college", 8, 10, 15, "young", false, 18, 24), T("retired", "retired", 18, 0, 0, "older", false, 64, 87, false),
            T("looking", "between jobs", 9, 0, 0, "track", false, 19, 58, false), T("parent", "looks after the kids", 5, 0, 0, "plain", false, 24, 48, false), T("taxi", "drives a taxi", 3, 14, 26, "warm", true, 25, 66, false), T("gym", "a gym instructor", 3, 6, 14, "track", true, 21, 45),
            T("bookie", "works in the bookie's", 2, 10, 20, "smart", true), T("sparky", "an electrician", 3, 8, 16, "work", false, 20),
        };
        static readonly string[] SURNAMES = { "Ackroyd", "Barlow", "Booth", "Bradshaw", "Butterworth", "Clegg", "Crowther", "Dobson", "Eastwood", "Fairclough", "Greenwood", "Haigh", "Hartley", "Holroyd", "Hussain", "Iqbal", "Kaur", "Khan", "Kowalski", "Lister", "Marsden", "Mbeki", "Metcalfe", "Midgley", "Nowak", "O'Brien", "Okafor", "Oldroyd", "Patel", "Pickles", "Ramsden", "Rhodes", "Rowbotham", "Schofield", "Shah", "Shaw", "Singh", "Sutcliffe", "Sykes", "Tattersall", "Thackray", "Varley", "Wadsworth", "Whitehead", "Wójcik", "Womersley" };
        static readonly string[] OLDER_M = { "Alan", "Barry", "Brian", "Colin", "Derrick", "Frank", "Geoff", "Gordon", "Keith", "Malcolm", "Norman", "Ray", "Roy", "Terry", "Trevor" }, OLDER_F = { "Barbara", "Brenda", "Carol", "Christine", "Doreen", "Jean", "Joan", "Linda", "Margaret", "Maureen", "Pat", "Pauline", "Sheila", "Sandra", "Val" };
        static readonly string[] MIDDLE_F = { "Alison", "Angela", "Claire", "Dawn", "Debbie", "Donna", "Karen", "Lisa", "Michelle", "Nicola", "Rachel", "Samantha", "Sharon", "Tracey", "Zoe" };
        public static string Calls(string job) => job switch
        {
            "police" => "the officer", "post" => "the postie", "courier" => "the courier", "rider" => "the delivery rider", "warden" => "the traffic warden", "council" => "the street cleaner", "bins" => "the bin crew",
            "works" => "the workman", "medic" => "the paramedic", "fire" => "the firefighter", "guard" => "the security guard", "bus" => "the bus driver", _ => null
        };

        /// <summary>How the town's work is shared out: the ones you see at it on the street first, then everyone else's.</summary>
        static readonly (string job, int n)[] OnStreet = { ("police", 9), ("post", 6), ("courier", 6), ("rider", 4), ("warden", 3), ("council", 4), ("bins", 4), ("works", 9), ("medic", 6), ("fire", 4), ("guard", 4), ("bus", 4) };

        public static List<Person> Everyone(IReadOnlyList<PersonLook> faces, int each, GameContext ctx)
        {
            var o = new List<Person>(); int n = faces.Count * each; if (n == 0) return o;
            var jobs = new Queue<string>(OnStreet.SelectMany(j => Enumerable.Repeat(j.job, j.n)));
            var places = Places(ctx); var homes = Homes(ctx);
            // Work's dealt to people across the whole list, so no face has more than its share of the uniforms.
            var order = Enumerable.Range(0, n).OrderBy(i => PeopleData.hash01("deal:" + i)).ToList(); var has = new string[n];
            foreach (int i in order) { if (jobs.Count == 0) break; if (n - jobs.Count < n * 0.4 && i % each > each * 0.6) continue; has[i] = jobs.Dequeue(); }
            for (int i = 0; i < n; i++) o.Add(new Person().Born(i, faces[i / each], has[i], places, homes));
            // Who goes about with whom: somebody of near enough their age, for good.
            // The police and the ambulance never shut: earlies, lates and nights, and days off that don't leave a shift bare.
            foreach (var g in o.Where(p => p.street && (p.job == "police" || p.job == "medic")).GroupBy(p => p.job)) { int k = 0; foreach (var p in g) { p.from = new[] { 6, 14, 22 }[k % 3]; p.to = p.from + 9; p.night = p.from == 22; Array.Clear(p.off, 0, 7); int d = k / 3 * 2 % 7; p.off[d] = p.off[(d + 1) % 7] = true; k++; } }
            foreach (var p in o.OrderBy(q => PeopleData.hash01("mates:" + q.id)))
            {
                if (p.mate != null || p.Roll("loner") < 0.3) continue;
                var m = o.Where(q => q != p && q.mate == null && q.look != p.look && q.street == p.street && (p.street ? q.job == p.job : Math.Abs(q.age - p.age) < 9)).OrderBy(q => (q.homeArea == p.homeArea ? 0 : 1) + PeopleData.hash01("m" + p.id + ":" + q.id)).FirstOrDefault();
                if (m != null) { p.mate = m; m.mate = p; }
            }
            return o;
        }

        Person Born(int i, PersonLook l, string on, List<(string area, Vector3 at)> places, List<(string area, Vector3 at)> homes)
        {
            id = i; look = l; street = on != null; job = on; int lo = 20, hi = 63, lean = (int)(Roll("age") * 1000); Trade t = null;
            if (!street) { double q = Roll("job") * Trades.Sum(x => x.share); foreach (var x in Trades) { t = x; q -= x.share; if (q <= 0) break; } job = t.id; lo = t.lo; hi = t.hi; }
            age = lo + (int)((hi - lo) * Roll("age")); calls = street ? Calls(job) : t.calls;
            var names = age >= 60 ? (Woman ? OLDER_F : OLDER_M) : Woman && age >= 38 ? MIDDLE_F : PeopleGlue.GruntNames(Woman); name = names[(int)(Roll("name") * names.Length)]; surname = SURNAMES[(int)(Roll("surname") * SURNAMES.Length)];
            brave = Roll("brave") * 0.8 + (age is > 20 and < 45 ? 0.15 : 0) + (job is "police" or "fire" or "guard" or "works" ? 0.25 : 0); if (age > 65) brave *= 0.6; warm = Roll("warm"); honest = Roll("honest") * 0.8 + (age > 45 ? 0.2 : 0); nosy = Roll("nosy") + (age > 60 ? 0.2 : 0); temper = Roll("temper") * (age > 60 ? 0.7 : 1);
            legs = (1.06 - Math.Max(0, age - 45) * 0.009) * (0.92 + Roll("legs") * 0.16); if (job == "student") legs *= 0.95;
            if (street) (from, to) = Workers.Hours(job, Roll("shift")); else { from = t.from; to = t.to; if (from < 10 && from > 0) from += (int)(Roll("early") * 2) - 1; }
            // Two days off in seven: the weekend, or whichever they've been given.
            if (street || t.weekends) { int d = (int)(Roll("off") * 7); off[d] = off[(d + 1) % 7] = true; } else off[5] = off[6] = true;
            night = from >= 20 || to > 26;
            habit = age > 62 ? Of("habit", "sit", "sit", "shop", "stroll", "pub") : age < 26 ? Of("habit", "phone", "run", "pub", "shop", "stroll") : Of("habit", "shop", "pub", "run", "stroll", "phone", "sit", "bet"); if (job == "gym") habit = "run";
            smokes = Roll("smokes") < (job is "works" or "cook" or "bar" or "looking" ? 0.4 : 0.16); double dogs = Roll("dogs"); fearsDogs = dogs < 0.14; lovesDogs = dogs > 0.55;
            var h = homes.Count > 0 ? homes[(int)(Roll("home") * homes.Count)] : ("", Vector3.zero); homeArea = h.Item1; home = h.Item2;
            // Work's within reach of home, for most.
            if (places.Count > 0) { var by = places.OrderBy(p => (p.at - home).sqrMagnitude).ToList(); var w = by[(int)(Math.Pow(Roll("work"), 1.6) * by.Count)]; workArea = w.area; work = w.at; } workDoor = !street && t.door;
            return this;
        }
        string Of(string what, params string[] l) => l[(int)(Roll(what) * l.Length)];

        /// <summary>The town's working doors, as the game's streets have them.</summary>
        static List<(string, Vector3)> Places(GameContext ctx)
        {
            var o = new List<(string, Vector3)>();
            foreach (var f in ctx.areas.StreetFrames) { if (f.level?.exits == null || f.level.theme == "mall") continue; foreach (var e in f.level.exits) if (e.kind == "door" && e.to != "property" && !(e.to ?? "").StartsWith("metro_") && e.to is not ("subway" or "underground" or "home")) o.Add((f.id, f.World(e.x, f.level.bounds.minZ + 0.25f))); }
            return o;
        }
        /// <summary>Its houses, by the front of the plot. Only read: where they stand's the town plan's business.</summary>
        static List<(string, Vector3)> Homes(GameContext ctx)
        {
            var o = new List<(string, Vector3)>(); var d = ctx.town?.Plan; var frames = ctx.areas.StreetFrames.ToList(); if (d?.plots == null || frames.Count == 0) return o; int step = Mathf.Max(1, d.plots.Count() / 500), k = 0;
            foreach (var p in d.plots) { if (k++ % step != 0 || d.profs[p.prof] is "shops" or "highstreet") continue; var q = (p.f0 + p.f1) / 2; var at = new Vector3(q.x, 0, q.y); AreaFrame near = null; float bd = float.MaxValue; foreach (var f in frames) { float x = f.Distance(at); if (x < bd) { bd = x; near = f; } } o.Add((near.id, at)); }
            return o;
        }

        // ---------------------------------------------------------------- their day
        bool Works(int day) => to > from && !off[((day % 7) + 7) % 7];
        /// <summary>On shift at this minute (a shift can run past midnight).</summary>
        public bool OnShift(double clock)
        {
            int day = GameClock.dayOf(clock) - 1; double h = GameClock.minuteOfDay(clock) / 60.0;
            return Works(day) && h >= from && h < to || to > 24 && Works(day - 1) && h < to - 24;
        }

        /// <summary>
        /// What has them out at this hour, and how likely that is (0: they're in, asleep or at work). Nobody's rolled for
        /// afresh: the same person's on the same errand if you see them twice in a quarter of an hour.
        /// </summary>
        public (string kind, double likely) Out(double clock, float rain)
        {
            int day = GameClock.dayOf(clock) - 1; double h = GameClock.minuteOfDay(clock) / 60.0; double R(string k) => PeopleData.hash01("day:" + id + ":" + day + ":" + k); bool on = Works(day), young = age < 32;
            double wet = 1 - 0.65 * Mathf.Clamp01(rain * 1.6f);
            if (on || to > 24 && Works(day - 1))
            {
                double go = from - 0.15 - R("go") * 0.55, end = to + R("end") * 0.35; double q = h; if (to > 24 && h < to - 24 + 1) q = h + 24;
                if (q >= go && q < from + 0.1) return (R("bus") < 0.3 ? "bus" : "work", 3.2);
                if (q >= end && q < end + 0.8) return (night || R("after") > 0.4 ? (R("bus") < 0.3 ? "bus" : "home") : habit == "pub" && to < 21 ? "pub" : "shop", 3.0);
                if (q >= from && q < end) { double lunch = Math.Max(from + 2, Math.Min(13, (from + to) / 2.0)) + R("lunch") - 0.5; if (!street && q >= lunch && q < lunch + 0.75) return ("lunch", 1.6 * wet); return smokes && !street && PeopleData.hash01("fag:" + id + ":" + (int)(clock / 40)) < 0.12 ? ("smoke", 0.5) : ("in", 0); }
            }
            // Asleep: nights through the morning, everyone else through the night.
            if (night ? h >= 8 && h < 15 : h < 5.5 + (young ? 1.5 : 0) || h >= 22.5 + (young ? 1.5 : 0)) { bool late = !night && young && day % 7 >= 4 && (h >= 22.5 || h < 2.5); return late ? (h >= 22.5 && h < 23.5 ? "pub" : "home", 1.0) : ("in", 0); }
            string k = PeopleData.hash01("what:" + id + ":" + (int)(clock / 45)) switch { < 0.5 => habit, < 0.68 => "shop", < 0.8 => "visit", < 0.92 => "stroll", _ => "home" };
            if (k == "bet") k = "shop"; if (k == "smoke" || k == "phone") k = "stroll"; if (k == "pub" && (h < 11.5 || h > 23)) k = "stroll"; if (k == "run" && !(h < 10 || h > 16)) k = "stroll"; if (k == "shop" && (h < 8 || h > 20)) k = "home"; if (k == "sit" && (h < 8 || h > 20 || rain > 0.1f)) k = rain > 0.1f ? "home" : "stroll"; if (k == "visit" && h > 21) k = "home";
            double keen = job switch { "retired" => h is > 9 and < 16.5 ? 1.5 : 0.35, "parent" => h is > 8 and < 9.3 or > 14.7 and < 16 ? 2.6 : 0.9, "looking" => 1.2, "student" => 1.2, _ => 0.8 };
            return (k, keen * wet * (h > 20.5 ? 0.5 : 1));
        }

        // ---------------------------------------------------------------- what they've got on
        static readonly string[] Dark = { "#1b1d22", "#2b2e35", "#1f2a44", "#4a4d55", "#24324f" }, Soft = { "#8a8d93", "#e8e6e1", "#2f6fa8", "#a07850", "#5b3a24", "#2f4a2d" }, Loud = { "#b3121b", "#d4a017", "#c75b12", "#5b2e8c", "#2f6fa8", "#7d1a1a" }, Denim = { "#24324f", "#2f4a68", "#1b1d22", "#6b7f98" };
        /// <summary>Today's clothes: theirs by age, job and taste, a coat when it's wet or cold out, and something else tomorrow.</summary>
        public string Dressed(string look, string uniform, double clock, float rain)
        {
            if (look == null) return null; var j = JObject.Parse(look); int day = GameClock.dayOf(clock), hour = GameClock.hourOf(clock); double R(string k) => PeopleData.hash01("wear:" + id + ":" + day + ":" + k); string P(string k, string[] l) => l[(int)(R(k) * l.Length)];
            string kind = street ? "plain" : Trades.First(t => t.id == job).wear; if (Out(clock, 0).kind == "run") kind = "running"; bool cold = rain > 0.08f || hour < 8 || hour >= 20;
            // Their own build and face: the same bones for everyone cast from this face, but nobody's double.
            double V(string k, double by) => (Roll("build:" + k) - 0.5) * 2 * by; j["weight"] = Mathf.Clamp((float)((double?)j["weight"] ?? 0) + (float)V("weight", 0.28) + (age > 45 ? 0.1f : 0), 0.02f, 0.85f); j["muscle"] = Mathf.Clamp((float)((double?)j["muscle"] ?? 0) + (float)V("muscle", 0.2) - (age > 60 ? 0.15f : 0), 0.05f, 0.7f); j["height"] = Mathf.Clamp((float)((double?)j["height"] ?? 1) * (1 - Mathf.InverseLerp(55, 88, age) * 0.022f) * (1 + (float)V("height", 0.022)), 0.93f, 1.07f);
            var d = j["detail"] as JObject ?? new JObject(); foreach (var k in new[] { "cheekbones", "cheek-volume", "eye-bags", "nose-length", "nose-hump", "nose-tip", "mouth-width", "lip-upper", "lip-lower", "chin-height", "chin-prominent", "forehead-height", "ear-flap" }) d[k] = Math.Round(Math.Max(-1, Math.Min(1, ((double?)d[k] ?? 0) + V(k, 0.55) + (k == "eye-bags" ? Math.Max(0, age - 40) * 0.02 : 0))), 3); j["detail"] = d;
            j["age"] = age; j["greying"] = age < 33 ? 0 : Math.Round(Math.Min(1, Math.Max(0, (age - 33 - Roll("grey") * 14) / 30.0)), 2);
            // Hair by their time of life: men lose it, some early and some never; women's gets shorter, and plenty cover the grey.
            if (!Woman)
            {
                double goes = Roll("hairline"), loss = goes < 0.35 ? 0 : Math.Max(0, Math.Min(1, (age - (goes > 0.85 ? 22 : 30)) / 42.0 * (0.5 + goes))); j["hairLoss"] = Math.Round(loss, 2); double h = Roll("hairdo");
                if (loss > 0.4 && h < 0.45) { j["hair"] = "bald"; j["hairLoss"] = 0; } else if (loss > 0.2) j["hair"] = "crop"; else if (age > 55) j["hair"] = h < 0.65 ? "crop" : "buzz"; else if (age > 32) j["hair"] = h < 0.45 ? "crop" : h < 0.7 ? "buzz" : h < 0.88 ? "quiff" : "curly"; else if (h < 0.35) j["hair"] = "quiff"; else if (h < 0.55) j["hair"] = "curly";
            }
            else
            {
                double h = Roll("hairdo"); if (age > 62) j["hair"] = h < 0.55 ? "bob" : h < 0.75 ? "curly" : h < 0.9 ? "bun" : "ponytail"; else if (age > 42) j["hair"] = h < 0.35 ? "bob" : h < 0.6 ? "ponytail" : h < 0.8 ? "bun" : "long";
                if (Roll("dye") < (age < 70 ? 0.5 : 0.22)) { j["greying"] = Math.Round((double)j["greying"] * 0.12, 2); if (age > 45) j["hairColour"] = Of("dyecolour", "#6b4a32", "#8a5a34", "#b08a5a", "#4a3222", "#7a3b28"); }
            } if (Roll("beard") < 0.4 && !Woman && age > 21) j["facialHair"] = Of("beardkind", "stubble", "short_beard", "stubble", "full_beard", "goatee");
            var acc = new JArray(((j["accessories"] as JArray) ?? new JArray()).Where(x => (string)x is "chain" or "watch" or "earring" or "ring")); if (age > 48 && Roll("specs") < 0.55 || Roll("specs") < 0.12) acc.Add("glasses");
            if (uniform != null) { j["accessories"] = acc; j["uniform"] = uniform; return j.ToString(Newtonsoft.Json.Formatting.None); }
            j.Remove("uniform"); string top, bottoms, shoes;
            switch (kind)
            {
                case "smart": top = cold ? P("top", new[] { "coat", "harrington", "coat", "jumper" }) : P("top", new[] { "shirt", "shirt", "jumper", "polo" }); bottoms = "chinos"; shoes = P("shoes", new[] { "boots", "trainers", "boots" }); break;
                case "work": top = cold ? "workwear" : P("top", new[] { "tshirt", "hoodie", "polo", "workwear" }); bottoms = P("legs", new[] { "workwear", "cargos" }); shoes = "boots"; break;
                case "track": top = cold ? P("top", new[] { "puffer", "tracksuit", "hoodie" }) : P("top", new[] { "tracksuit", "hoodie", "tshirt", "football" }); bottoms = P("legs", new[] { "trackies", "joggers" }); shoes = P("shoes", new[] { "runners", "trainers" }); break;
                case "running": top = cold ? "windbreaker" : P("top", new[] { "tshirt", "quarter_zip", "vest" }); bottoms = cold ? "joggers" : P("legs", new[] { "shorts", "joggers" }); shoes = "runners"; break;
                case "young": top = cold ? P("top", new[] { "puffer", "bomber", "hoodie", "denim" }) : P("top", new[] { "hoodie", "tshirt", "denim", "designer_hoodie" }); bottoms = P("legs", new[] { "jeans", "joggers", "cargos" }); shoes = P("shoes", new[] { "hitops", "trainers", "runners" }); break;
                case "older": top = cold ? P("top", new[] { "coat", "harrington", "gilet" }) : P("top", new[] { "jumper", "shirt", "polo", "harrington", "quarter_zip" }); bottoms = P("legs", new[] { "chinos", "chinos", "jeans" }); shoes = P("shoes", new[] { "trainers", "boots" }); break;
                case "sharp": top = cold ? P("top", new[] { "leather", "bomber", "coat" }) : P("top", new[] { "polo", "shirt", "tshirt" }); bottoms = P("legs", new[] { "jeans", "chinos" }); shoes = P("shoes", new[] { "hitops", "boots", "trainers" }); break;
                case "warm": top = P("top", new[] { "puffer", "gilet", "hoodie", "bomber" }); bottoms = P("legs", new[] { "jeans", "cargos", "joggers" }); shoes = P("shoes", new[] { "boots", "trainers" }); break;
                default: top = cold ? P("top", new[] { "puffer", "harrington", "bomber", "windbreaker", "coat", "denim" }) : P("top", new[] { "tshirt", "hoodie", "jumper", "polo", "shirt", "quarter_zip", "denim", "gilet" }); bottoms = P("legs", new[] { "jeans", "jeans", "chinos", "cargos" }); shoes = P("shoes", new[] { "trainers", "runners", "hitops", "boots" }); break;
            }
            // A coat's worn for years: the big things keep their colour, whatever the day.
            bool coat = top is "coat" or "puffer" or "bomber" or "harrington" or "leather" or "gilet" or "windbreaker" or "tracksuit"; string C(string[] l) => l[(int)((coat ? Roll("coat:" + top) : R("colour")) * l.Length)]; bool loud = Roll("loud") > (age > 50 ? 0.85 : 0.55);
            j["top"] = top; j["topColour"] = top == "leather" ? "#1b1d22" : top == "denim" ? Denim[(int)(Roll("jacket") * 3)] : C(loud ? Loud : R("shade") < 0.6 ? Dark : Soft); j["bottoms"] = bottoms; j["bottomsColour"] = bottoms == "jeans" ? P("denim", Denim) : bottoms == "chinos" ? P("chino", new[] { "#a07850", "#2b2e35", "#4a4d55", "#1f2a44", "#8a7a5c" }) : P("lower", Dark);
            j["shoes"] = shoes; j["shoesColour"] = shoes == "boots" ? P("boot", new[] { "#1b1d22", "#5b3a24" }) : shoes == "trainers" ? P("trainer", new[] { "#e8e6e1", "#e8e6e1", "#1b1d22" }) : P("runner", new[] { "#1b1d22", "#2f6fa8", "#8a8d93", "#b3121b" });
            if (Roll("hat") < 0.3) { string hat = age > 58 && !Woman ? "flat_cap" : cold ? "beanie" : age < 40 ? "cap" : null; if (hat != null) { acc.Add(hat); j["headColour"] = Dark[(int)(Roll("hatcolour") * Dark.Length)]; } }
            j["accessories"] = acc; return j.ToString(Newtonsoft.Json.Formatting.None);
        }
    }
}
