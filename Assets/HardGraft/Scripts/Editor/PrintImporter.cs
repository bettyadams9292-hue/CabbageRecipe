using System.IO;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>Anything with words on it comes in at the size it was made, and stays sharp seen from the side: labels, posters, signs. They'd been coming in at half size.</summary>
    [InitializeOnLoad] public static class PrintImporter
    {
        static readonly string[] sheets = { "Resources/Plant/goods.jpg", "Resources/Plant/home.jpg", "Resources/Plant/trade.jpg", "Resources/Plant/shop.jpg", "Resources/Plant/posters.jpg", "Resources/Plant/print.jpg", "Resources/Plant/sheet.png", "Resources/World/NetroSigns.png", "Resources/World/NetroMurals.png", "Resources/World/ShopBoards.png" };
        static PrintImporter() { EditorApplication.delayCall += Check; }
        static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; foreach (var s in sheets)
            {
                string p = "Assets/HardGraft/" + s; if (!File.Exists(p) || AssetImporter.GetAtPath(p) is not TextureImporter i) continue; if (i.maxTextureSize == 4096 && i.anisoLevel == 8 && i.streamingMipmaps && i.filterMode == FilterMode.Trilinear) continue;
                i.maxTextureSize = 4096; i.anisoLevel = 8; i.streamingMipmaps = true; i.filterMode = FilterMode.Trilinear; i.mipmapEnabled = true; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport(); Debug.Log("[print] " + s + " at its full size");
            }
        }
    }
}
