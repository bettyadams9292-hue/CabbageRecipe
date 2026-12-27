#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HardGraft.Game.Look;
using HardGraft.Game.People.Body;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "workout": strength and muscle only come from training. Every exercise done, photographed at the top and bottom of a rep; a fight that builds nothing; a run that counts; and it's saved.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Workout()
        {
            foreach (var bad in Training.Check().Concat(Muscles.Check())) Check(bad, false); Check("the training rules hold", true);
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1);
            yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var w = WorkoutSystem.Current; var m = MuscleSystem.Current; Check("there's training", w != null && m != null); if (w == null) yield break;
            float str = P.stats.Attr("strength"); double before = m.Mine.Overall; Check("you start untrained", m.Mine.Overall < 0.12, m.Mine.Overall.ToString("0.00"));
            var jab = P.style.moves.Values.First(); var blow = new HitInfo { Attacker = P, Target = P, Move = jab, Damage = 1, At = P.pos };
            for (int i = 0; i < 40; i++) foreach (var s in GameSystems.All) s.OnSim(new SimEvent("hit:landed") { Fighter = P, Other = P, Move = jab, Hit = blow }); yield return Secs(2.2f);
            Check("fighting puts no muscle on", m.Mine.Overall <= before + 1e-9);
            w.Open(); yield return Secs(0.8f); yield return Picture("page"); Hud.Current.CloseAll(); yield return Secs(0.3f);
            bool full = false; w.Hand = l => !l.lowering && l.height < l.target;
            foreach (var e in Training.All)
            {
                w.Mine.fatigue = 0; var had = Muscles.Groups.ToDictionary(g => g, g => m.Mine[g]); var no = w.Begin(e.id); Check(e.name + ": starts", no == null, no); if (no != null) continue;
                yield return Until(() => w.Now == null || w.Game.height < 0.05 && w.Game.grades.Count > 0 && !w.Game.lowering, 6); You(e.id + "-down", 2.0f, 0.2f, 2.4f, 0.8f, 40);
                yield return Until(() => w.Now == null || w.Game.height > 0.66 && w.Game.holding, 6); You(e.id + "-up", 2.0f, 0.2f, 2.4f, 0.8f, 40); if (e.id == "dumbbells" || e.id == "pressups") You(e.id + "-hands", 1.6f, 0.4f, e.id == "pressups" ? 1.7f : 1.5f, e.id == "pressups" ? 0.2f : 1.15f, 34); if (!full) { full = true; yield return Picture("strip"); }
                if (e.acts.Length > 1) { yield return Until(() => w.Now == null || w.Game.grades.Count >= e.reps / e.acts.Length + 1 && w.Game.height > 0.66 && w.Game.holding, 40); You(e.id + "-next", 2.0f, 0.2f, 2.4f, 0.8f, 40); }
                yield return Until(() => w.Now == null, 60); var grew = Muscles.Groups.Where(g => m.Mine[g] > had[g] + 0.004).ToList();
                Check(e.name + ": done, and it shows where it should", w.Now == null && grew.Count > 0 && w.Last.xp > 0, $"xp {w.Last.xp} well {w.Last.well:0.00} grew {string.Join(" ", grew)}");
            }
            for (int i = 0; i < 6 && WorkoutSystem.Rank("power") < 1; i++) { w.Mine.fatigue = 0; w.Begin("squats"); yield return Until(() => w.Now == null, 60); }
            Check("strength's gone up, by training", WorkoutSystem.Rank("power") >= 1 && P.stats.Attr("strength") >= str + 1, $"{str} to {P.stats.Attr("strength")}");
            w.Mine.fatigue = 90; Check("too tired is too tired", w.Begin("squats") != null); w.Mine.fatigue = 0;
            w.Hand = null; w.Begin("pressups"); yield return Secs(0.6f); w.Stop(null); yield return Secs(1); Check("stopping half way lets you go", P.activity == null && P.IsFree);
            double kept = m.Mine["quads"], xp = w.Mine.xp["power"]; var js = w.Save(); w.Load(js); Check("it's kept", System.Math.Abs(w.Mine.xp["power"] - xp) < 0.01 && m.Mine["quads"] == kept);
            yield return Secs(0.5f); You("after", 0.8f, 0.05f, 3.4f);
        }
    }
}
#endif
