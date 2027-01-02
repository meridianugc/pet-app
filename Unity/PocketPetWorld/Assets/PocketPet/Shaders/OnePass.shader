// The corner shading laid over the finished picture (OnePass.cs): the render pipeline's own way of working it out,
// with the last step made to read the picture and write a plain copy of it, so the four-times-smoothed one never has to
// leave the chip. The same step turns broken dots black, which was a trip over the whole screen of its own.
Shader "PocketPet/OnePass"
{
    HLSLINCLUDE
        #pragma target 4.5
        #define _SOURCE_DEPTH_MEDIUM
        #define _SAMPLE_COUNT_LOW
        #define _BLUE_NOISE
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SSAO.hlsl"
        TEXTURE2D_X(_OnePassPicture);
    ENDHLSL
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "Corners"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SSAO
            ENDHLSL
        }
        Pass
        {
            Name "Soften across"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment HorizontalBlur
            ENDHLSL
        }
        Pass
        {
            Name "Soften down"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment VerticalBlur
            ENDHLSL
        }
        Pass
        {
            Name "Lay over"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float3 c = SAMPLE_TEXTURE2D_X(_OnePassPicture, sampler_PointClamp, i.texcoord).rgb;
                if (AnyIsNaN(c) || AnyIsInf(c)) c = 0;
                return half4(c * FinalBlur(i).r, 1);
            }
            ENDHLSL
        }
        // For OutOfSight.cs: how far off the farthest thing is in every 16 x 16 dots, in meters straight ahead. The sky is the end of the view.
        Pass
        {
            Name "Farthest"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float4 frag(Varyings i) : SV_Target
            {
                int2 from = int2(i.positionCS.xy) * 16, last = int2(_BlitTexture_TexelSize.zw) - 1; float far = 0;
                for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++)
                    far = max(far, LinearEyeDepth(LOAD_TEXTURE2D_X(_BlitTexture, min(from + int2(x, y), last)).r, _ZBufferParams));
                return float4(far, 0, 0, 1);
            }
            ENDHLSL
        }
        // Up to the screen's size and sharpened in one step: Snapdragon Game Super Resolution 1, the edge-direction kind,
        // Copyright (c) 2023-2025 Qualcomm Innovation Center, Inc., BSD-3-Clause (Shaders/OnePass-licence.txt).
        // Ours: it weighs brightness as the eye sees it (square roots), since the picture coming in is linear.
        Pass
        {
            Name "Up"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float4 _UpSize;     // 1 / width, 1 / height, width, height of the picture coming in
            float _UpEncode;

            half2 Weigh(half dx, half dy, half c, half3 edge)
            {
                half along = dx * edge.z + dy * edge.y;
                half x = dx * dx + dy * dy + along * along * (saturate(c * c * edge.x) * 0.7 - 1.0);
                half a = x - 4.0, b = x * a - a; a *= a;
                half w = b * a; return half2(w, w * c);
            }
            half4 Greens(float2 uv) { return sqrt(max(GATHER_GREEN_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv), 0)); }

            half4 frag(Varyings i) : SV_Target
            {
                half3 c = sqrt(max(SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0).rgb, 0));
                float2 at = i.texcoord * _UpSize.zw + float2(-0.5, 0.5), whole = floor(at), uv = whole * _UpSize.xy;
                half2 p = at - whole;
                half4 l = Greens(uv);
                if (abs(l.z - l.y) + abs(c.g - l.y) + abs(c.g - l.z) > 8.0 / 255.0)
                {
                    uv.x += _UpSize.x;
                    half4 r = Greens(uv + float2(_UpSize.x, 0)), v;
                    v.xy = Greens(uv - float2(0, _UpSize.y)).wz; v.zw = Greens(uv + float2(0, _UpSize.y)).yx;
                    half mean = (l.y + l.z + r.x + r.w) * 0.25; l -= mean; r -= mean; v -= mean; half mid = c.g - mean;
                    float s = 10.14185 / max(dot(abs(l) + abs(r) + abs(v), 1), 0.01);
                    half a = r.x - l.z, b = r.w - l.y; half2 d = half2(a + b, a - b); d *= rsqrt(dot(d, d) + 3.07574e-05);
                    half3 edge = half3(min(s * s, 60000), d);
                    half2 w = Weigh(p.x, p.y + 1, v.x, edge) + Weigh(p.x - 1, p.y + 1, v.y, edge) + Weigh(p.x - 1, p.y - 2, v.z, edge) + Weigh(p.x, p.y - 2, v.w, edge)
                        + Weigh(p.x + 1, p.y - 1, l.x, edge) + Weigh(p.x, p.y - 1, l.y, edge) + Weigh(p.x, p.y, l.z, edge) + Weigh(p.x + 1, p.y, l.w, edge)
                        + Weigh(p.x - 1, p.y - 1, r.x, edge) + Weigh(p.x - 2, p.y - 1, r.y, edge) + Weigh(p.x - 2, p.y, r.z, edge) + Weigh(p.x - 1, p.y, r.w, edge);
                    half low = min(min(l.y, l.z), min(r.x, r.w)), high = max(max(l.y, l.z), max(r.x, r.w));
                    c = saturate(c + clamp(clamp(2.0 * w.y / w.x, low, high) - mid, -23.0 / 255.0, 23.0 / 255.0));
                }
                c *= c;
                if (_UpEncode > 0.5) c = LinearToSRGB(c);
                return half4(c, 1);
            }
            ENDHLSL
        }
        // Wipes one slice of the sun's shadow picture, so the others in it can be kept (Tools/urp/farshadows.py).
        Pass
        {
            Name "Clear a slice"
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(uint id : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(id, UNITY_RAW_FAR_CLIP_VALUE); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
