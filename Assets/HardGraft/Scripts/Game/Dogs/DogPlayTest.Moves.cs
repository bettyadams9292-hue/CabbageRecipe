#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Part "moves": how the player's body moves, measured off the drawn skeleton every frame. A foot on the ground must stay
    /// where it is (sliding, in cm/s), and no limb may jump between two frames (snapping, in degrees).
    /// </summary>
    public sealed partial class DogPlayTest
    {
        sealed class Gait
        {
            public readonly List<float> slide = new List<float>(); public float snap; public string snapAt = ""; public float speed; public int frames;
            public float Mid => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt(slide.Count / 2);
            public float High => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt(slide.Count * 7 / 10);   // past this it's the frame a foot lands or leaves
        }

        Vector3[] balls;

        IEnumerator Watch(string name, float secs, Gait g, Action each = null)
        {
            var view = ctx.world.Actors.First(a => a.fighter == P).human; var bones = view.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.enabled).bones;
            Transform B(string n) => bones.FirstOrDefault(b => b.name == n) ?? throw new Exception("no bone " + n + " in " + string.Join(" ", bones.Select(b => b.name)));
            var feet = new[] { B("foot.L"), B("foot.R") }; 
            // The ball of each foot: found once, stood still, as the point on the ground a little ahead of the ankle.
            if (balls == null) balls = feet.Select(f => { var p = f.position + view.transform.forward * 0.11f; p.y = view.transform.position.y; return f.InverseTransformPoint(p); }).ToArray();
            Vector3 Ball(int i) => feet[i].TransformPoint(balls[i]);
            var watched = new[] { "upperarm01.L", "upperarm01.R", "lowerarm01.L", "lowerarm01.R", "upperleg01.L", "upperleg01.R", "lowerleg01.L", "lowerleg01.R", "spine01", "head" }.Select(B).ToArray();
            var was = new Vector3[2]; var wasRot = new Quaternion[watched.Length]; bool have = false; float end = Time.realtimeSinceStartup + secs; Vector3 from = view.transform.position; float t0 = Time.time;
            while (Time.realtimeSinceStartup < end)
            {
                each?.Invoke(); yield return new WaitForEndOfFrame();
                float dt = Mathf.Max(1e-3f, Time.deltaTime), floor = view.transform.position.y; g.frames++;
                float V(int i) { var d = Ball(i) - was[i]; d.y = 0; return d.magnitude; } bool Down(int i) => Ball(i).y < floor + 0.03f;
                int low = Down(0) && (!Down(1) || V(0) < V(1)) ? 0 : 1;
                for (int i = 0; i < 2; i++)
                {
                    var now = Ball(i); if (have && i == low && now.y < floor + 0.03f && P.Grounded) { var d = now - was[i]; d.y = 0; g.slide.Add(100 * d.magnitude / dt); }
                    was[i] = now;
                }
                for (int i = 0; i < watched.Length; i++)
                {
                    var q = Quaternion.Inverse(view.transform.rotation) * watched[i].rotation;
                    if (have) { float a = Quaternion.Angle(q, wasRot[i]) * Mathf.Min(1, (1 / 60f) / dt); if (a > g.snap) { g.snap = a; g.snapAt = watched[i].name + " while " + P.state + (P.move != null ? " " + P.move.data.id + " frame " + P.move.frame : "") + " (" + P.stateFrame + ")"; } }
                    wasRot[i] = q;
                }
                have = true;
            }
            var went = view.transform.position - from; went.y = 0; g.speed = went.magnitude / Mathf.Max(0.01f, Time.time - t0);
            Say($"  {name}: {g.speed:0.0} m/s, foot slides {g.Mid:0} cm/s usually, {g.High:0} at seven in ten; biggest jump {g.snap:0}° ({g.snapAt})");
        }

        IEnumerator Moves()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("t1d1", "", false); yield return Secs(2);
            ctx.world.cameraRig.yaw = Mathf.Atan2(ctx.areas.HereFrame.World(10, 0).x - ctx.areas.HereFrame.World(0, 0).x, ctx.areas.HereFrame.World(10, 0).z - ctx.areas.HereFrame.World(0, 0).z) * Mathf.Rad2Deg;
            var still = new Gait(); yield return Watch("standing", 1.5f, still);
            var start = new Gait(); Press(Key.W); yield return Watch("setting off", 0.6f, start);
            var walk = new Gait(); yield return Watch("walking", 2.5f, walk); yield return Picture("moves-walk");
            var stop = new Gait(); Release(Key.W); yield return Watch("stopping", 0.8f, stop);
            var sprint = new Gait(); Press(Key.W); yield return Secs(0.06f); Release(Key.W); yield return Secs(0.06f); Press(Key.W); yield return Secs(0.8f); yield return Watch("running", 2.5f, sprint); yield return Picture("moves-run");
            var back = new Gait(); Release(Key.W); Press(Key.S); yield return Watch("turning back", 0.9f, back); Release(Key.S); yield return Secs(0.6f);
            var jump = new Gait(); Press(Key.C); yield return Secs(0.05f); Release(Key.C); yield return Watch("jumping", 1.2f, jump);
            Check("feet stay put walking", walk.Mid < 15 && walk.High < 60); Check("feet stay put running", sprint.Mid < 45); Check("feet still when standing", still.High < 5);
            foreach (var (n, g) in new[] { ("setting off", start), ("walking", walk), ("stopping", stop), ("running", sprint), ("turning back", back), ("jumping", jump) }) Check("no snapping " + n, g.snap < 32, g.snap.ToString("0") + "°");

            var foe = Lad(1.6f); P.target = foe; foe.vitals.health = foe.vitals.MaxHealth; yield return Secs(0.8f);
            var throwing = new Gait(); int k = 0; yield return Watch("throwing shots", 5, throwing, () => { P.vitals.health = P.vitals.MaxHealth; P.vitals.stamina = P.vitals.MaxStamina; foe.vitals.health = foe.vitals.MaxHealth; k++; if (k % 50 < 3) Press(Key.J); else Release(Key.J); if (k % 110 > 60 && k % 110 < 64) Press(Key.K); else Release(Key.K); });
            Release(Key.J); Release(Key.K);
            var taking = new Gait(); yield return Watch("being hit", 5, taking, () => { P.vitals.health = P.vitals.MaxHealth; foe.vitals.health = foe.vitals.MaxHealth; });
            var fall = new Gait(); P.EnterHitReaction("knockdown", 30); yield return Watch("going down and getting up", 3f, fall, () => { P.vitals.health = P.vitals.MaxHealth; });
            // A jab goes from folded to straight in four steps of the game: that alone is most of 80 degrees in one.
            foreach (var (n, g, most) in new[] { ("throwing", throwing, 80f), ("being hit", taking, 60f), ("falling", fall, 60f) }) Check("no snapping " + n, g.snap < most, g.snap.ToString("0") + "°, " + g.snapAt);
            ctx.areas.TakeOut(foe); yield return Secs(1);

            // A strip of each, from the side, to be looked at.
            yield return Strip("walk", 0.09f, () => Press(Key.W), 0.8f); Release(Key.W);
            yield return Strip("stop", 0.06f, null, 0);
            Press(Key.W); yield return Secs(0.06f); Release(Key.W); yield return Secs(0.06f); yield return Strip("run", 0.06f, () => Press(Key.W), 1); Release(Key.W); yield return Secs(1);
            yield return Strip("kick", 0.06f, () => { Press(Key.L); }, 0); Release(Key.L); yield return Secs(1);
            yield return Strip("jab", 0.035f, () => { Press(Key.J); }, 0); Release(Key.J); yield return Secs(1);
            yield return Strip("jump", 0.09f, () => { Press(Key.C); }, 0); Release(Key.C); yield return Secs(1);
            P.lastHit = new LastHit { height = "high", power = 1, dir = 1 }; yield return Strip("down", 0.3f, () => P.EnterHitReaction("knockdown", 30), 0); yield return Secs(1);
            P.lastHit = new LastHit { height = "high", power = 1, dir = -1 }; yield return Strip("down-front", 0.3f, () => P.EnterHitReaction("knockdown", 30), 0);
        }

        /// <summary>Eight pictures of you from the side, side by side.</summary>
        IEnumerator Strip(string name, float gap, Action go, float wait)
        {
            go?.Invoke(); if (wait > 0) yield return Secs(wait);
            const int W = 260, H = 400; var sheet = new Texture2D(W * 8, H, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var o = new GameObject("strip camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 34; cam.nearClipPlane = 2.6f; cam.targetTexture = rt; cam.enabled = false; float next = Time.time;
            for (int i = 0; i < 8; i++)
            {
                while (Time.time < next) yield return null;
                next += gap; yield return new WaitForEndOfFrame();
                var t = ctx.world.Actors.First(a => a.fighter == P).human.transform; var at = t.position + Vector3.up * 0.95f; var side = t.right;
                if (Physics.Raycast(at, side, 3.6f)) side = -side;
                o.transform.position = at + side * 3.6f; o.transform.LookAt(at); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), W * i, 0); RenderTexture.active = null;
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "strip-" + name + ".jpg"), sheet.EncodeToJPG(85)); cam.targetTexture = null; Destroy(o); Destroy(rt); Destroy(sheet);
        }
    }
}
#endif
