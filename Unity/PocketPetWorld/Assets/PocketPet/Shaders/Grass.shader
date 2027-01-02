// Grass around you: blades up close, wider ones farther out, and clumps of tall grass and wildflowers
// on open land. Meadow.cs lays the blades out and draws a little map of the ground from above
// (the "Map" pass) that says where the lawn is, how high it lies and what color it has. Blades that
// would stand on anything else fold away to nothing.
Shader "PocketPet/Grass"
{
    Properties
    {
        _BaseMap ("Clumps", 2D) = "white" {}
        _Kind ("0 near blades, 1 far blades, 2 clumps", Float) = 0
        _Tint ("Map color (linear), a: 0 no grass, 1 mown, 2 wild", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+1" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _Tint;
            float _Kind;
        CBUFFER_END
        float4 _GrassMapAt;     // x, z of the middle, 1 / width, height of its bottom
        float4 _GrassSlope;     // how the land leans here, x and z: the map lies along the hillside
        float4 _GrassAt;        // where you are, w: how much grass (0 to 1)
        #include "Season.hlsl"
        float Lean(float2 xz) { return dot(xz - _GrassMapAt.xy, _GrassSlope.xy); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;   // the root
                half4 color : COLOR;            // four random numbers
                float2 uv : TEXCOORD0;          // x: left to right, -1 to 1. y: root to tip
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;            // rgb, a: 1 for clumps
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 more : TEXCOORD2;         // fog, how much light gets in, shine through
            };

            float Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float Patches(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half4 Ground(float2 xz) { return SAMPLE_TEXTURE2D_LOD(_GrassMap, sampler_GrassMap, (xz - _GrassMapAt.xy) * _GrassMapAt.z + 0.5, 0); }

            Varyings vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                float3 root = TransformObjectToWorld(i.positionOS.xyz);
                half4 r = i.color; float mine = Hash(floor(root.xz * 50));
                half4 g = Ground(root.xz);
                float away = distance(root.xz, _GrassAt.xz);
                float edge = _Kind < 0.5 ? 1 - smoothstep(6.5, 8.6, away) : _Kind < 1.5 ? smoothstep(6, 8, away) * (1 - smoothstep(17, 23, away)) : 1 - smoothstep(36, 47, away);
                bool wild = g.a > 11;
                float land = g.a - (wild ? 12 : 2), show = step(1, g.a) * edge * _GrassAt.w;
                // Anything but lawn close by: a mown strip along roads and walls.
                float open = 1;
                if (wild) open = step(11, Ground(root.xz + float2(2.2, 0)).a) * step(11, Ground(root.xz - float2(2.2, 0)).a) * step(11, Ground(root.xz + float2(0, 2.2)).a) * step(11, Ground(root.xz - float2(0, 2.2)).a);
                float rough = Patches(root.xz * 0.09) * 0.65 + Patches(root.xz * 0.31) * 0.35;
                float tall = lerp(0.055, 0.105, r.x) * lerp(0.75, 1.15, mine);
                if (wild) tall = lerp(tall * 1.15, lerp(0.14, 0.42, r.x) * lerp(0.45, 1.25, rough), open);
                float wide = _Kind < 0.5 ? lerp(0.0042, 0.0075, r.z) : 0.026;
                half3 col = g.rgb * lerp(0.82, 1.22, mine) * lerp(half3(1, 1, 1), half3(1.28, 1.08, 0.72), saturate(r.z * 1.6 - 0.9) * (wild ? 1 : 0.6));
                if (_Kind > 1.5)
                {
                    // Clumps only out in the open, and gathered in drifts.
                    show *= (wild ? 1 : 0) * open * step(0.52 + 0.3 * mine, rough + 0.12);
                    tall = lerp(0.5, 0.85, r.x); wide = tall * 0.55; col = 1;
                }
                // The year: straw in the dry months, crocuses and daisies in spring, only tips showing through the snow.
                float land2 = SeasonLand(root.z), white = _SeasonSnow.x * land2; bool flower = false;
                col *= lerp(half3(1, 1, 1), _SeasonGrass.rgb, land2);
                if (_Kind < 0.5 && r.w * 0.6 + mine * 0.4 < 0.075 * _SeasonLeaf.w * land2 * step(0.42, rough))
                {
                    flower = true; tall = lerp(0.09, 0.15, r.x); wide *= 1.2;
                    float which = frac(mine * 7.3 + r.z);
                    if (i.uv.y > 0.4) { col = which < 0.4 ? half3(0.95, 0.93, 0.86) : which < 0.7 ? half3(0.98, 0.70, 0.08) : half3(0.42, 0.20, 0.72); wide = 0.013; }
                }
                // Texas in April: bluebonnets in long drifts, a paintbrush here and there. (Its fields lie by themselves at this end of the world.)
                if (_Kind < 1.5 && wild && root.x > 11200 && root.z < -8000 && r.w * 0.5 + mine * 0.5 < 0.42 * smoothstep(0.56, 0.7, Patches(root.xz * float2(0.017, 0.034))))
                {
                    flower = _Kind < 0.5; tall = lerp(0.2, 0.36, r.x);
                    if (i.uv.y > 0.4) { col = mine < 0.05 ? half3(0.80, 0.13, 0.05) : lerp(half3(0.06, 0.08, 0.46), half3(0.22, 0.26, 0.74), r.z); wide = _Kind < 0.5 ? 0.017 : 0.034; }
                }
                // Meadows abroad: poppies in one place, cornflowers, buttercups or ox-eye daisies in the next.
                if (_Kind < 1.5 && wild && open > 0.5 && root.x < 11000 && root.z < -5000 && r.w * 0.5 + mine * 0.5 < 0.24 * smoothstep(0.5, 0.72, Patches(root.xz * 0.041)))
                {
                    flower = _Kind < 0.5; tall = lerp(0.24, 0.44, r.x); float sort = saturate(Patches(root.xz * 0.013 + 40) + (r.z - 0.5) * 0.35);
                    if (i.uv.y > 0.4) { col = sort < 0.34 ? half3(0.72, 0.045, 0.02) : sort < 0.5 ? half3(0.10, 0.14, 0.66) : sort < 0.68 ? half3(0.92, 0.66, 0.05) : half3(0.90, 0.89, 0.82); wide = _Kind < 0.5 ? 0.016 : 0.032; }
                }
                tall *= 1 - 0.72 * saturate(white * 1.2); if (_Kind > 1.5) tall *= 1 - 0.35 * _SeasonGrass.w;
                col = lerp(col, half3(0.80, 0.84, 0.90), saturate(white * 1.3 - 0.35 * i.uv.y));
                tall *= show; wide *= show > 0.001 ? (_Kind < 0.5 ? 1 + away * 0.13 : 1) : 0;

                float a = r.y * 6.2832 + mine * 6.2832; float2 dir = float2(cos(a), sin(a));
                float t = i.uv.y, time = _Time.y;
                float along = dot(root.xz, float2(0.09, 0.055));
                float gust = 0.45 + 0.35 * sin(time * 0.55 - along) + 0.2 * sin(time * 1.4 - along * 2.7);
                float sway = (0.10 + gust * 0.34) + 0.12 * sin(time * 2.6 + r.w * 6.28 + root.x * 1.3);
                float3 ws = root; ws.y = _GrassMapAt.w + Lean(root.xz) + land - 0.004;
                ws.xz += dir * i.uv.x * wide * (_Kind > 1.5 ? 1 : flower ? 1 - 0.55 * t : 1 - t * t);
                ws.y += t * tall;
                float2 lean = float2(-dir.y, dir.x) * (_Kind > 1.5 ? 0.1 : lerp(0.15, 0.75, r.w)) + float2(0.86, 0.5) * sway;
                ws.xz += lean * t * t * tall * 0.8;
                if (show <= 0.001) ws = float3(0, -9000, 0);

                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.color = half4(col, _Kind > 1.5 ? 1 : 0);
                o.uv = float2(0.75 + (i.uv.x * 0.5 + 0.5) * 0.25, t * 0.25);
                o.more = half3(ComputeFogFactor(o.positionCS.z), lerp(0.74, 1.14, t), t);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 base = i.color.rgb;
                if (i.color.a > 0.5)
                {
                    half4 p = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                    clip(p.a - 0.4);
                    base = p.rgb * 0.9;
                }
                // Shadows are looked up a little higher, or the lawn itself would darken every root.
            Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS + float3(0, 0.07, 0)));
                half shadow = lerp(sun.shadowAttenuation, 1, GetMainLightShadowFade(i.positionWS));
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half through = pow(saturate(dot(view, -sun.direction) * 0.5 + 0.5), 4) * 0.7 * i.more.z;
                half3 lit = base * (sun.color * shadow * (saturate(sun.direction.y) * 0.85 + 0.12) + SampleSH(half3(0, 1, 0))) * i.more.y;
                lit += base * half3(1.2, 1.2, 0.5) * through * sun.color * shadow;
                return half4(MixFog(lit, i.more.x), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Map"
            Tags { "LightMode" = "GrassMap" }
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; float high : TEXCOORD0; };
            #define MapDeep 6.0

            Varyings vert(float4 p : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(p.xyz);
                float2 at = (ws.xz - _GrassMapAt.xy) * _GrassMapAt.z * 2; o.high = ws.y - _GrassMapAt.w - Lean(ws.xz);
                float z = o.high / MapDeep;
                #if UNITY_REVERSED_Z
                    o.positionCS = float4(at, z, 1);
                #else
                    o.positionCS = float4(at, 1 - 2 * z, 1);
                #endif
                #if UNITY_UV_STARTS_AT_TOP
                    o.positionCS.y = -o.positionCS.y;
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return _Tint.a < 0.5 ? 0 : half4(_Tint.rgb, i.high + (_Tint.a > 1.5 ? 12 : 2)); }
            ENDHLSL
        }

        // How high the top thing is, from above: what keeps the snow off the ground under it (SnowCover.cs).
        Pass
        {
            Name "Cover"
            Tags { "LightMode" = "GrassCover" }
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 _CoverFrom;      // x, z of the middle, 1 / its width, height of its bottom
            struct Varyings { float4 positionCS : SV_POSITION; float high : TEXCOORD0; };

            Varyings vert(float4 p : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(p.xyz);
                float2 at = (ws.xz - _CoverFrom.xy) * _CoverFrom.z * 2; o.high = ws.y;
                float z = saturate((ws.y - _CoverFrom.w) / 260);
                #if UNITY_REVERSED_Z
                    o.positionCS = float4(at, z, 1);
                #else
                    o.positionCS = float4(at, 1 - 2 * z, 1);
                #endif
                #if UNITY_UV_STARTS_AT_TOP
                    o.positionCS.y = -o.positionCS.y;
                #endif
                return o;
            }
            float4 frag(Varyings i) : SV_Target { return i.high; }
            ENDHLSL
        }

        // Roads and sidewalks, also where they climb out of the top of the map: the land is cut away under them, so without this
        // the flowers of the ground below came up through the asphalt on every hill.
        Pass
        {
            Name "Paved"
            Tags { "LightMode" = "GrassPaved" }
            ZWrite On ZTest LEqual ZClip False
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct Varyings { float4 positionCS : SV_POSITION; float high : TEXCOORD0; };
            #define MapDeep 6.0

            Varyings vert(float4 p : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(p.xyz);
                float2 at = (ws.xz - _GrassMapAt.xy) * _GrassMapAt.z * 2; o.high = ws.y - _GrassMapAt.w - Lean(ws.xz);
                float z = o.high / MapDeep;
                #if UNITY_REVERSED_Z
                    o.positionCS = float4(at, z, 1);
                #else
                    o.positionCS = float4(at, 1 - 2 * z, 1);
                #endif
                #if UNITY_UV_STARTS_AT_TOP
                    o.positionCS.y = -o.positionCS.y;
                #endif
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
