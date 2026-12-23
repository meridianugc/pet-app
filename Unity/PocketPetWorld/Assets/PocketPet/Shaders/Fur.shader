// An animal's coat (Fur.cs): thin skins one over the other, each showing only the cut ends of its hairs,
// thinner toward the tips. Vertex color is the coat's color; uv is where the hair is rooted, w how far out this skin sits.
Shader "PocketPet/Fur"
{
    Properties
    {
        _Density ("Hairs across the animal", Float) = 330
        _Under ("Undercoat (the animal itself)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Density, _Under;
        CBUFFER_END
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 root : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 color : COLOR; float4 root : TEXCOORD2; half fog : TEXCOORD3; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                // A breath of wind in the tips.
                float h = i.root.w;
                o.positionWS += float3(sin(_Time.y * 1.7 + i.root.x * 9), 0, cos(_Time.y * 1.3 + i.root.z * 7)) * 0.0012 * h * h * (1 - _Under);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color; o.root = i.root; o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float3 Hash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }

            half4 frag(Varyings i) : SV_Target
            {
                float h = i.root.w; float3 p = i.root.xyz * _Density;
                // Hairs gather in small tufts that lean together toward the tip.
                float3 tuft = Hash(floor(p / 5.0)) - 0.5;
                float3 q = p + tuft * h * 1.2, cell = floor(q), r = Hash(cell);
                half tip = 1;
                if (_Under < 0.5)
                {
                    float reach = 0.55 + 0.45 * r.x, d = length(frac(q) - 0.5 - (r - 0.5) * 0.35);
                    float thick = 0.52 * (1 - pow(saturate(h / reach), 1.6));
                    // Far off, single hairs are finer than a pixel: let them widen into a soft edge.
                    float blur = saturate(length(fwidth(p)) - 0.6);
                    clip(lerp(thick - d, (reach - h) * 0.4, blur));
                }
                half3 n = SafeNormalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half nv = saturate(dot(n, view));
                // Pale at the root, deep in the middle, light at the tips; no two hairs alike.
                float patch = 0.5 + 0.25 * sin(p.x * 0.045 + 2 * sin(p.y * 0.03)) + 0.25 * sin(p.z * 0.05 + p.y * 0.04);
                half3 base = i.color.rgb * (0.80 + 0.28 * r.y + 0.14 * (patch - 0.5)) * lerp(0.50, 1.12, _Under > 0.5 ? 0.55 : saturate(0.12 + h * 1.05));

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shadow = lerp(sun.shadowAttenuation, 1, GetMainLightShadowFade(i.positionWS));
                half nl = dot(n, sun.direction);
                half3 strand = normalize(half3(0, -0.6, 0) + n * 0.5 + half3(0.01, 0, 0));
                half along = dot(strand, normalize(sun.direction + view));
                half shine = pow(sqrt(saturate(1 - along * along)), 28) * 0.10 * h;
                half3 c = base * SampleSH(n) * (0.75 + 0.35 * h);
                c += sun.color * shadow * (base * saturate(nl * 0.75 + 0.25) + shine * saturate(nl + 0.3));
                // Light caught in the loose ends around the outline.
                half rim = pow(1 - nv, 3) * h;
                c += base * rim * (SampleSH(n) * 0.5 + sun.color * shadow * (0.25 + 0.9 * pow(saturate(dot(view, -sun.direction)), 2)));
                return half4(MixFog(c, i.fog), 1);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - ws);
                #else
                    float3 toLight = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, toLight)));
            }
            half4 frag() : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; float4 root : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float h : TEXCOORD0; };
            Varyings vert(Attributes i) { Varyings o; UNITY_SETUP_INSTANCE_ID(i); o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.h = i.root.w; return o; }
            half frag(Varyings i) : SV_Target { clip(0.01 - i.h); return i.positionCS.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
