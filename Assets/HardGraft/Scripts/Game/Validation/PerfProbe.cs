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
    public sealed class PerfProbe : MonoBehaviour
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
            Shell.ShellState.MenuShown = true;
            Running = true;
            var p = new GameObject("Performance probe").AddComponent<PerfProbe>();
            p.order = o;
            p.areas = a;
        }

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() { Application.logMessageReceived -= OnLog; if (Running) { Finished = true; Shell.ShellState.MenuShown = false; } Running = false; }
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
        void Clear() { frames.Clear(); disturbed = 0; skip = 0; foreach (var g in gauges) { g.sum = 0; g.max = 0; g.n = 0; } }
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
            var views = new JArray(); results["views"] = views;
            for (int i = 0; i < Views.Length; i++)
            {
                var v = Views[i];
                if (!Stand(v.street, v.x, v.height, v.yaw, v.pitch)) { views.Add(new JObject { ["name"] = v.name, ["missing"] = true }); continue; }
                yield return Settle();
                Clear();
                float until = Time.realtimeSinceStartup + 4;
                var slow = new JArray();
                while (Time.realtimeSinceStartup < until)
                {
                    Hold();
                    yield return null;
                    int had = frames.Count;
                    Sample();
                    if (frames.Count > had && frames[frames.Count - 1] > 200) slow.Add(Cause(Time.realtimeSinceStartup - until + 4));
                }
                var done = Result(v.name);
                if (slow.Count > 0) done["slowFrames"] = slow;
                done["arriveMsOver100"] = Math.Round(arriveMs); done["arriveWorstMs"] = Math.Round(arriveWorst);
                views.Add(done);
                if ((bool?)order["inventory"] == true) done["inView"] = Inventory();
                if ((string)order["shots"] is string dir) Shot(Path.Combine(dir, $"view{i + 1}.png"));
                if ((bool?)order["variants"] == true && (i == 0 || i == 2)) yield return Variants(done);
                if (i == 0 || i == 3) if ((bool?)order["costs"] == true) { yield return Costs(results, v.name); }
            }
            if ((bool?)order["walk"] != false) yield return Walk(results);
            results["errors"] = errors;
            results["errorTexts"] = new JArray(errorTexts);
            var file = (string)order["out"];
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
            File.WriteAllText(file, results.ToString());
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
        void WatchCauses()
        {
            void C(ProfilerCategory c, string n) => causes.Add((n, ProfilerRecorder.StartNew(c, n)));
            foreach (var n in new[] { "BrackWorld.Update() [Invoke]", "TownFolk.Update() [Invoke]", "AreaRuntime.Update() [Invoke]", "FightWorld.Update() [Invoke]", "WorldStreaming.LateUpdate() [Invoke]", "StaticBatchingUtility.Combine" }) C(ProfilerCategory.Scripts, n);
            C(ProfilerCategory.Memory, "GC.Collect");
            foreach (var n in new[] { "GfxDeviceD3D12.WaitForLastPresentation", "Shader.CreateGPUProgram", "CreateGraphicsPipelineImpl", "Gfx.UploadMeshData", "Gfx.UploadTexture", "Inl_UniversalRenderTotal" }) C(ProfilerCategory.Render, n);
            C(ProfilerCategory.Loading, "Loading.UpdatePreloading");
        }
        JObject Cause(double t)
        {
            var o = new JObject { ["t"] = Math.Round(t, 1), ["ms"] = Math.Round(frames[frames.Count - 1]), ["x"] = Math.Round(stood.x), ["z"] = Math.Round(stood.z) };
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
        void Hold()
        {
            var p = world.Player;
            if (p == null) return;
            p.pos.x = stood.x; p.pos.z = stood.z;
            p.vitals.Reset();
        }

        bool Stand(string street, float x, float height, float yaw, float pitch)
        {
            // Its own z runs from the buildings to the road: c is the road's middle.
            float c = 5;
            foreach (var pl in town.Placements) if (pl.id == street) c = pl.c;
            if (!town.StreetPoint(street, x, c, out var at, out var east)) return false;
            stood = at;
            Hold();
            world.Player.prevPos = world.Player.pos;
            cam.transform.SetPositionAndRotation(at + Vector3.up * height, east * Quaternion.Euler(pitch, yaw, 0));
            return true;
        }

        float arriveMs, arriveWorst;
        /// <summary>Wait for the streets to stream in and the frames to calm down: 1.5 s without one over 100 ms, and the cells near here built (40 s at most). Notes how long arriving held the game up.</summary>
        IEnumerator Settle()
        {
            float from = Time.realtimeSinceStartup, calm = from;
            arriveMs = arriveWorst = 0;
            while (true)
            {
                Hold();
                yield return null;
                float ms = Time.unscaledDeltaTime * 1000;
                if (ms > 100) { calm = Time.realtimeSinceStartup; arriveMs += ms; arriveWorst = Mathf.Max(arriveWorst, ms); }
                float t = Time.realtimeSinceStartup - calm;
                var w = WorldStreaming.Instance;
                bool waiting = w != null && w.Streamer != null && Town.Map != null && w.Streamer.Waiting > 0;
                if ((t > 1.5f && !waiting) || Time.realtimeSinceStartup - from > 40) yield break;
            }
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
            cam.transform.position = path[0] + Vector3.up * 2.2f;
            cam.transform.rotation = Quaternion.LookRotation(path[1] - path[0]);
            yield return Settle();
            Clear();
            float t0 = Time.realtimeSinceStartup;
            int seg = 0; float into = 0, last = t0;
            var hitches = new JArray();
            while (true)
            {
                float now = Time.realtimeSinceStartup, dt = now - last; last = now;
                if (now - t0 > WalkSeconds) break;
                into += dt * WalkSpeed;
                while (seg < path.Count - 2 && into > (path[seg + 1] - path[seg]).magnitude) { into -= (path[seg + 1] - path[seg]).magnitude; seg++; }
                var d = path[seg + 1] - path[seg];
                stood = path[seg] + d.normalized * Mathf.Min(into, d.magnitude);
                Hold();
                var look = Quaternion.LookRotation(d);
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, 1 - Mathf.Exp(-3 * dt));
                cam.transform.position = stood + Vector3.up * 2.2f - cam.transform.forward * 3f;
                yield return null;
                int had = frames.Count;
                Sample();
                if (frames.Count > had && frames[frames.Count - 1] > 100 && hitches.Count < 40) hitches.Add(Cause(now - t0));
            }
            var r = Result("60 s walk, estate to the market");
            r["hitches"] = hitches;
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
            for (int i = 0; i < Mathf.Min(60, idx.Length); i++) top.Add(Math.Round(sum[idx[i]] / N, 3) + "  " + rs[idx[i]].name);
            if (results["costs"] == null) results["costs"] = new JObject();
            results["costs"][name] = top;
        }
    }
}
