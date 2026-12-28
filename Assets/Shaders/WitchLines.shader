// Light in carved lines: soft at the edges, and in the ritual it burns from one end to the other. Set by WitchGlow.
// Of every corner: how near it is to the middle of its line (0 to 1), how far along the way of the fire, and which line it is.
Shader "All In/Witch lines"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (0.1, 0.23, 0.48, 1)
        _Idle("Glow", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            #include "Doorway.hlsl"
            #include "TripWorld.hlsl"

            float4 _Color;
            float _Idle, _Fire, _Front;
            float _Burns[7];

            struct Attributes { float3 position : POSITION; float4 carved : TEXCOORD0; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 carved : TEXCOORD0;
                nointerpolation float burns : TEXCOORD1;
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = Sway(TransformObjectToWorld(input.position), 0.0, 0.0);
                output.positionCS = TransformWorldToHClip(world);
                output.cut = CutByDoorway(world);
                output.carved = input.carved.xy;
                output.burns = _Burns[(uint)round(input.carved.w)];
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float near = saturate(input.carved.x), burning = smoothstep(0.0, 0.2, input.burns * 1.2 - input.carved.y);
                float amount = _Idle + _Fire * (burning + _Front * 4.0 * burning * (1.0 - burning));
                return half4(_Color.rgb * amount * (0.35 * near * near * near + smoothstep(0.72, 0.95, near)), 0.0);
            }
            ENDHLSL
        }
    }
}
