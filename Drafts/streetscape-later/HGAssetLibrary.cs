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
            public GameObject prefab;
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

        static HGAssetLibrary cached;
        Dictionary<string, List<Entry>> byRole;
        Dictionary<string, Entry> byName;

        /// <summary>The library (Resources/HGAssetLibrary).</summary>
        public static HGAssetLibrary Load()
        {
            if (cached == null) cached = Resources.Load<HGAssetLibrary>("HGAssetLibrary");
            return cached;
        }

        void Index()
        {
            if (byRole != null) return;
            byRole = new Dictionary<string, List<Entry>>();
            byName = new Dictionary<string, Entry>();
            foreach (var e in entries)
            {
                if (e == null || e.prefab == null || !e.usable) continue;
                if (!string.IsNullOrEmpty(e.role))
                {
                    if (!byRole.TryGetValue(e.role, out var l)) byRole[e.role] = l = new List<Entry>();
                    l.Add(e);
                }
                if (!byName.ContainsKey(e.name)) byName[e.name] = e;
            }
        }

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
            if (e == null || e.prefab == null) return null;
            var holder = new GameObject(e.name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = position;
            holder.transform.localRotation = rotation;
            var norm = new GameObject("normalised").transform;
            norm.SetParent(holder.transform, false);
            norm.localPosition = e.offset * fit;
            norm.localRotation = Quaternion.Euler(0, e.yaw, 0);
            norm.localScale = Vector3.one * (e.scale * fit);
            var model = Instantiate(e.prefab, norm, false);
            model.name = "model";
            CullBySize(e, holder, fit);
            if (IsProp(e.role)) SetLayer(holder.transform, PropsLayer);
            return holder;
        }

        /// <summary>The "Props" layer (street furniture, trees, vehicles, clutter: the camera passes them and they cull sooner), or Default.</summary>
        public static int PropsLayer { get { int l = LayerMask.NameToLayer("Props"); return l >= 0 ? l : 0; } }

        /// <summary>Street furniture, trees, vehicles and small clutter; not buildings, building parts, walls, fences, gates or hedges.</summary>
        public static bool IsProp(string role)
        {
            if (string.IsNullOrEmpty(role)) return false;
            return role.StartsWith("prop.") || role.StartsWith("street.") || role.StartsWith("litter.") || role.StartsWith("security.")
                || role.StartsWith("tree.") || role.StartsWith("vehicle.") || role.StartsWith("planter.") || role.StartsWith("garden.")
                || role == "shrub" || role == "park.flagpole";
        }

        static void SetLayer(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayer(t.GetChild(i), layer);
        }

        /// <summary>Turn off the draw distance by size (tests, close-up pictures).</summary>
        public static bool cullSmall = true;

        /// <summary>
        /// How far away a thing of this size stops being drawn: a 1 m street prop at about 70 m, litter at 25 m, at most
        /// 250 m. Buildings, trees, lamps, poles, vehicles and anything over 6 m are always drawn (infinity).
        /// </summary>
        public static float DrawDistance(Entry e, float fit = 1f)
        {
            if (e == null) return float.PositiveInfinity;
            float s = Mathf.Max(e.size.x, Mathf.Max(e.size.y, e.size.z)) * fit;
            string r = e.role ?? "";
            if (s > 6f || r.StartsWith("facade.") || r.StartsWith("building.") || r.StartsWith("backdrop.") || r.StartsWith("tree.")
                || r.StartsWith("park.") || r.StartsWith("vehicle.") || r.StartsWith("character.") || r == "street.lamp" || r == "prop.lamp_post"
                || r == "street.utility_pole" || r == "prop.bus") return float.PositiveInfinity;
            return Mathf.Clamp(70f * Mathf.Sqrt(s), 25f, 250f);
        }

        /// <summary>A one-level LOD group that culls the model past its draw distance (60° view).</summary>
        static void CullBySize(Entry e, GameObject holder, float fit)
        {
            if (!cullSmall) return;
            float d = DrawDistance(e, fit);
            if (float.IsInfinity(d)) return;
            var renderers = holder.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            float s = Mathf.Max(e.size.x, Mathf.Max(e.size.y, e.size.z)) * fit;
            var lg = holder.AddComponent<LODGroup>();
            lg.localReferencePoint = new Vector3(0, e.size.y * fit * 0.5f, 0);
            lg.size = s;
            lg.SetLODs(new[] { new LOD(Mathf.Clamp(s / (1.1547f * d), 0.001f, 0.5f), renderers) });
        }
    }
}
