// A pool of blood spreading over the ground. The picture says how late the blood gets to each spot, so it
// creeps out in lobes and fingers. Thin and see-through at the rim, dark and wet in the middle.
Shader "PocketPet/BloodPool"
{
    Properties { _BaseMap ("When the blood gets here", 2D) = "white" {} _Grow ("How far it has spread", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-70" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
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
                float4 _BaseMap_ST; float4 _BaseMap_TexelSize; float _Grow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 at : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o; o.at = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.at); o.uv = i.uv; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Late(float2 uv) { return pow(max(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).g, 0.0001), 0.4545); }

            half4 frag(Varyings i) : SV_Target
            {
                float e = _BaseMap_TexelSize.x * 1.5, late = Late(i.uv), deep = _Grow - late;
                clip(deep);
                // The rim of a puddle curves down to the ground.
                float2 slope = float2(Late(i.uv + float2(e, 0)) - Late(i.uv - float2(e, 0)), Late(i.uv + float2(0, e)) - Late(i.uv - float2(0, e)));
                float rim = 1 - saturate(deep * 16);
                float3 n = normalize(float3(slope.x * rim * 9, 1, slope.y * rim * 9));
                float3 view = normalize(_WorldSpaceCameraPos - i.at);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.at));
                half3 lit = SampleSH(n) + sun.color * sun.shadowAttenuation * saturate(dot(n, sun.direction));
                half3 body = lerp(half3(0.115, 0.004, 0.005), half3(0.030, 0.0012, 0.002), saturate(deep * 5));
                half fresnel = 0.035 + 0.6 * pow(1 - saturate(dot(n, view)), 5);
                half3 mirror = GlossyEnvironmentReflection(reflect(-view, n), 0.12, 1);
                float3 h = normalize(view + sun.direction);
                half3 c = body * lit + mirror * fresnel + sun.color * sun.shadowAttenuation * pow(saturate(dot(n, h)), 260) * 0.9;
                return half4(MixFog(c, i.fog), saturate(deep * 22) * 0.97);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
