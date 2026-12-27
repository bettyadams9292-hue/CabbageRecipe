using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HardGraft.Game.Look;
using HardGraft.Game.UI;
using HardGraft.Game.Areas;
using HardGraft.Game.Money;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Shell
{
    /// <summary>
    /// Making your fighter, and changing how they look (ui/CharacterCreator.ts), in the game's own look: every choice the
    /// web game had, grouped the same, with the person themselves stood in front of a painted Brack street. Mouse, keys or a
    /// pad: the four directions move about, LB / RB change section, and drag (or the triggers) turn them round.
    /// </summary>
    public sealed class CreatorScreen
    {
        public const int Base = 5, Points = 10, Cap = 10;
        static readonly string[] Attrs = { "strength", "speed", "endurance", "agility", "defence", "technique" };
        static readonly Dictionary<string, string> Hints = new Dictionary<string, string>
        {
            { "strength", "Damage, and knocking people off balance. Only training raises it" }, { "speed", "Attack and movement speed" }, { "endurance", "Stamina, its recovery, and health" },
            { "agility", "Side-stepping, and getting up faster" }, { "defence", "Damage taken, blocking cost, health" }, { "technique", "Clean hits and counter timing" },
        };
        static readonly string[][] Clash = { new[] { "cap", "beanie", "bucket_hat", "flat_cap", "headguard" }, new[] { "sunglasses", "glasses", "snood" } };

        /// <summary>The one that's up, for tests.</summary>
        public static CreatorScreen Current { get; private set; }

        readonly GameScreen g = new GameScreen();
        readonly bool making;
        readonly Action<PlayerCharacter, Appearance> done;
        readonly Action cancelled;
        readonly ScreenKit.Theme th = ScreenKit.Themes["gym"];
        readonly PeopleBridge.IStage stage;
        readonly VisualElement tabs, body, foot, views;
        string frame = "full", light = "studio";
        readonly ScrollView scroll;
        readonly Label status, person;
        readonly VisualElement picture;
        readonly List<(VisualElement el, Action go)> fixedItems = new List<(VisualElement, Action)>();
        readonly string[] names, ids;
        public Appearance Look { get; private set; }
        string tab, name = "", background = "estate_scrapper";
        readonly Dictionary<string, float> spent = new Dictionary<string, float>();
        bool closed;

        static Appearance.Options O => LookData.Current.options;

        /// <summary>Can it be shown at all: the lists are here.</summary>
        public static bool Can => PeopleBridge.Ready && Hud.Current != null;

        public static CreatorScreen New(Action<PlayerCharacter, Appearance> done, Action cancelled) => new CreatorScreen(true, Appearance.Default("male"), done, cancelled);
        public static CreatorScreen Edit(Action cancelled = null) =>
            new CreatorScreen(false, PeopleBridge.Mine(), (_, a) => PeopleBridge.Keep(a), cancelled);

        CreatorScreen(bool making, Appearance look, Action<PlayerCharacter, Appearance> done, Action cancelled)
        {
            Current = this;
            this.making = making; this.done = done; this.cancelled = cancelled; Look = look;
            foreach (var a in Attrs) spent[a] = 0;
            if (making) Untrained(look);
            ids = making ? new[] { "body", "face", "hair", "skin", "clothes", "fighter" } : new[] { "body", "face", "hair", "skin", "clothes" };
            names = making ? new[] { "Body", "Face", "Hair", "Skin & ink", "Clothes", "Fighter" } : new[] { "Body", "Face", "Hair", "Skin & ink", "Clothes" };

            var root = g.root;
            root.style.backgroundColor = Mesh2D.Hex("#0b0c0f"); root.style.flexDirection = FlexDirection.Row;
            // Behind them, one of the menu's painted streets, dim, so it's plainly this town.
            var street = Full(); var st = Hud.Art("Menu/street-2");
            if (st != null) { street.style.backgroundImage = new StyleBackground(st); street.style.unityBackgroundImageTintColor = new Color(0.42f, 0.42f, 0.46f, 1); street.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); }
            root.Add(street);
            var floor = Full(); floor.style.backgroundImage = new StyleBackground(HgTex.Vertical("creator-floor", (0, new Color(0, 0, 0, 0.35f)), (0.45f, new Color(0, 0, 0, 0.05f)), (1, new Color(0, 0, 0, 0.72f)))); root.Add(floor);

            // The person, to the right of the panel.
            picture = new VisualElement { pickingMode = PickingMode.Position }; picture.style.position = Position.Absolute; picture.style.left = 700; picture.style.right = 0; picture.style.top = 0; picture.style.bottom = 0;
            root.Add(picture);
            stage = PeopleBridge.NewStage?.Invoke();
            picture.RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect));
            bool held = false; float from = 0;
            picture.RegisterCallback<PointerDownEvent>(e => { held = true; from = e.position.x; picture.CapturePointer(e.pointerId); });
            picture.RegisterCallback<PointerMoveEvent>(e => { if (!held) return; stage?.Turn((from - e.position.x) * 0.45f); from = e.position.x; });
            picture.RegisterCallback<PointerUpEvent>(e => { held = false; picture.ReleasePointer(e.pointerId); });
            picture.RegisterCallback<WheelEvent>(e => { stage?.Zoom(-e.delta.y * 0.06f); e.StopPropagation(); });
            person = ScreenKit.L("", "kit-title f-disp-900"); person.style.position = Position.Absolute; person.style.right = 44; person.style.bottom = 74; person.style.color = Color.white; person.style.fontSize = 44; person.style.unityTextAlign = TextAnchor.LowerRight;
            root.Add(person);
            var hint = ScreenKit.L("Drag to turn  \u00b7  wheel to zoom", "f-ui-600"); hint.style.position = Position.Absolute; hint.style.right = 46; hint.style.bottom = 50; hint.style.color = new Color(1, 1, 1, 0.6f); hint.style.fontSize = 13;
            root.Add(hint);

            views = new VisualElement(); views.style.position = Position.Absolute; views.style.left = 726; views.style.bottom = 36; root.Add(views);

            // The panel.
            var panel = new VisualElement(); var ps = panel.style; ps.width = 700; ps.height = Length.Percent(100); ps.backgroundColor = new Color(th.bg.r, th.bg.g, th.bg.b, 0.95f); ps.borderRightWidth = 1; ps.borderRightColor = th.Line; ps.flexShrink = 0;
            var logo = new VisualElement(); var lt = Hud.Art("Menu/logo");
            if (lt != null) { logo.style.backgroundImage = new StyleBackground(lt); logo.style.height = 54; logo.style.width = 54f * lt.width / Mathf.Max(1, lt.height); logo.style.marginLeft = 26; logo.style.marginTop = 24; logo.style.flexShrink = 0; panel.Add(logo); }
            var head = new VisualElement(); head.style.paddingLeft = 28; head.style.paddingTop = 12; head.style.paddingBottom = 12; head.style.flexShrink = 0;
            head.Add(Ink(ScreenKit.L(making ? "NEW GAME" : "YOUR LOOK", "kit-kicker f-ui-700"), th.accent));
            head.Add(Ink(ScreenKit.L(making ? "Create your fighter" : "Change your look", "kit-title f-disp-900"), th.ink));
            panel.Add(head);
            var band = new VisualElement(); band.style.height = 8; band.style.flexShrink = 0; band.style.backgroundImage = new StyleBackground(th.Band); panel.Add(band);
            tabs = new VisualElement(); tabs.AddToClassList("kit-tabs"); tabs.style.paddingLeft = 28; tabs.style.paddingTop = 14; tabs.style.marginBottom = 0; tabs.style.flexShrink = 0; panel.Add(tabs);
            scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; scroll.style.flexGrow = 1; scroll.style.flexShrink = 1; scroll.style.minHeight = 0; scroll.style.overflow = Overflow.Hidden; scroll.contentContainer.style.flexShrink = 0;
            body = new VisualElement(); body.style.paddingLeft = 28; body.style.paddingRight = 28; body.style.paddingTop = 4; body.style.paddingBottom = 24; scroll.Add(body); panel.Add(scroll); g.Scroll = scroll;
            status = Ink(ScreenKit.L("", "f-ui-600"), th.ink); status.style.fontSize = 14; status.style.paddingLeft = 28; status.style.paddingBottom = 6; status.style.flexShrink = 0; panel.Add(status);
            foot = new VisualElement(); foot.AddToClassList("kit-actions"); foot.style.paddingLeft = 20; foot.style.paddingRight = 28; foot.style.paddingBottom = 22; foot.style.paddingTop = 14; foot.style.marginTop = 0; foot.style.flexShrink = 0; body.style.flexShrink = 0; Edge(foot, th.Line); panel.Add(foot);
            root.Add(panel);
            g.Back = Back;
            stage?.Show(Look);
            Hud.Current.Open(g);
            root.schedule.Execute(Tick).Every(16);
            Go(ids[0]);
        }

        // ---------------------------------------------------------------- the picture
        void Fit(Rect r)
        {
            if (stage == null || float.IsNaN(r.width) || r.width < 2) return;
            float k = Mathf.Clamp(Screen.height / Mathf.Max(1, g.root.resolvedStyle.height), 0.5f, 2f);
            stage.Size(Mathf.RoundToInt(r.width * k), Mathf.RoundToInt(r.height * k));
        }

        void Tick()
        {
            if (closed || stage == null) return;
            var t = stage.Picture;
            if (t is RenderTexture rt && picture.style.backgroundImage.value.renderTexture != rt) picture.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(rt));
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null) return;
            float turn = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            if (Mathf.Abs(turn) > 0.1f) stage.Turn(turn * 150 * Time.unscaledDeltaTime);
        }

        void Shut() { closed = true; if (Current == this) Current = null; stage?.End(); g.Close(); }
        void Back()
        {
            int i = Array.IndexOf(ids, tab);
            if (making && i > 0) { Go(ids[i - 1]); return; }
            Shut(); cancelled?.Invoke();
        }

        void Changed(bool rebuild = false) { stage?.Show(Look); if (rebuild) Build(); }

        // ---------------------------------------------------------------- pages
        public void Go(string id)
        {
            tab = id; status.text = "";
            frame = id == "face" || id == "hair" ? "face" : id == "skin" ? "upper" : "full"; stage?.Frame(frame);
            Build(); scroll.scrollOffset = Vector2.zero;
        }

        void Build()
        {
            tabs.Clear(); body.Clear(); foot.Clear(); g.ClearItems(); if (status != null && Left == 0 && status.text.StartsWith("Spend your last")) status.text = "";
            for (int i = 0; i < ids.Length; i++)
            {
                int k = i; bool on = ids[i] == tab;
                var t = Pill(names[i], on, () => Go(ids[k])); t.AddToClassList("kit-tab"); if (on) t.AddToClassList("on"); tabs.Add(t);
            }
            switch (tab)
            {
                case "body": BodyPage(); break;
                case "face": FacePage(); break;
                case "hair": HairPage(); break;
                case "skin": SkinPage(); break;
                case "clothes": ClothesPage(); break;
                case "fighter": FighterPage(); break;
            }
            foreach (var e in body.Children()) e.style.flexShrink = 0;
            Views();
            FootButton(making && tab != ids[0] ? "Previous" : "Back", Back, false);
            FootButton("Random look", () => { var worn = Look; Look = Appearance.Random(() => UnityEngine.Random.value * 0.999999, Look.body); Untrained(Look, making ? null : worn); KeepOwned(worn); Changed(true); }, false);
            FootButton(!making ? "Save look" : tab == "fighter" ? "Create fighter" : "Next", Forward, true);
            person.text = making ? (name.Length > 0 ? name : "") : GameSession.Character != null ? GameSession.Character.name : "";
            g.Refresh();
        }

        /// <summary>For tests: the button at the bottom right.</summary>
        public void Press() => Forward();
        /// <summary>For tests: is the person still being dressed.</summary>
        public bool Busy => stage != null && stage.Busy;
        public void Dress(Action<Appearance> change) { change(Look); Changed(true); }
        public void Spend(string attr, float n) { if (attr != "strength") spent[attr] = n; Build(); }
        public float Put(string attr) => spent[attr];
        public void Call(string who) { name = who; Build(); }

        /// <summary>Under the picture: how close, which side, what light.</summary>
        void Views()
        {
            views.Clear(); if (stage == null) return;
            VisualElement Row() { var r = new VisualElement(); r.style.flexDirection = FlexDirection.Row; views.Add(r); return r; }
            var near = Row(); foreach (var (id, label) in new[] { ("full", "Full body"), ("upper", "Top half"), ("face", "Face"), ("feet", "Shoes") }) { var k = id; near.Add(Pill(label, frame == k, () => { frame = k; stage.Frame(k); Build(); })); }
            var side = Row(); foreach (var (deg, label) in new[] { (18f, "Front"), (90f, "Side"), (180f, "Back") }) { var k = deg; side.Add(Pill(label, false, () => stage.Facing(k))); }
            foreach (var (id, label) in new[] { ("studio", "Studio light"), ("street", "Street light"), ("daylight", "Daylight") }) { var k = id; var p = Pill(label, light == k, () => { light = k; stage.Light(k); Build(); }); if (k == "studio") p.style.marginLeft = 18; side.Add(p); }
        }
        /// <summary>For tests.</summary>
        public void See(string part, float turn, string lamp) { frame = part; light = lamp; stage?.Frame(part); stage?.Facing(turn); stage?.Light(lamp); Build(); }

        void Forward()
        {
            if (!making) { var keep = Look; Shut(); done?.Invoke(null, keep); return; }
            int i = Array.IndexOf(ids, tab);
            if (tab != "fighter") { Go(ids[i + 1]); return; }
            int left = Left;
            if (left > 0) { status.text = $"Spend your last {left} attribute point{(left == 1 ? "" : "s")} first."; status.style.color = Mesh2D.Hex("#ff6a5e"); return; }
            ItemData.Backgrounds.TryGetValue(background, out var bg);
            var look = Appearance.Sanitise(Newtonsoft.Json.Linq.JObject.Parse(Look.ToJson()));
            var c = new PlayerCharacter
            {
                name = Clean(name), background = background, allocated = new Dictionary<string, float>(spent), appearance = Newtonsoft.Json.Linq.JObject.Parse(look.ToJson()),
                money = bg != null ? bg.startingMoney : 40, styleRanks = bg != null ? new Dictionary<string, int>(bg.styleRanks) : new Dictionary<string, int>(), createdAt = DateTime.UtcNow.ToString("o"),
            };
            Shut(); done?.Invoke(c, look);
        }

        public static string Clean(string raw)
        {
            var n = Regex.Replace(Regex.Replace(raw ?? "", @"[^\p{L}\p{N} '\-.]", ""), @"\s+", " ").Trim();
            if (n.Length > 16) n = n.Substring(0, 16);
            return n.Length > 0 ? n : "Grafter";
        }

        // ---------------------------------------------------------------- what you've got to wear
        /// <summary>Clothes you don't own yet aren't on the list: a new fighter has the starter ones, and you what's in your bag.</summary>
        bool Has(string slot, string id)
        {
            string worn = slot == "top" ? Look.top : slot == "bottoms" ? Look.bottoms : slot == "shoes" ? Look.shoes : null;
            if (worn == id || (slot == "acc" && Look.accessories.Contains(id))) return true;
            var start = slot == "top" ? O.starterTops : slot == "bottoms" ? O.starterBottoms : slot == "shoes" ? O.starterShoes : O.starterAccessories;
            return start.Contains(id) || (!making && Owned.Contains(slot + ":" + id));
        }
        HashSet<string> owned;
        HashSet<string> Owned
        {
            get
            {
                if (owned != null) return owned; owned = new HashSet<string>();
                var mine = PeopleBridge.Mine(); owned.Add("top:" + mine.top); owned.Add("bottoms:" + mine.bottoms); owned.Add("shoes:" + mine.shoes); foreach (var x in mine.accessories) owned.Add("acc:" + x);
                return owned;
            }
        }
        /// <summary>Nobody starts with muscle, and changing your look doesn't change what you've got.</summary>
        public const double UNTRAINED = 0.2;
        static void Untrained(Appearance a, Appearance was = null)
        {
            a.muscle = was != null ? was.muscle : UNTRAINED; if (a.detail == null && was?.detail == null) return; a.detail = a.detail ?? new Dictionary<string, double>();
            foreach (var k in new[] { "chest-muscle", "back-muscle", "arm-muscle" }) if (was?.detail != null && was.detail.TryGetValue(k, out var v)) a.detail[k] = v; else a.detail.Remove(k);
        }
        /// <summary>The dice may dress you in things you can't have yet: those go back to what you had on.</summary>
        void KeepOwned(Appearance was)
        {
            if (!O.starterTops.Contains(Look.top) && !Owned.Contains("top:" + Look.top)) { Look.top = was.top; }
            if (!O.starterBottoms.Contains(Look.bottoms) && !Owned.Contains("bottoms:" + Look.bottoms)) Look.bottoms = was.bottoms;
            if (!O.starterShoes.Contains(Look.shoes) && !Owned.Contains("shoes:" + Look.shoes)) Look.shoes = was.shoes;
            Look.accessories = Look.accessories.Where(x => O.starterAccessories.Contains(x) || Owned.Contains("acc:" + x)).ToList();
        }

        // ---------------------------------------------------------------- the pages themselves
        void BodyPage()
        {
            Pick("Body", new[] { "male", "female" }, Look.body, v =>
            {
                var d = Appearance.Default(v); Look.height = d.height; Look.body = v; if (v == "female") { Look.facialHair = "none"; if (Look.top == "none") Look.top = "vest"; }
                Changed(true);
            });
            Slide("Weight", () => Look.weight, v => Look.weight = v, 0, 1, 0.05, v => Mathf.RoundToInt((float)v * 100) + "%");
            Slide("Height", () => Look.height, v => Look.height = v, 0.93, 1.07, 0.01, v => Mathf.RoundToInt(177 * (float)v) + " cm");
            Heading("Shape"); Details(O.detailBody.Where(d => !d[0].EndsWith("-muscle")).ToArray());
            Say("Height and build are only looks. Muscle and strength can’t be picked: you train for them.");
        }
        void FacePage()
        {
            var f = Look.face;
            Face("Head width", () => f.headWidth, v => f.headWidth = v); Face("Jaw", () => f.jaw, v => f.jaw = v); Face("Nose", () => f.nose, v => f.nose = v);
            Face("Brow", () => f.brow, v => f.brow = v); Face("Eye spacing", () => f.eyeSpacing, v => f.eyeSpacing = v); Face("Ears", () => f.ears, v => f.ears = v);
            Swatches("Eyes", FromAppearance.Eyes, Look.eyeColour ?? FromAppearance.EyeColour(Look.skinTone, Look.face), v => { Look.eyeColour = v; Changed(true); });
            Heading("Fine detail"); Details(O.detailFace);
            Wide("Random face", () =>
            {
                var r = Appearance.Random(() => UnityEngine.Random.value * 0.999999, Look.body); Look.face = r.face; Look.detail = Look.detail ?? new Dictionary<string, double>();
                foreach (var d in O.detailFace) Look.detail[d[0]] = Math.Round((UnityEngine.Random.value * 1.2 - 0.6) * 10) / 10;
                Changed(true);
            });
        }
        void HairPage()
        {
            Pick("Hairstyle", O.hair, Look.hair, v => { Look.hair = v; Changed(true); });
            Swatches("Hair colour", O.hairColours, Look.hairColour, v => { Look.hairColour = v; Changed(true); });
            Slide("Greying", () => Look.greying, v => Look.greying = v, 0, 1, 0.05, v => Mathf.RoundToInt((float)v * 100) + "%");
            if (Look.body == "male") Pick("Facial hair", O.facialHair, Look.facialHair, v => { Look.facialHair = v; Changed(true); }); else Say("Facial hair is on the male body.");
        }
        void SkinPage()
        {
            Swatches("Skin tone", O.skinTones, Look.skinTone, v => { Look.skinTone = v; Changed(true); });
            Heading("Tattoos");
            foreach (var slot in O.tattooSlots) { var s = slot; Cycle(O.Label(s), O.tattooDesigns.Where(d => d != "sleeve" || s.Contains("Arm")).ToArray(), () => Look.tattoos.TryGetValue(s, out var d) ? d : "none", v => Look.tattoos[s] = v); }
            Swatches("Ink colour", O.inkColours, Look.inkColour, v => { Look.inkColour = v; Changed(true); });
            Say("Tattoos show where your clothes don\u2019t cover. Try a vest or T-shirt.");
            Heading("Scars");
            Cycle("Face", O.faceScars, () => Look.faceScar, v => Look.faceScar = v); Cycle("Arms", O.armScars, () => Look.armScar, v => Look.armScar = v);
        }
        void ClothesPage()
        {
            Pick("Top", O.tops.Where(t => (Look.body == "male" || t != "none") && Has("top", t)).ToArray(), Look.top, v => { Look.top = v; Changed(true); }, v => v == "none" ? "Bare chest" : O.Label(v));
            Swatches("Top colour", O.clothingColours, Look.topColour, v => { Look.topColour = v; Changed(true); });
            Pick("Bottoms", O.bottoms.Where(t => Has("bottoms", t)).ToArray(), Look.bottoms, v => { Look.bottoms = v; Changed(true); });
            Swatches("Bottoms colour", O.clothingColours, Look.bottomsColour, v => { Look.bottomsColour = v; Changed(true); });
            Pick("Shoes", O.shoes.Where(t => Has("shoes", t)).ToArray(), Look.shoes, v => { Look.shoes = v; Changed(true); });
            Swatches("Shoes colour", O.clothingColours, Look.shoesColour, v => { Look.shoesColour = v; Changed(true); });
            Heading("Accessories");
            var row = Wrap();
            foreach (var x in O.accessories.Where(x => Has("acc", x)))
            {
                var id = x; bool on = Look.accessories.Contains(id);
                row.Add(Pill(O.Label(id), on, () =>
                {
                    var clash = Clash.FirstOrDefault(c => c.Contains(id)) ?? new string[0];
                    Look.accessories = Look.accessories.Where(y => y != id && !(!on && clash.Contains(y))).ToList(); if (!on) Look.accessories.Add(id);
                    Changed(true);
                }));
            }
            Pick("Metal", new[] { "gold", "silver" }, Look.chainColour, v => { Look.chainColour = v; Changed(true); }, v => v == "gold" ? "Gold" : "Silver");
            Say("These are your own clothes. Jackets, trainers, chains and more are sold on the High Street, or found.");
        }

        int Left => Points - (int)spent.Values.Sum();
        void FighterPage()
        {
            Heading("Name");
            var box = new TextField { maxLength = 16, value = name }; box.style.height = 48; box.style.fontSize = 20; box.style.marginLeft = 0; box.style.marginRight = 0;
            var input = box.Q(TextField.textInputUssName); if (input != null) { input.style.height = 46; input.style.backgroundColor = th.panel; input.style.color = th.ink; Edge(input, th.Line); Round(input, 12); input.style.paddingLeft = 14; }
            box.RegisterValueChangedCallback(e => { name = e.newValue ?? ""; person.text = name; });
            // Typing is typing: the game's own keys (WASD, Escape) leave it alone.
            box.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode != KeyCode.Escape && e.keyCode != KeyCode.Tab) e.StopPropagation(); }, TrickleDown.NoTrickleDown);
            if (name.Length == 0) box.textEdition.placeholder = "Your fighting name";
            body.Add(box); g.Add(box, () => box.Focus());

            Heading("Background");
            foreach (var bg in ItemData.Backgrounds.Values)
            {
                var b = bg; bool on = b.id == background;
                var card = new VisualElement(); card.AddToClassList("kit-card-item"); card.style.width = Length.Percent(100); card.style.marginRight = 0; card.style.marginBottom = 8; card.style.paddingLeft = 16; card.style.paddingRight = 16; card.style.paddingTop = 11; card.style.paddingBottom = 11;
                card.style.backgroundColor = on ? new Color(th.accent.r, th.accent.g, th.accent.b, 0.16f) : th.panel; Edge(card, on ? th.accent : th.Line);
                var top = new VisualElement(); top.style.flexDirection = FlexDirection.Row; top.style.justifyContent = Justify.SpaceBetween;
                var t = Ink(ScreenKit.L(b.name, "f-disp-800"), th.ink); t.style.fontSize = 18; top.Add(t);
                var m = Ink(ScreenKit.L("\u00a3" + b.startingMoney, "f-disp-800"), th.accent); m.style.fontSize = 18; top.Add(m); card.Add(top);
                var s = Ink(ScreenKit.L(b.blurb, "f-ui-400"), th.Dim); s.style.fontSize = 13.5f; s.style.whiteSpace = WhiteSpace.Normal; card.Add(s);
                var plus = Ink(ScreenKit.L(string.Join("   ", b.bonus.Where(q => q.Value > 0).Select(q => "+" + q.Value + " " + q.Key)), "f-ui-700"), th.ink); plus.style.fontSize = 13; plus.style.marginTop = 4; card.Add(plus);
                card.Add(Ring(14)); card.pickingMode = PickingMode.Position; body.Add(card); g.Add(card, () => { background = b.id; Build(); });
            }
            Heading($"Attributes  \u00b7  {Left} point{(Left == 1 ? "" : "s")} left");
            ItemData.Backgrounds.TryGetValue(background, out var mine);
            foreach (var x in Attrs)
            {
                var a = x; float extra = mine != null && mine.bonus.TryGetValue(a, out var e) ? e : 0;
                Step(char.ToUpperInvariant(a[0]) + a.Substring(1), Hints[a], () => (Base + spent[a]) / Cap, () => (Base + spent[a] + extra).ToString("0") + (extra > 0 ? "  (+" + extra + ")" : ""),
                    spent[a] > 0 ? () => { spent[a]--; Build(); } : (Action)null, a != "strength" && Left > 0 && Base + spent[a] < Cap ? () => { spent[a]++; Build(); } : (Action)null, null);
            }
        }

        // ---------------------------------------------------------------- the parts
        static VisualElement Full() { var e = new VisualElement { pickingMode = PickingMode.Ignore }; var s = e.style; s.position = Position.Absolute; s.left = s.top = s.right = s.bottom = 0; return e; }
        static T Ink<T>(T l, Color c) where T : VisualElement { l.style.color = c; return l; }
        static void Edge(VisualElement e, Color c) { var s = e.style; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = c; s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 1; }
        static void Round(VisualElement e, float r) { var s = e.style; s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = r; }
        VisualElement Ring(float radius)
        {
            var r = new VisualElement { pickingMode = PickingMode.Ignore }; r.AddToClassList("kit-ring"); var s = r.style; s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = th.ink; Round(r, radius); return r;
        }
        void Heading(string t) { var l = Ink(ScreenKit.L(t.ToUpperInvariant(), "kit-h3 f-ui-700"), th.Dim); l.style.marginTop = 18; body.Add(l); }
        void Say(string t) { var l = Ink(ScreenKit.L(t, "kit-copy f-ui-400 small"), th.Dim); l.style.marginTop = 10; body.Add(l); }
        VisualElement Wrap() { var r = new VisualElement(); r.style.flexDirection = FlexDirection.Row; r.style.flexWrap = UnityEngine.UIElements.Wrap.Wrap; r.style.flexShrink = 0; body.Add(r); return r; }

        VisualElement Pill(string label, bool on, Action go)
        {
            var l = Ink(ScreenKit.L(label, "f-ui-700"), on ? th.OnAccent : th.ink); l.style.fontSize = 14;
            var t = new VisualElement(); t.Add(l); t.Add(Ring(20)); var s = t.style; s.paddingLeft = s.paddingRight = 15; s.paddingTop = s.paddingBottom = 9; s.marginRight = 7; s.marginBottom = 7; s.backgroundColor = on ? th.accent : th.panel; Round(t, 18); Edge(t, on ? Color.clear : th.Line);
            t.pickingMode = PickingMode.Position; g.Add(t, go); return t;
        }

        void Pick(string title, string[] list, string now, Action<string> pick, Func<string, string> label = null)
        {
            Heading(title); var row = Wrap();
            foreach (var x in list) { var v = x; row.Add(Pill(label != null ? label(v) : O.Label(v), v == now, () => pick(v))); }
        }

        void Swatches(string title, string[] list, string now, Action<string> pick)
        {
            Heading(title); var row = Wrap();
            foreach (var x in list)
            {
                var v = x; var t = new VisualElement(); var s = t.style; s.width = s.height = 42; s.marginRight = 9; s.marginBottom = 9; s.backgroundColor = UnityColour(v); Round(t, 21); bool on = string.Equals(v, now, StringComparison.OrdinalIgnoreCase);
                Edge(t, on ? Color.white : th.Line); if (on) s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 3;
                t.Add(Ring(26)); t.pickingMode = PickingMode.Position; g.Add(t, () => pick(v)); row.Add(t);
            }
        }
        static Color UnityColour(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.grey;

        void Details(string[][] list)
        {
            Look.detail = Look.detail ?? new Dictionary<string, double>();
            foreach (var d in list) { var k = d[0]; Face(d[1], () => Look.detail.TryGetValue(k, out var v) ? v : 0, v => Look.detail[k] = v); }
        }
        void Face(string label, Func<double> get, Action<double> set) => Slide(label, get, set, -1, 1, 0.1, v => v > 0.001 ? "+" + Math.Round(v * 100) : Math.Round(v * 100).ToString());

        void Slide(string label, Func<double> get, Action<double> set, double lo, double hi, double step, Func<double, string> say)
        {
            void To(double v) { set(Math.Round(Math.Min(hi, Math.Max(lo, v)) / step) * step); Changed(); }
            Step(label, null, () => (float)((get() - lo) / (hi - lo)), () => say(get()), () => To(get() - step), () => To(get() + step), f => To(lo + f * (hi - lo)));
        }

        void Cycle(string label, string[] list, Func<string> get, Action<string> set)
        {
            void By(int d) { int i = Array.IndexOf(list, get()); set(list[((i < 0 ? 0 : i) + d + list.Length) % list.Length]); Changed(); }
            Step(label, null, null, () => O.Label(get()), () => By(-1), () => By(1), null, true);
        }

        /// <summary>A name, less, how much, more. Pressing either changes it in place; the bar can be pressed or dragged.</summary>
        void Step(string label, string sub, Func<float> frac, Func<string> say, Action less, Action more, Action<float> to, bool arrows = false)
        {
            var row = new VisualElement(); var rs = row.style; rs.flexDirection = FlexDirection.Row; rs.alignItems = Align.Center; rs.minHeight = 46; rs.marginBottom = 6; rs.paddingLeft = 14; rs.paddingRight = 7; rs.backgroundColor = th.panel; Round(row, 14); Edge(row, th.Line); rs.flexShrink = 0;
            var what = new VisualElement(); what.style.width = sub == null ? 176 : 262; what.style.flexShrink = 0; what.style.paddingTop = what.style.paddingBottom = 5;
            var l = Ink(ScreenKit.L(label, "f-ui-600"), th.ink); l.style.fontSize = 15; what.Add(l);
            if (sub != null) { var s = Ink(ScreenKit.L(sub, "f-ui-400"), th.Dim); s.style.fontSize = 12; s.style.whiteSpace = WhiteSpace.Normal; what.Add(s); }
            row.Add(what);
            Label value = null; VisualElement fill = null, knob = null;
            void Read()
            {
                value.text = say();
                if (fill == null) return; float f = Mathf.Clamp01(frac());
                fill.style.width = Length.Percent(f * 100); if (knob != null) knob.style.left = Length.Percent(f * 100);
            }
            VisualElement Press(string sign, Action go)
            {
                var b = new VisualElement(); var s = b.style; s.width = s.height = 34; s.alignItems = Align.Center; s.justifyContent = Justify.Center; s.backgroundColor = th.Raise; s.flexShrink = 0; Round(b, 17); Edge(b, th.Line);
                var t = Ink(ScreenKit.L(sign, "f-ui-700"), th.ink); t.style.fontSize = 19; b.Add(t); b.Add(Ring(21)); b.pickingMode = PickingMode.Position;
                if (go == null) { b.style.opacity = 0.35f; b.AddToClassList("disabled"); } else g.Add(b, () => { go(); if (row.panel != null) Read(); });
                return b;
            }
            row.Add(Press(arrows ? "\u2039" : "\u2212", less));
            value = Ink(ScreenKit.L("", "f-ui-700"), th.ink); value.style.fontSize = 14; value.style.unityTextAlign = TextAnchor.MiddleCenter;
            if (frac != null)
            {
                var bar = new VisualElement { pickingMode = PickingMode.Position }; bar.style.flexGrow = 1; bar.style.height = 34; bar.style.marginLeft = 14; bar.style.marginRight = 14; bar.style.justifyContent = Justify.Center;
                var line = new VisualElement { pickingMode = PickingMode.Ignore }; line.style.height = 6; line.style.backgroundColor = new Color(th.ink.r, th.ink.g, th.ink.b, 0.14f); Round(line, 3); bar.Add(line);
                fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.style.height = 6; fill.style.backgroundColor = th.accent; Round(fill, 3); line.Add(fill);
                if (to != null)
                {
                    knob = new VisualElement { pickingMode = PickingMode.Ignore }; knob.style.position = Position.Absolute; knob.style.width = knob.style.height = 16; knob.style.top = -5; knob.style.marginLeft = -8; knob.style.backgroundColor = Color.white; Round(knob, 8); line.Add(knob);
                    bool held = false; void At(Vector3 p) { to(Mathf.Clamp01((line.WorldToLocal(p).x) / Mathf.Max(1, line.resolvedStyle.width))); Read(); }
                    bar.RegisterCallback<PointerDownEvent>(e => { held = true; bar.CapturePointer(e.pointerId); At(e.position); e.StopPropagation(); });
                    bar.RegisterCallback<PointerMoveEvent>(e => { if (held) At(e.position); });
                    bar.RegisterCallback<PointerUpEvent>(e => { held = false; bar.ReleasePointer(e.pointerId); });
                }
                row.Add(bar); value.style.width = sub == null ? 62 : 74; row.Add(value);
            }
            else { value.style.flexGrow = 1; row.Add(value); }
            row.Add(Press(arrows ? "\u203a" : "+", more));
            body.Add(row); Read();
        }

        void Wide(string label, Action go)
        {
            var b = Pill(label, false, go); b.style.alignSelf = Align.FlexStart; b.style.marginTop = 12; body.Add(b);
        }

        void FootButton(string label, Action go, bool main)
        {
            var l = Ink(ScreenKit.L(label, "kit-btn-label f-ui-700"), main ? th.OnAccent : th.ink); var b = new VisualElement(); b.AddToClassList("kit-btn"); b.Add(l); b.Add(Ring(28)); b.style.minHeight = 46; Round(b, 23);
            b.style.backgroundColor = main ? th.accent : Color.clear; Edge(b, main ? Color.clear : th.Line); b.pickingMode = PickingMode.Position; foot.Add(b); g.Add(b, go);
        }
    }
}
