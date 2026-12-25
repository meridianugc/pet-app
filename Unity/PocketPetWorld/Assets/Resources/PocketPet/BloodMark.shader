// Blood on the ground, on walls and on cars, all out of one shared picture (Tex/blood.png, drawn by Tools/art/blood.py)
// that says how thick it is. Thin blood is red and see-through, thick blood is nearly black and shines like a wet road.
Shader "PocketPet/BloodMark"
{
    Properties { _BaseMap ("How thick the blood is", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-72" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseMap_TexelSize;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 at : TEXCOORD1; half4 color : COLOR; half fog : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o; o.at = TransformObjectToWorld(i.positionOS.xyz);
                o.at += normalize(_WorldSpaceCameraPos - o.at) * 0.004;       // a hair in front of the surface
                o.positionCS = TransformWorldToHClip(o.at); o.uv = i.uv; o.color = i.color; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half Thick(float2 uv) { return pow(max(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).g, 0.0001), 0.4545); }

            half4 frag(Varyings i) : SV_Target
            {
                half deep = Thick(i.uv);
                clip(deep * i.color.a - 0.04);
                float3 flatN = normalize(cross(ddy(i.at), ddx(i.at)));
                float3 view = normalize(_WorldSpaceCameraPos - i.at);
                flatN *= dot(flatN, view) < 0 ? -1 : 1;
                // The rim curves down: lean the surface the way the thickness falls off on screen.
                float e = _BaseMap_TexelSize.x * 1.2;
                float2 fall = float2(Thick(i.uv + float2(e, 0)) - Thick(i.uv - float2(e, 0)), Thick(i.uv + float2(0, e)) - Thick(i.uv - float2(0, e)));
                float2 du = ddx(i.uv), dv = ddy(i.uv);
                float det = du.x * dv.y - du.y * dv.x; det = abs(det) < 1e-12 ? 1e-12 : det;
                float3 along = normalize((ddx(i.at) * dv.y - ddy(i.at) * du.y) / det), up = normalize((ddy(i.at) * du.x - ddx(i.at) * dv.x) / det);
                float3 n = normalize(flatN - (along * fall.x + up * fall.y) * 1.6);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.at));
                half3 lit = SampleSH(n) + sun.color * sun.shadowAttenuation * saturate(dot(n, sun.direction));
                half3 body = lerp(half3(0.17, 0.005, 0.006), half3(0.038, 0.0014, 0.002), saturate(deep * 1.15 - 0.1));
                half wet = saturate(deep * 1.6) * i.color.r;
                half shine = (0.035 + 0.5 * pow(1 - saturate(dot(n, view)), 5)) * wet;
                half3 mirror = GlossyEnvironmentReflection(reflect(-view, n), 0.2, 1);
                float3 h = normalize(view + sun.direction);
                half3 c = body * lit + mirror * shine + sun.color * sun.shadowAttenuation * pow(saturate(dot(n, h)), 180) * 0.7 * wet;
                return half4(MixFog(c, i.fog), saturate(deep * 3.2) * i.color.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
