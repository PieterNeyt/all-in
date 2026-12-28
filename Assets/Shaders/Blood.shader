// A thin wet film on floors, walls and things. It lets the lit stone behind it shine through, so it needs no light of its own but the gleam.
// Meshes come from Gore.Film. TEXCOORD0: metres to the edge (inside is positive), when it gets here (0 to 1), how fast it streams, metres from first to last.
Shader "All In/Blood"
{
    Properties
    {
        _Grown ("How far it has come", Range(0, 1)) = 1
        _Dry ("Fresh to old and brown", Range(0, 1)) = 0
        _Amount ("How much is left", Range(0, 1)) = 1
        _Bloody ("Water to blood", Range(0, 1)) = 1
        _Lift ("Metres in front of what is behind it", Float) = 0.012
    }
    SubShader
    {
        // Before the water of the bath house.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-20" "IgnoreProjector" = "True" }

        // Mirrored prints of a left foot turn their back.
        Cull Off
        ZWrite Off

        HLSLINCLUDE
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shaders/Doorway.hlsl"
            #include "Assets/Shaders/Trip.hlsl"
            #include "Assets/Shaders/Screw.hlsl"
            #include "Assets/Shaders/Cliff.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float, _Grown)
                UNITY_DEFINE_INSTANCED_PROP(float, _Dry)
                UNITY_DEFINE_INSTANCED_PROP(float, _Amount)
                UNITY_DEFINE_INSTANCED_PROP(float, _Bloody)
                UNITY_DEFINE_INSTANCED_PROP(float, _Lift)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)
            #define OWN(name) UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, name)

            // 1 = the player chose less gore: everything is an old wine stain. Set by Settings.
            float _LessGore;

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 film : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 rest : TEXCOORD2;
                float4 film : TEXCOORD3;
                DoorwayCut cut;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Film
            {
                float cover, inside, depth, thick, old, blood, slow;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = TripBend(TransformObjectToWorld(input.position.xyz));
                output.cut = CutByDoorway(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.rest = input.position.xyz;
                output.film = input.film;
                float3 bent = Cliff(Screw(output.positionWS));
                output.positionCS = TransformWorldToHClip(bent);
                // Same place on the screen, but as deep as something a little nearer: uneven stones do not come through.
                float3 toEye = GetCameraPositionWS() - bent;
                float4 nearer = TransformWorldToHClip(bent + toEye * min((OWN(_Lift) + 0.4 * (_Breath + _Melt)) / max(length(toEye), 1e-3), 0.5));
                output.positionCS.z = nearer.z / nearer.w * output.positionCS.w;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            // The same as in Clay.
            float3 Relief(float3 normal, float3 position, float height)
            {
                float3 dx = ddx(position), dy = ddy(position), a = cross(dy, normal), b = cross(normal, dx);
                float size = dot(dx, a);
                float3 slope = sign(size) * (ddx_fine(height) * a + ddy_fine(height) * b);
                return normalize(max(abs(size), 1e-12) * normal - clamp(slope, -abs(size), abs(size)));
            }

            Film Read(Varyings input)
            {
                Film film;
                float dry = OWN(_Dry), amount = OWN(_Amount), late = input.film.y, reach = input.film.w;
                float3 p = input.rest + float3(0.0, _Time.y * input.film.z, 0.0);
                float slow = Noise(p * 9.0), fine = Noise(p * 48.0);

                float grown = OWN(_Grown);
                // Some of it is always a little ahead.
                float front = lerp(-0.02, reach + 0.02, grown) - late * reach + (Noise(p * 7.0) - 0.5) * 0.14 * saturate((1.0 - grown) * 6.0) * saturate(grown * 6.0);
                float inside = min(input.film.x, front) + (slow - 0.5) * 0.005 + (fine - 0.5) * 0.003;
                float pixel = max(fwidth(inside), 0.0004);
                float cover = smoothstep(-pixel, pixel, inside);
                // What is nearly gone leaves only patches.
                cover *= smoothstep(-0.12, 0.12, amount * 1.24 - 0.12 - Noise(p * 70.0) * 0.6 - fine * 0.4);
                clip(cover - 0.004);

                film.cover = cover;
                film.inside = inside;
                film.slow = slow;
                film.depth = saturate(inside / 0.03);
                film.blood = smoothstep(0.0, 0.3, OWN(_Bloody) * 1.3 - late);
                film.old = max(dry, _LessGore);
                film.thick = lerp(0.45, 1.25, film.depth) * lerp(0.8, 1.2, slow) * lerp(0.55, 1.0, amount);
                // Dried in, it is thin in the middle and dark along the edge.
                film.thick *= lerp(1.0, 0.62 + 0.75 * exp(-max(inside, 0.0) / 0.005) + 0.35 * (fine - 0.5), film.old);
                return film;
            }
        ENDHLSL

        // What is behind it, times what the film lets through.
        Pass
        {
            Name "Through"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Blend Zero SrcColor, Zero One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Film film = Read(input);
                float3 absorb = lerp(lerp(float3(1.9, 6.5, 6.5), float3(2.0, 3.3, 4.3), OWN(_Dry)), float3(1.25, 2.6, 1.9), _LessGore);
                absorb = lerp(float3(0.22, 0.10, 0.08), absorb, film.blood);
                return half4(lerp(1.0, exp(-absorb * film.thick), film.cover), 1.0);
            }
            ENDHLSL
        }

        // Plus what the film itself throws back.
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One, Zero One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Film film = Read(input);
                float3 body = lerp(lerp(float3(0.042, 0.0012, 0.0014), float3(0.034, 0.014, 0.008), OWN(_Dry)), float3(0.026, 0.006, 0.012), _LessGore);
                body = lerp(float3(0.012, 0.018, 0.018), body, film.blood);

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS), normal = normalize(input.normalWS);
                normal *= dot(normal, view) < 0.0 ? -1.0 : 1.0;
                // It stands a little round at the edge, as drops do.
                float round = (smoothstep(0.0, 0.016, film.inside) * 0.0045 + film.slow * 0.0012) * (1.0 - 0.9 * film.old);
                normal = Relief(normal, input.positionWS, round);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float3 thrown = 0.0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    float facing = saturate(dot(normal, light.direction));
                    float gleam = saturate(dot(normal, normalize(light.direction + view)));
                    float bend = 0.04 + 0.96 * Pow4(1.0 - saturate(dot(light.direction, normalize(light.direction + view))));
                    float shine = lerp(pow(gleam, 420.0) * 60.0 + pow(gleam, 40.0) * 3.0, pow(gleam, 14.0) * 0.25, film.old) * bend;
                    thrown += light.color * (ThroughDoorway(light.layerMask, input.positionWS, light.direction) * light.distanceAttenuation * light.shadowAttenuation * facing) * (body * film.depth + shine);
                LIGHT_LOOP_END
                #endif

                return half4(thrown * film.cover, 0.0);
            }
            ENDHLSL
        }
    }
}
