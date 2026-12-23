#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEditor;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// The Play Mode check of the people about, start to finish by itself: PeopleCheck.Run(folder) enters play, closes
    /// the menu, looks at each street, writes report.txt and pictures to the folder, and leaves play. It plays in the test save
    /// folder, and says at the end whether the player's own files are as they were.
    /// </summary>
    public sealed class PeopleCheck : MonoBehaviour
    {
        const string Key = "HardGraft.PeopleCheck";
        /// <summary>The player's own files (saves, backups, settings), as one line to compare: name, size and contents.</summary>
        static string OwnFiles()
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return string.Join(";", Directory.GetFiles(Application.persistentDataPath, "*.json*").OrderBy(x => x, StringComparer.Ordinal).Select(x => Path.GetFileName(x) + "=" + Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(x)))));
        }

        public static string Run(string folder, string streets = "high_street,estate,city")
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorUtility.scriptCompilationFailed) return "busy";
            Directory.CreateDirectory(folder);
            File.Delete(Path.Combine(folder, "report.txt"));
            var own = OwnFiles();
            // A new game in a folder of its own: the player's saves are never read or written (Core/SaveStore.cs).
            // It throws if that folder can't be used: nothing is armed yet, so the next Play is the player's as usual.
            Core.SaveStore.UseTestSaves("people");
            bool locked = false;
            try
            {
                SessionState.SetString(Key, folder + "|" + streets + "|" + own);
                // Someone else's refresh would otherwise wipe the running game.
                EditorApplication.LockReloadAssemblies(); locked = true;
                EditorApplication.EnterPlaymode();
            }
            catch
            {
                SessionState.EraseString(Key);
                if (locked) EditorApplication.UnlockReloadAssemblies();
                Core.SaveStore.UseRealSaves();
                throw;
            }
            return "started";
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            var s = SessionState.GetString(Key, "");
            if (s == "") return;
            SessionState.EraseString(Key);
            var p = s.Split('|');
            var c = new GameObject("PeopleCheck").AddComponent<PeopleCheck>();
            c.folder = p[0]; c.streets = p[1].Split(','); c.own = p[2];
        }

        string folder, own;
        string[] streets;
        readonly StringBuilder log = new StringBuilder();
        void Say(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(folder, "report.txt"), log.ToString()); }
        void Trouble(string text, string stack, LogType t) { if (t == LogType.Exception || t == LogType.Error) Say("!! " + text + "\n" + stack.Split('\n').FirstOrDefault()); }

        IEnumerator Start()
        {
            Application.logMessageReceived += Trouble;
            float limit = Time.realtimeSinceStartup + 90;
            while ((GameSystems.Get<Pedestrians>()?.Ctx?.Player == null || Hud.Current == null) && Time.realtimeSinceStartup < limit) yield return null;
            for (int i = 0; i < 10; i++) yield return null;
            var p = GameSystems.Get<Pedestrians>();
            if (p == null) { Say("never started"); Done(); yield break; }
            if (Core.SaveStore.TestFolder == null) { Say("!! not in the test save folder: stopping"); Done(); yield break; }
            p.Ctx.areas.autoSave = false;
            Hud.Current.CloseAll();
            yield return null;
            foreach (var street in streets)
            {
                try { p.Ctx.areas.Arrive(street, "", false); } catch (Exception e) { Say(street + ": " + e.Message); continue; }
                for (int i = 0; i < 30; i++) yield return null;
                try { Look(p, street); } catch (Exception e) { Say(street + ": " + e); }
                yield return null;
            }
            Say("done");
            Done();
        }

        void Done()
        {
            Application.logMessageReceived -= Trouble;
            EditorApplication.ExitPlaymode();
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= Trouble;
            EditorApplication.UnlockReloadAssemblies();
            Say(OwnFiles() == own ? "the player's own files: unchanged" : "!! THE PLAYER'S OWN FILES CHANGED");
        }

        static double Now => Time.realtimeSinceStartupAsDouble * 1000;

        void Look(Pedestrians p, string street)
        {
            for (int i = 0; i < 600; i++) p.Tick(1 / 60f);
            double a = Now, worst = 0;
            long mem = GC.GetTotalMemory(false);
            for (int i = 0; i < 600; i++) { double t = Now; p.Tick(1 / 60f); worst = Math.Max(worst, Now - t); }
            Say(street + ": " + p.civilians.Count + " people, " + ((Now - a) / 600).ToString("0.00") + " ms a frame, worst " + worst.ToString("0.0") + ", " + (GC.GetTotalMemory(false) - mem) / 600 + " bytes a frame");
            var me = p.Ctx.PlayerPos;
            var near = p.civilians.OrderBy(c => (c.at - me).sqrMagnitude).ToList();
            int solid = near.Count(c => !c.Sitting && p.Ctx.world.Arena.Blocked(c.at.x, c.at.z, 0.1f));
            int touching = 0;
            for (int i = 0; i < near.Count; i++) for (int k = i + 1; k < near.Count; k++) if ((near[i].at - near[k].at).magnitude < 0.4f) touching++;
            Say("  in something solid " + solid + ", inside each other " + touching + ", in the field " + (Movers.Field?.Near(me, 400, new Mover[256]) ?? -1));
            foreach (var g in near.GroupBy(c => c.brain.kind + " " + c.brain.activity)) Say("  " + g.Count() + " " + g.Key);
            int n = 0;
            foreach (var g in near.GroupBy(c => c.brain.pose ?? c.brain.activity).Take(4)) Shot(g.First(), street + "_" + n++ + "_" + g.Key);
            var walker = near.FirstOrDefault(c => c.brain.activity == "walk" && c.crossTo == null);
            if (walker == null) return;
            var from = walker.at;
            p.ReactAll(walker.at + walker.way.Along(walker.b.x) * 1.5f, 30);
            for (int i = 0; i < 90; i++) p.Tick(1 / 60f);
            Say("  trouble beside a " + walker.brain.temper + " walker: " + walker.brain.activity + ", " + Vector3.Distance(from, walker.at).ToString("0.0") + " m in 1.5 s");
            Shot(walker, street + "_trouble");
            Wide(street + "_wide", p);
            var victim = p.civilians.OrderBy(q => (q.at - me).sqrMagnitude).FirstOrDefault(q => q.crossTo == null && !q.mugged);
            if (victim == null) return;
            int before = Ctx(p).world.Actors.Count;
            var got = p.Mugs.mug(victim);
            for (int i = 0; i < 90; i++) p.Tick(1 / 60f);
            Say("  mugged a " + victim.brain.temper + " " + victim.brain.kind + ": " + (got == null ? "no" : got.Value.resisted ? "fights (team " + victim.f.team + ")" : "handed over £" + got.Value.cash + " and " + got.Value.items.Count + " things, now " + victim.brain.activity) + "; actors " + before + " to " + Ctx(p).world.Actors.Count + ", police heat " + PeopleGlue.HeatHere.police + ", street " + PeopleGlue.HeatHere.street);
        }
        static GameContext Ctx(Pedestrians p) => p.Ctx;

        void Shot(Ped c, string name)
        {
            var f = new Vector3(c.f.fwd.x, 0, c.f.fwd.z);
            var v = new Vector3(c.f.vel.x, 0, c.f.vel.z);
            for (int k = 14; k >= 0; k--)
            {
                var q = c.at - v * (0.05f * k);
                var w = new V3(q.x, 0, q.z);
                c.f.pos = w; c.f.prevPos = w; c.f.drawPos = w;
                c.view.Render(0.05f, Time.time - 0.05f * k, 0);
            }
            // From whichever side nothing's in the way.
            foreach (float turn in new[] { 30f, -30f, 60f, -60f, 100f, -100f, 150f })
            {
                var from = c.at + Quaternion.Euler(0, turn, 0) * f * 4.2f + Vector3.up * 1.7f;
                if (turn < 150 && Physics.Linecast(from, c.at + Vector3.up)) continue;
                Picture(from, c.at + Vector3.up * 0.9f, 40, name);
                return;
            }
        }

        void Wide(string name, Pedestrians p)
        {
            var cam = Camera.main;
            if (cam != null) Picture(cam.transform.position, cam.transform.position + cam.transform.forward, cam.fieldOfView, name);
        }

        void Picture(Vector3 from, Vector3 to, float fov, string name)
        {
            var go = new GameObject("PeopleCheck camera");
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            go.transform.position = from;
            go.transform.LookAt(to);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(80));
            RenderTexture.active = null;
            cam.targetTexture = null;
            DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }
    }
}
#endif
