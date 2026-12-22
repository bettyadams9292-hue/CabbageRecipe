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
        public virtual IEnumerable<LevelData.Exit> Doors => Array.Empty<LevelData.Exit>();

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
        public override IEnumerable<LevelData.Exit> Doors =>
            frame.level.theme == "mall" || frame.level.exits == null ? Array.Empty<LevelData.Exit>()
            : frame.level.exits.Where(e => e.kind == "door" && e.to != "property" && !IsSubwayStairs(e) && GameClock.isOpenAt(e.to, GameClock.clockOf()) && !Blocked(e.x, MinZ + 0.3, 0.25));

        public override Vector3 World(double x, double z) => frame.World((float)x, (float)z);
        public override Vector2 Local(Vector3 p) => frame.Local(p);
        public override Vector3 Along(double x) => ux;
        public override Vector3 Across(double x) => uz;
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
