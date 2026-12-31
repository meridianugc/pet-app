// The lab's clear things (LabRoom.cs). Glass: nearly nothing head on, a mirror of the room at a slant. Light drawings: bright at
// their edges, with fine lines running up them, laid over what's behind.
Shader "PocketPet/LabGlass"
{
    Properties
    {
        _Look ("What it mirrors", Cube) = "black" {}
        _Eye ("Where the picture was taken", Vector) = (0, 0, 0, 0)
        _Low ("The room, from", Vector) = (0, 0, 0, 0)
        _High ("The room, to", Vector) = (0, 0, 0, 0)
        _Holo ("A drawing in light, how bright, how much is drawn yet, height of its foot", Vector) = (0, 1, 1, 0)
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Over what's behind", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Clear"
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_Dst]
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Eye, _Low, _High, _Holo; float _Dst;
            CBUFFER_END
            TEXTURECUBE(_Look); SAMPLER(sampler_Look);
            float4 _LabDay;
            struct Attributes { float4 positionOS : POSITION; float4 normalOS : NORMAL; half4 tint : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 place : TEXCOORD0; half3 normal : TEXCOORD1; half3 tint : TEXCOORD2; };
            Varyings vert(Attributes i)
            {
                Varyings o; float3 w = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(w);
                o.place = float4(w, saturate(o.positionCS.w * unity_FogParams.z + unity_FogParams.w)); o.normal = TransformObjectToWorldDir(i.normalOS.xyz, true); o.tint = SRGBToLinear(i.tint.rgb); return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal), away = normalize(i.place.xyz - _WorldSpaceCameraPos); half face = abs(dot(n, away));
                if (_Holo.x > 0.5)
                {
                    float up = i.place.y - _Holo.w; half line1 = 0.72 + 0.28 * sin(up * 260 - _Time.y * 5); half rim = pow(1 - face, 2.2);
                    half band = exp(-abs(frac(up * 0.32 - _Time.y * 0.16) - 0.5) * 34) * 0.9, there = step(up, _Holo.z * 6);
                    return half4(i.tint * ((0.045 + rim * 0.95) * line1 + band * 0.25) * _Holo.y * there * i.place.w, 0);
                }
                half3 r1 = reflect(away, n); float3 far = max((_High.xyz - i.place.xyz) / r1, (_Low.xyz - i.place.xyz) / r1); float t = max(min(min(far.x, far.y), far.z), 0.05);
                half4 seen = SAMPLE_TEXTURECUBE_LOD(_Look, sampler_Look, i.place.xyz + r1 * t - _Eye.xyz, 0.6);
                half f = 0.045 + 0.75 * pow(1 - face, 4.5); half3 c = (seen.rgb * half3(8.6, 10, 12.2) + seen.a * _LabDay.rgb) * f;
                return half4(c * i.place.w, saturate(f * 0.8 + 0.02) * i.place.w);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
