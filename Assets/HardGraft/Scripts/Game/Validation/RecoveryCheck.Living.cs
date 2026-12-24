#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using HardGraft.Game.People;
using HardGraft.Game.TownPlan;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Validation
{
    /// <summary>The living town, played with the keyboard: gates, front doors, bus stops and who's about them.</summary>
    public sealed partial class RecoveryCheck
    {
        void Stand(Vector2 at, Vector2 facing) { P.pos = P.prevPos = new V3(at.x, 0, at.y); rig.yaw = Mathf.Atan2(facing.x, facing.y) * Mathf.Rad2Deg; }
        IEnumerator Settled(int cells = 1) { float end = Time.realtimeSinceStartup + 14; yield return Secs(2.5f); while (World.Town.Map == null && Time.realtimeSinceStartup < end) yield return null; yield return Secs(1.5f); }

        IEnumerator Weather()
        {
            hud.CloseAll(); double day = Math.Floor(GameSession.Clock / 1440) * 1440; ctx.areas.Arrive("estate", "start", false); yield return Settled();
            var kinds = new (string name, Core.WeatherSystem.State s, int hour)[] { ("fine", Core.WeatherSystem.Fine, 13), ("broken", Core.WeatherSystem.Broken, 13), ("overcast", Core.WeatherSystem.Overcast, 13), ("rain", Core.WeatherSystem.Rain, 14), ("mist", Core.WeatherSystem.Misty, 9), ("evening-wet", Core.WeatherSystem.Drizzle, 19), ("night-rain", Core.WeatherSystem.Rain, 23) };
            foreach (var k in kinds)
            {
                GameSession.Clock = day + k.hour * 60; var s = k.s; s.wet = s.rain > 0 ? 1 : 0; Core.WeatherSystem.Force = s; yield return Secs(1.2f);
                float t0 = Time.realtimeSinceStartup; int n = Time.frameCount; yield return Secs(2); Say($"  {k.name}: {(Time.frameCount - n) / (Time.realtimeSinceStartup - t0):0} fps"); yield return Picture("weather-" + k.name);
            }
            Core.WeatherSystem.Force = null; int wet = 0, dry = 0; for (int h = 0; h < 24 * 60; h++) { if (Core.WeatherSystem.At(h * 60).rain > 0.1f) wet++; else dry++; } Say($"  over 60 days it rains {100f * wet / (wet + dry):0}% of the time");
            Check("weather comes and goes", wet > 30 && dry > 300);
        }

        /// <summary>Pictures of the street furniture on the game's own streets (shelters, bollards) and the office entrance on Kingsway.</summary>
        IEnumerator Fittings()
        {
            hud.CloseAll(); var d = ctx.town.Plan; GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60;
            foreach (var kind in new[] { "busstop", "bollard", "bollard_row", "bollard_dock" })
            {
                int n = 0;
                foreach (var f in ctx.areas.StreetFrames)
                {
                    if (n >= 2 || f.level.props == null) break; var p = f.level.props.FirstOrDefault(q => q.kind == kind); if (p == null) continue; n++;
                    var at = f.World(p.x, p.z); var along = (f.World(p.x + 1, p.z) - at).normalized; var across = (f.World(p.x, p.z + 1) - at).normalized;
                    var by = at + along * 1.6f + across * 0.5f; Stand(new Vector2(by.x, by.z), new Vector2(-along.x, -along.z)); yield return Settled(); Say($"  {kind} on {f.id}");
                    Shoot($"{kind}-{n}-{f.id}", at + along * 4.5f + across * 3.2f + Vector3.up * 1.7f, at + Vector3.up * 1f);
                }
                Say($"  {kind}: {n} pictured");
            }
            var office = d.plots.FirstOrDefault(q => q.no == 12 && d.streets[q.street].name == "Kingsway");
            if (office == null) { Say("  no 12 Kingsway"); yield break; }
            var front = (office.f0 + office.f1) / 2; float yaw = office.yaw * Mathf.Deg2Rad; var o = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)); var side = new Vector2(o.y, -o.x); Stand(front + o * 2 + side * 7, -o); yield return Settled();
            var w = new Vector3(front.x, 0, front.y); var ow = new Vector3(o.x, 0, o.y); Shoot("kingsway-12", w + ow * 13 + Vector3.up * 1.7f, w + Vector3.up * 3.5f, 60); Shoot("kingsway-12-door", w + ow * 4.5f + new Vector3(side.x, 0, side.y) * 1.5f + Vector3.up * 1.7f, w - ow * 2 + Vector3.up * 1.6f, 60);
        }

        IEnumerator Living(Pedestrians peds)
        {
            hud.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1);
            var d = ctx.town.Plan; GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 11 * 60;
            // ---- a shut front gate in a terrace: stops you, opens, lets you in, shuts
            int gate = -1; for (int i = 0; i < d.gates.Length && gate < 0; i++) if (d.gates[i].h <= 0 && d.gates[i].w < 1.4f && !TownGates.Open(d, i) && TownBuildings.Hash(i, 77) % 60 == 0) gate = i;
            var g = d.gates[gate]; var f = TownGates.Front(g) * -TownGates.Inward(d, g); Stand(g.p + f * 1.5f, -f); yield return Settled();
            Stand(g.p + f * 1.5f, -f); yield return Secs(0.3f);
            float Side() => Vector2.Dot(new Vector2(At.x, At.z) - g.p, f);
            Press(Key.W); yield return Secs(1.2f); Release(Key.W); yield return Secs(0.2f);
            Check("a shut gate stops you", Side() > 0.2f, $"{Side():0.00} m outside");
            Check("it offers to open", HudModel.Prompt.Contains("Gate") && HudModel.Prompt.Contains("Open it"), HudModel.Prompt.Replace('\u0001', ' ')); yield return Picture("gate-shut");
            yield return Tap(Key.E); yield return Secs(1.4f); float t1 = Time.realtimeSinceStartup + 2; Check("E opens it", TownGates.Open(d, gate)); yield return Picture("gate-open");
            Press(Key.W); while (Side() > -0.55f && Time.realtimeSinceStartup < t1) yield return null; Release(Key.W); yield return Secs(0.2f); Check("and you can walk in", Side() < -0.25f, $"{Side():0.00}");
            yield return Tap(Key.E); yield return Secs(1.4f); Check("E shuts it behind you", !TownGates.Open(d, gate), HudModel.Prompt.Replace('\u0001', ' '));
            yield return Tap(Key.E); yield return Secs(1.4f); Press(Key.S); yield return Secs(1.4f); Release(Key.S); Check("and you can get out again", Side() > 0.2f || !P.IsFree, $"{Side():0.00}");
            // ---- somebody's front door
            int home = Array.FindIndex(d.plots, p => d.profs[p.prof] == "terrace" && p.no > 0); var q = d.plots[home]; var turn = Quaternion.Euler(0, q.yaw, 0); var door = TownNumbers.Places()[d.models[q.model]][0]; var w = new Vector3(q.house.x, 0, q.house.y) + turn * new Vector3(door.doorX, 0, door.at.z + 0.75f); var into = turn * Vector3.back;
            Stand(new Vector2(w.x, w.z), new Vector2(into.x, into.z)); yield return Settled(); Check("a front door can be knocked at", HudModel.Prompt.Contains("Knock"), HudModel.Prompt.Replace('\u0001', ' ')); yield return Tap(Key.E); yield return Secs(0.3f); yield return Picture("door-knock");
            // ---- a bus stop: people wait, a bus pulls in, they get on
            float Busy(TownData.Stop s) => d.plots.Count(p => d.profs[p.prof] is "shops" or "highstreet" && (p.house - s.p).sqrMagnitude < 90 * 90); var stop = d.stops.OrderByDescending(Busy).First(); var r = BusStops.ToRoad(d, stop); var travel = new Vector2(-r.y, r.x);
            Stand(stop.p - travel * 62 - r * 1.2f, travel); yield return Settled(); yield return Secs(5); Say($"  places to queue in reach {peds.QueuePlaces}");
            var line = peds.civilians.Where(c => c.brain.spot?.kind == "queue").Select(c => c.at).ToList(); Say("  waiting after a few seconds: " + line.Count);
            if (line.Count > 0) { var see = line[0]; Shoot("stop-queue", see - new Vector3(travel.x, 0, travel.y) * 5 + new Vector3(r.x, 0, r.y) * 3 + Vector3.up * 1.7f, see + Vector3.up); }
            if (line.Count > 0) { var w2 = new Vector2(line[0].x, line[0].z); stop = d.stops.OrderBy(x => (x.p - w2).sqrMagnitude).First(); r = BusStops.ToRoad(d, stop); travel = new Vector2(-r.y, r.x); }
            Stand(stop.p - travel * 6.5f - r * 1.3f, travel); yield return Secs(2); yield return Picture("stop-arrive");
            // Send a bus along to it now, not whenever one next happens by.
            bool Send()
            {
                var t = Traffic.TrafficSystem.Now?.Sim; if (t == null) return false;
                foreach (var l in t.net.lanes) foreach (var b in l.stops) { var q2 = l.at[Mathf.Clamp(Mathf.RoundToInt(b.s / l.step), 0, l.n - 1)]; if ((new Vector2(q2.x, q2.z) - stop.p).sqrMagnitude < 49) return t.Spawn(l.id, Mathf.Max(9, b.s - 40), -1, true) is { bus: true }; }
                return false;
            }
            bool sent = false; float again = 0;
            int most = 0, browse = 0, shop = 0; float end = Time.realtimeSinceStartup + 40; bool shot = false; int on = peds.Boarded, off = peds.Alighted, buses = 0, moved = 0, sideways = 0;
            while (Time.realtimeSinceStartup < end)
            {
                if (!sent && peds.civilians.Any(c => c.brain.spot?.kind == "queue" && (c.at - new Vector3(stop.p.x, 0, stop.p.y)).sqrMagnitude < 36) && Time.realtimeSinceStartup > again) { again = Time.realtimeSinceStartup + 1; sent = Send(); }
                var sim = Traffic.TrafficSystem.Now?.Sim; int waiting = 0, looking = 0;
                foreach (var c in peds.civilians)
                {
                    if (c.brain.spot?.kind == "queue") waiting++; if (c.brain.pose == "browse") looking++; if (c.brain.goal != null) shop++;
                    var v = c.at - c.prevAt; v.y = 0; if (v.sqrMagnitude > 2.5e-4f) { moved++; if (Vector3.Dot(v.normalized, new Vector3(c.f.fwd.x, 0, c.f.fwd.z)) < 0.6f) sideways++; }
                }
                most = Mathf.Max(most, waiting); browse = Mathf.Max(browse, looking);
                if (sim != null) for (int i = 0; i < sim.count; i++) { var c = sim.cars[i]; if (c.bus && c.dwell > 0.5f) { buses++; if (!shot && (c.front - At).magnitude < 60) { shot = true; yield return Picture("stop-bus"); } } }
                yield return Secs(0.1f);
            }
            yield return Picture("stop-later");
            Check("people wait for the bus", most > 0, most + " at once"); Say($"  window shoppers at once {browse}, seen heading into shops {shop > 0}; got on {peds.Boarded - on}, got off {peds.Alighted - off}, tenths of a second with a bus in {buses}, people about {peds.civilians.Count}");
            if (sent) Check("the bus stops and they get on", peds.Boarded > on, $"on {peds.Boarded - on}, off {peds.Alighted - off}"); else Say("  no bus could be sent");
            Check("nobody walks sideways", moved == 0 || sideways < moved * 0.03f, $"{sideways} of {moved}");
            // ---- a park: people on its paths and benches
            var benches = d.items.Where(x => (d.names[x.m] is "v61xpxen" or "zgd1clbw") && d.paths.Any(k => { for (int i = 1; i < k.pts.Length; i++) if (TownData.SegDist(x.p, k.pts[i - 1], k.pts[i], out _) < 3) return true; return false; })).ToList(); Say($"  {d.paths.Length} paths, {benches.Count} benches beside them");
            var bench = benches.OrderByDescending(x => benches.Count(y => (y.p - x.p).sqrMagnitude < 60 * 60)).First(); var face = Quaternion.Euler(0, bench.yaw, 0) * Vector3.forward; var fw = new Vector2(face.x, face.z);
            Stand(bench.p + fw * 30, -fw); yield return Settled(); int onPath = 0, sat = 0; Vector3 seat = default, seatLook = default; float until = Time.realtimeSinceStartup + 90, least = until - 65;
            bool OnPath(Vector3 a) { var v = new Vector2(a.x, a.z); foreach (var k in d.paths) for (int i = 1; i < k.pts.Length; i++) if (TownData.SegDist(v, k.pts[i - 1], k.pts[i], out _) < 1.6f) return true; return false; }
            // The picture is of somebody properly sat down, taken while they are: "sitting" also counts whoever is just getting up.
            Ped held2 = null; bool shotSeat = false;
            while (Time.realtimeSinceStartup < (shotSeat ? least : until))
            {
                onPath = Mathf.Max(onPath, peds.civilians.Count(c => OnPath(c.at))); var s = peds.civilians.Where(c => c.brain.pose == "sit").ToList(); sat = Mathf.Max(sat, s.Count);
                if (!shotSeat && held2 != null && s.Contains(held2))
                {
                    shotSeat = true; seat = held2.at; seatLook = new Vector3(held2.f.fwd.x, 0, held2.f.fwd.z); var beside = Vector3.Cross(Vector3.up, seatLook);
                    Stand(new Vector2(seat.x, seat.z) + new Vector2(seatLook.x, seatLook.z) * 7, new Vector2(-seatLook.x, -seatLook.z)); yield return Secs(0.7f); if (held2.brain.pose != "sit") { shotSeat = false; held2 = null; continue; } seat = held2.at;
                    Shoot("park-bench", seat + seatLook * 2.6f + beside * 1.4f + Vector3.up * 1.4f, seat + Vector3.up * 0.6f); Shoot("park-bench-side", seat + beside * 2.8f + seatLook * 0.3f + Vector3.up * 0.8f, seat + Vector3.up * 0.55f);
                }
                held2 = s.Count > 0 ? s[0] : null; yield return Secs(0.7f);
            }
            yield return Picture("park");
            Check("people walk in the park", onPath > 0, onPath + " at once"); Check("and sit on the benches", sat > 0, sat + " at once");
            // ---- things you can put your hand to
            foreach (var (id, word) in new[] { ("8xtsc6yc", "Litter bin"), ("postbox", "Postbox"), ("dkktgfjd", "Garage"), ("bin.trade", "Trade bin") })
            {
                bool seen = false; foreach (var x in d.items.Where(x => d.names[x.m] == id).Take(4)) { var z = Quaternion.Euler(0, x.yaw, 0) * Vector3.forward; var zz = new Vector2(z.x, z.z); Stand(x.p + zz * (id == "dkktgfjd" ? 2.2f : 1.05f), -zz); yield return Settled(); if (seen = HudModel.Prompt.Contains(word)) break; }
                Check(word + " can be used", seen, HudModel.Prompt.Replace('\u0001', ' '));
            }
        }
    }
}
#endif
