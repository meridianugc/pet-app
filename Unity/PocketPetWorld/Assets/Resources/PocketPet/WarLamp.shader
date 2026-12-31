// Places under the ground (WarGround.cs with people.bytes beside the shapes): every lamp's light was worked out ahead of time
// (Tools/blender/mine/bake.py). Every corner also knows where most of its light comes from, packed in position.w, so bumps
// and wet salt catch the lamp that's really there. One pass, no lights to work out but your torch and a muzzle flash.
Shader "PocketPet/WarLamp"
{
    Properties
    {
        [MainTexture] _BaseMap ("Color", 2D) = "gray" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _LightMap ("Light picture", 2D) = "gray" {}
        _Gain ("Color gain", Vector) = (2, 2, 2, 1)
        _Tile ("Per meter, bump, shine, light in the picture", Vector) = (0.2, 1, 0.1, 0)
        _Origin ("Corner of the place", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Gain, _Tile, _Origin;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_LightMap); SAMPLER(sampler_LightMap);
            float4 _WarGlow;        // how much brighter than the pictures a lamp's glass is, in y how far the lamps are turned up, and in w how far live shadows darken the floor
            float4 _WarFlash;       // a muzzle flash or a blast: where, and how far it reaches
            float4 _WarFlashColor;  // in w: how much of the day is gone (0 day, 1 night)
            float4 _WarTorch;       // the light on your gun: where, and how far it reaches
            float4 _WarTorchWay;    // which way it points, and in w how bright

            struct Attributes { float4 positionOS : POSITION; float4 normalOS : NORMAL; half4 tint : COLOR; float4 light : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;          // xy the surface, zw the light picture
                float4 place : TEXCOORD1;       // where, and in w the haze
                half4 normal : TEXCOORD2;       // w: which way it's laid on
                half3 tint : TEXCOORD3;
                half3 light : TEXCOORD4;
                half3 way : TEXCOORD5;          // to where most of the light comes from
            };

            half3 Way(float w)
            {
                float v = round(w * 32767) + 32512, a = floor(v / 255); float2 p = float2(a, v - a * 255) / 254 * 2 - 1;
                half3 d = half3(p.x, 1 - abs(p.x) - abs(p.y), p.y); half t = saturate(-d.y); d.xz += half2(d.x >= 0 ? -t : t, d.z >= 0 ? -t : t); return normalize(d);
            }

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                float3 p = (w - _Origin.xyz) * _Tile.x;
                o.uv.xy = i.normalOS.w > 0.7 ? p.xz : i.normalOS.w > 0.2 ? p.xy : p.zy;
                o.uv.zw = i.light.xy;
                o.place = float4(w, saturate(o.positionCS.w * unity_FogParams.z + unity_FogParams.w));
                o.normal = i.normalOS;
                o.tint = SRGBToLinear(i.tint.rgb) * _Gain.rgb;
                o.light = SRGBToLinear((half3)i.light.rgb);
                o.way = Way(i.positionOS.w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half3 light = i.light;
                float3 away = i.place.xyz - _WorldSpaceCameraPos; half3 n0 = normalize(i.normal.xyz);
                UNITY_BRANCH if (_Tile.w > 0.5)
                {
                    light = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, i.uv.zw).rgb;
                    // People throw a soft shadow on the floor, away from the lamp nearest you.
                    UNITY_BRANCH if (dot(away, away) < 400)
                        light *= 1 - _WarGlow.w * (1 - dot(away, away) / 400) * (1 - MainLightRealtimeShadow(TransformWorldToShadowCoord(i.place.xyz + n0 * 0.05)));
                }
                light = light * 4 * _WarGlow.y + half3(0.020, 0.016, 0.012);        // never so dark that a phone shows nothing
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb * i.tint;
                half2 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy)).xy * _Tile.y;
                // Laid on as in a mirror every other time, so its edges meet: the bumps turn round with it.
                b *= 1 - 2 * step(0.5, frac(i.uv.xy * 0.5));
                half3 n = normalize(n0 + (i.normal.w > 0.7 ? half3(b.x, 0, b.y) : i.normal.w > 0.2 ? half3(b.x, b.y, 0) : half3(0, b.y, b.x)));
                half3 way = normalize(i.way);
                half k = min(max(dot(n, way) + 0.30, 0.06) / max(dot(n0, way) + 0.30, 0.3), 2.2);
                half3 all = light * k;
                half3 h = normalize(way - (half3)normalize(away)); half gleam = pow(saturate(dot(n, h)), 22) * 0.16 * _Tile.z;
                float3 f = _WarFlash.xyz - i.place.xyz; half far = dot(f, f) * _WarFlash.w;
                UNITY_BRANCH if (far < 1) all += _WarFlashColor.rgb * (1 - far) * (1 - far) * saturate(dot(n, normalize((half3)f)) * 0.8 + 0.2);
                float3 t = i.place.xyz - _WarTorch.xyz; half deep = dot(t, t) * _WarTorch.w;
                UNITY_BRANCH if (_WarTorchWay.w > 0 && deep < 1)
                {
                    half3 tw = normalize((half3)t); half c1 = dot(tw, (half3)_WarTorchWay.xyz); half cone = smoothstep(0.925, 0.985, c1) + 0.10 * smoothstep(0.72, 0.95, c1);
                    all += half3(1, 0.95, 0.86) * _WarTorchWay.w * cone * (1 - deep) * (1 - deep) / (0.35 + deep * 14) * saturate(dot(n, -tw) * 0.85 + 0.15);
                }
                half3 c = _Tile.z < 0 ? i.tint * _WarGlow.x : paint * all + light * gleam;
                return half4(lerp(unity_FogColor.rgb, c, i.place.w), 1);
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
            struct Attributes { float4 positionOS : POSITION; float4 normalOS : NORMAL; };
            float4 vert(Attributes i) : SV_POSITION
            {
                // Pushed back a hand's width: what it shades of itself is in the light picture already.
                float3 w = TransformObjectToWorld(i.positionOS.xyz) - _LightDirection * 0.12;
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, i.normalOS.xyz, _LightDirection)));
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
