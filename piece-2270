using System.Collections.Generic;
using HardGraft.Game.UI;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HardGraft.Game
{
    /// <summary>
    /// The in-game HUD, a port of the web game's src/ui/Hud.ts (with notifications.ts) to UI Toolkit: your bars and
    /// the fighter you're squared up to, the boss bar, level / money / clock / XP / objective, notifications, the
    /// area banner, call-outs, combo counter, damage numbers, the red edge when you're hurt, prompts, the hotbar,
    /// the top-right buttons, speech bubbles and edge markers. Layout from Hud.uxml, look from Hud.uss.
    ///
    /// Data: the fight from <see cref="FightWorld"/>, progress from <see cref="GameSession"/>, everything else from
    /// <see cref="HudModel"/>. The pause menu, result cards and the controls / moves screens are in HgScreens.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class Hud : MonoBehaviour
    {
        public FightWorld world;
        public Camera cam;

        /// <summary>Stand-ins used when there is no FightWorld (edit-mode previews and tests): who is on each set of bars.</summary>
        [System.NonSerialized] public Fighter previewPlayer, previewEnemy;

        /// <summary>The HUD in the scene (there's one).</summary>
        public static Hud Current { get; private set; }

        UIDocument doc;
        VisualElement root, hudEl, screensEl;
        bool built;
        /// <summary>The HUD's own clock (unscaled: call-outs and cards still move while the game is paused).</summary>
        float now;

        // ---- bits of the tree ----
        sealed class BarSet
        {
            public VisualElement root;
            public Label name, fatigue, hpText, style;
            public HgBar hp, st;
            public float trail = 1, trailHold;
            public bool right;
        }
        BarSet playerBars, enemyBars;
        Label vs, lvl, money, clockText, objective, route, combo, bossName;
        VisualElement bossBar, xpFill, statusStrip, needsEl, ntfStack, notices, hurtEdge, floaters, bubbles, markers, banner, prompt, subBar, subFill, hotbar, bagBtn, phoneBtn, bellDot, bailBtn, flow, storyInfo;
        HgBar bossHp;
        Label bagCount, bailCost;
        VisualElement weaponChip, weaponFill, heatChip;
        Label weaponName, heatText;
        HgPlate heatPlate;
        float bossTrail = 1;
        float hurtFlash, comboTimer;
        string promptKey = "\u0000";

        // ---------------------------------------------------------------------------------------------------------

        void Awake()
        {
            Current = this;
        }

        void OnEnable()
        {
            Current = this;
            built = false;
        }

        void Start()
        {
            if (world != null) world.OnEvent += OnEvent;
            GameSession.Changed += OnSessionChanged;
            lastArea = GameSession.Area;
            Build();
            // Arriving: the area's name, as the web game does on entering any area.
            ShowBanner(HudModel.District, GameSession.AreaName);
        }

        void OnDestroy()
        {
            if (world != null) world.OnEvent -= OnEvent;
            GameSession.Changed -= OnSessionChanged;
            if (Current == this) Current = null;
            if (screenOpen) Time.timeScale = 1;
        }

        string lastArea;
        void OnSessionChanged()
        {
            if (GameSession.Area != lastArea)
            {
                lastArea = GameSession.Area;
                ShowBanner(HudModel.District, GameSession.AreaName);
            }
        }

        static Label L(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) l.AddToClassList(c);
            return l;
        }

        static VisualElement E(string cls, params VisualElement[] kids)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            foreach (var k in kids) if (k != null) e.Add(k);
            return e;
        }

        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        /// <summary>A picture from the web game's public folder, converted (Resources/HG: Icons, Badges, Items, Titles).</summary>
        public static Texture2D Art(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (icons.TryGetValue(path, out var t)) return t;
            t = Resources.Load<Texture2D>("HG/" + path);
            icons[path] = t;
            return t;
        }

        static VisualElement Img(string path, string cls)
        {
            var e = E(cls);
            var t = Art(path);
            if (t != null) e.style.backgroundImage = new StyleBackground(t);
            return e;
        }

        VisualElement host;

        /// <summary>Draw into another tree instead of the UIDocument (the editor preview window), cloned from Hud.uxml there.</summary>
        public void AttachTo(VisualElement container)
        {
            host = container;
            built = false;
            Build();
        }

        /// <summary>Build the tree from the UXML (once per enable). Safe to call again.</summary>
        public void Build()
        {
            if (built) return;
            doc = GetComponent<UIDocument>();
            var top = host ?? (doc != null ? doc.rootVisualElement : null);
            if (top == null) return;
            root = top.Q("root");
            if (root == null) return;
            // Fill the screen whatever the document wraps the layout in: everything at the bottom (the prompt, the
            // hotbar) hangs off this box, and a wrapper with no height of its own put it all above the top edge.
            for (var e = root; e != null && e != top.parent; e = e.parent) e.StretchToParentSize();
            hudEl = root.Q("hud");
            screensEl = root.Q("screens");

            playerBars = MakeBars(root.Q("playerPanel"), false);
            enemyBars = MakeBars(root.Q("enemyPanel"), true);
            vs = root.Q<Label>("vs");
            bossBar = root.Q("bossBar");
            bossName = root.Q<Label>("bossName");
            bossHp = new HgBar { kind = HgBar.Kind.Health };
            bossHp.style.flexGrow = 1;
            root.Q("bossSlot").Add(bossHp);
            lvl = root.Q<Label>("lvl");
            money = root.Q<Label>("money");
            clockText = root.Q<Label>("clock");
            needsEl = root.Q("needs");
            xpFill = root.Q("xpFill");
            statusStrip = root.Q("statusStrip");
            objective = root.Q<Label>("objective");
            route = root.Q<Label>("route");
            flow = root.Q("flow");
            storyInfo = root.Q("storyInfo");
            ntfStack = root.Q("ntfStack");
            notices = root.Q("notices");
            hurtEdge = root.Q("hurtEdge");
            hurtEdge.style.backgroundImage = new StyleBackground(HgTex.Radial("hurt", (0, new Color(0, 0, 0, 0)), (0.55f, new Color(0, 0, 0, 0)), (1, new Color(150 / 255f, 10 / 255f, 10 / 255f, 0.55f))));
            combo = root.Q<Label>("combo");
            floaters = root.Q("floaters");
            bubbles = root.Q("bubbles");
            markers = root.Q("markers");
            banner = root.Q("areaBanner");
            prompt = root.Q("prompt");
            subBar = root.Q("subBar");
            subFill = root.Q("subFill");
            hotbar = root.Q("hotbar");

            // Status chips: the weapon in your hands with its wear, and police heat.
            weaponName = L("", "chip-text f-head-700");
            weaponFill = E("wbar-fill");
            weaponChip = E("status-chip weapon off", ChipPlate(), weaponName, E("wbar", weaponFill));
            heatPlate = ChipPlate();
            heatText = L("", "chip-text f-head-700");
            heatChip = E("status-chip heat off", heatPlate, heatText);
            statusStrip.Add(weaponChip);
            statusStrip.Add(heatChip);

            BuildButtons();
            BuildHotbar();
            built = true;
        }

        static HgPlate ChipPlate()
        {
            var p = new HgPlate { cut = 4, corners = new[] { true, false, true, false }, highlight = Color.clear, shade = Color.clear, ring = new Color(245 / 255f, 246 / 255f, 250 / 255f, 0.22f) };
            var c = new Color(22 / 255f, 23 / 255f, 20 / 255f, 0.88f);
            return p.Colours(c, c);
        }

        BarSet MakeBars(VisualElement panel, bool right)
        {
            var b = new BarSet { root = panel, right = right };
            b.name = L("", "fighter-name f-stencil-800");
            b.fatigue = L("", "fatigue f-head-800");
            b.hp = new HgBar { kind = HgBar.Kind.Health, mirrored = right };
            b.hp.AddToClassList("bar-health");
            b.hpText = L("", "bar-text f-head-800");
            b.hp.Add(b.hpText);
            b.st = new HgBar { kind = HgBar.Kind.Stamina, mirrored = right };
            b.st.AddToClassList("bar-stamina");
            b.style = L("", "style-row f-head-700");
            panel.Add(E("name-row", b.name, b.fatigue));
            panel.Add(b.hp);
            panel.Add(b.st);
            panel.Add(b.style);
            return b;
        }

        static HgPlate ButtonPlate() => new HgPlate { cut = 5, highlight = new Color(1, 1, 1, 0.1f), shade = new Color(0, 0, 0, 0.45f) };

        void BuildButtons()
        {
            var row = root.Q("hudButtons");
            bagCount = L("", "slot-count f-head-800");
            bagBtn = E("hud-btn bag-btn", ButtonPlate(), Img("Icons/backpack", "hud-btn-icon"), bagCount, L("I", "k f-head-800"));
            bellDot = E("bell-dot off");
            phoneBtn = E("hud-btn phone-btn", ButtonPlate(), Img("Icons/phone", "hud-btn-icon"), bellDot, L("P", "k f-head-800"));
            var pause = E("hud-btn pause-btn", ButtonPlate(), E("pause-bars", E("pause-bar"), E("pause-bar")));
            row.Add(bagBtn);
            row.Add(phoneBtn);
            row.Add(pause);
            // Taps and clicks go through the game's input, as the keys do (PlayerInput.MenuFromScreen).
            void Tap(VisualElement b, MenuAction a)
            {
                b.pickingMode = PickingMode.Position;
                b.RegisterCallback<ClickEvent>(_ =>
                {
                    if (a == MenuAction.Pause) { PlayerInput.Current?.Flush(); OpenPause(); }
                    else PlayerInput.Current?.MenuFromScreen(a);
                });
            }
            Tap(pause, MenuAction.Pause);
            Tap(bagBtn, MenuAction.Inventory);
            Tap(phoneBtn, MenuAction.Phone);
            // The red "pussy out" button under them, only in a fight you can run from.
            bailCost = L("", "bail-cost f-head-700");
            var bailPlate = new HgPlate { cut = 5 }.Colours(Mesh2D.Hex("#e8333a"), Mesh2D.Hex("#b3141f"));
            bailBtn = E("hud-btn bail-btn off", bailPlate, L("PUSSY OUT", "bail-title f-head-900"), bailCost);
            hudEl.Add(bailBtn);
            Tap(bailBtn, MenuAction.Bail);
        }

        static readonly string[] SlotNames = { "medic", "food", "stamina", "weapon" };
        static readonly string[] SlotTags = { "MED", "FOOD/DRINK", "STAMINA", "WEAPON" };
        static readonly string[] SlotEmpty = { "Items/first_aid", "Icons/food", "Items/energy_drink", "Icons/bat" };
        sealed class HotbarEls { public VisualElement slot, ico, bar, barFill, cd; public Label n; public string icon; }
        readonly HotbarEls[] hb = new HotbarEls[4];

        void BuildHotbar()
        {
            for (int i = 0; i < 4; i++)
            {
                var h = new HotbarEls();
                var plate = new HgPlate { cut = 6, highlight = new Color(1, 1, 1, 0.12f), ring = new Color(245 / 255f, 246 / 255f, 250 / 255f, 0.08f) };
                h.ico = E("hb-ico");
                h.n = L("", "hb-n f-head-800 off");
                h.barFill = E("hb-bar-fill");
                h.bar = E("hb-bar off", h.barFill);
                h.cd = E("hb-cd");
                var tag = L(SlotTags[i], "hb-tag f-head-900");
                tag.style.backgroundImage = new StyleBackground(HgTex.Vertical("hbtag", (0, Mesh2D.Hex("#e8333a")), (1, Mesh2D.Hex("#b3141f"))));
                h.slot = E("hb-slot empty " + SlotNames[i], plate, h.ico, L((i + 1).ToString(), "hb-k f-head-900"), h.n, h.bar, h.cd, tag);
                hotbar.Add(h.slot);
                hb[i] = h;
                int slot = i;
                h.slot.pickingMode = PickingMode.Position;
                // pointerdown, not click: in a fight a tap has to land at once (Hud.ts).
                h.slot.RegisterCallback<PointerDownEvent>(ev => { ev.StopPropagation(); PlayerInput.Current?.HotbarFromScreen(slot); });
            }
        }

        // ---- events from the fight (Game.ts wire) -------------------------------------------------------------

        float lastCleanNotice = -99;
        float playerDownAt = -1, flailSaidAt = -99;

        void OnEvent(SimEvent e)
        {
            var p = world != null ? world.Player : null;
            bool IsPlayer(Fighter f) => f != null && f.team == "player";
            switch (e.Type)
            {
                case "hit:landed":
                {
                    var h = e.Hit;
                    Flash(h.At, h.Damage > 15 ? 0.55f : 0.35f, h.Clean ? Color.yellow : Color.white);
                    Floater(GameData.ToUnity(h.At) + Vector3.up * 0.25f, Mathf.RoundToInt(h.Damage).ToString(), h.Clean ? "clean" : "dmg");
                    if (IsPlayer(h.Attacker))
                    {
                        ShowCombo(h.ComboHits);
                        if (h.Counter) Notify("COUNTER", "warn");
                        else if (h.Clean && now - lastCleanNotice > 3)
                        {
                            lastCleanNotice = now;
                            Notify("CLEAN HIT", "info");
                        }
                    }
                    if (IsPlayer(h.Target))
                    {
                        float share = h.Damage / Mathf.Max(1, h.Target.vitals.MaxHealth);
                        Hurt(Mathf.Min(1, share * 6));
                    }
                    break;
                }
                case "hit:blocked":
                    Flash(e.Hit.At, 0.25f, new Color(0.6f, 0.75f, 1f));
                    Floater(GameData.ToUnity(e.Hit.At) + Vector3.up * 0.25f, e.Hit.Damage >= 0.5f ? Mathf.RoundToInt(e.Hit.Damage).ToString() : "BLOCK", "block");
                    break;
                case "guard:broken": Notify("GUARD BREAK", "warn"); break;
                case "action:refused": if (IsPlayer(e.Fighter)) Notify("TOO TIRED", "warn"); break;
                // Mashing: the string drops and you're left open. Said once in a while, not every time.
                case "fighter:flail":
                    if (!IsPlayer(e.Fighter) || now - flailSaidAt < 20) break;
                    flailSaidAt = now;
                    Notify("FLAILING", "warn");
                    GameSession.Toast("Mashing leaves you open. One press as each shot lands keeps a combo going.", "warn");
                    break;
                case "fighter:fatigue": if (IsPlayer(e.Fighter) && e.Kind == "exhausted") Notify("EXHAUSTED \u2014 BACK OFF", "warn"); break;
                case "fighter:knockdown": Notify("KNOCKDOWN", "info"); break;
                case "fighter:ko":
                    Notify(IsPlayer(e.Fighter) ? "YOU\u2019RE DOWN" : "K.O.", "big");
                    if (IsPlayer(e.Fighter)) playerDownAt = now;
                    break;
            }
        }

        /// <summary>A quick burst in the world where a hit lands (the web renderer's fx.burst).</summary>
        static void Flash(V3 at, float size, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = GameData.ToUnity(at);
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = c };
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.AddComponent<HitFlash>().size = size;
        }

        // ---- the public API: Hud.ts's names -----------------------------------------------------------------

        /// <summary>
        /// The stand-in's one call (SliceDirector): a short line is a call-out, a long one a notification, as
        /// Hud.notify sorts them in the web game.
        /// </summary>
        public void Banner(string text) => Notify(text, "info");

        /// <summary>You've been hit: flash the edges red, harder for bigger hits (0..1).</summary>
        public void Hurt(float amount) => hurtFlash = Mathf.Min(1, Mathf.Max(hurtFlash, 0.35f + amount * 0.65f));

        public void ShowCombo(int hits)
        {
            if (hits < 2 || !built) return;
            combo.text = hits + " HIT COMBO";
            comboPopAt = now;
            comboTimer = 1.4f;
        }
        float comboPopAt = -99;

        /// <summary>Set the context prompt (see <see cref="HudModel.Prompt"/>).</summary>
        public void SetPrompt(string text, float? submission = null, bool interact = false)
        {
            HudModel.Prompt = text ?? "";
            HudModel.Submission = submission;
            HudModel.PromptInteract = interact;
        }

        // ---- per frame ------------------------------------------------------------------------------------

        void LateUpdate()
        {
            Tick(Time.unscaledDeltaTime);
        }

        /// <summary>Advance and redraw the HUD by dt seconds (LateUpdate calls it; tests can too, in edit mode).</summary>
        public void Tick(float dt)
        {
            if (!built) Build();
            if (!built) return;
            now += dt;
            var p = world != null ? world.Player : previewPlayer;

            hudEl.style.visibility = screenOpen ? Visibility.Hidden : Visibility.Visible;
            if (playerDownAt >= 0 && now - playerDownAt > 2.0f)
            {
                playerDownAt = -1;
                PlayerDefeated();
            }
            UpdateScreens(dt);

            hurtFlash = Mathf.Max(0, hurtFlash - dt * 2.2f);
            float low = p != null && !p.IsKO && p.vitals.health < p.vitals.MaxHealth * 0.25f ? 0.22f + 0.12f * Mathf.Sin(now * 4) : 0;
            hurtEdge.style.opacity = Mathf.Max(hurtFlash, low);

            var enemy = world == null ? previewEnemy : p != null ? Opponent(p) : null;
            bool fighting = HudModel.Fighting ?? (p != null && world != null && IsFighting(p));
            hudEl.EnableInClassList("fighting", fighting);
            hudEl.EnableInClassList("roaming", !fighting);
            if (p != null) UpdateBars(playerBars, p, dt);
            playerBars.root.EnableInClassList("hidden", p == null);
            enemyBars.root.EnableInClassList("hidden", enemy == null);
            vs.EnableInClassList("hidden", enemy == null);
            if (enemy != null) UpdateBars(enemyBars, enemy, dt);

            if (comboTimer > 0)
            {
                comboTimer -= dt;
                if (comboTimer <= 0) combo.text = "";
            }
            float ck = Mathf.Clamp01((now - comboPopAt) / 0.2f);
            combo.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.35f, 1, EaseOut(ck)));

            UpdateStory(p, dt);
            UpdateBoss(p, dt);
            UpdatePrompt();
            UpdateHotbar(p);
            UpdateButtons();
            UpdateNotes(dt);
            UpdateNotices();
            UpdateBanner();
            UpdateFloaters();
            UpdateBubbles();
            UpdateMarkers(p);
        }

        static float EaseOut(float k) => 1 - (1 - k) * (1 - k) * (1 - k);

        /// <summary>Who's on the right-hand bars: the fighter you're squared up to (and one you've just put down).</summary>
        Fighter Opponent(Fighter p)
        {
            var t = p.target;
            if (t == null) return null;
            if (p.SquaredUp) return t;
            return t.IsKO && p.DistTo(t) < Fighter.SQUARE_UP_RANGE * 1.5f ? t : null;
        }

        bool IsFighting(Fighter p)
        {
            if (world.Arena != null && world.Arena.lockRadius > 0) return true;
            foreach (var a in world.Actors)
                if (a.brain != null && !a.fighter.IsKO && a.fighter.team != p.team && a.fighter.DistTo(p) < 12) return true;
            return false;
        }

        /// <summary>The player's name on their bar: a blank or "Unknown" name shows YOU (Hud.ts playerLabel).</summary>
        public static string PlayerLabel(string name)
        {
            var n = (name ?? "").Trim();
            return n.Length == 0 || n.ToLowerInvariant() == "unknown" ? "YOU" : n.ToUpperInvariant();
        }

        void UpdateBars(BarSet b, Fighter f, float dt)
        {
            var v = f.vitals;
            float hp = Mathf.Max(0, v.health / v.MaxHealth);
            float rec = Mathf.Max(0, Mathf.Min(1 - hp, v.recoverable / v.MaxHealth));
            float st = Mathf.Max(0, v.stamina / v.MaxStamina);
            // Damage trail: holds briefly, then slides down to the real value.
            if (hp >= b.trail) { b.trail = hp; b.trailHold = 0; }
            else
            {
                b.trailHold += dt;
                if (b.trailHold > 0.45f) b.trail = Mathf.Max(hp, b.trail - dt * 0.6f);
            }
            Set(b.name, b == playerBars ? PlayerLabel(f.name) : (f.name ?? "").ToUpperInvariant());
            var second = f.secondaryStyle != null ? " \u00b7 swap: " + (f.usingSecondary ? f.primaryStyle : f.secondaryStyle).name : "";
            Set(b.style, (f.tag ?? f.style.name) + second);
            Set(b.hpText, Mathf.CeilToInt(v.health) + " / " + Mathf.RoundToInt(v.MaxHealth));
            bool blink = (now % 0.4f) >= 0.2f;
            b.hp.Set(hp, b.trail, rec);
            b.st.Set(st, 0, 0, v.fatigue, v.fatigue == "exhausted" && blink);
            b.root.EnableInClassList("exhausted", v.fatigue == "exhausted");
            b.root.EnableInClassList("tired", v.fatigue == "tired");
            b.root.EnableInClassList("ko", f.IsKO);
            Set(b.fatigue, f.IsKO ? "K.O." : v.fatigue == "exhausted" ? "EXHAUSTED" : v.fatigue == "tired" ? "TIRED" : "");
            bool blinkLabel = (f.IsKO || v.fatigue == "exhausted") && (now % 0.5f) >= 0.25f;
            b.fatigue.style.opacity = blinkLabel ? 0.35f : 1;
        }

        static void Set(Label l, string t)
        {
            if (l.text != t) l.text = t;
        }

        public static int XpForNextLevel(int level) => Mathf.RoundToInt(100 * Mathf.Pow(level, 1.5f));

        void UpdateStory(Fighter p, float dt)
        {
            Set(lvl, "LVL " + GameSession.Level);
            Set(money, "\u00a3" + GameSession.Cash);
            Set(clockText, HudModel.Clock);
            foreach (var per in new[] { "morning", "afternoon", "evening", "night" }) clockText.EnableInClassList(per, HudModel.Period == per);
            xpFill.style.width = Length.Percent(Mathf.Min(100, GameSession.Xp / (float)Mathf.Max(1, XpForNextLevel(GameSession.Level)) * 100));
            Set(objective, GameSession.Objective ?? "");
            objective.EnableInClassList("off", string.IsNullOrEmpty(GameSession.Objective));
            Set(route, HudModel.Route ?? "");
            route.EnableInClassList("off", string.IsNullOrEmpty(HudModel.Route));

            // The weapon in your hands and its wear; police heat.
            var w = p != null ? p.weapon : null;
            weaponChip.EnableInClassList("off", w == null);
            if (w != null)
            {
                Set(weaponName, w.data.name);
                float c = w.data.durability > 0 ? Mathf.Clamp01(w.hits / (float)w.data.durability) : 1;
                weaponFill.style.width = Length.Percent(c * 100);
                weaponFill.style.backgroundColor = Mesh2D.Hex(c > 0.5f ? "#6ad04a" : c > 0.25f ? "#e8c040" : "#e84a3a");
            }
            float heat = HudModel.Heat;
            bool hot = HudModel.Police || heat >= 60;
            heatChip.EnableInClassList("off", heat <= 0 && !HudModel.Police);
            heatChip.EnableInClassList("hot", hot);
            var hc = hot ? Mesh2D.Hex("#c8102e") : new Color(22 / 255f, 23 / 255f, 20 / 255f, 0.88f);
            if (heatPlate.top != hc) { heatPlate.Colours(hc, hc); heatPlate.ring = hot ? Color.white : new Color(245 / 255f, 246 / 255f, 250 / 255f, 0.22f); }
            Set(heatText, HudModel.Police ? "POLICE" : heat >= 60 ? "WANTED " + Mathf.RoundToInt(heat) : "HEAT " + Mathf.RoundToInt(heat));
            statusStrip.EnableInClassList("off", w == null && heat <= 0 && !HudModel.Police);

            UpdateNeeds();
        }

        string needsKey = "";
        static readonly Dictionary<string, string> NeedIcons = new Dictionary<string, string> { { "hunger", "food" }, { "energy", "sleep" }, { "hygiene", "shower" }, { "oral", "tooth" }, { "bladder", "toilet" }, { "nutrition", "food" } };

        void UpdateNeeds()
        {
            var key = "";
            foreach (var n in HudModel.Needs) key += n.key + ":" + n.urgency + "|";
            if (key == needsKey) return;
            needsKey = key;
            needsEl.Clear();
            foreach (var n in HudModel.Needs)
            {
                var chip = E("need-chip u" + n.urgency, Img("Badges/" + (NeedIcons.TryGetValue(n.key, out var ic) ? ic : "info"), "need-icon"));
                needsEl.Add(chip);
            }
        }

        void UpdateBoss(Fighter p, float dt)
        {
            Fighter boss = null;
            string name = null, title = null;
            if (HudModel.Boss != null && HudModel.Boss.fighter != null) { boss = HudModel.Boss.fighter; name = HudModel.Boss.name; title = HudModel.Boss.title; }
            else if (world != null && p != null)
                foreach (var a in world.Actors)
                    if (a.archetype != null && a.archetype.boss && a.fighter.team != p.team && a.fighter.DistTo(p) < 20) { boss = a.fighter; name = a.archetype.name; break; }
            bossBar.EnableInClassList("off", boss == null);
            bossBar.EnableInClassList("over-hotbar", HudModel.Hotbar != null);
            if (boss == null) { bossTrail = 1; return; }
            float frac = Mathf.Max(0, boss.vitals.health / boss.vitals.MaxHealth);
            Set(bossName, (name ?? boss.name).ToUpperInvariant() + (string.IsNullOrEmpty(title) ? "" : " \u2014 " + title.ToUpperInvariant()));
            bossTrail = frac >= bossTrail ? frac : Mathf.Max(frac, bossTrail - dt * 0.4f);
            bossHp.Set(frac, bossTrail, 0);
        }

        void UpdatePrompt()
        {
            var text = HudModel.Prompt ?? "";
            var key = text + (HudModel.PromptInteract ? "\u0002" : "");
            if (key != promptKey)
            {
                promptKey = key;
                prompt.Clear();
                var rest = text;
                int cut = rest.IndexOf('\u0001');
                if (cut >= 0)
                {
                    prompt.Add(L(rest.Substring(0, cut).ToUpperInvariant(), "prompt-what f-head-900"));
                    rest = rest.Substring(cut + 1);
                }
                var parts = rest.Split('\u27e6', '\u27e7');
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i].Length == 0) continue;
                    prompt.Add(i % 2 == 1 ? L(parts[i], "kbd f-ui-700") : L(parts[i].Trim(), "prompt-text f-ui-600"));
                }
                prompt.EnableInClassList("locked", text.EndsWith("(locked)"));
                prompt.EnableInClassList("interact", HudModel.PromptInteract);
                prompt.EnableInClassList("off", text.Length == 0);
            }
            subBar.EnableInClassList("off", HudModel.Submission == null);
            if (HudModel.Submission != null) subFill.style.width = Length.Percent(Mathf.Clamp(HudModel.Submission.Value, 0, 100));
        }

        void UpdateHotbar(Fighter p)
        {
            var views = HudModel.Hotbar;
            hotbar.EnableInClassList("off", views == null);
            if (views == null) return;
            float wait = Mathf.Clamp01(HudModel.HotbarWait);
            for (int i = 0; i < 4; i++)
            {
                var h = hb[i];
                var v = i < views.Length ? views[i] : null;
                var icon = v != null && !string.IsNullOrEmpty(v.icon) ? v.icon : SlotEmpty[i];
                if (h.icon != icon)
                {
                    h.icon = icon;
                    var t = Art(icon);
                    h.ico.style.backgroundImage = t != null ? new StyleBackground(t) : new StyleBackground();
                }
                h.slot.EnableInClassList("empty", v == null);
                Set(h.n, v != null && v.count > 1 ? "\u00d7" + v.count : "");
                h.n.EnableInClassList("off", h.n.text.Length == 0);
                h.bar.EnableInClassList("off", v == null || v.wear == null);
                if (v != null && v.wear != null)
                {
                    float c = Mathf.Clamp01(v.wear.Value);
                    h.barFill.style.width = Length.Percent(c * 100);
                    h.barFill.style.backgroundColor = Mesh2D.Hex(c > 0.5f ? "#6ad04a" : c > 0.25f ? "#e8c040" : "#e84a3a");
                }
                // The wait after a use: a dark sweep over the slot, from the top down.
                h.cd.style.top = Length.Percent((1 - wait) * 100);
                h.cd.EnableInClassList("off", i == 3 || wait <= 0);
            }
        }

        void UpdateButtons()
        {
            if (HudModel.SlotsCap > 0)
            {
                Set(bagCount, HudModel.SlotsUsed + "/" + HudModel.SlotsCap);
                bagBtn.EnableInClassList("full", HudModel.SlotsUsed >= HudModel.SlotsCap);
            }
            bagCount.EnableInClassList("off", HudModel.SlotsCap <= 0);
            bellDot.EnableInClassList("off", unread == 0);
            bailBtn.EnableInClassList("off", HudModel.BailCost == null);
            if (HudModel.BailCost != null) Set(bailCost, HudModel.BailCost.Value > 0 ? "drop \u00a3" + HudModel.BailCost.Value : "they\u2019ll remember");
        }

        // ---- floaters, bubbles, markers --------------------------------------------------------------------

        sealed class Floating { public VisualElement el; public float born; public Vector3 at; }
        readonly List<Floating> floating = new List<Floating>();

        /// <summary>A damage number rising from a point in the world (dmg, clean or block).</summary>
        public void Floater(Vector3 worldPos, string text, string kind)
        {
            if (!built) return;
            var l = L(text, "floater f-head-900 " + kind);
            floaters.Add(l);
            floating.Add(new Floating { el = l, born = now, at = worldPos + Vector3.up * Storeys.At(worldPos.x, worldPos.z) });
        }

        Camera Cam => cam != null ? cam : Camera.main;

        /// <summary>A world point on the HUD panel, or null if it's behind the camera.</summary>
        Vector2? Project(Vector3 p)
        {
            var c = Cam;
            if (c == null || root.panel == null) return null;
            var vp = c.WorldToViewportPoint(p);
            if (vp.z <= 0) return null;
            var size = root.layout.size;
            return new Vector2(vp.x * size.x, (1 - vp.y) * size.y);
        }

        void UpdateFloaters()
        {
            for (int i = floating.Count - 1; i >= 0; i--)
            {
                var f = floating[i];
                float k = (now - f.born) / 0.8f;
                var pt = Project(f.at);
                if (k >= 1 || pt == null) { f.el.RemoveFromHierarchy(); floating.RemoveAt(i); continue; }
                float e = 1 - (1 - k) * (1 - k);
                f.el.style.left = pt.Value.x;
                f.el.style.top = pt.Value.y - 60 * e;
                f.el.style.opacity = 1 - e;
            }
        }

        readonly Dictionary<FightWorld.Actor, VisualElement> bubbleEls = new Dictionary<FightWorld.Actor, VisualElement>();
        readonly List<FightWorld.Actor> drop = new List<FightWorld.Actor>();

        void UpdateBubbles()
        {
            drop.Clear();
            foreach (var kv in bubbleEls) drop.Add(kv.Key);
            if (world != null)
                foreach (var a in world.Actors)
                {
                    if (a.say == null || Time.time > a.sayUntil || a.fighter.IsKO) continue;
                    drop.Remove(a);
                    if (!bubbleEls.TryGetValue(a, out var el) || (string)el.userData != a.say)
                    {
                        el?.RemoveFromHierarchy();
                        var tail = new HgTriangle { dir = HgTriangle.Dir.Down, colour = Mesh2D.Hex("#0d1120") };
                        tail.AddToClassList("speech-tail");
                        el = E("speech", L(a.say, "speech-text f-ui-600"), tail);
                        el.userData = a.say;
                        bubbles.Add(el);
                        bubbleEls[a] = el;
                    }
                    var pt = Project(a.ViewTransform.position + Vector3.up * 2.05f);
                    el.style.display = pt == null ? DisplayStyle.None : DisplayStyle.Flex;
                    if (pt != null) { el.style.left = Mathf.Round(pt.Value.x); el.style.top = Mathf.Round(pt.Value.y) - 8; }
                }
            foreach (var a in drop) { bubbleEls[a].RemoveFromHierarchy(); bubbleEls.Remove(a); }
        }

        /// <summary>A crew member says something: a bubble with their name over their head (Hud.speech).</summary>
        public void Speech(FightWorld.Actor a, string name, string text)
        {
            if (a == null) return;
            a.say = text;
            a.sayUntil = Time.time + Mathf.Min(6, 2.2f + text.Length * 0.045f);
        }

        readonly List<HgTriangle> markerEls = new List<HgTriangle>();

        /// <summary>Red arrows at the screen's edge for anyone coming at you from out of view.</summary>
        void UpdateMarkers(Fighter p)
        {
            int n = 0;
            var c = Cam;
            if (p != null && c != null && world != null)
                foreach (var a in world.Actors)
                {
                    var f = a.fighter;
                    if (a.brain == null || f.IsKO || f.target != p) continue;
                    var at = a.ViewTransform.position + Vector3.up * 1.2f;
                    var vp = c.WorldToViewportPoint(at);
                    if (vp.z > 0 && vp.x >= 0 && vp.x <= 1 && vp.y >= 0 && vp.y <= 1) continue;
                    var local = c.transform.InverseTransformPoint(at);
                    int side = local.x < 0 ? -1 : 1;
                    float y = vp.z > 0 ? 1 - vp.y : 0.5f;
                    if (n >= markerEls.Count)
                    {
                        var m = new HgTriangle();
                        m.AddToClassList("edge-marker");
                        markers.Add(m);
                        markerEls.Add(m);
                    }
                    var el = markerEls[n++];
                    el.style.display = DisplayStyle.Flex;
                    el.dir = side < 0 ? HgTriangle.Dir.Left : HgTriangle.Dir.Right;
                    el.MarkDirtyRepaint();
                    float h = root.layout.height;
                    el.style.top = Mathf.Clamp(y, 0.12f, 0.88f) * h;
                    el.style.left = side < 0 ? 4 : StyleKeyword.Auto;
                    el.style.right = side < 0 ? StyleKeyword.Auto : 4;
                    bool near = f.DistTo(p) < 3;
                    el.EnableInClassList("near", near);
                    el.style.opacity = near ? 0.6f + 0.4f * Mathf.PingPong(now / 0.6f, 1) : 0.55f;
                }
            for (int i = n; i < markerEls.Count; i++) markerEls[i].style.display = DisplayStyle.None;
        }
    }

    /// <summary>A quick burst where a hit lands.</summary>
    public sealed class HitFlash : MonoBehaviour
    {
        public float size = 0.35f;
        float t;
        void Update()
        {
            t += Time.deltaTime;
            float k = t / 0.12f;
            transform.localScale = Vector3.one * size * (0.4f + k);
            if (k >= 1) Destroy(gameObject);
        }
    }
}
