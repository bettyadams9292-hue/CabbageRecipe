using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HardGraft.Game.World
{
    /// <summary>
    /// The world's squares. A cell is <see cref="Size"/> metres each way and is named by its place in metres: RectInt(west,
    /// south, Size, Size). Something belongs to the one cell that <see cref="Owns"/> its anchor point, however far it
    /// overhangs: Bounds.Contains counts shared edges twice, so don't use the bounds for that.
    /// </summary>
    public static class Cells
    {
        public const int Size = 64;
        public static RectInt At(Vector3 p) => new RectInt(Mathf.FloorToInt(p.x / Size) * Size, Mathf.FloorToInt(p.z / Size) * Size, Size, Size);
        public static bool Owns(RectInt cell, Vector3 p) => p.x >= cell.xMin && p.x < cell.xMax && p.z >= cell.yMin && p.z < cell.yMax;
        /// <summary>The cell's ground square, 100 m tall.</summary>
        public static Bounds Area(RectInt cell) => new Bounds(new Vector3(cell.xMin + cell.width * 0.5f, 40, cell.yMin + cell.height * 0.5f), new Vector3(cell.width, 100, cell.height));
        /// <summary>Metres on the ground from a point to the nearest part of the cell (0 inside it).</summary>
        public static float Distance(RectInt cell, Vector3 p)
        {
            float dx = Mathf.Max(0, Mathf.Max(cell.xMin - p.x, p.x - cell.xMax)), dz = Mathf.Max(0, Mathf.Max(cell.yMin - p.z, p.z - cell.yMax));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        /// <summary>A cell's seed: the map's version, the cell and what it's for, and nothing else.</summary>
        public static uint Seed(RectInt cell, uint salt = 0)
        {
            uint h = 2166136261u;
            h = (h ^ (uint)(Town.Map != null ? Town.Map.Version : 0)) * 16777619u;
            h = (h ^ (uint)cell.xMin) * 16777619u;
            h = (h ^ (uint)cell.yMin) * 16777619u;
            h = (h ^ salt) * 16777619u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return h;
        }
    }

    /// <summary>
    /// Builds and lets go of <see cref="IWorldLayer"/> cells round a point, a little each frame.
    /// <list type="bullet">
    /// <item>A layer's cells are wanted within its Radius; they go when they're <see cref="Hysteresis"/> further off.</item>
    /// <item>Nearest first, what you're looking at before what's behind you; in any one cell, lower Orders finish
    /// before higher ones start (so streetscape may rely on the ground and buildings of its own cell, but not of the
    /// next cell).</item>
    /// <item>A layer yields null between small pieces of work, <see cref="NextFrame"/> to wait for the next frame, or
    /// another IEnumerator to run it. Aim for pieces under 0.5 ms: the budget can only stop between them.</item>
    /// <item>Leaving: the layer's Unload is called first (take back anything you pool), then whatever is still under
    /// the cell's parent is destroyed, a few objects a frame, and the empty parent is used again.</item>
    /// </list>
    /// No frame or clock ever reaches a layer, so a cell comes out the same whichever way you walked up to it.
    /// </summary>
    public sealed class CellStreamer
    {
        /// <summary>Yield this to carry on next frame.</summary>
        public static readonly object NextFrame = new object();
        public const float Hysteresis = 48f;
        const float Rescan = 8f;

        enum State : byte { Wanted, Building, Built }
        sealed class Job
        {
            public long key;
            public int layer;
            public RectInt cell;
            public State state;
            public Transform root;
            public bool failed;
            /// <summary>How many of its things are on the land already.</summary>
            public int draped;
        }
        /// <summary>How a layer is doing: read by the validator and the performance report.</summary>
        public sealed class LayerStats { public string name; public int built, unloaded, failed; public double totalMs, worstStepMs; public RectInt worstCell; }

        readonly List<IWorldLayer> layers = new List<IWorldLayer>();
        readonly List<LayerStats> stats = new List<LayerStats>();
        readonly Dictionary<long, Job> jobs = new Dictionary<long, Job>();
        readonly List<Job> pending = new List<Job>(), leaving = new List<Job>();
        readonly Stack<Job> spareJobs = new Stack<Job>();
        readonly Stack<Transform> spareRoots = new Stack<Transform>();
        readonly List<Transform> dying = new List<Transform>();
        readonly Stack<IEnumerator> running = new Stack<IEnumerator>();
        readonly Stopwatch watch = new Stopwatch();
        readonly Transform parent;
        Transform bin;
        Job current;
        Vector3 scannedAt = new Vector3(float.NaN, 0, 0);

        public IReadOnlyList<IWorldLayer> Layers => layers;
        public IReadOnlyList<LayerStats> Stats => stats;
        /// <summary>Cells still to build.</summary>
        public int Waiting => pending.Count + (current != null ? 1 : 0);
        public int Built { get; private set; }
        /// <summary>Milliseconds the last Step took.</summary>
        public double LastMs { get; private set; }

        public CellStreamer(IEnumerable<IWorldLayer> from, Transform parent)
        {
            this.parent = parent;
            foreach (var l in from) layers.Add(l);
            layers.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Name, b.Name));
            foreach (var l in layers) stats.Add(new LayerStats { name = l.Name });
        }

        /// <summary>Every layer in the game: each class that is an IWorldLayer with a plain constructor (not a MonoBehaviour), like GameSystem.</summary>
        public static List<IWorldLayer> FindLayers()
        {
            var found = new List<IWorldLayer>();
            foreach (var t in typeof(IWorldLayer).Assembly.GetTypes())
            {
                if (t.IsAbstract || t.IsInterface || !typeof(IWorldLayer).IsAssignableFrom(t) || typeof(UnityEngine.Object).IsAssignableFrom(t)) continue;
                if (t.GetConstructor(Type.EmptyTypes) == null) continue;
                try { found.Add((IWorldLayer)Activator.CreateInstance(t)); } catch (Exception e) { Debug.LogException(e); }
            }
            return found;
        }

        static long Key(int layer, int x, int z) => ((long)layer << 48) | ((long)(x / Cells.Size + (1 << 20)) << 24) | (long)(z / Cells.Size + (1 << 20)) & 0xFFFFFF;

        /// <summary>
        /// A frame's work: up to <paramref name="budgetMs"/> of building round <paramref name="at"/>, looking along
        /// <paramref name="view"/> (zero: nowhere in particular). Allocates nothing when there's nothing to do.
        /// </summary>
        public void Step(Vector3 at, Vector3 view, double budgetMs)
        {
            watch.Restart();
            float mx = at.x - scannedAt.x, mz = at.z - scannedAt.z;
            if (!(mx * mx + mz * mz < Rescan * Rescan)) Scan(at);
            view.y = 0;
            view = view.sqrMagnitude > 1e-4f ? view.normalized : Vector3.zero;
            while (watch.Elapsed.TotalMilliseconds < budgetMs)
            {
                if (current == null && !Next(at, view)) break;
                if (!Advance()) break;
            }
            // Tidying up has its own small share, so a world that's still loading doesn't pile up what it has left.
            double tidyUntil = watch.Elapsed.TotalMilliseconds + Math.Max(0.25, budgetMs * 0.25);
            while ((leaving.Count > 0 || dying.Count > 0) && watch.Elapsed.TotalMilliseconds < tidyUntil) TidyOne();
            LastMs = watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Is everything within <paramref name="radius"/> of a point built (of what its layers want there)?</summary>
        public bool Ready(Vector3 at, float radius)
        {
            if (float.IsNaN(scannedAt.x)) return layers.Count == 0;
            if (current != null && Cells.Distance(current.cell, at) <= radius) return false;
            foreach (var j in pending) if (Cells.Distance(j.cell, at) <= radius) return false;
            return true;
        }

        /// <summary>Build everything wanted round a point before returning (starting the game, screenshots).</summary>
        public void Finish(Vector3 at, float within = float.PositiveInfinity)
        {
            Scan(at);
            while (leaving.Count > 0 || dying.Count > 0) TidyOne();
            int guard = 0;
            while (current != null || Next(at, Vector3.zero, within)) if (!Advance() && ++guard > 1000000) { Debug.LogError("[stream] a layer never finishes: " + layers[current.layer].Name); break; }
        }

        /// <summary>
        /// You've just turned up somewhere (travel, waking up, the start): build what's within <paramref name="within"/> of you
        /// before the next picture, or as much as <paramref name="ms"/> allows. The tidying up waits. Returns the time it took.
        /// </summary>
        public double Catch(Vector3 at, float within, double ms, float ground = 0)
        {
            watch.Restart();
            Scan(at);
            while (watch.Elapsed.TotalMilliseconds < ms)
            {
                // Something still building further off is finished first; there's only ever one.
                // The ground goes further out than what stands on it: a street of grass shows from a long way off.
                if (current == null && !Next(at, Vector3.zero, within) && !Next(at, Vector3.zero, ground, 0)) break;
                Advance();
            }
            return LastMs = watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Let go of everything (the map changed).</summary>
        public void Clear()
        {
            Abandon();
            foreach (var j in jobs.Values) if (j.state == State.Built) leaving.Add(j);
            pending.Clear();
            jobs.Clear();
            while (leaving.Count > 0 || dying.Count > 0) TidyOne();
            scannedAt.x = float.NaN;
        }

        /// <summary>The parent a built cell of a layer is under, or null.</summary>
        public Transform RootOf(IWorldLayer layer, RectInt cell) => jobs.TryGetValue(Key(layers.IndexOf(layer), cell.xMin, cell.yMin), out var j) && j.state == State.Built ? j.root : null;

        void Scan(Vector3 at)
        {
            scannedAt = at;
            for (int l = 0; l < layers.Count; l++)
            {
                float r = layers[l].Radius;
                var lo = Cells.At(at - new Vector3(r, 0, r)); var hi = Cells.At(at + new Vector3(r, 0, r));
                for (int x = lo.xMin; x <= hi.xMin; x += Cells.Size)
                    for (int z = lo.yMin; z <= hi.yMin; z += Cells.Size)
                    {
                        var cell = new RectInt(x, z, Cells.Size, Cells.Size);
                        if (Cells.Distance(cell, at) > r) continue;
                        long k = Key(l, x, z);
                        if (jobs.ContainsKey(k)) continue;
                        var j = spareJobs.Count > 0 ? spareJobs.Pop() : new Job();
                        j.key = k; j.layer = l; j.cell = cell; j.state = State.Wanted; j.root = null; j.failed = false;
                        jobs[k] = j;
                        pending.Add(j);
                    }
            }
            for (int i = pending.Count - 1; i >= 0; i--)
                if (Far(pending[i], at)) { var j = pending[i]; jobs.Remove(j.key); spareJobs.Push(j); pending[i] = pending[pending.Count - 1]; pending.RemoveAt(pending.Count - 1); }
            if (current != null && Far(current, at)) Abandon();
            int from = leaving.Count;
            foreach (var j in jobs.Values) if (j.state == State.Built && Far(j, at)) leaving.Add(j);
            for (int i = from; i < leaving.Count; i++) jobs.Remove(leaving[i].key);
        }

        bool Far(Job j, Vector3 at) => Cells.Distance(j.cell, at) > layers[j.layer].Radius + Hysteresis;

        bool Next(Vector3 at, Vector3 view, float within = float.PositiveInfinity, int upTo = int.MaxValue)
        {
            int best = -1;
            float bestCost = float.PositiveInfinity;
            for (int i = 0; i < pending.Count; i++)
            {
                var j = pending[i];
                float d = Cells.Distance(j.cell, at);
                if (d > within || layers[j.layer].Order > upTo) continue;
                float cost = d;
                if (d > Cells.Size)
                {
                    // Straight ahead as it is; behind you counts as nearly twice as far.
                    float dx = j.cell.xMin + Cells.Size * 0.5f - at.x, dz = j.cell.yMin + Cells.Size * 0.5f - at.z;
                    float facing = (dx * view.x + dz * view.z) / Mathf.Max(1f, Mathf.Sqrt(dx * dx + dz * dz));
                    if (view != Vector3.zero) cost *= 1.4f - 0.4f * facing;
                }
                cost += layers[j.layer].Order * 0.5f;
                if (cost > bestCost || (cost == bestCost && j.key > pending[best].key) || Blocked(j)) continue;
                bestCost = cost;
                best = i;
            }
            if (best < 0) return false;
            current = pending[best];
            pending[best] = pending[pending.Count - 1];
            pending.RemoveAt(pending.Count - 1);
            current.state = State.Building; current.draped = 0;
            current.root = Root(layers[current.layer].Name, current.cell);
            running.Clear();
            try { running.Push(layers[current.layer].Build(current.cell, Cells.Area(current.cell), current.root)); }
            catch (Exception e) { Fail(e); }
            return true;
        }

        /// <summary>Does a lower layer still have this cell to do, or has this layer still to let go of it from last time?</summary>
        bool Blocked(Job j)
        {
            for (int i = 0; i < leaving.Count; i++) if (leaving[i].key == j.key) return true;
            for (int l = 0; l < j.layer; l++)
                if (layers[l].Order < layers[j.layer].Order && jobs.TryGetValue(Key(l, j.cell.xMin, j.cell.yMin), out var o) && o.state != State.Built) return true;
            return false;
        }

        /// <summary>One piece of the current cell. False: it asked to wait for the next frame.</summary>
        bool Advance()
        {
            var s = stats[current.layer];
            double t0 = watch.IsRunning ? watch.Elapsed.TotalMilliseconds : 0;
            if (!watch.IsRunning) watch.Restart();
            bool goOn = true; var how = Land.For(layers[current.layer]); Land.now = how;
            try
            {
                if (running.Count > 0)
                {
                    var top = running.Peek();
                    if (top == null || !top.MoveNext()) running.Pop();
                    else if (top.Current is IEnumerator inner) running.Push(inner);
                    else if (ReferenceEquals(top.Current, NextFrame)) goOn = false;
                }
            }
            catch (Exception e) { Fail(e); }
            Land.now = Land.How.Flat; Land.Drape(current.root, ref current.draped, how);
            double ms = watch.Elapsed.TotalMilliseconds - t0;
            s.totalMs += ms;
            if (ms > s.worstStepMs) { s.worstStepMs = ms; s.worstCell = current.cell; }
            if (running.Count == 0)
            {
                current.state = State.Built;
                if (!current.failed) s.built++;
                Built++;
                current = null;
            }
            return goOn;
        }

        void Fail(Exception e)
        {
            // Its cell stays as far as it got, and isn't tried again until you come back to it.
            running.Clear();
            current.failed = true;
            stats[current.layer].failed++;
            Debug.LogError($"[stream] {layers[current.layer].Name} failed in cell {current.cell.xMin},{current.cell.yMin}");
            Debug.LogException(e);
        }

        void Abandon()
        {
            if (current == null) return;
            running.Clear();
            jobs.Remove(current.key);
            leaving.Add(current);
            Built++;    // it leaves like a built one
            current = null;
        }

        Transform Root(string layer, RectInt cell)
        {
            Transform t = null;
            while (t == null && spareRoots.Count > 0) t = spareRoots.Pop();
            if (t == null) { t = new GameObject().transform; t.gameObject.hideFlags = parent != null ? parent.gameObject.hideFlags : HideFlags.None; t.SetParent(parent, false); }
            t.name = $"{layer} {cell.xMin},{cell.yMin}";
            t.gameObject.SetActive(true);
            return t;
        }

        void TidyOne()
        {
            if (leaving.Count > 0)
            {
                var j = leaving[leaving.Count - 1];
                leaving.RemoveAt(leaving.Count - 1);
                try { layers[j.layer].Unload(j.cell); } catch (Exception e) { Debug.LogException(e); }
                stats[j.layer].unloaded++;
                Built--;
                if (j.root != null) { j.root.gameObject.SetActive(false); dying.Add(j.root); }
                j.root = null;
                spareJobs.Push(j);
                return;
            }
            var r = dying[dying.Count - 1];
            if (r == null) { dying.RemoveAt(dying.Count - 1); return; }
            int n = r.childCount;
            if (n == 0) { dying.RemoveAt(dying.Count - 1); spareRoots.Push(r); return; }
            // The last child goes first: detaching from the end moves nothing else.
            var c = r.GetChild(n - 1);
            // Moved to an inactive holder first: loose, it would wake up for the rest of the frame.
            if (Application.isPlaying)
            {
                if (bin == null) { bin = new GameObject("leaving").transform; bin.SetParent(parent, false); bin.gameObject.SetActive(false); }
                c.SetParent(bin, false);
                UnityEngine.Object.Destroy(c.gameObject);
            }
            else UnityEngine.Object.DestroyImmediate(c.gameObject);
        }
    }
}
