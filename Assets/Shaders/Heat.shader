// What is warm, for whoever looks through the goggles: laid over it, and every pixel glows once. A body is hottest in its middle; a footprint has its heat in the red of its corners.
Shader "All In/Heat"
{
    Properties
    {
        _Power ("How bright", Float) = 0.35
        _Print ("Is a footprint", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test ("In front or everywhere", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One One
            ZWrite Off
            ZTest [_Test]
            Offset -1, -1
            Stencil
            {
                Ref 2
                ReadMask 2
                WriteMask 2
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Screw.hlsl"
            #include "Cliff.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Power, _Print, _Test;
            CBUFFER_END

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float heat : TEXCOORD2; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(output.positionWS)));
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.heat = input.color.r;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float facing = saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float heat = _Print > 0.5 ? input.heat : 0.25 + 0.75 * facing * facing;
                // Violet, red, orange, and nearly white where it is hottest.
                float3 color = lerp(float3(0.35, 0.0, 0.3), float3(1.0, 0.08, 0.02), smoothstep(0.0, 0.4, heat));
                color = lerp(color, float3(1.0, 0.62, 0.08), smoothstep(0.4, 0.8, heat));
                color = lerp(color, float3(1.0, 0.95, 0.6), smoothstep(0.85, 1.0, heat));
                return half4(color * (_Power * smoothstep(0.0, 0.25, heat)), 0.0);
            }
            ENDHLSL
        }
    }
}
