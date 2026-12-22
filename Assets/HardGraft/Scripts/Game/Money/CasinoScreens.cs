using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Money
{
    /// <summary>ui/propertyUI.ts slotsScreen, rouletteScreen, blackjackScreen, cashierScreen and ui/pubGamesUI.ts darts and pool.</summary>
    public static class CasinoScreens
    {
        const string RESPONSIBLY = "Game money only. Set yourself a limit; the house always wins in the end.";
        static string Gbp(double n) => MoneyData.Gbp(n);

        /// <summary>A row of faces: reels, cards, the last numbers. The fonts have no emoji, so reels are drawn as words.</summary>
        static void Faces(MoneyPage m, IEnumerable<(string text, Color fg, Color bg)> faces, float w = 86, float h = 86, float size = 26)
        {
            var row = m.page.Grid();
            foreach (var f in faces)
            {
                var l = new Label(f.text) { pickingMode = PickingMode.Ignore };
                l.AddToClassList("f-disp-900");
                l.style.width = w; l.style.height = h; l.style.fontSize = size;
                l.style.marginRight = 8; l.style.marginBottom = 8;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                l.style.color = f.fg; l.style.backgroundColor = f.bg;
                l.style.borderTopLeftRadius = l.style.borderTopRightRadius = l.style.borderBottomLeftRadius = l.style.borderBottomRightRadius = 8;
                row.Add(l);
            }
        }
        static readonly string[] SymbolNames = { "Cherry", "Lemon", "Bell", "Star", "7", "Diamond" };
        static readonly string[] SymbolColours = { "#d2202b", "#c9a400", "#b8791a", "#e08a00", "#c81d25", "#2a7fc8" };
        static int Sym(string s) => Array.IndexOf(Casino.SLOT_SYMBOLS, s);

        public static MoneyPage Slots(string station)
        {
            int bet = Casino.SLOT_BETS[0];
            var reels = new[] { "7", "7", "7" };
            string last = "";
            return new MoneyPage("Slots", m =>
            {
                var p = m.page;
                p.Copy($"Three of a kind pays: {string.Join("  ", Casino.SLOT_SYMBOLS.Select((s, i) => $"{SymbolNames[i]}×{Casino.SlotPay(s)}"))}. Any two cherries pays ×2. {RESPONSIBLY}", true);
                Faces(m, reels.Select(r => (SymbolNames[Sym(r)], Mesh2D.Hex(SymbolColours[Sym(r)]), Color.white)), 118, 96, 24);
                if (last != "") p.Quote(last);
                var bets = Casino.SLOT_BETS;
                p.Tabs(bets.Select(b => Gbp(b)).ToArray(), Array.IndexOf(bets, bet), i => { bet = bets[i]; m.Rebuild(); });
                p.Button($"Spin ({Gbp(bet)})", () =>
                {
                    var r = Casino.playSlots(bet, Casino.Rand, out var got);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    reels = got;
                    last = r.amount > 0 ? $"Winner! {Gbp(r.amount)}" : "No luck.";
                    m.Saved(); m.Clear(); m.Rebuild();
                });
            }, station: "casino_slots", closeLabel: "Back").Open();
        }

        public static MoneyPage Roulette()
        {
            int bet = Casino.TABLE_BETS[0], kind = 0, number = 17;
            string last = "";
            var history = new List<int>();
            string[] ids = { "red", "black", "odd", "even", "low", "high", "d1", "d2", "d3", "num" };
            string[] names = { "Red", "Black", "Odd", "Even", "1-18", "19-36", "1st 12", "2nd 12", "3rd 12", "Single number" };
            Color Of(int n) => Mesh2D.Hex(n == 0 ? "#1f8a3b" : Casino.rouletteColour(n) == "red" ? "#c81d25" : "#111111");
            return new MoneyPage("Roulette", m =>
            {
                var p = m.page;
                p.Copy($"Single zero. Evens pay 1:1, dozens 2:1, a single number 35:1. {RESPONSIBLY}", true);
                if (history.Count > 0) Faces(m, history.Select(n => (n.ToString(), Color.white, Of(n))), 38, 38, 16);
                if (last != "") p.Quote(last);
                p.Section("Your bet");
                p.Tabs(names, kind, i => { kind = i; m.Rebuild(); });
                if (ids[kind] == "num")
                {
                    p.Copy($"Number {number}");
                    var q = p.Grid();
                    p.Button("−", () => { number = (number + 36) % 37; m.Rebuild(); }, ScreenKit.Tone.Quiet, null, q);
                    p.Button("+", () => { number = (number + 1) % 37; m.Rebuild(); }, ScreenKit.Tone.Quiet, null, q);
                }
                p.Section("Stake");
                var bets = Casino.TABLE_BETS;
                p.Tabs(bets.Select(b => Gbp(b)).ToArray(), Array.IndexOf(bets, bet), i => { bet = bets[i]; m.Rebuild(); });
                p.Button($"Spin ({Gbp(bet)})", () =>
                {
                    var id = ids[kind];
                    var r = id == "num" ? Casino.playRoulette("number", number, bet, Casino.Rand, out int n) : id[0] == 'd' ? Casino.playRoulette("dozen", id[1] - '0', bet, Casino.Rand, out n) : Casino.playRoulette(id, 0, bet, Casino.Rand, out n);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    history.Insert(0, n);
                    if (history.Count > 12) history.RemoveAt(12);
                    last = $"{n} {Casino.rouletteColour(n)}. {(r.amount > 0 ? $"You win {Gbp(r.amount)} back." : "The house takes it.")}";
                    m.Saved(); m.Clear(); m.Rebuild();
                });
            }, station: "casino_roulette", closeLabel: "Back").Open();
        }

        public static MoneyPage Blackjack()
        {
            int bet = Casino.TABLE_BETS[0];
            Casino.Hand hand = null;
            string Said(string o) => o == "blackjack" ? "Blackjack! Pays 3 to 2." : o == "win" ? "You win." : o == "push" ? "Push: stake back." : o == "lose" ? "Dealer wins." : "Bust.";
            (string, Color, Color) Face(Casino.Card c) => (c.ToString(), c.suit == "♥" || c.suit == "♦" ? Mesh2D.Hex("#c81d25") : Mesh2D.Hex("#141414"), Color.white);
            return new MoneyPage("Blackjack", m =>
            {
                var p = m.page;
                void After() { m.Saved(); m.Clear(); m.Rebuild(); }
                p.Copy($"Dealer stands on 17. Blackjack pays 3:2. Double down on your first two cards. {RESPONSIBLY}", true);
                if (hand != null)
                {
                    p.Section(hand.done ? $"Dealer — {Casino.handValue(hand.dealer)}" : "Dealer");
                    Faces(m, hand.dealer.Select((c, i) => !hand.done && i == 1 ? ("", Color.white, Mesh2D.Hex("#8a1f28")) : Face(c)), 62, 86);
                    p.Section($"You — {Casino.handValue(hand.player)}{(hand.doubled ? " (doubled)" : "")}");
                    Faces(m, hand.player.Select(Face), 62, 86);
                    p.Quote(hand.done ? $"{Said(hand.outcome)} {(hand.win > 0 ? $"Paid {Gbp(hand.win)}." : "")}" : $"Stake {Gbp(hand.bet)}");
                }
                if (hand == null || hand.done)
                {
                    var bets = Casino.TABLE_BETS;
                    p.Tabs(bets.Select(b => Gbp(b)).ToArray(), Array.IndexOf(bets, bet), i => { bet = bets[i]; m.Rebuild(); });
                    p.Button($"Deal ({Gbp(bet)})", () =>
                    {
                        var r = Casino.dealBlackjack(bet, Casino.Rand, out var h);
                        if (!r.ok) { m.Msg(r.reason, true); return; }
                        hand = h;
                        After();
                    });
                    return;
                }
                var acts = p.Grid();
                p.Button("Hit", () => { Casino.hit(hand); After(); }, ScreenKit.Tone.Primary, null, acts);
                p.Button("Stand", () => { Casino.stand(hand); After(); }, ScreenKit.Tone.Cost, null, acts);
                if (hand.player.Count == 2) p.Button($"Double (+{Gbp(hand.bet)})", () =>
                {
                    var r = Casino.doubleDown(hand);
                    if (!r.ok) m.Msg(r.reason, true); else After();
                }, ScreenKit.Tone.Cost, null, acts);
            }, station: "casino_blackjack", closeLabel: "Back").Open();
        }

        public static MoneyPage Cashier()
        {
            string last = "";
            return new MoneyPage("Cashier", m =>
            {
                var p = m.page;
                var c = Wallet.S.casino;
                var prize = Casino.compPrize(GameSession.Trips);
                p.Copy(RESPONSIBLY, true);
                p.Section($"Win the {Casino.prizeName(prize)}");
                p.Copy($"{Gbp(Casino.COMP_TICKET)} a ticket, 1 in {MoneyData.N(Casino.compOdds(prize))} wins. {((string)prize["kind"] == "car" ? "Cars are parked on your drive." : "Bikes go in your garage.")} The motor on the podium changes every few trips.", true);
                if (last != "") p.Quote(last);
                p.Button($"Competition ticket ({Gbp(Casino.COMP_TICKET)})", () =>
                {
                    var name = Casino.prizeName(prize);
                    var r = Casino.playCompetition(Casino.Rand);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    last = r.where == "cash" ? $"You won the {name}! No room for it, so here's {Gbp(r.amount)} cash." : r.where == "won" ? $"YOU WON THE {name.ToUpperInvariant()}!" : "Not this time.";
                    if (r.where == "won") GameSession.Toast("Prize won: it’s waiting at home", "cash");
                    m.Saved(); m.Clear(); m.Rebuild();
                });
                p.Section("Prize draw");
                p.Copy($"{Gbp(Casino.DRAW_TICKET)} a ticket. Prizes: {string.Join(", ", Casino.Draws.Select(d => $"{Gbp((double)d["cash"])} ({MoneyData.Js((double)d["weight"])}%)"))}.", true);
                p.Button($"Prize draw ticket ({Gbp(Casino.DRAW_TICKET)})", () =>
                {
                    var r = Casino.playPrizeDraw(Casino.Rand);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    last = r.amount > 0 ? $"Prize draw: you won {Gbp(r.amount)}!" : "Prize draw: no prize.";
                    m.Saved(); m.Clear(); m.Rebuild();
                });
                p.Section("Your night so far");
                p.Copy($"Staked {Gbp(c.staked)} · won {Gbp(c.won)} · {c.plays} plays · biggest win {Gbp(c.biggestWin)}{(c.prizes.Count > 0 ? $" · motors won: {string.Join(", ", c.prizes.Select(Casino.MotorName))}" : "")}");
                ShopScreens.ShiftRows?.Invoke("door", m);
            }, station: "casino_cashier", closeLabel: "Back").Open();
        }

        // ---- darts and pool ------------------------------------------------------------------------------------
        /// <summary>A marker swinging along a bar; pos is where it is now (−1 to 1).</summary>
        sealed class Meter
        {
            public double pos;
            public Meter(MoneyPage m, bool darts, double speed)
            {
                var th = m.page.theme;
                var bar = new VisualElement { pickingMode = PickingMode.Ignore };
                bar.style.height = 46;
                bar.style.marginTop = bar.style.marginBottom = 10;
                bar.style.backgroundColor = new Color(0, 0, 0, 0.45f);
                // The bands as the scores fall: the marker travels 48% either side of the middle.
                void Band(double half, string col)
                {
                    var z = new VisualElement { pickingMode = PickingMode.Ignore };
                    z.style.position = Position.Absolute;
                    z.style.top = 0; z.style.bottom = 0;
                    z.style.left = Length.Percent((float)(50 - half * 48));
                    z.style.width = Length.Percent((float)(half * 96));
                    z.style.backgroundColor = Mesh2D.Hex(col);
                    bar.Add(z);
                }
                if (darts) { Band(0.72, "#3a3a3a"); Band(0.42, "#d8cfae"); Band(0.2, "#c81d25"); Band(0.1, "#1f8a3b"); Band(0.05, "#e02a2a"); }
                else Band(0.2, "#1f8a3b");
                var mark = new VisualElement { pickingMode = PickingMode.Ignore };
                mark.style.position = Position.Absolute;
                mark.style.top = -5; mark.style.bottom = -5; mark.style.width = 5; mark.style.marginLeft = -2.5f;
                mark.style.backgroundColor = Color.white;
                bar.Add(mark);
                m.page.Body.Insert(m.page.Body.childCount - 1, bar);
                double t0 = Time.realtimeSinceStartupAsDouble;
                bar.schedule.Execute(() =>
                {
                    pos = Math.Sin((Time.realtimeSinceStartupAsDouble - t0) * speed);
                    mark.style.left = Length.Percent((float)(50 + pos * 48));
                }).Every(0);
            }
        }

        static void Pick(MoneyPage m, string game, Action<PubGames.Regular> go)
        {
            m.page.Copy($"Who are you playing? You put your stake down, winner takes both. You’ve £{GameSession.Cash} on you.");
            foreach (var r in PubGames.REGULARS)
            {
                bool played = PubGames.playedToday(r);
                m.page.Row(r.name, $"£{r.stake} a {game}. {(r.skill < 0.5 ? "Likes a pint more than the game." : r.skill < 0.7 ? "Plays most nights." : "Pub champion three years running.")}", null, played ? "Played" : $"£{r.stake}", played ? (Action)null : () =>
                {
                    if (PubGames.stakeUp(r)) { m.Clear(); go(r); m.Rebuild(); }
                    else m.Msg(PubGames.playedToday(r) ? $"{r.name}’s had enough of you for today." : $"You need £{r.stake} on you.", true);
                });
            }
        }

        public static MoneyPage Darts()
        {
            PubGames.Regular reg = null;
            var you = new List<int>();
            var them = new List<int>();
            string last = "", result = null;
            return new MoneyPage("Darts", m =>
            {
                var p = m.page;
                if (reg == null) { Pick(m, "game", r => { reg = r; you.Clear(); them.Clear(); last = ""; result = null; }); return; }
                int all = PubGames.DART_VISITS * PubGames.DARTS_A_VISIT;
                p.Stats(("You", you.Sum().ToString(), true), (reg.name, them.Sum().ToString(), false), ("Darts left", (all - you.Count).ToString(), false));
                if (last != "") p.Copy(last);
                if (you.Count >= all)
                {
                    if (result == null)
                    {
                        int y = you.Sum(), t = them.Sum();
                        bool won = y > t || (y == t && Casino.Rand() < 0.5);
                        if (won) PubGames.payOut(reg);
                        m.Saved();
                        result = won ? $"You win £{reg.stake * 2}.{(y == t ? " (On a dart at the bull.)" : "")}" : $"{reg.name} takes the £{reg.stake * 2}.";
                    }
                    p.Quote(result);
                    p.Button("Another game", () => { reg = null; m.Rebuild(); });
                    p.Button("Done", m.Close, ScreenKit.Tone.Quiet);
                    return;
                }
                p.Copy("Stop the marker in the middle: the bull, then treble 20 either side of it.", true);
                var meter = new Meter(m, true, 2.6 + (reg.skill - 0.45) * 2);
                p.Button("Throw", () =>
                {
                    var s = PubGames.dartScore(meter.pos);
                    you.Add(s.score);
                    last = s.label + (s.score > 0 ? $" ({s.score})" : "");
                    if (you.Count % PubGames.DARTS_A_VISIT == 0) for (int i = 0; i < PubGames.DARTS_A_VISIT; i++) them.Add(PubGames.dartScore(PubGames.regularDart(reg, Casino.Rand)).score);
                    m.Rebuild();
                });
            }, station: "bar", closeLabel: "Back").Open();
        }

        public static MoneyPage Pool()
        {
            PubGames.Regular reg = null;
            int you = 0, them = 0;
            string last = "", done = null;
            bool paid = false;
            return new MoneyPage("Pool", m =>
            {
                var p = m.page;
                int need = PubGames.POTS_TO_WIN;
                if (reg == null) { Pick(m, "frame", r => { reg = r; you = them = 0; last = ""; done = null; paid = false; }); return; }
                p.Stats(("You", $"{you}/{need}", true), (reg.name, $"{them}/{need}", false));
                if (last != "") p.Copy(last);
                if (done != null)
                {
                    if (!paid) { paid = true; if (done == "won") PubGames.payOut(reg); m.Saved(); }
                    p.Quote(done == "won" ? $"Frame’s yours: £{reg.stake * 2}." : $"{reg.name} takes the frame and the £{reg.stake * 2}.");
                    p.Button("Rack ’em up again", () => { reg = null; m.Rebuild(); });
                    p.Button("Done", m.Close, ScreenKit.Tone.Quiet);
                    return;
                }
                bool black = you == need - 1;
                p.Copy(black ? "On the black: it wants the middle of the green." : "Stop the power in the green to pot it. Miss, and it’s their shot.", true);
                var meter = new Meter(m, false, 2.4 + (reg.skill - 0.45) * 2);
                p.Button("Take the shot", () =>
                {
                    if (PubGames.potted(meter.pos, black))
                    {
                        you++;
                        last = black ? "The black’s down!" : "In it goes.";
                        if (you >= need) done = "won";
                    }
                    else
                    {
                        int n = PubGames.regularVisit(reg, them, Casino.Rand);
                        them += n;
                        last = $"Missed. {reg.name} pots {(n == 0 ? "nothing" : n == 1 ? "one" : n.ToString())}{(them >= need ? " and the black." : ".")}";
                        if (them >= need) done = "lost";
                    }
                    m.Rebuild();
                });
            }, station: "bar", closeLabel: "Back").Open();
        }
    }
}
