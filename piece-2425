using System;
using System.Linq;
using HardGraft.Game.TownPlan;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>Somebody knocked by a car, or by you at a run: how hard, which way, and how far through it they are.</summary>
    public sealed class Knock
    {
        public enum Stage { Stagger, Down, Rise, Sore }
        public Stage stage; public int since, lasts; public Vector3 slide; public float speed; public bool byCar, front; public string said;
    }

    /// <summary>
    /// What happens to people in the street besides fights: a car that catches someone, you running into them, a horn. A
    /// knocked person stops being a walker (CivilianBrain isn't asked) until they are back on their feet, so nobody strolls
    /// on as if nothing had happened, and every stage has an end, so nobody is left on the ground. Speeds in m/s.
    /// Under 2 is a nudge; to 5 a stagger; over that they go down, for longer the harder it was.
    /// </summary>
    public sealed partial class Pedestrians
    {
        /// <summary>For the checks: how many have been knocked, put down and got back up, and seen helping.</summary>
        public int Knocked { get; private set; } public int Downed { get; private set; } public int Risen { get; private set; } public int Helped { get; private set; } public int Startled { get; private set; }

        static readonly string[] Angry = { "Watch where you're gannin'!", "Are you blind, like?", "Hoy! There's people walking here!", "I'll have your number, pal!" };
        static readonly string[] Hurt = { "Me leg...", "Give us a minute...", "I'm alright. I think I'm alright.", "Did anyone get his plate?" };
        static readonly string[] Helper = { "You alright, pet?", "Don't move, love. Take your time.", "He never even slowed down!", "Want us to ring someone?" };
        static readonly string[] Barged = { "Hoy! Watch it!", "Where's the fire?", "Mind out, man!", "Bloody hell, steady on." };

        /// <summary>Out of the ordinary run of things for now.</summary>
        static bool Off(Ped c) => c.knock != null && c.knock.stage != Knock.Stage.Sore;

        /// <summary>Knock somebody: <paramref name="push"/> is how fast and which way they're sent.</summary>
        public void Hit(Ped c, Vector3 push, bool byCar)
        {
            if (Off(c)) return; push.y = 0; float v = push.magnitude; if (v < 0.3f) return; Knocked++;
            var fwd = new Vector3(c.f.fwd.x, 0, c.f.fwd.z); bool down = v >= 5; c.brain.release(); c.brain.goal = null; if (c.helping != null) Leave(c); Hush(c);
            // Struck from behind they go forwards, onto their front.
            c.knock = new Knock { stage = down ? Knock.Stage.Down : Knock.Stage.Stagger, since = frame, lasts = down ? (int)(60 * Mathf.Clamp(2.2f + (v - 5) * 0.9f, 2.2f, 9f)) : (int)(60 * Mathf.Lerp(0.5f, 1.3f, (v - 1) / 4)), slide = push * (byCar ? 0.42f : 0.5f), speed = v, byCar = byCar, front = Vector3.Dot(fwd, push) > 0 };
            if (c.knock.slide.magnitude > 3.4f) c.knock.slide = c.knock.slide.normalized * 3.4f;   // along the road, not through the air
            c.f.hitSeq++; c.f.lastHit = new LastHit { height = down ? "mid" : "high", power = Mathf.Clamp(v / 6, 0.35f, 1), dir = c.knock.front ? -1 : 1 };
            if (down) Downed++; StreetSounds.Play(byCar && v > 2 ? "thud" : "scuff", c.at + Vector3.up, Mathf.Clamp(v / 9, 0.25f, 0.9f));
            if (byCar && v > 2) Seen(c);
        }

        /// <summary>Whoever is near turns to look; the steady and the nosy come to see, one goes over to help.</summary>
        void Seen(Ped hurt)
        {
            Ped help = null; float best = 15;
            foreach (var o in civilians)
            {
                if (o == hurt || Off(o) || o.crossTo != null || o.mugged || o.brain.activity == "flee") continue; float d = Vector3.Distance(o.at, hurt.at); if (d > 24) continue;
                o.brain.look(o.way.Local(hurt.at).x, frame, 7 + o.b.id % 6); Startled++;
                if (hurt.knock.stage == Knock.Stage.Down && o.brain.kind == "ordinary" && o.brain.temper != "nervy" && d < best && hurt.way == o.way) { best = d; help = o; }
            }
            if (help == null) return; help.helping = hurt; var l = help.way.Local(hurt.at); help.brain.calm(); help.brain.seek = new CivBody { x = l.x, z = l.y }; Helped++;
        }
        void Leave(Ped c) { c.helping = null; c.brain.seek = null; }

        /// <summary>True while they have no mind of their own: called before anything else each step.</summary>
        bool Knocking(Ped c)
        {
            if (c.helping != null)
            {
                if (!civilians.Contains(c.helping) || !Off(c.helping)) { Say(c, "You take care, now."); Leave(c); }
                else { c.brain.seek ??= new CivBody(); var l = c.way.Local(c.helping.at); c.brain.seek.x = l.x; c.brain.seek.z = l.y; if (!c.helpSaid && (c.at - c.helping.at).sqrMagnitude < 3.2f) { c.helpSaid = true; Say(c, Helper[c.b.id % Helper.Length]); } }
            }
            var k = c.knock; if (k == null) return false; int t = frame - k.since;
            if (k.stage == Knock.Stage.Sore) { c.b.hurry = 0.62; if (t > k.lasts) { c.b.hurry = 1; c.knock = null; } return false; }
            c.prevAt = c.at; c.b.vx = c.b.vz = 0;
            // They slide to a stop, and never into a wall.
            if (k.slide.sqrMagnitude > 0.01f) { var to = c.at + k.slide * K.DT; var v = new V3(to.x, 0, to.z); if ((c.at - Ctx.PlayerPos).sqrMagnitude < 45 * 45) Ctx.world.Arena.Clamp(ref v, K.BODY_RADIUS, true); c.at = new Vector3(v.x, 0, v.z); k.slide *= k.stage == Knock.Stage.Down ? 0.945f : 0.90f; }
            // Lying down they are longer than they are wide: drawn back from any wall their head or feet would be in.
            if (k.stage == Knock.Stage.Down && t < 120 && (c.at - Ctx.PlayerPos).sqrMagnitude < 45 * 45)
            {
                var lie = new Vector3((float)c.f.fwd.x, 0, (float)c.f.fwd.z).normalized * (k.front ? 1 : -1); bool In(float d) { var q = c.at + lie * d; return Ctx.world.Arena.Blocked(q.x, q.z, 0.16f); }
                if ((In(0.6f) || In(1.1f) || In(1.6f)) && !In(-0.35f)) c.at -= lie * 0.05f;
            }
            if (t < k.lasts) return true;
            if (k.stage == Knock.Stage.Down) { if (CarBy(c.at) && t < k.lasts + 60 * 12) return true; k.stage = Knock.Stage.Rise; k.since = frame; k.lasts = 100; Risen++; return true; }
            // Up again: back to the pavement they were on, shaken if it was a bad one.
            var at = c.way.Local(c.at); if (c.crossTo == null) { c.b.x = Math.Max(c.way.MinX, Math.Min(c.way.MaxX, at.x)); c.b.z = at.y; }
            Say(c, k.byCar ? (k.speed >= 5 ? Hurt : Angry)[c.b.id % 4] : Barged[c.b.id % 4]); if (k.speed >= 3.5f) { k.stage = Knock.Stage.Sore; k.since = frame; k.lasts = 60 * (k.speed >= 5 ? 25 : 8); } else c.knock = null; return true;
        }

        /// <summary>Is a moving car right by here? Nobody gets up in front of one.</summary>
        static bool CarBy(Vector3 at) { var s = TrafficSystem.Now?.Sim; if (s == null) return false; for (int i = 0; i < s.count; i++) if (s.cars[i].v > 1.5f && (s.cars[i].Middle - at).sqrMagnitude < 49) return true; return false; }

        /// <summary>The animator's state for whoever has been knocked. False: draw them as usual.</summary>
        bool Reeling(Ped c)
        {
            if (!Off(c)) return false; var k = c.knock; c.f.state = k.stage == Knock.Stage.Stagger ? (k.speed < 2 ? "hitstun" : "stagger") : k.stage == Knock.Stage.Down ? "knockdown" : "getup";
            c.f.stateFrame = frame - k.since; c.f.stateDuration = k.lasts; c.f.running = false; c.f.ambientPose = null; return true;
        }

        /// <summary>Everyone against every moving car near you, and against you at a run; and drivers leaning on the horn.</summary>
        void Bumps()
        {
            if (Indoors) return; var sim = TrafficSystem.Now?.Sim; var me = Ctx.PlayerPos;
            if (sim != null) for (int i = 0; i < sim.count; i++)
            {
                var car = sim.cars[i]; if ((car.Middle - me).sqrMagnitude > 90 * 90) continue; var h = car.Heading; var side = new Vector3(h.z, 0, -h.x); float l = car.m.size.z / 2, w = car.m.size.x / 2;
                if (car.v > 0.9f) foreach (var c in civilians)
                {
                    if (Off(c)) continue; var r = c.at - car.Middle; float a = Vector3.Dot(r, h), b = Vector3.Dot(r, side); if (Mathf.Abs(a) > l + 0.2f || Mathf.Abs(b) > w + 0.2f) continue;
                    // Square on the front takes the car's whole speed; along its side, a glancing push out of the way.
                    bool nose = a > l - 0.9f; float v = nose ? car.v : car.v * 0.35f; var push = nose ? (h * 0.92f + side * (Mathf.Sign(b) * 0.4f)).normalized * v : side * (Mathf.Sign(b) * Mathf.Max(1.2f, v)); Hit(c, push, true);
                    if (nose) { car.v *= 0.35f; car.shock = 3 + v * 0.5f; StreetSounds.Play("screech", car.front, Mathf.Clamp(v / 10, 0.2f, 0.8f)); }
                }
                // Kept waiting by somebody stood in the road: a toot, then a longer one.
                if (car.v < 0.4f && car.why == TrafficSim.ByPerson && car.shock <= 0) { if (car.held == 0) car.held = frame; if (frame - car.held > 60 * (2.5f + car.seed % 5) && frame > car.nextHorn) { car.nextHorn = frame + 60 * (6 + (int)(car.seed % 7)); Horn(car.front, car.seed); } } else car.held = 0;
            }
            var p = Ctx.Player; float run = Mathf.Sqrt((float)(p.vel.x * p.vel.x + p.vel.z * p.vel.z)); if (run < 3.6f || Ctx.areas.FightOn || GameSession.Locked) return; var way = new Vector3((float)p.vel.x, 0, (float)p.vel.z) / run;
            foreach (var c in civilians)
            {
                if (Off(c) || c.mugged || c.Sitting) continue; var r = c.at - me; r.y = 0; float d = r.magnitude; if (d > 0.72f || Vector3.Dot(r, way) < 0.1f) continue; Hit(c, way * Mathf.Min(run * 0.62f, 3.4f) + Vector3.Cross(Vector3.up, way) * (Vector3.Dot(Vector3.Cross(way, r), Vector3.up) > 0 ? 1.1f : -1.1f), false);
            }
        }

        /// <summary>A car horn: people near it look round, the nervy jump.</summary>
        public void Horn(Vector3 at, uint seed)
        {
            StreetSounds.Play(seed % 3 == 0 ? "horn-long" : "horn", at + Vector3.up, 0.6f);
            foreach (var o in civilians) { if (Off(o) || o.crossTo != null || o.helping != null || o.mugged || o.brain.activity == "flee" || (o.at - at).sqrMagnitude > 16 * 16) continue; if (o.brain.activity == "walk" && o.b.id % 3 != 0) continue; o.brain.look(o.way.Local(at).x, frame, 2); Startled++; }
        }

        /// <summary>Somebody sat, stood waiting or stood about does it in their own way.</summary>
        static string Manner(Ped c, string pose)
        {
            int n = c.b.id % 7; if (pose == "sit") return n switch { 0 => "sit_phone", 1 => "sit_back", 2 => "sit_arms", 3 => "sit_drink", _ => "sit" };
            if (pose == null && c.brain.activity == "queue" && c.brain.standAt != null && Math.Abs(c.b.x - c.brain.standAt.x) < 0.25 && Math.Abs(c.b.z - c.brain.standAt.z) < 0.25) return n switch { 0 or 1 => "phone", 2 => "wait", 3 => "arms", 4 => "look", _ => null };
            return pose;
        }
    }
}
