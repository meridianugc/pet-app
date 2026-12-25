// Old European fronts: city walls (Tower.hlsl) with shutters, stone surrounds and arched heads
// (Palazzo.hlsl). One material does a whole street: which paint and which shutters a building has
// is counted from where its texture starts (every 128 m is another building).
Shader "PocketPet/Palazzo"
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
        _Wall0 ("Wall 0", Color) = (0.8, 0.6, 0.4, 1)
        _Wall1 ("Wall 1", Color) = (0.8, 0.6, 0.4, 1)
        _Wall2 ("Wall 2", Color) = (0.8, 0.6, 0.4, 1)
        _Wall3 ("Wall 3", Color) = (0.8, 0.6, 0.4, 1)
        _Wall4 ("Wall 4", Color) = (0.8, 0.6, 0.4, 1)
        _Wall5 ("Wall 5", Color) = (0.8, 0.6, 0.4, 1)
        _Wall6 ("Wall 6", Color) = (0.8, 0.6, 0.4, 1)
        _Wall7 ("Wall 7", Color) = (0.8, 0.6, 0.4, 1)
        _Shutter0 ("Shutters 0", Color) = (0.2, 0.3, 0.25, 1)
        _Shutter1 ("Shutters 1", Color) = (0.2, 0.3, 0.25, 1)
        _Shutter2 ("Shutters 2", Color) = (0.2, 0.3, 0.25, 1)
        _Shutter3 ("Shutters 3", Color) = (0.2, 0.3, 0.25, 1)
        _Shut ("Shutter width, shut in 17, head, surround", Vector) = (0.5, 4, 0, 0.12)
        _Foot ("Cut stone tint", Color) = (0.7, 0.65, 0.55, 1)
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
            float4 _Cell, _Win, _Bars, _Life, _Shut;
            half4 _Wall0, _Wall1, _Wall2, _Wall3, _Wall4, _Wall5, _Wall6, _Wall7, _Shutter0, _Shutter1, _Shutter2, _Shutter3, _Foot;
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
            #include "Assets/PocketPet/Shaders/Tower.hlsl"
            #include "Assets/PocketPet/Shaders/Palazzo.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MetallicGlossMap); SAMPLER(sampler_MetallicGlossMap);
            TEXTURECUBE(_SkyMirror); SAMPLER(sampler_SkyMirror);
            float _CityNight;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 tangentWS : TEXCOORD2;
                float3 uv : TEXCOORD3;      // z: how far from the eye
                nointerpolation half3 wall : TEXCOORD4;
                nointerpolation half3 shutter : TEXCOORD5;
                nointerpolation float2 which : TEXCOORD6;   // x: building, y: 0 windows, 1 plain, 2 cut stone
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = TransformObjectToWorldDir(i.tangentOS.xyz);
                o.uv = float3(i.uv, o.positionCS.w);
                // Corners sit on the edge of their stretch, so look a little to the inside of it.
                float id = floor(i.uv.x * 2 / 128 + 0.0001);
                o.which = float2(id, floor(i.uv.y * 2 / 256 + 0.0001));
                float a = fmod(id, 8), b = fmod(floor(id / 8), 4);
                half3 lo = a < 1 ? _Wall0.rgb : a < 2 ? _Wall1.rgb : a < 3 ? _Wall2.rgb : _Wall3.rgb;
                half3 hi = a < 5 ? _Wall4.rgb : a < 6 ? _Wall5.rgb : a < 7 ? _Wall6.rgb : _Wall7.rgb;
                o.wall = a < 4 ? lo : hi;
                o.shutter = b < 1 ? _Shutter0.rgb : b < 2 ? _Shutter1.rgb : b < 3 ? _Shutter2.rgb : _Shutter3.rgb;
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
                p.x -= i.which.x * 128; p.y -= i.which.y * 256;
                TowerHit h = (TowerHit)0; PalazzoHit z = (PalazzoHit)0; z.sun = 1; z.slat = 1;
                if (i.which.y < 0.5)
                {
                    // Every building starts somewhere else in the endless row of rooms.
                    h = LookAtWall(k, float2(p.x + i.which.x * _Cell.x * 50, p.y), w, -float3(dot(v, t), dot(v, up), dot(v, n)), toSun, _CityNight);
                    z = DressWall(k, _Shut, p, w, toSun, i.which.x, h);
                }
                else if (i.which.y > 1.5) z = CutStone(p, w);

                half shadow = sun.shadowAttenuation;
                // Less sky reaches the bottom of a street.
                half open = 0.62 + 0.38 * saturate(i.positionWS.y / 24);
                half3 sunlight = sun.color * shadow * z.sun;

                // The wall.
                float2 uv = i.uv.xy * _BaseMap_ST.xy;
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                half grain = paint.g;
                paint *= i.wall;
                // Old paint: big soft patches where the sun and the rain have been at it.
                half2 old = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, i.uv.xy * 0.031 + i.which.x * 0.37).ga;
                paint *= 0.90 + 0.2 * old.x;
                half4 mask = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, uv);
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv));
                half stone = max(max(h.band, h.open * h.reveal), z.stone);
                paint = lerp(paint, (i.which.y > 1.5 ? _Foot.rgb : _Trim.rgb) * (0.7 + 0.5 * grain), stone);
                paint = lerp(paint * (1 - 0.55 * z.groove), i.shutter * z.slat, z.shutter);
                float calm = 1 - max(stone * 0.7, z.shutter);
                float3 bump = normalize(t * (b.x * calm + z.lean.x) + up * (b.y * calm + z.lean.y) + n * b.z);
                // Rain and soot run down under the bands and sills.
                half dirt = 1 - 0.13 * SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_MetallicGlossMap, float2(i.uv.x * 0.9, i.uv.y * 0.06)).g * (1 - max(stone, z.shutter));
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

                // Only a breath of haze: nothing round these walls (roofs, trees, ground) fades with distance, so
                // walls that did turned white under roofs in full color.
                half clearAir = max(saturate(i.uv.z * unity_FogParams.z + unity_FogParams.w), 0.88);
                return half4(lerp(unity_FogColor.rgb, col, clearAir), 1);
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
