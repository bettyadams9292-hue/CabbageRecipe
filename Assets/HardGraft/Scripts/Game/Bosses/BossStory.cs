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
            Opened(o, b.flag);
            foreach (var d in drops) Opened(o, d.questFlag);
            var notes = new List<string>();
            if (b.flag == "boss_dunc") notes.Add("Dunc’s phone has one contact: THE BOSS. That’s Micky W, and nobody gets near him till everyone else is out of the way.");
            if (b.flag == "boss_final") notes.Add("That’s the lot. The whole town is yours.");
            notes.Add("Bank the cash at home or a branch: what’s in your pocket can be taken.");
            o.note = string.Join(" ", notes);
            o.actions.Add(("Stay and explore", null, () => { }));
            o.actions.Add(("Head home", "Bank your cash, train up, save", () => { Ctx.areas.Arrive("home", "start", true); GameSession.Save(); }));
            return o;
        }

        /// <summary>
        /// What beating them opens. The map's open from the start (AreaRuntime, the open map), so it's never a road: it's the
        /// shops' better stock, lessons, moves and who'll have you in, each by the flag it already waited for in the 2D game.
        /// </summary>
        static void Opened(Outcome o, string flag)
        {
            foreach (var what in Opens(flag)) o.rows.Add(("Unlocked", what, "gain"));
        }

        /// <summary>What a boss's flag (or a quest's) opens, in words: for the result card, and for checking that it does.</summary>
        public static List<string> Opens(string flag)
        {
            var l = new List<string>(); if (string.IsNullOrEmpty(flag)) return l;
            for (int t = 2; t <= 3; t++) if (Money.Shops.TierFlag(t) == flag) l.Add(Money.Shops.TierName(t) + " at JD Streets and H. Sterling");
            foreach (var s in ItemData.StyleLessons) if (s.requires == flag) l.Add(GameData.Combat.Style(s.style).name + " lessons" + (string.IsNullOrEmpty(s.teacher) ? "" : " from " + s.teacher));
            foreach (var m in ItemData.MoveUnlocks.Values) if (m.requires == flag) l.Add(m.name + " at the gym");
            foreach (var lv in LevelData.Levels.Values) foreach (var ex in lv.exits ?? new LevelData.Exit[0]) if (AreaRuntime.MembersOnly(ex) && ex.requires == flag) l.Add((LevelData.Get(ex.to)?.name ?? ex.label) + " will have you in");
            if ((string)LevelData.SeamLocks?["hq"]?["requires"] == flag) l.Add("Micky W will see you now");
            return l;
        }
    }
}
