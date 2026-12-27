#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "speed": how long frames take, how much rubbish they leave, and what the slow ones were doing, on a walk with the dog and in the busiest fight there is. In the editor, so slower than a build.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Measure(string what, float seconds, float least)
        {
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 4);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 4);
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", 4);
            var ms = new List<float>(); var kb = new List<float>(); double calls = 0; int gcs = System.GC.CollectionCount(0);
            float end = Time.realtimeSinceStartup + seconds;
            yield return null;
            while (Time.realtimeSinceStartup < end) { yield return null; ms.Add(Time.unscaledDeltaTime * 1000); kb.Add(gc.LastValue / 1024f); calls += draws.LastValue; }
            ms.Sort(); kb.Sort();
            float At(List<float> l, float p) => l[Mathf.Clamp((int)(l.Count * p), 0, l.Count - 1)];
            Say("  " + what + ": " + ms.Count + " frames, usual " + At(ms, 0.5f).ToString("0.0") + " ms (" + (1000 / At(ms, 0.5f)).ToString("0") + " fps), slow 5% " + At(ms, 0.95f).ToString("0.0") + ", slow 1% " + At(ms, 0.99f).ToString("0.0") + ", worst " + ms[ms.Count - 1].ToString("0") + "; over 50 ms: " + ms.Count(x => x > 50)
                + "; rubbish usual " + At(kb, 0.5f).ToString("0") + " KB, worst " + kb[kb.Count - 1].ToString("0") + " KB, " + (System.GC.CollectionCount(0) - gcs) + " clean-ups; " + (calls / ms.Count).ToString("0") + " draw calls");
            Check(what + " runs at " + least + " fps or more", 1000 / At(ms, 0.5f) >= least, (1000 / At(ms, 0.5f)).ToString("0"));
        }

        IEnumerator Speed()
        {
            int vs = QualitySettings.vSyncCount, cap = Application.targetFrameRate; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            yield return Have(24); yield return Secs(3);
            yield return Measure("standing with the dog", 6, 30);
            Press(Key.W); yield return Measure("walking the dog", 8, 30); Release(Key.W);
            // What the dog costs: the same spot, three ways, turn and turn about (so a passing car can't be blamed on it).
            var pet = D.PetView; yield return Secs(1); var took = new[] { new List<float>(), new List<float>(), new List<float>(), new List<float>() }; var strap = D.Lead; var drawn = pet.GetComponentsInChildren<Renderer>(true).Where(x => x.enabled).ToArray();
            for (int turn = 0; turn < 20; turn++)
            {
                int way = turn % 4; pet.gameObject.SetActive(way < 2); if (strap != null) strap.gameObject.SetActive(way != 3); foreach (var x in drawn) x.enabled = way == 0; yield return Secs(0.25f);
                float end = Time.realtimeSinceStartup + 0.9f; while (Time.realtimeSinceStartup < end) { yield return null; took[way].Add(Time.unscaledDeltaTime * 1000); }
            }
            if (strap != null) strap.gameObject.SetActive(true); pet.gameObject.SetActive(true); foreach (var x in drawn) x.enabled = true; foreach (var l in took) l.Sort(); float Mid(int w) => took[w][took[w].Count / 2];
            Say("  same spot: dog out " + Mid(0).ToString("0.00") + " ms, not drawn " + Mid(1).ToString("0.00") + ", not there " + Mid(2).ToString("0.00") + ", nor its lead " + Mid(3).ToString("0.00")); Check("a dog costs under 1.5 ms", Mid(0) - Mid(2) < 1.5f, (Mid(0) - Mid(2)).ToString("0.00")); Check("its lead costs under 2 ms", Mid(2) - Mid(3) < 2, (Mid(2) - Mid(3)).ToString("0.00"));
            System.Array.Clear(DogLeadView.Took, 0, 3); DogLeadView.Frames = 0; yield return Secs(2); { var tk = DogLeadView.Took; float nf = Mathf.Max(1, DogLeadView.Frames); Say($"  the lead, ms a frame: hand and bodies {tk[0] / nf:0.00}, physics {tk[1] / nf:0.00}, drawing {tk[2] / nf:0.00}"); }
            // And each system's turn, by the clock.
            var clock = new System.Diagnostics.Stopwatch(); var costs = new List<(string, double)>();
            foreach (var s in GameSystems.All) { clock.Restart(); for (int i = 0; i < 200; i++) s.Tick(0); costs.Add((s.GetType().Name, clock.Elapsed.TotalMilliseconds / 200)); }
            Say("  systems, ms a turn: " + string.Join(", ", costs.OrderByDescending(x => x.Item2).Take(6).Select(x => x.Item1 + " " + x.Item2.ToString("0.000"))));
            foreach (var f in BEFORE_EAST) GameSession.Set(f); for (int i = 1; i <= 6; i++) GameSession.Set("boss_town" + i);
            GameSession.Unset("boss_final"); GameSession.Unset("claimed:boss:the_boss"); GameSession.Unset("cleared:hq:hale"); GameSession.Unset("claimed:enc:hq:hale"); GameSystems.Get<Bosses.BossStory>().NewGame(); GameSession.Set("cleared:hq:gate"); GameSession.Set("cleared:hq:courtyard");
            for (int i = 0; i < 40 && ctx.areas.FightOn; i++) { foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && !x.IsKO).ToList()) f.KnockOut(); yield return Secs(0.3f); }   // one it walked into
            yield return Meet("hq"); var b = HudModel.Boss?.fighter; if (b == null) { Check("a fight to measure", false, "fight on " + ctx.areas.FightOn + ", in " + GameSession.Area + ", down " + P.IsKO + ", screen " + Hud.Current.ScreenOpen + ", beaten " + GameSession.Has("boss_final") + "/" + GameSession.Has("cleared:hq:hale") + ", others " + string.Join(" ", ctx.areas.HereFrame == null ? "no street" : ctx.areas.HereFrame.Local(GameData.ToUnity(P.pos)).ToString())); yield break; }
            b.vitals.health = b.vitals.MaxHealth * 0.24f; yield return Secs(2.5f);
            Say("  in the fight: " + ctx.world.Actors.Count + " people, " + D.Pack.dogs.Count + " dogs");
            var keep = StartCoroutine(Keep(b)); yield return Measure("Micky, his lot and the dogs", 12, 30); StopCoroutine(keep); Release(Key.J);
            QualitySettings.vSyncCount = vs; Application.targetFrameRate = cap;
        }

        IEnumerator Keep(HardGraft.Sim.Fighter b)
        {
            float hp = b.vitals.health;
            while (true) { P.vitals.health = P.vitals.MaxHealth; b.vitals.health = hp; if (Time.frameCount % 50 < 3) Press(Key.J); else Release(Key.J); yield return null; }
        }
    }
}
#endif
