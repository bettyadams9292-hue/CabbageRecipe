using System;
using System.Linq;
using HardGraft.Game.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// What the people about need from the rest of the game, in one place, and the hooks the gameplay systems hang on
    /// them (mugging, selling to someone after gear). A hook nobody has set simply isn't offered.
    /// </summary>
    public static class PeopleGlue
    {
        public const int KNOWN_FACE_HEAT = Heat.KNOWN_FACE_HEAT;

        /// <summary>Set by gameplay: mug this passer-by. Unset, "Mug" is never offered.</summary>
        public static Action<Pedestrians, Ped> Mug;
        /// <summary>Set by gameplay: what someone after gear would buy off you (drug id, its name on the street, price), or null.</summary>
        public static Func<(string drug, string name, int price)?> AddictOffer;
        /// <summary>Set by gameplay: the sale itself (drug, how many, price, where).</summary>
        public static Action<string, int, int, Vector3> SellDeal;
        /// <summary>Set by gameplay: your name moved here by this much (Game.ts repMoved). Unset, the number is just added.</summary>
        public static Action<double> RepMoved;
        /// <summary>Set by gameplay: you're in a duel, or on a bike or in a car.</summary>
        public static Func<bool> InDuel, Riding;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Mug = null; AddictOffer = null; SellDeal = null; RepMoved = null; InDuel = null; Riding = null; }

        public static bool Busy => (InDuel != null && InDuel()) || (Riding != null && Riding());
        public static string PlayerName => GameSession.Character?.name ?? "You";

        /// <summary>save.tutorial.essentialDone: until then everyone about is ordinary. True when no tutorial has said otherwise.</summary>
        public static bool EssentialDone
        {
            get
            {
                JToken t = null;
                if (GameSession.Data.extra != null && GameSession.Data.extra.TryGetValue("tutorial", out var v)) t = v;
                var d = (t as JObject)?["essentialDone"];
                return d == null || d.Type != JTokenType.Boolean || (bool)d;
            }
        }

        static string[] male, female;
        public static string[] GruntNames(bool f)
        {
            male ??= Names("male");
            female ??= Names("female");
            return f ? female : male;
        }
        static string[] Names(string k) => PeopleData.Get("misc", "GRUNT_NAMES")[k].Select(x => (string)x).ToArray();

        public static void AddRep(double n) { if (RepMoved != null) RepMoved(n); else Reputation.addRep(n); }
    }
}
