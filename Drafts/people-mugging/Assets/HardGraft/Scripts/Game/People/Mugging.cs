using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// world/Mugging.ts: who you can mug, what they hand over or fight for, who saw it, have-a-go heroes, the 999 call,
    /// and the odds behind all of it.
    /// </summary>
    public sealed class Mugging
    {

        /// <summary>The chance someone rings the police.</summary>
        public static double policeCallChance(int witnesses, double street, double police) =>
            police >= PeopleGlue.ARREST_HEAT ? 1 : Math.Min(0.9, (witnesses > 0 ? 0.12 + witnesses * 0.14 : 0.04) + street / 250);

        /// <summary>Someone steady on the street stepping in to help.</summary>
        public static double heroChance(double street) => Math.Min(0.65, 0.3 + street / 250);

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

        static double Value(string id) => ItemDataValue(id);
        static double ItemDataValue(string id) => Areas.ItemData.Get(id)?.value ?? 0;

        /// <summary>What you actually get off someone: a roll for each pocket, less on a street that's just been worked.</summary>
        public static (List<string> items, int cash) mugHaul(Func<double> next, IReadOnlyList<string> accessories, string chainColour, int streak)
        {
            double fall = 1 / (1 + 0.6 * streak);
            var items = new List<string>();
            if (next() < Math.Min(0.75, 0.12 + 0.18 * streak)) return (items, next() < 0.5 ? PeopleData.Round(1 + next() * 3) : 0);
            int cash = next() < 0.8 ? PeopleData.Round((3 + next() * 22) * fall) : 0;
            if (next() < 0.25 * fall) items.Add("phone_cheap");
            var worn = valuablesOf(accessories, chainColour).OrderBy(Value).FirstOrDefault();
            if (worn != null && next() < (worn == "chain_gold" || worn == "ring_signet" ? 0.05 : 0.12) * fall) items.Add(worn);
            return (items, cash);
        }

        /// <summary>Whether someone you're mugging fights for it, 0–1.</summary>
        public static double mugResistChance(string temper, bool male, double worth, int level)
        {
            double b = temper == "nervy" ? 0.12 : temper == "nosy" ? 0.38 : 0.6;
            double v = b + (male ? 0.1 : -0.12) + Math.Min(0.15, worth / 1200) - Math.Min(0.2, Math.Max(0, level - 3) * 0.02);
            return Math.Max(0.05, Math.Min(0.85, v));
        }

        // ---------------------------------------------------------------- on the street
        readonly Pedestrians w;
        public Mugging(Pedestrians w) { this.w = w; }
        GameContext Ctx => w.Ctx;

        /// <summary>A passer-by who fought back (or stepped in): what they had on them, dropped when you put them down.</summary>
        sealed class Fighting { public Ped ped; public List<string> items; public int cash; public float koTime = -1; public bool assaulted; public Archetype arch; }
        readonly List<Fighting> fighting = new List<Fighting>();

        /// <summary>Someone close enough to mug: only people walking about or stood, not anyone already running.</summary>
        public Ped findMuggable(Vector3 me)
        {
            Ped best = null;
            float bd = 1.05f;
            foreach (var c in w.civilians)
            {
                if (c.mugged || c.brain.activity == "flee" || c.crossTo != null) continue;
                float d = Vector3.Distance(c.at, me);
                if (d >= bd || Physics.Linecast(me + Vector3.up, c.at + Vector3.up, Ctx.world.solid, QueryTriggerInteraction.Ignore)) continue;
                best = c;
                bd = d;
            }
            return best;
        }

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
            if (!w.civilians.Contains(c) || c.mugged) return null;
            var rng = w.Dice;
            var me = Ctx.PlayerPos;
            bool male = !c.look.Female;
            int streak = PeopleGlue.MugStreak();
            var (items, cash) = mugHaul(() => rng.Next(), c.look.accessories, c.look.chainColour, streak);
            cash = PeopleData.Round(cash * w.mugCashMult);
            // An addict's got nothing worth having.
            if (c.brain.kind == "addict") { items = new List<string>(); cash = Math.Min(cash, StreetFolk.ADDICT_WALLET_MAX); }
            PeopleGlue.NoteMugging();
            // What they're seen wearing makes them likelier to fight, whatever they'd actually hand over.
            double worth = valuablesOf(c.look.accessories, c.look.chainColour).Sum(Value) + cash;
            bool resisted = rng.Next() < Math.Max(0.05, Math.Min(0.9, mugResistChance(c.brain.temper, male, worth, GameSession.Level) + StreetFolk.resistShift(c.brain.kind)));
            c.mugged = true;
            // Who saw it (before they scatter): each one is someone who'll describe you.
            var witnesses = w.civilians.Where(o => o != c && Vector3.Distance(o.at, c.at) < 9).ToList();
            bool wasKnown = PeopleGlue.HeatIn().street >= PeopleGlue.KNOWN_FACE_HEAT;
            // A street that's just been worked notices quicker: each mugging here in a while adds half again.
            double again = 1 + 0.5 * streak;
            var mugHeat = Heat.HEAT["mug"];
            var seen = Heat.HEAT["witness"];
            int heat = PeopleData.Round((mugHeat.police + witnesses.Count * seen.police) * again);
            var h = PeopleGlue.AddHeatOf(heat, PeopleData.Round((mugHeat.street + witnesses.Count * seen.street) * again), 0);
            PeopleGlue.LogCrime("mugging");
            Reputation.addRep(Reputation.REP["mug"]);
            string Line(string[] l) => l[(int)Math.Floor(rng.Next() * l.Length)];
            var at = c.at;
            if (resisted)
            {
                var a = squareUp(c, c.brain.temper == "steady" && male ? "brawler" : "thug", items, cash);
                PeopleGlue.Speech(Ctx, a, "", Line(male ? MALE_FIGHT : FEMALE_FIGHT));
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
                w.Say(c, Line(HANDED));
            }
            // A have-a-go hero: someone steady and close by won't just stand and watch.
            var hero = witnesses.FirstOrDefault(o => o.brain.temper == "steady" && !o.look.Female && !o.mugged && Vector3.Distance(o.at, me) < 7);
            string stepped = null;
            if (hero != null && rng.Next() < heroChance(h.street))
            {
                hero.mugged = true;
                var a = squareUp(hero, "brawler", new List<string>(), PeopleData.Round(5 + rng.Next() * 20));
                stepped = hero.f.name;
                PeopleGlue.Speech(Ctx, a, "", Line(HERO));
            }
            // Someone rings the police.
            int? police = null;
            if (!PeopleGlue.PoliceDue && rng.Next() < Math.Min(1, policeCallChance(witnesses.Count, h.street, h.police) + (w.footPatrol ? PeopleData.Num("events", "PATROL_CALL") : 0)))
            {
                bool wanted = h.police >= PeopleGlue.ARREST_HEAT;
                police = w.footPatrol ? PeopleData.Int("events", "PATROL_SECONDS") : PeopleData.Round(wanted ? 12 : 20 + rng.Next() * 15);
                PeopleGlue.CallPolice?.Invoke(police.Value, wanted ? 3 : 2);
            }
            w.ReactAll(at, 9);

            // WorldEventsController 'mug'.
            string saw = witnesses.Count > 0 ? " " + witnesses.Count + " saw it." : " Nobody saw.";
            if (resisted) GameSession.Toast("Mugging: they’re having none of it. Put them down and it’s yours." + saw + " Heat +" + heat + ".", "warn");
            else
            {
                var what = items.Select(id => Areas.ItemData.Name(id).ToLowerInvariant()).ToList();
                GameSession.Toast("Mugging: £" + cash + (what.Count > 0 ? ", " + string.Join(", ", what) : "") + " on the floor, hot." + saw + " Heat +" + heat + ".", "item");
            }
            if (stepped != null) GameSession.Toast("Have-a-go hero: " + stepped + "’s stepping in.", "warn");
            if (police != null && PeopleGlue.CallPolice != null) GameSession.Toast("999: someone’s rung the police. About " + police + "s: get gone or get ready.", "warn");
            if (!wasKnown && h.street >= PeopleGlue.KNOWN_FACE_HEAT) GameSession.Toast("Known face: people round here have started to recognise you. They’ll cross the road.", "warn");
            return (resisted, items, cash);
        }

        static ItemStack Stolen(string id) { var s = GameSession.NewStack(id); s.stolen = true; return s; }

        /// <summary>A passer-by off the street and into a fight: at full speed, with a name (World.turnHostile).</summary>
        FightWorld.Actor squareUp(Ped c, string arch, List<string> items, int cash)
        {
            w.Drop(w.civilians.IndexOf(c));
            var a = PeopleGlue.TurnHostile(Ctx, c.f, c.view, arch, c.at);
            fighting.Add(new Fighting { ped = c, items = items, cash = cash, arch = a.archetype });
            return a;
        }

        /// <summary>World's fighter:ko: putting down someone only defending themselves is assault.</summary>
        internal void KnockedOut(Fighter f)
        {
            var m = fighting.FirstOrDefault(x => x.ped.f == f);
            if (m == null || m.koTime >= 0) return;
            m.koTime = Ctx.world.Sim.frame;
            GameSession.Stats.kos++;
            if (m.assaulted) return;
            m.assaulted = true;
            var a = Heat.HEAT["assault"];
            PeopleGlue.AddHeatOf(a.police, a.street, 0);
            PeopleGlue.LogCrime("assault");
            Reputation.addRep(Reputation.REP["assault"]);
            GameSession.Toast("Assault: " + f.name + " was only defending themselves. Heat +" + a.police + ".", "warn");
        }

        /// <summary>World.cleanUpKOs for them: after a moment what they fought for is on the floor, hot, and they're gone.</summary>
        internal void Tick()
        {
            for (int i = fighting.Count - 1; i >= 0; i--)
            {
                var m = fighting[i];
                if (m.ped.f.IsKO && m.koTime < 0) KnockedOut(m.ped.f);
                if (m.koTime < 0 || Ctx.world.Sim.frame - m.koTime < 150) continue;
                var at = GameData.ToUnity(m.ped.f.pos);
                at.y = 0;
                for (int k = 0; k < m.items.Count; k++) Ctx.areas.LeaveItem(Stolen(m.items[k]), at + new Vector3((k - m.items.Count / 2f) * 0.35f, 0, 0.15f * (k % 2)));
                Ctx.areas.LeaveCash(m.cash, at + new Vector3(0, 0, -0.15f));
                if (m.arch != null && m.arch.xp > 0) Ctx.areas.PayPlayer(0, Mathf.RoundToInt(m.arch.xp));
                Ctx.areas.TakeOut(m.ped.f);
                fighting.RemoveAt(i);
            }
        }

        /// <summary>You've left the street: they go with it.</summary>
        internal void Leave()
        {
            foreach (var m in fighting) Ctx.areas.TakeOut(m.ped.f);
            fighting.Clear();
        }
    }
}
