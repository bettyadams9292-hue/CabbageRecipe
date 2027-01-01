using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HardGraft.Game.Areas;
using HardGraft.Game.World;
using Newtonsoft.Json.Linq;
using Unity.Cinemachine;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// The performance run: five fixed views and a fixed 60-second walk, always the same places. It starts only when
    /// asked: a file Temp/hg-probe.json in the project before entering play mode (used up at once, so the next play is
    /// an ordinary one), or a build started with "-hgprobe out.json". It plays a new game with saving off.
    /// Order: {"out": "…json", "label": "…", "walk": true, "costs": true, "shots": "folder"}.
    /// </summary>
    public sealed partial class PerfProbe : MonoBehaviour
    {
        const string OrderFile = "Temp/hg-probe.json";
        public static bool Running { get; private set; }
        /// <summary>A run has written its results (or stopped with an error) since play began.</summary>
        public static bool Finished { get; private set; }

        JObject order;
        FightWorld world;
        AreaRuntime areas;
        BrackWorld town;
        Camera cam;
        CinemachineBrain brain;
        RenderTexture full;
        Light sun;
        int errors;
        readonly List<string> errorTexts = new List<string>();

        // The views: a game street (which stays findable when the map is redrawn), metres along it, the camera's
        // height above the middle of the road, which way along it looks, and how far down.
        static readonly (string name, string street, float x, float height, float yaw, float pitch)[] Views =
        {
            ("estate, eye level", "estate", -6, 1.7f, 0, 2),
            ("Hollins houses, eye level", "residential", 10, 1.7f, 0, 2),
            ("high street, eye level", "high_street", 20, 1.7f, 0, 2),
            ("town centre, eye level", "nightlife", 20, 1.7f, 0, 2),
            ("over the rooftops", "high_street", 0, 28f, 0, 14),
        };
        static readonly string[] WalkAlong = { "estate", "high_street", "alleys", "industrial", "ind_estate", "market" };
        const float WalkSpeed = 4.5f, WalkSeconds = 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Running = false; Finished = false; sinceLoad.Restart(); }
        static double beforeScene, afterScene;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Before() => beforeScene = sinceLoad.Elapsed.TotalSeconds;
        static readonly System.Diagnostics.Stopwatch sinceLoad = new System.Diagnostics.Stopwatch();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            afterScene = sinceLoad.Elapsed.TotalSeconds;
            JObject o = null;
            if (Application.isEditor)
            {
                if (!File.Exists(OrderFile)) return;
                string text = File.ReadAllText(OrderFile);
                File.Delete(OrderFile);
                o = JObject.Parse(text);
            }
            else
            {
                var args = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(args, "-hgprobe");
                if (i < 0 || i + 1 >= args.Length) return;
                o = new JObject { ["out"] = args[i + 1], ["label"] = "build", ["walk"] = true, ["costs"] = false, ["quit"] = true };
            }
            // Before anything's Start: a new game, never the player's save.
            var a = FindAnyObjectByType<AreaRuntime>();
            if (a == null) { Debug.LogError("[probe] no game in this scene"); return; }
            a.loadSave = false;
            a.autoSave = false;
            // No fights: a ring would hold the player, and an enemy costs time. The levels get theirs back in OnDisable.
            if (LevelData.Levels != null && (bool?)o["fight"] != true)
                foreach (var l in LevelData.Levels.Values)
                    if (l.encounters != null && l.encounters.Length > 0) { fights.Add((l, l.encounters)); l.encounters = Array.Empty<LevelData.Encounter>(); }
            Shell.ShellState.MenuShown = true;
            Running = true;
            var p = new GameObject("Performance probe").AddComponent<PerfProbe>();
            p.order = o;
            p.areas = a;
        }

        static readonly List<(LevelData.Level level, LevelData.Encounter[] was)> fights = new List<(LevelData.Level, LevelData.Encounter[])>();
        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() { foreach (var (l, was) in fights) l.encounters = was; fights.Clear(); Application.logMessageReceived -= OnLog; if (Running) { Finished = true; Shell.ShellState.MenuShown = false; } Running = false; }
        void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            errors++;
            if (errorTexts.Count < 10 && !errorTexts.Contains(text)) errorTexts.Add(text);
        }

        // ------------------------------------------------------------------------------------ what's measured
        sealed class Gauge
        {
            public string key; public double scale; public ProfilerRecorder r; public double sum, max; public int n;
        }
        readonly List<Gauge> gauges = new List<Gauge>();
        void Watch(string key, ProfilerCategory c, string stat, double scale = 1) => gauges.Add(new Gauge { key = key, scale = scale, r = ProfilerRecorder.StartNew(c, stat) });

        // Other sessions' editor commands run between frames of ours: frames with one in, and the two after, don't count.
        ProfilerRecorder foreign;
        int disturbed, skip;
        readonly List<float> frames = new List<float>(20000);
        void Clear() { away = 0; ringed = 0; furthest = 0; frames.Clear(); disturbed = 0; skip = 0; foreach (var g in gauges) { g.sum = 0; g.max = 0; g.n = 0; } }
        void Sample()
        {
            if (foreign.Valid && foreign.LastValue > 1000000) skip = 3;
            if (skip > 0) { skip--; disturbed++; return; }
            frames.Add(Time.unscaledDeltaTime * 1000f);
            foreach (var g in gauges)
            {
                if (!g.r.Valid) continue;
                double v = g.r.LastValue * g.scale;
                g.sum += v; g.n++; if (v > g.max) g.max = v;
            }
        }

        // ---- proof of what was measured
        Transform streetsRoot, lotsRoot;
        Vector3 camAt; Quaternion camTo;
        int Enemies() { int n = 0; foreach (var a in world.Actors) if (a.brain != null) n++; return n; }
        JObject Proof()
        {
            if (streetsRoot == null) streetsRoot = town.transform.Find("Streets");
            if (lotsRoot == null) lotsRoot = town.transform.Find("Brack buildings");
            var names = new List<string>();
            foreach (Transform t in streetsRoot) names.Add(t.name);
            names.Sort(StringComparer.Ordinal);
            var p = world.Player.pos; var c = cam.transform.position;
            return new JObject
            {
                ["clock"] = DateTime.Now.ToString("HH:mm:ss"), ["player"] = $"{p.x:0.0}, {p.z:0.0}", ["camera"] = $"{c.x:0.0}, {c.y:0.0}, {c.z:0.0}",
                ["streets"] = string.Join(" ", names), ["plotsAndProps"] = lotsRoot.childCount, ["enemies"] = Enemies(), ["area"] = GameSession.Area,
            };
        }
        /// <summary>A still view counts only if nothing moved, built, unloaded or attacked while it was timed.</summary>
        void Check(JObject r, JObject from)
        {
            var to = Proof();
            var why = new JArray();
            if ((int)r["playerElsewhereFrames"] > 0) why.Add("the player was somewhere else in " + r["playerElsewhereFrames"] + " frames");
            if ((cam.transform.position - camAt).magnitude > 0.05f || Quaternion.Angle(cam.transform.rotation, camTo) > 0.5f) why.Add("the camera moved");
            if ((string)from["streets"] != (string)to["streets"]) why.Add("streets changed to " + to["streets"]);
            if ((int)from["plotsAndProps"] != (int)to["plotsAndProps"]) why.Add($"plots and props went from {from["plotsAndProps"]} to {to["plotsAndProps"]}");
            if ((int)to["enemies"] > 0 || (int)r["fightRingFrames"] > 0) why.Add("a fight was on");
            if ((int)r["disturbedFramesLeftOut"] > 0) why.Add("editor commands ran");
            r["proof"] = from; r["ended"] = to["clock"]; r["valid"] = why.Count == 0; r["whyNot"] = why;
        }

        JObject Result(string name)
        {
            var s = new List<float>(frames); s.Sort();
            double total = 0; foreach (var f in frames) total += f;
            float At(double q) => s.Count == 0 ? 0 : s[Mathf.Clamp((int)(q * (s.Count - 1)), 0, s.Count - 1)];
            int over33 = 0, over100 = 0; foreach (var f in frames) { if (f > 33.4f) over33++; if (f > 100) over100++; }
            var o = new JObject
            {
                ["name"] = name, ["frames"] = frames.Count, ["fps"] = Math.Round(frames.Count / Math.Max(1e-6, total / 1000), 1),
                ["ms"] = Math.Round(total / Math.Max(1, frames.Count), 2), ["msMedian"] = Math.Round(At(0.5), 2), ["msP95"] = Math.Round(At(0.95), 2),
                ["msP99"] = Math.Round(At(0.99), 2), ["msWorst"] = Math.Round(At(1), 1), ["disturbedFramesLeftOut"] = disturbed, ["over33ms"] = over33, ["over100ms"] = over100,
                ["playerElsewhereFrames"] = away, ["playerFurthestOff"] = Math.Round(furthest), ["fightRingFrames"] = ringed, ["gameObjectsNow"] = FindObjectsByType<Transform>().Length,
            };
            foreach (var g in gauges) o[g.key] = g.n == 0 ? null : (JToken)Math.Round(g.sum / g.n, 2);
            return o;
        }

        // ------------------------------------------------------------------------------------ the run
        IEnumerator Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            world = FindAnyObjectByType<FightWorld>();
            town = FindAnyObjectByType<BrackWorld>();
            while (world.Player == null) yield return null;
            // The view is drawn at 1920 x 1080 whatever size the editor's window is.
            double ready = sinceLoad.Elapsed.TotalSeconds;
            for (int i = 0; i < 30; i++) yield return null;
            cam = Camera.main;
            brain = cam.GetComponent<CinemachineBrain>();
            brain.enabled = false;
            if (Application.isEditor) { full = new RenderTexture(1920, 1080, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); full.Create(); cam.targetTexture = full; }
            else Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
            foreach (var l in FindObjectsByType<Light>()) if (l.type == LightType.Directional && l.shadows != LightShadows.None) sun = l;
            WatchCauses();
            areas.Arrive("estate", "start", false);

            Watch("mainMs", ProfilerCategory.Internal, "CPU Main Thread Frame Time", 1e-6);
            Watch("gameLoopMs", new ProfilerCategory("PlayerLoop"), "PlayerLoop", 1e-6);
            Watch("renderMs", ProfilerCategory.Internal, "CPU Render Thread Frame Time", 1e-6);
            Watch("gpuMs", ProfilerCategory.Render, "GPU Frame Time", 1e-6);
            Watch("drawCalls", ProfilerCategory.Render, "Draw Calls Count");
            Watch("batches", ProfilerCategory.Render, "Batches Count");
            Watch("setPass", ProfilerCategory.Render, "SetPass Calls Count");
            Watch("trisK", ProfilerCategory.Render, "Triangles Count", 1e-3);
            Watch("shadowCasters", ProfilerCategory.Render, "Shadow Casters Count");
            Watch("skinned", ProfilerCategory.Render, "Visible Skinned Meshes Count");
            Watch("gcKB", ProfilerCategory.Memory, "GC Allocated In Frame", 1.0 / 1024);
            Watch("gcCount", ProfilerCategory.Memory, "GC Allocation In Frame Count");
            Watch("memMB", ProfilerCategory.Memory, "Total Used Memory", 1.0 / 1048576);
            Watch("gfxMB", ProfilerCategory.Memory, "Gfx Used Memory", 1.0 / 1048576);
            Watch("systemMB", ProfilerCategory.Memory, "System Used Memory", 1.0 / 1048576);
            Watch("textureMB", ProfilerCategory.Memory, "Texture Memory", 1.0 / 1048576);
            Watch("meshMB", ProfilerCategory.Memory, "Mesh Memory", 1.0 / 1048576);
            Watch("gameObjects", ProfilerCategory.Memory, "Game Object Count");
            foreign = new ProfilerRecorder(new ProfilerCategory("Other"), "EditorApplication.update: Unity.AI.MCP.Editor.Bridge.ProcessCommands", 1, ProfilerRecorderOptions.Default);
            foreign.Start();
            // Is the machine ours? Compare runs only when their settings lines match.
            var results = new JObject
            {
                ["label"] = order["label"], ["at"] = DateTime.Now.ToString("s"), ["editor"] = Application.isEditor, ["unity"] = Application.unityVersion,
                ["screen"] = full != null ? "1920x1080 texture" : Screen.width + "x" + Screen.height, ["gpu"] = SystemInfo.graphicsDeviceName, ["api"] = SystemInfo.graphicsDeviceType.ToString(),
                ["quality"] = QualitySettings.names[QualitySettings.GetQualityLevel()], ["lodBias"] = QualitySettings.lodBias, ["pipeline"] = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.name : null,
                ["bootSeconds"] = Math.Round(ready, 1), ["bootToSceneLoad"] = Math.Round(beforeScene, 1), ["bootSceneAndAwakes"] = Math.Round(afterScene - beforeScene, 1), ["bootStartsToPlayer"] = Math.Round(ready - afterScene, 1), ["disturbanceSeen"] = foreign.Valid, ["mapVersion"] = Town.Map != null ? Town.Map.Version : 0,
            };
            results["markersWatched"] = causes.Count;
            var views = new JArray(); results["views"] = views;
            int laps = (int?)order["laps"] ?? 0;
            bool fight = (bool?)order["fight"] == true;
            if (laps > 0) yield return Laps(results, laps);
            if (fight) yield return Fight(results);
            bool white = (bool?)order["white"] == true; if (white) yield return White(results, (string)order["shots"]);
            bool map = (bool?)order["map"] == true; if (map) yield return TourMap(results, (string)order["shots"]);
            for (int i = 0; i < (laps > 0 || fight || white || map ? 0 : Views.Length); i++)
            {
                var v = Views[i];
                if (!Stand(v.street, v.x, v.height, v.yaw, v.pitch)) { views.Add(new JObject { ["name"] = v.name, ["missing"] = true }); continue; }
                camAt = cam.transform.position; camTo = cam.transform.rotation;
                yield return Settle();
                if ((string)order["shots"] is string pics) { yield return new WaitForEndOfFrame(); Shot(Path.Combine(pics, $"view{i + 1}.png")); for (int f = 0; f < 5; f++) { Hold(); yield return null; } }
                var proof = Proof();
                Clear();
                float until = Time.realtimeSinceStartup + 4;
                var slow = new JArray();
                while (Time.realtimeSinceStartup < until)
                {
                    Hold();
                    yield return null;
                    int had = frames.Count;
                    Sample();
                    if (frames.Count > had && frames[frames.Count - 1] > 45 && slow.Count < 12) slow.Add(Cause(Time.realtimeSinceStartup - until + 4));
                }
                var done = Result(v.name);
                Check(done, proof);
                if (slow.Count > 0) done["slowFrames"] = slow;
                done["arriveMsOver100"] = Math.Round(arriveMs); done["arriveWorstMs"] = Math.Round(arriveWorst);
                views.Add(done);
                // The same view again without the grass, stones and plants: what they cost.
                Cover.GroundCover.Off = true; for (int f = 0; f < 20; f++) { Hold(); yield return null; } Clear(); until = Time.realtimeSinceStartup + 3;
                while (Time.realtimeSinceStartup < until) { Hold(); yield return null; Sample(); }
                Cover.GroundCover.Off = false; done["withoutCover"] = Result(v.name + ", without ground cover"); for (int f = 0; f < 5; f++) { Hold(); yield return null; }
                if ((bool?)order["inventory"] == true) done["inView"] = Inventory();
                if ((bool?)order["variants"] == true && (i == 0 || i == 2)) yield return Variants(done);
                if (i == 0 || i == 3) if ((bool?)order["costs"] == true) { yield return Costs(results, v.name); }
            }
            if (laps == 0 && !fight && !white && !map && (bool?)order["walk"] != false) yield return Walk(results);
            results["errors"] = errors;
            results["errorTexts"] = new JArray(errorTexts);
            var file = (string)order["out"];
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            File.WriteAllText(file, results.ToString());
            // The game's own streets, which editor pictures don't show: some from the middle of the road, then two in the rain.
            if ((bool?)order["tour"] == true && (string)order["shots"] is string tour)
            {
                IEnumerator Look(string id, string name) { foreach (var pl in town.Placements) if (pl.id == id && Stand(id, (pl.minX + pl.maxX) / 2 - 12, 1.7f, 12, 3)) { yield return Settle(); yield return new WaitForEndOfFrame(); Shot(Path.Combine(tour, name + ".png")); for (int f = 0; f < 3; f++) { Hold(); yield return null; } yield break; } }
                foreach (var id in new[] { "leisure", "ind_estate", "estate", "territory", "market", "mill_lane", "alleys", "industrial", "residential", "precinct", "stadium", "docks" }) yield return Look(id, "street-" + id);
                Core.WeatherSystem.Force = new Core.WeatherSystem.State { cloud = 1, gloom = 0.9f, rain = 0.8f, mist = 0.15f, wet = 1 }; for (int f = 0; f < 240; f++) { Hold(); yield return null; }
                foreach (var id in new[] { "residential", "high_street" }) yield return Look(id, "rain-" + id);
                // What the street mirrored in its wet road costs, and the same place after dark.
                var wet = new JArray(); foreach (bool off in new[] { false, true, false }) { Shader.SetGlobalFloat("_HGNoMirror", off ? 1 : 0); for (int f = 0; f < 30; f++) { Hold(); yield return null; } Clear(); float end = Time.realtimeSinceStartup + 3; while (Time.realtimeSinceStartup < end) { Hold(); yield return null; Sample(); } wet.Add(Result(off ? "high street in the rain, no mirror" : "high street in the rain")); }
                Shader.SetGlobalFloat("_HGNoMirror", 0); File.WriteAllText(file + ".rain.json", wet.ToString());
                double was_ = GameSession.Clock; GameSession.Clock = Math.Floor(was_ / 1440) * 1440 + 21 * 60; for (int f = 0; f < 240; f++) { Hold(); yield return null; } foreach (var id in new[] { "high_street", "market" }) yield return Look(id, "night-" + id); GameSession.Clock = was_;
                Core.WeatherSystem.Force = null;
            }
            foreach (var g in gauges) g.r.Dispose();
            foreign.Dispose();
            Debug.Log("[probe] written: " + file);
            brain.enabled = true;
            foreach (var c in causes) c.r.Dispose();
            if (full != null) { cam.targetTexture = null; full.Release(); Destroy(full); }
            if ((bool?)order["quit"] == true) Application.Quit();
            Destroy(gameObject);
        }

        void Shot(string file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (full == null) { ScreenCapture.CaptureScreenshot(file); return; }
            var was = RenderTexture.active;
            RenderTexture.active = full;
            var t = new Texture2D(full.width, full.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, full.width, full.height), 0, 0);
            t.Apply();
            RenderTexture.active = was;
            File.WriteAllBytes(file, t.EncodeToPNG());
            Destroy(t);
        }

        // What a slow frame was doing: the usual suspects, summed over the frame, those over 5 ms.
        readonly List<(string name, ProfilerRecorder r)> causes = new List<(string, ProfilerRecorder)>();
        static readonly string[] Suspects =
        {
            "Update() [Invoke]", "Update() [Coroutine", "StaticBatchingUtility", "GC.Collect", "GarbageCollect", "WaitForLastPresentation", "WaitForPresent", "WaitForGfx", "WaitForTargetFPS", "WaitForRenderThread",
            "CreateGPUProgram", "CreateGraphicsPipeline", "UploadMesh", "UploadTexture", "UniversalRenderTotal", "UpdatePreloading", "PlayerLoop", "BehaviourUpdate", "PhysX", "Physics.", "SceneCulling", "MakeResident", "Residency", "Evict",
            "EditorLoop", "Application.Tick", "Instantiate", "Mesh.",
        };
        void WatchCauses()
        {
            var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
            Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
            foreach (var h in all)
            {
                if (causes.Count >= 250) break;
                var d = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                foreach (var n in Suspects)
                    if (d.Name.IndexOf(n, StringComparison.Ordinal) >= 0) { causes.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name))); break; }
            }
        }
        JObject Cause(double t)
        {
            var o = new JObject { ["t"] = Math.Round(t, 1), ["ms"] = Math.Round(frames[frames.Count - 1]), ["x"] = Math.Round(stood.x), ["z"] = Math.Round(stood.z) };
            foreach (var g in gauges) if (g.r.Valid && (g.key.EndsWith("Ms", StringComparison.Ordinal) || g.key == "gcKB" || g.key == "gfxMB" || g.key == "meshMB")) o[g.key] = Math.Round(g.r.LastValue * g.scale);
            foreach (var c in causes) if (c.r.Valid && c.r.LastValue > 5000000) o[c.name] = Math.Round(c.r.LastValue * 1e-6);
            return o;
        }

        /// <summary>The same view with one thing changed, 2.5 s each: what that thing costs is the difference.</summary>
        IEnumerator Variants(JObject into)
        {
            var o = new JObject();
            IEnumerator Take(string name)
            {
                float from = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup < from + 0.7f) { Hold(); yield return null; }
                Clear();
                while (Time.realtimeSinceStartup < from + 3.2f) { Hold(); yield return null; Sample(); }
                var r = Result(name);
                o[name] = new JObject { ["msMedian"] = r["msMedian"], ["gpuMs"] = r["gpuMs"], ["mainMs"] = r["mainMs"], ["drawCalls"] = r["drawCalls"], ["trisK"] = r["trisK"], ["frames"] = r["frames"], ["disturbedFramesLeftOut"] = r["disturbedFramesLeftOut"] };
            }
            yield return Take("as it is");
            if (sun != null) { var was = sun.shadows; sun.shadows = LightShadows.None; yield return Take("no sun shadows"); sun.shadows = was; }
            if (full != null)
            {
                var half = new RenderTexture(960, 540, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                cam.targetTexture = half; yield return Take("quarter of the pixels"); cam.targetTexture = full;
                half.Release(); Destroy(half);
            }
            float far = cam.farClipPlane;
            cam.farClipPlane = 150; yield return Take("nothing past 150 m"); cam.farClipPlane = far;
            yield return Take("as it is, again");
            into["variants"] = o;
        }

        Vector3 stood;
        int away, ringed; float furthest;
        void Hold(bool openRing = true)
        {
            var p = world.Player;
            if (p == null) return;
            // Where the game had the player just now: if it isn't here, the town was built round somewhere else.
            float off = new Vector2(p.pos.x - stood.x, p.pos.z - stood.z).magnitude;
            if (off > 3) { away++; furthest = Mathf.Max(furthest, off); }
            // A fight would hold the player in its ring, and the probe has to leave.
            if (openRing && world.Arena.lockRadius > 0) { ringed++; world.Arena.lockRadius = 0; }
            p.pos.x = stood.x; p.pos.z = stood.z;
            p.vitals.Reset();
        }

        bool Stand(string street, float x, float height, float yaw, float pitch)
        {
            // Its own z runs from the buildings to the road: c is the road's middle.
            float c = 5;
            foreach (var pl in town.Placements) if (pl.id == street) c = pl.c;
            if (!town.StreetPoint(street, x, c, out var at, out var east)) return false;
            at.y += World.Land.At(at); stood = at;
            Hold();
            world.Player.prevPos = world.Player.pos;
            cam.transform.SetPositionAndRotation(at + Vector3.up * height, east * Quaternion.Euler(pitch, yaw, 0));
            return true;
        }

        float arriveMs, arriveWorst;
        /// <summary>Wait for the streets to stream in and the frames to calm down: 90 in a row under 100 ms, and the cells near here built (60 s at most). Frames, not seconds: a whole district can be built inside one frame. Notes how long arriving held the game up.</summary>
        IEnumerator Settle()
        {
            float from = Time.realtimeSinceStartup;
            int calm = -1;      // the first frame's time belongs to before we got here
            arriveMs = arriveWorst = 0;
            while (true)
            {
                Hold();
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000;
                if (ms > 100 && calm >= 0) { calm = 0; arriveMs += ms; arriveWorst = Mathf.Max(arriveWorst, ms); }
                else calm++;
                var w = WorldStreaming.Instance;
                bool waiting = w != null && w.Streamer != null && Town.Map != null && w.Streamer.Waiting > 0;
                if ((calm >= 90 && !waiting) || Time.realtimeSinceStartup - from > 60) yield break;
            }
        }

        /// <summary>
        /// Memory: from the estate to the town centre and back, again and again, far enough that each unloads. After the first
        /// lap nothing should grow. Meshes are listed by the start of their name, so a leak says whose it is.
        /// </summary>
        IEnumerator Laps(JObject results, int laps)
        {
            var rows = new JArray(); results["laps"] = rows;
            Dictionary<string, (int n, long bytes)> first = null, last = null;
            for (int lap = 0; lap <= laps; lap++)
            {
                double arrive = 0, worst = 0;
                if (lap > 0) { Stand("nightlife", 20, 1.7f, 0, 2); yield return Settle(); arrive = arriveMs; worst = arriveWorst; }
                Stand("estate", -6, 1.7f, 0, 2);
                yield return Settle();
                Clear();
                for (int f = 0; f < 60; f++) { Hold(); yield return null; Sample(); }
                last = Meshes(out int count, out long bytes);
                first = lap == 1 ? last : first;
                var r = Result("lap " + lap);
                rows.Add(new JObject { ["lap"] = lap, ["meshObjects"] = count, ["meshObjectsMB"] = bytes / 1048576, ["meshMB"] = r["meshMB"], ["gfxMB"] = r["gfxMB"], ["memMB"] = r["memMB"], ["gameObjects"] = r["gameObjects"], ["msMedian"] = r["msMedian"], ["gpuMs"] = r["gpuMs"], ["townArriveWorstMs"] = Math.Round(worst), ["townArriveMs"] = Math.Round(arrive) });
            }
            var grew = new List<(string name, int n, long mb)>();
            if (first != null) foreach (var kv in last) { first.TryGetValue(kv.Key, out var was); if (kv.Value.n != was.n) grew.Add((kv.Key, kv.Value.n - was.n, (kv.Value.bytes - was.bytes) / 1048576)); }
            grew.Sort((a, b) => b.mb.CompareTo(a.mb));
            var g = new JArray(); foreach (var x in grew) if (g.Count < 25) g.Add($"{x.n:+#;-#;0} meshes, {x.mb:+#;-#;0} MB  {x.name}");
            results["grewSinceLap1"] = g;
            yield return Resources.UnloadUnusedAssets();
            Meshes(out int after, out long left);
            results["afterUnloadUnused"] = new JObject { ["meshObjects"] = after, ["meshObjectsMB"] = left / 1048576 };
        }

        /// <summary>
        /// The estate's own fight as a player meets it: across its line, then left alone in the ring for 40 s with the game's own
        /// camera, never losing health. Every frame over 45 ms is listed with what it was doing.
        /// </summary>
        IEnumerator Fight(JObject results)
        {
            float line = float.NaN;
            var lv = LevelData.Get("estate");
            if (lv != null && lv.encounters != null) foreach (var e in lv.encounters) { line = e.triggerX; break; }
            if (float.IsNaN(line)) { results["fight"] = new JObject { ["missing"] = "no encounter on the estate" }; yield break; }
            Stand("estate", line - 4, 1.7f, 0, 2);
            yield return Settle();
            town.StreetPoint("estate", line + 1, 5, out var to, out _);
            var from = stood;
            brain.enabled = true;
            for (int f = 0; f < 60 && world.Arena.lockRadius <= 0 && Enemies() == 0; f++) { stood = Vector3.Lerp(from, to, (f + 1) / 40f); Hold(false); yield return null; }
            var proof = Proof();
            Clear();
            var slow = new JArray();
            int most = 0; float t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 40)
            {
                world.Player.vitals.Reset();
                yield return null;
                most = Mathf.Max(most, Enemies());
                int had = frames.Count;
                Sample();
                if (frames.Count > had && frames[frames.Count - 1] > 45 && slow.Count < 60) slow.Add(Cause(Time.realtimeSinceStartup - t0));
            }
            var r = Result("a fight on the estate, 40 s");
            r["proof"] = proof; r["ended"] = Proof(); r["mostEnemies"] = most; r["ring"] = Math.Round(world.Arena.lockRadius, 1); r["slowFrames"] = slow;
            results["fight"] = r;
            brain.enabled = false;
        }

        static Dictionary<string, (int n, long bytes)> Meshes(out int count, out long bytes)
        {
            var o = new Dictionary<string, (int, long)>();
            count = 0; bytes = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>())
            {
                long b = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m);
                count++; bytes += b;
                int cut = 0; while (cut < m.name.Length && !char.IsDigit(m.name[cut]) && m.name[cut] != '-') cut++;
                var k = m.name.Length == 0 ? "(no name)" : cut < 3 ? "(library model)" : m.name.Substring(0, cut).Trim();
                o.TryGetValue(k, out var was);
                o[k] = (was.Item1 + 1, was.Item2 + b);
            }
            return o;
        }

        IEnumerator Walk(JObject results)
        {
            var path = new List<Vector3>();
            foreach (var id in WalkAlong)
                foreach (var pl in town.Placements)
                    if (pl.id == id)
                    {
                        town.StreetPoint(id, pl.minX + 2, pl.c, out var a, out _);
                        town.StreetPoint(id, pl.maxX - 2, pl.c, out var b, out _);
                        path.Add(a); path.Add(b);
                    }
            if (path.Count < 2) { results["walk"] = new JObject { ["missing"] = true }; yield break; }
            stood = path[0];
            for (int k = 0; k < path.Count; k++) path[k] += Vector3.up * World.Land.At(path[k]);
            cam.transform.position = path[0] + Vector3.up * 2.2f;
            cam.transform.rotation = Quaternion.LookRotation(path[1] - path[0]);
            yield return Settle();
            Clear();
            float t0 = Time.realtimeSinceStartup;
            int seg = 0; float into = 0, last = t0;
            var hitches = new JArray();
            var trail = new JArray();
            while (true)
            {
                // Every ten seconds, a picture and what's loaded; the frames that takes are left out.
                if (Time.realtimeSinceStartup - t0 >= trail.Count * 10 && trail.Count < 6)
                {
                    yield return new WaitForEndOfFrame();
                    if ((string)order["shots"] is string dir) Shot(Path.Combine(dir, $"walk{trail.Count}.png"));
                    trail.Add(Proof());
                    skip = 4;
                }
                float now = Time.realtimeSinceStartup, dt = now - last; last = now;
                if (now - t0 > WalkSeconds) break;
                into += dt * WalkSpeed;
                while (seg < path.Count - 2 && into > (path[seg + 1] - path[seg]).magnitude) { into -= (path[seg + 1] - path[seg]).magnitude; seg++; }
                var d = path[seg + 1] - path[seg];
                stood = path[seg] + d.normalized * Mathf.Min(into, d.magnitude);
                stood.y = World.Land.At(stood);
                Hold();
                var look = Quaternion.LookRotation(d);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, 1 - Mathf.Exp(-3 * dt));
                var eye = stood - cam.transform.forward * 3f; eye.y = Mathf.Max(World.Land.At(eye), stood.y) + 2.2f; cam.transform.position = eye;
                yield return null;
                int had = frames.Count;
                Sample();
                if (frames.Count > had && frames[frames.Count - 1] > 100 && hitches.Count < 40) hitches.Add(Cause(now - t0));
            }
            var r = Result("60 s walk, estate to the market");
            r["hitches"] = hitches;
            r["trail"] = trail;
            results["walk"] = r;
        }

        /// <summary>What the camera has in its view, by model: how many and how many triangles (before occlusion; shadows and the depth pass draw many of them again).</summary>
        static readonly List<Material> mats = new List<Material>();
        JObject Inventory()
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            var by = new Dictionary<string, (int n, long tris, int each)>();
            long all = 0; int seen = 0, total = 0;
            foreach (var r in FindObjectsByType<Renderer>())
            {
                total++;
                if (!r.enabled || !r.isVisible || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
                var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;
                if (m == null) continue;
                long t = 0;
                // Static batching swaps in one big shared mesh: only this object's own part of it counts.
                r.GetSharedMaterials(mats);
                int first = r is MeshRenderer mr && r.isPartOfStaticBatch ? mr.subMeshStartIndex : 0;
                int last = r.isPartOfStaticBatch ? Mathf.Min(m.subMeshCount, first + mats.Count) : m.subMeshCount;
                for (int i = first; i < last; i++) t += m.GetIndexCount(i) / 3;
                // A library model's holder has the catalogue name.
                var name = m.name;
                for (var p = r.transform; p != null; p = p.parent) if (p.name == "normalised" && p.parent != null) { name = p.parent.name; break; }
                by.TryGetValue(name, out var o);
                by[name] = (o.n + 1, o.tris + t, Mathf.Max(o.each, (int)t));
                all += t; seen++;
            }
            var list = new List<KeyValuePair<string, (int n, long tris, int each)>>(by);
            list.Sort((a, b) => b.Value.tris.CompareTo(a.Value.tris));
            var top = new JArray();
            for (int i = 0; i < Mathf.Min(25, list.Count); i++) top.Add($"{list[i].Value.tris / 1000}k  {list[i].Value.n} x  largest {list[i].Value.each / 1000f:0.0}k  {list[i].Key}");
            return new JObject { ["renderers"] = total, ["seen"] = seen, ["trisK"] = all / 1000, ["meshObjects"] = Resources.FindObjectsOfTypeAll<Mesh>().Length, ["materials"] = Resources.FindObjectsOfTypeAll<Material>().Length, ["top"] = top };
        }

        /// <summary>Every timed marker on the main thread, for 90 frames: the dearest 60. Slows the game while it runs, so never during the timings.</summary>
        IEnumerator Costs(JObject results, string name)
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var rs = new List<(string name, ProfilerRecorder r)>();
            foreach (var h in handles)
            {
                var d = ProfilerRecorderHandle.GetDescription(h);
                if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
                rs.Add((d.Category.Name + "/" + d.Name, new ProfilerRecorder(h, 1, ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.CollectOnlyOnCurrentThread)));
            }
            foreach (var x in rs) x.r.Start();
            var sum = new double[rs.Count];
            for (int f = 0; f < 10; f++) { Hold(); yield return null; }
            const int N = 90;
            for (int f = 0; f < N; f++)
            {
                Hold();
                yield return null;
                for (int i = 0; i < sum.Length; i++) if (rs[i].r.Valid) sum[i] += rs[i].r.LastValue * 1e-6;
            }
            foreach (var x in rs) x.r.Dispose();
            var idx = new int[sum.Length]; for (int i = 0; i < idx.Length; i++) idx[i] = i;
            Array.Sort(idx, (a, b) => sum[b].CompareTo(sum[a]));
            var top = new JArray();
            var phases = new JArray();      // every step of the frame, so what the list above misses shows up
            foreach (var i in idx)
            {
                var n = rs[i].name; double ms = sum[i] / N;
                if (ms > 1000) continue;    // not a time, whatever it says
                if (top.Count < 60) top.Add(Math.Round(ms, 3) + "  " + n);
                int cut = n.IndexOf('/') + 1;
                foreach (var p in new[] { "Initialization.", "EarlyUpdate.", "FixedUpdate.", "PreUpdate.", "Update.", "PreLateUpdate.", "PostLateUpdate." })
                    if (string.CompareOrdinal(n, cut, p, 0, p.Length) == 0) { if (ms > 0.02) phases.Add(Math.Round(ms, 3) + "  " + n.Substring(cut)); break; }
            }
            int skins = 0, seen = 0, bones = 0, always = 0;
            foreach (var r in FindObjectsByType<SkinnedMeshRenderer>())
            {
                if (!r.enabled) continue;
                skins++; bones += r.bones.Length;
                if (r.isVisible) seen++;
                if (r.updateWhenOffscreen) always++;
            }
            if (results["costs"] == null) results["costs"] = new JObject();
            results["costs"][name] = top;
            if (results["phases"] == null) results["phases"] = new JObject();
            results["phases"][name] = phases;
            if (results["skinning"] == null) results["skinning"] = new JObject();
            results["skinning"][name] = new JObject { ["people"] = FindObjectsByType<HumanRigView>().Length, ["skinnedMeshes"] = skins, ["visible"] = seen, ["bones"] = bones, ["updatedOffscreen"] = always };
        }
    }
}
