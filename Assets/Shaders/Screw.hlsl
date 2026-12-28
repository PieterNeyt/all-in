#ifndef ALLIN_SCREW
#define ALLIN_SCREW

// Turns a corridor around its own length, upright where the eye is. Set by ScrewHall; _ScrewWay.w 0 is straight.
// Only the place on the screen turns: light and shadow stay those of the straight corridor.
float4 _ScrewFrom; // on the axis, where the turning begins; how long it is
float4 _ScrewWay;  // along the axis; radians of the whole turn
float4 _ScrewSide; // across it; so far to both sides everything turns, because other rooms can stand beside it
float _ScrewEye;   // the turn at the eye
float _ScrewAll;   // 1: the eye is in it. Then what lies past its ends turns with the ends, or the rooms behind the doors would not fit them
float _ScrewCalm;  // 1: it only leans over halfway and comes back

static const float ScrewHigh = 2.6;

bool IsInScrew(float3 world)
{
    float3 from = world - _ScrewFrom.xyz;
    float along = dot(from, _ScrewWay.xyz);
    return _ScrewAll > 0.0 && (along <= 0.0 || along >= _ScrewFrom.w) || abs(dot(from, _ScrewSide.xyz)) < _ScrewSide.w && abs(from.y) < ScrewHigh;
}

float ScrewAt(float3 world)
{
    float t = saturate(dot(world - _ScrewFrom.xyz, _ScrewWay.xyz) / _ScrewFrom.w);
    float leans = sin(t * PI);
    return _ScrewWay.w * lerp(smoothstep(0.0, 1.0, t), leans * leans, _ScrewCalm) - _ScrewEye;
}

float3 ScrewAround(float3 v, float angle)
{
    float sine, cosine;
    sincos(angle, sine, cosine);
    return v * cosine + cross(_ScrewWay.xyz, v) * sine + _ScrewWay.xyz * (dot(_ScrewWay.xyz, v) * (1.0 - cosine));
}

// Precise: the pass for depth and the one for colour have to end at exactly the same place, or pieces go black.
precise float3 Screw(float3 world)
{
    [branch] if (_ScrewWay.w == 0.0 || !IsInScrew(world)) return world;
    precise float3 turned = _ScrewFrom.xyz + ScrewAround(world - _ScrewFrom.xyz, ScrewAt(world));
    return turned;
}

float3 ScrewNormal(float3 world, float3 normal)
{
    [branch] if (_ScrewWay.w == 0.0 || !IsInScrew(world)) return normal;
    return ScrewAround(normal, ScrewAt(world));
}

#endif
