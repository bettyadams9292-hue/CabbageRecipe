using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Game.Money;
using HardGraft.Sim;

namespace HardGraft.Game.Crime
{
    /// <summary>What they've got you for, what they took, and the ways out (world/custody.ts Booking).</summary>
    public sealed class Booking
    {
        public string district;
        public List<CrimeEntry> charges;
        public int seized;
        public double seizedValue;
        public int bail, fine;
        public string sarge;
        public bool bent;
        public int paperwork;
    }

    public struct Favour { public bool ok, caught; public int price; }

    /// <summary>
    /// Getting nicked (world/custody.ts): booked in at the Kirkgate Constabulary, bail priced from your record, your time
    /// in the cell if you can't pay, Kerrigan losing the paperwork, one of your crew paying, and Kerrigan's favours after.
    /// </summary>
    public static class Custody
    {
        /// <summary>What the stolen things you're carrying, wearing or holding are worth.</summary>
        public static double stolenValue() =>
            GameSession.Inventory.Where(s => s.stolen).Sum(s => CrimeHost.Value(s.id) * s.qty)
            + GameSession.Worn.Values.Where(s => s != null && s.stolen).Sum(s => CrimeHost.Value(s.id))
            + (GameSession.Held != null && GameSession.Held.stolen ? CrimeHost.Value(GameSession.Held.id) : 0);

        /// <summary>A blade (knife, machete, a broken bottle) is something you're carrying, not just something you're holding.</summary>
        public static bool Blade(string id) => id != null && isBlade(id);
        static bool isBlade(string id)
        {
            var w = ItemData.Get(id)?.weapon;
            return w != null && GameData.Combat.Weapons.TryGetValue(w, out var d) && d.cls == "blade";
        }

        /// <summary>Blades on you when you're nicked: taken off you, and a charge of their own.</summary>
        public static List<ItemStack> takeBlades()
        {
            var o = new List<ItemStack>();
            if (GameSession.Held != null && isBlade(GameSession.Held.id)) { o.Add(GameSession.Held); CrimeHost.DropHeld(); }
            for (int i = GameSession.Inventory.Count - 1; i >= 0; i--)
                if (isBlade(GameSession.Inventory[i].id)) { o.Add(GameSession.Inventory[i]); GameSession.Inventory.RemoveAt(i); }
            return o;
        }

        /// <summary>Booked in: stolen goods seized, the charges read out, bail set. Counts as an arrest.</summary>
        public static Booking book(CrimeProgress p)
        {
            var s = p.save;
            var district = p.here != "" ? p.here : "City Centre";
            var blades = takeBlades();
            if (blades.Count > 0) RecordBook.logCrime(s.record, "bladed_article", district, GameSession.Trips);
            double seizedValue = stolenValue() + blades.Where(b => b.stolen).Sum(b => CrimeHost.Value(b.id) * b.qty);
            var taken = blades.Concat(CrimeHost.TakeStolen()).ToList();
            // Into the property store: this time's haul replaces the last (that's long gone to auction).
            if (taken.Count > 0) s.police.seized = taken;
            s.police.custody = true;
            var charges = RecordBook.chargesFor(s.record, district);
            int bail = RecordBook.bailPrice(charges, GameSession.Stats.arrests, seizedValue, GameSession.Level);
            bool bent = Cops.sargeOnDuty(GameSession.Trips, GameSession.Stats.arrests, s.police.burned);
            GameSession.Stats.arrests++;
            p.endManhunt();
            return new Booking
            {
                district = district, charges = charges, seized = taken.Sum(x => x.qty), seizedValue = seizedValue, bail = bail, fine = RecordBook.courtFine(bail),
                sarge = bent ? Cops.BENT_SARGE : Cops.STRAIGHT_SARGE, bent = bent, paperwork = Cops.paperworkPrice(bail),
            };
        }

        public static bool canPayBail(Booking b) => CrimeHost.CanAfford(b.bail);

        /// <summary>The charges on the sheet are dealt with, and the district's police have had their man.</summary>
        static void settle(CrimeProgress p, Booking b)
        {
            p.save.record.RemoveAll(e => b.charges.Contains(e));
            p.setHeat("police", 0, b.district);
            if (b.district == p.here) p.save.heat = 0;
        }

        public static bool payBail(CrimeProgress p, Booking b)
        {
            if (!CrimeHost.Pay(b.bail)) return false;
            settle(p, b);
            return true;
        }

        /// <summary>Can't pay: how long you'll do, by the worst charge, how many, and how often you've been nicked.</summary>
        public static int sentenceSeconds(Booking b)
        {
            int worst = b.charges.Count == 0 ? 0 : b.charges.Max(c => RecordBook.CRIME_SEVERITY[c.crime]);
            // Booking counted this arrest already: past ones only.
            return Math.Min(CrimeData.I("SENTENCE_MAX"), CrimeData.I("SENTENCE_BASE") + worst * CrimeData.I("SENTENCE_PER_SEVERITY")
                + Math.Max(0, b.charges.Count - 1) * CrimeData.I("SENTENCE_PER_CHARGE") + Math.Max(0, GameSession.Stats.arrests - 1) * CrimeData.I("SENTENCE_PER_ARREST"));
        }

        public static int serveTime(CrimeProgress p, Booking b)
        {
            int secs = sentenceSeconds(b);
            settle(p, b);
            foreach (var d in p.save.districtHeat.Keys.ToList())
                if (d != b.district) p.setHeat("police", Math.Max(0, p.heatIn(d).police - RecordBook.CELL_NIGHT_COOL), d);
            p.save.police.serving = new Serving { until = CrimeHost.PlayTime + secs, total = secs };
            return secs;
        }

        public static double timeLeft(CrimeProgress p) => p.save.police.serving == null ? 0 : Math.Max(0, p.save.police.serving.until - CrimeHost.PlayTime);

        public static bool release(CrimeProgress p)
        {
            if (p.save.police.serving == null) return false;
            p.save.police.serving = null;
            return true;
        }

        /// <summary>Kerrigan loses the paperwork: cheaper than bail, and from now on he's your contact.</summary>
        public static bool losePaperwork(CrimeProgress p, Booking b)
        {
            if (!b.bent || !CrimeHost.Pay(b.paperwork)) return false;
            settle(p, b);
            p.save.police.contact = true;
            return true;
        }

        /// <summary>Crew you can ring to pay your bail: anyone you've taken on, if you don't already owe.</summary>
        public static List<string> crewToRing(CrimeProgress p) => p.save.police.owed != null ? new List<string>() : CrimeHost.Recruited().Where(id => Cops.crewName(id) != null).ToList();

        public static bool ringCrew(CrimeProgress p, Booking b, string id)
        {
            if (!crewToRing(p).Contains(id)) return false;
            settle(p, b);
            p.save.police.owed = new Owed { id = id, left = Cops.owedFor(b.bail) };
            CrimeHost.StopFollowing(id);
            return true;
        }

        /// <summary>Home: pay back whoever bailed you out, from your pockets and then your account. What was paid now.</summary>
        public static int repayCrew(CrimeProgress p)
        {
            var o = p.save.police.owed;
            if (o == null) return 0;
            int paid = Math.Min(o.left, Wallet.Spendable());
            CrimeHost.Pay(paid);
            o.left -= paid;
            if (o.left <= 0) p.save.police.owed = null;
            return paid;
        }

        /// <summary>What you still owe this one of your crew (they won't come out with you till it's paid).</summary>
        public static int owesCrew(CrimeProgress p, string id) => p.save.police.owed != null && p.save.police.owed.id == id ? p.save.police.owed.left : 0;

        // ---- Kerrigan's favours (the phone's Heat app)
        public static double seizedWorth(CrimeProgress p) => p.save.police.seized.Sum(x => CrimeHost.Value(x.id) * x.qty);

        static bool risk(CrimeProgress p, double roll)
        {
            if (roll >= Cops.CAUGHT_CHANCE) return false;
            p.save.police.contact = false;
            p.save.police.burned = true;
            // He talks: every part of town's police know your name.
            LevelData.Load();
            var all = LevelData.Levels.Values.Select(l => l.district).Concat(p.save.districtHeat.Keys).Append(p.here).Where(d => !string.IsNullOrEmpty(d)).Distinct().ToList();
            foreach (var d in all) p.addHeatOf(new HeatChange { police = Cops.CAUGHT_HEAT }, d);
            return true;
        }

        /// <summary>Kerrigan cools a district down. roll in [0, 1): under CAUGHT_CHANCE he's caught.</summary>
        public static Favour kerriganCool(CrimeProgress p, string district, double roll)
        {
            int price = Cops.coolPrice(p.heatIn(district).police);
            if (!p.save.police.contact || p.heatIn(district).police <= 0 || !CrimeHost.Pay(price)) return new Favour { price = price };
            p.setHeat("police", 0, district);
            if (district == p.here) p.save.heat = 0;
            return new Favour { ok = true, caught = risk(p, roll), price = price };
        }

        /// <summary>Kerrigan gets your seized gear out of the property store, into the stash at home. Still hot.</summary>
        public static Favour kerriganGearBack(CrimeProgress p, double roll)
        {
            var s = p.save.police;
            int price = Cops.gearBackPrice(seizedWorth(p));
            if (!s.contact || s.seized.Count == 0 || !CrimeHost.Pay(price)) return new Favour { price = price };
            foreach (var st in s.seized)
            {
                var c = st.Copy();
                c.uid = GameSession.NewUid();
                CrimeHost.ToStorage(c);
            }
            s.seized = new List<ItemStack>();
            return new Favour { ok = true, caught = risk(p, roll), price = price };
        }
    }
}
