using UnityEngine;

namespace HardGraft.People
{
    /// <summary>A punch or an elbow at somebody's head gets there. The pose is made for somebody of its own height stood where the book says: this brings the fist the last bit onto the face that's really there, leaning in for it if the arm's short.</summary>
    public sealed partial class UmaBody
    {
        readonly Vector3[] home = new Vector3[2], homeWas = new Vector3[2]; readonly float[] stiff = new float[2]; int landing = -1, landingSeq = -1; bool byElbow; float landW; Vector3 landAt;
        const float TOUCH = 0.118f, MOST = 0.26f;   // from the middle of a fist to the middle of a face when they meet

        /// <summary>The middle of their face, out of how their head's drawn.</summary>
        internal bool FaceAt(out Vector3 at) { at = default; var h = U("Head"); if (!Ready || h == null || !bare.TryGetValue("Head", out var q)) return false; at = h.position + h.rotation * Quaternion.Inverse(q) * new Vector3(0, 0.075f, 0.055f); return true; }

        Vector3 lean, leanV, leanTo;
        /// <summary>Before the arms are put on: which hand's going where, and the body leant to get it there. A body's heavy: it's under way before the arm is, and comes back after it.</summary>
        void Land()
        {
            leanTo = Vector3.zero; Aim();
            // Let go of, a hand goes back to where it was going: it isn't there all at once.
            for (int i = 0; i < 2; i++) home[i] = homeWas[i] = Vector3.MoveTowards(homeWas[i], home[i], (i == landing && !byElbow ? 7f : 2.4f) * Mathf.Clamp(Time.deltaTime, 0.001f, 0.034f));
            lean = Vector3.SmoothDamp(lean, leanTo, ref leanV, 0.075f, 900, Mathf.Max(1e-4f, Time.deltaTime)); if (lean.sqrMagnitude < 0.01f) return;
            var turn = Quaternion.AngleAxis(lean.magnitude * 0.5f, transform.TransformDirection(lean).normalized); foreach (var n in new[] { "LowerBack", "Spine" }) { var part = U(n); if (part != null) part.rotation = turn * part.rotation; }
        }
        void Aim()
        {
            home[0] = home[1] = default; stiff[0] = stiff[1] = 0; landW = 0; var f = rig.fighter; var mv = f != null && f.state == "attack" ? f.move : null; if (mv == null || mv.data.height != "high" || mv.data.IsKick || mv.data.IsWeaponMove || f.target == null || f.target.IsKO || f.target.state == "dodge") { landing = -1; return; }
            float frame = (float)HardGraft.Anim.FighterAnimator.FrameOf(f, mv); var d = mv.data; bool held = d.hold != null; if (held ? d.hold.act != "strike" || f.grapple == null : f.grapple != null || !(d.limb == "leadHand" || d.limb == "rearHand")) { landing = -1; return; } if (d.id.Contains("headbutt") || d.id.Contains("knee")) { landing = -1; return; }
            float rise = mv.startup * 0.35f, t = frame < mv.startup ? Mathf.InverseLerp(rise, mv.startup, frame) : 1 - Mathf.InverseLerp(mv.startup + mv.active, mv.startup + mv.active + Mathf.Min(13, mv.recovery), frame); float w = Mathf.SmoothStep(0, 1, t); if (w <= 0 && frame > mv.startup) return;
            UmaBody them = null; foreach (var o in UmaContact.Everyone) if (o != this && o.rig != null && o.rig.fighter == f.target) them = o; if (them == null || !them.FaceAt(out var face)) return;
            // Which hand: said for a strike stood up; in a hold it's the one the pose lands with.
            byElbow = d.id.Contains("elbow"); Vector3 Point(int i) { string rs = "." + (i == 0 ? L : R); Vector3 e = O("lowerarm01" + rs).position, h = O("wrist" + rs).position; return byElbow ? e : h + (h - e).normalized * 0.09f; }
            if (landing < 0 || landingSeq != f.moveSeq) { landingSeq = f.moveSeq; int by0 = held && rig.animator?.locked is string seq ? HardGraft.Anim.Keyed.Striker(seq, byElbow, rig.Metrics) : -1; landing = by0 >= 0 ? (by0 == 0) == (L == "L") ? 0 : 1 : held ? ((Point(0) - face).sqrMagnitude < (Point(1) - face).sqrMagnitude ? 0 : 1) : d.limb == "leadHand" == (L == "L") ? 0 : 1; }
            var at = Point(landing); var gap = at - face; float far = gap.magnitude; float touch = byElbow ? 0.105f : TOUCH; var want = face + gap / Mathf.Max(0.01f, far) * touch; var by = want - at; if (!held && far > touch + MOST + 0.14f) return;
            if (far < touch) by = default; by = Vector3.ClampMagnitude(by, held ? 0.34f : MOST) * w; landW = w; landAt = at + by; stiff[landing] = byElbow ? 0 : w; if (!byElbow) home[landing] = by;
            // Short of it: from the waist.
            Transform sh = U(landing == 0 ? "LeftArm" : "RightArm"), el = U(landing == 0 ? "LeftForeArm" : "RightForeArm"), ha = U(landing == 0 ? "LeftHand" : "RightHand"), low = U("LowerBack"), mid = U("Spine"); float arm = Vector3.Distance(sh.position, el.position) + (byElbow ? 0.02f : Vector3.Distance(el.position, ha.position) + 0.085f); float all = frame <= mv.startup + mv.active ? 1 : w; var to = want - sh.position; float shy = (to.magnitude - arm * 0.97f) * all; if (shy <= 0 || low == null || mid == null) return;
            var lever = sh.position - low.position; var round = Vector3.Cross(lever, to.normalized); if (round.sqrMagnitude < 1e-5f) return; leanTo = transform.InverseTransformDirection(round.normalized) * Mathf.Min(shy / round.magnitude * Mathf.Rad2Deg, held ? 28 : 15);
        }

        /// <summary>An elbow's put there with the upper arm: the forearm stays folded as it is.</summary>
        void LandElbow() { if (landW <= 0 || !byElbow || landing < 0 || !jointed) return; Transform a = chain[landing, 0], b = chain[landing, 1]; var turn = Quaternion.FromToRotation(b.position - a.position, landAt - a.position); a.rotation = Quaternion.Slerp(Quaternion.identity, turn, Mathf.Min(1, landW * 1.6f)) * a.rotation; }
    }
}
