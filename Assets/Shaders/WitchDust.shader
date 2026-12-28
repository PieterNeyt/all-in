// Dust and ash that go up around the circle instead of down. One mesh: every corner knows its grain, and what arrives at the top begins again in the floor. Set by WitchGlow.
Shader "All In/Witch dust"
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

            float4 _Middle; // on the floor, and how high they go
            float4 _Color;  // of the circle, times how bright it is
            float _Risen, _Wide;

            struct Attributes { float3 corner : POSITION; float4 start : TEXCOORD0; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 q : TEXCOORD0;
                nointerpolation float4 color : TEXCOORD1; // its light, and 1 for ash
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float4 start = input.start;
                float high = _Middle.w, up = frac(start.y + _Risen * lerp(0.6, 1.4, start.w) / high) * high;
                // Closer together over the circle, and they turn around it a little on their way.
                float far = _Wide * pow(start.x, 0.8), angle = start.z * TWO_PI + up * lerp(0.15, 0.6, start.w) + 0.25 * sin(up * 1.7 + start.x * 40.0);
                float3 world = _Middle.xyz + float3(sin(angle) * far, up, cos(angle) * far);
                float ash = step(start.w, 0.28), away = distance(world, _WorldSpaceCameraPos);
                float size = lerp(lerp(0.0025, 0.005, start.z), lerp(0.006, 0.013, start.z), ash) * smoothstep(0.0, 0.5, up) * smoothstep(high, high * 0.6, up) * smoothstep(0.35, 1.0, away);
                // Ash turns over and over, and is as thin as paper.
                float roll = up * lerp(1.5, 4.0, start.x) + start.z * 40.0, sine, cosine;
                sincos(roll, sine, cosine);
                float2 q = input.corner.xy * float2(1.0, lerp(1.0, 0.25 + 0.75 * abs(sin(roll * 1.3)), ash));
                q = float2(q.x * cosine - q.y * sine, q.x * sine + q.y * cosine) * size;
                world += UNITY_MATRIX_V[0].xyz * q.x + UNITY_MATRIX_V[1].xyz * q.y;
                world = Sway(world, 0.0, 0.0);
                output.positionCS = TransformWorldToHClip(world);
                output.cut = CutByDoorway(world);
                output.q = input.corner.xy;
                output.color = float4(_Color.rgb * exp(-0.55 * up - 0.3 * far), ash);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 q = input.q;
                float edge = 1.0 - dot(q, q), soft = saturate(edge) * saturate(edge);
                float flake = saturate(6.0 * (edge - 0.25 - 0.2 * sin(q.x * 5.0 + q.y * 3.0)));
                return half4(input.color.rgb * lerp(soft, 0.22 * flake, input.color.a), 0.85 * flake * input.color.a);
            }
            ENDHLSL
        }
    }
}
