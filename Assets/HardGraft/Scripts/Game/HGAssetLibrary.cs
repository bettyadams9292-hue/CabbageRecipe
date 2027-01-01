using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Hard Graft's asset library (Desktop/HardGraft/HARD_GRAFT_ASSETS: 888 models from Sloyd, imported under
    /// Assets/HardGraft/Library by HardGraft.EditorTools.AssetLibraryImporter), every model normalised the same way so
    /// the world can be built from them without per-model fiddling:
    /// <list type="bullet">
    /// <item><b>real-world metres</b>: scaled so its role's reference size is right (a two-storey house's ridge about
    /// 8.5 m, a street lamp about 6.5 m, a car about 4.3 m long, a wheelie bin 1.07 m), so houses, roads, lamps and
    /// people agree;</item>
    /// <item><b>front to +Z</b>: turned so its face (a house's front door, a car's bonnet, a bench's seat, a phone
    /// box's door) looks down +Z;</item>
    /// <item><b>standing on y = 0, centred on x and z</b>.</item>
    /// </list>
    /// Each entry has a <see cref="Entry.role"/> (what it is in the game's terms: "facade.semi", "street.lamp",
    /// "prop.bin"…; Tools/Assets/roles.txt), which is how the world asks for things.
    /// </summary>
    [CreateAssetMenu(menuName = "Hard Graft/Asset Library")]
    public sealed class HGAssetLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            /// <summary>Sloyd id (MASTER_CATALOGUE.csv sloyd_id).</summary>
            public string id;
            /// <summary>The model's name as catalogued ("SemiDetachedHouse — retextured").</summary>
            public string name;
            /// <summary>Catalogue group and category ("03_ENVIRONMENTS", "Buildings").</summary>
            public string group, category;
            /// <summary>What it is to the game ("facade.semi"); empty if it has no role yet (it can still be found by name).</summary>
            public string role;
            /// <summary>The imported model (the FBX's root).</summary>
            public GameObject prefab
            {
                get
                {
                    if (direct != null) return direct; if (!stored) return null; if (loaded != null) return loaded;
                    float from = Time.realtimeSinceStartup; var r = Resources.Load<HGModelRef>(HGModelRef.Folder + id); if (r == null) return null; loaded = r.prefab;
                    float ms = (Time.realtimeSinceStartup - from) * 1000; if (Application.isPlaying) { Loads++; LoadMs += ms; if (ms > 12 && Time.timeSinceLevelLoad > 12) Debug.Log($"[models] {id} {name} loaded late: {ms:0} ms"); }
                    return loaded;
                }
                set => direct = value;
            }
            /// <summary>The link itself, in the library as it's written (Resources/HGAssetLibrary.asset). The list the game opens has none: see <see cref="Load"/>.</summary>
            [UnityEngine.Serialization.FormerlySerializedAs("prefab")] public GameObject direct;
            /// <summary>There's a model, kept by itself in Resources/Models until it's asked for.</summary>
            public bool stored;
            [NonSerialized] GameObject loaded;
            /// <summary>Whether there's a model at all, without loading it. Ask this, not prefab, when going through the whole list.</summary>
            public bool Has => stored || direct != null;
            /// <summary>Fetch it in the background, for something that'll want it soon.</summary>
            public System.Collections.IEnumerator Fetch() { if (!stored || direct != null || loaded != null) yield break; var q = Resources.LoadAsync<HGModelRef>(HGModelRef.Folder + id); yield return q; if (q.asset is HGModelRef r && loaded == null) loaded = r.prefab; }
            /// <summary>Uniform scale to real-world metres.</summary>
            public float scale = 1f;
            /// <summary>Turn about Y, degrees, applied after scale, so the front faces +Z.</summary>
            public float yaw;
            /// <summary>Offset applied after scale and turn, so the bounds sit centred on x and z with the base at y = 0.</summary>
            public Vector3 offset;
            /// <summary>Bounds in metres once normalised: x across the front, y up, z front to back.</summary>
            public Vector3 size;
            /// <summary>False for models that failed the importer's checks (broken, a diorama, a skyline card).</summary>
            public bool usable = true;
            /// <summary>Why it isn't usable, or notes from the checks.</summary>
            public string note;
        }

        public List<Entry> entries = new List<Entry>();

        /// <summary>Models fetched on the spot this play, and how long that took.</summary>
        public static int Loads; public static float LoadMs;
        static HGAssetLibrary cached;
        Dictionary<string, List<Entry>> byRole;
        Dictionary<string, Entry> byName;

        /// <summary>
        /// The list of models. The library as written links to all 888 with their textures, some 9 GB that come into memory as soon as it's opened, so the game
        /// opens a copy of the list without the links (Resources/Models/index, made by Editor/ModelIndex.cs) and each model comes in when it's first wanted.
        /// </summary>
        public static HGAssetLibrary Load()
        {
            if (cached == null) { cached = Resources.Load<HGAssetLibrary>(HGModelRef.Folder + "index"); if (cached == null) cached = Resources.Load<HGAssetLibrary>("HGAssetLibrary"); }
            return cached;
        }
        public static void Forget() => cached = null;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { cached = null; Loads = 0; LoadMs = 0; }

        void Index()
        {
            if (byRole != null) return;
            byRole = new Dictionary<string, List<Entry>>();
            byName = new Dictionary<string, Entry>();
            foreach (var e in entries)
            {
                if (e == null || !e.Has || !e.usable) continue;
                if (!string.IsNullOrEmpty(e.role) && e.id != Foreign && !(e.role == "prop.van" && e.name != null && e.name.StartsWith("Pickup")))
                {
                    if (!byRole.TryGetValue(e.role, out var l)) byRole[e.role] = l = new List<Entry>();
                    l.Add(e);
                }
                if (!byName.ContainsKey(e.name)) byName[e.name] = e;
            }
        }

        /// <summary>A van nobody drives here, American from bonnet to back doors: kept in the library, never put out on a street.</summary>
        const string Foreign = "tyw66w1t";
        /// <summary>Every usable model with this role (empty if none).</summary>
        public IReadOnlyList<Entry> Role(string role)
        {
            Index();
            return byRole.TryGetValue(role, out var l) ? l : (IReadOnlyList<Entry>)Array.Empty<Entry>();
        }

        /// <summary>Does the library have anything for this role?</summary>
        public bool Has(string role) => Role(role).Count > 0;

        /// <summary>One model of a role, chosen by a hash (the same hash, the same model: the world is deterministic).</summary>
        public Entry Pick(string role, uint hash)
        {
            var l = Role(role);
            return l.Count == 0 ? null : l[(int)(hash % (uint)l.Count)];
        }

        /// <summary>A model by its catalogue name (exact, then by prefix: "SemiDetachedHouse" finds "SemiDetachedHouse — retextured").</summary>
        public Entry Named(string name)
        {
            Index();
            if (byName.TryGetValue(name, out var e)) return e;
            foreach (var kv in byName) if (kv.Key.StartsWith(name, StringComparison.Ordinal)) return kv.Value;
            return null;
        }

        /// <summary>
        /// Place a model: a holder at <paramref name="position"/>/<paramref name="rotation"/> in <paramref name="parent"/>'s
        /// local space (world space if there's no parent; its +Z the model's front), with the model inside it
        /// normalised. <paramref name="fit"/> scales the normalised model further (1 = its real size). Returns the holder.
        /// </summary>
        public static GameObject Spawn(Entry e, Transform parent, Vector3 position, Quaternion rotation, float fit = 1f)
        {
            if (e == null) return null;
            // A house that's been made again: only the new one, without loading what it stands in for.
            bool alone = fit == 1f && TownPlan.Rebuilt.Alone(e.id); string ours = alone ? null : TownPlan.Renewed.For(e.id); var again = ours == null ? null : TownPlan.Plant.Get(ours); if (!alone && again == null && e.prefab == null) return null;
            var holder = new GameObject(e.name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = position;
            holder.transform.localRotation = rotation;
            // A thing that's been made again (World/renewed.txt) is drawn with ours here too, so the fight streets match the rest of the town.
            if (again != null)
            {
                var made = new GameObject("model"); made.transform.SetParent(holder.transform, false); made.transform.localScale = Vector3.one * fit;
                made.AddComponent<MeshFilter>().sharedMesh = again; made.AddComponent<MeshRenderer>().sharedMaterials = TownPlan.Plant.Coats(again); return holder;
            }
            var norm = new GameObject("normalised").transform;
            norm.SetParent(holder.transform, false);
            norm.localPosition = e.offset * fit;
            norm.localRotation = Quaternion.Euler(0, e.yaw, 0);
            norm.localScale = Vector3.one * (e.scale * fit);
            if (!alone) { var model = Instantiate(e.prefab, norm, false); model.name = "model"; }
            if (fit == 1f) TownPlan.ModelFix.On(holder.transform, e.id, false);   // storeys the right height
            return holder;
        }
    }
}
