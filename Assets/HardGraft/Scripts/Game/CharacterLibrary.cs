using System;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The web game's people as exported by Tools/Bridge (Imported/People/&lt;area&gt;/*.glb with their .json): who plays
    /// you, and who the lads and the crowd are drawn as.
    /// </summary>
    public sealed class CharacterLibrary : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public GameObject prefab;
            public TextAsset info;
            public bool Valid => prefab != null && info != null;
        }

        public Entry player;
        public Entry[] others = Array.Empty<Entry>();

        public Entry ForOther(int id) => others.Length == 0 ? null : others[Mathf.Abs(id) % others.Length];
    }
}
