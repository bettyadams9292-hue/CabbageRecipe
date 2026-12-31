using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HardGraft.Game.World;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Profiling;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// The soak test: from the start, through all 24 districts of Resources/World/brack.json and back, twice. The first lap
    /// goes there along the ground, faster than any car; the second jumps, as fast travel does. At every district it waits for
    /// the streets, takes a picture (first lap) and writes down memory, drawing and cells. The file is written again after
    /// every stop, so if the game falls over the last line says where, and what was loaded.
    /// </summary>
    public sealed partial class PerfProbe
    {
        const float TourSpeed = 60f, TourWait = 15f, TourMeasure = 1.5f;
        sealed class TourStop { public string name, road; public Vector3 at, along; public float off; }

        /// <summary>The districts as places to stand: the nearest point on a proper road of the town as it is now, in an order that's a short way round from the start.</summary>
        List<TourStop> TourStops(Vector3 from)
        {
            var stops = new List<TourStop>();
            var text = Resources.Load<TextAsset>("World/brack"); if (text == null) return stops;
            var plan = TownPlan.TownData.Load(); var root = JObject.Parse(text.text);
            foreach (var d in (JArray)root["districts"])
            {
                var who = TownPlan.DistrictIdentity.Find((string)d["name"]); Vector2 mark = who != null ? who.at : default;   // its landmark, on the town as it is (the list's own places are the old map's)
                var want = who != null ? new Vector3(mark.x, 0, mark.y) : BrackWorld.ToWorld((float)d["at"][0], (float)d["at"][1]); var p = new Vector2(want.x, want.z);
                var s = new TourStop { name = (string)d["name"], at = want, along = Vector3.right }; float best = float.PositiveInfinity;
                if (plan != null) foreach (var street in plan.streets)
                {
                    if (street.cls == TownPlan.TownData.Cls.BackLane || street.cls == TownPlan.TownData.Cls.Footpath) continue;
                    for (int i = 1; i < street.pts.Length; i++)
                    {
                        Vector2 a = street.pts[i - 1], v = street.pts[i] - a; float l = v.sqrMagnitude; if (l < 0.01f) continue;
                        var q = a + v * Mathf.Clamp01(Vector2.Dot(p - a, v) / l); float r = (q - p).magnitude; if (r >= best) continue;
                        best = r; s.at = new Vector3(q.x, 0, q.y); s.along = new Vector3(v.x, 0, v.y).normalized; s.road = street.name;
                    }
                }
                s.off = float.IsInfinity(best) ? 0 : best;
                // Back along the street, the landmark a little ahead.
                if (who != null) { var to = want - s.at; if (Vector3.Dot(to, s.along) < 0) s.along = -s.along; s.at -= s.along * 14; var look = want - s.at; look.y = 0; if (look.sqrMagnitude > 1) s.along = look.normalized; }
                stops.Add(s);
            }
            // Nearest next, from the start.
            var way = new List<TourStop>(); var here = from; here.y = 0;
            while (stops.Count > 0)
            {
                int k = 0; for (int i = 1; i < stops.Count; i++) if ((stops[i].at - here).sqrMagnitude < (stops[k].at - here).sqrMagnitude) k = i;
                way.Add(stops[k]); here = stops[k].at; stops.RemoveAt(k);
            }
            return way;
        }

        static string FileName(string s) { var b = new StringBuilder(); foreach (char c in s.ToLowerInvariant()) if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9') b.Append(c); else if (c == ' ' || c == '-') b.Append('-'); return b.ToString(); }

        /// <summary>The player here, and the camera behind and above looking along the street, as in play.</summary>
        void TourStand(Vector3 at, Vector3 along, bool jumped)
        {
            at.y = Land.At(at); stood = at; Hold(); if (jumped && world.Player != null) world.Player.prevPos = world.Player.pos;
            var eye = at - along * 3f; eye.y = Mathf.Max(Land.At(eye), at.y) + 2.2f;
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(along) * Quaternion.Euler(4, 0, 0));
        }

        double GaugeMax(string key) { foreach (var g in gauges) if (g.key == key) return Math.Round(g.max); return 0; }

        /// <summary>What's held now, asked directly rather than from the averages.</summary>
        JObject TourMemory()
        {
            var s = WorldStreaming.Instance != null ? WorldStreaming.Instance.Streamer : null;
            return new JObject
            {
                ["allocatedMB"] = Profiler.GetTotalAllocatedMemoryLong() >> 20, ["reservedMB"] = Profiler.GetTotalReservedMemoryLong() >> 20, ["graphicsMB"] = Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20,
                ["managedMB"] = Profiler.GetMonoUsedSizeLong() >> 20, ["cellsBuilt"] = s != null ? s.Built : 0, ["cellsWaiting"] = s != null ? s.Waiting : 0, ["cellsLetGo"] = s != null ? s.LetGo : 0,
                ["budgetLevel"] = WorldStreaming.Instance != null && WorldStreaming.Instance.Memory != null ? WorldStreaming.Instance.Memory.Level : 0,
            };
        }

        /// <summary>What's in the camera's view, by who put it there: things, separate draws for one pass, and triangles at full detail. Says where the draw calls come from.</summary>
        static bool IsHolder(Transform t) => t.name == "World cells" || t.name == "Streets";
        JArray TourSources()
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam); var by = new Dictionary<string, (int things, int draws, long tris)>(); var way = new List<Transform>();
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || !r.isVisible || !GeometryUtility.TestPlanesAABB(planes, r.bounds) || !r.TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null) continue;
                way.Clear(); for (var t = r.transform; t != null; t = t.parent) way.Add(t);
                string from = way[way.Count - 1].name; int k = way.FindIndex(IsHolder);
                if (k > 0 && way[k].name == "World cells") { from = way[k - 1].name; int cut = from.LastIndexOf(' '); if (cut > 0 && from.IndexOf(',', cut) > 0) from = from.Substring(0, cut); }
                else if (k > 0) from = "streets: " + way[Mathf.Max(0, k - 4)].name;
                var m = f.sharedMesh; int parts = r.isPartOfStaticBatch ? 1 : m.subMeshCount; long tris = 0; if (!r.isPartOfStaticBatch) for (int i = 0; i < parts; i++) tris += (m.lodCount > 1 ? (long)m.GetLod(i, 0).indexCount : (long)m.GetIndexCount(i)) / 3;
                by.TryGetValue(from, out var o); by[from] = (o.things + 1, o.draws + parts, o.tris + tris);
            }
            var list = new List<KeyValuePair<string, (int things, int draws, long tris)>>(by); list.Sort((a, b) => b.Value.draws.CompareTo(a.Value.draws));
            var top = new JArray(); for (int i = 0; i < Mathf.Min(14, list.Count); i++) top.Add($"{list[i].Value.draws} draws, {list[i].Value.things} things, {list[i].Value.tris / 1000}k tris: {list[i].Key}");
            return top;
        }

        IEnumerator TourMap(JObject results, string pics)
        {
            var file = (string)order["out"]; var home = stood;
            if (!Stand("estate", -6, 1.7f, 0, 2)) Debug.LogWarning("[probe] no estate to start the tour from"); else home = stood;
            var stops = TourStops(home); var homeStop = new TourStop { name = "back at the start", at = home, along = Vector3.right, road = "estate" };
            if (town.StreetPoint("estate", -6, 5, out _, out var east)) homeStop.along = east * Vector3.forward;
            var o = new JObject { ["districts"] = stops.Count, ["finished"] = false }; results["mapTour"] = o; var rows = new JArray(); o["stops"] = rows;
            void Save() { Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))); File.WriteAllText(file, results.ToString()); }
            if (stops.Count == 0) { o["missing"] = "no districts in Resources/World/brack"; yield break; }
            GC.Collect(); double peakAllocated = 0, peakGraphics = 0, peakSystem = 0; long firstHome = 0;

            IEnumerator Visit(TourStop s, string how, string picture)
            {
                float from = Time.realtimeSinceStartup; int calm = 0; bool ready = false;
                while (Time.realtimeSinceStartup - from < TourWait)
                {
                    TourStand(s.at, s.along, false); yield return null;
                    var w = WorldStreaming.Instance; bool waiting = w != null && w.Streamer != null && w.Streamer.Waiting > 0;
                    calm = waiting || Time.unscaledDeltaTime > 0.1f ? 0 : calm + 1; if (calm >= 30) { ready = true; break; }
                }
                double took = Time.realtimeSinceStartup - from;
                if (picture != null && !string.IsNullOrEmpty(pics)) { yield return new WaitForEndOfFrame(); Shot(Path.Combine(pics, picture + ".png")); for (int f = 0; f < 4; f++) { TourStand(s.at, s.along, false); yield return null; } }
                Clear(); float until = Time.realtimeSinceStartup + TourMeasure;
                while (Time.realtimeSinceStartup < until) { TourStand(s.at, s.along, false); yield return null; Sample(); }
                var r = Result(s.name); var row = new JObject { ["name"] = s.name, ["how"] = how, ["road"] = s.road, ["x"] = Math.Round(s.at.x), ["z"] = Math.Round(s.at.z), ["metresFromItsPlaceOnTheOldMap"] = Math.Round(s.off), ["clock"] = DateTime.Now.ToString("HH:mm:ss"), ["allBuilt"] = ready, ["secondsToBuild"] = Math.Round(took, 1), ["memory"] = TourMemory() };
                foreach (var key in new[] { "fps", "msMedian", "msP95", "msWorst", "mainMs", "renderMs", "gpuMs", "drawCalls", "setPass", "trisK", "shadowCasters", "memMB", "gfxMB", "systemMB", "textureMB", "meshMB", "gameObjects" }) row[key] = r[key];
                if (picture != null) row["inView"] = TourSources(); row["errorsSoFar"] = errors; rows.Add(row); Peak(); o["peakAllocatedMB"] = peakAllocated; o["peakGraphicsMB"] = peakGraphics; o["peakSystemMB"] = peakSystem; Save();
            }
            void Peak()
            {
                peakAllocated = Math.Max(peakAllocated, Math.Max(GaugeMax("memMB"), Profiler.GetTotalAllocatedMemoryLong() >> 20));
                peakGraphics = Math.Max(peakGraphics, Math.Max(GaugeMax("gfxMB"), Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20)); peakSystem = Math.Max(peakSystem, GaugeMax("systemMB"));
            }
            IEnumerator Go(Vector3 a, Vector3 b)
            {
                b.y = a.y = 0; float length = (b - a).magnitude; if (length < 1) yield break; var along = (b - a) / length; float done = 0, last = Time.realtimeSinceStartup; int behind = 0, bare = 0; Clear();
                while (done < length)
                {
                    float now = Time.realtimeSinceStartup; done = Mathf.Min(length, done + Mathf.Min(now - last, 0.25f) * TourSpeed); last = now;
                    TourStand(a + along * done, along, false); yield return null; Sample();
                    var w = WorldStreaming.Instance; if (w != null && w.Streamer != null && !w.Streamer.Ready(stood, 40)) { behind++; if (!w.Streamer.Ready(stood, 40, CellStreamer.Shell)) bare++; }
                }
                Peak(); var r = Result("on the way"); var row = new JObject { ["name"] = "on the way", ["metres"] = Math.Round(length), ["framesWithAnythingMissingWithin40m"] = behind, ["framesWithGroundMissingWithin40m"] = bare, ["peakMemMB"] = GaugeMax("memMB"), ["peakGfxMB"] = GaugeMax("gfxMB"), ["memory"] = TourMemory() };
                foreach (var key in new[] { "frames", "fps", "msP95", "msP99", "msWorst", "over33ms", "over100ms", "drawCalls", "trisK" }) row[key] = r[key]; rows.Add(row); Save();
            }

            yield return Visit(homeStop, "start", null); firstHome = Profiler.GetTotalAllocatedMemoryLong() >> 20;
            for (int lap = 1; lap <= 2; lap++)
            {
                var at = home; bool drive = lap == 1;
                foreach (var s in stops)
                {
                    if (drive) yield return Go(at, s.at); else TourStand(s.at, s.along, true);
                    yield return Visit(s, drive ? "lap 1, along the ground" : "lap 2, by fast travel", drive ? FileName(s.name) : null); at = s.at;
                }
                if (drive) yield return Go(at, home); else TourStand(home, homeStop.along, true);
                yield return Visit(homeStop, "end of lap " + lap, null); o["homeAfterLap" + lap + "MB"] = Profiler.GetTotalAllocatedMemoryLong() >> 20;
            }
            o["homeAtFirstMB"] = firstHome; o["finished"] = true; Save();
        }
    }
}
