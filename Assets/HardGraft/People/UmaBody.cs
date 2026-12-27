using System.Collections.Generic;
using HardGraft.Anim;
using HardGraft.Game;
using HardGraft.Game.Look;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// A UMA body worn over the game's own rig. The rig (<see cref="HumanRigView"/>) goes on being posed by the game:
    /// fights, the lead, training and everything that reads its bones stay as they were. It just isn't drawn. After all of
    /// that has moved it, this turns UMA's skeleton the same way, stands it on the same hips, and puts its hands and feet
    /// exactly where the rig's are. Sized so its legs and height are the rig's: the world was built round that.
    /// </summary>
    [DefaultExecutionOrder(600)]
    public sealed class UmaBody : MonoBehaviour
    {
        public HumanRigView rig;
        public DynamicCharacterAvatar avatar;
        public Appearance look;
        /// <summary>Built, measured and following.</summary>
        public bool Ready { get; private set; }
        /// <summary>UMA's size against the rig's, once measured.</summary>
        public float Scale { get; private set; } = 1;
        /// <summary>What its legs were lengthened or shortened by to be the rig's.</summary>
        public float LegFit { get; private set; } = 1;
        /// <summary>0 hands hanging open, 1 fists. Follows the fight unless held by <see cref="gripL"/> / <see cref="gripR"/>.</summary>
        public float gripL = -1, gripR = -1;
        /// <summary>What training has put on, by muscle (<see cref="UmaMuscles.Grown"/>). Set it, then <see cref="Wear"/>.</summary>
        public Dictionary<string, float> grown; bool swell;

        // ------------------------------------------------------------ the two skeletons
        sealed class Limb { public int joint; public Transform from, bone; public Quaternion rest, toDown, fix = Quaternion.identity; }
        readonly List<Limb> limbs = new List<Limb>();
        readonly Dictionary<string, Transform> uma = new Dictionary<string, Transform>(), old = new Dictionary<string, Transform>();
        readonly Dictionary<string, Quaternion> rest = new Dictionary<string, Quaternion>();
        readonly Transform[] joint = new Transform[Jn.Count];
        sealed class Finger { public Transform bone; public Quaternion local; public Vector3 axis; public float open, shut; public bool left; }
        readonly List<Finger> fingers = new List<Finger>();
        string L = "L", R = "R";
        bool measured, hiding;
        Vector3 ankleL, ankleR;             // where UMA's ankle sits above its sole, against the rig's
        Quaternion wristRestL, wristRestR;
        Vector3 armAtL, armAtR;             // where each upper arm hangs on its collarbone
        float shutL, shutR;

        public IDictionary<string, Transform> Bones => uma;
        public UmaFace Face { get; } = new UmaFace();

        public static UmaBody Create(HumanRigView rig, Appearance look, Dictionary<string, float> grown = null)
        {
            var go = new GameObject("Uma " + rig.name);
            var b = go.AddComponent<UmaBody>();
            b.rig = rig; b.look = look; b.grown = grown;
            go.transform.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
            b.avatar = UmaLook.Begin(go, look, grown);
            b.avatar.CharacterUpdated.AddListener(b.Built);
            return b;
        }

        /// <summary>Dress and shape it again: the barber, the tattooist, a clothes shop, the gym.</summary>
        public void Wear(Appearance a) { look = a; if (avatar != null) UmaLook.Dress(avatar, a, false, grown); }

        void OnDestroy() { if (rig != null) Hide(false); }

        void Hide(bool on)
        {
            hiding = on;
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = on;
        }

        // ------------------------------------------------------------ after UMA has made or remade it
        void Built(UMAData d)
        {
            var an = d.gameObject.GetComponentInChildren<Animator>(); if (an != null) an.enabled = false;
            // Back to how UMA holds it (arms out, palms down), with this body's own bone lengths.
            uma.Clear();
            foreach (var t in transform.GetComponentsInChildren<Transform>(true)) if (!uma.ContainsKey(t.name)) uma[t.name] = t;
            if (rest.Count == 0) foreach (var kv in uma) rest[kv.Key] = kv.Value.localRotation;
            measured = false; swell = true;
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.updateWhenOffscreen = false; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
        }

        Transform U(string n) => uma.TryGetValue(n, out var t) ? t : null;
        Transform O(string n) => old.TryGetValue(n, out var t) ? t : null;

        void Update()
        {
            // Straight after the animator has posed the rig, before the lead and the training hands reach in: this is when
            // its bones and joints agree, so what sits between them can be read off.
            if (measured || rig == null || uma.Count == 0) return;
            Measure();
        }

        void Measure()
        {
            if (old.Count == 0)
            {
                foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                {
                    bool bone = t.name.IndexOf('0') >= 0 || t.name.IndexOf('.') >= 0;
                    int j = System.Array.IndexOf(Jn.Names, t.name);
                    if (j >= 0 && !bone && joint[j] == null) { if (j == Jn.Head && t.parent != null && t.parent.name.StartsWith("neck")) old["head"] = t; else joint[j] = t; }
                    else if (!old.ContainsKey(t.name)) old[t.name] = t;
                }
                var a = O("upperarm01.L"); var b = O("upperarm01.R");
                if (a == null || b == null || joint[Jn.LShoulder] == null) { enabled = false; Debug.LogWarning("[people] the rig isn't one of ours: " + rig.name); return; }
                bool same = (a.position - joint[Jn.LShoulder].position).sqrMagnitude < (b.position - joint[Jn.LShoulder].position).sqrMagnitude;
                L = same ? "L" : "R"; R = same ? "R" : "L";
            }
            var me = transform; me.localScale = Vector3.one; me.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
            foreach (var kv in rest) if (uma.TryGetValue(kv.Key, out var t)) t.localRotation = kv.Value;
            Face.Take(uma, rest, me.rotation);
            if (swell) { swell = false; UmaMuscles.Apply(uma, me.rotation, grown); }
            var back = Quaternion.Inverse(me.rotation);
            Quaternion Rest(Transform t) => back * t.rotation;
            Vector3 At(string n) => me.InverseTransformPoint(U(n).position);
            float soleL = At("LeftFoot").y, soleR = At("RightFoot").y;   // before the legs are fitted

            // Its size: hips to ankle and ankle to floor together as long as the rig's, so it steps, sits and stands the same.
            float len(Transform x, Transform y) => Vector3.Distance(x.position, y.position);
            float rigLeg = len(O("upperleg01." + L), O("lowerleg01." + L)) + len(O("lowerleg01." + L), O("foot." + L));
            float umaLeg = len(U("LeftUpLeg"), U("LeftLeg")) + len(U("LeftLeg"), U("LeftFoot"));
            float rigSpine = Vector3.Distance((O("upperleg01.L").position + O("upperleg01.R").position) / 2, O("spine01").position) + len(O("spine01"), O("neck01")) + len(O("neck01"), O("head"));
            float umaSpine = Vector3.Distance((U("LeftUpLeg").position + U("RightUpLeg").position) / 2, U("Spine1").position) + len(U("Spine1"), U("Neck")) + len(U("Neck"), U("Head"));
            Scale = (rigLeg + rigSpine) / (umaLeg + umaSpine);
            // Its legs are a touch longer against its back than the rig's, which would leave its knees bent stood up: both bones to the rig's length.
            float fit = rigLeg / Mathf.Max(0.1f, umaLeg * Scale); foreach (var n in new[] { "LeftLeg", "LeftFoot", "RightLeg", "RightFoot" }) { var t = U(n); if (t != null) t.localPosition *= Mathf.Clamp(fit, 0.92f, 1.08f); } LegFit = fit;
            ankleL = new Vector3(0, soleL * Scale, 0); ankleR = new Vector3(0, soleR * Scale, 0);

            limbs.Clear();
            void Add(int j, string from, string bone, string next, float share = 1)
            {
                var o = O(from); var u = U(bone); if (o == null || u == null) return;
                var l = new Limb { joint = j, from = o, bone = u, rest = Rest(u) };
                l.toDown = next != null ? Quaternion.FromToRotation((At(next) - At(bone)).normalized, Vector3.down) : Quaternion.identity;
                // What the rig keeps between a joint and its bone (its own arms were made half out).
                l.fix = share < 1 ? Quaternion.identity : Quaternion.Inverse(joint[j].rotation) * o.rotation;
                limbs.Add(l);
            }
            // Parents before children.
            Add(Jn.Hips, "root", "Hips", null);
            Add(Jn.Spine, "spine03", "LowerBack", null, 0.5f); Add(Jn.Spine, "spine02", "Spine", null, 0.5f); Add(Jn.Spine, "spine01", "Spine1", null);
            Add(Jn.Head, "neck01", "Neck", null, 0.5f); Add(Jn.Head, "head", "Head", null);
            Add(Jn.LShoulder, "upperarm01." + L, "LeftArm", "LeftForeArm"); Add(Jn.LElbow, "lowerarm01." + L, "LeftForeArm", "LeftHand");
            Add(Jn.RShoulder, "upperarm01." + R, "RightArm", "RightForeArm"); Add(Jn.RElbow, "lowerarm01." + R, "RightForeArm", "RightHand");
            Add(Jn.LHip, "upperleg01." + L, "LeftUpLeg", "LeftLeg"); Add(Jn.LKnee, "lowerleg01." + L, "LeftLeg", "LeftFoot"); Add(Jn.LFoot, "foot." + L, "LeftFoot", null);
            Add(Jn.RHip, "upperleg01." + R, "RightUpLeg", "RightLeg"); Add(Jn.RKnee, "lowerleg01." + R, "RightLeg", "RightFoot"); Add(Jn.RFoot, "foot." + R, "RightFoot", null);
            armAtL = U("LeftArm").localPosition; armAtR = U("RightArm").localPosition;
            wristRestL = O("wrist." + L).localRotation; wristRestR = O("wrist." + R).localRotation;

            fingers.Clear();
            foreach (var left in new[] { true, false })
            {
                string side = left ? "Left" : "Right";
                for (int f = 1; f <= 5; f++) for (int k = 1; k <= 3; k++)
                {
                    var t = U($"{side}HandFinger0{f}_0{k}"); if (t == null) continue;
                    var tip = k < 3 ? U($"{side}HandFinger0{f}_0{k + 1}") : null; var was = k == 3 ? U($"{side}HandFinger0{f}_02") : null;
                    var d = tip != null ? tip.position - t.position : was != null ? t.position - was.position : Vector3.zero; if (d.sqrMagnitude < 1e-8f) continue;
                    fingers.Add(new Finger { bone = t, local = t.localRotation, axis = Quaternion.Inverse(t.rotation) * Vector3.Cross(d.normalized, -me.up).normalized, left = left, open = 0, shut = 0 });
                }
                // Which chain is the thumb: the one that starts nearest the wrist, off to the side.
                Transform hand = U(side + "Hand"); int thumb = 0; float near = 9;
                for (int f = 1; f <= 5; f++) { var t = U($"{side}HandFinger0{f}_01"); if (t == null) continue; float q = Vector3.Distance(t.position, hand.position); if (q < near) { near = q; thumb = f; } }
                foreach (var g in fingers)
                {
                    if (g.left != left) continue; int f = g.bone.name[g.bone.name.Length - 4] - '0', k = g.bone.name[g.bone.name.Length - 1] - '0';
                    if (f == thumb) { g.open = k == 1 ? 4 : 12; g.shut = k == 1 ? 18 : 42; }
                    else { g.open = k == 1 ? 16 : k == 2 ? 24 : 14; g.shut = k == 1 ? 74 : k == 2 ? 92 : 58; }
                }
            }
            me.localScale = Vector3.one * Scale;
            measured = true; Ready = true;
            if (!hiding) Hide(true);
        }

        // ------------------------------------------------------------ every frame
        void LateUpdate()
        {
            if (!measured || rig == null) return;
            if (!rig.gameObject.activeInHierarchy) return;
            var me = transform; me.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
            // The clavicles take a little of the arm, so a raised arm lifts its shoulder.
            foreach (var l in limbs)
            {
                if (l.bone.name == "LeftArm" || l.bone.name == "RightArm") Clavicle(l);
                l.bone.rotation = l.from.rotation * Quaternion.Inverse(l.fix) * l.toDown * l.rest;
                if (l.bone.name == "Hips")
                {
                    // Hip joints on the rig's hip joints.
                    var want = (O("upperleg01.L").position + O("upperleg01.R").position) / 2;
                    l.bone.position += want - (U("LeftUpLeg").position + U("RightUpLeg").position) / 2;
                }
            }
            Leg("Left", "." + L, ankleL.y); Leg("Right", "." + R, ankleR.y);
            Arm("Left", "." + L, wristRestL); Arm("Right", "." + R, wristRestR);
            Fingers();
            var foe = rig.fighter != null ? rig.fighter.target : null; Face.held = rig.fighter != null && rig.fighter.IsKO ? 1 : 0;
            Face.Tick(Time.deltaTime, foe != null && !foe.IsKO ? GameData.ToUnity(foe.pos) + Vector3.up * (rig.transform.position.y + 1.6f) : (Vector3?)null);
        }

        void Clavicle(Limb l)
        {
            bool left = l.bone.name[0] == 'L'; var c = U(left ? "LeftShoulder" : "RightShoulder"); if (c == null || !rest.TryGetValue(c.name, out var local)) return;
            c.localRotation = local;
            var chest = O("spine01").rotation;
            var arm = Quaternion.Inverse(chest) * (l.from.rotation * Quaternion.Inverse(l.fix) * Vector3.down);
            var side = left ? Vector3.left : Vector3.right;
            var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(side, arm), 0.13f);
            c.rotation = chest * turn * Quaternion.Inverse(chest) * c.rotation;
        }

        void Leg(string side, string rs, float ankle)
        {
            Transform hip = U(side + "UpLeg"), knee = U(side + "Leg"), foot = U(side + "Foot"), of = O("foot" + rs);
            var keep = foot.rotation;
            // Its ankle may stand a little higher or lower off its sole than the rig's: along the foot's own up.
            float rigAnkle = (float)rig.Metrics.ankleH * rig.transform.lossyScale.y;
            var up = of.rotation * Quaternion.Inverse(FixOf(side + "Foot")) * Vector3.up;
            // The knee bends the way the rig's does from its own hip (these hips are narrower), with a lean to the toes when the leg's all but straight.
            var toes = Vector3.ProjectOnPlane(of.rotation * Quaternion.Inverse(FixOf(side + "Foot")) * Vector3.forward, Vector3.up).normalized;
            Reach(hip, knee, foot, of.position + up * (ankle - rigAnkle), hip.position + Bend(O("upperleg01" + rs).position, O("lowerleg01" + rs).position, of.position) + toes * 0.035f, 0.998f);
            foot.rotation = keep;
        }

        void Arm(string side, string rs, Quaternion wristRest)
        {
            Transform up = U(side + "Arm"), el = U(side + "ForeArm"), hand = U(side + "Hand"), ow = O("wrist" + rs);
            // Its shoulders are narrower than the rig's: at full stretch the shoulder goes with the hand, as yours does.
            up.localPosition = side == "Left" ? armAtL : armAtR;
            var line = ow.position - up.position; float over = line.magnitude - (Vector3.Distance(up.position, el.position) + Vector3.Distance(el.position, hand.position)) * 0.985f;
            if (over > 0) up.position += line.normalized * Mathf.Min(over, 0.06f);
            Reach(up, el, hand, ow.position, up.position + Bend(O("upperarm01" + rs).position, O("lowerarm01" + rs).position, ow.position), 0.997f);
            // Whatever has turned the rig's wrist (a lead, a weight) turns this one.
            hand.localRotation = rest.TryGetValue(hand.name, out var q) ? q : hand.localRotation;
            var straight = ow.parent.rotation * wristRest;
            hand.rotation = ow.rotation * Quaternion.Inverse(straight) * hand.rotation;
        }

        /// <summary>How far, and which way, the middle joint stands off the line from end to end.</summary>
        static Vector3 Bend(Vector3 a, Vector3 b, Vector3 c) => Vector3.ProjectOnPlane(b - a, (c - a).normalized);

        Quaternion FixOf(string bone) { foreach (var l in limbs) if (l.bone.name == bone) return l.fix; return Quaternion.identity; }

        /// <summary>Two bones to a point, bending the way the rig's knee or elbow does. Never quite straight.</summary>
        static void Reach(Transform a, Transform b, Transform c, Vector3 to, Vector3 bend, float most)
        {
            float ab = Vector3.Distance(a.position, b.position), bc = Vector3.Distance(b.position, c.position);
            var line = to - a.position; float d = Mathf.Clamp(line.magnitude, Mathf.Abs(ab - bc) + 0.01f, (ab + bc) * most);
            var dir = line.normalized;
            var pole = Vector3.ProjectOnPlane(bend - a.position, dir); if (pole.sqrMagnitude < 1e-6f) pole = Vector3.ProjectOnPlane(b.position - a.position, dir); if (pole.sqrMagnitude < 1e-9f) return;
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2 * ab * d), -1, 1);
            var mid = a.position + dir * (ab * cos) + pole.normalized * (ab * Mathf.Sqrt(1 - cos * cos));
            a.rotation = Quaternion.FromToRotation(b.position - a.position, mid - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + dir * d - b.position) * b.rotation;
        }

        void Fingers()
        {
            var f = rig.fighter; bool fight = f != null && (f.IsAttacking || f.IsBlocking || f.IsReeling || f.SquaredUp);
            float dt = Time.deltaTime, k = 1 - Mathf.Exp(-9 * dt);
            shutL = Mathf.Lerp(shutL, gripL >= 0 ? gripL : fight ? 1 : 0, k); shutR = Mathf.Lerp(shutR, gripR >= 0 ? gripR : fight ? 1 : 0, k);
            foreach (var g in fingers) { float s = g.left ? shutL : shutR; g.bone.localRotation = g.local * Quaternion.AngleAxis(Mathf.Lerp(g.open, g.shut, s), g.axis); }
        }
    }
}
