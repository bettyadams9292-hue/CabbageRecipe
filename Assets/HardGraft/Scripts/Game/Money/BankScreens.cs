using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HardGraft.Game.Money
{
    /// <summary>ui/branchUI.ts (the counter), ui/atmUI.ts (the machine's software), ui/bankPrompt.ts and hub.ts tinScreen.</summary>
    public static class BankScreens
    {
        static string Gbp(double n) => MoneyData.Gbp(n);

        // ---- the counter ---------------------------------------------------------------------------------------
        public static MoneyPage Branch(string id)
        {
            string name = Banking.BankName(id);
            int[] Amounts(int have) => new[] { 10, 20, 50, 100, 500 }.Where(n => n <= have).ToArray();
            return new MoneyPage("Counter", m =>
            {
                var p = m.page;
                var mine = Wallet.S.bank;
                if (mine != id)
                {
                    var other = mine != null ? Banking.BankName(mine) : null;
                    p.Section(other != null ? $"You bank with {other}" : "No account yet");
                    p.Copy(other != null
                        ? $"We can only serve our own customers at the counter. Move your account to {name} and the same money comes with you: free, and {name} machines are free to use."
                        : $"Open an account and your money's safe from muggings, beatings and the police. Pay in here, take out here or at any {name} machine, and your card pays in shops when your cash runs out.");
                    p.Row(other != null ? $"Move to {name}" : $"Open a {name} account", "Takes a minute. The app goes on your phone.", null, other != null ? "Move my account" : "Open account", () =>
                    {
                        Banking.chooseBank(id);
                        m.Saved();
                        m.Msg(other != null ? $"Your account's with {name} now." : $"Welcome to {name}. Your card's in the post: it's on your phone already.");
                    });
                    return;
                }
                p.Stats(("Account balance", Gbp(GameSession.Bank), true), ("Cash on you", Gbp(GameSession.Cash), false), ("Account", Banking.accountNumber(MoneySystem.PlayerName(), id), false));
                void Moves(string title, int have, string all, string none, Func<double, string, Result> go, Func<int, string> said)
                {
                    p.Section(title);
                    if (have <= 0) { p.Copy(none); return; }
                    var a = Amounts(have).Append(have).ToArray();
                    p.Chips(a.Select((n, i) => i == a.Length - 1 ? $"All {Gbp(n)}" : $"£{n}").ToArray(), all == "on" ? a.Length - 1 : -1, i =>
                    {
                        var r = go(a[i], id);
                        if (r.ok) m.Saved();
                        m.Msg(r.ok ? said(r.amount) : r.reason, !r.ok);
                    });
                }
                Moves("Pay in", GameSession.Cash, "on", "You’ve no cash on you to pay in.", Banking.branchDeposit, n => $"Paid in £{n}. Balance {Gbp(GameSession.Bank)}.");
                Moves("Take out", GameSession.Bank, "", "There’s nothing in your account.", Banking.branchWithdraw, n => $"£{n} counted out. Mind how you go.");
                p.Copy("No fee at the counter. Cash on you can be lost: only take what you need.", true);
            }, theme: "plain", kicker: $"{name} · {Banking.BranchOf(id)} branch", sub: id == "califax" ? "Priya at counter 2" : "Gareth at counter 1").Open();
        }

        // ---- the biscuit tin -------------------------------------------------------------------------------------
        /// <summary>The home system adds the tin styles under the money.</summary>
        public static Action<MoneyPage> TinStyles;
        public static MoneyPage Tin() => new MoneyPage("Biscuit tin", m =>
        {
            var p = m.page;
            int c = GameSession.Cash, t = GameSession.Tin;
            p.Copy("The tin is your stash. Nobody gets at it: not the police, not a mugger, not a beating. It only opens here at home, so money in it stays here till you take it out. Cash on you goes with you.");
            p.Stats(("In the tin", Gbp(t), true), ("On you", Gbp(c), false));
            void In(int n, bool all) { int g = Wallet.ToTin(n); m.Saved(); m.Msg(all ? $"Put £{g} in the tin. £{GameSession.Tin} in it now." : $"Put £{n} in the tin."); }
            void Out(int n, bool all) { int g = Wallet.FromTin(n); m.Saved(); m.Msg(all ? $"Took £{g} out. It’s on you now: mind how you go." : $"Took £{n} out."); }
            int[] some = { 10, 50, 100, 500 };
            p.Row("Put in", c > 0 ? $"£{c} on you" : "Nothing on you", null, c > 0 ? $"All £{c}" : "Nothing", c > 0 ? () => In(c, true) : (Action)null);
            foreach (var n in some.Where(n => n < c)) p.Row($"Put in £{n}", "", null, $"£{n}", () => In(n, false));
            p.Row("Take out", t > 0 ? $"£{t} in the tin" : "The tin’s empty", null, t > 0 ? $"All £{t}" : "Nothing", t > 0 ? () => Out(t, true) : (Action)null);
            foreach (var n in some.Where(n => n < t)) p.Row($"Take out £{n}", "", null, $"£{n}", () => Out(n, false));
            TinStyles?.Invoke(m);
        }, station: "tin", closeLabel: "Back").Open();

        // ---- pick a bank -------------------------------------------------------------------------------------------
        public static void Prompt(Action openPhone, Action later)
        {
            var g = new GameScreen();
            void Shut(Action then) { g.Close(); then?.Invoke(); }
            g.Back = () => Shut(later);
            var p = ScreenKit.Page(g, "Pick a bank", kicker: $"{Banking.BankName("califax")} · {Banking.BankName("lloyds")}", theme: "plain", closeLabel: null, narrow: true);
            p.Copy("Your money’s on your phone now. Open CaliStore and get the Califax or Lloyd’s THC app: your own bank’s cash machines are free, the other one charges.");
            p.Button("Open my phone", () => Shut(openPhone), ScreenKit.Tone.Primary, "Choose in CaliStore");
            p.Button("Later", () => Shut(later), ScreenKit.Tone.Quiet, "It’s on the phone when you want it");
            Hud.Current?.Open(g);
        }

        /// <summary>The machine: `sound` gets key, ok, err, count (audio.atm).</summary>
        public static void Atm(string district, string bank, Action<string> sound = null) => new AtmScreen(district, bank, sound ?? (_ => { })).Open();
    }

    /// <summary>
    /// ui/atmUI.ts: the machine's screen with four rows of options lined up with a button at either side, and its keypad.
    /// Money moves the moment it's confirmed, before the "counting" screens, and nothing can be pressed while they play.
    /// </summary>
    sealed class AtmScreen
    {
        sealed class Opt { public string label; public Action go; public bool off; }
        sealed class View { public List<VisualElement> body = new List<VisualElement>(); public Opt[] left = new Opt[4], right = new Opt[4]; public bool entry; }

        readonly string district, bank, name, mark;
        readonly Action<string> sound;
        readonly Color bg, panel, ink, accent;
        readonly GameScreen g = new GameScreen();
        readonly VisualElement glass = new VisualElement(), pad = new VisualElement();
        readonly int fee;
        bool alive = true, busy, leaving;
        View view = new View();
        string typed = "";

        public AtmScreen(string district, string bank, Action<string> sound)
        {
            this.district = district; this.bank = bank; this.sound = sound;
            var b = Banking.Bank(bank);
            name = (string)b["name"]; mark = (string)b["mark"];
            bg = Mesh2D.Hex((string)b["bg"]); panel = Mesh2D.Hex((string)b["panel"]); ink = Mesh2D.Hex((string)b["ink"]); accent = Mesh2D.Hex((string)b["accent"]);
            fee = Banking.atmFee(district, bank, Wallet.S.bank);
        }

        public void Open()
        {
            var r = g.root;
            r.AddToClassList("kit-screen");
            var machine = Box(new Color(0.16f, 0.17f, 0.19f), 18, 14);
            machine.style.width = 760;
            var fascia = Box(bg, 14, 6);
            fascia.Add(Text(mark, 26, ink, "f-disp-900"));
            fascia.style.marginBottom = 10;
            machine.Add(fascia);
            glass.style.backgroundColor = bg;
            glass.style.minHeight = 330;
            glass.style.paddingTop = glass.style.paddingBottom = 12;
            Round(glass, 8);
            machine.Add(glass);
            pad.style.flexDirection = FlexDirection.Row;
            pad.style.flexWrap = Wrap.Wrap;
            pad.style.alignSelf = Align.Center;
            pad.style.width = 420;
            pad.style.marginTop = 12;
            machine.Add(pad);
            r.Add(machine);
            g.Back = () => { if (view.entry) { Withdrawal(); return; } Exit(); };
            Hud.Current?.Open(g);
            r.schedule.Execute(Keys).Every(0);
            Boot();
        }

        // ---- drawing
        static VisualElement Box(Color c, float padX, float padY)
        {
            var e = new VisualElement();
            e.style.backgroundColor = c;
            e.style.paddingLeft = e.style.paddingRight = padX;
            e.style.paddingTop = e.style.paddingBottom = padY;
            Round(e, 10);
            return e;
        }
        static void Round(VisualElement e, float r) { e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r; e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r; }
        Label Text(string t, float size, Color c, string font = "f-ui-600")
        {
            var l = new Label(t) { pickingMode = PickingMode.Ignore };
            l.AddToClassList(font);
            l.style.fontSize = size; l.style.color = c;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.whiteSpace = WhiteSpace.Normal;
            return l;
        }
        VisualElement Msg(string t) => Text(t, 18, ink);
        VisualElement Title(string t) => Text(t, 24, ink, "f-disp-800");
        VisualElement Small(string t) => Text(t, 14, new Color(ink.r, ink.g, ink.b, 0.75f), "f-ui-400");
        VisualElement Big(string t) => Text(t, 40, ink, "f-disp-900");
        VisualElement Loader() => Text("●  ●  ●", 16, accent);
        VisualElement Line(string a, string b, Color c)
        {
            var e = new VisualElement();
            e.style.flexDirection = FlexDirection.Row;
            e.style.justifyContent = Justify.SpaceBetween;
            e.style.width = 360;
            e.style.alignSelf = Align.Center;
            var x = Text(a, 14, c); x.style.unityTextAlign = TextAnchor.MiddleLeft; x.style.flexShrink = 1;
            e.Add(x); e.Add(Text(b, 14, c, "f-ui-700"));
            return e;
        }
        static Opt O(string label, Action go, bool off = false) => new Opt { label = label, go = go, off = off };
        static View V(params VisualElement[] body) { var v = new View(); v.body.AddRange(body.Where(x => x != null)); return v; }

        VisualElement Btn(string label, bool live, Action go, bool left)
        {
            var b = Box(live ? panel : new Color(panel.r, panel.g, panel.b, 0.35f), 12, 9);
            var l = Text(label, 16, live ? ink : new Color(ink.r, ink.g, ink.b, 0.4f), "f-ui-700");
            l.style.unityTextAlign = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            b.Add(l);
            b.style.borderLeftWidth = left ? 5 : 0; b.style.borderRightWidth = left ? 0 : 5;
            b.style.borderLeftColor = accent; b.style.borderRightColor = accent;
            b.AddToClassList("kit-btn");
            if (live) g.Add(b, () => { sound("key"); go(); });
            return b;
        }

        void Show(View v)
        {
            if (!alive) return;
            view = v;
            g.ClearItems();
            glass.Clear();
            var head = new VisualElement();
            head.style.flexDirection = FlexDirection.Row;
            head.style.justifyContent = Justify.SpaceBetween;
            head.style.paddingLeft = head.style.paddingRight = 16;
            head.Add(Text(mark, 16, ink, "f-disp-800"));
            head.Add(Text(fee > 0 ? $"Charges £{fee}" : "Free withdrawals", 13, accent));
            glass.Add(head);
            var body = new VisualElement();
            body.style.flexGrow = 1;
            body.style.justifyContent = Justify.Center;
            body.style.paddingTop = body.style.paddingBottom = 10;
            foreach (var x in v.body) { x.style.marginBottom = 6; body.Add(x); }
            glass.Add(body);
            for (int i = 0; i < 4; i++)
            {
                Opt l = v.left[i], r = v.right[i];
                if (l == null && r == null) continue;
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.justifyContent = Justify.SpaceBetween;
                row.style.marginBottom = 6;
                foreach (var (o, left) in new[] { (l, true), (r, false) })
                {
                    var cell = o == null ? new VisualElement() : Btn(o.label, !o.off && !busy, o.go, left);
                    cell.style.width = Length.Percent(40);
                    row.Add(cell);
                }
                glass.Add(row);
            }
            pad.Clear();
            bool live = v.entry && !busy;
            pad.style.opacity = live ? 1 : 0.35f;
            foreach (var k in new[] { "1", "2", "3", "CANCEL", "4", "5", "6", "CLEAR", "7", "8", "9", "ENTER", "", "0", "", "" })
            {
                var key = Box(k == "CANCEL" ? Mesh2D.Hex("#b3261e") : k == "CLEAR" ? Mesh2D.Hex("#c9a000") : k == "ENTER" ? Mesh2D.Hex("#1f8a3b") : new Color(0.75f, 0.77f, 0.8f, k == "" ? 0.25f : 1), 4, 7);
                key.style.width = Length.Percent(23);
                key.style.marginRight = Length.Percent(2);
                key.style.marginBottom = 5;
                key.style.minHeight = 34;
                key.Add(Text(k, 15, k.Length > 1 ? Color.white : Color.black, "f-ui-700"));
                key.AddToClassList("kit-btn");
                if (live && k != "") { var kk = k; g.Add(key, () => Key(kk)); }
                pad.Add(key);
            }
            g.Refresh();
        }

        void Keys()
        {
            var kb = Keyboard.current;
            if (kb == null || !alive || !view.entry || busy) return;
            for (int i = 0; i < 10; i++)
                if (kb[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + (i + 9) % 10)].wasPressedThisFrame || kb[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Numpad0 + i)].wasPressedThisFrame) { Key(i.ToString()); return; }
            if (kb.backspaceKey.wasPressedThisFrame || kb.deleteKey.wasPressedThisFrame) Key("CLEAR");
        }

        // ---- timing: real time, as the game is paused under a screen
        void After(long ms, Action fn, bool always = false) => g.root.schedule.Execute(() => { if (alive && (always || !leaving)) fn(); }).StartingIn(ms);
        void Sequence(List<(long ms, Func<View> v)> steps, Action then)
        {
            busy = true;
            long t = 0;
            foreach (var (ms, v) in steps) { var vv = v; if (t == 0) Show(vv()); else After(t, () => Show(vv())); t += ms; }
            After(t, () => { busy = false; then(); });
        }

        // ---- the screens
        void Menu()
        {
            var v = V(Title((string)Banking.Bank(bank)["welcome"]), Msg("Please select a service."));
            v.left[0] = O("Cash Withdrawal", Withdrawal);
            v.right[0] = O("Balance Enquiry", Balance);
            v.right[1] = O("Recent Transactions", Statement);
            v.right[3] = O("Return Card", Exit);
            Show(v);
        }
        View Ask(View v, string l, Action lg, string r, Action rg) { v.left[3] = O(l, lg); v.right[3] = O(r, rg); return v; }
        void Error(string text, Action back) { sound("err"); Show(Ask(V(Title("Sorry"), Msg(text)), "Return Card", Exit, "Back", back)); }
        void Withdrawal()
        {
            var v = V(Title("Cash Withdrawal"), Msg("Please select an amount:"), Small(fee > 0 ? $"This machine charges £{fee} per withdrawal." : "Free cash withdrawals."), Small($"Available balance {MoneyData.Gbp(GameSession.Bank)}"));
            var s = Banking.WITHDRAW_STEPS;
            for (int i = 0; i < 3; i++)
            {
                int a = s[i], b = s[i + 3];
                v.left[i] = O(MoneyData.Gbp(a), () => DoWithdraw(a));
                v.right[i] = O(MoneyData.Gbp(b), () => DoWithdraw(b));
            }
            v.left[3] = O("Other Amount", () => { typed = ""; Entry(); });
            v.right[3] = O("Cancel", Menu);
            Show(v);
        }
        void Entry()
        {
            var v = V(Title("Cash Withdrawal"), Msg($"Enter the amount, in multiples of £{Banking.NOTE} (up to {MoneyData.Gbp(Banking.ATM_MAX)}):"), Big("£" + (typed == "" ? "0" : typed)), Small("Then press ENTER."));
            v.entry = true;
            v.left[3] = O("Cancel", Withdrawal);
            v.right[2] = O("Clear", () => Key("CLEAR"));
            v.right[3] = O("Enter", () => Key("ENTER"));
            Show(v);
        }
        void Key(string k)
        {
            if (!view.entry || busy) return;
            sound("key");
            if (k == "CLEAR") typed = "";
            else if (k == "CANCEL") { Withdrawal(); return; }
            else if (k == "ENTER")
            {
                int n = typed == "" ? 0 : int.Parse(typed);
                if (n <= 0) Error("Please enter an amount.", Entry); else DoWithdraw(n);
                return;
            }
            else if (typed.Length < Banking.ATM_MAX.ToString().Length && !(typed == "" && k == "0")) typed += k;
            Entry();
        }
        void DoWithdraw(int n)
        {
            if (busy) return;
            var r = Banking.withdraw(n, district, bank);
            if (!r.ok) { Error(r.reason, Withdrawal); return; }
            GameSession.Save();
            int bal = GameSession.Bank;
            Sequence(new List<(long, Func<View>)>
            {
                (650, () => V(Msg("Processing your withdrawal…"), Loader())),
                (800, () => { sound("count"); return V(Msg("Counting your cash…"), Loader()); }),
                (900, () => { sound("ok"); return V(Title("Please take your cash."), Big(MoneyData.Gbp(r.amount)), r.fee > 0 ? Small($"A £{r.fee} fee has been charged.") : null); }),
            }, () => Show(Ask(V(Msg("Would you like a receipt?")), "NO", () => Show(Ask(V(Msg("Would you like another service?")), "NO", Exit, "YES", Menu)), "YES", () => Receipt(r, bal))));
        }
        void Receipt(Result r, int bal)
        {
            var slip = Box(Mesh2D.Hex("#f7f5ee"), 14, 10);
            slip.style.alignSelf = Align.Center;
            var now = DateTime.Now;
            slip.Add(Text(mark, 18, Color.black, "f-disp-800"));
            void L(string a, string b) => slip.Add(Line(a, b, Color.black));
            L("Date", now.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture));
            L("Time", now.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture));
            L("Location", district);
            L("Transaction", "Cash withdrawal");
            L("Amount", MoneyData.Gbp(r.amount));
            if (r.fee > 0) L("Fee", MoneyData.Gbp(r.fee));
            L("Available balance", MoneyData.Gbp(bal));
            slip.Add(Text($"Thank you for banking with {name}", 13, Color.black));
            Show(Ask(V(slip), "Return Card", Exit, "Another Service", Menu));
        }
        void Balance() => Show(Ask(V(Title("ACCOUNT BALANCE"), Msg("Available balance:"), Big(MoneyData.Gbp(GameSession.Bank)), Small("Would you like another service?")), "NO", Exit, "YES", Menu));
        void Statement()
        {
            var v = V(Title("MINI STATEMENT"));
            var led = Wallet.S.ledger;
            string When(double t) { int m = Math.Max(0, MoneyData.Round((Wallet.S.playTime - t) / 60)); return m < 1 ? "just now" : m < 60 ? $"{m} min ago" : $"{MoneyData.Round(m / 60.0)} h ago"; }
            if (led.Count == 0) v.body.Add(Small("No recent transactions."));
            foreach (var l in led.Skip(Math.Max(0, led.Count - 6)).Reverse()) v.body.Add(Line($"{When(l.t)}  {l.what}", $"{(l.amount >= 0 ? "+" : "−")}{MoneyData.Gbp(Math.Abs(l.amount))}", ink));
            v.body.Add(Small($"Available balance {MoneyData.Gbp(GameSession.Bank)}"));
            Show(Ask(v, "Return Card", Exit, "Another Service", Menu));
        }
        void Exit()
        {
            if (leaving) return;
            leaving = true; busy = true;
            sound("ok");
            Show(V(Big(mark), Title($"Thank you for banking with {name}."), Msg("Please take your card."), Loader()));
            After(1100, () => { alive = false; g.Close(); }, true);
        }
        void Boot()
        {
            var steps = new List<(long, Func<View>)>
            {
                (450, () => V(Big(mark), Loader())),
                (600, () => V(Msg("Reading your card…"), Loader())),
                (250, () => V(Msg("Please enter your PIN"), Big("○ ○ ○ ○"))),
            };
            for (int n = 1; n <= 4; n++)
            {
                int k = n;
                steps.Add((k == 4 ? 300 : 180, () => { sound("key"); return V(Msg("Please enter your PIN"), Big(string.Join(" ", Enumerable.Range(0, 4).Select(i => i < k ? "●" : "○")))); }));
            }
            steps.Add((600, () => V(Msg("Verifying your details…"), Loader())));
            Sequence(steps, () => { if (Wallet.S.bank != null) Menu(); else Error("Card not recognised. You need an account: get a bank’s app in CaliStore on your phone.", Exit); });
        }
    }
}
