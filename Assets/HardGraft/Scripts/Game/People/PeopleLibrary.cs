using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// The named people exported by Tools/Bridge (Imported/People/&lt;area&gt;/&lt;name&gt;_n.glb): the contacts, shopkeepers and
    /// the rest who aren't passers-by. Built by the menu Hard Graft ▸ People ▸ Gather named people.
    /// </summary>
    public sealed class PeopleLibrary : ScriptableObject
    {
        [Serializable] public sealed class Named { public string slug, area; public CharacterLibrary.Entry entry; }
        public Named[] people = Array.Empty<Named>();

        static PeopleLibrary loaded;
        static PeopleLibrary Load() => loaded != null ? loaded : loaded = Resources.Load<PeopleLibrary>("HGPeople");

        /// <summary>By name, in this area first and anywhere if not.</summary>
        public static CharacterLibrary.Entry Find(string slug, string area)
        {
            var lib = Load();
            if (lib == null) return null;
            Named any = null;
            foreach (var p in lib.people)
            {
                if (p.slug != slug || p.entry == null || !p.entry.Valid) continue;
                if (p.area == area) return p.entry;
                any ??= p;
            }
            return any?.entry;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Hard Graft/People/Gather named people")]
        public static void Gather()
        {
            const string root = "Assets/HardGraft/Imported/People", at = "Assets/HardGraft/Resources/HGPeople.asset";
            var list = new List<Named>();
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:GameObject", new[] { root }))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!path.EndsWith(".glb") || file.StartsWith("passer_by")) continue;
                var info = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(System.IO.Path.ChangeExtension(path, ".json"));
                if (info == null) continue;
                int cut = file.LastIndexOf('_');
                list.Add(new Named
                {
                    slug = cut > 0 ? file.Substring(0, cut) : file,
                    area = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path)),
                    entry = new CharacterLibrary.Entry { prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path), info = info },
                });
            }
            var lib = UnityEditor.AssetDatabase.LoadAssetAtPath<PeopleLibrary>(at);
            if (lib == null) { lib = CreateInstance<PeopleLibrary>(); UnityEditor.AssetDatabase.CreateAsset(lib, at); }
            lib.people = list.ToArray();
            UnityEditor.EditorUtility.SetDirty(lib);
            UnityEditor.AssetDatabase.SaveAssetIfDirty(lib);
            loaded = null;
            Debug.Log("[people] " + list.Count + " named people: " + string.Join(", ", list.ConvertAll(p => p.area + "/" + p.slug)));
        }
#endif
    }
}
