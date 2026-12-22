using System;
using UnityEngine;

namespace HardGraft.Game.World
{
    /// <summary>
    /// Ids for <see cref="Mover"/>s: one counter for everyone, so a car and a person can never share one. Take an id
    /// when the thing is made (pooled things keep theirs) and Remove it from the field when it goes away.
    /// </summary>
    public static class MoverIds
    {
        /// <summary>The player is always 1.</summary>
        public const int Player = 1;
        static int last = 1;
        public static int New() => ++last;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => last = 1;
    }

    /// <summary>
    /// Who is where: a spatial hash of 8 m squares over the ground plane. Report, Remove and Near allocate nothing once
    /// it has grown to the crowd's size (it starts with room for 1,024). Main thread only.
    /// </summary>
    public sealed class MoverField : IMoverField
    {
        const float Cell = 8f;
        const int Buckets = 2048;           // a power of two

        struct Slot { public Mover m; public int cx, cz, bucket, prev, next, idNext, frame; }

        Slot[] slots;
        readonly int[] heads = new int[Buckets];
        int[] idHeads;                      // slot index by id (chained through idNext), a power of two long
        int free = -1, used;
        bool warnedBad, warnedClash;

        public int Count { get; private set; }

        public MoverField(int capacity = 1024)
        {
            capacity = Mathf.NextPowerOfTwo(Mathf.Max(16, capacity));
            slots = new Slot[capacity];
            idHeads = new int[capacity];
            Clear();
        }

        public void Clear()
        {
            for (int i = 0; i < heads.Length; i++) heads[i] = -1;
            for (int i = 0; i < idHeads.Length; i++) idHeads[i] = -1;
            free = -1; used = 0; Count = 0;
        }

        static int CellOf(float v) => Mathf.FloorToInt(v / Cell);
        static int BucketOf(int cx, int cz) => (int)(((uint)cx * 73856093u ^ (uint)cz * 19349663u) & (Buckets - 1));
        int IdBucket(int id) => (int)((uint)id * 2654435761u >> 7) & (idHeads.Length - 1);

        int Find(int id)
        {
            for (int i = idHeads[IdBucket(id)]; i >= 0; i = slots[i].idNext) if (slots[i].m.id == id) return i;
            return -1;
        }

        public void Report(in Mover m)
        {
            // A NaN would sit in no square at all and never be found again: say so once and leave the last good place.
            if (!(Mathf.Abs(m.at.x) < 1e6f && Mathf.Abs(m.at.z) < 1e6f))
            {
                if (!warnedBad) { warnedBad = true; Debug.LogError($"[movers] {m.kind} {m.id} reported a bad position {m.at}"); }
                return;
            }
            int cx = CellOf(m.at.x), cz = CellOf(m.at.z);
            int i = Find(m.id);
            if (i >= 0)
            {
                ref var s = ref slots[i];
                if (s.m.kind != m.kind && !warnedClash) { warnedClash = true; Debug.LogError($"[movers] id {m.id} is both a {s.m.kind} and a {m.kind}: take ids from MoverIds.New()"); }
                s.m = m;
                s.frame = Time.frameCount;
                if (s.cx == cx && s.cz == cz) return;
                Unlink(i);
                Link(i, cx, cz);
                return;
            }
            if (free >= 0) { i = free; free = slots[i].next; }
            else
            {
                if (used == slots.Length) Grow();
                i = used++;
            }
            slots[i].m = m;
            slots[i].frame = Time.frameCount;
            int b = IdBucket(m.id);
            slots[i].idNext = idHeads[b];
            idHeads[b] = i;
            Link(i, cx, cz);
            Count++;
        }

        public void Remove(int id)
        {
            int b = IdBucket(id), before = -1;
            for (int i = idHeads[b]; i >= 0; before = i, i = slots[i].idNext)
            {
                if (slots[i].m.id != id) continue;
                if (before < 0) idHeads[b] = slots[i].idNext; else slots[before].idNext = slots[i].idNext;
                Unlink(i);
                slots[i].next = free;
                free = i;
                Count--;
                return;
            }
        }

        /// <summary>
        /// Movers whose centre is within radius on the ground (height is ignored), nearest first. If there are more
        /// than fit, results holds the nearest ones. The asker finds itself too: compare ids.
        /// </summary>
        public int Near(Vector3 at, float radius, Mover[] results)
        {
            if (results == null || results.Length == 0 || !(radius >= 0)) return 0;
            int n = 0;
            float r2 = radius * radius;
            int x0 = CellOf(at.x - radius), x1 = CellOf(at.x + radius), z0 = CellOf(at.z - radius), z1 = CellOf(at.z + radius);
            // A very wide question is cheaper asked of everyone than of every square.
            if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > Buckets)
            {
                for (int b = 0; b < Buckets; b++)
                    for (int i = heads[b]; i >= 0; i = slots[i].next) Take(ref slots[i].m, at, r2, results, ref n);
                return n;
            }
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                    for (int i = heads[BucketOf(x, z)]; i >= 0; i = slots[i].next)
                    {
                        // Two squares can share a bucket.
                        if (slots[i].cx != x || slots[i].cz != z) continue;
                        Take(ref slots[i].m, at, r2, results, ref n);
                    }
            return n;
        }

        static float Dist2(in Mover m, Vector3 at) { float dx = m.at.x - at.x, dz = m.at.z - at.z; return dx * dx + dz * dz; }

        static void Take(ref Mover m, Vector3 at, float r2, Mover[] results, ref int n)
        {
            float d = Dist2(m, at);
            if (d > r2) return;
            int k = n;
            if (n == results.Length) { if (!Before(d, m.id, results[n - 1], at)) return; k = n - 1; }
            else n++;
            // Equal distances go by id, so the answer never depends on who reported first.
            while (k > 0 && Before(d, m.id, results[k - 1], at)) { results[k] = results[k - 1]; k--; }
            results[k] = m;
        }
        static bool Before(float d, int id, in Mover other, Vector3 at) { float o = Dist2(other, at); return d < o || (d == o && id < other.id); }

        /// <summary>For checks: how many haven't reported for this many frames (someone forgot to Remove them).</summary>
        public int Stale(int frames)
        {
            int n = 0;
            for (int b = 0; b < Buckets; b++)
                for (int i = heads[b]; i >= 0; i = slots[i].next) if (Time.frameCount - slots[i].frame > frames) n++;
            return n;
        }

        void Link(int i, int cx, int cz)
        {
            int b = BucketOf(cx, cz);
            ref var s = ref slots[i];
            s.cx = cx; s.cz = cz; s.bucket = b; s.prev = -1; s.next = heads[b];
            if (s.next >= 0) slots[s.next].prev = i;
            heads[b] = i;
        }

        void Unlink(int i)
        {
            ref var s = ref slots[i];
            if (s.prev >= 0) slots[s.prev].next = s.next; else heads[s.bucket] = s.next;
            if (s.next >= 0) slots[s.next].prev = s.prev;
        }

        void Grow()
        {
            Array.Resize(ref slots, slots.Length * 2);
            idHeads = new int[slots.Length];
            for (int i = 0; i < idHeads.Length; i++) idHeads[i] = -1;
            for (int i = 0; i < used; i++)      // only called when nothing is free, so every slot is live
            {
                int b = IdBucket(slots[i].m.id);
                slots[i].idNext = idHeads[b];
                idHeads[b] = i;
            }
        }

        /// <summary>There before any scene object wakes, and new for every play.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install() => Movers.Field = new MoverField();
    }
}
