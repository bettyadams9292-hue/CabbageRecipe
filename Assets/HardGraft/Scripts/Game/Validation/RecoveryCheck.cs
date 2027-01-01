#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Sim;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// The recovery's repeatable test (Docs/recovery/): plays the real game in a test save folder with a virtual
    /// keyboard and mouse, and writes report.txt and pictures. Parts: "input", "people", "light" (comma separated).
    /// A line starting PASS or FAIL is a check; anything else is a measurement.
    /// </summary>
    public sealed partial class RecoveryCheck : MonoBehaviour
    {
        const string Key_ = "HardGraft.RecoveryCheck";

        static string OwnFiles()
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return string.Join(";", Directory.GetFiles(Application.persistentDataPath, "*.json*").OrderBy(x => x, StringComparer.Ordinal).Select(x => Path.GetFileName(x) + "=" + Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(x)))));
        }

        public static string Run(string folder, string parts = "input,people,light")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "busy";
            Directory.CreateDirectory(folder);
            var own = OwnFiles();
            Core.SaveStore.UseTestSaves("recovery");
            bool locked = false;
            try
            {
                SessionState.SetString(Key_, folder + "|" + parts + "|" + own);
                EditorApplication.LockReloadAssemblies(); locked = true;
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                SessionState.EraseString(Key_);
                if (locked) EditorApplication.UnlockReloadAssemblies();
                Core.SaveStore.UseRealSaves();
                throw;
            }
            return "started";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var s = SessionState.GetString(Key_, "");
            if (s == "") return;
            SessionState.EraseString(Key_);
            var p = s.Split('|');
            var c = new GameObject("RecoveryCheck").AddComponent<RecoveryCheck>();
            c.folder = p[0]; c.parts = p[1].Split(','); c.own = p[2];
        }

        string folder, own;
        string[] parts;
        int pass, fail;
        readonly StringBuilder log = new StringBuilder();
        Keyboard kb;
        Mouse mouse;
        InputSettings.BackgroundBehavior wasBackground;
        InputSettings.EditorInputBehaviorInPlayMode wasEditor;
        readonly List<Key> held = new List<Key>();
        Vector2 mouseAt;

        void Say(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "report.txt"), log.ToString()); }
        void Check(string name, bool ok, string found = "") { if (ok) pass++; else fail++; Say((ok ? "PASS  " : "FAIL  ") + name + (found == "" ? "" : "  [" + found + "]")); }
        void Trouble(string text, string stack, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) Say("!! " + text + "\n   " + string.Join("\n   ", stack.Split('\n').Take(3))); }

        // ---- the virtual keyboard and mouse
        void SendKeys() => InputSystem.QueueStateEvent(kb, new KeyboardState(held.ToArray()));
        void Press(Key k) { if (!held.Contains(k)) held.Add(k); SendKeys(); }
        void Release(Key k) { held.Remove(k); SendKeys(); }
        void SendMouse(Vector2 delta, bool left) { mouseAt += delta; InputSystem.QueueStateEvent(mouse, new MouseState { position = mouseAt, delta = delta }.WithButton(MouseButton.Left, left)); }
        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
        static IEnumerator Secs(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        IEnumerator Tap(Key k, int hold = 2) { Press(k); yield return Frames(hold); Release(k); yield return Frames(3); }
        /// <summary>The middle of an element, in the screen's pixels (origin at the bottom left, as the mouse has it).</summary>
        static Vector2 On(UnityEngine.UIElements.VisualElement e)
        {
            var r = e.worldBound; var panel = e.panel.visualTree.worldBound;
            return new Vector2(r.center.x / panel.width * Screen.width, (1 - r.center.y / panel.height) * Screen.height);
        }
        IEnumerator Click(UnityEngine.UIElements.VisualElement e)
        {
            var to = On(e);
            SendMouse(to - mouseAt, false); yield return Frames(3);
            SendMouse(Vector2.zero, true); yield return Frames(3);
            SendMouse(Vector2.zero, false); yield return Frames(4);
        }

        IEnumerator Picture(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            Tone(name, t);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(85));
            Destroy(t);
        }
        void Tone(string name, Texture2D t)
        {
            var px = t.GetPixels32();
            double r = 0, g = 0, b = 0, sat = 0; int n = 0, dark = 0;
            for (int i = 0; i < px.Length; i += 37)
            {
                var c = px[i]; r += c.r; g += c.g; b += c.b; n++;
                int hi = Math.Max(c.r, Math.Max(c.g, c.b)), lo = Math.Min(c.r, Math.Min(c.g, c.b));
                if (hi > 0) sat += (hi - lo) / (double)hi;
                if (hi < 40) dark++;
            }
            Say($"picture {name}: average {r / n:0},{g / n:0},{b / n:0}, colourfulness {sat / n:0.00}, near black {100.0 * dark / n:0}%");
        }
        /// <summary>A picture from anywhere, by a camera like the game's own.</summary>
        void Shoot(string name, Vector3 from, Vector3 to, float fov = 45)
        {
            var go = new GameObject("RecoveryCheck camera");
            var cam = go.AddComponent<Camera>();
            var main = Camera.main;
            if (main != null) cam.CopyFrom(main);
            cam.fieldOfView = fov;
            go.transform.position = from; go.transform.LookAt(to);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            TownPlan.TownCars.Draw(cam, true); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            Tone(name, t);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(85));
            RenderTexture.active = null; cam.targetTexture = null;
            DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }

        GameContext ctx;
        CameraRig rig;
        Hud hud;
        Fighter P => ctx.world.Player;
        string CursorNow => Cursor.lockState + (Cursor.visible ? ", showing" : ", hidden");
        Vector3 At => GameData.ToUnity(P.pos);

        IEnumerator Start()
        {
            Application.logMessageReceived += Trouble;
            // Unity gives the keyboard and mouse to the editor when the Game view hasn't the focus: not during this.
            wasBackground = InputSystem.settings.backgroundBehavior;
            wasEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            kb = InputSystem.AddDevice<Keyboard>("HG_RecoveryKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("HG_RecoveryMouse");
            float limit = Time.realtimeSinceStartup + 90;
            while ((GameSystems.Get<People.Pedestrians>()?.Ctx?.Player == null || Hud.Current == null) && Time.realtimeSinceStartup < limit) yield return null;
            var peds = GameSystems.Get<People.Pedestrians>();
            if (peds == null || Core.SaveStore.TestFolder == null) { Say("!! never started, or not in the test save folder"); Done(); yield break; }
            ctx = peds.Ctx; hud = Hud.Current; rig = FindAnyObjectByType<CameraRig>();
            ctx.areas.autoSave = false;
            kb.MakeCurrent(); mouse.MakeCurrent();
            mouseAt = new Vector2(Screen.width / 2f, Screen.height / 2f);
            SendMouse(Vector2.zero, false);
            yield return Secs(1.5f);
            Say($"started in {GameSession.Area}, clock {HudModel.Clock}, screen {Screen.width}x{Screen.height}, {1 / Time.smoothDeltaTime:0} fps");
            Say("cameras " + FindObjectsByType<Camera>().Length + ", audio listeners " + FindObjectsByType<AudioListener>().Length + ", event systems " + FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length);
#if UNITY_EDITOR
            LoopBreaker.Watch(gameObject, folder);
#endif
            foreach (var part in parts)
            {
                Say("\n== " + part);
                var run = part == "fittings" ? Fittings() : part == "input" ? Inputs() : part == "combat" ? Combat() : part == "people" ? Peds(peds) : part == "light" ? Lights() : part == "hours" ? Hours() : part == "layout" ? Layout() : part == "streets" ? Streets(peds) : part == "living" ? Living(peds) : part == "weather" ? Weather() : part == "audit" ? Audit() : part == "night" ? Night() : part == "look" ? Look() : part == "doors" ? Doors() : part == "incidents" ? Incidents(peds) : null;
                if (run == null) continue;
                // By hand, so that one part's exception ends that part and not the run.
                var stack = new Stack<IEnumerator>(); stack.Push(run);
                while (stack.Count > 0)
                {
                    bool more; object cur = null;
                    try { more = stack.Peek().MoveNext(); if (more) cur = stack.Peek().Current; }
                    catch (Exception e) { Check(part + " ran to the end", false, e.ToString()); break; }
                    if (!more) { stack.Pop(); continue; }
                    if (cur is IEnumerator inner) stack.Push(inner); else yield return cur;
                }
                held.Clear(); SendKeys();
                hud.CloseAll();
                yield return Frames(3);
            }
            Say($"\n{pass} passed, {fail} failed");
            Done();
        }

        // ================================================================ controls, cursor, menus
        IEnumerator Walks(string when)
        {
            var from = At; float yaw = rig.yaw;
            Press(Key.W); yield return Secs(0.7f); Release(Key.W);
            var d = At - from; d.y = 0;
            yield return Secs(0.25f);
            // Whichever way is open: turned round if a wall was ahead.
            if (d.magnitude < 0.4f)
            {
                from = At; Press(Key.S); yield return Secs(0.7f); Release(Key.S);
                d = At - from; d.y = 0; yield return Secs(0.25f);
            }
            Check("walks " + when, d.magnitude >= 0.4f, d.magnitude.ToString("0.00") + " m in 0.7 s");
        }

        // ================================================================ fighting: control always comes back
        IEnumerator Combat()
        {
            hud.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1);
            var keys = new[] { Key.J, Key.I, Key.K, Key.L, Key.J, Key.K, Key.C, Key.LeftShift, Key.U, Key.Space, Key.W, Key.A, Key.S, Key.D };
            var rnd = new System.Random(5);
            Fighter Lad(float ahead) { var f = ctx.world.SpawnEnemy("thug", At + Quaternion.Euler(0, rig.yaw, 0) * new Vector3(ahead * 0.3f, 0, ahead), 0); ctx.areas.Own(f, "thug"); return f; }
            IEnumerator Works(string after)
            {
                held.Clear(); SendKeys(); hud.CloseAll();
                float till = Time.realtimeSinceStartup + 8;
                while (!P.IsFree && Time.realtimeSinceStartup < till) yield return null;
                bool free = P.IsFree; string why = Core.ControlWatch.Why(ctx.world);
                P.vitals.RestoreStamina(9999); yield return Frames(4);
                bool hit = false; Press(Key.J); float end = Time.realtimeSinceStartup + 0.6f; int n = 0;
                while (Time.realtimeSinceStartup < end) { hit |= P.IsAttacking; if (++n == 3) Release(Key.J); yield return null; }
                Release(Key.J); yield return Secs(0.7f);
                Check("after " + after + ": free, and a punch comes out", free && hit, (free ? "" : "not free ") + (hit ? "" : "no punch ") + (why ?? "controls yours"));
                yield return Walks("after " + after);
            }
            // Mashing, cut short by a hit: this is what used to lock you out of fighting for good.
            for (int i = 0; i < 6; i++) { Press(Key.J); yield return Frames(2); Release(Key.J); yield return Frames(2); }
            Say("  mashed: " + (P.flailing ? "flailing" : "not flailing") + ", " + P.state);
            P.EnterHitReaction("hitstun", 20); yield return Works("mashing and being hit");
            P.EnterHitReaction("knockdown", 0); yield return Works("being knocked down");
            { var f = Lad(0.8f); yield return Frames(2); Grapple.Start(f, P, "ground", ctx.world.Sim.frame, ctx.world.Sim.bus); yield return Secs(0.3f); string was = P.state; ctx.areas.TakeOut(f); yield return Works("the one holding you goes (" + was + ")"); }
            // Two real opponents, every key at random, with the menus thrown in.
            var lads = new List<Fighter> { Lad(2.5f), Lad(3.5f) }; float stop = Time.realtimeSinceStartup + 30; int presses = 0; var seen = new HashSet<string>();
            while (Time.realtimeSinceStartup < stop)
            {
                var k = keys[rnd.Next(keys.Length)]; if (held.Contains(k)) Release(k); else { Press(k); presses++; }
                if (rnd.Next(60) == 0) { yield return Tap(Key.P); yield return Frames(3); hud.CloseAll(); }
                P.vitals.health = P.vitals.MaxHealth; foreach (var f in lads) f.vitals.health = f.vitals.MaxHealth;
                if (rnd.Next(25) == 0) P.vitals.RestoreStamina(9999);
                seen.Add(P.state); yield return Secs(0.05f);
            }
            Say("  " + presses + " presses, states: " + string.Join(" ", seen));
            yield return Picture("combat-fight");
            foreach (var f in lads) ctx.areas.TakeOut(f);
            yield return Works("30 seconds of a real fight");
            Check("controls never stuck", Core.ControlWatch.Stuck == 0, Core.ControlWatch.LastStuck ?? "");
        }

        IEnumerator Inputs()
        {
            Check("the title menu is up at the start", hud.ScreenOpen);
            Check("the title menu has a free mouse", Cursor.lockState == CursorLockMode.None && Cursor.visible, CursorNow);
            yield return Picture("input-menu");
            hud.CloseAll();
            ctx.areas.Arrive("estate", "start", false);
            yield return Secs(1);
            Check("play has the mouse captured", Cursor.lockState == CursorLockMode.Locked && !Cursor.visible, CursorNow);
            yield return Walks("straight after starting");
            yield return Picture("input-play");

            // Each direction against the camera.
            foreach (var (k, a) in new[] { (Key.W, 0f), (Key.D, 90f), (Key.S, 180f), (Key.A, 270f) })
            {
                var from = At; float yaw = rig.yaw;
                Press(k); yield return Secs(0.6f); Release(k);
                var d = At - from; d.y = 0;
                float off = d.magnitude < 0.2f ? 999 : Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, yaw + a));
                Check(k + " goes the way the camera says", off < 25, d.magnitude.ToString("0.00") + " m, " + off.ToString("0") + " deg off");
                yield return Secs(0.3f);
            }
            // Looking.
            { float y = rig.yaw; for (int i = 0; i < 5; i++) { SendMouse(new Vector2(40, 0), false); yield return null; } yield return Frames(2);
              Check("the mouse turns the camera", Mathf.Abs(Mathf.DeltaAngle(y, rig.yaw)) > 5, Mathf.DeltaAngle(y, rig.yaw).ToString("0.0") + " deg"); SendMouse(Vector2.zero, false); }

            // Fight keys: does each reach the fighter? (state, or an attack started)
            foreach (var (k, what) in new[] { (Key.J, "light punch"), (Key.K, "light kick"), (Key.L, "heavy kick"), (Key.C, "jump"), (Key.LeftShift, "dodge"), (Key.Space, "block"), (Key.U, "grab") })
            {
                int got = 0; const int times = 5; string seen = "";
                for (int n = 0; n < times; n++)
                {
                    // An exhausted fighter is refused a heavy (the game's own rule, Fighter.StartMove): test the key on a fresh one.
                    P.vitals.RestoreStamina(9999); yield return Frames(3);
                    Press(k); float end = Time.realtimeSinceStartup + 0.45f; bool acted = false; int f = 0;
                    while (Time.realtimeSinceStartup < end)
                    {
                        if (P.state != "idle" && P.state != "walk") { acted = true; seen = P.state; }
                        if (++f == (k == Key.Space ? 6 : 2)) Release(k);
                        yield return null;
                    }
                    Release(k);
                    if (acted) got++;
                    float till = Time.realtimeSinceStartup + 2.5f;
                    while (P.state != "idle" && P.state != "walk" && Time.realtimeSinceStartup < till) yield return null;
                }
                Check(what + " (" + k + ") answers every press", got == times, got + " of " + times + " " + seen);
            }

            // Menu keys, out of a fight: something has to happen on screen.
            foreach (var (k, what) in new[] { (Key.P, "phone"), (Key.B, "bag"), (Key.I, "bag"), (Key.M, "map"), (Key.Tab, "map"), (Key.H, "character"), (Key.G, "crew") })
            {
                hud.CloseAll(); yield return Frames(3);
                float yaw = rig.yaw, pitch = rig.pitch;
                yield return Tap(k);
                bool open = hud.ScreenOpen;
                Check(k + " opens the " + what, open);
                if (!open) continue;
                Check("  the mouse is free in it", Cursor.lockState == CursorLockMode.None && Cursor.visible, CursorNow);
                yield return Picture("input-" + what + "-" + k);
                for (int i = 0; i < 4; i++) { SendMouse(new Vector2(-30, 12), false); yield return null; }
                Check("  the camera stays still", Mathf.Abs(Mathf.DeltaAngle(yaw, rig.yaw)) < 0.01f && Mathf.Abs(pitch - rig.pitch) < 0.01f);
                yield return Tap(k);
                Check("  the same key closes it", !hud.ScreenOpen);
                if (hud.ScreenOpen) { yield return Tap(Key.Escape); Check("  Esc closes it", !hud.ScreenOpen); }
                Check("  the camera comes back where it was", Mathf.Abs(Mathf.DeltaAngle(yaw, rig.yaw)) < 0.5f && Mathf.Abs(pitch - rig.pitch) < 0.5f, Mathf.DeltaAngle(yaw, rig.yaw).ToString("0.0") + " deg");
                Check("  the mouse is captured again", Cursor.lockState == CursorLockMode.Locked, CursorNow);
                yield return Walks("after the " + what);
            }

            // Pause: by key, ten times over.
            int opened = 0, closed = 0;
            for (int i = 0; i < 10; i++)
            {
                yield return Tap(Key.Escape); if (hud.ScreenOpen && Time.timeScale == 0) opened++;
                yield return Tap(Key.Escape); if (!hud.ScreenOpen && Time.timeScale > 0) closed++;
            }
            Check("Esc pauses and resumes, ten times", opened == 10 && closed == 10, opened + " opened, " + closed + " closed");
            yield return Walks("after pausing");

            // Keys pressed in a menu must not go off when it closes.
            foreach (var (k, what) in new[] { (Key.J, "punch"), (Key.C, "jump"), (Key.LeftShift, "dodge"), (Key.U, "grab") })
            {
                if (!hud.ScreenOpen) yield return Tap(Key.Escape);
                yield return Tap(k);
                yield return Tap(Key.Escape);
                string did = "nothing";
                float end = Time.realtimeSinceStartup + 0.6f;
                while (Time.realtimeSinceStartup < end) { if (P.state != "idle" && P.state != "walk") did = P.state; yield return null; }
                Check("a " + what + " pressed in the pause menu doesn't go off after it", did == "nothing", did);
                yield return Secs(0.8f);
            }
            // Space chooses Resume, and mustn't leave him blocking or stuck.
            yield return Tap(Key.Escape); yield return Tap(Key.Space); yield return Secs(0.3f);
            Check("Space on Resume resumes", !hud.ScreenOpen && Time.timeScale > 0, P.state);

            // The mouse on the HUD, in play.
            Press(Key.LeftAlt); yield return Frames(4);
            Check("the mouse can be freed for the HUD in play (hold Alt)", Cursor.lockState == CursorLockMode.None && Cursor.visible, CursorNow);
            { float y = rig.yaw; for (int i = 0; i < 4; i++) { SendMouse(new Vector2(25, 0), false); yield return null; } yield return Frames(2);
              Check("  the camera stays still while it's free", Mathf.Abs(Mathf.DeltaAngle(y, rig.yaw)) < 0.01f); }
            yield return Picture("input-hud-free");
            foreach (var (cls, what) in new[] { ("phone-btn", "phone"), ("bag-btn", "bag"), ("pause-btn", "pause menu") })
            {
                hud.CloseAll(); yield return Frames(3);
                Press(Key.LeftAlt); yield return Frames(4);
                var doc = hud.GetComponent<UnityEngine.UIElements.UIDocument>();
                var b = UnityEngine.UIElements.UQueryExtensions.Q(doc.rootVisualElement, null, cls);
                yield return Click(b);
                Check("clicking the HUD's button opens the " + what, hud.ScreenOpen);
                Release(Key.LeftAlt);
            }
            Release(Key.LeftAlt); hud.CloseAll(); yield return Frames(4);
            Check("letting go captures the mouse again", Cursor.lockState == CursorLockMode.Locked, CursorNow);
            yield return Walks("after using the HUD");

            // Every line of the pause and title menus does something.
            foreach (var title in new[] { false, true })
            {
                int lines = 0;
                for (int i = 0; ; i++)
                {
                    hud.CloseAll(); yield return Frames(2);
                    if (title) GameSystems.Action("quit"); else hud.OpenPause();
                    yield return Secs(title ? 1.8f : 0.1f);
                    var doc = hud.GetComponent<UnityEngine.UIElements.UIDocument>();
                    var items = UnityEngine.UIElements.UQueryExtensions.Query(doc.rootVisualElement, null, "nav-item").ToList();
                    lines = items.Count;
                    if (i >= lines) break;
                    string label = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(items[i]).text;
                    if (label == "SAVE AND QUIT" || label == "NEW GAME") continue;
                    var top = items[i].parent;
                    int notes = ScreenChanges();
                    yield return Click(items[i]);
                    bool changed = top.panel == null || top.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None || !Visible(top) || !hud.ScreenOpen || ScreenChanges() != notes;
                    Check((title ? "title" : "pause") + " menu: clicking " + label + " does something", changed);
                }
            }
            hud.CloseAll(); yield return Frames(3);

            // Through a door and back.
            ctx.areas.Arrive("home", "start", false); yield return Secs(0.6f);
            yield return Walks("inside, after a change of place");
            Check("play still has the mouse captured", Cursor.lockState == CursorLockMode.Locked, CursorNow);
            ctx.areas.Arrive("estate", "start", false); yield return Secs(0.6f);
            yield return Walks("outside again");
        }
        static bool Visible(UnityEngine.UIElements.VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == UnityEngine.UIElements.DisplayStyle.None) return false; return true; }
        int ScreenChanges()
        {
            var doc = hud.GetComponent<UnityEngine.UIElements.UIDocument>();
            var n = UnityEngine.UIElements.UQueryExtensions.Q(doc.rootVisualElement, "notices"); var s = UnityEngine.UIElements.UQueryExtensions.Q(doc.rootVisualElement, "ntfStack");
            return (n?.childCount ?? 0) + (s?.childCount ?? 0);
        }

        // ================================================================ people
        IEnumerator Peds(People.Pedestrians peds)
        {
            GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60;
            foreach (var street in new[] { "estate", "high_street", "city" })
            {
                hud.CloseAll();
                ctx.areas.Arrive(street, "", false); float came = Time.realtimeSinceStartup;
                yield return Secs(2); while (peds.civilians.Count < 6 && Time.realtimeSinceStartup - came < 25) yield return Secs(0.5f); Say($"  {street}: {peds.civilians.Count} people about after {Time.realtimeSinceStartup - came:0.0} s"); Check($"{street}: people are about soon after you arrive", peds.civilians.Count >= 6, $"{peds.civilians.Count}");
                var last = new Dictionary<int, Vector3>();
                var offs = new List<float>(); var bodyOffs = new List<float>(); var worst = new List<(float off, string who)>();
                var strides = new List<float>();
                float end = Time.realtimeSinceStartup + 6, turn = 0;
                while (Time.realtimeSinceStartup < end)
                {
                    // Only people on the screen are posed, so keep looking where the most walkers are.
                    if (Time.realtimeSinceStartup > turn)
                    {
                        turn = Time.realtimeSinceStartup + 1.5f; var you = ctx.PlayerPos; float Way(People.Ped q) => Mathf.Atan2(q.at.x - you.x, q.at.z - you.z) * Mathf.Rad2Deg;
                        var going = peds.civilians.Where(q => q.f.state == "walk").ToList();
                        if (going.Count > 0) rig.yaw = going.Select(Way).OrderByDescending(y => going.Count(q => Mathf.Abs(Mathf.DeltaAngle(Way(q), y)) < 25)).First();
                    }
                    yield return Secs(0.1f);   // by time: at 200 frames a second nobody gets 5 cm in four frames
                    foreach (var c in peds.civilians)
                    {
                        if (c.view == null || !c.view.isActiveAndEnabled) continue;
                        var at = c.view.transform.position; at.y = 0;
                        bool had = last.TryGetValue(c.b.id, out var was); last[c.b.id] = at;
                        var d = at - was;
                        if (!had || d.magnitude < 0.05f || d.magnitude > 1.5f) continue;
                        float off = Vector3.Angle(d, c.view.transform.forward);
                        offs.Add(off);
                        float body = Vector3.Angle(d, Body(c.view));
                        bodyOffs.Add(body);
                        if (body > 40) worst.Add((body, c.brain.kind + " " + c.brain.activity + (c.crossTo != null ? " crossing" : "") + " look " + c.view.name));
                    }
                }
                float Pct(List<float> l, float q) => l.Count == 0 ? -1 : l.OrderBy(x => x).ElementAt((int)((l.Count - 1) * q));
                Say($"{street}: {1 / Mathf.Max(0.0001f, Time.smoothDeltaTime):0} fps, {peds.civilians.Count} people, {offs.Count} samples of someone walking");
                Say($"  the object's front against its travel: middle {Pct(offs, .5f):0} deg, 95% under {Pct(offs, .95f):0}");
                Say($"  the BODY's front (hips) against its travel: middle {Pct(bodyOffs, .5f):0} deg, 95% under {Pct(bodyOffs, .95f):0}");
                foreach (var g in worst.GroupBy(w => w.who).OrderByDescending(g => g.Count()).Take(6)) Say($"  {g.Count()} x {g.Key}, about {g.Average(w => w.off):0} deg");
                Check(street + ": people face the way they walk", bodyOffs.Count > 10 && Pct(bodyOffs, .95f) < 30, bodyOffs.Count + " samples");
                // Crossing the road, made to happen: walkers sent to a spot on somebody else's pavement across the way.
                {
                    var sent = new List<(People.Ped c, Vector3 was)>(); var cross = new List<float>(); int still = 0; string why = "";
                    // Nobody behind the camera is posed (Pedestrians.Draw), so look where the most of them are and send those.
                    var eye = ctx.PlayerPos; float To(People.Ped q) => Mathf.Atan2(q.at.x - eye.x, q.at.z - eye.z) * Mathf.Rad2Deg;
                    var can = peds.civilians.Where(q => q.crossTo == null && q.view != null).ToList();
                    float look = can.Count == 0 ? rig.yaw : can.Select(To).OrderByDescending(y => can.Count(q => Mathf.Abs(Mathf.DeltaAngle(To(q), y)) < 25)).First();
                    rig.yaw = look; yield return Frames(3); Say($"  looking {look:0} for walkers, camera at {(Camera.main != null ? Camera.main.transform.eulerAngles.y : -1):0}, {can.Count(q => Mathf.Abs(Mathf.DeltaAngle(To(q), look)) < 25)} of {can.Count} there");
                    foreach (var c in can.OrderBy(q => Mathf.Abs(Mathf.DeltaAngle(To(q), look)) < 25 ? 0 : 1).ThenBy(q => (q.at - eye).sqrMagnitude))
                    {
                        if (sent.Count == 6) break;
                        var o = peds.civilians.FirstOrDefault(q => q.way != c.way && Vector3.Distance(q.at, c.at) > 14 && Vector3.Distance(q.at, c.at) < 60);
                        if (o == null) continue;
                        c.brain.release(); c.crossTo = o.way; c.crossX = o.b.x; c.crossZ = o.b.z; c.crossDir = 1; sent.Add((c, c.view.transform.position));
                    }
                    for (float until = Time.time + 0.7f; Time.time < until;) { if (sent.Count > 0) rig.yaw = To(sent[0].c); yield return null; }   // time to turn round, watched
                    for (int i = 0; i < sent.Count; i++) sent[i] = (sent[i].c, sent[i].c.view.transform.position);
                    bool shot = false;
                    for (int n = 0; n < 12; n++)
                    {
                        if (sent.Count > 0) rig.yaw = To(sent.OrderBy(q => (q.c.at - ctx.PlayerPos).sqrMagnitude).First().c);
                        yield return Secs(0.1f);
                        for (int i = 0; i < sent.Count; i++)
                        {
                            var (c, was) = sent[i]; if (n == 5) why += $" [{(c.view == null ? "no body" : !c.view.isActiveAndEnabled ? "body off" : "body")}, {(c.crossTo == null ? "done" : "crossing")}, {(c.at - ctx.PlayerPos).magnitude:0} m from you, moved {(c.view == null ? 0 : (c.view.transform.position - was).magnitude):0.00}, {(peds.civilians.Contains(c) ? "" : "gone")} {c.f.state}]"; if (c.view == null || c.crossTo == null) continue;
                            var now = c.view.transform.position; var to = c.crossTo == null ? Vector3.zero : c.crossTo.World(c.crossX, c.crossZ) - c.at; var d = now - was; d.y = 0; sent[i] = (c, now);
                            if (d.magnitude < 0.03f) continue;
                            cross.Add(Vector3.Angle(d, Body(c.view)));
                            if (cross[cross.Count - 1] > 30) Say($"    {cross[cross.Count - 1]:0} deg: {(c.crossTo == null ? "over, on the pavement" : "crossing")}, {(c.at - ctx.PlayerPos).magnitude:0} m off, {(to.magnitude):0.0} m to go, moved {d.magnitude:0.00}");
                            if (c.f.state != "walk" && c.f.state != "run") still++;
                            if (!shot && n > 4) { shot = true; var m = now + Vector3.up; Shoot("people-" + street + "-crossing", m + Vector3.Cross(d.normalized, Vector3.up) * 3.4f, m, 40); }
                        }
                    }
                    Check(street + ": people crossing a road face the way they go, and walk", cross.Count > 10 && Pct(cross, .95f) < 30 && still == 0, (cross.Count > 10 ? "" : why + " ") + sent.Count + " sent over, " + cross.Count + " samples, middle " + Pct(cross, .5f).ToString("0") + " deg, 95% under " + Pct(cross, .95f).ToString("0") + ", " + still + " sliding");
                }
                int took = 0;
                foreach (var w in peds.civilians.Where(c => c.f.state == "walk" && c.crossTo == null).OrderBy(c => (c.at - ctx.PlayerPos).sqrMagnitude).Take(6).ToList())
                {
                    // Bring the player near, so that they're drawn as they are in play, and film them from their left.
                    if (took == 2) break;
                    var dir = new Vector3(w.f.vel.x, 0, w.f.vel.z).normalized; if (dir == Vector3.zero) continue;
                    var side = Vector3.Cross(dir, Vector3.up);
                    var c0 = w.view.transform.position + Vector3.up;
                    if (Physics.Linecast(c0 + side * 3.6f, c0 + side * 0.6f)) side = -side;
                    if (Physics.Linecast(c0 + side * 3.6f, c0 + side * 0.6f)) continue;
                    ctx.world.Player.pos = ctx.world.Player.prevPos = new V3(c0.x - dir.x * 5, 0, c0.z - dir.z * 5);
                    rig.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    yield return Secs(0.5f);
                    for (int k = 0; k < 3; k++)
                    {
                        c0 = w.view.transform.position + Vector3.up;
                        Shoot($"people-{street}-{took}-side{k}", c0 + side * 3.4f, c0, 40);
                        if (k == 0) Shoot($"people-{street}-{took}-ahead", c0 + dir * 3.4f + Vector3.up * 0.3f, c0, 40);
                        yield return Secs(0.18f);
                    }
                    Say($"  filmed {w.view.name}, {w.brain.kind}, going {dir}, from the side {side}");
                    took++;
                }
                yield return Picture("people-" + street + "-view");
            }
        }
        /// <summary>Which way the skinned body faces, from its own thigh bones: up x (right to left)… whatever the object says.</summary>
        static Vector3 Body(HumanRigView v)
        {
            Transform l = null, r = null, toeL = null, footL = null;
            foreach (var t in v.GetComponentsInChildren<Transform>())
            {
                if (t.name == "upperleg01.L") l = t; else if (t.name == "upperleg01.R") r = t;
                else if (t.name == "foot.L") footL = t; else if (t.name.StartsWith("toe1-1.L")) toeL = t;
            }
            if (l == null || r == null) return v.transform.forward;
            var across = l.position - r.position; across.y = 0;
            var f = Vector3.Cross(Vector3.up, across).normalized;
            // The toes say which of the two ways is the front.
            if (toeL != null && footL != null) { var toe = toeL.position - footL.position; toe.y = 0; if (Vector3.Dot(toe, f) < 0) f = -f; }
            return f;
        }

        // ================================================================ the look of the outdoors
        /// <summary>One street through the day, as the game's clock lights it.</summary>
        IEnumerator Hours()
        {
            hud.CloseAll();
            ctx.areas.Arrive("high_street", "", false);
            yield return Secs(1.5f);
            var sun = FindObjectsByType<Light>().First(l => l.type == LightType.Directional);
            foreach (int h in new[] { 7, 8, 10, 13, 16, 18, 20, 23 })
            {
                GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + h * 60;
                yield return Frames(6);
                Say($"{h}:00 sun {sun.intensity:0.00}, {sun.transform.eulerAngles.x:0} deg up, sky light {RenderSettings.ambientSkyColor}, lamps wanted {Core.GameClock.Now.lamps:0.0}, lamps lit {FindObjectsByType<Light>().Count(l => l.type != LightType.Directional && l.isActiveAndEnabled)}");
                var at = ctx.PlayerPos;
                yield return Picture("hours-" + h.ToString("00"));
            }
        }
        IEnumerator Lights()
        {
            GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60;
            hud.CloseAll();
            foreach (var street in new[] { "estate", "high_street", "city" })
            {
                ctx.areas.Arrive(street, "", false);
                yield return Secs(1.5f);
                yield return Picture("light-" + street);
                var at = ctx.PlayerPos;
                Shoot("light-" + street + "-high", at + new Vector3(-22, 16, -22), at + new Vector3(8, 0, 8), 55);
            }
            var sun = FindObjectsByType<Light>().First(l => l.type == LightType.Directional);
            Say($"clock {HudModel.Clock}: sun {sun.intensity:0.00} {sun.color} at {sun.transform.eulerAngles}, ambient {RenderSettings.ambientMode} sky {RenderSettings.ambientSkyColor} side {RenderSettings.ambientEquatorColor} ground {RenderSettings.ambientGroundColor}, fog {RenderSettings.fog} {RenderSettings.fogColor}");
            ctx.areas.Arrive("home", "", false);
            yield return Secs(1);
            yield return Picture("light-room");
            ctx.areas.Arrive("city", "", false);
            yield return Secs(1.5f);
            var mats = new Dictionary<Material, int>(); int none = 0;
            foreach (var r in FindObjectsByType<Renderer>()) foreach (var m in r.sharedMaterials) if (m == null) none++; else mats[m] = mats.TryGetValue(m, out var n) ? n + 1 : 1;
            Say(mats.Count + " materials in use, empty slots " + none + ", broken shaders " + mats.Keys.Count(m => m.shader == null || m.shader.name.Contains("Error")));
            foreach (var g in mats.Keys.GroupBy(m => m.shader.name)) Say($"  {g.Key}: {g.Count()}");
            foreach (var m in mats.OrderByDescending(k => k.Value).Take(70))
            {
                var c = m.Key.HasProperty("_BaseColor") ? ColorUtility.ToHtmlStringRGB(m.Key.GetColor("_BaseColor")) : "";
                var t = m.Key.HasProperty("_BaseMap") ? m.Key.GetTexture("_BaseMap") : m.Key.HasProperty("baseColorTexture") ? m.Key.GetTexture("baseColorTexture") : null;
                Say($"    {m.Value} x {m.Key.name} {c} {(t != null ? t.name : "no texture")} metal {(m.Key.HasProperty("_Metallic") ? m.Key.GetFloat("_Metallic") : m.Key.HasProperty("metallicFactor") ? m.Key.GetFloat("metallicFactor") : 0):0.0} smooth {(m.Key.HasProperty("_Smoothness") ? m.Key.GetFloat("_Smoothness") : 0):0.00}");
            }
        }

        /// <summary>Every street: where you arrive, what stands on crossing roads, and whether its pavement can be walked end to end.</summary>
        /// <summary>Every main street of the game from above and from its pavement, and whether its people are where people can be.</summary>
        IEnumerator Streets(People.Pedestrians peds)
        {
            GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60;
            int bad = 0, all = 0; var plan = ctx.town.Plan;
            foreach (var p in ctx.town.Placements.ToList())
            {
                if (LevelData.Get(p.id) == null) continue; if (p.id.Length == 4 && p.id[0] == 't' && p.id[2] == 'd' && p.id[3] != '1') continue;
                
#if UNITY_EDITOR
                LoopBreaker.Doing(p.id);
#endif
                hud.CloseAll(); ctx.areas.Arrive(p.id, "", false); yield return Secs(1.3f);
                var frame = ctx.areas.StreetFrame(p.id); if (frame == null) { Say("  " + p.id + ": no frame"); continue; }
                var way = new People.StreetWay(frame, null); double mid = (way.MinX + way.MaxX) / 2; var c = way.World(mid, way.MinZ); var a = way.World(way.MinX, way.MinZ); var b = way.World(way.MaxX, way.MinZ); var along = (b - a).normalized;
                int inside = 0, n = 0; string who = "";
                foreach (var q in peds.civilians)
                {
                    if (q.view == null) continue; n++; var at = q.view.transform.position; string on = "";
                    if (plan != null) foreach (int i in plan.plotsIn.In(World.Cells.At(at))) { var t = plan.plots[i]; var v = new Vector2(at.x, at.z); if (InQuad(v, t.f0, t.f1, t.b1, t.b0) && Mathf.Abs(Dist(v, t.f0, t.f1)) > 1.2f) on = "no. " + t.no + " " + plan.streets[t.street].name; }
                    if (on != "") { inside++; if (who.Length < 90) who += on + "; "; }
                }
                all += n; bad += inside; Say($"  {p.id}: {n} people, {inside} on private land {who}; from ({a.x:0},{a.z:0}) to ({b.x:0},{b.z:0}), player ({ctx.PlayerPos.x:0},{ctx.PlayerPos.z:0})");
                Shoot("street-" + p.id + "-top", c + Vector3.up * 95 - along * 1f, c, 50); var eye = way.World(way.MinX + 8, way.MinZ + 1) + Vector3.up * 1.8f; Shoot("street-" + p.id + "-eye", eye, eye + along * 20 + Vector3.up * 0.4f, 62);
            }
            Check("nobody walks on private land", bad == 0, bad + " of " + all);
        }
        static float Dist(Vector2 p, Vector2 a, Vector2 b) => TownPlan.TownData.SegDist(p, a, b, out _);
        static bool InQuad(Vector2 p, params Vector2[] q) { bool inn = false; for (int i = 0, j = 3; i < 4; j = i++) if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) inn = !inn; return inn; }

        IEnumerator Layout()
        {
            GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60;
            hud.CloseAll();
            int inRoad = 0, streets = 0, shut = 0, things = 0, cleared = 0;
            foreach (var p in ctx.town.Placements.ToList())
            {
                if (LevelData.Get(p.id) == null) continue;
                ctx.areas.Arrive(p.id, "", false);
                yield return Secs(0.5f);
                streets++;
                var at = ctx.PlayerPos;
                bool road = ctx.town.IsRoad(at); if (road) inRoad++;
                var frame = ctx.areas.StreetFrame(p.id);
                string walk = "no frame";
                if (frame != null)
                {
                    var way = new People.StreetWay(frame, null);
                    int steps = 0, blocked = 0; var where = new List<string>();
                    Physics.SyncTransforms();
                    var player = ctx.world.Player;
                    for (double x = way.MinX + 1; x < way.MaxX - 1; x += 1)
                    {
                        steps++; bool open = false; string hit = "";
                        double z1 = double.IsInfinity(way.civMaxZ) ? way.MaxZ : way.civMaxZ;
                        for (double z = way.MinZ + 0.35; z <= z1 + 0.2 && !open; z += 0.25)
                        {
                            var q = way.World(x, z);
                            var h = Physics.OverlapCapsule(q + Vector3.up * 0.5f, q + Vector3.up * 1.5f, 0.28f, ~0, QueryTriggerInteraction.Ignore).FirstOrDefault(c => c.GetComponentInParent<HumanRigView>() == null);
                            if (h == null) open = true; else hit = h.name;
                        }
                        if (!open) { blocked++; if (where.Count < 4) where.Add(x.ToString("0") + " " + hit); }
                    }
                    if (blocked > 0) shut++;
                    walk = "pavement shut at " + blocked + " of " + steps + " m" + (where.Count > 0 ? " (" + string.Join(", ", where) + ")" : "");
                }
                ctx.town.onRoads.TryGetValue(p.id, out var on); ctx.town.cleared.TryGetValue(p.id, out int gone);
                things += on?.Count ?? 0; cleared += gone;
                Say($"  {p.id}: {(road ? "ARRIVES IN THE ROAD" : "arrives off the road")}; {gone} things cleared off crossing roads; still on them: {(on == null || on.Count == 0 ? "none" : string.Join(", ", on.GroupBy(n => n).Select(g => g.Count() + " " + g.Key)))}; {walk}");
            }
            Check("nobody arrives in the road", inRoad == 0, inRoad + " of " + streets);
            Check("every street's pavement can be walked end to end", shut == 0, shut + " of " + streets + " shut somewhere");
            Check("nothing built stands on a crossing road", things == 0, things + " things; " + cleared + " loose ones cleared");
        }

        void Done()
        {
            Application.logMessageReceived -= Trouble;
            EditorApplication.ExitPlaymode();
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= Trouble;
            if (kb != null) InputSystem.RemoveDevice(kb);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.backgroundBehavior = wasBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = wasEditor;
            EditorApplication.UnlockReloadAssemblies();
            Say(OwnFiles() == own ? "the player's own files: unchanged" : "!! THE PLAYER'S OWN FILES CHANGED");
            Say("END");
        }
    }
}
#endif
