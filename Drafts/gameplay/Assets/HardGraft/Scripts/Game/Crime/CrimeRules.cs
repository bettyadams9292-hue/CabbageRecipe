using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;

namespace HardGraft.Game.Crime
{
    // ------------------------------------------------------------------------------------------- progress/cops.ts
    public struct Cop { public string name; public bool bent; }

    /// <summary>What you owe one of your crew for your bail.</summary>
    public sealed class Owed { public string id; public int left; }
    /// <summary>Time in the cell: out when play time reaches until.</summary>
    public sealed class Serving { public double until, total; }

    /// <summary>cops.ts PoliceSave.</summary>
    public sealed class PoliceSave
    {
        /// <summary>Officers you've tried a bung on: "bent" took it, "straight" didn't.</summary>
        public Dictionary<string, string> known = new Dictionary<string, string>();
        public bool contact, burned;
        /// <summary>What they took off you last time, in the property store.</summary>
        public List<ItemStack> seized = new List<ItemStack>();
        public Owed owed;
        public bool custody;
        public Serving serving;
        public bool manhunt;
    }

    /// <summary>
    /// Straight cops and bent ones, bungs, the bent custody sergeant, ringing your crew (progress/cops.ts). Every district
    /// has its own six officers, the same faces every game; about one in four can be bought.
    /// </summary>
    public static class Cops
    {
        static readonly HashSet<string> ROUGH = new HashSet<string>(CrimeData.Get<string[]>("ROUGH_DISTRICTS"));
        static readonly HashSet<string> CLEAN = new HashSet<string>(CrimeData.Get<string[]>("CLEAN_DISTRICTS"));
        static readonly string[] SURNAMES = CrimeData.Get<string[]>("SURNAMES");
        public static readonly int ROSTER_SIZE = CrimeData.I("ROSTER_SIZE"), BUNG_COOL = CrimeData.I("BUNG_COOL"), BRIBERY_HEAT = CrimeData.I("BRIBERY_HEAT"),
            CAUGHT_HEAT = CrimeData.I("CAUGHT_HEAT"), TIPOFF_SECONDS = CrimeData.I("TIPOFF_SECONDS");
        public static readonly double REFUSED_DEALT = CrimeData.N("REFUSED_DEALT"), REFUSED_TAKEN = CrimeData.N("REFUSED_TAKEN"), CAUGHT_CHANCE = CrimeData.N("CAUGHT_CHANCE");
        public static readonly string BENT_SARGE = CrimeData.S("BENT_SARGE"), STRAIGHT_SARGE = CrimeData.S("STRAIGHT_SARGE");

        public static double bentChance(string district) => ROUGH.Contains(district) ? 0.4 : CLEAN.Contains(district) ? 0.12 : CrimeData.N("BENT_BASE");

        public static List<Cop> roster(string district)
        {
            uint h = Js.Hash(district);
            double chance = bentChance(district);
            var used = new HashSet<int>();
            var o = new List<Cop>();
            for (long i = 0; o.Count < ROSTER_SIZE; i++)
            {
                int k = (int)((h + i * 7919) % SURNAMES.Length);
                if (!used.Add(k)) continue;
                o.Add(new Cop { name = "PC " + SURNAMES[k], bent = Js.Unit(h + i * 104729) < chance });
            }
            if (!o.Any(c => c.bent)) { int j = (int)(h % ROSTER_SIZE); o[j] = new Cop { name = o[j].name, bent = true }; }
            return o;
        }

        /// <summary>The nth officer to turn up in a district.</summary>
        public static Cop copFor(string district, int n)
        {
            var r = roster(district);
            return r[((n % r.Count) + r.Count) % r.Count];
        }

        public static int bungPrice(int policeHeat, int officers) =>
            Js.Round5((40 + 2.5 * Math.Max(0, policeHeat)) * (1 + 0.5 * Math.Max(0, officers - 1)));
        /// <summary>Kerrigan's on the desk tonight? Fixed by your trips and arrests, so a reload doesn't change it.</summary>
        public static bool sargeOnDuty(int trips, int arrests, bool burned) => !burned && Js.Unit(trips * 31L + arrests * 977L + 13) < CrimeData.N("SARGE_SHARE");
        public static int paperworkPrice(int bail) => Math.Max(50, Js.Round5(bail * CrimeData.N("PAPERWORK_SHARE")));
        public static int coolPrice(int policeHeat) => Math.Max(50, Js.Round5(policeHeat * CrimeData.N("COOL_PER_HEAT")));
        public static int gearBackPrice(double value) => Math.Max(40, Js.Round5(value * CrimeData.N("GEAR_BACK_SHARE")));
        public static int owedFor(int bail) => Js.Round5(bail * (1 + CrimeData.N("OWE_INTEREST")));
        public static string crewName(string id) => (string)CrimeData.Root["CREW"]?[id];
    }

    // ------------------------------------------------------------------------------------------- progress/policeForce.ts
    /// <summary>
    /// How hard the police come at you (progress/policeForce.ts): built a step or more above you, more of them the hotter
    /// you are, and at full heat anywhere a manhunt that only ends with you caught.
    /// </summary>
    public static class PoliceForce
    {
        public static readonly int MANHUNT_HEAT = CrimeData.I("MANHUNT_HEAT"), MANHUNT_ON_SCENE = CrimeData.I("MANHUNT_ON_SCENE"), MANHUNT_ARRIVE = CrimeData.I("MANHUNT_ARRIVE"),
            MANHUNT_REINFORCE = CrimeData.I("MANHUNT_REINFORCE"), AFTER_MANHUNT = CrimeData.I("AFTER_MANHUNT");
        static readonly string[] ATTRIBUTES = { "strength", "speed", "endurance", "agility", "defence", "technique" };

        public static int heatStep(int heat, bool manhunt) => manhunt ? 4 : Math.Max(0, Math.Min(3, (int)Math.Floor(heat / 25.0)));
        public static int officerCount(int heat, bool manhunt) => manhunt ? MANHUNT_ON_SCENE : heat >= 75 ? 3 : 2;

        /// <summary>An officer built against you: never weaker than the card, always a step or more above you.</summary>
        public static Archetype scaledOfficer(Archetype b, int heat, Stats you, bool manhunt)
        {
            int step = heatStep(heat, manhunt);
            float A(string a) => Math.Min(Stats.ATTRIBUTE_CAP, Math.Max(b.attributes.Get(a), (float)Math.Ceiling(you.Attr(a)) + 1 + step));
            var c = CopyCard(b);
            c.attributes = new Attributes { strength = A("strength"), speed = A("speed"), endurance = A("endurance"), agility = A("agility"), defence = A("defence"), technique = A("technique") };
            c.level = Math.Max(b.level, you.level + step);
            c.reactionFrames = Math.Max(6, b.reactionFrames - step * 2);
            c.blockChance = Math.Min(0.65f, b.blockChance + step * 0.05f);
            c.parryChance = Math.Min(0.3f, b.parryChance + step * 0.04f);
            c.aggression = Math.Min(0.8f, b.aggression + step * 0.05f);
            c.grabChance = Math.Min(0.55f, b.grabChance + step * 0.04f);
            c.comboLength = Math.Min(4, b.comboLength + (step >= 2 ? 1 : 0));
            return c;
        }

        /// <summary>Whatever your gear, buffs and upgrades add to your hitting and your toughness, they have too, and a little more each step.</summary>
        public static List<Modifier> officerMods(int heat, Stats you, bool manhunt)
        {
            int step = heatStep(heat, manhunt);
            double yourHit = Math.Max(1, you.Derived("damageMult"));
            double yourShrug = Math.Max(1, 1 / Math.Max(0.05, you.Derived("damageTakenMult")));
            return new List<Modifier>
            {
                new Modifier { id = "force_dealt", source = "force", stat = "damageMult", mul = (float)(yourShrug * (1 + step * 0.06)) },
                new Modifier { id = "force_taken", source = "force", stat = "damageTakenMult", mul = (float)(1 / (yourHit * (1 + step * 0.06))) },
            };
        }

        /// <summary>What a manhunt stops you doing: getting away in a cab, a car or a train ("ride"), or waiting or sleeping it out ("rest"). Null: go on.</summary>
        public static string manhuntRefusal(bool manhunt, string what) => !manhunt ? null : what == "ride"
            ? "Every officer in Brack is looking for you. No cab, car or train will get you away: they’ll have you wherever you go."
            : "Not with every officer in Brack after you. They’ll be through the door before you shut your eyes.";

        public static Archetype CopyCard(Archetype a) => new Archetype
        {
            id = a.id, name = a.name, description = a.description, style = a.style, secondaryStyle = a.secondaryStyle, attributes = a.attributes?.Clone(), level = a.level,
            buttonBias = a.buttonBias, aggression = a.aggression, blockChance = a.blockChance, dodgeChance = a.dodgeChance, parryChance = a.parryChance, range = a.range,
            comboLength = a.comboLength, grabChance = a.grabChance, specialChance = a.specialChance, retreatsWhenTired = a.retreatsWhenTired, reactionFrames = a.reactionFrames,
            boss = a.boss, weapon = a.weapon, cashDrop = a.cashDrop, xp = a.xp, tell = a.tell,
        };
    }
}
