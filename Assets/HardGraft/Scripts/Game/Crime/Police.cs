using HardGraft.Game.Core;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Crime
{
    /// <summary>
    /// The police on the street (world/Police.ts): who's on the way and when, Kerrigan's tip-off, the officers who turn up
    /// (the district's own, in turn, each with a name and bent or not), and a bung to the lead officer.
    /// </summary>
    public sealed class Police
    {
        /// <summary>
        /// The web game means officers to be built from <see cref="PoliceForce.scaledOfficer"/>, but the card never reaches
        /// them: World.policeWorld's spawnEnemy passes six arguments on and drops the seventh. As it runs, they fight on
        /// their plain card with officerMods on top. Kept as it runs; true gives the officers the rules describe.
        /// </summary>
        public static bool ScaledCards = false;
        /// <summary>How far off they come in on a street: 7 m is the edge of the web game's screen, this is out of sight here.</summary>
        const float ARRIVE = 16;

        public struct Due { public int at, count; }
        public Due? due;
        public bool spawned;
        public readonly List<Fighter> officers = new List<Fighter>();
        readonly Dictionary<Fighter, Cop> copOf = new Dictionary<Fighter, Cop>();
        /// <summary>Kerrigan's tip-off, waiting for the first frame to be told.</summary>
        public int tipoff;

        readonly CrimeSystem s;
        public Police(CrimeSystem s) { this.s = s; }

        /// <summary>A new place: nobody's here yet.</summary>
        public void Reset() { due = null; spawned = false; tipoff = 0; officers.Clear(); copOf.Clear(); }

        public void tellTipoff()
        {
            if (tipoff == 0) return;
            GameSession.Toast("Kerrigan: \"Plod are on their way to you. You’ve got about " + tipoff + " seconds.\" Get off the street.", "warn");
            tipoff = 0;
        }

        public IEnumerable<Fighter> standing() => officers.Where(f => !f.IsKO);
        public bool active => standing().Any();

        /// <summary>Their time's come. In a manhunt they don't stop: the next lot is always a few seconds away.</summary>
        public void update()
        {
            officers.RemoveAll(f => !s.Here(f));
            bool manhunt = s.P.manhunt;
            var you = s.Ctx.Player;
            if (manhunt && spawned && !you.IsKO && due == null)
            {
                int up = standing().Count();
                if (up < PoliceForce.MANHUNT_ON_SCENE) due = new Due { at = s.Frame + PoliceForce.MANHUNT_REINFORCE * K.SIM_HZ, count = PoliceForce.MANHUNT_ON_SCENE - up };
            }
            if (due == null || s.Frame < due.Value.at) return;
            // Outside a manhunt they come once a visit.
            if (spawned && !manhunt) return;
            bool more = spawned;
            spawned = true;
            int n = due.Value.count;
            due = null;
            // The district's own officers, in turn: you keep meeting the same faces.
            var district = GameSession.District;
            int first = GameSession.Trips * 2 + officers.Count;
            int heat = s.P.save.heat;
            var plain = GameData.Combat.Archetypes["police"];
            var card = ScaledCards ? PoliceForce.scaledOfficer(plain, heat, you.stats, manhunt) : plain;
            var areas = s.Ctx.areas;
            var door = areas.WayIn();
            Fighter leadF = null;
            var lead = default(Cop);
            for (int i = 0; i < n; i++)
            {
                var cop = Cops.copFor(district, first + i);
                var c = PoliceForce.CopyCard(card);
                c.name = cop.name;
                var spot = door != null ? door.Value + new Vector2((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 0.8f, i / 2 * 0.6f) : areas.ArriveSpot(i, ARRIVE);
                var f = areas.SpawnCard("police:" + cop.name, c, areas.HereFrame.World(spot.x, spot.y), "police");
                f.tag = "Police";
                // In uniform, whoever they're drawn as.
                foreach (var a in s.Ctx.world.Actors) if (a.fighter == f && a.human != null) a.human.Wear("police");
                foreach (var m in PoliceForce.officerMods(heat, you.stats, manhunt)) f.stats.AddModifier(m);
                f.vitals.health = f.vitals.MaxHealth;
                copOf[f] = cop;
                officers.Add(f);
                if (i == 0) { lead = cop; leadF = f; }
            }
            // The first lot of a visit stop you for a word; more of them in a manhunt just pile in.
            bool talk = !more && !areas.FightOn && !you.IsKO;
            s.P.save.police.known.TryGetValue(lead.name, out var known);
            s.PoliceArrived(n, lead.name, known, talk, more, manhunt, leadF);
        }

        /// <summary>Officers who were on the street already, at you (Pedestrians.Patrol): the same as the ones who're sent for, from here on.</summary>
        public void StepIn(IReadOnlyList<(Fighter f, Cop cop)> lot, bool talk)
        {
            var you = s.Ctx.Player; bool manhunt = s.P.manhunt; bool more = officers.Count > 0;
            foreach (var (f, cop) in lot)
            {
                s.TurnHostile(f, "police", "police"); f.name = cop.name; f.tag = "Police"; foreach (var m in PoliceForce.officerMods(s.P.save.heat, you.stats, manhunt)) f.stats.AddModifier(m);
                f.vitals.health = f.vitals.MaxHealth; copOf[f] = cop; officers.Add(f);
            }
            spawned = true; if (due != null && !manhunt) due = null; s.P.save.police.known.TryGetValue(lot[0].cop.name, out var known); s.PoliceArrived(lot.Count, lot[0].cop.name, known, talk, more, manhunt, lot[0].f);
        }

        public int bungPrice() => Cops.bungPrice(s.P.save.heat, Mathf.Max(1, standing().Count()));

        /// <summary>Offer the lead officer a bung: "taken" (they all walk off), "refused", "broke", or "manhunt" (nobody's taking money now).</summary>
        public string bung()
        {
            var p = s.P;
            if (p.manhunt) return "manhunt";
            var cops = standing().ToList();
            if (cops.Count == 0 || !copOf.TryGetValue(cops[0], out var cop)) return "refused";
            int price = bungPrice();
            // A bung is cash in hand.
            if (!CrimeHost.CanAfford(price, true)) return "broke";
            p.save.police.known[cop.name] = cop.bent ? "bent" : "straight";
            if (cop.bent)
            {
                CrimeHost.Pay(price, true);
                p.setHeat("police", Mathf.Max(0, p.heatIn().police - Cops.BUNG_COOL), GameSession.District);
                foreach (var f in cops) s.WalkOff(f);
                due = null;
                return "taken";
            }
            p.logCrime("bribery");
            p.addHeatOf(new HeatChange { police = Cops.BRIBERY_HEAT });
            foreach (var f in cops)
            {
                f.stats.AddModifier(new Modifier { id = "bribed_dealt", source = "bribery", stat = "damageMult", mul = (float)Cops.REFUSED_DEALT });
                f.stats.AddModifier(new Modifier { id = "bribed_taken", source = "bribery", stat = "damageTakenMult", mul = (float)Cops.REFUSED_TAKEN });
            }
            return "refused";
        }
    }
}
