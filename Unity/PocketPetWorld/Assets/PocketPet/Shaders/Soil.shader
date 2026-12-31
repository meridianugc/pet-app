// Where one kind of ground runs into the next (LandSkin in WestGround.cs): Surf.shader's surface laid over the ground that is
// already there and fading out across a square, with a ragged edge. Vertex color: r how much of this ground there is at that
// corner, g on which side of the edge it lies, so that both sides wander the same way and meet.
Shader "PocketPet/Soil"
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
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            Offset 0, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SoilVertex
            #pragma fragment SoilFragment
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

            #define _NORMALMAP 1
            #define _DETAIL_MULX2 1
            #define _METALLICSPECGLOSSMAP 1
            #define _OCCLUSIONMAP 1

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #include "Season.hlsl"

            Varyings SoilVertex(Attributes input, float4 color : COLOR, out float2 share : TEXCOORD15)
            {
                share = color.rg;
                return LitPassVertex(input);
            }

            half4 SoilFragment(Varyings input, float2 share : TEXCOORD15) : SV_Target
            {
                // Nothing of it at one end of the square, all of it at the other, tongues and patches in between.
                float2 at = input.positionWS.xz; float a = saturate(share.x);
                float rough = SeasonPatches(at * 0.11) * 0.45 + SeasonPatches(at * 0.47) * 0.35 + SeasonPatches(at * 2.3) * 0.2 - 0.5;
                a = saturate(a + rough * (share.y > 0.5 ? 1 : -1) * 6 * a * (1 - a));
                a = smoothstep(0.22, 0.78, a);
                clip(a - 0.004);
                SurfaceData s;
                InitializeStandardLitSurfaceData(input.uv, s);

                float kind = _Parallax, take = fmod(kind, 2);
                UNITY_BRANCH if (kind >= 1.9 && kind < 3.9) s.albedo *= lerp(float3(1, 1, 1), _SeasonGrass.rgb, SeasonLand(input.positionWS.z));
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
                return half4(MixFog(color.rgb, d.fogCoord), a);
            }
            ENDHLSL
        }
    }
}
