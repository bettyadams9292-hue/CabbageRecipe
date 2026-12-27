#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "paws": how the dog moves, measured off its drawn skeleton: planted paws stay put as it walks, trots and
    /// comes about; it leans into a turn at speed; and the lead and its clip, close to.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Paws()
        {
            yield return Have(30); var v = D.PetView; if (v == null) { Check("a dog", false); yield break; }
            var bones = v.GetComponentsInChildren<Transform>(); Transform B(string n) => bones.First(t => t.name == n);
            var paws = new[] { v.Ball(0), v.Ball(1), v.Ball(2), v.Ball(3) };
            Close("paws-eye", (B("eye_L").position + B("head").position) / 2, v.transform.forward * 0.5f + v.transform.right * -0.25f, 24); Close("paws-eye2", B("eye_R").position, v.transform.forward * 0.28f + v.transform.right * 0.2f, 20);
            // The street comes in a moment after the dog does: not till it's stood on what's drawn.
            yield return Until(() => v.Seen != null && v.Seen.Meshes > 0 && Mathf.Abs(v.Floor(v.transform.position) - v.GroundY) < 0.004f, 10); yield return Secs(1); yield return new WaitForEndOfFrame();
            var soles = paws.Select((p, i) => { var q = v.Sole(i); q.y = v.Floor(q); return p.InverseTransformPoint(q); }).ToArray();
            void Stands(string when) => Say($"  {when}: {v.Showing}, its lowest points {Off(v) * 1000:0} mm off the ground drawn; stands at {v.GroundY * 1000:0}; under its paws {string.Join(", ", paws.Select((p, i) => $"{v.Floor(v.Sole(i)) * 1000:0}"))}; marks {string.Join(", ", paws.Select((p, i) => $"{p.TransformPoint(soles[i]).y * 1000:0}"))}; {v.Seen?.Meshes} meshes");
            Stands("measured from");
            var slide = new List<float>(); var held = new List<float>(); var under = new float[4]; float uneven = 0; var did = new string[4]; var highs = new Dictionary<string, List<float>>(); var was = new Vector3[4]; bool have = false; float lean = 0; var seen = new HashSet<string>();
            void Look()
            {
                float dt = Mathf.Max(1e-3f, Time.deltaTime); seen.Add(v.Showing ?? "?"); lean = Mathf.Max(lean, Mathf.Abs(v.Lean));
                var now = paws.Select((p, i) => p.TransformPoint(soles[i])).ToArray();
                float touch = 0.012f * Mathf.Min(1, v.Size);   // a puppy lifts its paws less
                // Each against the ground under it: by a kerb one paw's in the road, 10 cm down, while the dog's on the pavement.
                var floor = now.Select(p => v.Floor(p)).ToArray(); uneven = Mathf.Max(uneven, floor.Max() - floor.Min());
                if (have) for (int i = 0; i < 4; i++) { var d = now[i] - was[i]; d.y = 0; float cm = 100 * d.magnitude / dt; if (now[i].y - floor[i] < touch && was[i].y - under[i] < touch) slide.Add(cm); if (v.Doing(i) == "held" && did[i] == "held") held.Add(cm); }
                for (int i = 0; i < 4; i++) { did[i] = v.Doing(i); string w = did[i] + (i < 2 ? " front" : " back"); if (!highs.TryGetValue(w, out var l)) highs[w] = l = new List<float>(); l.Add(100 * (now[i].y - floor[i])); }
                was = now; under = floor; have = true;
            }
            float At(float q) => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt((int)((slide.Count - 1) * q));
            IEnumerator Run(string name, Key[] keys, float each, float usual, float most, string shots = null)
            {
                slide.Clear(); held.Clear(); uneven = 0; highs.Clear(); have = false; seen.Clear(); float speed = 0; int n = 0, hops = v.Hops, shot = 0;
                foreach (var k in keys)
                {
                    Press(k); yield return Secs(k == keys[0] ? 0.9f : 0.05f);
                    float end = Time.realtimeSinceStartup + each;
                    while (Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); Look(); speed += new Vector2(D.Pet.vel.x, D.Pet.vel.z).magnitude; n++; if (shots != null && k != keys[0] && shot < 8 && n % 5 == 0) { int s = shot++; Alone(v, () => Shoot(shots + s, v, 1.6f, 1.0f, 1.6f, 34, 0.35f)); have = false; } }
                    Release(k);
                }
                speed = 100 * speed / Mathf.Max(1, n);
                string how = $"slide {At(0.5f):0} cm/s usually, {At(0.75f):0} at three in four, going {speed:0} cm/s, {v.Hops - hops} picked up early, {slide.Count} looks; every held paw {(held.Count == 0 ? 0 : held.OrderBy(x => x).ElementAt((int)((held.Count - 1) * 0.75f))):0} at three in four of {held.Count}; ground {100 * uneven:0} cm uneven at most; {string.Join(" ", seen)}";
                float Up(string w, float q) => highs.TryGetValue(w, out var l) ? l.OrderBy(x => x).ElementAt((int)((l.Count - 1) * q)) : 0;
                string up = $"front {Up("held front", 0.5f):0.0} cm up usually, {Up("held front", 0.75f):0.0} at three in four; back {Up("held back", 0.5f):0.0}, {Up("held back", 0.75f):0.0}";
                if (usual < 0) Say("    " + up); else Check("  and they're on the ground", highs.ContainsKey("held front") && Up("held front", 0.5f) < 1 && Up("held back", 0.5f) < 1 && Up("held front", 0.75f) < 3 && Up("held back", 0.75f) < 3, up);
                if (usual < 0) Say("  " + name + ": " + how); else Check(name + ": planted paws stay put", slide.Count > 60 && At(0.5f) < usual && At(0.75f) < most, how);
            }
            yield return Run("walking", new[] { Key.W }, 2.2f, 15, 40); yield return Secs(1); yield return new WaitForEndOfFrame(); Stands("stood after that");
            Press(Key.LeftShift); yield return Run("running", new[] { Key.W }, 2.0f, 15, 60); lean = 0;
            var round = new[] { Key.W, Key.D, Key.S, Key.A, Key.W, Key.D, Key.S, Key.A };
            DogView.HoldPaws = false; yield return Run("round corners as the clips have it", round, 0.8f, -1, -1); DogView.HoldPaws = true;
            yield return Run("running round corners", round, 0.8f, 20, 60); yield return Run("again, for pictures", round, 0.8f, -1, -1, "paws-corner-"); Release(Key.LeftShift);
            Check("it leans into them", lean > 1.5f, lean.ToString("0.0") + " degrees"); yield return Secs(1.2f);
            // Coming about where it stands.
            slide.Clear(); have = false; seen.Clear(); float from = v.transform.eulerAngles.y, went = 0;
            for (int i = 0; i < 4; i++)
            {
                float end = Time.realtimeSinceStartup + 1f, want = (from + 110 * (i % 2 == 0 ? 1 : 0)) * Mathf.Deg2Rad, last = v.transform.eulerAngles.y; int shot = 0;
                while (Time.realtimeSinceStartup < end) { D.Pet.yawOverride = want; yield return new WaitForEndOfFrame(); Look(); went += Mathf.Abs(Mathf.DeltaAngle(last, v.transform.eulerAngles.y)); last = v.transform.eulerAngles.y; if (i == 0 && shot < 4 && Time.realtimeSinceStartup > end - 1 + 0.12f * (shot + 1)) { int s = shot++; Alone(v, () => Shoot("paws-turn-" + s, v, 1.6f, 1.2f, 1.6f, 34, 0.35f)); } }
            }
            D.Pet.yawOverride = null;
            Check("it steps round on the spot", seen.Contains("turn") && went > 300 && At(0.5f) < 15 && At(0.75f) < 60, $"{went:0} degrees, paws slide {At(0.5f):0} cm/s usually, {At(0.75f):0} at three in four; {string.Join(" ", seen)}");
            yield return Secs(0.5f);
            var ring = v.Ring.position; Alone(v, () => { Close("paws-clip", ring, v.transform.right * 0.5f + Vector3.up * 0.25f + v.transform.forward * 0.1f, 26); Close("paws-clip-far", ring, v.transform.right * 1.1f + Vector3.up * 0.5f, 34); });
            var hand = FindAnyObjectByType<DogLeadView>()?.Hand ?? ring; Close("paws-hand", hand, P != null ? GameData.ToUnity(P.fwd) * 0.9f + Vector3.up * 0.2f : Vector3.forward, 30); Close("paws-hand2", hand, P != null ? -GameData.ToUnity(new HardGraft.Sim.V3(P.fwd.z, 0, -P.fwd.x)) * 0.55f + GameData.ToUnity(P.fwd) * 0.2f : Vector3.forward, 30); if (bones.FirstOrDefault(t => t.name == "eye_L") is Transform e) { Close("paws-eye3", e.position, v.transform.forward * 0.28f - v.transform.right * 0.2f, 20); Say("  eye turned " + e.localEulerAngles); }
            // Every breed round the same corners, and a puppy.
            foreach (var id in D.Data.breeds.Keys.Where(x => x != "german_shepherd").Append("puppy").ToArray())
            {
                bool pup = id == "puppy"; ctx.areas.Arrive("estate", "start", false); yield return Secs(0.3f);
                D.Adopt(pup ? "german_shepherd" : id, D.Data.breeds[pup ? "german_shepherd" : id].coats[0], "Rex"); D.Life.months = pup ? 3 : 30; D.Life.food = D.Life.water = D.Life.rest = 0.9f;
                yield return Until(() => D.PetView != null, 2); yield return Secs(1.1f); v = D.PetView; if (v == null) { Check(id + " turns up", false); continue; }
                // Measured from standing square on all four.
                Press(Key.W); yield return Secs(0.3f); Release(Key.W);
                float stood = 0; var level = new float[4]; bool Steady() { bool ok = true; for (int i = 0; i < 4; i++) { float y = v.Ball(i).position.y; ok &= Mathf.Abs(y - level[i]) < 0.0004f; level[i] = y; } return ok; }
                yield return Until(() => (stood = Steady() && v.Showing == "idle" && Enumerable.Range(0, 4).All(i => v.Doing(i) == "held") ? stood + Time.deltaTime : 0) > 0.35f, 6);
                if (stood <= 0.35f) Say("  " + id + " never stood still: " + v.Showing);
                yield return new WaitForEndOfFrame();
                paws = new[] { v.Ball(0), v.Ball(1), v.Ball(2), v.Ball(3) }; soles = paws.Select((p, i) => { var q = v.Sole(i); q.y = v.GroundY; return p.InverseTransformPoint(q); }).ToArray();
                Say($"  {id} standing: joints {string.Join(" ", paws.Select(p => (100 * (p.position.y - v.GroundY)).ToString("0.0")))} cm up, {v.Showing}");
                // Sat down, its front paws take its weight.
                var stand = paws.Select(p => p.position.y - v.GroundY).ToArray(); yield return Until(() => v.Showing == "sit", 12); yield return Secs(1.5f); yield return new WaitForEndOfFrame();
                float off = 100 * Enumerable.Range(0, 4).Max(i => Mathf.Abs(paws[i].position.y - v.GroundY - stand[i]));
                Check(id + " sits with its paws on the ground", v.Showing == "sit" && off < 1, $"{off:0.0} cm out at most; {v.Showing}"); Alone(v, () => Shoot("paws-sit-" + id, v, 1.7f, 0.5f, 1.2f, 32, 0.3f));
                Press(Key.LeftShift); yield return Run(id + " round corners", new[] { Key.W, Key.D, Key.S, Key.A }, 0.8f, 20, 60); Release(Key.LeftShift);
            }
            yield return Have(30); v = D.PetView;
            D.WearsHarness = true; yield return Secs(0.4f); ring = v.Ring.position; Alone(v, () => Close("paws-harness", ring, v.transform.right * 0.8f + Vector3.up * 0.6f, 36)); D.WearsHarness = false;
        }

        void Close(string name, Vector3 at, Vector3 off, float fov)
        {
            var go = new GameObject("close camera"); var cam = go.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = fov; cam.nearClipPlane = 0.02f;
            go.transform.position = at + off; go.transform.LookAt(at);
            var rt = new RenderTexture(1120, 700, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var t = new Texture2D(1120, 700, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1120, 700), 0, 0); System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90));
            RenderTexture.active = null; cam.targetTexture = null; DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go);
        }
    }
}
#endif
