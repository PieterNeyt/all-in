// A soul in the shape of a body: pale edges, strokes of light, a warm place where the heart was, and below the hips nothing any more.
// Two materials on one part: first only the depth, so that one never sees his back through his chest, then the light.
Shader "All In/Soul"
{
    Properties
    {
        [HDR] _Color("Edge", Color) = (0.55, 1.1, 1.35, 1)
        [HDR] _Deep("Inside", Color) = (0.03, 0.09, 0.14, 1)
        [HDR] _Warm("Heart", Color) = (1.3, 0.75, 0.3, 1)
        _Strength("Strength", Range(0, 1)) = 1
        // 1 for what ends in mist below the hips.
        _Hem("Hem", Float) = 0
        [Enum(UnityEngine.Rendering.ColorWriteMask)] _Mask("Mask", Float) = 15
        _Write("Depth", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite [_Write]
            ColorMask [_Mask]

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
            #include "SoulNoise.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Deep, _Warm;
            // Set by SoulBody: the hips and how large he is, the way up out of them, and the heart.
            float4 _Hips, _Up, _Heart;
            float _Strength, _Hem, _Mask, _Write;
            CBUFFER_END

            struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 surface : TEXCOORD0; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 own : TEXCOORD2;
                float2 light : TEXCOORD3; // how light the paint was, and how much it shone
                DoorwayCut cut;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position);
                float size = max(_Hips.w, 0.01), high = dot(world - _Hips.xyz, _Up.xyz) / size;
                // Under water: nothing at the head, more and more towards the hem.
                float loose = _Hem * smoothstep(0.35, -0.1, high) + 0.12;
                float3 wave = sin(float3(1.3, 0.9, 1.1) * _Time.y + world.yzx * float3(5.1, 6.3, 4.7) / size);
                world += wave * (0.022 * loose * size);
                world = Sway(world, 0.0, 0.0);
                output.positionCS = TransformWorldToHClip(Cliff(Screw(world)));
                output.cut = CutByDoorway(world);
                output.world = world;
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.own = input.position;
                output.light = float2(dot(input.color.rgb, float3(0.3, 0.55, 0.15)), input.surface.x);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float size = max(_Hips.w, 0.01);
                float3 from = (input.world - _Hips.xyz) / size;
                float high = dot(from, _Up.xyz);
                float mist = SoulNoise(float3(from.x * 7.0, from.y * 4.0 + _Time.y * 0.35, from.z * 7.0));
                float left = lerp(1.0, smoothstep(-0.02, 0.2, high + (mist - 0.5) * 0.24), _Hem) * _Strength;
                clip(left - 0.03);
                float3 normal = normalize(input.normal), eye = normalize(GetWorldSpaceViewDir(input.world));
                float faces = saturate(dot(normal, eye));
                // Brush strokes, long over the form, that creep.
                float stroke = SoulNoise(input.own * float3(46.0, 15.0, 46.0) + float3(0.0, _Time.y * 0.25, 0.0)), fine = SoulNoise(input.own * float3(110.0, 38.0, 110.0));
                float edge = pow(1.0 - faces, 2.2) * (0.65 + 0.7 * stroke);
                float light = 0.5 + 0.5 * dot(normal, normalize(eye + float3(0.0, 1.1, 0.0)));
                // Three tones with a torn border, as if it was painted.
                float tone = light + (stroke - 0.5) * 0.35, band = 0.35 * smoothstep(0.42, 0.5, tone) + 0.65 * smoothstep(0.72, 0.84, tone);
                float paint = saturate(sqrt(max(input.light.x, 0.0)) * 1.25);
                float3 body = _Deep.rgb * (0.5 + 1.6 * band) + _Color.rgb * (0.34 * paint * (0.25 + 0.75 * band) * (0.8 + 0.4 * fine));
                float heart = exp(-dot(input.world - _Heart.xyz, input.world - _Heart.xyz) / (0.018 * size * size)) * _Heart.w;
                float3 color = body + _Color.rgb * edge * 0.95 + _Warm.rgb * heart * (0.55 + 0.45 * stroke);
                float thick = saturate(0.34 + 0.38 * paint + 0.2 * band + edge * 0.5 + heart * 0.3);
                float air = exp(-0.012 * distance(input.world, _WorldSpaceCameraPos));
                return half4(color * left * air * (0.55 + 0.45 * thick), thick * left);
            }
            ENDHLSL
        }
    }
}
