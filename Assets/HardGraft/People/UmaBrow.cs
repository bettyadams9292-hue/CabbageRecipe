using System.Collections.Generic;
using System.Globalization;
using UMA;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// The ledge between the brows let out. UMA's head turns thirty degrees in five millimetres there, straight across, so it caught the
    /// light as a hard line over the top of the nose. Each point is moved in or out by a millimetre or two and its normal turned to
    /// match. Worked out by Source~/face/soften.mjs, written to Resources/People/Shape/brow.txt: point, how far in, normal before, normal after.
    /// </summary>
    public static class UmaBrow
    {
        const string HEAD = "UMA30_Body_UDIM1001";
        /// <summary>For trying it: how much of it there is. A man keeps some of the ridge.</summary>
        public static float Much = 1, Man = 0.9f;
        static VertexAdjustmentCollection moves, turns; static readonly List<(string slot, VertexAdjustmentCollection moves)> hairs = new List<(string, VertexAdjustmentCollection)>();
        /// <summary>The brows people wear: the hairs go with the skin they stand in.</summary>
        static readonly string[] BROWS = { "hg_brow_his", "hg_brow_hers", "Eyebrows_Average", "Eyebrows_Thin" };
        static string tried;
        /// <summary>For tests: how many builds it has gone into.</summary>
        public static int Times { get; private set; }
        /// <summary>For trying another shape than the one kept. Null goes back to that.</summary>
        public static void Try(string text) { tried = text; moves = null; }

        /// <summary>Every build of this person from now on has it. Whoever makes a person calls this: the game and the picture studio both.</summary>
        public static void For(UMA.CharacterSystem.DynamicCharacterAvatar v) => v.BuildCharacterBegun.AddListener(d => On(d, !v.activeRace.name.Contains("Female")));

        /// <summary>Put it in the build that's just begun (UMA empties its list at the start of each).</summary>
        public static void On(UMAData d, bool man)
        {
            float much = Much * (man ? Man : 1); if (d == null || much <= 0 || !Read()) return; Times++;
            d.AddMeshModifier(new MeshModifier.Modifier { SlotName = HEAD, Scale = much, adjustments = moves });
            d.AddMeshModifier(new MeshModifier.Modifier { SlotName = HEAD, Scale = much, adjustments = turns });
            foreach (var (slot, m) in hairs) d.AddMeshModifier(new MeshModifier.Modifier { SlotName = slot, Scale = much, adjustments = m });
        }

        static SlotDataAsset Slot(string n) { var x = UMAAssetIndexer.Instance; if (x == null) return null; var s = x.GetAsset<SlotDataAsset>(n); return s != null ? s : x.GetAsset<SlotDataAsset>(n + "_slot"); }

        static bool Read()
        {
            if (moves != null) return true;
            string text = tried ?? Resources.Load<TextAsset>("People/Shape/brow")?.text; var slot = Slot(HEAD);
            if (text == null || slot == null || slot.meshData == null) { Debug.LogWarning("[people] no brow shape: " + (text == null ? "no file" : "no head")); return false; }
            var m = slot.meshData; var mv = new List<VertexAdjustment>(); var tn = new List<VertexAdjustment>(); float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            foreach (var line in text.Split('\n'))
            {
                var a = line.Trim().Split(' '); if (a.Length < 8) continue; int i = int.Parse(a[0], CultureInfo.InvariantCulture); if (i >= m.vertices.Length) { Debug.LogWarning("[people] the brow shape isn't for this head"); return false; }
                mv.Add(new VertexDeltaAdjustment { vertexIndex = i, weight = 1, delta = new Vector3(0, F(a[1]), 0) });
                var g = m.tangents[i]; tn.Add(new VertexNormalAdjustment { vertexIndex = i, weight = 1, normal = m.normals[i], tangent = new Vector3(g.x, g.y, g.z), rotation = Quaternion.FromToRotation(new Vector3(F(a[2]), F(a[3]), F(a[4])), new Vector3(F(a[5]), F(a[6]), F(a[7]))) });
            }
            moves = new VertexDeltaAdjustmentCollection { vertexAdjustments = mv }; turns = new VertexNormalAdjustmentCollection { vertexAdjustments = tn }; hairs.Clear();
            // Each hair goes as far as the skin nearest it.
            var far = new float[m.vertices.Length]; foreach (VertexDeltaAdjustment v in mv) far[v.vertexIndex] = v.delta.y; var near = new List<int>(); for (int i = 0; i < far.Length; i++) { var p = m.vertices[i]; if (p.y < -0.05f && p.z > 1.84f && p.z < 1.91f) near.Add(i); }
            foreach (var n in BROWS)
            {
                var b = Slot(n); if (b == null || b.meshData == null) continue; var go = new List<VertexAdjustment>();
                for (int i = 0; i < b.meshData.vertices.Length; i++)
                {
                    var p = b.meshData.vertices[i]; float sum = 0, all = 0; foreach (int k in near) { float q = (m.vertices[k] - p).sqrMagnitude; if (q > 1e-4f) continue; float w = 1 / (q * q + 1e-12f); sum += far[k] * w; all += w; }
                    if (all > 0 && Mathf.Abs(sum / all) > 2e-5f) go.Add(new VertexDeltaAdjustment { vertexIndex = i, weight = 1, delta = new Vector3(0, sum / all, 0) });
                }
                if (go.Count > 0) hairs.Add((n, new VertexDeltaAdjustmentCollection { vertexAdjustments = go }));
            }
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { moves = turns = null; tried = null; hairs.Clear(); Much = 1; Man = 0.9f; }
    }
}
