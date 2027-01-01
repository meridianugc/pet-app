// The light that stands over the place you picked (WayTower.cs): as tall as a skyscraper, drawn on one flat sheet that
// turns to face you. uv.x runs across it from -1 to 1, uv.y up it from 0 to 1. Fog doesn't touch it: it's there to be seen.
Shader "PocketPet/Beam"
{
    Properties { _Color ("Color", Color) = (0.25, 0.62, 1, 1) _Core ("How much of the width is the column", Float) = 0.3 _Near ("How much of it shows", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+30" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Core, _Near;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = i.uv; return o; }

            half4 frag(Varyings i) : SV_Target
            {
                float x = abs(i.uv.x), y = i.uv.y, soft = max(fwidth(i.uv.x), 0.01);
                // A lit column with brighter edges, floors across it and a pulse that climbs it, in a wide soft glow.
                half body = smoothstep(_Core + soft, _Core - soft, x), rim = smoothstep(_Core * 0.35, _Core, x) * body;
                float f = y * 44, line_ = fwidth(f); half floors = smoothstep(0.10 + line_, 0.10, abs(frac(f) - 0.5)) * saturate(1.2 - line_ * 1.6);
                float up = frac(y * 1.5 - _Time.y * 0.55); half pulse = smoothstep(0.80, 1, up) * smoothstep(1.0, 0.97, up);
                half glow = exp(-x * x * 7) * saturate((1 - x) * 4);
                half a = body * (0.34 + 0.30 * rim + 0.22 * floors) + glow * 0.26 + pulse * (body * 0.45 + glow * 0.25);
                a *= smoothstep(1, 0.72, y) * smoothstep(0, 0.006, y) * _Near; a = saturate(a) * _Color.a;
                half3 c = lerp(_Color.rgb, half3(1, 1, 1), saturate(body * (0.18 + 0.35 * floors) + pulse * 0.6 * body + 0.3 * rim));
                return half4(c * a * 1.15, a * 0.92);
            }
            ENDHLSL
        }
    }
}
