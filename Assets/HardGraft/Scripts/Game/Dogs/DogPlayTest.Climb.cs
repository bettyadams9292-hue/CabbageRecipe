#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Part "climb": over and on to things of every height with the real buttons, in the bare room. Filmed from the side, and looked at every
    /// frame for a knee or an elbow in the wall, a hand that isn't on the edge, and a limb that jumps.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Climbs()
        {
            Fresh(); yield return Secs(1); yield return Until(() => Mine != null && HardGraft.Game.Look.PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(0.5f); Time.captureDeltaTime = 1 / 60f;
            // name, how high, how deep, running, what should come of it
            var walls = new (string name, float high, float deep, bool run, string end)[]
            {
                ("step", 0.25f, 0.4f, false, "jump"), ("low-wall", 0.6f, 0.25f, false, "over"), ("wall", 0.95f, 0.24f, false, "over"), ("run-wall", 0.95f, 0.24f, true, "over"), ("run-low", 0.6f, 0.2f, true, "over"), ("chest", 1.25f, 0.1f, false, "over"),
                ("skip", 1.1f, 3f, false, "on"), ("crate", 0.7f, 0.9f, false, "on"), ("fence", 1.8f, 0.06f, false, "over"), ("high-fence", 2.3f, 0.06f, false, "over"), ("shed", 2.1f, 3f, false, "on"), ("run-fence", 1.8f, 0.06f, true, "over"), ("too-high", 2.9f, 0.2f, false, "jump"),
            };
            foreach (var (name, high, deep, run, end) in walls)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.localScale = new Vector3(3, high, deep); box.transform.position = new Vector3(0, high / 2, 3 + deep / 2); box.GetComponent<MeshRenderer>().material.color = new Color(0.55f, 0.35f, 0.28f); Physics.SyncTransforms();
                P.SetState("idle"); P.climb = null; P.vel = default; P.floorY = 0; P.fwd = new V2(0, 1); P.pos = P.prevPos = new V3(0, 0, run ? -2f : 1.9f); ctx.world.cameraRig.yaw = 0; yield return Secs(0.7f);
                Press(Key.W); if (run) { yield return Secs(0.05f); Release(Key.W); yield return Secs(0.05f); Press(Key.W); yield return Until(() => P.pos.z > 0.7f, 3); } else yield return Secs(0.12f);
                string got = "jump"; float most = 0, clip = 0, grip = 9, snap = 0; string clipAt = "", snapAt = ""; Press(Key.C); int shot = 0, n = 0; const int W = 300, H = 380, SHOTS = 12; var sheet = new Texture2D(W * 6, H * 2, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24);
                var o = new GameObject("climb camera"); var cam = o.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 36; cam.targetTexture = rt; cam.enabled = false;
                var view = ctx.world.Actors.First(a => a.fighter == P).human; var bones = view.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.enabled).bones; Transform B(string b) => bones.First(x => x.name == b);
                var joints = new[] { "head", "spine01", "upperarm01.L", "upperarm01.R", "lowerarm01.L", "lowerarm01.R", "upperleg01.L", "upperleg01.R", "lowerleg01.L", "lowerleg01.R", "foot.L", "foot.R" }.Select(B).ToArray(); var wrist = new[] { B("wrist.L"), B("wrist.R") }; var was = new Quaternion[joints.Length]; bool begun = false; int after = 0;
                var shape = box.GetComponent<Collider>().bounds; string states = ""; float far = run ? 0.62f : 0.95f;
                while (n < 200 && after < 26)
                {
                    yield return new WaitForEndOfFrame(); n++; if (n == 3) Release(Key.C); if (P.climb != null) { begun = true; got = P.climb.over ? "over" : "on"; if (n > 12 && run == false) Release(Key.W); } else if (P.Grounded && (begun || n > 45)) after++;
                    if (!states.EndsWith(P.state)) states += " " + P.state; most = Mathf.Max(most, P.pos.y);
                    for (int i = 0; i < joints.Length; i++)
                    {
                        var at = joints[i].position; float deepIn = Mathf.Min(Mathf.Min(at.z - shape.min.z, shape.max.z - at.z), shape.max.y - at.y); if (Mathf.Abs(at.x) < 1.5f && deepIn > clip) { clip = deepIn; clipAt = joints[i].name + " frame " + n + " " + P.state + (P.climb != null ? " " + P.climb.frame : ""); }
                        var q = Quaternion.Inverse(view.transform.rotation) * joints[i].rotation; if (n > 1) { float a = Quaternion.Angle(q, was[i]); if (joints[i].name.Contains("arm")) a *= 0.8f; if (a > snap) { snap = a; snapAt = joints[i].name + " frame " + n + " " + P.state + (P.climb != null ? " " + P.climb.frame : ""); } } was[i] = q;
                    }
                    if (P.state == "climb" && P.climb != null && !P.climb.leap) grip = Mathf.Min(grip, wrist.Min(w => Mathf.Abs(w.position.y - high) + Mathf.Max(0, Mathf.Abs(w.position.z - shape.min.z) - 0.15f)));
                    if (n % (run ? 5 : high > 1.3f ? 9 : 6) == 0 && shot < SHOTS) { o.transform.position = new Vector3(6.4f, 1.35f, 3.1f + (P.pos.z - 3.1f) * 0.4f); o.transform.rotation = Quaternion.LookRotation(Vector3.left); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), W * (shot % 6), shot < 6 ? H : 0); RenderTexture.active = null; shot++; }
                }
                Release(Key.W); Release(Key.C); sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, "climb-" + name + ".jpg"), sheet.EncodeToJPG(85)); cam.targetTexture = null; Destroy(o); Destroy(rt); Destroy(sheet);
                bool right = got == end && (end == "over" ? P.pos.z > shape.max.z && P.pos.y < 0.05f : end == "on" ? Mathf.Abs(P.pos.y - high) < 0.03f && P.pos.z > shape.min.z : P.pos.z < shape.max.z + 0.1f || high < 0.4f);
                Check($"{name}, {high:0.00} m: {end}", right, $"{got}, now {P.pos.y:0.00} up and {P.pos.z - shape.min.z:0.00} along;{states}"); if (got != "jump") { Check("  nothing in the wall", clip < 0.05f, $"{clip * 100:0} cm, {clipAt}"); if (!(run && high < 1.1f)) Check("  a hand on it", grip < 0.12f, $"{grip * 100:0} cm"); Check("  no snapping", snap < 36, $"{snap:0}°, {snapAt}"); }
                Destroy(box); yield return null; P.pos.y = 0; P.floorY = 0;
            }
            // Somebody after you comes over it after you, and gets up where you are.
            foreach (var (name, high, deep) in new[] { ("a wall", 0.95f, 0.24f), ("a fence", 1.8f, 0.06f), ("a skip", 1.2f, 2f) })
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.transform.localScale = new Vector3(9, high, deep); box.transform.position = new Vector3(0, high / 2, 3 + deep / 2); Physics.SyncTransforms(); bool on = deep > 1;
                P.SetState("idle"); P.vel = default; P.pos = P.prevPos = new V3(0, on ? high : 0, on ? 4 : 5.2f); P.floorY = on ? high : 0; P.fwd = new V2(0, -1); ctx.world.cameraRig.yaw = 0; yield return null;
                var foe = ctx.world.SpawnEnemy("thug", new Vector3(0.4f, 0, 0), 0); bool came = false, hit = false; float t0 = Time.time; while (Time.time < t0 + 9 && !came) { yield return null; P.vitals.health = P.vitals.MaxHealth; if (foe.climb != null) hit = true; came = on ? foe.pos.y > high - 0.05f && foe.climb == null : foe.pos.z > 3.2f && foe.Grounded; }
                Check("they come after you over " + name, came && hit, $"{Time.time - t0:0.0} s, at {foe.pos}"); Out(foe); Destroy(box); yield return null; P.pos.y = 0; P.floorY = 0;
            }
            Time.captureDeltaTime = 0;
        }

        /// <summary>Part "climbtown": what there is to get over in the real streets, and getting over some of every sort.</summary>
        IEnumerator ClimbTown()
        {
            Fresh(); yield return Secs(1); var arena = ctx.world.Arena as PhysicsArena; var found = new Dictionary<string, (int n, Climb c, V3 at)>(); int done = 0, tries = 0;
            foreach (var street in new[] { "street", "t1d1", "docks" }.Concat(LevelData.Strip).Distinct().Where(x => LevelData.Strip.Contains(x)).Take(3))
            {
                ctx.areas.Arrive(street, "", false); yield return Secs(1.5f); var mid = GameData.ToUnity(P.pos); int spots = 0; var kinds = new Dictionary<string, int>();
                for (float x = -24; x <= 24; x += 1.5f)
                {
                    for (float z = -24; z <= 24; z += 1.5f)
                    {
                        var at = new V3(mid.x + x, 0, mid.z + z); if (arena.Blocked(at.x, at.z, K.BODY_RADIUS)) continue;
                        for (int k = 0; k < 8; k++)
                        {
                            var way = V2.FromYaw(k * Mathf.PI / 4); var c = arena.Find(at, way, false); if (c == null) continue; spots++; var hit = Physics.OverlapSphere(new Vector3(c.edge.x + c.way.x * 0.04f, c.top - 0.04f, c.edge.z + c.way.z * 0.04f), 0.08f, ctx.world.solid | 1 << CameraRig.PROPS_LAYER, QueryTriggerInteraction.Ignore).FirstOrDefault();
                            string what = hit == null ? "?" : System.Text.RegularExpressions.Regex.Replace(hit.transform.parent != null ? hit.transform.parent.name + "/" + hit.name : hit.name, "[0-9]+", "#"), key = (c.Pull ? "pull " : "") + (c.over ? "over " : "on ") + c.High.ToString("0.0") + " " + what; kinds[key] = kinds.TryGetValue(key, out int had) ? had + 1 : 1;
                            string sort = (c.Pull ? "pull " : "") + (c.over ? "over" : "on") + " " + what; if (!found.ContainsKey(sort)) found[sort] = (1, c, at);
                        }
                    }
                    yield return null;
                }
                Say($"  {street}: {spots} ways up or over: " + string.Join("; ", kinds.OrderByDescending(k => k.Value).Take(14).Select(k => k.Key + " x" + k.Value)));
                foreach (var (sort, f) in found.ToList().Where(f => f.Value.n == 1))
                {
                    found[sort] = (2, f.c, f.at); if (done >= 14) continue; done++; var c = f.c; P.SetState("idle"); P.climb = null; P.vel = default; P.floorY = 0; P.pos = P.prevPos = f.at; P.fwd = c.way; ctx.world.cameraRig.yaw = Mathf.Atan2(c.way.x, c.way.z) * Mathf.Rad2Deg; yield return Secs(0.5f);
                    Press(Key.W); yield return Secs(0.05f); Press(Key.C); yield return Secs(0.06f); Release(Key.C); bool went = P.climb != null; bool over = P.climb?.over ?? false; yield return Secs(0.3f); Release(Key.W); if (done <= 10) yield return Picture("town-" + done); yield return Until(() => P.climb == null && P.Grounded, 4); yield return Secs(0.3f);
                    float along = c.Along(P.pos); bool right = went && !arena.Blocked(P.pos.x, P.pos.z, 0.1f) || went && P.pos.y > 0.3f; if (right) tries++; Check($"  {done} {street}, {c.High:0.00} m {sort}", right, $"{(went ? over ? "over" : "on" : "nothing")}, {P.pos.y:0.00} up, {along:0.0} along"); if (done <= 10 && done % 2 == 0) yield return Picture("town-" + done + "b");
                    P.pos.y = 0; P.floorY = 0; P.pos = P.prevPos = f.at;
                }
            }
            Check("there's plenty to climb", found.Count >= 4, found.Count + " sorts"); var loose = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.enabled && !c.isTrigger && ((ctx.world.solid | 1 << CameraRig.PROPS_LAYER) & (1 << c.gameObject.layer)) == 0 && c.bounds.size.y > 0.4f && c.bounds.size.y < 2.5f && (c.bounds.center - GameData.ToUnity(P.pos)).magnitude < 40).GroupBy(c => LayerMask.LayerToName(c.gameObject.layer) + " " + System.Text.RegularExpressions.Regex.Replace(c.name, "[0-9]+", "#")).OrderByDescending(g => g.Count()).Take(16);
            Say("  walked through, not solid: " + string.Join("; ", loose.Select(g => g.Key + " x" + g.Count())));
        }
    }
}
#endif
