using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Money
{
    /// <summary>property/casino.ts: the Grand Gamble. Every game takes its rng, so a check can stack the deck.</summary>
    public static class Casino
    {
        static JToken D(string p) => MoneyData.At("casino/" + p);
        static readonly Random dice = new Random();
        public static double Rand() => dice.NextDouble();
        public static int[] SLOT_BETS => MoneyData.Ints(D("slotBets"));
        public static int[] TABLE_BETS => MoneyData.Ints(D("tableBets"));
        public static string[] SLOT_SYMBOLS => MoneyData.Strings(D("symbols"));
        public static int SlotPay(string s) => (int)D("pays")[s];
        public static int DRAW_TICKET => (int)D("drawTicket");
        public static int COMP_TICKET => (int)D("compTicket");
        static Wallet.CasinoSave C => Wallet.S.casino;

        static bool stake(int amount)
        {
            if (amount <= 0 || !Wallet.Pay(amount)) return false;
            C.staked += amount;
            C.plays++;
            return true;
        }
        static void payout(int amount)
        {
            if (amount <= 0) return;
            GameSession.Cash += amount;
            C.won += amount;
            C.biggestWin = Math.Max(C.biggestWin, amount);
            GameSession.Notify();
        }

        static string spinReel(Func<double> rng)
        {
            var w = D("weights");
            var syms = SLOT_SYMBOLS;
            double r = rng() * syms.Sum(s => (int)w[s]);
            foreach (var s in syms) { r -= (int)w[s]; if (r < 0) return s; }
            return syms[0];
        }
        public static int slotMultiplier(string[] r)
        {
            if (r[0] == r[1] && r[1] == r[2]) return SlotPay(r[0]);
            return r.Count(x => x == SLOT_SYMBOLS[0]) == 2 ? 2 : 0;
        }
        /// <summary>`amount` is what it won.</summary>
        public static Result playSlots(int bet, Func<double> rng, out string[] reels)
        {
            reels = null;
            if (!SLOT_BETS.Contains(bet)) return Result.No("Pick a stake");
            if (!stake(bet)) return Result.No($"Need £{bet}");
            reels = new[] { spinReel(rng), spinReel(rng), spinReel(rng) };
            int win = bet * slotMultiplier(reels);
            payout(win);
            return Result.Ok(win);
        }

        static readonly int[] REDS = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
        public static string rouletteColour(int n) => n == 0 ? "green" : REDS.Contains(n) ? "red" : "black";
        /// <summary>kind: red, black, odd, even, low, high, dozen (pick 1–3), number (pick 0–36). What comes back, stake and all.</summary>
        public static int rouletteReturn(string kind, int pick, int n, int amt)
        {
            if (n == 0) return kind == "number" && pick == 0 ? amt * 36 : 0;
            switch (kind)
            {
                case "red": return REDS.Contains(n) ? amt * 2 : 0;
                case "black": return !REDS.Contains(n) ? amt * 2 : 0;
                case "odd": return n % 2 == 1 ? amt * 2 : 0;
                case "even": return n % 2 == 0 ? amt * 2 : 0;
                case "low": return n <= 18 ? amt * 2 : 0;
                case "high": return n >= 19 ? amt * 2 : 0;
                case "dozen": return (n + 11) / 12 == pick ? amt * 3 : 0;
                default: return pick == n ? amt * 36 : 0;
            }
        }
        public static Result playRoulette(string kind, int pick, int amount, Func<double> rng, out int number)
        {
            number = -1;
            if (!TABLE_BETS.Contains(amount)) return Result.No("Pick a stake");
            if (kind == "number" && (pick < 0 || pick > 36)) return Result.No("Pick a number 0 to 36");
            if (!stake(amount)) return Result.No($"Need £{amount}");
            number = Math.Min(36, (int)Math.Floor(rng() * 37));
            int win = rouletteReturn(kind, pick, number, amount);
            payout(win);
            return Result.Ok(win);
        }

        public struct Card { public string rank, suit; public override string ToString() => rank + suit; }
        public sealed class Hand
        {
            public int bet, win;
            public List<Card> deck, player, dealer;
            public bool doubled, done;
            public string outcome;
        }
        static readonly string[] RANKS = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
        static readonly string[] SUITS = { "♠", "♥", "♦", "♣" };
        public static int handValue(List<Card> cards)
        {
            int total = 0, aces = 0;
            foreach (var c in cards)
                if (c.rank == "A") { aces++; total += 11; }
                else total += c.rank == "J" || c.rank == "Q" || c.rank == "K" ? 10 : int.Parse(c.rank);
            while (total > 21 && aces > 0) { total -= 10; aces--; }
            return total;
        }
        static bool isBlackjack(List<Card> c) => c.Count == 2 && handValue(c) == 21;
        static List<Card> shuffled(Func<double> rng)
        {
            var deck = new List<Card>();
            for (int d = 0; d < 4; d++) foreach (var s in SUITS) foreach (var r in RANKS) deck.Add(new Card { rank = r, suit = s });
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(rng() * (i + 1));
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            return deck;
        }
        static Card Pop(List<Card> d) { var c = d[d.Count - 1]; d.RemoveAt(d.Count - 1); return c; }
        public static Result dealBlackjack(int bet, Func<double> rng, out Hand hand)
        {
            hand = null;
            if (!TABLE_BETS.Contains(bet)) return Result.No("Pick a stake");
            if (!stake(bet)) return Result.No($"Need £{bet}");
            var d = shuffled(rng);
            hand = new Hand { bet = bet, deck = d };
            hand.player = new List<Card> { Pop(d), Pop(d) };
            hand.dealer = new List<Card> { Pop(d), Pop(d) };
            if (isBlackjack(hand.player) || isBlackjack(hand.dealer)) settle(hand);
            return Result.Ok(hand.win);
        }
        public static void hit(Hand h)
        {
            if (h.done) return;
            h.player.Add(Pop(h.deck));
            if (handValue(h.player) > 21) settle(h);
        }
        public static void stand(Hand h)
        {
            if (h.done) return;
            while (handValue(h.dealer) < 17) h.dealer.Add(Pop(h.deck));
            settle(h);
        }
        public static Result doubleDown(Hand h)
        {
            if (h.done || h.player.Count != 2) return Result.No("You can only double on your first two cards");
            if (!Wallet.Pay(h.bet)) return Result.No($"Need another £{h.bet}");
            C.staked += h.bet;
            h.bet *= 2;
            h.doubled = true;
            h.player.Add(Pop(h.deck));
            if (handValue(h.player) > 21) settle(h); else stand(h);
            return Result.Ok();
        }
        static void settle(Hand h)
        {
            int pv = handValue(h.player), dv = handValue(h.dealer), win = 0;
            bool pbj = isBlackjack(h.player) && !h.doubled, dbj = isBlackjack(h.dealer);
            if (pv > 21) h.outcome = "bust";
            else if (pbj && !dbj) { h.outcome = "blackjack"; win = h.bet + h.bet * 3 / 2; }
            else if (pbj) { h.outcome = "push"; win = h.bet; }
            else if (dbj) h.outcome = "lose";
            else if (dv > 21 || pv > dv) { h.outcome = "win"; win = h.bet * 2; }
            else if (pv == dv) { h.outcome = "push"; win = h.bet; }
            else h.outcome = "lose";
            h.done = true;
            h.win = win;
            payout(win);
        }

        // ---- prize draw and vehicle competition
        public static JToken Draws => D("draw");
        public static JToken compPrize(int trips) => D("comp")[trips / 5 % ((JArray)D("comp")).Count];
        static JToken Motor(string kind, string id) => MoneyData.At("property/" + (kind == "car" ? "cars" : "bikes")).First(x => (string)x["id"] == id);
        public static string prizeName(JToken p) => (string)Motor((string)p["kind"], (string)p["id"])["name"];
        public static int prizeValue(JToken p) => (int)Motor((string)p["kind"], (string)p["id"])["price"];
        public static int compOdds(JToken p) => Math.Max(2, MoneyData.Round(prizeValue(p) / (COMP_TICKET * (double)D("houseReturn"))));
        public static string MotorName(string id) => (string)(MoneyData.At("property/cars").FirstOrDefault(x => (string)x["id"] == id) ?? MoneyData.At("property/bikes").First(x => (string)x["id"] == id))["name"];
        public static Result playPrizeDraw(Func<double> rng)
        {
            if (!stake(DRAW_TICKET)) return Result.No($"Need £{DRAW_TICKET}");
            double r = rng() * 100;
            int prize = 0;
            foreach (var d in Draws) { r -= (double)d["weight"]; if (r < 0) { prize = (int)d["cash"]; break; } }
            payout(prize);
            return Result.Ok(prize);
        }
        /// <summary>The garage (Property stream half): takes a won motor (kind, id, colour), false if there's no room for it.</summary>
        public static Func<string, string, string, bool> GiveMotor = (kind, id, colour) => false;
        /// <summary>A competition ticket: `where` is "" (lost), "won", or "cash" (no room: its value instead).</summary>
        public static Result playCompetition(Func<double> rng)
        {
            var p = compPrize(GameSession.Trips);
            if (!stake(COMP_TICKET)) return Result.No($"Need £{COMP_TICKET}");
            var r = Result.Ok();
            r.where = "";
            if (Math.Floor(rng() * compOdds(p)) != 0) return r;
            int value = prizeValue(p);
            if (!GiveMotor((string)p["kind"], (string)p["id"], (string)p["colour"])) { payout(value); r.amount = value; r.where = "cash"; return r; }
            C.prizes.Add((string)p["id"]);
            C.biggestWin = Math.Max(C.biggestWin, value);
            r.where = "won";
            return r;
        }
    }

    /// <summary>activities/pubGames.ts: darts and pool against a regular, for a stake.</summary>
    public static class PubGames
    {
        public sealed class Regular { public string name; public int stake; public double skill; }
        static JToken D(string p) => MoneyData.At("pub/" + p);
        public static Regular[] REGULARS => D("regulars").ToObject<Regular[]>();
        public static int DART_VISITS => (int)D("visits");
        public static int DARTS_A_VISIT => (int)D("darts");
        public static int POTS_TO_WIN => (int)D("pots");
        public static bool playedToday(Regular r) => Wallet.S.played.TryGetValue(r.name, out var d) && d == GameClock.dayOf(Wallet.Now());
        public static bool stakeUp(Regular r)
        {
            if (playedToday(r) || !Wallet.Pay(r.stake, true)) return false;
            Wallet.S.played[r.name] = GameClock.dayOf(Wallet.Now());
            return true;
        }
        public static int payOut(Regular r) { GameSession.AddCash(r.stake * 2); return r.stake * 2; }
        public static (int score, string label) dartScore(double off)
        {
            double a = Math.Abs(off);
            if (a < 0.05) return (50, "Bullseye!");
            if (a < 0.1) return (25, "Outer bull");
            if (a < 0.2) return (60, "Treble 20!");
            if (a < 0.42) return (20, "20");
            if (a < 0.62) return off < 0 ? (5, "5") : (1, "1");
            if (a < 0.72) return off < 0 ? (10, "Double 5") : (2, "Double 1");
            return (0, "Off the board");
        }
        public static double regularDart(Regular r, Func<double> rng)
        {
            double spread = 0.85 * (1 - r.skill);
            return (rng() + rng() - 1) * spread * 1.6;
        }
        public static bool potted(double off, bool onBlack) => Math.Abs(off) < (onBlack ? 0.12 : 0.2);
        public static int regularVisit(Regular r, int have, Func<double> rng)
        {
            int n = 0;
            while (have + n < POTS_TO_WIN && rng() < 0.25 + r.skill * 0.5) n++;
            return n;
        }
    }
}
