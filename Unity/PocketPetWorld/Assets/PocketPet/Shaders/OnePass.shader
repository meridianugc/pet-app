// The corner shading laid over the finished picture (OnePass.cs): the render pipeline's own way of working it out,
// with the last step made to read the picture and write a plain copy of it, so the four-times-smoothed one never has to
// leave the chip. The same step turns broken dots black, which was a trip over the whole screen of its own.
Shader "PocketPet/OnePass"
{
    HLSLINCLUDE
        #pragma target 3.5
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
    }
    FallBack Off
}
