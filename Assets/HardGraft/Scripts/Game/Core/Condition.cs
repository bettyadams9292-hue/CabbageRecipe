using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;

namespace HardGraft.Game.Core
{
    // ============================================================== condition/condition.ts
    public sealed class Injury { public string part; public int severity; public double left; }
    public sealed class ConditionSave { public List<Injury> injuries = new List<Injury>(); }

    /// <summary>condition/condition.ts: injuries from fights, what they do, how they heal.</summary>
    public static class Condition
    {
        public static readonly string[] INJURY_PARTS = { "head", "arm", "leg", "body", "bruising" };
        public static readonly Dictionary<int, string> SEVERITY_NAMES = new Dictionary<int, string> { [1] = "Minor", [2] = "Serious", [3] = "Severe" };
        public static readonly Dictionary<string, string[]> INJURY_NAMES = new Dictionary<string, string[]>
        {
            ["head"] = new[] { "Bad head", "Concussion", "Bad concussion" },
            ["arm"] = new[] { "Sore arm", "Damaged arm", "Badly damaged arm" },
            ["leg"] = new[] { "Dead leg", "Damaged knee", "Badly damaged leg" },
            ["body"] = new[] { "Bruised ribs", "Cracked rib", "Broken ribs" },
            ["bruising"] = new[] { "Bruised", "Heavily bruised", "Black and blue" },
        };
        public static readonly Dictionary<int, double> HEAL_TIME = new Dictionary<int, double> { [1] = 180, [2] = 300, [3] = 420 };

        static int R(double v) => (int)GameClock.JsRound(v);

        /// <summary>EFFECTS: what each injury does to you, and its line.</summary>
        static (List<Modifier> mods, string text) Effects(string part, int s)
        {
            switch (part)
            {
                case "head":
                {
                    double m = new[] { 1.05, 1.1, 1.18 }[s - 1];
                    return (new List<Modifier> { new Modifier { stat = "damageTakenMult", mul = (float)m } }, "Hits hurt " + R((m - 1) * 100) + "% more");
                }
                case "arm":
                {
                    double d = new[] { 0.93, 0.86, 0.78 }[s - 1], a = new[] { 0.97, 0.94, 0.9 }[s - 1];
                    return (new List<Modifier> { new Modifier { stat = "damageMult", mul = (float)d }, new Modifier { stat = "attackSpeedMult", mul = (float)a } }, R((1 - d) * 100) + "% less damage, " + R((1 - a) * 100) + "% slower swings");
                }
                case "leg":
                {
                    double m = new[] { 0.93, 0.86, 0.78 }[s - 1];
                    return (new List<Modifier> { new Modifier { stat = "moveSpeedMult", mul = (float)m } }, R((1 - m) * 100) + "% slower on your feet");
                }
                case "body":
                {
                    int st = new[] { 10, 20, 35 }[s - 1];
                    double r = new[] { 0.92, 0.85, 0.75 }[s - 1];
                    return (new List<Modifier> { new Modifier { flat = "maxStamina", add = -st }, new Modifier { stat = "staminaRegenMult", mul = (float)r } }, "−" + st + " max stamina, stamina back " + R((1 - r) * 100) + "% slower");
                }
                default:
                {
                    int hp = new[] { 8, 16, 25 }[s - 1];
                    return (new List<Modifier> { new Modifier { flat = "maxHealth", add = -hp } }, "−" + hp + " max health");
                }
            }
        }

        public static string injuryName(Injury i) => INJURY_NAMES[i.part][i.severity - 1];
        public static string injuryEffect(Injury i) => Effects(i.part, i.severity).text;

        public static (float mul, string text, string label)? exhaustionEffect(double fatigue)
        {
            if (fatigue >= 75) return (0.7f, "Stamina back 30% slower", "Exhausted");
            if (fatigue >= 50) return (0.85f, "Stamina back 15% slower", "Tired");
            return null;
        }

        public static List<Modifier> conditionModifiers(ConditionSave c, double fatigue = 0)
        {
            var o = new List<Modifier>();
            foreach (var i in c.injuries)
            {
                var mods = Effects(i.part, i.severity).mods;
                for (int k = 0; k < mods.Count; k++) { var m = mods[k]; m.id = "injury_" + i.part + "_" + k; m.source = "injury"; o.Add(m); }
            }
            var ex = exhaustionEffect(fatigue);
            if (ex.HasValue) o.Add(new Modifier { id = "exhaustion", source = "injury", stat = "staminaRegenMult", mul = ex.Value.mul });
            return o;
        }

        public static ConditionSave defaultCondition() => new ConditionSave();

        public static ConditionSave sanitiseCondition(ConditionSave r)
        {
            var o = new ConditionSave();
            if (r?.injuries == null) return o;
            foreach (var x in r.injuries)
            {
                if (x == null || Array.IndexOf(INJURY_PARTS, x.part) < 0 || o.injuries.Any(i => i.part == x.part)) continue;
                int sev = Math.Max(1, Math.Min(3, x.severity == 0 ? 1 : x.severity));
                double left = double.IsNaN(x.left) || double.IsInfinity(x.left) ? HEAL_TIME[sev] : Math.Max(0, Math.Min(HEAL_TIME[sev], x.left));
                o.injuries.Add(new Injury { part = x.part, severity = sev, left = left });
            }
            return o;
        }

        public static Injury addInjury(ConditionSave c, string part, int levels = 1)
        {
            var i = c.injuries.FirstOrDefault(x => x.part == part);
            if (i == null) { i = new Injury { part = part, severity = Math.Min(3, levels), left = 0 }; c.injuries.Add(i); }
            else i.severity = Math.Min(3, i.severity + levels);
            i.left = HEAL_TIME[i.severity];
            return i;
        }

        /// <summary>Treat an injury (or the worst): one level better. Returns its name before, and whether it's gone.</summary>
        public static (string name, bool healed)? treatInjury(ConditionSave c, string part = null)
        {
            var i = part != null ? c.injuries.FirstOrDefault(x => x.part == part) : worst(c);
            if (i == null) return null;
            var name = injuryName(i);
            if (i.severity == 1) { c.injuries.Remove(i); return (name, true); }
            i.severity--;
            i.left = HEAL_TIME[i.severity];
            return (name, false);
        }

        public static Injury worst(ConditionSave c)
        {
            Injury w = null;
            foreach (var i in c.injuries)
                if (w == null || i.severity > w.severity || (i.severity == w.severity && i.part != "bruising" && w.part == "bruising")) w = i;
            return w;
        }

        public static List<string> healOverTime(ConditionSave c, double dt, double rate = 1)
        {
            var done = new List<string>();
            foreach (var i in c.injuries.ToList())
            {
                i.left -= dt * rate;
                if (i.left > 0) continue;
                var r = treatInjury(c, i.part);
                if (r.HasValue && r.Value.healed) done.Add(r.Value.name);
            }
            return done;
        }

        public static double timeToHeal(ConditionSave c)
        {
            double t = 0;
            foreach (var i in c.injuries)
            {
                double s = i.left;
                for (int k = i.severity - 1; k >= 1; k--) s += HEAL_TIME[k];
                t = Math.Max(t, s);
            }
            return t;
        }

        public sealed class Info { public string label, colour, text; }
        public static readonly Dictionary<string, Info> CONDITION_INFO = new Dictionary<string, Info>
        {
            ["excellent"] = new Info { label = "Excellent", colour = "#4fc36a", text = "Fighting fit." },
            ["good"] = new Info { label = "Good", colour = "#9bd24a", text = "A few knocks. Ready to go." },
            ["tired"] = new Info { label = "Tired", colour = "#e8c23a", text = "Running on empty. Rest before a big fight." },
            ["injured"] = new Info { label = "Injured", colour = "#ef8a2a", text = "Hurt. You’ll feel it in a fight." },
            ["badly_injured"] = new Info { label = "Badly injured", colour = "#e5532e", text = "Needs proper rest or first aid." },
            ["critical"] = new Info { label = "Critical", colour = "#d2232a", text = "In no state to fight." },
        };

        public static string overallCondition(double healthFrac, ConditionSave c, double fatigue = 0)
        {
            var real = c.injuries.Where(i => i.part != "bruising").ToList();
            int sev = real.Sum(i => i.severity);
            int maxSev = real.Count > 0 ? real.Max(i => i.severity) : 0;
            if (healthFrac < 0.2 || maxSev >= 3 || sev >= 6) return "critical";
            if (healthFrac < 0.4 || maxSev >= 2 || sev >= 3) return "badly_injured";
            if (healthFrac < 0.6 || sev >= 1) return "injured";
            if (fatigue >= 50) return "tired";
            if (healthFrac < 0.9 || c.injuries.Count > 0 || fatigue >= 25) return "good";
            return "excellent";
        }
    }

    /// <summary>condition/condition.ts HitLedger: what a fight did to you, turned into injuries when it's over.</summary>
    public sealed class HitLedger
    {
        readonly List<KeyValuePair<string, double>> parts = new List<KeyValuePair<string, double>>();
        public bool knockedOut;

        void Add(string part, double v)
        {
            int i = parts.FindIndex(p => p.Key == part);
            if (i < 0) parts.Add(new KeyValuePair<string, double>(part, v));
            else parts[i] = new KeyValuePair<string, double>(part, parts[i].Value + v);
        }

        /// <summary>A hit landed (or a heavy blow was blocked, which lands on the arms).</summary>
        public void record(string height, double damage, bool blocked)
        {
            if (damage <= 0) return;
            string part = blocked ? "arm" : height == "high" ? "head" : height == "low" ? "leg" : "body";
            Add(part, damage);
            if (!blocked) Add("bruising", damage * 0.5);
        }

        public double total => parts.Sum(p => p.Value);

        /// <summary>The fight's over: turn what you took into injuries. Returns the injuries that got worse.</summary>
        public List<Injury> settle(ConditionSave c, double maxHealth)
        {
            var o = new List<Injury>();
            var worstPart = parts.Where(p => p.Key != "bruising").OrderByDescending(p => p.Value).Select(p => p.Key).FirstOrDefault();
            foreach (var kv in parts)
            {
                double share = kv.Value / Math.Max(1, maxHealth);
                int levels = share >= 0.65 ? 2 : share >= 0.3 ? 1 : 0;
                if (knockedOut && kv.Key == worstPart) levels += 1;
                if (levels > 0) o.Add(Condition.addInjury(c, kv.Key, levels));
            }
            if (knockedOut && worstPart == null) o.Add(Condition.addInjury(c, "bruising", 1));
            parts.Clear();
            knockedOut = false;
            return o;
        }
    }

    // ============================================================== home/needs.ts
    public sealed class NeedsSave
    {
        public double hunger = 80, energy = 90, hygiene = 85, oral = 80, bladder = 10, nutrition = 60;
        public double Get(string k)
        {
            switch (k) { case "hunger": return hunger; case "energy": return energy; case "hygiene": return hygiene; case "oral": return oral; case "bladder": return bladder; default: return nutrition; }
        }
    }

    /// <summary>home/needs.ts: hunger, energy, hygiene, teeth, bladder, diet.</summary>
    public static class Needs
    {
        public static readonly string[] NEED_KEYS = { "hunger", "energy", "hygiene", "oral", "bladder", "nutrition" };
        public static readonly Dictionary<string, string> NEED_NAMES = new Dictionary<string, string>
        {
            ["hunger"] = "Hunger", ["energy"] = "Energy", ["hygiene"] = "Hygiene", ["oral"] = "Teeth", ["bladder"] = "Bladder", ["nutrition"] = "Diet",
        };
        public const double RATE_HUNGER = 100.0 / 2700, RATE_ENERGY = 100.0 / 5400, RATE_HYGIENE_OUT = 100.0 / 3600, RATE_HYGIENE_HOME = 100.0 / 10800,
            RATE_HYGIENE_FIGHT = 100.0 / 900, RATE_ORAL = 100.0 / 7200, RATE_BLADDER = 100.0 / 2400;

        public static NeedsSave defaultNeeds() => new NeedsSave();
        static double Clamp(double v) => Math.Max(0, Math.Min(100, v));

        public static NeedsSave sanitiseNeeds(NeedsSave r)
        {
            if (r == null) return defaultNeeds();
            double C(double v, double d) => double.IsNaN(v) || double.IsInfinity(v) ? d : Clamp(v);
            var b = defaultNeeds();
            return new NeedsSave { hunger = C(r.hunger, b.hunger), energy = C(r.energy, b.energy), hygiene = C(r.hygiene, b.hygiene), oral = C(r.oral, b.oral), bladder = C(r.bladder, b.bladder), nutrition = C(r.nutrition, b.nutrition) };
        }

        public static void tickNeeds(NeedsSave n, double dt, bool home, bool fighting, bool sleeping = false)
        {
            if (sleeping) return;
            double homeK = home ? 0.6 : 1;
            n.hunger = Clamp(n.hunger - RATE_HUNGER * dt * homeK * (fighting ? 1.5 : 1));
            n.energy = Clamp(n.energy - RATE_ENERGY * dt * (home ? 0.4 : 1) * (fighting ? 2 : 1));
            n.hygiene = Clamp(n.hygiene - (home ? RATE_HYGIENE_HOME : RATE_HYGIENE_OUT) * dt - (fighting ? RATE_HYGIENE_FIGHT * dt : 0));
            n.oral = Clamp(n.oral - RATE_ORAL * dt);
            n.bladder = Clamp(n.bladder + RATE_BLADDER * dt);
        }

        public static void eat(NeedsSave n, double fill, double diet, double energy = 0, double bladder = 0)
        {
            n.hunger = Clamp(n.hunger + fill);
            if (energy != 0) n.energy = Clamp(n.energy + energy);
            if (bladder != 0) n.bladder = Clamp(n.bladder + bladder);
            if (fill > 0)
            {
                double w = Math.Min(0.35, fill / 200);
                n.nutrition = Clamp(n.nutrition + (diet - n.nutrition) * w);
                n.oral = Clamp(n.oral - Math.Min(6, fill / 10) * (diet < 30 ? 1.5 : 1));
            }
        }

        public static string hygieneLevel(double v) => v >= 90 ? "Excellent" : v >= 70 ? "Good" : v >= 40 ? "Average" : v >= 20 ? "Poor" : "Very poor";

        public sealed class NeedLabel { public string label, colour; public int urgency; public double bar; }
        static readonly string[] COL = { "#6ad04a", "#e8c040", "#e05a3a" };

        public static NeedLabel needLabel(string k, double v)
        {
            NeedLabel L(string label, int urgency, double? bar = null) => new NeedLabel { label = label, urgency = urgency, bar = bar ?? v / 100, colour = COL[urgency] };
            switch (k)
            {
                case "hunger": return v >= 75 ? L("Full", 0) : v >= 45 ? L("Satisfied", 0) : v >= 25 ? L("Peckish", 1) : v >= 10 ? L("Hungry", 2) : L("Starving", 2);
                case "energy": return v >= 70 ? L("Rested", 0) : v >= 40 ? L("Fine", 0) : v >= 20 ? L("Tired", 1) : L("Exhausted", 2);
                case "hygiene":
                {
                    var lv = hygieneLevel(v);
                    return v >= 40 ? L(lv, 0) : v >= 20 ? L(lv + " — needs a shower", 1) : L(lv + " — needs a shower", 2);
                }
                case "oral": return v >= 60 ? L("Fresh", 0) : v >= 30 ? L("Could brush", 1) : L("Needs brushing", 2);
                case "bladder": return v <= 50 ? L("Comfortable", 0, 1 - v / 100) : v <= 80 ? L("Needs the loo", 1, 1 - v / 100) : L("Bursting", 2, 1 - v / 100);
                default: return v >= 75 ? L("Eating well", 0) : v >= 45 ? L("Balanced", 0) : v >= 25 ? L("Poor diet", 1) : L("Junk food diet", 2);
            }
        }

        /// <summary>The needs that want attention, worst first.</summary>
        public static List<KeyValuePair<string, NeedLabel>> attention(NeedsSave n) =>
            NEED_KEYS.Select(k => new KeyValuePair<string, NeedLabel>(k, needLabel(k, n.Get(k)))).Where(x => x.Value.urgency > 0)
                .OrderByDescending(x => x.Value.urgency).ToList();

        public static string overallNeeds(NeedsSave n)
        {
            var a = attention(n);
            return a.Count == 0 ? "Comfortable" : a[0].Value.label;
        }

        public static List<Modifier> needsModifiers(NeedsSave n)
        {
            var o = new List<Modifier>();
            if (n.hunger < 25) o.Add(new Modifier { id = "need_hungry", source = "needs", stat = "staminaRegenMult", mul = n.hunger < 10 ? 0.85f : 0.93f });
            if (n.hunger < 10) o.Add(new Modifier { id = "need_starving", source = "needs", flat = "maxStamina", add = -10 });
            if (n.energy < 20) o.Add(new Modifier { id = "need_tired", source = "needs", stat = "staminaRegenMult", mul = 0.92f });
            if (n.nutrition < 25) o.Add(new Modifier { id = "need_diet", source = "needs", stat = "staminaRegenMult", mul = 0.95f });
            else if (n.nutrition >= 75) o.Add(new Modifier { id = "need_eating_well", source = "needs", flat = "maxStamina", add = 8 });
            return o;
        }

        public static List<string> needsEffects(NeedsSave n)
        {
            var o = new List<string>();
            if (n.hunger < 10) o.Add("Starving: −15% stamina recovery, −10 max stamina");
            else if (n.hunger < 25) o.Add("Hungry: −7% stamina recovery");
            if (n.energy < 20) o.Add("Tired: −8% stamina recovery");
            if (n.nutrition < 25) o.Add("Poor diet: −5% stamina recovery");
            else if (n.nutrition >= 75) o.Add("Eating well: +8 max stamina");
            return o;
        }

        public static string needsModifierKey(NeedsSave n) => string.Join("|", needsModifiers(n).Select(m => m.id + ":" + (m.mul.HasValue ? Js(m.mul.Value) : Js(m.add ?? 0))));
        static string Js(float v) => ((double)(decimal)v).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
