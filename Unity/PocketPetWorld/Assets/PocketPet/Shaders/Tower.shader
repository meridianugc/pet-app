// City walls: see Tower.hlsl. One flat face becomes floors of set-back windows with rooms behind.
Shader "PocketPet/Tower"
{
    Properties
    {
        [MainColor] _BaseColor ("Wall tint", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap ("Wall", 2D) = "white" {}
        _BumpMap ("Wall bumps", 2D) = "bump" {}
        _MetallicGlossMap ("Wall shine", 2D) = "gray" {}
        _Trim ("Stone band and window sides", Color) = (0.6, 0.57, 0.5, 1)
        _Frame ("Frames", Color) = (0.1, 0.1, 0.1, 1)
        _Glass ("Glass", Color) = (0.8, 0.9, 0.95, 1)
        _Cell ("Bay, floor, bays per room, room depth", Vector) = (2.4, 3.4, 1, 4)
        _Win ("Margin, sill, head, set back", Vector) = (0.6, 0.8, 2.7, 0.22)
        _Bars ("Panes across, up, bar, band", Vector) = (1, 2, 0.05, 0.14)
        _Life ("Lit, curtains, mirror, office", Vector) = (0.45, 0.6, 0.06, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _Trim, _Frame, _Glass;
            float4 _Cell, _Win, _Bars, _Life;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Tower.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURECUBE(_SkyMirror); SAMPLER(sampler_SkyMirror);
            TEXTURE2D(_CityShade); SAMPLER(sampler_CityShade);
            float4 _CityShadeAt;
            float _CityNight;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 tangentWS : TEXCOORD2;
                float3 uv : TEXCOORD3;      // z: how far from the eye
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = TransformObjectToWorldDir(i.tangentOS.xyz);
                o.uv = float3(i.uv, o.positionCS.w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), t = normalize(i.tangentWS), up = cross(t, n) * -1;
                up *= up.y < 0 ? -1 : 1;
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float2 p = i.uv.xy * 2, w = max(fwidth(p), 1e-4);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 toSun = float3(dot(sun.direction, t), dot(sun.direction, up), dot(sun.direction, n));
                TowerLook k; k.cell = _Cell; k.win = _Win; k.bars = _Bars; k.life = _Life;
                TowerHit h = LookAtWall(k, p, w, -float3(dot(v, t), dot(v, up), dot(v, n)), toSun, _CityNight);

                half shadow = sun.shadowAttenuation;
                // Past the live shadows: the shade other towers throw, looked up (FarShade in Horizon.cs).
                float2 su = (i.positionWS.xz + n.xz * 5 - _CityShadeAt.xy) * _CityShadeAt.z;
                float reach = SAMPLE_TEXTURE2D_LOD(_CityShade, sampler_CityShade, su, 0).r;
                shadow *= lerp(1, saturate((i.positionWS.y - reach) * 0.3 + 0.5), _CityShadeAt.w * smoothstep(70, 125, i.uv.z));
                // Less sky reaches the bottom of a street.
                half open = 0.62 + 0.38 * saturate(i.positionWS.y / 24);
                half3 sunlight = sun.color * shadow;

                // The wall.
                float2 uv = i.uv.xy * _BaseMap_ST.xy;
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv));
                half stone = max(h.band, h.open * h.reveal);
                paint = lerp(paint, _Trim.rgb * (0.86 + 0.28 * paint.g / max(_BaseColor.g * 0.6, 0.05) * 0.5), stone);
                float3 bump = normalize(t * b.x * (1 - stone * 0.7) + up * b.y * (1 - stone * 0.7) + n * b.z);
                // Rain and soot run down under the bands and sills.
                half dirt = 1 - 0.13 * SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, float2(i.uv.x * 0.9, i.uv.y * 0.06)).g * (1 - stone);
                half3 sky = SampleSH(bump) * open;
                half3 wall = paint * dirt * (sunlight * saturate(dot(bump, sun.direction)) + sky * mask.g);
                wall *= 1 - 0.4 * h.open * h.reveal;

                // The window.
                float2 q = float2(Rnd(h.pane + 0.7), Rnd(h.pane + 9.4)) - 0.5;
                float3 gn = normalize(n + (t * (q.x + 0.35 * sin(p.y * 2.3 + q.x * 40)) + up * (q.y + 0.35 * sin(p.x * 1.9 + q.y * 40))) * 0.022);
                half facing = saturate(dot(gn, v));
                half fres = _Life.z + (1 - _Life.z) * pow(1 - facing, 5);
                float3 r = reflect(-v, gn);
                // Other buildings stand between the glass and the horizon.
                float turn = atan2(r.x, r.z) * 5.1, roof = 0.10 + 0.30 * Rnd(float2(floor(turn), 4.0));
                half blocked = smoothstep(roof + 0.02, roof - 0.02, r.y);
                half3 mirror = SAMPLE_TEXTURECUBE_LOD(_SkyMirror, sampler_SkyMirror, float3(r.x, abs(r.y), r.z), 0.6).rgb;
                half3 street = SampleSH(half3(0, 1, 0)) * 0.24 + sun.color * 0.10 * saturate(sun.direction.y + 0.2);
                mirror = lerp(mirror, street, blocked * 0.85) * _Glass.rgb;
                float3 hv = normalize(sun.direction + v);
                float glint = min(pow(saturate(dot(gn, hv)), 900) * 20, 8) * shadow * h.sunIn;
                half3 day = SampleSH(n) * 0.9 * open + sunlight * saturate(toSun.z) * h.sunIn * 0.55;
                half3 room = h.room * h.shade * day + h.glow;
                half3 pane = room * (1 - fres) * lerp(1, _Glass.rgb, 0.6) + mirror * fres + sun.color * glint;
                half3 bar = _Frame.rgb * (sunlight * saturate(toSun.z) * h.sunIn + SampleSH(n) * 0.85 * open);
                half3 window = lerp(pane, bar, h.frame);
                half3 col = lerp(wall, lerp(window, wall, h.reveal), h.open);

                // No haze of its own: nothing else in the built game has any (Unity leaves the fog out of the other shaders), and walls
                // that faded into the sky past 700 m left far towers standing as bare edges.
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            float4 vert(Attributes i) : SV_POSITION
            {
                float4 c = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.positionOS.xyz), TransformObjectToWorldNormal(i.normalOS), _LightDirection));
                return ApplyShadowClamping(c);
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
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
