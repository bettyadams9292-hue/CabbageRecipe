#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "ground": how steep the town's own ground gets. Part "hills": dogs walked, run and sat on ramps and stairs
    /// that are put up on an open pitch for the test and taken down after; nothing in the world is changed.</summary>
    public sealed partial class DogPlayTest
    {
        bool Under(Vector3 p, out float y) { y = 0; if (ctx.world.ground == 0) return false; bool hit = Physics.Raycast(new Vector3(p.x, 50, p.z), Vector3.down, out var h, 100, ctx.world.ground, QueryTriggerInteraction.Ignore); y = hit ? h.point.y : 0; return hit; }

        IEnumerator GroundSurvey()
        {
            Hud.Current.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Secs(2);
            if (ctx.world.ground == 0) { Say("  the world has no ground layer set (FightWorld.ground), so everyone stands at height 0 everywhere: there are no slopes or stairs to walk on"); Check("the dog's on the ground that's drawn", D.PetView == null || Mathf.Abs(D.PetView.GroundY - D.PetView.Floor(D.PetView.transform.position)) < 0.03f); yield break; }
            float low = 99, high = -99, steep = 0, step = 0; Vector3 steepAt = default, stepAt = default; int looked = 0, kerbs = 0, slopes = 0, steps = 0;
            var places = Town.Map.Open.Select(o => { var m = Vector3.zero; foreach (var v in o.outline) m += v / o.outline.Length; return m; }).ToList();
            foreach (var at in places)
            {
                P.pos.x = at.x; P.pos.z = at.z; yield return Secs(1);
                for (int i = -60; i <= 60; i++)
                {
                    float was = 0, was2 = 0; bool h1 = false, h2 = false;
                    for (int j = -240; j <= 240; j++)
                    {
                        var p = at + new Vector3(i, 0, j * 0.25f); bool h0 = Under(p, out var y); if (h0) { looked++; low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
                        if (h0 && h1)
                        {
                            float rise = Mathf.Abs(y - was);
                            if (rise > 0.17f) { steps++; if (rise > step) { step = rise; stepAt = p; } } else if (rise > 0.05f) kerbs++;
                            // The same way up twice running is a slope, not a kerb.
                            if (h2 && Mathf.Abs((y - was) - (was - was2)) < 0.01f && rise > 0.012f) { slopes++; float deg = Mathf.Atan(rise / 0.25f) * Mathf.Rad2Deg; if (deg > steep) { steep = deg; steepAt = p; } }
                        }
                        was2 = was; h2 = h1; was = y; h1 = h0;
                    }
                }
            }
            Say($"  {places.Count} places, {looked} spots: ground from {low:0.00} to {high:0.00} m; {kerbs} kerbs; {slopes} on a slope, steepest {steep:0.0} degrees at {steepAt}; {steps} higher than a kerb, highest {step:0.00} m at {stepAt}");
            Check("the ground was there to look at", looked > 100000, looked.ToString());
        }

        GameObject rig;
        /// <summary>A ramp or a flight up, a flat top and the same down again. Returns how long it is.</summary>
        float PutUp(Vector3 at, Vector3 way, float degrees, int stairs)
        {
            if (rig != null) DestroyImmediate(rig);
            rig = new GameObject("dog test ramp"); int layer = 0; for (int i = 0; i < 32; i++) if ((ctx.world.ground.value & 1 << i) != 0) { layer = i; break; }
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.55f, 0.53f, 0.5f) };
            void Box(Vector3 mid, Vector3 size, float tilt) { var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.layer = layer; b.transform.SetParent(rig.transform, false); b.transform.localPosition = mid; b.transform.localRotation = Quaternion.Euler(tilt, 0, 0); b.transform.localScale = size; b.GetComponent<Renderer>().sharedMaterial = mat; }
            float len, tall; const float W = 7, TOP = 3;
            if (stairs > 0)
            {
                const float RISE = 0.17f, GO = 0.30f; len = stairs * GO; tall = stairs * RISE;
                for (int i = 0; i < stairs; i++) { float h = (i + 1) * RISE; Box(new Vector3(0, h / 2, (i + 0.5f) * GO), new Vector3(W, h, GO), 0); Box(new Vector3(0, h / 2, 2 * len + TOP - (i + 0.5f) * GO), new Vector3(W, h, GO), 0); }
            }
            else
            {
                len = 4 * Mathf.Cos(degrees * Mathf.Deg2Rad); tall = 4 * Mathf.Sin(degrees * Mathf.Deg2Rad); float t = 0.2f;
                Vector3 In(float d) => new Vector3(0, -Mathf.Cos(d * Mathf.Deg2Rad), -Mathf.Sin(d * Mathf.Deg2Rad)) * t / 2;
                Box(new Vector3(0, tall / 2, len / 2) + Quaternion.Euler(-degrees, 0, 0) * Vector3.down * t / 2, new Vector3(W, t, 4), -degrees);
                Box(new Vector3(0, tall / 2, len * 1.5f + TOP) + Quaternion.Euler(degrees, 0, 0) * Vector3.down * t / 2, new Vector3(W, t, 4), degrees);
            }
            Box(new Vector3(0, tall / 2, len + TOP / 2), new Vector3(W, tall, TOP), 0);
            rig.transform.SetPositionAndRotation(at, Quaternion.LookRotation(way)); Physics.SyncTransforms();
            return 2 * len + TOP;
        }

        IEnumerator Hills()
        {
            // The town's flat, with no ground layer. For this test there is one, with only the ramp on it; off the ramp the ground's at 0.
            var usual = ctx.world.ground; if (usual == 0) ctx.world.ground = 1 << 31;
            yield return Have(30);
            var pitch = Town.Map.Open.Where(o => o.kind == "pitch" || o.kind == "common" || o.kind == "park").OrderByDescending(o => { var b = new Bounds(o.outline[0], Vector3.zero); foreach (var v in o.outline) b.Encapsulate(v); return Mathf.Min(b.size.x, b.size.z); }).First();
            var mid = Vector3.zero; foreach (var v in pitch.outline) mid += v / pitch.outline.Length;
            P.pos.x = mid.x; P.pos.z = mid.z; yield return Secs(3); Press(Key.W); yield return Secs(0.7f); Release(Key.W); yield return Secs(0.5f);
            var way = new Vector3(P.fwd.x, 0, P.fwd.z).normalized; var from = GameData.ToUnity(P.pos); from.y = 0; Under(from, out float flat);
            Say($"  on the {pitch.kind} at {from}, ground {flat:0.00}");
            foreach (var (name, degrees, stairs) in new[] { ("ramp 10", 10f, 0), ("ramp 20", 20f, 0), ("ramp 30", 30f, 0), ("stairs", 0f, 8) })
            foreach (var breed in new[] { "german_shepherd", "staffie", "cane_corso" })
            {
                if (breed != "german_shepherd" && name != "ramp 20" && name != "stairs") continue;
                foreach (bool run in breed == "german_shepherd" ? new[] { false, true } : new[] { false })
                {
                    if (rig != null) DestroyImmediate(rig);
                    P.pos.x = from.x; P.pos.z = from.z; D.Adopt(breed, D.Data.breeds[breed].coats[0], "Rex"); D.Life.months = 30; D.Life.food = D.Life.water = D.Life.rest = 0.9f;
                    yield return Until(() => D.PetView != null, 3); yield return Secs(1.2f); var v = D.PetView; if (v == null) { Check(breed + " turns up", false); continue; }
                    var start = from + way * 1.6f; start.y = flat; float length = PutUp(start, way, degrees, stairs);
                    var gaps = new List<float>(); var slide = new List<float>(); var body = new List<float>(); var was = new Vector3[4]; var did = new bool[4]; float worst = 0; int shot = 0; bool onIt = false;
                    var tall = Enumerable.Range(0, 4).Select(i => v.Tall(i)).ToArray(); string title = $"{breed} {(run ? "running" : "walking")} {name}";
                    if (run) Press(Key.LeftShift); Press(Key.W); float end = Time.realtimeSinceStartup + 16;
                    while (Time.realtimeSinceStartup < end)
                    {
                        yield return new WaitForEndOfFrame(); float along = Vector3.Dot(v.transform.position - start, way); onIt = along > -0.3f && along < length + 0.3f; if (along > length + 0.8f) break;
                        float dt = Mathf.Max(1e-3f, Time.deltaTime);
                        for (int i = 0; i < 4; i++)
                        {
                            var s = v.Sole(i); bool held = v.Doing(i) == "held";
                            // (A paw has some length: it's on whatever's highest under it.)
                            float y = 0; if (held && onIt) { Under(s, out y); foreach (float o in new[] { -0.02f, 0.02f }) { Under(s + v.transform.forward * o, out var y2); y = Mathf.Max(y, y2); } }
                            if (held && onIt) { float g = 100 * (s.y - tall[i] - y); gaps.Add(g); if (Mathf.Abs(g) > Mathf.Abs(worst)) worst = g; if (did[i]) { var d = s - was[i]; d.y = 0; slide.Add(100 * d.magnitude / dt); } }
                            was[i] = s; did[i] = held;
                        }
                        // How far its chest and hips are above the ground right under them, against how high they stand.
                        if (onIt) foreach (var b in new[] { v.Chest, v.Pelvis }) if (Under(b.position, out var y)) body.Add(100 * (b.position.y - y));
                        float third = length / 7; if (onIt && shot < 6 && along > third * (shot + 0.6f)) { int n = shot++; Alone(v, () => Shoot($"hills-{name.Replace(" ", "")}-{breed}-{(run ? "run" : "walk")}-{n}", v, 2.6f, 0.35f, 0.1f, 32, 0.4f)); for (int i = 0; i < 4; i++) did[i] = false; }
                    }
                    Release(Key.W); Release(Key.LeftShift);
                    float At(List<float> l, float q) => l.Count == 0 ? 99 : l.OrderBy(x => x).ElementAt((int)((l.Count - 1) * q));
                    var off = gaps.Select(Mathf.Abs).ToList(); string how = $"planted paws {At(off, 0.5f):0.0} cm off the ground usually, {At(off, 0.9f):0.0} at nine in ten, worst {worst:0.0}; slide {At(slide, 0.5f):0} cm/s usually; chest and hips {At(body, 0):0} to {At(body, 1):0} cm up; {gaps.Count} looks";
                    Check(title + ": paws on the ground", gaps.Count > 40 && At(off, 0.5f) < 1.5f && At(off, 0.9f) < 5 && At(slide, 0.5f) < 15, how);
                    if (run || name != "ramp 20" && name != "stairs") continue;
                    // Stopped half way up: stood, then sat.
                    P.pos.x = from.x; P.pos.z = from.z; yield return Secs(1.5f); Press(Key.W); float half = (length - 3) / 4;
                    yield return Until(() => Vector3.Dot(v.transform.position - start, way) > half - 0.35f, 6); Release(Key.W); yield return Secs(1.0f); yield return new WaitForEndOfFrame();
                    foreach (var pose in new[] { "stood", "sat" })
                    {
                        if (pose == "sat") { yield return Until(() => v.Showing == "sit", 10); yield return Secs(1.5f); yield return new WaitForEndOfFrame(); }
                        yield return Until(() => Enumerable.Range(0, 4).All(i => v.Doing(i) == "held"), 3); yield return Secs(0.1f); yield return new WaitForEndOfFrame();
                        var g = Enumerable.Range(0, 4).Select(i => { var s = v.Sole(i); Under(s, out var y); return 100 * (s.y - tall[i] - y); }).ToArray();
                        Check($"{breed} {pose} on the {name}: paws on the ground", g.All(x => Mathf.Abs(x) < 2.5f), string.Join(" ", g.Select(x => x.ToString("0.0"))) + " cm; " + v.Showing + ", " + string.Join(" ", Enumerable.Range(0, 4).Select(v.Doing)));
                        Alone(v, () => Shoot($"hills-{name.Replace(" ", "")}-{breed}-{pose}", v, 2.2f, 0.35f, 0.1f, 32, 0.4f)); yield return null;
                    }
                }
            }
            if (rig != null) DestroyImmediate(rig); ctx.world.ground = usual;
        }
    }
}
#endif
