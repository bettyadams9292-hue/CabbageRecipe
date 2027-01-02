using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.UI;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HardGraft.Game
{
    /// <summary>A result card (ui/outcome.ts): knocked out, nicked, a job done or failed, a boss down.</summary>
    public sealed class Outcome
    {
        public string tone = "loss";   // loss | win | info
        public string kicker, title, lead, note;
        public readonly List<(string label, string value, string mood)> rows = new List<(string, string, string)>();
        public readonly List<(string label, string sub, Action go)> actions = new List<(string, string, Action)>();
    }

    /// <summary>
    /// Full-screen menus over the game: the story pause menu (hub.ts storyPauseMenu), result cards (outcome.ts),
    /// and the Controls and Moves panels (screens.ts controlsScreen, moveList.ts). One at a time, on a stack:
    /// Back pops. While one is open the HUD hides, the game is paused and the mouse is free.
    /// </summary>
    public sealed partial class Hud
    {
        sealed class Screen
        {
            public VisualElement el;
            public List<VisualElement> items = new List<VisualElement>();
            public List<Action> acts = new List<Action>();
            public int focus;
            public Action back;
            public ScrollView scroll;
            public MenuAction? key;
            /// <summary>The frame it came up: the press that opened it isn't also a press in it.</summary>
            public int opened = -1;
            /// <summary>What's had its mouse hooked up: a page that rebuilds round a button mustn't make it fire twice.</summary>
            public readonly HashSet<VisualElement> wired = new HashSet<VisualElement>();
        }
        readonly List<Screen> stack = new List<Screen>();
        bool screenOpen;
        float savedTimeScale = 1;
        public bool ScreenOpen => stack.Count > 0;

        /// <summary>
        /// Open a system's screen over the game (paused while it's up), or on top of the screen that's open. Keyboard,
        /// pad and mouse work its items the way they work the pause menu.
        /// </summary>
        public void Open(GameScreen g)
        {
            var s = new Screen { el = g.root, back = g.Back ?? Pop, scroll = g.Scroll, key = g.Key };
            g.root.AddToClassList("screen");
            g.changed = () =>
            {
                s.items.Clear(); s.acts.Clear();
                s.wired.RemoveWhere(e => e.panel == null && !g.root.Contains(e));
                s.scroll = g.Scroll;
                foreach (var (el, go) in g.Items) Item(s, el, go);
                if (stack.Contains(s)) Focus(s, Mathf.Min(s.focus, Mathf.Max(0, s.items.Count - 1)));
            };
            g.close = () => { if (stack.Count > 0 && stack[stack.Count - 1] == s) Pop(); else { s.el.RemoveFromHierarchy(); stack.Remove(s); } };
            g.changed();
            s.focus = Mathf.Max(0, s.items.FindIndex(e => !e.parent.ClassListContains("kit-actions")));   // the first thing on the page, not its Back button
            Push(s);
        }

        void Push(Screen s)
        {
            if (!built) Build();
            if (stack.Count > 0) stack[stack.Count - 1].el.style.display = DisplayStyle.None;
            s.opened = Time.frameCount;
            stack.Add(s);
            Core.ControlMode.MenuOpen = true;
            screensEl.Add(s.el);
            screensEl.pickingMode = PickingMode.Position;
            if (!screenOpen)
            {
                screenOpen = true;
                savedTimeScale = Time.timeScale;
                if (Application.isPlaying) Time.timeScale = 0;
            }
            Focus(s, s.focus);
        }

        void Pop()
        {
            if (stack.Count == 0) return;
            stack[stack.Count - 1].el.RemoveFromHierarchy();
            stack.RemoveAt(stack.Count - 1);
            if (stack.Count > 0) stack[stack.Count - 1].el.style.display = DisplayStyle.Flex;
            else CloseAll();
        }

        /// <summary>Close every screen and go back to the game.</summary>
        public void CloseAll()
        {
            foreach (var s in stack) s.el.RemoveFromHierarchy();
            stack.Clear();
            Core.ControlMode.MenuOpen = false;
            if (!screenOpen) return;
            screenOpen = false;
            screensEl.pickingMode = PickingMode.Ignore;
            if (Application.isPlaying)
            {
                Time.timeScale = savedTimeScale <= 0 ? 1 : savedTimeScale;
            }
        }

        void Focus(Screen s, int i, bool scroll = true)
        {
            if (s.items.Count == 0) return;
            if (s.opened >= 0 && s.opened != Time.frameCount && i != s.focus) Sound.Sounds.Play("ui_move", 0.14f, 1, 0, 0.05f);
            s.focus = (i + s.items.Count) % s.items.Count;
            for (int k = 0; k < s.items.Count; k++) s.items[k].EnableInClassList("focused", k == s.focus);
            // Only what's in the scrolling part (a page's Back button is under it: asking for that threw).
            if (scroll && s.scroll != null && s.scroll.contentContainer.Contains(s.items[s.focus])) s.scroll.ScrollTo(s.items[s.focus]);
        }

        void Item(Screen s, VisualElement el, Action go)
        {
            s.items.Add(el);
            s.acts.Add(go);
            el.pickingMode = PickingMode.Position;
            if (!s.wired.Add(el)) return;
            el.RegisterCallback<PointerEnterEvent>(_ => { int i = s.items.IndexOf(el); if (i >= 0) Focus(s, i, false); });
            el.RegisterCallback<ClickEvent>(_ => { int i = s.items.IndexOf(el); if (i < 0) return; Sound.Sounds.Play("ui_confirm", 0.32f, 1, 0, 0.02f); s.acts[i]?.Invoke(); });
        }

        /// <summary>Keys and pad for the open screen: up / down to choose, Enter or Space to press, Esc to go back.</summary>
        void UpdateScreens(float dt)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            // The game's own input (PlayerInput.OnMenu / MenuPressed) when there is one: Esc is Back, and Back with
            // nothing open pauses (Game.ts); Start pauses. Without it (previews), the raw keys.
            var input = Application.isPlaying ? PlayerInput.Current : null;
            bool Menu(MenuAction a) => input != null && input.MenuPressed(a);
            bool esc = input != null ? Menu(MenuAction.Back) : kb != null && kb.escapeKey.wasPressedThisFrame || pad != null && pad.buttonEast.wasPressedThisFrame;
            bool pausePressed = input != null ? Menu(MenuAction.Pause) : pad != null && pad.startButton.wasPressedThisFrame;
            PadHint(stack.Count > 0 ? stack[stack.Count - 1] : null);
            if (stack.Count == 0)
            {
                if ((esc || pausePressed) && Application.isPlaying && world != null && world.Player != null)
                {
                    input?.Flush();
                    OpenPause();
                }
                return;
            }
            var s = stack[stack.Count - 1];
            if (s.opened == Time.frameCount) return;
            if (s.key.HasValue && Menu(s.key.Value)) { CloseAll(); return; }
            if (esc || pausePressed && s.back == (Action)CloseAll) { (s.back ?? Pop)(); return; }
            Navigate(s, kb, pad);
            bool press = input != null ? Menu(MenuAction.Confirm) || kb != null && kb.spaceKey.wasPressedThisFrame
                : kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) || pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (press && s.acts.Count > 0) { Sound.Sounds.Play("ui_confirm", 0.32f, 1, 0, 0.02f); s.acts[s.focus]?.Invoke(); }
            if (s.scroll != null)
            {
                float d = 0;
                if (kb != null && kb.pageDownKey.wasPressedThisFrame) d = 400;
                if (kb != null && kb.pageUpKey.wasPressedThisFrame) d = -400;
                if (d != 0) s.scroll.scrollOffset += new Vector2(0, d);
            }
        }

        // ---- pause ----------------------------------------------------------------------------------------------

        /// <summary>
        /// The story pause menu (hub.ts storyPauseMenu): the menu's lettering on the left, a card of where you are on
        /// the right. Moves and Controls open here; the rest are raised as HudModel actions ("tutorials", "save",
        /// "settings", "quit") for the systems that own them.
        /// </summary>
        public void OpenPause()
        {
            if (stack.Count > 0) return;
            var s = new Screen();
            var shade = E("hgp-shade");
            shade.style.backgroundImage = new StyleBackground(HgTex.Horizontal("pause-shade",
                (0, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.88f)), (0.38f, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.6f)),
                (0.7f, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.2f)), (1, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.5f))));
            var list = E("nav-list");
            void Add(string label, string sub, string cls, Action go)
            {
                var item = NavItem(label, sub, cls);
                list.Add(item);
                Item(s, item, go);
            }
            Add("Resume", "Back to the street", "primary", CloseAll);
            Add("Moves", "Every move and combo you know", "", ShowMoves);
            Add("Tutorials", "Every lesson, and replays", "", () => HudModel.Raise("tutorials"));
            Add("Save", "Three slots, and backups", "", () => HudModel.Raise("save"));
            Add("Settings", "Sound, picture, difficulty", "", () => HudModel.Raise("settings"));
            Add("Controls", "Every button, on every pad", "", ShowControls);
            Add("Save and quit", "To the main menu", "quiet", () => HudModel.Raise("quit"));
            var main = E("hgp-main", L("PAUSED", "hgp-title f-head-900"), list);

            // The card: where you are.
            var p = world != null ? world.Player : previewPlayer;
            var place = GameSession.AreaName ?? "";
            var district = HudModel.District ?? "";
            var card = E("pz-status");
            card.style.backgroundImage = new StyleBackground(HgTex.Vertical("pz", (0, new Color(24 / 255f, 25 / 255f, 30 / 255f, 0.86f)), (1, new Color(12 / 255f, 13 / 255f, 16 / 255f, 0.9f))));
            var top = E("pz-top");
            top.style.backgroundImage = new StyleBackground(HgTex.Horizontal("pz-top", (0, Mesh2D.Hex("#e8333a")), (1, new Color(216 / 255f, 36 / 255f, 26 / 255f, 0))));
            card.Add(top);
            card.Add(L((place.ToLowerInvariant().Contains(district.ToLowerInvariant()) ? "Where you are" : district).ToUpperInvariant(), "pz-kicker f-ui-700"));
            card.Add(L(place.ToUpperInvariant(), "pz-place f-head-800"));
            card.Add(E("pz-row", L(HudModel.Clock, "pz-chip f-ui-600"), L("\u00a3" + GameSession.Cash.ToString("N0"), "pz-chip cash f-ui-600")));
            VisualElement Stat(string k, float frac, string key, Color a, Color b)
            {
                var fill = E("pz-fill");
                fill.style.width = Length.Percent(Mathf.Clamp01(frac) * 100);
                fill.style.backgroundImage = new StyleBackground(HgTex.Horizontal(key, (0, a), (1, b)));
                return E("pz-stat", L(k.ToUpperInvariant(), "pz-k f-ui-700"), E("pz-bar", fill));
            }
            card.Add(Stat("Level " + GameSession.Level, GameSession.Xp / (float)Mathf.Max(1, XpForNextLevel(GameSession.Level)), "pz-xp", Mesh2D.Hex("#3a7bd5"), Mesh2D.Hex("#6fb1ff")));
            if (p != null) card.Add(Stat("Health " + Mathf.RoundToInt(p.vitals.health) + "/" + Mathf.RoundToInt(p.vitals.MaxHealth), p.vitals.health / Mathf.Max(1, p.vitals.MaxHealth), "pz-hp", Mesh2D.Hex("#b3121a"), Mesh2D.Hex("#e8333a")));
            if (!string.IsNullOrEmpty(GameSession.Objective)) card.Add(E("pz-obj", L("NOW", "pz-k f-ui-700"), L(GameSession.Objective, "pz-obj-text f-ui-400")));

            s.el = E("screen hg-pause", shade, main, card);
            s.back = CloseAll;
            Push(s);
        }

        /// <summary>A menu line as the pause and main menus draw it: quiet lettering, a red bar, underline and detail when chosen.</summary>
        public static VisualElement NavItem(string label, string sub, string cls = "") =>
            E("nav-item " + cls, E("nav-bar"), E("nav-label-box", L(label.ToUpperInvariant(), "nav-label f-head-800"), E("nav-underline")), L(sub, "nav-sub f-ui-600"));

        /// <summary>A plain box with classes (and children), not clickable: for screens built in code.</summary>
        public static VisualElement Box(string cls, params VisualElement[] kids) => E(cls, kids);

        // ---- result cards ---------------------------------------------------------------------------------------

        /// <summary>Show a result card (outcome.ts). Back takes the first action, so a card can never strand you.</summary>
        public void ShowOutcome(Outcome o)
        {
            CloseAll();
            var s = new Screen();
            var card = E("oc-card");
            card.style.backgroundImage = new StyleBackground(HgTex.Vertical("oc", (0, new Color(24 / 255f, 26 / 255f, 30 / 255f, 0.97f)), (1, new Color(15 / 255f, 16 / 255f, 19 / 255f, 0.97f))));
            card.Add(E("oc-tape"));
            if (!string.IsNullOrEmpty(o.kicker)) card.Add(L(o.kicker, "oc-kicker f-ui-600"));
            card.Add(L(o.title.ToUpperInvariant(), "oc-title f-stencil-900"));
            card.Add(L(o.lead, "oc-lead f-ui-400"));
            if (o.rows.Count > 0)
            {
                var ledger = E("oc-ledger");
                foreach (var r in o.rows)
                {
                    var val = E("oc-value-box");
                    if (r.mood == "kept") val.Add(L("\u2713", "oc-tick f-ui-700"));
                    val.Add(L(r.value, "oc-value f-head-700"));
                    ledger.Add(E("oc-row " + (r.mood ?? ""), L(r.label, "oc-label f-ui-400"), val));
                }
                card.Add(ledger);
            }
            if (!string.IsNullOrEmpty(o.note)) card.Add(L(o.note, "oc-note f-ui-400"));
            var acts = E("oc-actions");
            for (int i = 0; i < o.actions.Count; i++)
            {
                var a = o.actions[i];
                var btn = E("oc-act" + (i == 0 ? " primary" : ""), L(a.label.ToUpperInvariant(), "oc-act-label f-head-800"));
                if (!string.IsNullOrEmpty(a.sub)) btn.Add(L(a.sub, "oc-act-sub f-ui-400"));
                var wrap = E("oc-act-wrap");
                if (i == 0) wrap.Add(E("oc-act-shadow"));
                wrap.Add(btn);
                acts.Add(wrap);
                var go = a.go;
                Item(s, wrap, () => { CloseAll(); go?.Invoke(); });
            }
            card.Add(acts);
            var screen = E("screen oc-screen oc-" + o.tone, card);
            screen.style.backgroundImage = new StyleBackground(HgTex.Radial("oc-bg", (0, new Color(8 / 255f, 9 / 255f, 12 / 255f, 0.55f)), (1, new Color(8 / 255f, 9 / 255f, 12 / 255f, 0.9f))));
            s.el = screen;
            s.back = s.acts.Count > 0 ? s.acts[0] : (Action)CloseAll;
            float born = now;
            card.style.opacity = 0;
            card.schedule.Execute(() =>
            {
                float k = Mathf.Clamp01((now - born) / 0.32f);
                card.style.opacity = k;
                card.style.translate = new Translate(0, 14 * (1 - EaseOut(k)));
            }).Every(16).Until(() => now - born > 0.35f);
            Push(s);
        }

        /// <summary>
        /// Knocked out (WorldEventsController player:defeated): the "Battered" card. Gameplay works out what was
        /// taken and calls this; with no gameplay listening, the HUD shows it itself with nothing taken.
        /// </summary>
        public void ShowKnockedOut(int lost, int had, IList<string> by, Action wakeUp)
        {
            var o = new Outcome
            {
                tone = "loss",
                kicker = string.IsNullOrEmpty(HudModel.District) ? "Knocked out" : "Knocked out on " + HudModel.District,
                title = "Battered",
                lead = by != null && by.Count == 1 ? by[0] + " left you on the pavement."
                    : by != null && by.Count > 1 ? by[0] + " and " + (by.Count - 1 == 1 ? by[1] : (by.Count - 1) + " others") + " left you on the pavement."
                    : "You got done in and left on the pavement.",
                note = "Keep less cash on you: the tin at home and the bank are safe.",
            };
            o.rows.Add(("Taken from your pockets", lost > 0 ? "\u2212\u00a3" + lost + " of \u00a3" + had : had > 0 ? "Nothing" : "Nothing on you", lost > 0 ? "lost" : "kept"));
            o.rows.Add(("Bank and tin", "Untouched", "kept"));
            o.rows.Add(("Bag, clothes and jewellery", "Still yours", "kept"));
            o.rows.Add(("Level and story", "Level " + GameSession.Level + ", bosses stay beaten", "kept"));
            o.actions.Add(("Wake up at home", "Back on your feet, fully healed", wakeUp));
            ShowOutcome(o);
        }

        void PlayerDefeated()
        {
            if (HudModel.HasHandler) { HudModel.Raise("player:defeated"); return; }
            var by = new List<string>();
            if (world != null) foreach (var a in world.Actors) if (a.brain != null && !a.fighter.IsKO) by.Add(a.fighter.name);
            ShowKnockedOut(0, GameSession.Cash, by, () =>
            {
                HudModel.Raise("wake-home");
                world?.Player?.Respawn();
            });
        }

        // ---- panels: Controls, Moves ---------------------------------------------------------------------------

        Screen Panel(string title, string art, out VisualElement body)
        {
            var s = new Screen();
            VisualElement h2;
            var t = Art("Titles/" + art);
            if (t != null) h2 = E("panel-h2", TitleImage(art, 64));
            else h2 = E("panel-h2", L(title.ToUpperInvariant(), "panel-h2-text f-stencil-800"), E("panel-h2-lines"));
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("panel-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            var plate = new HgPlate { cut = 7 }.Colours(Mesh2D.Hex("#242b40"), Mesh2D.Hex("#1b2133"));
            var bodyEl = E("panel-body", plate, scroll);
            body = scroll.contentContainer;
            var backBtn = E("pill-btn", L("Back", "pill-btn-text f-ui-700"));
            var actions = E("panel-actions", backBtn);
            s.el = E("screen panel-screen", h2, bodyEl, actions);
            s.scroll = scroll;
            Item(s, backBtn, Pop);
            s.back = Pop;
            return s;
        }

        static VisualElement Row(params VisualElement[] cells) => E("tbl-row", cells);

        /// <summary>Every button, on every pad (screens.ts controlsScreen).</summary>
        public void ShowControls()
        {
            var s = Panel("Controls", "controls", out var body);
            string[][] rows =
            {
                new[] { "Move left / right", "A / D or \u2190 \u2192", "Left stick / D-pad", "Left stick" },
                new[] { "Move into / out of screen", "W / S or \u2191 \u2193", "Left stick / D-pad", "Left stick" },
                new[] { "Sprint (uses stamina in a fight)", "Double-tap A / D and hold", Bindings.PadName(Act.Sprint), "Push the stick to the edge" },
                new[] { "Light attack", "J or " + Bindings.KeyName(Act.Light), Bindings.PadName(Act.Light), "PUNCH" },
                new[] { "Heavy attack", "I or " + Bindings.KeyName(Act.Heavy), Bindings.PadName(Act.Heavy), "PUNCH (hard)" },
                new[] { "Light kick", "K or " + Bindings.KeyName(Act.Modifier) + " + " + Bindings.KeyName(Act.Light).ToLowerInvariant(), Bindings.PadName(Act.Modifier) + " + " + Bindings.PadName(Act.Light), "KICK" },
                new[] { "Heavy kick", "L or " + Bindings.KeyName(Act.Modifier) + " + " + Bindings.KeyName(Act.Heavy).ToLowerInvariant(), Bindings.PadName(Act.Modifier) + " + " + Bindings.PadName(Act.Heavy), "KICK (hard)" },
                new[] { "Block (hold) / parry (tap just before a hit)", "Space", Bindings.PadName(Act.Block), "BLOCK" },
                new[] { "Dodge (hold up/down to sidestep)", "Shift", Bindings.PadName(Act.Dodge), "DODGE" },
                new[] { "Grab", "U or " + Bindings.KeyName(Act.Grapple), Bindings.PadName(Act.Grapple), "GRAB" },
                new[] { "Got hold of somebody: hit / hit hard", "J / I, or the mouse buttons", Bindings.PadName(Act.Light) + " / " + Bindings.PadName(Act.Heavy), "PUNCH / PUNCH (hard)" },
                new[] { "Got hold of somebody: throw or move on / choke or lock", "K or " + Bindings.KeyName(Act.Grapple) + " / L or " + Bindings.KeyName(Act.Power), Bindings.PadName(Act.Grapple) + " / " + Bindings.PadName(Act.Power), "KICK / KICK (hard)" },
                new[] { "Got hold of somebody: let go, or get out", "U", Bindings.PadName(Act.Dodge), "GRAB" },
                new[] { "Lock on to somebody / let them go", Bindings.KeyName(Act.LockOn), Bindings.PadName(Act.LockOn), "—" },
                new[] { "Lock on to the next one (in a fight)", Bindings.KeyName(Act.SwitchTarget), Bindings.PadName(Act.SwitchTarget), "—" },
                new[] { "Weapon: swing light / heavy", "J or K / I or L, or the mouse buttons", Bindings.PadName(Act.Light) + " / " + Bindings.PadName(Act.Heavy), "PUNCH or KICK / the hard ones" },
                new[] { "Dash strike (from neutral)", "→ + I", "→ + " + Bindings.PadName(Act.Heavy), "→ + hard PUNCH" },
                new[] { "Jump attack", "C then any attack", Bindings.PadName(Act.Modifier) + " + " + Bindings.PadName(Act.Dodge) + ", then any attack", "JUMP then attack" },
                new[] { "Power attack (lean towards or away from them for the others)", Bindings.KeyName(Act.Power) + ", or hold O then attack", Bindings.PadName(Act.Power), "SPECIAL then attack" },
                new[] { "Finisher (opponent under 15% and staggered; 25 s to recharge)", "O + I or " + Bindings.KeyName(Act.Power), Bindings.PadName(Act.Power), "SPECIAL then hard PUNCH" },
                new[] { "Swap style (in a fight)", "Tab", Bindings.Name(UnityEngine.InputSystem.LowLevel.GamepadButton.Select, Bindings.PlayStation(UnityEngine.InputSystem.Gamepad.current)), "STYLE" },
                new[] { "Phone: messages, map, cabs, bank, crew, jobs, home, GraftWiki (out of a fight)", "P", Bindings.PadName(Act.SwitchTarget), "Phone button" },
                new[] { "Map", "M (or Tab outside a fight)", "Phone \u2192 Map", "Phone \u2192 Map" },
                new[] { "Jump, or climb what you're facing", "C", Bindings.PadName(Act.Dodge), "JUMP" },
                new[] { "Free the mouse for the buttons on screen", "Hold Left Alt", "\u2014", "Just tap" },
                new[] { "Pause", "Esc", "Start", "\u275a\u275a" },
                new[] { "Pockets and bag (story)", "B", "\u2014", "Bag button" },
                new[] { "Pussy out of a fight (drops some of your cash)", "X", "\u2014", "PUSSY OUT" },
                new[] { "Mug a passer-by (walk up to them)", "E or " + Bindings.KeyName(Act.Grapple), Bindings.PadName(Act.Grapple), "USE" },
                new[] { "Character & crew (stats, injuries, companions)", "H", "Phone \u2192 Me / Crew", "Phone \u2192 Me / Crew" },
                new[] { "Crew orders: follow / wait here / get ready (at home: come with me / relax)", "G", "\u2014", "Crew tab" },
                new[] { "Use doors, shops, pickups and things at home (walk up to it)", "E or " + Bindings.KeyName(Act.Grapple), Bindings.PadName(Act.Grapple), "USE (shows when there is something to use)" },
                new[] { "Stop what you\u2019re doing in the house (cooking, showering, sleeping\u2026)", "Esc / move", "B / stick", "Move" },
                new[] { "Close a menu", "Esc", "B", "Back" },
                new[] { "Training ground: partner stand / block / spar / group", "1 / 2 / 3 / 4", "\u2014", "Top bar" },
                new[] { "Training ground: next opponent / reset", "N / R", "\u2014", "Top bar" },
                new[] { "Hitboxes", "F1", "\u2014", "Settings" },
            };
            string[] cols = { "col-action", "col-key", "col-pad", "col-touch" };
            string[] heads = { "Action", "Keyboard", "Gamepad", "Touch" };
            body.Add(Row(heads.Select((h, i) => (VisualElement)L(h, "tbl-th f-head-800 " + cols[i])).ToArray()));
            foreach (var r in rows) body.Add(Row(r.Select((c, i) => (VisualElement)L(c, "tbl-td f-ui-400 " + cols[i])).ToArray()));
            body.Add(L("COMBOS AND GRAPPLING", "panel-h3 f-ui-700"));
            foreach (var c in new[]
            {
                "Street: Jab \u2192 Jab \u2192 Hook \u2192 Haymaker (light, light, light, heavy), Front kick \u2192 Roundhouse (light kick, heavy kick)",
                "Boxing: Jab \u2192 Jab \u2192 Cross \u2192 Hook \u2192 Uppercut (light, light, heavy, light, heavy)",
                "Kickboxing: Jab \u2192 Cross \u2192 Low kick \u2192 Roundhouse (light, heavy, light kick, heavy kick)",
                "Muay Thai: Jab \u2192 Leg kick \u2192 Body kick (light, light kick, heavy kick), Elbow \u2192 Knee (heavy, light kick)",
                "Karate: Lunge punch \u2192 Reverse punch (light, heavy), Front kick \u2192 Head kick (light kick, heavy kick)",
                "Wrestling and BJJ: Jab \u2192 shoot for the legs (light, light kick), then grapple",
                "Holding somebody: light and heavy hit them, grapple throws them or moves you on, power chokes or locks, dodge lets go",
            }) body.Add(L("\u2022  " + c, "panel-li f-ui-400"));
            body.Add(L("Press the next button while the previous move is still landing. Early presses are remembered for a moment.", "panel-hint f-ui-400"));
            Push(s);
        }

        // Moves (moveList.ts): what each attack button is called on the keyboard.
        static readonly Dictionary<string, string> Buttons = new Dictionary<string, string> { { "lp", "J" }, { "hp", "I" }, { "lk", "K" }, { "hk", "L" } };
        static readonly Dictionary<string, string> Leans = new Dictionary<string, string> { { "toward", "Towards" }, { "away", "Away" }, { "side", "Side" } };
        const string SpecialKey = "O", GrabKey = "U";

        /// <summary>The move list: your style, and your second style if you have one (moveList.ts moveListScreen).</summary>
        public void ShowMoves() => ShowMovesFor(world != null ? world.Player : previewPlayer);

        public void ShowMovesFor(Fighter p)
        {
            var styles = new List<StyleData>();
            if (p != null) { styles.Add(p.primaryStyle); if (p.secondaryStyle != null) styles.Add(p.secondaryStyle); }
            var s = Panel("Moves", "moves", out var body);
            body.Add(L("Damage is how much health a clean hit takes off. Your health bar shows yours (it grows as you level up).", "ml-key-p f-ui-400"));
            body.Add(L("Speed is how quickly it comes out: Fast, Medium, Slow.", "ml-key-p f-ui-400"));
            foreach (var st in styles) StyleSection(body, st, p != null && p.styleRanks != null && p.styleRanks.TryGetValue(st.id, out var r) ? r : 5);
            Push(s);
        }

        static (string label, string cls) Speed(MoveData m)
        {
            if (m.kind == "finisher") return ("Ends it", "fin");
            if (m.kind == "grab" || m.kind == "clinch") return ("Up close", "clinch");
            return m.startup <= 7 ? ("Fast", "fast") : m.startup <= 13 ? ("Medium", "mid") : ("Slow", "slow");
        }

        static string Effect(MoveData m)
        {
            var bits = new List<string>();
            if (m.reaction == "knockdown") bits.Add("knocks them down");
            else if (m.reaction == "stagger") bits.Add("staggers them (sets up a finisher)");
            if (m.unblockable) bits.Add("can\u2019t be blocked");
            if (m.staminaDamage > 0) bits.Add("tires them out");
            if (m.slowFrames > 0) bits.Add("slows them down");
            if (m.height == "low") bits.Add("hits low");
            return string.Join(" \u00b7 ", bits);
        }

        static VisualElement Keys(string input)
        {
            var box = E("ml-input");
            var parts = System.Text.RegularExpressions.Regex.Split(input, "( \\+ |, then )");
            for (int i = 0; i < parts.Length; i++)
                box.Add(i % 2 == 1 ? L(parts[i] == " + " ? "+" : "then", "ml-join f-ui-400") : L(parts[i], "ml-kbd f-ui-700"));
            return box;
        }

        static VisualElement MoveRow(string input, MoveData m, string note = null)
        {
            var fx = note ?? Effect(m);
            var sp = Speed(m);
            var name = E("ml-name", L(m.name, "ml-name-b f-ui-700"));
            if (fx.Length > 0) name.Add(L(fx, "ml-name-small f-ui-400"));
            VisualElement dmg;
            if (m.damage >= 100 || m.kind == "finisher") dmg = E("ml-dmg", L("KO", "ml-dmg-b f-head-800"));
            else
            {
                int d = Mathf.RoundToInt(m.damage);
                var fill = E("ml-bar-fill");
                fill.style.width = Length.Percent(Mathf.Min(100, d / 30f * 100));
                dmg = E("ml-dmg", E("ml-bar", fill), L(d.ToString(), "ml-dmg-b f-head-800"));
            }
            return Row(Keys(input), name, E("ml-kind", L(sp.label, "ml-speed f-head-800 " + sp.cls)), dmg);
        }

        static VisualElement TableHead() => Row(L("Press", "tbl-th f-head-800 ml-input"), L("Move", "tbl-th f-head-800 ml-name"), L("Speed", "tbl-th f-head-800 ml-kind"), L("Damage", "tbl-th f-head-800 ml-dmg"));

        /// <summary>Every combo a style chains from neutral: the longest routes through its `next` graph (moveList.ts comboRoutes).</summary>
        static List<List<MoveData>> ComboRoutes(StyleData style, int max = 6)
        {
            var routes = new List<List<MoveData>>();
            void Walk(List<MoveData> path)
            {
                var last = path[path.Count - 1];
                var nexts = (last.next ?? new Dictionary<string, string>()).Where(n => !n.Key.Contains(":")).Select(n => style.Move(n.Value)).Where(m => m != null && m.tech == 0 && !path.Contains(m)).ToList();
                if (nexts.Count == 0 || path.Count >= 5)
                {
                    if (path.Count >= 2) routes.Add(path);
                    return;
                }
                foreach (var n in nexts) Walk(new List<MoveData>(path) { n });
            }
            foreach (var id in style.starters.Values)
            {
                var m = style.Move(id);
                if (m != null) Walk(new List<MoveData> { m });
            }
            routes = routes.OrderByDescending(r => r.Count).ToList();
            var seen = new List<string>();
            var outp = new List<List<MoveData>>();
            foreach (var r in routes)
            {
                var key = string.Join(">", r.Select(m => m.id));
                if (seen.Any(x => x.StartsWith(key))) continue;
                var ends = r[0].id + ">" + r[r.Count - 1].id;
                if (seen.Contains(ends)) continue;
                seen.Add(key);
                seen.Add(ends);
                outp.Add(r);
                if (outp.Count >= max) break;
            }
            return outp;
        }

        static readonly (string, string, string)[] HOLDS =
        {
            ("clinch", "In the clinch", "The same buttons do the same thing wherever you are: hit, hit hard, throw or move on, choke or lock. " + GrabKey + " lets go."),
            ("rear", "Behind them, standing", "You've got their back. They can't see it coming."),
            ("guard_top", "In their guard", "They're on their back with their legs round you. Get past them."),
            ("mount", "Mount", "Sat on top of them. The best place to be."),
            ("back", "On their back", "Behind them with your legs hooked in. Go for the neck."),
            ("guard", "Your own guard", "You're on your back with your legs round them, and it's far from over."),
        };

        static void StyleSection(VisualElement body, StyleData style, int tech)
        {
            string B(string b) => Buttons.TryGetValue(b, out var k) ? k : b;
            body.Add(L(style.name.ToUpperInvariant(), "move-style-h3 f-head-900"));
            if (!string.IsNullOrEmpty(style.blurb)) body.Add(L(style.blurb, "panel-hint f-ui-400"));
            void H4(string t, string what) { body.Add(L(t.ToUpperInvariant(), "ml-h4 f-head-800")); body.Add(L(what, "ml-what f-ui-400")); }
            void Table(IEnumerable<(string input, MoveData m)> rows)
            {
                body.Add(TableHead());
                foreach (var (input, m) in rows) body.Add(MoveRow(input, m));
            }
            var openers = style.starters.Select(kv => (B(kv.Key), style.Move(kv.Value))).Where(x => x.Item2 != null).ToList();
            H4("Single hits", "One press, one move. Fast moves are hard to punish; slow ones hit harder but leave you open if they miss or get blocked.");
            Table(openers);
            var specials = (style.specials ?? new Dictionary<string, string>()).Select(kv => (SpecialKey + " + " + B(kv.Key), style.Move(kv.Value))).Where(x => x.Item2 != null).ToList();
            void Learned(IEnumerable<(string input, MoveData m)> rows)
            {
                body.Add(TableHead());
                foreach (var (input, m) in rows.OrderBy(x => x.m.tech)) body.Add(MoveRow(input, m, m.tech > tech ? "unlocks at " + style.name + " rank " + m.tech : null));
            }
            var ways = (style.ways ?? new Dictionary<string, Dictionary<string, string>>()).SelectMany(w => w.Value.Select(v => ((w.Key.StartsWith("sp:") ? SpecialKey + " + " : "") + Leans[v.Key] + " + " + B(w.Key.Replace("sp:", "")), style.Move(v.Value)))).Where(x => x.Item2 != null).ToList();
            if (ways.Count > 0) { H4("Leaning into it", "Hold a direction as you press and the same button throws something else: towards them, away from them, or off to either side."); Learned(ways); }
            if (specials.Count > 0) { H4("Specials", "Hold " + SpecialKey + " and press the button."); Learned(specials); }
            var combos = ComboRoutes(style);
            if (combos.Count > 0)
            {
                H4("Combos", "Press the buttons in order, each one as the last hit lands (not before it starts, not after it\u2019s finished). Each hit chains into the next, so they can\u2019t block in between.");
                foreach (var r in combos)
                {
                    int reach = tech >= 3 ? r.Count : Mathf.Min(r.Count, 2);
                    int total = r.Take(reach).Sum(m => Mathf.RoundToInt(m.damage));
                    var ends = Effect(r[reach - 1]);
                    var keys = E("route-keys");
                    for (int i = 0; i < r.Count; i++)
                    {
                        if (i > 0) keys.Add(L("\u203a", "ml-join f-head-800"));
                        keys.Add(L(B(r[i].button), "ml-kbd f-ui-700" + (i >= reach ? " locked" : "")));
                    }
                    var sum = total + " damage" + (ends.Length > 0 ? " \u00b7 last hit " + ends : "") + (reach < r.Count ? " \u00b7 the rest unlocks at " + style.name + " rank 3" : "");
                    body.Add(E("route-li", keys, L(string.Join(" \u2192 ", r.Select(m => m.name)), "route-names f-ui-600"), L(sum, "route-sum f-ui-400")));
                }
            }
            if (style.clinch != null)
            {
                var clinch = new List<(string, MoveData)> { (GrabKey + ", then " + B("lp"), style.Move(style.clinch.strike)), (GrabKey + ", then " + B("lk"), style.Move(style.clinch.throwMove)), (GrabKey + ", then " + B("hp"), style.Move(style.clinch.power)) }.Where(x => x.Item2 != null).ToList();
                H4("Up close", GrabKey + " to grab them, then a button for what to do with them.");
                Table(clinch);
            }
            // Everything there is from a hold (Sim/Holds.cs), hold by hold.
            string From(string b) { int c = b.IndexOf(':'); string k = c < 0 ? b : b.Substring(0, c), w = c < 0 ? "" : Leans[b.Substring(c + 1)] + " + "; return w + (k == "esc" ? GrabKey : B(k)); }
            string Does(MoveData m) => m.hold == null ? "" : m.hold.act == "submission" ? (m.hold.choke ? "a choke: hold on till they tap" : m.hold.leg ? "a leg lock: they'll limp after" : "a joint lock: hold on till they tap") : m.hold.act == "throw" ? "throws them" : m.hold.act == "takedown" ? "takes them down" : m.hold.act == "shift" ? "a better hold" : m.hold.act == "escape" ? (m.hold.swap ? "turns it round on them" : "gets you out") : "";
            foreach (var (hold, title, what) in HOLDS)
            {
                var rows = Grapple.Taught(style, hold); if (rows.Count == 0) continue; H4(title, what); body.Add(TableHead());
                foreach (var (b, m, rank) in rows.OrderBy(x => x.rank)) body.Add(MoveRow(From(b), m, m.hold.held || m.hold.act == "escape" ? "when it's you who's held" + (Does(m) != "" ? ": " + Does(m) : "") : rank > tech ? "unlocks at " + style.name + " rank " + rank : Does(m)));
            }
            var fin = style.Move(style.finisher);
            if (fin != null)
            {
                H4("Finisher", "Ends the fight in one go and can\u2019t be blocked, but only when they\u2019re under 15% health and reeling from a stagger, right in front of you. Then it needs " + Mathf.RoundToInt(Fighter.FINISHER_COOLDOWN / 60f) + " seconds to recharge, so you can\u2019t finish a whole crowd with it.");
                body.Add(TableHead());
                body.Add(MoveRow(SpecialKey + " + " + B("hp"), fin, "when they\u2019re nearly out and staggered"));
            }
            if (!string.IsNullOrEmpty(style.defenceName)) H4(style.defenceName, style.defenceText ?? "");
        }
    }
}
