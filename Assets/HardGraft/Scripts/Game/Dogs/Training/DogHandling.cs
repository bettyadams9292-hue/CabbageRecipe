using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Stay and come. It sits, you walk off, further each time, and call it before it can't stand it any longer.</summary>
    public sealed class RecallSession : DogSession
    {
        public RecallSession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b) { }
        public override Vector2 Room => new Vector2(5, 3); public override bool Here => true; const int GOES = 4; static readonly float[] FAR = { 4, 7, 10, 13 };
        int go; float t, patience, left, sum, gone, best; Vector3 spot; bool broke;
        /// <summary>How much longer it'll sit there, 0..1; and how far off you've to get.</summary>
        public float Patience => Mathf.Clamp01(left / Mathf.Max(0.1f, patience)); public float Want => FAR[Mathf.Min(go, GOES - 1)] * Mathf.Lerp(0.7f, 1, Size); public override float Leash => 34;
        protected override void Set() { Next(0); }
        void Next(int n) { go = n; Phase = "sit"; t = 0; broke = false; spot = It; best = 0; patience = (6 + n * 1.6f) * (0.75f + 0.9f * life.handling + 0.25f * life.trust) * (life.Stage.id == "puppy" ? 0.8f : 1); left = patience; }
        public override string Word => Phase == "sit" ? view.Showing == "sit" ? "“Stay”" : null : Phase == "stay" ? "“Come!”" : null;
        public override void Use()
        {
            if (Phase == "sit" && view.Showing == "sit") { Phase = "stay"; t = 0; }
            else if (Phase == "stay") { gone = Vector3.Distance(Me, It); Phase = "come"; t = 0; doing = null; float q = Mathf.Clamp01(gone / Want); sum += q * (Patience > 0.04f ? 1 : 0.6f); strip.Say(q >= 1 ? "Here it comes!" : "Get further off before you call it.", q >= 1); DogSystem.Speak(view, "dog_bark", 0.4f); }
        }
        public override void Tick(float dt)
        {
            t += dt; string of = Mathf.Min(go + 1, GOES) + " of " + GOES; float d = Vector3.Distance(Me, It);
            switch (Phase)
            {
                case "sit": doing = "sit"; strip.Set("Tell it to stay.", of); strip.Bar(-1, 0, 0); break;
                case "stay":
                    doing = "sit"; best = Mathf.Max(best, d); left -= dt * (dogs.Noticing == "" ? 1 : dogs.Noticing == "person" ? 1.25f : 1.6f); strip.Set(d < Want ? "Walk away: " + Mathf.CeilToInt(Want - d) + " m to go." : "Far enough. Call it.", of); strip.Bar(Patience, 0, 0, Mathf.Clamp01(d / Want));
                    if (left <= 0) { broke = true; Phase = "come"; t = 0; doing = null; sum += 0.25f * Mathf.Clamp01(best / Want); strip.Say("It couldn’t wait. Shorter, next time.", false); }
                    break;
                case "come": doing = null; strip.Set(broke ? "It’s broken its stay." : "Stand still and let it come right in.", of); strip.Bar(-1, 0, 0); if (d < 1.15f || t > 9) { Phase = "home"; t = 0; if (!broke) dogs.Fussed(); } break;
                default: doing = broke ? "sit" : t < 1.8f ? "happy" : "sit"; strip.Set(broke ? "Sit it down and try again." : "Make a fuss of it.", of); strip.Bar(-1, 0, 0); if (t > 2.6f) { if (go + 1 >= GOES) { Finish(sum / GOES, null); return; } Next(go + 1); } break;
            }
        }
        public override void Step(Fighter f)
        {
            var to = Flat(Me - It); f.dog.face = Phase == "come" || Phase == "home" || to.Length > 1 ? to.Normalized(f.fwd) : f.fwd; if (Phase == "come") { var stop = Me - new Vector3(to.x, 0, to.z).normalized * 0.85f; To(f, stop, Run * 0.85f, to.Normalized(f.fwd), 0.2f); }
        }
    }

    /// <summary>Fetch: throw it where you're looking, it goes, brings it back and gives it up. One that hasn't learnt yet stops short and wants chasing: walk away from it and it comes.</summary>
    public sealed class FetchSession : DogSession
    {
        public FetchSession(DogSystem d, DogActivity a, HumanRigView b) : base(d, a, b) { }
        public override Vector2 Room => new Vector2(8, 4); public override bool Here => true; const int GOES = 4; const float R = 0.034f; public override float Leash => 30;
        Transform ball; Vector3 at0, vel, land; float t, sum, drop, spin; int go; Vector3? ledFrom; bool asked, tease; string hold = "hand";
        /// <summary>Where the ball is: hand | air | mouth | ground. (The tests follow it.)</summary>
        public string Ball => hold; public Vector3 BallAt => ball.position; public bool Teasing => tease;
        protected override void Set() { var k = new KitMesh(); k.Skin(KitMesh.Felt, (u, w) => { float a = u * Mathf.PI * 2, b = (w - 0.5f) * Mathf.PI; return new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * R; }, 28, 18, 2, 1); k.Pipe(KitMesh.Paint(KitMesh.WHITE), KitMesh.Arc(72, u => { float a = u * Mathf.PI * 2, y = 0.44f * Mathf.Sin(2 * a); var p = new Vector3(Mathf.Cos(a) + 0.33f * Mathf.Cos(3 * a), Mathf.Sin(a) - 0.33f * Mathf.Sin(3 * a), 1.15f * Mathf.Sin(2 * a)); return p.normalized * (R * 0.985f); }, true), 0.0014f, 6, true); ball = k.Make("Ball", kit.transform).transform; Phase = "hold"; }
        public override string Word => Phase == "hold" ? "Throw it" : Phase == "give" && !asked ? "“Drop”" : null;
        float Look => dogs.Ctx.world.cameraRig != null ? dogs.Ctx.world.cameraRig.yaw : you.fwd.Yaw * Mathf.Rad2Deg;
        public override void Use()
        {
            if (Phase == "hold") { Phase = "throw"; t = 0; }
            else if (Phase == "give" && !asked) { asked = true; drop = Mathf.Lerp(2.0f, 0.15f, life.handling * 0.6f + life.trust * 0.4f); sum += Mathf.Clamp01(1.1f - drop * 0.18f); }
        }
        /// <summary>You turn the way you're throwing, and that's all.</summary>
        public override void Yours(CommandFrame c) { if (Phase == "throw") { c.MoveX = c.MoveZ = 0; dogs.Square(Quaternion.Euler(0, Look, 0) * Vector3.forward, 0.16f, 1); } else you.yawOverride = null; }
        bool Blocked(Vector3 p) { if (dogs.Ctx.world.Sim.arena.Blocked(p.x, p.z, 0.08f)) return true; return Town.Map != null && Town.Map.NearestRoad(p, 12, out var road, out _, out float side) && road.cars && Mathf.Abs(side) < road.width / 2 + 0.4f; }

        public override void Tick(float dt)
        {
            t += dt; string of = Mathf.Min(go + 1, GOES) + " of " + GOES; strip.Bar(-1, 0, 0); hands.to[1] = null; hands.on[1] = hold == "hand" ? HardGraft.Game.Look.GripShape.Ball(R) : HardGraft.Game.Look.GripShape.Easy; float ground = at.y + High + R; var f = body.transform; float h = you.bodyHeight;
            if (Phase == "throw")
            {
                // Back over your shoulder, and away.
                float u = Mathf.Clamp01(t / 0.62f); hands.quick = 30; var back = f.position + Vector3.up * (0.98f * h) - f.forward * 0.28f + f.right * 0.34f; var front = f.position + Vector3.up * (0.98f * h) + f.forward * 0.52f + f.right * 0.16f; hands.to[1] = u < 0.55f ? Vector3.Lerp(f.position + Vector3.up * (0.62f * h) + f.forward * 0.25f + f.right * 0.25f, back, Mathf.SmoothStep(0, 1, u / 0.55f)) : Vector3.Lerp(back, front, Mathf.SmoothStep(0, 1, (u - 0.55f) / 0.30f)); hands.along[1] = f.right; hands.turn = u < 0.55f ? 22 * u / 0.55f : Mathf.Lerp(22, -14, (u - 0.55f) / 0.45f);
                if (u >= 0.82f && hold == "hand") { hold = "air"; vel = Quaternion.Euler(0, Look, 0) * new Vector3(0, 0, Mathf.Lerp(8, 11.5f, Size)) + Vector3.up * 4.2f; Hear("swing", ball.position, 0.35f, 1.3f); Phase = "chase"; t = 0; }
            }
            else { hands.turn = 0; if (hold == "hand") { hands.quick = 14; hands.to[1] = f.position + Vector3.up * (0.62f * h) + f.forward * 0.22f + f.right * 0.24f; hands.along[1] = f.right; } }
            if (hold == "air")
            {
                vel += Vector3.down * 9.81f * dt; var p = ball.position + vel * dt; if (Blocked(p)) { vel.x *= -0.4f; vel.z *= -0.4f; p = ball.position + new Vector3(vel.x, 0, vel.z) * dt + Vector3.up * vel.y * dt; if (Blocked(p)) { p.x = ball.position.x; p.z = ball.position.z; vel.x = vel.z = 0; } }
                if (p.y < ground) { p.y = ground; if (vel.y < -1) { Hear("step", p, Mathf.Clamp01(-vel.y * 0.06f), 1.7f); vel.y *= -0.52f; vel.x *= 0.78f; vel.z *= 0.78f; } else { vel.y = 0; vel.x *= Mathf.Exp(-1.9f * dt); vel.z *= Mathf.Exp(-1.9f * dt); if (vel.magnitude < 0.12f) vel = Vector3.zero; } }
                ball.position = p; var flat = new Vector3(vel.x, 0, vel.z); if (flat.sqrMagnitude > 1e-4f) ball.rotation = Quaternion.AngleAxis(flat.magnitude * dt / R * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, flat.normalized)) * ball.rotation;
            }
            float gap = Vector3.Distance(new Vector3(view.Mouth.position.x, 0, view.Mouth.position.z), new Vector3(ball.position.x, 0, ball.position.z)), home = Vector3.Distance(It, Me);
            switch (Phase)
            {
                case "hold": strip.Set("Look where you want it, and throw.", of); doing = home < 2.4f ? "playbow" : null; break;
                case "chase": doing = null; strip.Set("Go on!", of); if (hold == "air" && gap < 0.13f + 0.05f * Size && ball.position.y < ground + 0.25f) { Phase = "pick"; t = 0; vel = Vector3.zero; } else if (t > 16) { strip.Say("It’s lost it. Fetch it yourself.", false); hold = "hand"; Next(); } break;
                case "pick": doing = "pickup"; view.gape = t < 0.40f ? 14 : 8; if (t > 0.42f && hold != "mouth") { hold = "mouth"; Hear("cloth", ball.position, 0.25f, 1.4f); } if (t > 0.86f) { doing = null; Phase = "back"; t = 0; ledFrom = null; tease = Random.value > 0.30f + 0.9f * life.handling; } break;
                case "back": view.gape = 8; strip.Set(tease && home < 3.6f ? "It wants you to chase it. Walk away, and it’ll come." : "Good dog. Bring it here.", of); doing = tease && home < 3.2f ? "playbow" : null; if (tease && home < 3.4f) { ledFrom ??= Me; if (Vector3.Dot(Me - ledFrom.Value, (Me - It).normalized) > 1.0f) tease = false; } if (tease && t > 14) tease = false; if (!tease && home < 1.15f) { Phase = "give"; t = 0; asked = false; } else if (t > 22) { Phase = "give"; t = 0; asked = false; } break;
                case "give": view.gape = 8; doing = "sit"; strip.Set("Tell it to drop.", of); if (asked) drop -= dt; if (asked && drop <= 0 || t > 9) { hold = "fall"; view.gape = 0; vel = Vector3.zero; Phase = "drop"; t = 0; if (asked) dogs.Fussed(); } break;
                case "drop": strip.Set("Good dog.", of); vel += Vector3.down * 9.81f * dt; ball.position += vel * dt; if (ball.position.y < ground) { ball.position = new Vector3(ball.position.x, ground, ball.position.z); vel *= -0.4f; } doing = t < 1.2f ? null : "happy"; if (t > 1.8f) { hold = "hand"; Next(); } break;
            }
            void Next() { doing = null; view.gape = 0; if (++go >= GOES) { Finish(sum / GOES, null); return; } Phase = "hold"; t = 0; tease = false; }
        }
        public override void Step(Fighter f)
        {
            var me = Flat(Me - It);
            switch (Phase)
            {
                case "hold": case "throw": { var spot = Me + new Vector3(-you.fwd.Right.x, 0, -you.fwd.Right.z) * 1.1f + new Vector3(you.fwd.x, 0, you.fwd.z) * 0.9f; To(f, spot, Trot, me.Normalized(f.fwd), 0.45f); if (me.Length < 2.6f && Flat(spot - It).Length < 0.6f) f.dog.face = me.Normalized(f.fwd); break; }
                case "chase": { float nose = Mathf.Max(0.2f, Vector3.Dot(view.Mouth.position - It, view.transform.forward)); var to = Flat(ball.position - It); var dir = to.Normalized(f.fwd); float d = to.Length - nose; dogs.Pack.Go(f, dir, d > 0.02f ? Mathf.Min(Run, 0.7f + d * 3.4f) : 0); f.dog.face = dir; if (d < -0.10f) f.dog.want = dir * -0.8f; break; }
                case "pick": f.dog.face = f.fwd; break;
                case "back": { var dir = me.Normalized(f.fwd); if (tease && me.Length < 3.0f) { f.dog.face = dir; break; } To(f, Me - new Vector3(dir.x, 0, dir.z) * 0.85f, me.Length > 4.5f ? Run * 0.85f : Trot * 1.25f, dir, 0.18f); break; }
                default: f.dog.face = me.Normalized(f.fwd); break;
            }
        }
        protected override void Draw() { if (hold == "hand") ball.position = hands.Fist(1); else if (hold == "mouth") { var m = view.Mouth; ball.SetPositionAndRotation(m.position - m.up * 0.012f * Size, m.rotation); } }
    }
}
