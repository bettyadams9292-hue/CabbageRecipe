#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using HardGraft.Sim;

namespace HardGraft.Game.UI
{
    /// <summary>
    /// Editor only: shows the HUD (Hud.uxml, driven by a Hud component) over a render of the main camera, at the
    /// 1920 x 1080 reference size scaled to the window, so it can be looked at and captured without play mode.
    /// </summary>
    public sealed class HudPreviewWindow : EditorWindow
    {
        public VisualElement Stage { get; private set; }
        RenderTexture shot;

        public static HudPreviewWindow Open(float widthPoints)
        {
            var w = GetWindow<HudPreviewWindow>(true, "HUD preview", true);
            float h = widthPoints * 9 / 16f;
            w.minSize = w.maxSize = new Vector2(widthPoints, h);
            w.position = new Rect(40, 60, widthPoints, h);
            return w;
        }

        /// <summary>Put a fresh copy of the HUD tree on the stage, with the camera's view behind it, and hand it to the Hud.</summary>
        public void Show(Hud hud, Camera cam)
        {
            rootVisualElement.Clear();
            float scale = position.width / 1920f;
            var back = new VisualElement();
            back.style.position = Position.Absolute;
            back.style.left = 0; back.style.top = 0; back.style.right = 0; back.style.bottom = 0;
            if (cam != null)
            {
                if (shot == null) shot = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.DontSave };
                var prev = cam.targetTexture;
                cam.targetTexture = shot;
                cam.Render();
                cam.targetTexture = prev;
                back.style.backgroundImage = Background.FromRenderTexture(shot);
            }
            else back.style.backgroundColor = new Color(0.04f, 0.05f, 0.09f);
            rootVisualElement.Add(back);
            Stage = new VisualElement();
            Stage.style.position = Position.Absolute;
            Stage.style.left = 0; Stage.style.top = 0;
            Stage.style.width = 1920; Stage.style.height = 1080;
            Stage.style.transformOrigin = new TransformOrigin(0, 0);
            Stage.style.scale = new Scale(new Vector3(scale, scale, 1));
            var vta = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/HardGraft/UI/Hud.uxml");
            var tree = vta.CloneTree();
            tree.style.position = Position.Absolute;
            tree.style.left = 0; tree.style.top = 0; tree.style.right = 0; tree.style.bottom = 0;
            Stage.Add(tree);
            rootVisualElement.Add(Stage);
            hud.AttachTo(tree);
        }

        /// <summary>What the window shows, as it is on screen (the window must not be covered); null if it's off screen.</summary>
        public Texture2D Capture()
        {
            int sw = Screen.currentResolution.width, sh = Screen.currentResolution.height;
            var px = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(Vector2.zero, sw, sh);
            // The screen comes back bottom row first; the window's rect is measured from the top.
            float ppp = EditorGUIUtility.pixelsPerPoint;
            var r = position;
            int x0 = Mathf.RoundToInt(r.x * ppp), top = Mathf.RoundToInt(r.y * ppp);
            int w = Mathf.Min(sw - x0, Mathf.RoundToInt(r.width * ppp)), h = Mathf.Min(sh - top, Mathf.RoundToInt(r.height * ppp));
            if (w <= 0 || h <= 0) return null;
            int y1 = sh - top - h;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var outp = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) outp[y * w + x] = px[(y1 + y) * sw + x0 + x];
            t.SetPixels(outp);
            t.Apply();
            return t;
        }

        /// <summary>
        /// Sample scenes for checking the HUD against the web game: roam (story HUD, notifications, banner, prompt),
        /// fight (both bars, boss bar, combo, call-out, red edge), pause, outcome, controls, moves.
        /// </summary>
        public static Hud Demo(string scene, float width = 940)
        {
            var old = GameObject.Find("HudPreview");
            if (old) DestroyImmediate(old);
            var go = new GameObject("HudPreview") { hideFlags = HideFlags.DontSave };
            go.SetActive(false);
            go.AddComponent<UIDocument>();
            var hud = go.AddComponent<Hud>();
            var data = GameData.Combat;
            var p = new Fighter(new FighterConfig { id = 1, name = "You", team = "player", attributes = Attributes.All(6), level = 2, style = data.Style("street"), secondaryStyle = data.Style("boxing") });
            p.vitals.health = 0.46f * p.vitals.MaxHealth; p.vitals.recoverable = 0.135f * p.vitals.MaxHealth; p.vitals.stamina = 0.52f * p.vitals.MaxStamina; p.vitals.fatigue = "tired";
            var e = new Fighter(new FighterConfig { id = 2, name = "Street Thug", team = "enemy", attributes = Attributes.All(5), level = 1, style = data.Style("street") });
            e.tag = "Street Thug";
            e.vitals.health = 0.44f * e.vitals.MaxHealth; e.vitals.recoverable = 0.09f * e.vitals.MaxHealth; e.vitals.stamina = 0.8f * e.vitals.MaxStamina;
            hud.previewPlayer = p;
            hud.previewEnemy = scene == "fight" ? e : null;
            GameSession.Cash = 245; GameSession.Level = 3; GameSession.Xp = 140; GameSession.Objective = "Get past the estate lads on Tanner Road"; GameSession.AreaName = "Tanner Road Estate";
            HudModel.District = ""; HudModel.Clock = "Mon 21:40"; HudModel.Period = "night"; HudModel.Heat = 30; HudModel.SlotsUsed = 1; HudModel.SlotsCap = 4;
            HudModel.Fighting = scene == "fight";
            HudModel.Prompt = scene == "roam" ? "Front door\u0001\u27e6E\u27e7 Go home" : ""; HudModel.PromptInteract = scene == "roam";
            HudModel.Boss = scene == "fight" ? new HudModel.BossInfo { fighter = e, name = "Big Dunc", title = "The Brute" } : null;
            var win = Open(width);
            win.position = new Rect(10, 80, width, width * 9 / 16f);
            win.Show(hud, Camera.main);
            hud.Tick(0.016f);
            switch (scene)
            {
                case "roam":
                    hud.Toast("Cash: picked up \u00a330", "cash");
                    hud.Toast("Pockets full: no room for the crowbar", "warn");
                    hud.ShowBanner("", "Tanner Road Estate");
                    break;
                case "fight":
                    for (int i = 0; i < 30; i++) hud.Tick(0.016f);
                    p.vitals.health -= 8;
                    hud.Hurt(0.6f);
                    hud.ShowCombo(4);
                    hud.Notify("COUNTER", "warn");
                    break;
                case "pause": hud.OpenPause(); break;
                case "outcome": hud.ShowKnockedOut(61, 245, new[] { "Street Thug" }, null); break;
                case "controls": hud.ShowControls(); break;
                case "moves": hud.previewPlayer = p; hud.ShowMovesFor(p); break;
                case "menu": new HardGraft.Game.Shell.MainMenu().Show(hud); break;
                case "kit":
                {
                    var g = new GameScreen();
                    var page = ScreenKit.Page(g, "The Crown", sub: "Sheila's behind the bar", wallet: ScreenKit.Wallet(245, 1000), area: "pub");
                    page.Tabs(new[] { "Drinks", "Food", "Hire" }, 0, i => { });
                    page.Section("Drinks");
                    page.Row("Pint of bitter", "Takes the edge off: +5 health", "£4", "Buy", () => { }, icon: "Icons/pub");
                    page.Row("Double whisky", "Steadies the hands", "£9", "Buy", () => { }, ScreenKit.Tone.Cost);
                    page.Row("Champagne", "Not tonight", "£60", "Too dear", null);
                    page.Stats(("On you", "£245", true), ("Drinks", "3", false), ("Tab", "£12", false));
                    page.Bar("Health", 0.46f, "61 / 133");
                    page.Note("Bought a pint of bitter.");
                    var grid = page.Grid();
                    page.Tile("Items/first_aid", "First aid kit", 2, true, () => { }, grid);
                    page.Tile("Items/energy_drink", "Energy drink", 1, false, () => { }, grid);
                    page.Done();
                    hud.Open(g);
                    break;
                }
            }
            for (int i = 0; i < 40; i++) hud.Tick(0.025f);
            win.Repaint();
            return hud;
        }

        /// <summary>Save what the window shows as a PNG.</summary>
        public static string Save(string path)
        {
            // The whole screen, upright (the caller crops to the window: Rect(10, 80, width, width * 9 / 16)).
            int sw = Screen.currentResolution.width, sh = Screen.currentResolution.height;
            var px = UnityEditorInternal.InternalEditorUtility.ReadScreenPixel(Vector2.zero, sw, sh);
            var t = new Texture2D(sw, sh, TextureFormat.RGBA32, false);
            t.SetPixels(px);
            t.Apply();
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            return path;
        }

        void OnDestroy()
        {
            if (shot != null) DestroyImmediate(shot);
        }
    }
}
#endif
