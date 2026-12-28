// The polish on a stone floor: only what the floor throws back, over the floor that is already drawn. One flat mesh in metres, in tiles of one metre.
// No second camera: the ray is followed over the screen (ScreenMirror.hlsl). What is not in the picture is not in the floor either, except for the lamps.
Shader "All In/Polish"
{
    Properties
    {
        _Least ("Mirror straight from above", Range(0, 1)) = 0.3
        _Lift ("Metres in front of the floor", Float) = 0.01
    }
    SubShader
    {
        // Before the puddles.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Assets/Shaders/Air.hlsl"
            #include "Assets/Shaders/Doorway.hlsl"
            #include "Assets/Shaders/ScreenMirror.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float _Least, _Lift;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 rest : TEXCOORD1;
                DoorwayCut cut;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TripBend(TransformObjectToWorld(input.position.xyz));
                output.cut = CutByDoorway(output.positionWS);
                output.rest = input.position.xz;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                // As deep as something a little nearer: uneven tiles do not come through.
                float3 toEye = GetCameraPositionWS() - output.positionWS;
                float4 nearer = TransformWorldToHClip(output.positionWS + toEye * min((_Lift + 0.4 * (_Breath + _Melt)) / max(length(toEye), 1e-3), 0.5));
                output.positionCS.z = nearer.z / nearer.w * output.positionCS.w;
                return output;
            }

            float2 Hash(float2 p)
            {
                float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                a += dot(a, a.yzx + 33.33);
                return frac((a.xx + a.yz) * a.zy);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i).x, Hash(i + float2(1, 0)).x, f.x), lerp(Hash(i + float2(0, 1)).x, Hash(i + float2(1, 1)).x, f.x), f.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float2 p = input.rest, tile = floor(p), in01 = p - tile;
                // Every tile lies a little differently, so the picture breaks at the joints, and it is dull where the wax is gone.
                float2 lean = (Hash(tile + 40.0) - 0.5) * 0.012 + (float2(Noise(p * 3.1), Noise(p * 3.1 + 17.0)) - 0.5) * 0.01;
                float3 normal = TransformObjectToWorldNormal(normalize(float3(lean.x, 1.0, lean.y)));
                float2 side = min(in01, 1.0 - in01);
                float wax = lerp(0.35, 1.0, smoothstep(0.25, 0.6, Noise(p * 0.7 + 5.0) * 0.7 + Noise(p * 2.9) * 0.3)) * smoothstep(0.0, 0.012, min(side.x, side.y));

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS), mirror = reflect(-view, normal);
                float4 seen = Mirror(input.positionWS, mirror, distance(input.positionWS, _WorldSpaceCameraPos) * 0.1);
                float strong = wax * lerp(_Least, 0.85, Pow4(1.0 - saturate(dot(normal, view)))), covers = strong * seen.a;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 shine = 0.0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    float gleam = saturate(dot(mirror, light.direction));
                    shine += light.color * (light.distanceAttenuation * ThroughDoorway(light.layerMask, input.positionWS, light.direction)) * (pow(gleam, 700.0) * 0.8 + pow(gleam, 60.0) * 0.04);
                LIGHT_LOOP_END
                #endif

                float3 color = WithAir(TripColor(seen.rgb, input.positionWS, normal, view), input.positionWS) * covers + shine * wax;
                return half4(color, covers);
            }
            ENDHLSL
        }
    }
}
