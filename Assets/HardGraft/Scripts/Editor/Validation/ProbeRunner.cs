using System;
using System.IO;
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
        const string Booking = "Temp/hg-play.txt";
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
        const double GiveUp = 360;
        static bool locked;

        static ProbeRunner()
        {
            EditorApplication.playModeStateChanged += Changed;
            if (SessionState.GetFloat(Key, 0) > 0) EditorApplication.update += Watch;
        }

        /// <summary>Start a run; its results are written to <paramref name="outFile"/>. Returns why it can't, or null.</summary>
        public static string Run(string outFile, string label, bool walk = true, bool costs = true, string shots = null, bool inventory = false, bool variants = false, string pipeline = null)
        {
            if (File.Exists(Booking) && DateTime.UtcNow - File.GetLastWriteTimeUtc(Booking) < TimeSpan.FromMinutes(5)) return "play mode is booked by " + File.ReadAllText(Booking).Trim();
            if (pipeline != null && AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(pipeline) == null) return "no pipeline at " + pipeline;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "play mode is on";
            if (EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "scripts are compiling or broken";
            if (!EditorSceneManager.GetActiveScene().path.EndsWith("/Brack.unity", StringComparison.Ordinal)) return "the open scene isn't Brack";
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/hg-probe.json", JsonConvert.SerializeObject(new { @out = outFile, label, walk, costs, shots, inventory, variants }));
            File.WriteAllText(Booking, $"8 tech, {DateTime.Now:HH:mm}, measuring: {label}");
            SessionState.SetString(TrialKey, pipeline ?? "");
            SessionState.SetString(SavesKey, Saves());
            SessionState.SetString(OutKey, outFile);
            SessionState.SetFloat(Key, (float)(EditorApplication.timeSinceStartup + GiveUp));
            EditorApplication.update -= Watch;
            EditorApplication.update += Watch;
            EditorApplication.EnterPlaymode();
            return null;
        }

        [MenuItem("Hard Graft/Validation/Measure performance (about 2 minutes)")]
        static void Menu()
        {
            var file = Path.GetFullPath($"Logs/perf-{DateTime.Now:yyyyMMdd-HHmm}.json");
            var why = Run(file, "menu");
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
            if (File.Exists(Booking) && DateTime.UtcNow - File.GetLastWriteTimeUtc(Booking) > TimeSpan.FromMinutes(1)) File.SetLastWriteTimeUtc(Booking, DateTime.UtcNow);
            bool late = EditorApplication.timeSinceStartup > until;
            if (late) Debug.LogError("[probe] gave up: it didn't finish in time");
            if (late || (EditorApplication.isPlaying && PerfProbe.Finished))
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
            if (File.Exists(Booking) && File.ReadAllText(Booking).StartsWith("8 tech", StringComparison.Ordinal)) File.Delete(Booking);
            if (File.Exists("Temp/hg-probe.json")) File.Delete("Temp/hg-probe.json");
            if (!locked) return;
            locked = false;
            EditorApplication.UnlockReloadAssemblies();
        }
    }
}
