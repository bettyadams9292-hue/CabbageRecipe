#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game.Core;
using HardGraft.Sim;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Plays the real game with a dog in it, in a test save folder with a keyboard of its own, and writes report.txt and
    /// pictures. Parts: "walk,puppy,needs,fight,pack,screens,save". Hard Graft > Tests > Dogs.
    /// </summary>
    public sealed partial class DogPlayTest : MonoBehaviour
    {
        const string KEY = "HardGraft.DogPlayTest";

        [MenuItem("Hard Graft/Tests/Dogs")]
        static void Menu() => Debug.Log("[dogs] test " + Run(Path.GetFullPath("Logs/dogs"), "walk,puppy,needs,fight,pack,screens,save"));

        public static string Run(string folder, string parts, string breeds = "")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "busy";
            Directory.CreateDirectory(folder);
            Where(parts); SaveStore.UseTestSaves("dogs");
            SessionState.SetString(KEY, folder + "|" + parts + "|" + breeds);
            asked = DateTime.UtcNow; EditorApplication.playModeStateChanged -= Again; EditorApplication.playModeStateChanged += Again;
            EditorApplication.EnterPlaymode();
            return "started";
        }

        static DateTime asked;
        /// <summary>
        /// A busy PC can take longer to get into Play than the switch to the test saves lasts, and a run begun as the last one shuts
        /// has it turned off again: it's thrown once more as this test's own Play begins. Any later Play is the player's.
        /// </summary>
        static void Again(PlayModeStateChange s)
        {
            if (s != PlayModeStateChange.ExitingEditMode) return;
            EditorApplication.playModeStateChanged -= Again;
            if (SessionState.GetString(KEY, "") == "") return;
            if ((DateTime.UtcNow - asked).TotalSeconds < 120) SaveStore.UseTestSaves("dogs");
            else SessionState.EraseString(KEY);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var s = SessionState.GetString(KEY, "");
            if (s == "") return;
            SessionState.EraseString(KEY); UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null;   // the next Play is the game
            var p = s.Split('|');
            // The town was so long starting that the switch to the test saves ran out: stop now, before anything can be saved over the player's own.
            if (SaveStore.TestFolder == null) { foreach (var a in FindObjectsByType<Areas.AreaRuntime>()) a.autoSave = false; File.WriteAllText(Path.Combine(p[0], "report.txt"), "!! not in the test save folder\nEND"); EditorApplication.ExitPlaymode(); return; }
            var t = new GameObject("Dog play test").AddComponent<DogPlayTest>();
            t.folder = p[0]; t.parts = p[1].Split(','); if (p.Length > 2 && p[2] != "") t.only = p[2].Split(',');
        }

        string folder;
        string[] parts, only = new string[0];
        int pass, fail;
        readonly StringBuilder log = new StringBuilder();
        Keyboard kb;
        readonly List<Key> held = new List<Key>();
        InputSettings.BackgroundBehavior wasBackground;
        InputSettings.EditorInputBehaviorInPlayMode wasEditor;
        DogSystem D => DogSystem.Current;
        GameContext ctx;
        Fighter P => ctx.world.Player;

        void Say(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "report.txt"), log.ToString()); }
        bool Check(string what, bool ok, string found = "") { if (ok) pass++; else fail++; Say((ok ? "PASS  " : "FAIL  ") + what + (found == "" ? "" : "  [" + found + "]")); return ok; }
        void Trouble(string text, string stack, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) { fail++; Say("!! " + text + "\n   " + string.Join("\n   ", stack.Split('\n').Take(4))); } }
        void Send() => InputSystem.QueueStateEvent(kb, new KeyboardState(held.ToArray()));
        void Press(Key k) { if (!held.Contains(k)) held.Add(k); Send(); }
        void Release(Key k) { held.Remove(k); Send(); }
        static IEnumerator Secs(float s) { float end = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < end) yield return null; }
        static IEnumerator Until(Func<bool> ok, float most) { float end = Time.realtimeSinceStartup + most; while (!ok() && Time.realtimeSinceStartup < end) yield return null; }

        IEnumerator Picture(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(88));
            Destroy(t);
        }

        /// <summary>The dog (and you) from beside it: right and forward of the dog, and how high.</summary>
        void Shoot(string name, DogView v, float right, float up, float fwd, float fov = 38, float aim = 0.45f, bool wide = false)
        {
            if (v == null) { Check("a dog to photograph: " + name, false); return; }
            var go = new GameObject("dog camera"); var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main); cam.fieldOfView = fov;
            var at = v.transform.position + Vector3.up * aim * v.Size;
            if (wide) at = Vector3.Lerp(at, GameData.ToUnity(P.pos) + Vector3.up * (v.GroundY + 0.9f), 0.5f);
            go.transform.position = at + v.transform.right * right + Vector3.up * up + v.transform.forward * fwd; go.transform.LookAt(at);
            var rt = new RenderTexture(1120, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(1120, 700, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1120, 700), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(88));
            RenderTexture.active = null; cam.targetTexture = null;
            DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }

        IEnumerator Start()
        {
            Application.logMessageReceived += Trouble;
            wasBackground = InputSystem.settings.backgroundBehavior; wasEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.runInBackground = true;
            kb = InputSystem.AddDevice<Keyboard>("HG_DogKeyboard");
            if (FindAnyObjectByType<BrackWorld>() == null) { Room(); yield return null; kb.MakeCurrent(); } else {
            yield return Until(() => D?.Ctx?.Player != null && Hud.Current != null, 90);
            if (D?.Ctx?.Player == null || SaveStore.TestFolder == null) { Say("!! never started, or not in the test save folder"); Done(); yield break; }
            ctx = D.Ctx; ctx.areas.autoSave = false; kb.MakeCurrent();
            GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60; }
            yield return Secs(1);
            foreach (var part in parts)
            {
                Say("\n== " + part);
                if (!bare) D.Restless = false;
                var run = part == "climb" ? Climbs() : part == "climbtown" ? ClimbTown() : part.StartsWith("bodily") ? Bodily(part) : part == "drills" || DRILLS.Contains(part) ? Drills(part) : part == "wander" ? Wander() : part == "endings" ? Endings() : part == "people" ? People() : part == "wear" ? Wear() : part == "crowd" ? Crowd() : part.StartsWith("outfits:") ? Outfits(part.Substring(8)) : part == "arms" ? Arms() : part == "armed" ? Armed(ARMED) : part == "armed2" ? Armed(ARMED2) : part == "throws" ? Throws() : part == "swings" ? Swings(new[] { "bat", "crowbar", "shovel", "bottle" }) : part == "swings2" ? Swings(new[] { "chair", "tv", "knife", "chain", "plank" }) : part == "uniforms" ? UniformParade() : part == "jobs" ? Jobs() : part == "lives" ? Lives() : part == "law" ? Law() : part == "rob" ? Rob() : part == "scale" ? Scale() : part == "lineup" ? Lineup(0) : part == "lineup2" ? Lineup(1) : part == "workout" ? Workout() : part == "creator" ? Creator() : part == "walk" ? Walk() : part == "idle" ? Idle() : part == "surfaces" ? Surfaces() : part == "gear" ? Gear() : part == "lead" ? Leash() : part == "parade" ? Parade() : part == "puppy" ? Puppy() : part == "needs" ? Needs() : part == "fight" ? Fight() : part == "pack" ? Pack() : part == "screens" ? Screens() : part == "save" ? SaveLoad() : part == "order" ? Order() : part == "towns" ? Towns() : part == "micky" ? Micky() : part == "feel" ? Feel() : part == "gymlook" ? GymLook() : part == "buttons" ? Buttons() : part == "strides" ? Strides() : part.StartsWith("holds:") ? InHolds(part.Substring(6)) : part.StartsWith("flow:") ? Flowing(part.Substring(5)) : part.StartsWith("getups") ? GettingUp(part) : part == "poking" ? PokingOut() : part.StartsWith("reacts") ? Reacts(part) : part.StartsWith("strikes:") ? Strikes(part.Substring(8)) : part == "moves" ? Moves() : part == "paws" ? Paws() : part == "ground" ? GroundSurvey() : part == "hills" ? Hills() : part == "senses" ? Senses() : part == "pad" ? Pads() : part == "speed" ? Speed() : part == "breeds" ? Breeds() : part == "street" ? Street() : part == "newgame" ? NewGame() : part == "open" || part == "wall" || part == "indoors" ? Bouts(part) : null;
                if (run == null) { Check("a part called " + part, false); continue; }
                var stack = new Stack<IEnumerator>(); stack.Push(run);
                while (stack.Count > 0)
                {
                    bool more; object cur = null;
                    try { more = stack.Peek().MoveNext(); if (more) cur = stack.Peek().Current; }
                    catch (Exception e) { Check(part + " ran to the end", false, e.ToString()); break; }
                    if (!more) { stack.Pop(); continue; }
                    if (cur is IEnumerator inner) stack.Push(inner); else yield return cur;
                }
                held.Clear(); Send(); if (bare) { Fresh(); continue; }
                Hud.Current.CloseAll();
                // Leave nothing for the next part: no fight still on, nobody on the floor, no card about to come up.
                for (int i = 0; i < 40 && (ctx.areas.FightOn || i < 2); i++) { foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && !x.IsKO).ToList()) f.KnockOut(); if (P.IsKO) P.Respawn(); P.vitals.Reset(); yield return Secs(0.3f); }
                ctx.areas.Arrive("home", "start", false); yield return Secs(3); Hud.Current.CloseAll();
                yield return Secs(0.1f);
            }
            Say($"\n{pass} passed, {fail} failed");
            // Runs are many and there's no reload between them: what each leaves behind adds up.
            { string Size<T>() where T : UnityEngine.Object { var all = Resources.FindObjectsOfTypeAll<T>(); long b = 0; foreach (var o in all) b += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(o); return typeof(T).Name + " " + all.Length + " (" + b / 1048576 + " MB)"; } var free = Resources.UnloadUnusedAssets(); while (!free.isDone) yield return null; System.GC.Collect(); Say("memory: " + UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576 + " MB reserved, " + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576 + " in use, script " + UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() / 1048576 + ", graphics " + UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576 + "; " + Size<Mesh>() + ", " + Size<Texture2D>() + ", " + Size<RenderTexture>() + ", " + Size<Material>() + ", " + Size<AnimationClip>()); }
            Done();
        }

        void Done()
        {
            Say("END");
            Application.logMessageReceived -= Trouble;
            InputSystem.settings.backgroundBehavior = wasBackground; InputSystem.settings.editorInputBehaviorInPlayMode = wasEditor;
            if (kb != null) InputSystem.RemoveDevice(kb);
            EditorApplication.ExitPlaymode();
        }

        /// <summary>A dog of this age, content and with you on the street.</summary>
        IEnumerator Have(float months, string coat = "black_tan", string where = "estate")
        {
            Hud.Current.CloseAll();
            ctx.areas.Arrive(where, "start", false);
            yield return Secs(0.8f);
            D.Adopt("german_shepherd", coat, "Rex");
            D.Life.months = months; D.Life.food = D.Life.water = D.Life.rest = 0.9f;
            yield return Until(() => D.PetView != null, 2);
            yield return Secs(0.6f);
        }

        float Apart => D.Pet != null ? P.DistTo(D.Pet) : 99;

        IEnumerator Walk()
        {
            yield return Have(24);
            Check("the dog's there", D.PetView != null, Apart.ToString("0.00") + " m away");
            Check("it's on the lead outside", D.Lead != null);
            if (D.PetView == null) yield break;
            var v = D.PetView;
            Shoot("walk-stand-side", v, 2.6f, 0.25f, 0.1f); Shoot("walk-stand-front", v, 0.5f, 0.2f, 1.9f, 30, 0.6f);
            Shoot("walk-stand-you", v, 2.2f, 0.5f, 3.2f, 45, 0.5f, true);
            yield return Picture("walk-screen");
            Check("it faces the way it says", Vector3.Dot(v.Head.position - v.Pelvis.position, v.transform.forward) > 0.2f, Vector3.Dot(v.Head.position - v.Pelvis.position, v.transform.forward).ToString("0.00"));
            float worst = 0, slip = 0; int n = 0; var seen = new HashSet<string>();
            foreach (var k in new[] { Key.W, Key.D, Key.S, Key.A })
            {
                Press(k);
                float end = Time.realtimeSinceStartup + 1.6f; bool shot = false;
                while (Time.realtimeSinceStartup < end)
                {
                    worst = Mathf.Max(worst, Apart); seen.Add(v.Showing ?? "?");
                    float facing = Vector3.Angle(v.transform.forward, GameData.ToUnity(D.Pet.vel).normalized);
                    if (new Vector2(D.Pet.vel.x, D.Pet.vel.z).magnitude > 0.8f) { slip += facing; n++; }
                    if (!shot && Time.realtimeSinceStartup > end - 0.5f) { shot = true; Shoot("walk-" + k, v, 2.4f, 0.5f, 2.4f, 45, 0.5f, true); }
                    yield return null;
                }
                Release(k); yield return Secs(0.3f);
            }
            Check("it keeps with you", worst < 2.6f, "furthest " + worst.ToString("0.00") + " m");
            Check("it walks the way it's going", n == 0 || slip / n < 40, (n > 0 ? slip / n : 0).ToString("0") + " degrees off on average");
            Say("  showed: " + string.Join(" ", seen));
            yield return Secs(5.5f); Check("it sits when you stop", v.Showing == "sit", v.Showing); Shoot("walk-sit", v, 1.7f, 0.35f, 1.7f);
            D.WearsHarness = true; yield return Secs(0.4f); Shoot("walk-harness", v, 1.9f, 0.9f, 0.9f, 32);
            float dt = 0; int f = 0; float till = Time.realtimeSinceStartup + 2; while (Time.realtimeSinceStartup < till) { dt += Time.unscaledDeltaTime; f++; yield return null; }
            Say("  " + (f / dt).ToString("0") + " frames a second with the dog out");
        }

        IEnumerator Puppy()
        {
            foreach (var (m, coat) in new[] { (2f, "sable"), (6f, "black"), (12f, "dark_red") })
            {
                yield return Have(m, coat);
                var v = D.PetView; if (v == null) { Check("a dog at " + m + " months", false); yield break; }
                Check("size at " + m + " months", true, v.Size.ToString("0.00"));
                float low = v.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.name.EndsWith("LOD0")).Select(s => { var mesh = new Mesh(); s.BakeMesh(mesh, true); float y = mesh.vertices.Min(q => s.transform.TransformPoint(q).y); DestroyImmediate(mesh); return y; }).FirstOrDefault();
                Check("  its paws are on the ground", Mathf.Abs(low - v.GroundY) < 0.03f, ((low - v.GroundY) * 100).ToString("0.0") + " cm");
                Shoot("puppy-" + m, v, 1.7f, 0.25f, 1.3f, 32, 0.45f); Shoot("puppy-" + m + "-you", v, 2.2f, 0.4f, 3f, 45, 0.5f, true);
            }
        }

        IEnumerator Needs()
        {
            yield return Have(24);
            var v = D.PetView; if (v == null) yield break;
            foreach (var need in new[] { "pee", "poo" })
            {
                if (need == "pee") D.Life.pee = 0.95f; else D.Life.poo = 0.95f;
                yield return Until(() => v.Showing == "sniff", 8); Check("sniffs about first", v.Showing == "sniff", v.Showing);
                yield return Until(() => v.Showing == need, 5); yield return Secs(1.4f); Check("then it goes", v.Showing == need, v.Showing); Shoot("needs-" + need, v, 2.2f, 0.4f, 0.6f);
                yield return Secs(4); Check("and feels better", (need == "pee" ? D.Life.pee : D.Life.poo) < 0.2f);
                Shoot("needs-" + need + "-left", v, -1.5f, 1.3f, -1.4f, 40, 0);
            }
            D.Life.food = 0.3f; D.Life.water = 0.3f; D.Tins = 1;
            string no = D.Feed(D.Data.life.dogFood); Check("it can be fed", no == null, no ?? "");
            yield return Until(() => v.Showing == "eat", 8); yield return Secs(1.2f); Check("it eats", v.Showing == "eat", v.Showing); Shoot("needs-eat", v, 1.7f, 0.5f, 0.9f, 36, 0.25f);
            yield return Until(() => D.Life.food > 0.7f, 9); Check("it's fed", D.Life.food > 0.7f, D.Life.food.ToString("0.00"));
            no = D.Feed(null); Check("it can have water", no == null, no ?? "");
            yield return Until(() => D.Life.water > 0.7f, 16); Check("it's had a drink", D.Life.water > 0.7f, D.Life.water.ToString("0.00"));
            float love = D.Life.love; no = D.Fuss(); yield return Secs(0.7f); Check("a fuss goes down well", no == null && D.Life.love > love && v.Showing == "happy", v.Showing); Shoot("needs-happy", v, 1.8f, 0.4f, 1.4f);
            ctx.areas.Arrive("home", "start", false); yield return Secs(2.5f);
            Check("it comes home with you, off the lead", D.PetView != null && D.Lead == null && Apart < 3, Apart.ToString("0.0") + " m");
            if (D.PetView != null) { yield return Picture("needs-home"); D.Life.rest = 0.1f; yield return Until(() => D.PetView == null || D.PetView.Showing == "sleep", 20); if (D.PetView != null) Check("it sleeps when it's tired", D.PetView.Showing == "sleep", D.PetView.Showing); Shoot("needs-sleep", D.PetView, 1.3f, 0.8f, 0.9f, 45, 0.2f); }
        }

        Fighter Lad(float ahead)
        {
            var at = GameData.ToUnity(P.pos) + new Vector3(P.fwd.x, 0, P.fwd.z) * ahead;
            if (bare) return ctx.world.SpawnEnemy("thug", at, 180);
            var f = ctx.world.SpawnEnemy("thug", ctx.areas.ClearSpot(at), 180); ctx.areas.Own(f, "thug"); return f;
        }

        IEnumerator Fight()
        {
            // Not trained: the lead's dropped and it stands behind you barking.
            yield return Have(24);
            var foe = Lad(3); var seen = new HashSet<string>(); int barks = 0; float behind = 0; int n = 0;
            void Count(SimEvent e) { if (e.Type == "dog:bark") barks++; seen.Add(e.Type); }
            ctx.world.OnEvent += Count;
            float end = Time.realtimeSinceStartup + 9; bool shot = false;
            while (Time.realtimeSinceStartup < end)
            {
                P.vitals.health = P.vitals.MaxHealth; foe.vitals.health = foe.vitals.MaxHealth;
                if (D.Pet != null && Time.realtimeSinceStartup > end - 4) { behind += V2.Dot(P.DirTo(foe), P.DirTo(D.Pet)); n++; }
                if (!shot && Time.realtimeSinceStartup > end - 1.5f) { shot = true; Shoot("fight-behind", D.PetView, 2.8f, 0.7f, 3.0f, 50, 0.5f, true); yield return Picture("fight-behind-screen"); }
                yield return null;
            }
            Check("untrained, you drop the lead", seen.Contains("dog:lead_dropped")); Check("it stays out of it", seen.Contains("dog:stays_back") && !seen.Contains("dog:steps_in"));
            Check("it's behind you", n > 0 && behind / n < 0, n > 0 ? (behind / n).ToString("0.00") : "no dog"); Check("it barks", barks >= 3, barks + " barks in 9 s");
            ctx.areas.TakeOut(foe); yield return Until(() => seen.Contains("dog:lead_picked_up"), 8); Check("you pick the lead up after", seen.Contains("dog:lead_picked_up"));
            // Trained and loved: it steps in.
            D.Life.training = D.Life.trust = D.Life.love = 0.95f; D.Life.food = D.Life.water = D.Life.rest = 0.9f; seen.Clear();
            Say("  willing: " + (D.Life.WontFight() ?? "yes"));
            yield return Secs(0.5f); foe = Lad(3.5f); float hp = foe.vitals.health; end = Time.realtimeSinceStartup + 14; shot = false; var shown = new HashSet<string>();
            while (Time.realtimeSinceStartup < end && !foe.IsKO)
            {
                P.vitals.health = P.vitals.MaxHealth; if (D.PetView != null) shown.Add(D.PetView.Showing ?? "?");
                if (!shot && D.PetView != null && (D.PetView.Showing == "lunge" || D.PetView.Showing == "hold")) { shot = true; yield return Secs(0.25f); Shoot("fight-steps-in", D.PetView, 2.6f, 0.6f, 1.0f, 45); }
                yield return null;
            }
            Check("trained, it steps in", seen.Contains("dog:steps_in")); Check("it hurts them", foe.vitals.health < hp, hp + " to " + foe.vitals.health.ToString("0")); Say("  events: " + string.Join(" ", seen) + "\n  showed: " + string.Join(" ", shown));
            ctx.areas.TakeOut(foe); ctx.world.OnEvent -= Count;
        }

        IEnumerator Pack()
        {
            yield return Have(24); D.NewGame(); yield return Secs(0.3f);
            var owner = Lad(5); int most = 0, lunges = 0, warns = 0; var seen = new HashSet<string>(); float hp = P.vitals.MaxHealth, lost = 0; P.vitals.health = hp;
            void Count(SimEvent e) { if (e.Type == "dog:lunge") lunges++; if (e.Type == "dog:growl") warns++; seen.Add(e.Type); }
            ctx.world.OnEvent += Count;
            var dogs = D.SendIn(owner, new[] { "german_shepherd", "german_shepherd", "german_shepherd" });
            Check("three dogs let go", dogs.Count == 3, dogs.Count.ToString());
            float end = Time.realtimeSinceStartup + 22; int shots = 0; float next = Time.realtimeSinceStartup + 3;
            while (Time.realtimeSinceStartup < end)
            {
                most = Mathf.Max(most, dogs.Count(d => d.dog.mode == "lunge" || d.dog.mode == "warn" || d.dog.mode == "hold"));
                lost += Mathf.Max(0, hp - P.vitals.health); P.vitals.health = hp; owner.vitals.health = owner.vitals.MaxHealth;
                if (P.IsKO) break;
                if (shots < 3 && Time.realtimeSinceStartup > next) { shots++; next = Time.realtimeSinceStartup + 5; yield return Picture("pack-" + shots); }
                if (Time.frameCount % 40 < 3) Press(Key.J); else Release(Key.J);
                yield return null;
            }
            Release(Key.J);
            Check("never more than two at once", most <= 2, most.ToString()); Check("they lunge, with a growl first", lunges > 1 && warns >= lunges - 1, warns + " growls, " + lunges + " lunges"); Check("they can hurt you", lost > 0, lost.ToString("0") + " health"); Say("  events: " + string.Join(" ", seen));
            ctx.areas.TakeOut(owner); yield return Until(() => dogs.All(d => d.dog.gone || !ctx.world.Sim.fighters.Contains(d)), 15);
            Check("they clear off once he's gone", dogs.All(d => !ctx.world.Sim.fighters.Contains(d))); ctx.world.OnEvent -= Count;
        }

        IEnumerator Screens()
        {
            yield return Have(24); D.NewGame(); GameSession.Cash = 5000;
            GameSystems.Action("dog"); yield return Secs(0.5f); Check("the puppy page opens", Hud.Current.ScreenOpen); yield return Picture("screens-buy"); Hud.Current.CloseAll();
            yield return Have(24); GameSystems.Action("dog"); yield return Secs(0.5f); Check("your dog's page opens", Hud.Current.ScreenOpen); yield return Picture("screens-care");
            foreach (var tab in new[] { "Look after it", "Training" })
            {
                var hit = UnityEngine.UIElements.UQueryExtensions.Query<UnityEngine.UIElements.Label>(Hud.Current.GetComponent<UnityEngine.UIElements.UIDocument>().rootVisualElement).Where(b => b.text == tab).First()?.parent;
                Check("the page has a tab: " + tab, hit != null); if (hit == null) continue;
                using (var e = UnityEngine.UIElements.ClickEvent.GetPooled()) { e.target = hit; hit.SendEvent(e); }
                yield return Secs(0.4f); yield return Picture("screens-" + tab.Split(' ')[0]);
            }
            Hud.Current.CloseAll();
        }

        IEnumerator SaveLoad()
        {
            yield return Have(9, "sable"); D.Life.trust = 0.42f; D.Tins = 5;
            var saved = D.Save(); D.NewGame(); Check("a new game has no dog", D.Life == null);
            D.Load(Newtonsoft.Json.Linq.JToken.Parse(saved.ToString())); yield return Secs(0.8f);
            Check("it comes back as it was", D.Life != null && D.Life.name == "Rex" && D.Life.coat == "sable" && Mathf.Abs(D.Life.trust - 0.42f) < 0.001f && D.Tins == 5 && Mathf.Abs(D.Life.months - 9) < 0.1f && D.PetView != null);
        }
    }
}
#endif
