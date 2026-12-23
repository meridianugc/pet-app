// Falling rain and the splashes it makes, one draw for all of it (Weather.cs). Every drop has its own
// place in a box that travels with the camera, but the drops themselves stay put in the world.
// uv2 = the drop's place in the box and its own number; uv = its corner; uv.z = 0 streak, 1 splash ring, 2 splash crown.
Shader "PocketPet/Rain"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _RainFall;    // how far the rain has fallen and blown so far, w = how hard it rains
            float4 _RainWind;    // the way it falls, meters a second, w = seconds
            float4 _RainSelf;    // the camera's own speed, w = height of the ground

            struct Attributes { float4 positionOS : POSITION; float4 seed : TEXCOORD1; float3 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o; float3 cam = _WorldSpaceCameraPos, p; half a = 1; float2 c = i.uv.xy;
                float id = frac(i.seed.w * 91.7 + i.seed.x * 13.3);
                if (i.uv.z < 0.5)
                {
                    float3 box = float3(26, 15, 26);
                    float speed = 0.85 + 0.3 * i.seed.w;
                    p = cam + box * (frac(i.seed.xyz + (_RainFall.xyz * float3(1, speed, 1) - cam) / box) - 0.5);
                    // As long as it moves in a blink, seen from a camera that may be moving too.
                    float3 streak = (_RainWind.xyz * float3(1, speed, 1) - _RainSelf.xyz) * 0.030;
                    float3 view = p - cam; float d = length(view);
                    float3 side = normalize(cross(streak, view) + 1e-5) * max(0.0035, d * 0.00055);
                    p += streak * (c.y - 0.5) + side * c.x;
                    a = saturate((d - 0.7) * 0.8) * saturate((12.5 - d) * 0.35) * 0.34;
                    a *= saturate((p.y - _RainSelf.w + 0.1) * 20);
                }
                else
                {
                    // Every splash lives a third of a second, then lands somewhere else.
                    float t = _RainWind.w * 2.6 + i.seed.w * 7, n = floor(t), age = t - n; float2 box = float2(18, 18);
                    float2 at = frac(i.seed.xz + frac(n * float2(0.7548, 0.5698)));
                    float2 xz = cam.xz + box * (frac(at - cam.xz / box) - 0.5);
                    p = float3(xz.x, _RainSelf.w + 0.012, xz.y); float d = length(p - cam);
                    if (i.uv.z < 1.5) { float r = lerp(0.008, 0.055 + 0.04 * id, sqrt(age)); p.xz += c * r; a = (1 - age) * 0.40; }
                    else
                    {
                        float3 right = normalize(cross(float3(0, 1, 0), p - cam) + 1e-5); float hop = 4 * age * (1 - age);
                        p += right * c.x * (0.012 + 0.02 * age) + float3(0, hop * (0.035 + 0.03 * id) + (c.y - 0.5) * 0.02, 0); a = (1 - age) * 0.5;
                    }
                    a *= saturate((8.5 - d) * 0.5);
                }
                a *= step(i.seed.y * 0.97 + id * 0.03, _RainFall.w);
                o.positionCS = a > 0.002 ? TransformWorldToHClip(p) : float4(0, 0, -10, 1);
                // Drops hold the light of the sky behind you and a little of the lamps'.
                Light sun = GetMainLight();
                half3 light = SampleSH(half3(0, 1, 0)) * 0.9 + sun.color * 0.12 + 0.03;
                o.color = half4(MixFog(light, ComputeFogFactor(o.positionCS.z)), a); o.uv = i.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half a = i.color.a;
                if (i.uv.z < 0.5) a *= (1 - i.uv.x * i.uv.x) * smoothstep(0, 0.25, i.uv.y) * smoothstep(1, 0.6, i.uv.y);
                else if (i.uv.z < 1.5) { float r = length(i.uv.xy); a *= smoothstep(0.62, 0.85, r) * smoothstep(1.0, 0.88, r); }
                else a *= saturate(1.3 - length(float2(i.uv.x, i.uv.y * 2 - 1)) * 1.3);
                return half4(i.color.rgb, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
