// Leaves that keep falling in a box around the camera: what leaves on one side comes back on the other.
Shader "All In/Leaves"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"

            static const float3 Box = float3(44.0, 17.0, 44.0);

            struct Attributes { float4 corner : POSITION; float4 color : COLOR; float4 start : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : COLOR; };

            float3 Turned(float3 p, float a, float b)
            {
                float2 s = sin(float2(a, b)), c = cos(float2(a, b));
                p.yz = float2(p.y * c.x - p.z * s.x, p.y * s.x + p.z * c.x);
                p.xy = float2(p.x * c.y - p.y * s.y, p.x * s.y + p.y * c.y);
                return p;
            }

            Varyings Vertex(Attributes input)
            {
                float4 start = input.start;
                float time = _Time.y, phase = start.w * 40.0;
                float3 place = start.xyz * Box;
                place.y -= time * lerp(0.7, 1.4, start.w);
                place.x += time * 0.9 + sin(time * 1.3 + phase) * 0.7;
                place.z -= time * 0.5 + cos(time * 1.1 + phase) * 0.5;
                float3 corner = _WorldSpaceCameraPos - Box * 0.5;
                place = corner + frac((place - corner) / Box) * Box;

                // Small at the edge of the box, so none of them pops in.
                float3 edge = abs(place - _WorldSpaceCameraPos) / (Box * 0.5);
                float size = lerp(0.05, 0.1, frac(start.w * 7.0)) * smoothstep(1.0, 0.8, max(edge.x, max(edge.y, edge.z))) * smoothstep(0.7, 1.6, length(place - _WorldSpaceCameraPos));
                float a = time * lerp(1.0, 3.0, start.x) + phase, b = time * lerp(0.8, 2.2, start.z) + phase * 2.0;

                Varyings output;
                output.world = place + Turned(input.corner.xyz * size, a, b);
                output.normal = Turned(float3(0, 1, 0), a, b);
                output.position = TransformWorldToHClip(output.world);
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                Light sun = GetMainLight();
                float3 view = normalize(input.world - _WorldSpaceCameraPos);
                float through = pow(saturate(dot(view, sun.direction)), 3.0);
                float3 light = SampleSH(float3(0, 1, 0)) + sun.color * (0.45 * abs(dot(normalize(input.normal), sun.direction)) + through * 0.9);
                return half4(WithAir(input.color.rgb * light, input.world), 1.0);
            }
            ENDHLSL
        }
    }
}
