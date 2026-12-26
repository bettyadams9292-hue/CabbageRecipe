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
            var paws = new[] { B("toes_L"), B("toes_R"), B("hindpaw_L"), B("hindpaw_R") };
            Close("paws-eye", (B("eye_L").position + B("head").position) / 2, v.transform.forward * 0.5f + v.transform.right * -0.25f, 24); Close("paws-eye2", B("eye_R").position, v.transform.forward * 0.28f + v.transform.right * 0.2f, 20);
            yield return Secs(1);
            var soles = paws.Select(p => { var q = p.position + v.transform.forward * (p.name[0] == 'h' ? 0.045f : 0.01f); q.y = v.GroundY; return p.InverseTransformPoint(q); }).ToArray();
            var slide = new List<float>(); var was = new Vector3[4]; bool have = false; float lean = 0; var seen = new HashSet<string>();
            void Look()
            {
                float dt = Mathf.Max(1e-3f, Time.deltaTime); seen.Add(v.Showing ?? "?"); lean = Mathf.Max(lean, Mathf.Abs(v.Lean));
                var now = paws.Select((p, i) => p.TransformPoint(soles[i])).ToArray();
                if (have) for (int i = 0; i < 4; i++) if (now[i].y < v.GroundY + 0.012f && was[i].y < v.GroundY + 0.012f) { var d = now[i] - was[i]; d.y = 0; slide.Add(100 * d.magnitude / dt); }
                was = now; have = true;
            }
            float At(float q) => slide.Count == 0 ? 0 : slide.OrderBy(x => x).ElementAt((int)((slide.Count - 1) * q));
            IEnumerator Run(string name, Key[] keys, float each, float limit)
            {
                slide.Clear(); have = false; seen.Clear(); float speed = 0; int n = 0;
                foreach (var k in keys)
                {
                    Press(k); yield return Secs(k == keys[0] ? 0.9f : 0.05f);
                    float end = Time.realtimeSinceStartup + each;
                    while (Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); Look(); speed += new Vector2(D.Pet.vel.x, D.Pet.vel.z).magnitude; n++; }
                    Release(k);
                }
                speed = 100 * speed / Mathf.Max(1, n);
                Check(name + ": planted paws stay put", At(0.5f) < Mathf.Max(8, speed * limit), $"slide {At(0.5f):0} cm/s usually, {At(0.75f):0} at three in four, going {speed:0} cm/s; {string.Join(" ", seen)}");
            }
            yield return Run("walking", new[] { Key.W }, 2.2f, 0.22f); yield return Secs(1);
            Press(Key.LeftShift); yield return Run("running", new[] { Key.W }, 2.0f, 0.30f); lean = 0;
            yield return Run("running round corners", new[] { Key.W, Key.D, Key.S, Key.A }, 0.8f, 0.45f); Release(Key.LeftShift);
            Check("it leans into them", lean > 1.5f, lean.ToString("0.0") + " degrees"); yield return Secs(1.2f);
            // Coming about where it stands.
            slide.Clear(); have = false; seen.Clear(); float from = v.transform.eulerAngles.y, went = 0;
            for (int i = 0; i < 4; i++)
            {
                float end = Time.realtimeSinceStartup + 1f, want = (from + 110 * (i % 2 == 0 ? 1 : 0)) * Mathf.Deg2Rad, last = v.transform.eulerAngles.y; int shot = 0;
                while (Time.realtimeSinceStartup < end) { D.Pet.yawOverride = want; yield return new WaitForEndOfFrame(); Look(); went += Mathf.Abs(Mathf.DeltaAngle(last, v.transform.eulerAngles.y)); last = v.transform.eulerAngles.y; if (i == 0 && shot < 4 && Time.realtimeSinceStartup > end - 1 + 0.12f * (shot + 1)) { int s = shot++; Alone(v, () => Shoot("paws-turn-" + s, v, 1.6f, 1.2f, 1.6f, 34, 0.35f)); } }
            }
            D.Pet.yawOverride = null;
            Check("it steps round on the spot", seen.Contains("turn") && went > 300, $"{went:0} degrees, paws slide {At(0.5f):0} cm/s usually, {At(0.75f):0} at three in four; {string.Join(" ", seen)}");
            yield return Secs(0.5f);
            var ring = v.Ring.position; Alone(v, () => { Close("paws-clip", ring, v.transform.right * 0.5f + Vector3.up * 0.25f + v.transform.forward * 0.1f, 26); Close("paws-clip-far", ring, v.transform.right * 1.1f + Vector3.up * 0.5f, 34); });
            var hand = FindAnyObjectByType<DogLeadView>()?.Hand ?? ring; Close("paws-hand", hand, P != null ? GameData.ToUnity(P.fwd) * 0.9f + Vector3.up * 0.2f : Vector3.forward, 30); Close("paws-hand2", hand, P != null ? -GameData.ToUnity(new HardGraft.Sim.V3(P.fwd.z, 0, -P.fwd.x)) * 0.55f + GameData.ToUnity(P.fwd) * 0.2f : Vector3.forward, 30); if (bones.FirstOrDefault(t => t.name == "eye_L") is Transform e) { Close("paws-eye3", e.position, v.transform.forward * 0.28f - v.transform.right * 0.2f, 20); Say("  eye turned " + e.localEulerAngles); }
            D.WearsHarness = true; yield return Secs(0.4f); ring = v.Ring.position; Alone(v, () => Close("paws-harness", ring, v.transform.right * 0.8f + Vector3.up * 0.6f, 36));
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
