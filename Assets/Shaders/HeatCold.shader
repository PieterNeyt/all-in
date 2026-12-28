// Everything that is not warm, for whoever looks through the goggles: dark blue. One blend over the screen, nothing is read.
Shader "All In/Heat cold"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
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

            float4 Vertex(float4 position : POSITION) : SV_POSITION { return float4(position.xy, UNITY_NEAR_CLIP_VALUE, 1.0); }

            half4 Fragment() : SV_Target { return half4(0.05, 0.14, 0.5, 1.0); }
            ENDHLSL
        }
    }
}
