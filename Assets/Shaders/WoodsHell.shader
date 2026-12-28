// Rock, bark, flesh and whoever is stuck in it: a photograph from three sides, light of the lava from below, and movement that is reckoned in the corners, so a thousand of the damned cost one drawing.
Shader "All In/Woods hell"
{
    Properties
    {
        _MainTex("Picture", 2D) = "white" {}
        _Size("Times a metre", Float) = 0.5
        _Bright("How light", Float) = 2
        _Haze("Haze of hell", Float) = 0.006
        [Toggle] _Woods("In the mist of the woods", Float) = 0
        [Toggle] _Moves("Moves by its corners", Float) = 0
        [Toggle] _World("Laid over the world", Float) = 0
        _Rough("Relief", Float) = 0.02
        _Wet("Wet", Range(0, 1)) = 0.3
        _Hot("Light out of its cracks", Float) = 0
        _Breathes("Breathes", Float) = 0
        _Under("Light from below", Float) = 1
        _RunsDown("Runs down", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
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
        #include "WoodsHell.hlsl"

        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        // Settings.Gore on Less: the flayed skin becomes grey stone.
        float _LessGore;
        CBUFFER_START(UnityPerMaterial)
        float4 _MainTex_ST;
        float _Size, _Bright, _Haze, _Woods, _Moves, _World, _Rough, _Wet, _Hot, _Breathes, _Under, _RunsDown;
        CBUFFER_END

        struct Attributes
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            float4 color : COLOR;
            float4 surface : TEXCOORD0; // z: glow
            float4 moves : TEXCOORD3;   // around what, and how: whole part the way, the rest its own moment
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 rest : TEXCOORD2;
            float3 restNormal : TEXCOORD3;
            float glow : TEXCOORD4;
            float4 color : COLOR;
        };

        float3x3 Around(float3 axis, float angle)
        {
            float s, c;
            sincos(angle, s, c);
            float3 a = axis * (1.0 - c);
            return float3x3(a.x * axis.x + c, a.x * axis.y - axis.z * s, a.x * axis.z + axis.y * s, a.x * axis.y + axis.z * s, a.y * axis.y + c, a.y * axis.z - axis.x * s, a.x * axis.z - axis.y * s, a.y * axis.z + axis.x * s, a.z * axis.z + c);
        }

        // 1 swings, 2 turns on a wheel, 3 is hoisted and dropped, 4 writhes, 5 falls into the sea, 6 strikes, 7 walks in a row that never ends.
        void Move(inout float3 p, inout float3 normal, float4 moves)
        {
            float way = floor(moves.w), own = frac(moves.w) * 6.2832, time = _Time.y;
            [branch] if (way < 0.5) return;
            float3 off = p - moves.xyz;
            float far = length(off);
            if (way < 1.5)
            {
                float3x3 turn = mul(Around(float3(1, 0, 0), 0.34 * sin(time * 1.3 + own) + 0.1 * sin(time * 7.0 + own * 3.0)), Around(float3(0, 1, 0), 0.8 * sin(time * 0.7 + own * 2.0)));
                p = moves.xyz + mul(turn, off);
                normal = mul(turn, normal);
            }
            else if (way < 2.5)
            {
                float3x3 turn = Around(float3(1, 0, 0), time * (0.35 + 0.1 * own) + own);
                p = moves.xyz + mul(turn, off);
                normal = mul(turn, normal);
            }
            else if (way < 3.5)
            {
                float t = frac(time * 0.11 + own * 0.159);
                p.y += t < 0.75 ? lerp(-4.5, 0.0, smoothstep(0.0, 0.75, t)) : lerp(0.0, -4.5, saturate((t - 0.75) * 11.0));
                p.xz += 0.12 * off.y * sin(time * 2.0 + own);
            }
            else if (way < 4.5)
            {
                float3 wild = sin(time * float3(2.3, 2.9, 1.9) * (0.7 + 0.12 * own) + own * float3(1, 2, 3) + off.yzx * 2.1);
                p += wild * far * far * 0.17 / (0.45 + far);
            }
            else if (way < 5.5)
            {
                float t = frac(time * 0.13 + own * 0.159) * 7.7;
                p = moves.xyz + mul(Around(float3(0, 0, 1), t * (1.5 + 0.3 * own)), off);
                p.y -= 4.0 * t * t;
            }
            else if (way < 6.5)
            {
                float t = frac(time * 0.45 + own * 0.159);
                p = moves.xyz + mul(Around(float3(0, 0, 1), 1.5 * (t < 0.7 ? smoothstep(0.0, 0.7, t) : 1.0 - saturate((t - 0.7) * 12.0))), off);
            }
            else
            {
                p.z += frac(time * 0.55) * 1.6;
                p.y += 0.06 * abs(sin(time * 3.4 + own));
                p.x += 0.05 * off.y * sin(time * 1.7 + own);
            }
        }

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            float3 p = input.position.xyz, normal = input.normal;
            if (_Moves > 0.5) Move(p, normal, input.moves);
            output.positionWS = TransformObjectToWorld(p);
            output.normalWS = TransformObjectToWorldNormal(normal);
            output.positionWS += output.normalWS * (_Breathes * (sin(_Time.y * 1.1 + output.positionWS.x * 0.35 + output.positionWS.y * 0.2) + 0.4 * sin(_Time.y * 2.7 + output.positionWS.z * 0.9)));
            // At the end of the world he runs down like wax, in threads.
            float2 thread = output.positionWS.xz * 0.16;
            output.positionWS.y -= _RunsDown * _WoodsHell.y * pow(HellNoise(thread * 3.0 + input.position.y), 2.5) * (0.6 + 0.4 * sin(_Time.y * 0.5 + thread.x));
            if (_Woods > 0.5)
            {
                output.positionWS = WoodsFold(output.positionWS);
                output.normalWS = TripTurn(output.normalWS);
            }
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.rest = _World > 0.5 ? TransformObjectToWorld(input.position.xyz) - float3(2000, 0, 0) : input.position.xyz * length(UNITY_MATRIX_M._m01_m11_m21);
            output.restNormal = _World > 0.5 ? TransformObjectToWorldNormal(input.normal) : input.normal;
            output.color = input.color;
            output.glow = input.surface.z;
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
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS), smoothNormal = normalize(input.normalWS), world = input.positionWS - float3(2000, 0, 0);
                if (dot(smoothNormal, view) < -0.2) smoothNormal = -smoothNormal;
                float3 skin = HellSkin(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), input.rest * _Size, normalize(input.restNormal));
                // The same picture larger once more, so that nobody sees it come back.
                float3 wide = HellSkin(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), input.rest * _Size * 0.23 + 0.37, normalize(input.restNormal));
                float grey = dot(skin, 0.333), broad = dot(wide, 0.333);
                float3 albedo = saturate(skin * (0.45 + 1.6 * broad) * input.color.rgb * _Bright);
                albedo = lerp(albedo, dot(albedo, 0.333), 0.85 * _LessGore * (1.0 - _Woods));
                float3 normal = WoodsRelief(smoothNormal, input.positionWS, _Rough * (grey + broad));

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = _Wet * (0.55 + 0.6 * grey);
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
                float3 color = SampleSH(normal) * albedo * corners.indirectAmbientOcclusion;
                color += LightingPhysicallyBased(InitializeBRDFData(surface, false, false), GetMainLight(data, data.shadowMask, corners), normal, view);
                color += WoodsLamps(data, surface, smoothNormal, 0.0, corners);

                // The sea lights everything from below, the fire behind it from the side. At its edge a thing stands before it.
                float open = _WoodsHell.x, flicker = 0.88 + 0.12 * sin(_Time.y * 5.0 + world.x * 0.4) * sin(_Time.y * 3.1 + world.z * 0.3);
                float reach = exp(-max(world.y + 11.0, 0.0) / 17.0) * smoothstep(8.0, -26.0, world.x);
                float3 below = float3(2.3, 0.62, 0.12) * (pow(saturate(0.62 - 0.5 * normal.y), 1.6) * reach * flicker);
                float3 beside = float3(1.05, 0.22, 0.06) * pow(saturate(0.45 - 0.62 * normal.x + 0.1 * normal.y), 1.7) * lerp(0.25, 1.0, smoothstep(6.0, -30.0, world.x)) * corners.directAmbientOcclusion;
                color += albedo * (below + beside) * (_Under * open);
                color += float3(0.9, 0.17, 0.035) * (0.16 * _Under * open * pow(max(1.0 - saturate(dot(smoothNormal, view)), 0.0), 3.5));

                float crack = _Hot > 0.0 ? smoothstep(0.1, 0.0, abs(WoodsNoise(input.rest * _Size * 3.0 + 2.0 * WoodsNoise(input.rest * _Size)) * 2.0 - 1.0)) * (0.6 + 0.4 * sin(_Time.y * 1.7 + world.y * 0.3)) : 0.0;
                color += float3(2.2, 0.5, 0.07) * (crack * _Hot) + input.color.rgb * input.glow * flicker;
                return half4(_Woods > 0.5 ? WithAir(color, input.positionWS) : InHell(color, input.positionWS, _Haze), 1.0);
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
                Varyings at = Vertex(input);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 direction = normalize(_LightPosition - at.positionWS);
                #else
                float3 direction = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(at.positionWS, at.normalWS, direction)));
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
            half4 Fragment(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return half4(NormalizeNormalPerPixel(input.normalWS), 0); }
            ENDHLSL
        }
    }
}
