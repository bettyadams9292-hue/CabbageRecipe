#if UNITY_EDITOR
using HardGraft.Game.Core;
using System;
using System.Linq;
using System.Text;
using HardGraft.Game.Areas;

namespace HardGraft.Game.Money
{
    /// <summary>
    /// The same inputs through these rules as Tools/Export/checkMoney.mts puts through the web game's, one line each:
    /// the two outputs must be the same text. Leaves the session as it found it.
    /// </summary>
    public static class MoneyParity
    {
        static uint seed;
        /// <summary>mulberry32, as in checkMoney.mts.</summary>
        static double Rng()
        {
            unchecked
            {
                seed += 0x6D2B79F5;
                uint t = seed;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        static readonly StringBuilder o = new StringBuilder();
        static void P(params object[] a) => o.Append(string.Join("|", a.Select(x => x is bool b ? (b ? "true" : "false") : x is double d ? MoneyData.Js(Math.Round(d, 9)) : x?.ToString() ?? "null"))).Append('\n');
        static string R(Result r) => r.ok ? "ok" : r.reason;
        static void Fresh(int pocket, int bank, string id)
        {
            GameSession.NewGame();
            Wallet.S = Wallet.Fresh();
            GameSession.Cash = pocket; GameSession.Bank = bank; Wallet.S.bank = id;
        }
        static void M() => P("money", GameSession.Cash, GameSession.Bank, GameSession.Tin);

        public static string Run()
        {
            var keep = GameSession.ToSave();
            var was = Wallet.Save();
            var now = Wallet.Now; var pass = Wallet.PassMinutes; var give = Casino.GiveMotor;
            double clock = 480;
            Wallet.Now = () => clock; Wallet.PassMinutes = m => clock += m;
            Casino.GiveMotor = (k, i, c) => true;
            o.Clear();
            try { Body(() => clock, v => clock = v); }
            finally
            {
                Wallet.Now = now; Wallet.PassMinutes = pass; Casino.GiveMotor = give;
                GameSession.FromSave(keep);
                Wallet.Load(was);
            }
            return o.ToString();
        }

        static void Body(Func<double> clock, Action<double> set)
        {
            Fresh(0, 0, null);
            foreach (var id in ItemData.All.Keys.OrderBy(x => x, StringComparer.Ordinal))
            {
                var d = ItemData.Get(id);
                P("item", id, Shops.shopPrice(d, 1), Shops.shopPrice(d, 1.25), Shops.pawnOffer(d, false), Shops.pawnOffer(d, true), Shops.itemShopTier(id), Shops.tierLock(id));
            }
            foreach (var flag in new[] { null, "boss_sully", "boss_dunc" })
            {
                Fresh(300, 5000, "califax");
                if (flag != null) GameSession.Set(flag);
                foreach (var id in Shops.SHOP_STOCK) { var r = Shops.buyItem(id, 1.1); P("buy", id, R(r), r.where); }
                M();
                P("slots", GameSession.Inventory.Count, Wallet.S.storage.Count, GameSession.InventoryCap);
            }
            foreach (var j in Jewels.List)
                foreach (var f in j["finishes"]) P("jewel", (string)j["id"], (string)f, Jewels.jewelPrice((string)j["id"], (string)f), Jewels.jewelBuyback((string)j["id"], (string)f));
            Fresh(500, 90000, "lloyds");
            GameSession.Set("boss_dunc");
            foreach (var j in Jewels.List) { var r = Jewels.buyJewel((string)j["id"], (string)j["finishes"][0], 1); P("jbuy", R(r), r.where); }
            foreach (var st in GameSession.Inventory.ToArray()) { var r = Jewels.sellJewel(st.uid); P("jsell", st.id, R(r), r.amount); }
            M();
            foreach (var l in Wallet.S.ledger.Skip(Wallet.S.ledger.Count - 5)) P("led", l.kind, l.what, l.amount);
            // The barber, the tattooist
            Fresh(40, 10000, "califax");
            foreach (var h in Barber.Hair) foreach (var g in new[] { 0, 0.35, 0.75 })
                {
                    var c = Barber.cutOf(); c.hair = h; c.greying = g; c.hairColour = Barber.Colours[(h.Length * 3) % Barber.Colours.Length];
                    var r = Barber.getCut(c); P("cut", h, g, R(r), r.amount, r.minutes);
                }
            foreach (var b in Barber.Beards) { var c = Barber.cutOf(); c.facialHair = b; var r = Barber.getCut(c); P("beard", b, R(r), r.amount, r.minutes); }
            foreach (var s in Tattoo.SlotOrder)
                foreach (var d in MoneyData.Strings(MoneyData.At("tattoo/designOrder")))
                {
                    var w = Tattoo.inkOf(); w.tattoos[s] = d; w.inkColour = Tattoo.InkColours[(d.Length + s.Length) % 5];
                    var q = Tattoo.quote(Tattoo.inkOf(), w);
                    var r = Tattoo.getInk(w); P("ink", s, d, R(r), r.amount, r.minutes, string.Join(";", q.Select(l => l.label + l.price)));
                }
            M(); P("clock", clock());
            // The banks
            foreach (var mine in new[] { null, "califax", "lloyds" })
                foreach (var machine in new[] { "califax", "lloyds" })
                    foreach (var dist in new[] { "High Street", "City Centre", "Home Estate" })
                        foreach (var n in new[] { 0, 5, 10, 200, 500, 510 })
                        {
                            Fresh(20, 505, mine);
                            var r = Banking.withdraw(n, dist, machine);
                            P("atm", mine, machine, dist, n, R(r), r.fee, GameSession.Cash, GameSession.Bank);
                        }
            Fresh(75, 0, null);
            P(R(Banking.branchDeposit(10, "califax")));
            P(Banking.chooseBank("califax"), Banking.chooseBank("califax"));
            P(R(Banking.branchDeposit(50, "lloyds")), R(Banking.branchDeposit(50, "califax")), R(Banking.branchWithdraw(900, "califax")), R(Banking.branchWithdraw(1, "califax")));
            Wallet.Credit(12.5); M();
            GameSession.Area = "home"; P(Wallet.ToTin(30), Wallet.FromTin(500)); GameSession.Area = "estate"; P(Wallet.ToTin(30)); M();
            foreach (var n in new[] { "A", "Derek", "Mo O’Neil", "Zoë" }) P(Banking.accountNumber(n, "califax"), Banking.accountNumber(n, "lloyds"));
            foreach (var l in Wallet.S.ledger) P("led", l.kind, l.what, l.amount);
            // The casino
            seed = 42;
            Fresh(200000, 0, null);
            for (int i = 0; i < 400; i++) { var r = Casino.playSlots(Casino.SLOT_BETS[i % 4], Rng, out var reels); P("slot", string.Join("", reels), r.amount); }
            string[] kinds = { "red", "black", "odd", "even", "low", "high", "dozen", "number" };
            for (int i = 0; i < 400; i++) { var r = Casino.playRoulette(kinds[i % 8], i % 8 == 6 ? 1 + i % 3 : i % 37, Casino.TABLE_BETS[i % 5], Rng, out int n); P("rou", n, Casino.rouletteColour(n), r.amount); }
            for (int i = 0; i < 300; i++)
            {
                Casino.dealBlackjack(Casino.TABLE_BETS[i % 5], Rng, out var h);
                if (i % 4 == 0) Casino.doubleDown(h);
                while (!h.done && Casino.handValue(h.player) < 12 + i % 7) Casino.hit(h);
                Casino.stand(h);
                P("bj", string.Join(" ", h.player), string.Join(" ", h.dealer), h.outcome, h.win);
            }
            for (int i = 0; i < 200; i++) { GameSession.Trips = i; P("draw", Casino.playPrizeDraw(Rng).amount, Casino.prizeName(Casino.compPrize(i)), Casino.compOdds(Casino.compPrize(i))); }
            for (int i = 0; i < 1500; i++) { GameSession.Trips = 5; var r = Casino.playCompetition(Rng); if (r.where != "") P("comp", i, r.where); }
            var cs = Wallet.S.casino; P("night", cs.staked, cs.won, cs.plays, cs.biggestWin, cs.prizes.Count); M();
            // The pub
            foreach (var g in PubGames.REGULARS)
            {
                P(g.name, PubGames.stakeUp(g), PubGames.stakeUp(g));
                for (int i = 0; i < 40; i++) { var s = PubGames.dartScore(PubGames.regularDart(g, Rng)); P("dart", s.score, s.label, PubGames.regularVisit(g, i % 8, Rng)); }
                set(clock() + 1440); P(PubGames.stakeUp(g)); PubGames.payOut(g);
            }
            for (int i = -100; i <= 100; i++) P(PubGames.dartScore(i / 100.0).score, PubGames.potted(i / 100.0, false), PubGames.potted(i / 100.0, true));
            M();
        }
    }
}
#endif
