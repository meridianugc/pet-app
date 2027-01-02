using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PocketPet.EditorTools
{
    /// Sets up the project from scratch (render pipeline, materials, scene, player settings)
    /// and builds the iOS Xcode project. CI calls Build.iOS, so no one needs the Editor locally.
    public static class Build
    {
        const string Root = "Assets/PocketPet";
        const string Settings = Root + "/Settings";
        const string ResourcesDir = Root + "/Resources/PocketPet";
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Pocket Pet/Set Up Project")]
        public static void SetUp()
        {
            Directory.CreateDirectory(Settings);
            Directory.CreateDirectory(ResourcesDir);
            Directory.CreateDirectory("Assets/Scenes");
            ListModels();
            AssetDatabase.Refresh();

            var pipeline = SetUpPipeline();
            SetUpMaterials();
            SetUpScene();
            SetUpPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[PocketPet] Project set up. Pipeline: " + (pipeline != null ? pipeline.name : "none"));
        }

        /// The names of all models in the art packs, so the game can load each one when it's needed (Catalog.cs).
        static void ListModels()
        {
            const string from = "Assets/Resources/";
            var kinds = new[] { ".fbx", ".obj", ".prefab", ".glb", ".blend" };
            var list = Directory.GetFiles(from + "Packs", "*", SearchOption.AllDirectories)
                .Where(f => kinds.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Select(f => Path.ChangeExtension(f.Replace('\\', '/').Substring(from.Length), null)).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            File.WriteAllLines(ResourcesDir + "/packs.txt", list);
            Debug.Log("[PocketPet] Models listed: " + list.Length);
        }

        static UniversalRenderPipelineAsset SetUpPipeline()
        {
            string assetPath = Settings + "/PocketPetURP.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (asset == null)
            {
                var method = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.NonPublic | BindingFlags.Static);
                ScriptableRendererData renderer;
                if (method != null)
                {
                    var rendererType = method.GetParameters()[1].ParameterType;
                    object universal = Enum.Parse(rendererType, "UniversalRenderer");
                    var args = method.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : null).ToArray();
                    args[0] = assetPath;
                    args[1] = universal;
                    renderer = (ScriptableRendererData)method.Invoke(null, args);
                }
                else
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, Settings + "/PocketPetURP_Renderer.asset");
                }
                asset = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            // Pretty but phone-friendly: soft shadows, HDR glow, 4x MSAA.
            asset.supportsHDR = true;
            // The iOS Simulator can't do MSAA render passes; real phones get 4x.
            asset.msaaSampleCount = Environment.GetCommandLineArgs().Any(a => a == "-simulator" || a.EndsWith("LinuxShots")) ? 1 : 4;
            // Four shadow slices: crisp at your feet, still there at the end of the street.
            asset.shadowDistance = 90;
            asset.shadowCascadeCount = 4;
            asset.cascade4Split = new Vector3(0.07f, 0.2f, 0.48f);
            asset.supportsCameraDepthTexture = true;   // water reads how deep it is
            asset.renderScale = 1f;
            asset.upscalingFilter = UpscalingFilterSelection.FSR;   // the game picks how many dots it draws (Lighting.Sharp)
            var so = new SerializedObject(asset);
            SetIf(so, "m_SoftShadowsSupported", true);
            SetIf(so, "m_MainLightShadowmapResolution", 4096);
            SetIf(so, "m_AdditionalLightsRenderingMode", 1);
            SetIf(so, "m_AdditionalLightsPerObjectLimit", 8);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);

            AddAmbientOcclusion(asset);
            GraphicsSettings.defaultRenderPipeline = asset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            return asset;
        }

        /// Soft contact shadows in corners and under furniture: the biggest single step toward "crisp".
        static void AddAmbientOcclusion(UniversalRenderPipelineAsset asset)
        {
            var list = new SerializedObject(asset).FindProperty("m_RendererDataList");
            var data = list != null && list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData : null;
            if (data == null) { Debug.LogWarning("[PocketPet] No renderer data for SSAO."); return; }
            foreach (var feature in data.rendererFeatures) if (feature is ScreenSpaceAmbientOcclusion) return;
            var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ssao, data);
            var settings = new SerializedObject(ssao);
            SetFloat(settings, "m_Settings.Intensity", 0.28f);
            SetFloat(settings, "m_Settings.Radius", 0.28f);
            // Kept light: it is laid over the finished picture, sunlit skin and sleeves included, and turns them black when strong.
            // Read from the depth the frame already has, instead of drawing the whole town a second time for it.
            var after = settings.FindProperty("m_Settings.AfterOpaque"); if (after != null) after.boolValue = true;
            var source = settings.FindProperty("m_Settings.Source"); if (source != null) source.intValue = 0;
            SetFloat(settings, "m_Settings.DirectLightingStrength", 0.3f);
            settings.ApplyModifiedPropertiesWithoutUndo();
            var so = new SerializedObject(data);
            var features = so.FindProperty("m_RendererFeatures");
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
            var map = so.FindProperty("m_RendererFeatureMap");
            if (map != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long id))
            {
                map.arraySize++;
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
            Debug.Log("[PocketPet] Added SSAO.");
        }

        static void SetFloat(SerializedObject so, string path, float value)
        {
            var p = so.FindProperty(path);
            if (p != null) p.floatValue = value; else Debug.LogWarning("[PocketPet] Missing setting " + path);
        }

        static void SetIf(SerializedObject so, string name, object value)
        {
            var property = so.FindProperty(name);
            if (property == null) return;
            if (value is bool b) property.boolValue = b;
            else if (value is int n) property.intValue = n;
        }

        /// Template materials kept in Resources so their shaders ship in the build.
        static void SetUpMaterials()
        {
            Save("Lit", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", 0.4f); m.enableInstancing = true; });   // the palms are drawn all at once (Grove.cs)
            Save("Glow", "Universal Render Pipeline/Unlit", null);
            Save("Grass", "PocketPet/Grass", null);
            // Real surfaces (Surf.cs): color, bumps, shine; the same with big soft patches for wide
            // ground; and faint bumps only, for plain painted things.
            Save("Surf", "PocketPet/Surf", Surface);
            Save("SurfMacro", "PocketPet/Surf", m =>
            {
                Surface(m);
                m.SetTexture("_DetailAlbedoMap", SurfMap("macro_l.jpg"));
                m.SetFloat("_DetailAlbedoMapScale", 1);
                m.EnableKeyword("_DETAIL_MULX2");
            });
            Save("Soil", "PocketPet/Soil", null);     // the same, fading into the ground next to it
            Save("SurfMicro", "PocketPet/Surf", m => { m.SetTexture("_BumpMap", SurfMap("micro_n.jpg")); m.EnableKeyword("_NORMALMAP"); });
            Save("Sky", "PocketPet/Sky", null);
            Save("Sea", "PocketPet/Sea", null);
            Save("OnePass", "PocketPet/OnePass", null);
            Save("Tower", "PocketPet/Tower", null);
            Save("Tree", "PocketPet/Tree", m =>
            {
                m.enableInstancing = true;
                // Soft leaf edges come free with MSAA; without it (Linux pictures) they're cut hard.
                bool msaa = ((UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline)?.msaaSampleCount > 1;
                m.SetFloat("_SmoothEdges", msaa ? 1 : 0); m.SetFloat("_AlphaToMask", msaa ? 1 : 0);
                if (msaa) m.EnableKeyword("_SMOOTH_EDGES"); else m.DisableKeyword("_SMOOTH_EDGES");
            });
            Save("Rain", "PocketPet/Rain", null);
            Save("Beam", "PocketPet/Beam", null);
            // The suit's plates (Suit.cs puts its own sheets in): named here so the phone gets the shader with bumps and metal.
            Save("Plated", "Universal Render Pipeline/Lit", m => { m.SetTexture("_BumpMap", SurfMap("asphalt_n.jpg")); m.SetTexture("_MetallicGlossMap", SurfMap("asphalt_m.png")); m.SetFloat("_Smoothness", 1); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); });
            Save("Pool", "PocketPet/Pool", null);
            Save("Fur", "PocketPet/Fur", null);
            // People: one template for each kind of surface, so every variant ships (Avatar.cs).
            foreach (var kind in new[] { "Cloth", "Skin", "Hair", "Eye", "Lash" })
                Save("Person" + kind, "PocketPet/Person", m =>
                {
                    bool strands = kind == "Hair" || kind == "Lash", msaa = ((UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline)?.msaaSampleCount > 1 && kind == "Hair";
                    foreach (var k in new[] { "CLOTH", "SKIN", "HAIR", "EYE" }) m.DisableKeyword("_KIND_" + k);
                    m.EnableKeyword(strands ? "_KIND_HAIR" : "_KIND_" + kind.ToUpperInvariant());
                    m.SetTexture("_Fine", SurfMap("micro_n.jpg"));
                    m.SetFloat("_Cull", strands || kind == "Cloth" ? 0 : 2);
                    if (msaa) m.EnableKeyword("_SMOOTH_EDGES"); else m.DisableKeyword("_SMOOTH_EDGES");
                    m.SetFloat("_SmoothEdges", msaa ? 1 : 0); m.SetFloat("_AlphaToMask", msaa ? 1 : 0);
                    m.renderQueue = kind == "Hair" ? (int)RenderQueue.AlphaTest : kind == "Lash" ? (int)RenderQueue.Transparent - 10 : (int)RenderQueue.Geometry;
                    if (kind == "Lash") { m.SetFloat("_Soft", 1); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); }
                });
            Save("Leaf", "Universal Render Pipeline/Lit", m =>
            {
                // Leaf and flower cards: cut out of their texture and seen from both sides.
                m.SetFloat("_AlphaClip", 1);
                m.SetFloat("_Cutoff", 0.45f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", 0);
                m.SetFloat("_Smoothness", 0.15f);
                m.renderQueue = (int)RenderQueue.AlphaTest;
            });
            Save("Water", "Universal Render Pipeline/Lit", m =>
            {
                // See-through pool and hot tub water.
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetFloat("_Smoothness", 0.96f);
                m.SetColor("_BaseColor", new Color(0.27f, 0.70f, 0.86f, 0.78f));
            });
            Save("Pane", "Universal Render Pipeline/Lit", m =>
            {
                // Window glass: you see through it, but what it mirrors stays bright.
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetFloat("_BlendModePreserveSpecular", 1);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetInt("_SrcBlend", (int)BlendMode.One);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.SetFloat("_Smoothness", 0.97f);
                m.SetColor("_BaseColor", new Color(0.62f, 0.70f, 0.72f, 0.13f));
            });
            // Houses with surface detail: a normal map from the start, so the shader variant ships.
            Save("Bump", "Universal Render Pipeline/Lit", m =>
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ResourcesDir + "/Tex/House/stucco_n.png"));
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_Smoothness", 0.15f);
            });
            // Window glass that can glow warm at night.
            Save("HouseGlass", "Universal Render Pipeline/Lit", m =>
            {
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", new Color(0.01f, 0.01f, 0.01f));
                m.SetFloat("_Smoothness", 0.95f);
            });
            Save("Particle", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                // Soft additive sparkles.
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 2);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.One);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetTexture("_BaseMap", SoftDot());
            });
            Save("Blood", "Universal Render Pipeline/Particles/Unlit", m =>
            {
                // Alpha-blended droplets and mist (additive would glow, blood shouldn't).
                m.SetFloat("_Surface", 1);
                m.SetFloat("_Blend", 0);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetTexture("_BaseMap", SoftDot());
            });
        }

        static Texture2D SurfMap(string file)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/PocketPet/Surf/" + file);
            if (t == null) Debug.LogError("[PocketPet] Missing surface map " + file);
            return t;
        }

        static void Surface(Material m)
        {
            m.SetTexture("_BaseMap", SurfMap("asphalt_c.jpg"));
            m.SetTexture("_BumpMap", SurfMap("asphalt_n.jpg"));
            m.SetTexture("_MetallicGlossMap", SurfMap("asphalt_m.png"));
            m.SetTexture("_OcclusionMap", SurfMap("asphalt_m.png"));
            m.SetFloat("_Smoothness", 1);
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
        }

        static void Save(string name, string shaderName, Action<Material> configure)
        {
            string path = ResourcesDir + "/" + name + ".mat";
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[PocketPet] Missing shader " + shaderName); return; }
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            configure?.Invoke(material);
            EditorUtility.SetDirty(material);
        }

        static Texture2D SoftDot()
        {
            string path = ResourcesDir + "/SoftDot.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                        float a = Mathf.Clamp01(1 - d);
                        tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                    }
                File.WriteAllBytes(path, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void SetUpScene()
        {
            if (!File.Exists(ScenePath))
            {
                // The world builds itself in code (World.Boot), so the scene is intentionally empty.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// The Unity Cloud project for online play (cloud.unity.com > Pocket Life > Project ID).
        /// Empty means the Together app says online play is coming soon.
        const string CloudProjectId = "daf62603-948f-4634-bbd9-a87d102c4eed";

        static void SetUpPlayer()
        {
            PlayerSettings.companyName = "Meridian UGC";
            PlayerSettings.productName = "Pocket Pet";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.meridianugc.pocketpet");
            PlayerSettings.bundleVersion = "2.0.0";
            PlayerSettings.iOS.buildNumber = Arg("-buildNumber") ?? "1";
            PlayerSettings.iOS.microphoneUsageDescription = "Talk with your partner while you play together.";
            PlayerSettings.iOS.appleDeveloperTeamID = Arg("-teamId") ?? "";
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icon/AppIcon.png");
            if (icon != null)
            {
                PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                foreach (var kind in PlayerSettings.GetSupportedIconKinds(UnityEditor.Build.NamedBuildTarget.iOS))
                {
                    var icons = PlayerSettings.GetPlatformIcons(UnityEditor.Build.NamedBuildTarget.iOS, kind);
                    foreach (var platformIcon in icons) platformIcon.SetTexture(icon);
                    PlayerSettings.SetPlatformIcons(UnityEditor.Build.NamedBuildTarget.iOS, kind, icons);
                }
            }
            bool simulator = Environment.GetCommandLineArgs().Contains("-simulator");
            PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
            if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.iOS.targetOSVersionString = "17.0";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.iOS, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            try { PlayerSettings.SplashScreen.show = false; } catch (Exception) { }
            PlayerSettings.statusBarHidden = true;
            // Unity's own cap for hot phones (see XcodePostProcess.OwnPace). Newer versions have a switch for it.
            typeof(PlayerSettings).GetProperty("adjustIOSFPSUsingThermalState")?.SetValue(null, false);
            PlayerSettings.enableFrameTimingStats = true;      // perf.txt says what a slow frame was busy with
            PlayerSettings.iOS.locationUsageDescription = "Pocket Pet shows the real weather where you are, so it rains and snows in the game when it does outside.";

            // This project reads touches through the classic Input Manager.
            var player = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (player != null)
            {
                var so = new SerializedObject(player);
                var input = so.FindProperty("activeInputHandler");
                if (input != null) { input.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
                // Playing together runs on Unity Relay, which needs the game's Unity Cloud project.
                var cloud = so.FindProperty("cloudProjectId");
                if (cloud != null && CloudProjectId.Length > 0) { cloud.stringValue = CloudProjectId; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }

        /// Called by CI: sets up the project, then builds the Xcode project into the folder
        /// given by -customBuildPath (GameCI) or ./Builds/iOS.
        public static void iOS()
        {
            SetUp();
            string output = Arg("-customBuildPath") ?? "Builds/iOS";
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS))
                Debug.LogWarning("[PocketPet] Could not switch to iOS before building.");
            EditorUserBuildSettings.development = false;
            EditorUserBuildSettings.connectProfiler = false;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.iOS,
                targetGroup = BuildTargetGroup.iOS,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[PocketPet] Build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalSize / 1e6:0.0} MB, output {output}");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// Called by CI: the same game as a Linux program, for screenshots when no Mac is free.
        public static void LinuxShots()
        {
            SetUp();
            string output = Arg("-customBuildPath") ?? "Builds/Linux/PocketPet";
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64);
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore, GraphicsDeviceType.Vulkan });
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.StandaloneLinux64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None
            });
            Debug.Log($"[PocketPet] Linux build {report.summary.result}: {report.summary.totalErrors} errors, {report.summary.totalSize / 1e6:0.0} MB, output {output}");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
