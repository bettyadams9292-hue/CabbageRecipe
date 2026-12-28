#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "arms": how the arms hang, stood and walking, in degrees against a real one's, and pictures of them from the front, side and back.</summary>
    public sealed partial class DogPlayTest
    {
        sealed class ArmLook { public float upper, fore, bend, shoulders, up, low; }
        /// <summary>Out from the body, degrees, of the upper arm and the forearm seen from the front; how bent the elbow is; metres across and along.</summary>
        static ArmLook ArmsOf(HumanRigView who)
        {
            var b = PeopleBridge.Body(who); var me = who.transform; var o = new ArmLook();
            foreach (var s in new[] { "Left", "Right" })
            {
                Vector3 a = b[s + "Arm"].position, e = b[s + "ForeArm"].position, w = b[s + "Hand"].position; float side = Mathf.Sign(me.InverseTransformPoint(a).x);
                float Out(Vector3 d) { d = me.InverseTransformDirection(d); return Mathf.Atan2(d.x * side, -d.y) * Mathf.Rad2Deg; }
                o.upper += Out(e - a) / 2; o.fore += Out(w - e) / 2; o.bend += Vector3.Angle(e - a, w - e) / 2; o.up += (e - a).magnitude / 2; o.low += (w - e).magnitude / 2;
            }
            o.shoulders = Vector3.Distance(b["LeftArm"].position, b["RightArm"].position); return o;
        }
        void SayArms(string what, List<ArmLook> l)
        {
            if (l.Count == 0) return; float Mid(System.Func<ArmLook, float> f) => l.Select(f).OrderBy(x => x).ElementAt(l.Count / 2);
            Say($"  {what}: upper arm {Mid(x => x.upper):0.0}° out, forearm {Mid(x => x.fore):0.0}° out, elbow bent {Mid(x => x.bend):0.0}°; shoulders {Mid(x => x.shoulders):0.000} m, upper arm {Mid(x => x.up):0.000}, forearm {Mid(x => x.low):0.000}");
        }

        IEnumerator Arms()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("high_street", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1.5f);
            var still = new List<ArmLook>(); for (int i = 0; i < 30; i++) { yield return new WaitForEndOfFrame(); still.Add(ArmsOf(Mine)); } SayArms("you, stood still", still); Say("  " + Mine.Look);
            { var o = Mine.GetComponentsInChildren<Transform>().ToList(); var b = PeopleBridge.Body(Mine); Transform T(string n) => o.First(t => t.name == n); float K(Vector3 h, Vector3 k, Vector3 a) => Vector3.Angle(k - h, a - k); float y = Mine.transform.position.y; Say($"  knees: rig {K(T("upperleg01.L").position, T("lowerleg01.L").position, T("foot.L").position):0}/{K(T("upperleg01.R").position, T("lowerleg01.R").position, T("foot.R").position):0}°, body {K(b["LeftUpLeg"].position, b["LeftLeg"].position, b["LeftFoot"].position):0}/{K(b["RightUpLeg"].position, b["RightLeg"].position, b["RightFoot"].position):0}°; rig hips {T("upperleg01.L").position.y - y:0.000}, ankle {T("foot.L").position.y - y:0.000}/{T("foot.R").position.y - y:0.000}; asked for drop {Mine.animator.TargetPose.drop:0.000}, combat {Mine.animator.CombatLevel:0.00}, {P.state} {P.vitals.fatigue}, style {Mine.animator.walker.style}"); }
            Them(Mine, "stand-front", 0, 0.02f, 2.6f, 1.05f, 34); Them(Mine, "stand-side", 2.6f, 0.02f, 0, 1.05f, 34); Them(Mine, "stand-back", 0, 0.02f, -2.6f, 1.05f, 34); Them(Mine, "stand-three", 1.5f, 0.05f, 1.5f, 1.25f, 24);
            Press(Key.W); yield return Secs(0.8f); var walk = new List<ArmLook>(); for (int i = 0; i < 6; i++) { yield return Secs(0.1f); yield return new WaitForEndOfFrame(); walk.Add(ArmsOf(Mine)); Them(Mine, "walk" + i, i % 2 == 0 ? 0 : 1.9f, 0.02f, i % 2 == 0 ? 2.6f : 1.9f, 1.05f, 36); } Release(Key.W); SayArms("you, on the move", walk);
            var theirs = new List<ArmLook>(); foreach (var v in New(Mine)) theirs.Add(ArmsOf(v)); SayArms(theirs.Count + " passers-by", theirs);
            var a = ArmsOf(Mine); Check("the forearm doesn't turn in under the elbow, stood", still.OrderBy(x => x.fore - x.upper).ElementAt(still.Count / 2) is var m && m.fore >= m.upper - 1.5f, $"{m.upper:0.0}° then {m.fore:0.0}°"); Check("upper arm to forearm as a person's (1.15 to 1.4, about 1.27)", a.up / a.low > 1.15f && a.up / a.low < 1.4f, (a.up / a.low).ToString("0.00"));
        }
    }
}
#endif
