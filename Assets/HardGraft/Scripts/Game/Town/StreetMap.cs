using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Where each metre of ground is in its street, for the shaders that draw what's on it (Resources/Look/Street.hlsl): how
    /// far past the kerb, the back of the pavement and the edge of a lane or path, and how much it's driven or walked on.
    /// TownGround measures it anyway as it cuts a cell; this keeps it, one sheet a cell, for as long as the cell is there.
    /// </summary>
    public static class StreetMap
    {
        /// <summary>Corners of the metre squares across a cell; and how many cells of ground there can be at once (TownGround's radius).</summary>
        const int N = Cells.Size + 1, Slots = 208;
        const float Far = 12;
        static readonly Dictionary<RectInt, int> live = new Dictionary<RectInt, int>();
        static readonly Stack<int> free = new Stack<int>();
        static readonly ushort[] px = new ushort[N * N * 4];
        static Texture2DArray sheets; static Texture2D one, which;
        static readonly int Sheets = Shader.PropertyToID("_HGStreets"), Which = Shader.PropertyToID("_HGStreetsAt"), On = Shader.PropertyToID("_HGStreetsOn");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            live.Clear(); free.Clear(); Shader.SetGlobalFloat(On, 0);
            foreach (var t in new Object[] { sheets, one, which }) if (t != null) Object.DestroyImmediate(t);
            sheets = null; one = which = null;
        }

        static void Ready()
        {
            if (sheets != null && one != null && which != null) return;
            sheets = new Texture2DArray(N, N, Slots, TextureFormat.RGBAHalf, false, true) { name = "streets", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = global::HardGraft.Game.Made.Kept };
            sheets.Apply(false, true);
            one = new Texture2D(N, N, TextureFormat.RGBAHalf, false, true) { name = "streets, one cell", hideFlags = global::HardGraft.Game.Made.Kept };
            which = new Texture2D(32, 32, TextureFormat.RGBA32, false, true) { name = "streets, which", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = global::HardGraft.Game.Made.Kept };
            which.SetPixels32(new Color32[32 * 32]); which.Apply(false);
            live.Clear(); free.Clear(); for (int i = Slots - 1; i >= 0; i--) free.Push(i);
        }

        /// <summary>One corner of the cell being measured (across then up).</summary>
        public static void Set(int corner, float kerb, float back, float lane, float used)
        {
            int k = corner * 4; px[k] = Mathf.FloatToHalf(Mathf.Clamp(kerb, -Far, Far)); px[k + 1] = Mathf.FloatToHalf(Mathf.Clamp(back, -Far, Far)); px[k + 2] = Mathf.FloatToHalf(Mathf.Clamp(lane, -Far, Far)); px[k + 3] = Mathf.FloatToHalf(Mathf.Clamp01(used));
        }

        /// <summary>The cell's all measured: hand it to the shaders.</summary>
        public static void Put(RectInt cell)
        {
            Ready();
            if (!live.TryGetValue(cell, out int slot)) { if (free.Count == 0) return; slot = free.Pop(); live[cell] = slot; }
            one.SetPixelData(px, 0); one.Apply(false); Graphics.CopyTexture(one, 0, 0, sheets, slot, 0); Mark(cell, slot);
            Shader.SetGlobalTexture(Sheets, sheets); Shader.SetGlobalTexture(Which, which); Shader.SetGlobalFloat(On, 1);
        }
        public static void Drop(RectInt cell) { if (!live.TryGetValue(cell, out int slot)) return; live.Remove(cell); free.Push(slot); if (which != null) Mark(cell, -1); }

        // A small table that repeats every 32 cells, further than any two in use are apart.
        static void Mark(RectInt cell, int slot) { which.SetPixel((cell.xMin / Cells.Size) & 31, (cell.yMin / Cells.Size) & 31, new Color32((byte)(slot + 1), 0, 0, 0)); which.Apply(false); }
    }
}
