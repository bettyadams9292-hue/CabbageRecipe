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

        /// <summary>How far the strap is inside your legs, as they're drawn: clothes and all, but not the hand that's holding it.</summary>
        /// <summary>Times the strap was only tucked under a hem, not inside you.</summary>
        static int tucked;
        /// <summary>Inside you: whichever way it looks along the ground there's cloth between it and the open. Under a hem or between your legs there's a way out.</summary>
        static bool Shut(Vector3 p, List<Vector3> tri)
        {
            for (int k = 0; k < 12; k++)
            {
                var d = Quaternion.Euler(0, k * 30 + 7, 0) * Vector3.forward; bool hit = false;
                for (int i = 0; i + 2 < tri.Count && !hit; i += 3)
                {
                    Vector3 a = tri[i], e1 = tri[i + 1] - a, e2 = tri[i + 2] - a, h = Vector3.Cross(d, e2); float det = Vector3.Dot(e1, h); if (Mathf.Abs(det) < 1e-10f) continue;
                    var s = p - a; float u = Vector3.Dot(s, h) / det; if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e1); float v = Vector3.Dot(d, q) / det; if (v < 0 || u + v > 1) continue;
                    float t = Vector3.Dot(e2, q) / det; hit = t > 0 && t < 0.6f;
                }
                if (!hit) return false;
            }
            return true;
        }

        static (float deep, string where) InLegs(DogLeadView view)
        {
            List<Vector3> all = null;
            List<Vector3> All()
            {
                if (all != null) return all; all = new List<Vector3>(); float low = view.lead.points.Min(x => x.y) - 0.02f, high = view.lead.points.Max(x => x.y) + 0.02f;
                foreach (var s in view.You.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled))
                {
                    var m = new Mesh(); s.BakeMesh(m, true); var q = m.vertices.Select(x => s.transform.TransformPoint(x)).ToArray(); var t = m.triangles; DestroyImmediate(m);
                    for (int i = 0; i + 2 < t.Length; i += 3) { Vector3 a = q[t[i]], b = q[t[i + 1]], c = q[t[i + 2]]; if (Mathf.Max(a.y, b.y, c.y) > low && Mathf.Min(a.y, b.y, c.y) < high) { all.Add(a); all.Add(b); all.Add(c); } }
                }
                return all;
            }
            var bones = view.You.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("upperleg01") || t.name.StartsWith("lowerleg01") || t.name.StartsWith("foot.")).OrderBy(t => t.name.Substring(t.name.Length - 1)).ThenByDescending(t => t.position.y).ToArray();
            var p = view.lead.points.Select(x => new Vector3(x.x, x.y, x.z)).ToArray(); var hand = view.Hand; float deep = 0; string where = "";
            foreach (var s in view.You.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled))
            {
                var m = new Mesh(); s.BakeMesh(m, true); var q = m.vertices.Select(x => s.transform.TransformPoint(x)).ToArray(); var n = m.normals.Select(x => s.transform.TransformDirection(x)).ToArray(); DestroyImmediate(m);
                float Off(Vector3 v, Vector3 a, Vector3 b) { var l = b - a; return Vector3.Distance(v, a + l * Mathf.Clamp01(Vector3.Dot(v - a, l) / l.sqrMagnitude)); }
                var mine = Enumerable.Range(0, q.Length).Where(j => (q[j] - hand).magnitude > 0.13f && Enumerable.Range(0, 2).Any(k => bones.Length >= 6 && (Off(q[j], bones[k * 3].position, bones[k * 3 + 1].position) < 0.16f || Off(q[j], bones[k * 3 + 1].position, bones[k * 3 + 2].position) < 0.12f))).ToArray();
                for (int i = 2; i < p.Length - 1; i++)
                {
                    int near = -1; float d = 9; foreach (int j in mine) { float e = (q[j] - p[i]).sqrMagnitude; if (e < d) { d = e; near = j; } }
                    if (near < 0) continue; float into = -Vector3.Dot(p[i] - q[near], n[near]);
                    if (into > 0.005f && into > deep && d < 0.012f && !Shut(p[i], All())) { if (into > 0.015f) tucked++; continue; }
                    if (into > deep && d < 0.012f) { deep = into; where = $"point {i}, {p[i].y - view.You.transform.position.y:0.00} m up"; }
                }
            }
            return (deep, where);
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
                // It's got round the other side of you: the strap goes round your legs, not through them.
                float leg = 0; string at2 = ""; var you = view.You.transform; D.Staying = true; float turn = -90;
                foreach (var (name, to) in new[] { ("left", -90f), ("front", 20f), ("right", 90f), ("behind", 150f), ("front again", 0f), ("behind left", -150f) })
                {
                    // Walked round you a step at a time, as it goes itself.
                    while (true)
                    {
                        turn = Mathf.MoveTowards(turn, to, 130 * Time.deltaTime); var way = Quaternion.Euler(0, turn, 0) * Vector3.forward; var w = you.TransformPoint(way * 0.85f);
                        D.Pet.pos = new HardGraft.Sim.V3(w.x, D.Pet.pos.y, w.z); yield return new WaitForEndOfFrame(); if (turn == to) break;
                        var (d1, s1) = Time.frameCount % 6 == 0 ? InLegs(view) : (0, ""); if (d1 > leg) { leg = d1; at2 = "going to " + name + " " + s1; }
                    }
                    yield return Secs(0.5f); yield return new WaitForEndOfFrame(); var (deep, spot) = InLegs(view); if (deep > leg) { leg = deep; at2 = name + " " + spot; }
                    if (name != "left") Close("lead-round-" + name.Replace(" ", "") + "-" + id, you.position + Vector3.up * 0.75f, you.forward * (name.StartsWith("behind") ? -1.5f : 1.5f) + you.right * 0.5f + Vector3.up * 0.25f, 40);
                }
                D.Staying = false;
                Check(id + ": it goes round your legs, not through them", leg < 0.015f, $"{leg * 100:0.0} cm in at most, {at2}; {tucked} times only under a hem or between your legs; legs {view.Legs} cm thick"); tucked = 0;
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

