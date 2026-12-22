using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Money;
using HardGraft.Sim;

namespace HardGraft.Game.Crime
{
    /// <summary>A shop you can rob: where, who's behind the counter, what you can grab (world/robbery.ts ROBBABLE).</summary>
    public sealed class Robbable { public string area, counter, keeper; public string[] grab; }

    public sealed class RobberyOutcome
    {
        public List<string> grabbed = new List<string>();
        /// <summary>What didn't fit in your pockets (left on the floor).</summary>
        public List<ItemStack> over = new List<ItemStack>();
        public bool resisted, guard;
        public int till, heat, police, alarmIn;
    }

    /// <summary>
    /// Robbing a shop (world/robbery.ts): every robbery shuts it for a while, puts its prices up, pays less each time and
    /// gets harder each time. The rules only; <see cref="CrimeSystem.RobShop"/> plays it out.
    /// </summary>
    public static class Robbery
    {
        public static readonly int ARREST_HEAT = CrimeData.I("ARREST_HEAT"), CLOSED_TRIPS = CrimeData.I("ROBBERY_CLOSED_TRIPS");
        public static readonly Dictionary<string, Robbable> ROBBABLE = CrimeData.Get<Dictionary<string, Robbable>>("ROBBABLE");

        /// <summary>What robbing it would do right now: for the confirm prompt.</summary>
        public static (int times, int heat) robberyRisk(string shopId)
        {
            int times = Wallet.ShopOf(shopId).robberies;
            return (times, 45 + times * 15);
        }

        public static RobberyOutcome robShop(CrimeProgress p, string shopId, bool hasKeeper, Func<double> rng)
        {
            var shop = Wallet.ShopOf(shopId);
            int times = shop.robberies++;
            shop.closedUntil = GameSession.Trips + CLOSED_TRIPS;
            shop.priceMult = Math.Min(2, shop.priceMult + 0.25);
            GameSession.Stats.robberies++;
            var o = new RobberyOutcome { heat = 45 + times * 15 };
            p.addHeat(o.heat);
            p.addHeatOf(HeatChange.Of("robbery"));
            // Grab what's on display: fewer each time (they've moved the good stuff), all marked stolen.
            var pool = ROBBABLE.TryGetValue(shopId, out var r) ? r.grab : Array.Empty<string>();
            int n = Math.Max(1, 3 - times);
            for (int i = 0; i < n && pool.Length > 0; i++)
            {
                var id = pool[(int)Math.Floor(rng() * pool.Length) % pool.Length];
                var left = CrimeHost.GiveStolen(id);
                if (left != null) o.over.Add(left);
                o.grabbed.Add(id);
            }
            // First time she might just hand it over; after that she's ready for you.
            bool resists = times > 0 || rng() < 0.35;
            if (resists && hasKeeper)
            {
                o.resisted = true;
                o.guard = times > 0;
                // The till is there for the taking if you get past her.
                GameSession.Set(shopId + "_robbable");
            }
            else
            {
                o.till = JS.Round((60 + rng() * 80) / (1 + times));
                GameSession.AddCash(o.till);
            }
            o.police = times > 0 ? 3 : 2;
            o.alarmIn = 60 * 12;
            return o;
        }
    }

    /// <summary>Mugging's odds and its police side (world/Mugging.ts). Who's about and what they do is the people system's.</summary>
    public static class MugRules
    {
        /// <summary>The chance someone rings the police.</summary>
        public static double policeCallChance(int witnesses, int street, int police) =>
            police >= Robbery.ARREST_HEAT ? 1 : Math.Min(0.9, (witnesses > 0 ? 0.12 + witnesses * 0.14 : 0.04) + street / 250.0);

        /// <summary>Someone steady stepping in to help.</summary>
        public static double heroChance(int street) => Math.Min(0.65, 0.3 + street / 250.0);

        /// <summary>What you get off someone: a roll for each pocket. <paramref name="valuables"/>: what they're seen wearing (valuablesOf).</summary>
        public static (List<string> items, int cash) mugHaul(Func<double> next, IEnumerable<string> valuables, int streak)
        {
            double fall = 1 / (1 + 0.6 * streak);
            var items = new List<string>();
            if (next() < Math.Min(0.75, 0.12 + 0.18 * streak)) return (items, next() < 0.5 ? JS.Round(1 + next() * 3) : 0);
            int cash = next() < 0.8 ? JS.Round((3 + next() * 22) * fall) : 0;
            if (next() < 0.25 * fall) items.Add("phone_cheap");
            var worn = valuables.OrderBy(CrimeHost.Value).FirstOrDefault();
            if (worn != null && next() < (worn == "chain_gold" || worn == "ring_signet" ? 0.05 : 0.12) * fall) items.Add(worn);
            return (items, cash);
        }

        /// <summary>Whether they fight for it, 0 to 1. temper: nervy | nosy | steady.</summary>
        public static double mugResistChance(string temper, bool male, double worth, int level)
        {
            double v = (temper == "nervy" ? 0.12 : temper == "nosy" ? 0.38 : 0.6) + (male ? 0.1 : -0.12) + Math.Min(0.15, worth / 1200) - Math.Min(0.2, Math.Max(0, level - 3) * 0.02);
            return Math.Max(0.05, Math.Min(0.85, v));
        }
    }
}
