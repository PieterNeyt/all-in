// The inside of the Glutton: it swallows in waves, light shines through where it is thin, blood beats through its veins and slime runs over it.
// Vertices as Sculpt writes them. TEXCOORD0: gloss, how thin it is, glow, scale. TEXCOORD2: second colour, pattern.
Shader "All In/Woods flesh"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WoodsGulp.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Air.hlsl"
            #include "Doorway.hlsl"
            #include "WoodsLight.hlsl"

            struct Attributes
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float4 surface : TEXCOORD0;
                float4 second : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 rest : TEXCOORD2;
                float4 surface : TEXCOORD3;
                nointerpolation float4 second : TEXCOORD4;
                float4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.position.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normal);
                output.rest = mul(_WoodsIn, float4(output.positionWS, 1.0)).xyz;
                WoodsGulp(output.positionWS, output.normalWS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.surface = input.surface;
                output.second = input.second;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.rest, smoothNormal = normalize(input.normalWS), view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float pixel = length(fwidth(p));
                int pattern = (int)round(input.second.w);
                float3 albedo = input.color.rgb;
                float gloss = input.surface.x, thin = input.surface.y, height = 0.0, vein = 0.0;

                [branch] if (pattern == 17 || pattern == 13)
                {
                    float3 q = p + float3(WoodsNoise(p * 5.0), WoodsNoise(p * 6.0), WoodsNoise(p * 7.0)) * 0.16;
                    float grain = WoodsNoise(p * 45.0), fine = lerp(0.5, WoodsNoise(p * 130.0), WoodsNear(pixel * 130.0));
                    height = 0.004 * grain * WoodsNear(pixel * 45.0) + 0.0016 * fine;
                    albedo *= 0.8 + 0.4 * fine;
                    [branch] if (pattern == 17)
                    {
                        float wide = 0.012 + 0.07 * smoothstep(0.4, 0.8, WoodsNoise(p * 2.3));
                        vein = max(smoothstep(wide, 0.0, abs(WoodsNoise(q * 3.7) - 0.5)), 0.6 * smoothstep(wide * 0.8, 0.0, abs(WoodsNoise(q * 10.0) - 0.5)) * WoodsNear(pixel * 25.0));
                        // Every beat runs from deep inside to the lips.
                        float beat = WoodsBeat(p.z);
                        height += (0.0025 + 0.006 * beat) * vein + 0.018 * abs(WoodsNoise(float3(p.xy * 9.0, p.z * 22.0)) - 0.5);
                        albedo = lerp(albedo, lerp(float3(0.035, 0.004, 0.022), float3(0.16, 0.006, 0.012), beat), vein * 0.6);
                    }
                    else
                    {
                        float pore = lerp(0.5, WoodsNoise(p * 300.0), WoodsNear(pixel * 300.0));
                        height += 0.0006 * pore;
                        albedo = lerp(albedo, input.second.rgb, 0.35 * smoothstep(0.45, 0.8, WoodsNoise(p * 19.0)));
                    }
                    // Slime: thick runs that creep down, and a finer noise that only the gleam knows.
                    float run = WoodsNoise(float3(p.x * 13.0, p.y * 2.6 + _WoodsGulp.w * 0.045, p.z * 13.0)), film = smoothstep(0.42, 0.72, run);
                    height += 0.005 * film;
                    albedo *= 1.0 - 0.28 * film;
                    gloss = saturate(lerp(gloss * 0.78, 0.95, film) - 0.16 * fine);
                }

                float3 normal = WoodsRelief(smoothNormal, input.positionWS, height);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = gloss;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.normalWS = normal;
                data.viewDirectionWS = view;
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = 1.0;
                AmbientOcclusionFactor corners = CreateAmbientOcclusionFactor(data, surface, false);

                // Never quite dark: it glows a little of its own warmth.
                float3 color = albedo * float3(0.030, 0.011, 0.010) * (0.75 + 0.25 * WoodsBeat(p.z)) * corners.indirectAmbientOcclusion;
                // A torch behind your fingers.
                color += WoodsLamps(data, surface, smoothNormal, albedo * float3(1.7, 0.36, 0.24) * (thin * (1.0 - 0.75 * vein)), corners);
                return half4(WithAir(color, input.positionWS), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            float4 Vertex(Attributes input) : SV_POSITION
            {
                float3 position = TransformObjectToWorld(input.position.xyz), normal = TransformObjectToWorldNormal(input.normal);
                WoodsGulp(position, normal);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - position);
                #else
                float3 direction = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, normal, direction)));
            }
            half4 Fragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            float4 Vertex(Attributes input) : SV_POSITION
            {
                float3 position = TransformObjectToWorld(input.position.xyz), normal = input.normal;
                WoodsGulp(position, normal);
                return TransformWorldToHClip(position);
            }
            half4 Fragment(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            struct Attributes { float4 position : POSITION; float3 normal : NORMAL; };
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 position = TransformObjectToWorld(input.position.xyz);
                output.normal = TransformObjectToWorldNormal(input.normal);
                WoodsGulp(position, output.normal);
                output.position = TransformWorldToHClip(position);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target { return half4(NormalizeNormalPerPixel(input.normal), 0); }
            ENDHLSL
        }
    }
}
