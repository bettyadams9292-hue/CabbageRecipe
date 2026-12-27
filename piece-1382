#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    public sealed partial class DogPlayTest
    {
        IEnumerator KeyTap(Key k) { Press(k); yield return Secs(0.12f); Release(k); yield return Secs(0.2f); }

        /// <summary>
        /// Part "endings": every other way a training session can go. Too young, too old, too tired; called off while the
        /// lead's coming off, in the middle, by walking away, by somebody starting on you; begun with no lead on; and you
        /// taking over while you're being walked back. After each, nothing's left holding you or the dog.
        /// </summary>
        IEnumerator Endings()
        {
            string breed = only.Length > 0 ? only[0] : "german_shepherd"; bool X(string a) => D.Life.WontDo(D.Data.life.Activity(a)) == null;
            yield return InThePark(breed, 4); if (park == null) yield break;
            Check("a 4 month pup: tug, tunnel, stay and fetch, nothing that hurts young joints", X("tug") && X("tunnel") && X("recall") && X("fetch") && !X("drag") && !X("pole") && !X("flirt") && !X("hurdles") && !X("tyre") && !X("weave") && !X("aframe") && !X("planks") && !X("course"), string.Join(" ", DRILLS.Where(X)));
            yield return Drill(breed + " pup", "tunnel"); yield return Drill(breed + " pup", "tug");
            yield return InThePark(breed, 9); D.Life.agility = 0.3f; Check("at 9 months: low hurdles", X("hurdles") && !X("course") && D.Life.JumpHeight < 0.8f, $"{D.Life.JumpHeight:0.00} of full height"); yield return Drill(breed + " young", "hurdles");
            yield return InThePark(breed, 112); D.Life.agility = D.Life.strength = D.Life.handling = 0.5f; Check("an old dog: no more pulling or jumping", !X("drag") && !X("hurdles") && !X("pole") && X("fetch") && X("tunnel"), string.Join(" ", DRILLS.Where(X))); yield return Drill(breed + " old", "fetch");
            yield return InThePark(breed, 30); D.Life.rest = 0.05f; Check("worn out, it won't", D.Begin("tug") != null && D.Session == null, D.Life.WontDo(D.Data.life.Activity("tug"))); D.Life.rest = 0.9f;

            bool Free() => D.Session == null && D.Release == "none" && !P.yawOverride.HasValue && !D.Pet.ghost && D.Pet.dog.pet.drill == null && GameObject.Find("Training hands") == null;
            IEnumerator Home(string what, bool lead = true)
            {
                float t0 = Time.realtimeSinceStartup; while (!(Free() && (!lead || D.Lead != null)) && Time.realtimeSinceStartup - t0 < 25) yield return null; yield return Secs(0.4f); float took = Time.realtimeSinceStartup - t0;
                Check(what + ": nothing left holding you or the dog", Free() && (D.Lead != null) == lead, $"{took:0.0} s; session {(D.Session != null ? "on" : "off")}, {D.Release}, lead {(D.Lead != null ? "on" : "off")}, dog {Apart:0.0} m off, showing {D.PetView.Showing}");
                Vector3 a = GameData.ToUnity(P.pos); Press(Key.W); yield return Secs(1.0f); Release(Key.W); Check(what + ": you can walk off", (GameData.ToUnity(P.pos) - a).magnitude > 0.6f, $"{(GameData.ToUnity(P.pos) - a).magnitude:0.0} m"); yield return Secs(0.8f);
            }
            IEnumerator Going(string id) { P.pos.x = park.Value.x; P.pos.z = park.Value.z; D.Life.food = D.Life.water = D.Life.rest = 0.9f; yield return Secs(1.5f); var no = D.Begin(id); Check("starts " + id, no == null, no ?? ""); }
            IEnumerator Loose() { float t0 = Time.realtimeSinceStartup; while ((D.Release != "none" || D.SteppingBack) && Time.realtimeSinceStartup - t0 < 20) yield return null; yield return Secs(1.5f); }

            yield return Going("tug"); yield return Secs(1.0f); yield return KeyTap(Key.X); yield return Home("called off as the lead's coming off");
            yield return Going("hurdles"); yield return Loose(); yield return KeyTap(Key.X); Check("X packs it up", D.Session == null, ""); yield return Home("called off in the middle");
            yield return Going("weave"); yield return Loose(); P.pos.x += 24; yield return Home("you walk away from it");
            yield return Going("hurdles"); { float t0 = Time.realtimeSinceStartup; while (D.Release != "none" && Time.realtimeSinceStartup - t0 < 12) yield return null; yield return Secs(0.3f); bool led = D.SteppingBack; Press(Key.S); yield return Secs(0.5f); Release(Key.S); Check("push the stick and you take over from being walked back", led && !D.SteppingBack, ""); D.EndSession(); } yield return Home("after taking over");
            D.OffLead = true; yield return Secs(1.5f); yield return Going("fetch"); Check("no lead on: nothing to unclip", D.Release == "none" && D.Lead == null, D.Release); yield return Secs(2); D.EndSession(); yield return Home("no lead on", false); D.OffLead = false; yield return Secs(2); Check("clipped on when you say", D.Lead != null, "");

            yield return Going("tunnel"); yield return Loose(); var man = ctx.world.SpawnEnemy("thug", ctx.areas.ClearSpot(GameData.ToUnity(P.pos) + Vector3.right * 4), 180);
            { float t0 = Time.realtimeSinceStartup; while (D.Session != null && Time.realtimeSinceStartup - t0 < 12) yield return null; Check("trouble ends it, and the dog's straight with you", D.Session == null && D.Pet.dog.pet.inTrouble, $"{Time.realtimeSinceStartup - t0:0.0} s"); yield return Secs(1); Check("and you've your hands and feet back for it", !P.yawOverride.HasValue && GameObject.Find("Training hands") == null, D.Release); yield return Picture(breed + "-trouble"); }
            for (int i = 0; i < 30 && (ctx.areas.FightOn || i < 2); i++) { foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && !x.IsKO).ToList()) f.KnockOut(); if (P.IsKO) P.Respawn(); P.vitals.Reset(); yield return Secs(0.3f); }
            yield return Secs(6); yield return Home("after the trouble");
        }
    }
}
#endif
