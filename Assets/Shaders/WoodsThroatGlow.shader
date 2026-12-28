// The light out of his throat in the mist, to be seen from the trunk: a round glow that always faces the eye. The mist does not take it, trees stand before it, and close by it is gone.
Shader "All In/Woods throat glow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.35, 0.1, 1)
        _Power ("How bright", Float) = 1
        _Wide ("Metres from the middle to the edge", Float) = 7
        _Gone ("Metres to the eye: gone, and all of it", Vector) = (8, 24, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _Gone;
                float _Power, _Wide;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; float much : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 middle = TransformObjectToWorld(float3(0, 0, 0));
                output.at = input.position.xy * 2.0;
                output.much = smoothstep(_Gone.x, _Gone.y, distance(middle, GetCameraPositionWS()));
                output.positionCS = TransformWorldToHClip(middle + (UNITY_MATRIX_V[0].xyz * output.at.x + UNITY_MATRIX_V[1].xyz * output.at.y) * _Wide);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float left = saturate(1.0 - length(input.at));
                return half4(_Color.rgb * (_Power * input.much * (1.2 * left * left + 5.0 * pow(left, 9.0))), 0.0);
            }
            ENDHLSL
        }
    }
}
