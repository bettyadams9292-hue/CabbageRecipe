using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HardGraft.Game.Player
{
    /// <summary>
    /// Department 5's indoor camera tests. Each interior is built for real (InteriorBuilder, as the game builds it) far
    /// from the town, and a man walks every room and through every doorway both ways, the camera turning after him the
    /// way a player steers (towards where he's heading, 150° a second), at 60 and 25 fps. Every frame:
    ///   - the camera is inside the room he's in (never above the ceiling, outside the walls or in the next room),
    ///   - head and chest are in the picture and he's at most 85% of it,
    ///   - the camera is at least 1 m from his head,
    ///   - head, chest and hips are checked against everything drawn (door frames and lintels included, furniture the
    ///     camera hides excluded); two of the three blocked for more than 0.2 s fails.
    /// Optional contact sheets (every 8th frame at 60 fps) for looking at as a player would.
    /// </summary>
    public static class CameraIndoorAcceptance
    {
        public static readonly string[] Interiors = { "home", "barber_shop", "pub_room", "pub", "casino" };
        static readonly Vector3 Origin = new Vector3(-6000, 200, 6000);
        const float Speed = 2.73f;

        sealed class Result
        {
            public int frames, outside, offScreen, tooBig, tooClose, hiddenRuns;
            public float worstFill, nearest = 99, longestHidden;
        }

        public static bool Run(out string report, string sheetDir = null)
        {
            var sb = new StringBuilder();
            bool all = true;
            LevelData.Load();
            var lib = HGAssetLibrary.Load();
            var holder = new GameObject("HG_CamIndoor_Holder");
            holder.transform.position = Origin;
            var camGo = new GameObject("HG_CamIndoor_Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.aspect = 16f / 9f;
            try
            {
                foreach (var id in Interiors)
                {
                    if (!LevelData.Levels.TryGetValue(id, out var level)) { sb.AppendLine($"SKIP  {id}: no such level"); continue; }
                    var root = InteriorBuilder.Build(level, holder.transform, lib);
                    if (root == null) { sb.AppendLine($"FAIL  {id}: didn't build"); all = false; continue; }
                    Physics.SyncTransforms();
                    InteriorRooms.Forget();
                    var ir = InteriorRooms.Read(root.transform);
                    if (ir == null || ir.rooms.Count == 0) { sb.AppendLine($"FAIL  {id}: no rooms read"); all = false; Object.DestroyImmediate(root); continue; }
                    var path = Route(ir, root.transform);
                    sb.AppendLine($"== {id}: {ir.rooms.Count} room(s), route {path.Count} points, ceiling {ir.ceiling - ir.floor:0.00} m");
                    foreach (float fps in new[] { 60f, 25f })
                    {
                        var r = Walk(cam, ir, path, fps, sheetDir != null && fps == 60 ? $"{sheetDir}/{id}" : null);
                        bool ok = r.outside == 0 && r.offScreen == 0 && r.tooBig == 0 && r.tooClose == 0 && r.hiddenRuns == 0;
                        all &= ok;
                        sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {id} {fps} fps: {r.frames} frames, outside the room {r.outside}, head/chest off screen {r.offScreen}, over 85% {r.tooBig} (worst {r.worstFill * 100:0}%), nearer than 1 m {r.tooClose} (nearest {r.nearest:0.00}), hidden over 0.2 s {r.hiddenRuns} (longest {r.longestHidden:0.00} s)");
                    }
                    Object.DestroyImmediate(root);
                }
            }
            finally
            {
                Object.DestroyImmediate(holder);
                Object.DestroyImmediate(camGo);
                InteriorRooms.Forget();
                Physics.SyncTransforms();
            }
            sb.Insert(0, all ? "INDOOR CAMERA ACCEPTANCE: ALL PASS\n" : "INDOOR CAMERA ACCEPTANCE: FAILURES\n");
            report = sb.ToString();
            return all;
        }

        /// <summary>Every room, and through every doorway (found by its lintel) both ways; a loop round a single room.</summary>
        static List<Vector3> Route(InteriorRooms ir, Transform root)
        {
            float y = ir.floor;
            var rooms = new List<Bounds>(ir.rooms);
            bool alongX = rooms.Count > 1 ? Mathf.Abs(rooms[1].center.x - rooms[0].center.x) > Mathf.Abs(rooms[1].center.z - rooms[0].center.z) : rooms[0].size.x >= rooms[0].size.z;
            var lintels = new List<Bounds>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.name == "lintel") lintels.Add(r.bounds);
            var pts = new List<Vector3>();
            Vector3 C(Bounds b) => new Vector3(b.center.x, y, b.center.z);
            // Round the first room.
            var a0 = rooms[0];
            float m = 0.9f;
            pts.Add(C(a0));
            pts.Add(new Vector3(a0.min.x + m, y, a0.min.z + m));
            pts.Add(new Vector3(a0.max.x - m, y, a0.min.z + m));
            pts.Add(new Vector3(a0.max.x - m, y, a0.max.z - m));
            pts.Add(new Vector3(a0.min.x + m, y, a0.max.z - m));
            pts.Add(C(a0));
            var there = new List<Vector3>();
            for (int i = 0; i + 1 < rooms.Count; i++)
            {
                var a = rooms[i]; var b = rooms[i + 1];
                float cut = alongX ? (a.max.x + b.min.x) / 2 : (a.max.z + b.min.z) / 2;
                Bounds? door = null;
                foreach (var l in lintels)
                    if (Mathf.Abs((alongX ? l.center.x : l.center.z) - cut) < 0.6f) { door = l; break; }
                if (!door.HasValue) continue;   // no way through
                var d = door.Value;
                float across = alongX ? d.center.z : d.center.x;
                Vector3 At(float along) => alongX ? new Vector3(along, y, across) : new Vector3(across, y, along);
                there.Add(C(a));
                there.Add(At(cut - 1.2f));
                there.Add(At(cut + 1.2f));
                there.Add(C(b));
            }
            pts.AddRange(there);
            there.Reverse();
            pts.AddRange(there);
            return pts;
        }

        static Result Walk(Camera cam, InteriorRooms ir, List<Vector3> path, float fps, string sheet)
        {
            var go = new GameObject("HG_CamIndoor_Rig");
            var rig = go.AddComponent<CameraRig>();
            var r = new Result();
            float dt = 1f / fps;
            Texture2D tex = null;
            RenderTexture rt = null;
            int shot = 0, sheetNo = 0, frame = 0;
            if (sheet != null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(sheet));
                tex = new Texture2D(1920, 900, TextureFormat.RGB24, false);
                rt = new RenderTexture(320, 180, 24);
            }
            try
            {
                var feet = path[0];
                var dir0 = path.Count > 1 ? path[1] - path[0] : Vector3.forward;
                rig.yaw = dir0.sqrMagnitude > 0.01f ? Quaternion.LookRotation(new Vector3(dir0.x, 0, dir0.z)).eulerAngles.y : 0;
                float hiddenFor = 0;
                bool inRun = false;
                int seg = 1;
                float settle = 0.4f;
                while (seg < path.Count || settle > 0)
                {
                    if (seg < path.Count)
                    {
                        var to = path[seg] - feet;
                        to.y = 0;
                        float step = Speed * dt;
                        if (to.magnitude <= step) { feet = path[seg]; seg++; }
                        else feet += to.normalized * step;
                        if (to.sqrMagnitude > 0.0001f)
                        {
                            float want = Quaternion.LookRotation(to).eulerAngles.y;
                            rig.yaw = Mathf.MoveTowardsAngle(rig.yaw, want, 150 * dt);
                        }
                    }
                    else settle -= dt;
                    rig.Solve(feet, dt);
                    frame++;
                    if (frame < 10) continue;
                    r.frames++;
                    cam.fieldOfView = rig.CurrentFieldOfView;
                    cam.transform.SetPositionAndRotation(rig.CameraPosition, rig.CameraRotation);
                    // In the room he's in?
                    var room = rig.CurrentRoom;
                    room.Expand(0.1f);
                    if (!rig.Indoors || !room.Contains(rig.CameraPosition)) r.outside++;
                    var head = cam.WorldToViewportPoint(feet + Vector3.up * 1.8f);
                    var chest = cam.WorldToViewportPoint(feet + Vector3.up * 1.25f);
                    var foot = cam.WorldToViewportPoint(feet + Vector3.up * 0.05f);
                    bool In(Vector3 v) => v.z > 0 && v.x > 0.01f && v.x < 0.99f && v.y > 0.01f && v.y < 0.99f;
                    if (!In(head) || !In(chest)) r.offScreen++;
                    float fill = Mathf.Abs(head.y - foot.y);
                    r.worstFill = Mathf.Max(r.worstFill, fill);
                    if (fill > 0.85f) r.tooBig++;
                    float dHead = Vector3.Distance(rig.CameraPosition, feet + Vector3.up * rig.height);
                    r.nearest = Mathf.Min(r.nearest, dHead);
                    if (dHead < CameraRig.MIN_HEAD - 0.01f) r.tooClose++;
                    int blocked = 0;
                    foreach (float h in new[] { 1.7f, 1.25f, 0.9f })
                        if (Blocked(rig, ir, rig.CameraPosition, feet + Vector3.up * h)) blocked++;
                    if (blocked >= 2) { hiddenFor += dt; if (hiddenFor > 0.2f && !inRun) { r.hiddenRuns++; inRun = true; } }
                    else { hiddenFor = 0; inRun = false; }
                    r.longestHidden = Mathf.Max(r.longestHidden, hiddenFor);

                    if (tex != null && frame % 8 == 0)
                    {
                        var man = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                        Object.DestroyImmediate(man.GetComponent<Collider>());
                        man.transform.position = feet + Vector3.up * 0.9f;
                        man.transform.localScale = new Vector3(0.5f, 0.9f, 0.35f);
                        cam.targetTexture = rt;
                        cam.Render();
                        cam.targetTexture = null;
                        Object.DestroyImmediate(man);
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, 320, 180), (shot % 6) * 320, (4 - shot / 6) * 180);
                        RenderTexture.active = null;
                        if (++shot == 30) { tex.Apply(); System.IO.File.WriteAllBytes($"{sheet}_{sheetNo++}.png", tex.EncodeToPNG()); shot = 0; }
                    }
                }
                if (tex != null && shot > 0) { tex.Apply(); System.IO.File.WriteAllBytes($"{sheet}_{sheetNo}.png", tex.EncodeToPNG()); }
            }
            finally
            {
                Object.DestroyImmediate(go);   // OnDestroy... hidden furniture is put back below
                foreach (var rr in ir.furniture) if (rr != null) rr.forceRenderingOff = false;
                if (tex != null) Object.DestroyImmediate(tex);
                if (rt != null) Object.DestroyImmediate(rt);
            }
            return r;
        }

        /// <summary>Is the line from the camera to this point crossed by anything drawn (not the furniture the camera hides)?</summary>
        static bool Blocked(CameraRig rig, InteriorRooms ir, Vector3 from, Vector3 to)
        {
            var d = to - from;
            float len = d.magnitude;
            var ray = new Ray(from, d / len);
            foreach (var r in ir.drawn)
            {
                if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                if (r.name == "ceiling" || r.name.StartsWith("floor")) continue;   // above and below: never between
                var b = r.bounds;
                if (b.Contains(from) || b.Contains(to)) continue;
                if (b.IntersectRay(ray, out float t) && t < len - 0.05f) return true;
            }
            return false;
        }
    }
}
