#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.Look;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "crowd": passers-by and whoever you fight in the new bodies: how many, how they look, that their feet are down, and what it costs.</summary>
    public sealed partial class DogPlayTest
    {
        /// <summary>Got cloth on, top and bottom (never a picture of anyone who hasn't).</summary>
        static bool Clothed(HumanRigView who) => PeopleBridge.Body?.Invoke(who) is var b && b != null && Cloth(b["Hips"]) >= 1 && PeopleBridge.Clothed(who);
        static int Cloth(Transform bone) { var top = bone; while (top.parent != null && !top.name.StartsWith("Uma ")) top = top.parent; return top.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => !r.forceRenderingOff).SelectMany(r => r.sharedMaterials).Count(m => m != null && m.name.Contains("hg_")); }
        /// <summary>The game's own colours in a test picture, not the bare light.</summary>
        static void Graded(GameObject go) { var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp == null) return; var c = go.GetComponent(urp); if (c == null) c = go.AddComponent(urp); urp.GetProperty("renderPostProcessing").SetValue(c, true); }
        /// <summary>Where to stand for it: where it was asked for, or the nearest way round from there with nothing in between.</summary>
        Vector3 Seat(HumanRigView who, Vector3 at, float right, float up, float fwd)
        {
            var want = who.transform.right * right + who.transform.forward * fwd; var hall = ctx.world.Sim.arena;
            for (int i = 0; i < 13; i++)
            {
                var d = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 14, 0) * want; bool clear = true;
                for (float k = 0.45f; k <= 1.01f && clear; k += 0.11f) { var q = at + d * k; clear = !hall.Blocked(q.x, q.z, 0.12f) && !Physics.CheckSphere(q + Vector3.up * up * k, 0.1f, ~0, QueryTriggerInteraction.Ignore); }
                if (clear) return at + d + Vector3.up * up;
            }
            return at + want + Vector3.up * up;
        }
        void Them(HumanRigView who, string name, float right, float up, float fwd, float aim, float fov)
        {
            if (!Clothed(who)) { Check(who.name + " is dressed", false, "not pictured"); return; }
            var go = new GameObject("people camera"); var cam = go.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; var at = who.transform.position + Vector3.up * aim;
            go.transform.position = Seat(who, at, right, up, fwd); Graded(go); go.transform.LookAt(at); const int W = 600, H = 800;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90)); RenderTexture.active = null; cam.targetTexture = null; DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }
        static List<HumanRigView> New(HumanRigView but) => HumanRigView.All.Where(v => v != null && v != but && v.gameObject.activeInHierarchy && PeopleBridge.Body?.Invoke(v) != null).ToList();

        IEnumerator Crowd()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("high_street", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            int bare = 0; PeopleBridge.Said = x => { if (x.StartsWith("UNDRESSED")) bare++; Say("  " + x); };
            yield return Measure("while they're being made", 12, 20); int most = 0; var shot = new HashSet<HumanRigView>(); var gaps = new List<float>();
            Press(Key.W); for (int i = 0; i < 60 && shot.Count < 14; i++)
            {
                yield return Secs(0.4f); yield return new WaitForEndOfFrame(); var now = New(Mine); most = Mathf.Max(most, now.Count);
                foreach (var v in now)
                {
                    var b = PeopleBridge.Body(v); foreach (var s in new[] { "L", "R" }) { var foot = v.GetComponentsInChildren<Transform>().First(t => t.name == "foot." + s).position; gaps.Add(Mathf.Min(Vector3.Distance(foot, b["LeftFoot"].position), Vector3.Distance(foot, b["RightFoot"].position))); }
                    if (shot.Count >= 14 || shot.Contains(v)) continue; Them(v, "p" + shot.Count.ToString("00"), 0.7f, 0.05f, 3.1f, 0.95f, 36); Them(v, "f" + shot.Count.ToString("00"), 0.35f, 0.02f, 1.0f, 1.55f * v.transform.lossyScale.y, 30); shot.Add(v); Say("  " + v.name + ": " + v.Look.Substring(0, Mathf.Min(150, v.Look.Length))); break;
                }
                if (i == 10 || i == 25) yield return Picture("street" + i);
            }
            Release(Key.W); Check("passers-by are in the new body", most > 0, most + " at once, " + shot.Count + " pictured"); gaps.Sort(); if (gaps.Count > 0) Check("their feet are where the rig's are", gaps[(int)(gaps.Count * 0.95f)] < 0.05f, (gaps[(int)(gaps.Count * 0.95f)] * 100).ToString("0.0") + " cm, usual " + (gaps[gaps.Count / 2] * 100).ToString("0.0"));
            yield return Measure("a street with them about", 8, 30); Say($"  {New(Mine).Count} drawn new, {HumanRigView.All.Count(v => v != null && v.gameObject.activeInHierarchy)} about, textures {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB on the card");
            var foe = Lad(2.6f); float t0 = Time.realtimeSinceStartup; HumanRigView Him() => ctx.world.Actors.Where(a => a.fighter == foe).Select(a => a.human).FirstOrDefault(); yield return Until(() => Him() != null && PeopleBridge.Body?.Invoke(Him()) != null, 12);
            Check("who you fight is too", Him() != null && PeopleBridge.Body?.Invoke(Him()) != null, (Time.realtimeSinceStartup - t0).ToString("0.0") + " s"); yield return Secs(0.4f); yield return new WaitForEndOfFrame(); if (Him() != null) { Them(Him(), "foe", 0.8f, 0.05f, 2.8f, 0.95f, 40); Them(Him(), "foe-face", 0.35f, 0.02f, 1.0f, 1.5f, 30); Them(Him(), "foe-back", -0.8f, 0.1f, -2.8f, 0.95f, 40); }
            yield return Picture("fight"); for (int i = 0; i < 3; i++) { P.vitals.health = P.vitals.MaxHealth; Press(i % 2 == 0 ? Key.J : Key.K); yield return null; yield return null; Release(Key.J); Release(Key.K); yield return Secs(0.25f); yield return Picture("fight-hit" + i); }
            Check("nobody's ever put together without their clothes", bare == 0, bare.ToString());
            ctx.areas.TakeOut(foe); yield return Secs(1.2f); yield return new WaitForEndOfFrame(); if (Him() != null) Them(Him(), "foe-down", 1.6f, 1.2f, 1.6f, 0.2f, 50);
        }
    }
}
#endif
