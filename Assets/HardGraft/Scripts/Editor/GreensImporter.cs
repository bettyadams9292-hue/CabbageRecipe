using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>How the countryside's pictures come in (Resources/Greens): leaves keep their cover as they shrink into the distance, instead of thinning to nothing.</summary>
    public sealed class GreensImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string p = assetPath.Replace('\\', '/'); if (!p.Contains("/Resources/Greens/")) return; var t = (TextureImporter)assetImporter; bool leaf = p.EndsWith(".png"), far = p.EndsWith("/far.png");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = true; t.mipmapEnabled = true; t.streamingMipmaps = true; t.isReadable = false; t.anisoLevel = leaf ? 2 : 6; t.filterMode = FilterMode.Trilinear; t.wrapMode = leaf ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.maxTextureSize = far ? 2048 : 1024; t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (leaf) { t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = true; t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = 0.42f; }
        }
    }
}
