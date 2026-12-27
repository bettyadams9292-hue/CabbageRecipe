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
    public sealed partial class DogView : FighterView
    {
        sealed class Clip { public int i; public float seconds, speed, w, want, t; public bool loop; public float[] snarl; }

        int gait = 1;
        /// <summary>Its size against the shepherd's: a smaller dog breaks into a trot sooner.</summary>
        float trotAt = 1;
        readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] playables;
        Transform model, neck1, neck2, head, jaw, tongue, pelvis, chest;
        readonly Transform[] ears = new Transform[2], fore = new Transform[2], hind = new Transform[2];
        readonly Transform[] eyes = new Transform[2], tail = new Transform[4];
        readonly List<(SkinnedMeshRenderer smr, int puppy, int snarl, int blink, int breath, int foldL, int foldR)> skins = new List<(SkinnedMeshRenderer, int, int, int, int, int, int)>();
        readonly Quaternion[] eyeRest = new Quaternion[2];
        Quaternion facing = Quaternion.identity;
        float turnRate, turnPhase, turnDegrees = 48, lean, tailAt, tailV, eyeYaw, eyePitch, glance, glanceT, blinkT, blinkIn = 2, lids, breathPhase;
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
        public Transform Belly { get; private set; }
        public Transform Head => head;
        public Transform Fore(int side) => fore[side];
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
            // The sun glints on its nose and lips; the sky isn't mirrored, or it would shine blue inside its mouth.
            m.SetFloat("_EnvironmentReflections", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        });

        /// <summary>How many layers of fur a dog has close up, and from a little further off. 0 turns it off.</summary>
        public static int FurNear = 16, FurMid = 5;

        /// <summary>The layers of fur over a coat: the same picture, each layer further out along the hairs.</summary>
        static Material[] Fur(string model, string coat, int layers)
        {
            var map = Resources.Load<Texture2D>("Dogs/" + model + "/" + model + "_fur");
            var about = Resources.Load<TextAsset>("Dogs/" + model + "/" + model + "_fur_about");
            var shader = Resources.Load<Shader>("Dogs/fur/Fur");
            if (map == null || about == null || shader == null || layers < 2) return new Material[0];
            var j = JObject.Parse(about.text);
            float longest = (float)j["longest"], texel = (float)j["texel"], cell = Mathf.Lerp(0.75f, 1.25f, longest / 0.026f);
            var all = new Material[layers];
            for (int i = 0; i < layers; i++)
            {
                string key = "fur:" + model + ":" + coat + ":" + layers + ":" + i;
                if (!mats.TryGetValue(key, out var m) || m == null)
                {
                    m = new Material(shader) { name = key };
                    m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Dogs/" + model + "/" + model + "_" + coat));
                    m.SetTexture("_FurMap", map); m.SetTexture("_SurfaceMap", Resources.Load<Texture2D>("Dogs/" + model + "/" + model + "_surface"));
                    if (i == 0) m.SetTexture("_BumpMap", Resources.Load<Texture2D>("Dogs/" + model + "/" + model + "_normal"));
                    m.SetTexture("_Strands", Resources.Load<Texture2D>("Dogs/fur/fur_strands"));
                    m.SetFloat("_Layer", i / (layers - 1f));
                    m.SetFloat("_Root", Mathf.Lerp(0.88f, 0.66f, Mathf.InverseLerp(0.006f, 0.024f, longest)));
                    m.SetFloat("_Length", longest);
                    m.SetFloat("_Flat", (float)j["flat"]);
                    m.SetFloat("_Tiles", Mathf.Round(4096 * texel / (128 * cell)));
                    m.renderQueue = 2470 + i;
                    mats[key] = m;
                }
                all[i] = m;
            }
            return all;
        }

        static Material Eye(string colour)
        {
            string key = "eye:" + colour; if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Resources.Load<Shader>("Dogs/fur/Eye")) { name = key }; m.SetTexture("_BaseMap", Resources.Load<Texture2D>("Dogs/fur/eye_" + colour)); return mats[key] = m;
        }

        /// <summary>What a dog's body is drawn with, piece by piece, at a level of detail; then the fur.</summary>
        public static Material[] Skins(string model, string coat, JObject info, int lod)
        {
            string look = coat == "blue" || coat == "grey" || coat == "grey_white" ? "grey" : coat == "chocolate" ? "amber" : "brown";
            Material Part(string n) => n switch
            {
                "Coat" => Coat(model, coat),
                "Mouth" => Plain("dog mouth", new Color(0.15f, 0.05f, 0.05f), 0.5f),
                "Teeth" => Plain("dog teeth", new Color(0.86f, 0.82f, 0.70f), 0.72f),
                "Tongue" => Plain("dog tongue", new Color(0.72f, 0.34f, 0.35f), 0.68f),
                "Eye" => Eye(look),
                "Lid" => Plain("dog lid", new Color(0.045f, 0.035f, 0.032f), 0.7f),
                _ => Plain("dog whisker", new Color(0.24f, 0.22f, 0.20f), 0.4f),
            };
            var its = new List<Material>();
            foreach (var part in info["parts"][lod]) its.Add(Part((string)part));
            // The coat is the last piece, and any material past the last draws that piece again: the fur.
            its.AddRange(Fur(model, coat, lod == 0 ? FurNear : lod == 1 ? FurMid : 0));
            return its.ToArray();
        }

        static Texture2D GearMap(string n) => Resources.Load<Texture2D>("Dogs/gear/" + n);
        static void Woven(Material m, string n, Color c, float smooth)
        {
            m.SetTexture("_BaseMap", GearMap(n)); m.SetTexture("_BumpMap", GearMap(n + "_normal")); m.EnableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
        }
        /// <summary>Stitched nylon webbing in a colour. (Black webbing isn't quite black.)</summary>
        public static Material Strap(Color c) => Lit("strap:" + ColorUtility.ToHtmlStringRGB(c), m => Woven(m, "web", new Color(c.r * 1.2f + 0.02f, c.g * 1.2f + 0.02f, c.b * 1.2f + 0.02f), 0.34f));
        public static Material Pad => Lit("dog pad", m => Woven(m, "pad", new Color(0.075f, 0.075f, 0.08f), 0.22f));
        public static Material Trim => Plain("dog trim", new Color(0.035f, 0.035f, 0.038f), 0.55f);
        public static Material Metal => Lit("metal", m =>
        {
            m.SetColor("_BaseColor", new Color(0.50f, 0.49f, 0.47f)); m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 0.70f);
            var s = GearMap("metal"); if (s != null) { m.SetTexture("_MetallicGlossMap", s); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        });
        public static Material[] GearSkins(JObject info, int which, Color strap)
        {
            var its = new List<Material>();
            foreach (var n in info["gear"][which]) its.Add((string)n switch { "Metal" => Metal, "Pad" => Pad, "Trim" => Trim, "Leather" => Leather(strap), _ => Strap(strap) });
            return its.ToArray();
        }

        // ------------------------------------------------------------ building it

        void Build(GameObject prefab, DogBreed b, string coat, Color strap)
        {
            var go = Instantiate(prefab, transform, false);
            model = go.transform;
            Transform B(string n) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; Debug.LogWarning("[dogs] " + b.id + " has no " + n); return model; }
            pelvis = B("pelvis"); chest = B("chest"); neck1 = B("neck1"); neck2 = B("neck2"); Belly = B("spine2"); head = B("head"); jaw = B("jaw"); tongue = B("tongue");
            for (int i = 0; i < 2; i++) { var s = i == 0 ? "_L" : "_R"; ears[i] = B("ear1" + s); eyes[i] = B("eye" + s); fore[i] = B("upperarm" + s); hind[i] = B("thigh" + s); }
            for (int i = 0; i < 4; i++) tail[i] = B("tail" + (i + 1));
            // Unity brings the model in facing back the way; a dog looks along +Z like everyone else.
            if (transform.InverseTransformPoint(head.position).z < transform.InverseTransformPoint(pelvis.position).z) model.localRotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < 2; i++) eyeRest[i] = eyes[i].localRotation;
            facing = model.localRotation;
            float H(Transform t) => model.InverseTransformPoint(t.position).y;
            foreH = H(fore[0]); hindH = H(hind[0]); pelvisH = H(pelvis);

            var info = JObject.Parse(Resources.Load<TextAsset>(Path(b.model) + "_clips").text);
            hood = Hood(b.model);
            FindPaws(B, info["hindTip"]);
            if (info["knee"] is JArray kn && kn.Count == 2) { kneeOpen = (float)kn[0] - 25; kneeShut = (float)kn[1]; }
            satBy = (float?)info["sat"] ?? satBy; upBy = (float?)info["up"] ?? upBy;
            var lods = new Renderer[3];
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool c = smr.name.EndsWith("_collar"), h = smr.name.EndsWith("_harness");
                if (c || h) smr.sharedMaterials = GearSkins(info, c ? 0 : 1, strap);
                else
                {
                    int l = smr.name[smr.name.Length - 1] - '0';
                    lods[l] = smr;
                    smr.sharedMaterials = Skins(b.model, coat, info, l);
                }
                if (c) collar = smr.gameObject;
                if (h) harness = smr.gameObject;
                skins.Add((smr, Shape(smr, "puppy"), Shape(smr, "snarl"), Shape(smr, "blink"), Shape(smr, "breath"), Shape(smr, "fold_L"), Shape(smr, "fold_R")));
            }
            if (lods[0] != null && lods[1] != null && lods[2] != null)
            {
                var g = go.GetComponent<LODGroup>();
                if (g == null) g = go.AddComponent<LODGroup>();
                g.SetLODs(new[] { new LOD(0.16f, new[] { lods[0] }), new LOD(0.05f, new[] { lods[1] }), new LOD(0.006f, new[] { lods[2] }) });
                g.RecalculateBounds();
            }

            var stood = Fitted(); FindSwingers(B, info);
            Transform RingAt(string key, Transform bone)
            {
                var r = new GameObject(key).transform;
                r.position = transform.TransformPoint(new Vector3(0, (float)info[key][1], (float)info[key][0]));
                r.SetParent(bone, true);
                return r;
            }
            CollarRing = RingAt("collarRing", collarRing != null ? collarRing.bone : neck1);
            HarnessRing = RingAt("harnessRing", harnessRing != null ? harnessRing.bone : chest);
            foreach (var (t, at, turn) in stood) { t.localPosition = at; t.localRotation = turn; }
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
            trotAt = Mathf.Clamp(clips["walk"].speed / 0.80f, 0.6f, 1.3f);
            turnDegrees = (float?)info["clips"]["turn"]?["degrees"] ?? 48;
        }

        static int Shape(SkinnedMeshRenderer s, string n)
        {
            for (int i = 0; i < s.sharedMesh.blendShapeCount; i++) if (s.sharedMesh.GetBlendShapeName(i).EndsWith(n)) return i;
            return -1;
        }

        void OnDestroy() { seen?.Done(); if (graph.IsValid()) graph.Destroy(); }

        /// <summary>One bark, now.</summary>
        public void Bark() => barkT = 0;

        /// <summary>Something's caught its attention. ears: 1 pricked, 0 easy, -1 flat back.</summary>
        public void Attend(Vector3? at, float ears) { attend = at; earWant = ears; }
        Vector3? attend;
        float earWant, earNow; readonly float[] earTurn = new float[2];
        /// <summary>How tall it stands at the shoulder, grown.</summary>
        public float Height => foreH;

        // ------------------------------------------------------------ every frame

        public override void Render(float alpha, float groundY, float dt)
        {
            var f = fighter;
            var d = f.dog;
            // Up and down a kerb it steps, not jumps.
            Lie(ref groundY, out float tilt);
            groundAt = Mathf.Abs(groundY - groundAt) > 0.6f || dt <= 0 ? groundY : Mathf.Lerp(groundAt, groundY, 1 - Mathf.Exp(-(deck != null ? 60 : 16) * dt));
            GroundY = groundY = groundAt; tilted = tilt;
            var p = Vector3.Lerp(GameData.ToUnity(f.prevPos), GameData.ToUnity(f.pos), alpha);
            p.y += groundY + air;
            transform.position = p;
            transform.localScale = Vector3.one * growth.size;
            // It has to step round, so it comes about no faster than its feet can; a lunge it throws itself into.
            float to = Mathf.DeltaAngle(yaw, (f.yawOverride ?? f.fwd.Yaw) * Mathf.Rad2Deg) * (1 - Mathf.Exp(-14 * dt));
            float most = (f.state == "attack" || f.state == "bite" ? 1400 : Mathf.Abs(speed) < 0.4f ? 300 : 520) * dt;
            to = Mathf.Clamp(to, -most, most);
            // Bent in and out of poles or along a plank, it's told exactly how it lies.
            if (steered && f.yawOverride.HasValue) to = Mathf.DeltaAngle(yaw, f.yawOverride.Value * Mathf.Rad2Deg);
            yaw += to;
            if (dt > 0) turnRate = Mathf.Lerp(turnRate, Mathf.Clamp(to / dt, -500, 500), 1 - Mathf.Exp(-12 * dt));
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
            // Nose on the ground: its head comes up in its own time, whatever it's off to do next. Not if it's been hit, or it's going for somebody.
            if (lastAct == "sniff" || lastAct == "eat" || lastAct == "drink" || lastAct == "dig" || lastAct == "pickup") noseUp = 0.5f;
            else if (noseUp > 0) { noseUp = Mathf.Max(noseUp - dt, Down() > 0.01f ? 0.01f : 0); if (lastAct != "lunge" && lastAct != "hold" && lastAct != "hit" && lastAct != "down" && lastAct != "jump") fade = Mathf.Max(fade, 0.5f); }
            Showing = null;
            float total = 0, best = 0, step = dt / Mathf.Max(0.01f, fade), rise = 1, fall = 1;
            if (noseUp > 0)
            {
                // Walk, turn and stand all come in at once: between them no faster than the sniffing goes out, or its head's flung up.
                float had = 0, gone = 0, due = 0; foreach (var c in clips.Values) had += c.w;
                if (had > 0.01f) foreach (var c in clips.Values) c.w /= had;
                foreach (var c in clips.Values) if (c.w > c.want) gone += Mathf.Min(step, c.w - c.want); else due += Mathf.Min(step, c.want - c.w);
                if (due > gone) rise = gone / due; else if (gone > 0) fall = due / gone;
            }
            foreach (var kv in clips)
            {
                var c = kv.Value;
                c.w = Mathf.MoveTowards(c.w, c.want, c.want > c.w ? step * rise : step * fall);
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
            for (int i = 0; i < 2; i++) if (eyes[i] != model) eyes[i].localRotation = eyeRest[i];   // no clip moves them, so nothing else puts them back
            Grow();
            Swing(dt);
            Bend(dt);
            Plant(moved, dt);
            Look(f, d, dt);
            Breathe(snarl, dt);
            SwingGear(dt);
            float chestful = (0.5f - 0.5f * Mathf.Cos(breathPhase * 2 * Mathf.PI)) * Mathf.Lerp(0.6f, 1, puffed);
            float foldL = Shut(2), foldR = Shut(3);
            foreach (var s in skins)
            {
                if (s.foldL >= 0) s.smr.SetBlendShapeWeight(s.foldL, foldL * 100);
                if (s.foldR >= 0) s.smr.SetBlendShapeWeight(s.foldR, foldR * 100);
                if (s.blink >= 0) s.smr.SetBlendShapeWeight(s.blink, lids * 100);
                if (s.breath >= 0) s.smr.SetBlendShapeWeight(s.breath, chestful * 100);
                if (s.puppy >= 0) s.smr.SetBlendShapeWeight(s.puppy, Mathf.Clamp01((1 - growth.muzzle) / 0.3f) * 100);
                if (s.snarl >= 0) s.smr.SetBlendShapeWeight(s.snarl, Mathf.Clamp01(snarl) * 100);
            }
        }

        float kneeOpen = 90, kneeShut = 42, satBy = 0.42f, upBy = 0.52f;
        /// <summary>How far shut a back leg is, 0..1: its thigh and shin squash together into one round haunch.</summary>
        float Shut(int i)
        {
            var p = paws[i]; if (p == null) return 0;
            return Mathf.InverseLerp(kneeOpen, kneeShut, Vector3.Angle(p.a.position - p.b.position, p.c.position - p.b.position));
        }

        // ------------------------------------------------------------ up, sat or lying, and getting from one to another

        /// <summary>0 on its feet, 1 sat, 2 lying.</summary>
        int posture;
        string shift; float shiftT, shiftEnd, shiftFade; int shiftTo;
        /// <summary>How quick it is to get up and down: an old dog takes its time.</summary>
        public float spry = 1;
        /// <summary>You're off, and it's not to be left behind.</summary>
        public bool hurry;
        /// <summary>It's sat or lying, or not far enough up to walk yet.</summary>
        public bool Settled => posture != 0 && shift == null || shift != null && !(shiftTo == 0 && shiftT > ShiftFeet);
        /// <summary>Whether it's half way between, for tests.</summary>
        public string Shifting => shift;
        /// <summary>When its back end's up, getting up: from there it can walk off.</summary>
        float ShiftFeet => shift == "lieup" ? Mathf.Lerp(upBy, 1, hurry ? 0.36f : 0.60f) : hurry ? 0.45f : 0.60f;
        public bool Knows(string clip) => clips.ContainsKey(clip);
        static int PostureOf(string act) => act == "sit" || act == "scratch" ? 1 : act == "lie" || act == "rest" || act == "sleep" || act == "roll" ? 2 : 0;

        /// <summary>True while it's getting up or down.</summary>
        bool Shift(string act, float dt)
        {
            int want = PostureOf(act); bool off = want == 0 && (hurry || Mathf.Abs(speed) > 0.25f);
            if (shift == null)
            {
                if (want == posture || !clips.ContainsKey("sitdown")) { posture = want; return false; }
                shiftTo = want; shiftT = 0; shiftEnd = 1;
                if (posture == 0) shift = want == 1 ? "sitdown" : "liedown";
                else if (posture == 1) { shift = want == 0 ? "situp" : "liedown"; if (want == 2) shiftT = satBy; }
                else { shift = "lieup"; if (want == 1) shiftEnd = upBy; }
            }
            // It was only starting to go down: it thinks better of it.
            if (want == 0 && posture == 0 && shiftT < 0.22f) { shift = null; return false; }
            float quick = spry * (off ? shift == "lieup" ? 2.8f : 1.9f : want == 0 && shiftTo != 0 ? 1.7f : 1);
            shiftT += dt * quick / clips[shift].seconds;
            if (shiftT >= shiftEnd || shiftTo == 0 && off && shiftT > ShiftFeet + 0.12f) { posture = shiftTo; shift = null; return PostureOf(act) != posture && Shift(act, 0); }
            Want(shift, 1, shiftT);
            return true;
        }

        /// <summary>Its weight in a turn: it leans in as it runs, its body and neck go round first and its tail comes after.</summary>
        void Swing(float dt)
        {
            float round = turnRate * Mathf.Deg2Rad * speed / 9.81f;
            bool up = Showing != "down" && Showing != "getup" && Showing != "hit";
            lean = Mathf.Lerp(lean, up ? Mathf.Clamp(-Mathf.Atan(round) * Mathf.Rad2Deg * 0.75f, -13, 13) : 0, 1 - Mathf.Exp(-8 * dt));
            slope = Mathf.Lerp(slope, tilted, 1 - Mathf.Exp(-(deck != null ? 16 : 9) * dt));
            model.localRotation = Quaternion.Euler(slope, 0, lean) * facing;
            // The tail's a weight on a spring.
            float step = Mathf.Min(dt, 0.05f), goal = Mathf.Clamp(-turnRate * 0.13f, -34, 34);
            for (int i = 0; i < 2; i++) { tailV += ((goal - tailAt) * 90 - tailV * 9) * step / 2; tailAt += tailV * step / 2; }
            if (up) for (int i = 0; i < 4; i++) tail[i].rotation = Quaternion.AngleAxis(tailAt * (0.4f - 0.1f * i), transform.up) * tail[i].rotation;
        }

        float groundAt, slope, tilted;
        static FightWorld world;
        /// <summary>The ground under a point near it. Where there's none marked it's at 0, as FightWorld has it.</summary>
        static bool Marked => world != null && world.ground != 0;
        bool Uneven => Marked || seen != null || deck != null;
        /// <summary>The ground as it's drawn round it, where the game marks none. Only near enough to see.</summary>
        DogGround seen; float level;
        public DogGround Seen => seen;
        const float SEE = 28;
        public float Floor(Vector3 p) { float y = Bare(p); return deck != null ? Mathf.Max(y, deck(p)) : y; }
        float Bare(Vector3 p) => !Marked ? seen != null && seen.At(p, out float y) ? y : level : Physics.Raycast(new Vector3(p.x, transform.position.y + 1.2f, p.z), Vector3.down, out var h, 3, world.ground, QueryTriggerInteraction.Ignore) ? h.point.y : 0;

        /// <summary>The line of the ground from its back paws to its front: how high under its middle, and how it tips, degrees
        /// (+ is downhill). Over stairs that's the line of the flight, not each step.</summary>
        void Lie(ref float y, out float tilt)
        {
            tilt = 0;
            if (world == null) world = FindAnyObjectByType<FightWorld>();
            level = y;
            if (!Marked)
            {
                var cam = Camera.main; bool near = cam != null && (cam.transform.position - transform.position).sqrMagnitude < SEE * SEE;
                if (near) (seen ??= new DogGround()).Look(GameData.ToUnity(fighter.pos), transform.forward * speed, y); else if (seen != null) { seen.Done(); seen = null; }
            }
            if (!Uneven) return;
            float reach = 0.42f * growth.size, sum = 0, up = 0, across = 0; const int N = 4;
            var mid = Vector3.Lerp(GameData.ToUnity(fighter.prevPos), GameData.ToUnity(fighter.pos), 1);
            for (int i = -N; i <= N; i++) { float z = reach * i / N, at = Floor(mid + transform.forward * z); sum += at; up += z * at; across += z * z; }
            y = sum / (2 * N + 1);
            tilt = Mathf.Clamp(-Mathf.Atan(up / across) * Mathf.Rad2Deg, -36, 36);
        }

        /// <summary>Its breathing, quicker as it's worked, and its eyelids: a blink now and then, narrowed in a snarl, shut asleep.</summary>
        void Breathe(float snarl, float dt)
        {
            breathPhase = Mathf.Repeat(breathPhase + dt * Mathf.Lerp(Showing == "sleep" ? 0.22f : 0.36f, 2.6f, puffed), 1);
            blinkT += dt;
            if (blinkT > blinkIn + 0.20f) { blinkT = 0; blinkIn = Random.value < 0.15f ? 0.15f : Random.Range(1.6f, 6.5f); }
            float b = Mathf.Clamp01((blinkT - blinkIn) / 0.20f), blink = blinkT > blinkIn ? Mathf.Sin(Mathf.PI * Mathf.Sqrt(b)) : 0;
            float rest = Showing == "sleep" ? 1 : Showing == "yawn" ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(clips["yawn"].t)) * 0.95f : Showing == "roll" ? 0.6f : Showing == "tug" || Showing == "haul" || Showing == "hang" ? 0.3f : Showing == "lie" || Showing == "rest" ? 0.22f : Showing == "happy" ? 0.35f : Showing == "hit" ? 0.7f : 0.28f * Mathf.Clamp01(snarl);
            resting = Mathf.MoveTowards(resting, rest, dt * (Showing == "hit" ? 9 : 1.4f));
            // Something's got its attention: they lift.
            lids = Mathf.Max(resting, blink, hood * (1 - 0.6f * Mathf.Clamp01(earNow)));
        }
        float resting, hood, turning;
        /// <summary>Which way the lead's pulling its collar, and how hard (0..1).</summary>
        public Vector3 pull;
        Vector3 tug;
        /// <summary>How far its top lids sit over its eyes at rest: a bull breed's are heavy, and wide open it looks startled.</summary>
        public static float Hood(string model) => model == "staffie" || model == "pit_bull" || model == "xl_bully" ? 0.24f : model == "cane_corso" || model == "rottweiler" || model == "malinois" ? 0.16f : 0.09f;
        /// <summary>How shut its eyes are, 0..1; how far it's leaning, degrees. For tests.</summary>
        public float Lids => lids;
        public float Lean => lean;

        float noseUp;
        /// <summary>How much of it is still nose to the ground.</summary>
        float Down() { float w = 0; foreach (var n in Noses) if (clips.TryGetValue(n, out var c)) w += c.w; return w; }
        static readonly string[] Noses = { "sniff", "eat", "drink", "dig", "pickup" };
        /// <summary>What it's a mix of just now, for tests.</summary>
        public string Mix { get { string s = ""; foreach (var kv in clips) if (kv.Value.w > 0.004f) s += kv.Key + " " + kv.Value.w.ToString("0.00") + " "; return s; } }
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
            if (act == null && leap >= 0 && clips.ContainsKey("jump")) act = "jump";
            if (act == null && work != null && (work == "hang" || Mathf.Abs(speed) < 0.10f)) { string at = work == "tow" ? "strain" : work; if (at != "creep" && clips.ContainsKey(at)) act = at; }
            if (act == null && still)
            {
                if (d.mode == "warn") act = "growl";
                else if (d.mode == "behind") act = "growl";
                else if (d.pet != null && d.pet.doing != null && (d.pet.errand == null || d.pet.arrived) && clips.ContainsKey(d.pet.doing)) act = d.pet.doing;
                if (barkT < clips["bark"].seconds && (act == null || act == "growl" || act == "idle")) act = "bark";
            }
            // On its back it has to get itself the right way up again before anything else, quick if it's wanted.
            if (lastAct == "roll" && act != "roll" && posture == 2 && shift == null && act != "lunge" && act != "hold" && act != "hit" && act != "down" && act != "getup") { float over = actT / clips["roll"].seconds; if (over > 0.05f && over < 0.96f) { act = "roll"; actT += dt * (hurry ? 3 : 1.6f); } }
            // It gets up to turn round, and it's done turning before it sits.
            turning = Mathf.Abs(turnRate) > 14 ? 0.35f : turning - dt;
            if (turning > 0 && posture == 0 && shift == null && PostureOf(act) != 0) act = null;
            turnPhase = Mathf.Repeat(turnPhase - turnRate * dt / turnDegrees, 1);
            if (act == "idle" || act == "sit" && Mathf.Abs(turnRate) > 45) act = null;
            if (act == "lunge" || act == "hold" || act == "hit" || act == "down" || act == "getup" || act == "jump" || act == "hang" || act == "tug" || act == "strain") { posture = 0; shift = null; }
            else if (Shift(act, dt)) { if (lastAct != shift) shiftFade = lastAct == "sniff" || lastAct == "eat" || lastAct == "drink" || lastAct == "shake" ? 0.45f : 0.18f; lastAct = shift; actT = 0; return shiftFade; }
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
                else if (act == "jump") { t = leap; fade = 0.07f; }
                else if (act == "tug" || act == "hang" || act == "strain") fade = 0.22f;
                else if (act == "roll") fade = 0.5f;
                else if (act == "dig" || act == "greet" || act == "yawn" || act == "scuff" || act == "pickup") fade = 0.25f;
                else if (act == "sit") fade = 0.30f;
                else if (act == "lie" || act == "rest" || act == "sleep") fade = 0.9f;
                else if (act == "scratch" || act == "stretch") fade = 0.22f;
                else if (act == "eat" || act == "drink" || act == "sniff") fade = 0.35f;
                Want(act, 1, t);
                return fade;
            }

            // Its gait: one at a time, as a dog does, since two mixed would skate. The stride's as long as the ground it covers,
            // so any speed fits any gait; it changes up and down at different speeds, not to and fro between them.
            float scale = growth.size * growth.legs, v = Mathf.Abs(speed), size = scale * trotAt;
            bool low = d.mode == "circle" || d.mode == "warn" || d.mode == "backoff";
            if (gait < 2 && v > 1.25f * size) gait = 2; else if (gait == 2 && v < 1.0f * size) gait = 1;
            if (gait == 2 && v > 3.3f * size) gait = 3; else if (gait == 3 && v < 2.8f * size) gait = 2;
            string name = gait == 1 ? low ? "stalk" : "walk" : gait == 2 ? "trot" : d.mode == "off" ? "flee" : "run";
            // Pulling, being pulled, or under something: a gait of its own, whatever the speed.
            string own = work == "tug" ? "haul" : work == "tow" ? "pull" : work == "creep" ? "creep" : null;
            if (own != null && clips.ContainsKey(own)) name = own; else own = null;
            var g = clips[name];
            phase = Mathf.Repeat(phase + speed / Mathf.Max(0.05f, g.speed * scale * g.seconds) * dt, 1);
            // Standing, or coming about on the spot with its paws stepping round under it.
            float k = own != null ? Mathf.Clamp01((v - 0.02f) / 0.10f) : gait > 1 ? 1 : Mathf.Clamp01((v - 0.05f) / 0.25f);
            float spin = clips.ContainsKey("turn") ? Mathf.Clamp01((Mathf.Abs(turnRate) - 14) / 40) * (1 - k) : 0;
            Want(name, k, phase); Want("turn", spin, turnPhase);
            Want("idle", 1 - k - spin, Time.time / clips["idle"].seconds + f.id * 0.37f);
            if (own != null && !leapt) return 0.14f;
            if (spin > 0) return 0.09f;
            if (leapt) { leapt = leap >= 0; return 0.07f; }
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
            bool free = Showing == "idle" || Showing == "sit" || Showing == "lie" || Showing == "rest" || Showing == "sitdown" || Showing == "situp" || Showing == "growl" || Showing == "walk" || Showing == "trot" || Showing == "stalk" || Showing == "bark";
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
            // Round a corner its nose goes first.
            float lead = free ? Mathf.Clamp(turnRate * 0.08f, -22, 22) * (Showing == "idle" ? 0.5f : 1) : 0, nose = Mathf.Clamp(lookYaw + lead, -80, 80);
            void Turn(Transform b, float share) => b.rotation = Quaternion.AngleAxis(nose * share, transform.up) * Quaternion.AngleAxis(lookPitch * share, transform.right) * b.rotation;
            Turn(neck1, 0.3f); Turn(neck2, 0.3f); Turn(head, 0.4f);
            // The lead's gone tight: its neck gives that way, and it holds its head level against it.
            if (gape > 0.1f) jaw.rotation = Quaternion.AngleAxis(gape, transform.right) * jaw.rotation;
            tug = Vector3.Lerp(tug, pull, 1 - Mathf.Exp(-9 * dt));
            if (tug.sqrMagnitude > 0.0004f)
            {
                var give = Vector3.Cross(neck2.position - neck1.position, tug); float sink = 13 * Mathf.Min(1, tug.magnitude);
                var level = head.rotation; neck1.rotation = Quaternion.AngleAxis(sink, give.normalized) * neck1.rotation; head.rotation = Quaternion.Slerp(head.rotation, level, 0.7f);
            }
            // Its eyes get there before its head does; with nothing to watch they flick about.
            glanceT -= dt;
            if (glanceT < 0) { glanceT = Random.Range(0.5f, 2.6f); glance = Random.Range(-13f, 13f); }
            float quick = 1 - Mathf.Exp(-28 * dt);
            eyeYaw = Mathf.Lerp(eyeYaw, wantYaw != 0 ? Mathf.Clamp(wantYaw - lookYaw, -20, 20) : glance, quick);
            eyePitch = Mathf.Lerp(eyePitch, Mathf.Clamp(wantPitch - lookPitch, -9, 9), quick);
            foreach (var eye in eyes) if (eye != model) eye.rotation = Quaternion.AngleAxis(eyeYaw, transform.up) * Quaternion.AngleAxis(eyePitch, transform.right) * eye.rotation;
            earNow = Mathf.Lerp(earNow, d.mode == "warn" || d.mode == "behind" ? -0.6f : (work == "creep" || leap >= 0 ? -1 : earWant), 1 - Mathf.Exp(-9 * dt));
            // An ear goes round to a sound before its head does.
            float cock = Mathf.Clamp(wantYaw - lookYaw, -45, 45) * 0.55f;
            for (int i = 0; i < 2; i++) { earTurn[i] = Mathf.Lerp(earTurn[i], cock * (cock < 0 == (i == 0) ? 1 : 0.35f), 1 - Mathf.Exp(-16 * dt)); if (Mathf.Abs(earTurn[i]) > 0.5f) ears[i].rotation = Quaternion.AngleAxis(earTurn[i], head.up) * ears[i].rotation; }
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
