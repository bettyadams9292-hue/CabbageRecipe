using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Money
{
    /// <summary>
    /// The web game's shop, bank, jewellery, barber, tattoo, casino, property and home tables, exported by
    /// Tools/Export/exportMoney.mts to Resources/Data/money.json. Nothing here is typed by hand.
    /// </summary>
    public static class MoneyData
    {
        static JObject root;
        public static JObject Root
        {
            get
            {
                if (root != null) return root;
                var t = Resources.Load<TextAsset>("Data/money");
                if (t == null) { Debug.LogError("[money] Resources/Data/money.json missing: run Tools/Export/exportMoney.mts"); return root = new JObject(); }
                return root = JObject.Parse(t.text);
            }
        }

        public static JToken At(string path)
        {
            JToken t = Root;
            foreach (var p in path.Split('/')) { t = t?[p]; if (t == null) return null; }
            return t;
        }
        /// <summary>What items.ts holds of an item beyond ItemData: wear, use, stats, store, tier.</summary>
        public static JToken Item(string id) => Root["itemInfo"]?[id];
        public static string Label(string id) => (string)Root["labels"]?[id] ?? id;

        static readonly CultureInfo Gb = CultureInfo.InvariantCulture;
        /// <summary>toLocaleString('en-GB').</summary>
        public static string N(double v) => v.ToString("#,##0.###", Gb);
        /// <summary>`£${n.toLocaleString('en-GB')}`.</summary>
        public static string Gbp(double v) => "£" + N(v);
        /// <summary>A number as JavaScript prints it in a template.</summary>
        public static string Js(double v) => v.ToString("R", Gb);
        public static int Round(double v) => (int)System.Math.Floor(v + 0.5);
        public static string[] Strings(JToken t) => t == null ? new string[0] : t.ToObject<string[]>();
        public static int[] Ints(JToken t) => t == null ? new int[0] : t.ToObject<int[]>();
    }

    /// <summary>What a rule says back: done, or why not (PurchaseResult).</summary>
    public struct Result
    {
        public bool ok;
        public string reason, where, uid;
        public int amount, fee, minutes;
        public static Result Ok(int amount = 0) => new Result { ok = true, amount = amount };
        public static Result No(string why) => new Result { reason = why };
    }
}
