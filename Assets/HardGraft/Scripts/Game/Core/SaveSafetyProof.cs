#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// Proof that a scripted play session never touches the player's saves: hashes every file in the real save folder,
    /// arms the test folder, plays until the game has booted, saves (GameSession.Save, as the HUD's Save does), leaves
    /// play, and hashes again. The report goes to <see cref="Report"/>'s path. Start with SaveSafetyProof.Run(path).
    /// </summary>
    public static class SaveSafetyProof
    {
        const string KEY = "hg.saveSafetyProof";
        static readonly StringBuilder log = new StringBuilder();

        static string RealDir => Application.persistentDataPath;

        public static string Hashes()
        {
            var sb = new StringBuilder();
            using (var sha = SHA256.Create())
                foreach (var f in Directory.GetFiles(RealDir).OrderBy(x => x, StringComparer.Ordinal))
                    sb.Append(Path.GetFileName(f)).Append(' ').Append(BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(f))).Replace("-", "")).Append('\n');
            return sb.ToString();
        }

        /// <summary>Start the proof; the report is written to <paramref name="report"/> when play has ended.</summary>
        public static void Run(string report)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Leave Play Mode first");
            SessionState.SetString(KEY, report);
            SessionState.SetString(KEY + ".before", Hashes());
            SessionState.SetInt(KEY + ".stage", 1);
            var dir = SaveStore.UseTestSaves("savesafety");
            SessionState.SetString(KEY + ".dir", dir);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        static void Hook()
        {
            EditorApplication.update -= Step;
            EditorApplication.update += Step;
        }

        static float playingSince = -1;

        static void Step()
        {
            int stage = SessionState.GetInt(KEY + ".stage", 0);
            if (stage == 0) return;
            if (stage == 1 && EditorApplication.isPlaying)
            {
                if (playingSince < 0) playingSince = Time.realtimeSinceStartup;
                var areas = UnityEngine.Object.FindAnyObjectByType<Areas.AreaRuntime>();
                if (areas == null || areas.Player == null) { if (Time.realtimeSinceStartup - playingSince > 60) Finish("FAILED: the game never booted"); return; }
                if (Time.realtimeSinceStartup - playingSince < 4) return;
                SessionState.SetString(KEY + ".during", "test folder " + SaveStore.TestFolder + "; Dir " + SaveStore.Dir);
                GameSession.Cash += 1;
                GameSession.Save();
                var files = Directory.Exists(SaveStore.Dir) ? string.Join(", ", Directory.GetFiles(SaveStore.Dir).Select(Path.GetFileName)) : "(none)";
                SessionState.SetString(KEY + ".written", files);
                SessionState.SetInt(KEY + ".stage", 2);
                EditorApplication.ExitPlaymode();
                return;
            }
            if (stage == 2 && !EditorApplication.isPlaying) Finish(null);
        }

        static void Finish(string failed)
        {
            SessionState.SetInt(KEY + ".stage", 0);
            playingSince = -1;
            if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
            var before = SessionState.GetString(KEY + ".before", "");
            var after = Hashes();
            var sb = new StringBuilder();
            sb.AppendLine(failed ?? (before == after ? "REAL SAVES UNCHANGED" : "REAL SAVES CHANGED"));
            sb.AppendLine("during play: " + SessionState.GetString(KEY + ".during", "-"));
            sb.AppendLine("written to the test folder: " + SessionState.GetString(KEY + ".written", "-"));
            sb.AppendLine("switch after play: " + (SaveStore.TestFolder ?? "off (real saves)"));
            sb.AppendLine("before:\n" + before);
            sb.AppendLine("after:\n" + after);
            var report = SessionState.GetString(KEY, Path.Combine(Application.temporaryCachePath, "save-safety.txt"));
            File.WriteAllText(report, sb.ToString());
            Debug.Log("[save safety] " + sb.ToString().Split('\n')[0] + " — " + report);
        }
    }
}
#endif
