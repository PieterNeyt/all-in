Shader "Hidden/Blurred Eye"
{
    HLSLINCLUDE
    #pragma target 3.5
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    TEXTURE2D_X(_SoftTexture);
    TEXTURE2D_X(_HeavyTexture);
    float4 _Lost, _Figure;

    // Parts of the width: blurred until Whole, sharp from Clear. The middle of the screen always stays sharp.
    static const float Whole = 0.35, Clear = 0.475;
    // How far each colour runs into the others, one row for each colour that comes out.
    static const half3x3 Wrong = half3x3(0.74, 0.20, 0.03, 0.12, 0.80, 0.05, 0.05, 0.24, 0.72);

    half4 Small(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float4 d = _BlitTexture_TexelSize.xyxy * float4(-1, -1, 1, 1);
        half3 sum = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + d.xy, 0).rgb;
        sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + d.zy, 0).rgb;
        sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + d.xw, 0).rgb;
        sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + d.zw, 0).rgb;
        // One very bright dot would flicker as a large spot.
        return half4(min(sum * 0.25, 8.0), 1);
    }

    // Seventeen pixels in nine samples, each between two pixels.
    half4 Blur(Varyings input, float2 way)
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        const float off[4] = { 1.4765, 3.4457, 5.4151, 7.3846 };
        const half weight[4] = { 0.1909, 0.1405, 0.0808, 0.0362 };
        way *= _BlitTexture_TexelSize.xy;
        half3 sum = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord, 0).rgb * 0.1032;
        [unroll] for (int i = 0; i < 4; i++)
        {
            sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord + way * off[i], 0).rgb * weight[i];
            sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, input.texcoord - way * off[i], 0).rgb * weight[i];
        }
        return half4(sum, 1);
    }

    half4 SoftAcross(Varyings input) : SV_Target { return Blur(input, float2(1, 0)); }
    half4 SoftUp(Varyings input) : SV_Target { return Blur(input, float2(0, 1)); }
    half4 HeavyAcross(Varyings input) : SV_Target { return Blur(input, float2(2, 0)); }
    half4 HeavyUp(Varyings input) : SV_Target { return Blur(input, float2(0, 2)); }

    // Darker than a light wall, paler than a dark one.
    static const half3 Skin = half3(0.007, 0.0055, 0.004);

    // Somebody a little too tall, without any detail.
    half Somebody(float2 uv)
    {
        float2 p = uv - _Figure.xy;
        p.x *= _ScreenParams.x / _ScreenParams.y;
        p /= max(_Figure.z - _Figure.y, 0.01);
        float shoulders = lerp(0.075, 0.125, smoothstep(0.0, 0.7, p.y)) * smoothstep(0.9, 0.76, p.y);
        half body = smoothstep(0.1, -0.1, abs(p.x) - shoulders) * smoothstep(-0.06, 0.12, p.y) * step(p.y, 0.9);
        half head = smoothstep(1.9, 0.1, length((p - float2(0.012, 0.915)) / float2(0.055, 0.08)));
        return max(body, head) * _Figure.w;
    }

    half4 Together(Varyings input) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
        float2 uv = input.texcoord;
        half3 sharp = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
        float wave = 0.013 * sin(uv.y * 5.0 + _Time.y * 0.43) + 0.007 * sin(uv.y * 11.3 - _Time.y * 0.31);
        half2 side = 1.0 - smoothstep(Whole, Clear, float2(uv.x, 1.0 - uv.x) + wave);
        half lost = max(side.x * _Lost.x, side.y * _Lost.y);
        [branch] if (lost <= 0.0) return half4(sharp, 1);

        half3 soft = SAMPLE_TEXTURE2D_X_LOD(_SoftTexture, sampler_LinearClamp, uv, 0).rgb;
        half3 heavy = SAMPLE_TEXTURE2D_X_LOD(_HeavyTexture, sampler_LinearClamp, uv, 0).rgb;
        half3 blurred = lerp(soft, heavy, saturate(lost * 2.0 - 1.0));
        blurred = lerp(blurred, mul(Wrong, blurred), lost);
        blurred = lerp(blurred, Skin, 0.6 * Somebody(uv) * lost);
        return half4(lerp(sharp, blurred, saturate(lost * 2.0)), 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always ZWrite Off Cull Off
        Pass { Name "Small" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Small
            ENDHLSL }
        Pass { Name "Soft across" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SoftAcross
            ENDHLSL }
        Pass { Name "Soft up" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment SoftUp
            ENDHLSL }
        Pass { Name "Heavy across" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment HeavyAcross
            ENDHLSL }
        Pass { Name "Heavy up" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment HeavyUp
            ENDHLSL }
        Pass { Name "Together" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Together
            ENDHLSL }
    }
}
