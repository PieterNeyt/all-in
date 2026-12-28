#ifndef ALLIN_SOULNOISE
#define ALLIN_SOULNOISE
float SoulHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

// Soft noise from 0 to 1, two layers.
float SoulNoise(float3 p)
{
    float sum = 0.0, much = 0.66;
    [unroll] for (int i = 0; i < 2; i++)
    {
        float3 c = floor(p), f = frac(p);
        f = f * f * (3.0 - 2.0 * f);
        float4 low = float4(SoulHash(c), SoulHash(c + float3(1, 0, 0)), SoulHash(c + float3(0, 1, 0)), SoulHash(c + float3(1, 1, 0)));
        float4 top = float4(SoulHash(c + float3(0, 0, 1)), SoulHash(c + float3(1, 0, 1)), SoulHash(c + float3(0, 1, 1)), SoulHash(c + float3(1, 1, 1)));
        float4 mid = lerp(low, top, f.z);
        float2 row = lerp(mid.xz, mid.yw, f.x);
        sum += lerp(row.x, row.y, f.y) * much;
        p = p * 2.03 + 19.7;
        much = 0.34;
    }
    return sum;
}
#endif
