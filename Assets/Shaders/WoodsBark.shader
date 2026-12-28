// Bark that grows over people: plate by plate, with raw skin along its edge. Meshes come from WoodsBarkShapes.
// TEXCOORD3: where a point comes out of the skin, and how far _Grown has to be before it does. TEXCOORD2.w: 0 crust, 1 wood.
Shader "All In/Woods bark"
{
    Properties
    {
        _Grown ("How far it has come", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        // Twigs are open at their foot, and a crust shows its back along the edge.
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Air.hlsl"
        #include "Doorway.hlsl"
        #include "TripWorld.hlsl"
        #include "WoodsFold.hlsl"
        #include "WoodsLight.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Grown;
        CBUFFER_END

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float4 color : COLOR;
            float4 second : TEXCOORD2;
            float4 own : TEXCOORD3;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 rest : TEXCOORD2;
            float2 grows : TEXCOORD3; // how long ago it came here, 1 for wood
            float4 color : COLOR;
            DoorwayCut cut;
        };

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            float since = _Grown - input.own.w;
            output.positionWS = WoodsFold(TransformObjectToWorld(lerp(input.own.xyz, input.position.xyz, smoothstep(0.0, 0.14, since))));
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TripTurn(TransformObjectToWorldNormal(input.normal));
            output.rest = input.position.xyz;
            output.grows = float2(since, input.second.w);
            output.color = input.color;
            output.cut = CutByDoorway(output.positionWS);
            return output;
        }

        // Plates between cracks: how far from the nearest crack, and a number for every plate.
        float2 Plate(float3 p)
        {
            float3 q = p * float3(56.0, 17.0, 56.0) + 0.9 * float3(WoodsNoise(p * 30.0), WoodsNoise(p * 30.0 + 7.0), WoodsNoise(p * 30.0 + 13.0)), i = floor(q);
            float nearest = 9.0, next = 9.0, own = 0.0;
            for (int k = 0; k < 27; k++)
            {
                float3 cell = i + float3(k % 3, k / 3 % 3, k / 9) - 1.0;
                float3 at = cell + float3(WoodsHash(cell + 40.5), WoodsHash(cell + 71.5), WoodsHash(cell + 93.5));
                float far = distance(at, q);
                if (far < nearest) { next = nearest; nearest = far; own = WoodsHash(cell + 17.5); }
                else next = min(next, far);
            }
            return float2(smoothstep(0.02, 0.3, next - nearest), own);
        }

        // It comes plate by plate, first along the cracks. Below 0 there is still skin.
        float Edge(Varyings input, float2 plate) { return input.grows.y > 0.5 ? input.grows.x : input.grows.x - 0.2 * (plate.y - 0.4) - 0.08 * (1.0 - plate.x); }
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

            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float3 p = input.rest, view = GetWorldSpaceNormalizeViewDir(input.positionWS), smoothNormal = normalize(input.normalWS) * (isFront ? 1.0 : -1.0);
                float2 plate = Plate(p);
                float edge = Edge(input, plate);
                clip(edge);
                float pixel = length(fwidth(p)), ridge = lerp(0.4, abs(WoodsNoise(float3(p.x * 240.0, p.y * 42.0, p.z * 240.0)) - 0.5) * 2.0, WoodsNear(pixel * 240.0)), fine = lerp(0.5, WoodsNoise(p * 420.0), WoodsNear(pixel * 420.0));

                SurfaceData surface = (SurfaceData)0;
                surface.occlusion = 1.0;
                surface.alpha = 1.0;
                float height, raw = 0.0;
                if (input.grows.y > 0.5)
                {
                    surface.albedo = input.color.rgb * (0.5 + 0.9 * ridge);
                    surface.smoothness = 0.35;
                    height = 0.0006 * ridge;
                }
                else
                {
                    float3 bark = lerp(float3(0.052, 0.044, 0.033), float3(0.235, 0.215, 0.165), plate.y) * (0.45 + 0.8 * ridge);
                    bark = lerp(bark, float3(0.07, 0.085, 0.024), 0.4 * smoothstep(0.55, 0.72, WoodsNoise(p * 26.0)));
                    // Fresh cracks bleed, old ones are black.
                    float old = smoothstep(0.0, 0.3, edge);
                    surface.albedo = lerp(lerp(float3(0.13, 0.006, 0.005), float3(0.016, 0.01, 0.008), old), bark, plate.x);
                    raw = smoothstep(0.05, 0.01, edge);
                    surface.albedo = lerp(surface.albedo, float3(0.27, 0.018, 0.013), raw);
                    surface.smoothness = lerp(lerp(0.75, 0.3, plate.x), 0.88, raw);
                    height = 0.0042 * plate.x * (0.6 + 0.7 * plate.y) + 0.0016 * ridge * plate.x + 0.0005 * fine;
                }
                float3 normal = WoodsRelief(smoothNormal, input.positionWS, height);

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
                color += WoodsLamps(data, surface, smoothNormal, float3(0.12, 0.012, 0.008) * raw, corners);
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
                float3 position = WoodsFold(TransformObjectToWorld(lerp(input.own.xyz, input.position.xyz, smoothstep(0.0, 0.14, _Grown - input.own.w))));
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
                clip(Edge(input, Plate(input.rest)));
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
            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                clip(Edge(input, Plate(input.rest)));
                return half4(NormalizeNormalPerPixel(input.normalWS) * (isFront ? 1.0 : -1.0), 0);
            }
            ENDHLSL
        }
    }
}
