using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Crime
{
    /// <summary>
    /// Pussying out of a fight (world/Bail.ts): whether you can, its price (a share of the cash on you, rolled per fight on
    /// its own dice), throwing the money down and legging it, and the lads you ran from scrambling for it and drifting off.
    /// </summary>
    public sealed class Bail
    {
        public static readonly double BAIL_MIN = CrimeData.N("BAIL_MIN"), BAIL_MAX = CrimeData.N("BAIL_MAX");

        public struct Can { public bool ok; public int cost; public double share; public string reason; }
        public struct Result { public bool ok, grudge; public int dropped; public double share; public string reason; }

        sealed class Bait { public Vector3 at; public GameObject view; }
        sealed class Running { public Vector3 dir; public int until, doneAt; public HashSet<Fighter> crew; }
        Running bail;
        readonly List<Bait> bait = new List<Bait>();
        double? bailShare;
        double lastBailShare;
        /// <summary>Its own dice, so running away never changes what fights drop.</summary>
        readonly Rng bailRng = new Rng(0x5eed);

        readonly CrimeSystem s;
        public Bail(CrimeSystem s) { this.s = s; }

        public bool IsCrew(Fighter f) => bail != null && bail.crew.Contains(f);

        /// <summary>A share between BAIL_MIN and BAIL_MAX, never the same as last time to the nearest 5%.</summary>
        public double RollShare()
        {
            double share = lastBailShare;
            for (int i = 0; i < 6 && Math.Abs(share - lastBailShare) < 0.05; i++) share = JS.Round((BAIL_MIN + bailRng.Next() * (BAIL_MAX - BAIL_MIN)) * 100) / 100.0;
            return lastBailShare = share;
        }

        /// <summary>Can you pussy out right now? Not from a boss, the police or a duel; not on the floor or held.</summary>
        public Can canBail()
        {
            Can No(string r) => new Can { reason = r };
            var p = s.Ctx.Player;
            if (!s.InFight)
            {
                // A new fight rolls a new price for running from it.
                bailShare = null;
                return No("There’s nobody to run from");
            }
            if (s.Ctx.areas.BossFightOn) return No("No running from a boss. Stand and fight.");
            if (CrimeSystem.DuelOn()) return No("You agreed to this one: see it through");
            if (s.Cops.active) return No("You can’t pay off the police");
            if (p.IsKO || !p.IsFree) return No("Get up first");
            int pocket = GameSession.Cash;
            if (bailShare == null) bailShare = RollShare();
            return new Can { ok = true, share = bailShare.Value, cost = pocket > 0 ? Math.Max(1, JS.Round(pocket * bailShare.Value)) : 0 };
        }

        public Result bailOut()
        {
            var can = canBail();
            if (!can.ok) return new Result { reason = can.reason };
            var areas = s.Ctx.areas;
            var p = s.Ctx.Player;
            var pos = CrimeSystem.At(p);
            // Everyone in it: the fight's own lads, anyone close, and anyone at all who's after you.
            var lads = areas.FightLads();
            var crew = new HashSet<Fighter>(s.Enemies().Where(f => lads.Contains(f) || CrimeSystem.Dist(f, p) < 12 || f.target == p));
            foreach (var f in crew) if (f.grapple != null) Grapple.End(f, s.Ctx.world.Sim.bus, "release");
            // Along the street, away from the middle of the crowd, or towards the open end if you're at the other.
            var fr = areas.HereFrame;
            float px = fr.Local(pos).x, mid = crew.Count > 0 ? crew.Average(f => fr.Local(CrimeSystem.At(f)).x) : 0;
            int dir = px >= mid ? 1 : -1;
            if ((dir > 0 && fr.maxX - px < 3) || (dir < 0 && px - fr.minX < 3)) dir = -dir;
            var way = fr.ex.normalized * dir;
            int dropped = can.cost;
            if (dropped > 0)
            {
                GameSession.Cash -= dropped;
                // Scattered behind you, between you and them.
                int piles = Math.Min(6, Math.Max(2, (int)Math.Ceiling(dropped / 15.0)));
                for (int i = 0; i < piles; i++)
                {
                    var at = areas.ClearSpot(pos - way * (1.1f + i * 0.35f) + way * (float)((s.Rng.Next() - 0.5) * 0.4) + fr.ez.normalized * (float)((s.Rng.Next() - 0.5) * 1.2));
                    bait.Add(new Bait { at = at, view = PickupViews.Cash(areas.transform, at) });
                }
            }
            // Their crew don't forget it: a bit for running, a lot for running with nothing for them.
            s.P.addHeatOf(HeatChange.Of(dropped > 0 ? "bail" : "bailBroke"));
            areas.CallOffFight(8 * K.SIM_HZ);
            p.stats.RemoveModifier("bail_run");
            p.stats.AddModifier(new Modifier { id = "bail_run", source = "bail", stat = "moveSpeedMult", mul = 1.7f });
            bail = new Running { dir = way, until = s.Frame + JS.Round(2.6 * K.SIM_HZ), crew = crew, doneAt = s.Frame + 7 * K.SIM_HZ };
            // Nobody body-blocks the way out.
            p.ghost = true;
            s.Drive(p, _ => new CommandFrame { MoveX = way.x, MoveZ = way.z, Run = true });
            foreach (var f in crew)
            {
                s.Ctx.world.Tokens.Release(f);
                var who = f;
                s.Drive(f, _ => Scramble(who));
            }
            bailShare = null;
            GameSession.Notify();
            return new Result { ok = true, dropped = dropped, grudge = dropped == 0, share = can.share };
        }

        /// <summary>One of the crew you ran from: after the nearest of your money, then wandering off the other way.</summary>
        CommandFrame Scramble(Fighter f)
        {
            if (bail == null || f.IsKO) return CommandFrame.Empty();
            var at = CrimeSystem.At(f);
            Bait best = null;
            float bd = float.MaxValue;
            foreach (var c in bait) { float d = Vector3.Distance(c.at, at); if (d < bd) { bd = d; best = c; } }
            if (best == null) return s.Frame < bail.doneAt ? new CommandFrame { MoveX = -bail.dir.x, MoveZ = -bail.dir.z } : CommandFrame.Empty();
            if (bd < 0.45f)
            {
                // Pocketed: gone.
                bait.Remove(best);
                s.Kill(best.view);
                return CommandFrame.Empty();
            }
            var to = (best.at - at) / Mathf.Max(1e-6f, bd);
            return new CommandFrame { MoveX = to.x, MoveZ = to.z, Run = bd > 1.2f };
        }

        public void update()
        {
            if (bail == null) return;
            var p = s.Ctx.Player;
            if (bail.until > 0 && (s.Frame >= bail.until || p.IsKO)) { bail.until = 0; s.Drive(p, null); PlayerInput.Current?.Flush(); }
            if (s.Frame >= bail.doneAt) End();
        }

        /// <summary>Once they've had the money and wandered off, they're gone (no loot: you didn't beat them).</summary>
        public void End()
        {
            if (bail == null) return;
            var p = s.Ctx.Player;
            foreach (var f in bail.crew) if (s.Here(f)) s.Ctx.areas.TakeOut(f);
            foreach (var b in bait) s.Kill(b.view);
            bait.Clear();
            if (bail.until > 0) s.Drive(p, null);
            p.stats.RemoveModifier("bail_run");
            p.ghost = false;
            bail = null;
        }
    }
}
