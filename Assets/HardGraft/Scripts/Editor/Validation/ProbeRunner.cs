using System;
using System.IO;
using HardGraft.Game.Validation;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
        const double GiveUp = 360;
        static bool locked;

        static ProbeRunner()
        {
            EditorApplication.playModeStateChanged += Changed;
            if (SessionState.GetFloat(Key, 0) > 0) EditorApplication.update += Watch;
        }

        /// <summary>Start a run; its results are written to <paramref name="outFile"/>. Returns why it can't, or null.</summary>
        public static string Run(string outFile, string label, bool walk = true, bool costs = true, string shots = null, bool inventory = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "play mode is on";
            if (EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "scripts are compiling or broken";
            if (!EditorSceneManager.GetActiveScene().path.EndsWith("/Brack.unity", StringComparison.Ordinal)) return "the open scene isn't Brack";
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/hg-probe.json", JsonConvert.SerializeObject(new { @out = outFile, label, walk, costs, shots, inventory }));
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
            if (SessionState.GetFloat(Key, 0) <= 0) return;
            if (to == PlayModeStateChange.EnteredPlayMode && !locked) { locked = true; EditorApplication.LockReloadAssemblies(); }
            if (to == PlayModeStateChange.ExitingPlayMode) Done();
        }

        static void Watch()
        {
            float until = SessionState.GetFloat(Key, 0);
            if (until <= 0) { EditorApplication.update -= Watch; return; }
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
            if (File.Exists("Temp/hg-probe.json")) File.Delete("Temp/hg-probe.json");
            if (!locked) return;
            locked = false;
            EditorApplication.UnlockReloadAssemblies();
        }
    }
}
