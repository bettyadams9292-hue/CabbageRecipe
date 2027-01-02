// GRAFT LINK: tells the team's board about this editor: open or shut, builds, and whether the code compiles.
// It does nothing unless GRAFT LINK is installed on the PC (the key lives in the user's own folder, never in this repo).
using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

namespace HardGraft.EditorTools
{
    [InitializeOnLoad]
    internal static class GraftLinkReporter
    {
        [Serializable] private class Config { public string url = ""; public string key = ""; public bool sharing = false; }
        [Serializable] private class Report { public string source = "unity"; public string session; public string state; public string activity; public string project; public long at; }

        private const string Building = "GraftLink.Building";
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
        private static readonly string Project;
        private static readonly Timer Beat;
        private static int errors;

        static GraftLinkReporter()
        {
            if (Application.isBatchMode || AssetDatabase.IsAssetImportWorkerProcess()) return;
            Project = Path.GetFileName(Path.GetDirectoryName(Application.dataPath));

            // A timer, not EditorApplication.update, so the PC still counts as on while a build has the editor tied up.
            Beat = new Timer(_ => { Send("editor", "open", null); }, null, 2000, 60000);
            AssemblyReloadEvents.beforeAssemblyReload += () => Beat.Dispose();
            EditorApplication.quitting += () => { Beat.Dispose(); Send("editor", "closed", null).Wait(2000); };

            CompilationPipeline.compilationStarted += _ => errors = 0;
            CompilationPipeline.assemblyCompilationFinished += (_, messages) =>
            {
                foreach (var m in messages) if (m.type == CompilerMessageType.Error) errors++;
            };
            CompilationPipeline.compilationFinished += _ =>
            {
                if (errors > 0) Send("compile", "broken", Count(errors));
                else Send("compile", "clean", null).Wait(1500);   // a clean compile reloads the editor's code straight after
            };

            // Unity only says when a build works. If one was under way and nothing said it finished, it didn't.
            EditorApplication.update += CheckBuild;
        }

        private static string Count(int n) { return n == 1 ? "1 error" : n + " errors"; }

        internal static void BuildStarted(BuildReport report)
        {
            if (Beat == null) return;
            SessionState.SetBool(Building, true);
            Send("build", "building", report.summary.platform.ToString());
        }

        internal static void BuildFinished(BuildReport report)
        {
            if (Beat == null) return;
            SessionState.SetBool(Building, false);
            Send("build", "built", report.summary.platform.ToString());
        }

        private static void CheckBuild()
        {
            if (!SessionState.GetBool(Building, false) || BuildPipeline.isBuildingPlayer) return;
            SessionState.SetBool(Building, false);
            Send("build", "failed", "Failed or cancelled");
        }

        private static Task Send(string session, string state, string activity)
        {
            long at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            return Task.Run(async () =>
            {
                try
                {
                    string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    var cfg = JsonUtility.FromJson<Config>(File.ReadAllText(Path.Combine(home, ".graftlink", "config.json")));
                    if (!cfg.sharing) return;
                    string body = JsonUtility.ToJson(new Report { session = session, state = state, activity = activity, project = Project, at = at });
                    using (var req = new HttpRequestMessage(HttpMethod.Post, cfg.url + "/report"))
                    {
                        req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + cfg.key);
                        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                        using (await Http.SendAsync(req).ConfigureAwait(false)) { }
                    }
                }
                catch (Exception) { }   // not installed, or the relay's down: never bother the editor with it
            });
        }
    }

    internal class GraftLinkBuildHooks : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder { get { return int.MaxValue; } }
        public void OnPreprocessBuild(BuildReport report) { GraftLinkReporter.BuildStarted(report); }
        public void OnPostprocessBuild(BuildReport report) { GraftLinkReporter.BuildFinished(report); }
    }
}
