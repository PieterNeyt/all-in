#ifndef ALLIN_TRIPWORLD
#define ALLIN_TRIPWORLD

// The room as a throat: how it bends. Set by ThroatAct; _ThroatAxis.w is 0 when there is none, and then nothing here is worked out.
float4 _ThroatAxis;  // the way it looks into the throat, 1 while it is one
float4 _ThroatRoom;  // middle of the room, half its height
float4 _ThroatSize;  // half its width, how round it is, how far the ribs stand out, how tight the wave is
float4 _ThroatEye;   // whoever looks, metres along the axis where the wave is
float4 _ThroatMouth; // where the flesh begins to grow, how far it has come
float4 _ThroatTime;  // seconds, heartbeat, 1 when what the wave has passed is stone again, 1 when it is a corridor: then nothing beside it

float ThroatAlong(float3 world) { return dot(world - _ThroatRoom.xyz, _ThroatAxis.xyz); }

// 1 where the wave has not yet passed for the last time.
float ThroatLeft(float along) { return 1.0 - _ThroatTime.z * smoothstep(-0.3, 0.5, along - _ThroatEye.w); }

float4 _ThroatArm;   // of a corridor: the side of its second throat, from where to where along the axis, how far its door is

bool IsBesideThroat(float3 world) { return _ThroatTime.w > 0.0 && abs(dot(world - _ThroatRoom.xyz, float3(-_ThroatAxis.z, 0.0, _ThroatAxis.x))) > _ThroatSize.x + 0.3; }

// How far into the second throat, below 0 outside it.
float ThroatArm(float3 world)
{
    float along = ThroatAlong(world);
    return along > _ThroatArm.y && along < _ThroatArm.z ? _ThroatArm.x * dot(world - _ThroatRoom.xyz, float3(-_ThroatAxis.z, 0.0, _ThroatAxis.x)) : -1.0;
}

// From 0 between two ribs to 1 on one.
float ThroatRib(float along, float high)
{
    float ring = 0.5 + 0.5 * cos((along + 0.22 * sin(high * 1.4 + along * 0.6)) * 5.2);
    return ring * ring * (3.0 - 2.0 * ring);
}

// Never closer to the eye than about a metre, however tight it gets: 0.1 x far + 0.9.
precise float3 TripSwallow(float3 world)
{
    precise float3 bent = world;
    [branch] if (_ThroatAxis.w > 0.0 && !IsBesideThroat(world))
    {
        float3 axis = _ThroatAxis.xyz, side = float3(-axis.z, 0.0, axis.x), from = world - _ThroatRoom.xyz, eye = _ThroatEye.xyz - _ThroatRoom.xyz;
        float along = dot(from, axis);
        float2 q = float2(dot(from, side), from.y), size = float2(_ThroatSize.x, _ThroatRoom.w), middle = float2(dot(eye, side), eye.y);
        float grown = saturate((_ThroatMouth.w - distance(world, _ThroatMouth.xyz)) * 0.4) * ThroatLeft(along);
        float2 u = abs(q / size);
        float edge = max(u.x, u.y), low = q.y < 0.0 ? 0.35 : 1.0;
        // Corners come in until the room is a tube, then ribs.
        float2 move = q * (edge / max(length(u), 1e-3) - 1.0) * (_ThroatSize.y * grown * smoothstep(0.3, 0.9, edge));
        float lung = 1.0 + 0.25 * sin(_ThroatTime.x * 1.9 - along * 0.7);
        move -= normalize(q + 1e-4) * float2(1.0, low) * (_ThroatSize.z * grown * smoothstep(0.55, 0.95, edge) * lung * (0.35 + ThroatRib(along, from.y)));
        float2 r = q + move - middle;
        float there = (along - _ThroatEye.w) / 1.7;
        move -= r * float2(1.0, r.y < 0.0 ? 0.42 : 1.0) * (_ThroatSize.w * exp(-there * there));
        float most = 0.9 * max(0.0, distance(world, _ThroatEye.xyz) - 1.0);
        move *= min(1.0, most / max(length(move), 1e-4));
        bent += side * move.x;
        bent.y += move.y;
    }
    return bent;
}

float3 TripSwallowed(float3 world, float3 normal)
{
    // Models may have a corner without a normal, in the middle of a cap: one that is not a number would blacken all of it.
    [branch] if (_ThroatAxis.w <= 0.0 || dot(normal, normal) < 0.01) return normal;
    float3 a = normalize(cross(normal, abs(normal.y) > 0.7 ? float3(1, 0, 0) : float3(0, 1, 0))), b = cross(normal, a), here = TripSwallow(world);
    return normalize(cross(TripSwallow(world + a * 0.07) - here, TripSwallow(world + b * 0.07) - here));
}

// One line for every pass: whatever sways is swallowed as well.
float3 SwayInThroat(float3 world, float height, float pattern) { return TripSwallow(Sway(world, height, pattern)); }
#define Sway SwayInThroat
#endif
