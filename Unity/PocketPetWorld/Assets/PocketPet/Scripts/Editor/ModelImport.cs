using UnityEditor;
using UnityEngine;

namespace PocketPet.EditorTools
{
    /// Import rules for the art packs in Resources/Packs: keep their materials,
    /// import animations as looping generic clips, and generate smooth normals.
    public class ModelImport : AssetPostprocessor
    {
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
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
        }

        void OnPreprocessAnimation()
        {
            if (!InPacks) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                string n = clip.name.ToLowerInvariant();
                bool once = n.Contains("death") || n.Contains("jump_start") || n.Contains("hit");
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
        }
    }
}
