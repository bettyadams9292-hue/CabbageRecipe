#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    public sealed partial class DogPlayTest
    {
        /// <summary>A picture of one thing, from `from` it, close to.</summary>
        void CloseUp(string name, Vector3 look, Vector3 from, float fov = 30, int w = 1200, int h = 900)
        {
            var go = new GameObject("dog camera"); var cam = go.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
            go.transform.position = look + from; go.transform.LookAt(look); Graded(go);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null; DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }

        static Vector3[] Stood(SkinnedMeshRenderer s, out Vector3[] n) { var m = new Mesh(); s.BakeMesh(m, true); n = m.normals.Select(x => s.transform.TransformDirection(x)).ToArray(); var v = m.vertices.Select(x => s.transform.TransformPoint(x)).ToArray(); DestroyImmediate(m); return v; }

        /// <summary>The collar against its neck: the share of the band sunk in the skin, and how far off it stands, at the middle and the worst.</summary>
        static (float sunk, float mid, float most) Fit(DogView v)
        {
            var all = v.GetComponentsInChildren<SkinnedMeshRenderer>(); var skin = all.FirstOrDefault(s => s.name.EndsWith("LOD0")); var col = all.FirstOrDefault(s => s.name.EndsWith("_collar")); if (skin == null || col == null) return (1, 9, 9);
            var q = Stood(skin, out var n); var c = Stood(col, out _); var near = Enumerable.Range(0, q.Length).Where(i => (q[i] - v.CollarRing.position).sqrMagnitude < 0.16f).ToArray(); int lead = 0; var gaps = new List<float>();
            foreach (int i in col.sharedMesh.GetIndices(0).Distinct().Where((_, k) => k % 5 == 0))
            {
                // The skin about it, not the one nearest point: its points are further apart than the band's thick.
                float d = 9; int at = 0; foreach (int j in near) { float e = (q[j] - c[i]).sqrMagnitude; if (e < d) { d = e; at = j; } }
                float off = Vector3.Dot(c[i] - q[at], n[at]); gaps.Add(off); if (off < -0.003f) lead++;
            }
            gaps.Sort(); return (lead / (float)Mathf.Max(1, gaps.Count), gaps[gaps.Count / 2], gaps[gaps.Count * 97 / 100]);
        }

        /// <summary>How far the hook is from going round the wire of the ring as it's drawn: 0 is through it, metres.</summary>
        static float Through(DogView v, Vector3 hook)
        {
            var c = v.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(s => s.name.EndsWith(v.Harness ? "_harness" : "_collar")); if (c == null) return 9; int k = System.Array.FindIndex(c.bones, b => b != null && b.name == (v.Harness ? "hring" : "ring")); if (k < 0) return 9;
            var p = Stood(c, out _); var many = c.sharedMesh.GetBonesPerVertex(); var w = c.sharedMesh.GetAllBoneWeights(); int o = 0; float d = 9;
            for (int i = 0; i < p.Length; i++) { if (w[o].boneIndex == k && w[o].weight > 0.9f) d = Mathf.Min(d, Vector3.Distance(p[i], hook)); o += many[i]; }
            return d;
        }

        /// <summary>The collar, the ring, the hook and your hand, on every breed, close enough to see what's joined to what.</summary>
        IEnumerator Gear()
        {
            foreach (var id in D.Data.breeds.Keys.Where(x => only.Length == 0 || only.Contains(x)).ToArray())
            {
                Hud.Current.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(0.8f);
                D.Adopt(id, D.Data.breeds[id].coats[0], "Rex"); D.Life.months = 30; D.Life.food = D.Life.water = D.Life.rest = 0.9f; D.Restless = false; D.WearsHarness = false;
                yield return Until(() => D.PetView != null && D.Lead != null, 3); yield return Secs(1);
                var v = D.PetView; var view = D.Lead; if (v == null || view == null) { Check(id + " on a lead", false); continue; }
                float k = v.Size, hook = 0, seen = 0, square = 90, grip = 0; string fits = ""; bool good = true;
                void Look(string pose)
                {
                    var f = Fit(v); fits += $"{pose} {f.sunk * 100:0}% sunk, {f.mid * 1000:0} mm off ({f.most * 1000:0} at most); "; if (f.sunk > 0.12f || f.most > 0.034f) good = false;
                    var clip = view.transform.Find("Clip"); seen = Mathf.Max(seen, Through(v, clip.position)); hook = Mathf.Max(hook, Vector3.Distance(clip.position, v.Ring.position)); square = Mathf.Min(square, Vector3.Angle(v.RingBar, clip.up) > 90 ? 180 - Vector3.Angle(v.RingBar, clip.up) : Vector3.Angle(v.RingBar, clip.up));
                    if (view.InHand > 0) grip = Mathf.Max(grip, Vector3.Distance(view.Drawn[view.InHand], view.Fist.Out)); else grip = 9;
                }
                void Alone(System.Action shoot) { var you = Object.FindObjectsByType<HumanRigView>(FindObjectsInactive.Exclude).Where(h => h.fighter == P).SelectMany(h => h.GetComponentsInChildren<Renderer>()).Where(x => x.enabled).ToArray(); foreach (var x in you) x.enabled = false; shoot(); foreach (var x in you) x.enabled = true; }
                void Rings(string pose) { var r = v.Ring.position; Vector3 R = v.transform.right, F = v.transform.forward; Alone(() => { CloseUp($"gear-{id}-ring-{pose}", r, (R * -0.5f - F * 0.55f + Vector3.up * 0.55f).normalized * 0.36f); CloseUp($"gear-{id}-ring2-{pose}", r, (R * 0.8f - F * 0.2f + Vector3.up * 0.35f).normalized * 0.36f); }); }
                void Neck(string pose) { var c = v.CollarRing.position + Vector3.down * 0.05f * k; Vector3 R = v.transform.right, F = v.transform.forward; Alone(() => { CloseUp($"gear-{id}-collar-{pose}", c, (R * 0.8f + F * 0.75f + Vector3.up * 0.15f).normalized * 0.85f * k); CloseUp($"gear-{id}-collar2-{pose}", c, (R * -0.35f + F * 1f - Vector3.up * 0.05f).normalized * 0.85f * k); }); }
                void Fist(string pose) { if (view.Fist == null) return; var w = view.Fist.wrist; var at = w.TransformPoint(view.Fist.away * 0.05f); CloseUp($"gear-{id}-hand-{pose}", at, (-P.transformRight() * 0.75f + P.transformForward() * 0.6f + Vector3.up * 0.15f).normalized * 0.55f, 32); CloseUp($"gear-{id}-hand2-{pose}", at, (-P.transformRight() * 0.9f - P.transformForward() * 0.5f + Vector3.up * 0.1f).normalized * 0.6f, 36); CloseUp($"gear-{id}-hand3-{pose}", at, (-P.transformRight() * 0.25f + P.transformForward() * 1f + Vector3.up * 0.5f).normalized * 0.6f, 36); }
                yield return new WaitForEndOfFrame(); Look("stood"); Rings("stood"); Neck("stood"); Fist("stood");
                Press(Key.W); yield return Secs(0.7f); yield return new WaitForEndOfFrame(); Look("walking"); Rings("walk"); Fist("walk"); Neck("walk");
                Press(Key.A); yield return Secs(0.35f); yield return new WaitForEndOfFrame(); Look("turning"); Release(Key.W); Release(Key.A);
                yield return Until(() => v.Showing == "sit", 9); yield return Secs(0.4f); yield return new WaitForEndOfFrame(); Look("sat"); Rings("sit"); Neck("sit"); Fist("sit"); yield return Picture("gear-" + id + "-game");
                yield return Until(() => v.Showing == "lie", 25); yield return Secs(0.6f); yield return new WaitForEndOfFrame(); Look("lying"); Neck("lie");
                D.Staying = true; Press(Key.W); float end = Time.realtimeSinceStartup + 1.6f; bool shot = false;
                while (Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); if (!shot && view.lead.Tension > 0.8f) { shot = true; Look("pulled"); Rings("tight"); Fist("tight"); Shoot("gear-" + id + "-tight", v, 2.2f, 0.6f, 1.2f, 46, 0.5f, true); } }
                Release(Key.W); D.Staying = false;
                Check(id + ": the hook's through the ring", hook < 0.003f && seen < 0.005f && square > 8, $"{hook * 1000:0.0} mm out at most, {seen * 1000:0.0} mm from the metal you see; never nearer than {square:0} degrees to lying along the ring's bar");
                float h2 = hook, s2 = seen, q2 = square; hook = seen = 0; square = 90; D.WearsHarness = true; yield return Secs(1.2f); yield return new WaitForEndOfFrame(); Look("in its harness"); Rings("harness");
                Press(Key.W); yield return Secs(0.7f); yield return new WaitForEndOfFrame(); Look("walking in it"); Rings("harness-walk"); Release(Key.W); yield return Secs(0.3f); D.WearsHarness = false;
                Check(id + ": the hook's through the harness's ring too", hook < 0.003f && seen < 0.005f, $"{hook * 1000:0.0} mm out at most, {seen * 1000:0.0} mm from the metal you see; never nearer than {square:0} degrees to lying along its bar"); hook = h2; seen = s2; square = q2;
                Check(id + ": the strap's in your fist", grip < 0.006f, $"{grip * 1000:0.0} mm out at most");
                Check(id + ": the collar sits on its neck", good, fits);
            }
        }
    }
    static class Ways { public static Vector3 transformForward(this HardGraft.Sim.Fighter f) => new Vector3(f.fwd.x, 0, f.fwd.z); public static Vector3 transformRight(this HardGraft.Sim.Fighter f) => new Vector3(f.fwd.z, 0, -f.fwd.x); }
}
#endif
