using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// What your dog makes of the street. A few times a second it picks the one thing most worth its attention: a noise,
    /// somebody who means you harm, a car close by, a person going past. Its head and ears go to it. It growls at trouble
    /// before you're in it, so keeping an eye on the dog is a real warning. A puppy notices everything and is frightened of
    /// cars; a taught dog lets most of it go.
    /// </summary>
    public sealed partial class DogSystem
    {
        /// <summary>What it has noticed: "", "noise", "trouble", "car", "person". (The tests read it.)</summary>
        public string Noticing { get; private set; } = "";
        readonly Mover[] near = new Mover[24];
        Vector3 noiseAt;
        float noiseUntil, nextLook, nextGrowl, nextWhine, nextBark, noticedUntil, boredUntil;
        Fighter wary;

        /// <summary>Something loud went off here: it looks.</summary>
        public void Heard(Vector3 at) { noiseAt = at; noiseUntil = Time.time + 2.2f; }

        void Senses(bool inside)
        {
            if (PetView == null) return;
            if (Life.asleep || Pet.dog.pet.inTrouble) { PetView.Attend(null, 0); Noticing = ""; return; }
            Vector3 me = PetView.transform.position;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.2f;
                About(me);
                bool pup = Life.Stage.id == "puppy";
                float heed = Mathf.Lerp(1, 0.45f, Life.training);   // how easily it's taken off what it's doing
                string what = ""; Vector3 at = default; float ears = 0;

                Fighter bad = null; float close = 13;
                foreach (var o in Ctx.world.Sim.fighters)
                {
                    if (o.team != "enemy" || o.IsKO || o.dog != null && o.dog.gone) continue;
                    float d = Ctx.Player.DistTo(o);
                    if (d < close) { close = d; bad = o; }
                }
                if (bad != null)
                {
                    what = "trouble"; at = GameData.ToUnity(bad.pos) + Vector3.up * 1.4f; ears = 1;
                    if (Time.time > nextGrowl)
                    {
                        nextGrowl = Time.time + Random.Range(2.2f, 4f);
                        if (pup && Random.value < 0.6f) Voice(PetView, "dog_whine", 0.3f);
                        else Voice(PetView, "dog_growl", 0.42f);
                    }
                    if (bad != wary) { wary = bad; if (!pup && Time.time > nextBark) { nextBark = Time.time + 6; PetView.Bark(); Voice(PetView, "dog_bark", 0.7f); } }
                }
                else
                {
                    wary = null;
                    if (Time.time < noiseUntil) { what = "noise"; at = noiseAt; ears = 1; }
                    else if (!inside)
                    {
                        int n = Movers.Field?.Near(me, 9, near) ?? 0;
                        float best = 0;
                        for (int i = 0; i < n; i++)
                        {
                            var m = near[i];
                            float d = Vector3.Distance(m.at, me), pace = m.velocity.magnitude;
                            float want = m.kind == MoverKind.Car ? (pace > 1.5f ? (pup ? 1.5f : 0.7f) * (1 - d / 10) : 0) : m.kind == MoverKind.Person ? (1 - d / 6.5f) * (pace > 0.2f ? 1 : 0.6f) : 0;
                            if (want <= best || want < 0.62f - 0.4f * heed) continue;
                            best = want;
                            what = m.kind == MoverKind.Car ? "car" : "person";
                            at = m.at + Vector3.up * (what == "car" ? 0.8f : 1.35f);
                            ears = what == "car" && pup ? -1 : 0.7f;
                        }
                    }
                }
                // It loses interest: nobody stares at the same person all the way down the street.
                if (what == "person" && Time.time < boredUntil) what = "";
                if (what == "person" && Noticing != "person") noticedUntil = Time.time + Random.Range(1.5f, 4f) * (pup ? 1.6f : 1);
                if (what == "person" && Time.time > noticedUntil) { what = ""; boredUntil = Time.time + Random.Range(2f, 5f); }
                // Another dog about is the most interesting thing in the street.
                if (what == "" || what == "person")
                {
                    Fighter mate = null; float by = 9;
                    foreach (var o in Ctx.world.Sim.fighters) if (o != Pet && o.dog != null && !o.dog.gone && Pet.DistTo(o) < by) { by = Pet.DistTo(o); mate = o; }
                    if (mate != null) { what = "dog"; at = GameData.ToUnity(mate.pos) + Vector3.up * 0.5f; ears = 1; }
                }
                Noticing = what;
                PetView.Attend(what == "" ? (Vector3?)null : at, ears);
            }

            // Asking for something: a whine now and again, not a car alarm.
            bool asking = Life.food < 0.2f || Life.water < 0.2f || inside && Life.NeedsToGo() != null;
            if (asking && Time.time > nextWhine) { nextWhine = Time.time + Random.Range(25, 45); Voice(PetView, "dog_whine", 0.32f); }
        }

        /// <summary>A dog's voice, from its mouth: higher from a small one, deeper from a big breed.</summary>
        static void Voice(DogView v, string set, float gain, float delay = 0)
        {
            if (v == null || v.fighter == null) return;
            float size = v.growth.size * Mathf.Clamp(v.Height / 0.62f, 0.7f, 1.15f);
            Sound.Sounds.Play(set, gain * Mathf.Lerp(0.6f, 1, v.growth.size), Mathf.Clamp(1 / Mathf.Pow(Mathf.Max(0.3f, size), 0.55f), 0.85f, 1.7f), delay, 0.05f, v.transform.position + Vector3.up * 0.5f);
        }
    }
}
