using HardGraft.Game.Core;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Either end of a training session. Before it, your dog comes in side on to you and sits, you bend down and unclip its
    /// lead, and if there's kit set out you walk back clear of it and leave the dog to work. After it, you call the dog in,
    /// it sits by you and you clip the lead back on. You don't turn to follow it round: only your head does.
    /// </summary>
    public sealed partial class DogSystem
    {
        enum Rein { None, Unclip, Call, Clip }
        Rein rein; float reinT, reachT; bool called, undone; DogHands own; Vector3? clear; float squareT;
        /// <summary>What's happening with the lead at either end of a session: none | unclip | call | clip. (The tests read it.)</summary>
        public string Release => rein.ToString().ToLowerInvariant();
        /// <summary>Walking back to where you'll stand. (The tests read it.)</summary>
        public bool SteppingBack => clear.HasValue;
        DogHands Grip => Session != null ? Session.Hands : own;

        /// <summary>The lead's to be on it as far as a session's concerned.</summary>
        bool Reined => rein == Rein.Unclip && !undone || rein == Rein.Clip && undone || rein == Rein.None && Session == null;

        void Unclip() { rein = Rein.Unclip; reinT = reachT = across = 0; undone = false; Session.Wait(true); Pet.dog.pet.drill = Sent; }

        /// <summary>Over: it's still loose, and you've to get it back.</summary>
        void CallIn()
        {
            HumanRigView me = null; foreach (var x in Ctx.world.Actors) if (x.fighter == Ctx.Player) { yours = x; me = x.human; }
            if (me == null) return; rein = Rein.Call; reinT = reachT = across = 0; called = undone = false; own = DogHands.Create(me); yours.drive = Drive; Pet.dog.pet.drill = Sent;
        }

        void Reined_Off()
        {
            if (rein == Rein.None) return; bool after = rein != Rein.Unclip; rein = Rein.None; if (own != null) Object.Destroy(own.gameObject); own = null;
            if (Pet != null) Pet.ghost = false; if (Pet != null && after) { Pet.dog.pet.drill = null; Pet.dog.pet.doing = null; } if (after) { if (yours != null) { yours.drive = null; if (yours.fighter != null) yours.fighter.yawOverride = null; } yours = null; } still = 0;
        }

        // Which way it stands across you: 1 its head to your right, -1 to your left, 0 not decided.
        float across;
        /// <summary>From its middle to the ring at the back of its neck, the way it's facing.</summary>
        float RingAhead => Mathf.Clamp(Vector3.Dot(PetView.Ring.position - PetView.transform.position, PetView.transform.forward), 0.02f, 0.7f);
        Vector3 ToRing { get { var g = PetView.Ring.position - GameData.ToUnity(Ctx.Player.pos); g.y = 0; return g; } }
        const float CLOSE = 0.50f;

        /// <summary>Every step of the sim: the dog, coming to have its lead seen to. It comes in, and turns side on so the ring's by your hand.</summary>
        void Sent(Fighter f)
        {
            Vector3 me = GameData.ToUnity(Ctx.Player.pos), it = GameData.ToUnity(f.pos), off = it - me; off.y = 0; float d = off.magnitude; var way = d > 0.05f ? off / d : new Vector3(Ctx.Player.fwd.x, 0, Ctx.Player.fwd.z); f.dog.face = new V2(-way.x, -way.z);
            if (rein == Rein.Call && !called) return; float ahead = RingAhead;
            if (d > 1.35f + ahead) { Pack.Go(f, new V2(-way.x, -way.z), Mathf.Min(f.dog.breed.run * 0.8f * PetView.Size, 0.7f + (d - 1) * 2.2f)); f.dog.face = f.dog.want.Normalized(f.fwd); return; }
            var right = new Vector3(-way.z, 0, way.x); if (across == 0) across = f.fwd.x * right.x + f.fwd.z * right.z >= 0 ? 1 : -1;
            var side = right * across; f.dog.face = new V2(side.x, side.z); if (f.dog.pet.settled || undone) return;
            // Its neck in front of you, the rest of it off to the side.
            var ring = ToRing; var w = ring.magnitude > 0.1f ? ring.normalized : way; var goal = me + w * CLOSE - side * ahead; var gap = goal - it; gap.y = 0; if (gap.magnitude > 0.05f) { var g = Vector3.ClampMagnitude(gap * 4, 0.9f); f.dog.want = new V2(g.x, g.z); }
        }

        /// <summary>Once a frame while the lead's coming off or going back on. False: nothing to do with it.</summary>
        bool Releasing(float dt)
        {
            if (rein == Rein.None) return false; var p = Pet.dog.pet; var hands = Grip; still = 0; PetView.hurry = false;
            if (p.inTrouble || Ctx.Player.IsKO || hands == null || rein != Rein.Unclip && (Indoors || GameSession.InHouse)) { Reined_Off(); return Session != null; }
            reinT += dt; hands.look = PetView.Head.position; var ringAt = ToRing; bool near = ringAt.magnitude < (PetView.Ring.position.y - Ctx.Player.pos.y < 0.5f ? 0.58f : 0.68f) && Mathf.Abs(Vector3.Dot(ringAt.normalized, PetView.transform.forward)) < 0.6f; Pet.ghost = rein != Rein.Call; string sat = PetView.Showing;
            if (rein == Rein.Unclip) Session.Strip.Set(undone ? "Off it comes." : "Unclip it first.", "");
            if (rein == Rein.Call)
            {
                if (!called && reinT > 5) { called = true; reinT = 0; Speak(PetView, "dog_bark", 0.3f); }
                p.doing = called || reinT < 0.4f ? null : reinT < 2.2f ? "happy" : null; if (called && ringAt.magnitude < 0.95f) { rein = Rein.Clip; reinT = 0; }
                // It can't get to you: it'll be clipped on when it does.
                if (called && reinT > 14) Reined_Off(); return true;
            }
            // Sat in front of you, or stood still if it won't.
            p.doing = near && !undone || undone && reachT < 0.5f ? "sit" : null;
            if (!undone)
            {
                if (near && (sat == "sit" && reinT > 0.3f || reinT > 3.2f) || reachT > 0)
                {
                    reachT += dt; var ring = PetView.Ring.position; hands.stoop = Mathf.Clamp((0.95f - (ring.y - Ctx.Player.pos.y)) / 0.5f + Mathf.Max(0, reachT - 0.6f) * 0.7f, 0, 1.35f); hands.quick = 22; hands.to[1] = ring + Vector3.up * 0.025f; hands.along[1] = PetView.transform.forward;
                    if (reachT > 0.55f && hands.Off(1) < 0.07f || reachT > 1.9f) { undone = true; reachT = 0; LeadReach = hands.Off(1); Sound.Sounds.Play("metal", 0.10f, 2.3f, 0, 0.04f, ring); if (rein == Rein.Clip) { p.lead = p.held = true; Clip(); } else { p.lead = p.held = false; if (Lead != null) Object.Destroy(Lead.gameObject); Lead = null; } }
                }
                else if (reinT > 8) { undone = true; reachT = 0; }
                return true;
            }
            reachT += dt; hands.stoop = 0; hands.to[1] = null; if (reachT < 0.55f) return true;
            if (rein == Rein.Clip) { Reined_Off(); job = null; return true; }
            rein = Rein.None; Pet.ghost = false; Session.Wait(false); p.doing = null; p.drill = Session.Step; if (!Session.Here) { clear = Aside(); reinT = 0; } return true;
        }
        /// <summary>For tests: how far your fingers were from the ring when it clicked, metres.</summary>
        public float LeadReach { get; private set; } = 9;

        /// <summary>Where you'll stand: straight back from here till you're well clear of the kit.</summary>
        Vector3? Aside()
        {
            var s = Session; var q = Quaternion.Inverse(s.turn); var me = GameData.ToUnity(Ctx.Player.pos); var l = q * (me - s.at); float x = s.Room.y / 2 + 1.3f, z = s.Room.x / 2 + 1.3f; float ox = x - Mathf.Abs(l.x), oz = z - Mathf.Abs(l.z);
            if (ox <= 0 || oz <= 0) { ox = 0; oz = 9; }
            Vector3 At(bool side, float more) => s.at + s.turn * (side ? new Vector3((l.x >= 0 ? 1 : -1) * (Mathf.Abs(l.x) + ox + more), 0, l.z) : new Vector3(l.x, 0, (l.z >= 0 ? 1 : -1) * (Mathf.Abs(l.z) + oz + more)));
            foreach (float more in new[] { 0.9f, 0, -0.5f }) foreach (bool side in new[] { ox <= oz, ox > oz }) { var p = At(side, more); if ((p - me).magnitude < 7 && Standable(p)) return new Vector3(p.x, me.y, p.z); }
            return me;
        }

        /// <summary>Your buttons, at either end of it. True: it has you.</summary>
        bool Led(CommandFrame c)
        {
            var you = Ctx.Player; bool push = new Vector2(c.MoveX, c.MoveZ).magnitude > 0.25f;
            if (rein == Rein.Unclip || rein == Rein.Clip) { c.MoveX = c.MoveZ = 0; c.Run = false; Square(ToRing, 0.14f, 5); return true; }
            if (!clear.HasValue) return false;
            if (push) { clear = null; you.yawOverride = null; return false; }
            var gap = clear.Value - GameData.ToUnity(you.pos); gap.y = 0;
            if (gap.magnitude > 0.16f && squareT <= 0) { var g = gap.normalized * Mathf.Clamp(gap.magnitude * 1.6f, 0.35f, 0.8f); c.MoveX = g.x; c.MoveZ = g.z; c.Run = false; you.yawOverride = null; if (reinT > 9) squareT = 1; reinT += K.DT; return true; }
            // There: round to face the kit, once, and that's you.
            c.MoveX = c.MoveZ = 0; squareT += K.DT; if (Square(Session.at - GameData.ToUnity(you.pos), 0.10f, 2) || squareT > 3) { clear = null; squareT = 0; you.yawOverride = null; } return true;
        }

        /// <summary>Turn on the spot to face that way. True: you are.</summary>
        internal bool Square(Vector3 way, float quick, float near)
        {
            var you = Ctx.Player; float now = you.fwd.Yaw * Mathf.Rad2Deg, off = Mathf.DeltaAngle(now, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg); if (Mathf.Abs(off) <= near) { you.yawOverride = you.fwd.Yaw; return true; }
            float yaw = (now + Mathf.Clamp(off * quick, -4.5f, 4.5f)) * Mathf.Deg2Rad; you.yawOverride = yaw; you.fwd = V2.FromYaw(yaw); return false;
        }
    }
}
