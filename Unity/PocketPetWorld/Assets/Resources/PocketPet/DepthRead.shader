// Copies a depth picture into plain numbers the game can read back (GunProbe.cs).
Shader "PocketPet/DepthRead"
{
    Properties { _MainTex ("Depth", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D_float _MainTex;
            float4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex, i.uv).r; }
            ENDCG
        }
    }
    FallBack Off
}
