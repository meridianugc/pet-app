using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Import rules for the art packs in Resources/Packs: keep their materials,
    /// import animations as looping generic clips, and generate smooth normals.
    public class ModelImport : AssetPostprocessor
    {
        public override uint GetVersion() => 4;   // bump to reimport the packs after a rule change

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
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            var p = assetPath.Replace('\\', '/');
            importer.isReadable = p.Contains("/Packs/People/") || p.Contains("/Packs/Cars/") || p.Contains("/Packs/Vehicles/");   // outfits split at runtime; body kits read the car shape
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            if (p.Contains("/Packs/Guns/")) { importer.animationType = ModelImporterAnimationType.None; importer.importAnimation = false; importer.meshCompression = ModelImporterMeshCompression.Medium; }
        }

        // Recorded engine loops: ADPCM keeps the loop points sample-exact (no Vorbis gap at the seam).
        void OnPreprocessAudio()
        {
            string at = assetPath.Replace('\\', '/');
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
            // Real-proportion people: the face is a small part of the skin map, so keep it sharp up close.
            if (assetPath.Replace('\\', '/').EndsWith("_skin.png")) { importer.maxTextureSize = 2048; importer.mipmapEnabled = true; }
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
