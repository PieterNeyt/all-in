// Lines of chalk, see ChalkMesh. They only add light, so on a wall in the dark they are as dark as that wall. TEXCOORD0: from side to side (-1 to 1), and metres along.
Shader "All In/Chalk"
{
    Properties
    {
        // The solid of a wall is flat and its stones are not.
        _Lift ("Metres in front of what is behind it", Float) = 0.05
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-21" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One
            Cull Off
            ZWrite Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Doorway.hlsl"
            #include "Assets/Shaders/Trip.hlsl"
            #include "Assets/Shaders/Screw.hlsl"
            #include "Assets/Shaders/Cliff.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Lift;
            CBUFFER_END
            // Set by Focus, from 0 to 1.
            float _FocusStrength;

            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 line_ : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 line_ : TEXCOORD2;
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                output.positionWS = TripBend(TransformObjectToWorld(input.position.xyz));
                output.cut = CutByDoorway(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.line_ = input.line_;
                float3 bent = Cliff(Screw(output.positionWS));
                output.positionCS = TransformWorldToHClip(bent);
                float3 toEye = GetCameraPositionWS() - bent;
                float4 nearer = TransformWorldToHClip(bent + toEye * min((_Lift + 0.4 * (_Breath + _Melt)) / max(length(toEye), 1e-3), 0.5));
                output.positionCS.z = nearer.z / nearer.w * output.positionCS.w;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // The grain of the stone takes some and leaves some; from far away only what that comes to.
                float2 grain = float2(input.line_.x * 7.0, input.line_.y * 900.0);
                float fine = lerp(Noise(grain) * 0.6 + Noise(grain * 2.7) * 0.4, 0.5, saturate(fwidth(grain.y) * 0.5));
                float edge = 1.0 - smoothstep(0.55, 1.0, abs(input.line_.x) + (fine - 0.5) * 0.5);
                float cover = edge * smoothstep(0.12, 0.62, fine + 0.12);
                clip(cover - 0.004);

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS), normal = normalize(input.normalWS);
                normal *= dot(normal, view) < 0.0 ? -1.0 : 1.0;
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 thrown = 0.0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    thrown += light.color * (ThroughDoorway(light.layerMask, input.positionWS, light.direction) * light.distanceAttenuation * light.shadowAttenuation * (0.25 + 0.75 * saturate(dot(normal, light.direction))));
                LIGHT_LOOP_END
                #endif
                return half4((thrown * float3(0.55, 0.54, 0.5) + float3(0.006, 0.006, 0.0065) + _FocusStrength * float3(0.5, 0.58, 0.66)) * cover, 0.0);
            }
            ENDHLSL
        }
    }
}
