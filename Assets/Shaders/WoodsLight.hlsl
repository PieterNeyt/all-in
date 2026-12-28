#ifndef ALLIN_WOODSLIGHT
#define ALLIN_WOODSLIGHT
// Noise, relief and lamps for what only the woods have. After Lighting.hlsl and Doorway.hlsl.

float WoodsHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float WoodsNoise(float3 p)
{
    p += 40.0;
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(WoodsHash(i), WoodsHash(i + float3(1, 0, 0)), f.x), lerp(WoodsHash(i + float3(0, 1, 0)), WoodsHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(WoodsHash(i + float3(0, 0, 1)), WoodsHash(i + float3(1, 0, 1)), f.x), lerp(WoodsHash(i + float3(0, 1, 1)), WoodsHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// 1 while a detail is wide enough on the screen. Pixel: how many of them fit in one.
float WoodsNear(float pixel) { return saturate(1.5 - pixel * 2.0); }

float3 WoodsRelief(float3 normal, float3 position, float height)
{
    float3 dx = ddx(position), dy = ddy(position), a = cross(dy, normal), b = cross(normal, dx);
    float size = dot(dx, a);
    float3 slope = sign(size) * (ddx_fine(height) * a + ddy_fine(height) * b);
    return normalize(max(abs(size), 1e-12) * normal - clamp(slope, -abs(size), abs(size)));
}

// Everything lamps do to it. Through: the colour that comes out when a lamp stands behind it.
float3 WoodsLamps(InputData inputData, SurfaceData surface, float3 smoothNormal, float3 through, AmbientOcclusionFactor corners)
{
    BRDFData brdf = InitializeBRDFData(surface, false, false);
    float3 color = 0.0, view = inputData.viewDirectionWS;
    #if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light light = GetAdditionalLight(lightIndex, inputData, inputData.shadowMask, corners);
        float arrives = ThroughDoorway(light.layerMask, inputData.positionWS, light.direction);
        color += arrives * LightingPhysicallyBased(brdf, light, inputData.normalWS, view);
        float behind = pow(saturate(dot(view, -normalize(light.direction + smoothNormal * 0.4))), 3.0) + 0.25 * saturate(-dot(smoothNormal, light.direction));
        color += through * light.color * (arrives * light.distanceAttenuation * behind);
    LIGHT_LOOP_END
    #endif
    return color;
}
#endif
