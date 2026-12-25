// The sky: blue that deepens overhead, haze and color around a low sun, drifting clouds lit from
// the sun's side, then stars, the moon and the city's glow at night. Set every frame by Sky.cs.
Shader "PocketPet/Sky"
{
    Properties
    {
        _Clouds ("Cloud shapes", 2D) = "gray" {}
        _Zenith ("Overhead", Color) = (0.12, 0.32, 0.72, 1)
        _Horizon ("Horizon", Color) = (0.7, 0.82, 0.92, 1)
        _Ground ("Below", Color) = (0.32, 0.3, 0.28, 1)
        [HDR] _SunColor ("Sun", Color) = (1, 0.9, 0.75, 1)
        _Glow ("Sunset glow", Color) = (1, 0.5, 0.2, 0)
        _CloudLit ("Cloud, lit side", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud, dark side", Color) = (0.6, 0.66, 0.75, 1)
        _City ("City glow", Color) = (0, 0, 0, 1)
        _Cover ("Cloud cover", Range(0, 1)) = 0.45
        _Night ("Night", Range(0, 1)) = 0
        _SunDir ("To the sun", Vector) = (0, 1, 0, 0)
        _MoonDir ("To the moon", Vector) = (0, 1, 0, 0)
        _Drift ("Clouds moved", Vector) = (0, 0, 0, 0)
        _Dip ("How far down the land's haze ends", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
                float4 _Clouds_ST;
                half4 _Zenith, _Horizon, _Ground, _SunColor, _Glow, _CloudLit, _CloudShade, _City;
                float4 _SunDir, _MoonDir, _Drift;
                half _Cover, _Night, _Dip;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.dir = i.positionOS.xyz;
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }

            half Puffs(float2 p)
            {
                half big = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Clouds, p, 0).r;
                half2 fine = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Clouds, p * 2.3 + _Drift.xy * 0.6, 0).gb;
                return big * 0.62 + fine.x * 0.28 + fine.y * 0.1;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float toSun = dot(d, _SunDir.xyz);
                half3 col = lerp(_Horizon.rgb, _Zenith.rgb, 1 - pow(1 - up, 2.6));

                // Warm band hugging the horizon on the sun's side, and the haze around the sun.
                half side = pow(saturate(toSun * 0.5 + 0.5), 3);
                col += _Glow.rgb * _Glow.a * side * exp2(-up * 7);
                float haze = pow(saturate(toSun), 9) * 0.16 + pow(saturate(toSun), 90) * 0.3;
                col += _SunColor.rgb * haze * (1 - _Night);

                // Night: stars, the moon, and streetlight glow bouncing off the haze.
                half clear = 1;
                UNITY_BRANCH if (_Night > 0.01)
                {
                    float3 cell = d * 210; float3 id = floor(cell);
                    float h = Hash(id);
                    float star = step(0.9965, h) * saturate(1 - length(frac(cell) - 0.5) * 2.6);
                    half twinkle = 0.7 + 0.3 * sin(_Time.y * (2 + frac(h * 5003) * 3) + h * 900);
                    col += star * twinkle * _Night * saturate(d.y * 5) * (0.5 + 0.8 * frac(h * 7919));
                    float m = dot(d, _MoonDir.xyz);
                    float disc = smoothstep(0.99955, 0.99972, m);
                    half seas = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Clouds, d.xy * 9, 0).r;
                    col = lerp(col, half3(1.1, 1.08, 1.0) * (0.72 + 0.4 * seas), disc * _Night);
                    col += half3(0.35, 0.42, 0.6) * (pow(saturate(m), 400) * 0.35 + pow(saturate(m), 24) * 0.07) * _Night;
                    col += _City.rgb * exp2(-up * 9);
                }

                // Clouds on a flat layer overhead, thinning out toward the horizon.
                UNITY_BRANCH if (d.y > 0.012)
                {
                    float2 p = d.xz / (d.y + 0.16) * 0.085 + _Drift.xy;
                    half n = Puffs(p);
                    half edge = 0.72 - _Cover * 0.42;
                    half thick = smoothstep(edge, edge + 0.2, n);
                    half toward = Puffs(p + _SunDir.xz * 0.012);
                    half light = saturate(0.62 + (n - toward) * 4.2 - thick * 0.22);
                    half3 puff = lerp(_CloudShade.rgb, _CloudLit.rgb, light);
                    puff += _SunColor.rgb * pow(saturate(toSun), 14) * (1 - thick) * 0.55 * (1 - _Night);
                    puff += _City.rgb * 0.35;
                    half fade = smoothstep(0.012, 0.16, d.y);
                    clear = 1 - thick * fade * 0.94;
                    col = lerp(puff, col, clear);
                }

                // The sun itself, behind any cloud.
                half sun = smoothstep(0.99985, 0.99994, toSun);
                col += _SunColor.rgb * sun * 9 * clear * clear * (1 - _Night) * saturate(d.y * 30 + 0.3);

                // Under the horizon: haze, then ground color (this is what shiny things mirror from below).
                // From a plane the land ends in haze a little under the horizon (_Dip): the glow along the horizon runs
                // down into that haze instead of stopping at a line.
                half3 below = lerp(_Horizon.rgb, _Ground.rgb, saturate((-d.y - _Dip * 1.6) * 7));
                below = lerp(col, below, _Dip > 0 ? smoothstep(0, 1, saturate(-d.y / max(_Dip, 0.001))) : 1);
                col = lerp(col, below, step(d.y, 0));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
