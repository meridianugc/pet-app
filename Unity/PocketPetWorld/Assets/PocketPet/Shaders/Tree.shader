// Trees and bushes: bark and leaves cut from one picture (Tools/nature/leaves.py), moving in the wind,
// with sunlight glowing through the leaves. Vertex color: r how far it swings, g its own beat,
// b how much light gets that deep into the crown, a 1 for leaves and 0 for bark. See Trees.cs.
Shader "PocketPet/Tree"
{
    Properties
    {
        _BaseMap ("Bark and leaves", 2D) = "white" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _Wind ("Wind", Float) = 1
        _Season ("Leaf tint", Color) = (1, 1, 1, 1)
        _Bloom ("Blossom color, a how much of it", Color) = (1, 1, 1, 0)
        _Snow ("Snow on the boughs", Range(0, 1)) = 0
        [Toggle(_SMOOTH_EDGES)] _SmoothEdges ("Smooth edges (needs MSAA)", Float) = 0
        [HideInInspector] _AlphaToMask ("", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseMap_TexelSize;
            half4 _Season;
            half4 _Bloom;
            float _Wind;
            float _Snow;
            float _SmoothEdges;
            float _AlphaToMask;
        CBUFFER_END
        #include "Season.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // The whole tree leans with slow gusts that roll across the land; each twig then flutters by itself.
        float3 Blow(float3 ws, half4 c)
        {
            float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
            float t = _Time.y, tall = max(ws.y - root.y, 0);
            float along = dot(root.xz, float2(0.05, 0.032));
            float gust = 0.45 + 0.35 * sin(t * 0.42 - along) + 0.2 * sin(t * 1.05 - along * 2.3);
            float lean = gust * tall * tall * 0.0011 + sin(t * 1.35 + root.x + root.z) * tall * 0.0035;
            float beat = c.g * 6.283 + root.x * 0.7;
            float3 flutter = float3(sin(t * 2.1 + beat) + 0.4 * sin(t * 5.3 + beat * 2), 0.7 * sin(t * 2.7 + beat * 1.7), cos(t * 1.8 + beat * 1.3));
            ws += (float3(0.86, 0, 0.5) * lean + flutter * c.r * (0.018 + 0.04 * gust)) * _Wind;
            return ws;
        }

        // Keeps leaves whole in the distance, where small pictures blur their edges away.
        half Cut(half alpha, float2 uv)
        {
            float2 px = uv * _BaseMap_TexelSize.zw; float2 dx = ddx(px), dy = ddy(px);
            float mip = max(0, 0.5 * log2(max(dot(dx, dx), dot(dy, dy))));
            alpha *= 1 + mip * 0.12;
            return alpha;
        }

        // Oak, linden and birch leaves turn and fall, needles and hedges don't (the cells of the picture, see Trees.cs).
        bool Turns(float2 uv, float z) { return uv.x > 0.5 && (uv.y > 0.75 || uv.y > 0.5 && uv.x < 0.75) && z > _SeasonSnow.y && z < 2350; }
        // Whole twigs come down, each at its own time. A few hang on all winter.
        void Fall(half leaf, half beat, float2 uv, float z) { if (leaf > 0.5 && _SeasonLeaf.y > 0.001 && Turns(uv, z)) clip(beat - _SeasonLeaf.y * 0.84); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _SMOOTH_EDGES
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                float2 uv : TEXCOORD2;
                half4 tint : TEXCOORD3; // rgb this tree's own shade, a fog
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = Blow(TransformObjectToWorld(i.positionOS.xyz), i.color);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                o.uv = i.uv;
                // No two trees are quite the same green.
                float2 root = float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23);
                float h = frac(sin(dot(floor(root * 4), float2(12.9898, 78.233))) * 43758.5453), k = frac(h * 17.31);
                half3 own = half3(0.86 + 0.24 * h, 0.90 + 0.12 * k, 0.80 + 0.2 * k);
                o.tint = half4(lerp(half3(1, 1, 1) * (0.88 + 0.2 * k), own, i.color.a), ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                Fall(i.color.a, i.color.g, i.uv, i.positionWS.z);
                half leaf = i.color.a, alpha = lerp(1, Cut(t.a, i.uv), leaf);
                #if defined(_SMOOTH_EDGES)
                    alpha = saturate((alpha - 0.42) / max(fwidth(alpha), 0.001) + 0.5);
                    clip(alpha - 0.02);
                #else
                    clip(alpha - 0.42);
                    alpha = 1;
                #endif

                half3 n = normalize(i.normalWS);
                half3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv));
                half3 side = normalize(cross(half3(0, 1, 0), n) + half3(0.001, 0, 0)), up = cross(n, side);
                n = normalize(n + (side * bump.x + up * bump.y) * lerp(1.0, 0.7, leaf));

                // The picture is a touch too green for daylight: calm it down a little.
                half3 base = t.rgb; half gray = dot(base, half3(0.3, 0.59, 0.11));
                base = lerp(base, lerp(gray.xxx, base, 0.8) * _Season.rgb, leaf) * i.tint.rgb;

                // The year goes through the leaves: blossom, then green, then gold and red, and brown for those that stay.
                if (leaf > 0.5 && _SeasonLeaf.x + _SeasonLeaf.z > 0.001 && Turns(i.uv, i.positionWS.z))
                {
                    float grove = SeasonPatches(i.positionWS.xz * 0.07), own = SeasonPatches(i.positionWS.xz * 0.19 + 31);
                    half turned = saturate(_SeasonLeaf.x * 2.1 - grove * 0.7 - i.color.g * 0.35);
                    half3 gold = lerp(half3(1.15, 0.72, 0.10), half3(1.10, 0.34, 0.05), smoothstep(0.35, 0.6, own)); gold = lerp(gold, half3(0.72, 0.10, 0.05), smoothstep(0.62, 0.8, own));
                    gold = lerp(gold, half3(0.40, 0.27, 0.16), saturate(_SeasonLeaf.y * 1.6 - 0.6));
                    base = lerp(base, gold * (0.25 + 1.9 * gray) * i.tint.rgb, turned);
                    half bloom = _SeasonLeaf.z * smoothstep(0.55, 0.68, own);
                    base = lerp(base, lerp(half3(1, 0.93, 0.94), half3(1, 0.70, 0.79), step(0.5, grove)) * (0.62 + 1.1 * gray) * i.tint.rgb, bloom);
                }

                // In blossom the leaves are petals: pale, with the picture's light and dark kept.
                base = lerp(base, _Bloom.rgb * (0.62 + 1.1 * gray) * i.tint.rgb, leaf * _Bloom.a);

                // Snow lies on what looks up, thickest on the outside of the crown.
                half load = max(_Snow, _SeasonSnow.x * SeasonLand(i.positionWS.z) * 0.9) * saturate(n.y * 1.5 + 0.1 + (t.g - 0.3) * 1.2) * lerp(0.25, 1, i.color.b) * lerp(0.35, 1, leaf);
                base = lerp(base, half3(0.90, 0.94, 0.98), saturate(load));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half fade = GetMainLightShadowFade(i.positionWS), shadow = lerp(sun.shadowAttenuation, 1, fade);
                half open = i.color.b;
                half facing = dot(n, sun.direction);
                half direct = lerp(saturate(facing), saturate(facing * 0.72 + 0.28), leaf);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // Looking toward the sun, leaves light up from behind.
                half through = pow(saturate(dot(view, -normalize(sun.direction + n * 0.35))), 3) * 0.9 + 0.16;
                half3 glow = base * half3(1.15, 1.25, 0.5) * through * leaf;
                half shine = pow(saturate(dot(n, normalize(sun.direction + view))), 24) * 0.10 * leaf;
                half3 lit = base * SampleSH(n) * lerp(0.75, 1.2, open)
                    + (base * direct + glow + shine) * sun.color * shadow * lerp(0.6, 1.05, open);
                return half4(MixFog(lit, i.tint.a), alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half2 leaf : TEXCOORD1; float z : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = Blow(TransformObjectToWorld(i.positionOS.xyz), i.color);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - ws);
                #else
                    float3 toLight = _LightDirection;
                #endif
                o.z = ws.z; o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, toLight, toLight)));
                o.uv = i.uv; o.leaf = i.color.ag;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                clip(lerp(1, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a, i.leaf.x) - 0.42); Fall(i.leaf.x, i.leaf.y, i.uv, i.z);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half2 leaf : TEXCOORD1; float z : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = Blow(TransformObjectToWorld(i.positionOS.xyz), i.color); o.z = ws.z; o.positionCS = TransformWorldToHClip(ws);
                o.uv = i.uv; o.leaf = i.color.ag;
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                clip(lerp(1, Cut(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a, i.uv), i.leaf.x) - 0.42); Fall(i.leaf.x, i.leaf.y, i.uv, i.z);
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
