// A thin wall of glass around something that is not see-through: nothing in the middle, bright where it turns away, and two windows that shine in it.
Shader "All In/Glass"
{
    Properties
    {
        [HDR] _Color("Edge", Color) = (0.2, 0.26, 0.24, 1)
        // How much it hides of what is behind its edge.
        _Thick("Thick", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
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
            #include "Screw.hlsl"
            #include "Cliff.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Thick;
            CBUFFER_END

            // The colour in the vertices is what shines through it from inside.
            struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 color : COLOR;
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = Sway(TransformObjectToWorld(input.position), 0.0, 0.0);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(output.positionWS)));
                output.cut = CutByDoorway(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.color = input.color.rgb;
                return output;
            }

            // A window with soft sides, seen in the glass in this direction.
            float Window(float3 mirror, float3 way, float wide, float high)
            {
                float3 aside = normalize(cross(way, float3(0, 1, 0))), up = cross(aside, way);
                float2 at = abs(float2(dot(mirror, aside), dot(mirror, up))) / float2(wide, high);
                return step(0.0, dot(mirror, way)) * smoothstep(1.0, 0.7, at.x) * smoothstep(1.0, 0.8, at.y) * smoothstep(0.03, 0.09, at.x);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 normal = normalize(input.normalWS), view = GetWorldSpaceNormalizeViewDir(input.positionWS), mirror = reflect(-view, normal);
                // The windows go along with whoever looks, or half the bottles in a row would have none.
                float3 ahead = normalize(float3(view.x, 0.0, view.z) + 1e-4), aside = float3(ahead.z, 0.0, -ahead.x);
                float edge = pow(1.0 - saturate(dot(normal, view)), 2.6);
                float shine = Window(mirror, normalize(ahead * 0.62 + aside * 0.62 + float3(0, 0.45, 0)), 0.16, 0.3) + 0.35 * Window(mirror, normalize(ahead * 0.35 - aside * 0.85 + float3(0, 0.1, 0)), 0.09, 0.42);
                return half4(_Color.rgb * (edge + 1.6 * shine) + input.color * edge, saturate(_Thick * edge + 0.5 * shine));
            }
            ENDHLSL
        }
    }
}
