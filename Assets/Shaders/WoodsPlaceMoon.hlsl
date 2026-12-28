#ifndef ALLIN_WOODSPLACE_MOON
#define ALLIN_WOODSPLACE_MOON

// The sky of the woods as light from a direction, for the sky itself and for what mirrors it. Set by WoodsPlaceSky. Needs Air.hlsl.
#include "WoodsHell.hlsl"
float4 _WoodsMoon;      // towards it; tangent of half its size
float4 _WoodsMoonEye;   // where it looks, in its own half size; how far it is open; how wide the pupil is
float4 _WoodsMoonLight; // colour of its glow; how sore it is

float MoonHash(float2 p)
{
    float3 a = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    a += dot(a, a.yzx + 33.33);
    return frac((a.x + a.y) * a.z);
}

float MoonNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(MoonHash(i), MoonHash(i + float2(1, 0)), f.x), lerp(MoonHash(i + float2(0, 1)), MoonHash(i + float2(1, 1)), f.x), f.y);
}

// Noise around a circle, without a seam where the angle begins again. Often: how many there are around it.
float MoonAround(float2 way, float often, float away)
{
    return MoonNoise(way * often + float2(away, 0.7 * away) + 50.0);
}

// Bare stems on the horizon: 1 where one stands. At: around in stems, and how high as a tangent.
float MoonStems(float2 at, float high)
{
    float cell = floor(at.x), all = 0.0;
    for (int i = -1; i <= 1; i++)
    {
        float own = cell + i, h = MoonHash(float2(own, 7.0)), tall = high * (0.55 + 0.6 * h), up = saturate(at.y / tall);
        float middle = own + 0.5 + 0.5 * (MoonHash(float2(own, 3.0)) - 0.5) + (h - 0.5) * 1.3 * up * up + 0.07 * sin(up * 9.0 + h * 30.0);
        float wide = lerp(0.17, 0.03, up) * (0.6 + 0.8 * MoonHash(float2(own, 11.0)));
        // One arm each, up and out.
        float from = 0.45 + 0.3 * h, side = h > 0.5 ? 1.0 : -1.0, along = (at.x - middle) * side;
        float arm = smoothstep(0.035, 0.0, abs(up - from - 0.35 * along) - 0.012) * step(0.0, along) * step(along, 0.75);
        all = max(all, max(smoothstep(wide, wide * 0.6, abs(at.x - middle)), arm) * step(at.y, tall));
    }
    return all;
}

// An eye that lies behind the night. Behind: what there is without it.
float3 MoonOver(float3 behind, float3 direction)
{
    float ahead = dot(direction, _WoodsMoon.xyz);
    if (ahead <= 0.05) return behind;
    float3 right = normalize(cross(float3(0, 1, 0), _WoodsMoon.xyz)), above = cross(_WoodsMoon.xyz, right);
    float2 p = float2(dot(direction, right), dot(direction, above)) / (ahead * _WoodsMoon.w);
    float far = length(p), open = _WoodsMoonEye.z, sore = _WoodsMoonLight.w;
    float3 light = _WoodsMoonLight.rgb;

    // Its light in the mist around it.
    behind += light * (0.32 * exp(-max(far - 1.0, 0.0) * 2.2) + 0.12 * exp(-max(far - 1.0, 0.0) * 0.6)) * open;
    if (far >= 1.02) return behind;
    // The lids are night as well: thick skin, and light in the slit between them.
    float upper = lerp(-0.12, 1.12, open) * (1.0 - 0.32 * p.x * p.x) - 0.10 * p.x, lower = lerp(-0.16, -1.12, open) * (1.0 - 0.32 * p.x * p.x);
    float folds = MoonNoise(float2(p.x * 2.3, (p.y - upper) * 7.0));
    float inside = smoothstep(0.0, 0.035, p.y - lower) * smoothstep(0.0, 0.035, upper - p.y) * smoothstep(1.0, 0.985, far);
    float3 lid = light * (0.035 + 0.10 * folds) * (0.4 + 0.6 * open) + light * 0.45 * exp(-min(abs(p.y - upper), abs(p.y - lower)) * 16.0) * saturate(1.3 - far) * saturate(open * 6.0);
    behind = lerp(behind, lid, (1.0 - inside) * smoothstep(1.02, 0.94, far));
    if (inside <= 0.0) return behind;

    float3 ball = float3(p, sqrt(saturate(1.0 - far * far)));
    float3 looks = normalize(float3(_WoodsMoonEye.xy, 1.0));
    float away = acos(clamp(dot(ball, looks), -1.0, 1.0));
    float2 around = ball.xy - looks.xy * dot(ball, looks), way = around / max(length(around), 1e-4);
    float pupil = _WoodsMoonEye.w, iris = 0.56;

    // Hot in the middle and red at the rim, as a moon that is too low.
    float3 white = lerp(float3(2.0, 0.44, 0.17), float3(0.62, 0.055, 0.035), smoothstep(0.1, 1.0, far));
    white *= 0.82 + 0.36 * MoonNoise(p * 3.1 + 4.0);
    // Vessels that crawl in from the rim, and further when it is sore.
    float vein = 1.0 - abs(2.0 * MoonAround(way, 3.0, away * 1.7) - 1.0), thin = 1.0 - abs(2.0 * MoonAround(way, 7.0, away * 4.0 + 9.0) - 1.0);
    white *= 1.0 - (0.55 + 0.4 * sore) * smoothstep(0.80, 0.98, max(vein, thin * 0.96)) * smoothstep(iris + 0.02, 1.25 - 0.45 * sore, away);
    float fibre = MoonAround(way, 9.0, away * 3.0) * 0.6 + MoonAround(way, 23.0, away * 5.0) * 0.4;
    float3 ring = lerp(float3(1.35, 0.30, 0.07), float3(0.30, 0.022, 0.012), smoothstep(pupil, iris, away)) * (0.45 + 0.95 * fibre);
    ring *= 1.0 - 0.8 * smoothstep(iris - 0.10, iris, away);
    float3 eye = lerp(ring, white, smoothstep(iris - 0.02, iris + 0.05, away));
    eye *= smoothstep(pupil - 0.012, pupil + 0.03 + 0.02 * fibre, away);
    // Wet, dark below the upper lid, and never brighter than how far it is awake.
    eye += float3(0.8, 0.34, 0.2) * smoothstep(0.12, 0.0, length(p - float2(-0.27, 0.36)));
    eye *= lerp(0.35, 1.0, smoothstep(0.0, 0.35, upper - p.y)) * lerp(0.35, 1.0, open);
    return lerp(behind, eye, inside);
}

float3 MoonSky(float3 direction)
{
    float3 sky = AirColor(direction) * exp(-max(direction.y, 0.0) * 1.2);
    sky = HellSky(direction, sky);
    sky = MoonOver(sky, direction);
    // Three rows of trees, each a little darker and larger than the one behind it. Not where the world ends.
    float2 at = float2(atan2(direction.x, direction.z), direction.y / max(length(direction.xz), 0.001));
    float stands = 1.0 - _WoodsHell.x * smoothstep(0.1, 0.4, HellSide(direction));
    float3 mist = lerp(AirColor(normalize(float3(direction.x, 0.02, direction.z))), HellHaze(direction), 0.35 * _WoodsHell.x);
    sky = lerp(sky, mist * 0.86, stands * MoonStems(float2(at.x * 31.0 + 200.0, at.y), 0.15));
    sky = lerp(sky, mist * 0.70, stands * MoonStems(float2(at.x * 21.0 + 240.0, at.y), 0.21));
    sky = lerp(sky, mist * 0.52, stands * MoonStems(float2(at.x * 13.0 + 290.0, at.y), 0.27));
    return lerp(lerp(HellHaze(direction), mist, stands), sky, smoothstep(-0.02, 0.07, at.y + 0.05 * (1.0 - stands)));
}

#endif
