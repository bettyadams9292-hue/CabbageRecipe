using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Stand about long enough and your dog gets bored of sitting. It gets up and has a wander, round you at anything from
    /// half the lead to all of it: smells things, digs, rolls in the grass, cocks its leg, goes to say hello to whoever's
    /// stood nearby, and in the end finds a place and lies down. It never walks the lead round your legs. Move off and it's
    /// back at your side.
    /// </summary>
    public sealed partial class DogSystem
    {
        // Where it'll go, degrees round from the way you're facing: from behind you on its own side to just past in front.
        const float LEFT = -168, RIGHT = 58;
        /// <summary>What it's up to on its wander: sniff | dig | roll | mark | poo | scuff | greet | yawn | sit | lie | watch | stretch | shake | walk, or null. (The tests read it.)</summary>
        public string Wandering => job != "roam" ? null : roamGoing ? "walk" : roamAct;
        /// <summary>For tests: a clean patch of grass for the next dog.</summary>
        public void Hosed() { foreach (var m in messes) if (m.go != null) UnityEngine.Object.Destroy(m.go); messes.Clear(); }
        /// <summary>For tests: the next thing it does.</summary>
        public string WanderNext;
        string roamAct, lastRoam; float roamAt, roamFor, roamT, roamAngle, roamFar, roamWalked; int roamLeft; bool roamGoing, roamDone; Vector3? roamSee; float roamBend;

        float Tether => Pet.dog.pet.lead && Pet.dog.pet.held ? Data.rules.leadLength : 3.6f;

        /// <summary>Whether it's had enough of sitting there. True: it's off.</summary>
        bool Bored(bool inside)
        {
            if (!Restless || inside || Pet.dog.pet.stay || Life.asleep || Noticing == "trouble") return false;
            if (still <= 0.05f || roamAt <= 0) { roamAt = (Life.Stage.id == "puppy" ? Random.Range(5f, 9f) : Life.Stage.id == "old" ? Random.Range(12f, 20f) : Random.Range(8f, 14f)) * (Life.rest < 0.35f ? 1.8f : 1); return false; }
            if (still < roamAt && WanderNext == null) return false;
            job = "roam"; busy = 0; fidget = null; eased = false; roamLeft = Life.rest < 0.3f ? 1 : Random.Range(2, Life.Stage.id == "old" ? 4 : 6); lastRoam = null; NextStop(); return true;
        }

        void NextStop()
        {
            var you = Ctx.Player; var me = GameData.ToUnity(you.pos); bool grass = Sound.Ground.OnGrass(PetView.transform.position); string stage = Life.Stage.id; roamT = 0; roamDone = false; roamSee = null; roamWalked = 0;
            string pick = WanderNext; WanderNext = null;
            if (pick == null)
            {
                if (roamLeft-- <= 0) pick = Random.value < (stage == "old" || Life.rest < 0.5f ? 0.85f : 0.6f) ? "lie" : "sit";
                else if (Life.poo > 0.45f) pick = "poo";
                else
                {
                    float total = 0; string got = "sniff";
                    void May(string what, float w) { if (what == lastRoam) w *= what == "sniff" ? 0.6f : 0.1f; if (w <= 0) return; total += w; if (Random.value * total < w) got = what; }
                    bool pup = stage == "puppy", old = stage == "old"; May("sniff", 3.4f); May("mark", Life.pee > 0.12f ? 1.5f : 0); May("greet", Greetable(out _) ? 2.6f : 0); May("dig", grass ? pup ? 1.4f : old ? 0.2f : 0.7f : 0); May("roll", grass && !WearsHarness ? pup ? 1.1f : 0.7f : 0);
                    May("yawn", 0.5f); May("shake", 0.5f); May("stretch", old ? 0.9f : 0.5f); May("watch", 1.0f); May("sit", 0.6f); May("lie", old ? 1.2f : 0.4f); pick = got;
                }
            }
            if ((pick == "dig" || pick == "roll") && !grass && !PetView.Knows(pick)) pick = "sniff";
            roamAct = lastRoam = pick;
            float facing = you.fwd.Yaw * Mathf.Rad2Deg; bool found = false; bool here = pick == "yawn" || pick == "stretch" || pick == "shake" || pick == "watch";
            if (pick == "greet" && Greetable(out var who))
            {
                var to = who - me; to.y = 0; float far = Mathf.Min(Tether * 0.95f, to.magnitude - 0.62f - 0.25f * PetView.Size); roamAngle = Mathf.DeltaAngle(facing, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); roamFar = Mathf.Max(0.8f, far); roamSee = who; found = true;
            }
            else if (pick == "greet") roamAct = pick = "sniff";
            // Half the lead to all of it, somewhere it can stand, off the road and away from anybody's feet.
            for (int i = 0; !found && i < 14; i++) { roamAngle = Random.Range(LEFT, RIGHT); roamFar = Random.Range(0.5f, 0.97f) * Tether; found = Standable(Spot(roamAngle, roamFar)) && !Fouled(Spot(roamAngle, roamFar)); }
            roamGoing = found && !here; if (!found && !here) roamAct = "watch";
            switch (roamAct) { case "sniff": roamFor = Random.Range(2f, 5f); break; case "dig": roamFor = Random.Range(2.4f, 4.8f); break; case "roll": roamFor = 5.4f; break; case "mark": roamFor = 4.0f; break; case "poo": roamFor = 5.4f; break; case "scuff": roamFor = 1.6f; break; case "greet": roamFor = Random.Range(3f, 6f); break; case "yawn": roamFor = 2.15f; break; case "stretch": roamFor = 3.4f; break; case "shake": roamFor = 1.3f; break; case "sit": roamFor = Random.Range(5f, 11f); break; case "lie": roamFor = Random.Range(18f, 40f); break; default: roamFor = Random.Range(1.6f, 3.6f); break; }
            lying = "lie"; turnOver = 0;
        }

        Vector3 Spot(float angle, float far) => GameData.ToUnity(Ctx.Player.pos) + Quaternion.Euler(0, Ctx.Player.fwd.Yaw * Mathf.Rad2Deg + angle, 0) * Vector3.forward * far;

        /// <summary>Where it's been. A dog won't sit, lie or roll in that; it'll sniff and mark right beside it, and only not stand in it.</summary>
        bool Fouled(Vector3 p) { bool down = roamAct == "sit" || roamAct == "lie" || roamAct == "roll" || roamAct == "greet"; foreach (var m in messes) if (m.go != null) { var d = m.go.transform.position - p; d.y = 0; if (d.magnitude < (down ? 0.55f + 0.45f * PetView.Size : m.wet ? 0.12f : 0.35f)) return true; } return false; }

        bool Standable(Vector3 p)
        {
            if (Ctx.world.Sim.arena.Blocked(p.x, p.z, 0.30f)) return false;
            if (Town.Map != null && Town.Map.NearestRoad(p, 12, out var road, out _, out float side) && road.cars && Mathf.Abs(side) < road.width / 2 + 0.25f) return false;
            foreach (var o in Pet.dog.pet.around) if (new Vector2(o.x - p.x, o.z - p.z).magnitude < 0.8f) return false;
            return true;
        }

        /// <summary>Somebody stood near enough to say hello to, or near enough to try.</summary>
        bool Greetable(out Vector3 at)
        {
            at = default; var me = GameData.ToUnity(Ctx.Player.pos); int n = Movers.Field?.Near(me, Tether + 2.2f, near) ?? 0; float best = 99; float facing = Ctx.Player.fwd.Yaw * Mathf.Rad2Deg;
            void Try(Vector3 p) { var to = p - me; to.y = 0; float a = Mathf.DeltaAngle(facing, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); if (a < LEFT || a > RIGHT + 12 || to.magnitude < 1.1f || to.magnitude >= best) return; best = to.magnitude; }
            for (int i = 0; i < n; i++) if (near[i].kind == MoverKind.Person && near[i].velocity.magnitude < 0.7f) { float was = best; Try(near[i].at); if (best < was) at = near[i].at; }
            foreach (var o in Ctx.world.Sim.fighters) if (o != Pet && o != Ctx.Player && !o.IsKO && o.dog == null && o.team != "enemy" && o.DistTo(Ctx.Player) < Tether + 2.2f) { float was = best; var p = GameData.ToUnity(o.pos); Try(p); if (best < was) at = p; }
            at.y = 0; return best < 90;
        }

        /// <summary>For tests: whether there's somebody to say hello to.</summary>
        public string Greeting => Greetable(out var at) ? "somebody " + (at - GameData.ToUnity(Ctx.Player.pos)).magnitude.ToString("0.0") + " m off" : "nobody";
        /// <summary>On its wander. False: it's done, or you've moved.</summary>
        bool Roam(float dt, bool moving, bool inside)
        {
            var p = Pet.dog.pet; if (moving || inside || p.stay || Noticing == "trouble") { StopRoam(); return false; }
            roamT += dt; var me = GameData.ToUnity(Ctx.Player.pos); var it = GameData.ToUnity(Pet.pos);
            if (roamGoing)
            {
                // Round you, not straight across: a bit further round the ring each time.
                var off = it - me; off.y = 0; float facing = Ctx.Player.fwd.Yaw * Mathf.Rad2Deg, now = Mathf.DeltaAngle(facing, Mathf.Atan2(off.x, off.z) * Mathf.Rad2Deg); if (now > RIGHT + 60) now -= 360; float left = roamAngle - now, far = Mathf.Max(0.55f, off.magnitude);
                roamBend += dt; float step = Mathf.Clamp(left, -1, 1) * Mathf.Min(Mathf.Abs(left), 0.75f / far * Mathf.Rad2Deg), wave = Mathf.Sin(roamBend * 1.3f) * 0.12f; bool close = Mathf.Abs(left) * Mathf.Deg2Rad * far < 0.35f; var next = Spot(now + step, close ? roamFar : Mathf.Clamp(Mathf.Lerp(far, roamFar, 0.4f) + wave, 0.75f, Tether * 0.97f));
                if (!close && Ctx.world.Sim.arena.Blocked(next.x, next.z, 0.26f)) { roamGoing = false; roamAct = "sniff"; roamFor = 2.5f; roamT = 0; }
                p.errand = new V3(next.x, 0, next.z); p.toward = roamSee.HasValue ? new V3(roamSee.Value.x, 0, roamSee.Value.z) : (V3?)null; p.doing = roamAct == "sniff" && far > 0.7f && Random.value < 0.985f ? null : p.doing;
                if (close && p.arrived || roamT > 9) { if (roamT > 9 && roamAct != "greet") roamAct = "watch"; roamGoing = false; roamT = 0; }
                else { p.doing = null; return true; }
            }
            if (Noticing == "noise" && (roamAct == "sniff" || roamAct == "dig")) { p.doing = null; roamT -= dt; return true; }
            string act = roamAct; float scale = PetView.Size;
            switch (act)
            {
                case "greet":
                    if (!Greetable(out var who)) { roamT = roamFor; break; }
                    p.toward = new V3(who.x, 0, who.z); if (!roamDone && roamT > 0.8f) { roamDone = true; if (Random.value < 0.4f) Voice(PetView, "dog_whine", 0.25f); else if (Random.value < 0.3f) { PetView.Bark(); Voice(PetView, "dog_bark", 0.4f); } } break;
                case "mark":
                {
                    act = roamT < 1.0f ? "sniff" : Life.Stage.id == "puppy" ? "squat" : "pee";
                    if (!roamDone && roamT > 3.0f) { roamDone = true; var t = PetView.transform; messes.Add(new Mess { wet = true, go = DogProps.Wet(t.position - t.forward * 0.16f * scale + (act == "pee" ? t.right * 0.22f * scale : Vector3.zero), Data.life.Growth(Life.months).size * 0.7f), until = Time.time + 60 }); if (Life.pee > 0.5f) Life.Went(true, true); else Life.pee *= 0.55f; }
                    break;
                }
                case "poo":
                    act = roamT < 1.7f ? "sniff" : "poo"; if (!roamDone && roamT > 4.3f) { roamDone = true; Leave(true, PetView.transform.position - PetView.transform.forward * 0.30f * scale, false); Life.Went(false, true); } break;
                case "dig": if (roamT - roamWalked > 0.42f) { roamWalked = roamT; Sound.Sounds.Play("step_grass", 0.3f, 1.25f, 0, 0.1f, PetView.transform.position); } break;
                case "lie":
                    if (turnOver <= 0) turnOver = Time.time + Random.Range(6f, 11f); if (Noticing != "") { if (lying == "sleep") lying = "lie"; } else if (Time.time > turnOver) { lying = lying != "lie" ? "lie" : Random.value < 0.5f ? "rest" : "sleep"; turnOver = Time.time + Random.Range(7f, 16f); } act = lying; break;
                case "roll": if (PetView.Showing != "roll" && roamT < 4) roamT = Mathf.Min(roamT, 0.05f); break;
                case "watch": act = null; break;
            }
            p.doing = act; if (roamT < roamFor) return true;
            // On all fours again after a lie down or a roll: a shake or a stretch. After a poo it kicks the grass about.
            if (roamAct == "poo" && PetView.Knows("scuff") && Life.Stage.id != "puppy" && Sound.Ground.OnGrass(PetView.transform.position)) { roamAct = "scuff"; roamFor = 1.55f; roamT = 0; return true; }
            if (roamAct == "roll") { roamAct = "shake"; roamFor = 1.3f + 1.6f; roamT = 0; return true; }
            if (roamAct == "lie") { roamAct = "stretch"; roamFor = 3.4f + 1.6f; roamT = 0; roamLeft = Random.Range(2, 5); return true; }
            if (roamAct == "sit" && roamLeft < 0) roamLeft = Random.Range(2, 5);
            NextStop(); return true;
        }

        void StopRoam() { StopJob(); roamAct = null; roamGoing = false; roamAt = 0; still = Mathf.Min(still, 0.1f); }
    }
}
