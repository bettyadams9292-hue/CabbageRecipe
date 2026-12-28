using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Your body while you're training: hands on a rope, a pole or a ball, and braced against a dog that's pulling, with one
    /// foot ahead and one behind. The lead's drawn after it, from wherever that's put your hand. It's laid over whatever the animation has you doing, after it, so nothing else changes.
    /// </summary>
    [DefaultExecutionOrder(495)]
    public sealed class DogHands : MonoBehaviour
    {
        HumanRigView you; Transform root, spineLow, spineHigh;
        Transform neck, head; float stooped, lookYaw, lookPitch;
        /// <summary>0 upright .. 1 right down, to get a hand to a dog's collar.</summary>
        public float stoop;
        /// <summary>What you're watching, in the world, or null. Only your head goes round to it, as far as a neck will.</summary>
        public Vector3? look;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2], wrist = new Transform[2], thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        readonly LeadHand[] fists = new LeadHand[2];
        readonly float[] w = new float[2]; readonly Vector3[] at = new Vector3[2], going = new Vector3[2];
        /// <summary>Where each fist (left, right) is to be, in the world, or null to leave that arm alone; and which way what's in it runs.</summary>
        public readonly Vector3?[] to = new Vector3?[2]; public readonly Vector3[] along = new Vector3[2];
        /// <summary>0 stood as you are .. 1 well braced; how far you're leaning back, degrees; and how far your chest's turned, + to your right.</summary>
        public float brace, lean, turn;
        /// <summary>How quick the hands go where they're told: high for something in your grip that moves.</summary>
        public float quick = 14;
        /// <summary>What each hand's closed round while it's wanted somewhere.</summary>
        public readonly Look.GripShape[] on = { Look.GripShape.Bar(0.011f), Look.GripShape.Bar(0.011f) };
        readonly Vector3?[] reach = new Vector3?[2];   // from the wrist to the middle of what the hand people see has hold of, in the rig's wrist
        int Side(int i) => wrist[i].name.EndsWith(".L") ? 0 : 1;
        float braced, leant, turned;
        /// <summary>What the rope in your hands is fast to at its far end (the dog's teeth), and how much rope there is between: pulled tight, your fists can only be that far off, however quick it shakes its head.</summary>
        public Transform tied; public float rope;
        /// <summary>How far it's drawn you after it, over your feet, once your arms are out straight.</summary>
        Vector3 drawn;
        /// <summary>Called once your body's where it's going to be this frame, to draw what's in your hands.</summary>
        public System.Action after;

        public static DogHands Create(HumanRigView you)
        {
            var h = new GameObject("Training hands").AddComponent<DogHands>(); h.you = you; var all = you.GetComponentsInChildren<Transform>(true);
            Transform Named(string n) { foreach (var t in all) if (t.name == n) return t; return null; }
            Transform Side(string n, bool left) { foreach (var s in new[] { ".L", ".R" }) foreach (var t in all) if (t.name == n + s && you.transform.InverseTransformPoint(t.position).x < 0 == left) return t; return null; }
            h.root = Named("root"); h.spineLow = Named("spine03"); h.spineHigh = Named("spine01"); foreach (var skin in you.GetComponentsInChildren<SkinnedMeshRenderer>(true)) foreach (var b in skin.bones) if (b != null) { if (h.neck == null && b.name == "neck01") h.neck = b; if (h.head == null && b.name == "head") h.head = b; }
            for (int i = 0; i < 2; i++)
            {
                bool l = i == 0; h.upper[i] = Side("upperarm01", l); h.lower[i] = Side("lowerarm01", l); h.wrist[i] = Side("wrist", l); h.thigh[i] = Side("upperleg01", l); h.shin[i] = Side("lowerleg01", l); h.foot[i] = Side("foot", l);
                if (h.wrist[i] != null) { h.fists[i] = new LeadHand(you.transform, h.lower[i], h.wrist[i], h.wrist[i].name.Substring(h.wrist[i].name.Length - 2)); if (!h.fists[i].Ready) h.fists[i] = null; }
            }
            you.posed += h.Seen; return h;
        }

        public Vector3 Shoulder(int i) => upper[i] != null ? upper[i].position : you.transform.position + Vector3.up * 1.4f;
        public float Reach(int i) => upper[i] == null ? 0.5f : (lower[i].position - upper[i].position).magnitude + (wrist[i].position - lower[i].position).magnitude;
        /// <summary>The middle of a closed fist.</summary>
        public Vector3 Fist(int i)
        {
            if (you.Worn && reach[i].HasValue && wrist[i] != null) return wrist[i].position + wrist[i].rotation * reach[i].Value;
            var f = fists[i]; if (f == null) return wrist[i] != null ? wrist[i].position : you.transform.position + Vector3.up;
            return f.wrist.TransformPoint(f.path[f.path.Length - 5]);
        }
        public Transform Wrist(int i) => wrist[i];
        /// <summary>How far a fist is from where it was wanted, or from where a tight rope puts it. For tests.</summary>
        public float Off(int i) => off[i]; readonly float[] off = new float[2];

        void LateUpdate()
        {
            if (you == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime, e = 1 - Mathf.Exp(-9 * dt); braced = Mathf.Lerp(braced, brace, e); leant = Mathf.Lerp(leant, lean, e); turned = Mathf.Lerp(turned, turn, e); stooped = Mathf.MoveTowards(Mathf.Lerp(stooped, stoop, 1 - Mathf.Exp(-6 * dt)), stoop, dt * 0.05f);
            foreach (var f in fists) f?.Rest();
            Stand(); Watch(dt); Vector3 more = Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                w[i] = Mathf.MoveTowards(w[i], to[i].HasValue ? 1 : 0, dt * 4.5f); if (wrist[i] == null || w[i] <= 0) continue;
                off[i] = 0; if (to[i].HasValue) { at[i] = w[i] < 0.3f ? to[i].Value : Vector3.Lerp(at[i], to[i].Value, 1 - Mathf.Exp(-quick * dt)); going[i] = along[i]; }
                if (tied != null && to[i].HasValue) { var o = (at[i] - tied.position).normalized; at[i] = tied.position + o * (rope + i * 0.15f); going[i] = -o; }
                you.exact[Side(i)] = Mathf.SmoothStep(0, 1, w[i]); if (to[i].HasValue) you.holding[Side(i)] = on[i];
                Arm(i, at[i], going[i], Mathf.SmoothStep(0, 1, w[i]), dt);
                if (tied != null && to[i].HasValue) { var gone = at[i] - Fist(i); gone.y *= 0.5f; if (gone.sqrMagnitude > more.sqrMagnitude) more = gone; }
                if (to[i].HasValue) off[i] = Vector3.Distance(Fist(i), tied != null ? at[i] : to[i].Value);
            }
            // Out of arm: you go with it at once, and straighten up again slowly. Never more than you could stand.
            drawn = more.magnitude > 0.004f ? Vector3.ClampMagnitude(drawn + more * Mathf.Min(1, dt * 30), 0.16f) : Vector3.Lerp(drawn, Vector3.zero, 1 - Mathf.Exp(-2.5f * dt));
            if (!you.Worn) after?.Invoke();
        }
        void Seen()
        {
            if (this == null || you == null) return;
            for (int i = 0; i < 2; i++) { var h = wrist[i] != null ? you.hands[Side(i)] : null; if (h == null) continue; var r = Quaternion.Inverse(wrist[i].rotation) * (h.At(on[i]) - h.wrist.position); reach[i] = reach[i].HasValue ? Vector3.Lerp(reach[i].Value, r, 0.5f) : r; }
            after?.Invoke();
        }

        void Watch(float dt)
        {
            if (head == null) return; var b = you.transform; float yaw = 0, pitch = 0;
            if (look.HasValue) { var to = b.InverseTransformDirection(look.Value - head.position); yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; pitch = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg; float seen = Mathf.InverseLerp(135, 95, Mathf.Abs(yaw)); yaw = Mathf.Clamp(yaw - turned, -68, 68) * seen; pitch = Mathf.Clamp(pitch - stooped * 38, -20, 34) * seen; }
            float e = 1 - Mathf.Exp(-5 * dt); lookYaw = Mathf.Lerp(lookYaw, yaw, e); lookPitch = Mathf.Lerp(lookPitch, pitch, e); if (Mathf.Abs(lookYaw) + Mathf.Abs(lookPitch) < 0.3f) return;
            Quaternion Part(float k) => Quaternion.AngleAxis(lookYaw * k, b.up) * Quaternion.AngleAxis(lookPitch * k, b.right);
            if (neck != null) neck.rotation = Part(0.42f) * neck.rotation; head.rotation = Part(neck != null ? 0.58f : 1) * head.rotation;
        }

        void Stand()
        {
            if (root == null || braced < 0.01f && stooped < 0.01f && Mathf.Abs(leant) < 0.2f && Mathf.Abs(turned) < 0.2f && drawn.sqrMagnitude < 1e-6f) return;
            var b = you.transform; var ankles = new (Vector3 at, Quaternion turn)[2]; for (int i = 0; i < 2; i++) if (foot[i] != null) ankles[i] = (foot[i].position, foot[i].rotation);
            float h = you.fighter.bodyHeight;
            // Weight back and down, hips behind the feet, chest kept up over them.
            root.position += (Vector3.down * 0.085f - b.forward * 0.10f) * (braced * h) - b.forward * (Mathf.Sin(leant * Mathf.Deg2Rad) * 0.35f);
            root.position += drawn;
            root.rotation = Quaternion.AngleAxis(-leant * 0.75f, b.right) * root.rotation;
            // Bending down: knees give, hips go back, and your back does the rest.
            if (stooped > 0) { root.position += (Vector3.down * 0.30f - b.forward * 0.16f) * (stooped * h); root.rotation = Quaternion.AngleAxis(stooped * 26, b.right) * root.rotation; }
            if (spineLow != null) spineLow.rotation = Quaternion.AngleAxis(turned * 0.5f, b.up) * Quaternion.AngleAxis(braced * 9 + stooped * 20, b.right) * spineLow.rotation;
            if (spineHigh != null) spineHigh.rotation = Quaternion.AngleAxis(turned * 0.5f, b.up) * Quaternion.AngleAxis(braced * 5 + stooped * 14, b.right) * spineHigh.rotation;
            for (int i = 0; i < 2; i++)
            {
                if (foot[i] == null || thigh[i] == null) continue;
                // Left foot ahead, right foot behind, both flat.
                var goal = ankles[i].at + b.forward * ((i == 0 ? 0.24f : -0.20f) * braced * h + (i == 0 ? 0.14f : -0.12f) * stooped * h) + b.right * ((i == 0 ? -0.05f : 0.06f) * Mathf.Max(braced, stooped));
                Bones(thigh[i], shin[i], foot[i], goal, b.forward + b.right * (i == 0 ? -0.15f : 0.2f)); foot[i].rotation = Quaternion.AngleAxis(i == 0 ? 0 : 24 * braced, b.up) * ankles[i].turn;
            }
        }

        void Arm(int i, Vector3 fist, Vector3 way, float k, float dt)
        {
            // The fist's to be there, so the wrist goes a hand's length short of it: closed first, then set.
            var b = you.transform; var f = fists[i];
            for (int pass = 0; pass < 2; pass++)
            {
                var off = f != null ? Fist(i) - wrist[i].position : Vector3.zero; var set = wrist[i].rotation; var goal = Vector3.Lerp(wrist[i].position, fist - off, k);
                Bones(upper[i], lower[i], wrist[i], goal, -b.up * 0.8f - b.forward * 0.5f + b.right * (i == 0 ? -0.55f : 0.55f));
                if (f != null && pass == 0 && way != Vector3.zero) f.Hold(k, way, 0.6f, dt);
                // The forearm's last bit of moving mustn't swing the hand that's been set: that left every fist 5 cm low.
                if (f != null && pass == 1) wrist[i].rotation = set;
            }
        }

        /// <summary>Two bones to a point, their joint kept toward `pole`.</summary>
        internal static void Bones(Transform a, Transform b, Transform c, Vector3 to, Vector3 pole)
        {
            float l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position); var d = to - a.position; float far = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.996f); var dir = d.normalized;
            var side = Vector3.ProjectOnPlane(pole, dir).normalized; float cos = Mathf.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1); var joint = a.position + dir * (l1 * cos) + side * (l1 * Mathf.Sqrt(1 - cos * cos));
            a.rotation = Quaternion.FromToRotation(b.position - a.position, joint - a.position) * a.rotation; b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + dir * far - b.position) * b.rotation;
        }

        void OnDestroy() { if (you == null) return; you.posed -= Seen; foreach (var f in fists) f?.Rest(); }
    }
}
