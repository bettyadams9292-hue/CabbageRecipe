#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Anim;
using HardGraft.Game.Look;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "people": the player's new body in the real town, over the rig the game poses: stood, walking, running, squared up, hitting, with the dog's lead. How far its hands and feet are from the rig's, and pictures of all of it.</summary>
    public sealed partial class DogPlayTest
    {
        HumanRigView Mine => ctx.world.Actors.Where(a => a.fighter == P).Select(a => a.human).FirstOrDefault();

        /// <summary>You: right, up and forward of where you stand, metres.</summary>
        void You(string name, float right, float up, float fwd, float aim = 0.95f, float fov = 34, int w = 900, int h = 1100)
        {
            var rig = Mine; if (rig == null) return;
            var go = new GameObject("people camera"); var cam = go.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f;
            var at = rig.transform.position + Vector3.up * aim;
            if (Shut(at, rig, right, up, fwd) && !Shut(at, rig, -right, up, fwd)) right = -right;   // a wall on that side: from the other
            go.transform.position = at + rig.transform.right * right + Vector3.up * up + rig.transform.forward * fwd; go.transform.LookAt(at);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90)); RenderTexture.active = null; cam.targetTexture = null; DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }

        static bool Shut(Vector3 at, HumanRigView rig, float right, float up, float fwd) => Physics.Linecast(at, at + rig.transform.right * right + Vector3.up * up + rig.transform.forward * fwd);

        sealed class Gaps { public float hand, foot, low = 9, high = -9; public int n; }
        /// <summary>Follow both bodies for a while: the furthest a hand or foot of the new one gets from the rig's.</summary>
        IEnumerator Follow(Gaps g, float seconds, string shot = null, float at = 0.5f)
        {
            var rig = Mine; var old = rig.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(x => x.Key, x => x.First());
            float end = Time.realtimeSinceStartup + seconds, snap = Time.realtimeSinceStartup + seconds * at; bool done = shot == null;
            while (Time.realtimeSinceStartup < end)
            {
                yield return new WaitForEndOfFrame();
                var b = PeopleBridge.Body?.Invoke(rig); if (b == null) continue;
                foreach (var s in new[] { "L", "R" })
                {
                    var hand = b[s == "L" ? "LeftHand" : "RightHand"].position; var foot = b[s == "L" ? "LeftFoot" : "RightFoot"].position;
                    g.hand = Mathf.Max(g.hand, Mathf.Min(Vector3.Distance(hand, old["wrist.L"].position), Vector3.Distance(hand, old["wrist.R"].position)));
                    g.foot = Mathf.Max(g.foot, Mathf.Min(Vector3.Distance(foot, old["foot.L"].position), Vector3.Distance(foot, old["foot.R"].position)));
                }
                g.n++; if (!done && Time.realtimeSinceStartup > snap) { done = true; You(shot, 1.6f, 0.15f, 3.2f); You(shot + "-side", 3.4f, 0.1f, 0.2f); }
            }
        }

        IEnumerator People()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1);
            float t0 = Time.realtimeSinceStartup; yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            var rig = Mine; var b = rig != null ? PeopleBridge.Body?.Invoke(rig) : null;
            Check("the new body is on", b != null, (Time.realtimeSinceStartup - t0).ToString("0.0") + " s"); if (b == null) yield break;
            Check("the old one isn't drawn", rig.GetComponentsInChildren<Renderer>().All(r => r.forceRenderingOff || !r.enabled));
            yield return Secs(1.5f);
            var skins = b["Hips"].root.GetComponentsInChildren<SkinnedMeshRenderer>(); float top = 0, low = 9; int tris = 0;
            foreach (var s in skins)
            {
                if (s.sharedMesh == null) continue; for (int i = 0; i < s.sharedMesh.subMeshCount; i++) tris += (int)s.sharedMesh.GetIndexCount(i) / 3;
                var m = new Mesh(); s.BakeMesh(m, true); foreach (var v in m.vertices) { float y = s.transform.TransformPoint(v).y - rig.transform.position.y; top = Mathf.Max(top, y); low = Mathf.Min(low, y); } DestroyImmediate(m);
            }
            Say($"  stood: top of the hair {top:0.000} m, soles {low * 1000:0} mm, head bone {b["Head"].position.y - rig.transform.position.y:0.000}, {tris} triangles, {skins.Sum(s => s.sharedMaterials.Length)} materials");
            Check("its soles are on the ground", Mathf.Abs(low) < 0.025f, (low * 1000).ToString("0") + " mm");
            var g = new Gaps(); You("stand-front", 0.6f, 0.05f, 3.6f); You("stand-back", -1.2f, 0.2f, -3.6f); You("stand-face", 0.25f, 0.02f, 1.0f, 1.55f, 26); You("stand-three", 1.3f, 0.05f, 1.3f, 1.25f, 34);
            yield return Follow(g, 1.5f); yield return Picture("screen-stand");
            Press(Key.W); yield return Secs(0.4f); yield return Follow(g, 2.2f, "walk"); yield return Picture("screen-walk");
            Press(Key.LeftShift); yield return Secs(0.4f); yield return Follow(g, 1.8f, "run"); yield return Picture("screen-run"); Release(Key.LeftShift); Release(Key.W); yield return Secs(0.8f);
            Check("hands and feet are where the rig's are, moving", g.hand < 0.03f && g.foot < 0.05f, $"hand {g.hand * 100:0.0} cm, foot {g.foot * 100:0.0} cm, {g.n} readings");
            var foe = Lad(2.2f); yield return Secs(1.2f); var f = new Gaps(); yield return Follow(f, 1.2f, "guard"); yield return Picture("screen-guard");
            for (int i = 0; i < 4; i++) { P.vitals.health = P.vitals.MaxHealth; Press(i % 2 == 0 ? Key.J : Key.K); yield return null; yield return null; Release(Key.J); Release(Key.K); yield return Follow(f, 0.5f, "hit" + i, 0.35f); }
            yield return Picture("screen-hit"); Check("and in a fight", f.hand < 0.04f && f.foot < 0.06f, $"hand {f.hand * 100:0.0} cm, foot {f.foot * 100:0.0} cm, {f.n} readings"); ctx.areas.TakeOut(foe); yield return Secs(1);
            yield return Have(24); yield return Secs(1.5f); Check("still on after a dog comes along", PeopleBridge.Body?.Invoke(Mine) != null); You("lead-front", 1.8f, 0.2f, 3.4f, 0.8f, 44); Press(Key.W); yield return Secs(1.6f); You("lead-walk", 2.8f, 0.3f, 2.2f, 0.8f, 44); yield return Picture("screen-lead"); Release(Key.W);
            var look = PeopleBridge.Mine(); look.top = "tshirt"; look.topColour = "#5a5f66"; look.hair = "buzz"; float t1 = Time.realtimeSinceStartup; PeopleBridge.Keep(look); yield return Secs(1.5f);
            Check("a new look goes straight on", PeopleBridge.Body?.Invoke(Mine) != null); You("changed", 0.8f, 0.05f, 3.4f);
            yield return Measure("walking about in the new body", 4, 30);
        }
    }
}
#endif
