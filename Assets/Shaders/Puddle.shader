// What the mop leaves behind: a skin of water with soap in it. One flat square of 2 x 2; the shape, the bubbles and the mirror are made here.
// The mirror is the picture that is already there: the ray is followed over the screen until it goes behind something. Needs the depth and the opaque texture of URP (both are on).
Shader "All In/Puddle"
{
    Properties
    {
        _Grown ("How far it has come", Range(0, 1)) = 1
        _Amount ("How much is left", Range(0, 1)) = 1
        _Seed ("Which shape", Float) = 0
        _Lift ("Metres in front of what is behind it", Float) = 0.012
    }
    SubShader
    {
        // Before the water of the bath house, after blood.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-15" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Assets/Shaders/Air.hlsl"
            #include "Assets/Shaders/Doorway.hlsl"
            #include "Assets/Shaders/ScreenMirror.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float, _Grown)
                UNITY_DEFINE_INSTANCED_PROP(float, _Amount)
                UNITY_DEFINE_INSTANCED_PROP(float, _Seed)
                UNITY_DEFINE_INSTANCED_PROP(float, _Lift)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)
            #define OWN(name) UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, name)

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
                // The square is larger than the water, that has a radius of 1 here: the scale is that radius.
                output.rest = input.position.xz;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                // As deep as something a little nearer: uneven stones do not come through.
                float3 toEye = GetCameraPositionWS() - output.positionWS;
                float4 nearer = TransformWorldToHClip(output.positionWS + toEye * min((OWN(_Lift) + 0.4 * (_Breath + _Melt)) / max(length(toEye), 1e-3), 0.5));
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

            // To the edge in parts of the radius, inside is positive: lobes that the mop left, and loose drops around them.
            float Shape(float2 p, float seed)
            {
                float angle = atan2(p.y, p.x), far = length(p);
                float edge = 0.95 + 0.075 * sin(angle * 2.0 + seed) + 0.055 * sin(angle * 3.0 + seed * 2.1) + 0.035 * sin(angle * 5.0 + seed * 3.7) + 0.05 * (Noise(p * 5.0 + seed) - 0.5);
                float inside = edge * OWN(_Grown) - far;
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4 + seed, size = 0.018 + 0.045 * abs(sin(i * 1.7 + seed));
                    inside = max(inside, size * saturate(OWN(_Grown) * 4.0 - 3.0) - length(p - float2(cos(a), sin(a)) * (1.13 + 0.045 * (i * 3 % 4))));
                }
                return inside;
            }

            // Bubbles that lean against each other: how near the wall between two of them is, how high it is here, and which one it is.
            float3 Bubbles(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float first = 9.0, second = 9.0, which = 0.0;
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 cell = float2(x, y), h = Hash(i + cell);
                        float far = length(cell + 0.15 + 0.7 * h - f);
                        if (far < first) { second = first; first = far; which = h.x; }
                        else second = min(second, far);
                    }
                return float3(second - first, sqrt(saturate(1.0 - first * first * 1.6)), which);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float seed = OWN(_Seed), amount = OWN(_Amount);
                float2 p = input.rest;
                // It dries from the edge, and what is thin goes first.
                float inside = Shape(p, seed) - (1.0 - amount) * (0.25 + 1.1 * Noise(p * 6.0 + seed));
                float pixel = max(fwidth(inside), 0.0006), cover = smoothstep(-pixel, pixel, inside);
                clip(cover - 0.01);

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float2 screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float t = _Time.y;

                // Soap: along the edge and in a few rafts that drift slowly. Small bubbles in it, and some large ones.
                float raft = Noise(p * 2.6 + seed * 3.0 + 0.02 * t) * 0.7 + Noise(p * 7.0 - seed) * 0.3;
                float rim = 1.0 - smoothstep(0.0, 0.10, abs(inside - 0.05));
                float soap = smoothstep(0.60, 0.70, raft + 0.17 * rim * step(0.0, inside)) * saturate(amount * 2.0 - 0.6) * smoothstep(0.0, 0.02, inside);
                float3 small = Bubbles(p * 46.0 + seed), large = Bubbles(p * 17.0 - seed);
                bool isLarge = large.z > 0.62;
                float3 bubble = isLarge ? large : small;
                float size = isLarge ? 1.0 / 17.0 : 1.0 / 46.0, wall = 1.0 - smoothstep(0.02, 0.16, bubble.x);

                // How the surface leans: hardly, a little round at the edge, and over every bubble.
                float high = smoothstep(0.0, 0.05, inside) * 0.006 + 0.0011 * Noise(p * 9.0 + 0.15 * t) + soap * bubble.y * size * 0.35;
                float3 dx = ddx(input.positionWS), dy = ddy(input.positionWS), a = cross(dy, float3(0, 1, 0)), b = cross(float3(0, 1, 0), dx);
                float area = dot(dx, a);
                float3 slope = sign(area) * (ddx(high) * a + ddy(high) * b);
                float3 normal = normalize(max(abs(area), 1e-12) * float3(0, 1, 0) - clamp(slope, -abs(area) * 1.5, abs(area) * 1.5));

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screen;
                float3 shine = 0.0, arriving = 0.0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS, half4(1, 1, 1, 1));
                    float3 comes = light.color * (light.distanceAttenuation * light.shadowAttenuation * ThroughDoorway(light.layerMask, input.positionWS, light.direction));
                    float gleam = saturate(dot(normal, normalize(light.direction + view)));
                    float bend = 0.03 + 0.97 * Pow4(1.0 - saturate(dot(light.direction, normalize(light.direction + view))));
                    shine += comes * bend * (pow(gleam, 900.0) * 90.0 + pow(gleam, 70.0) * 5.0);
                    arriving += comes * (0.3 + 0.7 * saturate(dot(normal, light.direction)));
                LIGHT_LOOP_END
                #endif

                // Wet stone is darker, and through the water it is seen a little shifted.
                float3 below = SampleSceneColor(screen + normal.xz * 0.035) * lerp(float3(0.72, 0.75, 0.76), float3(0.36, 0.41, 0.42), smoothstep(0.0, 0.12, inside));
                float3 mirror = reflect(-view, normalize(lerp(float3(0, 1, 0), normal, 0.55)));
                float4 seen = Mirror(input.positionWS, mirror, distance(input.positionWS, _WorldSpaceCameraPos) * 0.1);
                float3 shown = lerp(GlossyEnvironmentReflection(mirror, 0.05, 1.0), seen.rgb, seen.a);
                // More than real water throws back, or a dark room shows nothing in it.
                float bends = 0.13 + 0.87 * Pow4(1.0 - saturate(dot(normal, view)));
                float3 water = below * (1.0 - bends) + shown * min(1.6 * bends, 0.95) + shine;

                float3 foam = arriving * lerp(0.10, 0.34, wall) * (0.7 + 0.3 * bubble.z) + below * 0.35 + shine * 1.6 + shown * 0.12;
                float3 color = lerp(water, foam, soap * lerp(0.45, 0.9, wall));
                color = WithAir(TripColor(color, input.positionWS, normal, view), input.positionWS);
                return half4(color, cover);
            }
            ENDHLSL
        }
    }
}
