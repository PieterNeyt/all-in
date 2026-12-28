#ifndef ALLIN_TRIPFLESH
#define ALLIN_TRIPFLESH

// The room as a throat: how it looks. After Indoors.hlsl, because it reads the same block of noise.
// Below zero, because Giant.hlsl counts on from 14.
#define TRIP_OWN -1   // the pattern of teeth, tongue and slime: wet already, and never stone
#define TRIP_WHOLE -2 // nothing left of what was there, so nobody has to draw it
float4 _ThroatBare[5]; // whoever must stay himself: feet, how high

void DrawStone(inout Look look, int pattern, float3 p, float3 step, float3 normal, float facing, float far, float curve, float3 second, float scale)
{
    [branch] if (pattern >= 0) Draw(look, pattern, p, step, normal, facing, far, curve, second, scale);
}
#define Draw DrawStone

int ThroatPattern(int pattern, float3 world)
{
    [branch] if (_ThroatAxis.w <= 0.0 || pattern == 13 || pattern == TRIP_OWN || unity_RendererUserValue == 0 || IsBesideThroat(world)) return pattern;
    bool isWhole = (_ThroatMouth.w - distance(world, _ThroatMouth.xyz)) * 0.55 > 2.6 && ThroatLeft(ThroatAlong(world)) >= 1.0;
    for (int i = 0; i < 5; i++) isWhole = isWhole && distance(world.xz, _ThroatBare[i].xz) > 0.75;
    return isWhole ? TRIP_WHOLE : pattern;
}

// Without corners between its cells, so that wet light does not show them.
float4 SmoothGrit(float3 q, float3 step)
{
    float3 cell = q * 64.0 - 0.5, part = frac(cell);
    return Grit((floor(cell) + 0.5 + part * part * (3.0 - 2.0 * part)) / 64.0, step);
}

// Changes the surface and gives the light that shines through it.
float3 TripFlesh(inout Look look, int pattern, float3 rest, float3 step1, float3 world, float3 normal, float3 view)
{
    [branch] if (_ThroatAxis.w <= 0.0) return 0.0;
    float facing = saturate(dot(normal, view)), beat = _ThroatTime.y, pixel = max(step1.x, max(step1.y, step1.z)), close = saturate(1.3 - pixel * 130.0);
    // Where the room is pulled together its relief would become needles.
    float3 wx = ddx(world), wy = ddy(world), rx = ddx(rest), ry = ddy(rest);
    float even = saturate(sqrt(dot(cross(wx, wy), cross(wx, wy)) / max(dot(cross(rx, ry), cross(rx, ry)), 1e-20)));
    [branch] if (pattern == TRIP_OWN)
    {
        float4 bump = SmoothGrit(rest * 4.3, step1 * 4.3);
        look.height = close * (0.0025 * (bump.b - 0.5) + 0.003 * bump.r);
        look.gloss = lerp(0.7, 0.86, close);
        look.albedo *= 0.75 + 0.4 * bump.r;
        return look.albedo * float3(0.22, 0.06, 0.05) * (0.25 + 0.2 * beat);
    }
    bool isBeside = IsBesideThroat(world);
    float arm = isBeside ? ThroatArm(world) : 0.0;
    [branch] if (pattern == 13 || unity_RendererUserValue == 0 || arm < 0.0) return 0.0;

    float along = ThroatAlong(world);
    float4 large = Grit(rest * 0.29, step1 * 0.29), middle = SmoothGrit(rest * 0.61 + (large.rgb - 0.5) * 0.16, step1 * 0.61), small = 0.5;
    [branch] if (close > 0.0) small = lerp(0.5, Grit(rest * 2.7, step1 * 2.7), close);
    float front = (_ThroatMouth.w - distance(world, _ThroatMouth.xyz)) * 0.55 + (large.g - 0.5) * 3.2 + (middle.r - 0.5) * 1.1;
    float grown = smoothstep(0.0, 0.35, front) * ThroatLeft(along);
    // Stone again at its door.
    if (isBeside) grown *= smoothstep(0.3, 1.3, _ThroatArm.w - arm);
    for (int i = 0; i < 5; i++)
    {
        float3 to = world - _ThroatBare[i].xyz;
        grown *= max(smoothstep(0.4, 0.75, length(to.xz)), max(step(to.y, 0.06), step(_ThroatBare[i].w, to.y)));
    }
    [branch] if (grown <= 0.0) return 0.0;

    float rib = ThroatRib(along, world.y - _ThroatRoom.y);
    // Folds that run around the throat, and vessels that wander: where slow noise is exactly half.
    float fold = 0.5 + 0.5 * sin(along * 15.0 + (middle.r - 0.5) * 4.0 + (large.r - 0.5) * 7.0);
    float vein = smoothstep(0.11, 0.0, abs(middle.g - 0.48)) * smoothstep(0.35, 0.65, large.b);
    float fat = smoothstep(0.42, 0.7, large.g) * smoothstep(0.3, 0.75, middle.r);
    float raw = saturate(0.05 + 0.7 * rib + 0.6 * (middle.r - 0.5) + 0.25 * fold);
    float3 flesh = lerp(float3(0.045, 0.004, 0.012), float3(0.47, 0.065, 0.11), raw * raw * (3.0 - 2.0 * raw));
    flesh = lerp(flesh, float3(0.62, 0.25, 0.29), smoothstep(0.62, 1.0, rib) * smoothstep(0.3, 0.65, large.r) * 0.65);
    flesh = lerp(flesh, float3(0.56, 0.32, 0.27), fat * 0.4);
    flesh = lerp(flesh, float3(0.1, 0.008, 0.075), vein * 0.6);
    flesh *= 0.72 + 0.5 * small.r;

    // Its edge is a dark wet scab that eats the stone.
    float rim = smoothstep(0.35, 0.0, abs(front - 0.12));
    look.albedo = lerp(look.albedo, lerp(flesh, float3(0.02, 0.0, 0.004), rim * 0.85), grown);
    look.gloss = lerp(look.gloss, lerp(0.58, 0.7 + 0.13 * smoothstep(0.35, 0.65, middle.b), close), grown);
    look.metal *= 1.0 - grown;
    look.height = lerp(look.height, even * even * (0.03 * fold * saturate(1.5 - pixel * 40.0) + 0.05 * middle.r) + even * close * (0.006 * vein + 0.0025 * small.r), grown);
    // As a torch behind your fingers: thin between the ribs and at the edges, and the veins stay dark.
    float thin = (1.0 - rib) * 0.6 + pow(1.0 - facing, 2.0) * 0.7;
    return float3(0.34, 0.03, 0.02) * (grown * (1.0 - rim) * thin * (1.0 - 0.8 * vein) * (0.10 + 0.1 * beat) * (0.5 + large.r));
}
#endif
