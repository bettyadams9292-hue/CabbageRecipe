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
    public sealed class DogLeadView : MonoBehaviour
    {
        const int SMOOTH = 3, SIDES = 6, LOOP = 14;
        const float HALF_W = 0.0095f, HALF_T = 0.0022f;

        public DogLead lead;
        DogView dog;
        HumanRigView you;
        Transform upper, lower, wrist, grip;
        readonly Transform[] knees = new Transform[2], ankles = new Transform[2], hips = new Transform[2];
        Mesh mesh, loopMesh;
        Vector3[] verts, normals;
        Transform clip, loop;
        float hold;
        /// <summary>You've a hand free for it (not squared up, not using something).</summary>
        public System.Func<bool> handFree = () => true;

        public static DogLeadView Create(DogView dog, HumanRigView you, float length, Color colour)
        {
            var v = new GameObject("Dog lead").AddComponent<DogLeadView>();
            v.dog = dog; v.you = you;
            v.lead = new DogLead(length);
            v.Build(colour);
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

            int rings = (lead.points.Length - 1) * SMOOTH + 1;
            verts = new Vector3[rings * SIDES]; normals = new Vector3[verts.Length];
            mesh = Tube(gameObject, rings, colour);
            var lg = new GameObject("Loop"); loop = lg.transform; loop.SetParent(transform, false);
            loopMesh = Tube(lg, LOOP + 1, colour);
            var lv = new Vector3[(LOOP + 1) * SIDES]; var ln = new Vector3[lv.Length];
            var pts = new Vector3[LOOP + 1];
            // The hand loop: a long teardrop of the same webbing.
            for (int i = 0; i <= LOOP; i++) { float a = i / (float)LOOP * Mathf.PI * 2; pts[i] = new Vector3(Mathf.Sin(a) * 0.034f * Mathf.Sin(a / 2), 0, -(1 - Mathf.Cos(a)) * 0.065f); }
            Sweep(pts, Vector3.up, lv, ln, true);
            loopMesh.vertices = lv; loopMesh.normals = ln; loopMesh.RecalculateBounds();

            var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(c.GetComponent<Collider>());
            c.name = "Clip"; clip = c.transform; clip.SetParent(transform, false); clip.localScale = new Vector3(0.011f, 0.021f, 0.011f);
            c.GetComponent<Renderer>().sharedMaterial = DogView.Metal;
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
                    tris.AddRange(new[] { a, c, b, b, c, d });
                }
            m.SetTriangles(tris, 0);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = DogView.Strap(colour);
            return m;
        }

        /// <summary>A flat strap along the points, its face turned as little as it can be from one to the next.</summary>
        static void Sweep(Vector3[] p, Vector3 face, Vector3[] v, Vector3[] n, bool fixedFace = false)
        {
            var t0 = (p[1] - p[0]).normalized;
            var up = Vector3.ProjectOnPlane(face, t0).normalized;
            if (up == Vector3.zero) up = Vector3.ProjectOnPlane(Vector3.forward, t0).normalized;
            for (int r = 0; r < p.Length; r++)
            {
                var t = (p[Mathf.Min(r + 1, p.Length - 1)] - p[Mathf.Max(0, r - 1)]).normalized;
                if (t == Vector3.zero) t = t0;
                if (!fixedFace) up = Quaternion.FromToRotation(t0, t) * up;
                up = Vector3.ProjectOnPlane(fixedFace ? face : up, t).normalized;
                t0 = t;
                var side = Vector3.Cross(t, up);
                float w = fixedFace ? HALF_T : HALF_W, h = fixedFace ? HALF_W : HALF_T;
                for (int s = 0; s < SIDES; s++)
                {
                    float a = (s + 0.5f) / SIDES * Mathf.PI * 2, c = Mathf.Cos(a), q = Mathf.Sin(a);
                    v[r * SIDES + s] = p[r] + side * (c * w) + up * (q * h);
                    n[r * SIDES + s] = (side * (c * h) + up * (q * w)).normalized;
                }
            }
        }

        public Vector3 Hand => grip != null ? Vector3.Lerp(wrist.position, grip.position, 0.8f) : wrist != null ? wrist.position : you.transform.position + Vector3.up;

        void LateUpdate()
        {
            if (dog == null || you == null) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            var ring = dog.Ring.position;
            hold = Mathf.MoveTowards(hold, lead.Held && handFree() ? 1 : 0, dt * 4);
            if (hold > 0 && wrist != null) Arm(ring, Mathf.SmoothStep(0, 1, hold));

            // What it can't go through: your legs and the dog.
            lead.bodies.Clear();
            void Body(Transform a, Transform b, float r) { if (a != null && b != null) lead.bodies.Add(new DogLead.Capsule { a = S(a.position), b = S(b.position), r = r }); }
            for (int i = 0; i < 2; i++) { Body(hips[i], knees[i], 0.075f); Body(knees[i], ankles[i], 0.055f); }
            float z = dog.Size;
            Body(dog.Chest, dog.Pelvis, 0.115f * z);
            float gy = you.transform.position.y, gd = dog.GroundY;
            Vector2 y2 = new Vector2(you.transform.position.x, you.transform.position.z), d2 = new Vector2(dog.transform.position.x, dog.transform.position.z);
            var line = d2 - y2; float len = Mathf.Max(0.01f, line.sqrMagnitude);
            if (you.fighter.pos.y > 0.01f) gy -= you.fighter.pos.y;
            lead.ground = (x, zz) => Mathf.Lerp(gy, gd, Vector2.Dot(new Vector2(x, zz) - y2, line) / len);
            if (dt > 0) lead.Step(dt, S(Hand), S(ring));
            Draw();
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
            Sweep(smooth, Vector3.up, verts, normals);
            mesh.vertices = verts; mesh.normals = normals; mesh.RecalculateBounds();
            // The loop round your hand, or lying where it fell; the clip on the ring.
            var way = (smooth[1] - smooth[0]).normalized;
            if (way == Vector3.zero) way = Vector3.down;
            loop.SetPositionAndRotation(smooth[0], Quaternion.LookRotation(way, lead.Held ? (Mathf.Abs(way.y) > 0.9f ? you.transform.forward : Vector3.up) : Vector3.up));
            var end = smooth[rings - 1]; var back = (smooth[rings - 1 - SMOOTH] - end).normalized;
            clip.SetPositionAndRotation(end + back * 0.02f, Quaternion.FromToRotation(Vector3.up, back));
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); if (loopMesh != null) Destroy(loopMesh); }
    }
}
