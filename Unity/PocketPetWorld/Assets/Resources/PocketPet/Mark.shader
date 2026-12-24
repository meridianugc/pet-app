// Bullet marks and muzzle flashes, all out of one shared picture (Tex/marks.png, drawn by Tools/art/marks.py).
// Chips and holes shade whatever they sit on (grey 0.5 = leave it alone), so they match any wall, day or night,
// without lights of their own. Cracked glass is drawn over the pane. Flashes glow.
Shader "PocketPet/Mark"
{
    Properties
    {
        _BaseMap ("Marks", 2D) = "gray" {}
        _Mode ("0 shades, 1 glass, 2 glows", Float) = 0
        [HideInInspector] _Src ("", Float) = 2
        [HideInInspector] _Dst ("", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _Mode, _Src, _Dst;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 corner : TEXCOORD1; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o; float3 p = TransformObjectToWorld(i.positionOS.xyz);
                p += normalize(_WorldSpaceCameraPos - p) * 0.004;       // a hair in front of the surface
                o.positionCS = TransformWorldToHClip(p); o.uv = float4(i.uv, i.corner); o.color = i.color; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy);
                half keep = i.color.a * saturate((1 - length(i.uv.zw)) * 5) ;
                if (_Mode < 0.5)
                {
                    half v = pow(max(t.g, 0.0001), 0.4545) * 2;
                    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    keep *= ComputeFogIntensity(i.fog);
                    #endif
                    return half4(lerp(half3(1, 1, 1), v * lerp(half3(1, 1, 1), i.color.rgb, saturate(v - 0.6)), keep) * 0.5, 1);
                }
                if (_Mode < 1.5)
                {
                    Light sun = GetMainLight();
                    half3 light = SampleSH(half3(0, 1, 0)) + sun.color * 0.35;
                    return half4(MixFog(t.rgb * light, i.fog), t.a * i.color.a);
                }
                return half4(t.rgb * i.color.rgb * i.color.a, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
