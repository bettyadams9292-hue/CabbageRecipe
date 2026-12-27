using System;
using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Agility, with the kit cut to the Kennel Club's sizes: hurdles, tyre, long jump, weave poles, tunnel, A-frame, dog walk
    /// and see-saw, one or two at a time or all of them against the clock. You stand back and give the word for each as it
    /// gets there. Too soon or too late and it knocks a pole, runs out or stops and looks at you; and on the ramps you've to
    /// steady it, so it has a foot on the yellow before it's off.
    /// </summary>
    public sealed partial class AgilitySession : DogSession
    {
        public enum Kind { Hurdle, Tyre, Long, Weave, Tunnel, Frame, Walk, Saw }
        public sealed class Piece
        {
            public Kind kind; public Vector3 at; public float yaw, half, wide, high; public Transform root, bar; public Transform[] poles;
            public bool down; public float fall, spin, tip = -1, tipV; public Vector3 barAt;
            public Vector3 Way(int d) => Quaternion.Euler(0, yaw, 0) * Vector3.forward * d;
        }
        /// <summary>One thing to do on the way round: which, which way through it, and how it went.</summary>
        public sealed class Leg { public Piece p; public int dir = 1; public float q = -1, touch = -1; public bool fault, done; public int refused; public string why; }

        public readonly List<Piece> pieces = new List<Piece>(); readonly List<List<Leg>> rounds = new List<List<Leg>>(); readonly bool course;
        List<Leg> legs; int round, now; Leg on; float s, v, side0, t, clock, lift, L, from, hangs, off; bool lined, leapt, bang, early; Vector2 room; Vector3 last;
        public int Faults { get; private set; }
        public float Clock => clock;
        public Leg Now => on ?? (legs != null && now < legs.Count ? legs[now] : null);
        public int Round => round; public int Rounds => rounds.Count; public bool Acting => on != null; public float Along => s;
        /// <summary>Best and worst it's cleared a pole by, metres. (For the tests.)</summary>
        public float Cleared { get; private set; } = 9;

        // The Kennel Club's heights for a dog this tall: large, intermediate, medium, small.
        readonly int grade; static readonly float[] BAR = { 0.60f, 0.50f, 0.40f, 0.30f }, TYRE = { 0.80f, 0.65f, 0.55f, 0.49f }, LONG = { 1.30f, 1.00f, 0.80f, 0.50f }; static readonly int[] UNITS = { 5, 4, 3, 2 };
        const float HOLE = 0.61f, RAMP = 2.74f, APEX = 1.5f, PLANK = 3.66f, WALK_UP = 1.2f, PIVOT = 0.61f, POLE = 0.60f;
        static readonly float FRAME = Mathf.Sqrt(RAMP * RAMP - APEX * APEX), UP = Mathf.Sqrt(PLANK * PLANK - WALK_UP * WALK_UP), SAW = Mathf.Sqrt(PLANK * PLANK / 4 - PIVOT * PIVOT);
        readonly float bar, k, pace;

        public AgilitySession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b)
        {
            float tall = view.Height; grade = tall > 0.50f ? 0 : tall > 0.43f ? 1 : tall > 0.35f ? 2 : 3; k = tall * Size / 0.6f;
            bar = Mathf.Max(0.10f, BAR[grade] * life.JumpHeight * Mathf.Lerp(0.55f, 1, Mathf.InverseLerp(0.5f, 1, Size))); pace = Mathf.Min(Run * 0.66f, 4.7f); course = a.id == "course";
            float gap = Mathf.Clamp(Flight(bar) + 2.4f, 3.6f, 6.2f);
            Leg G(Piece p, int dir = 1) => new Leg { p = p, dir = dir };
            void There(params Piece[] ps) { var l = new List<Leg>(); foreach (var p in ps) l.Add(G(p)); rounds.Add(l); l = new List<Leg>(); for (int i = ps.Length - 1; i >= 0; i--) l.Add(G(ps[i], -1)); rounds.Add(l); }
            switch (a.id)
            {
                case "hurdles": { var h = new Piece[4]; for (int i = 0; i < 4; i++) h[i] = P(Kind.Hurdle, 0, (i - 1.5f) * gap); There(h); room = new Vector2(3 * gap + 7.5f, 5); break; }
                case "tyre": { var x = P(Kind.Tyre, 0, -3.1f); var y = P(Kind.Long, 0, 3.1f); There(x, y); rounds.Add(new List<Leg> { G(x), G(y) }); room = new Vector2(13.5f, 5); break; }
                case "weave": { var w = P(Kind.Weave, 0, 0); There(w); There(w); room = new Vector2(12.5f, 4.5f); break; }
                case "tunnel": { var u = P(Kind.Tunnel, 0, 0); There(u); There(u); room = new Vector2(10.5f, 4.5f); break; }
                case "aframe": { var f = P(Kind.Frame, 0, 0); There(f); There(f); room = new Vector2(12, 4.5f); break; }
                case "planks": { var w = P(Kind.Walk, -2.1f, 0); var q = P(Kind.Saw, 2.1f, 0, 180); for (int i = 0; i < 2; i++) rounds.Add(new List<Leg> { G(w), G(q) }); room = new Vector2(17, 8.5f); break; }
                default:
                {
                    // Up, down, up and down again, twelve things in all.
                    rounds.Add(new List<Leg> { G(P(Kind.Hurdle, -6.6f, -8.2f)), G(P(Kind.Hurdle, -6.6f, -3.2f)), G(P(Kind.Tunnel, -6.6f, 2.4f)), G(P(Kind.Hurdle, -6.6f, 8.4f)), G(P(Kind.Frame, -2.2f, 5.6f, 180)), G(P(Kind.Saw, -2.2f, -2.2f, 180)), G(P(Kind.Hurdle, -2.2f, -8.4f, 180)), G(P(Kind.Walk, 2.2f, -1.2f)), G(P(Kind.Tyre, 2.2f, 8.4f)), G(P(Kind.Long, 6.6f, 7.4f, 180)), G(P(Kind.Weave, 6.6f, 0.2f, 180)), G(P(Kind.Hurdle, 6.6f, -7.6f, 180)) });
                    room = new Vector2(27, 17); break;
                }
            }
        }
        Piece P(Kind kind, float x, float z, float yaw = 0)
        {
            var p = new Piece { kind = kind, at = new Vector3(x, 0, z), yaw = yaw, tip = -1 };
            switch (kind)
            {
                case Kind.Hurdle: p.half = 0.05f; p.wide = 0.95f; p.high = bar; break;
                case Kind.Tyre: p.half = 0.25f; p.wide = 0.8f; p.high = Mathf.Max(0.12f, TYRE[grade] * Mathf.Lerp(0.6f, 1, life.JumpHeight) - HOLE / 2); break;
                case Kind.Long: p.half = LONG[grade] * Mathf.Lerp(0.6f, 1, life.JumpHeight) / 2; p.wide = 0.65f; p.high = 0.2f; break;
                case Kind.Weave: p.half = POLE * (Poles - 1) / 2; p.wide = 0.04f; break;
                case Kind.Tunnel: p.half = 2; p.wide = 0.36f; break;
                case Kind.Frame: p.half = FRAME; p.wide = 0.47f; break;
                case Kind.Walk: p.half = PLANK / 2 + UP; p.wide = 0.18f; break;
                case Kind.Saw: p.half = SAW; p.wide = 0.18f; break;
            }
            pieces.Add(p); return p;
        }
        int Poles => course ? 10 : 8;
        public override Vector2 Room => room;
        public override float Leash => Mathf.Max(room.x, room.y) / 2 + 11;

        // ------------------------------------------------------------ working out a jump

        /// <summary>How high its body has to go so its tucked paws are over this.</summary>
        float LiftOver(float high) => Mathf.Max(0.06f, high + 0.05f - 0.10f * k);
        /// <summary>How far it goes in a jump, from gathering itself to being back in its stride. It's in the air from .22 to .86 of that.</summary>
        float Flight(float high) => Mathf.Max(1.5f * k, pace * 2 * Mathf.Sqrt(2 * LiftOver(high) / 9.81f)) / 0.64f;
        void Measure(Piece p, out float lift, out float L, out float start)
        {
            if (p.kind == Kind.Long) { float air = p.half * 2 + 1.05f * k; float T = air / pace; lift = Mathf.Max(LiftOver(p.high), 9.81f * T * T / 8); L = air / 0.64f; }
            else { lift = LiftOver(p.high); L = Flight(p.high); }
            start = -0.54f * L;
        }
        float Begins(Piece p) { switch (p.kind) { case Kind.Hurdle: case Kind.Tyre: case Kind.Long: Measure(p, out _, out _, out float b); return b; case Kind.Weave: return -p.half - POLE * 0.75f; case Kind.Tunnel: return -p.half - 0.55f * k - 0.1f; default: return -p.half - 0.12f; } }
        float Ends(Piece p) { switch (p.kind) { case Kind.Hurdle: case Kind.Tyre: case Kind.Long: Measure(p, out _, out float l, out float b); return b + l; case Kind.Weave: return p.half + POLE * 0.75f; case Kind.Tunnel: return p.half + 0.60f * k; default: return p.half + 0.60f * k; } }
        static bool Jumps(Kind k) => k == Kind.Hurdle || k == Kind.Tyre || k == Kind.Long;
        static bool Climbs(Kind k) => k == Kind.Frame || k == Kind.Walk || k == Kind.Saw;

        Vector3 On(Leg l, float s, float x = 0) { var way = l.p.Way(l.dir); var p = l.p.at + way * s + new Vector3(way.z, 0, -way.x) * x; return World(p.x, p.z); }
        float Prog(Leg l, Vector3 world) => Vector3.Dot(Local(world) - l.p.at, l.p.Way(l.dir));
        float Side(Leg l, Vector3 world) { var w = l.p.Way(l.dir); return Vector3.Dot(Local(world) - l.p.at, new Vector3(w.z, 0, -w.x)); }
        Vector3 Heading(Leg l) => turn * l.p.Way(l.dir);

        // ------------------------------------------------------------ the words

        static string Name(Kind k) { switch (k) { case Kind.Hurdle: return "Over"; case Kind.Tyre: return "Through"; case Kind.Long: return "Big jump"; case Kind.Weave: return "Weave"; case Kind.Tunnel: return "Tunnel"; case Kind.Frame: return "Climb"; case Kind.Walk: return "Walk on"; default: return "Tip it"; } }
        /// <summary>What wants a word next, and how far off it is, metres. Null: nothing yet.</summary>
        Leg Calling(out float d, out bool touch)
        {
            d = 99; touch = false; if (Phase != "run" && Phase != "refused") return null;
            if (on != null && Climbs(on.p.kind) && on.touch < 0 && !early) { d = TouchAt(on.p) - s; touch = true; return on; }
            int i = on != null ? now + 1 : now; if (i >= legs.Count) return null; var l = legs[i]; if (l.q >= 0) return null; float b = Begins(l.p);
            if (Phase == "refused") { d = 0; return l; }
            d = on != null ? Mathf.Max(0, Ends(on.p) - s) + Vector3.Distance(On(on, Ends(on.p)), On(l, b)) : lined ? b - Prog(l, It) : Vector3.Distance(It, On(l, b)); return l;
        }
        /// <summary>Where it's to be steadied: coming down to the yellow, or as the see-saw's about to go.</summary>
        float TouchAt(Piece p) => p.kind == Kind.Saw ? 0.12f : p.half - (p.kind == Kind.Frame ? 1.067f * FRAME / RAMP : 0.914f * UP / PLANK) - 0.25f * k;
        float Early => (0.52f + 0.25f * life.handling + 0.12f * life.agility) * pace; const float LATE = 0.12f, SEE = 6.5f;
        float EarlyTouch => 0.95f + 0.4f * life.handling;
        /// <summary>The green, for what's next: how far off it is, and from where to where. (The tests play by it.)</summary>
        public bool Window(out float d, out float lo, out float hi) { var l = Calling(out d, out bool touch); lo = touch ? 0 : LATE; hi = touch ? EarlyTouch : Early; return l != null; }

        public override string Word
        {
            get
            {
                if (Phase == "wait") return view.Showing == "sit" ? "“Go!”" : null; var l = Calling(out float d, out bool touch); if (l == null || d > SEE) return null;
                return "“" + (touch ? l.p.kind == Kind.Saw ? "Wait" : "Steady" : Name(l.p.kind)) + "”";
            }
        }
        public override void Use()
        {
            if (Phase == "wait") { if (view.Showing == "sit") { Phase = "run"; doing = null; t = 0; clock = 0; } return; }
            var l = Calling(out float d, out bool touch); if (l == null || d > SEE) return;
            if (Phase == "refused") { l.q = 0.35f; Phase = "run"; lined = false; hangs = 0; strip.Say("Round again.", true); return; }
            float hi = touch ? EarlyTouch : Early, lo = touch ? 0 : LATE; float q = d > hi ? Mathf.Max(0.15f, 0.75f - (d - hi) * 0.28f) : d < lo ? 0.55f : 1;
            if (touch) l.touch = q; else l.q = q; strip.Say(q >= 1 ? touch ? "Good and steady." : "Spot on." : d > hi ? "Bit soon." : "Bit late.", q >= 1);
        }

        // ------------------------------------------------------------ round it goes

        protected override void Set() { foreach (var p in pieces) Build(p); Go(0); }

        void Go(int n)
        {
            round = n; legs = rounds[n]; now = 0; on = null; lined = false; Phase = "wait"; t = 0; off = 0;
            foreach (var p in pieces) { if (p.down && p.bar != null) { p.bar.localPosition = p.barAt; p.bar.localRotation = Quaternion.identity; } p.down = false; p.tip = -1; p.tipV = 0; }
        }

        public override void Tick(float dt)
        {
            t += dt; if (Phase == "run" || Phase == "refused") clock += dt; Kit(dt);
            string of = course ? clock.ToString("0.0") + " s" + (Faults > 0 ? "  " + Faults * 5 + " faults" : "") : (round + 1) + " of " + rounds.Count;
            if (Phase == "wait")
            {
                var l = legs[0]; var spot = On(l, Begins(l.p) - 2.0f); doing = Vector3.Distance(It, spot) < 0.35f ? "sit" : null;
                strip.Set(doing == null ? "Let it get to the start." : "Send it when you’re ready.", of); strip.Bar(-1, 0, 0); return;
            }
            if (Phase == "end")
            {
                doing = t < 1.6f ? "happy" : null; strip.Bar(-1, 0, 0); strip.Set(course ? "All the way round." : "Good dog.", of);
                if (t > 2.2f) { if (round + 1 < rounds.Count) Go(round + 1); else Score(); }
                return;
            }
            var next = Calling(out float d, out bool touch);
            if (Phase == "refused") { strip.Set("It’s stopped and it’s looking at you. Give it the word again.", of); strip.Bar(-1, 0, 0); }
            else if (next == null || d > SEE) { strip.Set(on != null ? "Let it work." : "On to the next.", of); strip.Bar(-1, 0, 0); }
            else
            {
                float hi = touch ? EarlyTouch : Early, lo = touch ? 0 : LATE; strip.Set(touch ? next.p.kind == Kind.Saw ? "Make it wait while it tips." : "Steady it on to the yellow." : "Next: " + Name(next.p.kind).ToLowerInvariant() + ".", of);
                float w = touch ? 3 : SEE; strip.Bar(1 - d / w, 1 - hi / w, 1 - lo / w);
            }
        }

        void Score()
        {
            float sum = 0; int n = 0; foreach (var r in rounds) foreach (var l in r) { sum += Mathf.Max(0, l.q); n++; if (Climbs(l.p.kind)) { sum += Mathf.Max(0, l.touch); n++; } }
            string told = Faults == 0 ? "Clear." : Faults + (Faults == 1 ? " mistake." : " mistakes.");
            if (course)
            {
                float whole = clock + Faults * 5; told = clock.ToString("0.0") + " s" + (Faults > 0 ? " and " + Faults * 5 + " faults." : ", clear.");
                if (Faults == 0 && (life.bestRound <= 0 || clock < life.bestRound)) { if (life.bestRound > 0) told += " A new best!"; life.bestRound = clock; }
                Finish(sum / n - 0.045f * Faults - Mathf.Clamp01((whole - 60) / 120) * 0.25f, told); return;
            }
            Finish(sum / n - 0.35f * Faults / n, told);
        }

        void Fault(Leg l, string why) { if (!l.fault) { l.fault = true; Faults++; } l.why = why; strip.Say(why + (course ? " Five faults." : ""), false); }
        /// <summary>Whether it gets it right: how good the word was, and how well it knows its job.</summary>
        bool Right(float q) => UnityEngine.Random.value < (q >= 1 ? 0.93f + 0.07f * life.agility : Mathf.Lerp(0.12f, 0.75f, q) + 0.25f * life.agility);

        public override void Step(Fighter f)
        {
            Clear(you); f.yawOverride = null; view.steered = false; if (on == null) { view.bend = 0; view.work = null; view.leap = -1; }
            if (Phase == "wait") { var l0 = legs[0]; var spot = On(l0, Begins(l0.p) - 2.0f); if (To(f, Past(It, spot), Trot, Flat(Heading(l0)), 0.16f) < 0.4f && Vector3.Distance(It, spot) < 0.4f) f.dog.face = Flat(Heading(l0)); return; }
            if (Phase == "end") { f.dog.face = Flat(Me - It).Normalized(f.fwd); return; }
            if (Phase == "refused") { f.dog.face = Flat(Me - It).Normalized(f.fwd); if (hangs > 0) hangs -= K.DT; return; }
            if (on != null) { Act(f); return; }
            if (now >= legs.Count) { Phase = "end"; t = 0; return; }
            var l = legs[now]; float b = Begins(l.p), p = Prog(l, It), x = Side(l, It); var way = Heading(l); float go = Mathf.Min(pace, Speed(l.p.kind) * 1.35f); if (!Jumps(l.p.kind)) go = Mathf.Min(go, pace * 0.85f);
            // On to the line in front of it, then straight at it.
            var gate = On(l, b - 1.1f); if (!lined && (Vector3.Distance(It, gate) < 0.75f || p < b && p > b - 2.6f && Mathf.Abs(x) < 0.25f)) lined = true;
            if (!lined) { var to = Flat(Past(It, gate) - It); dogs.Pack.Go(f, to.Normalized(f.fwd), go * Mathf.Lerp(0.6f, 1, Mathf.Clamp01(V2.Dot(to.Normalized(f.fwd), f.fwd)))); f.dog.face = to.Normalized(f.fwd); return; }
            // Its front feet are on a ramp before the rest of it is.
            if (Climbs(l.p.kind)) { var pc = l.p; view.deck = w => Deck(pc, w); }
            // No word for it by the time it's there: it stops and asks.
            if (l.q < 0 && b - p < 0.35f) { l.refused++; Fault(l, "It wasn’t told."); Phase = "refused"; hangs = 0.4f; f.dog.want = default; return; }
            if (p < b) { var aim = On(l, Mathf.Min(b + 0.6f, p + 1.0f)); var to = Flat(aim - It).Normalized(f.fwd); f.dog.want = to * go; f.dog.face = to; return; }
            Start(l, f, p, x); if (on != null) Act(f);
        }

        float Speed(Kind kind) { switch (kind) { case Kind.Weave: return Mathf.Min(1.75f, 2.3f * k) * (0.85f + 0.3f * life.agility); case Kind.Tunnel: return 2.5f * k; case Kind.Frame: return Mathf.Min(2.3f, 2.6f * k); case Kind.Walk: return Mathf.Min(2.0f, 2.3f * k); case Kind.Saw: return Mathf.Min(1.7f, 2.0f * k); default: return pace; } }

        void Start(Leg l, Fighter f, float p, float x)
        {
            on = l; s = p; side0 = x; v = new V2(f.vel.x, f.vel.z).Length; from = p; leapt = bang = early = false; off = 0; bool right = Right(l.q); l.why = null;
            if (Jumps(l.p.kind))
            {
                Measure(l.p, out lift, out L, out _); if (l.p.kind == Kind.Tyre && !right) { on = null; l.q = -1; l.refused++; Fault(l, "Refused the tyre."); Phase = "refused"; hangs = 0.4f; return; }
                // A bad one: it's flat over it and takes the pole with it.
                if (!right) { lift *= l.p.kind == Kind.Hurdle ? 0.72f : 0.8f; early = true; } Hear("cloth", It, 0.25f, 1.2f);
            }
            else if (l.p.kind == Kind.Weave) early = !right;
            else if (Climbs(l.p.kind)) { early = false; var pc = l.p; view.deck = w => Deck(pc, w); }
        }

        void Act(Fighter f)
        {
            var l = on; var p = l.p; var way = Heading(l); float want = Speed(p.kind); float dt = K.DT;
            
            // On a ramp it's quicker up than down, and slows for the yellow if it's been told.
            if (Climbs(p.kind))
            {
                float at = TouchAt(p);
                if (p.kind == Kind.Saw) { if (l.touch >= 0 && s > -0.05f && s < SAW * 0.72f && p.tip * l.dir < 0.98f) want = s > 0.10f + 0.35f * k ? 0.18f : 0.75f; else if (l.touch >= 0 && !bang) want = 0.5f; }
                else if (l.touch >= 0 && s > at - 0.3f) want = Mathf.Lerp(want * 0.8f, 0.9f, Mathf.InverseLerp(at - 0.3f, p.half, s));
                // Nobody steadied it, and it's not sure enough to wait: it's off early.
                if (l.touch < 0 && !leapt && s > at + 0.12f) { l.touch = 0; if (!Right(0.15f)) { leapt = true; from = s; off = Mathf.Max(0.12f, Deck(p, It) - at0); Fault(l, p.kind == Kind.Saw ? "Off before it touched down." : "Missed the yellow."); view.deck = null; } }
                else if (l.touch >= 0 && l.touch < 1 && !leapt && !bang && s > at + 0.2f && !tested) { tested = true; if (!Right(l.touch)) { leapt = true; from = s; off = Mathf.Max(0.12f, Deck(p, It) - at0); Fault(l, p.kind == Kind.Saw ? "Off before it touched down." : "Missed the yellow."); view.deck = null; } }
                if (leapt) want = Mathf.Max(2.6f * k, v);
            }
            v = Mathf.MoveTowards(v, want, (v > want ? 9 : 12) * dt); s += v * dt; float x = side0 * Mathf.Exp(-(s - from) * 3.2f), ends = Ends(p); view.air = 0; view.leap = -1;
            f.dog.face = Flat(way);
            if (Jumps(p.kind))
            {
                float u = Mathf.Clamp01((s - Begins(p)) / L), a = Mathf.Clamp01((u - 0.22f) / 0.64f); view.leap = u; view.air = lift * 4 * a * (1 - a); view.bar = p.kind != Kind.Long && !early ? World(p.at.x, p.at.z, p.high) : (Vector3?)null;
                if (p.kind == Kind.Hurdle && !early && view.bar.HasValue && u > 0.1f && u < 0.95f) for (int i = 0; i < 4; i++) { var paw = view.Sole(i) - view.bar.Value; if (Mathf.Abs(Vector3.Dot(paw, way)) < 0.08f) Cleared = Mathf.Min(Cleared, paw.y); }
                if (early && !leapt && s > -0.05f) { leapt = true; if (p.kind == Kind.Hurdle) { p.down = true; p.fall = 0; p.spin = 160 * l.dir; Hear("metal", World(p.at.x, p.at.z, p.high), 0.35f, 1.5f); Fault(l, "Pole down."); } else { Hear("body_medium", It, 0.25f, 1.6f); Fault(l, "Caught the last board."); } }
                if (u >= 0.86f && !bang) { bang = true; Hear(Sound.Ground.OnGrass(It) ? "step_grass" : "step", It, 0.55f, 0.8f); }
            }
            else if (p.kind == Kind.Weave)
            {
                // In with the first pole on its left, then out and in: over to the other side of each.
                float amp = 0.105f + 0.075f * k, z = s + p.half, n = Poles - 1; float miss = early ? POLE * Mathf.Floor(n * 0.6f) : 1e9f; float ease = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.75f * POLE, 0, z)) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(n * POLE, (n + 0.75f) * POLE, z)));
                float Path(float q) => q > miss ? amp * Mathf.Cos(Mathf.PI * miss / POLE) * Mathf.Lerp(1, 1.5f, Mathf.SmoothStep(0, 1, (q - miss) / 0.35f)) : amp * Mathf.Cos(Mathf.PI * q / POLE) * ease; float px = Path(z), next = Path(z + 0.02f), slant = Mathf.Atan2(next - px, 0.02f) * Mathf.Rad2Deg; x += px;
                if (early && z > miss + 0.4f && !leapt) { leapt = true; Fault(l, "Missed a pole."); }
                // Its body goes half way round and its spine does the rest.
                f.yawOverride = Mathf.Atan2(way.x, way.z) + slant * 0.42f * Mathf.Deg2Rad; view.steered = true; float curl = -px / amp; view.bend = Mathf.Clamp(curl * 26 * ease + slant * 0.12f, -34, 34); f.fwd = V2.FromYaw(f.yawOverride.Value);
            }
            else if (p.kind == Kind.Tunnel) view.work = s > -p.half - 0.65f * k && s < p.half + 0.35f * k ? "creep" : null;
            else
            {
                if (leapt)
                {
                    // Off the side of the ramp's end, through the air and down.
                    float far = Mathf.Max(1.2f * k, v * Mathf.Sqrt(2 * (off + 0.10f) / 9.81f)), a = Mathf.Clamp01((s - from) / far); view.leap = 0.22f + 0.64f * a; view.air = Mathf.Max(0, off * (1 - a * a) + 0.22f * a * (1 - a) - Mathf.Max(0, view.GroundY - at0)); ends = Mathf.Max(ends, from + far + 0.2f); if (a >= 1) { view.leap = Mathf.Min(1, 0.86f + (s - from - far) * 0.7f); view.air = 0; }
                }
                f.yawOverride = Mathf.Atan2(way.x, way.z); view.steered = Mathf.Abs(Mathf.DeltaAngle(view.transform.eulerAngles.y, f.yawOverride.Value * Mathf.Rad2Deg)) < 4;
            }
            Put(f, On(l, s, x)); if (s < ends) return;
            // Done with that one.
            l.done = true; view.leap = -1; view.air = 0; view.work = null; view.deck = null; view.bar = null; view.bend = 0; f.yawOverride = null; view.steered = false; tested = false; on = null; now++; lined = false; last = It;
            if (now >= legs.Count) { Phase = "end"; t = 0; if (course || !AnyFault) dogs.Fussed(); }
        }
        bool tested; float at0 => at.y + High;
        bool AnyFault { get { foreach (var l in legs) if (l.fault) return true; return false; } }

        // ------------------------------------------------------------ the kit's part in it

        /// <summary>How high what it's on is under a point; the ground if it isn't over it.</summary>
        public float Deck(Piece p, Vector3 w)
        {
            var q = Local(w) - p.at; var way = p.Way(1); float z = Vector3.Dot(q, way), x = Vector3.Dot(q, new Vector3(way.z, 0, -way.x)); if (Mathf.Abs(x) > p.wide + 0.12f || Mathf.Abs(z) > p.half + 0.02f) return -9; float a = Mathf.Abs(z);
            switch (p.kind)
            {
                case Kind.Frame: return at0 + 0.022f + APEX * (1 - a / FRAME);
                case Kind.Walk: return at0 + 0.02f + (a < PLANK / 2 ? WALK_UP : WALK_UP * (1 - (a - PLANK / 2) / UP));
                case Kind.Saw: return at0 + 0.025f + PIVOT - z * Mathf.Tan(Tilt(p) * Mathf.Deg2Rad);
            }
            return -9;
        }
        /// <summary>How far over the see-saw is, degrees: + with its far end down.</summary>
        static float Tilt(Piece p) => p.tip * Mathf.Asin(PIVOT / (PLANK / 2)) * Mathf.Rad2Deg;

        void Kit(float dt)
        {
            foreach (var p in pieces)
            {
                if (p.down && p.bar != null && p.fall >= 0)
                {
                    p.fall += dt; var b = p.bar; float y = p.barAt.y - 4.9f * p.fall * p.fall, low = 0.018f; b.localPosition = new Vector3(p.barAt.x, Mathf.Max(low, y), p.barAt.z + Mathf.Sign(p.spin) * Mathf.Min(0.55f, p.fall * 1.1f)); b.localRotation = Quaternion.Euler(0, Mathf.Min(0.6f, p.fall) * 14, 0) * Quaternion.Euler(p.spin * Mathf.Min(0.7f, p.fall), 0, 0);
                    if (y <= low && p.fall < 9) { Hear("metal", b.position, 0.3f, 1.8f); p.fall = p.fall > 0.8f ? -1 : 10; }
                    if (p.fall > 10.4f) p.fall = -1;
                }
                if (p.kind == Kind.Saw)
                {
                    // It goes when there's more dog past the middle than its own weight holds, and comes back when it's left.
                    float push = on == null || on.p != p || leapt ? -0.35f : s > 0 ? Mathf.Min(2.6f, s * 2.6f) : -1.5f;
                    p.tipV += push * 4.2f * dt; p.tipV *= Mathf.Exp(-0.7f * dt); float was = p.tip; p.tip += p.tipV * dt;
                    if (p.tip > 1 || p.tip < -1) { p.tip = Mathf.Clamp(p.tip, -1, 1); if (Mathf.Abs(p.tipV) > 0.5f && Mathf.Abs(was) < 1) { Hear("body_heavy", World(p.at.x, p.at.z) + Vector3.up * 0.1f, 0.5f, 1.3f); if (on != null && on.p == p) { bang = true; if (on.touch > 0 && !leapt) strip.Say("Waited for it. Good dog.", true); } } p.tipV *= -0.12f; }
                    if (p.bar != null) p.bar.localRotation = Quaternion.Euler(Tilt(p), 0, 0);
                }
                if (p.poles != null)
                {
                    // They give as its shoulders go by.
                    var chest = p.root.InverseTransformPoint(view.Chest.position); var hips = p.root.InverseTransformPoint(view.Pelvis.position); float wide = 0.155f * k;
                    for (int i = 0; i < p.poles.Length; i++)
                    {
                        float z = p.poles[i].localPosition.z, lean = 0; foreach (var q in new[] { chest, hips }) { float near = 1 - Mathf.Abs(q.z - z) / (0.26f * k); if (near <= 0) continue; float gap = wide - Mathf.Abs(q.x); if (gap > 0) lean += -Mathf.Sign(q.x) * gap * Mathf.Min(1, near * 2) / Mathf.Max(0.25f, q.y); }
                        var to = Quaternion.Euler(0, 0, -Mathf.Atan(Mathf.Clamp(lean, -0.3f, 0.3f)) * Mathf.Rad2Deg); p.poles[i].localRotation = Quaternion.Slerp(p.poles[i].localRotation, to, 1 - Mathf.Exp(-22 * dt));
                    }
                }
            }
        }

        /// <summary>You go round the kit, not through it.</summary>
        void Clear(Fighter who)
        {
            foreach (var p in pieces)
            {
                var q = Local(U(who.pos)) - p.at; var way = p.Way(1); var rt = new Vector3(way.z, 0, -way.x); float z = Vector3.Dot(q, way), x = Vector3.Dot(q, rt), w = p.wide + 0.24f, h = p.half + 0.24f; if (Mathf.Abs(x) >= w || Mathf.Abs(z) >= h) continue;
                Vector3 to = w - Mathf.Abs(x) < h - Mathf.Abs(z) ? rt * (Mathf.Sign(x) * w - x) : way * (Mathf.Sign(z) * h - z); to = turn * to; who.pos = new V3(who.pos.x + to.x, who.pos.y, who.pos.z + to.z);
            }
        }
        /// <summary>The way to a spot, going round any kit that's between.</summary>
        Vector3 Past(Vector3 here, Vector3 to)
        {
            Vector3 a = Local(here), b = Local(to); a.y = b.y = 0; Vector3 best = to; float first = 2;
            foreach (var p in pieces)
            {
                var way = p.Way(1); var rt = new Vector3(way.z, 0, -way.x); float w = p.wide + 0.42f, h = p.half + 0.42f; Vector2 A = new Vector2(Vector3.Dot(a - p.at, rt), Vector3.Dot(a - p.at, way)), B = new Vector2(Vector3.Dot(b - p.at, rt), Vector3.Dot(b - p.at, way));
                for (int i = 1; i <= 24; i++)
                {
                    float u = i / 24f; var q = Vector2.Lerp(A, B, u); if (Mathf.Abs(q.x) >= w || Mathf.Abs(q.y) >= h) continue; if (u >= first) break;
                    // By the nearer corner of it.
                    float sx = Mathf.Abs(A.x) > 0.05f ? Mathf.Sign(A.x) : 1, sz = Mathf.Abs(A.y) >= h - 0.02f && Mathf.Abs(A.x) < w ? Mathf.Sign(A.y) : Mathf.Sign(B.y - A.y + 1e-4f); var c = new Vector2(sx * (w + 0.12f), sz * (h + 0.12f)); if (Mathf.Abs(A.x) >= w && Mathf.Abs(A.y - c.y) < 0.2f) c = new Vector2(Mathf.Sign(B.x) * (w + 0.12f), c.y);
                    first = u; var g = p.at + rt * c.x + way * c.y; best = World(g.x, g.z); break;
                }
            }
            return best;
        }
    }
}
