#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using HardGraft.Game.People;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Part "uniforms": a man and a woman stood in every uniform there is, pictured front, back and close up. Part "jobs": the workers out on
    /// the street, one of each called up in turn, watched till they've gone some way along their round and stopped to do what they do.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator UniformParade()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            int bare = 0; PeopleBridge.Said = x => { if (x.StartsWith("UNDRESSED")) bare++; }; var lib = FindAnyObjectByType<CharacterLibrary>(); var men = lib.others.Select(PeopleLooks.Read).Where(l => l != null && !l.Female).ToList(); var women = lib.others.Select(PeopleLooks.Read).Where(l => l != null && l.Female).ToList();
            var all = Uniforms.All.ToList(); var cam = Camera.main.transform; const int ROW = 4; int n = 0;
            for (int i = 0; i < all.Count; i += ROW)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, fwd), feet = GameData.ToUnity(P.pos); feet.y = Mine.transform.position.y; var row = new List<(Townie s, string id)>();
                for (int k = i; k < Mathf.Min(all.Count, i + ROW); k++) foreach (bool her in new[] { false, true })
                {
                    var from = her ? women : men; var s = StandIn(from[n * 3 % from.Count], feet + fwd * 2.4f + right * ((row.Count - ROW + 0.5f) * 1.05f), -fwd); n++; s.view.Wear(all[k]); row.Add((s, all[k] + (her ? "-f" : "-m")));
                }
                yield return Until(() => row.All(q => PeopleBridge.Body(q.s.view) != null), 25); yield return Secs(0.6f); yield return new WaitForEndOfFrame();
                foreach (var (s, id) in row)
                {
                    if (!Check(id + " is dressed for it", PeopleBridge.Body(s.view) != null && PeopleBridge.Clothed(s.view))) continue;
                    Them(s.view, id + "_a", 1.0f, -0.35f, 3.0f, 0.95f, 36); Them(s.view, id + "_b", -1.0f, 0.3f, -3.0f, 0.95f, 36); Them(s.view, id + "_c", 0.45f, 0.05f, 1.0f, 1.56f, 36);
                }
                foreach (var (s, _) in row) Destroy(s.gameObject); yield return Secs(0.1f);
            }
            Check("nobody's ever put together without their clothes", bare == 0, bare.ToString());
        }

        IEnumerator Jobs()
        {
            Hud.Current.CloseAll(); D.NewGame(); GameSession.Clock = System.Math.Floor(GameSession.Clock / 1440) * 1440 + 11 * 60; ctx.areas.Arrive("high_street", "start", false); yield return Secs(1.5f); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            var peds = GameSystems.Get<Pedestrians>(); int most = 0; int fled = 0;
            foreach (var job in Workers.Jobs)
            {
                peds.Clear(); Workers.Next = job; float t0 = Time.time; Ped who = null; while (who == null && Time.time - t0 < 6) { yield return null; who = peds.civilians.FirstOrDefault(c => c.job == job && c.brain.follow == null); }
                if (!Check(job + " turns up", who != null)) continue; bool pair = peds.civilians.Any(c => c.job == job && c != who);
                // Beside them, out of their way.
                void By() { var a = who.at + who.way.Across(who.b.x) * 2.6f; P.pos = P.prevPos = P.drawPos = new V3(a.x, 0, a.z); }
                By(); yield return Until(() => PeopleBridge.Body(who.view) != null, 8); var start = who.at; float went = 0; bool stopped = false, shot = false; var last = who.at; t0 = Time.time;
                while (Time.time - t0 < 24 && !stopped)
                {
                    yield return null; if (!peds.civilians.Contains(who)) break; went += Vector3.Distance(last, who.at); last = who.at; if (Vector3.Distance(GameData.ToUnity(P.pos), who.at) > 7) By();
                    if (!shot && went > 2.5f && PeopleBridge.Body(who.view) != null) { shot = true; yield return new WaitForEndOfFrame(); Them(who.view, "job-" + job + "-walk", 1.6f, 0.2f, 2.8f, 0.95f, 42); }
                    stopped = who.brain.standAt != null && Mathf.Abs((float)(who.b.x - who.brain.standAt.x)) < 0.2f;
                }
                if (stopped) { yield return Secs(0.9f); yield return new WaitForEndOfFrame(); Them(who.view, "job-" + job + "-stop", 2.2f, 0.5f, 3.0f, 0.95f, 46); }
                if (who.brain.activity == "flee") fled++; most = Mathf.Max(most, peds.civilians.Count(c => c.job != null)); Check(job + (Workers.At(job) == "door" ? " stands at a door" : " stops on their round"), stopped, $"after {went:0.0} m, {who.view.name}, {(pair ? "with a mate" : "alone")}, {who.brain.activity}");
            }
            Check("nobody took fright", fled == 0, fled.ToString());
            // Then the street as it comes, for a while.
            peds.Clear(); yield return Secs(4); var seen = new Dictionary<string, int>(); int total = 0; for (int i = 0; i < 12; i++) { yield return Secs(1); foreach (var c in peds.civilians) { total++; var k = c.job ?? "-"; seen.TryGetValue(k, out int q); seen[k] = q + 1; } }
            Say("  who's about at eleven in the morning: " + string.Join(", ", seen.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / Mathf.Max(1, total):0}%"))); yield return Picture("jobs-street");
        }
    }
}
#endif
