using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Bosses
{
    /// <summary>
    /// What happens once a boss is down for the first time (WorldEventsController boss:defeated): a couple of seconds on,
    /// the result card, with what you got, what that opened and what's still in the way of what it didn't.
    /// </summary>
    public sealed class BossStory : GameSystem
    {
        const float WAIT = 2.6f;
        readonly HashSet<string> beaten = new HashSet<string>();
        BossDef won;
        float showAt;
        string district;

        // After the save's flags are in, whichever way the game started.
        public override int Order => 50;
        public override void Boot() => Remember();
        public override void NewGame() => Remember();
        public override string SaveKey => "bossStory";
        public override void Load(JToken saved) => Remember();

        void Remember()
        {
            won = null;
            beaten.Clear();
            foreach (var b in GameData.Combat.Bosses.Values) if (GameSession.Has("claimed:boss:" + b.id)) beaten.Add(b.id);
        }

        public override void Tick(float dt)
        {
            if (won == null)
            {
                foreach (var b in GameData.Combat.Bosses.Values)
                {
                    if (beaten.Contains(b.id) || !GameSession.Has("claimed:boss:" + b.id)) continue;
                    beaten.Add(b.id);
                    won = b;
                    district = GameSession.District;
                    showAt = Time.time + WAIT;
                }
                return;
            }
            // Not over the top of something else, or while you're still at it.
            if (Time.time < showAt || Ctx.hud == null || Ctx.hud.ScreenOpen || GameSession.Locked || Ctx.Player == null || Ctx.Player.IsKO) return;
            var card = Card(won, district);
            won = null;
            Ctx.hud.ShowOutcome(card);
        }

        public Outcome Card(BossDef b, string where)
        {
            var o = new Outcome { tone = "win", kicker = b.title + " beaten on " + where, title = b.name + " is done", lead = "“" + b.defeat + "”" };
            if (b.reward != null)
            {
                o.rows.Add(("Purse", "+£" + ((int)b.reward.cash).ToString("N0") + " in your pocket", "gain"));
                o.rows.Add(("Experience", "+" + ((int)b.reward.xp).ToString("N0") + " XP, level " + GameSession.Level, "gain"));
            }
            var drops = (b.drops ?? new string[0]).Select(ItemData.Get).Where(d => d != null).ToList();
            if (drops.Count > 0) o.rows.Add(("Took", string.Join(", ", drops.Select(d => d.name)), "gain"));
            var got = new HashSet<string>(drops.Where(d => !string.IsNullOrEmpty(d.questFlag)).Select(d => d.questFlag)) { b.flag };
            Ways(o, got);
            var notes = new List<string>();
            if (b.flag == "boss_dunc") notes.Add("Dunc’s phone has one contact: THE BOSS. That’s Micky W, and nobody gets near him till everyone else is out of the way.");
            if (b.flag == "boss_final") notes.Add("That’s the lot. The whole town is yours.");
            notes.Add("Bank the cash at home or a branch: what’s in your pocket can be taken.");
            o.note = string.Join(" ", notes);
            o.actions.Add(("Stay and explore", null, () => { }));
            o.actions.Add(("Head home", "Bank your cash, train up, save", () => { Ctx.areas.Arrive("home", "start", true); GameSession.Save(); }));
            return o;
        }

        /// <summary>The roads that wanted this: open now, or what they still want.</summary>
        static void Ways(Outcome o, HashSet<string> got)
        {
            if (LevelData.SeamLocks == null) return;
            foreach (var kv in LevelData.SeamLocks)
            {
                if (!(kv.Value is JObject way)) continue;
                var wants = new List<string>();
                if (way["requires"] != null) wants.Add((string)way["requires"]);
                if (way["requiresAll"] is JArray all) wants.AddRange(all.Select(t => (string)t));
                if (!wants.Any(got.Contains)) continue;
                string name = LevelData.Get(kv.Key)?.name ?? kv.Key;
                var still = wants.Where(f => !GameSession.Has(f)).ToList();
                if (still.Count == 0) o.rows.Add(("Unlocked", "The way to " + name, "gain"));
                else o.rows.Add((name + " still needs", string.Join(", ", still.Select(Need)), null));
            }
        }

        static string Need(string flag)
        {
            foreach (var b in GameData.Combat.Bosses.Values)
            {
                if (b.flag == flag) return b.name;
                // A key or a pass: whoever is carrying it.
                if (b.drops != null && b.drops.Any(d => ItemData.Get(d)?.questFlag == flag)) return b.name;
            }
            return flag.Replace("has_", "").Replace('_', ' ');
        }
    }
}
