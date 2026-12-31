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
        /// <summary>Ground, walls and buildings are the layers up to here.</summary>
        public const int Shell = 11;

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
            /// <summary>The last look round (Scan) that wanted it, and how much it's worth letting go of.</summary>
            public int seen;
            public float worth;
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
        Vector3 scannedAt = new Vector3(float.NaN, 0, 0), lead;
        readonly HashSet<long> going = new HashSet<long>();
        int scans, pressure; bool again;
        static readonly Comparison<Job> byWorth = (a, b) => a.worth.CompareTo(b.worth);
        readonly List<Job> letting = new List<Job>();

        /// <summary>A cell has just been finished (or failed, as far as it got), and a cell is about to be taken away. Set by the game, not by checks.</summary>
        public Action<IWorldLayer, RectInt, Transform> OnBuilt, OnLeaving;
        /// <summary>Cells let go of since the start.</summary>
        public int LetGo { get; private set; }
        /// <summary>
        /// How short memory is. 1: cells are let go of sooner once they're out of range. 2: the far layers also stop a little
        /// nearer. Nothing within 200 m of you is ever given up, and buildings stay out to where the distant town takes over.
        /// </summary>
        public int Pressure { get => pressure; set { if (value == pressure) return; pressure = value; again = true; } }
        float Reach(int layer)
        {
            float r = layers[layer].Radius;
            // TownHorizon's blocks fold away at 345 m (houses) and 285 m (trees): the real ones have to stand past that.
            if (pressure < 2 || r <= 200) return r;
            return r >= 360 ? 352 : r > 292 ? 292 : Mathf.Max(200, r * 0.78f);
        }
        float Slack => pressure == 0 ? Hysteresis : pressure == 1 ? 24f : 16f;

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
        /// <param name="ahead">Where you'll be shortly, from here (zero: you're not going anywhere): wanted as well, and early.</param>
        public void Step(Vector3 at, Vector3 view, double budgetMs, Vector3 ahead = default, double tidyMs = 0)
        {
            watch.Restart(); ahead.y = 0;
            float mx = at.x - scannedAt.x, mz = at.z - scannedAt.z;
            if (again || !(mx * mx + mz * mz < Rescan * Rescan) || (ahead - lead).sqrMagnitude > 16 * 16) { lead = ahead; Scan(at); }
            view.y = 0;
            view = view.sqrMagnitude > 1e-4f ? view.normalized : Vector3.zero;
            while (watch.Elapsed.TotalMilliseconds < budgetMs)
            {
                if (current == null && !Next(at, view)) break;
                if (!Advance()) break;
            }
            // Tidying up has its own small share, so a world that's still loading doesn't pile up what it has left.
            // A long way travelled, or memory short: a bigger one.
            double tidy = Math.Max(Math.Max(0.25, budgetMs * 0.25), tidyMs); if (pressure > 0 || leaving.Count + dying.Count > 40) tidy = Math.Max(tidy, 1.5);
            double tidyUntil = watch.Elapsed.TotalMilliseconds + tidy;
            while ((leaving.Count > 0 || dying.Count > 0) && watch.Elapsed.TotalMilliseconds < tidyUntil) TidyOne();
            LastMs = watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Is everything within <paramref name="radius"/> of a point built (of what its layers want there)?</summary>
        /// <param name="upTo">Only layers of this Order and below: 11 is ground, walls and buildings, without the litter.</param>
        public bool Ready(Vector3 at, float radius, int upTo = int.MaxValue)
        {
            if (float.IsNaN(scannedAt.x)) return layers.Count == 0;
            // Somewhere nobody has looked yet: nothing's waiting there because nothing has been asked for.
            float fx = at.x - scannedAt.x, fz = at.z - scannedAt.z; if (fx * fx + fz * fz > 24 * 24 && !Standing(at, radius, upTo)) return false;
            if (current != null && layers[current.layer].Order <= upTo && Cells.Distance(current.cell, at) <= radius) return false;
            foreach (var j in pending) if (layers[j.layer].Order <= upTo && Cells.Distance(j.cell, at) <= radius) return false;
            return true;
        }

        bool Standing(Vector3 at, float radius, int upTo)
        {
            var lo = Cells.At(at - new Vector3(radius, 0, radius)); var hi = Cells.At(at + new Vector3(radius, 0, radius));
            for (int x = lo.xMin; x <= hi.xMin; x += Cells.Size)
                for (int z = lo.yMin; z <= hi.yMin; z += Cells.Size)
                {
                    float d = Cells.Distance(new RectInt(x, z, Cells.Size, Cells.Size), at); if (d > radius) continue;
                    for (int l = 0; l < layers.Count; l++) if (layers[l].Order <= upTo && d <= Reach(l) && (!jobs.TryGetValue(Key(l, x, z), out var j) || j.state != State.Built)) return false;
                }
            return true;
        }

        /// <summary>Build everything wanted round a point before returning (starting the game, screenshots).</summary>
        public void Finish(Vector3 at, float within = float.PositiveInfinity)
        {
            lead = Vector3.zero; Scan(at);
            while (leaving.Count > 0 || dying.Count > 0) TidyOne();
            int guard = 0;
            while (current != null || Next(at, Vector3.zero, within)) if (!Advance() && ++guard > 1000000) { Debug.LogError("[stream] a layer never finishes: " + layers[current.layer].Name); break; }
        }

        /// <summary>
        /// You've just turned up somewhere (travel, waking up, the start): build what's within <paramref name="within"/> of you
        /// before the next picture, or as much as <paramref name="ms"/> allows. The tidying up waits. Returns the time it took.
        /// </summary>
        /// <param name="clearMs">With memory short: this long first, to let go of the place you've left.</param>
        public double Catch(Vector3 at, float within, double ms, float ground = 0, double clearMs = 0)
        {
            watch.Restart();
            lead = Vector3.zero; Scan(at);
            while ((leaving.Count > 0 || dying.Count > 0) && watch.Elapsed.TotalMilliseconds < clearMs) TidyOne();
            ms += watch.Elapsed.TotalMilliseconds;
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
            foreach (var j in jobs.Values) if (j.state == State.Built) Leave(j);
            pending.Clear();
            jobs.Clear();
            while (leaving.Count > 0 || dying.Count > 0) TidyOne();
            scannedAt.x = float.NaN;
        }

        /// <summary>The parent a built cell of a layer is under, or null.</summary>
        public Transform RootOf(IWorldLayer layer, RectInt cell) => jobs.TryGetValue(Key(layers.IndexOf(layer), cell.xMin, cell.yMin), out var j) && j.state == State.Built ? j.root : null;

        void Scan(Vector3 at)
        {
            scannedAt = at; again = false; scans++; var on = at + lead;
            for (int l = 0; l < layers.Count; l++)
            {
                float r = Reach(l);
                var lo = Cells.At(Vector3.Min(at, on) - new Vector3(r, 0, r)); var hi = Cells.At(Vector3.Max(at, on) + new Vector3(r, 0, r));
                for (int x = lo.xMin; x <= hi.xMin; x += Cells.Size)
                    for (int z = lo.yMin; z <= hi.yMin; z += Cells.Size)
                    {
                        var cell = new RectInt(x, z, Cells.Size, Cells.Size);
                        if (Off(cell, at) > r) continue;
                        long k = Key(l, x, z);
                        if (jobs.TryGetValue(k, out var had)) { had.seen = scans; continue; }
                        var j = spareJobs.Count > 0 ? spareJobs.Pop() : new Job();
                        j.key = k; j.layer = l; j.cell = cell; j.state = State.Wanted; j.root = null; j.failed = false; j.seen = scans;
                        jobs[k] = j;
                        pending.Add(j);
                    }
            }
            for (int i = pending.Count - 1; i >= 0; i--)
                if (Far(pending[i], at)) { var j = pending[i]; jobs.Remove(j.key); spareJobs.Push(j); pending[i] = pending[pending.Count - 1]; pending.RemoveAt(pending.Count - 1); }
            if (current != null && Far(current, at)) Abandon();
            // The farthest and longest out of range go first (the list is taken from its end), a cell's top layers before its ground.
            letting.Clear();
            foreach (var j in jobs.Values) if (j.state == State.Built && Far(j, at)) { j.worth = Off(j.cell, at) + Mathf.Min(scans - j.seen, 60) + layers[j.layer].Order * 0.01f; letting.Add(j); }
            letting.Sort(byWorth);
            foreach (var j in letting) { jobs.Remove(j.key); Leave(j); }
            letting.Clear();
        }

        void Leave(Job j) { leaving.Add(j); going.Add(j.key); }
        /// <summary>How far off a cell is, from you or from where you're heading, whichever is nearer.</summary>
        float Off(RectInt cell, Vector3 at) { float d = Cells.Distance(cell, at); return lead == Vector3.zero ? d : Mathf.Min(d, Cells.Distance(cell, at + lead)); }
        bool Far(Job j, Vector3 at) => Off(j.cell, at) > Reach(j.layer) + Slack;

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
                    // On your way: as if you were nearly there.
                    if (lead != Vector3.zero) cost = Mathf.Min(cost, Cells.Distance(j.cell, at + lead) + 16);
                }
                cost += layers[j.layer].Order * 0.5f;
                // The ground you're about to stand on, and the walls round it, before the litter and window frames of where you are.
                if (layers[j.layer].Order <= Shell && Mathf.Min(d, lead != Vector3.zero ? Cells.Distance(j.cell, at + lead) : d) < 110) cost -= layers[j.layer].Order == 0 ? 90 : 60;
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
            if (going.Contains(j.key)) return true;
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
                var done = current; current = null;
                if (OnBuilt != null) try { OnBuilt(layers[done.layer], done.cell, done.root); } catch (Exception e) { Debug.LogException(e); }
            }
            return goOn;
        }

        void Fail(Exception e)
        {
            // Its cell stays as far as it got, and isn't tried again until you come back to it.
            Stop();
            current.failed = true;
            stats[current.layer].failed++;
            Debug.LogError($"[stream] {layers[current.layer].Name} failed in cell {current.cell.xMin},{current.cell.yMin}");
            Debug.LogException(e);
        }

        /// <summary>Leave off building, letting whatever was half done put away what it had out.</summary>
        void Stop()
        {
            while (running.Count > 0) { try { (running.Pop() as IDisposable)?.Dispose(); } catch (Exception e) { Debug.LogException(e); } }
            Land.now = Land.How.Flat;
        }

        void Abandon()
        {
            if (current == null) return;
            Stop();
            jobs.Remove(current.key);
            Leave(current);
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
                leaving.RemoveAt(leaving.Count - 1); going.Remove(j.key); LetGo++;
                if (OnLeaving != null) try { OnLeaving(layers[j.layer], j.cell, j.root); } catch (Exception e) { Debug.LogException(e); }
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
