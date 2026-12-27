// Every real surface in the world (Surf.cs): the render pipeline's own lit surface, and on top of it what the weather
// leaves behind: snow on whatever faces the sky, grass that turns with the year, and roads that shimmer in the heat.
// _Parallax isn't used for bumps here. It says how well snow lies on this surface (0 to 1), plus 2 for grass, plus 4 for road.
Shader "PocketPet/Surf"
{
    Properties
    {
        [MainTexture] _BaseMap ("Color", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Cutoff", Range(0, 1)) = 0.5
        _Smoothness ("Shine", Float) = 0.5
        _Metallic ("Metal", Range(0, 1)) = 0
        _MetallicGlossMap ("Metal and shine", 2D) = "white" {}
        _SpecColor ("Specular", Color) = (0.2, 0.2, 0.2)
        _SpecGlossMap ("Specular", 2D) = "white" {}
        _BumpScale ("Bumps", Float) = 1
        [Normal] _BumpMap ("Bump map", 2D) = "bump" {}
        _Parallax ("Snow taken", Float) = 0
        _ParallaxMap ("Unused", 2D) = "black" {}
        _OcclusionStrength ("Corners", Range(0, 1)) = 1
        _OcclusionMap ("Corner map", 2D) = "white" {}
        [HDR] _EmissionColor ("Glow", Color) = (0, 0, 0)
        _EmissionMap ("Glow map", 2D) = "white" {}
        _DetailMask ("Detail mask", 2D) = "white" {}
        _DetailAlbedoMapScale ("Detail", Range(0, 2)) = 1
        _DetailAlbedoMap ("Patches", 2D) = "linearGrey" {}
        _DetailNormalMapScale ("Detail bumps", Range(0, 2)) = 1
        [Normal] _DetailNormalMap ("Detail bump map", 2D) = "bump" {}
        [HideInInspector] _ClearCoatMask ("", Float) = 0
        [HideInInspector] _ClearCoatSmoothness ("", Float) = 0
        [HideInInspector] _Surface ("", Float) = 0
        [HideInInspector] _Cull ("", Float) = 2
        [HideInInspector] _AlphaToMask ("", Float) = 0
        [HideInInspector] _MainTex ("", 2D) = "white" {}
        [HideInInspector] _Color ("", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment SurfFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _DETAIL_MULX2
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "Season.hlsl"

            half4 SurfFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SurfaceData s;
                InitializeStandardLitSurfaceData(input.uv, s);

                float kind = _Parallax, take = fmod(kind, 2);
                UNITY_BRANCH if (kind >= 1.9 && kind < 3.9) s.albedo *= lerp(float3(1, 1, 1), _SeasonGrass.rgb, SeasonLand(input.positionWS.z));
                UNITY_BRANCH if (_SeasonHeat.a > 0.001 && kind >= 3.9)
                {
                    // Far down a hot road the sky lies on it like water, and won't hold still.
                    float3 to = input.positionWS - _WorldSpaceCameraPos; float far = length(to.xz), low = abs(to.y) / max(far, 0.1);
                    float wave = sin(input.positionWS.x * 0.9 + _Time.y * 5.1) * sin(input.positionWS.z * 0.7 - _Time.y * 3.7);
                    float pool = saturate((far - 45) / 60) * smoothstep(0.045 + 0.012 * wave, 0.012, low) * _SeasonHeat.a;
                    s.emission += _SeasonHeat.rgb * pool * 0.85; s.albedo *= 1 - pool;
                }
                UNITY_BRANCH if (_SeasonSnow.x > 0.001 && take > 0.01)
                {
                    float snow = SnowOn(input.positionWS, input.normalWS.y, take);
                    float grain = SeasonHash(floor(input.positionWS.xz * 90));
                    // Trodden and driven-over snow is greyer than what nobody touches.
                    half3 white = lerp(half3(0.50, 0.52, 0.56), half3(0.80, 0.84, 0.90), saturate(take * 1.25)) * (0.96 + 0.06 * grain);
                    s.albedo = lerp(s.albedo, white, snow); s.metallic *= 1 - snow; s.smoothness = lerp(s.smoothness, 0.22 + 0.25 * step(0.985, grain), snow);
                    s.normalTS = normalize(lerp(s.normalTS, half3(0, 0, 1), snow * 0.8)); s.occlusion = lerp(s.occlusion, 1, snow);
                }

                InputData d;
                InitializeInputData(input, s.normalTS, d);
                InitializeBakedGIData(input, d);
                half4 color = UniversalFragmentPBR(d, s);
                return half4(MixFog(color.rgb, d.fogCoord), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack "Universal Render Pipeline/Lit"
}
