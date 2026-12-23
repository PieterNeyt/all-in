// Evening sky that starts in the colour of the mist, so hills melt into it.
Shader "All In/Sky"
{
    Properties
    {
        [HDR] _Zenith ("Zenith", Color) = (0.05, 0.1, 0.2, 1)
        [HDR] _CloudLight ("Cloud light", Color) = (1, 0.6, 0.4, 1)
        _CloudDark ("Cloud dark", Color) = (0.2, 0.2, 0.3, 1)
        _Clouds ("Clouds", Range(0, 1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith, _CloudLight, _CloudDark;
                float _Clouds;
            CBUFFER_END

            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vertex(float4 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.direction = position.xyz;
                return output;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1.0), f.x), f.y);
            }
            float Cloud(float2 p)
            {
                float sum = 0.0, size = 0.5;
                for (int i = 0; i < 4; i++) { sum += Noise(p) * size; p = p * 2.1 + 7.3; size *= 0.5; }
                return sum;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = saturate(direction.y), sun = saturate(dot(direction, _AirSunDirection.xyz));
                float3 color = lerp(AirColor(direction), _Zenith.rgb, 1.0 - exp(-height * 3.2));
                color += _AirSunColor.rgb * (smoothstep(0.9993, 0.9996, sun) * 6.0 + pow(sun, 300.0) * 1.2);

                // Long banks that come towards you overhead.
                float2 plane = direction.xz / (height + 0.12);
                float2 drift = float2(_Time.y * 0.004, 0.0);
                float cloud = Cloud(plane * float2(0.9, 1.7) + drift), lit = Cloud(plane * float2(0.9, 1.7) + drift + _AirSunDirection.xz * 0.16);
                float cover = smoothstep(0.62 - _Clouds * 0.3, 0.82 - _Clouds * 0.3, cloud) * smoothstep(0.02, 0.16, direction.y);
                float3 cloudColor = lerp(_CloudDark.rgb, _CloudLight.rgb, saturate((cloud - lit) * 3.5 + 0.25 + 0.5 * pow(sun, 3.0)));
                return half4(lerp(color, cloudColor, cover * 0.85), 1.0);
            }
            ENDHLSL
        }
    }
}
