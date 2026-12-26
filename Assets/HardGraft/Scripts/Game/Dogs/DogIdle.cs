using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// What your dog does with itself when nobody's asking anything of it. It stands a moment, has a sniff about, sits, lies
    /// down, rolls onto a hip, shifts, has a scratch, stretches when it gets up. Every wait is a different length and nothing
    /// is done twice running. What's going on comes first: it doesn't settle with somebody it doesn't like about, a noise
    /// brings a lying dog up onto its elbows, and it gets up when you go.
    /// </summary>
    public sealed partial class DogSystem
    {
        /// <summary>Whether it finds things to do. Off, it only sits and lies down (the tests of other things use that).</summary>
        public bool Restless = true;
        /// <summary>What it's doing of its own accord, or null: sniff | shake | scratch | stretch. (The tests read it.)</summary>
        public string Fidget => job == "nose" ? "sniff" : fidget;

        string fidget, lastFidget, lying = "lie";
        float fidgetFor, nextFidget, sitAt = 3, lieAt = 20, turnOver, nosing, sinceDown;
        bool eased, wasDown;

        /// <summary>How it's stood, sat or lying now you've stopped. Null: on its feet.</summary>
        string AtEase(float dt, bool inside)
        {
            float now = Time.time;
            if (still <= 0)
            {
                eased = false; fidget = null;
                return null;
            }
            if (!eased)
            {
                // You've just stopped. How long before it bothers to sit is different every time.
                eased = true;
                bool pup = Life.Stage.id == "puppy";
                sitAt = Random.Range(2.4f, 3.9f) * (pup ? 1.2f : 1);
                lieAt = sitAt + Random.Range(13f, 18f);
                nextFidget = now + Random.Range(0.6f, 1.6f);
                lying = "lie"; turnOver = 0; wasDown = false;
            }
            if (Life.asleep) { fidget = null; wasDown = true; return "sleep"; }

            // Somebody it doesn't like: up on its feet, facing them, till they've gone.
            if (Noticing == "trouble") { fidget = null; sitAt = still + 3; lieAt = still + 18; return null; }

            if (fidget != null)
            {
                fidgetFor -= dt;
                if (fidgetFor > 0) return fidget;
                fidget = null;
                nextFidget = now + Random.Range(5f, 12f);
            }
            bool down = still > lieAt, sat = still > sitAt;
            if (Restless && now > nextFidget && Noticing != "noise" && Noticing != "car")
            {
                if (down) { }
                else if (sat) { if (PetView.Showing == "sit") Do(Random.value < 0.6f ? "scratch" : "shake", now); }
                else if (!inside && Random.value < 0.45f && Nose(now)) return "sniff";
                else Do(Random.value < 0.35f ? "shake" : "sniff", now);
                if (fidget != null) return fidget;
            }
            if (!down) return sat ? "sit" : null;

            // Lying: up on its elbows, over on one hip, its chin on its paws, and back, as it gets stiff or bored. Anything
            // going on brings its head up again.
            wasDown = true;
            if (turnOver <= 0) turnOver = now + Random.Range(7f, 14f);
            if (Noticing == "noise" || Noticing != "" && lying == "sleep") { if (lying == "sleep" || Noticing == "noise") lying = "lie"; turnOver = now + Random.Range(6f, 12f); }
            else if (Restless && now > turnOver)
            {
                lying = lying != "lie" ? "lie" : Random.value < 0.55f ? "rest" : "sleep";
                turnOver = now + (lying == "lie" ? Random.Range(6f, 12f) : Random.Range(14f, 30f));
            }
            return lying;
        }

        void Do(string what, float now)
        {
            if (what == lastFidget && Random.value < 0.7f || !PetView.Knows(what)) { nextFidget = now + Random.Range(4f, 9f); lastFidget = null; return; }
            fidget = lastFidget = what;
            fidgetFor = what == "scratch" ? 3 : what == "shake" ? 1.3f : what == "stretch" ? 3.4f : Random.Range(1.6f, 3.2f);
        }

        /// <summary>Off to smell something a step or two away, as far as the lead lets it.</summary>
        bool Nose(float now)
        {
            var you = Ctx.Player; var p = Pet.dog.pet;
            if (p.stay || lastFidget == "nose") return false;
            // Out to its own side or in front of you, never behind your back or across your feet.
            var way = V2.FromYaw(you.fwd.Yaw + Random.Range(-1.9f, -0.35f));
            float reach = Random.Range(0.9f, 1.35f);
            var at = GameData.ToUnity(you.pos) + new Vector3(way.x * reach, 0, way.z * reach);
            var clear = Ctx.areas != null ? Ctx.areas.ClearSpot(at) : at;
            if ((clear - at).magnitude > 0.3f) return false;
            foreach (var o in p.around) if (Vector2.Distance(new Vector2(o.x, o.z), new Vector2(clear.x, clear.z)) < 0.9f) return false;
            lastFidget = job = "nose"; busy = -1; nosing = Random.Range(2.2f, 4.5f);
            p.errand = new V3(clear.x, 0, clear.z); p.toward = null; p.doing = "sniff";
            nextFidget = now + Random.Range(6f, 13f);
            return true;
        }

        /// <summary>Up after a lie down, with you still stood there: it has a stretch first.</summary>
        void Stretch(bool moving)
        {
            bool isDown = PetView.Showing == "lie" || PetView.Showing == "rest" || PetView.Showing == "sleep";
            if (isDown) { sinceDown = Time.time; wasDown = true; }
            else if (wasDown && !PetView.Settled && PetView.Shifting == null)
            {
                wasDown = false;
                if (Restless && !moving && job == null && Noticing != "trouble" && Time.time - sinceDown < 4 && PetView.Knows("stretch")) { fidget = lastFidget = "stretch"; fidgetFor = 3.4f; }
            }
        }


        /// <summary>Who's stood where it might want to walk, so it goes round them.</summary>
        void About(Vector3 me)
        {
            var around = Pet.dog.pet.around;
            around.Clear();
            int count = Movers.Field?.Near(me, 2.6f, near) ?? 0;
            for (int i = 0; i < count; i++) if (near[i].kind != MoverKind.Player) around.Add(new V3(near[i].at.x, 0, near[i].at.z));
            foreach (var o in Ctx.world.Sim.fighters)
                if (o != Pet && o != Ctx.Player && !o.IsKO && Pet.DistTo(o) < 2.6f) around.Add(o.pos);
        }
    }
}
