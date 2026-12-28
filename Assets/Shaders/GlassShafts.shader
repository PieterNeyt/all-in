// The air in the throne room where the light of the windows goes through it. One box around the room; every pixel walks a few steps through the light. Set by ThroneLight.
Shader "All In/Glass shafts"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Air.hlsl"
            #include "Doorway.hlsl"
            #include "Glass.hlsl"
            #define STEPS 10

            float _Thick;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                DoorwayCut cut;
            };

            Varyings Vertex(float3 position : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position);
                output.positionCS = TransformWorldToHClip(output.world);
                output.cut = CutByDoorway(output.world);
                return output;
            }

            // Where a line is between 0 and 1.
            void Between(float from, float slope, inout float2 part)
            {
                slope = abs(slope) < 1e-5 ? 1e-5 : slope;
                float a = -from / slope, b = (1.0 - from) / slope;
                part = float2(max(part.x, min(a, b)), min(part.y, max(a, b)));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, ray = input.world - eye;
                float back = length(ray);
                ray /= back;
                float depth = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams) / max(dot(ray, -UNITY_MATRIX_V[2].xyz), 0.01);
                float2 part = float2(0.0, min(back, depth));
                float3 from = OnGlass(mul(_GlassInto, float4(eye, 1.0)).xyz), slope = OnGlass(mul(_GlassInto, float4(eye + ray, 1.0)).xyz) - from;
                Between(from.x, slope.x, part);
                Between(from.y, slope.y, part);
                if (part.y - part.x < 0.01) return 0.0;
                float pace = (part.y - part.x) / STEPS, start = InterleavedGradientNoise(input.positionCS.xy, 0);
                float3 sum = 0.0;
                [loop] for (int i = 0; i < STEPS; i++)
                {
                    float3 at = from + slope * (part.x + (i + start) * pace);
                    if (at.z > 0.0) sum += SAMPLE_TEXTURE2D_LOD(_GlassColors, sampler_TrilinearClamp, at.xy, 3.5).rgb * (ArrivesGlass(at.xy, at.z) * exp(-0.11 * at.z));
                }
                // Brighter for whoever looks towards the windows.
                float facing = dot(mul((float3x3)_GlassInto, ray), _GlassWay.xyz);
                return half4(sum * (pace * _Thick * _GlassWay.w * (0.5 + 0.8 * pow(saturate(0.5 + 0.5 * facing), 3.0))), 0.0);
            }
            ENDHLSL
        }
    }
}
