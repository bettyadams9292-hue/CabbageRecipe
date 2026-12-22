using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Game.Core
{
    // ============================================================== progress/heat.ts
    /// <summary>One district's three readings, 0–100 (progress/heat.ts DistrictHeat).</summary>
    public sealed class DistrictHeat
    {
        public int police, street, gang;
        public DistrictHeat Copy() => (DistrictHeat)MemberwiseClone();
        public int Get(string kind) => kind == "police" ? police : kind == "street" ? street : gang;
        public void Put(string kind, int v) { if (kind == "police") police = v; else if (kind == "street") street = v; else gang = v; }
        public bool Empty => police == 0 && street == 0 && gang == 0;
    }

    /// <summary>progress/heat.ts: police, street and gang heat, district by district.</summary>
    public static class Heat
    {
        public static readonly string[] HEAT_KINDS = { "police", "street", "gang" };
        public static readonly Dictionary<string, int> HEAT_COOL = new Dictionary<string, int> { ["police"] = 8, ["street"] = 4, ["gang"] = 3 };
        public const int KNOWN_FACE_HEAT = 30, GANG_GRUDGE = 20, GANG_HUNT = 50;

        /// <summary>HEAT: how much each thing you do adds.</summary>
        public static readonly Dictionary<string, DistrictHeat> HEAT = new Dictionary<string, DistrictHeat>
        {
            ["mug"] = new DistrictHeat { police = 8, street = 10 },
            ["witness"] = new DistrictHeat { police = 2, street = 3 },
            ["assault"] = new DistrictHeat { police = 6, street = 8 },
            ["robbery"] = new DistrictHeat { street = 15 },
            ["provoke"] = new DistrictHeat { gang = 25 },
            ["beatCrew"] = new DistrictHeat { gang = 6 },
            ["bail"] = new DistrictHeat { gang = 10 },
            ["bailBroke"] = new DistrictHeat { gang = 45 },
            ["beatHunters"] = new DistrictHeat { gang = -15 },
        };

        public static DistrictHeat emptyHeat() => new DistrictHeat();

        static int Clamp(double n) => Math.Max(0, Math.Min(100, (int)GameClock.JsRound(n)));

        public static Dictionary<string, DistrictHeat> sanitiseHeatMap(Dictionary<string, DistrictHeat> r)
        {
            var o = new Dictionary<string, DistrictHeat>();
            if (r == null) return o;
            foreach (var kv in r)
            {
                if (kv.Value == null) continue;
                var h = new DistrictHeat { police = Clamp(kv.Value.police), street = Clamp(kv.Value.street), gang = Clamp(kv.Value.gang) };
                if (!h.Empty) o[kv.Key] = h;
            }
            return o;
        }

        /// <summary>Each trip cools every district (half as fast where you are); keepPolice in a manhunt.</summary>
        public static void coolHeat(Dictionary<string, DistrictHeat> map, string here, bool keepPolice = false)
        {
            foreach (var k in map.Keys.ToList())
            {
                var h = map[k];
                foreach (var kind in HEAT_KINDS)
                    if (!(keepPolice && kind == "police")) h.Put(kind, Math.Max(0, h.Get(kind) - (k == here ? (int)Math.Ceiling(HEAT_COOL[kind] / 2.0) : HEAT_COOL[kind])));
                if (h.Empty) map.Remove(k);
            }
        }

        /// <summary>A crew with a grudge: hits harder and takes less (null under GANG_GRUDGE).</summary>
        public static (float dealt, float taken)? gangMods(int gang)
        {
            if (gang < GANG_GRUDGE) return null;
            float t = gang / 100f;
            return (1 + t, 1 - t / 2);
        }

        public static double huntChance(int gang) => gang < GANG_HUNT ? 0 : Math.Min(0.85, (gang - GANG_HUNT) / 60.0 + 0.25);

        public static string heatWord(int n) => n >= 80 ? "Red hot" : n >= 60 ? "Hot" : n >= 30 ? "Warm" : n > 0 ? "Simmering" : "Cold";
    }

    // ============================================================== progress/policeForce.ts (the numbers Progress reads)
    public static class PoliceForce
    {
        /// <summary>Full police heat: a manhunt.</summary>
        public const int MANHUNT_HEAT = 100;
        /// <summary>Caught: the police everywhere drop back to this at most.</summary>
        public const int AFTER_MANHUNT = 60;
    }

    // ============================================================== progress/record.ts
    public sealed class CrimeEntry { public string crime, district; public int trip; }

    /// <summary>progress/record.ts: what the police have on you, and what it costs.</summary>
    public static class RecordBook
    {
        public static readonly Dictionary<string, int> CRIME_SEVERITY = new Dictionary<string, int>
        {
            ["mugging"] = 1, ["assault"] = 2, ["robbery"] = 3, ["assault_police"] = 4, ["bribery"] = 2, ["dealing"] = 3, ["fare_evasion"] = 1, ["bladed_article"] = 2,
        };
        public static readonly Dictionary<string, string> CRIME_NAME = new Dictionary<string, string>
        {
            ["mugging"] = "Robbery from the person (mugging)",
            ["assault"] = "Assault occasioning actual bodily harm",
            ["robbery"] = "Armed robbery of a shop",
            ["assault_police"] = "Assault on a police officer",
            ["bribery"] = "Attempting to bribe an officer",
            ["dealing"] = "Possession with intent to supply",
            ["fare_evasion"] = "Fare evasion on the Metro",
            ["bladed_article"] = "Possession of a bladed article in public",
        };
        public const int RECORD_MAX = 30, CRIME_SPENT_TRIPS = 60;
        public static readonly int[] BAIL_BASE = { 0, 150, 300, 600, 1200 };
        public const double BAIL_PER_EXTRA = 0.5, BAIL_PER_ARREST = 0.25, BAIL_SEIZED_SHARE = 0.1, COURT_FINE_SHARE = 0.4;
        public const int BAIL_CAP_BASE = 900, BAIL_CAP_PER_LEVEL = 150, CELL_NIGHT_TRIPS = 4, CELL_NIGHT_COOL = 15, BAIL_NO_CHARGE = 100;
        public const int SETTLE_PER_HEAT = 8, SETTLE_PER_SEVERITY = 60;

        public static void logCrime(List<CrimeEntry> record, string crime, string district, int trip)
        {
            record.Add(new CrimeEntry { crime = crime, district = district, trip = trip });
            if (record.Count > RECORD_MAX) record.RemoveRange(0, record.Count - RECORD_MAX);
        }

        public static void ageRecord(List<CrimeEntry> record, int trip)
        {
            for (int i = record.Count - 1; i >= 0; i--) if (trip - record[i].trip >= CRIME_SPENT_TRIPS) record.RemoveAt(i);
        }

        static int Sev(CrimeEntry e) => CRIME_SEVERITY.TryGetValue(e.crime, out var s) ? s : 0;

        /// <summary>What they charge you with: the worst five here (or anywhere, if nothing's here).</summary>
        public static List<CrimeEntry> chargesFor(List<CrimeEntry> record, string district)
        {
            var here = record.Where(e => e.district == district).ToList();
            var pool = here.Count > 0 ? here : record;
            return pool.OrderByDescending(Sev).ThenByDescending(e => e.trip).Take(5).ToList();
        }

        public static int bailPrice(List<CrimeEntry> charges, int pastArrests, double seizedValue, int level)
        {
            int cap = BAIL_CAP_BASE + BAIL_CAP_PER_LEVEL * Math.Max(1, level);
            if (charges.Count == 0) return Math.Min(cap, BAIL_NO_CHARGE);
            int worst = charges.Max(Sev);
            double b = BAIL_BASE[worst] * (1 + BAIL_PER_EXTRA * (charges.Count - 1)) * (1 + BAIL_PER_ARREST * pastArrests);
            return Math.Min(cap, (int)GameClock.JsRound((b + seizedValue * BAIL_SEIZED_SHARE) / 5) * 5);
        }

        public static int courtFine(int bail) => (int)GameClock.JsRound(bail * COURT_FINE_SHARE / 5) * 5;

        public static int settlePrice(List<CrimeEntry> record, string district, int policeHeat)
        {
            int sev = record.Where(e => e.district == district).Sum(Sev);
            return Math.Max(25, (int)GameClock.JsRound((policeHeat * SETTLE_PER_HEAT + sev * SETTLE_PER_SEVERITY) / 5.0) * 5);
        }

        public static List<CrimeEntry> sanitiseRecord(List<CrimeEntry> v)
        {
            if (v == null) return new List<CrimeEntry>();
            var ok = v.Where(e => e != null && e.crime != null && CRIME_SEVERITY.ContainsKey(e.crime) && e.district != null).ToList();
            return ok.Skip(Math.Max(0, ok.Count - RECORD_MAX)).ToList();
        }
    }

    // ============================================================== progress/reputation.ts
    public sealed class RumoursSave
    {
        public List<string> heard = new List<string>();
        public Dictionary<string, int> told = new Dictionary<string, int>();
    }

    /// <summary>progress/reputation.ts: your name, district by district.</summary>
    public static class Reputation
    {
        public static readonly Dictionary<string, float> REP = new Dictionary<string, float>
        {
            ["fight"] = 3, ["optional"] = 2, ["boss"] = 15, ["job"] = 4, ["dealerDown"] = 6, ["gave"] = 2, ["shiftHour"] = 1, ["business"] = 10,
            ["gangBeaten"] = 3, ["mug"] = -6, ["assault"] = -5, ["bail"] = -3, ["deal"] = -1,
        };
        public const int REP_MIN = -100, REP_MAX = 100;
        public static readonly Dictionary<string, string> TIER_NAMES = new Dictionary<string, string>
        {
            ["hated"] = "Hated", ["disliked"] = "Not welcome", ["unknown"] = "Nobody", ["known"] = "Known", ["respected"] = "Respected", ["legend"] = "A legend",
        };
        public static readonly int[] RUMOUR_AT = { 15, 30, 50, 75 };

        public static string tierOf(double rep)
        {
            if (rep <= -40) return "hated";
            if (rep <= -15) return "disliked";
            if (rep < 15) return "unknown";
            if (rep < 40) return "known";
            if (rep < 70) return "respected";
            return "legend";
        }

        public static double repPrice(double rep)
        {
            var t = tierOf(rep);
            return t == "legend" ? 0.9 : t == "respected" ? 0.95 : t == "disliked" ? 1.05 : t == "hated" ? 1.12 : 1;
        }

        public static double repIn(string district = null)
        {
            district = district ?? GameSession.Here;
            return district != null && GameSession.Data.rep.TryGetValue(district, out var v) ? v : 0;
        }

        public static double addRep(double amount, string district = null)
        {
            district = district ?? GameSession.Here;
            if (string.IsNullOrEmpty(district) || amount == 0) return repIn(district);
            var map = GameSession.Data.rep;
            double v = Math.Max(REP_MIN, Math.Min(REP_MAX, (map.TryGetValue(district, out var o) ? o : 0) + amount));
            map[district] = GameClock.JsRound(v * 10) / 10;
            GameSession.Notify();
            return map[district];
        }

        public static string greeting(double rep, string name, double roll)
        {
            var t = tierOf(rep);
            var parts = (name ?? "").Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            var first = parts.Length > 0 ? parts[0] : "mate";
            int i3 = (int)Math.Floor(roll * 3);
            if (t == "legend") return new[] { first + "! Good to see you.", "Alright, " + first + ". Drink on me sometime.", "That’s " + first + ", that is." }[i3];
            if (t == "respected") return new[] { "Alright, " + first + ".", "Morning, " + first + ".", "Thanks for sorting them lot out." }[i3];
            if (t == "known") return roll < 0.5 ? "Alright, " + first + "?" : null;
            if (t == "disliked") return new[] { "Don’t start anything round here.", "Oh, it’s him.", "Keep away from me." }[i3];
            if (t == "hated") return new[] { "Somebody ring the police.", "You’ve got a nerve showing your face.", "Get away from me!" }[i3];
            return null;
        }

        public static Dictionary<string, double> sanitiseRep(Dictionary<string, double> raw)
        {
            var o = new Dictionary<string, double>();
            if (raw == null) return o;
            foreach (var kv in raw) if (!double.IsNaN(kv.Value) && !double.IsInfinity(kv.Value)) o[kv.Key] = Math.Max(REP_MIN, Math.Min(REP_MAX, kv.Value));
            return o;
        }

        public static RumoursSave sanitiseRumours(RumoursSave r)
        {
            var o = new RumoursSave();
            if (r == null) return o;
            if (r.heard != null) o.heard = r.heard.Where(k => k != null && k.Contains(":")).Take(200).ToList();
            if (r.told != null) foreach (var kv in r.told) if (kv.Value >= 0) o.told[kv.Key] = Math.Min(RUMOUR_AT.Length, kv.Value);
            return o;
        }
    }

    // ============================================================== progress/finance.ts
    public sealed class FinanceEntry { public double t; public string kind, what; public int amount; }
    public sealed class FinanceTotal { public int @in, @out; }
    public sealed class FinanceSave
    {
        public List<FinanceEntry> ledger = new List<FinanceEntry>();
        public Dictionary<string, FinanceTotal> totals = Finance.EmptyTotals();
    }

    /// <summary>progress/finance.ts: the record of big money in and out.</summary>
    public static class Finance
    {
        public const int LEDGER_LINES = 120;
        public static readonly string[] KINDS = { "jewellery", "property", "rent", "fees", "cash", "business" };

        public static Dictionary<string, FinanceTotal> EmptyTotals()
        {
            var d = new Dictionary<string, FinanceTotal>();
            foreach (var k in KINDS) d[k] = new FinanceTotal();
            return d;
        }

        public static FinanceSave defaultFinance() => new FinanceSave();

        public static void record(FinanceSave f, double t, string kind, string what, double amount)
        {
            int a = (int)GameClock.JsRound(amount);
            f.ledger.Add(new FinanceEntry { t = Math.Floor(t), kind = kind, what = what.Length > 80 ? what.Substring(0, 80) : what, amount = a });
            if (f.ledger.Count > LEDGER_LINES) f.ledger.RemoveRange(0, f.ledger.Count - LEDGER_LINES);
            if (!f.totals.TryGetValue(kind, out var tot)) f.totals[kind] = tot = new FinanceTotal();
            if (a >= 0) tot.@in += a; else tot.@out -= a;
        }

        /// <summary>Record in the save's ledger at the current play time.</summary>
        public static void record(string kind, string what, double amount) => record(GameSession.Data.finance, GameSession.PlayTime, kind, what, amount);

        public static FinanceSave sanitiseFinance(FinanceSave r)
        {
            var o = new FinanceSave();
            if (r == null) return o;
            if (r.ledger != null)
                o.ledger = r.ledger.Where(l => l != null && l.what != null && Array.IndexOf(KINDS, l.kind) >= 0).Skip(Math.Max(0, r.ledger.Count - LEDGER_LINES))
                    .Select(l => new FinanceEntry { t = Math.Max(0, Math.Floor(l.t)), kind = l.kind, what = l.what.Length > 80 ? l.what.Substring(0, 80) : l.what, amount = l.amount }).ToList();
            if (r.totals != null) foreach (var k in KINDS) if (r.totals.TryGetValue(k, out var v) && v != null) o.totals[k] = new FinanceTotal { @in = Math.Max(0, v.@in), @out = Math.Max(0, v.@out) };
            return o;
        }
    }
}
