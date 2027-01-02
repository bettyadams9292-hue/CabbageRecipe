using System.Collections.Generic;
using HardGraft.Anim;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Draws a fighter with the web game's own character (exported by Tools/Bridge from CharacterRig: the MakeHuman
    /// body, clothes and hair, the animator's 13 joints and the 67-bone skeleton under them), posed by the ported
    /// animator. Port of FighterView.update and HumanRig.sync: the joints take the animator's angles and the skeleton
    /// follows them, the spine bend spread over three vertebrae, the neck taking half the head's turn, and each limb
    /// corrected from MakeHuman's A-pose to the game's arms-down rest.
    ///
    /// The animator works in the web game's right-handed frame; glTFast mirrored the model in x on import, so each joint
    /// rotation is mirrored the same way ((x, y, z, w) → (x, −y, −z, w)) and every other step is unchanged.
    /// </summary>
    public sealed class HumanRigView : MonoBehaviour
    {
        public Fighter fighter;
        public FighterAnimator animator;
        /// <summary>How much each hand (".L", ".R") is wanted exactly where the rig has it, 0..1: on a lead, a rope, a tool. Said afresh every frame by whoever has the hand; a hand nobody has just hangs off its own arm.</summary>
        public readonly float[] exact = new float[2];
        /// <summary>What's in each hand (".L", ".R"), said afresh every frame like <see cref="exact"/>; null for nothing.</summary>
        public readonly HardGraft.Game.Look.GripShape[] holding = new HardGraft.Game.Look.GripShape[2];
        /// <summary>How far each wrist's let drop by what's in it, degrees, and how far out from the leg a hanging hand's kept for it, metres; said afresh every frame.</summary>
        public readonly float[] droop = new float[2], wide = new float[2];
        /// <summary>Which way what's in that hand should point (in the world), how much, and which way that is of the grip.</summary>
        public readonly Vector3[] aim = new Vector3[2], aimBy = new Vector3[2]; public readonly float[] aimed = new float[2];
        /// <summary>The hands of the body worn over this rig, once there is one, by the same sides; and the frame it was last put in place.</summary>
        public readonly HardGraft.Game.Look.HandGrip[] hands = new HardGraft.Game.Look.HandGrip[2]; public int wornAt = -9;
        /// <summary>There's a body over it that people see: whatever's drawn in its hands waits for <see cref="posed"/>.</summary>
        public bool Worn => wornAt >= Time.frameCount - 1 && hands[0] != null && hands[1] != null;
        /// <summary>That body's where it's going to be this frame, hands and all.</summary>
        public System.Action posed;
        /// <summary>This body's measurements, as the web game took them (the animator's Metrics).</summary>
        public Metrics Metrics { get; private set; }
        /// <summary>Everyone there is, and what each looks like (their saved look, as JSON): for whatever draws them (Look/PeopleBridge).</summary>
        public static readonly List<HumanRigView> All = new List<HumanRigView>();
        public string Look { get; private set; }
        string own; string[] partOf; Material[] ownMats;
        /// <summary>Into a uniform (Look/Uniforms), or null, back in their own clothes. What draws them close up reads it from their look; the body for far off has its own clothes dyed the same colours.</summary>
        public void Wear(string uniform)
        {
            own ??= Look; if (own == null) return; var u = HardGraft.Game.Look.Uniforms.Of(uniform); if (u == null && Look == own) return; Look = u == null ? own : HardGraft.Game.Look.Uniforms.Onto(own, uniform);
            SkinnedMeshRenderer s = null; foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.enabled && partOf != null && r.sharedMaterials.Length == partOf.Length) { s = r; break; }
            if (s == null) return; ownMats ??= s.sharedMaterials; if (u == null) { s.sharedMaterials = ownMats; return; }
            Recolour(s, u.topColour, u.bottomsColour, u.shoesColour);
        }
        void Recolour(SkinnedMeshRenderer s, string top, string bottoms, string shoes)
        {
            var m = (Material[])ownMats.Clone(); for (int i = 0; i < m.Length; i++) { string c = HardGraft.Game.Look.Uniforms.Part(partOf[i]) switch { "top" => top, "bottoms" => bottoms, "shoes" => shoes, _ => null }; if (c != null && ColorUtility.TryParseHtmlString(c, out var d)) m[i] = HardGraft.Game.Look.LookMaterials.Dyed(m[i], d); } s.sharedMaterials = m;
        }
        /// <summary>Their look as it came, whoever's using this body now.</summary>
        public string Own { get { own ??= Look; return own; } }
        /// <summary>Somebody else's clothes, build and face on the same person's bones (People/Lives): a whole look. The far-off body is dyed to match.</summary>
        /// <summary>Made this tall in metres, for somebody with a height of their own: the whole of them by the one amount, and the animator told, so their feet still land where they're put. Before they're first drawn.</summary>
        public void Stand(float metres)
        {
            float k = Mathf.Clamp(metres * RIG / (float)(Metrics.hipsY + Metrics.spine.y + Metrics.head.y), 0.84f, 1.16f); fighter.bodyHeight *= k / transform.localScale.y; transform.localScale = Vector3.one * k; animator.SetMetrics(Metrics, traits, k);
        }
        /// <summary>How far up somebody the top of their neck is, on the new bodies and on the bones they follow (lower down, and with no soles to their shoes).</summary>
        public const float CROWN = 0.915f, RIG = 0.875f; Traits traits;
        public void Dress(string look)
        {
            own ??= Look; if (own == null || look == null) return; Look = look; var a = Newtonsoft.Json.Linq.JObject.Parse(look); var u = HardGraft.Game.Look.Uniforms.Of((string)a["uniform"]);
            SkinnedMeshRenderer s = null; foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.enabled && partOf != null && r.sharedMaterials.Length == partOf.Length) { s = r; break; }
            if (s == null) return; ownMats ??= s.sharedMaterials; Recolour(s, u?.topColour ?? (string)a["topColour"], u?.bottomsColour ?? (string)a["bottomsColour"], u?.shoesColour ?? (string)a["shoesColour"]);
        }
        void Awake() => All.Add(this);
        void OnDestroy() => All.Remove(this);
        Transform pitch, container;
        readonly Transform[] joints = new Transform[Jn.Count];
        Vector3 hipsRest;   // Unity frame
        double metricsHipsY;

        readonly Transform[] wrist = new Transform[2]; readonly Quaternion[] wristRest = new Quaternion[2], wristFix = new Quaternion[2]; readonly bool[] wasBent = new bool[2];
        sealed class Follow { public int joint; public float share; public Quaternion correction = Quaternion.identity; }
        Transform[] bones;
        int[] parentIdx;
        Follow[] follows;
        Quaternion[] world;
        Transform rootBone;
        readonly Quaternion[] jointWorld = new Quaternion[Jn.Count];
        readonly Quaternion[] jointParentWorld = new Quaternion[Jn.Count];
        readonly Quaternion[] jointLocal = new Quaternion[Jn.Count];
        static readonly int[] JointParent = { -1, Jn.Hips, Jn.Spine, Jn.Spine, Jn.LShoulder, Jn.Spine, Jn.RShoulder, Jn.Hips, Jn.LHip, Jn.Hips, Jn.RHip, Jn.LKnee, Jn.RKnee };

        /// <summary>Build a view from an imported character (the .glb prefab and its .json from the bridge).</summary>
        public static HumanRigView Create(Fighter f, GameObject prefab, string json)
        {
            var go = Instantiate(prefab);
            go.name = f.name;
            var v = go.AddComponent<HumanRigView>();
            v.fighter = f;
            if (Mocap.Clip("cm_jab") == null) { var t = Resources.Load<TextAsset>("Anim/fight_mocap"); if (t != null) Mocap.Register(t.text); t = Resources.Load<TextAsset>("Anim/fight_keys"); if (t != null) Keyed.Register(t.text); t = Resources.Load<TextAsset>("Anim/grapple_keys"); if (t != null) Keyed.Register(t.text); t = Resources.Load<TextAsset>("Anim/react_keys"); if (t != null) Keyed.Register(t.text); t = Resources.Load<TextAsset>("Anim/grapple_clear"); if (t != null) Keyed.RegisterClear(t.text); t = Resources.Load<TextAsset>("Anim/react_clear"); if (t != null) Keyed.RegisterClear(t.text); }
            if (!Walker.Ready) { var t = Resources.Load<TextAsset>("Anim/gait_mocap"); if (t != null) Mocap.Register(t.text); }
            if (Mocap.Clip("climb_on") == null) { var t = Resources.Load<TextAsset>("Anim/climb_mocap"); if (t != null) Mocap.Register(t.text); }
            v.Init(JObject.Parse(json));
            return v;
        }

        static D3 V3Of(JToken t) => new D3((double)t[0], (double)t[1], (double)t[2]);

        void Init(JObject info)
        {
            // The animator's numbers, as the web game measured them on this body.
            var mt = (JObject)info["metrics"];
            var m = new Metrics
            {
                hipsY = (double)mt["hipsY"], spine = V3Of(mt["spine"]), head = V3Of(mt["head"]), shoulder = V3Of(mt["shoulder"]),
                upperArm = (double)mt["upperArm"], foreArm = (double)mt["foreArm"], hip = V3Of(mt["hip"]),
                thigh = (double)mt["thigh"], shin = (double)mt["shin"], ankleH = (double)mt["ankleH"], footFwd = (double)mt["footFwd"], footBack = (double)mt["footBack"],
            };
            metricsHipsY = m.hipsY;
            Metrics = m;
            var hr = info["hipsRest"];
            hipsRest = new Vector3(-(float)hr[0], (float)hr[1], (float)hr[2]);
            // The rig turns about a point behind its hips, and was drawn stood back by that much from where the animator had it: two people with hold of each other were 13 cm too far apart. The animator's told where the hips and the back really are, and Show puts the rig's own point behind them whichever way they're turned.
            m.hip.z += hipsRest.z; m.spine.z += hipsRest.z;
            var a = info["appearance"] as JObject;
            Look = a?.ToString(Newtonsoft.Json.Formatting.None);
            float height = a?["height"] != null ? (float)a["height"] : 1f;
            fighter.bodyHeight = height;
            traits = new Traits
            {
                skill = Mathf.Clamp01((fighter.stats.Attr("technique") - 2) / 7f),
                bulk = Mathf.Clamp01((a?["weight"] != null ? (float)a["weight"] : 0) * 0.7f + (a?["muscle"] != null ? (float)a["muscle"] : 0) * 0.5f),
                seed = (uint)(fighter.id * 2654435761u) / 4294967296.0,
            };

            // The skeleton: the skinned part with the most bones holds all of them.
            SkinnedMeshRenderer body = null;
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (body == null || smr.bones.Length > body.bones.Length) body = smr;
            bones = body.bones;

            // The export lost HumanBuilder's garment dye and eye colour shaders: bake them back (Look/LookMaterials).
            var face = a?["face"] as JObject;
            string eyeHex = a?["skinTone"] != null && face != null
                ? HardGraft.Game.Look.FromAppearance.EyeColour((string)a["skinTone"], face.ToObject<HardGraft.Game.Look.FaceShape>())
                : HardGraft.Game.Look.LookMaterials.DefaultEye;
            HardGraft.Game.Look.LookMaterials.Apply(gameObject, body, eyeHex);
            var boneSet = new HashSet<Transform>(bones);

            // The joints, by name among what isn't a bone (MakeHuman has a bone called "head" too); the group they hang
            // from is the rig's container, and its parent the pitch group.
            var all = GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < Jn.Count; j++)
                foreach (var t in all)
                    if (t.name == Jn.Names[j] && !boneSet.Contains(t)) { joints[j] = t; break; }
            container = joints[Jn.Hips].parent;
            pitch = container.parent;
            var index = new Dictionary<Transform, int>();
            for (int i = 0; i < bones.Length; i++) index[bones[i]] = i;
            parentIdx = new int[bones.Length];
            for (int i = 0; i < bones.Length; i++) parentIdx[i] = bones[i].parent != null && index.TryGetValue(bones[i].parent, out var p) ? p : -1;
            world = new Quaternion[bones.Length];

            // Bind-pose positions (MakeHuman's A-pose) in the container's frame, for the limb corrections.
            var bind = body.sharedMesh.bindposes;
            var meshToContainer = container.worldToLocalMatrix * body.transform.localToWorldMatrix;
            Vector3 RestPos(string n)
            {
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i].name == n) return (meshToContainer * bind[i].inverse).GetColumn(3);
                return Vector3.zero;
            }
            Transform Bone(string n) { foreach (var b in bones) if (b.name == n) return b; return null; }
            rootBone = Bone("root"); m.wrist = Vector3.Distance(RestPos("wrist.L"), RestPos("lowerarm01.L"));

            // The game's left (lead) side is its +x: which of MakeHuman's .L/.R that is was checked by the web game; in
            // Unity, mirrored, the lead side is −x.
            bool leftIsL = RestPos("upperarm01.L").x < 0;
            string Sd(bool lead) => lead == leftIsL ? "L" : "R";

            var list = new Dictionary<string, Follow>
            {
                ["root"] = new Follow { joint = Jn.Hips, share = 1 },
                ["spine03"] = new Follow { joint = Jn.Spine, share = 0.35f },
                ["spine02"] = new Follow { joint = Jn.Spine, share = 0.7f },
                ["spine01"] = new Follow { joint = Jn.Spine, share = 1 },
                ["neck01"] = new Follow { joint = Jn.Head, share = 0.5f },
                ["head"] = new Follow { joint = Jn.Head, share = 1 },
            };
            var limbOf = new Dictionary<string, string>();
            foreach (var lead in new[] { true, false })
            {
                string S = Sd(lead);
                int sh = lead ? Jn.LShoulder : Jn.RShoulder, el = lead ? Jn.LElbow : Jn.RElbow;
                int hp = lead ? Jn.LHip : Jn.RHip, kn = lead ? Jn.LKnee : Jn.RKnee, ft = lead ? Jn.LFoot : Jn.RFoot;
                list[$"upperarm01.{S}"] = new Follow { joint = sh, share = 1 }; limbOf[$"upperarm01.{S}"] = $"lowerarm01.{S}";
                list[$"lowerarm01.{S}"] = new Follow { joint = el, share = 1 }; limbOf[$"lowerarm01.{S}"] = $"wrist.{S}";
                list[$"upperleg01.{S}"] = new Follow { joint = hp, share = 1 }; limbOf[$"upperleg01.{S}"] = $"lowerleg01.{S}";
                list[$"lowerleg01.{S}"] = new Follow { joint = kn, share = 1 }; limbOf[$"lowerleg01.{S}"] = $"foot.{S}";
                list[$"foot.{S}"] = new Follow { joint = ft, share = 1 };
            }
            foreach (var kv in limbOf)
            {
                var dir = (RestPos(kv.Value) - RestPos(kv.Key)).normalized;
                list[kv.Key].correction = Quaternion.FromToRotation(dir, Vector3.down);
            }
            follows = new Follow[bones.Length];
            for (int i = 0; i < bones.Length; i++) follows[i] = list.TryGetValue(bones[i].name, out var fo) ? fo : null;

            for (int i = 0; i < 2; i++) { wrist[i] = System.Array.Find(bones, b => b != null && b.name == "wrist." + Sd(i == 0)); if (wrist[i] != null) { wristRest[i] = wrist[i].localRotation; int up = System.Array.IndexOf(bones, wrist[i].parent); wristFix[i] = up >= 0 && follows[up] != null ? follows[up].correction : Quaternion.identity; } }
            animator = new FighterAnimator(fighter, m, traits, height);
            Merge(body);
        }

        // ---------------------------------------------------------------- one skin
        // A person comes as a dozen meshes (body, eyes, hair, each garment) on the same bones. Drawn apart, every one is
        // skinned, measured and culled on its own every frame, seen or not; as one mesh with a material each they look the
        // same for a fraction of the work. Each model is merged once and shared by everyone who wears it.
        sealed class Merged { public Mesh mesh; public List<int> parts = new List<int>(); }
        static readonly Dictionary<Mesh, Merged> merged = new Dictionary<Mesh, Merged>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void StartMerged() => ForgetMerged();
        /// <summary>The merged meshes belong to one play: before the next begins, and when one has stopped, they're destroyed, not just forgotten. Never call it while people are about.</summary>
        public static void ForgetMerged()
        {
            void Gone(Mesh m) { if (m != null) DestroyImmediate(m); }
            foreach (var g in merged.Values) Gone(g.mesh); merged.Clear();
#if UNITY_EDITOR
            // A script reload empties the list above, but not Unity's memory.
            foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (m != null && m.hideFlags == HideFlags.DontSave && m.name.EndsWith(" (one skin)")) Gone(m);
#endif
        }

        void Merge(SkinnedMeshRenderer body)
        {
            var skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // The box to cull by, round the hips: big enough for any pose, arms out or flat on the floor.
            var box = new Bounds(Vector3.zero, Vector3.one * 2.9f);
            if (!merged.TryGetValue(body.sharedMesh, out var g)) merged[body.sharedMesh] = g = Together(body, skins);
            foreach (var s in skins) if (s.rootBone != null) { s.updateWhenOffscreen = false; s.localBounds = box; }
            if (g.mesh == null) return;
            var mats = new List<Material>();
            partOf = g.parts.ConvertAll(i => skins[i].name).ToArray();
            foreach (int i in g.parts) { mats.Add(skins[i].sharedMaterial); if (skins[i] != body) skins[i].enabled = false; }
            body.sharedMesh = g.mesh; body.sharedMaterials = mats.ToArray(); body.localBounds = box;
        }

        static Merged Together(SkinnedMeshRenderer body, SkinnedMeshRenderer[] skins)
        {
            var g = new Merged(); var bones = body.bones; var bind = body.sharedMesh.bindposes; var root = body.transform.localToWorldMatrix;
            if (!body.sharedMesh.isReadable) return g;
            var at = new Dictionary<Transform, int>(); for (int i = 0; i < bones.Length; i++) at[bones[i]] = i;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var tan = new List<Vector4>(); var uv = new List<Vector2>(); var col = new List<Color>(); var w = new List<BoneWeight>(); var tris = new List<int[]>();
            for (int k = 0; k < skins.Length; k++)
            {
                var s = skins[k]; var m = s.sharedMesh; if (m == null || !m.isReadable || !s.enabled || !s.gameObject.activeInHierarchy || m.subMeshCount != 1 || s.sharedMaterials.Length != 1 || s.transform.localToWorldMatrix != root) continue;
                // The same bones, bound the same way (their order may differ), or it stays as it is.
                var own = s.bones; var b = m.bindposes; var to = new int[own.Length]; bool same = own.Length == b.Length;
                for (int i = 0; same && i < own.Length; i++) { same = own[i] != null && at.TryGetValue(own[i], out to[i]); if (same) for (int e = 0; e < 16; e++) if (Mathf.Abs(b[i][e] - bind[to[i]][e]) > 1e-3f) { same = false; break; } }
                if (!same) continue;
                int first = v.Count, count = m.vertexCount;
                void Take<T>(List<T> all, T[] part, T none) { if (part != null && part.Length == count) all.AddRange(part); else for (int i = 0; i < count; i++) all.Add(none); }
                Take(v, m.vertices, default); Take(n, m.normals, Vector3.up); Take(tan, m.tangents, new Vector4(1, 0, 0, 1)); Take(uv, m.uv, default); Take(col, m.colors, Color.white);
                var bw = m.boneWeights; for (int i = 0; i < bw.Length; i++) { var q = bw[i]; q.boneIndex0 = to[q.boneIndex0]; q.boneIndex1 = to[q.boneIndex1]; q.boneIndex2 = to[q.boneIndex2]; q.boneIndex3 = to[q.boneIndex3]; w.Add(q); }
                var t = m.GetTriangles(0); for (int i = 0; i < t.Length; i++) t[i] += first; tris.Add(t); g.parts.Add(k);
            }
            if (g.parts.Count < 2 || w.Count != v.Count || !g.parts.Contains(System.Array.IndexOf(skins, body))) { g.parts.Clear(); return g; }
            var mesh = new Mesh { name = body.sharedMesh.name + " (one skin)", hideFlags = HideFlags.DontSave, indexFormat = v.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetTangents(tan); mesh.SetUVs(0, uv); mesh.SetColors(col); mesh.boneWeights = w.ToArray(); mesh.bindposes = bind; mesh.subMeshCount = tris.Count;
            for (int i = 0; i < tris.Count; i++) mesh.SetTriangles(tris[i], i, false);
            mesh.RecalculateBounds(); mesh.UploadMeshData(true); g.mesh = mesh; return g;
        }

        /// <summary>The web game's XYZ Euler (R = Rx·Ry·Rz) as a quaternion, mirrored into Unity's frame.</summary>
        static Quaternion FromRh(D3 e)
        {
            double cx = System.Math.Cos(e.x / 2), sx = System.Math.Sin(e.x / 2);
            double cy = System.Math.Cos(e.y / 2), sy = System.Math.Sin(e.y / 2);
            double cz = System.Math.Cos(e.z / 2), sz = System.Math.Sin(e.z / 2);
            // q = qx · qy · qz
            double x = sx * cy * cz + cx * sy * sz;
            double y = cx * sy * cz - sx * cy * sz;
            double z = cx * cy * sz + sx * sy * cz;
            double w = cx * cy * cz - sx * sy * sz;
            return new Quaternion((float)x, (float)-y, (float)-z, (float)w);
        }

        /// <summary>What it was last posed as.</summary>
        public AnimOutput Shown { get; private set; }
        public void Render(float dt, float time, float groundY) { Show(animator.Update(dt, time), groundY); HardGraft.Game.Look.HeldThing.See(this); }

        /// <summary>Put an animator output on the rig (Render does this every frame; tools can pose it directly).</summary>
        public void Show(AnimOutput o, float groundY)
        {
            Shown = o; var dp = fighter.drawPos;
            transform.position = new Vector3(dp.x, dp.y + groundY, dp.z);
            // A right-handed yaw, mirrored: the same turn the other way round.
            transform.rotation = Quaternion.Euler(0, -(float)(o.yaw * Mathf.Rad2Deg), 0);

            for (int j = 0; j < Jn.Count; j++)
            {
                jointLocal[j] = FromRh(o.joints[j]);
                if (joints[j] != null) joints[j].localRotation = jointLocal[j];
            }
            var hp = new Vector3(hipsRest.x - (float)o.hips.x, hipsRest.y + (float)(o.hips.y - metricsHipsY), (float)o.hips.z) + jointLocal[Jn.Hips] * new Vector3(0, 0, hipsRest.z);
            joints[Jn.Hips].localPosition = hp;
            for (int i = 0; i < 2; i++)
            {
                if (wrist[i] == null) continue; var h = o.hands[i]; bool bent = Sk.Len(h) > 1e-3; if (bent || wasBent[i]) wrist[i].localRotation = bent ? Quaternion.Inverse(wristFix[i]) * FromRh(h) * wristFix[i] * wristRest[i] : wristRest[i]; wasBent[i] = bent;
            }
            // Pitch about the feet (mirrored: x rotations keep their sign), raised so the body rests on the floor.
            pitch.localRotation = FromRh(new D3(o.pitch, 0, 0));
            pitch.localPosition = new Vector3(0, (float)o.lift, 0);
            Sync(hp);
        }

        /// <summary>Port of HumanRig.sync: the joints onto the 67-bone skeleton.</summary>
        void Sync(Vector3 hipsPos)
        {
            for (int n = 0; n < Jn.Count; n++)
            {
                var p = JointParent[n] >= 0 ? jointWorld[JointParent[n]] : Quaternion.identity;
                jointParentWorld[n] = p;
                jointWorld[n] = p * jointLocal[n];
            }
            for (int i = 0; i < bones.Length; i++)
            {
                var b = bones[i];
                var pw = parentIdx[i] >= 0 ? world[parentIdx[i]] : Quaternion.identity;
                var f = follows[i];
                if (f == null)
                {
                    // Fingers (fists), fitted jewellery and the rest keep what the web game left them at rest.
                    world[i] = pw * b.localRotation;
                    continue;
                }
                var tmp = f.share >= 1 ? jointWorld[f.joint] : jointParentWorld[f.joint] * Quaternion.Slerp(Quaternion.identity, jointLocal[f.joint], f.share);
                tmp *= f.correction;
                world[i] = tmp;
                b.localRotation = Quaternion.Inverse(pw) * tmp;
            }
            if (rootBone != null) rootBone.localPosition = hipsPos;
        }
    }
}
