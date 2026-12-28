// The sea of hell, and the glow on the ground where something is about to fall. Crust that drifts and tears; no light falls on it, it is the light.
Shader "All In/Woods lava"
{
    Properties
    {
        _MainTex("Picture", 2D) = "white" {}
        _Size("Times a metre", Float) = 0.06
        _Flow("Flows", Float) = 0.12
        // A ring on the ground instead of the sea: 0 to 1, how near it is.
        _Mark("Mark", Range(0, 1)) = 0
        [Toggle] _IsMark("Is a mark", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _To("Blend to", Float) = 0
        [Toggle] _Write("Writes depth", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        HLSLINCLUDE
        #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WoodsHell.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float _Size, _Flow, _Mark, _IsMark, _To, _Write;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 rest : TEXCOORD1; };

            Varyings Vertex(float4 position : POSITION)
            {
                Varyings output;
                output.world = TransformObjectToWorld(position.xyz);
                if (_IsMark < 0.5) output.world.y += 0.5 * sin(output.world.x * 0.13 + _Time.y * 0.5) * sin(output.world.z * 0.11 - _Time.y * 0.37);
                output.rest = position.xyz;
                output.positionCS = TransformWorldToHClip(output.world);
                return output;
            }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One [_To]
            ZWrite [_Write]
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.world.xz - float2(2000, 0);
                float2 flow = float2(HellNoise(p * 0.05 + _Time.y * 0.03), HellNoise(p * 0.05 + 40.0 - _Time.y * 0.03)) * 6.0;
                float3 crust = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, (p + flow + _Time.y * _Flow * float2(3.0, 1.3)) * _Size).rgb;
                float3 other = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, (p * 0.37 - flow * 0.6 - _Time.y * _Flow) * _Size + 0.4).rgb;
                float hot = saturate(crust.r * 1.5 - crust.b * 0.8), seam = abs(2.0 * HellClouds((p + flow * 1.4) * 0.11 + _Time.y * 0.01) - 1.0);
                float glow = pow(hot, 2.6) * 1.5 + smoothstep(0.09, 0.0, seam) * 1.4 + 0.35 * pow(saturate(other.r - other.b), 2.0);
                float3 color = crust * 0.09 + lerp(float3(1.5, 0.16, 0.02), float3(3.6, 1.75, 0.42), saturate(glow * 0.55)) * glow;
                if (_IsMark > 0.5)
                {
                    float far = length(input.rest.xz), edge = _Mark;
                    float ring = smoothstep(0.10, 0.0, abs(far - edge)) + 0.35 * smoothstep(edge, 0.0, far) + smoothstep(0.05, 0.0, abs(far - 0.96));
                    return half4((float3(2.6, 0.55, 0.08) * ring + color * 0.5 * smoothstep(edge, edge - 0.3, far)) * step(far, 1.0) * saturate(_Mark * 4.0), 0.0);
                }
                return half4(InHell(color * (1.0 + 0.4 * _WoodsHell.z), input.world, 0.0019), 1.0);
            }
            ENDHLSL
        }

        // The depth is drawn first: without these the sea is not there.
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            Cull Off
            Offset -1, -1
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target { return half4(0, 1, 0, 0); }
            ENDHLSL
        }
    }
}
