// Light in the air: the shine round a neon sign, a beam, a hologram. It only ever adds to what is drawn behind it.
// _Flat 0: a soft round spot over the quad. _Flat 1: an even shine with thin lines running up through it.
Shader "PocketPet/Halo"
{
    Properties { _BaseColor ("Light", Color) = (1, 0.2, 0.6, 1) _Strength ("How strong", Float) = 0.5 _Flat ("Hologram", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Strength; float _Flat;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; half rim : TEXCOORD1; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 w = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(w);
                o.uv = float4(i.uv * 2 - 1, ComputeFogFactor(o.positionCS.z), w.y);
                half3 n = TransformObjectToWorldNormal(i.normalOS), v = normalize(GetCameraPositionWS() - w); o.rim = 1 - abs(dot(n, v)); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half far = saturate(1 - dot(i.uv.xy, i.uv.xy)), spot = far * far;
                half lines = 0.35 + 0.65 * step(0.4, frac(i.uv.w * 5 - _Time.y * 0.7)); half ghost = lines * (0.3 + 1.1 * i.rim * i.rim);
                half k = lerp(spot, ghost, _Flat) * _BaseColor.a * _Strength;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    k *= ComputeFogIntensity(i.uv.z);
                #endif
                return half4(_BaseColor.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
