#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    public sealed partial class DogPlayTest
    {
        /// <summary>Where a point of the lead is against the shapes it's kept out of: inside one, and it wasn't pushed out; clear of them all, and they don't cover the dog there.</summary>
        static string Clear(HardGraft.Sim.DogLead lead, int i)
        {
            var p = U3(lead.points[i]); float g = 9; int at = -1;
            for (int k = 0; k < lead.bodies.Count; k++)
            {
                Vector3 a = U3(lead.bodies[k].a), l = U3(lead.bodies[k].b) - a; float t = l.sqrMagnitude < 1e-8f ? 0 : Mathf.Clamp01(Vector3.Dot(p - a, l) / l.sqrMagnitude), c = Vector3.Distance(p, a + l * t) - lead.bodies[k].r;
                if (c < g) { g = c; at = k; }
            }
            return $"{g * 100:0.0} cm off shape {at} of {lead.bodies.Count}";
        }

        /// <summary>How much of the way round a point a skin goes: 1 inside it, 0 outside.</summary>
        static float Round(Vector3 p, Vector3[] v, int[] tri)
        {
            double sum = 0;
            for (int i = 0; i < tri.Length; i += 3)
            {
                Vector3 a = v[tri[i]] - p, b = v[tri[i + 1]] - p, c = v[tri[i + 2]] - p; float x = a.magnitude, y = b.magnitude, z = c.magnitude;
                sum += 2 * System.Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), x * y * z + Vector3.Dot(a, b) * z + Vector3.Dot(b, c) * x + Vector3.Dot(c, a) * y);
            }
            return Mathf.Abs((float)(sum / (4 * System.Math.PI)));
        }

        /// <summary>The lead against the dog's real skin: clipped to its ring, in your hand, never through it, slack when it can be, tight when it can't.</summary>
        IEnumerator Leash()
        {
            foreach (var id in only.Length > 0 ? only : new[] { "german_shepherd", "staffie", "cane_corso" })
            {
                Hud.Current.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(0.8f);
                D.Adopt(id, D.Data.breeds[id].coats[0], "Rex"); D.Life.months = 30; D.Life.food = D.Life.water = D.Life.rest = 0.9f;
                yield return Until(() => D.PetView != null && D.Lead != null, 3); yield return Secs(1);
                var v = D.PetView; var view = D.Lead; if (v == null || view == null) { Check(id + " on a lead", false); continue; }
                float inside = 0, clip = 0, hand = 0, stretch = 0, tight = 0; string where = ""; int through = 0, looked = 0, beside = 0; (float chest, float neck, float above, float side) proof = default;
                void Look(string pose)
                {
                    var p = view.lead.points.Select(x => new Vector3(x.x, x.y, x.z)).ToArray();
                    clip = Mathf.Max(clip, Vector3.Distance(p[p.Length - 1], v.Ring.position)); hand = Mathf.Max(hand, Vector3.Distance(p[0], view.Hand));
                    stretch = Mathf.Max(stretch, view.lead.Laid / view.lead.Out); tight = Mathf.Max(tight, view.lead.Tension);
                    foreach (var s in v.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.name.EndsWith("LOD0")))
                    {
                        var m = new Mesh(); s.BakeMesh(m, true); var q = m.vertices.Select(x => s.transform.TransformPoint(x)).ToArray(); var n = m.normals.Select(x => s.transform.TransformDirection(x)).ToArray(); var tri = m.triangles; DestroyImmediate(m);
                        if (looked == 0) { var up = v.transform.up; proof = (Round(v.Chest.position, q, tri), Round(v.Neck.position, q, tri), Round(v.Chest.position + up * 0.5f, q, tri), Round(v.Head.position + v.transform.right * 0.2f, q, tri)); }
                        // The last few inches lie on its neck by the clip.
                        for (int i = 0; i < p.Length - 3; i++)
                        {
                            int near = 0; float d = 9; for (int j = 0; j < q.Length; j++) { float e = (q[j] - p[i]).sqrMagnitude; if (e < d) { d = e; near = j; } }
                            float deep = -Vector3.Dot(p[i] - q[near], n[near]);
                            // By an ear, a lid or a lip the nearest skin can face away from a point that's outside: ask whether the whole dog goes round it.
                            if (deep > 0.005f && Round(p[i], q, tri) < 0.5f) { if (deep > 0.02f && d < 0.04f) beside++; deep = 0; }
                            if (deep > inside && d < 0.04f) { inside = deep; where = pose + " point " + i + ", by its " + s.bones.OrderBy(b => (b.position - q[near]).sqrMagnitude).First().name + " at " + v.transform.InverseTransformPoint(q[near]).ToString("0.00") + ", " + Clear(view.lead, i); }
                            if (deep > 0.02f && d < 0.04f) through++;
                            looked++;
                        }
                    }
                }
                IEnumerator Looks(string pose, int count, float gap) { for (int i = 0; i < count; i++) { yield return Secs(gap); yield return new WaitForEndOfFrame(); Look(pose); } }
                yield return Looks("stood", 2, 0.2f);
                foreach (var k in new[] { Key.W, Key.A, Key.S, Key.D }) { Press(k); yield return Looks("walking", 3, 0.25f); Release(k); }
                Shoot("lead-walk-" + id, v, 2.2f, 0.6f, 2.2f, 42, 0.5f, true);
                float slack = view.lead.Tension;
                yield return Until(() => v.Showing == "sit", 9); yield return Looks("sat", 2, 0.4f); Shoot("lead-sit-" + id, v, -1.8f, 0.6f, 1.5f, 42, 0.5f, true);
                yield return Until(() => v.Showing == "lie", 25); yield return Looks("lying", 2, 0.4f); Shoot("lead-lie-" + id, v, -1.8f, 0.7f, 1.5f, 42, 0.4f, true);
                Check(id + ": the lead's clipped on and in your hand", clip < 0.02f && hand < 0.05f, $"{clip * 100:0.0} cm off the ring, {hand * 100:0.0} off your hand at most");
                Check(id + ": it doesn't go through the dog", inside < 0.02f, $"{inside * 100:0.0} cm at most, {where}; {through} of {looked} points; {beside} more only looked it, beside an ear or a lip");
                Check(id + ": the test can tell inside from out", proof.chest > 0.8f && proof.neck > 0.8f && proof.above < 0.2f && proof.side < 0.2f, $"chest {proof.chest:0.00}, neck {proof.neck:0.00}, over its back {proof.above:0.00}, beside its head {proof.side:0.00}");
                Check(id + ": it doesn't stretch", stretch < 1.06f, stretch.ToString("0.00") + " of its length at most");
                Check(id + ": it hangs slack at heel", slack < 0.2f, slack.ToString("0.00"));
                // Told to stay, and you walk to the end of it.
                D.Staying = true; tight = 0; var stood = GameData.ToUnity(D.Pet.pos); Press(Key.W); bool shot = false; float end = Time.realtimeSinceStartup + 1.6f, far = 0;
                while (Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); tight = Mathf.Max(tight, view.lead.Tension); far = Mathf.Max(far, Apart); if (!shot && view.lead.Tension > 0.8f) { shot = true; Shoot("lead-tight-" + id, v, 2.2f, 0.6f, 1.2f, 46, 0.5f, true); } }
                Release(Key.W); D.Staying = false;
                Check(id + ": it goes tight at the end of it, and no further", tight > 0.7f && far < 2.0f, $"tension {tight:0.00}, {far:0.00} m apart; {v.Showing}");
            }
        }
    }
}
#endif

