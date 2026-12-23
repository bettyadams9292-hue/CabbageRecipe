using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.People.Nav
{
    /// <summary>What's solid that the walk graph doesn't know about: lamp posts, bins, A-boards, a badly parked car.</summary>
    public interface IWalkWorld
    {
        bool Blocked(Vector3 at, float radius);
        /// <summary>Would someone here be in view?</summary>
        bool Seen(Vector3 at);
    }

    public enum Doing { Walk, Kerb, Phone, Browse, Chat, Queue, Sit }

    public sealed class Walker
    {
        public int id, mover;
        public Vector3 at, was;
        /// <summary>Which way they face and go (radians from north, clockwise), and how fast.</summary>
        public float yaw, yawWas, speed;
        public Vector3 Fwd => new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        public float pace = 1.35f;
        public Doing doing;
        public bool fleeing;

        public readonly List<Leg> legs = new List<Leg>(24);
        public int leg;
        public float s, off;
        /// <summary>Where across the pavement they like to walk (+ right of the way they're going).</summary>
        public float lane;
        public Place home, to, last;
        public Walker lead; public int side;                 // someone they're out with
        public int withMe;

        // Crossing
        public bool cleared;                                 // the crossing they're at or on is theirs
        public float looked, waited, hurry;

        // Stopping
        public float haltS = -1, haltOff, haltFor, haltYaw;
        public int haltLeg; public Doing haltAs; public bool halted;
        public Walker mate;

        public float calmed = -99;
        public float wantYaw, wantSpeed, slow, stuck, stillS, age, boardIn = -1, change;
        public int think;
        public uint taste;
        public bool gone; public string goneWhy;
        public bool Crossing => leg < legs.Count && legs[leg].way.crossing && s > legs[leg].KerbIn && s < legs[leg].KerbOut;
    }

    /// <summary>
    /// People walking the town: each has somewhere to go, a route over the walk graph, and steers along it. Kept inside
    /// the pavement they're on, on the left of it when someone's coming, round each other and what's in the way; at a
    /// kerb they stop, look and wait for a gap. They only ever move the way they face, so feet don't slide.
    ///
    /// Steering is by trying a fan of headings and speeds and taking the best: near the way they want, no one met
    /// within a few seconds (time to collision, as people judge it: Karamouzas, Skinner and Guy 2014), inside the
    /// pavement. It knows nothing of Unity's scene, so ten minutes of a street can be checked in seconds.
    /// </summary>
    public sealed class Walkers
    {
        public const float Dt = 1f / 30f;
        /// <summary>Half a person's width, and how far their middle keeps from a pavement's edge.</summary>
        public const float Body = 0.24f, Edge = 0.28f;
        const float Accel = 1.6f, Turn = 2.6f, Before = 0.35f, Nudge = 0.022f;

        public readonly WalkGraph graph;
        readonly IMoverField field;
        readonly IWalkWorld world;
        public readonly List<Walker> all = new List<Walker>();
        readonly System.Random rnd;
        readonly Mover[] near = new Mover[24], cars = new Mover[24];
        readonly Func<int> newId;
        readonly List<Leg> plan = new List<Leg>(32);
        public float time;
        public int reroutes, giveUps, gaps, arrivals, crossings;
        int nextId;

        public Walkers(WalkGraph graph, IMoverField field, IWalkWorld world, int seed, Func<int> newId) { this.graph = graph; this.field = field; this.world = world; this.newId = newId; rnd = new System.Random(seed); }
        float R => (float)rnd.NextDouble();

        // ---------------------------------------------------------------- coming and going
        /// <summary>How likely each kind of place is as somewhere to go, by the hour.</summary>
        static float Pull(PlaceKind k, int hour)
        {
            bool day = hour >= 8 && hour < 18, eve = hour >= 17 && hour < 23;
            switch (k)
            {
                case PlaceKind.Home: return hour >= 15 || hour < 6 ? 5 : 2;
                case PlaceKind.Shop: return day ? 5 : hour < 22 && hour > 6 ? 1.5f : 0;
                case PlaceKind.Pub: return eve ? 4 : hour >= 11 && hour < 17 ? 1 : 0;
                case PlaceKind.Work: return hour >= 6 && hour < 10 ? 5 : hour >= 10 && hour < 15 ? 0.7f : 0;
                case PlaceKind.BusStop: return hour >= 6 && hour < 23 ? 2 : 0;
                case PlaceKind.Park: return hour >= 8 && hour < 20 ? 1.2f : 0;
                default: return 1.5f;
            }
        }

        Place Pick(int hour, Place not, Vector3 from, float reach)
        {
            float total = 0;
            for (int k = 0; k < graph.byKind.Length; k++) if (graph.byKind[k].Count > 0) total += Pull((PlaceKind)k, hour);
            for (int tries = 0; tries < 12; tries++)
            {
                float r = R * total;
                for (int k = 0; k < graph.byKind.Length; k++)
                {
                    var l = graph.byKind[k];
                    if (l.Count == 0) continue;
                    r -= Pull((PlaceKind)k, hour);
                    if (r > 0) continue;
                    var p = l[rnd.Next(l.Count)];
                    if (p == not || p.kind == PlaceKind.BusStop && p.queue >= 5 || WalkGraph.Flat(p.on.At(p.s, out _) - from).magnitude > reach) break;
                    return p;
                }
            }
            return null;
        }

        /// <summary>Keep about this many out, within range of the viewer. Call now and then; adds one lot a call.</summary>
        public void Populate(Vector3 viewer, int want, int hour, float range)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var w = all[i];
                if (w.gone || (WalkGraph.Flat(w.at - viewer).magnitude > range * 1.25f && !world.Seen(w.at))) Remove(w);
            }
            if (all.Count >= want) return;
            for (int tries = 0; tries < 8; tries++)
            {
                // Out of a door, in from the edge of the map, or already about where nobody can see.
                Place from = null; Way way; float s;
                if (R < 0.6f)
                {
                    from = Pick(hour, null, viewer, range);
                    if (from == null || from.kind == PlaceKind.BusStop || from.kind == PlaceKind.Park) continue;
                    way = from.on; s = from.s;
                    if (from.kind == PlaceKind.Edge && world.Seen(way.At(s, out _))) continue;
                }
                else
                {
                    way = graph.ways[rnd.Next(graph.ways.Count)];
                    if (way.crossing || way.len < 4 || R * 40 > way.len) continue;
                    s = 1 + R * (way.len - 2);
                    var q = way.At(s, out _);
                    if (WalkGraph.Flat(q - viewer).magnitude > range || world.Seen(q)) continue;
                }
                var start = from?.path != null ? from.path.p[1] : way.At(s, out _);
                if (field.Near(start, 1.2f, near) > 0 || world.Blocked(start, Body)) continue;
                var to = Pick(hour, from, start, range);
                if (to == null) continue;
                var w = Add(start);
                w.home = w.last = from;
                if (!Go(w, way, s, to)) { Remove(w); continue; }
                if (from?.path != null) { w.legs.Insert(0, new Leg { way = from.path, back = true, from = 0, to = from.path.len }); }
                Face(w);
                // Out together, sometimes: they come after, through the same door or from beside.
                if (R < 0.22f && from?.path == null)
                {
                    int more = R < 0.2f ? 2 : 1;
                    for (int k = 0; k < more; k++)
                    {
                        var l = w.legs[0]; l.At(w.s, out var d);
                        var q = w.at - d * (0.9f * (k + 1));
                        if (field.Near(q, 0.6f, near) > 0 || world.Blocked(q, Body) || w.s < 0.9f * (k + 1) + 0.5f) break;
                        var f = Add(q);
                        f.lead = w; f.side = k == 0 ? 1 : -1; f.pace = w.pace; f.to = to; f.last = from;
                        f.legs.AddRange(w.legs); f.s = w.s - 0.9f * (k + 1); f.yaw = f.yawWas = w.yaw; w.withMe++;
                    }
                }
                return;
            }
        }

        Walker Add(Vector3 at)
        {
            var w = new Walker { id = nextId++, mover = newId(), at = at, was = at, pace = 1.15f + R * 0.45f, taste = (uint)rnd.Next(), think = nextId % 3 };
            w.lane = Lane();
            w.stillS = 0;
            all.Add(w);
            Report(w);
            return w;
        }
        /// <summary>Mostly a little to the left, as people here pass.</summary>
        float Lane() => -0.2f + (R - 0.5f) * 0.6f;

        void Face(Walker w)
        {
            w.leg = 0; w.s = w.legs[0].from;
            w.legs[0].At(w.s + 0.1f, out var d);
            w.yaw = w.yawWas = w.wantYaw = Mathf.Atan2(d.x, d.z);
        }

        public void Remove(Walker w)
        {
            w.gone = true;
            if (w.halted && w.haltAs == Doing.Queue && w.to != null) w.to.queue--;
            if (w.lead != null) { w.lead.withMe--; w.lead = null; }
            if (w.mate != null) { w.mate.mate = null; w.mate = null; }
            foreach (var o in all) if (o.lead == w) { o.lead = null; o.lane = Lane(); }
            field.Remove(w.mover);
            all.Remove(w);
        }

        bool Go(Walker w, Way way, float s, Place to)
        {
            if (!graph.Route(way, s, to.on, to.s, plan, w.taste)) return false;
            w.legs.Clear(); w.legs.AddRange(plan);
            if (to.path != null) w.legs.Add(new Leg { way = to.path, from = 0, to = to.path.len });
            w.to = to; w.leg = 0; w.s = w.legs[0].from; w.cleared = false; w.looked = w.waited = 0; w.haltS = -1; w.halted = false; w.doing = Doing.Walk; w.stuck = 0;
            // Whoever they're out with comes too, from where each of them is.
            if (w.withMe > 0)
                foreach (var o in all)
                {
                    if (o.lead != w) continue;
                    var ol = o.legs[o.leg];
                    if (ol.way.crossing || ol.way.door || !Go(o, ol.way, ol.Along(o.s), to)) { o.lead = null; w.withMe--; o.lane = Lane(); }
                }
            return true;
        }

        /// <summary>Somewhere else from here, turning round if that's the way.</summary>
        bool GoOn(Walker w, int hour, float reach)
        {
            var l = w.legs[w.leg];
            if (l.way.crossing || l.way.door) return false;
            var to = Pick(hour, w.to, w.at, reach);
            if (to == null) return false;
            return Go(w, l.way, l.Along(w.s), to);
        }

        /// <summary>Trouble there: away from it, at a run, for a while.</summary>
        public void Scare(Vector3 from, float within, float seconds = 9)
        {
            foreach (var w in all)
            {
                if (w.fleeing || WalkGraph.Flat(w.at - from).magnitude > within) continue;
                var l = w.legs[w.leg];
                if (l.way.door) continue;
                w.lead = null;
                if (w.halted && w.haltAs == Doing.Queue && w.to != null) w.to.queue--;
                w.halted = false; w.haltS = -1; w.doing = Doing.Walk; w.fleeing = true; w.change = time + seconds;
                if (l.way.crossing) continue;
                Place best = null; float score = 0;
                for (int i = 0; i < 24; i++)
                {
                    var p = graph.places[rnd.Next(graph.places.Count)];
                    if (p.kind == PlaceKind.BusStop) continue;
                    var q = p.on.At(p.s, out _);
                    float d = WalkGraph.Flat(q - from).magnitude, own = WalkGraph.Flat(q - w.at).magnitude;
                    // Far from it, and off in the direction they'd already be backing.
                    float v = Mathf.Min(d, 80) - own * 0.3f + 20 * Vector3.Dot(WalkGraph.Flat(q - w.at).normalized, WalkGraph.Flat(w.at - from).normalized);
                    if (best == null || v > score) { best = p; score = v; }
                }
                if (best != null && graph.Route(l.way, l.Along(w.s), best.on, best.s, plan, w.taste, from))
                {
                    w.legs.Clear(); w.legs.AddRange(plan);
                    if (best.path != null) w.legs.Add(new Leg { way = best.path, from = 0, to = best.path.len });
                    w.to = best; w.leg = 0; w.s = w.legs[0].from; w.cleared = false; w.stuck = 0;
                }
            }
        }

        void Report(Walker w) => field.Report(new Mover { id = w.mover, kind = MoverKind.Person, at = w.at, velocity = w.Fwd * w.speed, radius = Body });

        // ---------------------------------------------------------------- a step
        public int hour = 12; public float reach = 160;

        /// <summary>One 30 Hz step for everyone. viewer: the further off, the less often they look about them.</summary>
        public void Step(Vector3 viewer)
        {
            time += Dt;
            for (int i = 0; i < all.Count; i++)
            {
                var w = all[i];
                if (w.gone) continue;
                w.was = w.at; w.yawWas = w.yaw; w.age += Dt;
                Decide(w);
                if (w.gone) continue;
                float d2 = WalkGraph.Flat(w.at - viewer).sqrMagnitude;
                int every = d2 < 30 * 30 ? 2 : d2 < 70 * 70 ? 3 : 5;
                if (--w.think <= 0) { w.think = every; Steer(w); }
                Move(w);
                Report(w);
            }
            for (int i = all.Count - 1; i >= 0; i--) if (all[i].gone) Remove(all[i]);
        }

        void Leave(Walker w, string why) { w.gone = true; w.goneWhy = why; arrivals++; }

        void Decide(Walker w)
        {
            if (w.fleeing && time > w.change) { w.fleeing = false; w.calmed = time; }
            var l = w.legs[w.leg];
            bool lastLeg = w.leg == w.legs.Count - 1;

            if (w.halted)
            {
                w.haltFor -= Dt;
                if (w.haltAs == Doing.Queue)
                {
                    // A bus standing at the stop: on they get.
                    if (w.boardIn < 0)
                    {
                        if ((w.id + (int)(time * 30)) % 15 == 0)
                        {
                            int n = field.Near(w.at, 12, near);
                            for (int i = 0; i < n; i++) if (near[i].kind == MoverKind.Car && near[i].length > 7 && near[i].velocity.sqrMagnitude < 0.1f) { w.boardIn = 1.5f + w.to.queue * 0.9f * R; break; }
                        }
                    }
                    else if ((w.boardIn -= Dt) <= 0) { Leave(w, "bus"); return; }
                }
                if (w.haltFor > 0 && !(w.haltAs == Doing.Chat && w.mate == null)) return;
                bool end = w.haltAs == Doing.Queue || w.haltAs == Doing.Sit;
                if (w.haltAs == Doing.Queue) { w.to.queue--; }
                w.halted = false; w.haltS = -1; w.doing = Doing.Walk; w.boardIn = -1;
                if (w.mate != null) { w.mate.mate = null; w.mate = null; }
                if (end && !GoOn(w, hour, reach)) { w.haltFor = 5; w.halted = true; w.haltAs = Doing.Phone; w.doing = Doing.Phone; }
                return;
            }

            // In at the door, whoever they came with a step behind.
            if (lastLeg && l.way.door && l.to - w.s < 0.35f) { foreach (var o in all) if (o.lead == w) o.lead = null; Leave(w, "door"); return; }
            // There.
            if (lastLeg && w.haltS < 0 && w.lead == null)
            {
                float left = l.to - w.s;
                if (l.way.door) { }
                else if (w.to.kind == PlaceKind.Edge) { if (left < 0.4f) Leave(w, "edge"); }
                else if (w.to.kind == PlaceKind.BusStop && left < 6) Halt(w, l.to - w.to.queue++ * 0.75f, -l.Wall * (l.way.half - Edge - 0.02f), 420 + R * 200, Doing.Queue);
                else if (left < 1.5f && !GoOn(w, hour, reach)) Halt(w, l.to, 0, 10, Doing.Phone);
            }
            if (w.lead != null && w.lead.gone) w.lead = null;
            if (w.lead == null && lastLeg && !l.way.door && w.to.kind != PlaceKind.BusStop && w.to.kind != PlaceKind.Edge && l.to - w.s < 0.3f && w.haltS < 0) GoOn(w, hour, reach);

            // Stopping for something, now and then: a window, a phone, somebody they know.
            if (w.haltS < 0 && w.lead == null && w.withMe == 0 && !w.fleeing && !l.way.crossing && !l.way.door && l.Wall != 0 && w.s > l.from + 2 && w.s < l.to - 5 && w.age > 6)
            {
                double roll = rnd.NextDouble();
                float side = l.Wall * (l.way.half - Edge);
                if (roll < Dt / 90)
                {
                    // Changed their mind: back the way they came, or on to somewhere else.
                    if (w.last != null && w.last.on != l.way && R < 0.5f) { if (Go(w, l.way, l.Along(w.s), w.last)) { w.last = null; return; } }
                    else { GoOn(w, hour, reach); return; }
                }
                else if (roll < Dt / 90 + Dt / 70) Halt(w, w.s + 2 + R * 2, side, 8 + R * 25, Doing.Phone);
                else if (roll < Dt / 90 + Dt / 70 + Dt / 60) Halt(w, w.s + 2 + R * 2, side, 5 + R * 12, Doing.Browse);
                else if ((w.id + (int)(time * 30)) % 10 == 0 && roll < 0.05)
                {
                    foreach (var o in all)
                    {
                        if (o == w || o.halted || o.haltS >= 0 || o.lead != null || o.withMe > 0 || o.fleeing || o.legs[o.leg].way != l.way || o.legs[o.leg].back == l.back) continue;
                        var ol = o.legs[o.leg];
                        float gap = l.way.len - o.s * 1 - w.s;     // both measured their own way along the same pavement
                        if (gap < 4 || gap > 8 || o.s > ol.to - 5) continue;
                        float t = 25 + R * 40;
                        Halt(w, w.s + gap / 2 - 0.42f, side, t, Doing.Chat); Halt(o, o.s + gap / 2 - 0.42f, ol.Wall * (ol.way.half - Edge), t, Doing.Chat);
                        if (w.haltS >= 0 && o.haltS >= 0) { w.mate = o; o.mate = w; } else w.haltS = o.haltS = -1;
                        break;
                    }
                }
            }
            if (w.haltS >= 0 && w.leg == w.haltLeg && Mathf.Abs(w.s - w.haltS) < 0.3f && Mathf.Abs(w.off - w.haltOff) < 0.3f || w.haltS >= 0 && w.leg == w.haltLeg && w.s > w.haltS + 0.3f)
            {
                w.halted = true; w.doing = w.haltAs;
                l.At(w.haltS, out var d);
                var right = new Vector3(d.z, 0, -d.x);
                var face = w.haltAs == Doing.Browse ? right * l.Wall : w.haltAs == Doing.Queue ? -right * l.Wall * 0.6f + d : w.haltAs == Doing.Phone && l.Wall != 0 ? -right * l.Wall + d * 0.5f : d;
                w.haltYaw = Mathf.Atan2(face.x, face.z);
            }
        }

        void Halt(Walker w, float s, float off, float seconds, Doing what)
        {
            var l = w.legs[w.leg];
            s = Mathf.Clamp(s, l.from + 0.1f, l.to);
            var q = l.At(s, out var d) + new Vector3(d.z, 0, -d.x) * off;
            if (what != Doing.Queue)
            {
                if (world.Blocked(q, Body)) return;
                // Room left to get by: nobody else stood near, across the pavement or beside, and not where people queue or cross.
                int n = field.Near(q, 2.4f, near);
                for (int i = 0; i < n; i++) if (near[i].id != w.mover && near[i].kind != MoverKind.Car && near[i].velocity.sqrMagnitude < 0.1f) return;
                if (l.Wall != 0 && (s < l.from + 1.5f && w.leg > 0 && w.legs[w.leg - 1].way.crossing || s > l.to - 2 && w.leg + 1 < w.legs.Count)) return;
                foreach (var stop in graph.byKind[(int)PlaceKind.BusStop]) if (stop.on == l.way && Mathf.Abs(stop.s - l.Along(s)) < 8) return;
            }
            w.haltS = s; w.haltOff = off; w.haltFor = seconds; w.haltAs = what; w.haltLeg = w.leg; w.halted = false; w.boardIn = -1;
        }

        // ---------------------------------------------------------------- where to put the next step
        static readonly float[] Fan = { 0, -0.2f, 0.2f, -0.45f, 0.45f, -0.8f, 0.8f, -1.3f, 1.3f };
        static readonly float[] Speeds = { 1, 0.55f, 0 };

        /// <summary>The point on the route this far on from where they are, at this much to the right.</summary>
        Vector3 Ahead(Walker w, float dist, float lane)
        {
            int i = w.leg; float s = w.s + dist;
            while (true)
            {
                var l = w.legs[i];
                // Not past a kerb they've not been cleared over.
                if (l.way.crossing && !(w.cleared && i == w.leg)) s = Mathf.Min(s, Mathf.Max(l.KerbIn - Before, 0));
                if (w.haltS >= 0 && i == w.haltLeg) { if (s >= w.haltS) { s = w.haltS; lane = w.haltOff; } }
                if (s <= l.to || i == w.legs.Count - 1)
                {
                    var q = l.At(Mathf.Min(s, l.to), out var d);
                    float half = Mathf.Max(0, l.way.half - Edge);
                    return q + new Vector3(d.z, 0, -d.x) * Mathf.Clamp(lane, -half, half);
                }
                s = w.legs[i + 1].from + s - l.to;
                i++;
            }
        }

        void Steer(Walker w)
        {
            if (w.halted) { w.wantSpeed = 0; w.wantYaw = w.mate != null ? Bearing(w.mate.at - w.at, w.yaw) : w.haltYaw; return; }
            var l = w.legs[w.leg];
            float top = w.fleeing ? 3.4f : w.pace;

            // Coming up to a crossing: stop short of the kerb, look, and go when there's a gap.
            float toKerb = float.MaxValue; int cross = -1;
            if (l.way.crossing) { if (w.s < l.KerbIn) { cross = w.leg; toKerb = l.KerbIn - Before - w.s; } }
            else if (w.leg + 1 < w.legs.Count && w.legs[w.leg + 1].way.crossing) { cross = w.leg + 1; toKerb = l.to - w.s + w.legs[cross].KerbIn - Before; }
            bool held = false;
            if (cross >= 0 && !(l.way.crossing && w.cleared) && toKerb < 5)
            {
                if (l.way.crossing && toKerb < 0.45f)
                {
                    var to0 = w.to;
                    Look(w, w.legs[cross]);
                    // Given up on this road and going somewhere else: a new route, thought about next step.
                    if (w.to != to0) { w.wantSpeed = 0; w.think = 0; return; }
                }
                if (!w.cleared) { held = true; top = Mathf.Min(top, Mathf.Sqrt(Mathf.Max(0, 2 * 0.9f * (toKerb + 0.02f)))); }
            }
            w.doing = held && toKerb < 0.45f ? Doing.Kerb : Doing.Walk;
            if (w.Crossing && !w.fleeing) top *= w.hurry;

            float lane = w.lane;
            var target = Ahead(w, 0.8f + 0.55f * w.speed, lane);
            if (w.lead != null) top = Follow(w, l, top, ref target);
            else if (w.withMe > 0 && !w.Crossing) { foreach (var o in all) if (o.lead == w && WalkGraph.Flat(o.at - w.at).magnitude > 3.5f) top *= 0.6f; }
            if (w.haltS >= 0 && w.leg == w.haltLeg) top = Mathf.Min(top, Mathf.Sqrt(2 * 0.7f * Mathf.Max(0.02f, w.haltS - w.s)) + 0.12f);

            var to = WalkGraph.Flat(target - w.at);
            float dist = to.magnitude, pref = dist > 0.05f ? Mathf.Atan2(to.x, to.z) : w.yaw;
            if (held && toKerb < 0.12f) { w.wantSpeed = 0; w.legs[cross].At(0.1f, out var kd); w.wantYaw = Bearing(kd, w.yaw); return; }
            if (dist < 0.06f) { w.wantSpeed = 0; w.wantYaw = w.yaw; return; }

            int n = field.Near(w.at, 5.5f, near);
            float best = float.MaxValue, bestYaw = pref, bestSpeed = 0;
            bool solid = world.Blocked(w.at + new Vector3(Mathf.Sin(pref), 0, Mathf.Cos(pref)) * 0.7f, Body + 0.1f) || world.Blocked(w.at + new Vector3(Mathf.Sin(pref), 0, Mathf.Cos(pref)) * 1.4f, Body + 0.1f) || w.slow > 0;
            // Squeezed up against something already: any way that isn't further into it will do.
            float girth = world.Blocked(w.at, Body + 0.03f) ? Body - 0.05f : Body + 0.03f;
            for (int a = 0; a < Fan.Length; a++)
            {
                float yaw = pref + Fan[a], sx = Mathf.Sin(yaw), sz = Mathf.Cos(yaw);
                float shape = Mathf.Abs(Fan[a]) * 0.55f + (Fan[a] > 0 ? 0.03f : 0) + Mathf.Abs(Wrap(yaw - w.wantYaw)) * 0.12f;
                if (solid && shape < best)
                {
                    if (world.Blocked(w.at + new Vector3(sx, 0, sz) * 0.45f, girth)) shape += 6;
                    else if (world.Blocked(w.at + new Vector3(sx, 0, sz) * 0.95f, girth)) shape += 1.2f;
                    else if (world.Blocked(w.at + new Vector3(sx, 0, sz) * 1.5f, girth)) shape += 0.4f;
                }
                for (int v = 0; v < Speeds.Length; v++)
                {
                    if (v == 2 && a > 0) continue;
                    float sp = top * Speeds[v], cost = shape + (1 - Speeds[v]) * 0.85f;
                    if (v == 2) cost = 0.95f + w.stuck * 0.6f + (w.Crossing ? 1.5f : 0);
                    if (cost >= best) continue;
                    float vx = sx * sp, vz = sz * sp;
                    if (sp > 0.05f)
                    {
                        float t = Mathf.Min(0.7f, dist / sp);
                        float over = Outside(w, w.at + new Vector3(vx, 0, vz) * t);
                        cost += over * 5;
                        if (cost >= best) continue;
                    }
                    for (int i = 0; i < n && cost < best; i++)
                    {
                        if (near[i].id == w.mover) continue;
                        bool car = near[i].kind == MoverKind.Car;
                        if (car && near[i].velocity.sqrMagnitude < 0.05f && !w.Crossing) continue;      // parked: off the pavement anyway
                        bool own = w.lead != null && (near[i].id == w.lead.mover) || w.withMe > 0 && Mine(w, near[i].id);
                        float r = near[i].radius + Body + (own ? 0 : w.stuck > 0.7f ? 0.01f : 0.1f);
                        float px = near[i].at.x - w.at.x, pz = near[i].at.z - w.at.z, rx = vx - near[i].velocity.x, rz = vz - near[i].velocity.z;
                        float c = px * px + pz * pz - r * r, b = px * rx + pz * rz;
                        if (c < 0) { if (b > 0) cost += 3; continue; }
                        if (b <= 0) continue;
                        float q = rx * rx + rz * rz, disc = b * b - q * c;
                        if (disc <= 0) continue;
                        float hit = (b - Mathf.Sqrt(disc)) / q;
                        if (hit < 3.2f) cost += own ? 0.25f / (hit + 0.15f) : 0.75f / (hit + 0.2f) - 0.2f;
                    }
                    if (cost < best) { best = cost; bestYaw = yaw; bestSpeed = sp; }
                }
            }
            w.wantYaw = bestYaw; w.wantSpeed = bestSpeed;
        }

        bool Mine(Walker w, int mover) { foreach (var o in all) if (o.mover == mover) return o.lead == w; return false; }
        static float Bearing(Vector3 d, float or) => d.x * d.x + d.z * d.z > 1e-4f ? Mathf.Atan2(d.x, d.z) : or;
        static float Wrap(float a) { while (a > Mathf.PI) a -= 2 * Mathf.PI; while (a < -Mathf.PI) a += 2 * Mathf.PI; return a; }

        /// <summary>Beside whoever they're with where there's room and nobody's coming; behind them if not.</summary>
        float Follow(Walker w, Leg l, float top, ref Vector3 target)
        {
            var o = w.lead;
            var gap = WalkGraph.Flat(o.at - w.at);
            if (gap.magnitude > 12) { w.lead = null; o.withMe--; w.lane = Lane(); return top; }
            // A doorway takes one at a time: whoever's nearer it goes in, nobody waits for who they're blocking.
            if (l.way.door) return top;
            // Only while they're on the same stretch: round a corner or over a road each goes their own way along it.
            if (w.Crossing) return top;
            if (l.way.crossing || o.legs[o.leg].way != l.way || o.legs[o.leg].back != l.back) return Mathf.Clamp(o.speed + (gap.magnitude - 1.2f) * 0.6f, 0, o.pace * 1.25f + 0.1f);
            float ahead = o.s - w.s;
            bool room = l.way.half > 0.85f && w.side == 1 && o.withMe == 1;
            if (room)
            {
                int n = field.Near(o.at + o.Fwd * 3.5f, 3.5f, near);
                for (int i = 0; i < n; i++) if (near[i].id != w.mover && near[i].id != o.mover) { room = false; break; }
            }
            float want = room ? 0 : 0.95f * (w.side == 1 ? 1 : o.withMe);
            float half = l.way.half - Edge;
            w.lane = room ? (o.off > 0 ? o.off - 0.62f : o.off + 0.62f) : o.off;
            target = Ahead(w, 0.8f + 0.55f * w.speed, Mathf.Clamp(w.lane, -half, half));
            if (o.halted) return Mathf.Max(0, (ahead - 0.7f) * 0.8f);
            return Mathf.Clamp(o.speed + (ahead - want) * 0.7f, 0, o.pace * 1.25f + 0.1f);
        }

        /// <summary>How far outside the ways they may be on (this one, and the next or the last where they join) a point is.</summary>
        float Outside(Walker w, Vector3 q)
        {
            Inside(w, q, out float over, out _);
            return over;
        }

        /// <summary>The nearest allowed point to q.</summary>
        Vector3 Inside(Walker w, Vector3 q, out float over, out int on)
        {
            var best = q; over = float.MaxValue; on = w.leg;
            for (int k = 0; k <= 2; k++)
            {
                int i = k == 0 ? w.leg : k == 1 ? w.leg + 1 : w.leg - 1;
                if (i < 0 || i >= w.legs.Count) continue;
                var l = w.legs[i];
                float s0 = l.from, s1 = l.to;
                if (k == 0) { s0 = Mathf.Max(0, w.s - 2.5f); s1 = Mathf.Min(l.way.len, w.s + 4); }
                else if (k == 1) { if (w.legs[w.leg].to - w.s > 3) continue; s1 = Mathf.Min(l.to, l.from + 3); }
                else { if (w.s - w.legs[w.leg].from > 3) continue; s0 = Mathf.Max(l.from, l.to - 3); }
                // The carriageway isn't theirs till they've looked.
                if (l.way.crossing) { if (!(k == 0 && w.cleared) && k != 2) s1 = Mathf.Min(s1, Mathf.Max(0.01f, l.KerbIn - Before)); if (k == 2) s0 = Mathf.Max(s0, l.KerbOut); }
                float d = l.Project(q, s0, s1, out float s, out float off), half = Mathf.Max(0.02f, l.way.half - Edge);
                // A crossing's ends are on the pavement: only its own line across counts there, not a bulge round it.
                s = Mathf.Clamp(s, s0, s1);
                var c = l.At(s, out var way);
                // Waiting to cross: the line they stand behind is straight, or a crowd edges round it to the brink.
                var p = q; float past = l.way.crossing && k != 2 && !(k == 0 && w.cleared) ? Mathf.Max(0, Vector3.Dot(WalkGraph.Flat(q - c), way)) : 0;
                if (past > 0) p -= way * past;
                d = WalkGraph.Flat(p - c).magnitude;
                float o = Mathf.Max(d - half, past);
                if (o >= over) continue;
                over = o; on = i;
                best = d <= half ? p : c + WalkGraph.Flat(p - c) * (half / d);
            }
            over = Mathf.Max(0, over);
            return best;
        }

        // ---------------------------------------------------------------- crossing the road
        /// <summary>
        /// At the kerb: look, then go if there's time to get over before anything arrives (Highway Code rules 7 and 8; at a
        /// zebra, rule 19, once what's coming can stop). A gap has to be longer than the crossing takes, and more to spare.
        /// </summary>
        void Look(Walker w, Leg x)
        {
            float step = 2 * Dt;
            w.looked += step;
            if (!w.fleeing && w.looked < (x.way.zebra ? 0.3f : 0.6f + (w.taste & 3) * 0.2f)) return;
            w.waited += step;
            bool ok = Clear(w, x, out _);
            // Whoever they're with goes when they do.
            if (ok && w.withMe > 0) foreach (var o in all) if (o.lead == w && WalkGraph.Flat(o.at - w.at).magnitude > 2.5f && w.waited < 8) ok = false;
            if (!ok)
            {
                gaps++;
                // It's never going to stop: somewhere else.
                if (w.waited > 45 && w.lead == null) { w.waited = 0; reroutes++; if (w.leg > 0 && x.way.crossing) TurnBack(w); }
                return;
            }
            w.cleared = true; w.hurry = 1.08f; crossings++;
        }

        void TurnBack(Walker w)
        {
            // Back onto the pavement they came from, and somewhere on this side.
            var l = w.legs[w.leg - 1];
            var way = l.way; float s = l.Along(l.to);
            for (int i = 0; i < 6; i++)
            {
                var to = Pick(hour, w.to, w.at, reach);
                if (to == null) return;
                if (Go(w, way, s, to) && !(w.legs.Count > 1 && w.legs[1].way == null)) return;
            }
        }

        bool Clear(Walker w, Leg x, out float soonest)
        {
            soonest = 99;
            float wide = x.KerbOut - x.KerbIn, takes = (wide + Before + 0.3f) / Mathf.Max(0.8f, w.pace) + 0.5f;
            var mid = x.At((x.KerbIn + x.KerbOut) / 2, out var over);
            var along = new Vector3(over.z, 0, -over.x);
            float half = x.way.half, need = w.fleeing ? takes * 0.5f : takes + (w.waited > 25 ? 0.6f : 1.5f);
            int n = field.Near(mid, 75, cars);
            for (int i = 0; i < n; i++)
            {
                if (cars[i].kind != MoverKind.Car) continue;
                float v = cars[i].velocity.magnitude, px = Vector3.Dot(cars[i].at - mid, along), pz = Vector3.Dot(cars[i].at - mid, over), reachC = cars[i].length / 2 + half;
                if (Mathf.Abs(pz) < wide / 2 + 0.6f && Mathf.Abs(px) < reachC + 0.3f) { soonest = 0; return false; }      // stood on it, or going over it
                if (v < 0.4f) continue;
                float vx = Vector3.Dot(cars[i].velocity, along), vz = Vector3.Dot(cars[i].velocity, over);
                float far = Mathf.Sqrt(px * px + pz * pz);
                // Nearer all the time? (Turning in counts: anything close and closing.)
                float closing = -(px * vx + pz * vz) / Mathf.Max(0.1f, far);
                if (closing < 0.4f) continue;
                float t = Mathf.Max(0, far - reachC) / closing;
                // Will it come through, going on as it is; or could it turn in from here?
                float when = Mathf.Abs(vx) > 0.3f ? Mathf.Max(0, Mathf.Abs(px) - reachC) / Mathf.Abs(vx) : 99;
                bool through = px * vx < 0 && Mathf.Abs(pz + vz * Mathf.Min(when, 8)) < wide / 2 + 1.5f;
                bool turning = far < 22 && closing > v * 0.55f;
                if (!through && !turning) continue;
                if (x.way.zebra)
                {
                    // Coming too fast and too near to stop: let that one go. The rest have to.
                    if (Mathf.Max(0, Mathf.Abs(px) - reachC) > v * 0.9f + v * v / 6 + 1) continue;
                    soonest = t; return false;
                }
                soonest = Mathf.Min(soonest, t);
                if (t < need) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------- moving
        void Move(Walker w)
        {
            // Turn, then go the way they face: slower through a sharp turn, never sideways.
            float turn = Wrap(w.wantYaw - w.yaw), rate = (w.speed < 0.35f ? Turn * 1.35f : Turn) * Dt;
            w.yaw = Wrap(w.yaw + Mathf.Clamp(turn, -rate, rate));
            float want = w.wantSpeed * Mathf.Clamp01(1.25f - Mathf.Abs(turn) * 0.75f);
            if (w.wantSpeed > 0.1f) want = Mathf.Max(want, 0.12f);
            float acc = (want < w.speed ? 2.4f : Accel) * (w.fleeing ? 2 : 1) * Dt;
            w.speed += Mathf.Clamp(want - w.speed, -acc, acc);
            var q = w.at + w.Fwd * (w.speed * Dt);

            // Nobody stands inside anybody: ease apart, a little at a time.
            int n = field.Near(q, 0.75f, near);
            for (int i = 0; i < n; i++)
            {
                if (near[i].id == w.mover || near[i].kind == MoverKind.Car) continue;
                float dx = q.x - near[i].at.x, dz = q.z - near[i].at.z, d = Mathf.Sqrt(dx * dx + dz * dz), r = near[i].radius + Body;
                if (d >= r) continue;
                float push = Mathf.Min((r - d) * 0.6f, 0.02f);
                if (d < 1e-3f) { dx = w.id % 2 == 0 ? 1 : -1; dz = 0; d = 1; }
                q.x += dx / d * push; q.z += dz / d * push;
                // Walking into them: stop pushing.
                if (dx * Mathf.Sin(w.yaw) + dz * Mathf.Cos(w.yaw) < 0) w.speed = Mathf.Min(w.speed, 0.25f);
            }
            if (world.Blocked(q, Body - 0.06f)) 
            {
                // Up against a post: edge round it, on the side with more pavement.
                w.legs[w.leg].At(w.s, out var d);
                var aside = new Vector3(d.z, 0, -d.x) * (w.off > 0 ? -0.018f : 0.018f);
                if (!world.Blocked(w.at, Body - 0.06f)) q = world.Blocked(w.at + aside, Body - 0.06f) ? w.at : w.at + aside;
                else q += aside;
                w.speed = Mathf.Min(w.speed, 0.15f); w.slow = 1.5f;
            }
            // Back inside the pavement: eased, never a jump, and all of a step's nudges together too small to see.
            q = Inside(w, q, out _, out _);
            var step = w.at + w.Fwd * (w.speed * Dt); var nudge = WalkGraph.Flat(q - step); float far = nudge.magnitude;
            if (far > Nudge) q = step + nudge * (Nudge / far);
            if (world.Blocked(q, Body - 0.1f) && !world.Blocked(w.at, Body - 0.1f)) q = w.at;
            q.y = 0;
            w.at = q;
            w.slow -= Dt;
            if (w.Crossing && !w.halted) w.hurry = Mathf.MoveTowards(w.hurry, 1.12f, Dt);
            Track(w);

            // Getting nowhere though they'd like to.
            if (w.halted || w.doing == Doing.Kerb || w.lead != null && (w.lead.halted || w.lead.doing == Doing.Kerb)) { w.stuck = 0; w.stillS = w.s; return; }
            if (Mathf.Abs(w.s - w.stillS) > 0.4f) { w.stuck = 0; w.stillS = w.s; return; }
            w.stuck += Dt;
            if (w.stuck > 2.5f && w.stuck - Dt <= 2.5f) { w.lane = -Mathf.Sign(w.lane == 0 ? 1 : w.lane) * (0.2f + R * 0.5f); if (w.haltS >= 0 && w.haltAs != Doing.Queue) { w.haltS = -1; } }
            // Whoever they were with isn't moving either: on by themselves.
            if (w.stuck > 5 && w.lead != null) { w.lead.withMe--; w.lead = null; w.lane = Lane(); }
            if (w.stuck > 7) { w.stuck = 0; reroutes++; GoOn(w, hour, reach); }
        }

        /// <summary>Where they've got to along their route.</summary>
        void Track(Walker w)
        {
            var l = w.legs[w.leg];
            l.Project(w.at, Mathf.Max(0, w.s - 1.5f), Mathf.Min(l.way.len, w.s + 2), out w.s, out w.off);
            if (w.leg + 1 >= w.legs.Count) return;
            var next = w.legs[w.leg + 1];
            if (l.to - w.s > 1.6f) return;
            float d = next.Project(w.at, next.from, Mathf.Min(next.way.len, next.from + 2.5f), out float s, out float off);
            // On to the next: past the join, or cutting the corner and already on it.
            if (l.to - w.s > 0.06f && !(s > next.from + 0.12f && Mathf.Abs(off) < Mathf.Max(0.1f, next.way.half - Edge) && d <= Mathf.Abs(off) + 0.01f)) return;
            if (w.haltS >= 0 && w.haltLeg == w.leg) return;
            w.leg++; w.s = s; w.off = off; w.stillS = s;
            if (next.way.crossing) { w.cleared = w.fleeing && false; w.looked = w.waited = 0; }
            else if (l.way.crossing) { w.cleared = false; }
            if (!next.way.crossing && !next.way.door && w.lead == null && l.way.crossing) w.lane = Lane();
        }
    }
}
