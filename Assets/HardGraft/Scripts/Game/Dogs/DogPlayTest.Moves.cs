#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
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
            public float High => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt(slide.Count * 9 / 10);
        }

        IEnumerator Watch(string name, float secs, Gait g, Action each = null)
        {
            var view = ctx.world.Actors.First(a => a.fighter == P).human; var bones = view.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.enabled).bones;
            Transform B(string n) => bones.FirstOrDefault(b => b.name == n) ?? throw new Exception("no bone " + n + " in " + string.Join(" ", bones.Select(b => b.name)));
            var feet = new[] { B("foot.L"), B("foot.R") }; var toes = new[] { B("toe1-1.L"), B("toe1-1.R") };
            var watched = new[] { "upperarm01.L", "upperarm01.R", "lowerarm01.L", "lowerarm01.R", "upperleg01.L", "upperleg01.R", "lowerleg01.L", "lowerleg01.R", "spine01", "head" }.Select(B).ToArray();
            var was = new Vector3[2]; var wasRot = new Quaternion[watched.Length]; bool have = false; float end = Time.realtimeSinceStartup + secs; Vector3 from = view.transform.position; float t0 = Time.time;
            while (Time.realtimeSinceStartup < end)
            {
                each?.Invoke(); yield return new WaitForEndOfFrame();
                float dt = Mathf.Max(1e-3f, Time.deltaTime), floor = view.transform.position.y; g.frames++;
                int low = toes[0].position.y < toes[1].position.y ? 0 : 1;
                for (int i = 0; i < 2; i++)
                {
                    var now = toes[i].position; if (have && i == low && now.y < floor + 0.075f && P.Grounded) { var d = now - was[i]; d.y = 0; g.slide.Add(100 * d.magnitude / dt); }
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
            Say($"  {name}: {g.speed:0.0} m/s, foot slides {g.Mid:0} cm/s usually, {g.High:0} at worst tenth; biggest jump {g.snap:0}° ({g.snapAt})");
        }

        IEnumerator Moves()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("t1d1", "", false); yield return Secs(2);
            ctx.world.cameraRig.yaw = Mathf.Atan2(ctx.areas.HereFrame.World(10, 0).x - ctx.areas.HereFrame.World(0, 0).x, ctx.areas.HereFrame.World(10, 0).z - ctx.areas.HereFrame.World(0, 0).z) * Mathf.Rad2Deg;
            var still = new Gait(); yield return Watch("standing", 1.5f, still);
            var start = new Gait(); Press(Key.W); yield return Watch("setting off", 0.6f, start);
            var walk = new Gait(); yield return Watch("walking", 2.5f, walk); yield return Picture("moves-walk");
            var stop = new Gait(); Release(Key.W); yield return Watch("stopping", 0.8f, stop);
            var sprint = new Gait(); Press(Key.LeftShift); Press(Key.W); yield return Secs(0.6f); yield return Watch("running", 2.5f, sprint); yield return Picture("moves-run");
            var back = new Gait(); Release(Key.W); Press(Key.S); yield return Watch("turning back", 0.9f, back); Release(Key.S); Release(Key.LeftShift); yield return Secs(0.6f);
            var jump = new Gait(); Press(Key.C); yield return Secs(0.05f); Release(Key.C); yield return Watch("jumping", 1.2f, jump);
            Check("feet stay put walking", walk.Mid < 25 && walk.High < 70); Check("feet stay put running", sprint.Mid < 60 && sprint.High < 160); Check("feet still when standing", still.High < 5);
            foreach (var (n, g) in new[] { ("setting off", start), ("walking", walk), ("stopping", stop), ("running", sprint), ("turning back", back), ("jumping", jump) }) Check("no snapping " + n, g.snap < 28, g.snap.ToString("0") + "°");

            var foe = Lad(1.6f); P.target = foe; foe.vitals.health = foe.vitals.MaxHealth; yield return Secs(0.8f);
            var throwing = new Gait(); int k = 0; yield return Watch("throwing shots", 5, throwing, () => { P.vitals.health = P.vitals.MaxHealth; P.vitals.stamina = P.vitals.MaxStamina; foe.vitals.health = foe.vitals.MaxHealth; k++; if (k % 50 < 3) Press(Key.J); else Release(Key.J); if (k % 110 > 60 && k % 110 < 64) Press(Key.K); else Release(Key.K); });
            Release(Key.J); Release(Key.K);
            var taking = new Gait(); yield return Watch("being hit", 5, taking, () => { P.vitals.health = P.vitals.MaxHealth; foe.vitals.health = foe.vitals.MaxHealth; });
            var fall = new Gait(); P.EnterHitReaction("knockdown", 30); yield return Watch("going down and getting up", 3f, fall, () => { P.vitals.health = P.vitals.MaxHealth; });
            foreach (var (n, g) in new[] { ("throwing", throwing), ("being hit", taking), ("falling", fall) }) Check("no snapping " + n, g.snap < 45, g.snap.ToString("0") + "°, " + g.snapAt);
            ctx.areas.TakeOut(foe);
        }
    }
}
#endif
