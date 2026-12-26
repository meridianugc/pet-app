// Blood soaking into clothes and skin where a bullet went in. A small box around the wound paints whatever is
// inside it (found from the depth picture), so the stain follows folds, hair and limbs instead of floating.
Shader "PocketPet/BloodStain"
{
    Properties { _BaseMap ("Shape (dark = middle)", 2D) = "white" {}
        _Bruise ("0 blood, over 0 a bruise this dark", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Bruise;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; half fog : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float depth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float3 world = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 p = TransformWorldToObject(world);
                clip(0.5 - abs(p));
                float late = pow(max(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, p.xy + 0.5, 0).g, 0.0001), 0.4545);
                float r = length(p.xy) * 2;
                late = max(late, r * r * 0.9);
                half a = saturate((0.72 - late) * 5) * saturate((0.5 - abs(p.z)) * 6);
                if (_Bruise > 0)
                {
                    // Dark plum in the middle, going to a sick yellow at the rim, with the skin showing through.
                    half in01 = saturate(1 - r), edge = saturate((0.5 - abs(p.z)) * 5);
                    half3 mark = lerp(half3(0.20, 0.13, 0.035), half3(0.075, 0.018, 0.055), saturate(in01 * 1.9));
                    Light day = GetMainLight();
                    return half4(MixFog(mark * (SampleSH(half3(0, 0.7, 0)) + day.color * 0.45), i.fog), smoothstep(0, 0.65, in01) * edge * _Bruise * 0.78);
                }
                half hole = saturate((0.09 - r) * 40);
                half3 body = lerp(half3(0.10, 0.004, 0.005), half3(0.035, 0.0015, 0.002), saturate((0.45 - late) * 3));
                Light sun = GetMainLight();
                half3 light = SampleSH(half3(0, 0.7, 0)) + sun.color * 0.45;
                return half4(MixFog(lerp(body, half3(0.008, 0.001, 0.001), hole) * light, i.fog), a * 0.94);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
