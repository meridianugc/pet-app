// Lamp light lying on the ground. It brightens what is already drawn there instead of painting over it,
// so asphalt keeps its grain, wet roads their shine and painted lines stay the brightest.
Shader "PocketPet/Pool"
{
    Properties { _BaseColor ("Light (alpha = how strong)", Color) = (1, 0.76, 0.44, 1) _Strength ("Times brighter in the middle", Float) = 3.5 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Strength;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = float3(i.uv * 2 - 1, ComputeFogFactor(o.positionCS.z)); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half far = saturate(1 - dot(i.uv.xy, i.uv.xy));
                half k = far * far * _BaseColor.a * _Strength;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    k *= ComputeFogIntensity(i.uv.z);
                #endif
                return half4(_BaseColor.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
