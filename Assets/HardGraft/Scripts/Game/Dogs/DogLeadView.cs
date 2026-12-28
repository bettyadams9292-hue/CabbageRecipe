using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// The lead you see: the simulated strap (<see cref="DogLead"/>) drawn as webbing from your left hand to the ring on
    /// the dog's collar or harness, with a hand loop at one end and a metal clip at the other. Your arm holds it, and is
    /// drawn out toward the dog when it pulls. Runs after everyone's been posed.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed partial class DogLeadView : MonoBehaviour
    {
        const int SMOOTH = 3, SIDES = 12, LOOP = 22;
        const float HALF_W = 0.0095f, HALF_T = 0.0022f;

        // Across the strap: flat faces, rounded edges. (x and y, of half its width and half its thickness.)
        static readonly Vector2[] Section = { new Vector2(-1, -.35f), new Vector2(-1, .35f), new Vector2(-.95f, .82f), new Vector2(-.86f, 1), new Vector2(.86f, 1), new Vector2(.95f, .82f), new Vector2(1, .35f), new Vector2(1, -.35f), new Vector2(.95f, -.82f), new Vector2(.86f, -1), new Vector2(-.86f, -1), new Vector2(-.95f, -.82f) };
        /// <summary>From the ring to where the strap goes through the clip.</summary>
        const float CLIP = 0.050f;

        public DogLead lead;
        DogView dog;
        HumanRigView you; public HumanRigView You => you;
        Transform upper, lower, wrist, grip, eye;
        LeadHand fist;
        readonly Transform[] knees = new Transform[2], ankles = new Transform[2], hips = new Transform[2];
        Mesh mesh, loopMesh;
        Vector3[] verts, normals; Vector2[] uvs;
        Transform clip, loop;
        float hold;
        /// <summary>You've a hand free for it (not squared up, not using something).</summary>
        public System.Func<bool> handFree = () => true;

        public static DogLeadView Create(DogView dog, HumanRigView you, float length, Color colour)
        {
            var v = new GameObject("Dog lead").AddComponent<DogLeadView>();
            v.dog = dog; v.you = you;
            v.lead = new DogLead(length);
            v.Build(colour); you.posed += v.Seen;
            return v;
        }

        static V3 S(Vector3 v) => new V3(v.x, v.y, v.z);
        static Vector3 U(V3 v) => new Vector3(v.x, v.y, v.z);

        void Build(Color colour)
        {
            // Your left arm and legs, whichever side the body calls them.
            var all = you.GetComponentsInChildren<Transform>(true);
            Transform Find(string n, bool left)
            {
                foreach (var s in new[] { ".L", ".R" })
                    foreach (var t in all)
                        if (t.name == n + s && you.transform.InverseTransformPoint(t.position).x < 0 == left) return t;
                return null;
            }
            upper = Find("upperarm01", true); lower = Find("lowerarm01", true); wrist = Find("wrist", true); grip = Find("finger3-1", true);
            for (int i = 0; i < 2; i++) { hips[i] = Find("upperleg01", i == 0); knees[i] = Find("lowerleg01", i == 0); ankles[i] = Find("foot", i == 0); }

            foreach (var s in new[] { ".L", ".R" }) if (wrist != null && wrist.name.EndsWith(s)) fist = new LeadHand(you.transform, lower, wrist, s);
            if (fist != null && !fist.Ready) fist = null;
            inHand = fist != null ? fist.path.Length - 1 : 0;
            int rings = inHand + (lead.points.Length - 1) * SMOOTH + 1; run = new Vector3[rings]; ups = new Vector3[rings]; thick = new float[rings];
            verts = new Vector3[rings * SIDES]; normals = new Vector3[verts.Length]; uvs = new Vector2[verts.Length];
            mesh = Tube(gameObject, rings, colour);
            var lg = new GameObject("Loop"); loop = lg.transform; loop.SetParent(transform, false);
            loopMesh = Tube(lg, LOOP + 1, colour);
            var lv = new Vector3[(LOOP + 1) * SIDES]; var ln = new Vector3[lv.Length];
            var pts = new Vector3[LOOP + 1];
            // The hand loop: a long teardrop of the same webbing.
            for (int i = 0; i <= LOOP; i++) { float a = i / (float)LOOP * Mathf.PI * 2; pts[i] = new Vector3(Mathf.Sin(a) * 0.060f * Mathf.Pow(Mathf.Max(0, Mathf.Sin(a / 2)), 0.7f), 0, -(1 - Mathf.Cos(a)) * 0.056f); }
            var lu = new Vector2[lv.Length];
            Sweep(pts, Vector3.up, lv, ln, lu, true);
            loopMesh.vertices = lv; loopMesh.uv = lu; loopMesh.normals = ln; loopMesh.RecalculateTangents(); loopMesh.RecalculateBounds();

            if (fist != null) Folds(colour);
            var c = new GameObject("Clip"); clip = c.transform; clip.SetParent(transform, false);
            if (snap == null) (snap, swivel) = Snap();
            c.AddComponent<MeshFilter>().sharedMesh = snap; c.AddComponent<MeshRenderer>().sharedMaterial = DogView.Metal;
            var e = new GameObject("Swivel"); eye = e.transform; eye.SetParent(transform, false);
            e.AddComponent<MeshFilter>().sharedMesh = swivel; e.AddComponent<MeshRenderer>().sharedMaterial = DogView.Metal;
        }

        static Mesh Tube(GameObject go, int rings, Color colour)
        {
            var m = new Mesh { name = "lead" }; m.MarkDynamic();
            m.vertices = new Vector3[rings * SIDES];
            var tris = new List<int>();
            for (int r = 0; r < rings - 1; r++)
                for (int s = 0; s < SIDES; s++)
                {
                    int a = r * SIDES + s, b = r * SIDES + (s + 1) % SIDES, c = a + SIDES, d = b + SIDES;
                    tris.AddRange(new[] { a, b, c, b, d, c });
                }
            m.SetTriangles(tris, 0);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = DogView.Strap(colour);
            return m;
        }

        /// <summary>A flat strap along the points, its face turned as little as it can be from one to the next.</summary>
        internal static void Sweep(Vector3[] p, Vector3 face, Vector3[] v, Vector3[] n, Vector2[] uv, bool fixedFace = false, Vector3[] ups = null, int told = 0, float[] thick = null, Vector4[] tan = null)
        {
            if (outward == null) { outward = new Vector2[SIDES]; for (int s = 0; s < SIDES; s++) { var e = Section[(s + 1) % SIDES] - Section[(s + SIDES - 1) % SIDES]; outward[s] = new Vector2(-e.y * HALF_T, e.x * HALF_W).normalized; } }
            var t0 = (p[1] - p[0]).normalized;
            var up = Vector3.ProjectOnPlane(face, t0).normalized;
            if (up == Vector3.zero) up = Vector3.ProjectOnPlane(Vector3.forward, t0).normalized;
            float run = 0;
            for (int r = 0; r < p.Length; r++)
            {
                if (r > 0) run += Vector3.Distance(p[r], p[r - 1]);
                var t = (p[Mathf.Min(r + 1, p.Length - 1)] - p[Mathf.Max(0, r - 1)]).normalized;
                if (t == Vector3.zero) t = t0;
                if (r < told) up = ups[r];
                // Flattening it onto each new direction is turning it as little as it can, but for a sharp bend.
                else if (!fixedFace && Vector3.Dot(t0, t) < 0.97f) up = Quaternion.FromToRotation(t0, t) * up;
                up = Vector3.ProjectOnPlane(fixedFace ? face : up, t).normalized;
                t0 = t;
                var side = Vector3.Cross(t, up);
                float w = fixedFace ? HALF_T : HALF_W, h = (fixedFace ? HALF_W : HALF_T) * (thick != null ? thick[r] : 1);
                for (int s = 0; s < SIDES; s++)
                {
                    var c = Section[s]; var o = outward[s]; int i = r * SIDES + s;
                    // The hand loop's strap stands on edge.
                    float qx = fixedFace ? c.y : c.x, qy = fixedFace ? -c.x : c.y; if (fixedFace) o = new Vector2(o.y, -o.x);
                    qx *= w; qy *= h; var at = p[r];
                    v[i] = new Vector3(at.x + side.x * qx + up.x * qy, at.y + side.y * qx + up.y * qy, at.z + side.z * qx + up.z * qy);
                    n[i] = new Vector3(side.x * o.x + up.x * o.y, side.y * o.x + up.y * o.y, side.z * o.x + up.z * o.y);
                    uv[i] = new Vector2(run / 0.10f, c.x * 0.5f + 0.5f);
                    if (tan != null) tan[i] = new Vector4(t.x, t.y, t.z, c.y > 0 ? -1 : 1);
                }
            }
        }

        static Vector2[] outward; Vector4[] tans;
        int inHand;
        Vector3[] run, ups; float[] thick;
        /// <summary>Which way the strap lay as it reached the clip.</summary>
        Vector3 broad;
        public LeadHand Fist => you != null && you.Worn && worn != null ? worn : fist;
        LeadHand worn; Look.HandGrip wornFor; int side = -1;
        /// <summary>The strap as it's drawn, from the loop round your wrist to the clip; how many of those are in your hand.</summary>
        public Vector3[] Drawn => run;
        public int InHand => fist != null && gripped ? inHand : 0;
        bool gripped;

        Vector3 Palm => grip != null ? Vector3.Lerp(wrist.position, grip.position, 0.30f) : wrist != null ? wrist.position : you.transform.position + Vector3.up;
        /// <summary>For tests: how far the strap's end, as it's drawn, is from the hand that has it, metres.</summary>
        public float Slip => smooth == null || wrist == null ? 0 : Vector3.Distance(smooth[0], Hand);
        /// <summary>Where the strap leaves your hand: the side of it nearest the dog.</summary>
        public Vector3 Hand
        {
            get
            {
                if (fist != null) return Fist.Out;
                if (wrist == null || lower == null) return Palm;
                var arm = (wrist.position - lower.position).normalized; var side = Vector3.ProjectOnPlane(dog.Ring.position - Palm, arm);
                return Palm + side.normalized * 0.046f;
            }
        }

        void LateUpdate()
        {
            if (dog == null || you == null) { Destroy(gameObject); return; }
            clock.Restart(); float dt = Time.deltaTime;
            var ring = dog.Ring.position;
            hold = Mathf.MoveTowards(hold, lead.Held && handFree() ? 1 : 0, dt * 4);
            fist?.Rest();
            if (hold > 0 && wrist != null)
            {
                float w = Mathf.SmoothStep(0, 1, hold); Arm(ring, w);
                // The way the strap runs a hand's length on from your fist.
                if (fist != null) { side = fist.wrist.name.EndsWith(".L") ? 0 : 1; you.exact[side] = w; if (w > 0.4f) you.holding[side] = Look.GripShape.Strap; }
                fist?.Hold(w, (lead.Tension > 0.5f ? ring : U(lead.points[Mathf.Min(5, lead.points.Length - 1)])) - fist.wrist.position, lead.Tension, dt);
            }

            // The rest waits for the body over this one, so it's in the hand that's seen.
            if (!you.Worn) Strap();
        }
        void Seen()
        {
            if (this == null || you == null || dog == null || !isActiveAndEnabled) return;
            if (side < 0 && fist != null) side = fist.wrist.name.EndsWith(".L") ? 0 : 1;
            if (side >= 0 && hold > 0.3f && you.hands[side] != null && you.hands[side] != wornFor) { wornFor = you.hands[side]; worn = new LeadHand(wornFor, wornFor.wrist.root); if (!worn.Ready || fist == null || worn.path.Length != fist.path.Length) worn = null; }
            clock.Restart(); Strap();
        }

        void Strap()
        {
            float dt = Time.deltaTime; var ring = dog.Ring.position;
            // What it can't go through: your legs and the dog.
            lead.bodies.Clear();
            void Body(Transform a, Transform b, float r) { if (a != null && b != null) lead.bodies.Add(new DogLead.Capsule { a = S(a.position), b = S(b.position), r = r }); }
            if (legs == null) MeasureLegs();
            for (int i = 0; i + 1 < legs.Length; i++)
            {
                var (p, q) = (legs[i], legs[i + 1]); if (i % LEG == LEG - 1 || p.bone == null || q.bone == null) continue;
                lead.bodies.Add(new DogLead.Capsule { a = S(p.bone.TransformPoint(p.at)), b = S(q.bone.TransformPoint(q.at)), r = (p.r + q.r) / 2 });
            }
            foreach (var s in seat) if (s.bone != null) lead.bodies.Add(new DogLead.Capsule { a = S(s.bone.TransformPoint(s.a)), b = S(s.bone.TransformPoint(s.b)), r = s.r });
            float z = dog.Size;
            if (girth == null || Mathf.Abs(girthFor - z) > 0.03f) Measure(z);
            for (int i = 0; i + 1 < girth.Length; i++)
            {
                // From neck to rump, as thick as it is there.
                var (g, h) = (girth[i], girth[i + 1]);
                Vector3 a = g.bone.TransformPoint(g.at), b = h.bone.TransformPoint(h.at), c = g.bone.TransformPoint(g.low), d = h.bone.TransformPoint(h.low);
                float r = (Mathf.Min(g.r, h.r) + (g.r + h.r) / 2) / 2;
                lead.bodies.Add(new DogLead.Capsule { a = S(a), b = S(b), r = r }); lead.bodies.Add(new DogLead.Capsule { a = S(c), b = S(d), r = r });
                lead.bodies.Add(new DogLead.Capsule { a = S(b), b = S(d), r = h.r });
            }
            for (int i = 0; i < 2; i++) { var arm = dog.Fore(i); var elbow = arm.GetChild(0); Body(arm, elbow, 0.062f * z); }
            for (int i = 0; i < skull.Length; i++)
            {
                // Its head, from the back of its skull to its nose: brow above, jowls below.
                var g = skull[i]; Vector3 a = dog.Head.TransformPoint(g.at), c = dog.Head.TransformPoint(g.low);
                Body2(a, c, g.r);
                if (i + 1 == skull.Length) break;
                var h = skull[i + 1]; float r = (g.r + h.r) / 2;
                Body2(a, dog.Head.TransformPoint(h.at), r); Body2(c, dog.Head.TransformPoint(h.low), r);
            }
            for (int i = 0; i < 4; i += 2)
            {
                if (ears[i] == null || ears[i + 1] == null) continue;
                Vector3 a = ears[i].position, b = ears[i + 1].position; Body2(a, b, 0.030f * z); Body2(b, b + (b - a) * 0.6f, 0.020f * z);
            }
            void Body2(Vector3 a, Vector3 b, float r) => lead.bodies.Add(new DogLead.Capsule { a = S(a), b = S(b), r = r });
            float gy = you.transform.position.y, gd = dog.GroundY;
            Vector2 y2 = new Vector2(you.transform.position.x, you.transform.position.z), d2 = new Vector2(dog.transform.position.x, dog.transform.position.z);
            var line = d2 - y2; float len = Mathf.Max(0.01f, line.sqrMagnitude);
            if (you.fighter.pos.y > 0.01f) gy -= you.fighter.pos.y;
            lead.ground = (x, zz) => Mathf.Lerp(gy, gd, Vector2.Dot(new Vector2(x, zz) - y2, line) / len);
            double c1 = clock.Elapsed.TotalMilliseconds; if (dt > 0) lead.Step(dt, S(Hand), S(ring)); double c2 = clock.Elapsed.TotalMilliseconds;
            dog.strapWay = (U(lead.points[lead.points.Length - 4]) - ring).normalized;
            dog.pull = lead.Held ? (Hand - ring).normalized * lead.Tension : Vector3.zero;
            Draw();
            double c3 = clock.Elapsed.TotalMilliseconds; Took[0] += c1; Took[1] += c2 - c1; Took[2] += c3 - c2; Frames++;
        }
        static readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        /// <summary>Milliseconds spent on the hand and bodies, on the strap's physics, and on drawing it, and over how many frames. For tests.</summary>
        public static readonly double[] Took = new double[3]; public static int Frames;


        // Your legs, from the top of the thigh to the ankle: where the middle of each is, and how thick, trousers and all.
        const int LEG = 6; (Transform bone, Vector3 at, float r)[] legs;
        /// <summary>Your hips and backside, and the bottom of your jacket: a round across you at each height.</summary>
        readonly (Transform bone, Vector3 a, Vector3 b, float r)[] seat = new (Transform, Vector3, Vector3, float)[3]; static readonly float[] SEAT = { -0.08f, 0.01f, 0.13f };
        static readonly float[] DOWN = { 0.22f, 0.58f, 0.92f, 1.15f, 1.5f, 1.85f };
        void MeasureLegs()
        {
            legs = new (Transform, Vector3, float)[LEG * 2]; float h = Mathf.Max(0.5f, you.fighter.bodyHeight);
            var low = new Vector2[LEG * 2]; var high = new Vector2[LEG * 2]; var seen = new int[LEG * 2]; var frame = new (Vector3 at, Vector3 side, Vector3 fore)[LEG * 2]; Matrix4x4[] into = null;
            for (int k = 0; k < low.Length; k++) { low[k] = Vector2.positiveInfinity; high[k] = Vector2.negativeInfinity; }
            var sl = new[] { Vector2.positiveInfinity, Vector2.positiveInfinity, Vector2.positiveInfinity }; var sh = new[] { Vector2.negativeInfinity, Vector2.negativeInfinity, Vector2.negativeInfinity }; Transform trunk = null; Matrix4x4 trunkIn = default; Vector3 sMid = default, sRight = default, sUp = default, sFore = default;
            foreach (var skin in you.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || skin.sharedMesh == null) continue;
                var rig = skin.bones; var bind = skin.sharedMesh.bindposes; if (bind.Length != rig.Length) continue;
                int No(Transform t) => System.Array.IndexOf(rig, t); Vector3 At(int n) => bind[n].inverse.MultiplyPoint3x4(Vector3.zero);
                int[] hip = { No(hips[0]), No(hips[1]) }, knee = { No(knees[0]), No(knees[1]) }, foot = { No(ankles[0]), No(ankles[1]) };
                if (hip[0] < 0 || hip[1] < 0 || knee[0] < 0 || knee[1] < 0 || foot[0] < 0 || foot[1] < 0) continue;
                var mid = (At(hip[0]) + At(hip[1])) / 2; var here = new Matrix4x4[LEG * 2];
                for (int k = 0; k < frame.Length; k++)
                {
                    int i = k / LEG; float t = DOWN[k % LEG]; bool shin = t > 1; int b = shin ? knee[i] : hip[i];
                    Vector3 a = At(b), z = At(shin ? foot[i] : knee[i]), along = (z - a).normalized, side = Vector3.ProjectOnPlane(At(hip[i]) - mid, along).normalized;
                    frame[k] = (Vector3.Lerp(a, z, shin ? t - 1 : t), side, Vector3.Cross(along, side)); here[k] = bind[b];
                }
                into ??= here;
                sMid = mid; sRight = (At(hip[1]) - At(hip[0])).normalized; sUp = Vector3.ProjectOnPlane(mid - (At(foot[0]) + At(foot[1])) / 2, sRight).normalized; sFore = Vector3.Cross(sRight, sUp);
                if (trunk == null) for (var t = hips[0].parent; t != null && trunk == null; t = t.parent) if (No(t) >= 0) { trunk = t; trunkIn = bind[No(t)]; }
                foreach (var v in AtRest(skin, bind))
                {
                    for (int k = 0; k < 3; k++)
                    {
                        var d = v - sMid; float x = Vector3.Dot(d, sRight), y = Vector3.Dot(d, sFore); if (Mathf.Abs(Vector3.Dot(d, sUp) - SEAT[k] * h) > 0.03f * h || Mathf.Abs(x) > 0.26f * h || Mathf.Abs(y) > 0.3f * h) continue;
                        sl[k] = Vector2.Min(sl[k], new Vector2(x, y)); sh[k] = Vector2.Max(sh[k], new Vector2(x, y));
                    }
                    for (int k = 0; k < frame.Length; k++)
                    {
                        var f = frame[k]; var d = v - f.at; float x = Vector3.Dot(d, f.side), y = Vector3.Dot(d, f.fore), along = Vector3.Dot(d, Vector3.Cross(f.side, f.fore));
                        // Not the other leg's.
                        if (Mathf.Abs(along) > 0.03f * h || x * x + y * y > 0.025f * h * h || Vector3.Dot(v - mid, f.side) < 0) continue;
                        low[k] = Vector2.Min(low[k], new Vector2(x, y)); high[k] = Vector2.Max(high[k], new Vector2(x, y)); seen[k]++;
                    }
                }
            }
            for (int k = 0; k < 3; k++)
            {
                if (trunk == null || sh[k].x < sl[k].x) { seat[k] = default; continue; }
                float r = Mathf.Clamp((sh[k].y - sl[k].y) / 2, 0.08f * h, 0.2f * h), out2 = Mathf.Max(0.01f, (sh[k].x - sl[k].x) / 2 - r); var c = sMid + sUp * (SEAT[k] * h) + sRight * ((sh[k].x + sl[k].x) / 2) + sFore * ((sh[k].y + sl[k].y) / 2);
                seat[k] = (trunk, trunkIn.MultiplyPoint3x4(c - sRight * out2), trunkIn.MultiplyPoint3x4(c + sRight * out2), r);
            }
            for (int k = 0; k < legs.Length; k++)
            {
                int i = k / LEG; float t = DOWN[k % LEG]; bool shin = t > 1; var bone = shin ? knees[i] : hips[i]; var end = shin ? ankles[i] : knees[i]; if (bone == null || end == null) continue;
                if (into == null || seen[k] < 6) { legs[k] = (bone, bone.InverseTransformPoint(Vector3.Lerp(bone.position, end.position, shin ? t - 1 : t)), (shin ? 0.060f : 0.095f) * h); continue; }
                var c = (low[k] + high[k]) / 2; var wide = (high[k] - low[k]) / 2;
                legs[k] = (bone, into[k].MultiplyPoint3x4(frame[k].at + frame[k].side * c.x + frame[k].fore * c.y), Mathf.Clamp(Mathf.Max(wide.x, wide.y), 0.035f * h, 0.14f * h));
            }
        }
        /// <summary>How thick your legs were found to be, top to bottom, left then right. For tests.</summary>
        public string Legs => legs == null ? "" : string.Join(" ", System.Array.ConvertAll(legs, l => (l.r * 100).ToString("0.0"))) + ", hips " + (seat[0].r * 100).ToString("0.0") + " " + (seat[1].r * 100).ToString("0.0") + " " + (seat[2].r * 100).ToString("0.0");

        (Transform bone, Vector3 at, Vector3 low, float r)[] girth; float girthFor; readonly (Vector3 at, Vector3 low, float r)[] skull = new (Vector3, Vector3, float)[3];
        readonly Transform[] ears = new Transform[4];
        /// <summary>Its skin as modelled, in the mesh's own space. The points themselves can't be read in a build, so a copy is stood at rest and drawn off.</summary>
        static Vector3[] AtRest(SkinnedMeshRenderer skin, Matrix4x4[] bind)
        {
            var go = new GameObject("Rest"); var copy = go.AddComponent<SkinnedMeshRenderer>(); copy.enabled = false; copy.sharedMesh = skin.sharedMesh;
            var stood = new Transform[bind.Length];
            for (int i = 0; i < bind.Length; i++)
            {
                var t = stood[i] = new GameObject("b").transform; var w = bind[i].inverse; t.SetParent(go.transform, false);
                t.localPosition = w.GetColumn(3); t.localRotation = w.rotation; t.localScale = w.lossyScale;
            }
            copy.bones = stood; copy.rootBone = stood[0];
            for (int i = 0; i < skin.sharedMesh.blendShapeCount; i++) if (skin.sharedMesh.GetBlendShapeName(i).EndsWith("puppy")) copy.SetBlendShapeWeight(i, skin.GetBlendShapeWeight(i));
            var m = new Mesh(); copy.BakeMesh(m, true); var v = m.vertices; Destroy(m); Destroy(go); return v;
        }

        /// <summary>How thick this dog is at its head, neck, chest, ribs and rump, off its own skin as the model stands at rest: it may be turning, sniffing or lying down when the lead goes on.</summary>
        void Measure(float size)
        {
            girthFor = size;
            SkinnedMeshRenderer skin = null;
            foreach (var s in dog.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.name.EndsWith("LOD2")) skin = s;
            var bones = new[] { dog.Neck, dog.Chest, dog.Belly, dog.Pelvis };
            girth = new (Transform, Vector3, Vector3, float)[bones.Length];
            // Everything here is in the dog's own space: ahead is z, up is y, as big as it is now.
            Vector3[] v = null; var toDog = Matrix4x4.identity; Transform[] rig = null; Matrix4x4[] bind = null;
            if (skin != null)
            {
                toDog = Matrix4x4.Scale(Vector3.one * size) * dog.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                rig = skin.bones; bind = skin.sharedMesh.bindposes; v = AtRest(skin, bind);
                foreach (var t in rig) for (int i = 0; i < 4; i++) if (t != null && t.name == new[] { "ear1_L", "ear2_L", "ear1_R", "ear2_R" }[i]) ears[i] = t;
                for (int i = 0; i < v.Length; i++) v[i] = toDog.MultiplyPoint3x4(v[i]);
            }
            Matrix4x4 Into(Transform bone) { int i = rig == null ? -1 : System.Array.IndexOf(rig, bone); return i < 0 ? bone.worldToLocalMatrix * dog.transform.localToWorldMatrix * Matrix4x4.Scale(Vector3.one / size) : bind[i] * toDog.inverse; }
            Vector3 At(Transform bone) => Into(bone).inverse.MultiplyPoint3x4(Vector3.zero);
            var inHead = Into(dog.Head); float headSize = dog.Head.localScale.x;
            // Its head in three slices, as deep and as wide as it is there; not its ears.
            var root = At(dog.Head); float nose = 0.16f * size;
            if (v != null) { nose = 0; foreach (var p in v) { var d = p - root; if (d.magnitude < 0.34f * size) nose = Mathf.Max(nose, d.z); } }
            for (int i = 0; i < skull.Length; i++)
            {
                float z = nose * (0.25f + 0.28f * i), lo = 0, hi = -1, wide = 0;
                if (v != null) foreach (var p in v)
                {
                    var d = p - root; if (Mathf.Abs(d.z - z) > 0.02f * size || Mathf.Abs(d.x) > 0.13f * size || d.y > 0.11f * size || d.y < -0.16f * size) continue;
                    lo = hi < lo ? d.y : Mathf.Min(lo, d.y); hi = Mathf.Max(hi, d.y); wide = Mathf.Max(wide, Mathf.Abs(d.x));
                }
                if (hi <= lo) { lo = -0.05f * size; hi = 0.03f * size; wide = 0.04f * size; }
                float r = Mathf.Min(wide, (hi - lo) / 2);
                skull[i] = (inHead.MultiplyPoint3x4(root + new Vector3(0, hi - r, z)), inHead.MultiplyPoint3x4(root + new Vector3(0, lo + r, z)), r * headSize);
            }
            for (int b = 0; b < bones.Length; b++)
            {
                var at = At(bones[b]); var along = ((b == 0 ? at : At(bones[b - 1])) - (b == 0 ? At(bones[1]) : at)).normalized; var into = Into(bones[b]);
                var low = Vector3.positiveInfinity; var high = Vector3.negativeInfinity; var side = Vector3.Cross(Vector3.up, along).normalized; var up = Vector3.Cross(along, side); int n = 0;
                if (v != null) foreach (var p in v)
                {
                    var d = p - at; float x = Vector3.Dot(d, side), y = Vector3.Dot(d, up);
                    if (Mathf.Abs(Vector3.Dot(d, along)) > 0.035f * size || Mathf.Abs(x) > 0.22f * size || y < -0.26f * size || y > 0.2f * size) continue;
                    var q = new Vector3(x, y, 0); low = Vector3.Min(low, q); high = Vector3.Max(high, q); n++;
                }
                if (n < 6) { girth[b] = (bones[b], Vector3.zero, Vector3.zero, 0.10f * size); continue; }
                // A round as wide as it is there up against its back, and another down at its brisket.
                float r = Mathf.Min((high.x - low.x) / 2, (high.y - low.y) / 2);
                var mid = at + side * ((low.x + high.x) / 2);
                girth[b] = (bones[b], into.MultiplyPoint3x4(mid + up * (high.y - r)), into.MultiplyPoint3x4(mid + up * (low.y + r)), r);
            }
        }

        /// <summary>Your arm: hand by your hip with the lead in it, drawn toward the dog as it pulls.</summary>
        void Arm(Vector3 ring, float w)
        {
            var body = you.transform;
            float h = you.fighter.bodyHeight;
            var rest = body.TransformPoint(new Vector3(-0.31f * h, 0.93f * h, 0.13f * h));
            var pull = (ring - rest);
            var goal = rest + pull.normalized * (0.04f + 0.24f * lead.Tension);
            goal = Vector3.Lerp(wrist.position, goal, w);
            // Two bones to the goal, elbow behind.
            var a = upper.position; float l1 = Vector3.Distance(a, lower.position), l2 = Vector3.Distance(lower.position, wrist.position);
            var to = goal - a; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.995f);
            var dir = to.normalized;
            var pole = Vector3.ProjectOnPlane(-body.forward - body.right * 0.35f, dir).normalized;
            float c = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1);
            var elbow = a + dir * (l1 * c) + pole * (l1 * Mathf.Sqrt(1 - c * c));
            upper.rotation = Quaternion.FromToRotation(lower.position - a, elbow - a) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(wrist.position - lower.position, a + dir * d - lower.position) * lower.rotation;
        }

        Vector3[] smooth;

        void Draw()
        {
            var p = lead.points;
            int rings = (p.Length - 1) * SMOOTH + 1;
            if (smooth == null) smooth = new Vector3[rings];
            for (int i = 0; i < rings; i++)
            {
                int k = Mathf.Min(i / SMOOTH, p.Length - 2); float t = (i - k * SMOOTH) / (float)SMOOTH;
                Vector3 a = U(p[Mathf.Max(0, k - 1)]), b = U(p[k]), c = U(p[k + 1]), d = U(p[Mathf.Min(p.Length - 1, k + 2)]);
                smooth[i] = 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Trim();
            // In your hand it's where the hand has it; dropped, that part's the loop on the floor.
            gripped = fist != null && lead.Held && hold > 0.5f; int told = 0;
            for (int i = 0; i < inHand; i++) { run[i] = gripped ? Fist.wrist.TransformPoint(Fist.path[i]) : smooth[0]; ups[i] = gripped ? Fist.wrist.TransformDirection(Fist.face[i]) : Vector3.up; thick[i] = gripped && i >= Fist.sewnFrom && i <= Fist.sewnTo ? 2 : 1; }
            for (int i = 0; i < rings; i++) { run[inHand + i] = smooth[i]; thick[inHand + i] = 1; }
            if (gripped) { told = inHand; run[inHand - 1] = Vector3.Lerp(run[inHand - 2], run[inHand], 0.5f); }
            // Its end's turned back through the clip's eye and sewn down.
            float back2 = 0; for (int i = run.Length - 1; i > inHand + 1 && back2 < 0.036f; i--) { thick[i] = back2 < 0.004f ? 2.5f : 2; back2 += Vector3.Distance(run[i], run[i - 1]); }
            Fold(Time.deltaTime);
            if (tans == null || tans.Length != verts.Length) tans = new Vector4[verts.Length];
            Sweep(run, Vector3.up, verts, normals, uvs, false, ups, told, thick, tans);
            mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTangents(tans); mesh.RecalculateBounds();
            // Dropped, the loop's lying where it fell.
            loop.gameObject.SetActive(!gripped);
            if (!gripped)
            {
                var way = (smooth[1] - smooth[0]).normalized; if (way == Vector3.zero) way = Vector3.down;
                loop.SetPositionAndRotation(smooth[0], Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.9f ? you.transform.forward : Vector3.up));
            }
            // The hook goes round the ring's bow, so it lies square to it; above its swivel the eye lies as the strap does.
            var end = smooth[rings - 1]; var up = (end - ringAt).normalized; if (up == Vector3.zero) return;
            var wire = Vector3.ProjectOnPlane(dog.RingBar, up); if (wire.sqrMagnitude < 0.02f) wire = Vector3.ProjectOnPlane(clip.forward, up); if (Vector3.Dot(wire, clip.forward) < 0) wire = -wire;
            clip.SetPositionAndRotation(ringAt, Quaternion.LookRotation(wire.normalized, up));
            int q0 = (run.Length - 1) * SIDES; broad = Vector3.ProjectOnPlane(verts[q0] - verts[q0 + SIDES / 2], up).normalized;
            if (broad != Vector3.zero) eye.SetPositionAndRotation(ringAt, Quaternion.LookRotation(Vector3.Cross(broad, up), up));
        }

        Vector3 ringAt;
        /// <summary>The strap stops at the clip's eye; the clip does the rest of the way to the ring.</summary>
        void Trim()
        {
            int last = smooth.Length - 1; ringAt = smooth[last]; float left = CLIP; int i = last;
            while (i > 1 && Vector3.Distance(smooth[i], smooth[i - 1]) < left) { left -= Vector3.Distance(smooth[i], smooth[i - 1]); i--; }
            var at = Vector3.MoveTowards(smooth[i], smooth[i - 1], left);
            // The rings past that close up into its last short piece.
            for (int k = i; k <= last; k++) smooth[k] = Vector3.Lerp(smooth[i - 1], at, (k - i + 1f) / (last - i + 1f));
        }

        /// <summary>A trigger clip: the eye the strap goes through, a swivelling barrel, the hook, and the bolt with its thumb stud.</summary>
        static (Mesh, Mesh) Snap()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            void Bar(Vector3[] p, System.Func<float, float> r, bool closed)
            {
                const int m = 10; int from = v.Count, n = p.Length; var up = Vector3.forward;
                for (int i = 0; i < n; i++)
                {
                    var d = closed ? p[(i + 1) % n] - p[(i + n - 1) % n] : p[Mathf.Min(n - 1, i + 1)] - p[Mathf.Max(0, i - 1)];
                    d.Normalize(); up = Vector3.ProjectOnPlane(up, d).normalized; var s = Vector3.Cross(d, up); float q = r(i / (n - 1f));
                    for (int j = 0; j < m; j++) { float a = j * Mathf.PI * 2 / m; v.Add(p[i] + (up * Mathf.Cos(a) + s * Mathf.Sin(a)) * q); }
                }
                for (int i = 0; i < (closed ? n : n - 1); i++) for (int j = 0; j < m; j++)
                {
                    int a = from + i * m + j, b = from + i * m + (j + 1) % m, k = (i + 1) % n, c = from + k * m + j, e = from + k * m + (j + 1) % m;
                    t.AddRange(new[] { a, b, c, b, e, c });
                }
                if (!closed) for (int j = 1; j < m - 1; j++) { t.AddRange(new[] { from, from + j + 1, from + j }); int z = from + (n - 1) * m; t.AddRange(new[] { z, z + j, z + j + 1 }); }
            }
            Vector3[] Pts(int n, System.Func<float, Vector3> f) { var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = f(i / (n - 1f)); return p; }
            // The eye: a flat-sided loop as wide as the strap.
            var eye = new Vector3[20]; for (int i = 0; i < 20; i++) { float a = i * Mathf.PI * 2 / 20; float c = Mathf.Cos(a), s = Mathf.Sin(a); eye[i] = new Vector3(0.0120f * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.6f), 0.0455f + 0.0055f * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.7f), 0); }
            Bar(eye, _ => 0.0017f, true);
            Bar(Pts(5, u => new Vector3(0, Mathf.Lerp(0.0402f, 0.0352f, u), 0)), u => u < 0.3f ? 0.0030f : 0.0050f, false);
            var top = Made("clip eye");
            Bar(Pts(16, u => new Vector3(0, Mathf.Lerp(0.0362f, 0.0170f, u), 0)), u => u < 0.14f ? 0.0032f : u < 0.24f ? 0.0052f : u < 0.32f ? 0.0036f : u < 0.42f ? 0.0050f : 0.0046f, false);
            // The hook, round under the ring and back up; the bolt that shuts it.
            Bar(Pts(20, u => { float a = Mathf.Lerp(80, 395, u) * Mathf.Deg2Rad; return new Vector3(0.0088f * Mathf.Cos(a), 0.0062f + 0.0115f * Mathf.Sin(a), 0); }), u => Mathf.Lerp(0.0032f, 0.0020f, u), false);
            Bar(Pts(4, u => new Vector3(Mathf.Lerp(0.0030f, 0.0076f, u), Mathf.Lerp(0.0185f, 0.0125f, u), 0)), _ => 0.0017f, false);
            Bar(Pts(5, u => new Vector3(Mathf.Lerp(0.0030f, 0.0092f, u), 0.0255f, 0)), u => u < 0.6f ? 0.0014f : 0.0026f, false);
            return (Made("trigger clip"), top);
            Mesh Made(string called) {
            var mesh = new Mesh { name = called }; mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            var uv = new Vector2[v.Count]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(v[i].x + v[i].z, v[i].y) * 12; mesh.uv = uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); v.Clear(); t.Clear(); return mesh; }
        }
        static Mesh snap, swivel;

        void OnDestroy() { if (dog != null) dog.pull = dog.strapWay = Vector3.zero; if (you != null) { fist?.Rest(); you.posed -= Seen; } if (mesh != null) Destroy(mesh); if (loopMesh != null) Destroy(loopMesh); if (foldMesh != null) Destroy(foldMesh); }
    }
}
