// The soft dark under a thing that stands outside: only makes darker what is there.
Shader "All In/Shade"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position);
                output.uv = input.uv * 2.0 - 1.0;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 edge = smoothstep(1.0, 0.45, abs(input.uv));
                return half4(lerp(1.0, 0.2, edge.x * edge.y).xxx, 1.0);
            }
            ENDHLSL
        }
    }
}
