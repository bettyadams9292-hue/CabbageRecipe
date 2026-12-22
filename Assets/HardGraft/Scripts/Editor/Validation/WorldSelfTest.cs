using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using HardGraft.Game.World;
using Unity.Profiling;
using UnityEngine;

namespace HardGraft.EditorTools.Validation
{
    /// <summary>Checks of the shared world code that need neither the town nor play mode. Each returns what's wrong (null: nothing) and notes what it measured.</summary>
    public static class WorldSelfTest
    {
        /// <summary>The field against a plain list, through 200 rounds of moving, leaving and coming back.</summary>
        public static string MoverFieldTest(out string note)
        {
            note = "";
            var field = new MoverField(16);
            var truth = new Dictionary<int, Mover>();
            var rng = new System.Random(7);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var got = new Mover[24];
            var want = new List<Mover>();
            for (int round = 0; round < 200; round++)
            {
                for (int k = 0; k < 60; k++)
                {
                    int id = rng.Next(1, 700);
                    if (rng.Next(5) == 0) { field.Remove(id); truth.Remove(id); continue; }
                    var m = new Mover { id = id, kind = MoverKind.Person, at = new Vector3(R(-300, 300), R(0, 3), R(-300, 300)), radius = 0.3f };
                    field.Report(m); truth[id] = m;
                }
                if (field.Count != truth.Count) return $"holds {field.Count}, should be {truth.Count}";
                foreach (float r in new[] { 0f, 3f, 17f, 60f, 5000f })
                {
                    var at = new Vector3(R(-300, 300), 0, R(-300, 300));
                    want.Clear();
                    foreach (var m in truth.Values) if (D(m, at) <= r * r) want.Add(m);
                    want.Sort((a, b) => { int c = D(a, at).CompareTo(D(b, at)); return c != 0 ? c : a.id.CompareTo(b.id); });
                    int n = field.Near(at, r, got);
                    if (n != Mathf.Min(want.Count, got.Length)) return $"radius {r}: found {n}, should be {want.Count}";
                    for (int i = 0; i < n; i++) if (got[i].id != want[i].id) return $"radius {r}: number {i} is {got[i].id}, should be {want[i].id}";
                }
            }
            // The town's worst case: 300 movers, each reporting and asking once a frame. And no garbage.
            var town = new MoverField();
            var ms = new Mover[300];
            for (int i = 0; i < ms.Length; i++) { ms[i] = new Mover { id = i + 1, at = new Vector3(R(-150, 150), 0, R(-150, 150)), velocity = new Vector3(R(-2, 2), 0, R(-2, 2)) }; town.Report(ms[i]); }
            for (int i = 0; i < 100; i++) { town.Report(ms[i]); town.Near(ms[i].at, 12, got); }
            // The counter sees every thread, and the editor's others allocate when they like: the field's own garbage would
            // be in every round, so the least of ten rounds is its.
            var w = new Stopwatch();
            double each = double.MaxValue;
            long garbage = long.MaxValue, most = 0;
            for (int round = 0; round < 10; round++)
            {
                using var gc = new Garbage();
                long from = gc.Bytes;
                w.Restart();
                for (int f = 0; f < 100; f++)
                    for (int i = 0; i < ms.Length; i++) { ms[i].at += ms[i].velocity * 0.016f; town.Report(ms[i]); town.Near(ms[i].at, 12, got); }
                each = Math.Min(each, w.Elapsed.TotalMilliseconds / 100);
                long made = gc.Bytes - from;
                garbage = Math.Min(garbage, made);
                most = Math.Max(most, made);
            }
            note = $"300 movers report and ask: {each:0.000} ms a frame, {garbage} bytes of garbage in 100 frames (least of ten rounds; other threads made up to {most})";
            return garbage > 0 ? "makes garbage: " + garbage + " bytes" : null;
        }

        /// <summary>Managed memory allocated since it was made (Unity's own counter: Mono's GC.GetAllocatedBytesForCurrentThread always says 0).</summary>
        sealed class Garbage : IDisposable
        {
            ProfilerRecorder r = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            readonly long from;
            public Garbage() => from = r.CurrentValue;
            public long Bytes => r.Valid ? r.CurrentValue - from : throw new InvalidOperationException("no garbage counter");
            public void Dispose() => r.Dispose();
        }

        /// <summary>Does the garbage counter work? The other tests' zeros mean nothing if it doesn't.</summary>
        public static string GarbageCounterTest(out string note)
        {
            using var gc = new Garbage();
            var some = new byte[100000];
            note = $"sees {gc.Bytes} bytes for {some.Length}";
            return gc.Bytes < some.Length ? "the garbage counter doesn't work here" : null;
        }

        static float D(in Mover m, Vector3 at) { float x = m.at.x - at.x, z = m.at.z - at.z; return x * x + z * z; }

        sealed class TestLayer : IWorldLayer
        {
            public string Name { get; set; }
            public int Order { get; set; }
            public float Radius { get; set; }
            public int pieces = 4, fail = int.MinValue;
            public double pieceMs;
            public readonly HashSet<RectInt> live = new HashSet<RectInt>();
            public TestLayer under;
            public string wrong;
            public readonly List<RectInt> order = new List<RectInt>();
            public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
            {
                if (!live.Add(cell)) wrong = $"{Name} built {cell} twice without an unload";
                if (parent.childCount != 0) wrong = $"{Name} was given a parent with things in it";
                if (under != null && !under.live.Contains(cell)) wrong = $"{Name} started {cell} before {under.Name}";
                order.Add(cell);
                if (cell.xMin == fail) throw new InvalidOperationException("on purpose (streamer self test)");
                for (int i = 0; i < pieces; i++)
                {
                    var w = Stopwatch.StartNew();
                    while (w.Elapsed.TotalMilliseconds < pieceMs) { }
                    var go = new GameObject("piece " + i);
                    go.hideFlags = HideFlags.DontSave;
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = area.center + new Vector3(Cells.Seed(cell, (uint)i) % 64, 0, 0);
                    yield return i == 1 ? Inner() : null;
                }
            }
            static IEnumerator Inner() { yield return null; yield return CellStreamer.NextFrame; }
            public void Unload(RectInt cell) { if (!live.Remove(cell)) wrong = $"{Name} unloaded {cell}, which it never built"; }
        }

        public static string StreamerTest(out string note)
        {
            note = "";
            var root = new GameObject("streamer test") { hideFlags = HideFlags.DontSave };
            try
            {
                // Once round first, so compiling the code isn't timed.
                var first = new CellStreamer(new IWorldLayer[] { new TestLayer { Name = "first", Radius = 100 } }, root.transform);
                for (int i = 0; i < 300; i++) first.Step(new Vector3(i, 0, 0), Vector3.right, 2);
                first.Clear();
                var ground = new TestLayer { Name = "ground", Order = 0, Radius = 200 };
                var houses = new TestLayer { Name = "houses", Order = 10, Radius = 150, under = ground, pieceMs = 0.3 };
                var s = new CellStreamer(new IWorldLayer[] { houses, ground }, root.transform);
                if (s.Layers[0] != ground) return "layers aren't in order";
                // Standing still looking north: budget kept, near before far, ahead before behind.
                double worst = 0; int frames = 0;
                while (!s.Ready(Vector3.zero, 1000) && frames < 5000) { s.Step(Vector3.zero, Vector3.forward, 2); worst = Math.Max(worst, s.LastMs); frames++; }
                if (s.Waiting > 0) return "never finished";
                if (!s.Ready(Vector3.zero, 1000)) return "finished, but not ready";
                int ahead = 0, behind = 0;
                for (int i = 0; i < houses.order.Count; i++) { if (houses.order[i].yMin >= 64) ahead += i; if (houses.order[i].yMax <= -64) behind += i; }
                if (ahead >= behind) return "what's behind was built before what's ahead";
                if (Cells.Distance(houses.order[0], Vector3.zero) > 0) return "didn't start where the player is";
                int cells = s.Built;
                // Idle: nothing allocated.
                long g;
                using (var gc = new Garbage())
                {
                for (int i = 0; i < 200; i++) s.Step(new Vector3(i * 0.02f, 0, 0), Vector3.forward, 2);
                    g = gc.Bytes;
                }
                if (g > 0) return $"idle makes garbage: {g} bytes in 200 frames";
                // Walking to and fro over a cell line mustn't load and unload.
                int unloads = s.Stats[0].unloaded + s.Stats[1].unloaded;
                for (int i = 0; i < 400; i++) s.Step(new Vector3(Mathf.PingPong(i, 40) - 20, 0, 0), Vector3.forward, 2);
                if (s.Stats[0].unloaded + s.Stats[1].unloaded != unloads) return "pacing over a cell line unloads cells";
                // A long run with sharp turns, faster than it can build, then a jump away and back.
                var at = Vector3.zero; var rng = new System.Random(3); var dir = Vector3.right;
                for (int i = 0; i < 3000; i++)
                {
                    if (i % 200 == 0) dir = Quaternion.Euler(0, rng.Next(360), 0) * Vector3.forward;
                    if (i == 1500) at += new Vector3(900, 0, 0);
                    if (i == 1520) at -= new Vector3(900, 0, 0);
                    at += dir * 0.8f;
                    s.Step(at, dir, 1);
                }
                for (int i = 0; i < 5000 && !(s.Waiting == 0); i++) s.Step(at, dir, 2);
                for (int i = 0; i < 5000; i++) s.Step(at, dir, 0.1);
                if (ground.wrong != null || houses.wrong != null) return ground.wrong ?? houses.wrong;
                if (s.Built != ground.live.Count + houses.live.Count) return $"thinks {s.Built} cells are built, the layers have {ground.live.Count + houses.live.Count}";
                foreach (var l in new[] { ground, houses })
                    foreach (var c in l.live) if (Cells.Distance(c, at) > l.Radius + CellStreamer.Hysteresis + 8) return $"{l.Name} kept {c}, {Cells.Distance(c, at):0} m away";
                // The same cell, walked up to or built at once, is the same.
                var here = Cells.At(at);
                uint a = CellDigest.Of(s.RootOf(houses, here));
                s.Clear();
                if (ground.live.Count + houses.live.Count != 0) return "Clear left cells behind";
                s.Finish(at);
                if (CellDigest.Of(s.RootOf(houses, here)) != a) return "the same cell came out differently";
                s.Clear();
                note = $"{cells} cells in {frames} frames at 2 ms (longest {worst:0.0} ms), no garbage when idle, 3,000 frames of running about, one jump of 900 m";
                return worst > 6 ? $"over budget: {worst:0.0} ms in a frame" : null;
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
