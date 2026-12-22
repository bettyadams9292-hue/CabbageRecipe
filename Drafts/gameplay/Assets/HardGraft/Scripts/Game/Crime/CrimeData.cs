using System;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.Areas;
using HardGraft.Game.Money;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Crime
{
    /// <summary>
    /// The web game's police and crime numbers and tables, under their own names, as Tools/Export/exportCrime.mts wrote
    /// them to Resources/Data/crime.json (progress/heat.ts, cops.ts, policeForce.ts, record.ts, world/custody.ts,
    /// Bail.ts, robbery.ts, Mugging.ts). Nothing here is typed in by hand.
    /// </summary>
    public static class CrimeData
    {
        static JObject root;
        public static JObject Root
        {
            get
            {
                if (root != null) return root;
                var t = Resources.Load<TextAsset>("Data/crime");
                if (t == null) { Debug.LogError("[crime] Resources/Data/crime.json missing: run Tools/Export/exportCrime.mts"); return root = new JObject(); }
                return root = JObject.Parse(t.text);
            }
        }
        public static double N(string name) => Root[name].Value<double>();
        public static int I(string name) => Root[name].Value<int>();
        public static string S(string name) => Root[name].Value<string>();
        public static T Get<T>(string name) => Root[name].ToObject<T>();
    }

    /// <summary>The bits of JavaScript the rules lean on, so the numbers come out the same.</summary>
    public static class Js
    {
        /// <summary>Math.round(n / 5) * 5.</summary>
        public static int Round5(double n) => JS.Round(n / 5) * 5;
        /// <summary>cops.ts hash: FNV-1a over UTF-16 units.</summary>
        public static uint Hash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) h = (h ^ c) * 16777619u;
                return h;
            }
        }
        /// <summary>cops.ts unit: a whole number to [0, 1). The number is taken modulo 2^32 as JS's ^ does.</summary>
        public static double Unit(long n)
        {
            unchecked
            {
                int i = (int)n;
                return ((uint)(i ^ (int)((uint)i >> 15)) * 2246822507u) / 4294967296.0;
            }
        }
        /// <summary>realty/catalogue.ts hash01.</summary>
        public static double Hash01(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char c in s) { h ^= c; h *= 16777619; }
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return h / 4294967296.0;
            }
        }
        /// <summary>toLocaleString('en-GB').</summary>
        public static string Num(double n) => n.ToString("#,0.###", CultureInfo.InvariantCulture);
        /// <summary>A number as JavaScript writes it in a string.</summary>
        public static string Str(double n) => n.ToString("0.###############", CultureInfo.InvariantCulture);
        public static string Clock(double s) => (int)Math.Floor(s / 60) + ":" + ((int)Math.Floor(s % 60)).ToString("00");
    }

    /// <summary>
    /// What the crime systems need of the rest of the save (progress/Progress.ts spendable, pay, credit, giveItem,
    /// takeStolen, playTime). The parts other systems own are hooks: set them where those systems start.
    /// </summary>
    public static class CrimeHost
    {
        public static double PlayTime => GameSession.PlayTime;
        /// <summary>The crew you've taken on, and those out with you, by companion id (save.companions). Set by the crew system.</summary>
        public static Func<IReadOnlyList<string>> Recruited = () => Array.Empty<string>();
        public static Func<IReadOnlyList<string>> Following = () => Array.Empty<string>();
        /// <summary>Someone who's bailed you out stops coming out with you till they're paid.</summary>
        public static Action<string> StopFollowing = _ => { };

        /// <summary>Paying is the money system's (Money/Wallet.cs). cashOnly: only what's on you.</summary>
        public static bool CanAfford(double amount, bool cashOnly = false) => Wallet.CanAfford(amount, cashOnly);
        public static bool Pay(double amount, bool cashOnly = false) => Wallet.Pay(amount, cashOnly);
        public static void Credit(double amount) => Wallet.Credit(amount);
        /// <summary>Into the stash at home, however full (addStack with a cap of 999).</summary>
        public static void ToStorage(ItemStack s) => Wallet.AddStack(Wallet.S.storage, 999, s);

        public static double Value(string id) => ItemData.Get(id)?.value ?? 0;
        public static ItemStack NewStolen(string id, int qty = 1)
        {
            var st = GameSession.NewStack(id, qty);
            st.stolen = true;
            return st;
        }
        /// <summary>Give stolen (or contraband) goods. Returns what didn't fit.</summary>
        public static ItemStack GiveStolen(string id, int qty = 1) => ItemData.Get(id) == null ? null : GameSession.Pocket(NewStolen(id, qty));
        public static int SpaceForStolen(string id) => GameSession.SpaceFor(new ItemStack { uid = "", id = id, stolen = true });

        /// <summary>Everything stolen you're carrying, wearing or holding, taken off you (Progress.takeStolen).</summary>
        public static List<ItemStack> TakeStolen()
        {
            var o = GameSession.Inventory.FindAll(x => x.stolen);
            GameSession.Inventory.RemoveAll(x => x.stolen);
            foreach (var slot in new List<string>(GameSession.Worn.Keys))
                if (GameSession.Worn[slot] != null && GameSession.Worn[slot].stolen) { o.Add(GameSession.Worn[slot]); GameSession.Worn.Remove(slot); }
            if (GameSession.Held != null && GameSession.Held.stolen) { o.Add(GameSession.Held); DropHeld(); }
            GameSession.Notify();
            return o;
        }

        /// <summary>The weapon out of your hands (the save's and the fighter's: AreaRuntime keeps the two the same).</summary>
        public static void DropHeld()
        {
            GameSession.Held = null;
            var p = Hud.Current != null && Hud.Current.world != null ? Hud.Current.world.Player : null;
            if (p != null) p.weapon = null;
        }
    }
}
