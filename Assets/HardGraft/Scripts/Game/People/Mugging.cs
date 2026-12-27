using HardGraft.Game.Core;
using HardGraft.Game.Crime;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// world/Mugging.ts: who you can mug, what they hand over or fight for, who saw it, have-a-go heroes, the 999 call,
    /// The odds, the heat and the police are gameplay's (Crime: MugRules, CrimeSystem).
    /// </summary>
    public sealed class Mugging
    {

        /// <summary>What a passer-by is seen wearing that's worth anything.</summary>
        public static List<string> valuablesOf(IReadOnlyList<string> accessories, string chainColour)
        {
            var o = new List<string>();
            if (accessories.Contains("chain")) o.Add(chainColour == "gold" ? "chain_gold" : "chain_silver");
            if (accessories.Contains("watch")) o.Add("watch_basic");
            if (accessories.Contains("ring")) o.Add("ring_signet");
            if (accessories.Contains("earring")) o.Add("earring_silver");
            return o;
        }

        static double Value(string id) => Areas.ItemData.Get(id)?.value ?? 0;

        // ---------------------------------------------------------------- on the street
        readonly Pedestrians w;
        public Mugging(Pedestrians w) { this.w = w; }
        GameContext Ctx => w.Ctx;

        /// <summary>A passer-by who fought back (or stepped in): what they had on them, dropped when you put them down.</summary>
        sealed class Fighting { public Ped ped; public List<string> items; public int cash; public int koAt = -1; public Archetype arch; }
        readonly List<Fighting> fighting = new List<Fighting>();

        static readonly string[]
            MALE_FIGHT = { "You what? Come on then!", "Try it, pal.", "Not a chance. Come on!", "You picked the wrong one." },
            FEMALE_FIGHT = { "Get your hands off me!", "Try it. Go on.", "Not a chance!" },
            HANDED = { "Alright! Take it, take it!", "Don’t hurt me, here!", "Have it! Just have it!", "Fine! It’s yours!" },
            HERO = { "Oi! Leave them alone!", "Pick on someone your own size!", "Not on my street, pal.", "Right, you. Come here." };

        /// <summary>
        /// Mug a passer-by. They either hand it all over and leg it (dropped at their feet, stolen), or square up and
        /// fight for it, and you get it off them when they're down. Either way it's heat, and everyone about sees it.
        /// </summary>
        public (bool resisted, List<string> items, int cash)? mug(Ped c)
        {
            var crime = GameSystems.Get<CrimeSystem>();
            if (crime == null || !w.civilians.Contains(c) || c.mugged) return null;
            var rng = w.Dice;
            var me = Ctx.PlayerPos;
            bool male = !c.look.Female;
            int streak = crime.P.mugStreak();
            var (items, cash) = MugRules.mugHaul(() => rng.Next(), valuablesOf(c.look.accessories, c.look.chainColour), streak);
            // Somebody at work has what their work gives them: the post, a parcel, somebody's tea (Lives/Haul).
            var haul = c.brain.kind == "addict" ? null : Haul.Of(c.job, c.who, () => rng.Next()); if (haul != null) { items = haul.items; cash = haul.cash; }
            cash = PeopleData.Round(cash * w.mugCashMult);
            // An addict's got nothing worth having.
            if (c.brain.kind == "addict") { items = new List<string>(); cash = Math.Min(cash, StreetFolk.ADDICT_WALLET_MAX); }
            crime.P.noteMugging();
            // What they're seen wearing makes them likelier to fight, whatever they'd actually hand over.
            double worth = valuablesOf(c.look.accessories, c.look.chainColour).Sum(Value) + cash;
            bool resisted = rng.Next() < Math.Max(0.05, Math.Min(0.9, MugRules.mugResistChance(c.brain.temper, male, worth, GameSession.Level) + StreetFolk.resistShift(c.brain.kind) + (haul?.fight ?? 0) + (c.who != null ? (c.who.brave - 0.45) * 0.4 : 0)));
            c.mugged = true;
            // Who saw it (before they scatter): each one is someone who'll describe you.
            var witnesses = w.civilians.Where(o => o != c && Vector3.Distance(o.at, c.at) < 9).ToList();
            var h = crime.Mugged(witnesses.Count, streak, out int heat, out bool newlyKnown);
            PeopleGlue.AddRep(Reputation.REP["mug"] + (haul?.rep ?? 0));
            if (haul != null && (haul.heat != 0 || haul.street != 0)) { h = crime.P.addHeatOf(new HeatChange { police = haul.heat, street = haul.street }); heat += haul.heat; }
            Remember(c, haul);
            string Line(string[] l) => l[(int)Math.Floor(rng.Next() * l.Length)];
            var at = c.at;
            if (resisted)
            {
                var a = squareUp(crime, c, c.brain.temper == "steady" && male ? "brawler" : "thug", items, cash);
                Ctx.hud?.Speech(a, "", (haul?.stand != null ? Talk.Say(haul.stand, rng.Next()) : null) ?? Line(male ? MALE_FIGHT : FEMALE_FIGHT));
            }
            else
            {
                // Handed over: dropped at their feet, and they're off.
                var to = at - me;
                to.y = 0;
                to = to.sqrMagnitude > 0.001f ? to.normalized : Vector3.forward;
                var side = Vector3.Cross(Vector3.up, to);
                for (int k = 0; k < items.Count; k++) Ctx.areas.LeaveItem(Stolen(items[k]), at - to * 0.35f + side * ((k - items.Count / 2f) * 0.3f));
                Ctx.areas.LeaveCash(cash, at - to * 0.2f);
                c.brain.bolt(c.way.Local(me).x, w.frame);
                w.Say(c, (haul?.give != null ? Talk.Say(haul.give, rng.Next()) : null) ?? Line(HANDED));
            }
            // A have-a-go hero: someone steady and close by won't just stand and watch.
            var hero = witnesses.FirstOrDefault(o => o.brain.temper == "steady" && !o.look.Female && !o.mugged && Vector3.Distance(o.at, me) < 7);
            string stepped = null;
            if (hero != null && rng.Next() < MugRules.heroChance(h.street))
            {
                hero.mugged = true;
                var a = squareUp(crime, hero, "brawler", new List<string>(), PeopleData.Round(5 + rng.Next() * 20));
                stepped = hero.f.name;
                Ctx.hud?.Speech(a, "", Line(HERO));
            }
            // The police saw it themselves: nobody needs to ring anybody.
            bool caught = w.CaughtInTheAct(at);
            // Someone rings the police.
            int? police = caught ? null : crime.RingPolice(witnesses.Count, h, rng.Next, w.Patrolled ? PeopleData.Num("events", "PATROL_CALL") : 0, PeopleData.Int("events", "PATROL_SECONDS"));
            w.ReactAll(at, 9);

            // WorldEventsController 'mug'.
            string saw = witnesses.Count > 0 ? " " + witnesses.Count + " saw it." : " Nobody saw.";
            if (resisted) GameSession.Toast((haul?.note ?? "Mugging") + ": they’re having none of it. Put them down and it’s yours." + saw + " Heat +" + heat + ".", "warn");
            else
            {
                var what = items.Select(id => Areas.ItemData.Name(id).ToLowerInvariant()).ToList();
                GameSession.Toast((haul?.note ?? "Mugging") + ": £" + cash + (what.Count > 0 ? ", " + string.Join(", ", what) : "") + " on the floor, hot." + saw + " Heat +" + heat + ".", "item");
            }
            if (stepped != null) GameSession.Toast("Have-a-go hero: " + stepped + "’s stepping in.", "warn");
            if (police != null) GameSession.Toast("999: someone’s rung the police. About " + police + "s: get gone or get ready.", "warn");
            if (newlyKnown) GameSession.Toast("Known face: people round here have started to recognise you. They’ll cross the road.", "warn");
            return (resisted, items, cash);
        }

        /// <summary>They won't forget it, and nor will whoever sends them out to work.</summary>
        void Remember(Ped c, Haul haul)
        {
            var folk = Townsfolk.Now; if (folk == null || c.who == null) return; var d = folk.With(c.who, true); d.robbed++; d.trust = Math.Max(-100, Math.Min(d.trust, 0) - 60); d.day = Townsfolk.Today; d.offUntil = Townsfolk.Today + (haul?.off ?? (c.who.brave < 0.3 ? 2 : 0));
            if (c.who.mate != null) folk.Think(c.who.mate, -20); if (c.job == "post") { folk.lastRobbedPost = GameSession.Area; folk.postDay = Townsfolk.Today; }
        }
        /// <summary>They've started on you: pushed about once too often, or they know you from last time. Putting them down's on them.</summary>
        public void Square(Ped c)
        {
            var crime = GameSystems.Get<CrimeSystem>(); if (crime == null || !w.civilians.Contains(c)) return; c.mugged = true; var at = c.at; squareUp(crime, c, c.brain.temper == "steady" && !c.look.Female ? "brawler" : "thug", new List<string>(), PeopleData.Round(3 + w.Dice.Next() * 15), true);
            GameSession.Toast(c.f.name + " wants to have it out with you.", "warn"); w.ReactAll(at, 9);
        }

        static ItemStack Stolen(string id) { var s = GameSession.NewStack(id); s.stolen = true; return s; }

        /// <summary>A passer-by off the street and into a fight: at full speed, with a name (World.turnHostile).</summary>
        FightWorld.Actor squareUp(CrimeSystem crime, Ped c, string arch, List<string> items, int cash, bool started = false)
        {
            w.Drop(w.civilians.IndexOf(c));
            var f = c.f;
            f.background = false; f.running = false; f.ambientPose = null; f.activity = null; f.yawOverride = null;
            f.state = "idle"; f.vel = default;
            f.vitals.Reset();
            var a = new FightWorld.Actor { fighter = f, human = c.view };
            Ctx.world.Sim.Add(f);
            Ctx.world.Actors.Add(a);
            // Counted as a shopkeeper is: the area clears them away and leaves no loot of its own.
            crime.TurnHostile(f, arch);
            if (!started) crime.FoughtBack(f);
            fighting.Add(new Fighting { ped = c, items = items, cash = cash, arch = a.archetype });
            return a;
        }

        /// <summary>World.cleanUpKOs for them: after a moment what they fought for is on the floor, hot. (The area takes them away.)</summary>
        internal void Tick()
        {
            for (int i = fighting.Count - 1; i >= 0; i--)
            {
                var m = fighting[i];
                var f = m.ped.f;
                if (!Ctx.world.Sim.fighters.Contains(f) && m.koAt < 0) { fighting.RemoveAt(i); continue; }
                if (!f.IsKO) continue;
                if (m.koAt < 0) m.koAt = Ctx.world.Sim.frame;
                if (Ctx.world.Sim.frame - m.koAt < 140) continue;
                var at = GameData.ToUnity(f.pos);
                at.y = 0;
                for (int k = 0; k < m.items.Count; k++) Ctx.areas.LeaveItem(Stolen(m.items[k]), at + new Vector3((k - m.items.Count / 2f) * 0.35f, 0, 0.15f * (k % 2)));
                Ctx.areas.LeaveCash(m.cash, at + new Vector3(0, 0, -0.15f));
                if (m.arch != null && m.arch.xp > 0) Ctx.areas.PayPlayer(0, Mathf.RoundToInt(m.arch.xp));
                fighting.RemoveAt(i);
            }
        }
    }
}
