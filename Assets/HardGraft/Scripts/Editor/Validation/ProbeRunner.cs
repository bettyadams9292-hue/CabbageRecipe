using System;
using System.IO;
using HardGraft.Game.Core;
using HardGraft.Game.Validation;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.EditorTools.Validation
{
    /// <summary>
    /// Runs <see cref="PerfProbe"/> in play mode without being disturbed: script reloads wait until it's done (a refresh
    /// from anywhere else would otherwise wipe the running game), and play mode ends by itself. Gives up after six minutes.
    /// </summary>
    [InitializeOnLoad]
    public static class ProbeRunner
    {
        const string Key = "HardGraft.ProbeUntil";
        const string TrialKey = "HardGraft.ProbePipeline", WasKey = "HardGraft.ProbePipelineWas";
        /// <summary>Who has Play Mode (Docs/ARCHITECTURE.md, "Booking Play Mode").</summary>
        static int Book(string args, out string said)
        {
            try
            {
                using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("node", "Tools/book.mjs " + args)
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = root });
                said = (p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd()).Trim();
                p.WaitForExit();
                return p.ExitCode;
            }
            // No Node on this computer: nobody can have booked it here either (Docs/HANDOVER.md).
            catch (System.ComponentModel.Win32Exception) { said = ""; return 0; }
            catch (Exception e) { said = "couldn't run Tools/book.mjs: " + e.Message; return -1; }
        }
        static readonly string root = Path.GetFullPath(".");
        const string HoldKey = "HardGraft.ProbeHold";
        /// <summary>The refresh under way, off the main thread so that it can't slow a measured frame.</summary>
        static System.Threading.Tasks.Task<int> keeping;
        static double nextKeep;
        const string SavesKey = "HardGraft.ProbeSaves", OutKey = "HardGraft.ProbeOut";

        /// <summary>The player's save folder, file by file with its contents' hash: a run must leave it exactly as it was.</summary>
        static string Saves()
        {
            var s = new System.Text.StringBuilder();
            using var sha = System.Security.Cryptography.SHA256.Create();
            var files = Directory.GetFiles(Application.persistentDataPath, "*.json*");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files) s.Append(Path.GetFileName(f)).Append(' ').Append(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f)))).Append('\n');
            return s.ToString();
        }
        const double GiveUp = 420;
        static bool locked;

        static ProbeRunner()
        {
            EditorApplication.playModeStateChanged += Changed;
            if (SessionState.GetFloat(Key, 0) > 0) EditorApplication.update += Watch;
        }

        /// <summary>Start a run; its results are written to <paramref name="outFile"/>. Returns why it can't, or null. With <paramref name="hold"/> the booking is kept afterwards, for another run.</summary>
        public static string Run(string outFile, string label, bool walk = true, bool costs = true, string shots = null, bool inventory = false, bool variants = false, string pipeline = null, int laps = 0, bool hold = false, bool fight = false, bool tour = false, bool white = false, bool map = false)
        {
            if (pipeline != null && AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(pipeline) == null) return "no pipeline at " + pipeline;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "play mode is on";
            if (EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "scripts are compiling or broken";
            if (!EditorSceneManager.GetActiveScene().path.EndsWith("/Brack.unity", StringComparison.Ordinal)) return "the open scene isn't Brack";
            if (Book("take 8 \"measuring: " + label.Replace("\"", "") + "\"", out var said) != 0) return said;
            // Whatever the game saves goes to a folder of its own; it switches back by itself when play ends.
            try { SaveStore.UseTestSaves("probe"); } catch (Exception e) { SaveStore.UseRealSaves(); if (!hold) Book("free 8", out _); return "no test save folder: " + e.Message; }
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/hg-probe.json", JsonConvert.SerializeObject(new { @out = outFile, label, walk, costs, shots, inventory, variants, laps, fight, tour, white, map }));
            SessionState.SetBool(HoldKey, hold);
            nextKeep = 0;
            SessionState.SetString(TrialKey, pipeline ?? "");
            SessionState.SetString(SavesKey, Saves());
            SessionState.SetString(OutKey, outFile);
            SessionState.SetFloat(Key, (float)(EditorApplication.timeSinceStartup + GiveUp + laps * 90 + (tour ? 300 : 0) + (white ? 900 : 0) + (map ? 900 : 0)));
            EditorApplication.update -= Watch;
            EditorApplication.update += Watch;
            EditorApplication.EnterPlaymode();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
            Done();
            SaveStore.UseRealSaves();
            SessionState.EraseString(OutKey);
            if (!hold) Book("free 8", out _);
            return "Unity wouldn't enter play mode";
        }

        [MenuItem("Hard Graft/Validation/Photograph the fight streets in the game (about 3 minutes)")]
        static void PhotographStreets() { Directory.CreateDirectory("Logs"); var why = Run(Path.GetFullPath($"Logs/streets-{System.DateTime.Now:yyyyMMdd-HHmm}.json"), "streets", walk: false, costs: false, shots: Path.GetFullPath("Logs/ingame"), tour: true); if (!string.IsNullOrEmpty(why)) Debug.Log("[probe] " + why); }

        [MenuItem("Hard Graft/Validation/Look for white screens (about 8 minutes)")]
        static void LookForWhite() { Directory.CreateDirectory("Logs"); var why = Run(Path.GetFullPath($"Logs/white-{DateTime.Now:yyyyMMdd-HHmm}.json"), "white", walk: false, costs: false, shots: Path.GetFullPath("Logs/white"), white: true); Debug.Log(why == null ? "[probe] looking for white screens" : "[probe] can't run: " + why); }

        [MenuItem("Hard Graft/Validation/Tour the whole map (about 6 minutes)")]
        static void TourMap() { Directory.CreateDirectory("Logs"); var file = Path.GetFullPath($"Logs/tour-{DateTime.Now:yyyyMMdd-HHmm}.json"); var why = Run(file, "map tour", walk: false, costs: false, shots: Path.GetFullPath("Logs/tour"), map: true); Debug.Log(why == null ? "[probe] touring the map; results in " + file : "[probe] can't run: " + why); }

        [MenuItem("Hard Graft/Validation/Measure performance (about 6 minutes)")]
        static void Menu()
        {
            var file = Path.GetFullPath($"Logs/perf-{DateTime.Now:yyyyMMdd-HHmm}.json");
            var why = Run(file, "menu", shots: Path.GetFullPath("Logs/ingame"), tour: true);
            Debug.Log(why == null ? "[probe] results will be in " + file : "[probe] can't run: " + why);
        }

        static void Changed(PlayModeStateChange to)
        {
            if (to == PlayModeStateChange.EnteredEditMode && SessionState.GetString(OutKey, "") is { Length: > 0 } wrote)
            {
                bool same = SessionState.GetString(SavesKey, "") == Saves();
                SessionState.EraseString(OutKey);
                SessionState.EraseString(SavesKey);
                if (!same) Debug.LogError("[probe] the player's save folder CHANGED during the run: " + Application.persistentDataPath);
                else Debug.Log("[probe] the player's save folder is unchanged");
                File.WriteAllText(wrote + ".saves.txt", same ? "unchanged" : "CHANGED");
                // Only now is Unity free for anyone else.
                if (!SessionState.GetBool(HoldKey, false)) Book("free 8", out _);
            }
            if (SessionState.GetFloat(Key, 0) <= 0) return;
            if (to == PlayModeStateChange.EnteredPlayMode && !locked)
            {
                locked = true;
                EditorApplication.LockReloadAssemblies();
                // A trial pipeline is only lent to the quality level, and handed back in Done before play ends.
                var trial = SessionState.GetString(TrialKey, "");
                if (trial.Length > 0)
                {
                    SessionState.SetString(WasKey, AssetDatabase.GetAssetPath(QualitySettings.renderPipeline));
                    QualitySettings.renderPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(trial);
                }
            }
            if (to == PlayModeStateChange.ExitingPlayMode) Done();
        }

        static void Watch()
        {
            float until = SessionState.GetFloat(Key, 0);
            if (until <= 0) { EditorApplication.update -= Watch; return; }
            bool lost = false;
            if (keeping is { IsCompleted: true })
            {
                int code = keeping.Result;
                keeping = null;
                nextKeep = EditorApplication.timeSinceStartup + (code == 0 ? 60 : 5);
                lost = code == 5;
            }
            else if (keeping == null && EditorApplication.timeSinceStartup > nextKeep) keeping = System.Threading.Tasks.Task.Run(() => Book("keep 8", out _));
            if (lost)
            {
                Debug.LogError("[probe] the booking is no longer ours: run stopped, results don't count");
                File.WriteAllText(SessionState.GetString(OutKey, "Logs/probe") + ".invalid.txt", "lost the Play Mode booking during the run");
            }
            bool late = EditorApplication.timeSinceStartup > until;
            if (late) Debug.LogError("[probe] gave up: it didn't finish in time");
            if (lost || late || (EditorApplication.isPlaying && PerfProbe.Finished))
            {
                Done();
                if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            }
        }

        static void Done()
        {
            SessionState.EraseFloat(Key);
            var was = SessionState.GetString(WasKey, "");
            if (was.Length > 0) QualitySettings.renderPipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(was);
            SessionState.EraseString(WasKey);
            SessionState.EraseString(TrialKey);
            if (File.Exists("Temp/hg-probe.json")) File.Delete("Temp/hg-probe.json");
            if (!locked) return;
            locked = false;
            EditorApplication.UnlockReloadAssemblies();
        }
    }
}
