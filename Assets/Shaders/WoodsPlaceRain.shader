// Rain that falls up. The mesh is only numbers: a place from 0 to 1 for every drop and a corner of its strip; the drops stand around the eye and come back below.
Shader "All In/Woods Rain"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Rain"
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
            #include "TripWorld.hlsl"
            #include "WoodsFold.hlsl"
            #include "WoodsPlaceMoon.hlsl"

            float4 _WoodsRise; // seconds that it has been rising; how fast it goes now
            static const float3 Room = float3(15.0, 9.0, 15.0);

            struct Attributes { float3 position : POSITION; float2 corner : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 corner : TEXCOORD0; float3 light : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float own = frac(input.position.x * 17.3 + input.position.z * 5.1), speed = 2.2 + 1.9 * own;
                float3 eye = _WorldSpaceCameraPos, place = input.position * Room;
                place.y += _WoodsRise.x * speed;
                place = eye + (frac((place - eye) / Room) - 0.5) * Room;
                // A round drop as long as it hangs, a line when it goes.
                float pace = saturate(_WoodsRise.y), high = lerp(0.011, 0.06 + 0.05 * speed * _WoodsRise.y, pace), wide = lerp(0.008, 0.0035, pace);
                float3 ray = place - eye, side = normalize(cross(float3(0, 1, 0), ray) + 1e-5);
                float far = length(ray);
                // Never thinner than about a pixel: then it is weaker instead.
                float thick = max(wide, far * 0.0011);
                float3 world = place + side * (input.corner.x * thick) + float3(0, 1, 0) * (input.corner.y * high);
                output.position = TransformWorldToHClip(WoodsFold(world));
                output.corner = input.corner;
                float moon = pow(saturate(dot(ray / max(far, 0.01), _WoodsMoon.xyz)), 3.0);
                output.light = (_WoodsMoonLight.rgb * (0.22 + 2.4 * moon) + float3(0.004, 0.003, 0.003)) * (wide / thick) * smoothstep(0.35, 1.0, far) * smoothstep(0.5, 0.36, abs(ray.y) / Room.y) * smoothstep(7.5, 5.5, far);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.corner;
                // The head goes ahead, up.
                float shape = saturate(1.0 - p.x * p.x) * smoothstep(-1.0, 0.7, p.y) * smoothstep(1.0, 0.85, p.y);
                return half4(input.light * shape, 0.0);
            }
            ENDHLSL
        }
    }
}
