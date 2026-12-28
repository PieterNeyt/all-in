// The water of the bath house: dark green, slow, and it ends softly where it is shallow. Needs the depth and the opaque texture of URP (both are on).
// Its mesh lies flat in the room, so the skylight can be mirrored without a probe or a second camera.
Shader "All In/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.010, 0.060, 0.040, 1)
        _Absorb ("Light lost per metre", Vector) = (2.4, 0.75, 1.25, 0)
        [HDR] _Glass ("Skylight", Color) = (0.55, 1.5, 1.15, 1)
        _GlassPlace ("Skylight: half length, half width, height above the water", Vector) = (3.75, 0.75, 7.2, 0)
        _RoomLow ("Room around the water: lowest x, z", Vector) = (-7.5, -5.5, 0, 0)
        _RoomHigh ("Room around the water: highest x, z, height above the water", Vector) = (7.5, 4, 5.5, 0)
        _Drip ("Drip: x, z, seconds between", Vector) = (1.17, 0.35, 6, 0)
        _Edge ("Soft edge in metres", Float) = 0.1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            // From below as well: with the bath full the big one has his eyes at the surface.
            Cull Off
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

            CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Absorb, _Glass, _GlassPlace, _RoomLow, _RoomHigh, _Drip;
            float _Edge;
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
                float3 rest : TEXCOORD1;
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
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.rest = input.position.xyz;
                return output;
            }

            // How the surface leans: five slow waves, and one ring after every drip from the broken pane.
            float2 Lean(float2 p, float pixel)
            {
                float t = _Time.y;
                p += 0.16 * sin(p.yx * 1.9 + t * float2(0.23, -0.19));
                float2 lean = float2(0.94, 0.34) * cos(dot(p, float2(0.94, 0.34)) * 2.7 + t * 0.55) * 0.020;
                lean += float2(-0.42, 0.91) * cos(dot(p, float2(-0.42, 0.91)) * 4.3 + t * 0.72) * 0.018;
                float fine = saturate(1.5 - pixel * 9.0);
                lean += fine * float2(0.65, -0.76) * cos(dot(p, float2(0.65, -0.76)) * 8.1 - t * 0.95) * 0.014;
                lean += fine * float2(-0.97, -0.24) * cos(dot(p, float2(-0.97, -0.24)) * 12.7 - t * 1.25) * 0.010;
                lean += fine * float2(0.17, 0.98) * cos(dot(p, float2(0.17, 0.98)) * 17.9 + t * 1.5) * 0.007;

                float2 away = p - _Drip.xy;
                float far = length(away), age = fmod(t, _Drip.z), behind = age * 0.55 - far;
                float ring = sin(behind * 30.0) * smoothstep(0.0, 0.06, behind) * exp(-behind * 5.0) * exp(-age * 0.8);
                return lean + fine * away / max(far, 0.02) * ring * 0.16;
            }

            // The walls in the mirror: where the ray meets the box of the room, looked up in the picture that is already there.
            float3 Walls(float2 p, float3 way)
            {
                float2 far = ((way.xz > 0.0 ? _RoomHigh.xy : _RoomLow.xy) - p) / (abs(way.xz) < 1e-4 ? 1e-4 : way.xz);
                float3 hit = float3(p.x, 0.0, p.y) + way * min(min(far.x, far.y), _RoomHigh.z / max(way.y, 1e-3));
                float4 place = TransformObjectToHClip(hit);
                if (place.w <= 0.1) return _Deep.rgb;
                float4 on = ComputeScreenPos(place);
                float2 uv = on.xy / on.w, edge = saturate(min(uv, 1.0 - uv) * 8.0);
                return lerp(_Deep.rgb, SampleSceneColor(saturate(uv)), edge.x * edge.y);
            }

            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float2 p = input.rest.xz;
                float2 lean = Lean(p, max(length(ddx(p)), length(ddy(p))));
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                bool isAbove = _WorldSpaceCameraPos.y > input.positionWS.y;
                float3 normalRest = normalize(float3(-lean.x, 1.0, -lean.y)) * (isAbove ? 1.0 : -1.0);
                float3 normal = TransformObjectToWorldNormal(normalRest);
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);

                // What lies below, bent by the waves. A thing that stands in front of the water is not bent.
                float eye = LinearEyeDepth(input.positionWS, UNITY_MATRIX_V);
                float perEye = distance(_WorldSpaceCameraPos, input.positionWS) / max(eye, 0.01);
                float straight = max(LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eye, 0.0) * perEye;
                float shallow = straight * abs(view.y);
                float2 bent = screen + lean * float2(1.0, _ScreenParams.x / _ScreenParams.y) * saturate(shallow * 1.5) * 0.7 / max(eye, 1.0);
                float through = (LinearEyeDepth(SampleSceneDepth(bent), _ZBufferParams) - eye) * perEye;
                if (through <= 0.0) { bent = screen; through = straight; }
                float3 below = SampleSceneColor(bent), clear = SampleSceneColor(screen);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screen;
                float3 scatter = 0.12, shine = 0.0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 arriving = light.color * light.distanceAttenuation * ThroughDoorway(light.layerMask, input.positionWS, light.direction);
                    float facing = saturate(dot(normal, normalize(light.direction + view)));
                    scatter += arriving * (0.25 + 0.75 * saturate(light.direction.y));
                    shine += arriving * (pow(facing, 900.0) * 5.0 + pow(facing, 90.0) * 0.06);
                LIGHT_LOOP_END
                #endif

                float3 left = exp(-max(through, 0.0) * _Absorb.rgb);
                float3 body = below * left + _Deep.rgb * scatter * (1.0 - left);

                // The mirror: the walls, the skylight with its bars, and whatever probe there is.
                float3 mirror = reflect(-view, normal), mirrorRest = TransformWorldToObjectDir(mirror);
                float3 seen = GlossyEnvironmentReflection(mirror, 0.05, 1.0);
                if (mirrorRest.y > 0.02)
                {
                    seen += Walls(p, mirrorRest);
                    float2 hit = p + mirrorRest.xz * (_GlassPlace.z / mirrorRest.y);
                    float2 inside = _GlassPlace.xy - abs(hit);
                    float soft = 0.05 + 0.1 * length(hit - p) / _GlassPlace.z;
                    float pane = smoothstep(-soft, soft, inside.x) * smoothstep(-soft, soft, inside.y);
                    float bars = smoothstep(0.02, 0.02 + soft, abs(frac(hit.x * 2.0 + 0.5) - 0.5)) * smoothstep(0.02, 0.02 + soft, abs(hit.y));
                    float near = exp(-dot(max(-inside, 0.0), max(-inside, 0.0)) * 0.35);
                    seen += _Glass.rgb * (pane * lerp(0.35, 1.0, bars) + near * 0.05);
                }
                float bend = 0.06 + 0.94 * Pow4(1.0 - saturate(dot(normal, view)));
                float3 water = body * (1.0 - bend) + seen * min(bend, isAbove ? 0.85 : 0.4) + shine;
                water = WithAir(TripColor(water, input.positionWS, normal, view), input.positionWS);
                return half4(lerp(clear, water, smoothstep(0.0, _Edge, shallow)), 1.0);
            }
            ENDHLSL
        }
    }
}
