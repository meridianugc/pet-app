using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Import rules for the art packs in Resources/Packs: keep their materials,
    /// import animations as looping generic clips, and generate smooth normals.
    public class ModelImport : AssetPostprocessor
    {
        public override uint GetVersion() => 12;   // bump to reimport the packs after a rule change

        bool InPacks => assetPath.Replace('\\', '/').Contains("/Resources/Packs/");

        void OnPreprocessModel()
        {
            if (!InPacks) return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1;
            importer.useFileScale = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importBlendShapes = assetPath.Contains("/Packs/People/");   // blinking, talking, smiling
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            importer.importCameras = false;
            importer.importLights = false;
            var p = assetPath.Replace('\\', '/');
            importer.isReadable = p.EndsWith("/ShibaInu.fbx") || p.Contains("/Packs/Malibu/palm") || p.Contains("/Packs/Cars/") || p.Contains("/Packs/Vehicles/");   // outfits split at runtime; body kits read the car shape, fur the dog's
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            // Lighter versions for farther off: the engine picks one whose difference stays under a dot of the screen.
            if (p.EndsWith("/bl-tourheli.fbx")) importer.meshCompression = ModelImporterMeshCompression.Medium;
            // A car a street away or a sea cliff across town otherwise sends several triangles to every dot. Never leaves: the lighter palm had no fronds at all (bluff-beach and bluff-hill are houses). People and animals have their own ways.
            importer.generateMeshLods = p.Contains("/Packs/Cars/") || p.Contains("/Packs/Vehicles/") || p.Contains("/Packs/Guns/") || p.Contains("/Packs/Malibu/headland") || (p.Contains("/Packs/Malibu/bluff") && !p.Contains("-"));
            // Everything sold at Auto World (it has a picture in CarTiles) is packed tighter: over a hundred of them would double the download.
            if (p.Contains("/Packs/Vehicles/bl-") && System.IO.File.Exists("Assets/Resources/PocketPet/CarTiles/" + System.IO.Path.GetFileNameWithoutExtension(p).Substring(3) + ".png")) importer.meshCompression = ModelImporterMeshCompression.Medium;
            if (p.Contains("-park")) { bool dot = p.Contains("-parkdot"); importer.isReadable = dot; importer.generateMeshLods &= !dot; importer.animationType = ModelImporterAnimationType.None; importer.importAnimation = false; importer.meshCompression = dot ? ModelImporterMeshCompression.Off : ModelImporterMeshCompression.Low; }   // cars that only stand there (ParkedCars)
            if (p.Contains("/bl-moto-")) { importer.isReadable = false; importer.animationType = ModelImporterAnimationType.None; importer.importAnimation = false; importer.meshCompression = ModelImporterMeshCompression.Medium; }
            if (p.Contains("/Packs/Guns/")) { importer.animationType = ModelImporterAnimationType.None; importer.importAnimation = false; importer.meshCompression = ModelImporterMeshCompression.Medium; }
            if (p.Contains("/Packs/Suit/")) { importer.animationType = ModelImporterAnimationType.None; importer.importAnimation = false; importer.meshCompression = ModelImporterMeshCompression.Low; importer.generateMeshLods = p.EndsWith("/bl-saltfire.fbx"); }
        }

        // Recorded engine loops: ADPCM keeps the loop points sample-exact (no Vorbis gap at the seam).
        void OnPreprocessAudio()
        {
            string at = assetPath.Replace('\\', '/');
            if (at.Contains("/PocketPet/Radio/")) return;      // RadioImport
            if (at.Contains("/PocketPet/Places/"))
            {
                // Minutes of stereo: kept packed in memory and unpacked as they play.
                var place = (AudioImporter)assetImporter; bool brief = at.Contains("/bark_");
                place.forceToMono = brief; place.loadInBackground = !brief;
                var p = place.defaultSampleSettings;
                p.loadType = brief ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory; p.compressionFormat = AudioCompressionFormat.Vorbis; p.quality = 0.6f; p.preloadAudioData = brief;
                place.defaultSampleSettings = p;
                return;
            }
            if (!at.Contains("/EngineBanks/") && !at.Contains("/CarAudio/")) return;
            var importer = (AudioImporter)assetImporter;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            var s = importer.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.ADPCM;
            s.preloadAudioData = true;
            importer.defaultSampleSettings = s;
        }

        void OnPreprocessTexture()
        {
            // Gun photos keep their own 2:1 shape instead of being squeezed to a power of two.
            var path = assetPath.Replace('\\', '/');
            if (path.Contains("/GunPhotos/") || path.Contains("/GunRenders/"))
            {
                var photo = (TextureImporter)assetImporter;
                photo.npotScale = TextureImporterNPOTScale.None; photo.maxTextureSize = 1024; photo.mipmapEnabled = true; photo.wrapMode = TextureWrapMode.Clamp;
                return;
            }
            if (path.Contains("/Tex/House/"))
            {
                // House surfaces: *_n are normal maps; the palette is flat color cells and must stay exact.
                var house = (TextureImporter)assetImporter;
                if (path.EndsWith("_n.png")) house.textureType = TextureImporterType.NormalMap;
                house.wrapMode = TextureWrapMode.Repeat;
                house.anisoLevel = 4;
                if (path.EndsWith("/palette.png"))
                {
                    house.mipmapEnabled = false; house.filterMode = FilterMode.Point;
                    house.textureCompression = TextureImporterCompression.Uncompressed;
                }
                return;
            }
            if (!InPacks) return;
            var importer = (TextureImporter)assetImporter;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 1024;
            if (path.Contains("/Packs/Gear/Tex/"))
            {
                // Vests (Tools/people/vest): one sheet each, *_n are bumps.
                if (path.EndsWith("_n.png")) { importer.textureType = TextureImporterType.NormalMap; importer.alphaIsTransparency = false; }
                importer.maxTextureSize = path.Contains("/vest2") ? 2048 : 1024;
                importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 4; importer.wrapMode = TextureWrapMode.Clamp;
                var phone = importer.GetPlatformTextureSettings("iPhone");
                phone.overridden = true; phone.maxTextureSize = importer.maxTextureSize; phone.format = TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(phone);
                return;
            }
            if (!path.Contains("/Packs/People/Tex/")) return;
            // People: photo skin, cloth, hair (Tools/people/real/tex.py). *_n are bumps; only the face needs 2048.
            bool bump = path.EndsWith("_n.png"), face = path.Contains("/skin_") && !bump, strands = path.Contains("/hair_") || path.EndsWith("/lashes.png");
            if (bump) { importer.textureType = TextureImporterType.NormalMap; importer.alphaIsTransparency = false; }
            importer.maxTextureSize = face ? 2048 : 1024;
            importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 4;
            importer.wrapMode = path.Contains("/hair_") || path.EndsWith("/camo.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (path.EndsWith("/camo.png")) importer.sRGBTexture = false;     // how much of each print, not a color (Tools/people/camo.py)
            if (strands) { importer.mipMapsPreserveCoverage = path.Contains("/hair_"); importer.alphaTestReferenceValue = 0.4f; }
            var ios = importer.GetPlatformTextureSettings("iPhone");
            ios.overridden = true; ios.maxTextureSize = importer.maxTextureSize;
            ios.format = face || bump ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            importer.SetPlatformTextureSettings(ios);
        }

        /// The shared movements turn bones and carry the hips. Where the other bones sit stays each person's own: that's what
        /// makes one arm longer than another.
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!assetPath.Contains("/People/Moves_")) return;
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
            {
                bool turns = b.propertyName.StartsWith("m_LocalRotation") || b.propertyName.StartsWith("localEuler"), hips = b.path.EndsWith("/Body") && b.propertyName.StartsWith("m_LocalPosition");
                if (!(turns && b.path.Contains("/Bone")) && !hips) AnimationUtility.SetEditorCurve(clip, b, null);
            }
        }

        void OnPreprocessAnimation()
        {
            if (!InPacks) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                string n = clip.name.ToLowerInvariant();
                bool once = n.Contains("death") || n.Contains("jump_start") || n.Contains("hit") || n.EndsWith("pickup") || n.EndsWith("victory") || n.EndsWith("sitdown") || n.EndsWith("standup") || n.EndsWith("defeat") || n.EndsWith("punch");
                clip.loopTime = !once;
                if (assetPath.Contains("/People/Moves_")) { string m = n.Substring(n.LastIndexOf('|') + 1); clip.loopTime = m.StartsWith("aim") || m.StartsWith("low") || m == "kneel" || m == "sprint" || m == "prone" || m == "crawl"; }
            }
            importer.clipAnimations = clips;
        }

        /// Imported materials use the built-in shader; switch them to URP Lit so they light correctly.
        void OnPostprocessMaterial(Material material)
        {
            if (!InPacks) return;
            var urp = Shader.Find("Universal Render Pipeline/Lit");
            if (urp == null || material.shader == urp) return;
            var color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            var texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
            material.shader = urp;
            material.SetColor("_BaseColor", color);
            if (texture != null) material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", 0.35f);
            // Leaves, flowers and grass cards are cut out of their textures, and seen from both sides.
            string n = material.name.ToLowerInvariant();
            if (texture != null && (n.Contains("lea") || n.Contains("flower") || n.Contains("grass") || n.Contains("petal") || n.Contains("fern") || n.Contains("clover") || n.Contains("plant") || n.Contains("bush")))
            {
                material.SetFloat("_AlphaClip", 1);
                material.SetFloat("_Cutoff", 0.45f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetFloat("_Cull", 0);
                material.renderQueue = 2450;
                material.SetFloat("_Smoothness", 0.15f);
            }
        }
    }
}
