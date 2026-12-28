// Dust that light falls on, and light that shows itself in dust. No texture: round (a cloud) or long (a beam).
Shader "All In/Haze"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (1, 1, 1, 1)
        // How much it hides of what is behind it: 0 only adds light.
        _Thick("Thick", Range(0, 1)) = 0
        [Toggle] _Beam("Beam", Float) = 0
    }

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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Screw.hlsl"
            #include "Cliff.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Thick, _Beam;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Each)
            UNITY_DEFINE_INSTANCED_PROP(float, _Strength)
            UNITY_INSTANCING_BUFFER_END(Each)

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float strength : TEXCOORD1;
                float own : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 world = TransformObjectToWorld(input.position), middle = TransformObjectToWorld(float3(0, 0, 0));
                output.positionCS = TransformWorldToHClip(Cliff(Screw(world)));
                output.uv = input.uv * 2.0 - 1.0;
                // Gone before it is in your eye.
                output.strength = UNITY_ACCESS_INSTANCED_PROP(Each, _Strength) * saturate((output.positionCS.w - 0.4) * 0.6);
                output.own = frac(dot(middle, float3(0.37, 0.71, 0.53))) * 40.0;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 q = input.uv;
                float drift = _Time.y * 0.12;
                float3 r = float3(q * 1.7 + input.own, drift + input.own);
                float cloud = 0.5 + 0.25 * sin(r.x * 1.9 + 2.0 * sin(r.y * 1.3 + r.z)) + 0.25 * sin(r.y * 3.1 - 1.7 * sin(r.x * 2.3 - r.z));
                float streaks = 0.55 + 0.25 * sin(q.x * 9.0 + input.own + drift) + 0.2 * sin(q.x * 23.0 - input.own - drift * 2.0);
                float side = saturate(1.0 - q.x * q.x), far = saturate(0.5 + 0.5 * q.y);
                float round = saturate(1.0 - dot(q, q)) * lerp(0.5, 1.0, cloud);
                float amount = input.strength * lerp(round * round, side * side * streaks * far * far * smoothstep(0.0, 0.3, 1.0 - far), _Beam);
                return half4(_Color.rgb * amount, saturate(amount * _Thick));
            }
            ENDHLSL
        }
    }
}
