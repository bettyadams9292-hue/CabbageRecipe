using System;
using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Shell
{
    /// <summary>What the shell knows about the player beyond GameSession (the creator fills it).</summary>
    public static class ShellState
    {
        /// <summary>The fighter's name (character/Character.ts name); blank until the creator is ported.</summary>
        public static string CharacterName = "";
        /// <summary>The main menu has been shown this run (it comes up once, when the game starts).</summary>
        public static bool MenuShown;

        /// <summary>Play Mode can start without a script reload: the menu comes up at the start of every play.</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { MenuShown = false; CharacterName = ""; }
    }

    /// <summary>
    /// The title and main menu (ui/screens.ts mainMenu over ui/menuScene.ts), shown when the game starts and on
    /// "Save and quit". Continue goes back to the street; New game starts the story again; Controls, Settings and Saves
    /// open their screens. Training ground and Character are raised as actions for the systems that own them.
    /// </summary>
    public sealed class MainMenu : GameSystem
    {
        public const string Version = "0.4.0";
        public override int Order => 900;

        public override void Boot()
        {
            if (!Application.isPlaying || ShellState.MenuShown) return;
            ShellState.MenuShown = true;
            Show();
        }

        public override bool Action(string name)
        {
            if (name != "quit") return false;
            Show();
            return true;
        }

        /// <summary>Game.ts showMainMenu: "Name · level 3 · District" for Continue.</summary>
        static string ContinueText()
        {
            if (!GameSession.HasSave) return null;
            var lv = LevelData.Get(GameSession.Area);
            var district = lv != null && !string.IsNullOrEmpty(lv.district) ? lv.district : GameSession.District;
            var name = string.IsNullOrEmpty(ShellState.CharacterName) ? "" : ShellState.CharacterName + " \u00b7 ";
            return name + "level " + GameSession.Level + " \u00b7 " + district;
        }

        public void Show(Hud on = null)
        {
            var hud = on != null ? on : Hud.Current;
            if (hud == null) return;
            hud.CloseAll();
            Sound.Sounds.Music("menu");   // the street's own takes over once you're playing (SoundSystem)
            Sound.Sounds.Street(0);
            var g = new GameScreen();
            g.root.AddToClassList("hg-menu");
            g.root.Add(MenuScene.Build());
            var shade = Hud.Box("menu-shade");
            shade.style.backgroundImage = new StyleBackground(HgTex.Horizontal("menu-shade-h",
                (0, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.72f)), (0.26f, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.38f)), (0.46f, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0))));
            var shade2 = Hud.Box("menu-shade");
            shade2.style.backgroundImage = new StyleBackground(HgTex.Vertical("menu-shade-v", (0.76f, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0)), (1, new Color(7 / 255f, 8 / 255f, 12 / 255f, 0.55f))));
            var shade3 = Hud.Box("menu-shade");
            shade3.style.backgroundImage = new StyleBackground(HgTex.Radial("menu-shade-r", (0.58f, new Color(0, 0, 0, 0)), (1, new Color(0, 0, 0, 0.4f))));
            g.root.Add(shade); g.root.Add(shade2); g.root.Add(shade3);
            var logo = Hud.Box("menu-logo");
            var lt = Hud.Art("Menu/logo");
            if (lt != null) { logo.style.backgroundImage = new StyleBackground(lt); logo.style.height = 576f * lt.height / Mathf.Max(1, lt.width); }
            g.root.Add(logo);

            var cont = ContinueText();
            var list = Hud.Box("menu-list");
            int n = 0;
            void Item(string label, string sub, string cls, Action go)
            {
                var item = Hud.NavItem(label, sub, cls);
                list.Add(item);
                g.Add(item, go);
                // hgm-item: each slides in from the left, 70 ms apart, after the logo.
                item.style.opacity = 0;
                float delay = 0.75f + n++ * 0.07f, born = Time.unscaledTime;
                item.schedule.Execute(() =>
                {
                    float k = Mathf.Clamp01((Time.unscaledTime - born - delay) / 0.5f);
                    float e = 1 - (1 - k) * (1 - k) * (1 - k);
                    item.style.opacity = e;
                    item.style.marginLeft = -12 * (1 - e);
                }).Every(16).Until(() => Time.unscaledTime - born > delay + 0.55f);
            }
            if (cont != null) Item("Continue", cont, "primary", () => hud.CloseAll());
            Item("New game", "Create a new fighter and start the story", cont != null ? "" : "primary", NewGame);
            if (GameSession.HasSave) Item("Training ground", "Spar, drill combos, try every style", "", () => HudModel.Raise("training"));
            if (GameSession.HasSave) Item("Character", "Stats and look", "", () => HudModel.Raise("character"));
            Item("Saves", "Three slots, backups to download and bring back", "", () => HudModel.Raise("saves"));
            Item("Settings", "Sound, picture, difficulty", "", () => HudModel.Raise("settings"));
            Item("Controls", "Every button, on every pad", "", () => hud.ShowControls());
            Item("Credits", "Who made what", "", () => CreditsScreen.Show(hud));
            g.root.Add(list);
            g.root.Add(ScreenKit.L("EARLY BUILD " + Version, "menu-footer f-ui-400"));
            // The main menu has nowhere to go back to.
            g.Back = () => { };
            hud.Open(g);
        }

        /// <summary>Start the story again (Game.ts newGame): make your fighter first, and nothing's touched until they're made.</summary>
        void NewGame()
        {
            if (!CreatorScreen.Can) { Start(null, null); return; }
            Hud.Current.CloseAll();
            CreatorScreen.New(Start, () => Show());
        }

        void Start(PlayerCharacter made, Look.Appearance look)
        {
            Hud.Current?.CloseAll();
            // Chosen on purpose: saving is on again (an unreadable old save is already copied to RescuedSaves).
            GameSession.SaveBlocked = false;
            GameSession.NewGame(made);
            GameSystems.NewGame();
            if (look != null) Look.PeopleBridge.Keep(look);
            ShellState.CharacterName = GameSession.Character.name;
            var p = Ctx?.Player;
            if (p != null) { p.Respawn(); p.vitals.Reset(); }
            Ctx?.areas?.Arrive(GameSession.Area, GameSession.Entry, false);
            GameSession.Notify();
        }
    }

    /// <summary>
    /// The start screen's moving picture (ui/menuScene.ts): a slow loop of the painted streets with one of the fighters
    /// in front; each shot pans for 9 s, then crossfades (1.4 s) to the next pairing. 4 streets and 5 fighters step
    /// together, so all 20 pairings come round before any repeats.
    /// </summary>
    public static class MenuScene
    {
        const int Streets = 4, Fighters = 5;
        const float ShotS = 9f, FadeS = 1.4f;

        public static (int street, int fighter, int dir) Pairing(int n) => (n % Streets, (n * 2) % Fighters, n % 2 == 1 ? -1 : 1);

        static VisualElement Shot(int n)
        {
            var p = Pairing(n);
            var street = Hud.Box("menu-street");
            var st = Hud.Art("Menu/street-" + (p.street + 1));
            if (st != null) street.style.backgroundImage = new StyleBackground(st);
            var fighter = Hud.Box("menu-fighter");
            var ft = Hud.Art("Menu/fighter-" + (p.fighter + 1));
            if (ft != null) { fighter.style.backgroundImage = new StyleBackground(ft); fighter.style.width = Length.Percent(100f * 1080 / 1920 * ft.width / Mathf.Max(1, ft.height)); }
            var shot = Hud.Box("menu-shot", street, fighter);
            shot.userData = p.dir;
            return shot;
        }

        public static VisualElement Build()
        {
            var stage = Hud.Box("menu-stage");
            int n = UnityEngine.Random.Range(0, Streets * Fighters);
            var current = Shot(n);
            stage.Add(current);
            float born = Time.unscaledTime;
            VisualElement incoming = null;
            float inAt = 0;
            stage.schedule.Execute(() =>
            {
                float t = Time.unscaledTime;
                Pan(current, (t - born) / (ShotS + FadeS));
                if (incoming == null && t - born >= ShotS)
                {
                    incoming = Shot(++n);
                    incoming.style.opacity = 0;
                    stage.Add(incoming);
                    inAt = t;
                }
                if (incoming != null)
                {
                    float k = Mathf.Clamp01((t - inAt) / FadeS);
                    incoming.style.opacity = Mathf.SmoothStep(0, 1, k);
                    Pan(incoming, (t - inAt) / (ShotS + FadeS));
                    if (k >= 1)
                    {
                        current.RemoveFromHierarchy();
                        current = incoming;
                        incoming = null;
                        born = inAt;
                    }
                }
            }).Every(16).Until(() => stage.panel == null && Time.unscaledTime - born > 1);
            return stage;
        }

        /// <summary>menu-street-r / menu-fighter-r keyframes: the street drifts one way, the fighter the other.</summary>
        static void Pan(VisualElement shot, float k)
        {
            k = Mathf.Clamp01(k);
            int dir = shot.userData is int d ? d : 1;
            var street = shot[0];
            var fighter = shot[1];
            street.style.translate = new Translate(Length.Percent(dir * Mathf.Lerp(2.6f, -2.6f, k)), 0);
            street.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.06f, 1.1f, k));
            fighter.style.marginLeft = dir * Mathf.Lerp(-2.2f, 2.2f, k) * 19.2f;
            fighter.style.scale = new Scale(Vector3.one * Mathf.Lerp(1, 1.025f, k));
        }
    }
}
