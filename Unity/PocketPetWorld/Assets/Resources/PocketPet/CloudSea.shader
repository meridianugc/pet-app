// The top of a storm, seen from over it (CloudSea.cs). A sheet that follows you, lifted by a picture of hills made once at the
// start. The moon lights the tops, the valleys are dark, and lightning shows through it from inside.
Shader "PocketPet/CloudSea"
{
    Properties
    {
        [MainTexture] _BaseMap ("Hills", 2D) = "gray" {}
        _Drift ("How far it has blown", Vector) = (0, 0, 0, 0)
        _Home ("Where it's low, how wide", Vector) = (0, 0, 0, 200)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Drift, _Home;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        // How high the cloud stands here: long swells, lumps on them, and far off the tall ones.
        float Hills(float2 p)
        {
            float2 q = p + _Drift.xy;
            float a = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, q / 640, 0).r;
            float b = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, q / 171 + 0.37, 1).r;
            float c = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, (p + _Drift.xy * 0.6) / 1900 + 0.11, 0).r;
            float away = saturate((length(p - _Home.xz) - _Home.w) / 330);
            return (a - 0.5) * 34 + (b - 0.5) * 13 + smoothstep(0.52, 0.80, c) * 190 * away * (0.75 + 0.5 * b);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 _WarSun;
            float4 _StormAt;        // the last lightning: where, and one over how far it reaches, squared
            float4 _StormColor;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 place : TEXCOORD0;       // where, and in w the haze
                half4 normal : TEXCOORD1;       // w: how high it stands
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                float h = Hills(w.xz), hx = Hills(w.xz + float2(9, 0)), hz = Hills(w.xz + float2(0, 9));
                w.y += h;
                o.positionCS = TransformWorldToHClip(w);
                o.place = float4(w, saturate(o.positionCS.w * unity_FogParams.z + unity_FogParams.w));
                o.normal = half4(normalize(float3(h - hx, 9, h - hz)), h);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 q = i.place.xz + _Drift.xy;
                half3 t1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q / 83).rgb;
                half3 t2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, (q + _Drift.xy * 0.5) / 27).rgb;
                half2 b = (t1.gb - 0.5) * 1.5 + (t2.gb - 0.5) * 0.8;
                half3 n = normalize(i.normal.xyz + half3(b.x, 0, b.y));
                half3 toMoon = _MainLightPosition.xyz;
                // Light goes a little way into cloud, so it wraps round what a wall would leave dark.
                half lit = saturate(dot(n, toMoon) * 0.62 + 0.38); lit *= lit;
                half deep = saturate((i.normal.w + 24) / 48 + (t1.r - 0.5) * 0.5);
                half3 c = _WarSun.rgb * (0.05 + 0.62 * lit * (0.35 + 0.65 * deep)) + half3(0.010, 0.014, 0.026) * (0.4 + deep);
                float3 f = i.place.xyz - _StormAt.xyz; half close = saturate(1 - dot(f, f) * _StormAt.w);
                c += _StormColor.rgb * close * close * (0.25 + 0.9 * t1.r) * (1.15 - 0.5 * deep);
                return half4(lerp(unity_FogColor.rgb, c, i.place.w), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { float3 w = TransformObjectToWorld(p.xyz); w.y += Hills(w.xz); return TransformWorldToHClip(w); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
