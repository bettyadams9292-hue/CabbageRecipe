using System.Collections.Generic;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Draws a dog: its breed's model and coat, the clip for what the sim says it's doing, its gait matched to its speed
    /// so the paws don't slide, its head turned to what it's watching, its size and build for its age, and its collar
    /// or harness. Added to FightWorld like any fighter's view.
    /// </summary>
    public sealed class DogView : FighterView
    {
        sealed class Clip { public int i; public float seconds, speed, w, want, t; public bool loop; public float[] snarl; }

        static readonly string[] Gaits = { "idle", "walk", "trot", "run" };
        readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] playables;
        Transform model, neck1, neck2, head, jaw, tongue, pelvis, chest;
        readonly Transform[] ears = new Transform[2], fore = new Transform[2], hind = new Transform[2];
        readonly List<(SkinnedMeshRenderer smr, int puppy, int snarl)> skins = new List<(SkinnedMeshRenderer, int, int)>();
        GameObject collar, harness;
        float foreH, hindH, pelvisH, yaw, speed, phase, barkT = 9, lookYaw, lookPitch;
        string lastAct;
        /// <summary>0..1, how out of breath it is: it pants after a run, mouth open, and shuts it once it's got its breath back.</summary>
        float puffed;
        float actT, panting;

        /// <summary>Its age's build (1s are a grown dog).</summary>
        public DogGrowth growth = new DogGrowth { months = 99, size = 1, head = 1, legs = 1, muzzle = 1, ears = 1 };
        /// <summary>Where a lead clips on.</summary>
        public Transform CollarRing { get; private set; }
        public Transform HarnessRing { get; private set; }
        public Transform Ring => Harness ? HarnessRing : CollarRing;
        public Transform Chest => chest;
        public Transform Pelvis => pelvis;
        public Transform Neck => neck2;
        public Transform Head => head;
        public float GroundY { get; private set; }
        /// <summary>The clip it's showing most, for tests.</summary>
        public string Showing { get; private set; }
        public float Size => transform.localScale.x;

        bool wearsHarness;
        public bool Harness
        {
            get => wearsHarness;
            set { wearsHarness = value; if (harness != null) harness.SetActive(value); if (collar != null) collar.SetActive(true); }
        }

        /// <summary>Whether this breed's model is in the game yet.</summary>
        public static bool Has(DogBreed b) => Resources.Load<GameObject>(Path(b.model)) != null;
        static string Path(string m) => "Dogs/" + m + "/" + m;

        public static DogView Create(Fighter f, Color strap)
        {
            var b = f.dog.breed;
            var prefab = Resources.Load<GameObject>(Path(b.model));
            if (prefab == null) { Debug.LogWarning("[dogs] no model for " + b.id); return null; }
            var go = new GameObject(f.name);
            var v = go.AddComponent<DogView>();
            v.fighter = f;
            v.yaw = f.fwd.Yaw * Mathf.Rad2Deg;
            v.Build(prefab, b, f.dog.coat, strap);
            return v;
        }

        // ------------------------------------------------------------ materials, shared by every dog with that coat

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material Lit(string key, System.Action<Material> set)
        {
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = key };
            set(m);
            return mats[key] = m;
        }
        static Material Plain(string key, Color c, float smooth, float metal = 0) => Lit(key, m => { m.color = c; m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal); });

        static Material Coat(string model, string coat) => Lit("coat:" + model + ":" + coat, m =>
        {
            Texture2D T(string n) => Resources.Load<Texture2D>("Dogs/" + model + "/" + model + "_" + n);
            m.SetTexture("_BaseMap", T(coat));
            var n = T("normal");
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            var s = T("surface");
            if (s != null)
            {
                m.SetTexture("_MetallicGlossMap", s); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetTexture("_OcclusionMap", s); m.EnableKeyword("_OCCLUSIONMAP");
            }
            m.SetFloat("_Smoothness", 0.75f);
        });

        public static Material Strap(Color c) => Plain("strap:" + ColorUtility.ToHtmlStringRGB(c), c, 0.32f);
        public static Material Metal => Plain("metal", new Color(0.72f, 0.70f, 0.66f), 0.75f, 1);

        // ------------------------------------------------------------ building it

        void Build(GameObject prefab, DogBreed b, string coat, Color strap)
        {
            var go = Instantiate(prefab, transform, false);
            model = go.transform;
            Transform B(string n) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; Debug.LogWarning("[dogs] " + b.id + " has no " + n); return model; }
            pelvis = B("pelvis"); chest = B("chest"); neck1 = B("neck1"); neck2 = B("neck2"); head = B("head"); jaw = B("jaw"); tongue = B("tongue");
            for (int i = 0; i < 2; i++) { var s = i == 0 ? "_L" : "_R"; ears[i] = B("ear1" + s); fore[i] = B("upperarm" + s); hind[i] = B("thigh" + s); }
            // Unity brings the model in facing back the way; a dog looks along +Z like everyone else.
            if (transform.InverseTransformPoint(head.position).z < transform.InverseTransformPoint(pelvis.position).z) model.localRotation = Quaternion.Euler(0, 180, 0);
            float H(Transform t) => model.InverseTransformPoint(t.position).y;
            foreH = H(fore[0]); hindH = H(hind[0]); pelvisH = H(pelvis);

            var skin = new[] { Coat(b.model, coat), Plain("dog mouth", new Color(0.16f, 0.045f, 0.045f), 0.55f), Plain("dog teeth", new Color(0.86f, 0.82f, 0.70f), 0.6f), Plain("dog tongue", new Color(0.70f, 0.32f, 0.32f), 0.6f) };
            var lods = new Renderer[3];
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool c = smr.name.EndsWith("_collar"), h = smr.name.EndsWith("_harness");
                if (c || h) smr.sharedMaterials = new[] { Strap(strap), Metal };
                else
                {
                    smr.sharedMaterials = skin;
                    for (int l = 0; l < 3; l++) if (smr.name.EndsWith("_LOD" + l)) lods[l] = smr;
                }
                if (c) collar = smr.gameObject;
                if (h) harness = smr.gameObject;
                skins.Add((smr, Shape(smr, "puppy"), Shape(smr, "snarl")));
            }
            if (lods[0] != null && lods[1] != null && lods[2] != null)
            {
                var g = go.GetComponent<LODGroup>();
                if (g == null) g = go.AddComponent<LODGroup>();
                g.SetLODs(new[] { new LOD(0.16f, new[] { lods[0] }), new LOD(0.05f, new[] { lods[1] }), new LOD(0.006f, new[] { lods[2] }) });
                g.RecalculateBounds();
            }

            var info = JObject.Parse(Resources.Load<TextAsset>(Path(b.model) + "_clips").text);
            Transform RingAt(string key, Transform bone)
            {
                var r = new GameObject(key).transform;
                r.position = transform.TransformPoint(new Vector3(0, (float)info[key][1], (float)info[key][0]));
                r.SetParent(bone, true);
                return r;
            }
            CollarRing = RingAt("collarRing", neck1);
            HarnessRing = RingAt("harnessRing", chest);
            Harness = false;

            var an = go.GetComponent<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("dog");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var all = Resources.LoadAll<AnimationClip>(Path(b.model));
            var byName = new Dictionary<string, AnimationClip>();
            foreach (var c in all) if (!c.name.StartsWith("__")) byName[c.name] = c;
            playables = new AnimationClipPlayable[byName.Count];
            mixer = AnimationMixerPlayable.Create(graph, byName.Count);
            int k = 0;
            foreach (var kv in byName)
            {
                var j = info["clips"][kv.Key];
                playables[k] = AnimationClipPlayable.Create(graph, kv.Value);
                playables[k].SetApplyFootIK(false);
                playables[k].SetSpeed(0);
                graph.Connect(playables[k], 0, mixer, k);
                clips[kv.Key] = new Clip { i = k, seconds = kv.Value.length, loop = j != null && (bool)j["loop"], speed = j != null ? (float)j["speed"] : 0, snarl = j?["snarl"]?.ToObject<float[]>() ?? new float[1] };
                k++;
            }
            AnimationPlayableOutput.Create(graph, "dog", an).SetSourcePlayable(mixer);
            graph.Play();
            clips["idle"].w = 1;
        }

        static int Shape(SkinnedMeshRenderer s, string n)
        {
            for (int i = 0; i < s.sharedMesh.blendShapeCount; i++) if (s.sharedMesh.GetBlendShapeName(i).EndsWith(n)) return i;
            return -1;
        }

        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }

        /// <summary>One bark, now.</summary>
        public void Bark() => barkT = 0;

        /// <summary>Something's caught its attention. ears: 1 pricked, 0 easy, -1 flat back.</summary>
        public void Attend(Vector3? at, float ears) { attend = at; earWant = ears; }
        Vector3? attend;
        float earWant, earNow;
        /// <summary>How tall it stands at the shoulder, grown.</summary>
        public float Height => foreH;

        // ------------------------------------------------------------ every frame

        public override void Render(float alpha, float groundY, float dt)
        {
            var f = fighter;
            var d = f.dog;
            GroundY = groundY;
            var p = Vector3.Lerp(GameData.ToUnity(f.prevPos), GameData.ToUnity(f.pos), alpha);
            p.y += groundY;
            transform.position = p;
            transform.localScale = Vector3.one * growth.size;
            yaw = Mathf.LerpAngle(yaw, (f.yawOverride ?? f.fwd.Yaw) * Mathf.Rad2Deg, 1 - Mathf.Exp(-14 * dt));
            transform.rotation = Quaternion.Euler(0, yaw, 0);

            var moved = dt > 0 ? new Vector3(f.pos.x - f.prevPos.x, 0, f.pos.z - f.prevPos.z) / K.DT : Vector3.zero;
            if (f.hitstop > 0) moved = Vector3.zero;
            if (moved.magnitude > 15) moved = Vector3.zero;   // put somewhere, not walked there
            float along = Vector3.Dot(moved, transform.forward);
            float v = moved.magnitude * (along < -0.25f * moved.magnitude ? -1 : 1);
            speed = Mathf.Lerp(speed, v, 1 - Mathf.Exp(-12 * dt));
            barkT += dt;

            foreach (var c in clips.Values) c.want = 0;
            float fade = Pick(f, d, dt);
            Showing = null;
            float total = 0, best = 0;
            foreach (var kv in clips)
            {
                var c = kv.Value;
                c.w = Mathf.MoveTowards(c.w, c.want, dt / Mathf.Max(0.01f, fade));
                total += c.w;
                if (c.w > best) { best = c.w; Showing = kv.Key; }
            }
            float snarl = 0;
            foreach (var c in clips.Values)
            {
                float w = total > 0 ? c.w / total : 0;
                mixer.SetInputWeight(c.i, w);
                if (w <= 0) continue;
                float t = c.loop ? Mathf.Repeat(c.t, 1) : Mathf.Clamp01(c.t);
                playables[c.i].SetTime(Mathf.Min(t, 0.9999f) * c.seconds);
                snarl += w * c.snarl[Mathf.Min(c.snarl.Length - 1, (int)(t * c.snarl.Length))];
            }
            graph.Evaluate(0);
            Grow();
            Look(f, d, dt);
            foreach (var s in skins)
            {
                if (s.puppy >= 0) s.smr.SetBlendShapeWeight(s.puppy, Mathf.Clamp01((1 - growth.muzzle) / 0.3f) * 100);
                if (s.snarl >= 0) s.smr.SetBlendShapeWeight(s.snarl, Mathf.Clamp01(snarl) * 100);
            }
        }

        void Want(string n, float w, float t) { if (clips.TryGetValue(n, out var c)) { c.want = w; c.t = t; } }

        /// <summary>Which clips, how much of each and where in them. Returns how long to fade between, in seconds.</summary>
        float Pick(Fighter f, DogBody d, float dt)
        {
            string act = null;
            switch (f.state)
            {
                case "attack": act = "lunge"; break;
                case "bite": act = "hold"; break;
                case "knockdown": act = "down"; break;
                case "getup": act = "getup"; break;
                case "hitstun": case "stagger": case "guardbreak": case "parried": case "blockstun": act = "hit"; break;
            }
            bool still = Mathf.Abs(speed) < 0.22f;
            if (act == null && still)
            {
                if (d.mode == "warn") act = "growl";
                else if (d.mode == "behind") act = "growl";
                else if (d.pet != null && d.pet.doing != null && (d.pet.errand == null || d.pet.arrived) && clips.ContainsKey(d.pet.doing)) act = d.pet.doing;
                if (barkT < clips["bark"].seconds && (act == null || act == "growl" || act == "idle")) act = "bark";
            }
            if (act != lastAct) { lastAct = act; actT = 0; }
            actT += dt;

            if (act != null)
            {
                var c = clips[act];
                float t = act == "bark" ? barkT / c.seconds : actT / c.seconds, fade = 0.16f;
                if (act == "lunge" && f.move != null)
                {
                    // Its feet leave the ground as the sim starts it, and its jaws shut as it can hurt you.
                    var m = f.move; float n = m.frame;
                    t = n < m.startup ? Mathf.Lerp(0.10f, 0.54f, n / m.startup) : n < m.startup + m.active ? Mathf.Lerp(0.54f, 0.68f, (n - m.startup) / m.active) : Mathf.Lerp(0.68f, 1, (n - m.startup - m.active) / m.recovery);
                    fade = 0.08f;
                }
                else if (act == "hit") { t = f.stateFrame / (float)Mathf.Max(14, f.stateDuration); fade = 0.05f; }
                else if (act == "down") { t = f.stateFrame / 26f; fade = 0.07f; }
                else if (act == "getup") t = f.stateFrame / (float)Mathf.Max(1, f.stateDuration);
                else if (act == "sit" || act == "lie" || act == "sleep") fade = 0.55f;
                else if (act == "eat" || act == "drink" || act == "sniff") fade = 0.35f;
                Want(act, 1, t);
                return fade;
            }

            // Its gait: the two clips either side of its speed, in step, the stride as long as the ground it covers.
            float scale = growth.size * growth.legs, v = Mathf.Abs(speed);
            bool low = d.mode == "circle" || d.mode == "warn" || d.mode == "backoff";
            float[] at = { 0, clips["walk"].speed * scale, clips["trot"].speed * scale, clips["run"].speed * scale };
            int hi = 1;
            while (hi < 3 && v > at[hi]) hi++;
            float k = Mathf.Clamp01((v - at[hi - 1]) / (at[hi] - at[hi - 1]));
            // A walk doesn't fade out into standing until it's nearly stopped.
            if (hi == 1) k = Mathf.Clamp01(k * 2.2f);
            string Name(int g) => g == 1 && low ? "stalk" : g == 3 && d.mode == "off" ? "flee" : Gaits[g];
            float Stride(int g) { var c = clips[Name(g)]; return Mathf.Max(0.05f, c.speed * scale * c.seconds); }
            float stride = hi == 1 ? Stride(1) : Mathf.Lerp(Stride(hi - 1), Stride(hi), k);
            phase = Mathf.Repeat(phase + speed / stride * dt, 1);
            if (hi == 1) Want("idle", 1 - k, Time.time / clips["idle"].seconds + f.id * 0.37f); else Want(Name(hi - 1), 1 - k, phase);
            Want(Name(hi), k, phase);
            return 0.18f;
        }

        /// <summary>Its age: a puppy's big head, short legs and small ears, on the same skeleton, paws kept on the ground.</summary>
        void Grow()
        {
            var g = growth;
            float drop = (1 - g.legs) * (foreH + hindH) / 2;
            for (int i = 0; i < 2; i++)
            {
                fore[i].localScale = Vector3.one * (1 - drop / foreH);
                hind[i].localScale = Vector3.one * (1 - drop / hindH);
                ears[i].localScale = Vector3.one * g.ears;
            }
            head.localScale = Vector3.one * g.head;
            // Lying down there's less leg under it to lose.
            float up = Mathf.Clamp01(model.InverseTransformPoint(pelvis.position).y / pelvisH);
            model.localPosition = new Vector3(0, -drop * up, 0);
        }

        void Look(Fighter f, DogBody d, float dt)
        {
            float wantYaw = 0, wantPitch = 0;
            bool free = Showing == "idle" || Showing == "sit" || Showing == "lie" || Showing == "growl" || Showing == "walk" || Showing == "trot" || Showing == "stalk" || Showing == "bark";
            if (free && (attend != null || d.watching != null))
            {
                var to = (attend ?? GameData.ToUnity(d.watching.pos) + Vector3.up * (GroundY + 1.45f)) - head.position;
                var local = transform.InverseTransformDirection(to);
                float y = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                // At heel it checks on you now and again; it doesn't stare.
                bool now = attend != null || d.pet == null || d.mode == "behind" || Mathf.PerlinNoise(Time.time * 0.25f, f.id) > 0.52f;
                if (now && Mathf.Abs(y) < 125) { wantYaw = Mathf.Clamp(y, -72, 72); wantPitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg * 0.6f, -32, 12); }
            }
            float e = 1 - Mathf.Exp(-5 * dt);
            lookYaw = Mathf.Lerp(lookYaw, wantYaw, e);
            lookPitch = Mathf.Lerp(lookPitch, wantPitch, e);
            void Turn(Transform b, float share) => b.rotation = Quaternion.AngleAxis(lookYaw * share, transform.up) * Quaternion.AngleAxis(lookPitch * share, transform.right) * b.rotation;
            Turn(neck1, 0.3f); Turn(neck2, 0.3f); Turn(head, 0.4f);
            earNow = Mathf.Lerp(earNow, d.mode == "warn" || d.mode == "behind" ? -0.6f : earWant, 1 - Mathf.Exp(-9 * dt));
            if (Mathf.Abs(earNow) > 0.01f) foreach (var ear in ears) ear.rotation = Quaternion.AngleAxis(earNow > 0 ? earNow * 10 : earNow * 38, transform.right) * ear.rotation;
            puffed = Mathf.Clamp01(puffed + (Mathf.Abs(speed) > 2.6f * growth.size ? dt / 9 : -dt / 25));
            float pant = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.12f, 0.55f, puffed)) * (free && Showing != "growl" && Showing != "bark" && Showing != "stalk" ? 1 : 0);
            panting = Mathf.MoveTowards(panting, pant, dt * 2.5f);
            if (panting > 0)
            {
                float breath = Mathf.Sin(Time.time * 2 * Mathf.PI * 3.1f + f.id);
                jaw.rotation = Quaternion.AngleAxis(panting * (11 + 3.5f * breath), transform.right) * jaw.rotation;
                tongue.rotation = Quaternion.AngleAxis(panting * (-6 + 3 * breath), transform.right) * tongue.rotation;
            }
            // Barking on the move: just the jaw.
            if (barkT < 0.35f && Showing != "bark") jaw.rotation = Quaternion.AngleAxis(26 * Mathf.Sin(Mathf.PI * barkT / 0.35f), transform.right) * jaw.rotation;
        }
    }
}
