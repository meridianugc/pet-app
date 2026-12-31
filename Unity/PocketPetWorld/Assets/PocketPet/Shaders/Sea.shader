// Water: two sets of ripples sliding across each other, clear in the shallows and dark where it's
// deep, foam where it meets the shore, and the sky mirrored more the flatter you look at it.
Shader "PocketPet/Sea"
{
    Properties
    {
        [MainColor] _BaseColor ("Deep color", Color) = (0.1, 0.35, 0.45, 1)
        _Waves ("Ripples", 2D) = "bump" {}
        _Foam ("Foam", 2D) = "gray" {}
        _Calm ("Calm", Range(0, 1)) = 0.5
        _Floor ("Depth to assume at least", Float) = 0
        _Clear ("Clear like a pool", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_Waves); SAMPLER(sampler_Waves);
            TEXTURE2D(_Foam); SAMPLER(sampler_Foam);
            TEXTURECUBE(_SkyMirror); SAMPLER(sampler_SkyMirror);
            // The last picture's depth and where the camera was (OnePass.cs); 0 = use this picture's, 2 = none yet.
            TEXTURE2D_FLOAT(_LastDepth);
            float4x4 _LastVP;
            float _LastDepthOn;
            // The ship you're aboard, whose lowest rooms lie below the sea: middle (x, z) and turn (cos, sin), half width and length (TownYard.cs).
            float4 _DryHull, _DrySize;
            CBUFFER_START(UnityPerMaterial)
                float4 _Waves_ST, _Foam_ST;
                half4 _BaseColor;
                half _Calm;
                float _Floor;
                half _Clear;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screen : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.screen = ComputeScreenPos(o.positionCS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS + float3(0, 1e-4, 0));
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float2 w = i.positionWS.xz;
                float2 hull = w - _DryHull.xy; hull = abs(float2(hull.x * _DryHull.z - hull.y * _DryHull.w, hull.x * _DryHull.w + hull.y * _DryHull.z));
                if (hull.x < _DrySize.x && hull.y < _DrySize.y) discard;
                float3 toEye = GetWorldSpaceViewDir(i.positionWS); float dist = length(toEye); half3 v = toEye / dist;
                half rough = 1 - _Calm;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_Waves, sampler_Waves, w / 5.0 + float2(0.045, 0.03) * t));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_Waves, sampler_Waves, w.yx / 8.7 - float2(0.02, 0.038) * t));
                half3 c = UnpackNormal(SAMPLE_TEXTURE2D(_Waves, sampler_Waves, w / 41.0 + float2(0.011, -0.007) * t));
                half2 tilt = (a.xy + b.xy) * (0.16 + rough * 0.34) + c.xy * rough * 0.5;
                tilt *= saturate(60 / (dist + 20)) * 0.85 + 0.15;      // far water settles so it doesn't sparkle
                half3 n = normalize(normalize(i.normalWS) + half3(tilt.x, 0, tilt.y));

                float2 uv; float here, bed;
                if (_LastDepthOn > 0.5)
                {
                    float4 was = mul(_LastVP, float4(i.positionWS, 1));
                    here = was.w; uv = was.xy / max(was.w, 0.01) * 0.5 + 0.5;
                    bed = LinearEyeDepth(SAMPLE_TEXTURE2D_LOD(_LastDepth, sampler_PointClamp, uv + tilt * 0.02, 0).r, _ZBufferParams);
                    if (bed < here) bed = LinearEyeDepth(SAMPLE_TEXTURE2D_LOD(_LastDepth, sampler_PointClamp, uv, 0).r, _ZBufferParams);
                    if (_LastDepthOn > 1.5) bed = here + 3;
                    else if (bed < here - 0.5)
                    {
                        // Something stood in front of it a moment ago: as deep as the water to its left and right, or its shape shows on the sea.
                        float2 aside = float2(0.2, 0);
                        bed = max(LinearEyeDepth(SAMPLE_TEXTURE2D_LOD(_LastDepth, sampler_PointClamp, saturate(uv - aside), 0).r, _ZBufferParams),
                                  LinearEyeDepth(SAMPLE_TEXTURE2D_LOD(_LastDepth, sampler_PointClamp, saturate(uv + aside), 0).r, _ZBufferParams));
                        if (bed < here) bed = here + 3;
                    }
                }
                else
                {
                    here = i.screen.w; uv = i.screen.xy / i.screen.w;
                    bed = LinearEyeDepth(SampleSceneDepth(uv + tilt * 0.02), _ZBufferParams);
                    if (bed < here) bed = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                }
                float depth = max(0, bed - here) * saturate(v.y + 0.15) + _Floor;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shade = lerp(0.45, 1, sun.shadowAttenuation);
                half3 light = sun.color * saturate(sun.direction.y + 0.1) * shade + SampleSH(half3(0, 1, 0));
                half3 deep = _BaseColor.rgb * 0.55 * light;
                half3 shallow = lerp(_BaseColor.rgb, half3(0.35, 0.78, 0.74), 0.45) * light;
                half gone = 1 - exp(-depth * 0.75 * (1 - _Clear * 0.7));
                half3 body = lerp(shallow, deep, gone);

                half facing = saturate(dot(n, v));
                half fresnel = 0.02 + 0.98 * pow(1 - facing, 5);
                float3 r = reflect(-(float3)v, (float3)n); r.y = abs(r.y);
                half3 mirror = SAMPLE_TEXTURECUBE_LOD(_SkyMirror, sampler_SkyMirror, r, rough * 1.6).rgb;
                float3 h = normalize(sun.direction + v);
                float spec = min(pow(saturate(dot((float3)n, h)), 420) * 9, 6) * sun.shadowAttenuation;
                half3 col = lerp(body, mirror, fresnel) + sun.color * spec;

                half bubbles = SAMPLE_TEXTURE2D(_Foam, sampler_Foam, w / 3.1 + tilt * 0.12 + t * 0.012).b * 0.6 + SAMPLE_TEXTURE2D(_Foam, sampler_Foam, w / 1.3 - t * 0.02).g * 0.4;
                half lap = 0.5 + 0.5 * sin(depth * 9 - t * 1.3);
                half shore = saturate(1 - depth / (0.12 + rough * 0.9)) * smoothstep(0.3, 0.72, bubbles + lap * 0.22 * rough);
                half caps = smoothstep(0.66, 0.8, SAMPLE_TEXTURE2D(_Foam, sampler_Foam, w / 37 + t * 0.006).r) * smoothstep(0.5, 0.8, bubbles) * smoothstep(0.55, 0.95, rough) * 0.45 * saturate(1.2 - dist / 120);
                half foam = saturate(shore + caps);
                col = lerp(col, light * 0.85, foam);

                half alpha = saturate(max(max(gone * 0.9 + 0.32 * (1 - _Clear * 0.5), fresnel), foam));
                alpha *= smoothstep(0, 0.05, depth + 0.02);
                // Fog is worked out here and not at the corners: the sea is one sheet over a kilometer wide.
                half clearAir = saturate(i.screen.w * unity_FogParams.z + unity_FogParams.w);
                return half4(lerp(unity_FogColor.rgb, col, clearAir), alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
