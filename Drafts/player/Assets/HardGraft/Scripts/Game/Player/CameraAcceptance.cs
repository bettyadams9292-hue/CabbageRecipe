using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HardGraft.Game.Player
{
    /// <summary>
    /// Department 5's camera acceptance tests. The real CameraRig solves the camera in a small built course (walls on
    /// Default, bins, a lamp post and a parked car) far from the town, at 60 and 25 fps, while the player walks towards
    /// and away from the camera. Every frame:
    ///   - head and feet are in the picture (16:9, the rig's field of view),
    ///   - he is never taller than 70% of the picture,
    ///   - the camera is never within 1 m of the head, never inside a wall, and a wall never hides his head,
    ///   - in the open, walking towards the camera, it keeps its distance.
    /// Run from Hard Graft/Tests/Camera acceptance (edit mode).
    /// </summary>
    public static class CameraAcceptance
    {
        static readonly Vector3 Origin = new Vector3(6000, 300, 6000);
        const float Height = 1.8f, MaxFill = 0.7f;

        sealed class Course
        {
            public readonly List<GameObject> made = new List<GameObject>();
            public GameObject Box(string name, Vector3 centre, Vector3 size, bool cylinder = false)
            {
                var go = GameObject.CreatePrimitive(cylinder ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                go.name = "HG_CamTest_" + name;
                go.transform.position = Origin + centre;
                go.transform.localScale = cylinder ? new Vector3(size.x, size.y / 2, size.z) : size;
                if (cylinder) { UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); var cc = go.AddComponent<CapsuleCollider>(); cc.height = 2; cc.radius = 0.5f; }
                made.Add(go);
                return go;
            }
            public void Clear() { foreach (var g in made) if (g != null) UnityEngine.Object.DestroyImmediate(g); made.Clear(); }
        }

        sealed class Result { public int frames, offScreen, tooBig, tooClose, inWall, hidden; public float worstFill, nearest = 99, openMin = 99; }

        /// <summary>One walk: `feetAt(t)` (course-relative), camera yaw, for `seconds`.</summary>
        static Result Walk(Camera cam, float fps, float seconds, float camYaw, Func<float, Vector3> feetAt, bool open = false)
        {
            var go = new GameObject("HG_CamTest_Rig");
            var rig = go.AddComponent<CameraRig>();
            rig.yaw = camYaw;
            cam.fieldOfView = rig.fieldOfView;
            var r = new Result();
            float dt = 1f / fps;
            try
            {
                for (float t = 0; t < seconds; t += dt)
                {
                    var feet = Origin + feetAt(t);
                    rig.Solve(feet, dt);
                    if (t < 0.5f) continue;   // let the camera settle from its first pose
                    r.frames++;
                    cam.transform.SetPositionAndRotation(rig.CameraPosition, rig.CameraRotation);
                    var head = cam.WorldToViewportPoint(feet + Vector3.up * Height);
                    var foot = cam.WorldToViewportPoint(feet + Vector3.up * 0.05f);
                    bool In(Vector3 v) => v.z > 0 && v.x > 0.01f && v.x < 0.99f && v.y > 0.01f && v.y < 0.99f;
                    if (!In(head) || !In(foot)) r.offScreen++;
                    float fill = Mathf.Abs(head.y - foot.y);
                    r.worstFill = Mathf.Max(r.worstFill, fill);
                    if (fill > MaxFill) r.tooBig++;
                    var headPos = feet + Vector3.up * rig.height;
                    float d = Vector3.Distance(rig.CameraPosition, headPos);
                    r.nearest = Mathf.Min(r.nearest, d);
                    if (open) r.openMin = Mathf.Min(r.openMin, d);
                    if (d < CameraRig.MIN_HEAD - 0.01f) r.tooClose++;
                    foreach (var c in Physics.OverlapSphere(rig.CameraPosition, 0.08f, rig.solid, QueryTriggerInteraction.Ignore))
                        if (CameraRig.Counts(c)) { r.inWall++; break; }
                    var to = headPos - rig.CameraPosition;
                    foreach (var h in Physics.RaycastAll(rig.CameraPosition, to.normalized, to.magnitude, rig.solid, QueryTriggerInteraction.Ignore))
                        if (CameraRig.Counts(h.collider)) { r.hidden++; break; }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
            return r;
        }

        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            bool all = true;
            var course = new Course();
            var camGo = new GameObject("HG_CamTest_Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.aspect = 16f / 9f;
            try
            {
                // The course: a road running along z, the camera looking up it (+z) and the player walking back
                // towards it, past bins, a lamp post and a parked car on the right; a wall corner; and a 2.5 m alley.
                course.Box("Ground", new Vector3(0, -0.05f, 0), new Vector3(200, 0.1f, 200));
                for (int i = 0; i < 3; i++) course.Box("Bin" + i, new Vector3(0.9f, 0.55f, 2 + i * 0.7f), new Vector3(0.6f, 1.1f, 0.65f));
                course.Box("Lamp", new Vector3(0.75f, 3f, -2f), new Vector3(0.18f, 6f, 0.18f), true);
                course.Box("Car", new Vector3(2.1f, 0.75f, -7f), new Vector3(1.8f, 1.5f, 4.2f));
                // A wall corner: he walks down a building's side (on his left), then turns west round its corner along its back.
                course.Box("Building", new Vector3(-6.4f, 2.5f, -15f), new Vector3(10f, 5f, 8f));   // east face x -1.4, south face z -19
                // A narrow alley across the road further on: walls 2.5 m apart, running along x at z = 30.
                course.Box("AlleyN", new Vector3(10, 2.5f, 31.4f), new Vector3(24, 5, 0.3f));
                course.Box("AlleyS", new Vector3(10, 2.5f, 28.6f), new Vector3(24, 5, 0.3f));
                // A wall right behind someone standing with their back to it.
                course.Box("BackWall", new Vector3(-30, 2.5f, -1f), new Vector3(10, 5, 0.3f));
                // A small room with a ceiling (an interior): 3.2 × 3.2 m, 2.7 m high, its walls and ceiling solid.
                course.Box("RoomFloor", new Vector3(-60, -0.05f, 0), new Vector3(3.6f, 0.1f, 3.6f));
                course.Box("RoomCeil", new Vector3(-60, 2.75f, 0), new Vector3(3.6f, 0.1f, 3.6f));
                course.Box("RoomN", new Vector3(-60, 1.35f, 1.7f), new Vector3(3.6f, 2.7f, 0.2f));
                course.Box("RoomS", new Vector3(-60, 1.35f, -1.7f), new Vector3(3.6f, 2.7f, 0.2f));
                course.Box("RoomE", new Vector3(-58.3f, 1.35f, 0), new Vector3(0.2f, 2.7f, 3.6f));
                course.Box("RoomW", new Vector3(-61.7f, 1.35f, 0), new Vector3(0.2f, 2.7f, 3.6f));
                Physics.SyncTransforms();

                foreach (float fps in new[] { 60f, 25f })
                {
                    sb.AppendLine($"== {fps} fps");
                    void Check(string name, Result r, string extra = "", bool ok2 = true)
                    {
                        bool ok = r.offScreen == 0 && r.tooBig == 0 && r.tooClose == 0 && r.inWall == 0 && r.hidden == 0 && ok2;
                        all &= ok;
                        sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}: {r.frames} frames, off screen {r.offScreen}, over 70% {r.tooBig} (worst {r.worstFill * 100:0}%), nearer than 1 m {r.tooClose} (nearest {r.nearest:0.00} m), in a wall {r.inWall}, head hidden {r.hidden}{extra}");
                    }

                    // Open road, walking towards the camera (walk then sprint): it keeps its distance.
                    var open = Walk(cam, fps, 5, 0, t => new Vector3(-40, 0, 20 - (t < 2.5f ? 2.73f * t : 6.8f + 5.73f * (t - 2.5f))), true);
                    Check("open road, walk then run towards the camera", open, $", closest {open.openMin:0.00} m", open.openMin > 3.0f);
                    // Past the bins, the lamp post and the parked car, walking back towards the camera, then away.
                    Check("back past bins, lamp post, parked car", Walk(cam, fps, 6, 0, t => new Vector3(0, 0, 6 - 2.73f * t)));
                    // In a small room with a ceiling, walking from one wall to the other with the camera looking up the
                    // room, then standing with his back to the wall the camera wants to be in.
                    Check("small room with a ceiling, wall to wall", Walk(cam, fps, 4, 0, t => new Vector3(-60, 0, 1.2f - 0.6f * t)));
                    Check("small room, back to the wall behind the camera", Walk(cam, fps, 4, 0, t => new Vector3(-60, 0, -1.2f)));
                    Check("away past them again", Walk(cam, fps, 6, 0, t => new Vector3(0, 0, -10 + 2.73f * t)));
                    // Along the wall (left shoulder side would be in it) and round the corner.
                    Check("along a wall and round the corner", Walk(cam, fps, 6, 180, t =>
                        t < 3 ? new Vector3(-0.8f, 0, -12 - 2.73f * t) : new Vector3(-0.8f - 2.73f * (t - 3), 0, -20.2f)));
                    // Into the narrow alley, the camera looking along it, then across it (squeezed: it must lift).
                    Check("narrow alley, looking along it", Walk(cam, fps, 6, 90, t => new Vector3(-2 + 2.73f * t, 0, 30)));
                    Check("narrow alley, looking across it", Walk(cam, fps, 4, 0, t => new Vector3(8 + 0.5f * t, 0, 30)));
                    // Back to a wall, turning the camera round him.
                    {
                        var go = new GameObject("HG_CamTest_Rig");
                        var rig = go.AddComponent<CameraRig>();
                        var r = new Result();
                        float dt = 1f / fps;
                        cam.fieldOfView = rig.fieldOfView;
                        var feet = Origin + new Vector3(-30, 0, -0.4f);
                        for (float t = 0; t < 6; t += dt)
                        {
                            rig.yaw = t * 60;   // all the way round
                            rig.Solve(feet, dt);
                            if (t < 0.5f) continue;
                            r.frames++;
                            cam.transform.SetPositionAndRotation(rig.CameraPosition, rig.CameraRotation);
                            var head = cam.WorldToViewportPoint(feet + Vector3.up * Height);
                            var foot = cam.WorldToViewportPoint(feet + Vector3.up * 0.05f);
                            bool In(Vector3 v) => v.z > 0 && v.x > 0.01f && v.x < 0.99f && v.y > 0.01f && v.y < 0.99f;
                            if (!In(head) || !In(foot)) r.offScreen++;
                            float fill = Mathf.Abs(head.y - foot.y);
                            r.worstFill = Mathf.Max(r.worstFill, fill);
                            if (fill > MaxFill) r.tooBig++;
                            float d = Vector3.Distance(rig.CameraPosition, feet + Vector3.up * rig.height);
                            r.nearest = Mathf.Min(r.nearest, d);
                            if (d < CameraRig.MIN_HEAD - 0.01f) r.tooClose++;
                            foreach (var c in Physics.OverlapSphere(rig.CameraPosition, 0.08f, rig.solid, QueryTriggerInteraction.Ignore))
                                if (CameraRig.Counts(c)) { r.inWall++; break; }
                        }
                        UnityEngine.Object.DestroyImmediate(go);
                        Check("back to a wall, camera turned all the way round", r);
                    }
                }
            }
            finally
            {
                course.Clear();
                UnityEngine.Object.DestroyImmediate(camGo);
                Physics.SyncTransforms();
            }
            sb.Insert(0, all ? "CAMERA ACCEPTANCE: ALL PASS\n" : "CAMERA ACCEPTANCE: FAILURES\n");
            report = sb.ToString();
            return all;
        }
    }
}
