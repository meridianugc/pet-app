// Falling rain and the splashes it makes, one draw for all of it (Weather.cs). Every drop has its own
// place in a box that travels with the camera, but the drops themselves stay put in the world.
// uv2 = the drop's place in the box and its own number; uv = its corner; uv.z = 0 streak, 1 splash ring, 2 splash crown.
// The same drops are also snowflakes and hail (_RainKind), and with _Leaf set, leaves, petals and paper blowing by (Breeze.cs).
Shader "PocketPet/Rain"
{
    Properties { _Leaf ("0 weather, 1 blown things", Float) = 0 }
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

            CBUFFER_START(UnityPerMaterial)
                float _Leaf;
            CBUFFER_END
            float4 _RainKind;    // x: 0 rain, 1 snow, 2 hail. y: how big the flakes are
            float4 _LeafFall;    // the same as _RainFall for blown things, w = how many
            float4 _LeafKind;    // x: petals instead of leaves, y: how much of it is paper, zw: the wind
            float4 _RainFall;    // how far the rain has fallen and blown so far, w = how hard it rains
            float4 _RainWind;    // the way it falls, meters a second, w = seconds
            float4 _RainSelf;    // the camera's own speed, w = height of the ground

            struct Attributes { float4 positionOS : POSITION; float4 seed : TEXCOORD1; float3 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o; float3 cam = _WorldSpaceCameraPos, p; half a = 1; float2 c = i.uv.xy;
                float id = frac(i.seed.w * 91.7 + i.seed.x * 13.3);
                if (_Leaf > 0.5)
                {
                    // Turning and swinging as it comes down, or skating along the ground in the wind.
                    if (i.uv.z > 0.5) { o.positionCS = float4(0, 0, -10, 1); o.uv = 0; o.color = 0; return o; }
                    float3 box = float3(26, 9, 26); bool slides = id > 0.55, paper = frac(id * 17.3) < _LeafKind.y; float t = _Time.y, s = i.seed.w;
                    p = cam + box * (frac(i.seed.xyz + (_LeafFall.xyz * float3(1, slides ? 0 : 0.7 + 0.6 * s, 1) - cam) / box) - 0.5);
                    p.xz += float2(sin(t * (1.1 + s) + s * 40), cos(t * (0.9 + s) + s * 23)) * 0.35;
                    float hop = saturate(sin(t * 0.7 + s * 50) * length(_LeafKind.zw) * 0.35);
                    if (slides) p.y = _RainSelf.w + 0.02 + hop * hop * 0.7;
                    float spin = t * (2 + 3 * s) * (slides ? hop : 1) + s * 60, size = (paper ? 0.10 : _LeafKind.x > 0.5 ? 0.018 : 0.038) * (0.7 + 0.6 * s);
                    float3 right = normalize(float3(cos(spin), 0.6 * sin(spin * 0.7) * (slides ? hop : 1), sin(spin))), up2 = normalize(cross(right, float3(0.3 * sin(spin), 1, 0.25)));
                    p += (right * c.x + up2 * (c.y * 2 - 1) * (paper ? 1.3 : 0.75)) * size;
                    float d = length(p - cam); a = saturate((d - 0.5) * 2) * saturate((12.5 - d) * 0.5) * step(i.seed.y, _LeafFall.w) * step(_RainSelf.w - 0.05, p.y);
                    o.positionCS = a > 0.002 ? TransformWorldToHClip(p) : float4(0, 0, -10, 1);
                    half3 hue = paper ? half3(0.75, 0.74, 0.70) : _LeafKind.x > 0.5 ? half3(0.95, 0.72, 0.78) : s < 0.4 ? half3(0.72, 0.42, 0.06) : s < 0.75 ? half3(0.62, 0.20, 0.04) : half3(0.34, 0.20, 0.10);
                    Light day = GetMainLight();
                    o.color = half4(MixFog(hue * (SampleSH(half3(0, 1, 0)) + day.color * 0.55), ComputeFogFactor(o.positionCS.z)), a); o.uv = float3(c, paper ? 6 : 5);
                    return o;
                }
                if (_RainKind.x > 0.5)
                {
                    // Flakes float and wander, hail drops like stones and bounces.
                    bool hail = _RainKind.x > 1.5;
                    if (i.uv.z > (hail ? 1.5 : 0.5) || hail && i.uv.z > 0.5 && i.uv.z < 1.5 && id > 0.6) { o.positionCS = float4(0, 0, -10, 1); o.uv = 0; o.color = 0; return o; }
                    float3 box = float3(26, 15, 26); float s = i.seed.w, speed = 0.8 + 0.4 * s, size;
                    if (i.uv.z < 0.5)
                    {
                        p = cam + box * (frac(i.seed.xyz + (_RainFall.xyz * float3(1, speed, 1) - cam) / box) - 0.5);
                        if (!hail) p.xz += float2(sin(_RainWind.w * (0.9 + s) + s * 60), cos(_RainWind.w * (0.7 + s) + s * 37)) * 0.28;
                        size = hail ? 0.008 + 0.006 * s : (0.007 + 0.011 * s * s) * _RainKind.y;
                    }
                    else
                    {
                        float t = _RainWind.w * 2 + s * 7, n = floor(t), age = t - n; float2 at = frac(i.seed.xz + frac(n * float2(0.7548, 0.5698)));
                        float2 xz = cam.xz + 18 * (frac(at - cam.xz / 18) - 0.5) + (at - 0.5) * age * 0.5; p = float3(xz.x, _RainSelf.w + 0.01 + 1.1 * age * (1 - age) * (0.3 + s), xz.y); size = 0.010;
                    }
                    float3 view = p - cam; float d = length(view);
                    float3 right = normalize(cross(float3(0, 1, 0), view) + 1e-5), up2 = normalize(cross(view, right)); size = max(size, d * 0.0011);
                    float2 q = i.uv.z < 0.5 ? float2(c.x, c.y * 2 - 1) : c;
                    p += (right * q.x + up2 * q.y) * size;
                    a = saturate((d - 0.4) * 1.5) * saturate((12.8 - d) * 0.3) * (hail ? 0.85 : 0.9) * saturate((p.y - _RainSelf.w + 0.05) * 20) * step(i.seed.y * 0.97 + id * 0.03, _RainFall.w);
                    o.positionCS = a > 0.002 ? TransformWorldToHClip(p) : float4(0, 0, -10, 1);
                    Light day = GetMainLight();
                    o.color = half4(MixFog(SampleSH(half3(0, 1, 0)) * 1.05 + day.color * 0.35 + 0.02, ComputeFogFactor(o.positionCS.z)), a); o.uv = float3(q, 4);
                    return o;
                }
                if (i.uv.z < 0.5)
                {
                    float3 box = float3(26, 15, 26);
                    float speed = 0.85 + 0.3 * i.seed.w;
                    p = cam + box * (frac(i.seed.xyz + (_RainFall.xyz * float3(1, speed, 1) - cam) / box) - 0.5);
                    // As long as it moves in a blink, seen from a camera that may be moving too.
                    float3 streak = (_RainWind.xyz * float3(1, speed, 1) - _RainSelf.xyz) * 0.030;
                    float3 view = p - cam; float d = length(view);
                    float3 side = normalize(cross(streak, view) + 1e-5) * max(0.0040, d * 0.00075);
                    p += streak * (c.y - 0.5) + side * c.x;
                    a = saturate((d - 0.7) * 0.8) * saturate((12.5 - d) * 0.35) * 0.58;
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
                if (i.uv.z > 5.5) { }
                else if (i.uv.z > 4.5) { float2 q = float2(i.uv.x, i.uv.y * 2 - 1); clip(1 - abs(q.y) - q.x * q.x * 0.9 * (1 - 0.35 * abs(sin(q.y * 9)))); }
                else if (i.uv.z > 3.5) a *= smoothstep(1, 0.35, length(i.uv.xy));
                else if (i.uv.z < 0.5) a *= (1 - i.uv.x * i.uv.x) * smoothstep(0, 0.25, i.uv.y) * smoothstep(1, 0.6, i.uv.y);
                else if (i.uv.z < 1.5) { float r = length(i.uv.xy); a *= smoothstep(0.62, 0.85, r) * smoothstep(1.0, 0.88, r); }
                else a *= saturate(1.3 - length(float2(i.uv.x, i.uv.y * 2 - 1)) * 1.3);
                return half4(i.color.rgb, a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
