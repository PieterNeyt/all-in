// Makes the whole picture a little darker and cooler, below the glow. One blend over the screen, nothing is read.
Shader "Hidden/All In/Focus veil"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Veil"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend Zero SrcColor
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _FocusDark;

            float4 Vertex(float4 position : POSITION) : SV_POSITION { return float4(position.xy, UNITY_NEAR_CLIP_VALUE, 1.0); }

            half4 Fragment() : SV_Target { return half4(1.0 - _FocusDark * float3(1.0, 0.95, 0.8), 1.0); }
            ENDHLSL
        }
    }
}
