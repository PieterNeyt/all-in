// The cloth of the hoods in the woods: creases, weave, smoke, rings of water, mud from the ground and moss on the shoulders. All of it reckoned, so that it is there from close by without a triangle more.
Shader "All In/Woods hood"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Air.hlsl"
        #include "Doorway.hlsl"
        #include "TripWorld.hlsl"
        #include "WoodsFold.hlsl"
        #include "WoodsLight.hlsl"

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float4 color : COLOR;
            float4 second : TEXCOORD2; // w: the pattern, 6 is cloth
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 rest : TEXCOORD2;
            float3 own : TEXCOORD3; // 1 for cloth, its own number for every hood, and metres above the ground
            float4 color : COLOR;
            DoorwayCut cut;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            output.positionWS = TransformObjectToWorld(input.position.xyz);
            // As tall as it is, no other one is.
            output.own = float3(step(abs(input.second.w - 6.0), 0.5), frac(length(UNITY_MATRIX_M._m01_m11_m21) * 137.0) * 20.0, output.positionWS.y);
            output.positionWS = WoodsFold(output.positionWS);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TripTurn(TransformObjectToWorldNormal(input.normal));
            output.rest = input.position.xyz;
            output.color = input.color;
            output.cut = CutByDoorway(output.positionWS);
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.rest, view = GetWorldSpaceNormalizeViewDir(input.positionWS), smoothNormal = normalize(input.normalWS);
                float number = input.own.y, high = input.own.z, pixel = length(fwidth(p));
                // Creases hang down, bend a little on their way and run into each other: wide ones, and between those the small ones of cloth that has been wet.
                float3 bent = p + 0.05 * float3(WoodsNoise(p * 4.0 + number), 0.0, WoodsNoise(p * 4.0 + number + 9.0));
                float wide = abs(WoodsNoise(float3(bent.x * 15.0, p.y * 1.6, bent.z * 15.0) + number) - 0.5) * 2.0, small = abs(WoodsNoise(float3(bent.x * 47.0, p.y * 6.5, bent.z * 47.0) + number) - 0.5) * 2.0;
                float crumple = WoodsNoise(p * float3(34.0, 22.0, 34.0) + number), nap = lerp(0.5, WoodsNoise(p * 260.0), WoodsNear(pixel * 260.0));
                float2 thread = abs(sin(float2(p.x + p.z, p.y) * 1500.0));
                float weave = lerp(0.6, max(thread.x, thread.y), WoodsNear(pixel * 480.0));
                small = lerp(0.5, small, WoodsNear(pixel * 47.0));

                float3 albedo = input.color.rgb;
                float smoothness = 0.12, height = 0.0;
                [branch] if (input.own.x > 0.5)
                {
                    // Worn grey where it bulges, and in the creases what the smoke of the fire left there.
                    float deep = saturate(1.15 - 0.75 * wide - 0.45 * small);
                    albedo = lerp(albedo, dot(albedo, 0.333) * float3(1.75, 1.6, 1.4), 0.5 * smoothstep(0.35, 0.95, wide) * (0.4 + 0.6 * nap));
                    albedo *= lerp(1.15, 0.28, deep * deep) * (0.72 + 0.5 * crumple) * (0.75 + 0.4 * weave);
                    // Rings of old water, darkest at their edge.
                    float water = WoodsNoise(p * 5.5 + number + 3.0), ring = smoothstep(0.045, 0.0, abs(water - 0.56));
                    albedo *= 1.0 - 0.45 * ring - 0.35 * smoothstep(0.56, 0.6, water);
                    // Mud has crept up from the ground, wet below and dry with cracks above.
                    float climbs = 0.62 * WoodsNoise(float3(p.x * 9.0, p.y * 1.5, p.z * 9.0) + number) + 0.2 * crumple, mud = smoothstep(0.1, -0.12, high - climbs), wet = smoothstep(0.05, -0.12, high - 0.45 * climbs);
                    float grains = lerp(0.5, WoodsNoise(p * 95.0), WoodsNear(pixel * 95.0));
                    albedo = lerp(albedo, lerp(float3(0.06, 0.044, 0.029), float3(0.022, 0.016, 0.011), wet) * (0.55 + 0.9 * grains), 0.92 * mud);
                    // Moss on the shoulders of who has stood still for so long.
                    float moss = smoothstep(0.55, 0.9, smoothNormal.y) * smoothstep(0.42, 0.66, WoodsNoise(p * 13.0 + number) + 0.25 * (grains - 0.5));
                    albedo = lerp(albedo, float3(0.045, 0.055, 0.018) * (0.5 + grains), 0.8 * moss);
                    smoothness = lerp(0.1 + 0.3 * smoothstep(0.56, 0.6, water), 0.72, wet * (1.0 - 0.5 * grains));
                    height = 0.011 * wide + 0.0035 * small + 0.003 * crumple * (1.0 - mud) + 0.0004 * weave + 0.0022 * grains * max(mud, moss);
                }
                float3 normal = WoodsRelief(smoothNormal, input.positionWS, height);
                // Cloth is soft: around its edge it catches what is behind it.
                albedo += input.own.x * pow(1.0 - saturate(dot(normal, view)), 3.0) * albedo * 0.9;

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = smoothness;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;

                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.normalWS = normal;
                data.viewDirectionWS = view;
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = 1.0;
                AmbientOcclusionFactor corners = CreateAmbientOcclusionFactor(data, surface, false);
                float3 color = SampleSH(normal) * surface.albedo * corners.indirectAmbientOcclusion;
                color += LightingPhysicallyBased(InitializeBRDFData(surface, false, false), GetMainLight(data, data.shadowMask, corners), normal, view);
                color += WoodsLamps(data, surface, smoothNormal, 0.0, corners);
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
            #pragma vertex Shadow
            #pragma fragment Fragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 Shadow(Attributes input) : SV_POSITION
            {
                float3 position = WoodsFold(TransformObjectToWorld(input.position.xyz));
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - position);
                #else
                float3 direction = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, TripTurn(TransformObjectToWorldNormal(input.normal)), direction)));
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
            half4 Fragment(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
