using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Import rules for the pictures of the cars sold at Auto World (Tools/blender/tiles.py).
    public class CarTileImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/PocketPet/CarTiles/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default; t.npotScale = TextureImporterNPOTScale.ToNearest; t.wrapMode = TextureWrapMode.Clamp;
            t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = true; t.mipmapEnabled = true; t.isReadable = false; t.maxTextureSize = 512;
            var ios = t.GetPlatformTextureSettings("iPhone"); ios.overridden = true; ios.maxTextureSize = 512; ios.format = TextureImporterFormat.ASTC_5x5; t.SetPlatformTextureSettings(ios);
        }
    }
}
