using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.UI
{
    /// <summary>
    /// The game's shared screen look as one-line builders, ported from hub.ts panelScreen / shopRow, venue.ts (the venue
    /// kit) and venueTheme.ts (decorate), styled as theme.css ".vn-themed" (Assets/HardGraft/UI/Kit.uss).
    ///
    ///   var g = new GameScreen();
    ///   var page = ScreenKit.Page(g, "The Crown", kicker: "Public house", wallet: ScreenKit.Wallet(), theme: "pub");
    ///   page.Section("Drinks");
    ///   page.Row("Pint of bitter", "Takes the edge off", "£4", "Buy", () => …);     // price + button; null go = can't now
    ///   page.Note("Bought a pint.");                                              // the feedback line (bad: true in red)
    ///   Hud.Current.Open(g);
    ///
    /// Builders on a KitPage (each adds to the page body, or to `into` if given, and returns what it made):
    ///   Section(title)                         small upper-case heading (.panel h3 / .vn-sec h3)
    ///   Copy(text, small) / Quote(text)         body text / a quoted line with the accent bar
    ///   Note(text, bad)                         the one feedback line under the body (hub-msg / vn-note); "" hides it
    ///   Row(title, sub, price, action, go, tone, icon)   a vn-row / shop-row; go null shows the action as a grey tag
    ///   Button(label, go, tone, sub)            a pill: Tone.Primary (accent), Cost (outline), Danger (red), Quiet (ghost);
    ///                                          go null = disabled
    ///   Tabs(labels, on, pick)                  pill tabs (prop-tab / inv-tab), the chosen one in the accent
    ///   Chips(labels, on, pick, off)            quick amounts (vn-chips)
    ///   Stats((label, value, big)…)             big figures in a row (vn-stat)
    ///   Bar(label, frac, value, colour)         a labelled stat bar
    ///   Item(selected, go, children…)           a raised card (prop-item / rt-item), outlined in the accent when chosen
    ///   Grid() / Tile(iconPath, name, count, selected, go)   item icon tiles (inventory, shops), icons from Resources/HG
    ///   Scroll                                  the page body's ScrollView (already set as the screen's Scroll)
    ///   Rebuild()                               clear the body and its choices before building it again
    /// Also: ScreenKit.Confirm(title, body, yes, no, onYes, onNo) (CharacterSheet.ts confirmScreen),
    /// ScreenKit.VenueFor(area, station) and ScreenKit.Themes (venue.ts VENUE_THEMES), ScreenKit.Wallet() (walletLine).
    /// </summary>
    public static class ScreenKit
    {
        public enum Tone { Primary, Cost, Danger, Quiet }

        /// <summary>A venue theme (venue.ts VenueTheme): card background, raised panels, text, accent, the band across the top.</summary>
        public sealed class Theme
        {
            public Color bg, panel, ink, accent;
            public bool light;
            /// <summary>The band's pattern: colour at (x px, y px).</summary>
            public Func<float, float, Color> band;
            public Color Line => new Color(ink.r, ink.g, ink.b, 0.12f);
            public Color Dim => new Color(ink.r, ink.g, ink.b, 0.66f);
            public Color Raise => Color.Lerp(panel, ink, 0.06f);
            /// <summary>Text on the accent: color-mix(in srgb, bg 92%, black).</summary>
            public Color OnAccent => !light && accent.linear.r * 0.2126f + accent.linear.g * 0.7152f + accent.linear.b * 0.0722f < 0.215f ? Color.white   // near-black on red can't be read
                : new Color(bg.r * 0.92f, bg.g * 0.92f, bg.b * 0.92f, 1);
            Texture2D bandTex;
            public Texture2D Band
            {
                get
                {
                    if (bandTex != null) return bandTex;
                    const int w = 780, h = 10;
                    bandTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                    var px = new Color[w * h];
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = band(x + 0.5f, h - 1 - y + 0.5f);
                    bandTex.SetPixels(px);
                    bandTex.Apply(false, true);
                    return bandTex;
                }
            }
        }

        static Color Hex(string s) => Mesh2D.Hex(s);

        /// <summary>repeating-linear-gradient(angle, a 0 w, b w 2w).</summary>
        static Func<float, float, Color> Stripes(string a, string b, float w = 14, float angle = 135)
        {
            Color ca = Hex(a), cb = Hex(b);
            float rad = (angle - 90) * Mathf.Deg2Rad;
            float dx = Mathf.Cos(rad), dy = Mathf.Sin(rad);
            return (x, y) => Mathf.Repeat(x * dx + y * dy, w * 2) < w ? ca : cb;
        }
        static Func<float, float, Color> Chequer(string a, string b) => Stripes(a, b, 22, 90);
        static Func<float, float, Color> Linear(params (float t, string c)[] stops) => (x, y) =>
        {
            float t = x / 780f;
            for (int i = 1; i < stops.Length; i++)
                if (t <= stops[i].t) return Color.Lerp(Hex(stops[i - 1].c), Hex(stops[i].c), (t - stops[i - 1].t) / Mathf.Max(1e-4f, stops[i].t - stops[i - 1].t));
            return Hex(stops[stops.Length - 1].c);
        };
        static Theme T(string bg, string panel, string ink, string accent, Func<float, float, Color> band, bool light = false) =>
            new Theme { bg = Hex(bg), panel = Hex(panel), ink = Hex(ink), accent = Hex(accent), band = band, light = light };

        /// <summary>venue.ts VENUE_THEMES.</summary>
        public static readonly Dictionary<string, Theme> Themes = new Dictionary<string, Theme>
        {
            { "garage", T("#121417", "#1c2025", "#f1f3f5", "#ffb000", Stripes("#ffb000", "#16181b", 16)) },
            { "motors", T("#0e1116", "#181d26", "#f2f5fa", "#ff3b30", Chequer("#f2f2f2", "#121212")) },
            { "tattoo", T("#110d10", "#1d161b", "#f6ece9", "#e0434f", Stripes("#e0434f", "#110d10", 4, 90)) },
            { "barber", T("#f4f1ec", "#ffffff", "#1b1d22", "#c4202b", Stripes("#c4202b", "#ffffff", 12, 120), true) },
            { "jeweller", T("#0d0d0f", "#18171a", "#f5efe2", "#d4af6a", Linear((0, "#8a6b33"), (0.5f, "#f3d79a"), (1, "#8a6b33"))) },
            { "clothes", T("#0f0f10", "#1a1a1c", "#f5f5f5", "#ffffff", Linear((0, "#ffffff"), (1, "#9a9a9a"))) },
            { "pub", T("#170f0a", "#24170f", "#f4e8d6", "#d9a441", Stripes("#5a2d14", "#2a160c", 10, 90)) },
            { "casino", T("#07130d", "#0d2117", "#f6f0dc", "#e3b549", Chequer("#b0141d", "#0a0a0a")) },
            { "gym", T("#0f1113", "#191c20", "#f2f4f6", "#e8312a", Stripes("#e8312a", "#0f1113", 18)) },
            { "pawn", T("#141310", "#201e18", "#f3efe2", "#f2c94c", Stripes("#f2c94c", "#141310", 10)) },
            { "estate", T("#f3f4f6", "#ffffff", "#14181f", "#00a37a", Linear((0, "#00a37a"), (1, "#00c896")), true) },
            { "furniture", T("#f3efe8", "#ffffff", "#211d18", "#2f6e4f", Linear((0, "#2f6e4f"), (1, "#6fa585")), true) },
            { "food", T("#fbf6ee", "#ffffff", "#231a14", "#d2402b", Stripes("#d2402b", "#ffffff", 10, 90), true) },
            { "club", T("#0b0b0c", "#161617", "#f2f2f2", "#c81d25", Linear((0, "#2b0a0c"), (0.5f, "#c81d25"), (1, "#2b0a0c"))) },
            { "street", T("#0f1014", "#1a1b21", "#f1f1f4", "#7c5cff", Linear((0, "#3c2a8a"), (1, "#7c5cff"))) },
            { "home", T("#15120f", "#211c17", "#f3ebe0", "#e8b04b", Linear((0, "#7b5a2e"), (0.5f, "#e8b04b"), (1, "#7b5a2e"))) },
            { "metro", T("#0c0e13", "#171a22", "#f4f4f6", "#e8601c", (x, y) => x / 780f < 0.3f || x / 780f >= 0.7f ? Hex("#e8601c") : Hex("#1d2230")) },
            { "police", T("#0b0f18", "#121826", "#f2f3f6", "#ffd200", Chequer("#1a43c8", "#ffd200")) },
            { "plain", T("#121317", "#1b1c22", "#f2f3f6", "#e2342b", (x, y) => Color.Lerp(Hex("#e2342b"), new Color(226 / 255f, 52 / 255f, 43 / 255f, 0), x / 780f)) },
        };

        static readonly Dictionary<string, (string theme, string kind)> ByArea = new Dictionary<string, (string, string)>
        {
            { "clothes_shop", ("clothes", "Streetwear") }, { "pawn_shop", ("pawn", "Pawnbrokers") }, { "pub", ("pub", "Public house") },
            { "furniture_shop", ("furniture", "Furniture and flooring") }, { "car_dealer", ("motors", "Car sales and mods") },
            { "bike_shop", ("motors", "Bikes, scooters and motorbikes") }, { "casino", ("casino", "Casino") },
            { "grow_shop", ("garage", "Hydroponics and supplies") }, { "gym_store", ("gym", "Fitness equipment") },
            { "boxing_gym", ("gym", "Boxing gym") }, { "karate_dojo", ("gym", "Martial arts") }, { "wrestling_club", ("gym", "Wrestling club") },
            { "jeweller", ("jeweller", "Fine jewellers") }, { "estate_agent", ("estate", "Estate agents") }, { "barber_shop", ("barber", "Barbers") },
            { "tattoo_studio", ("tattoo", "Tattoo studio") }, { "fight_club", ("club", "Underground fight club") },
            { "police_station", ("police", "Police station") }, { "home", ("home", "Home") }, { "basement", ("garage", "The basement") },
            { "property", ("home", "Your property") },
        };
        static readonly Dictionary<string, (string theme, string kind)> ByStation = new Dictionary<string, (string, string)>
        {
            { "garage", ("garage", "Your garage") }, { "workbench", ("garage", "Workbench") }, { "prep", ("garage", "The prep table") },
            { "kitchen", ("food", "Kitchen") }, { "cooker", ("food", "Kitchen") }, { "fridge", ("food", "Kitchen") }, { "cupboard", ("food", "Kitchen") },
            { "bar", ("pub", "At the bar") }, { "contact", ("street", "Contact") }, { "recruit", ("pub", "For hire") },
            { "computer", ("home", "Your computer") }, { "tin", ("home", "The biscuit tin") }, { "casino_cashier", ("casino", "Cashier") },
            { "casino_slots", ("casino", "Slots") }, { "casino_roulette", ("casino", "Roulette") }, { "casino_blackjack", ("casino", "Blackjack") },
            { "cash_hatch", ("pawn", "Pawn hatch") },
        };

        /// <summary>The look for a screen opened in `area` (from `station`, if it was one): venueTheme.ts venueFor.</summary>
        public static (string theme, string kind) VenueFor(string area, string station = null)
        {
            if (station != null && ByStation.TryGetValue(station, out var s)) return s;
            if (area != null && ByArea.TryGetValue(area, out var a)) return a;
            if (area != null && area.StartsWith("metro_")) return ("metro", "Brack Metro");
            return ("plain", "");
        }

        /// <summary>What you can pay with (banking.ts walletLine): "£245 on you · £1,000 on your card".</summary>
        public static string Wallet(int pocket, int? bank = null) =>
            "\u00a3" + pocket.ToString("N0") + " on you" + (bank != null ? " \u00b7 \u00a3" + bank.Value.ToString("N0") + " on your card" : "");
        public static string Wallet() => Wallet(GameSession.Cash, HudModel.Bank > 0 ? HudModel.Bank : (int?)null);

        internal static Label L(string text, string cls)
        {
            var l = new Label(text ?? "") { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) l.AddToClassList(c);
            return l;
        }
        internal static VisualElement E(string cls, params VisualElement[] kids)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            foreach (var k in kids) if (k != null) e.Add(k);
            return e;
        }
        static void Border(VisualElement e, Color c)
        {
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }

        /// <summary>A themed card page (panelScreen + decorate). Pass `area`/`station` to theme it by place, or `theme` by name.</summary>
        public static KitPage Page(GameScreen g, string title, string kicker = null, string sub = null, string wallet = null,
            string theme = null, string area = null, string station = null, string logo = null, string closeLabel = "Back", bool narrow = false)
        {
            var v = VenueFor(area, station);
            var th = Themes.TryGetValue(theme ?? v.theme, out var t) ? t : Themes["plain"];
            if (kicker == null) kicker = v.kind;
            return new KitPage(g, th, title, kicker, sub, wallet, logo, closeLabel, narrow);
        }

        /// <summary>Are you sure? (CharacterSheet.ts confirmScreen): the question, No first and Yes after it.</summary>
        public static GameScreen Confirm(string title, string body, string yes, string no, Action onYes, Action onNo)
        {
            var g = new GameScreen();
            var p = Page(g, title, closeLabel: null, narrow: true);
            var text = L(body, "kit-confirm-body f-ui-400");
            text.style.color = p.theme.ink;
            p.Body.Insert(0, text);
            p.ActionButton(no, () => { g.Close(); onNo?.Invoke(); }, Tone.Quiet);
            p.ActionButton(yes, () => { g.Close(); onYes?.Invoke(); }, Tone.Primary);
            g.Back = () => { g.Close(); onNo?.Invoke(); };
            return g;
        }
    }

    /// <summary>A page built by ScreenKit.Page: a header, a scrolling body, a row of actions.</summary>
    public sealed class KitPage
    {
        public readonly GameScreen screen;
        public readonly ScreenKit.Theme theme;
        public readonly VisualElement Card, Head, Actions;
        /// <summary>Where the builders add things (the scroll view's content).</summary>
        public readonly VisualElement Body;
        public readonly ScrollView Scroll;
        readonly Label note;
        readonly List<(VisualElement el, Action go)> fixedItems = new List<(VisualElement, Action)>();

        internal KitPage(GameScreen g, ScreenKit.Theme th, string title, string kicker, string sub, string wallet, string logo, string closeLabel, bool narrow)
        {
            screen = g;
            theme = th;
            g.root.AddToClassList("kit-screen");
            Card = ScreenKit.E("kit-card" + (narrow ? " narrow" : ""));
            Card.style.backgroundColor = th.bg;
            Border(Card, th.Line);
            var band = ScreenKit.E("kit-band");
            band.style.backgroundImage = new StyleBackground(th.Band);
            Head = ScreenKit.E("kit-head");
            if (!string.IsNullOrEmpty(logo))
            {
                var mark = ScreenKit.E("kit-mark", Img(logo, "kit-mark-img"));
                mark.style.backgroundColor = th.panel;
                Border(mark, th.Line);
                Head.Add(mark);
            }
            var titles = ScreenKit.E("kit-titles");
            if (!string.IsNullOrEmpty(kicker)) titles.Add(Colour(ScreenKit.L(kicker.ToUpperInvariant(), "kit-kicker f-ui-700"), th.accent));
            titles.Add(Colour(ScreenKit.L(title, "kit-title f-disp-900"), th.ink));
            if (!string.IsNullOrEmpty(sub)) titles.Add(Colour(ScreenKit.L(sub, "kit-sub f-ui-400"), th.Dim));
            Head.Add(titles);
            if (!string.IsNullOrEmpty(wallet)) Head.Add(Colour(ScreenKit.L(wallet, "kit-wallet f-ui-600"), th.Dim));
            if (closeLabel != null)
            {
                var x = ScreenKit.E("kit-close", Colour(ScreenKit.L("\u2715", "kit-close-x f-ui-700"), th.ink), Ring());
                x.style.backgroundColor = new Color(th.ink.r, th.ink.g, th.ink.b, 0.08f);
                Border(x, th.Line);
                Head.Add(x);
                x.pickingMode = PickingMode.Position;
                x.RegisterCallback<ClickEvent>(_ => (g.Back ?? g.Close)());
            }
            Scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            Scroll.AddToClassList("kit-body");
            Border(Scroll, th.Line);
            Body = ScreenKit.E("kit-body-inner");
            Scroll.Add(Body);
            note = ScreenKit.L("", "kit-note empty f-ui-600");
            Actions = ScreenKit.E("kit-actions");
            Border(Actions, th.Line);
            Card.Add(Head);
            Card.Add(band);
            Card.Add(Scroll);
            Card.Add(Actions);
            g.root.Add(Card);
            g.Scroll = Scroll;
            if (closeLabel != null) ActionButton(closeLabel, () => (g.Back ?? g.Close)(), ScreenKit.Tone.Quiet);
            Body.Add(note);
        }

        static VisualElement Img(string path, string cls)
        {
            var e = ScreenKit.E(cls);
            var t = Hud.Art(path);
            if (t != null) e.style.backgroundImage = new StyleBackground(t);
            return e;
        }
        static T Colour<T>(T l, Color c) where T : VisualElement { l.style.color = c; return l; }
        static void Border(VisualElement e, Color c)
        {
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }
        VisualElement Ring()
        {
            var r = ScreenKit.E("kit-ring");
            Border(r, theme.ink);
            return r;
        }
        VisualElement Into(VisualElement into, VisualElement el)
        {
            var parent = into ?? Body;
            if (parent == Body) Body.Insert(Body.IndexOf(note), el); else parent.Add(el);
            return el;
        }
        void Choice(VisualElement el, Action go)
        {
            screen.Add(el, go);
        }

        /// <summary>Clear the body and its choices before building it again (the actions row stays).</summary>
        public void Rebuild()
        {
            Body.Clear();
            Body.Add(note);
            screen.ClearItems();
            foreach (var (el, go) in fixedItems) screen.Add(el, go);
        }

        /// <summary>Re-read the choices after building (keeps the place).</summary>
        public void Done() => screen.Refresh();

        public Label Section(string title, VisualElement into = null) => (Label)Into(into, Colour(ScreenKit.L(title.ToUpperInvariant(), "kit-h3 f-ui-700"), theme.Dim));
        public Label Copy(string text, bool small = false, VisualElement into = null) =>
            (Label)Into(into, Colour(ScreenKit.L(text, "kit-copy f-ui-400" + (small ? " small" : "")), small ? theme.Dim : new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.78f)));
        public Label Quote(string text, VisualElement into = null)
        {
            var q = Colour(ScreenKit.L(text, "kit-quote f-ui-600"), theme.ink);
            Border(q, theme.accent);
            return (Label)Into(into, q);
        }

        /// <summary>The feedback line (hub-msg): what just happened, or why it didn't. Empty hides it.</summary>
        public void Note(string text, bool bad = false)
        {
            note.text = text ?? "";
            note.EnableInClassList("empty", string.IsNullOrEmpty(text));
            var c = bad ? new Color(232 / 255f, 54 / 255f, 42 / 255f, 1) : theme.accent;
            note.style.backgroundColor = new Color(c.r, c.g, c.b, 0.14f);
            Border(note, new Color(c.r, c.g, c.b, 0.5f));
            note.style.color = theme.ink;
        }

        /// <summary>A pill button. go null: shown, can't be pressed.</summary>
        public VisualElement Button(string label, Action go, ScreenKit.Tone tone = ScreenKit.Tone.Primary, string sub = null, VisualElement into = null)
        {
            var b = MakeButton(label, go, tone, sub);
            if (go == null) b.AddToClassList("disabled");
            Into(into, b);
            return b;
        }

        /// <summary>A button in the actions row at the bottom (stays when the body is rebuilt).</summary>
        public VisualElement ActionButton(string label, Action go, ScreenKit.Tone tone = ScreenKit.Tone.Primary)
        {
            var b = MakeButton(label, null, tone, null);
            Actions.Add(b);
            if (go != null) { fixedItems.Add((b, go)); screen.Add(b, go); }
            return b;
        }

        VisualElement MakeButton(string label, Action go, ScreenKit.Tone tone, string sub)
        {
            var lab = ScreenKit.L(label, "kit-btn-label f-ui-700");
            var b = ScreenKit.E("kit-btn", lab);
            if (!string.IsNullOrEmpty(sub)) b.Add(ScreenKit.L(sub, "kit-btn-sub f-ui-400"));
            b.Add(Ring());
            Color bg = theme.accent, fg = theme.OnAccent, border = Color.clear;
            switch (tone)
            {
                case ScreenKit.Tone.Cost: bg = Color.clear; fg = theme.ink; border = theme.accent; break;
                case ScreenKit.Tone.Danger: bg = Mesh2D.Hex("#d8241a"); fg = Color.white; break;
                case ScreenKit.Tone.Quiet: bg = Color.clear; fg = theme.ink; border = theme.Line; break;
            }
            b.style.backgroundColor = bg;
            Border(b, border);
            foreach (var l in b.Query<Label>().ToList()) l.style.color = fg;
            if (go != null) Choice(b, go);
            return b;
        }

        /// <summary>One thing you can do (vnRow / shopRow): what, a line about it, a price, its button; go null shows the action as a tag.</summary>
        public VisualElement Row(string title, string sub, string price, string action, Action go, ScreenKit.Tone tone = ScreenKit.Tone.Primary, string icon = null, bool owned = false, VisualElement into = null)
        {
            var row = ScreenKit.E("kit-row" + (go == null && action != null ? " off" : ""));
            row.style.backgroundColor = theme.panel;
            Border(row, owned ? theme.accent : theme.Line);
            if (!string.IsNullOrEmpty(icon)) row.Add(Img(icon, "kit-row-icon"));
            var what = ScreenKit.E("kit-what", Colour(ScreenKit.L(title, "kit-what-b f-disp-800"), theme.ink));
            if (!string.IsNullOrEmpty(sub)) what.Add(Colour(ScreenKit.L(sub, "kit-what-s f-ui-400"), theme.Dim));
            row.Add(what);
            if (!string.IsNullOrEmpty(price)) row.Add(Colour(ScreenKit.L(price, "kit-price f-disp-800"), theme.accent));
            if (action != null)
            {
                if (go != null) { var b = MakeButton(action, go, tone, null); row.Add(b); }
                else
                {
                    var tag = Colour(ScreenKit.L(action, "kit-tag f-ui-700"), theme.Dim);
                    tag.style.backgroundColor = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.08f);
                    row.Add(tag);
                }
            }
            return Into(into, row);
        }

        /// <summary>Pill tabs; `pick` gets the index chosen.</summary>
        public VisualElement Tabs(IList<string> labels, int on, Action<int> pick, VisualElement into = null)
        {
            var row = ScreenKit.E("kit-tabs");
            for (int i = 0; i < labels.Count; i++)
            {
                int k = i;
                bool sel = i == on;
                var t = ScreenKit.E("kit-tab", Colour(ScreenKit.L(labels[i], "kit-tab-label f-ui-700"), sel ? theme.OnAccent : theme.ink), Ring());
                t.style.backgroundColor = sel ? theme.accent : theme.panel;
                Border(t, sel ? Color.clear : theme.Line);
                if (sel) t.AddToClassList("on");
                row.Add(t);
                Choice(t, () => pick(k));
            }
            return Into(into, row);
        }

        /// <summary>Quick amounts (vnChips): the chosen one in the accent, `off` ones greyed.</summary>
        public VisualElement Chips(IList<string> labels, int on, Action<int> pick, Func<int, bool> off = null, VisualElement into = null)
        {
            var row = Tabs(labels, on, pick, into);
            if (off != null)
            {
                int i = 0;
                foreach (var c in row.Children()) { if (off(i)) c.AddToClassList("disabled"); i++; }
            }
            return row;
        }

        /// <summary>Big figures in a row (vnStat).</summary>
        public VisualElement Stats(params (string label, string value, bool big)[] stats)
        {
            var row = ScreenKit.E("kit-stats");
            foreach (var s in stats)
            {
                var v = Colour(ScreenKit.L(s.value, "kit-stat-v f-disp-800"), s.big ? theme.accent : theme.ink);
                var st = ScreenKit.E("kit-stat" + (s.big ? " big" : ""), Colour(ScreenKit.L(s.label.ToUpperInvariant(), "kit-stat-k f-ui-700"), theme.Dim), v);
                st.style.backgroundColor = theme.panel;
                Border(st, theme.Line);
                row.Add(st);
            }
            return Into(null, row);
        }

        /// <summary>A labelled stat bar, 0..1 (colour defaults to the accent).</summary>
        public VisualElement Bar(string label, float frac, string value = null, Color? colour = null, VisualElement into = null)
        {
            var fill = ScreenKit.E("kit-bar-fill");
            fill.style.width = Length.Percent(Mathf.Clamp01(frac) * 100);
            fill.style.backgroundColor = colour ?? theme.accent;
            var bar = ScreenKit.E("kit-bar", fill);
            bar.style.backgroundColor = new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.1f);
            var head = ScreenKit.E("kit-bar-head", Colour(ScreenKit.L(label, "kit-bar-k f-ui-600"), theme.ink));
            if (value != null) head.Add(Colour(ScreenKit.L(value, "kit-bar-v f-ui-700"), theme.Dim));
            return Into(into, ScreenKit.E("kit-bar-row", head, bar));
        }

        /// <summary>A raised card (prop-item / rt-item); outlined in the accent when selected; choosable if go is set.</summary>
        public VisualElement Item(bool selected, Action go, bool wide = false, VisualElement into = null, params VisualElement[] kids)
        {
            var c = ScreenKit.E("kit-card-item" + (wide ? " wide" : ""), kids);
            c.style.backgroundColor = theme.panel;
            Border(c, selected ? theme.accent : theme.Line);
            if (go != null) { c.Add(Ring()); Choice(c, go); }
            return Into(into, c);
        }

        /// <summary>A row that wraps (for tiles and cards).</summary>
        public VisualElement Grid(VisualElement into = null) => Into(into, ScreenKit.E("kit-grid"));

        /// <summary>An item tile: its painted icon (Resources/HG path), name, a count badge.</summary>
        public VisualElement Tile(string icon, string name, int count = 1, bool selected = false, Action go = null, VisualElement into = null)
        {
            var t = ScreenKit.E("kit-tile", Img(icon, "kit-tile-img"), Colour(ScreenKit.L(name, "kit-tile-name f-ui-600"), theme.ink));
            if (count > 1) t.Add(ScreenKit.L("\u00d7" + count, "kit-tile-n f-head-800"));
            t.style.backgroundColor = theme.panel;
            Border(t, selected ? theme.accent : theme.Line);
            if (go != null) { t.Add(Ring()); Choice(t, go); }
            return Into(into, t);
        }
    }
}
