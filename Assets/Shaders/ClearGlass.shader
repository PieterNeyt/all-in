// The panes of a showcase: nearly nothing from the front, and a pale shine from aside.
Shader "All In/Clear glass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            #include "Doorway.hlsl"
            #include "TripWorld.hlsl"
            #include "Screw.hlsl"
            #include "Cliff.hlsl"

            struct Attributes { float3 position : POSITION; float3 normal : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.world = Sway(TransformObjectToWorld(input.position), 0.0, 0.0);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(output.world)));
                output.cut = CutByDoorway(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float shine = pow(1.0 - abs(dot(normalize(input.normal), GetWorldSpaceNormalizeViewDir(input.world))), 4.0);
                // Dust lies on it in streaks.
                float streak = 0.5 + 0.5 * sin(input.world.x * 9.0 + input.world.y * 14.0 + sin(input.world.z * 11.0));
                return half4(float3(0.05, 0.045, 0.04) * (0.12 + 0.12 * streak + 1.2 * shine), 0.05 + 0.25 * shine);
            }
            ENDHLSL
        }
    }
}
