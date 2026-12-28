#ifndef ALLIN_GLASSLIGHT
#define ALLIN_GLASSLIGHT
#include "Glass.hlsl"

// Coloured patches in the shape of the windows, on everything in the throne room.
float3 FromGlass(BRDFData brdf, InputData data)
{
    uint room = unity_RendererUserValue;
    float3 sum = 0.0;
    [branch] if (_GlassRoom > 0.5 && (room == 0 || room == (uint)_GlassRoom))
    {
        float3 way = mul(_GlassWay.xyz, (float3x3)_GlassInto), q = mul(_GlassInto, float4(data.positionWS, 1.0)).xyz, at = OnGlass(q);
        [branch] if (at.z > 0.0 && all(abs(at.xy - 0.5) < 0.5) && dot(data.normalWS, way) > 0.0)
        {
            // The moon is not a point: the further from the window, the softer.
            float3 color = SAMPLE_TEXTURE2D_LOD(_GlassColors, sampler_TrilinearClamp, at.xy, 0.5 + 0.13 * at.z).rgb;
            [branch] if (Max3(color.r, color.g, color.b) > 0.002)
            {
                Light light = (Light)0;
                light.direction = way;
                light.color = color * _GlassWay.w;
                light.distanceAttenuation = 1.0;
                light.shadowAttenuation = ArrivesGlass(at.xy, at.z) * PastBodies(q);
                sum = LightingPhysicallyBased(brdf, light, data.normalWS, data.viewDirectionWS, true, false);
            }
        }
    }
    return sum;
}
#endif
