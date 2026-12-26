#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HardGraft.Game.Sound;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "senses": what your dog notices on a street, and that you can hear it.</summary>
    public sealed partial class DogPlayTest
    {

        IEnumerator Senses()
        {
            yield return Have(24);
            var v = D.PetView; ctx.areas.Arrive("t1d1", "", false); yield return Secs(2); v = D.PetView;
            if (v == null) { Check("a dog", false); yield break; }
            float LooksAt(Vector3 at) { var a = v.Head.position - v.transform.position; var to = at - v.Head.position; to.y = 0; var h = v.Head.position - v.Pelvis.position; h.y = 0; return Vector3.Angle(v.transform.forward, to); }

            // A noise to one side.
            var spot = v.transform.position + v.transform.right * 6 + v.transform.forward * 3; var before = v.Head.rotation;
            D.Heard(spot); yield return Secs(1); Check("it looks at a noise", D.Noticing == "noise" && Quaternion.Angle(before, v.Head.rotation) > 15, D.Noticing + ", head turned " + Quaternion.Angle(before, v.Head.rotation).ToString("0") + "°, " + LooksAt(spot).ToString("0") + "° away"); Shoot("senses-noise", v, 1.2f, 0.4f, 1.8f, 36);

            // Down the street: people and cars.
            var seen = new System.Collections.Generic.Dictionary<string, float>(); Press(Key.W); float end = Time.realtimeSinceStartup + 16; bool shot = false; int most = 0, turn = 0; var buf = new HardGraft.Game.World.Mover[64];
            while (Time.realtimeSinceStartup < end)
            {
                foreach (var a in ctx.world.Actors.ToArray()) if (a.fighter.team == "enemy" && !a.fighter.IsKO) ctx.areas.TakeOut(a.fighter);   // nobody to fight just now
                most = Mathf.Max(most, HardGraft.Game.World.Movers.Field?.Near(v.transform.position, 9, buf) ?? -1);
                if (Time.realtimeSinceStartup > end - 8 && turn == 0) { turn = 1; Release(Key.W); Press(Key.S); }
                seen[D.Noticing] = (seen.TryGetValue(D.Noticing, out float t) ? t : 0) + Time.deltaTime;
                if (!shot && D.Noticing == "person") { shot = true; yield return Secs(0.4f); Shoot("senses-person", v, 1.6f, 0.6f, 2.6f, 50, 0.5f, true); }
                yield return null;
            }
            Release(Key.W); Release(Key.S); Say("  at most " + most + " movers within 9 m");
            Say("  on the walk: " + string.Join(", ", seen.Select(kv => (kv.Key == "" ? "nothing" : kv.Key) + " " + kv.Value.ToString("0.0") + " s")));
            // Whoever happens to be about can't be counted on, so one made-up person walks past it, then one made-up car.
            foreach (var (kind, what, side, pace) in new[] { (HardGraft.Game.World.MoverKind.Person, "person", 2.5f, 1.3f), (HardGraft.Game.World.MoverKind.Car, "car", 3.5f, 7f) })
            {
                yield return Secs(5.5f); v = D.PetView; if (v == null) { Check("a dog", false); yield break; }
                var mid = v.transform.position + v.transform.right * side; var way = v.transform.forward; float at0 = -1.5f * pace, longest = 0; var from = v.Head.rotation; float turned = 0;
                for (float g = 0; g < 3; g += Time.deltaTime)
                {
                    HardGraft.Game.World.Movers.Field.Report(new HardGraft.Game.World.Mover { id = -987654, kind = kind, at = mid + way * (at0 + g * pace), velocity = way * pace, radius = 0.3f, length = 0.6f });
                    if (D.Noticing == what) { longest += Time.deltaTime; turned = Mathf.Max(turned, Quaternion.Angle(from, v.Head.rotation)); } yield return null;
                }
                HardGraft.Game.World.Movers.Field.Remove(-987654); Check("it notices a " + what + " going by, and its head goes to it", longest > 0.3f && turned > 10, longest.ToString("0.0") + " s, head turned " + turned.ToString("0") + "°");
            }
            Check("it isn't staring all the time", seen.TryGetValue("", out float none) && none > 3);

            // Somebody who means it, but further off than a fight.
            int growls = Heard("dog_growl"), barks = Heard("dog_bark"); yield return Secs(1);
            var foe = Lad(D.Data.rules.petFightRange + 4); float t0 = Time.realtimeSinceStartup; bool warned = false, early = false;
            while (Time.realtimeSinceStartup < t0 + 6 && !D.Pet.dog.pet.inTrouble) { if (D.Noticing == "trouble") { warned = true; if (Heard("dog_growl") > growls) early = true; } yield return null; }
            Check("it sees trouble before you're in it", warned); Check("and growls or barks", early || Heard("dog_bark") > barks, (Heard("dog_growl") - growls) + " growls, " + (Heard("dog_bark") - barks) + " barks");
            ctx.areas.TakeOut(foe);
        }
    }
}
#endif
