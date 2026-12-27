#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Sound;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "surfaces": the dog on every kind of ground there is, its paws close to and as you'd see it.</summary>
    public sealed partial class DogPlayTest
    {
        /// <summary>How far its lowest points are off the ground under each paw, at the worst.</summary>
        static float Off(DogView v)
        {
            var s = v.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(x => x.name.EndsWith("LOD0")); if (s == null) return 9; var q = Stood(s, out _); float worst = 0;
            var low = q.Where(p => p.y < v.GroundY + 0.06f).ToArray(); if (low.Length == 0) return 9;
            foreach (var g in low.GroupBy(p => { var d = v.transform.InverseTransformPoint(p); return (d.x > 0, d.z > 0); })) { var p = g.OrderBy(x => x.y).First(); worst = Mathf.Max(worst, Mathf.Abs(p.y - v.Floor(p))); } return worst;
        }

        /// <summary>How many pieces of ground there are about here, gone through from scratch: what the dog remembers should match.</summary>
        static int Afresh(Vector3 at)
        {
            var from = new List<Transform>(); var cells = Object.FindAnyObjectByType<WorldStreaming>(); if (cells != null) foreach (Transform t in cells.transform) if (t.name.StartsWith("town ground")) from.Add(t);
            var town = Object.FindAnyObjectByType<BrackWorld>(); var streets = town == null ? null : town.transform.Find("Streets"); if (streets != null) foreach (Transform t in streets) if (t.gameObject.activeSelf) from.Add(t);
            return from.SelectMany(t => t.GetComponentsInChildren<MeshRenderer>(true)).Select(r => r.bounds).Count(b => Mathf.Max(b.size.x, b.size.z) >= 2.5f && b.min.y <= at.y + 0.5f && b.max.y >= at.y - 0.6f && b.min.x < at.x + 12 && b.max.x > at.x - 12 && b.min.z < at.z + 12 && b.max.z > at.z - 12);
        }

        /// <summary>How high the ground you can see is, whatever the game thinks: looked down on, with the view cut off a little further each time until it shows.</summary>
        static float Drawn(Vector3 p, float from = 0.4f, float deep = 0.8f)
        {
            var go = new GameObject("dog plumb"); var cam = go.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 0.004f; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = 0.01f; cam.enabled = false; cam.allowHDR = false; cam.allowMSAA = false;
            go.transform.SetPositionAndRotation(new Vector3(p.x, p.y + from, p.z), Quaternion.LookRotation(Vector3.down, Vector3.forward)); var rt = new RenderTexture(4, 4, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; var t = new Texture2D(4, 4, TextureFormat.RGB24, false);
            Color32 Look(Color back, float far) { cam.backgroundColor = back; cam.farClipPlane = far; cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 4, 4), 0, 0); RenderTexture.active = null; return t.GetPixels32()[5]; }
            float a = 0.02f, b = deep;
            for (int i = 0; i < 10; i++) { float m = (a + b) / 2; Color32 x = Look(Color.red, m), y = Look(Color.blue, m); if (Mathf.Abs(x.r - y.r) + Mathf.Abs(x.b - y.b) < 60) b = m; else a = m; }
            cam.targetTexture = null; DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go); return p.y + from - (a + b) / 2;
        }

        /// <summary>Stood across a kerb, some paws up on the pavement and some down in the road, wherever along the nearest road it can be got to do it.</summary>
        IEnumerator Kerb(World.ITownMap map, Vector3 me)
        {
            int shots = 0; float worst = 0; float high = 0;
            foreach (var r in map.Roads.Where(r => r.centre.Length > 3 && r.paveL > 1 && r.paveR > 1).OrderBy(r => (r.centre[r.centre.Length / 2] - me).sqrMagnitude).Take(3))
            {
                int m = r.centre.Length / 2; var along = (r.centre[m + 1] - r.centre[m - 1]).normalized; var side = Vector3.Cross(Vector3.up, along);
                for (int i = 0; i < 6 && shots < 3; i++)
                {
                    var at = r.centre[m] + side * (r.width / 2 - 0.9f + i * 0.35f); P.pos.x = at.x; P.pos.z = at.z; yield return Secs(i == 0 ? 3 : 0.8f); Press(Key.W); yield return Secs(0.35f); Release(Key.W); yield return Secs(1.6f);
                    var v = D.PetView; if (v == null) continue; yield return new WaitForEndOfFrame(); var f = new[] { new Vector3(-0.09f, 0, 0.24f), new Vector3(0.09f, 0, 0.24f), new Vector3(-0.09f, 0, -0.3f), new Vector3(0.09f, 0, -0.3f) }.Select(w => v.Floor(v.transform.TransformPoint(w))).ToArray();
                    if (f.Max() - f.Min() < 0.07f) continue;
                    float off = Off(v); for (int k = 0; k < 10 && off > 0.006f; k++) { yield return Secs(0.15f); yield return new WaitForEndOfFrame(); off = Mathf.Min(off, Off(v)); }
                    worst = Mathf.Max(worst, off); high = Mathf.Max(high, f.Max() - f.Min()); shots++; Say($"  kerb {shots}: {off * 1000:0} mm; {v.Showing}, stands at {v.GroundY * 1000:0}, picked up {v.Hops}; " + string.Join(", ", Enumerable.Range(0, 4).Select(j => { var q = v.Sole(j); return $"{v.Doing(j)} {q.y * 1000:0} over {v.Floor(q) * 1000:0}"; }))); Vector3 R = v.transform.right, F = v.transform.forward;
                    CloseUp("surface-kerb" + shots + "-dog", v.transform.position + Vector3.up * 0.25f, (R * -1f + F * 0.7f + Vector3.up * 0.35f).normalized * 1.9f, 36); CloseUp("surface-kerb" + shots + "-other", v.transform.position + Vector3.up * 0.25f, (R * 1f + F * -0.5f + Vector3.up * 0.35f).normalized * 1.9f, 36);
                }
            }
            if (shots == 0) Say("  never got it to stand across a kerb"); else Check("across a kerb every paw's on its own level", worst < 0.02f, $"{worst * 1000:0} mm off at most, over a step of {high * 1000:0} mm; {shots} times");
        }

        IEnumerator Surfaces()
        {
            yield return Have(30); var map = World.Town.Map; var spots = new List<(string, Vector3)> { ("pavement", GameData.ToUnity(P.pos)) };
            var me = spots[0].Item2; var road = map.Roads.SelectMany(r => r.centre).OrderBy(p => (p - me).sqrMagnitude).First(); spots.Add(("road", road));
            foreach (var g in map.Open.GroupBy(o => o.kind)) foreach (var o in g) { var mid = Vector3.zero; foreach (var c in o.outline) mid += c / o.outline.Length; spots.Add(("open_" + g.Key, mid)); break; }
            foreach (var (name, at) in spots)
            {
                P.pos.x = at.x; P.pos.z = at.z; yield return Secs(name.StartsWith("open_") ? 3 : 1.5f); Press(Key.W); yield return Secs(0.5f); Release(Key.W); yield return Secs(1.2f);
                var v = D.PetView; if (v == null) { Check("a dog on " + name, false); continue; }
                yield return new WaitForEndOfFrame(); float off = Off(v); for (int i = 0; i < 12 && off > 0.004f; i++) { yield return Secs(0.15f); yield return new WaitForEndOfFrame(); off = Mathf.Min(off, Off(v)); } var all = D.PetView.GetComponentsInChildren<Renderer>().Where(x => x.enabled).ToArray(); foreach (var x in all) x.enabled = false; var seen = new List<string>(); float wrong = 0; foreach (var w in new[] { new Vector3(-0.09f, 0, 0.24f), new Vector3(0.09f, 0, 0.24f), new Vector3(-0.09f, 0, -0.3f), new Vector3(0.09f, 0, -0.3f) }) { var q = v.transform.TransformPoint(w); q.y = v.GroundY; float there = Drawn(q), thinks = v.Floor(q); seen.Add($"{there * 1000:0} ({thinks * 1000:0})"); if (Mathf.Abs(there) < 0.15f) wrong = Mathf.Max(wrong, Mathf.Abs(there - thinks)); } foreach (var x in all) x.enabled = true;
                Say($"  {name}: stands at {v.GroundY * 1000:0} mm; the ground drawn under each paw, and what it takes it for, {string.Join(", ", seen)} mm; {v.Seen?.Draws} looks, {v.Seen?.Meshes} meshes of {DogGround.Near} near ({Afresh(v.transform.position)} looked for afresh); half a paw either way {string.Join(", ", new[] { new Vector3(-0.09f, 0, 0.24f), new Vector3(0.09f, 0, 0.24f), new Vector3(-0.09f, 0, -0.3f), new Vector3(0.09f, 0, -0.3f) }.Select(w => { var q = v.transform.TransformPoint(w); var l = new[] { q, q + Vector3.right * 0.035f, q - Vector3.right * 0.035f, q + Vector3.forward * 0.035f, q - Vector3.forward * 0.035f }.Select(v.Floor); return $"{l.Min() * 1000:0} to {l.Max() * 1000:0}"; }))}"); Check("it knows how high the " + name + " is", wrong < 0.006f, $"{wrong * 1000:0} mm out at most"); Vector3 R = v.transform.right, F = v.transform.forward, front = v.transform.position + F * 0.18f + Vector3.up * 0.06f;
                CloseUp("surface-" + name + "-paws", front, (R * -0.7f + F * 0.8f + Vector3.up * 0.45f).normalized * 0.75f, 34); CloseUp("surface-" + name + "-dog", v.transform.position + Vector3.up * 0.35f, (R * -1f + F * 0.7f + Vector3.up * 0.35f).normalized * 2.3f, 36);
                Press(Key.W); yield return Secs(0.45f); yield return new WaitForEndOfFrame(); CloseUp("surface-" + name + "-walk", v.transform.position + Vector3.up * 0.2f, (R * -1f + F * 0.3f + Vector3.up * 0.3f).normalized * 1.5f, 40); Release(Key.W);
                Check("its paws are on the " + name, off < 0.012f, $"{off * 1000:0} mm off at most" + (Ground.OnGrass(v.transform.position) ? "; grass" : ""));
            }
            yield return Kerb(map, me);
            ctx.areas.Arrive("home", "start", false); yield return Secs(2.5f); var h = D.PetView; if (h == null) { Check("a dog at home", false); yield break; }
            yield return Until(() => h.Showing == "sit" || h.Showing == "idle", 5); yield return Secs(0.5f); yield return new WaitForEndOfFrame(); float o2 = Off(h); CloseUp("surface-indoors-paws", h.transform.position + h.transform.forward * 0.18f + Vector3.up * 0.06f, (h.transform.right * -0.7f + h.transform.forward * 0.8f + Vector3.up * 0.45f).normalized * 0.75f, 34); CloseUp("surface-indoors-dog", h.transform.position + Vector3.up * 0.35f, (h.transform.right * -1f + h.transform.forward * 0.7f + Vector3.up * 0.4f).normalized * 1.8f, 42);
            Check("its paws are on the floor at home", o2 < (h.Showing == "sit" ? 0.025f : 0.012f), $"{o2 * 1000:0} mm off at most; {h.Showing}");
        }
    }
}
#endif
