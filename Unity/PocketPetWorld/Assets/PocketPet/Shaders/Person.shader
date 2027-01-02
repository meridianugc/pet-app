// People up close (Avatar.cs, Tools/people/real): skin the light sinks into, cloth with a weave and a
// soft fuzzy rim, strands of hair with their own shine, wet eyes. One shader, four kinds.
Shader "PocketPet/Person"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        [Normal] _Fine ("Pores or weave", 2D) = "bump" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Gain ("Brightness of the picture", Float) = 1.35
        _Smoothness ("Smoothness", Range(0, 1)) = 0.3
        _Bump ("Bump strength", Float) = 1
        _FineTile ("Fine tiling", Float) = 24
        _FineBump ("Fine strength", Float) = 0.4
        _Ink ("Tattoo sheet, four by two", 2D) = "white" {}
        _InkPick ("Tattoo on the arm, hand, neck (0 none)", Vector) = (0, 0, 0, 0)
        [NoScaleOffset] _Camo ("Camouflage: light, dark, darkest, dust", 2D) = "black" {}
        _CamoTile ("Camouflage tiling (0 for plain cloth)", Float) = 0
        _Camo1 ("Light patches", Color) = (1, 1, 1, 1)
        _Camo2 ("Dark patches", Color) = (1, 1, 1, 1)
        _Camo3 ("Flecks", Color) = (1, 1, 1, 1)
        _Behind ("Trousers near the hips drawn this many metres farther back", Float) = 0
        _Gear ("Gloves and sleeves on the arms (0 bare)", Float) = 0
        _Sleeve ("The sleeve's own color", Color) = (1, 1, 1, 1)
        [KeywordEnum(Cloth, Skin, Hair, Eye)] _Kind ("Kind", Float) = 0
        [Toggle(_SMOOTH_EDGES)] _SmoothEdges ("Smooth edges (needs MSAA)", Float) = 0
        [HideInInspector] _AlphaToMask ("", Float) = 0
        [HideInInspector] _Cull ("", Float) = 2
        [HideInInspector] _Soft ("Blended edges (brows and lashes)", Float) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _Camo1, _Camo2, _Camo3, _Sleeve;
            float _Gain, _Smoothness, _Bump, _FineTile, _FineBump, _CamoTile, _Gear, _Behind;
            float4 _InkPick;
            float _Kind, _SmoothEdges, _AlphaToMask, _Cull, _Soft, _SrcBlend, _DstBlend, _ZWrite;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_Fine); SAMPLER(sampler_Fine);
        TEXTURE2D(_Ink); SAMPLER(sampler_Ink);
        TEXTURE2D(_Camo); SAMPLER(sampler_Camo);

        /// Where a corner lands on the screen. Trousers near the hips count as a little farther off than they are, so a bent
        /// body never pushes them through the jacket over them. People are drawn from their Body bone, so 0 is the hips.
        /// Every pass that draws people by depth has to use this one.
        float4 PersonClip(float3 ws)
        {
            float4 at = TransformWorldToHClip(ws);
            if (_Behind > 0)
            {
                float back = _Behind * saturate((0.34 - distance(ws, TransformObjectToWorld(float3(0, 0, 0)))) * 10);
                float4 q = TransformWorldToHClip(ws - GetWorldSpaceNormalizeViewDir(ws) * back);
                at.z = q.z / q.w * at.w;
            }
            return at;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _KIND_CLOTH _KIND_SKIN _KIND_HAIR _KIND_EYE
            #pragma shader_feature_local_fragment _SMOOTH_EDGES
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            // No screen-space shading on people: at arm's length it turns necks and sleeves blotchy black.
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half4 fogLight : TEXCOORD4;   // x fog, yzw lamps when lit per corner
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = PersonClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale());
                o.uv = i.uv;
                o.fogLight = half4(ComputeFogFactor(o.positionCS.z), VertexLighting(o.positionWS, o.normalWS));
                return o;
            }

            #if defined(_KIND_SKIN)
            /// How much ink is on the skin here. c is the middle of the tattoo in the skin picture, s one tattoo
            /// to the right, u one tattoo up. pick 1 to 8 is the design on the sheet.
            half Inked(float2 uv, float2 gx, float2 gy, float pick, float2 c, float2 s, float2 u)
            {
                if (pick < 0.5) return 0;
                float2x2 back = float2x2(u.y, -u.x, -s.y, s.x) / (s.x * u.y - s.y * u.x);
                float2 q = mul(back, uv - c), cell = float2(0.25, 0.5);
                if (max(abs(q.x), abs(q.y)) > 0.48) return 0;
                float n = floor(pick - 0.5), row = floor(n / 4);
                float2 at = (float2(n - row * 4, 1 - row) + 0.5 + q) * cell;
                half3 p = SAMPLE_TEXTURE2D_GRAD(_Ink, sampler_Ink, at, mul(back, gx) * cell, mul(back, gy) * cell).rgb;
                return saturate((0.62 - dot(p, half3(0.3, 0.59, 0.11))) * 1.7);
            }
            #endif

            half4 frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half alpha = 1;
                #if defined(_KIND_HAIR)
                    #if defined(_SMOOTH_EDGES)
                        alpha = saturate((t.a - 0.4) / max(fwidth(t.a), 0.001) + 0.5);
                        clip(alpha - 0.02);
                    #else
                        clip(t.a - lerp(0.4, 0.02, _Soft)); alpha = lerp(1, t.a, _Soft);
                    #endif
                #endif

                half3 vn = normalize(i.normalWS); if (!front) vn = -vn;
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float away = distance(i.positionWS, GetCameraPositionWS());
                half close = saturate(1.3 - away * 0.22);                 // pores and threads are gone by 6 m
                half3 b = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _Bump);
                #if !defined(_KIND_EYE) && !defined(_KIND_HAIR)
                    half3 f = UnpackNormalScale(SAMPLE_TEXTURE2D(_Fine, sampler_Fine, i.uv * _FineTile), _FineBump * close);
                    b = normalize(half3(b.xy + f.xy, b.z));
                #endif
                #if defined(_KIND_SKIN)
                    // Dressed for war: in the skin picture the hands lie along the bottom, the arms at the top corners.
                    half glove = _Gear > 0 && i.uv.y < 0.2 && i.uv.x > 0.355 && i.uv.x < 0.775;
                    half sleeve = _Gear > 0 && i.uv.y > 0.73 && i.uv.y < 0.9 && (i.uv.x < 0.215 || (i.uv.x > 0.545 && i.uv.x < 0.76 && i.uv.y > 0.79));
                    half4 print = 0;
                    UNITY_BRANCH if (glove + sleeve > 0)
                    {
                        print = SAMPLE_TEXTURE2D_GRAD(_Camo, sampler_Camo, i.uv * 4, ddx(i.uv) * 4, ddy(i.uv) * 4);
                        // Cloth pushed into folds round the arm, deeper where the noise says so.
                        half fold = cos(i.uv.x * 560 + print.a * 5 + i.uv.y * 60) * (0.12 + print.a * 0.4) * sleeve;
                        b = normalize(half3(b.xy * 0.35 + half2(fold, 0), b.z));
                    }
                #endif
                half3 side = normalize(i.tangentWS.xyz), bit = cross(vn, side) * i.tangentWS.w;
                half3 n = normalize(side * b.x + bit * b.y + vn * b.z);

                SurfaceData s = (SurfaceData)0;
                s.albedo = saturate(t.rgb * _BaseColor.rgb * _Gain);
                #if defined(_KIND_CLOTH)
                    // A uniform: printed patches over the same seams and creases, and dust worked into it.
                    if (_CamoTile > 0)
                    {
                        half4 p = SAMPLE_TEXTURE2D(_Camo, sampler_Camo, i.uv * _CamoTile);
                        half3 print = lerp(lerp(lerp(_BaseColor.rgb, _Camo1.rgb, p.r), _Camo2.rgb, p.g), _Camo3.rgb, p.b);
                        print = lerp(print, half3(0.275, 0.205, 0.107), p.a * 0.45);
                        s.albedo = saturate(print * (0.24 + t.g * 0.9) * _Gain);
                    }
                #endif
                s.smoothness = _Smoothness; s.occlusion = 1; s.alpha = 1;
                half nv = saturate(dot(n, view));
                #if defined(_KIND_SKIN)
                    float2 gx = ddx(i.uv), gy = ddy(i.uv);
                    half ink = Inked(i.uv, gx, gy, _InkPick.x, float2(0.6968, 0.8530), float2(0.0045, 0.0400), float2(-0.0350, 0.0040))
                             + Inked(i.uv, gx, gy, _InkPick.y, float2(0.6940, 0.1290), float2(0.0130, 0.0560), float2(-0.0420, -0.0040))
                             + Inked(i.uv, gx, gy, _InkPick.z, float2(0.4030, 0.9200), float2(0.0450, 0.0270), float2(-0.0225, 0.0430));
                    s.albedo = lerp(s.albedo, s.albedo * half3(0.10, 0.12, 0.15), ink * 0.9);
                    // Lips and the oily middle of the face shine a little more than the rest.
                    half red = saturate((t.r - t.g) * 3.5); s.smoothness += red * 0.12 - (1 - nv) * 0.12;
                    half dressed = saturate(glove + sleeve);
                    half3 worn = glove > 0 ? half3(0.085, 0.066, 0.043) * (0.45 + t.g * 0.8) : lerp(lerp(lerp(_Sleeve.rgb, _Camo1.rgb, print.r), _Camo2.rgb, print.g), _Camo3.rgb, print.b) * 0.95;
                    worn = lerp(worn, half3(0.275, 0.205, 0.107), print.a * (glove > 0 ? 0.18 : 0.35));
                    s.albedo = lerp(s.albedo, worn, dressed); s.smoothness = lerp(s.smoothness, glove > 0 ? 0.3 : 0.15, dressed);
                #elif defined(_KIND_HAIR)
                    s.albedo *= front ? 1 : 0.6; s.smoothness = 0.18;
                #endif

                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = view;
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.bakedGI = SampleSH(n); d.vertexLighting = i.fogLight.yzw;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.shadowMask = half4(1, 1, 1, 1);
                half3 c = UniversalFragmentPBR(d, s).rgb;

                Light sun = GetMainLight(d.shadowCoord);
                half shade = lerp(sun.shadowAttenuation, 1, GetMainLightShadowFade(i.positionWS));
                half3 lamp = sun.color * shade;
                half nl = dot(n, sun.direction), sl = dot(vn, sun.direction);
                #if defined(_KIND_SKIN)
                    // Light sinks in and comes out red where the face turns away from it.
                    half3 wrap = saturate((sl + half3(0.42, 0.16, 0.10)) / (1 + half3(0.42, 0.16, 0.10)));
                    c += s.albedo * lamp * max(wrap - saturate(nl), 0) * half3(0.95, 0.55, 0.45) * (1 - dressed);
                    half thin = pow(saturate(dot(view, -sun.direction)), 4) * (1 - nv);      // ears and nose edges against the sun
                    c += s.albedo * half3(1, 0.32, 0.2) * lamp * thin * 0.7 * (1 - dressed);
                #elif defined(_KIND_HAIR)
                    // Two shines along the strands: a pale one, and a wider one in the hair's own color.
                    half3 strand = normalize(half3(0, -1, 0) + vn * dot(half3(0, 1, 0), vn) + half3(0.001, 0, 0));
                    half3 h = normalize(sun.direction + view); half shift = (t.r - 0.5) * 0.45;
                    half a = dot(normalize(strand + vn * (shift + 0.10)), h), e = dot(normalize(strand + vn * (shift - 0.12)), h);
                    half facing = saturate(sl * 0.7 + 0.3);
                    c += lamp * facing * (pow(sqrt(saturate(1 - a * a)), 140) * 0.16 + s.albedo * pow(sqrt(saturate(1 - e * e)), 34) * 0.75);
                    c += s.albedo * lamp * max(saturate(sl * 0.6 + 0.4) - saturate(nl), 0) * 0.5;
                #elif defined(_KIND_CLOTH)
                    c += s.albedo * (d.bakedGI + lamp * saturate(nl * 0.5 + 0.5)) * pow(1 - nv, 3) * 0.35;
                #else
                    c *= lerp(0.72, 1, saturate(0.75 - n.y));             // the lid's shadow on the eye
                #endif
                return half4(MixFog(c, i.fogLight.x), alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _KIND_CLOTH _KIND_SKIN _KIND_HAIR _KIND_EYE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                float3 ws = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 toLight = normalize(_LightPosition - ws);
                #else
                    float3 toLight = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, toLight)));
                o.uv = i.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                #if defined(_KIND_HAIR)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.4);
                #endif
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
            #pragma shader_feature_local_fragment _KIND_CLOTH _KIND_SKIN _KIND_HAIR _KIND_EYE
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = PersonClip(TransformObjectToWorld(i.positionOS.xyz)); o.uv = i.uv;
                return o;
            }
            half frag(Varyings i) : SV_Target
            {
                #if defined(_KIND_HAIR)
                    clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.4);
                #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }

        // Takes people out of the corner shading, which is laid over the whole finished picture (OnePass.cs): up close it makes
        // skin and cloth blotchy. Drawn into the softened shading, where red is how dark: only where the person is what you see.
        Pass
        {
            Name "People stay clear"
            Tags { "LightMode" = "PeopleStayClear" }
            ColorMask R
            Blend Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            TEXTURE2D_FLOAT(_LastDepth);
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float4 on : TEXCOORD0; };
            Varyings vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = PersonClip(TransformObjectToWorld(i.positionOS.xyz)); o.on = ComputeScreenPos(o.positionCS);
                if (o.positionCS.w > 70) o.positionCS = float4(2, 2, 2, 1);     // too far off for the blotches to show
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float seen = LinearEyeDepth(SAMPLE_TEXTURE2D_LOD(_LastDepth, sampler_PointClamp, i.on.xy / i.on.w, 0).r, _ZBufferParams);
                float here = LinearEyeDepth(i.positionCS.z, _ZBufferParams);     // as drawn: trousers near the hips lie farther back (PersonClip)
                clip(0.04 + 0.012 * here - abs(seen - here));
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
