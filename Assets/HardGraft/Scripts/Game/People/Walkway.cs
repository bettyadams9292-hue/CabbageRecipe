using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// Somewhere people walk, in its own frame as the web game has it: x along it, z across (the buildings at −z, the
    /// kerb or the front edge at +z). A street or a room of the game's (<see cref="StreetWay"/>), or one of the town's
    /// other pavements (<see cref="LineWay"/>). Pedestrians.ts setUp's lanes and hotspots belong to it.
    /// </summary>
    public abstract class Walkway : ICivGround
    {
        public string area, district;
        public double MinX { get; protected set; }
        public double MaxX { get; protected set; }
        public double MinZ { get; protected set; }
        public double MaxZ { get; protected set; }
        /// <summary>Pedestrians' front limit (the kerb on streets with a road).</summary>
        public double civMaxZ = double.PositiveInfinity;
        public double[] lanes = { 0 };
        public readonly List<Hotspot> hotspots = new List<Hotspot>();
        public PhysicsArena arena;
        /// <summary>Everyone on it now, and you and any fighters near it: what a walker steps round. Rebuilt each step.</summary>
        public readonly List<CivBody> bodies = new List<CivBody>();
        public double Length => MaxX - MinX;

        public abstract Vector3 World(double x, double z);
        public abstract Vector2 Local(Vector3 p);
        /// <summary>The way +x runs at x, and the way +z does.</summary>
        public abstract Vector3 Along(double x);
        public abstract Vector3 Across(double x);
        /// <summary>Doors people go in and out of now: where along, and where across they step through.</summary>
        public virtual IEnumerable<(double x, double z)> Doors => Array.Empty<(double, double)>();

        /// <summary>The bus stops beside it: where people stand for one.</summary>
        public void Queues(List<TownSpot> spots, double lo, double hi)
        {
            foreach (var s in spots)
            {
                if (s.kind != "queue") continue;
                var l = Local(s.at);
                if (l.x < MinX + 1 || l.x > MaxX - 1 || l.y < lo - 1.6 || l.y > hi + 1.2 || (World(l.x, l.y) - s.at).sqrMagnitude > 0.25f) continue;
                hotspots.Add(new Hotspot { kind = "queue", x = l.x, z = Math.Max(lo, Math.Min(hi, l.y)), slots = 1, lookX = s.look.x, lookZ = s.look.z });
            }
        }

        public bool Blocked(double x, double z, double r)
        {
            if (arena == null) return false;
            var p = World(x, z);
            return arena.Blocked(p.x, p.z, (float)r);
        }
    }

    /// <summary>A street or an interior the game defines, laid out by its AreaFrame.</summary>
    public sealed class StreetWay : Walkway
    {
        public readonly AreaFrame frame;
        readonly Vector3 ux, uz;

        public StreetWay(AreaFrame f, PhysicsArena arena)
        {
            frame = f;
            this.arena = arena;
            area = f.id;
            district = f.level.district;
            var b = f.level.bounds;
            MinX = b.minX; MaxX = b.maxX; MinZ = b.minZ; MaxZ = b.maxZ;
            ux = f.ex.normalized; uz = f.ez.normalized;
            var k = PeopleData.Root["misc"]?["KERB"]?[f.id];
            double? kerb = k == null || k.Type == Newtonsoft.Json.Linq.JTokenType.Null ? (double?)null : (double)k;
            civMaxZ = kerb == null ? double.PositiveInfinity : kerb.Value - 0.15;
            double edge = Math.Min(MaxZ, civMaxZ);
            if (kerb == null) lanes = new[] { MinZ + 0.45, MinZ + 1.0, MaxZ - 0.4 }.Where(z => z < MaxZ - 0.1).ToArray();
            else
            {
                double z0 = MinZ + 0.75, z1 = edge - 0.25;
                int n = z1 > z0 ? Math.Min(3, (int)Math.Floor((z1 - z0) / 0.4) + 1) : 1;
                lanes = n > 1 ? Enumerable.Range(0, n).Select(i => z0 + (z1 - z0) * i / (n - 1)).ToArray() : new[] { (z0 + Math.Max(z0, z1)) / 2 };
            }
            if (lanes.Length == 0) lanes = new[] { (MinZ + edge) / 2 };
        }

        /// <summary>Where people stop: shop doors to look in, outside the pub, benches, spots to chat (Pedestrians.ts setUp).</summary>
        public void SetUpHotspots(Func<double> roll)
        {
            var lv = frame.level;
            var hs = new List<Hotspot>();
            if (lv.theme != "mall" && lv.exits != null)
                foreach (var ex in lv.exits) if (ex.kind == "door" && ex.to != "property") hs.Add(new Hotspot { kind = "browse", x = ex.x + 1.3, z = MinZ + 0.35, facing = -1, slots = 1 });
            if (lv.facades != null)
                foreach (var f in lv.facades) if (f.kind == "pub" || f.kind == "club" || f.kind == "casino") hs.Add(new Hotspot { kind = "group", x = (f.x0 + f.x1) / 2 + 2, z = MinZ + 0.7, slots = 3 });
            if (lv.props != null)
                foreach (var pr in lv.props) if (pr.kind == "bench") hs.Add(new Hotspot { kind = "sit", x = pr.x, z = pr.z + 0.15, facing = 1, slots = 1 });
            for (double x = MinX + 8; x < MaxX - 6; x += 18) hs.Add(new Hotspot { kind = "chat", x = x + roll() * 6, z = MinZ + 0.6, slots = 2 });
            hotspots.Clear();
            // Hotspots must be standable. (A bench's seat is inside the bench's own collider here.)
            hotspots.AddRange(hs.Where(h => (h.kind == "sit" || !Blocked(h.x, h.z, 0.3)) && h.x > MinX + 1 && h.x < MaxX - 1));
        }

        /// <summary>strip.ts isSubwayStairs.</summary>
        bool IsSubwayStairs(LevelData.Exit e)
        {
            var id = frame.level.id;
            if (e.kind != "door" || id.StartsWith("metro_") || e.to == null) return false;
            if (e.to == "subway" || e.to == "underground" || e.to.StartsWith("metro_")) return true;
            var said = (e.id + " " + e.label).ToLowerInvariant();
            return (id == "subway" || id == "underground") && (said.Contains("stair") || said.Contains("steps"));
        }

        /// <summary>Shop doors open now that people go in and out of (not houses, not shut shops).</summary>
        public override IEnumerable<(double x, double z)> Doors => Exits.Select(e => ((double)e.x, MinZ + 0.25));
        IEnumerable<LevelData.Exit> Exits =>
            frame.level.theme == "mall" || frame.level.exits == null ? Array.Empty<LevelData.Exit>()
            : frame.level.exits.Where(e => e.kind == "door" && e.to != "property" && !IsSubwayStairs(e) && GameClock.isOpenAt(e.to, GameClock.clockOf()) && !Blocked(e.x, MinZ + 0.3, 0.25));

        public override Vector3 World(double x, double z) => frame.World((float)x, (float)z);
        public override Vector2 Local(Vector3 p) => frame.Local(p);
        public override Vector3 Along(double x) => ux;
        public override Vector3 Across(double x) => uz;
    }

    /// <summary>Somewhere beside a pavement people have a use for: "queue" at a bus stop, "browse" a shop window, a shop "door".</summary>
    public struct TownSpot
    {
        public string kind; public Vector3 at, look;

        /// <summary>Everything of the kind within reach.</summary>
        public static List<TownSpot> Near(TownPlan.TownData d, Vector3 me, float reach)
        {
            var o = new List<TownSpot>(); if (d == null) return o; var c = new Vector2(me.x, me.z);
            foreach (var s in d.stops)
            {
                if ((s.p - c).sqrMagnitude > reach * reach) continue;
                var r = TownPlan.BusStops.ToRoad(d, s); var travel = new Vector2(-r.y, r.x); var look = (r * 0.8f - travel * 0.6f).normalized;   // out over the road, the way it'll come
                for (int i = 0; i < 4; i++) { var q = s.p - travel * (0.75f + 0.72f * i) - r * (0.32f + 0.12f * (i % 2)); o.Add(new TownSpot { kind = "queue", at = new Vector3(q.x, 0, q.y), look = new Vector3(look.x, 0, look.y) }); }
            }
            // Benches: they sit on the seat, facing the way it does.
            for (int cx = Mathf.FloorToInt((c.x - reach) / HardGraft.Game.World.Cells.Size); cx <= Mathf.FloorToInt((c.x + reach) / HardGraft.Game.World.Cells.Size); cx++) for (int cz = Mathf.FloorToInt((c.y - reach) / HardGraft.Game.World.Cells.Size); cz <= Mathf.FloorToInt((c.y + reach) / HardGraft.Game.World.Cells.Size); cz++)
                foreach (int i in d.itemsIn.In(new RectInt(cx * HardGraft.Game.World.Cells.Size, cz * HardGraft.Game.World.Cells.Size, HardGraft.Game.World.Cells.Size, HardGraft.Game.World.Cells.Size)))
                {
                    var b = d.items[i]; if (!(d.names[b.m] is "v61xpxen" or "zgd1clbw") || (b.p - c).sqrMagnitude > reach * reach) continue;
                    var look = Quaternion.Euler(0, b.yaw, 0) * Vector3.forward; o.Add(new TownSpot { kind = "sit", at = new Vector3(b.p.x, 0, b.p.y) + look * 0.15f, look = look });
                }
            foreach (var p in d.plots)
            {
                if ((p.house - c).sqrMagnitude > reach * reach || !(d.profs[p.prof] is "shops" or "highstreet") || !TownPlan.TownNumbers.Places().TryGetValue(d.models[p.model], out var doors)) continue;
                var turn = Quaternion.Euler(0, p.yaw, 0); var house = new Vector3(p.house.x, 0, p.house.y);
                foreach (var q in doors)
                {
                    var at = house + turn * new Vector3(q.doorX, 0, q.at.z + 0.35f); var into = turn * Vector3.back;
                    o.Add(new TownSpot { kind = "door", at = at, look = into }); o.Add(new TownSpot { kind = "browse", at = at + turn * new Vector3(q.doorX > 0 ? -1.5f : 1.5f, 0, 0.1f), look = into });
                }
            }
            return o;
        }
    }

    /// <summary>One of Brack's other pavements (BrackWorld.PavementLines): x is the distance along it, z the offset across the footway.</summary>
    public sealed class LineWay : Walkway
    {
        readonly Vector3[] pts;
        readonly float[] cum;

        public LineWay(List<Vector3> line, float cut, PhysicsArena arena)
        {
            this.arena = arena;
            pts = line.ToArray();
            cum = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++) cum[i] = cum[i - 1] + Flat(pts[i] - pts[i - 1]).magnitude;
            float len = cum[cum.Length - 1];
            // A road's line runs on to the middle of the junction it ends in: people stop at the kerb instead.
            cut = Mathf.Min(cut, len * 0.3f);
            MinX = cut; MaxX = len - cut; MinZ = -1.0; MaxZ = 1.0;
            civMaxZ = 0.85;
            lanes = new[] { -0.4, 0.0, 0.4 };
        }

        readonly List<(double x, double z)> doors = new List<(double, double)>();
        /// <summary>Shops keep shop hours.</summary>
        public override IEnumerable<(double x, double z)> Doors => doors.Count > 0 && GameClock.hourOf(GameClock.clockOf()) is >= 8 and < 20 ? doors : (IEnumerable<(double, double)>)Array.Empty<(double, double)>();

        /// <summary>The bus stops and shopfronts beside it (TownSpots): places to wait, look in and go into.</summary>
        public void Furnish(List<TownSpot> spots)
        {
            Queues(spots, -0.6, 0.6);
            var lo = pts[0]; var hi = pts[0]; foreach (var p in pts) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            foreach (var s in spots)
            {
                if (s.kind == "queue" || s.at.x < lo.x - 3.5f || s.at.x > hi.x + 3.5f || s.at.z < lo.z - 3.5f || s.at.z > hi.z + 3.5f) continue;
                var l = Local(s.at);
                if (s.kind == "sit") { if (l.x > MinX + 0.5 && l.x < MaxX - 0.5 && Mathf.Abs(l.y) < 3.2f && (World(l.x, l.y) - s.at).sqrMagnitude < 0.25f) hotspots.Add(new Hotspot { kind = "sit", x = l.x, z = l.y, slots = 1, lookX = s.look.x, lookZ = s.look.z }); continue; }
                if (l.x < MinX + 1 || l.x > MaxX - 1 || Mathf.Abs(l.y) > 2.2f || (World(l.x, l.y) - s.at).sqrMagnitude > 0.25f) continue;
                double z = Math.Max(-0.8, Math.Min(0.75, l.y));
                if (s.kind == "door") { doors.Add((l.x, z)); continue; }
                hotspots.Add(new Hotspot { kind = s.kind, x = l.x, z = z, slots = 1, lookX = s.look.x, lookZ = s.look.z });
            }
        }

        int Seg(double s)
        {
            int i = 1;
            while (i < pts.Length - 1 && cum[i] < s) i++;
            return i;
        }

        public override Vector3 Along(double x)
        {
            int i = Seg(x);
            var d = Flat(pts[i] - pts[i - 1]);
            return d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.forward;
        }

        public override Vector3 Across(double x) => Vector3.Cross(Vector3.up, Along(x));

        public override Vector3 World(double x, double z)
        {
            int i = Seg(x);
            float len = cum[i] - cum[i - 1];
            float t = len > 1e-4f ? Mathf.Clamp01(((float)x - cum[i - 1]) / len) : 0;
            var p = Vector3.Lerp(pts[i - 1], pts[i], t) + Across(x) * (float)z;
            p.y = 0;
            return p;
        }

        public override Vector2 Local(Vector3 p)
        {
            float best = float.MaxValue;
            var o = Vector2.zero;
            for (int i = 1; i < pts.Length; i++)
            {
                var a = Flat(pts[i - 1]);
                var d = Flat(pts[i]) - a;
                float l2 = d.sqrMagnitude;
                if (l2 < 1e-6f) continue;
                float t = Mathf.Clamp01(Vector3.Dot(Flat(p) - a, d) / l2);
                var off = Flat(p) - (a + d * t);
                float m = off.sqrMagnitude;
                if (m >= best) continue;
                best = m;
                o = new Vector2(cum[i - 1] + (cum[i] - cum[i - 1]) * t, Vector3.Dot(off, Vector3.Cross(Vector3.up, d.normalized)));
            }
            return o;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
    }
}
