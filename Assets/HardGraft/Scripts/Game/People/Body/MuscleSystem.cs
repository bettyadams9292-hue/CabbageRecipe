using System;
using System.Collections.Generic;
using HardGraft.Game.Look;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People.Body
{
    /// <summary>
    /// The player's own muscles, kept in the save. They start at the build the fighter was made with, grow with the ranks
    /// bought at the gym, with every fight and with working a dog, and anything else that trains calls <see cref="Train"/>.
    /// </summary>
    public sealed class MuscleSystem : GameSystem
    {
        public static MuscleSystem Current { get; private set; }
        /// <summary>They've changed enough to see: draw the body again.</summary>
        public static event Action Changed;
        public Muscles Mine { get; private set; } = new Muscles();
        readonly Dictionary<string, int> ranks = new Dictionary<string, int>(); double day = -1, blows; float look; Muscles shown;

        public override string SaveKey => "muscles";
        static double Today => GameSession.Data.clock / (24 * 60.0);

        public override void Boot() { Current = this; if (day < 0) Start(); Show(); }
        public override void NewGame() { Start(); Show(); }
        void Start()
        {
            Mine = Muscles.From(Build()); ranks.Clear(); day = Today;
            // A save from before this was kept: the ranks already bought count, a few sessions to a rank, on different days.
            foreach (var u in GameSession.Data.upgrades) { Earn(u.Key, u.Value, true); ranks[u.Key] = u.Value; }
        }
        static double Build() { try { return GameSession.Character?.appearance is JObject a ? (double?)a["muscle"] ?? 0.4 : 0.4; } catch (Exception) { return 0.4; } }

        void Earn(string track, int n, bool past)
        {
            if (!Muscles.Tracks.TryGetValue(track, out var kinds)) return;
            for (int i = 0; i < n; i++) foreach (var k in kinds) for (int s = 0; s < 3; s++) Mine.Work(k, 1, past ? -1000 + i * 3 + s : day + s);
            // Work can't be dated later than now.
            foreach (var g in Muscles.Groups) if (n > 0 && Mine.last.ContainsKey(g)) { Mine.last[g] = day; Mine.today[g] = 0; }
        }

        /// <summary>The player has trained. kind: one of <see cref="Muscles.Uses"/>. amount: 1 is a full session done well.</summary>
        public static void Train(string kind, double amount) { if (Current == null) return; Current.Mine.Work(kind, amount, Today); Current.Show(); }

        public override void OnSim(SimEvent e) { if ((e.Type == "hit:landed" || e.Type == "hit:blocked") && Ctx.Player != null && e.Fighter == Ctx.Player) blows++; }

        public override void Tick(float dt)
        {
            if ((look -= dt) > 0) return; look = 2;
            double now = Today; if (now > day) { Mine.Pass(day, now); day = now; }
            if (blows >= 10) { Mine.Work("fight", blows / 120, now); blows = 0; }
            foreach (var u in GameSession.Data.upgrades) { ranks.TryGetValue(u.Key, out var had); if (u.Value != had) { if (u.Value > had) Earn(u.Key, u.Value - had, false); ranks[u.Key] = u.Value; } }
            Show();
        }

        void Show()
        {
            bool any = shown == null; if (!any) foreach (var g in Muscles.Groups) any |= Math.Abs(shown[g] - Mine[g]) > 0.01;
            if (!any) return; shown = new Muscles(); foreach (var g in Muscles.Groups) shown.size[g] = Mine[g]; Changed?.Invoke();
        }

        public override JToken Save() { var j = JObject.FromObject(Mine); j["day"] = day; j["ranks"] = JObject.FromObject(ranks); return j; }
        public override void Load(JToken saved)
        {
            if (!(saved is JObject j)) return;
            var m = new Muscles();
            void Read(string k, Dictionary<string, double> into, double max) { if (j[k] is JObject o) foreach (var g in Muscles.Groups) if (o[g] != null && (o[g].Type == JTokenType.Float || o[g].Type == JTokenType.Integer)) { double v = (double)o[g]; if (!double.IsNaN(v) && !double.IsInfinity(v)) into[g] = Math.Min(max, k == "last" ? v : Math.Max(0, v)); } }
            Read("size", m.size, 1); Read("best", m.best, 1); Read("last", m.last, 1e9); Read("today", m.today, 100); Mine = m;
            day = (double?)j["day"] ?? Today; ranks.Clear(); if (j["ranks"] is JObject r) foreach (var p in r.Properties()) if (p.Value.Type == JTokenType.Integer) ranks[p.Name] = (int)p.Value; Show();
        }
    }
}
