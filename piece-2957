#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using HardGraft.Game.People;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Validation
{
    /// <summary>People knocked by cars and by the player: that they react, are helped, get up, and nobody is left stuck.</summary>
    public sealed partial class RecoveryCheck
    {
        IEnumerator Incidents(Pedestrians peds)
        {
            hud.CloseAll(); ctx.areas.Arrive("high_street", "", false); GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60; Core.WeatherSystem.Force = Core.WeatherSystem.Fine; yield return Settled(); yield return Secs(6);
            Ped Near(float from, float to) => peds.civilians.Where(c => c.knock == null && c.crossTo == null && c.helping == null && !c.Sitting && (c.at - At).magnitude > from && (c.at - At).magnitude < to).OrderBy(c => (c.at - At).magnitude).FirstOrDefault();
            void See(string name, Ped c)
            {
                // From whichever side has nothing in the way.
                var f = new Vector3((float)c.f.fwd.x, 0, (float)c.f.fwd.z); var side = Vector3.Cross(Vector3.up, f); Vector3 from = default; foreach (var w in new[] { side * 3.4f + f * 1.2f, side * -3.4f + f * 1.2f, f * 3.6f + side, f * -3.6f + side }) { from = c.at + w + Vector3.up * 1.5f; if (!Physics.Linecast(from, c.at + Vector3.up * 0.9f) && !ctx.world.Arena.Blocked(from.x, from.z, 0.3f)) break; }
                Shoot(name, from, c.at + Vector3.up * 0.7f, 55);
            }
            // ---- a nudge, a stagger, a fall: each with its own state, each over in its own time
            Ped p = null; for (int w = 0; w < 25 && p == null; w++) { p = Near(1, 90); if (p == null) yield return Secs(1); } Check("there is somebody about", p != null, peds.civilians.Count + " people"); if (p == null) yield break;
            Stand(new Vector2(p.at.x, p.at.z) - new Vector2((float)p.f.fwd.x, (float)p.f.fwd.z) * 4, new Vector2((float)p.f.fwd.x, (float)p.f.fwd.z)); yield return Secs(0.5f);
            peds.Hit(p, new Vector3(-(float)p.f.fwd.x, 0, -(float)p.f.fwd.z) * 3, true); yield return Secs(0.35f); string mid = p.f.state; See("incident-stagger", p); yield return Secs(3); Check("a moderate knock staggers them, and they recover", mid == "stagger" && (p.knock == null || p.knock.stage == Knock.Stage.Sore), $"{mid}, then {p.f.state}");
            bool Kind(Ped c) => c.knock == null && c.crossTo == null && !c.Sitting && c.brain.kind == "ordinary" && c.brain.temper != "nervy" && c.helping == null; p = null; for (int w = 0; w < 20 && p == null; w++) { p = peds.civilians.Where(c => c.knock == null && c.crossTo == null && !c.Sitting && peds.civilians.Any(o => o != c && o.way == c.way && Kind(o))).OrderBy(c => (c.at - At).magnitude).FirstOrDefault(); if (p == null) yield return Secs(1); } p ??= Near(1, 90); if (p != null)
            {
                Stand(new Vector2(p.at.x, p.at.z) - new Vector2((float)p.f.fwd.x, (float)p.f.fwd.z) * 5, new Vector2((float)p.f.fwd.x, (float)p.f.fwd.z)); yield return Secs(0.4f);
                var by = peds.civilians.FirstOrDefault(c => c != p && c.way == p.way && Kind(c));
                if (by != null) { by.b.x = p.b.x + (p.b.x + 7 < p.way.MaxX ? 6 : -6); by.b.z = p.b.z; by.at = by.prevAt = by.way.World(by.b.x, by.b.z); } else Say("  nobody else on this pavement to help");
                int help = peds.Helped, risen = peds.Risen; var from = p.at; peds.Hit(p, new Vector3((float)p.f.fwd.x, 0, (float)p.f.fwd.z) * 8, true); yield return Secs(0.45f); See("incident-falling", p); yield return Secs(1.6f); mid = p.f.state; See("incident-down", p); float slid = (p.at - from).magnitude;
                Check("a hard knock puts them down", mid == "knockdown", mid); Check("along the ground, not through the air", slid < 5, $"{slid:0.0} m"); Say($"  helpers {peds.Helped - help}, looked round {peds.Startled}"); yield return Secs(2.5f); See("incident-helped", p); if (by != null) Check("somebody goes over to help", peds.Helped > help, $"{(by.at - p.at).magnitude:0.0} m away");
                float end = Time.realtimeSinceStartup + 14; while (p.knock != null && p.knock.stage != Knock.Stage.Sore && Time.realtimeSinceStartup < end) yield return null; yield return Secs(1.5f); See("incident-up", p); Check("and they get up again", peds.Risen > risen && (p.knock == null || p.knock.stage == Knock.Stage.Sore), p.f.state);
            }
            // ---- a real car: somebody put in front of one that is moving
            var sim = Traffic.TrafficSystem.Now?.Sim; int was = peds.Knocked, tries = 0; bool hit = false; float until = Time.realtimeSinceStartup + 60;
            while (sim != null && !hit && tries < 5 && Time.realtimeSinceStartup < until)
            {
                for (int i = 0; i < sim.count && !hit; i++)
                {
                    var car = sim.cars[i]; if (car.v < 5 || (car.Middle - At).magnitude > 80) continue; var ahead = car.front + car.Heading * 15 + new Vector3(car.Heading.z, 0, -car.Heading.x) * -6; if (ctx.world.Arena.Blocked(ahead.x, ahead.z, 0.5f)) continue;
                    Stand(new Vector2(ahead.x, ahead.z), new Vector2(-car.Heading.x, -car.Heading.z)); yield return Frames(4); if (car.v < 5) continue; p = Near(0, 80); if (p == null) break; tries++; was = peds.Knocked;
                    var at = car.front + car.Heading * (car.nose + 2.2f); p.crossTo = p.way; p.crossX = p.b.x; p.crossZ = p.b.z; p.crossDir = p.brain.dir; p.at = p.prevAt = at; float speed = car.v;
                    float t = Time.realtimeSinceStartup + 1.5f; while (peds.Knocked == was && Time.realtimeSinceStartup < t) yield return null; if (peds.Knocked == was) { Say($"  try {tries}: the car at {speed:0.0} m/s missed them, now {car.v:0.0} m/s"); break; }
                    hit = true; yield return Secs(0.5f); Shoot("incident-car", p.at + Vector3.Cross(Vector3.up, car.Heading) * 5 + car.Heading * 2 + Vector3.up * 1.7f, p.at + Vector3.up * 0.6f, 60); Say($"  car at {speed:0.0} m/s; {p.f.state}"); yield return Secs(1.0f); Check("the driver stops", car.v < 0.5f, $"{car.v:0.0} m/s");
                }
                yield return null;
            }
            if (tries == 0) Say("  no moving car near enough to try"); else Check("a car that can't stop knocks them down or aside", hit, tries + " tries");
            // ---- you, at a run, with nothing between you
            yield return Secs(4); p = null; was = peds.Knocked; int runs = 0; var spent = new System.Collections.Generic.HashSet<Ped>();
            for (int go = 0; go < 30 && runs < 6 && peds.Knocked == was; go++)
            {
                p = peds.civilians.Where(c => !spent.Contains(c) && c.knock == null && c.crossTo == null && c.helping == null && !c.Sitting && (c.at - At).magnitude < 80).OrderBy(c => (c.at - At).magnitude).FirstOrDefault(); if (p == null) { spent.Clear(); yield return Secs(1); continue; } spent.Add(p);
                var f = new Vector2((float)p.f.fwd.x, (float)p.f.fwd.z); bool clear = true; for (float a = 0.8f; a < 5.2f; a += 0.4f) clear &= !ctx.world.Arena.Blocked(p.at.x + f.x * a, p.at.z + f.y * a, 0.4f); if (!clear) continue; runs++;
                Stand(new Vector2(p.at.x, p.at.z) + f * 4.5f, -f); yield return Frames(3); Press(Key.W); yield return Secs(0.09f); Release(Key.W); yield return Secs(0.07f); Press(Key.W); yield return Secs(1.3f); Release(Key.W); yield return Secs(0.1f);
            }
            if (runs == 0) Say("  nobody with a clear run at them"); else Check("running into somebody barges them", peds.Knocked > was, runs + " runs"); if (p != null) See("incident-barged", p);
            // ---- a horn, and everybody back to normal in the end
            int heads = peds.Startled; p = Near(0, 60); if (p != null) peds.Horn(p.at + Vector3.right * 3, 1); Check("a horn turns heads", peds.Startled > heads, (peds.Startled - heads) + " looked"); yield return Secs(1); if (p != null) See("incident-horn", p);
            yield return Secs(16); int left = peds.civilians.Count(c => c.knock != null && c.knock.stage != Knock.Stage.Sore), helping = peds.civilians.Count(c => c.helping != null); Check("nobody is left on the ground or still helping", left == 0 && helping == 0, $"{left} knocked, {helping} helping, of {peds.civilians.Count}");
            Check("you still have control", P.IsFree, P.state); yield return Walks("after all that");
        }
    }
}
#endif
