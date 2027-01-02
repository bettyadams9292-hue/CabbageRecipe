using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Anim;
using HardGraft.Game.Areas;
using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>A passer-by: their body in their walkway's frame, what drives them, and the character drawn.</summary>
    public sealed class Ped : ICivGround
    {
        public CivBody b;
        public CivilianBrain brain;
        public Walkway way;
        public Fighter f;
        public HumanRigView view;
        public PersonLook look;
        public bool mugged, folkDone, strayed;
        /// <summary>What they do, if they're at work (Workers): how far to their next stop, and where they were when that was last counted.</summary>
        public string job; public double nextStop = -1, roundX;
        /// <summary>Who they are (Person), what they're out for, and what they've noticed about you. Pedestrians.Lives.cs.</summary>
        public Person who; public Errand errand; public string moment, why; public Hotspot skipped; public Walkway last; public Ped with; public Pedestrians.Stopping stopping;
        public bool home, spoke, sawYou, patched, dogSaid; public int nextMoment, greeted, bumped, bumps, near, noticed, ringing, told; public float suspects;
        /// <summary>An addict after you: when they started, when they next ask (World.addicts).</summary>
        public int addictSince = -1, nextAsk;
        public Vector3 prevAt, at;
        /// <summary>Crossing over to another pavement (3D: the web game's streets just end).</summary>
        public Walkway crossTo;
        public double crossX, crossZ;
        public int crossDir;
        public float slack;
        /// <summary>Not posed for a while (or ever): the animator would blend from an old pose in front of you.</summary>
        public bool stale = true;
        /// <summary>Their id in Movers.Field, theirs while they're pooled too.</summary>
        public int mover;
        public FightWorld.Actor actor;

        // What's solid, as they see it: their own bench isn't in the way when they're sitting down on it.
        public double MinX => way.MinX; public double MaxX => way.MaxX; public double MinZ => way.MinZ; public double MaxZ => way.MaxZ;
        public bool Blocked(double x, double z, double r) => !Sitting && way.Blocked(x, z, r);
        public bool Sitting => brain != null && brain.standAt != null && brain.activity == "sit" && Math.Abs(b.x - brain.standAt.x) < 1.1 && Math.Abs(b.z - brain.standAt.z) < 1.1;
    }

    /// <summary>
    /// The people about: world/Pedestrians.ts on the open town. The passers-by spawn round you out of sight, walk the
    /// pavements' lanes, stop at hotspots, go in and out of shops, get out of a fight's way, and are gone again behind
    /// you; what each says and does as who they are is World.ts folk() (streetFolk.ts). Mugging them is Mugging.cs.
    ///
    /// They're drawn and animated like the fighters but kept out of the fight sim, so they stay cheap: each is stepped
    /// in its walkway's own frame at the game's 60 Hz by the ported CivilianBrain, posed less often far off, and not
    /// posed at all behind the camera. Their characters are pooled.
    /// </summary>
    public sealed partial class Pedestrians : GameSystem
    {
        static double C(string n) => PeopleData.Num("civilians", n);
        static readonly double PAIR_SHARE = C("PAIR_SHARE"), SHOP_IN = C("SHOP_IN"), SHOP_OUT = C("SHOP_OUT"), SPAWN_MIN = C("SPAWN_MIN"), SPAWN_MAX = C("SPAWN_MAX"), DESPAWN = C("DESPAWN");
        /// <summary>The web camera shows ±9 m with these many people about; the busiest street's number fills TownFolk.count.</summary>
        const double DENSEST = 9;
        const int MAX_PEOPLE = 32;

        public override int Order => 20;

        public readonly List<Ped> civilians = new List<Ped>();
        readonly List<Walkway> ways = new List<Walkway>();
        readonly Dictionary<PersonLook, Stack<(Fighter f, HumanRigView v, int mover)>> pool = new Dictionary<PersonLook, Stack<(Fighter, HumanRigView, int)>>();
        readonly HashSet<PersonLook> about = new HashSet<PersonLook>();
        TownFolk settings;
        Transform root;
        Rng rng = new Rng(77);
        /// <summary>Its own dice, so the street folk never shift loot or a fight (World.folkRng).</summary>
        Rng folkRng = new Rng(4242);
        /// <summary>And the workers' own, for the same reason.</summary>
        Rng workRng = new Rng((uint)(Environment.TickCount * 31 + 7));
        /// <summary>A patrol's on, or there's an officer near enough to see.</summary>
        public bool Patrolled => footPatrol || civilians.Any(c => c.job == "police" && (c.at - Ctx.PlayerPos).sqrMagnitude < 25 * 25);
        int nextId = 50000;
        public int frame { get; private set; }
        float acc;
        Vector3 waysAt;
        string waysFor;
        bool knownSaid, helpedThisTrip;
        /// <summary>The addict you're talking to (their screen is open).</summary>
        public Ped addictTalking;

        // What a street event changes while it's on (World.ts setUpEvent; StreetEvents.cs sets them).
        public double crowdMult = 1, mugCashMult = 1, roughShare, addictShare;
        public bool footPatrol;

        TownFolk Settings => settings != null ? settings : settings = Ctx.world != null ? Ctx.world.GetComponent<TownFolk>() ?? UnityEngine.Object.FindAnyObjectByType<TownFolk>() : null;
        CharacterLibrary Looks => Ctx.world.characters;
        bool Indoors => Ctx.areas.InInterior;
        string District => GameSession.District;

        public override void Boot()
        {
            rng = new Rng((uint)Environment.TickCount);
            root = new GameObject("People about").transform;
            root.SetParent(Ctx.areas.transform, false);
        }

        public override void AreaEntered(string id, string entry, bool interior)
        {
            // A new street is a new visit: they'll say who you are again, and somebody else might patch you up.
            knownSaid = false;
            helpedThisTrip = false;
            crowdMult = mugCashMult = 1;
            roughShare = addictShare = 0;
            footPatrol = false;
            if (interior || waysFor == null || waysFor.StartsWith("in:")) Clear();
            waysFor = null;
        }

        /// <summary>Everyone gone (a door, a new game).</summary>
        public void Clear()
        {
            for (int i = civilians.Count - 1; i >= 0; i--) remove(i);
            ways.Clear();
            waysFor = null;
        }

        // ---------------------------------------------------------------- where they walk
        /// <summary>The walkways round you: the game's own streets' pavements and the town's others; indoors, the room.</summary>
        void SetUpWays()
        {
            var at = Ctx.PlayerPos;
            string key = Indoors ? "in:" + GameSession.Area : "out";
            bool first = key != waysFor;
            if (!first && (Indoors || (at - waysAt).sqrMagnitude < 20 * 20)) return;
            waysFor = key;
            waysAt = at;
            var keep = new Dictionary<string, StreetWay>();
            foreach (var w in ways) if (w is StreetWay s) keep[s.area] = s;
            ways.Clear();
            if (Indoors)
            {
                if (Density(GameSession.Area) > 0 && Ctx.areas.HereFrame != null) Add(new StreetWay(Ctx.areas.HereFrame, Ctx.world.Arena), true);
            }
            else
            {
                float reach = Settings.dropRadius + 30;
                var frames = Ctx.areas.StreetFrames.Where(f => f.Distance(at) < reach).ToList();
                foreach (var f in frames)
                {
                    if (Density(f.id) <= 0) continue;
                    if (keep.TryGetValue(f.id, out var old)) ways.Add(old);
                    else { var w = new StreetWay(f, Ctx.world.Arena); Add(w, true); w.Queues(TownSpot.Near(Ctx.town.Plan, f.World((float)(w.MinX + w.MaxX) / 2, 0), (float)w.Length / 2 + 15), w.MinZ + 0.6, Math.Min(w.MaxZ, w.civMaxZ) - 0.25); }
                }
                var spots = TownSpot.Near(Ctx.town.Plan, at, reach + 10);
                foreach (var line in Ctx.town.PavementLines(at, reach))
                    foreach (var part in OffTheStreets(line, frames))
                    {
                        var w = new LineWay(part, Settings.junctionCut, Ctx.world.Arena);
                        if (w.Length < 6) continue;
                        // As busy, and as rough, as the nearest of the game's streets.
                        var mid = w.World((w.MinX + w.MaxX) / 2, 0);
                        AreaFrame near = null;
                        float bd = float.MaxValue;
                        foreach (var f in frames.Count > 0 ? frames : Ctx.areas.StreetFrames.ToList()) { float d = f.Distance(mid); if (d < bd) { bd = d; near = f; } }
                        w.area = near?.id ?? GameSession.Area;
                        w.district = near?.level.district ?? District;
                        w.Furnish(spots);
                        Add(w, false);
                    }
            }
            // Anyone on a pavement that was measured again: onto the new one where they stand.
            foreach (var c in civilians)
            {
                if (ways.Contains(c.way)) continue;
                c.crossTo = null;
                Walkway best = null;
                float bestOff = 2.5f;
                Vector2 bl = default;
                foreach (var w in ways)
                {
                    var l = w.Local(c.at);
                    if (l.x < w.MinX || l.x > w.MaxX) continue;
                    float off = Vector3.Distance(w.World(l.x, l.y), c.at) + (w.GetType() == c.way.GetType() ? 0 : 1);
                    if (off < bestOff && l.y > w.MinZ - 1 && l.y < w.MaxZ + 1) { bestOff = off; best = w; bl = l; }
                }
                if (best == null) { c.way = null; continue; }
                int dir = Vector3.Dot(c.way.Along(c.b.x), best.Along(bl.x)) >= 0 ? c.brain.dir : -c.brain.dir;
                // Waiting for a bus or looking in a window, they carry on with it.
                bool stood = c.brain.standAt != null && c.brain.spot != null; double until = c.brain.until;
                PutOn(c, best, bl.x, bl.y, dir);
                if (!stood) continue;
                foreach (var h in best.hotspots) if (h.taken < h.slots && Math.Abs(h.x - bl.x) < 0.7 && Math.Abs(h.z - bl.y) < 0.7) { c.brain.claim(h, h.taken, frame); c.brain.until = until; break; }
            }
            for (int i = civilians.Count - 1; i >= 0; i--) if (civilians[i].way == null) remove(i);
            if (first && !Indoors) return;
            // A few people already about when you walk in.
            if (first) for (int i = 0; i < (int)Math.Ceiling(Cap() / 2.0); i++) spawn(true);
        }

        void Add(Walkway w, bool hot)
        {
            if (hot) ((StreetWay)w).SetUpHotspots(() => rng.Next());
            ways.Add(w);
        }

        /// <summary>A pavement line without the stretches the game's own streets lay (their near side is a StreetWay).</summary>
        static IEnumerable<List<Vector3>> OffTheStreets(List<Vector3> line, List<AreaFrame> frames)
        {
            List<Vector3> cur = null;
            bool On(Vector3 p)
            {
                foreach (var f in frames)
                    if (f.Contains(p, 1) && f.Local(p).y < f.c) return true;
                return false;
            }
            for (int i = 0; i < line.Count; i++)
            {
                // Long straights are walked in short steps, so a street alongside part of one takes only its part.
                int n = i == 0 ? 1 : Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(line[i - 1], line[i]) / 6f));
                for (int k = 1; k <= n; k++)
                {
                    var p = i == 0 ? line[0] : Vector3.Lerp(line[i - 1], line[i], k / (float)n);
                    if (On(p)) { if (cur != null && cur.Count > 1) yield return cur; cur = null; }
                    else (cur ??= new List<Vector3>()).Add(p);
                }
            }
            if (cur != null && cur.Count > 1) yield return cur;
        }

        static double Density(string area) => (double?)PeopleData.Get("civilians", "CIVILIAN_DENSITY")?[area] ?? 0;

        /// <summary>How many people there should be: the street's usual, for the hour and the day.</summary>
        int Cap()
        {
            string area = GameSession.Area;
            double usual = Density(area);
            if (usual <= 0) return 0;
            double cap = Math.Max(1, usual * GameClock.crowdShare(GameClock.clockOf(), area) * crowdMult);
            return Mathf.Min(MAX_PEOPLE, PeopleData.Round(Indoors ? cap : cap * Settings.count / DENSEST));
        }

        // ---------------------------------------------------------------- the loop
        public override void Tick(float dt)
        {
            if (Ctx.world == null || Ctx.Player == null || Settings == null || Looks == null || Looks.others.Length == 0) return;
            mugs?.Tick();
            SetUpWays();
            acc = Mathf.Min(acc + dt, 0.1f);
            while (acc >= K.DT)
            {
                acc -= K.DT;
                Step();
            }
            Draw(dt, acc / K.DT);
        }

        bool Fighting => Ctx.areas.FightOn || Ctx.world.Sim.fighters.Any(e => e.team == "enemy" && !e.IsKO);

        /// <summary>One 60 Hz step for everyone (Pedestrians.update, then the movement Fighter.step would do).</summary>
        void Step()
        {
            frame++;
            var sim = Ctx.world.Sim;
            var p = Ctx.Player;
            var at = Ctx.PlayerPos;
            bool active = Ctx.areas.FightOn;
            bool calm = !active && !GameSession.Locked && !Fighting;
            Gather(sim);

            bool known = PeopleGlue.HeatHere.street >= PeopleGlue.KNOWN_FACE_HEAT;
            if (known && !knownSaid && civilians.Count > 0)
            {
                knownSaid = true;
                GameSession.Toast("Known face: people round here know you for muggings. The nervy ones keep their distance.", "warn");
            }

            foreach (var c in civilians)
            {
                if (c.crossTo != null) { Cross(c); continue; }
                var pl = c.way.Local(at);
                bool nearMe = (c.at - at).sqrMagnitude < 100;
                if (calm) c.brain.calm(frame);
                else if (frame % 10 == c.b.id % 10 && !c.mugged && Stretch(c, sim, out double lo, out double hi)) c.brain.clearOf(lo, hi, frame);
                if (known && calm && nearMe && frame % 15 == c.b.id % 15 && c.brain.temper != "steady" && c.brain.activity != "flee" && Math.Abs(c.b.x - pl.x) < 2.4 && Math.Abs(c.b.z - pl.y) < 1.6) c.brain.react(pl.x, frame);
                if (c.brain.seek != null) { c.brain.seek.x = pl.x; c.brain.seek.z = pl.y; }
                if (nearMe || c.addictSince >= 0) folk(c, pl, calm);
                if (c.who == null && c.job == null) Stop(c); else if (c.job != null && calm && c.stopping == null) Workers.Tick(c, frame, workRng.Next); Live(c, pl, calm);
                c.brain.think(frame);
            }
            if (squareUp != null) { var c = squareUp; squareUp = null; if (civilians.Contains(c)) Mugs.Square(c); }
            Natter(); Ringing(); SayDue(); Patrol(calm);

            foreach (var c in civilians)
            {
                // Crossing a road, Cross has already moved them and kept where they were. Setting it again here made
                // them look stood still: they slid over sideways, not turning or walking.
                if (c.crossTo != null) continue;
                c.prevAt = c.at;
                c.b.Step(K.DT);
                Settle(c, p, at);
                c.at = c.way.World(c.b.x, c.b.z);
            }

            // Cars, and everyone else, see them.
            var field = Movers.Field;
            if (field != null)
                foreach (var c in civilians)
                    field.Report(new Mover { id = c.mover, kind = MoverKind.Person, at = c.at, velocity = (c.at - c.prevAt) / K.DT, radius = K.BODY_RADIUS });

            for (int i = civilians.Count - 1; i >= 0; i--)
            {
                var c = civilians[i];
                if (c.crossTo != null) continue;
                // Gone into a shop: through the door and off the street.
                if (c.brain.arrived)
                {
                    GoneIn(c);
                    foreach (var o in civilians) if (o.brain.follow == c.brain) o.brain.parted();
                    remove(i);
                    continue;
                }
                if (c.home && c.brain.standAt == null && !Seen(c.at, 1)) { remove(i); continue; }
                if ((c.b.x <= c.way.MinX + 0.3 && c.brain.dir < 0) || (c.b.x >= c.way.MaxX - 0.3 && c.brain.dir > 0)) if (EndOfWay(c)) remove(i);
            }

            // Now and then a walker heading towards an open shop goes in (each thinks about each door once).
            if (calm && frame % 20 == 0)
                foreach (var c in civilians)
                {
                    var br = c.brain;
                    if (c.crossTo != null || br.activity != "walk" || br.goal != null || br.standAt != null || br.follow != null || br.kind == "addict" || c.job != null || c.who != null) continue;
                    foreach (var d in c.way.Doors)
                    {
                        double ahead = (d.x - c.b.x) * br.dir;
                        if (ahead < 2 || ahead > 9 || br.considered.Contains(d.x)) continue;
                        br.considered.Add(d.x);
                        if (PeopleData.hash01("shopper:" + c.b.id + ":" + PeopleData.Js(d.x) + ":" + GameSession.Trips) < SHOP_IN) br.goal = new CivilianBrain.Goal { x = d.x, z = d.z };
                        break;
                    }
                }

            if (frame % 30 != 0) return;
            Buses();
            int cap = Cap();
            for (int i = civilians.Count - 1; i >= 0; i--)
            {
                float d = Vector3.Distance(civilians[i].at, at);
                bool unseen = !Seen(civilians[i].at, 1);
                if (d > (Indoors ? 1e9f : Settings.dropRadius) || (civilians.Count > cap && unseen && d > DESPAWN)) remove(i);
            }
            if (!active && !GameSession.Locked)
                // The town fills over a second or two when you arrive, then a body at a time.
                for (int n = 0; n < (civilians.Count < cap / 2 ? 3 : 1) && civilians.Count < cap; n++) spawn(false);
        }

        readonly Dictionary<int, int> called = new Dictionary<int, int>();
        /// <summary>How many have got on and off, for the checks.</summary>
        public int Boarded { get; private set; } public int Alighted { get; private set; }
        public int QueuePlaces => ways.Sum(w => w.hotspots.Count(h => h.kind == "queue"));

        /// <summary>A bus in at a stop: whoever was waiting there gets on at its front door, and somebody may get off.</summary>
        void Buses()
        {
            var sim = Traffic.TrafficSystem.Now?.Sim;
            if (Indoors || sim == null) return;
            for (int i = 0; i < sim.count; i++)
            {
                var bus = sim.cars[i];
                if (!bus.bus || bus.dwell < 0.8f || bus.v > 0.2f) continue;
                if (called.TryGetValue(bus.moverId, out int last) && frame - last < 60 * 25) continue;
                called[bus.moverId] = frame;
                var h = bus.Heading; var door = bus.front + h * (bus.nose - 0.9f) + new Vector3(-h.z, 0, h.x) * (bus.m.size.x / 2 + 0.6f);
                foreach (var c in civilians)
                {
                    if (c.crossTo != null || c.brain.spot == null || c.brain.spot.kind != "queue" || (c.at - door).sqrMagnitude > 49) continue;
                    var l = c.way.Local(door);
                    c.brain.release();
                    c.brain.dir = l.x >= c.b.x ? 1 : -1;
                    c.brain.goal = new CivilianBrain.Goal { x = l.x, z = c.way is StreetWay ? Math.Min(l.y, Math.Min(c.way.MaxZ, c.way.civMaxZ) - 0.2) : Math.Max(-0.8, Math.Min(0.75, l.y)) };
                    Boarded++;
                }
                if (civilians.Count >= MAX_PEOPLE || rng.Next() > 0.65) continue;
                foreach (var w in ways)
                {
                    var l = w.Local(door);
                    if (l.x < w.MinX + 1 || l.x > w.MaxX - 1 || (w is LineWay ? Mathf.Abs(l.y) > 2 : l.y < w.MinZ || l.y > Math.Min(w.MaxZ, w.civMaxZ) + 1.5)) continue;
                    double z = w is LineWay ? Math.Max(-0.8, Math.Min(0.75, l.y)) : Math.Min(l.y, Math.Min(w.MaxZ, w.civMaxZ) - 0.3), x = l.x + 0.7;
                    if ((w.World(x, z) - door).sqrMagnitude > 4 || w.Blocked(x, z, 0.3)) continue;
                    var c = Make(w, x, z, "ordinary");
                    if (c != null) { c.brain.dir = rng.Next() < 0.5 ? 1 : -1; Alighted++; }
                    break;
                }
            }
        }

        /// <summary>Everyone each walkway's people step round: each other, you, the crew, whoever's fighting, the people stood about.</summary>
        void Gather(Simulation sim)
        {
            foreach (var w in ways) w.bodies.Clear();
            foreach (var c in civilians) if (c.crossTo == null) c.way.bodies.Add(c.b);
            foreach (var f in sim.fighters)
            {
                var at = GameData.ToUnity(f.pos);
                foreach (var w in ways)
                {
                    if (w.bodies.Count == 0) continue;
                    var l = w.Local(at);
                    if (l.x < w.MinX - 3 || l.x > w.MaxX + 3 || l.y < w.MinZ - 2 || l.y > w.MaxZ + 2) continue;
                    if (w is LineWay && Vector3.Distance(w.World(l.x, l.y), new Vector3(at.x, 0, at.z)) > 1.5f) continue;
                    var ux = w.Along(l.x);
                    var uz = w.Across(l.x);
                    w.bodies.Add(new CivBody { id = f.id, x = l.x, z = l.y, vx = f.vel.x * ux.x + f.vel.z * ux.z, vz = f.vel.x * uz.x + f.vel.z * uz.z, ghost = f.ghost, isKO = f.IsKO, neutral = f.team == "neutral" });
                }
            }
        }

        /// <summary>
        /// The stretch of their pavement the fight takes up (you, everyone in it, the police and your crew), as it moves.
        /// False if the fight's nowhere near it.
        /// </summary>
        bool Stretch(Ped c, Simulation sim, out double lo, out double hi)
        {
            lo = double.PositiveInfinity;
            hi = double.NegativeInfinity;
            var me = Ctx.PlayerPos;
            foreach (var f in sim.fighters)
            {
                if (f.team == "neutral" || f.IsKO && f != Ctx.Player) continue;
                var at = GameData.ToUnity(f.pos);
                if (f.team == "enemy" && Vector3.Distance(at, me) > 14) continue;
                var l = c.way.Local(at);
                // On the road in front of them counts; the next street over doesn't.
                if (Vector3.Distance(c.way.World(l.x, Math.Max(c.way.MinZ, Math.Min(c.way.MaxZ, l.y))), new Vector3(at.x, 0, at.z)) > 5) continue;
                lo = Math.Min(lo, l.x);
                hi = Math.Max(hi, l.x);
            }
            return lo <= hi;
        }

        /// <summary>Walkers passing a free hotspot sometimes stop there (one leading a pair stops with their friend, or not at all).</summary>
        void Stop(Ped c)
        {
            var br = c.brain;
            if (br.activity != "walk" || br.follow != null || br.goal != null || br.seek != null || frame % 20 != c.b.id % 20 || c.way.hotspots.Count == 0) return;
            var mate = br.friend != null ? civilians.FirstOrDefault(q => q.b == br.friend && q.way == c.way && q.crossTo == null) : null;
            int need = mate != null ? 2 : 1;
            Hotspot h = null;
            foreach (var s in c.way.hotspots)
                if (s.slots - s.taken >= need && (mate == null || s.kind == "chat" || s.kind == "group") && Math.Abs(s.x - c.b.x) < 0.6) { h = s; break; }
            if (h == null || rng.Next() >= 0.35) return;
            foreach (var o in c.way.bodies)
            {
                if (o == c.b || (mate != null && o == mate.b) || Math.Abs(o.x - h.x) >= 0.5 || Math.Abs(o.z - h.z) >= 0.4) continue;
                if (!civilians.Any(q => q.b == o && q.brain.spot == h)) return;
            }
            br.claim(h, h.taken, frame);
            if (mate == null) return;
            mate.brain.parted();
            mate.brain.claim(h, h.taken, frame);
            // They leave together too: the stop ends for both at once.
            mate.brain.until = br.until;
        }

        const double PUSH_DISTANCE = 0.6;

        /// <summary>Simulation.separate and arena.clamp, for someone who isn't in the sim: round bodies, a nudge a step, the passer-by giving way.</summary>
        void Settle(Ped c, Fighter p, Vector3 me)
        {
            var b = c.b;
            if (!b.ghost)
                foreach (var o in c.way.bodies)
                {
                    if (o == b || o.isKO || o.ghost) continue;
                    double ex = o.x - b.x, ez = o.z - b.z;
                    double d2 = ex * ex + ez * ez;
                    if (d2 >= PUSH_DISTANCE * PUSH_DISTANCE) continue;
                    double d = Math.Sqrt(d2);
                    double nx = d > 1e-4 ? ex / d : b.id < o.id ? 1 : -1, nz = d > 1e-4 ? ez / d : 0;
                    double push = Math.Min(PUSH_DISTANCE - d, 0.12) * (o.neutral ? 0.5 : 0.85);
                    b.x -= nx * push;
                    b.z -= nz * push;
                }
            b.x = Math.Max(c.way.MinX, Math.Min(c.way.MaxX, b.x));
            // A bench stands beside the path: they step off to it and back on, never jumping.
            // The police come off the pavement for you, as far as the other side of the road, and walk back after.
            bool after = c.stopping != null, was = c.brain.offKerb; double far = after ? 12 : 0, z = Math.Max(c.way.MinZ - far, Math.Min(c.way.MaxZ + far, b.z)); c.brain.offKerb = after; if (was && !after || c.strayed) { c.strayed = z != b.z; z = b.z + Math.Max(-0.03, Math.Min(0.03, z - b.z)); }
            if (c.way is LineWay && z != b.z) z = c.brain.standAt != null && c.brain.activity == "sit" ? b.z : b.z + Math.Max(-0.03, Math.Min(0.03, z - b.z));
            b.z = z;
            if (c.Sitting || (c.at - me).sqrMagnitude > 45 * 45) return;
            if (!c.way.Blocked(b.x, b.z, K.BODY_RADIUS)) return;
            var w = c.way.World(b.x, b.z);
            var v = new V3(w.x, 0, w.z);
            Ctx.world.Arena.Clamp(ref v, K.BODY_RADIUS, true);
            var l = c.way.Local(new Vector3(v.x, 0, v.z));
            b.x = l.x;
            b.z = l.y;
        }

        // ---------------------------------------------------------------- pavement to pavement (3D only)
        /// <summary>
        /// The web game's street ends and its walkers go with it. Here the town carries on: over to the nearest pavement
        /// that starts near this end, with nothing solid between, or back the way they came. True: gone (indoors, out of the door).
        /// </summary>
        bool EndOfWay(Ped c)
        {
            if (Indoors)
            {
                // The end of the room: turn back, unless you couldn't see them go.
                if (!Seen(c.at, 1) && rng.Next() < 0.5) return true;
                c.brain.dir = -c.brain.dir;
                return false;
            }
            Walkway best = null;
            double bx = 0;
            float bs = float.MaxValue;
            var from = c.at + Vector3.up;
            foreach (var w in ways)
            {
                if (w == c.way || w.Length < 4) continue;
                // Either end of it, or (a pavement you come out alongside) the nearest part of it.
                var l = w.Local(c.at);
                foreach (double x in new[] { w.MinX + 0.5, w.MaxX - 0.5, Math.Max(w.MinX + 0.5, Math.Min(w.MaxX - 0.5, l.x)) })
                {
                    var to = w.World(x, w.lanes[0]);
                    float d = Vector3.Distance(to, c.at);
                    if (d < 0.2f || d >= 22) continue; float score = Suits(c, w, x, d); if (score >= bs) continue;
                    // On, not back past where they came from.
                    if (Vector3.Dot(to - c.at, c.way.Along(c.b.x) * c.brain.dir) < -4) continue;
                    if (Physics.Linecast(from, to + Vector3.up, Ctx.world.solid, QueryTriggerInteraction.Ignore)) continue;
                    bs = score; best = w; bx = x;
                }
            }
            if (best == null || (c.brain.activity != "flee" && c.errand?.to == null && rng.Next() < 0.15))
            {
                c.brain.dir = -c.brain.dir;
                return false;
            }
            int dir = c.errand?.to != null ? Nearer(best, bx, c.errand.to.Value) : bx < best.MinX + 1 ? 1 : bx > best.MaxX - 1 ? -1 : rng.Next() < 0.5 ? 1 : -1;
            double z = best.lanes[(int)(rng.Next() * best.lanes.Length)];
            var mate = c.brain.friend != null ? civilians.FirstOrDefault(q => q.b == c.brain.friend) : null;
            Send(c, best, bx, z, dir);
            if (mate != null && mate.way == c.way && mate.crossTo == null && Vector3.Distance(mate.at, c.at) < 4) Send(mate, best, bx, z + (z > best.lanes[0] ? -0.58 : 0.58), dir);
            return false;
        }

        static void Send(Ped c, Walkway to, double x, double z, int dir)
        {
            c.brain.release0(); c.last = c.way;
            c.crossTo = to; c.crossX = x; c.crossZ = z; c.crossDir = dir;
        }

        void Cross(Ped c)
        {
            c.prevAt = c.at;
            var to = c.crossTo.World(c.crossX, c.crossZ);
            var d = to - c.at;
            d.y = 0;
            float step = (float)(2.6 * 1.04 * c.b.stroll * c.b.hurry * K.DT);
            if (d.magnitude <= step)
            {
                PutOn(c, c.crossTo, c.crossX, c.crossZ, c.crossDir);
                c.at = to;
                return;
            }
            // Wait for you to get out of the way rather than walking through you.
            var me = Ctx.PlayerPos - c.at;
            me.y = 0;
            if (me.sqrMagnitude < 0.64f && Vector3.Dot(me, d) > 0) { c.at += Vector3.Cross(Vector3.up, me).normalized * step * 0.7f; return; }
            c.at += d.normalized * step;
        }

        static void PutOn(Ped c, Walkway w, double x, double z, int dir)
        {
            c.brain.release0();
            c.way = w;
            c.crossTo = null;
            c.b.x = x; c.b.z = z; c.b.vx = c.b.vz = 0;
            c.brain.moved(z, dir, w.civMaxZ);
        }

        // ---------------------------------------------------------------- coming and going
        /// <summary>Is a body at this point on the screen (within sight, not just in front)?</summary>
        static bool Seen(Vector3 at, float margin)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            var v = cam.WorldToViewportPoint(at + Vector3.up);
            float m = 0.05f * margin;
            return v.z > 0 && v.x > -m && v.x < 1 + m && v.y > -m - 0.2f && v.y < 1.2f + m;
        }

        /// <summary>Pedestrians.spawn: stood at a hotspot already, out of a shop door, or walking in from up or down the street.</summary>
        void spawn(bool arriving)
        {
            if (ways.Count == 0) return;
            if (ComeOut()) return;
            var me = Ctx.PlayerPos;
            string work = null;
            float near = Indoors ? (arriving ? 3 : 6) : Settings.spawnNear, far = Indoors ? 200 : Settings.spawnFar;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                var way = PickWay();
                double x, z;
                Hotspot spot = null;
                string job = Indoors ? null : work ??= Workers.Pick(workRng.Next, civilians, footPatrol) ?? "";
                if (job == "") job = null;
                // Some are out for the bus: a stop anywhere about, not only on the pavement that came up.
                if (!Indoors && ((rng.Next() < 0.2 && job == null) || Workers.At(job) == "queue"))
                {
                    int seen = 0;
                    foreach (var w in ways) foreach (var h in w.hotspots) if (h.kind == "queue" && h.taken < h.slots && InRange(w.World(h.x, h.z), me, near, far, arriving) && rng.Next() * ++seen < 1) { way = w; spot = h; }
                }
                (double x, double z)? door = null;
                var free = way.hotspots.Where(h => h.taken < h.slots && InRange(way.World(h.x, h.z), me, near, far, arriving)).ToList();
                if (Workers.At(job) == "door" && (spot = Workers.Post(way, workRng.Next)) == null) { if (attempt > 6) work = ""; continue; }
                if (spot != null && spot.kind == "work" && !InRange(way.World(spot.x, spot.z), me, near, far, arriving)) continue;
                if (spot == null && job == null && free.Count > 0 && rng.Next() < 0.5) spot = free[(int)(rng.Next() * free.Count)];
                if (spot == null && job == null && rng.Next() < SHOP_OUT)
                {
                    // Out of a shop door, near enough to see them step out: they come through it, so being seen is fine.
                    var doors = way.Doors.Where(d => { float q = Vector3.Distance(way.World(d.x, d.z), me); return q > 2.5f && q < 60; }).ToList();
                    if (doors.Count > 0) door = doors[(int)(rng.Next() * doors.Count)];
                }
                if (spot != null) { x = spot.x; z = spot.z; }
                else if (door != null) { x = door.Value.x; z = door.Value.z; }
                else
                {
                    x = way.MinX + 0.5 + rng.Next() * (way.Length - 1);
                    z = way.lanes[(int)Math.Floor(rng.Next() * way.lanes.Length)];
                    if (!InRange(way.World(x, z), me, near, far, arriving)) continue;
                }
                if (spot?.kind != "sit" && way.Blocked(x, z, 0.3)) continue;
                var at = way.World(x, z);
                if (civilians.Any(o => (o.at - at).sqrMagnitude < 0.8f * 0.8f)) continue;
                string wear = Workers.Wears(job, workRng.Next());
                // The bus queue's for people catching one, and a bench for whoever's time is their own.
                var c = Make(way, x, z, job == null ? null : "ordinary", job, wear);
                if (c == null) return;
                var br = c.brain;
                if (spot != null) { br.claim(spot, spot.taken, frame); if (spot.kind == "work") br.until = frame + 60 * Workers.Stay(job, workRng.Next); }
                else if (door != null)
                {
                    br.dir = rng.Next() < 0.5 ? 1 : -1;
                    br.considered.Add(door.Value.x);
                }
                if (Ctx.areas.FightOn) br.react(way.Local(me).x, frame);
                // Some are out together: a friend walking alongside, at their pace.
                if (spot == null && door == null && br.kind != "addict" && civilians.Count < Cap() + (job != null ? 1 : 0) && (job != null ? Workers.Pairs(job) : rng.Next() < PAIR_SHARE))
                {
                    int side = z + 0.58 < way.lanes[way.lanes.Length - 1] + 0.3 ? 1 : -1;
                    double z2 = z + side * 0.58;
                    if (!way.Blocked(x, z2, 0.3) && z2 < way.civMaxZ && z2 > way.MinZ + 0.25)
                    {
                        var c2 = Make(way, x, z2, br.kind == "rough" ? "rough" : "ordinary", job, job == "works" ? Workers.Wears(job, workRng.Next()) : wear, Mate(c));
                        if (c2 != null)
                        {
                            c2.b.stroll = c.b.stroll;
                            c2.brain.dir = br.dir;
                            c2.brain.follow = br;
                            c2.brain.followSide = side;
                            c2.brain.friend = c.b;
                            br.friend = c2.b;
                        }
                    }
                }
                return;
            }
        }

        static bool InRange(Vector3 at, Vector3 me, float near, float far, bool arriving)
        {
            float d = Vector3.Distance(at, me);
            if (d < near || d > far) return false;
            return arriving || d > 70 || !Seen(at, 1);
        }

        /// <summary>A walkway to put someone on: the longer and the busier, the likelier.</summary>
        Walkway PickWay()
        {
            double total = 0;
            foreach (var w in ways) total += Weight(w);
            double pick = rng.Next() * total;
            foreach (var w in ways) { pick -= Weight(w); if (pick <= 0) return w; }
            return ways[ways.Count - 1];
        }

        static double Weight(Walkway w) => w.Length * (w is StreetWay ? 2.5 : 1) * Math.Max(1, Density(w.area));

        Ped Make(Walkway way, double x, double z, string kind, string job = null, string wear = null, Person who = null)
        {
            int seed = (int)Math.Floor(rng.Next() * 1e6);
            who ??= Cast(job, way.World(x, z), way.area, roughShare > 0 && rng.Next() < roughShare); if (who != null) seed = 7000 + who.id; else if (job == null && Folk != null && Folk.All.Count > 0) return null;   // nobody's up who'd be out: a quiet street, not a stranger with no name
            var r = new Rng((uint)seed);
            // One of the regulars: somebody not about already, if there is one.
            var look = who?.look ?? PeopleLooks.Passer(Looks, seed, l => !about.Contains(l)) ?? PeopleLooks.Passer(Looks, seed);
            if (look == null) return null;
            // Who they are (streetFolk.ts), from their own seed so it never shifts anyone else's walk.
            kind ??= !PeopleGlue.EssentialDone ? "ordinary"
                : PeopleData.hash01("drunk:" + seed) < roughShare ? "rough"
                : PeopleData.hash01("addict:" + seed) < addictShare ? "addict"
                : StreetFolk.folkKind(way.district, PeopleData.hash01("folk:" + seed));
            var (lo, hi) = StreetFolk.STROLL(kind);
            var c = new Ped { way = way, look = look, job = job, roundX = x, who = who };
            if (pool.TryGetValue(look, out var spare) && spare.Count > 0)
            {
                (c.f, c.view, c.mover) = spare.Pop();
                c.f.ambientPose = null; c.f.activity = null; c.f.yawOverride = null;
                c.f.state = "idle";
                c.view.gameObject.SetActive(true);
            }
            else
            {
                int id = nextId++;
                var names = PeopleGlue.GruntNames(look.Female);
                c.f = new Fighter(new FighterConfig { id = id, name = names[id % names.Length], team = "neutral", attributes = Attributes.All(4), level = 1, style = GameData.Combat.Style("street") });
                c.f.background = true;
                c.mover = MoverIds.New();
                c.view = HumanRigView.Create(c.f, look.entry.prefab, look.entry.info.text);
                c.view.transform.SetParent(root, true);
            }
            if (who != null) { c.f.name = who.name; c.view.Stand(who.Tall); c.view.Dress(who.Dressed(c.view.Own, wear, GameClock.clockOf(), Rain, s => civilians.Any(o => o.who?.wearing != null && o.job == null && o.who.wearing.Sign == s))); } else { var names = PeopleGlue.GruntNames(look.Female); c.f.name = names[c.f.id % names.Length]; c.view.Wear(wear); }
            c.b = new CivBody { id = c.f.id, x = x, z = z, stroll = lo + r.Next() * (hi - lo) };
            if (job != null) c.b.stroll *= Workers.Pace(job);
            c.brain = new CivilianBrain(c.b, c, r, way.lanes, "walk", () => c.way.bodies, way.civMaxZ) { kind = kind };
            // Trouble's an officer's business: they don't run from it.
            if (job == "police") c.brain.temper = "nosy"; else if (job == "guard") c.brain.temper = "steady";
            c.at = c.prevAt = way.World(x, z); SetOff(c, c.at);
            var fwd = way.Along(x) * c.brain.dir;
            c.f.fwd = new V2(fwd.x, fwd.z);
            Place(c, c.at);
            about.Add(look);
            civilians.Add(c);
            return c;
        }

        void remove(int i)
        {
            var c = Drop(i);
            if (c.view == null) return;
            c.view.gameObject.SetActive(false);
            if (!pool.TryGetValue(c.look, out var s)) pool[c.look] = s = new Stack<(Fighter, HumanRigView, int)>();
            s.Push((c.f, c.view, c.mover));
        }

        /// <summary>Off the street's list, their character still there (they've gone into a fight, or remove pools it).</summary>
        public Ped Drop(int i)
        {
            var c = civilians[i];
            c.brain.release();
            c.brain.parted();
            foreach (var o in civilians) { if (o.brain.follow == c.brain) o.brain.parted(); if (o.brain.friend == c.b) o.brain.friend = null; }
            if (addictTalking == c) addictTalking = null;
            Hush(c);
            Movers.Field?.Remove(c.mover);
            about.Remove(c.look);
            civilians.RemoveAt(i);
            return c;
        }

        // ---------------------------------------------------------------- drawing them
        static void Place(Ped c, Vector3 at)
        {
            var v = new V3(at.x, 0, at.z);
            // pos and prevPos alike, so the animator's own interpolation leaves them exactly here.
            c.f.pos = v; c.f.prevPos = v; c.f.drawPos = v;
        }

        void Draw(float dt, float alpha)
        {
            var me = Ctx.PlayerPos;
            var cam = Camera.main;
            int tick = Time.frameCount;
            foreach (var c in civilians)
            {
                var at = Vector3.Lerp(c.prevAt, c.at, alpha);
                Place(c, at);
                var moved = c.at - c.prevAt;
                moved.y = 0;
                bool walking = moved.sqrMagnitude > 1e-6f;
                c.f.vel = walking ? new V3(moved.x / K.DT, 0, moved.z / K.DT) : default;
                c.f.state = walking ? "walk" : "idle";
                c.f.running = c.b.hurry > 1.5 && walking;
                c.f.ambientPose = c.crossTo == null ? c.brain.pose : null;
                c.f.fwd = Facing(c, moved, walking);
                // Speaking, the fight world draws them (it gives the HUD their bubble); it lets them go when they've said it.
                if (c.actor != null && c.actor.say != null)
                {
                    if (Time.time <= c.actor.sayUntil) { c.slack = 0; continue; }
                    Hush(c);
                }
                c.slack += dt;
                float d2 = (at - me).sqrMagnitude;
                // Behind the camera nobody's posed; far off, a person is a few pixels high: every third frame, staggered.
                if (cam != null && d2 > 36 && !Seen(at, 3)) { if (c.slack > 0.5f) { c.stale = true; c.slack = 0.5f; } continue; }
                if (d2 > 45 * 45 && (tick + c.b.id) % 3 != 0) continue;
                // Settled into what they're doing before they're seen, not blending out of a pose from long ago.
                if (c.stale)
                {
                    c.stale = false;
                    var v = new Vector3(c.f.vel.x, 0, c.f.vel.z);
                    for (int k = 8; k > 0; k--) { Place(c, at - v * (0.05f * k)); c.view.Render(0.05f, Time.time - 0.05f * k, 0); }
                    Place(c, at);
                    c.slack = 0.05f;
                }
                c.view.Render(c.slack, Time.time, 0);
                c.slack = 0;
            }
        }

        /// <summary>
        /// Which way they face. The web game has left and right; here someone looking in a window faces the shop, someone
        /// on a bench faces the road, and people chatting face each other.
        /// </summary>
        V2 Facing(Ped c, Vector3 moved, bool walking)
        {
            if (walking) { var h = moved.normalized; return new V2(h.x, h.z); }
            if (c.crossTo != null) return c.f.fwd;
            if (c.brain.seek != null)
            {
                var to = Ctx.PlayerPos - c.at;
                to.y = 0;
                if (to.sqrMagnitude > 0.01f) { to.Normalize(); return new V2(to.x, to.z); }
            }
            Vector3 d;
            var sp = c.brain.standAt != null ? c.brain.spot : null;
            if (sp != null && (sp.lookX != 0 || sp.lookZ != 0)) return new V2(sp.lookX, sp.lookZ);
            if (c.brain.pose == "browse") d = -c.way.Across(c.b.x);
            else if (c.brain.pose == "sit") d = c.way.Across(c.b.x);
            else if (c.brain.standAt != null || c.brain.activity == "watch") d = c.way.Along(c.b.x) * c.b.facing;
            else return c.f.fwd;
            return new V2(d.x, d.z);
        }

        // ---------------------------------------------------------------- what they say
        /// <summary>A bubble over their head (enemy:say → Hud.speech).</summary>
        public void Say(Ped c, string text)
        {
            c.actor ??= new FightWorld.Actor { fighter = c.f, human = c.view };
            if (!Ctx.world.Actors.Contains(c.actor)) Ctx.world.Actors.Add(c.actor);
            if (Ctx.hud != null) Ctx.hud.Speech(c.actor, "", text);
        }

        void Hush(Ped c)
        {
            if (c.actor == null) return;
            c.actor.say = null;
            Ctx.world.Actors.Remove(c.actor);
        }

        void folkSay(Ped c, IReadOnlyList<string> lines) => Say(c, PeopleData.Pick(lines, folkRng.Next()));

        /// <summary>Everyone about takes it as trouble at a point (civilians.react from Jobs, Dealing, an ambush).</summary>
        public void ReactAll(Vector3 at, float within = float.MaxValue)
        {
            foreach (var c in civilians)
            {
                if (c.crossTo != null) continue;
                float d = Vector3.Distance(c.at, at);
                if (d > Mathf.Min(within, 13)) continue;
                c.brain.react(c.way.Local(at).x, frame);
            }
        }

        /// <summary>World.ts folk: what each kind does with you about (only while things are calm and you're on foot).</summary>
        void folk(Ped c, Vector2 pl, bool calm)
        {
            var k = c.brain.kind;
            double dx = Math.Abs(c.b.x - pl.x), dz = Math.Abs(c.b.z - pl.y);
            string name = PeopleGlue.PlayerName;
            if (k == "ordinary")
            {
                // Ordinary folk say nothing to a stranger; once they know your name (progress/reputation.ts) they do.
                if (!calm || c.folkDone || c.mugged || c.brain.activity == "flee") return;
                if (dx > 1.4 || dz > 1.0) return;
                c.folkDone = true;
                if (Reputation.tierOf(Reputation.repIn()) == "unknown") return;
                var g = Reputation.greeting(Reputation.repIn(), name, folkRng.Next());
                if (g != null && folkRng.Next() < 0.45) folkSay(c, new[] { g });
                return;
            }
            bool busy = !calm || PeopleGlue.Busy || GameSession.Locked || c.brain.activity == "flee" || c.mugged;
            if (busy)
            {
                if (c.brain.seek != null) addictLeaves(c, null);
                return;
            }
            if (k == "addict")
            {
                if (c.folkDone || addictTalking == c) return;
                if (c.addictSince < 0)
                {
                    if (dx < StreetFolk.ADDICT_NOTICE && dz < StreetFolk.ADDICT_NOTICE && frame % 30 == c.b.id % 30)
                    {
                        c.addictSince = frame;
                        c.nextAsk = frame + 40;
                        c.brain.seek = new CivBody { x = pl.x, z = pl.y };
                    }
                    return;
                }
                if (frame >= c.nextAsk && dx < 2.4 && dz < 2.4)
                {
                    folkSay(c, StreetFolk.Lines("ADDICT_ASKS"));
                    c.nextAsk = frame + (int)(StreetFolk.ADDICT_ASK_EVERY * K.SIM_HZ);
                }
                if (frame - c.addictSince > StreetFolk.ADDICT_GIVE_UP * K.SIM_HZ || dx > 14 || dz > 14) addictLeaves(c, StreetFolk.Lines("ADDICT_GAVE_UP"));
                return;
            }
            if (c.folkDone || dx > 1.4 || dz > 1.0) return;
            c.folkDone = true;
            var standing = Reputation.tierOf(Reputation.repIn());
            var named = standing == "unknown" ? null : Reputation.greeting(Reputation.repIn(), name, folkRng.Next());
            if (k == "rough")
            {
                // Hard lads give a known name a nod, not lip.
                if (folkRng.Next() < 0.6) folkSay(c, named != null && (standing == "respected" || standing == "legend") ? new[] { named } : StreetFolk.Lines("ROUGH_LINES"));
                return;
            }
            // Decent: a nod, and if you're in a bad way, plasters (once a trip).
            var v = Ctx.Player.vitals;
            if (v.health < v.MaxHealth * 0.4 && !helpedThisTrip && GameSession.SpaceFor(new ItemStack { id = "plasters", qty = 2 }) >= 2)
            {
                GameSession.GiveItem("plasters", 2);
                helpedThisTrip = true;
                folkSay(c, StreetFolk.Lines("DECENT_HELP"));
                GameSession.Toast("A passer-by gave you 2 plasters.", "item");
            }
            else if (folkRng.Next() < 0.4) folkSay(c, named != null ? new[] { named } : StreetFolk.Lines("DECENT_LINES"));
        }

        /// <summary>An addict gives up on you (or you've answered): a line, and off the other way.</summary>
        void addictLeaves(Ped c, string[] lines)
        {
            c.addictSince = -1;
            c.folkDone = true;
            c.brain.seek = null;
            if (addictTalking == c) addictTalking = null;
            if (lines != null) folkSay(c, lines);
            c.brain.dir = c.b.x < c.way.Local(Ctx.PlayerPos).x ? -1 : 1;
        }

        /// <summary>A few quid: they're grateful, and the street thinks a little better of you.</summary>
        public bool addictGive(int amount)
        {
            var c = addictTalking;
            if (c == null || !GameSession.Pay(amount, "cash")) return false;
            PeopleGlue.StreetHeat(StreetFolk.GIFT_STREET_HEAT);
            PeopleGlue.AddRep(Reputation.REP["gave"]);
            addictLeaves(c, StreetFolk.Lines("ADDICT_THANKS"));
            return true;
        }

        public bool addictSell()
        {
            var c = addictTalking;
            var o = PeopleGlue.AddictOffer?.Invoke();
            if (c == null || o == null || PeopleGlue.SellDeal == null) return false;
            PeopleGlue.SellDeal(o.Value.drug, 1, o.Value.price, c.at);
            addictLeaves(c, StreetFolk.Lines("ADDICT_SCORED"));
            return true;
        }

        public void addictRefuse() { if (addictTalking != null) addictLeaves(addictTalking, StreetFolk.Lines("ADDICT_SPURNED")); }

        // ---------------------------------------------------------------- talking to them, mugging them
        Mugging mugs;
        public Mugging Mugs => mugs ??= new Mugging(this);
        public Rng Dice => rng;

        /// <summary>Someone close enough to mug: only people walking about or stood, not anyone already running.</summary>
        public Ped FindMuggable(Vector3 me)
        {
            Ped best = null;
            float bd = 1.05f;
            foreach (var c in civilians)
            {
                if (c.mugged || c.brain.activity == "flee" || c.crossTo != null || c.job == "police") continue;   // nobody mugs a copper
                float d = Vector3.Distance(c.at, me);
                if (d >= bd || Physics.Linecast(me + Vector3.up, c.at + Vector3.up, Ctx.world.solid, QueryTriggerInteraction.Ignore)) continue;
                best = c;
                bd = d;
            }
            return best;
        }

        public override IEnumerable<WorldInteraction> Interactions(Vector3 near)
        {
            // Only when there's nothing else to use (World.findInteractable's last resorts).
            if (Ctx.areas.Peeking || Ctx.Player.IsKO || GameSession.Locked || PeopleGlue.Busy || Fighting) yield break;
            Ped addict = null;
            foreach (var c in civilians) if (c.addictSince >= 0 && Vector3.Distance(c.at, near) <= 1.5f) { addict = c; break; }
            var mug = addict == null && stop == null ? FindMuggable(near) : null;
            if ((addict == null && mug == null) || Ctx.areas.SomethingToUse()) yield break;
            if (addict != null) yield return new WorldInteraction { at = addict.at, what = "Talk to " + addict.look.Him + ": after money or gear", verb = "Talk", use = () => FolkUI.OpenAddict(Ctx, this, addict) };
            else yield return new WorldInteraction { at = mug.at, what = "Mug " + Known(mug), verb = "Mug", use = () => Mugs.mug(mug) };
        }

    }
}
