// The night over the woods behind the Glutton: red mist, bare stems and a moon that is an eye. Everything comes from WoodsPlaceMoon.hlsl.
Shader "All In/Woods Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            #include "WoodsPlaceMoon.hlsl"

            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vertex(float4 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.direction = position.xyz;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(MoonSky(normalize(input.direction)), 1.0);
            }
            ENDHLSL
        }
    }
}
