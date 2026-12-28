#ifndef ALLIN_SCREENMIRROR
#define ALLIN_SCREENMIRROR
// What a flat floor shows, from the picture that is already there: a ray over the screen in steps that grow, and the last one in halves.
float4 Mirror(float3 from, float3 way, float start)
{
    float far = 0.08 + 0.1 * start, last = 0.0;
    for (int i = 0; i < 18; i++)
    {
        float3 at = from + way * far;
        float4 place = TransformWorldToHClip(at);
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
#endif
