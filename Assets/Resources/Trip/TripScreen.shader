// What a trip does to the whole picture. Drawn by TripPass.
Shader "Hidden/All In/Trip screen"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off

        HLSLINCLUDE
        #pragma target 3.5
        #pragma vertex Vert
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D_X(_Before);
        float4 _TripScreen; // trails, split, swirl, width of the picture against its height
        float4 _TripTrail;  // what stays of the last frame, its size, turn and hue
        float _TripClock;

        float2 Turned(float2 p, float angle)
        {
            float s, c;
            sincos(angle, s, c);
            return float2(c * p.x - s * p.y, s * p.x + c * p.y);
        }
        // Past the edge the picture comes back.
        float2 Folded(float2 uv) { return 1.0 - abs(1.0 - abs(uv)); }
        float3 Now(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, Folded(uv), 0).rgb; }
        ENDHLSL

        // Everything seen a moment ago, a little larger, turned and of another colour every time.
        Pass
        {
            Name "Trail"
            HLSLPROGRAM
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = (input.texcoord - 0.5) * float2(_TripScreen.w, 1.0);
                p = Turned(p, _TripTrail.z) * _TripTrail.y;
                p += 0.35 * (1.0 - _TripTrail.y) * sin(p.yx * 9.0 + _TripClock * float2(0.7, 0.9));
                float3 before = SAMPLE_TEXTURE2D_X_LOD(_Before, sampler_LinearClamp, p / float2(_TripScreen.w, 1.0) + 0.5, 0).rgb;
                // Turns the hue and leaves grey grey.
                float s, c;
                sincos(_TripTrail.w, s, c);
                before = before * c + cross(0.57735, before) * s + dot(before, 0.33333) * (1.0 - c);
                float3 now = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, 0).rgb;
                // Clamped each apart: a pixel that is no number would never leave again.
                return half4(lerp(clamp(now, 0.0, 6.0), clamp(before, 0.0, 6.0), _TripTrail.x), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Picture"
            HLSLPROGRAM
            #pragma fragment Fragment
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 wide = float2(_TripScreen.w, 1.0), p = (input.texcoord - 0.5) * wide;
                float far = length(p), swirl = _TripScreen.z;
                // The middle stays: there somebody looks where they walk.
                float outer = smoothstep(0.25, 1.0, far);
                float2 turned = Turned(p, swirl * outer * (0.75 + 0.35 * sin(_TripClock * 0.6 + far * 4.0)));
                float2 uv = turned / wide + 0.5, apart = turned / wide * (_TripScreen.y * 0.024 * smoothstep(0.05, 0.9, far));
                float3 color = float3(Now(uv + apart).r, Now(uv).g, Now(uv - apart).b);

                float folded = smoothstep(0.55, 1.0, swirl) * smoothstep(0.35, 0.9, far) * 0.7;
                [branch] if (folded > 0.0)
                {
                    const float slice = TWO_PI / 7.0;
                    float angle = atan2(turned.y, turned.x) + _TripClock * 0.07;
                    angle = abs(frac(angle / slice) - 0.5) * slice;
                    float2 mirrored = far * 0.8 * float2(cos(angle), sin(angle));
                    color = lerp(color, max(color, Now(mirrored / wide + 0.5)), folded);
                }

                [branch] if (_TripScreen.x > 0.0)
                {
                    float3 before = SAMPLE_TEXTURE2D_X_LOD(_Before, sampler_LinearClamp, Folded(uv), 0).rgb;
                    // Light stays longer than dark, so what is there now is still easy to see.
                    color = lerp(color, max(color, before), _TripScreen.x * 0.9);
                    color = lerp(color, before, _TripScreen.x * 0.3 * saturate(far * far * 1.6));
                }
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
