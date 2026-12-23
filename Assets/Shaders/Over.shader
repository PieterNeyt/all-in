// Lays the words of the film over the picture. Unity's interface colours are already multiplied by their alpha.
Shader "Hidden/All In/Over"
{
    Properties { _MainTex ("Words", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 Fragment(v2f_img input) : SV_Target { return tex2D(_MainTex, input.uv); }
            ENDHLSL
        }
    }
}
