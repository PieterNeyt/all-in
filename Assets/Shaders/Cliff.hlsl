#ifndef ALLIN_CLIFF
#define ALLIN_CLIFF

// Lets the floor fall away over an edge, all around the eye. Set by CliffHall; _CliffSharp 0 is flat.
// Only the place on the screen bends, as in Screw.hlsl.
float4 _CliffEye;  // on the floor below the eye; metres that stay flat around it
float _CliffSharp; // how sharply it bends, 1 / metres

static const float CliffSteepest = 1.62;

// Away from the eye over the floor, how far, and the angle at which the floor lies there.
void CliffAt(float3 world, out float3 way, out float far, out float angle)
{
    float2 flat = world.xz - _CliffEye.xz;
    far = max(length(flat), 0.0001);
    way = float3(flat.x, 0.0, flat.y) / far;
    angle = min(max(far - _CliffEye.w, 0.0) * _CliffSharp, CliffSteepest);
}

// Precise: see Screw.
precise float3 Cliff(float3 world)
{
    [branch] if (_CliffSharp < 0.0005) return world;
    float3 way;
    float far, angle, sine, cosine;
    CliffAt(world, way, far, angle);
    sincos(angle, sine, cosine);
    float rest = max(far - _CliffEye.w, 0.0) - angle / _CliffSharp, high = world.y - _CliffEye.y;
    float along = min(far, _CliffEye.w) + sine / _CliffSharp + high * sine + rest * cosine, up = (cosine - 1.0) / _CliffSharp + high * cosine - rest * sine;
    precise float3 bent = world + way * (along - far) + float3(0.0, up - high, 0.0);
    return bent;
}

float3 CliffNormal(float3 world, float3 normal)
{
    [branch] if (_CliffSharp < 0.0005) return normal;
    float3 way;
    float far, angle, sine, cosine;
    CliffAt(world, way, far, angle);
    sincos(angle, sine, cosine);
    float along = dot(normal, way);
    return normal + way * (along * cosine + normal.y * sine - along) + float3(0.0, normal.y * cosine - along * sine - normal.y, 0.0);
}

#endif
