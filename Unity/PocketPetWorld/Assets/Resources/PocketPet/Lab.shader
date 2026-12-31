// The suit lab under Cliffside Manor (LabRoom.cs, Tools/blender/lab): the light of every lamp was worked out ahead of time, in one
// picture for walls and floors and at the corners of everything else, with what the sky outside adds in the fourth channel.
// Shiny things mirror a picture of the room taken from the middle of it, bent to fit its walls. One pass.
Shader "PocketPet/Lab"
{
    Properties
    {
        [MainTexture] _BaseMap ("Color", 2D) = "white" {}
        [Normal] _BumpMap ("Bumps", 2D) = "bump" {}
        _LightMap ("Light picture", 2D) = "gray" {}
        _Look ("What it mirrors", Cube) = "black" {}
        _Gain ("Color gain", Vector) = (1, 1, 1, 1)
        _Tile ("Per meter, bump, light in the picture, glows", Vector) = (0.25, 1, 0, 0)
        _Shine ("Rough, mirror head on, metal", Vector) = (0.5, 0.04, 0, 0)
        _Origin ("Corner of the place", Vector) = (0, 0, 0, 0)
        _Eye ("Where the picture was taken", Vector) = (0, 0, 0, 0)
        _Low ("The room, from", Vector) = (0, 0, 0, 0)
        _High ("The room, to", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Gain, _Tile, _Shine, _Origin, _Eye, _Low, _High;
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
            TEXTURECUBE(_Look); SAMPLER(sampler_Look);
            float4 _LabDay;         // the sky outside, and in w how bright the lamps' glass is
            float4 _LabFeet[6];     // whoever stands on the floor: where, and how wide (0: nobody)

            struct Attributes { float4 positionOS : POSITION; float4 normalOS : NORMAL; half4 tint : COLOR; float4 light : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;          // xy the surface, zw the light picture
                float4 place : TEXCOORD1;       // where, and in w the haze
                half4 normal : TEXCOORD2;       // w: which way it's laid on
                half3 tint : TEXCOORD3;
                half4 light : TEXCOORD4;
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
                o.normal = half4(TransformObjectToWorldDir(i.normalOS.xyz * 1.0, true), i.normalOS.w);
                o.tint = SRGBToLinear(i.tint.rgb) * _Gain.rgb;
                o.light = half4(SRGBToLinear((half3)i.light.rgb), SRGBToLinear(i.light.aaa).r);
                o.way = Way(i.positionOS.w);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                if (_Tile.w > 0.5) return half4(lerp(unity_FogColor.rgb, i.tint * _LabDay.w, i.place.w), 1);
                half4 light = i.light; half3 n0 = normalize(i.normal.xyz);
                UNITY_BRANCH if (_Tile.z > 0.5)
                {
                    light = SAMPLE_TEXTURE2D(_LightMap, sampler_LightMap, i.uv.zw);
                    // A soft shade round the feet of whoever stands here.
                    if (n0.y > 0.7) for (int k = 0; k < 6; k++) { float3 d = i.place.xyz - _LabFeet[k].xyz; half r = _LabFeet[k].w; light *= 1 - 0.72 * step(0.01, r) * step(abs(d.y), 0.5) * exp(-dot(d.xz, d.xz) / max(r * r, 0.001)); }
                }
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb * i.tint;
                half2 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy)).xy * _Tile.y;
                half3 n = normalize(n0 + (i.normal.w > 0.7 ? half3(b.x, 0, b.y) : i.normal.w > 0.2 ? half3(b.x, b.y, 0) : half3(0, b.y, b.x)));
                half3 way = normalize(i.way);
                half k1 = min(max(dot(n, way) + 0.30, 0.06) / max(dot(n0, way) + 0.30, 0.3), 2.2);
                half3 all = light.rgb * half3(7.0, 8.2, 10) * k1 + light.a * _LabDay.rgb;
                // The sun itself, where it reaches in through the glass.
                UNITY_BRANCH if (light.a > 0.03)
                {
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.place.xyz + n0 * 0.04));
                    all += sun.color * sun.shadowAttenuation * saturate(dot(n, sun.direction)) * smoothstep(0.03, 0.15, light.a);
                }
                all += half3(0.012, 0.010, 0.008);
                // What it mirrors: the ray goes on to the wall of the room, and from there back to where the picture was taken.
                half3 away = normalize(i.place.xyz - _WorldSpaceCameraPos), r1 = reflect(away, n);
                float3 far = max((_High.xyz - i.place.xyz) / r1, (_Low.xyz - i.place.xyz) / r1); float t = max(min(min(far.x, far.y), far.z), 0.05);
                half4 seen = SAMPLE_TEXTURECUBE_LOD(_Look, sampler_Look, i.place.xyz + r1 * t - _Eye.xyz, _Shine.x * (10 - 4.4 * _Shine.x));
                half3 mirror = seen.rgb * half3(8.6, 10, 12.2) + seen.a * _LabDay.rgb;
                half edge = pow(1 - saturate(-dot(n, away)), 5) * (1 - _Shine.x * 0.85), f = _Shine.y + (1 - _Shine.y) * edge;
                half3 c = paint * all * (1 - _Shine.z * 0.75) + mirror * lerp(half3(1, 1, 1), paint, _Shine.z) * (_Shine.z > 0 ? lerp(_Shine.z, 1, edge) : f);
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
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
    FallBack Off
}
