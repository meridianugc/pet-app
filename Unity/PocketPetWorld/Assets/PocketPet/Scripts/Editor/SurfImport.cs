using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Import rules for the baked surfaces (Tools/surfaces/bake.py): _c is color, _n is bumps,
    /// _m is metal / shading / shine, _l is plain data. All squeezed with ASTC so the whole set
    /// stays around 50 MB on the phone.
    public class SurfImport : AssetPostprocessor
    {
        public override uint GetVersion() => 6;

        void OnPreprocessTexture()
        {
            var p = assetPath.Replace('\\', '/');
            if (p.Contains("/Resources/PocketPet/Places/"))
            {
                // The phone's photos of places: over a hundred of them, so squeezed harder than surfaces.
                var photo = (TextureImporter)assetImporter; var on = photo.GetPlatformTextureSettings("iPhone");
                on.overridden = true; on.maxTextureSize = 512; on.format = TextureImporterFormat.ASTC_8x8;
                photo.SetPlatformTextureSettings(on);
                return;
            }
            if (p.Contains("/Resources/PocketPet/War/"))
            {
                // War zones (Tools/blender/karsa): surfaces laid as in a mirror, and map.png, the light on every wall.
                var war = (TextureImporter)assetImporter; bool light = p.EndsWith("/map.png"), bumps = p.EndsWith("_n.png") || p.EndsWith("_n.jpg"); var w = war.GetPlatformTextureSettings("iPhone");
                war.textureType = bumps ? TextureImporterType.NormalMap : TextureImporterType.Default; war.sRGBTexture = !bumps; war.isReadable = false; war.maxTextureSize = 2048;
                war.wrapMode = light ? TextureWrapMode.Clamp : TextureWrapMode.Mirror; war.filterMode = light ? FilterMode.Bilinear : FilterMode.Trilinear; war.anisoLevel = light ? 1 : 6; war.mipmapEnabled = !light;
                war.alphaSource = light ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; war.alphaIsTransparency = false;
                w.overridden = true; w.maxTextureSize = bumps ? 1024 : 2048; w.format = (p.EndsWith("_c.png") || p.EndsWith("_c.jpg") && !p.EndsWith("/metal_c.jpg") && !p.EndsWith("/timber_c.jpg")) && !p.EndsWith("/metal_c.png") && !p.EndsWith("/wood_c.png") ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6; war.SetPlatformTextureSettings(w); return;
            }
            if (p.Contains("/Resources/PocketPet/Suit/") && (p.EndsWith("-n.png") || p.EndsWith("-m.png") || System.IO.File.Exists(assetPath.Replace("-worn.png", ".png").Replace(".png", "-n.png"))))
            {
                // A suit painted in full detail (Tools/blender/suit/fine.py): color, -n bumps, -m metal and shine.
                var suit = (TextureImporter)assetImporter; bool dents = p.EndsWith("-n.png"), metal = p.EndsWith("-m.png"); var own = suit.GetPlatformTextureSettings("iPhone");
                suit.textureType = dents ? TextureImporterType.NormalMap : TextureImporterType.Default; suit.sRGBTexture = !dents && !metal; suit.alphaSource = metal ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; suit.alphaIsTransparency = false;
                suit.maxTextureSize = 2048; suit.mipmapEnabled = true; suit.filterMode = FilterMode.Trilinear; suit.anisoLevel = 4; suit.isReadable = false;
                own.overridden = true; own.maxTextureSize = 2048; own.format = dents ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; suit.SetPlatformTextureSettings(own);
                return;
            }
            if (!p.Contains("/Resources/PocketPet/Surf/")) return;
            var t = (TextureImporter)assetImporter;
            bool bump = p.EndsWith("_n.jpg"), color = p.EndsWith("_c.jpg");
            t.textureType = bump ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = color;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
            t.mipmapEnabled = true;
            t.isReadable = false;
            t.maxTextureSize = 1024;
            t.alphaSource = p.EndsWith("_m.png") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            t.alphaIsTransparency = false;
            var ios = t.GetPlatformTextureSettings("iPhone");
            ios.overridden = true;
            ios.maxTextureSize = 1024;
            ios.format = bump ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            t.SetPlatformTextureSettings(ios);
        }
    }
}
