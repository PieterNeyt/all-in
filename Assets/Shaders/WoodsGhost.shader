// The dead who are not even there any more: only an edge, and eyes. They come up out of the sea, drift past and are torn apart by the heat.
Shader "All In/Woods ghost"
{
    Properties { [HDR] _Color("Colour", Color) = (1, 0.42, 0.16, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WoodsHell.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END

            struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 surface : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 rest : TEXCOORD2; float glow : TEXCOORD3; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 p = input.position;
                float own = frac(dot(UNITY_MATRIX_M._m03_m13_m23, float3(0.0137, 0, 0.0219))) * 6.28, low = saturate(1.3 - p.y);
                p.xz += low * low * 0.35 * float2(sin(_Time.y * 1.9 + p.y * 3.0 + own), cos(_Time.y * 1.4 + p.y * 2.3 + own));
                output.world = TransformObjectToWorld(p);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.rest = p;
                output.glow = input.surface.z;
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.world);
                float edge = pow(1.0 - saturate(dot(normalize(input.normal), view)), 2.2), torn = smoothstep(0.32, 0.62, HellClouds(input.rest.xy * 3.1 + float2(0.0, -_Time.y * 0.9)));
                float below = smoothstep(0.0, 1.1, input.rest.y), near = saturate((input.positionCS.w - 0.7) * 0.7), far = exp(-length(input.world - _WorldSpaceCameraPos) * 0.02);
                return half4(_Color.rgb * ((0.05 + edge) * torn * below + input.glow * 2.0) * near * far * _WoodsHell.x, 0.0);
            }
            ENDHLSL
        }
    }
}
