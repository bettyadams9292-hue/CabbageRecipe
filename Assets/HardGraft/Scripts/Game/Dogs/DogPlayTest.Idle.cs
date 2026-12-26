#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    public sealed partial class DogPlayTest
    {
        /// <summary>Left to itself: sitting down, lying down, getting up to follow you, and what it finds to do.</summary>
        IEnumerator Idle()
        {
            yield return Have(30);
            var v = D.PetView; if (v == null) { Check("a dog", false); yield break; }
            var order = new List<string>(); float jump = 0, slide = 0, under = -9; string jumped = "", slid = "";
            Vector3 hip = default, head = default, stood = default; var paw = new Vector3[4]; bool have = false;
            // Watches it a frame at a time: nothing may snap, slide along on its bottom, or go into the ground.
            IEnumerator Watch(System.Func<bool> until, float most)
            {
                float end = Time.realtimeSinceStartup + most; have = false;
                while (!until() && Time.realtimeSinceStartup < end)
                {
                    yield return new WaitForEndOfFrame();
                    if (order.Count == 0 || order[order.Count - 1] != v.Showing) order.Add(v.Showing);
                    float dt = Mathf.Max(Time.deltaTime, 0.004f);
                    if (have && dt < 0.05f)
                    {
                        var went = v.transform.position - stood;       // getting about isn't a snap
                        float q = Mathf.Max((v.Pelvis.position - hip - went).magnitude, (v.Head.position - head - went).magnitude * 0.6f) / dt;
                        if (q > jump) { jump = q; jumped = v.Showing; }
                        if (v.Settled) for (int i = 0; i < 2; i++) { var m = v.Ball(i).position - paw[i]; m.y = 0; if (v.Showing == "sit" && m.magnitude / dt > slide) { slide = m.magnitude / dt; slid = v.Showing; } }
                    }
                    under = Mathf.Max(under, v.GroundY - v.Pelvis.position.y);
                    hip = v.Pelvis.position; head = v.Head.position; stood = v.transform.position; for (int i = 0; i < 4; i++) paw[i] = v.Ball(i).position; have = true;
                }
            }
            yield return Watch(() => v.Showing == "sit", 9);
            Check("it sits down, not just appears sat", order.Contains("sitdown") && v.Showing == "sit", string.Join(" > ", order)); order.Clear();
            yield return Watch(() => false, 1); Shoot("idle-sat", v, -1.7f, 0.35f, 1.3f, 32, 0.35f);
            // Off you go: up first, then after you.
            var from = GameData.ToUnity(D.Pet.pos); float slidSat = 0; Press(Key.W);
            float go = Time.realtimeSinceStartup + 1.6f, upAt = 0, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < go) { yield return new WaitForEndOfFrame(); if (order.Count == 0 || order[order.Count - 1] != v.Showing) order.Add(v.Showing); if (v.Settled) slidSat = Vector3.Distance(from, GameData.ToUnity(D.Pet.pos)); else if (upAt == 0) upAt = Time.realtimeSinceStartup - t0; }
            Check("it gets up before it follows", order.Contains("situp") && slidSat < 0.12f && upAt < 0.9f, $"{string.Join(" > ", order)}; moved {slidSat * 100:0} cm sat; up in {upAt:0.0} s; {Apart:0.0} m from you");
            Release(Key.W); order.Clear();
            yield return Watch(() => v.Showing == "lie", 32);
            Check("it lies down from sitting", order.Contains("liedown") && v.Showing == "lie", string.Join(" > ", order)); order.Clear();
            yield return Watch(() => false, 1); Shoot("idle-lying", v, -1.7f, 0.5f, 1.3f, 32, 0.2f);
            from = GameData.ToUnity(D.Pet.pos); slidSat = 0; upAt = 0; Press(Key.W); go = Time.realtimeSinceStartup + 2.2f; t0 = Time.realtimeSinceStartup; float far = 0;
            while (Time.realtimeSinceStartup < go) { yield return new WaitForEndOfFrame(); far = Mathf.Max(far, Apart); if (order.Count == 0 || order[order.Count - 1] != v.Showing) order.Add(v.Showing); if (v.Settled) slidSat = Vector3.Distance(from, GameData.ToUnity(D.Pet.pos)); else if (upAt == 0) upAt = Time.realtimeSinceStartup - t0; }
            Release(Key.W);
            Check("it gets up from lying and catches up", order.Contains("lieup") && slidSat < 0.35f && Apart < 1.7f, $"{string.Join(" > ", order)}; moved {slidSat * 100:0} cm lying; up in {upAt:0.0} s; {far:0.0} m at most, {Apart:0.0} now");
            Check("nothing snaps", jump < 3.2f, $"{jump:0.0} m/s at most, in {jumped}");
            Check("sat, its front paws stay put", slide < 0.25f, $"{slide * 100:0} cm/s at most");
            Check("its hips stay above the ground", under < 0, $"{-under * 100:0} cm");

            // Left alone it finds things to do.
            D.Restless = true; var did = new List<string>(); var poses = new HashSet<string>(); string was = null; int shot = 0; have = false; jump = 0;
            float till = Time.realtimeSinceStartup + 75;
            float half = till - 40; bool walked = false;
            while (Time.realtimeSinceStartup < till)
            {
                // Half way through you walk on a few steps and stop again.
                if (!walked && Time.realtimeSinceStartup > half) { walked = true; Press(Key.W); yield return Secs(1.2f); Release(Key.W); }
                yield return Watch(() => false, 0.1f); poses.Add(v.Showing);
                string now = D.Fidget; if (now != was) { was = now; if (now != null) { did.Add(now); if (shot++ < 6) { yield return Watch(() => v.Showing == now, 4); yield return Watch(() => false, 0.7f); Shoot("idle-does-" + shot + "-" + now, v, -1.7f, 0.4f, 1.3f, 36, 0.35f); } } }
                if (v.Showing == "rest" && poses.Add("rest-shot")) { yield return Watch(() => false, 1.3f); Shoot("idle-rest", v, 1.7f, 0.5f, 1.3f, 32, 0.2f); }
            }
            Check("left alone it finds things to do", did.Count >= 2, string.Join(" ", did) + "; showed " + string.Join(" ", poses));
            Check("nothing snaps doing them", jump < 3.2f, $"{jump:0.0} m/s at most, in {jumped}");
            // Up off the floor for no reason but that you called it: a stretch.
            yield return Watch(() => v.Showing == "lie" || v.Showing == "rest", 30);
            D.Heard(v.transform.position + Vector3.right * 4); yield return Watch(() => false, 1.2f);
            Check("a noise has it look, still lying", D.Noticing == "noise" && v.Settled, D.Noticing + " " + v.Showing);
            D.Restless = false;
        }
    }
}
#endif
