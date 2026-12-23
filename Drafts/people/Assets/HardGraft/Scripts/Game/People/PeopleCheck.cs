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
            foreach (var part in new[] { Crowd(p), Fight(p), Addict(p) })
                while (true)
                {
                    bool more;
                    try { more = part.MoveNext(); } catch (Exception e) { Say("!! " + e); break; }
                    if (!more) break;
                    yield return part.Current;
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
            Say(street + ": " + p.civilians.Count + " people, " + p.made + " characters made");
            Measure(p, "  standing still", 0);
            Measure(p, "  camera turning 180 degrees a second", 3);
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

        /// <summary>600 frames of people, timed: the average, the 99th percentile and the worst, and where it goes.</summary>
        void Measure(Pedestrians p, string what, float turn)
        {
            var cam = Camera.main.transform;
            var was = cam.rotation;
            var all = new double[600];
            double step = 0, stock = 0, pose = 0, poses = 0, worstStep = 0, worstStock = 0, worstPose = 0;
            int gcs = GC.CollectionCount(0);
            long mem = GC.GetTotalMemory(false);
            for (int i = 0; i < all.Length; i++)
            {
                cam.rotation = Quaternion.Euler(0, turn * i, 0) * was;
                p.Tick(1 / 60f);
                all[i] = p.msAll;
                step += p.msStep; stock += p.msStock; pose += p.msPose; poses += p.poses;
                worstStep = Math.Max(worstStep, p.msStep); worstStock = Math.Max(worstStock, p.msStock); worstPose = Math.Max(worstPose, p.msPose);
            }
            mem = GC.GetTotalMemory(false) - mem;
            cam.rotation = was;
            double n = all.Length, total = all.Sum();
            Array.Sort(all);
            Say(what + ": " + (total / n).ToString("0.00") + " ms a frame, 99% under " + all[594].ToString("0.0") + ", worst " + all[599].ToString("0.0")
                + " | steps " + (step / n).ToString("0.00") + " (" + worstStep.ToString("0.0") + "), making " + (stock / n).ToString("0.00") + " (" + worstStock.ToString("0.0") + "), posing " + (pose / n).ToString("0.00") + " (" + worstPose.ToString("0.0") + "), " + (poses / n).ToString("0.0") + " poses"
                + (GC.CollectionCount(0) == gcs ? ", " + mem / all.Length + " bytes a frame" : ", garbage collected"));
        }

        /// <summary>Sixty people, the budget's number.</summary>
        IEnumerator Crowd(Pedestrians p)
        {
            var s = UnityEngine.Object.FindAnyObjectByType<TownFolk>();
            int count = s.count, most = p.most;
            p.Ctx.areas.Arrive("city", "", false);
            for (int i = 0; i < 10; i++) yield return null;
            s.count = 400; p.most = 60;
            for (int i = 0; i < 2400 && p.civilians.Count < 60; i++) p.Tick(1 / 60f);
            Say("crowd: " + p.civilians.Count + " people, " + p.made + " characters made");
            Measure(p, "  standing still", 0);
            Measure(p, "  camera turning 180 degrees a second", 3);
            Wide("crowd_wide", p);
            s.count = count; p.most = most;
        }

        /// <summary>
        /// A mugging that's fought for, to a knockout, by the real fight sim: a brain fights for the player, whose
        /// health is kept up so it ends the way the check needs. Then what's on the floor.
        /// </summary>
        IEnumerator Fight(Pedestrians p)
        {
            p.Ctx.areas.Arrive("high_street", "", false);
            for (int i = 0; i < 10; i++) yield return null;
            for (int i = 0; i < 300; i++) p.Tick(1 / 60f);
            Ped foe = null;
            (bool resisted, System.Collections.Generic.List<string> items, int cash)? got = null;
            for (int i = 0; i < 12 && foe == null; i++)
            {
                var c = p.civilians.Where(q => q.crossTo == null && !q.mugged).OrderBy(q => (q.at - p.Ctx.PlayerPos).sqrMagnitude).FirstOrDefault();
                if (c == null) break;
                got = p.Mugs.mug(c);
                if (got != null && got.Value.resisted) foe = c;
            }
            if (foe == null) { Say("fight: nobody fought back"); yield break; }
            var me = p.Ctx.Player;
            me.pos = new V3(foe.f.pos.x + 1.2f, 0, foe.f.pos.z); me.prevPos = me.pos;
            var actor = p.Ctx.world.Actors.First(a => a.fighter == me);
            var brain = new FighterAI(me, HardGraft.Game.GameData.Combat.Archetypes["brawler"], p.Ctx.world.Sim.rng, p.Ctx.world.Tokens, p.Ctx.world.Arena);
            actor.drive = n => brain.Think(n);
            var floor = p.Ctx.areas.OnTheFloor;
            float began = Time.time, health = foe.f.vitals.health;
            while (!foe.f.IsKO && Time.time - began < 40) { me.vitals.health = me.vitals.MaxHealth; yield return null; }
            Say("fight: " + (foe.f.IsKO ? "knocked out" : "still up, " + foe.f.vitals.health.ToString("0") + " of " + health.ToString("0")) + " after " + (Time.time - began).ToString("0") + " s; carrying £" + got.Value.cash + " and " + got.Value.items.Count + " things");
            for (float t = Time.time; Time.time - t < 4;) yield return null;
            actor.drive = null;
            var now = p.Ctx.areas.OnTheFloor;
            Say("  on the floor: £" + (now.cash - floor.cash) + " and " + (now.items - floor.items) + " things more; police heat " + PeopleGlue.HeatHere.police);
            Wide("fight_loot", p);
        }

        /// <summary>The screen you get talking to someone after money, and giving them some.</summary>
        IEnumerator Addict(Pedestrians p)
        {
            p.Ctx.areas.Arrive("estate", "", false);
            for (int i = 0; i < 10; i++) yield return null;
            for (int i = 0; i < 300; i++) p.Tick(1 / 60f);
            var c = p.civilians.FirstOrDefault(q => q.crossTo == null && !q.mugged);
            if (c == null) { Say("addict: nobody about"); yield break; }
            c.brain.kind = "addict";
            FolkUI.OpenAddict(p.Ctx, p, c);
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 1;) yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "addict_screen.png"));
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 0.5f;) yield return null;
            int had = GameSession.Cash;
            GameSession.AddCash(10);
            bool gave = p.addictGive(StreetFolk.ADDICT_GIFTS[0]);
            Hud.Current.CloseAll();
            yield return null;
            Say("addict: screen opened; gave " + gave + ", cash " + (had + 10) + " to " + GameSession.Cash + ", now " + c.brain.activity + ", still talking " + (p.addictTalking != null));
        }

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
