using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Collections.Generic; using System.Globalization;
namespace HardGraft.People.Editor
{
internal sealed class PhysicsTrial
{
    sealed class Out { public System.Text.StringBuilder s = new System.Text.StringBuilder(); public void Log(string l) => s.AppendLine(l); }
    // Throwaway: one body out of plain rigidbodies and configurable joints, driven at real poses from the fight code. Nothing's saved.
    static readonly string[] N = { "pelvis", "chest", "head", "armL", "armR", "foreL", "foreR", "handL", "handR", "thighL", "thighR", "shinL", "shinR", "footL", "footR" };
    static readonly int[] UP = { -1, 0, 1, 1, 1, 3, 4, 5, 6, 0, 0, 9, 10, 11, 12 };
    static readonly float[] KG = { 13, 24, 5.5f, 2.2f, 2.2f, 1.4f, 1.4f, .6f, .6f, 8, 8, 3.6f, 3.6f, 1, 1 };
    sealed class Man { public Rigidbody[] b = new Rigidbody[15]; public ConfigurableJoint[] j = new ConfigurableJoint[15]; public Quaternion[] start = new Quaternion[15]; public Vector3[] tp = new Vector3[15]; public Quaternion[] tq = new Quaternion[15]; public float[] pin = new float[15]; public float muscle = 1; public Collider[] c = new Collider[15]; public float[][] s; public Vector3 at; public Quaternion face = Quaternion.identity; }
    static Vector3 V(float[] r, int i) => new Vector3(r[i * 3], r[i * 3 + 1], r[i * 3 + 2]);
    // where each piece is meant to be: its joint, and which way it points
    static void Aim(Man m, float[] r)
    {
        Vector3 P(int i) => m.at + m.face * V(r, 9 + i); for (int k = 0; k < 3; k++) { m.tp[k] = m.at + m.face * V(r, k); m.tq[k] = m.face * Quaternion.LookRotation(V(r, 3 + k * 2 + 1), V(r, 3 + k * 2)); }
        void Limb(int at, Vector3 a, Vector3 b) { var d = (b - a).normalized; var was = m.tq[at]; if (was.x == 0 && was.y == 0 && was.z == 0) was = Quaternion.FromToRotation(Vector3.down, d); m.tq[at] = Quaternion.FromToRotation(was * Vector3.down, d) * was; m.tq[at] = m.tq[at].normalized; m.tp[at] = a; }
        for (int k = 0; k < 2; k++) { Limb(3 + k, P(0 + k), P(2 + k)); Limb(5 + k, P(2 + k), P(4 + k)); Limb(7 + k, P(4 + k), P(6 + k)); Limb(9 + k, P(8 + k), P(10 + k)); Limb(11 + k, P(10 + k), P(12 + k)); Limb(13 + k, P(12 + k), P(14 + k)); }
    }
    static Man Make(UnityEngine.SceneManagement.Scene sc, float[][] s, Vector3 at, float yaw, PhysicsMaterial mat)
    {
        var m = new Man { s = s, at = at, face = Quaternion.Euler(0, yaw, 0) }; Aim(m, s[0]); var r = s[0]; float L(int a, int b) => (V(r, 9 + a) - V(r, 9 + b)).magnitude;
        float[] len = { 0, 0, 0, L(0, 2), L(1, 3), L(2, 4), L(3, 5), L(4, 6), L(5, 7), L(8, 10), L(9, 11), L(10, 12), L(11, 13), L(12, 14), L(13, 15) }; float[] rad = { .13f, .135f, .095f, .05f, .05f, .042f, .042f, .042f, .042f, .075f, .075f, .05f, .05f, .04f, .04f };
        for (int i = 0; i < 15; i++)
        {
            var o = new GameObject(N[i]); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(o, sc); o.transform.SetPositionAndRotation(m.tp[i], m.tq[i]); var b = o.AddComponent<Rigidbody>(); b.mass = KG[i]; b.maxAngularVelocity = 50; b.solverIterations = 10; b.solverVelocityIterations = 2; m.b[i] = b;
            var c = o.AddComponent<CapsuleCollider>(); c.material = mat; c.radius = rad[i]; if (i == 0) { c.direction = 0; c.height = .34f; c.center = new Vector3(0, .06f, 0); } else if (i == 1) { c.height = .46f; c.center = new Vector3(0, .2f, 0); } else if (i == 2) { c.height = .25f; c.center = new Vector3(0, .14f, .02f); } else { c.height = len[i] + rad[i]; c.center = new Vector3(0, -len[i] / 2, 0); } m.c[i] = c; m.pin[i] = 1;
        }
        for (int i = 1; i < 15; i++)
        {
            var j = m.b[i].gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = m.b[UP[i]]; j.axis = Vector3.right; j.secondaryAxis = Vector3.up; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Locked; j.rotationDriveMode = RotationDriveMode.Slerp; j.projectionMode = JointProjectionMode.PositionAndRotation; j.projectionDistance = .02f; j.projectionAngle = 180; m.j[i] = j; m.start[i] = Quaternion.Inverse(m.tq[UP[i]]) * m.tq[i];
        }
        for (int i = 0; i < 15; i++) for (int k = i + 1; k < 15; k++) Physics.IgnoreCollision(m.c[i], m.c[k]); return m;
    }
    static void Drive(Man m, int f, float dt)
    {
        Aim(m, m.s[f % m.s.Length]);
        for (int i = 0; i < 15; i++)
        {
            var b = m.b[i]; float w = m.pin[i]; if (w > 0) { b.AddForce(((m.tp[i] + m.tq[i] * b.centerOfMass - b.worldCenterOfMass) / dt - b.linearVelocity) * w, ForceMode.VelocityChange); var q = m.tq[i] * Quaternion.Inverse(b.rotation); q.ToAngleAxis(out float a, out var ax); if (a > 180) a -= 360; if (Mathf.Abs(a) > .01f) b.AddTorque((ax * (a * Mathf.Deg2Rad / dt) - b.angularVelocity) * w, ForceMode.VelocityChange); else b.AddTorque(-b.angularVelocity * w, ForceMode.VelocityChange); }
            b.useGravity = w < .9f; if (i == 0) continue; var j = m.j[i]; j.targetRotation = Quaternion.Inverse(Quaternion.Inverse(m.tq[UP[i]]) * m.tq[i]) * m.start[i]; float big = KG[i] > 3 ? 1 : .35f; j.slerpDrive = new JointDrive { positionSpring = 900 * big * m.muscle, positionDamper = 60 * big * Mathf.Max(.15f, m.muscle), maximumForce = 400 };
        }
    }
    static float Off(Man m, out string on) { float w = 0; on = ""; for (int i = 0; i < 15; i++) { float d = (m.tp[i] - m.b[i].position).magnitude; if (d > w) { w = d; on = N[i]; } } return w; }
    static float Apart(Man m) { float w = 0; for (int i = 1; i < 15; i++) { var j = m.j[i]; w = Mathf.Max(w, (j.transform.TransformPoint(j.anchor) - j.connectedBody.transform.TransformPoint(j.connectedAnchor)).magnitude); } return w; }
    static float Deep(Man a, Man b, out string what) { float w = 0; what = ""; for (int i = 0; i < 15; i++) for (int k = 0; k < 15; k++) if (Physics.ComputePenetration(a.c[i], a.b[i].position, a.b[i].rotation, b.c[k], b.b[k].position, b.b[k].rotation, out _, out float d) && d > w) { w = d; what = N[i] + " in " + N[k]; } return w; }
    [MenuItem("Hard Graft/Physics trial")] static void Run()
    {
        var r = new Out();
        if (EditorApplication.isPlaying) return;
        var set = new Dictionary<string, float[][]>(); List<float[]> cur = null; string name = null; foreach (var line in System.IO.File.ReadAllLines("Logs/physical-animation/stream.txt")) { if (line.StartsWith("# ")) { if (name != null) set[name] = cur.ToArray(); name = line.Split(' ')[1]; cur = new List<float[]>(); continue; } var p = line.Trim().Split(' '); var v = new float[p.Length]; for (int i = 0; i < v.Length; i++) v[i] = float.Parse(p[i], CultureInfo.InvariantCulture); cur.Add(v); }
        set[name] = cur.ToArray(); float dt = 1 / 60f; var made = new List<UnityEngine.SceneManagement.Scene>(); var mat = new PhysicsMaterial { dynamicFriction = .7f, staticFriction = .8f, bounciness = 0 };
        UnityEngine.SceneManagement.Scene New() { var s = EditorSceneManager.NewPreviewScene(); made.Add(s); var g = new GameObject("floor"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(g, s); var c = g.AddComponent<BoxCollider>(); c.size = new Vector3(200, 1, 200); c.center = new Vector3(0, -.5f, 0); c.material = mat; return s; }
        try
        {
            System.Func<double> now = () => Time.realtimeSinceStartupAsDouble;
            // 1. following our poses
            foreach (var n in new[] { "stance", "blows", "walk", "run" }) foreach (var w in new[] { 1f, .3f })
            {
                var s = New(); var ps = s.GetPhysicsScene(); if (n == "stance" && w == 1) r.Log("own physics scene: " + (ps.IsValid() && ps != Physics.defaultPhysicsScene)); var m = Make(s, set[n], Vector3.zero, 0, mat); for (int i = 0; i < 15; i++) m.pin[i] = w; float sum = 0, max = 0, apart = 0; int at = 0, c = 0; string on = "";
                for (int f = 0; f < set[n].Length; f++) { Drive(m, f, dt); ps.Simulate(dt); float d = Off(m, out var o); sum += d; c++; if (d > max) { max = d; at = f; on = o; } apart = Mathf.Max(apart, Apart(m)); }
                r.Log($"follow {n} pin {w}: worst piece each frame averages {sum / c * 100:0.0} cm, most {max * 100:0.0} cm ({on} frame {at}), joints apart {apart * 100:0.0} cm");
            }
            // 2. nothing holding it up but its muscles
            foreach (var mu in new[] { 1f, 3f }) { var s = New(); var ps = s.GetPhysicsScene(); var m = Make(s, set["stance"], Vector3.zero, 0, mat); for (int i = 0; i < 15; i++) m.pin[i] = 0; m.muscle = mu; int down = -1; for (int f = 0; f < 300; f++) { Drive(m, f, dt); ps.Simulate(dt); if (down < 0 && m.b[2].position.y < .9f) down = f; } r.Log($"muscles x{mu}, no pins: " + (down < 0 ? "stands 5 s" : $"head below 0.9 m after {down / 60f:0.0} s")); }
            // 3. a punch to the head and a push in the chest, upper body loosened then tightened again over half a second
            foreach (var hit in new[] { ("head punch", 2, 18f), ("chest push", 1, 90f), ("body blow", 1, 30f) })
            {
                var s = New(); var ps = s.GetPhysicsScene(); var m = Make(s, set["stance"], Vector3.zero, 0, mat); float max = 0, hip = 0, turn = 0; int back = -1;
                for (int f = 0; f < 120; f++)
                {
                    int t = f - 30; for (int i = 0; i < 15; i++) { bool leg = i >= 9; m.pin[i] = t < 0 ? 1 : Mathf.Lerp(leg ? .6f : i == 0 ? .15f : .03f, 1, (t - 6) / 30f); }
                    if (t == 0) m.b[hit.Item2].AddForceAtPosition(new Vector3(.25f, 0, -1).normalized * hit.Item3, m.b[hit.Item2].position + m.b[hit.Item2].rotation * new Vector3(0, hit.Item2 == 2 ? .1f : .25f, .1f), ForceMode.Impulse);
                    Drive(m, f, dt); ps.Simulate(dt); if (t < 0) continue; float d = (m.tp[hit.Item2] - m.b[hit.Item2].position).magnitude; if (hit.Item2 == 1) d = (m.b[2].position - m.tp[2]).magnitude; float a = Quaternion.Angle(m.b[hit.Item2].rotation, m.tq[hit.Item2]); max = Mathf.Max(max, d); hip = Mathf.Max(hip, (m.b[0].position - m.tp[0]).magnitude); turn = Mathf.Max(turn, a); if (d < .02f && a < 4 && t > 8 && back < 0) back = t;
                }
                r.Log($"{hit.Item1} {hit.Item3} Ns: head goes {max * 100:0} cm, that piece turns {turn:0} deg, hips {hip * 100:0} cm, back with the pose after {back / 60f:0.00} s");
            }
            // 4. knocked out
            { var s = New(); var ps = s.GetPhysicsScene(); var m = Make(s, set["stance"], Vector3.zero, 0, mat); for (int i = 0; i < 15; i++) m.pin[i] = 0; m.muscle = .05f; m.b[2].AddForce(new Vector3(.3f, 0, -1) * 25, ForceMode.Impulse); int rest = -1; string lowest = ""; float apart = 0, low = 9; for (int f = 0; f < 300; f++) { Drive(m, 0, dt); ps.Simulate(dt); apart = Mathf.Max(apart, Apart(m)); float v = 0; for (int i = 0; i < 15; i++) { v = Mathf.Max(v, m.b[i].linearVelocity.magnitude); if (f > 20 && m.c[i].bounds.min.y < low) { low = m.c[i].bounds.min.y; lowest = N[i] + " frame " + f; } } if (v < .1f && f > 30 && rest < 0) rest = f; } float hi = 0; for (int i = 0; i < 15; i++) hi = Mathf.Max(hi, m.b[i].position.y); r.Log($"knocked out: still after {rest / 60f:0.0} s, highest joint then {hi * 100:0} cm, deepest under the floor {-low * 100:0.0} cm ({lowest}), joints apart {apart * 100:0.0} cm"); }
            // 5. one walks into the other, who's stood
            { var s = New(); var ps = s.GetPhysicsScene(); var a = Make(s, set["walk"], Vector3.zero, 0, mat); var b = Make(s, set["stance"], new Vector3(0, 0, set["walk"][60][2]), 180, mat); foreach (var m in new[] { a, b }) for (int i = 0; i < 15; i++) m.pin[i] = i >= 9 ? .25f : .05f; float deep = 0, shift = 0; string wh = ""; for (int f = 0; f < 75; f++) { Drive(a, f, dt); Drive(b, f, dt); ps.Simulate(dt); float d = Deep(a, b, out var x); if (d > deep) { deep = d; wh = x; } shift = Mathf.Max(shift, (b.b[1].position - b.tp[1]).magnitude); } r.Log($"walks into him: deepest inside {deep * 100:0.0} cm ({wh}), his chest shoved {shift * 100:0} cm"); }
            // 6. a grip: hand jointed to the other's wrist, then hauled back
            foreach (bool goes in new[] { false, true }) { var s = New(); var ps = s.GetPhysicsScene(); var a = Make(s, set["stance"], Vector3.zero, 0, mat); var b = Make(s, set["stance"], new Vector3(0, 0, .95f), 180, mat); var from = b.b[0].position; var j = a.b[8].gameObject.AddComponent<ConfigurableJoint>(); j.connectedBody = b.b[7]; j.autoConfigureConnectedAnchor = false; j.anchor = new Vector3(0, -.06f, 0); j.connectedAnchor = Vector3.zero; j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Limited; var lim = new SoftJointLimit { limit = .01f }; j.linearLimit = lim; float gap = 0, moved = 0; for (int f = 0; f < 150; f++) { foreach (var m in new[] { a, b }) for (int i = 0; i < 15; i++) m.pin[i] = m == a ? (i == 8 || i == 6 ? .1f : .5f) : i >= 9 ? .2f : .04f; if (f > 40) a.at += new Vector3(0, 0, -.006f); if (goes) { var d = b.b[1].position - b.tp[1]; d.y = 0; b.at += d * .25f; } Drive(a, f, dt); Drive(b, f, dt); ps.Simulate(dt); if (f > 40) { gap = Mathf.Max(gap, (a.b[8].transform.TransformPoint(j.anchor) - b.b[7].position).magnitude); moved = (b.b[0].position - from).magnitude; } } r.Log($"grip hauled back 65 cm, his feet {(goes ? "go with it" : "stay put")}: hand leaves the wrist by at most {gap * 100:0.0} cm, his hips dragged {moved * 100:0} cm"); }
            // pushed hard: what he aims at goes with him, a stand-in for our footwork taking steps
            foreach (var ns in new[] { 90f, 180f, 300f }) { var s = New(); var ps = s.GetPhysicsScene(); var m = Make(s, set["stance"], Vector3.zero, 0, mat); float lean = 0; for (int f = 0; f < 150; f++) { for (int i = 0; i < 15; i++) m.pin[i] = f < 30 ? 1 : Mathf.Lerp(i >= 9 ? .2f : .04f, 1, (f - 45) / 60f); if (f == 30) m.b[1].AddForceAtPosition(new Vector3(0, 0, -ns), m.b[1].position + Vector3.up * .25f, ForceMode.Impulse); if (f >= 30) { var d = m.b[1].position - m.tp[1]; d.y = 0; m.at += d * .2f; } Drive(m, f, dt); ps.Simulate(dt); lean = Mathf.Max(lean, Vector3.Angle(Vector3.up, m.b[2].position - m.b[0].position)); } r.Log($"pushed {ns} Ns with somewhere to step: carried back {-m.at.z * 100:0} cm, leans {lean:0} deg, head at the end {m.b[2].position.y * 100:0} cm up"); }
            // a heap: everybody knocked out on top of each other
            { var s = New(); var ps = s.GetPhysicsScene(); var all = new List<Man>(); for (int i = 0; i < 12; i++) { var m = Make(s, set["stance"], new Vector3((i % 4) * .45f, 0, (i / 4) * .45f), i * 50, mat); for (int k = 0; k < 15; k++) m.pin[k] = 0; m.muscle = .05f; all.Add(m); } double tp = 0, worst = 0; float deep = 0; for (int f = 0; f < 180; f++) { foreach (var m in all) Drive(m, 0, dt); double t1 = now(); ps.Simulate(dt); double t2 = now() - t1; tp += t2; worst = System.Math.Max(worst, t2); } for (int i = 0; i < 12; i++) for (int k = i + 1; k < 12; k++) deep = Mathf.Max(deep, Deep(all[i], all[k], out _)); r.Log($"12 knocked out in a heap: physics {tp / 180 * 1000:0.00} ms a step, worst {worst * 1000:0.00} ms, deepest inside each other at the end {deep * 100:0.0} cm"); }
            // 7. what it costs
            foreach (var n in new[] { 1, 2, 4, 8, 16, 32 }) { var s = New(); var ps = s.GetPhysicsScene(); var all = new List<Man>(); for (int i = 0; i < n; i++) { var m = Make(s, set["blows"], new Vector3((i % 6) * 1.1f, 0, (i / 6) * 1.1f), i * 50, mat); for (int k = 0; k < 15; k++) m.pin[k] = k >= 9 ? .25f : .05f; all.Add(m); } double td = 0, tp = 0; for (int f = 0; f < 90; f++) { double t0 = now(); foreach (var m in all) Drive(m, f + 7, dt); double t1 = now(); ps.Simulate(dt); double t2 = now(); if (f >= 30) { td += t1 - t0; tp += t2 - t1; } } r.Log($"{n} bodies: physics {tp / 60 * 1000:0.00} ms a step, our drive {td / 60 * 1000:0.00} ms (editor)"); }
        }
        catch (System.Exception e) { r.Log(e.ToString()); }
        finally { System.IO.File.WriteAllText("Logs/physical-animation/trial.txt", r.s.ToString()); foreach (var s in made) EditorSceneManager.ClosePreviewScene(s); Object.DestroyImmediate(mat); }
    }
}
}
