// What hangs off a soul and flies behind it: ribbons of mist with a torn edge, and sparks. Its mesh is made every frame by SoulVeil.
// Of every corner: across (-1 to 1), along (0 to 1, or -1 for a spark), how strong, and a number of its own.
Shader "All In/Soul veil"
{
    Properties
    {
        [HDR] _Color("Near", Color) = (0.45, 0.95, 1.2, 1)
        [HDR] _Far("Far", Color) = (0.1, 0.16, 0.42, 1)
        _Strength("Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-5" }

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
            #include "SoulNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Far;
            float _Strength;
            CBUFFER_END

            struct Attributes { float3 position : POSITION; float4 where : TEXCOORD0; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 where : TEXCOORD0;
                float near : TEXCOORD1;
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = Sway(TransformObjectToWorld(input.position), 0.0, 0.0);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(world)));
                output.cut = CutByDoorway(world);
                output.where = input.where;
                // Gone before it is in your eye.
                output.near = saturate((output.positionCS.w - 0.25) * 1.6);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float across = input.where.x, along = input.where.y, much = input.where.z * input.near * _Strength;
                if (along < 0.0)
                {
                    float far = across * across + (along + 2.0) * (along + 2.0), spark = saturate(1.0 - far);
                    return half4(_Color.rgb * (spark * spark * spark * much * 1.6), 0.0);
                }
                float torn = SoulNoise(float3(across * 1.6 + input.where.w * 7.0, along * 9.0 - _Time.y * 0.7, input.where.w * 13.0));
                float threads = SoulNoise(float3(across * 6.0 + input.where.w * 3.0, along * 2.2 - _Time.y * 0.35, 5.0));
                float wide = 1.0 - smoothstep(0.35 + 0.5 * torn, 0.55 + 0.5 * torn, abs(across));
                float amount = wide * (0.25 + 0.95 * threads * threads) * smoothstep(1.0, 0.45, along + 0.35 * torn) * smoothstep(0.0, 0.05, along) * much;
                float3 color = lerp(_Color.rgb, _Far.rgb, smoothstep(0.1, 0.8, along));
                return half4(color * amount * 0.6, amount * 0.28);
            }
            ENDHLSL
        }
    }
}
