#ifndef ALLIN_AIR
#define ALLIN_AIR
#include "Trip.hlsl"
#include "TripFold.hlsl"

// Mist that lies in the valleys and glows towards the sun. Set by the Air component; density 0 means none.
float4 _AirColor, _AirSunColor, _AirSunDirection;
float4 _AirShape; // density, floor, height over which it thins out

float3 AirColor(float3 direction)
{
    float sun = saturate(dot(direction, _AirSunDirection.xyz));
    return lerp(_AirColor.rgb, _AirSunColor.rgb, 0.65 * pow(sun, 5.0) + 0.35 * pow(sun, 40.0));
}

float3 WithAir(float3 color, float3 position)
{
    float3 ray = position - _WorldSpaceCameraPos;
    if (_AirShape.x <= 0.0) return color;
    float distance = length(ray), rise = ray.y / max(_AirShape.z, 1.0);
    float thinning = abs(rise) < 0.001 ? 1.0 : (1.0 - exp(-rise)) / rise;
    float mist = _AirShape.x * exp(-(_WorldSpaceCameraPos.y - _AirShape.y) / max(_AirShape.z, 1.0)) * thinning * distance;
    return lerp(AirColor(ray / max(distance, 0.001)), color, exp(-mist));
}

// Leaves (pattern 2) move with the wind, the higher the more. In a trip everything moves.
float3 Sway(float3 world, float height, float pattern)
{
    if (abs(pattern - 2.0) > 0.5) return TripFold(TripBend(world));
    float2 wave = sin(_Time.y * float2(1.1, 1.7) + world.x * 0.35 + world.z * float2(0.27, 0.9));
    world.xz += (wave.x * 0.05 + wave.y * 0.025) * height * 0.22;
    return TripFold(TripBend(world));
}
#endif
