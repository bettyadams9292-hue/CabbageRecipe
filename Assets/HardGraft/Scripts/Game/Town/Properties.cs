using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// One record for each property in the plan, by its plot number: the same on every machine, worked out from the plan and the number alone, never saved. How well off and how well kept
    /// are two different things (a proud pit terrace is poor and spotless, a big villa can be rich once and falling down): house, garden, rooms and valuables all read these two, so they
    /// tell one story. They set the odds, not the answer: who lives there bends it, and now and then a house keeps something you wouldn't guess. What players change (locks, who owns it,
    /// what's been taken) doesn't belong here.
    /// </summary>
    public enum Living : byte { Family, Couple, Pensioner, Alone, Students, Hoarder, Gardener, Mechanic, JustMovedIn, Landlord, Nobody }

    public readonly struct Property
    {
        public readonly int plot, no; public readonly string street, prof, model, district;
        /// <summary>1 hard up to 5 rich; 1 let go to 5 spotless.</summary>
        public readonly int wealth, upkeep; public readonly Living who;
        /// <summary>What's worth taking goes against the look of the place: -1 mortgaged to the hilt and nothing in it, 1 a plain front with something good inside, 0 what you'd expect.</summary>
        public readonly int surprise;
        /// <summary>Its own number for choosing things by, together with the save's own (<see cref="Properties.Save"/>): the same house is furnished differently in another new game.</summary>
        public readonly uint own;
        public Property(int plot, int no, string street, string prof, string model, string district, int wealth, int upkeep, Living who, int surprise, uint own) { this.plot = plot; this.no = no; this.street = street; this.prof = prof; this.model = model; this.district = district; this.wealth = wealth; this.upkeep = upkeep; this.who = who; this.surprise = surprise; this.own = own; }
        public override string ToString() => $"{no} {street} ({district}, {prof}): well off {wealth}, kept {upkeep}, {who}";
    }

    public static class Properties
    {
        /// <summary>The new game's own number. A fixed one until Derek's WorldSeed is there to be asked.</summary>
        public static uint Save = 1;
        static TownData of; static Property[] all; static HashSet<int> open;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { of = null; all = null; around = null; open = null; Save = 1; }

        static uint H(int a, uint b) => TownBuildings.Hash(a, b);
        static float R(int a, uint b) => ((H(a, b) >> 5) & 65535) / 65536f;
        public static Property Of(TownData d, int plot) { Ready(d); return all[plot]; }
        static void Ready(TownData d)
        {
            if (of == d && all != null) return; of = d; open = null; all = new Property[d.plots.Length];
            for (int i = 0; i < all.Length; i++)
            {
                var p = d.plots[i]; string prof = d.profs[p.prof], model = d.models[p.model], street = d.streets[p.street].name;
                // The sort of house says most of it; the street leans the same way from end to end; and every street has a few that are out of step.
                float money = prof switch { "villa" => 4.5f, "edwardian" => 3.6f, "modern" => 3.5f, "interwar" => 3.1f, "victorian" => 2.7f, "postwar" => 2.4f, "terrace" => 2.0f, "council" => 1.8f, "pitrow" => 1.7f, "offices" => 3.6f, "highstreet" => 3.0f, _ => 2.5f };
                if (model.StartsWith("fine.")) money = 4.9f; else if (model.StartsWith("vill.")) money = 3.8f;
                string where = DistrictIdentity.At(p.house).name; float care = 0.5f + 4f * (1 - TownDistrict.Of(prof).wear); if (Around().TryGetValue(where, out var here)) { money = (money + here.x) / 2; care = (care + here.y) / 2; } float s = R(p.street, 901) - 0.5f, c = R(p.street, 903) - 0.5f; money += s * 1.1f; care += c * 1.2f + (money - 2.6f) * 0.25f;
                float step = R(p.seed, 905); if (step < 0.07f) money += 1.4f; else if (step < 0.14f) money -= 1.1f; if (step > 0.90f) care -= 1.8f; else if (step > 0.80f) care += 1.5f; money += (R(p.seed, 907) - 0.5f) * 0.9f; care += (R(p.seed, 909) - 0.5f) * 1.1f;
                float w = R(p.seed, 911); var who = TownBuildings.Derelict(model) ? Living.Nobody : w < 0.30f ? Living.Family : w < 0.46f ? Living.Couple : w < 0.64f ? Living.Pensioner : w < 0.77f ? Living.Alone : w < 0.82f ? (prof is "terrace" or "victorian" ? Living.Students : Living.Family) : w < 0.845f ? Living.Hoarder : w < 0.89f ? Living.Gardener : w < 0.92f ? Living.Mechanic : w < 0.95f ? Living.JustMovedIn : Living.Landlord;
                if (who == Living.Hoarder) care -= 2; else if (who == Living.Pensioner || who == Living.Gardener) care += 0.7f; else if (who == Living.Students) { care -= 1.2f; money -= 0.5f; } else if (who == Living.Landlord) { care -= 0.8f; money -= 0.4f; } else if (who == Living.Nobody) { care = 1; money = 1; }
                float odd = R(p.seed, 913); all[i] = new Property(i, p.no, street, prof, model, where, Mathf.Clamp(Mathf.RoundToInt(money), 1, 5), Mathf.Clamp(Mathf.RoundToInt(care), 1, 5), who, odd < 0.06f ? 1 : odd > 0.94f ? -1 : 0, H(p.seed, 915));
            }
        }

        static Dictionary<string, Vector2> around;
        /// <summary>How well off and how well kept each part of town is (Docs/WHO_LIVES_WHERE.md, Resources/World/districts.txt).</summary>
        static Dictionary<string, Vector2> Around()
        {
            if (around != null) return around; around = new Dictionary<string, Vector2>(); var t = Resources.Load<TextAsset>("World/districts"); if (t != null) foreach (var l in t.text.Split('\n')) { var f = l.Trim().Split('|'); if (f.Length == 3 && l[0] != '#') around[f[0]] = new Vector2(float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture)); } return around;
        }
        public const int HomesEach = 25; /// <summary>How many of the shops you can go into, until stage 6 says which (Leeko: corner shops, food, and the original game's).</summary>
        public const float ShopsOpen = 0.3f;
        /// <summary>Can you get into this home? Twenty-five or so in each part of town, others in another new game.</summary>
        public static bool Open(TownData d, int plot)
        {
            Ready(d); if (open == null)
            {
                open = new HashSet<int>(); var by = new Dictionary<string, List<int>>();
                for (int i = 0; i < all.Length; i++) { var q = all[i]; if (q.prof is "shops" or "highstreet") { if (R(i, 919 + Save * 7907) < ShopsOpen) open.Add(i); continue; } if (q.no <= 0 || q.who == Living.Nobody || d.plots[i].half == 2 || q.prof is "offices" or "works" or "workshops") continue; if (Rebuilt.Off || !Home(q.model)) continue; string k = q.district; if (!by.TryGetValue(k, out var l)) by[k] = l = new List<int>(); l.Add(i); }
                foreach (var l in by.Values) { l.Sort((a, b) => H(a, 917 + Save * 7919).CompareTo(H(b, 917 + Save * 7919))); for (int i = 0; i < Mathf.Min(HomesEach, l.Count); i++) open.Add(l[i]); }
            }
            return open.Contains(plot);
        }
        static HashSet<string> homes;
        /// <summary>Has this model a front door that opens and a room behind it? (Resources/World/homes.txt, written by Tools/Buildings/rebuild.py, so no house need be loaded to ask.)</summary>
        static bool Home(string model) { if (homes == null) { homes = new HashSet<string>(); var t = Resources.Load<TextAsset>("World/homes"); if (t != null) foreach (var l in t.text.Split('\n')) if (l.Trim().Length > 0 && l[0] != '#') homes.Add(l.Trim()); } return homes.Contains(model); }
        public static IEnumerable<int> Opened(TownData d) { Open(d, 0); return open; }
    }
}
