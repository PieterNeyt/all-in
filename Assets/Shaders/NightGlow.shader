// Laid over a thing while somebody focuses in the night: in the colour of what it is, with a slow pulse. With _Grow it is the edge around the thing instead:
// the same model a few pixels larger, only where the thing itself is not. Every pixel once.
Shader "Hidden/All In/Night glow"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Power ("How bright", Float) = 1
        _Grow ("Edge, in pixels at 1080", Float) = 0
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
            #include "Assets/Shaders/Screw.hlsl"
            #include "Assets/Shaders/Cliff.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Power, _Grow, _Test;
            CBUFFER_END
            float _FocusStrength;

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(output.positionWS)));
                // Hard edges have two normals: also away from the foot of the thing, so that the edge stays closed there.
                float3 away = normalize(output.normalWS + 0.6 * SafeNormalize(output.positionWS - TransformObjectToWorld(float3(0, 0, 0))));
                float2 aside = mul((float3x3)UNITY_MATRIX_VP, away).xy * _ScreenParams.xy;
                aside /= max(length(aside), 1e-4);
                output.positionCS.xy += aside * (_Grow * _ScreenParams.y / 1080.0) * 2.0 / _ScreenParams.xy * output.positionCS.w;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float beat = 0.86 + 0.14 * sin(_Time.y * 1.6);
                float edge = 1.0 - saturate(dot(normalize(input.normalWS), GetWorldSpaceNormalizeViewDir(input.positionWS)));
                float much = _Grow > 0.0 ? 1.0 : 0.16 + 0.55 * edge * edge;
                return half4(_Color.rgb * (much * beat * _Power * _FocusStrength), 0.0);
            }
            ENDHLSL
        }
    }
}
