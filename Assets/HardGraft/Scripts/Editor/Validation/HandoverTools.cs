using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game.TownPlan;
using HardGraft.Game.Traffic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>The tests Docs/HANDOVER.md asks for, from the menu. Each writes its report under Logs; none changes the town.</summary>
    public static class HandoverTools
    {
        const string StopsFile = "Logs/town/stops.txt", WestFile = "Logs/town/soak-west.txt";

        /// <summary>Plays the game with its own keyboard, mouse and test saves. Finished when report.txt ends with END.</summary>
        [MenuItem("Hard Graft/Tests/Play test (living, weather, combat)")]
        static void PlayTest() => Play("handover", "living,weather,combat");
        [MenuItem("Hard Graft/Tests/Play test (people only)")]
        static void PlayPeople() => Play("people", "people");
        [MenuItem("Hard Graft/Tests/Play test (living only)")]
        static void PlayLiving() => Play("living", "living");
        [MenuItem("Hard Graft/Tests/Play test (benches and street furniture)")]
        static void PlayFittings() => Play("fittings", "living,fittings");

        [MenuItem("Hard Graft/Tests/Play test (people and accidents)")]
        static void PlayIncidents() => Play("incidents", "incidents,combat");
        [MenuItem("Hard Graft/Tests/Play test (doors)")]
        static void PlayDoors() => Play("doors", "doors");
        [MenuItem("Hard Graft/Tests/Play test (everything)")]
        static void PlayAll() => Play("everything", "input,people,light,hours,layout,streets,living,weather,combat,incidents");

        static void Play(string folder, string parts)
        {
            const string brack = "Assets/HardGraft/Scenes/Brack.unity";
            if (EditorApplication.isPlaying) { Debug.LogWarning("[play test] stop the game first"); return; }
            var now = EditorSceneManager.GetActiveScene();
            if (now.path != brack)
            {
                if (now.isDirty) { Debug.LogWarning("[play test] save or discard the open scene first"); return; }
                EditorSceneManager.OpenScene(brack);
            }
            Debug.Log("[play test] " + HardGraft.Game.Validation.RecoveryCheck.Run(Path.GetFullPath("Logs/recovery/" + folder), parts));
        }

        // ---- the photographic audit (RecoveryCheck.Look.cs). Logs/look/round.txt names the folder it fills.
        [MenuItem("Hard Graft/Audit/Photograph every street")]
        static void AuditDay() => Play("audit", "audit");
        [MenuItem("Hard Graft/Audit/Photograph each sort of street at night")]
        static void AuditNight() => Play("night", "night");
        [MenuItem("Hard Graft/Audit/Photograph the list")]
        static void AuditList() => Play("look", "look");

        /// <summary>
        /// A checkpoint on this computer only: the files named in Logs/git/files.txt, with the message in Logs/git/message.txt,
        /// and only while the folder is on the branch leeko: it never changes branch, pushes, fetches or touches a remote. What git
        /// said: Logs/git/result.txt. Sending work to GitHub is "Save my work to GitHub.cmd" in the project folder.
        /// </summary>
        [MenuItem("Hard Graft/Audit/Save a local commit")]
        static void Commit()
        {
            const string files = "Logs/git/files.txt", message = "Logs/git/message.txt", branch = "leeko"; var said = new StringBuilder();
            if (!File.Exists(files) || !File.Exists(message)) { Debug.LogWarning("[commit] no " + files + " or " + message); return; }
            AssetDatabase.SaveAssets();
            bool Git(string args) { var i = new System.Diagnostics.ProcessStartInfo("git", "-c gc.auto=0 -c maintenance.auto=false " + args) { WorkingDirectory = Path.GetFullPath("."), UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }; using var p = System.Diagnostics.Process.Start(i); var err = p.StandardError.ReadToEndAsync(); string o = p.StandardOutput.ReadToEnd(); p.WaitForExit(); said.AppendLine($"> git {args}  [{p.ExitCode}]\n{o}{err.Result}"); return p.ExitCode == 0; }
            try
            {
                bool on = File.ReadAllText(".git/HEAD").Trim() == "ref: refs/heads/" + branch; if (!on) { said.AppendLine("Not on " + branch + ": nothing saved."); Debug.LogWarning("[commit] the folder isn't on " + branch + ", so nothing was saved"); } string who = Git("config user.name") && Git("config user.email") ? "" : "-c user.name=\"Hard Graft\" -c user.email=hardgraft@localhost ";
                if (on && Git("add -A --pathspec-from-file=" + files) && Git(who + "commit -F " + message)) Git("log --oneline -3"); Git("status --short --untracked-files=normal");
            }
            catch (System.Exception e) { said.AppendLine(e.ToString()); }
            Save("Logs/git/result.txt", said.ToString());
        }

        /// <summary>Takes out the trial of coloured houses (24 December), which was called off. Nothing else used it.</summary>
        [MenuItem("Hard Graft/Audit/Remove the house colour trial")]
        static void NoColours() { foreach (var f in new[] { "Assets/HardGraft/Scripts/Game/Town/HouseLooks.cs", "Assets/HardGraft/Resources/Look/House.shader" }) Debug.Log("[house colours] " + f + (AssetDatabase.DeleteAsset(f) ? " deleted" : " not there")); }

        /// <summary>Twelve pictures of the map that Tools/Town/greens.py left among the game's files by mistake (1 January 2027). To the Recycle Bin, these and nothing else.</summary>
        [MenuItem("Hard Graft/Audit/Remove the planting map pictures")]
        static void NoMaps() { foreach (var f in new[] { "crop.dene.png", "crop.east.png", "crop.estate.png", "crop.farm.png", "crop.heap.png", "crop.hollins.png", "crop.ings.png", "crop.north.png", "crop.northwest.png", "crop.park.png", "crop.west.png", "crop.west2.png" }) { string at = "Assets/HardGraft/Resources/World/" + f; Debug.Log("[map pictures] " + f + (AssetDatabase.MoveAssetToTrash(at) ? " binned" : " not there")); } }

        /// <summary>The badly parked car near (-1314, 137): the traffic test round it.</summary>
        [MenuItem("Hard Graft/Traffic/Soak the west side")]
        static void West() => Save(WestFile, TownSoak.Run(new Vector3(-1388, 0, -98), 4, 40, 5));

        /// <summary>Who is stuck in the west, what each one is waiting for, and the lanes it is on: Logs/town/jam.txt.</summary>
        [MenuItem("Hard Graft/Traffic/Explain the west jam")]
        static void Jam()
        {
            TownData.Forget(); var d = TownData.Load(); var map = new TownMap(d, null); var net = new TrafficNet(map); new RoadObstacles(map, net); var sim = new TrafficSim(net, VehicleLibrary.Load(), 64, 5); var centre = new Vector3(-1388, 0, -98); var o = new StringBuilder();
            var was = HardGraft.Game.World.Movers.Field; HardGraft.Game.World.Movers.Field = new HardGraft.Game.World.MoverField(); var told = new System.Collections.Generic.HashSet<int>(); int shots = 0;
            string Lane(int id) { if (id < 0) return "-"; var l = net.lanes[id]; string s = $"L{id}{(l.node >= 0 ? " turn at " + l.node : " " + d.streets[d.edges[map.Roads[l.road].id].street].name)} ({l.at[0].x:F0},{l.at[0].z:F0})>({l.at[l.n - 1].x:F0},{l.at[l.n - 1].z:F0}) {l.length:F0} m"; foreach (var n in l.narrows) s += $" narrow {n.id} {n.a:F0}-{n.b:F0}{(n.wideOnly ? " wide" : "")}{(n.mySide ? " mine" : "")}"; foreach (var f in l.fouls) s += $" foul L{f.other} {f.a:F1}-{f.b:F1}/{f.oa:F1}-{f.ob:F1}{(f.yields ? "y" : "")}"; return s; }
            try
            {
                for (int i = 0; i < 1500 && sim.count < 40; i++) { sim.Populate(centre, 40, 0, 260, null); if (i % 3 == 0) sim.Step(); }
                int steps = Mathf.RoundToInt(240 / TrafficSim.Dt); sim.forced = 0;
                for (int k = 0; k < steps && shots < 6; k++)
                {
                    int before = sim.forced; sim.Populate(centre, 40, 0, 260, null); sim.Step(); sim.Report(); if (sim.forced == before) continue; shots++;
                    o.AppendLine($"\n==== jam {shots} at {k * TrafficSim.Dt:F0} s");
                    for (int i = 0; i < sim.count; i++)
                    {
                        var c = sim.cars[i]; if ((c.front - new Vector3(-1145, 0, -80)).sqrMagnitude > 70 * 70 && c.waited < 15) continue;
                        o.AppendLine($"car {c.index} {c.m.name} {c.length:F1} m at {c.front.x:F1},{c.front.z:F1} v {c.v:F1} waited {c.waited:F0} why {c.why} block {c.block} narrow {c.narrow}/{c.narrowWait} s {c.s:F1} was L{c.was0},L{c.was1} route {string.Join(" ", System.Linq.Enumerable.Range(0, c.routeN).Select(q => "L" + c.route[q] + (c.let[q] ? "*" : "")))}");
                        for (int q = 0; q < c.routeN && q < 3; q++) if (told.Add(c.route[q])) o.AppendLine("      " + Lane(c.route[q])); if (c.was0 >= 0 && told.Add(c.was0)) o.AppendLine("      " + Lane(c.was0));
                    }
                }
            }
            finally { HardGraft.Game.World.Movers.Field = was; }
            Save("Logs/town/jam.txt", o.ToString());
        }

        /// <summary>For every bus stop no bus passes: the lanes near it, and which of them a bus may use.</summary>
        [MenuItem("Hard Graft/Traffic/Explain missed bus stops")]
        static void Stops()
        {
            TownData.Forget(); var d = TownData.Load(); var net = new TrafficNet(new TownMap(d, null)); var o = new StringBuilder(); int missed = 0;
            foreach (var s in d.stops)
            {
                bool served = false;
                foreach (var l in net.lanes) foreach (var b in l.stops) { var at = l.at[Mathf.Clamp(Mathf.RoundToInt(b.s / l.step), 0, l.n - 1)]; if ((new Vector2(at.x, at.z) - s.p).sqrMagnitude < 49 && net.bus[l.id]) served = true; }
                if (served) continue;
                missed++; o.AppendLine($"{d.streets[s.street].name} ({s.p.x:F1}, {s.p.y:F1}), road {d.streets[s.street].w:F1} m wide, {d.streets[s.street].cls}");
                foreach (var l in net.lanes)
                {
                    int k = -1; float near = 12; for (int i = 0; i < l.n; i++) { float r = (new Vector2(l.at[i].x, l.at[i].z) - s.p).magnitude; if (r < near) { near = r; k = i; } }
                    if (k < 0) continue; var v = s.p - new Vector2(l.at[k].x, l.at[k].z); float side = -v.x * l.dir[k].z + v.y * l.dir[k].x; int on = 0; foreach (int j in l.next) if (net.bus[j]) on++;
                    o.AppendLine($"  lane {l.id} {(l.node >= 0 ? "turn" : "road")} {l.cls}: {near:F1} m off, {side:F1} to its left, {k * l.step:F1} of {l.length:F1} m along, tightest bend {l.tightest:F1}, bus {net.bus[l.id]}, stops {l.stops.Count}, goes on to {l.next.Length} ({on} for buses), comes from {l.prev.Length}");
                }
            }
            Save(StopsFile, $"{missed} of {d.stops.Length} stops missed\n{o}");
        }

        static void Save(string file, string text) { Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllText(file, text); Debug.Log(text); }
    }
}
