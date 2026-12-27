using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Tug, by the rules trainers go by: it sits and waits for the rope, you keep it low, brace when it digs in, give with it
    /// when it shakes (never jerk its neck), let it win a bit, and it lets go when you go still and say so.
    /// </summary>
    public sealed class TugSession : DogSession
    {
        public TugSession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b) { }
        public override Vector2 Room => new Vector2(6, 3); public override bool Here => true;
        const int ROUNDS = 3;
        DogRope rope; float R, z0 = -1.1f, slide, t, next, tell, right, wrong, drops, held, gap = 1.9f, out_, calm; int round; string does = "steady"; bool told, asked; float stretch = 0.44f;
        readonly List<Vector3> pts = new List<Vector3>(); Vector3 lies; bool dropped = true, lost;
        /// <summary>How the pull's going: -1 it has you, 1 you have it.</summary>
        public float Lean { get; private set; }
        /// <summary>What the dog's doing on the rope: steady | dig | shake. (The tests play by it.)</summary>
        public string Doing => does;
        public DogRope Rope => rope;
        public override bool Holds => true;

        protected override void Set()
        {
            R = Mathf.Lerp(0.42f, 0.56f, Size); rope = DogRope.Create("Tug rope", kit.transform, Mathf.Lerp(0.011f, 0.0165f, Size), KitMesh.Rope(new Color(0.10f, 0.19f, 0.42f)), 110, true); Phase = "ready"; hands.quick = 26;
        }

        public override string Word => Phase == "ready" && Ready ? "“Take it”" : Phase == "drop" ? "“Drop”" : null;
        bool Ready => view.Showing == "sit" || told && t > 2.5f;
        public override void Use()
        {
            if (Phase == "ready" && Ready) { Phase = "take"; t = 0; doing = null; }
            else if (Phase == "drop" && !asked) { asked = true; drops += Mathf.Clamp01(1.25f - t / 3.2f); out_ = Mathf.Lerp(1.7f, 0.25f, Mathf.Clamp01(life.handling * 0.6f + life.trust * 0.4f)); }
        }

        public override void Tick(float dt)
        {
            t += dt; float ahead = Vector3.Dot(view.Mouth.position - It, view.transform.forward); if (Phase == "pull" || Phase == "drop") gap = Mathf.Lerp(gap, stretch + Mathf.Sqrt(Mathf.Max(0.04f, R * R - Mathf.Pow(Held - (view.Mouth.position.y - at.y), 2))) + ahead, 1 - Mathf.Exp(-5 * dt));
            string of = "Round " + Mathf.Min(ROUNDS, round + 1) + " of " + ROUNDS; bool pull = Phase == "pull";
            hands.stoop = pull || Phase == "drop" ? Mathf.InverseLerp(0.84f, 0.48f, Held) * 0.85f : 0; hands.brace = pull ? Blocking ? 1 : 0.55f : Phase == "drop" ? 0.35f : 0; hands.lean = pull ? Blocking ? 13 : 5 : 0;
            switch (Phase)
            {
                case "ready":
                    told = true; doing = Vector3.Distance(It, World(0, z0 + slide + 1.75f)) < 0.35f ? "sit" : null;
                    strip.Set("Rope held low. It sits and waits for it, then you say.", of); strip.Bar(-1, 0, 0); break;
                case "take":
                    doing = null; strip.Set("Here it comes.", of);
                    if (view.work == null && Vector3.Distance(view.Mouth.position, hands.Fist(0)) < R + 0.16f || t > 1.6f) { view.work = "tug"; Phase = "pull"; t = 0; Next("steady", 0.9f); dropped = false; DogSystem.Speak(view, "dog_growl", 0.45f); }
                    break;
                case "pull":
                    bool brace = Blocking; if (tell > 0) tell -= dt;
                    if (does == "dig")
                    {
                        // Half a second's grace to answer it.
                        bool late = next - Time.time > held - 0.45f;
                        if (brace) { right += dt; Lean += dt * 0.12f; slide -= dt * 0.05f; } else if (!late) { wrong += dt; Lean -= dt * 0.55f; slide += dt * 0.42f; }
                    }
                    else if (does == "shake") { if (!brace) right += dt; else { wrong += dt; if (tell <= 0) { tell = 1.4f; strip.Say("Give with it: don’t jerk its neck.", false); } } }
                    else { if (brace) { Lean += dt * 0.16f; slide -= dt * 0.16f; } else Lean -= dt * 0.05f; }
                    slide = Mathf.Clamp(slide, -0.9f, 1.3f); Lean = Mathf.Clamp(Lean, -1, 1);
                    strip.Set(does == "dig" ? "It’s digging in. Hold [Space] and brace." : does == "shake" ? "It’s shaking it. Ease off and go with it." : "Good dog. Keep it low, keep it even.", of); strip.Bar(0.5f + Lean / 2, 0.30f, 0.72f);
                    if (Time.time > next) { string to = does != "steady" ? "steady" : Random.value < 0.55f ? "dig" : "shake"; Next(to, to == "dig" ? Random.Range(1.5f, 2.3f) : to == "shake" ? Random.Range(1.2f, 1.9f) : Random.Range(0.5f, 1.1f)); if (to == "dig") DogSystem.Speak(view, "dog_growl", 0.55f); }
                    if (Lean <= -0.98f) { lost = true; LetGo("It’s had it off you. That’s allowed, now and again."); }
                    else if (t > 10 && does == "steady") { Phase = "drop"; t = 0; asked = false; strip.Say("Now stand dead still.", true); }
                    break;
                case "drop":
                    strip.Set("Go still, and tell it to drop.", of); strip.Bar(-1, 0, 0); if (asked) out_ -= dt;
                    if (asked && out_ <= 0) LetGo(t < 2.6f ? "Straight out. Good dog." : "Out, in the end."); else if (t > 7) LetGo("It got bored and let go.");
                    break;
                case "rest":
                    doing = lost ? "happy" : t < 1.6f ? "happy" : null; strip.Set(lost ? "It’s very pleased with itself." : "Let it get its breath.", of); strip.Bar(-1, 0, 0);
                    if (t > (lost ? 2.6f : 1.8f)) { if (++round >= ROUNDS) { float play = right / Mathf.Max(0.1f, right + wrong); Finish(0.65f * play + 0.35f * drops / ROUNDS, play > 0.75f ? "You read it well." : "Brace when it digs in, give when it shakes."); return; } Phase = "ready"; told = false; lost = false; t = 0; slide *= 0.3f; Lean = 0; }
                    break;
            }
            view.gape = view.work == "tug" ? Mathf.Lerp(5, 9, Size) : 0; Reach(dt);
        }

        /// <summary>How high you hold it: by your hip for a big dog, and you get down to a small one or a puppy.</summary>
        float Held => Mathf.Clamp(view.Height * Size * 0.75f + R * 0.80f, 0.52f, 0.84f);
        void Next(string what, float secs) { does = what; next = Time.time + secs; held = secs; }
        void LetGo(string say) { view.work = null; Phase = "rest"; t = 0; dropped = true; strip.Say(say, !lost); if (!lost) dogs.Fussed(); }

        void Reach(float dt)
        {
            // Your end: low, out in front. Tight, your hands go where the rope takes them.
            var f = body.transform; float h = you.bodyHeight; var rest = f.position + Vector3.up * (Held * h) + f.forward * stretch + f.right * 0.02f; var m = view.Mouth.position; Vector3 front, dir;
            hands.tied = view.work == "tug" ? view.Mouth : null; hands.rope = R;
            if (view.work == "tug") { dir = (m - rest).normalized; front = m - dir * R; }
            else { dir = (f.forward * 0.55f + Vector3.down).normalized; front = f.position + Vector3.up * (0.86f * h) + f.forward * 0.42f - f.right * 0.05f; }
            hands.to[0] = front; hands.to[1] = front - dir * 0.15f; hands.along[0] = hands.along[1] = dir;
        }

        public override void Step(Fighter f)
        {
            var spot = World(0, z0 + slide + (Phase == "pull" || Phase == "drop" ? gap : Phase == "take" ? 0.50f + R + 0.42f * Size : 1.75f)); var toYou = Flat(Me - U(f.pos)).Normalized(f.fwd);
            if (Phase == "pull" || Phase == "drop")
            {
                // On the end of the rope it's where the rope lets it be: that far from you, wherever you've been pulled to.
                var mine = Local(Me); var gone = Flat(World(mine.x * 0.6f, mine.z + gap) - U(f.pos)); f.dog.want = gone * 12; if (f.dog.want.Length > 1.6f) f.dog.want = f.dog.want.Normalized(f.fwd) * 1.6f; f.dog.face = toYou;
            }
            else { float d = To(f, spot, Phase == "take" ? Trot : Walk * 1.6f, toYou, 0.14f); if (d < 0.5f) f.dog.face = toYou; }
        }

        public override void Yours(CommandFrame c)
        {
            var spot = Flat(World(0, z0 + slide) - Me); if (spot.Length > 0.05f) { var g = spot * 2.2f; if (g.Length > 0.8f) g = g.Normalized(g) * 0.8f; if (g.Length < 0.14f) g = g.Normalized(g) * 0.14f; c.MoveX = g.x; c.MoveZ = g.z; }
            Face(turn * Vector3.forward);
        }
        void Face(Vector3 way) { float want = Mathf.Atan2(way.x, way.z), now = you.fwd.Yaw; now += Mathf.DeltaAngle(now * Mathf.Rad2Deg, want * Mathf.Rad2Deg) * Mathf.Deg2Rad * 0.14f; you.yawOverride = now; you.fwd = V2.FromYaw(now); }

        protected override void Draw()
        {
            // How far out in front your hands get, leaning as you are, with a bit of bend left in your arms.
            { var sh = hands.Shoulder(0); float arm = (hands.Reach(0) + 0.05f) * 0.81f, dy = sh.y - body.transform.position.y - Held * you.bodyHeight, side = Vector3.Dot(sh - body.transform.position, body.transform.right); stretch = Mathf.Clamp(Vector3.Dot(sh - body.transform.position, body.transform.forward) + Mathf.Sqrt(Mathf.Max(0.01f, arm * arm - dy * dy - side * side)), 0.05f, 0.8f); }
            pts.Clear(); Vector3 a = hands.Fist(1), b = hands.Fist(0), back = (a - b).normalized; pts.Add(a + back * 0.13f + Vector3.down * 0.05f); pts.Add(a + back * 0.06f + Vector3.down * 0.008f); pts.Add(a); pts.Add(b);
            float ground = at.y + High + 0.014f;
            if (view.work == "tug")
            {
                var m = view.Mouth; Vector3 inside = m.position, side = m.forward; float s = Size;
                DogRope.Hang(pts, b, inside - m.up * 0.012f * s, R, ground, 9); pts.Add(inside + side * (0.045f * s) - m.up * 0.006f); pts.Add(inside + side * (0.095f * s) + Vector3.down * 0.022f); pts.Add(inside + side * (0.125f * s) + Vector3.down * 0.085f); lies = pts[pts.Count - 1];
            }
            else
            {
                // Its end hangs, and swings back under your hand when it's let go of.
                var hang = b + body.transform.forward * 0.07f + Vector3.down * (R + 0.10f); lies = Vector3.Lerp(lies == Vector3.zero ? hang : lies, hang, 1 - Mathf.Exp(-7 * Time.deltaTime)); lies.y = Mathf.Max(lies.y, ground); DogRope.Hang(pts, b, lies, R + 0.12f, ground, 9);
            }
            rope.Through(pts, Vector3.up);
        }
    }

    /// <summary>
    /// Weight pull: a harness, a trace down each side to a spreader bar so nothing touches its legs, and a sled with weights
    /// on. You stand off and talk it on: too quiet and it stops, too much and it wears itself out jumping at it.
    /// </summary>
    public sealed class DragSession : DogSession
    {
        public DragSession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b) { }
        public override Vector2 Room => new Vector2(13, 3.4f);
        const int REPS = 3; const float FAR = 4.0f; const int ALONG = 13;
        readonly float[][] flank = { new float[ALONG], new float[ALONG] }; readonly float[] reach = new float[ALONG]; string fitted;
        Transform sled, plates, bar; DogRope[] traces = new DogRope[3]; readonly List<Vector3> pts = new List<Vector3>();
        int rep; float effort, need, sledZ, dir = 1, stuck, good, all, done, load, scrape, t, calls; bool wore;
        public float Effort => effort; public float Need => need; public float Load => load; public float SledZ => sledZ;
        /// <summary>From its middle to the sled's: its hind end, the traces, and the sled's front half.</summary>
        float Behind => 0.72f * Size * Mathf.Max(0.8f, view.Height / 0.6f) + 0.92f;
        /// <summary>The most it could shift, kg.</summary>
        float Capacity => pet.dog.breed.adultKg * Size * (0.9f + 2.1f * life.strength) * dogs.Apt("strength");

        protected override void Set()
        {
            wore = view.Harness; view.Harness = true; sled = Sled().transform; for (int i = 0; i < 3; i++) traces[i] = DogRope.Create("Trace", kit.transform, 0.006f, DogView.Strap(new Color(0.42f, 0.05f, 0.04f)), 24, false);
            bar = new KitMesh().Bar(KitMesh.Steel, new Vector3(-0.21f * Size, 0, 0), new Vector3(0.21f * Size, 0, 0), 0.011f).Make("Spreader bar", kit.transform).transform;
            for (int s = -1; s <= 1; s += 2) for (int e = -1; e <= 1; e += 2) Cone(new Vector3(1.25f * s, 0, FAR * e));
            Rep(0);
        }

        void Cone(Vector3 p)
        {
            var k = new KitMesh(); k.Box(KitMesh.Rubber, new Vector3(0, 0.012f, 0), new Vector3(0.24f, 0.024f, 0.24f), 0.008f); k.Turned(KitMesh.Paint(new Color(0.85f, 0.23f, 0.04f)), new[] { new Vector2(0.088f, 0.022f), new Vector2(0.082f, 0.030f), new Vector2(0.030f, 0.300f), new Vector2(0.024f, 0.312f), new Vector2(0.017f, 0.314f), new Vector2(0.012f, 0.305f) }, 28);
            k.Turned(KitMesh.Paint(KitMesh.WHITE), new[] { new Vector2(0.0630f, 0.130f), new Vector2(0.0465f, 0.215f) }, 28); k.Make("Cone", kit.transform).transform.localPosition = p;
        }

        GameObject Sled()
        {
            var k = new KitMesh();
            // Two skis turned up at both ends (it's pulled each way), a deck of angle and plate, and the post the weights go on.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 0.25f * s; k.Pipe(KitMesh.Iron, KitMesh.Arc(30, u => { float z = (u - 0.5f) * 0.92f, e = Mathf.Max(0, Mathf.Abs(z) - 0.33f) / 0.13f; return new Vector3(x, 0.022f + 0.09f * e * e, z); }), 0.021f, 12);
                k.Box(KitMesh.Iron, new Vector3(x, 0.075f, 0.20f), new Vector3(0.03f, 0.08f, 0.03f)); k.Box(KitMesh.Iron, new Vector3(x, 0.075f, -0.20f), new Vector3(0.03f, 0.08f, 0.03f));
            }
            k.Box(KitMesh.Iron, new Vector3(0, 0.12f, 0.20f), new Vector3(0.56f, 0.035f, 0.05f)); k.Box(KitMesh.Iron, new Vector3(0, 0.12f, -0.20f), new Vector3(0.56f, 0.035f, 0.05f)); k.Box(KitMesh.Iron, new Vector3(0, 0.140f, 0), new Vector3(0.40f, 0.008f, 0.46f), 0.002f);
            k.Bar(KitMesh.Steel, new Vector3(0, 0.14f, 0), new Vector3(0, 0.46f, 0), 0.024f, 20);
            for (int e = -1; e <= 1; e += 2) k.Pipe(KitMesh.Steel, KitMesh.Arc(18, u => { float a = u * Mathf.PI * 2; return new Vector3(Mathf.Cos(a) * 0.022f, 0.12f, e * (0.243f + Mathf.Sin(a) * 0.022f)); }, true), 0.0055f, 8, true);
            return k.Make("Sled", kit.transform);
        }

        void Rep(int n)
        {
            rep = n; dir = n % 2 == 0 ? 1 : -1; if (n == 0) sledZ = -FAR + 0.2f; effort = 0; stuck = 0; t = 0; Phase = "hitch";
            load = Mathf.Max(5, Mathf.Round(Capacity * (0.45f + 0.15f * n) / 2.5f) * 2.5f); need = Mathf.Lerp(0.34f, 0.72f, Mathf.Clamp01(load / Mathf.Max(1, Capacity)));
            if (plates != null) Object.Destroy(plates.gameObject); var k = new KitMesh(); float y = 0.146f, left = load;
            // Discs on the post, biggest at the bottom.
            foreach (var (kg, r, thick) in new[] { (20f, 0.205f, 0.044f), (10f, 0.165f, 0.034f), (5f, 0.125f, 0.028f), (2.5f, 0.095f, 0.020f) })
                while (left >= kg - 0.01f && y < 0.44f) { left -= kg; float b = y; k.Turned(KitMesh.Rubber, new[] { new Vector2(0.027f, b), new Vector2(r - 0.006f, b), new Vector2(r, b + 0.006f), new Vector2(r, b + thick - 0.006f), new Vector2(r - 0.006f, b + thick), new Vector2(r * 0.86f, b + thick), new Vector2(r * 0.82f, b + thick - 0.006f), new Vector2(r * 0.42f, b + thick - 0.006f), new Vector2(r * 0.38f, b + thick), new Vector2(0.050f, b + thick) }, 40, 0.3f); k.Turned(KitMesh.Steel, new[] { new Vector2(0.050f, b + thick), new Vector2(0.048f, b + thick + 0.0015f), new Vector2(0.0255f, b + thick + 0.0015f) }, 28); y += thick + 0.002f; }
            plates = k.Make("Weights", sled).transform;
        }

        Vector3 Hitch => World(0, sledZ + dir * Behind);
        public override string Word => Phase == "pull" ? "“Come on!”" : null;
        public override void Use() { if (Phase != "pull") return; calls++; effort = Mathf.Min(1, effort + 0.17f * (0.75f + 0.25f * life.love)); if (Random.value < 0.2f) view.Bark(); }
        public override float Leash => 17;

        public override void Tick(float dt)
        {
            t += dt; string of = Mathf.Min(rep + 1, REPS) + " of " + REPS + "  " + load.ToString("0.#") + " kg";
            if (Phase == "hitch")
            {
                strip.Set("Stand off and let it line up.", of); strip.Bar(-1, 0, 0); doing = null;
                if (Vector3.Distance(It, Hitch) < 0.2f && Vector3.Angle(view.transform.forward, turn * Vector3.forward * dir) < 14 && t > 0.8f) { Phase = "pull"; t = 0; }
            }
            else if (Phase == "pull")
            {
                var me = Local(Me); float lead = (me.z - Local(It).z) * dir; bool ahead = Mathf.Abs(me.x) > 0.8f || lead > 0.8f || lead < -1.5f;
                effort = Mathf.Max(0, effort - dt * (ahead ? 0.24f : 0.5f)); float lo = need - 0.11f, hi = need + 0.15f; bool going = effort >= lo && ahead, over = effort > hi;
                all += dt; if (going && !over) good += dt; if (over) life.rest = Mathf.Max(0, life.rest - dt * 0.012f);
                view.work = "tow"; stuck = going ? 0 : stuck + dt; strip.Bar(effort, lo, hi, Mathf.InverseLerp(-FAR, FAR, sledZ * dir));
                strip.Set(!ahead ? "Out of its way." : over ? "Steady. Let it settle into it." : going ? "That’s it. Keep it coming." : "Talk it on: [E], and again.", of);
                if (going) { scrape -= dt; if (scrape < 0) { scrape = 0.34f; Hear("step_grass", sled.position, 0.35f, 0.6f); } }
                if (sledZ * dir > FAR) { done++; if (load > life.bestPull) life.bestPull = load; strip.Say(load.ToString("0.#") + " kg, all the way. Good dog!", true); view.work = null; Phase = "rest"; t = 0; dogs.Fussed(); }
                else if (stuck > 9) { strip.Say("It’s given up on that one.", false); view.work = null; Phase = "rest"; t = 0; }
            }
            else
            {
                doing = t < 1.7f ? "happy" : null; strip.Set("Let it get its breath. Unclip, and more on for the next.", of); strip.Bar(-1, 0, 0);
                if (t > 2.6f) { if (rep + 1 >= REPS) { float q = good / Mathf.Max(0.1f, all); Finish(0.35f * done / REPS + 0.65f * Mathf.Min(1, q * 1.25f) * (done > 0 ? 1 : 0.4f), done == REPS ? "All three, " + load.ToString("0.#") + " kg the last." : done + " of " + REPS + " pulled."); return; } Rep(rep + 1); }
            }
            sled.localPosition = new Vector3(0, 0, sledZ); sled.localRotation = Quaternion.identity;
        }

        public override void Step(Fighter f)
        {
            var way = turn * Vector3.forward * dir; var face = Flat(way);
            if (Phase == "pull")
            {
                float lo = need - 0.11f, hi = need + 0.15f; var lz = Local(U(f.pos)); var mine = Local(Me); float lead = (mine.z - lz.z) * dir; bool ahead = Mathf.Abs(mine.x) > 0.8f || lead > 0.8f || lead < -1.5f; float v = effort >= lo && ahead ? Mathf.Lerp(0.55f, 0.95f, Mathf.InverseLerp(lo, hi, effort)) * Mathf.Min(1, Size) * (effort > hi ? 0.7f : 1) : 0;
                // Straight down the middle; the sled comes after it once the traces are tight.
                f.dog.want = face * v + Flat(turn * Vector3.right) * Mathf.Clamp(-lz.x * 2, -0.25f, 0.25f) * (v > 0 ? 1 : 0); f.dog.face = face; float pulled = (lz.z - dir * Behind) * dir; if (pulled > sledZ * dir) sledZ = pulled * dir; return;
            }
            if (Phase == "rest") { f.dog.face = Flat(Me - U(f.pos)).Normalized(f.fwd); return; }
            // Round the sled, not over it.
            var here = Local(U(f.pos)); var go = Hitch; if ((here.z - sledZ) * dir < 0.7f && Mathf.Abs(here.x) < 0.95f) go = World(here.x >= 0 ? 1.1f : -1.1f, here.z + dir * 0.3f); else if ((here.z - sledZ) * dir < 0.8f) go = World(Mathf.Sign(here.x) * 1.1f, sledZ + dir * (Behind + 0.1f));
            float left = To(f, go, Walk * 1.5f, go == Hitch ? face : (V2?)null, 0.10f); if (go == Hitch && left < 0.25f) f.dog.face = face;
        }

        protected override void Draw()
        {
            bool on = Phase != "rest" && Vector3.Distance(It, Hitch) < 1.0f && (Local(It).z - sledZ) * dir > Behind - 0.6f; foreach (var r in traces) r.gameObject.SetActive(on); bar.gameObject.SetActive(on); if (!on) return;
            var d = view.transform; float s = Size * Mathf.Max(0.8f, view.Height / 0.6f), ground = at.y + High; Vector3 back = -d.forward, eye = sled.TransformPoint(new Vector3(0, 0.12f, dir * 0.265f));
            // The bar rides behind its hocks, held up by the traces when they're tight.
            float room = Vector3.Distance(It, eye); Vector3 mid = It + back * Mathf.Min(0.80f * s, room - 0.12f); mid.y = ground + (view.work == "tow" ? 0.30f : 0.20f) * s; bar.position = mid; bar.rotation = Quaternion.LookRotation(back, Vector3.up);
            // Measured stood in the traces, and again once it's down and pulling.
            string now = rep + (view.work == "tow" && t > 0.6f ? "pull" : "stand"); bool fit = now != fitted; fitted = now;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1; var ring = view.HarnessRing.position - view.Belly.up * 0; ring = view.HarnessRing.position + d.right * (side * 0.150f * s) + Vector3.down * (0.115f * s) + back * (0.02f * s); var end = bar.TransformPoint(new Vector3(-side * 0.20f * Size, 0, 0));
                // Down its side and over the outside of its thigh, tight round whatever this dog has there.
                if (fit) view.Flank(ring, end, side, flank[i]);
                float Out(Vector3 p) => Vector3.Dot(p - d.position, d.right) * side;
                for (int k = 0; k < ALONG; k++) { float u = k / (ALONG - 1f), line = Mathf.Lerp(Out(ring), Out(end), u); reach[k] = k == 0 || k == ALONG - 1 ? line : Mathf.Max(line, flank[i][k] > 0 ? flank[i][k] + 0.020f : 0); }
                pts.Clear();
                for (int k = 0; k < ALONG; k++)
                {
                    float most = reach[k]; for (int a = 0; a < k; a++) for (int b = k + 1; b < ALONG; b++) most = Mathf.Max(most, Mathf.Lerp(reach[a], reach[b], (k - a) / (float)(b - a)));
                    var p = Vector3.Lerp(ring, end, k / (ALONG - 1f)); pts.Add(p + d.right * (side * (most - Out(p))));
                }
                traces[i].Through(pts, Vector3.up);
            }
            pts.Clear(); DogRope.Hang(pts, mid, eye, Vector3.Distance(mid, eye) + (view.work == "tow" ? 0.0015f : 0.05f), ground + 0.01f, 6); traces[2].Through(pts, Vector3.up);
        }
        protected override void Clear() { if (view != null) view.Harness = wore; }
    }

    /// <summary>A spring pole: a rope on a stiff spring, hung from a frame. It jumps up, hangs on and shakes; you call it off while it still has something left.</summary>
    public sealed class PoleSession : DogSession
    {
        public PoleSession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b) { }
        public override Vector2 Room => new Vector2(5.5f, 4);
        const int GOES = 4; const float TOP = 2.30f, SPRING = 0.30f, ROPE = 0.86f;
        Transform spring; DogRope rope; readonly List<Vector3> pts = new List<Vector3>(); Vector3 end, vel; float t, lasts, sum, creak, bite = 0.9f; int go; bool called;
        public float Left => Mathf.Clamp01(1 - t / Mathf.Max(0.1f, lasts)); public DogRope Rope => rope;
        Vector3 Anchor => World(0, 0, TOP - 0.05f);

        protected override void Set()
        {
            var k = new KitMesh(); var paint = KitMesh.Paint(KitMesh.BLUE);
            // Two trestles and a bar across, with feet and corner plates.
            for (int s = -1; s <= 1; s += 2)
            {
                float x = 1.15f * s; for (int e = -1; e <= 1; e += 2) { k.Bar(paint, new Vector3(x + 0.10f * s, 0.03f, 0.62f * e), new Vector3(x, TOP, 0), 0.026f, 18); k.Box(KitMesh.Rubber, new Vector3(x + 0.10f * s, 0.02f, 0.62f * e), new Vector3(0.09f, 0.04f, 0.09f), 0.012f); }
                k.Bar(paint, new Vector3(x + 0.055f * s, 1.02f, -0.35f), new Vector3(x + 0.055f * s, 1.02f, 0.35f), 0.017f, 14); k.Box(KitMesh.Steel, new Vector3(x, TOP - 0.03f, 0), new Vector3(0.014f, 0.16f, 0.12f)); k.Bar(paint, new Vector3(x, TOP - 0.34f, 0), new Vector3(x - 0.34f * s, TOP, 0), 0.014f, 12);
            }
            k.Bar(paint, new Vector3(-1.22f, TOP, 0), new Vector3(1.22f, TOP, 0), 0.030f, 20); k.Pipe(KitMesh.Steel, KitMesh.Arc(18, u => { float a = u * Mathf.PI * 2; return new Vector3(0, TOP + Mathf.Cos(a) * 0.036f, Mathf.Sin(a) * 0.036f); }, true), 0.006f, 8, true); k.Make("Frame", kit.transform);
            // The spring hangs down its own y, one long.
            var c = new KitMesh(); c.Pipe(KitMesh.Steel, KitMesh.Arc(260, u => { float a = u * 13 * Mathf.PI * 2; return new Vector3(Mathf.Cos(a) * 0.026f, -(0.06f + 0.88f * u) * SPRING, Mathf.Sin(a) * 0.026f); }), 0.0042f, 8); c.Bar(KitMesh.Steel, Vector3.zero, new Vector3(0, -0.06f * SPRING, 0), 0.005f, 8); c.Bar(KitMesh.Steel, new Vector3(0, -0.94f * SPRING, 0), new Vector3(0, -SPRING, 0), 0.005f, 8);
            spring = c.Make("Spring", kit.transform).transform; rope = DogRope.Create("Pole rope", kit.transform, 0.0155f, KitMesh.Rope(new Color(0.52f, 0.06f, 0.05f)), 110, true); end = Anchor + Vector3.down * (SPRING + ROPE); Phase = "wait";
            // How high its mouth comes when it's hanging on; the rope's cut to that.
            bite = 1.32f * view.Height * Size + 0.06f;
        }

        float Length => Mathf.Max(0.35f, TOP - 0.05f - SPRING - bite + 0.06f);
        public override string Word => Phase == "wait" && view.Showing == "sit" ? "“Get it!”" : Phase == "hang" && !called ? "“Leave”" : null;
        public override void Use()
        {
            if (Phase == "wait") { Phase = "go"; t = 0; doing = null; }
            else if (Phase == "hang" && !called) { called = true; float l = Left; float s = l > 0.42f ? Mathf.Lerp(1, 0.35f, (l - 0.42f) / 0.58f) : l > 0.14f ? 1 : 0.6f; sum += s; strip.Say(l > 0.42f ? "It had more in it than that." : l > 0.14f ? "Just right. Leave it wanting more." : "Cutting it fine.", s > 0.8f); lasts = t + Mathf.Lerp(1.2f, 0.2f, life.handling); }
        }

        public override void Tick(float dt)
        {
            t += dt; string of = Mathf.Min(go + 1, GOES) + " of " + GOES;
            if (Phase == "wait") { doing = Vector3.Distance(It, World(0, -1.7f)) < 0.3f ? "sit" : null; strip.Set("It waits for the word.", of); strip.Bar(-1, 0, 0); }
            else if (Phase == "go") { strip.Set("Up it goes.", of); if (Vector3.Distance(It, Under) < 0.22f || t > 2.2f) { view.work = "hang"; Phase = "hang"; t = 0; called = false; lasts = Mathf.Lerp(4.5f, 11, life.strength) * (0.7f + 0.3f * life.rest); Hear("body_medium", It + Vector3.up, 0.3f, 1.3f); DogSystem.Speak(view, "dog_growl", 0.5f); } }
            else if (Phase == "hang")
            {
                strip.Set(called ? "Out." : "Hanging on. Call it off in the green.", of); strip.Bar(called ? -1 : Left, 0.14f, 0.42f); creak -= dt; if (creak < 0) { creak = Random.Range(1.4f, 2.6f); DogSystem.Speak(view, "dog_growl", 0.35f); }
                if (t > lasts) { if (!called) strip.Say("It’s dropped off, worn out. Sooner next time.", false); view.work = null; Phase = "down"; t = 0; }
            }
            else { doing = t > 0.5f && t < 2 && called ? "happy" : null; strip.Set("Good dog. Breather.", of); strip.Bar(-1, 0, 0); if (t > 2.3f) { if (++go >= GOES) { Finish(sum / GOES, null); return; } Phase = "wait"; t = 0; } }
            view.gape = view.work == "hang" ? 8 : 0;
            // Let go of, the rope swings and settles.
            var home = Anchor + Vector3.down * (SPRING + Length); vel += ((home - end) * 16 - vel * 1.6f) * dt; end += vel * dt;
        }

        /// <summary>Stood here its mouth's under the hook, or near enough.</summary>
        Vector3 Under => World(0, -0.50f * Size * Mathf.Max(0.8f, view.Height / 0.6f));
        public override void Step(Fighter f)
        {
            // Stand clear of the frame.
            var u = Local(Me); if (Mathf.Abs(u.x) < 1.5f && Mathf.Abs(u.z) < 1.0f) { var to = turn * new Vector3((u.x >= 0 ? 1.5f : -1.5f) - u.x, 0, 0) * 0.1f; you.pos = new V3(you.pos.x + to.x, you.pos.y, you.pos.z + to.z); }
            var face = Flat(turn * Vector3.forward);
            if (Phase == "wait") To(f, World(0, -1.7f), Walk * 1.5f, face, 0.15f); else if (Phase == "go") To(f, Under, Trot, face, 0.08f); else if (Phase == "hang") { var gap = Flat(Under - U(f.pos)); f.dog.want = gap * 2; f.dog.face = face; } else To(f, World(0, -1.2f), Walk, face, 0.15f);
            if (Phase == "hang" || Phase == "wait" && Flat(World(0, -1.7f) - U(f.pos)).Length < 0.3f) f.dog.face = face;
        }

        protected override void Draw()
        {
            Vector3 a = Anchor, b = end; bool on = view.work == "hang"; var m = view.Mouth; if (on) { vel = Vector3.ClampMagnitude((m.position - end) / Mathf.Max(0.005f, Time.deltaTime), 2.5f); end = b = m.position; }
            // Whatever the rope doesn't reach, the spring gives.
            float far = Vector3.Distance(a, b), rest = Length, s = Mathf.Max(SPRING, far - rest); var way = (b - a).normalized; var low = a + way * s; if (!on) low = a + way * SPRING;
            spring.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.down, way)); spring.localScale = new Vector3(1, (low - a).magnitude / SPRING, 1); pts.Clear(); DogRope.Hang(pts, low, b, rest, at.y + High + 0.02f, 8);
            if (on) { pts.Add(b + m.forward * 0.05f * Size - m.up * 0.004f); pts.Add(b + m.forward * 0.10f * Size + Vector3.down * 0.03f); pts.Add(b + m.forward * 0.125f * Size + Vector3.down * 0.10f); } else { pts.Add(b + way * 0.14f); }
            rope.Through(pts, Vector3.right);
        }
    }

    /// <summary>A flirt pole: a lure on a line on a pole. Look round and it goes round; keep it just ahead of the dog's nose, and let it win in the end.</summary>
    public sealed class FlirtSession : DogSession
    {
        public FlirtSession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b) { }
        public override Vector2 Room => new Vector2(8, 8); public override bool Here => true;
        const int GOES = 3; const float OUT = 2.7f, POLE = 1.15f;
        Transform pole, lure; DogRope line; readonly List<Vector3> pts = new List<Vector3>(); Vector3 lies, moves, hung; float t, good, all, gotAt, tries, drop, aim, swing, swung, faces, lift, shut; int go; Vector3 lastOff; bool asked;
        /// <summary>How far its nose is off the lure, metres. (The tests keep it in front.)</summary>
        public float Gap { get; private set; } = 9;
        public Vector3 Lure => lies;
        public override bool Holds => true;
        public override string Word => Phase == "wait" ? "“Get it!”" : Phase == "got" && !asked ? "“Drop”" : null;

        protected override void Set()
        {
            var k = new KitMesh(); k.Pipe(KitMesh.Paint(new Color(0.03f, 0.10f, 0.07f)), KitMesh.Arc(12, u => new Vector3(0, 0, u * POLE)), 0.0095f, 14, false, true, 1, u => 1 - 0.55f * u); k.Bar(KitMesh.Rubber, new Vector3(0, 0, -0.16f), new Vector3(0, 0, 0.13f), 0.0150f, 18, 0.1f); k.Turned(KitMesh.Rubber, new[] { new Vector2(0.001f, 0), new Vector2(0.001f, 0.001f) }, 4);
            pole = k.Make("Pole", kit.transform).transform; line = DogRope.Create("Line", kit.transform, 0.0030f, KitMesh.Rubber, 40, false);
            var l = new KitMesh(); var rnd = new System.Random(5); float Q(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            // A plait of fleece, frayed at the end.
            for (int i = 0; i < 3; i++) l.Pipe(KitMesh.Lure, KitMesh.Arc(30, u => { float a = u * 15 + i * 2.094f; return new Vector3(Mathf.Cos(a) * 0.014f, Mathf.Sin(a) * 0.012f, 0.02f + u * 0.20f); }), 0.013f, 9, false, true, 0.12f, u => 0.8f + 0.3f * Mathf.Sin(u * Mathf.PI)); for (int i = 0; i < 26; i++) { float a = Q(0, 6.28f), s = Q(0.2f, 0.9f); l.Pipe(KitMesh.Lure, KitMesh.Arc(5, u => new Vector3(Mathf.Cos(a) * (0.010f + 0.05f * s * u), Mathf.Sin(a) * (0.008f + 0.03f * s * u), 0.21f + u * Q(0.07f, 0.075f))), 0.0042f, 5, false, true, 0.1f); }
            lure = l.Make("Lure", kit.transform).transform; hung = lies = Me + you3 * 1.6f; Phase = "wait"; faces = aim = Look; tries = Mathf.Lerp(0.55f, 0.92f, life.agility * 0.5f + life.strength * 0.5f);
        }
        Vector3 you3 => new Vector3(you.fwd.x, 0, you.fwd.z);
        float Look => dogs.Ctx.world.cameraRig != null ? dogs.Ctx.world.cameraRig.yaw : you.fwd.Yaw * Mathf.Rad2Deg;

        public override void Use()
        {
            if (Phase == "wait") { Phase = "chase"; t = 0; doing = null; }
            else if (Phase == "got" && !asked) { asked = true; drop = Mathf.Lerp(1.6f, 0.2f, life.handling * 0.6f + life.trust * 0.4f); }
        }

        public override void Tick(float dt)
        {
            t += dt; string of = Mathf.Min(go + 1, GOES) + " of " + GOES; float reach = OUT * Mathf.Lerp(0.8f, 1, Size); swung = Mathf.MoveTowards(swung, Phase == "got" ? 0 : Stick * 105, 520 * dt); swing = Mathf.Clamp(swing + swung * dt, -SIDE, SIDE); aim = faces + swing;
            var goal = Me + Quaternion.Euler(0, aim, 0) * Vector3.forward * reach; goal.y = at.y + High + 0.03f; float nose = Vector3.Dot(view.Mouth.position - It, view.transform.forward);
            if (Phase != "got")
            {
                // On the end of its line it comes after the pole, and skips off the ground when it's whipped round.
                var was = lies; moves += ((goal - lies) * 60 - moves * 11) * dt; lies += moves * dt; lies.y = goal.y + Mathf.Clamp(new Vector2(moves.x, moves.z).magnitude * 0.035f, 0, 0.30f) * (0.5f + 0.5f * Mathf.Sin(Time.time * 9));
                // Whipped back over the dog's head when it goes the other way.
                var past = It - lies; past.y = 0; bool over = past.magnitude < 1.25f && Vector3.Dot(new Vector3(moves.x, 0, moves.z), past.normalized) > 1.2f; lift = Mathf.Lerp(lift, over ? 0.95f : 0, 1 - Mathf.Exp(-(over ? 14 : 6) * dt)); lies.y += lift * Mathf.Max(0.5f, view.Height * Size / 0.6f);
                // Over its back, never through it.
                float tall = view.Height * Size; var fore = view.transform.forward; var rel = lies - It; rel.y = 0; float on = Mathf.Clamp(Vector3.Dot(rel, fore), -0.95f * tall, 0.55f * tall), away = (rel - fore * on).magnitude; lies.y = Mathf.Max(lies.y, at.y + High + tall * 1.45f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.95f * tall, 0.45f * tall, away)));
            }
            var m = view.Mouth.position; var flat = lies - m; flat.y = 0; Gap = flat.magnitude; shut = Mathf.Lerp(shut, (flat - lastOff).magnitude / Mathf.Max(dt, 0.004f), 1 - Mathf.Exp(-25 * dt)); lastOff = flat;
            switch (Phase)
            {
                case "wait": doing = Vector3.Distance(It, lies) < 1.7f * Mathf.Max(0.6f, Size) ? "playbow" : null; strip.Set("Left and right swings it. Start it moving, then say.", of); strip.Bar(-1, 0, 0); break;
                case "chase":
                    all += dt; float near = 0.25f, far = 1.25f; if (Gap > near && Gap < far) good += dt; strip.Bar(Mathf.Clamp01(1 - Gap / 2.4f), 1 - far / 2.4f, 1 - near / 2.4f); strip.Set(t > 11 ? "Now hold it still and let it win." : Gap < near ? "Too slow: keep it off its nose." : Gap > far ? "Too far: wait for it." : "Lovely. Just ahead of it.", of);
                    if (Gap < 0.17f && shut < 2.0f && Mathf.Abs(lies.y - at.y - High) < 0.35f) { if (t < 9.5f) strip.Say("It got it early.", false); else strip.Say("Got it!", true); Phase = "got"; t = 0; asked = false; gotAt++; DogSystem.Speak(view, "dog_growl", 0.4f); Hear("cloth", m, 0.5f); }
                    else if (t > 19) { strip.Say("Let it win sometimes, or it’ll stop trying.", false); Next(); }
                    break;
                case "got":
                    lies = m; moves = Vector3.zero; view.gape = 7; doing = view.Showing == "tug" || t < 0.3f ? null : "happy"; strip.Set("Let it have it a moment, then have it back.", of); strip.Bar(-1, 0, 0); if (asked) drop -= dt;
                    if (asked && drop <= 0 || t > 8) { view.gape = 0; if (asked) dogs.Fussed(); Next(); }
                    break;
            }
            // Pole out ahead at the end of your arm, the tip after the lure.
            var f = body.transform; float h = you.bodyHeight; var to = lies - f.position; to.y = 0; to.Normalize(); hands.to[1] = f.position + Vector3.up * (1.02f * h) + to * (0.42f * h) + f.right * 0.12f; hands.to[0] = hands.to[1].Value - to * 0.13f + Vector3.down * 0.05f - f.right * 0.02f; hands.along[0] = hands.along[1] = to + Vector3.up * 0.25f; hands.turn = Mathf.Clamp(Mathf.DeltaAngle(f.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg) * 0.55f, -42, 42); hands.brace = Phase == "chase" ? 0.35f : 0.15f;
            void Next() { go++; doing = null; if (go >= GOES) { float q = good / Mathf.Max(1, all); q *= Mathf.Clamp01(all / (GOES * 9f)); Finish(Mathf.Min(1, q * 1.15f) * 0.8f + 0.2f * Mathf.Min(1, gotAt / GOES), q < 0.5f ? "Keep it off its nose for longer." : null); return; } Phase = "wait"; t = 0; }
        }

        public override void Step(Fighter f)
        {
            float nose = Mathf.Max(0.25f, Vector3.Dot(view.Mouth.position - It, view.transform.forward)); var to = lies - U(f.pos); to.y = 0; float d = to.magnitude;
            if (Phase == "chase")
            {
                float v = Mathf.Min(Run * tries * Mathf.Clamp01(t / 0.7f), 1.2f + Mathf.Max(0, d - nose) * 4.2f); if (d < nose + 0.03f) v = 0; var dir = Flat(to).Normalized(f.fwd); dogs.Pack.Go(f, dir, v); f.dog.face = dir;
                // Not through your legs.
                var off = Flat(U(f.pos) - Me); if (off.Length < 0.95f) f.dog.want += off.Normalized(f.fwd) * 1.6f;
            }
            else if (Phase == "wait") { float keep = 1.35f * Mathf.Max(0.6f, Size); if (d > keep) To(f, lies - to.normalized * keep * 0.95f, Trot); f.dog.face = Flat(to).Normalized(f.fwd); }
            else f.dog.face = Flat(Me - U(f.pos)).Normalized(f.fwd);
        }
        const float SIDE = 80;
        /// <summary>How far round it is, -1..1. (The tests play by it.)</summary>
        public float Swing => swing / SIDE;
        /// <summary>Your feet stay put: it's your arms and your chest that go round.</summary>
        public override void Yours(CommandFrame c) => dogs.Square(Quaternion.Euler(0, faces, 0) * Vector3.forward, 0.12f, 1);

        protected override void Draw()
        {
            Vector3 a = hands.Fist(1), b = hands.Fist(0), to = lies - a; to.y = 0; var way = (to.normalized + Vector3.up * 0.42f).normalized; pole.SetPositionAndRotation(a, Quaternion.LookRotation(Vector3.Slerp(way, (a - b).normalized, 0.15f))); var tip = pole.TransformPoint(new Vector3(0, 0, POLE)); pts.Clear(); float far = Vector3.Distance(tip, lies); DogRope.Hang(pts, tip, lies, Mathf.Max(far, 1.25f), at.y + High + 0.006f, 12); line.Through(pts, Vector3.up);
            if (Phase == "got") { var m = view.Mouth; lure.SetPositionAndRotation(m.position - m.forward * 0.11f * Size, Quaternion.LookRotation(m.forward + Vector3.down * 0.15f)); }
            else { var trail = lies - tip; trail.y *= 0.3f; hung = Vector3.Slerp(hung == Vector3.zero ? trail : hung, moves.sqrMagnitude > 0.4f ? -moves : trail, 1 - Mathf.Exp(-9 * Time.deltaTime)); lure.SetPositionAndRotation(lies, Quaternion.LookRotation(hung.sqrMagnitude > 1e-4f ? hung : Vector3.forward)); }
        }
    }
}
