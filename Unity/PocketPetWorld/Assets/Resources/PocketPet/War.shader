// The war zones (WarGround.cs). Their light was worked out once, ahead of time (Tools/blender/karsa/bake.py), so all that's
// left to do here is a color, its bumps, and people's shadows close by. Vertices carry: tint, which way the surface is laid
// on (normal.w), and either where they are in the light picture or the light itself.
Shader "PocketPet/War"
{
    Properties
    {
        [MainTexture] _BaseMap ("Color", 2D) = "gray" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _LightMap ("Light picture", 2D) = "gray" {}
        _Gain ("Color gain", Vector) = (2, 2, 2, 1)
        _Tile ("Per meter, bump, shine, light in the picture", Vector) = (0.2, 1, 0, 0)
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
            float4 _WarSun;         // the sun's color as it was worked out with, and in w what white in the light picture means
            float4 _WarFlash;       // a muzzle flash or a blast: where, and how far it reaches
            float4 _WarFlashColor;

            struct Attributes { float4 positionOS : POSITION; float4 normalOS : NORMAL; half4 tint : COLOR; float4 light : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;          // xy the surface, zw the light picture
                float4 place : TEXCOORD1;       // where, and in w the haze
                half4 normal : TEXCOORD2;       // w: which way it's laid on
                half3 tint : TEXCOORD3;
                half4 light : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(w);
                float3 p = (w - _Origin.xyz) * _Tile.x;
                o.uv.xy = i.normalOS.w > 0.7 ? p.xz : i.normalOS.w > 0.2 ? p.xy : p.zy;
                o.uv.zw = i.light.xy;
                o.place = float4(w, saturate(o.positionCS.w * unity_FogParams.z + unity_FogParams.w));
                o.normal = half4(i.normalOS.xyz, i.normalOS.w);         // the pieces are never turned
                o.tint = SRGBToLinear(i.tint.rgb) * _Gain.rgb;
                o.light = half4(SRGBToLinear((half3)i.light.rgb), i.light.a);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 light = i.light;
                UNITY_BRANCH if (_Tile.w > 0.5) light = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, i.uv.zw);
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb * i.tint;
                half3 n = normalize(i.normal.xyz);
                half2 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy)).xy * _Tile.y;
                // Laid on as in a mirror every other time, so its edges meet: the bumps turn round with it.
                b *= 1 - 2 * step(0.5, frac(i.uv.xy * 0.5));
                n = normalize(n + (i.normal.w > 0.7 ? half3(b.x, 0, b.y) : i.normal.w > 0.2 ? half3(b.x, b.y, 0) : half3(0, b.y, b.x)));
                half3 toSun = _MainLightPosition.xyz;
                half sun = saturate(dot(n, toSun)) * light.a;
                float3 away = i.place.xyz - _WorldSpaceCameraPos;
                // People and trucks throw live shadows on it, close by.
                UNITY_BRANCH if (sun > 0.02 && dot(away, away) < 1500)
                    sun *= MainLightRealtimeShadow(TransformWorldToShadowCoord(i.place.xyz + i.normal.xyz * 0.05));
                // Bumps still read in the shade: what looks up sees more sky.
                half shade = 1 + 0.55 * (n.y - i.normal.y) + 0.35 * dot(n.xz - i.normal.xz, toSun.xz);
                // Deep in a house the eye opens up: the darkest corners keep a little of the dust's own light.
                half3 low = light.rgb * _WarSun.w; low += half3(0.150, 0.125, 0.098) * exp(-5 * dot(low, half3(0.3, 0.59, 0.11)));
                half3 all = low * shade + _WarSun.rgb * sun;
                float3 f = _WarFlash.xyz - i.place.xyz; half far = dot(f, f) * _WarFlash.w;
                UNITY_BRANCH if (far < 1) all += _WarFlashColor.rgb * (1 - far) * (1 - far) * saturate(dot(n, normalize((half3)f)) * 0.8 + 0.2);
                half3 c = paint * all;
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
