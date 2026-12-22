using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
#if !HEADLESS
using UnityEngine;
#endif

namespace HardGraft.Game.People
{
    /// <summary>
    /// The people systems' constants, read from Resources/Data/people.json (Tools/Export/exportPeople.mts): one object
    /// per web module, under the names the TypeScript exports them by. Nothing here is typed in by hand.
    /// </summary>
    public static class PeopleData
    {
        static JObject root;
        public static JObject Root
        {
            get
            {
                if (root != null) return root;
#if HEADLESS
                return root = new JObject();
#else
                var t = Resources.Load<TextAsset>("Data/people");
                if (t == null) { Debug.LogError("[people] Resources/Data/people.json missing: run Tools/Export/exportPeople.mts"); return root = new JObject(); }
                return root = JObject.Parse(t.text);
#endif
            }
        }

        /// <summary>For the parity check, outside Unity.</summary>
        public static void LoadText(string json) => root = JObject.Parse(json);

        public static JToken Get(string module, string name) => Root[module]?[name];
        public static double Num(string module, string name) => Get(module, name)?.Value<double>() ?? 0;
        public static int Int(string module, string name) => (int)Num(module, name);
        public static string[] Strings(string module, string name) => (Get(module, name) as JArray)?.Select(x => (string)x).ToArray() ?? Array.Empty<string>();

        /// <summary>realty/catalogue.ts hash01 (FNV-1a then a murmur finish), code unit for code unit.</summary>
        public static double hash01(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return h / 4294967296.0;
            }
        }

        /// <summary>Math.round.</summary>
        public static int Round(double v) => (int)Math.Floor(v + 0.5);
        /// <summary>A number as JavaScript prints it in a string.</summary>
        public static string Js(double v) => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>lines[floor(roll × n) % n].</summary>
        public static string Pick(IReadOnlyList<string> lines, double roll) => lines[(int)Math.Floor(roll * lines.Count) % lines.Count];

        static HashSet<string> rough;
        public static bool RoughDistrict(string d) => (rough ??= new HashSet<string>(Strings("misc", "ROUGH_DISTRICTS"))).Contains(d);
    }

    /// <summary>world/streetFolk.ts: who's who on the street.</summary>
    public static class StreetFolk
    {
        const string M = "streetFolk";
        public static JToken folkMix(string district) => PeopleData.Get(M, PeopleData.RoughDistrict(district) ? "MIX_ROUGH" : "MIX_TOWN");

        /// <summary>Their kind from a roll in [0, 1).</summary>
        public static string folkKind(string district, double roll)
        {
            var m = folkMix(district);
            double addict = (double)m["addict"], rough = (double)m["rough"], decent = (double)m["decent"];
            if (roll < addict) return "addict";
            if (roll < addict + rough) return "rough";
            if (roll < addict + rough + decent) return "decent";
            return "ordinary";
        }

        public static (double lo, double hi) STROLL(string kind) { var a = PeopleData.Get(M, "STROLL")[kind]; return ((double)a[0], (double)a[1]); }
        public static readonly double ADDICT_NOTICE = PeopleData.Num(M, "ADDICT_NOTICE"), ADDICT_ASK_EVERY = PeopleData.Num(M, "ADDICT_ASK_EVERY"), ADDICT_GIVE_UP = PeopleData.Num(M, "ADDICT_GIVE_UP");
        public static readonly double ADDICT_PRICE_SHARE = PeopleData.Num(M, "ADDICT_PRICE_SHARE");
        public static readonly int GIFT_STREET_HEAT = PeopleData.Int(M, "GIFT_STREET_HEAT"), ADDICT_WALLET_MAX = PeopleData.Int(M, "ADDICT_WALLET_MAX");
        public static readonly int[] ADDICT_GIFTS = PeopleData.Get(M, "ADDICT_GIFTS").ToObject<int[]>();
        public static string[] Lines(string name) => PeopleData.Strings(M, name);

        /// <summary>A rough lad is likelier to fight than hand anything over; an addict hasn't the fight in them.</summary>
        public static double resistShift(string kind) => kind == "rough" ? 0.25 : kind == "addict" ? -0.2 : kind == "decent" ? -0.05 : 0;
    }
}
