using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Import rules for the leaf and bark pictures (Tools/nature/leaves.py).
    public class NatureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            var p = assetPath.Replace('\\', '/');
            if (!p.Contains("/Resources/PocketPet/Nature/")) return;
            var t = (TextureImporter)assetImporter;
            bool bump = p.EndsWith("_n.png");
            t.textureType = bump ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !bump;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.mipmapEnabled = true;
            t.isReadable = false;
            t.maxTextureSize = bump ? 1024 : 2048;
            if (!bump)
            {
                t.alphaSource = TextureImporterAlphaSource.FromInput;
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = true;
                t.alphaTestReferenceValue = 0.42f;
            }
            var ios = t.GetPlatformTextureSettings("iPhone");
            ios.overridden = true;
            ios.maxTextureSize = t.maxTextureSize;
            ios.format = TextureImporterFormat.ASTC_5x5;
            t.SetPlatformTextureSettings(ios);
        }
    }
}
