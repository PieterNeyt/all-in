// The windows of the throne room themselves: the moon stands behind them. What they throw on the floor is in GlassLight.hlsl.
Shader "All In/Stained glass"
{
    Properties
    {
        [NoScaleOffset] _GlassColors("Windows", 2D) = "black" {}
        _Bright("Bright", Float) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Air.hlsl"
        #include "Doorway.hlsl"
        #include "TripWorld.hlsl"

        struct Attributes { float3 position : POSITION; float4 place : TEXCOORD0; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            DoorwayCut cut;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            float3 world = Sway(TransformObjectToWorld(input.position), 0.0, 0.0);
            output.positionCS = TransformWorldToHClip(world);
            output.cut = CutByDoorway(world);
            output.uv = input.place.xy;
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            TEXTURE2D(_GlassColors);
            float _Bright;

            half4 Fragment(Varyings input) : SV_Target
            {
                float4 glass = SAMPLE_TEXTURE2D(_GlassColors, sampler_TrilinearRepeat, input.uv);
                // Alpha 1 is 4 cm from the lead. Painted a little darker towards it, so that every pane is round.
                float far = glass.a * 0.04, soft = max(fwidth(far), 0.0008), open = smoothstep(0.007 - soft, 0.007 + soft, far);
                float3 color = glass.rgb * _Bright * lerp(0.6, 1.15, smoothstep(0.004, 0.036, far));
                return half4(lerp(float3(0.006, 0.006, 0.008), color, open), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        // Without this it is not in the depth that comes before the colours (SSAO asks for normals), and then it is never drawn.
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return half4(TransformObjectToWorldDir(float3(0.0, 0.0, -1.0)), 0.0); }
            ENDHLSL
        }
    }
}
