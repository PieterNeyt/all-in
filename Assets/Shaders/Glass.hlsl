#ifndef ALLIN_GLASS
#define ALLIN_GLASS

// The moon through the windows of the throne room, worked out and not a lamp: from a place back along the light to the window it came through. Set by ThroneLight, in the space of the room, so it goes along wherever the room stands.
TEXTURE2D(_GlassColors);  // the windows, black where there is lead or wall; alpha is how far the lead is
TEXTURE2D(_GlassDepths);  // how far the light comes behind every place of the windows before something stands in its way
float4 _GlassDepths_TexelSize;
float4x4 _GlassInto;      // from the world to the room
float4 _GlassWay;         // to the moon, and how bright it is
float4 _GlassFace;        // low corner of the windows, and one over their size
float _GlassZ, _GlassRoom; // where the windows are, and the number of the room plus one; 0 is none
#define GLASS_BODIES 5
float4 _GlassBodies[GLASS_BODIES]; // feet and height of everybody who stands in the room

// Away: how far it is to the window along the light.
float3 OnGlass(float3 q)
{
    float away = (_GlassZ - q.z) / _GlassWay.z;
    return float3((q.xy + _GlassWay.xy * away - _GlassFace.xy) * _GlassFace.zw, away);
}

float ArrivesGlass(float2 uv, float away)
{
    float2 at = uv * _GlassDepths_TexelSize.zw - 0.5, part = frac(at);
    float4 far = GATHER_RED_TEXTURE2D(_GlassDepths, sampler_PointClamp, (floor(at) + 1.0) * _GlassDepths_TexelSize.xy);
    float4 lit = step(away, far + 0.07);
    return lerp(lerp(lit.w, lit.z, part.x), lerp(lit.x, lit.y, part.x), part.y);
}

float PastBodies(float3 q)
{
    float past = 1.0;
    for (int i = 0; i < GLASS_BODIES; i++)
    {
        float4 body = _GlassBodies[i];
        float2 way = _GlassWay.xz;
        float along = dot(body.xz - q.xz, way) / dot(way, way);
        float aside = length(q.xz + way * along - body.xz), high = q.y + _GlassWay.y * along - body.y;
        // Whoever stands in the light does not stand in his own way.
        past *= 1.0 - step(0.42, along) * step(-0.1, high) * smoothstep(0.32, 0.17, aside) * smoothstep(body.w + 0.08, body.w - 0.1, high);
    }
    return past;
}
#endif
