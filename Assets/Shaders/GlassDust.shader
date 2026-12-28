// Dust in the throne room that only shows where it floats through the light of a window, in its colour. One mesh: every corner knows its grain. Set by ThroneLight.
Shader "All In/Glass dust"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            #include "Doorway.hlsl"
            #include "Glass.hlsl"

            float4x4 _FromRoom;
            float4 _DustLow, _DustSize;
            float _DustBright;

            struct Attributes { float3 corner : POSITION; float4 start : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 q : TEXCOORD0;
                nointerpolation float3 color : TEXCOORD1;
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float4 start = input.start;
                float time = _Time.y * lerp(0.5, 1.2, start.w);
                float3 part = frac(start.xyz + float3(0.0, -0.006, 0.0) * time);
                float3 room = _DustLow.xyz + part * _DustSize.xyz + 0.22 * sin(float3(0.23, 0.31, 0.19) * time + start.yzx * 40.0);
                float3 at = OnGlass(room), world = mul(_FromRoom, float4(room, 1.0)).xyz;
                float isLit = at.z > 0.0 && all(abs(at.xy - 0.5) < 0.5) ? ArrivesGlass(at.xy, at.z) : 0.0;
                output.color = SAMPLE_TEXTURE2D_LOD(_GlassColors, sampler_TrilinearClamp, at.xy, 3.0).rgb * (isLit * _GlassWay.w * _DustBright * smoothstep(0.0, 0.1, part.y) * smoothstep(1.0, 0.9, part.y));
                float size = lerp(0.0022, 0.0055, start.w * start.w) * smoothstep(0.3, 1.0, distance(world, _WorldSpaceCameraPos)) * (isLit > 0.0 ? 1.0 : 0.0);
                world += (UNITY_MATRIX_V[0].xyz * input.corner.x + UNITY_MATRIX_V[1].xyz * input.corner.y) * size;
                output.positionCS = TransformWorldToHClip(world);
                output.cut = CutByDoorway(world);
                output.q = input.corner.xy;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float edge = saturate(1.0 - dot(input.q, input.q));
                return half4(input.color * (edge * edge), 0.0);
            }
            ENDHLSL
        }
    }
}
