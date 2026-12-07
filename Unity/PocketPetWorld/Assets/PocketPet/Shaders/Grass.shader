// Grass blades that sway in the wind. Colors come from _Base (set by the season),
// with each blade's height in vertex alpha, its shade in uv.x and a flower flag in uv.y.
Shader "PocketPet/Grass"
{
    Properties
    {
        _Base ("Base color", Color) = (0.55, 0.8, 0.42, 1)
        _Wind ("Wind", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Base;
                float _Wind;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                float h = input.color.a;
                float t = _Time.y;
                float gust = sin(t * 0.6 + ws.x * 0.05) * 0.5 + 0.5;
                float sway = sin(t * 1.8 + ws.x * 0.45 + ws.z * 0.3) * 0.65 + sin(t * 3.3 + ws.z * 0.9) * 0.2;
                float bend = h * h * _Wind * (0.06 + gust * 0.1);
                ws.x += sway * bend;
                ws.z += sway * bend * 0.5;
                ws.y -= abs(sway) * bend * 0.3;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.color = input.color;
                o.uv = input.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half h = i.color.a;
                half3 grass = lerp(_Base.rgb * 0.42, _Base.rgb * 1.18 + half3(0.05, 0.05, 0.0), h) * i.uv.x;
                half3 albedo = lerp(grass, i.color.rgb, step(0.5, i.uv.y) * step(0.7, h));
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 up = half3(0, 1, 0);
                half diffuse = saturate(dot(up, light.direction)) * 0.75 + 0.25;
                half3 lit = albedo * (light.color * diffuse * lerp(0.35, 1.0, light.shadowAttenuation) + SampleSH(up) * 0.9);
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
