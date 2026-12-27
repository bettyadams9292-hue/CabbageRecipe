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
        static Vector3 U3(HardGraft.Sim.V3 v) => new Vector3(v.x, v.y, v.z);
        /// <summary>Every breed out on the lead: off, running, turning, stopping, sitting, lying, up again. How well it keeps by you, and pictures of each.</summary>
        IEnumerator Parade()
        {
            foreach (var id in D.Data.breeds.Keys.Where(x => only.Length == 0 || only.Contains(x)).ToArray())
            {
                Hud.Current.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(0.8f);
                var coats = D.Data.breeds[id].coats; D.Adopt(id, coats[0], "Rex"); D.Life.months = 30; D.Life.food = D.Life.water = D.Life.rest = 0.9f; D.Restless = false;
                yield return Until(() => D.PetView != null && D.Lead != null, 3); yield return Secs(0.6f);
                var v = D.PetView; if (v == null) { Check(id, false); continue; }
                float far = 0, jerk = 0, turn = 0, jump = 0, last = 0, you0 = 0; Vector3 me0 = GameData.ToUnity(P.pos); var trace = new List<string>(); string worst = ""; Vector3 was = v.transform.position, speed = Vector3.zero; float face = v.transform.eulerAngles.y; var showed = new List<string>(); string jerked = "", hit = ""; float gap = 9; int touching = 0, looks = 0;
                IEnumerator Go(float secs, string shot, float at, float side, float up, float ahead)
                {
                    float t0 = Time.realtimeSinceStartup; bool done = shot == null; bool fresh = true;
                    while (Time.realtimeSinceStartup - t0 < secs)
                    {
                        yield return new WaitForEndOfFrame(); float dt = Time.deltaTime; if (fresh || dt < 0.004f || dt > 0.06f) { if (!fresh && dt > 0.06f) speed = (v.transform.position - was) / dt; if (!fresh) trace.Add($"[{dt * 1000:0} ms, not counted: {(v.transform.position - was).magnitude / dt:0.0}, sim {new Vector2(v.fighter.vel.x, v.fighter.vel.z).magnitude:0.0}]"); fresh = false; me0 = GameData.ToUnity(P.pos); was = v.transform.position; face = v.transform.eulerAngles.y; continue; }
                        var now = (v.transform.position - was) / dt; var yo = GameData.ToUnity(P.pos); float you = (yo - me0).magnitude / dt; me0 = yo; far = Mathf.Max(far, Apart); jump = Mathf.Max(jump, now.magnitude);
                        trace.Add($"{dt * 1000:0} ms {now.magnitude:0.0} sim {new Vector2(v.fighter.vel.x, v.fighter.vel.z).magnitude:0.0}"); float a = (now - speed).magnitude; if (a > jerk) { worst = string.Join(", ", trace.Skip(trace.Count - 6)); jerk = a; jerked = v.Showing + $" ({speed.magnitude:0.0} to {now.magnitude:0.0} m/s, frames of {last * 1000:0} and {dt * 1000:0} ms; you, {you0:0.0} to {you:0.0})"; } you0 = you; speed = now; last = dt; was = v.transform.position;
                        turn = Mathf.Max(turn, Mathf.Abs(Mathf.DeltaAngle(face, v.transform.eulerAngles.y)) / dt); face = v.transform.eulerAngles.y;
                        if (showed.Count == 0 || showed[showed.Count - 1] != v.Showing) showed.Add(v.Showing);
                        // Your legs (the first four of what the lead goes round) against its body (the rest).
                        if (D.Lead != null && D.Lead.lead.bodies.Count > 4)
                        {
                            var all = D.Lead.lead.bodies; float g = 9;
                            for (int i = 0; i < 4; i++) for (int j = 4; j < all.Count; j++) for (int s = 0; s <= 4; s++) for (int u = 0; u <= 4; u++)
                                g = Mathf.Min(g, Vector3.Distance(Vector3.Lerp(U3(all[i].a), U3(all[i].b), s / 4f), Vector3.Lerp(U3(all[j].a), U3(all[j].b), u / 4f)) - all[i].r - all[j].r);
                            looks++; if (g < -0.02f) touching++; if (g < gap) { gap = g; hit = v.Showing; }
                        }
                        if (!done && Time.realtimeSinceStartup - t0 > at) { done = true; Shoot("parade-" + id + "-" + shot, v, side, up, ahead, 38, 0.38f, true); }
                    }
                }
                Press(Key.W); yield return Go(0.55f, "1off", 0.35f, -2.2f, 0.5f, 0.3f); yield return Go(0.9f, "2go", 0.7f, -2.0f, 0.45f, 0.9f);
                Press(Key.A); yield return Go(0.7f, "3turn", 0.4f, -1.6f, 0.6f, 1.6f); Release(Key.W); Release(Key.A);
                yield return Go(0.9f, "4stop", 0.6f, -2.0f, 0.5f, 0.6f);
                yield return Until(() => v.Showing == "sit", 9); yield return Go(0.5f, "5sit", 0.4f, -1.8f, 0.4f, 1.2f);
                Press(Key.D); yield return Go(0.9f, "6up", 0.25f, -1.9f, 0.5f, 0.9f); Release(Key.D); yield return Go(0.6f, null, 0, 0, 0, 0);
                Check(id + ": keeps by you on the lead", far < 2.0f, $"{far:0.0} m at most; {string.Join(" ", showed)}");
                Check(id + ": you don't walk through each other", touching < looks * 0.03f, $"{touching} of {looks} looks touching; {gap * 100:0} cm apart at the closest, in {hit}");
                Check(id + ": doesn't jerk or jump", jerk < 2.5f && jump < 9, $"{jerk:0.0} m/s of change in a frame at most, in {jerked}; {jump:0.0} m/s; turns {turn:0} deg/s"); Say("  up to its sharpest: " + worst); Say($"  the ground: a look took {DogGround.Longest:0.00} ms at most, {DogGround.Finding:0.00} of it finding meshes, {DogGround.Near} near"); DogGround.Longest = DogGround.Finding = 0;
            }
        }
    }
}
#endif
