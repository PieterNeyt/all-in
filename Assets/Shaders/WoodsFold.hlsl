#ifndef ALLIN_WOODSFOLD
#define ALLIN_WOODSFOLD
// In the chase the woods fold shut behind you like paper: a crease every few metres, and what lies past it is lifted with it, until it hangs upside down above your head.
// After TripFold.hlsl, which turns the normals and the light along (tripFolded, _FoldLine). WoodsFold.cs does the same sums for what is not a corner of a mesh.
float4 _WoodsFold;  // where it is folding now, along the way; how far one crease turns; metres between two creases; metres that a crease takes
float4 _WoodsPaper; // where the woods begin on the way, height of their floor, how flat a tree is pressed, 1 while they fold

#define WOODS_CREASES 4

precise float3 WoodsFold(float3 world)
{
    precise float3 bent = world;
    [branch] if (_WoodsPaper.w > 0.0)
    {
        float2 way = _FoldLine.xy;
        float z = dot(world.xz, way) - _WoodsPaper.x, up = world.y - _WoodsPaper.y, crease = ceil(_WoodsFold.x / _WoodsFold.z) * _WoodsFold.z, left = z - crease;
        if (left > 0.0)
        {
            float first = smoothstep(0.0, _WoodsFold.w, crease - _WoodsFold.x), turn = 0.0;
            float2 at = float2(crease, 0.0), along = float2(1.0, 0.0);
            for (int k = 0; k < WOODS_CREASES; k++)
            {
                if (left <= 0.0) break;
                turn += _WoodsFold.y * (k == 0 ? first : 1.0);
                sincos(turn, along.y, along.x);
                // The last strip slides in under the one before it.
                float strip = _WoodsFold.z * (k == WOODS_CREASES - 1 ? 1.0 - first : 1.0);
                at += along * min(left, strip);
                left -= strip;
            }
            // Pressed flat towards its end, and past that there is nothing any more.
            up *= saturate((crease + _WoodsFold.z * (WOODS_CREASES - first) - z) / max(_WoodsFold.z * min(first, 1.0 - first), 1e-3)) * lerp(1.0, _WoodsPaper.z, saturate(turn / max(_WoodsFold.y, 1e-3)));
            at += float2(-along.y, along.x) * up;
            tripFolded.xyz = float3(at - float2(z, world.y - _WoodsPaper.y), turn);
            bent.xz += way * tripFolded.x;
            bent.y += tripFolded.y;
        }
    }
    return bent;
}

// One line for every pass: whatever sways is folded as well.
float3 SwayInWoods(float3 world, float height, float pattern) { return WoodsFold(SwayInThroat(world, height, pattern)); }
#undef Sway
#define Sway SwayInWoods
#endif
