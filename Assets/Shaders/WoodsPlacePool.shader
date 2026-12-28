// Black water in the woods. It shows the moon and the trees, whoever is alone sees himself, and rings run together in it where a drop is about to leave. One flat mesh of 2 x 2; the shape is made here.
Shader "All In/Woods Pool"
{
    Properties
    {
        _Seed ("Which shape", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-15" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Pool"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            // Folded over your head you see its other side.
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Air.hlsl"
            #include "TripWorld.hlsl"
            #include "WoodsFold.hlsl"
            #include "WoodsPlaceMoon.hlsl"

            float4 _WoodsRise; // seconds that the rain has been rising; how fast it goes now
            float _WoodsSelfOn;
            TEXTURE2D(_WoodsSelf); // yourself as the water sees you, left and right turned over
            SAMPLER(sampler_WoodsSelf);

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float, _Seed)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            struct Attributes { float4 position : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 rest : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = Sway(TransformObjectToWorld(input.position.xyz), 0.0, 0.0);
                output.rest = input.position.xz;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            // How the water leans here from rings that close in on a point, and a flash where they meet.
            float3 Rings(float2 world)
            {
                float3 lean = 0.0;
                for (int k = 0; k < 2; k++)
                {
                    float2 q = world * (k == 0 ? 2.6 : 4.1) + k * 13.7, cell = floor(q);
                    float own = MoonHash(cell + k * 31.0), t = _WoodsRise.x * (0.55 + 0.3 * own) + own * 9.0, turn = floor(t), left = 1.0 - frac(t);
                    float2 middle = cell + 0.3 + 0.4 * float2(MoonHash(cell + turn), MoonHash(cell.yx + turn + 5.0)), away = q - middle;
                    float far = length(away), wave = (far - left * 0.5) * 34.0;
                    lean.xy += away / max(far, 0.01) * (sin(wave) * exp(-wave * wave * 0.05) * (1.0 - left) * smoothstep(0.5, 0.3, far));
                    lean.z += smoothstep(0.05, 0.0, far) * smoothstep(0.12, 0.0, left);
                }
                return lean * saturate(_WoodsRise.y);
            }

            // Over the screen in steps that grow, and the last one in halves. The same as in Puddle.shader.
            float4 Mirror(float3 from, float3 way, float start)
            {
                float far = 0.08 + 0.1 * start, last = 0.0;
                for (int i = 0; i < 18; i++)
                {
                    float4 place = TransformWorldToHClip(from + way * far);
                    if (place.w < 0.05) return 0.0;
                    float2 uv = place.xy / place.w * float2(0.5, _ProjectionParams.x * 0.5) + 0.5;
                    if (any(uv < 0.0) || any(uv > 1.0)) return 0.0;
                    float behind = place.w - LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                    if (behind > 0.0 && behind < 0.25 + far * 0.35)
                    {
                        float near = last;
                        for (int k = 0; k < 5; k++)
                        {
                            float middle = (near + far) * 0.5;
                            float4 there = TransformWorldToHClip(from + way * middle);
                            uv = there.xy / there.w * float2(0.5, _ProjectionParams.x * 0.5) + 0.5;
                            if (there.w > LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams)) far = middle; else near = middle;
                        }
                        float2 edge = saturate(min(uv, 1.0 - uv) * 9.0);
                        return float4(SampleSceneColor(uv), edge.x * edge.y);
                    }
                    last = far;
                    far = far * 1.32 + 0.04;
                }
                return 0.0;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float seed = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Seed);
                float2 p = input.rest, world = input.positionWS.xz, screen = GetNormalizedScreenSpaceUV(input.positionCS);
                float inside = 0.8 + 0.34 * (MoonNoise(p * 1.9 + seed * 7.0 + 20.0) - 0.5) + 0.12 * (MoonNoise(p * 7.0 + seed + 20.0) - 0.5) - length(p);
                float cover = smoothstep(0.0, 0.05, inside);
                clip(cover - 0.01);

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS), rings = Rings(world);
                float2 lean = 0.05 * rings.xy + 0.012 * (float2(MoonNoise(world * 5.0 + 0.3 * _WoodsRise.x), MoonNoise(world * 5.0 + 17.0 - 0.3 * _WoodsRise.x)) - 0.5);
                float3 normal = normalize(float3(lean.x, 1.0, lean.y)), mirror = reflect(-view, normal);
                mirror.y = abs(mirror.y);
                float4 seen = Mirror(input.positionWS, mirror, distance(input.positionWS, _WorldSpaceCameraPos) * 0.1);
                float3 shown = lerp(MoonSky(mirror), seen.rgb, seen.a);

                float bends = 0.10 + 0.90 * Pow4(1.0 - saturate(dot(normal, view)));
                float3 below = SampleSceneColor(screen + lean * 0.3) * lerp(0.75, 0.22, smoothstep(0.0, 0.25, inside));
                float share = min(1.7 * bends, 0.96);
                float4 self = _WoodsSelfOn > 0.0 ? SAMPLE_TEXTURE2D_LOD(_WoodsSelf, sampler_WoodsSelf, float2(1.0 - screen.x, screen.y) + lean * 0.5, 0) : 0.0;
                // Straight below you water hardly mirrors, but this has to be seen.
                shown = lerp(shown, self.rgb, self.a);
                share = lerp(share, max(share, 0.75), self.a * _WoodsSelfOn);
                float3 color = below * (1.0 - share) + shown * share + _WoodsMoonLight.rgb * rings.z * 0.8;
                return half4(WithAir(color, input.positionWS), cover);
            }
            ENDHLSL
        }
    }
}
