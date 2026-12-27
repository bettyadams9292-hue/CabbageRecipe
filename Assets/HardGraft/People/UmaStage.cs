using System.Collections.Generic;
using HardGraft.Game.Look;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>The creator's picture: one person on their own, far under the town, with their own lamps, drawn to a texture.</summary>
    public sealed class UmaStage : MonoBehaviour, PeopleBridge.IStage
    {
        static readonly Vector3 Spot = new Vector3(0, -800, 0);
        Camera cam; RenderTexture rt; readonly List<Light> lamps = new List<Light>();
        DynamicCharacterAvatar avatar; Transform stand;
        Appearance want, shown; bool building; float since; int quiet; readonly UmaFace face = new UmaFace(); string light = "studio";
        string frame = "full"; float turn = 18, turning = 18, zoom, zooming; Vector3 look, lookTo; float dist = 5, distTo = 5; bool placed;
        readonly Dictionary<string, Transform> bone = new Dictionary<string, Transform>(); readonly Dictionary<string, Quaternion> rest = new Dictionary<string, Quaternion>();

        public Texture Picture => rt;
        public bool Busy => building || want != null;
        /// <summary>For tests: the person themselves.</summary>
        public DynamicCharacterAvatar Avatar => avatar;

        public static PeopleBridge.IStage Create()
        {
            var go = new GameObject("People studio"); go.transform.position = Spot; return go.AddComponent<UmaStage>();
        }

        void Awake()
        {
            stand = new GameObject("stand").transform; stand.SetParent(transform, false);
            var c = new GameObject("camera"); c.transform.SetParent(transform, false); cam = c.AddComponent<Camera>(); cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.fieldOfView = 24; cam.nearClipPlane = 0.05f; cam.farClipPlane = 30; cam.allowHDR = false;
            Light Lamp(Vector3 from, float power, Color col, bool shade)
            {
                var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(-from); l.intensity = power; l.color = col; l.shadows = shade ? LightShadows.Soft : LightShadows.None; l.enabled = false; lamps.Add(l); return l;
            }
            Lamp(new Vector3(-0.75f, 0.85f, -0.9f), 1.55f, new Color(1, 0.95f, 0.88f), true); Lamp(new Vector3(0.95f, 0.45f, 0.75f), 1.15f, new Color(0.78f, 0.87f, 1), false); Lamp(new Vector3(0.8f, 0.1f, -1), 0.28f, new Color(0.9f, 0.93f, 1), false);
        }

        public void Size(int w, int h)
        {
            w = Mathf.Clamp(w, 64, 4096); h = Mathf.Clamp(h, 64, 4096); if (rt != null && rt.width == w && rt.height == h) return;
            var old = rt; rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Creator picture" }; cam.targetTexture = rt; cam.aspect = w / (float)h; if (old != null) { old.Release(); Destroy(old); }
        }
        public void Show(Appearance a) { want = a.Clone(); }
        public void Frame(string part) { frame = part; zoom = 0; }
        public void Turn(float d) => turn += d;
        public void Facing(float d) { turn = turning + Mathf.DeltaAngle(turning, d); }
        public void Light(string kind) => light = kind;
        public void Zoom(float by) => zoom = Mathf.Clamp(zoom + by, -0.35f, 0.6f);
        public void End() { if (this != null) Destroy(gameObject); }
        void OnDestroy() { if (rt != null) { rt.Release(); Destroy(rt); } }

        void Built(UMAData d)
        {
            var an = d.gameObject.GetComponentInChildren<Animator>(); if (an != null) an.enabled = false;
            bool dressed = UmaLook.Dressed(d, shown ?? want); foreach (var r in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.forceRenderingOff = !dressed; if (!dressed) { bone.Clear(); building = false; return; }
            UmaCloth.Weave(d, "stage"); bone.Clear(); foreach (var t in avatar.GetComponentsInChildren<Transform>(true)) if (!bone.ContainsKey(t.name)) bone[t.name] = t;
            if (rest.Count == 0) foreach (var kv in bone) rest[kv.Key] = kv.Value.localRotation;
            foreach (var r in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            foreach (var kv in rest) { var t = B(kv.Key); if (t != null) t.localRotation = kv.Value; }
            face.Take(bone, rest, stand.rotation); UmaKit.Put(bone, avatar.transform, shown); building = false; quiet = Time.frameCount + 2; Pose();
        }

        void LateUpdate()
        {
            since += Time.unscaledDeltaTime;
            if (want != null && (!building || since > 3))
            {
                var a = want; want = null; building = true; since = 0;
                if (avatar == null || shown.body != a.body)
                {
                    if (avatar != null) Destroy(avatar.gameObject); rest.Clear();
                    var go = new GameObject("person"); go.transform.SetParent(stand, false); avatar = UmaLook.Begin(go, a); avatar.CharacterUpdated.AddListener(Built);
                }
                else UmaLook.Dress(avatar, a, false);
                shown = a;
            }
            Pose(); if (avatar != null && cam != null) face.Tick(Time.unscaledDeltaTime, frame == "face" ? cam.transform.position : (Vector3?)null); Shoot();
        }

        Transform B(string n) => bone.TryGetValue(n, out var t) && t != null ? t : null;

        /// <summary>Stood easy, breathing, weight shifting a little: not a shop dummy.</summary>
        void Pose()
        {
            if (avatar == null || B("Hips") == null) return;
            foreach (var kv in rest) { var t = B(kv.Key); if (t != null) t.localRotation = kv.Value; }
            var q = stand.rotation; float s = Time.unscaledTime, breath = Mathf.Sin(s * 1.5f), sway = Mathf.Sin(s * 0.47f);
            void Turned(string n, Vector3 axis, float deg) { var t = B(n); if (t != null) t.rotation = Quaternion.AngleAxis(deg, q * axis) * t.rotation; }
            Turned("Spine", Vector3.right, 0.7f * breath); Turned("Spine1", Vector3.right, -1.4f * breath); Turned("LowerBack", Vector3.forward, 0.7f * sway); Turned("Neck", Vector3.up, 3 * Mathf.Sin(s * 0.31f)); Turned("Head", Vector3.right, 0.8f * breath);
            foreach (var left in new[] { true, false })
            {
                string side = left ? "Left" : "Right"; float m = left ? 1 : -1;
                Turned(side + "Shoulder", Vector3.forward, m * (5 - 0.8f * breath)); var arm = B(side + "Arm"); float x = Mathf.Sign(Vector3.Dot(arm.position - B("Hips").position, q * Vector3.right));
                void Aim(string n, string next, Vector3 to) { var t = B(n); var e = B(next); if (t != null && e != null) t.rotation = Quaternion.FromToRotation(e.position - t.position, q * to) * t.rotation; }
                Aim(side + "Arm", side + "ForeArm", new Vector3(x * (0.25f + 0.008f * breath), -1, -0.03f)); Aim(side + "ForeArm", side + "Hand", new Vector3(x * 0.1f, -1, 0.22f));
                var hand = B(side + "Hand"); if (hand == null) continue; var palm = x > 0 ? Vector3.left : Vector3.right;
                for (int f = 1; f <= 5; f++) for (int k = 1; k <= 3; k++)
                {
                    var t = B($"{side}HandFinger0{f}_0{k}"); var next = B(k < 3 ? $"{side}HandFinger0{f}_0{k + 1}" : $"{side}HandFinger0{f}_02"); if (t == null || next == null) continue;
                    var along = (k < 3 ? next.position - t.position : t.position - next.position).normalized; var axis = Vector3.Cross(along, q * palm); if (axis.sqrMagnitude < 0.05f) continue;
                    t.rotation = Quaternion.AngleAxis(k == 1 ? 9 : 14, axis.normalized) * t.rotation;
                }
            }
        }

        /// <summary>Key, rim and fill, by where they are: a studio, under a street lamp with the red of the signs behind, or plain day.</summary>
        void Lit()
        {
            void Set(int i, float power, Color c) { lamps[i].intensity = power; lamps[i].color = c; }
            if (light == "street") { Set(0, 1.25f, new Color(1, 0.74f, 0.46f)); Set(1, 1.7f, new Color(1, 0.2f, 0.16f)); Set(2, 0.12f, new Color(0.7f, 0.8f, 1)); }
            else if (light == "daylight") { Set(0, 1.9f, new Color(1, 0.97f, 0.92f)); Set(1, 0.4f, new Color(0.8f, 0.88f, 1)); Set(2, 0.45f, new Color(0.9f, 0.95f, 1)); }
            else { Set(0, 1.55f, new Color(1, 0.95f, 0.88f)); Set(1, 0.75f, new Color(0.78f, 0.87f, 1)); Set(2, 0.32f, new Color(0.9f, 0.93f, 1)); }
        }

        void Shoot()
        {
            if (rt == null || avatar == null || B("Head") == null || Time.frameCount <= quiet) return;   // not on the frame its mesh was swapped
            float dt = Time.unscaledDeltaTime; turning = Mathf.Lerp(turning, turn, 1 - Mathf.Exp(-12 * dt)); zooming = Mathf.Lerp(zooming, zoom, 1 - Mathf.Exp(-10 * dt)); stand.localRotation = Quaternion.Euler(0, 180 - turning, 0);
            Vector3 head = B("Head").position + Vector3.up * 0.07f; float tall = head.y - Spot.y + 0.13f;
            (lookTo, distTo) = frame switch { "face" => (new Vector3(Spot.x, head.y - 0.005f, Spot.z), 1.15f), "upper" => (new Vector3(Spot.x, head.y - 0.33f, Spot.z), 2.5f), "feet" => (Spot + Vector3.up * 0.15f, 1.6f), _ => (Spot + Vector3.up * tall * 0.5f, 4.9f) };
            distTo *= 1 - zooming; if (frame == "full" && zooming > 0) lookTo = Vector3.Lerp(lookTo, head + Vector3.down * 0.15f, zooming * 1.4f);
            float k = placed ? 1 - Mathf.Exp(-7 * dt) : 1; placed = true; look = Vector3.Lerp(look, lookTo, k); dist = Mathf.Lerp(dist, distTo, k);
            cam.transform.position = look + new Vector3(0, 0.02f * dist, -dist); cam.transform.LookAt(look);
            // The town's own sun and sky have no business in here, nor these lamps out there.
            var town = FindObjectsByType<Light>(FindObjectsInactive.Exclude); var off = new List<Light>();
            foreach (var l in town) if (l.enabled && l.type == LightType.Directional && !lamps.Contains(l)) { l.enabled = false; off.Add(l); }
            var mode = RenderSettings.ambientMode; var sky = RenderSettings.ambientSkyColor; var probe = RenderSettings.ambientProbe; float power = RenderSettings.ambientIntensity, shine = RenderSettings.reflectionIntensity; bool fog = RenderSettings.fog;
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2(); float air = light == "street" ? 0.5f : light == "daylight" ? 2.1f : 1; sh.AddAmbientLight(new Color(0.20f, 0.21f, 0.235f) * air); sh.AddDirectionalLight(Vector3.up, new Color(0.5f, 0.55f, 0.62f), 0.25f * air);
            RenderSettings.fog = false; RenderSettings.ambientProbe = sh; RenderSettings.reflectionIntensity = 0.45f; Lit(); foreach (var l in lamps) l.enabled = true;
            cam.Render();
            foreach (var l in lamps) l.enabled = false; foreach (var l in off) l.enabled = true;
            RenderSettings.fog = fog; RenderSettings.ambientMode = mode; RenderSettings.ambientSkyColor = sky; RenderSettings.ambientProbe = probe; RenderSettings.ambientIntensity = power; RenderSettings.reflectionIntensity = shine;
        }
    }
}
