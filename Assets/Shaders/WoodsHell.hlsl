#ifndef ALLIN_WOODSHELL
#define ALLIN_WOODSHELL
// Hell beside the woods: what burns behind everything, and the haze in between. Set by WoodsHell.cs. After Core.hlsl.
float4 _WoodsHell; // how far it is open, 0 before anybody saw it; how far it melts; how loud the one behind the sea is now; 1 inside the woods

float HellHash(float2 p)
{
    float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    a += dot(a, a.yzx + 33.33);
    return frac((a.x + a.y) * a.z);
}

float HellNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(HellHash(i), HellHash(i + float2(1, 0)), f.x), lerp(HellHash(i + float2(0, 1)), HellHash(i + float2(1, 1)), f.x), f.y);
}

float HellClouds(float2 p) { return 0.5 * HellNoise(p) + 0.27 * HellNoise(p * 2.13 + 7.0) + 0.15 * HellNoise(p * 4.7 + 3.0) + 0.08 * HellNoise(p * 9.9); }

// 1 towards the sea and the one who sits behind it.
float HellSide(float3 direction) { return smoothstep(-0.55, 0.75, dot(normalize(direction.xz + 1e-4), normalize(float2(-1.0, -0.12)))); }

// The fire on the horizon, by how high one looks as a tangent.
float3 HellFire(float up, float side)
{
    float low = exp(-max(up, 0.0) * lerp(7.0, 2.3, side)), hot = exp(-max(up, 0.0) * lerp(16.0, 6.5, side));
    return (float3(0.62, 0.075, 0.016) * low + float3(1.5, 0.62, 0.13) * hot * hot) * lerp(0.35, 1.0, side) * (1.0 + 0.35 * _WoodsHell.z);
}

// What far things fade into.
float3 HellHaze(float3 direction)
{
    float up = direction.y / max(length(direction.xz), 0.001);
    return HellFire(max(up, 0.03), HellSide(direction)) * 0.55;
}

float3 InHell(float3 color, float3 world, float thick)
{
    float3 ray = world - _WorldSpaceCameraPos;
    float far = length(ray);
    return lerp(HellHaze(ray / max(far, 0.001)), color, exp(-far * thick));
}

// What is left of a town: 1 where a wall stands before the fire. Light: a window that burns.
float HellTown(float around, float up, float high, float seed, out float light)
{
    float cell = floor(around), own = HellHash(float2(cell, seed)), inside = frac(around);
    float tall = high * (0.25 + 0.75 * own * own), broken = 0.35 * tall * HellNoise(float2(around * 7.0, seed)) + 0.2 * tall * step(0.62, HellHash(float2(floor(around * 5.0), seed + 1.0)));
    float spire = own > 0.72 ? high * 1.5 * saturate(1.0 - abs(inside - 0.5) * 9.0) : 0.0;
    float wall = step(up, max(tall - broken, spire)) * step(0.04, inside);
    float2 pane = float2(around * 9.0, up / high * 14.0);
    light = wall * step(0.86, HellHash(floor(pane) + seed)) * step(0.3, frac(pane.x)) * step(0.35, frac(pane.y));
    return wall;
}

// The sky hangs open, and it runs down.
float3 HellSky(float3 direction, float3 night)
{
    float side = HellSide(direction), open = _WoodsHell.x, melt = _WoodsHell.y, time = _Time.y;
    float up = direction.y / max(length(direction.xz), 0.001), around = atan2(direction.x, direction.z);
    float3 fire = HellFire(up, side);

    // Black cloud, with light behind it that comes through where it tears.
    float2 plane = direction.xz / (max(direction.y, 0.0) + 0.22);
    float2 crawl = float2(time * 0.012, time * 0.007);
    float cloud = HellClouds(plane * 0.9 + crawl + 1.6 * HellClouds(plane * 0.45 - crawl)), tear = smoothstep(0.50, 0.36, cloud) * smoothstep(0.10, 0.5, up);
    float rim = smoothstep(0.62, 0.47, cloud);
    float3 deck = float3(0.022, 0.009, 0.009) + float3(0.34, 0.045, 0.012) * rim * lerp(0.4, 1.0, side) + float3(2.6, 1.15, 0.3) * tear * tear * lerp(0.25, 1.0, side);
    float3 sky = lerp(fire + 0.4 * deck, deck, smoothstep(0.16, 0.55, up + 0.1 * (cloud - 0.5)));

    // It drips off like wax: strands that hang from above, thick at the top, a drop at the end of each. They get longer while the world ends.
    float wander = around * 26.0 + 0.7 * HellNoise(float2(around * 9.0, up * 2.0 - time * 0.02));
    for (int k = 0; k < 2; k++)
    {
        float s = wander * (k == 0 ? 1.0 : 2.3) + k * 17.0, cell = floor(s), own = HellHash(float2(cell, 5.0 + k)), middle = abs(frac(s) - 0.5) * 2.0;
        float slow = frac(own * 7.0 + time * (0.012 + 0.03 * own + 0.05 * melt)), ends = lerp(0.62, 0.30 - 0.34 * melt, own * own + 0.25 * slow) * (k == 0 ? 1.0 : 1.18);
        float above = up - ends, width = 0.30 + 0.55 * smoothstep(0.0, 0.42, above) + 0.22 * exp(-above * above * 900.0);
        float strand = step(0.0, above) * smoothstep(width, width - 0.25, middle) * step(0.35 - 0.3 * melt, own);
        float drop = smoothstep(1.0, 0.2, length(float2(middle * 0.9, above * 34.0)));
        float runs = HellNoise(float2(s * 3.0, up * 7.0 + time * (0.35 + 0.5 * own)));
        float3 wax = lerp(float3(0.03, 0.008, 0.007), float3(0.85, 0.16, 0.03), pow(runs, 3.0) * lerp(0.35, 1.0, side)) + float3(1.7, 0.6, 0.12) * pow(saturate(1.0 - abs(middle - width + 0.12) * 6.0), 3.0) * lerp(0.15, 0.9, side) * exp(-max(above, 0.0) * 5.0);
        sky = lerp(sky, wax, max(strand, drop * step(0.35, own)) * lerp(0.8, 1.0, side));
    }

    // Two rows of ruins, the nearest is black.
    float light, far = HellTown(around * 17.0 + 60.0, up, 0.055, 2.0, light);
    sky = lerp(sky, fire * 0.42 + float3(1.2, 0.35, 0.05) * light, far * side);
    float near = HellTown(around * 9.0 + 20.0, up, 0.075, 4.0, light);
    sky = lerp(sky, fire * 0.12 + float3(1.6, 0.45, 0.06) * light, near * side);
    return lerp(night, sky, open * lerp(0.55, 1.0, side));
}

// The same picture on a thing without corners that show: from three sides, by where it is.
float3 HellSkin(TEXTURE2D_PARAM(picture, looks), float3 p, float3 normal)
{
    float3 weight = pow(abs(normal), 5.0);
    weight /= weight.x + weight.y + weight.z;
    return SAMPLE_TEXTURE2D(picture, looks, p.zy).rgb * weight.x + SAMPLE_TEXTURE2D(picture, looks, p.xz).rgb * weight.y + SAMPLE_TEXTURE2D(picture, looks, p.xy).rgb * weight.z;
}
#endif
