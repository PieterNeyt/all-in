// Laid over a thing that can be used while somebody focuses. Every pixel glows once, however many things lie behind each other there.
Shader "Hidden/All In/Focus glow"
{
    Properties
    {
        _Power ("How bright", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("In front or behind", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One One
            ZWrite Off
            ZTest [_Test]
            Offset -1, -1
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 1
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Power, _Test;
            CBUFFER_END
            float _FocusStrength;

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float facing = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float edge = 1.0 - facing;
                float much = (0.1 + 0.45 * edge * edge) * (0.9 + 0.1 * sin(_Time.y * 2.5));
                return half4(float3(1.0, 0.55, 0.18) * (much * _Power * _FocusStrength), 0.0);
            }
            ENDHLSL
        }
    }
}
