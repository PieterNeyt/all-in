#ifndef ALLIN_INDOORS
#define ALLIN_INDOORS

// How every surface inside looks. All detail comes from one small block of noise (Grit, made by GritCells): red soft spots, green stains, blue grain, alpha a net of cracks.
// Far away a smaller size of it is read, so nothing shimmers. What only shows from nearby is only read nearby.
TEXTURE3D(_Grit);
SAMPLER(sampler_Grit);
float _Plain; // 0: fine detail as far as Reach. 1: none. Low and Medium have a part of it.

#define REACH 5.5
// Metres in one pixel. From SMALL on the pattern goes, at SMALLEST it is gone and not worked out any more: about 8 and 13 m away on 1080 lines.
#define SMALL 0.01
#define SMALLEST 0.016
#define DAMP float3(0.62, 0.66, 0.68)
#define SALT float3(0.3, 0.3, 0.27)
#define DIRT float3(0.055, 0.047, 0.036)
#define SOOT float3(0.02, 0.018, 0.02)

// One place on a surface, in metres in the model itself. Step is how much of it fits in one pixel.
struct Place
{
    float3 p, step, normal;
    float near, edge; // 1 nearby; 1 on a sharp corner
    float soft;       // about how much a stain changes in one pixel, so that no edge is sharper than that
};

float4 Grit(float3 q, float3 step) { return SAMPLE_TEXTURE3D_LOD(_Grit, sampler_Grit, q, log2(max(step.x, max(step.y, step.z)) * 56.0 + 1e-4)); }

// The same surface turned flat: x along it, y up it. Walls look one of eight ways.
void Lay(float3 normal, out float3 across, out float3 up, out float side)
{
    float2 n = normal.xz, size = abs(n), way = (size > 0.4142 * max(size.x, size.y)) ? sign(n) : 0.0;
    side = way.x * 2.0 + way.y * 5.0;
    if (way.x * way.y != 0.0) way *= 0.70711;
    bool isFlat = abs(normal.y) > 0.85;
    across = isFlat ? float3(1, 0, 0) : float3(way.y, 0, -way.x);
    up = isFlat ? float3(0, 0, 1) : float3(0, 1, 0);
}

// Rain and old smoke: streaks that run down, dark while they are wet, with a white edge of salt where they dried. Soot under the ceiling, dirt at the floor.
void Weep(inout Look look, Place at, float4 stains, float wetter)
{
    const float3 run = float3(0.16, 0.03, 0.16);
    float4 streak = Grit(at.p * run + 0.37, at.step * run);
    float wet = streak.g + 0.35 * (stains.g - 0.5) + 0.14 * saturate(1.0 - at.p.y * 0.6) + wetter;
    float damp = smoothstep(0.6, 0.72, wet), salt = smoothstep(0.52, 0.59, wet) * smoothstep(0.66, 0.6, wet) * smoothstep(0.3, 0.6, stains.b);
    look.albedo *= lerp(1.0, DAMP, damp);
    look.albedo = lerp(look.albedo, SALT, 0.4 * salt);
    look.gloss = lerp(look.gloss, 0.5, damp * damp * smoothstep(0.7, 0.8, wet));
    look.albedo = lerp(look.albedo, SOOT, 0.7 * saturate(at.p.y * 0.3 - 0.75) * saturate(0.3 + streak.g));
    look.albedo = lerp(look.albedo, DIRT, 0.55 * smoothstep(0.55, 0.0, at.p.y - 0.35 * stains.g) * step(-0.05, at.p.y));
}

// What is wrong when somebody looks longer. Once in a while a stain with nearly a face, or four scratches higher than anybody reaches.
void Wrong(inout Look look, float2 q, float side, float4 stains)
{
    float cell = floor(q.x / 2.3), own = Hash(float3(cell, side, 6.0));
    [branch] if (abs(own - 0.5) > 0.47)
    {
        float x = q.x - (cell + 0.35 + 0.3 * frac(own * 91.0)) * 2.3, fades = smoothstep(0.25, 0.6, stains.b + 0.35 * stains.r);
        if (own > 0.5)
        {
            float2 f = float2(x, q.y - 1.35 - 0.5 * frac(own * 57.0)) + (stains.rg - 0.5) * 0.09;
            float eyes = min(length(float2(abs(f.x + 0.004) - 0.05, f.y - 0.045) * float2(1.0, 0.8)) - 0.019, length(float2(f.x * 0.8, max(abs(f.y + 0.085) - 0.035, 0.0))) - 0.021);
            float head = length(f * float2(1.45, 1.0)) - 0.17;
            look.albedo *= 1.0 - fades * (0.62 * smoothstep(0.016, -0.012, eyes) + 0.24 * smoothstep(0.05, -0.05, head));
        }
        else
        {
            float2 f = float2(x, q.y - 2.95 - 0.3 * frac(own * 57.0));
            f.x += 0.5 * f.y * f.y + 0.12 * f.y;
            float place = f.x / 0.034, which = round(place), size = 0.24 + 0.07 * sin(which * 2.4 + own * 90.0);
            float deep = (abs(which - 0.5) < 2.0 ? 1.0 : 0.0) * smoothstep(0.17, 0.05, abs(place - which)) * smoothstep(size, size * 0.6, abs(f.y + 0.03 * which));
            look.albedo = lerp(look.albedo, look.albedo * 0.3, deep * (0.6 + 0.4 * fades));
            look.height -= 0.003 * deep;
        }
    }
}

// Walls that are drawn, not built: courses, joints and stones, each its own. The same sums as in Hall.Masonry.
void Masonry(inout Look look, Place at, float3 mortar, float scale)
{
    float3 across, up;
    float side;
    Lay(at.normal, across, up, side);
    float2 size = scale * float2(1.0, 2.0), laid = float2(dot(at.p, across), dot(at.p, up)), q = laid * size;
    float2 pixel = float2(dot(at.step, abs(across)), dot(at.step, up)) * size;
    float seen = saturate(1.6 - 2.5 * max(pixel.x, pixel.y));
    float4 stains = Grit(at.p * 0.43, at.step * 0.43);

    float row = floor(q.y);
    row += q.y < Course(row) ? -1.0 : q.y >= Course(row + 1.0) ? 1.0 : 0.0;
    q.x += 0.5 * fmod(abs(row), 2.0) + 0.3 * Hash(float3(row, 2.0, 7.0));
    float column = floor(q.x);
    column += q.x < Start(column, row) ? -1.0 : q.x >= Start(column + 1.0, row) ? 1.0 : 0.0;
    float2 low = float2(Start(column, row), Course(row)), high = float2(Start(column + 1.0, row), Course(row + 1.0));
    float2 f = (q - low) / (high - low), a = (q - low) * float2(1.0, 0.5), b = (high - q) * float2(1.0, 0.5);
    float own = Hash(float3(column, row, 5.0)), old = smoothstep(0.4, 0.62, stains.g + 0.3 * (own - 0.5));

    // Where the chisel went: slanting grooves, every stone from its own side.
    float4 tool = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0)
    {
        float2 way = own > 0.5 ? float2(0.77, 0.64) : float2(0.85, -0.53);
        float3 hewn = float3(dot(laid, way) * 3.4, dot(laid, float2(-way.y, way.x)) * 0.42, own * 9.0);
        float reach = max(at.step.x, max(at.step.y, at.step.z));
        tool = lerp(tool, Grit(hewn, float3(reach * 3.4, 0.0, 0.0)), at.near);
    }

    // Corners that were knocked off, the same ones as in Hall.Masonry.
    float4 bitten = float4(a.x + a.y, b.x + a.y, a.x + b.y, b.x + b.y) - 0.015 - 0.1 * pow(frac(own * float4(11.3, 17.9, 23.1, 41.7)), 4.0);
    float edge = min(min(min(a.x, b.x), min(a.y, b.y)), 0.7 * min(min(bitten.x, bitten.y), min(bitten.z, bitten.w)));
    // One in many has cracked from bottom to top.
    if (frac(own * 91.7) < 0.04 + 0.08 * old) edge = min(edge, 0.005 + 0.8 * abs(f.x - 0.35 - 0.3 * frac(own * 13.1) + (f.y - 0.5) * 0.35 - (stains.r - 0.5) * 0.1));
    // Here and there a hole was closed with brick.
    if (Hash(float3(floor(column * 0.5), floor(row / 3.0), 4.0)) > 0.98)
    {
        float2 g = f * 3.0;
        g.x += 0.5 * fmod(floor(g.y), 2.0);
        own = frac(own * 7.0 + Hash(float3(floor(g), column)));
        g = frac(g);
        edge = min(edge, 0.34 * min(min(g.x, 1.0 - g.x), 0.6 * min(g.y, 1.0 - g.y)) + 0.004);
        look.albedo = lerp(look.albedo, dot(look.albedo, 0.3333) * float3(1.55, 0.8, 0.58), 0.6);
    }
    edge += (stains.b - 0.6) * lerp(0.02, 0.05, old) + (tool.b - 0.6) * 0.012;
    // Fresh mortar is pale and nearly fills the joint, old mortar has sunk or is gone.
    float open = lerp(0.002, 0.016, old) * (0.5 + frac(own * 3.7)), inside = smoothstep(open, open + lerp(0.018, 0.045, old), edge);
    float lean = dot(f - 0.5, float2(own - 0.5, frac(own * 7.3) - 0.5)) * 0.5;
    float grooves = (tool.r - 0.5) * 0.7 + (tool.b - 0.6) * 0.6;
    // Shells that broke off leave a pale hollow with a sharp rim.
    float chip = smoothstep(0.77, 0.82 + at.soft, stains.g + 0.4 * (stains.b - 0.5) + 0.3 * (own - 0.5));
    float relief = lerp(lerp(0.55, 0.0, old), 0.74 + 0.26 * own + lean, inside);
    look.height = (relief * 0.045 + inside * (0.0035 * grooves * (1.0 - 0.7 * chip) - 0.005 * chip) + 0.006 * (stains.b - 0.6)) * seen;

    mortar = lerp(lerp(mortar, look.albedo, 0.5), mortar * 0.45, old) * (0.75 + 0.5 * tool.b);
    float3 stone = look.albedo * lerp(0.66, 1.2, own) * (0.58 + 0.3 * stains.r + 0.34 * grooves) * lerp(1.0, 1.3, chip);
    // Soot stays in the pores and along the joint.
    stone = lerp(stone, stone * 0.55, smoothstep(0.5, 0.25, stains.b) * 0.6 + 0.35 * smoothstep(open + 0.09, open, edge));
    look.albedo = lerp(look.albedo * 0.88, lerp(mortar, stone, inside), seen);
    if (abs(at.normal.y) < 0.7)
    {
        Weep(look, at, stains, 0.05 * (0.5 - own) - 0.06 * inside);
        Wrong(look, laid, side, stains);
    }
}

// Loose blocks and flags that were built stone by stone, so only their skin is drawn. Second is the colour of the stains.
void Stone(inout Look look, Place at, float3 second)
{
    float4 stains = Grit(at.p * 0.47, at.step * 0.47), tool = float4(0.5, 0.5, 0.65, 0.2);
    bool isFloor = at.normal.y > 0.7;
    [branch] if (at.near > 0.0)
    {
        // Chisel marks on what stands, scratches of shoes and sand on what lies.
        float3 q = isFloor ? at.p * float3(2.1, 1.0, 1.3) : float3((at.p.x + at.p.z) * 1.9 + at.p.y * 2.3, (at.p.y - at.p.x - at.p.z) * 0.33, at.p.z * 0.4);
        tool = lerp(tool, Grit(q, at.step * float3(2.6, 0.5, 1.4)), at.near);
    }
    float grooves = (tool.r - 0.5) * 0.7 + (tool.b - 0.6) * 0.6, chip = smoothstep(0.77, 0.82 + at.soft, stains.g + 0.4 * (stains.b - 0.5));
    look.albedo = lerp(look.albedo, second, smoothstep(0.35, 0.75, stains.g)) * (0.74 + 0.34 * stains.r + 0.34 * grooves) * lerp(1.0, 1.28, chip);
    look.albedo *= 1.0 + 0.3 * at.edge * (tool.b - 0.3);
    // Hair cracks.
    float crack = smoothstep(0.93, 0.98, stains.a) * smoothstep(0.5, 0.62, stains.g);
    look.albedo *= 1.0 - 0.55 * crack;
    look.height = 0.0032 * grooves + 0.007 * (stains.b - 0.6) - 0.005 * chip - 0.004 * crack;
    if (isFloor)
    {
        // Rooms begin at their door and run along z: that is the way everybody went. There it is smooth and pale, beside it the dirt stays.
        float worn = smoothstep(1.15, 0.25, abs(at.p.x + 0.7 * (stains.r - 0.5))) * smoothstep(0.25, 0.5, stains.r + 0.25);
        float dirt = (1.0 - worn) * smoothstep(0.35, 0.65, stains.g) + 0.6 * smoothstep(0.45, 0.2, stains.b);
        look.albedo = lerp(look.albedo * (1.0 + 0.16 * worn), DIRT, saturate(0.5 * dirt));
        look.gloss += 0.16 * worn * tool.b;
        look.height *= 1.0 - 0.6 * worn;
    }
    else if (at.normal.y > -0.5) Weep(look, at, stains, -0.05);
}

// Second is what lies under the top coat.
void Plaster(inout Look look, Place at, float3 second)
{
    float4 stains = Grit(at.p * 0.23, at.step * 0.23), rim = Grit(at.p * 0.9 + 0.2, at.step * 0.9), grain = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0) grain = lerp(grain, Grit(at.p * 3.7, at.step * 3.7), at.near);
    float loose = stains.g + 0.36 * (rim.g - 0.5) + 0.1 * (rim.b - 0.6) + 0.1 * saturate(1.0 - at.p.y);
    float gone = smoothstep(0.7, 0.712 + at.soft, loose), lifted = smoothstep(0.62, 0.7, loose) * (1.0 - gone);
    float crack = smoothstep(0.94, 0.985, rim.a) * smoothstep(0.48, 0.66, loose) * (1.0 - gone);
    float3 coat = look.albedo * (0.8 + 0.25 * rim.r + 0.22 * (grain.b - 0.5)) * (1.0 + 0.12 * lifted), under = second * (0.74 + 0.4 * grain.b) * lerp(0.5, 1.0, smoothstep(0.71, 0.77, loose));
    look.albedo = lerp(coat, under, gone) * (1.0 - 0.7 * crack);
    look.height = 0.004 * lifted - 0.005 * gone + (gone * 0.0026 + 0.0012) * (grain.b - 0.6) + 0.004 * (rim.r - 0.5) - 0.0016 * crack;
    if (abs(at.normal.y) < 0.7)
    {
        float3 across, up;
        float side;
        Lay(at.normal, across, up, side);
        Weep(look, at, stains, 0.0);
        Wrong(look, float2(dot(at.p, across), at.p.y), side, rim);
    }
}

// Strips of paper with seams between them. Scale above 0 has flowers in the second colour, below 0 has none.
void Paper(inout Look look, Place at, float3 second, float scale)
{
    float3 across, up;
    float side;
    Lay(at.normal, across, up, side);
    float2 laid = float2(dot(at.p, across), dot(at.p, up));
    float4 stains = Grit(at.p * 0.23, at.step * 0.23), rim = Grit(at.p * 0.9 + 0.2, at.step * 0.9), grain = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0) grain = lerp(grain, Grit(at.p * float3(4.1, 1.6, 4.1), at.step * float3(4.1, 1.6, 4.1)), at.near);
    float strip = floor(laid.x / 0.53), own = Hash(float3(strip, side, 2.0)), beside = laid.x - (strip + 0.5) * 0.53, seam = 0.265 - abs(beside);
    float bare = dot(look.albedo, 0.3333);
    if (scale > 0.0)
    {
        // The strips never quite met.
        float2 q = laid * scale + float2(0.0, 0.12 * own);
        q.x += 0.5 * fmod(abs(floor(q.y)), 2.0);
        float2 f = frac(q) - 0.5;
        float angle = atan2(f.y, f.x) + Hash(float3(floor(q), 3.0)) * 6.0, soft = max(max(at.step.x + at.step.z, at.step.y) * scale * 1.5, 0.012), far = length(f), petal = 0.27 + 0.11 * cos(angle * 5.0) - far;
        // Printed with a block: pale veins, a hole in the heart, ink that did not take everywhere.
        float ink = smoothstep(0.0, soft, petal) * (0.55 + 0.45 * smoothstep(0.02, 0.09, petal)) * smoothstep(0.03, 0.05 + soft, far) * (1.0 - 0.4 * smoothstep(0.05 + soft, 0.0, far * abs(sin(angle * 2.5))));
        look.albedo = lerp(look.albedo, second, ink * smoothstep(0.2, 0.6, rim.b + 0.3 * grain.r) * lerp(0.9, 0.45, stains.r));
    }
    // It lets go along the seams first, and highest up.
    float loose = stains.g + 0.3 * (rim.g - 0.5) + 0.14 * smoothstep(0.13, 0.0, seam) + 0.08 * own;
    float gone = smoothstep(0.84, 0.848 + at.soft, loose), lifted = smoothstep(0.7, 0.84, loose) * (1.0 - gone) * smoothstep(0.26, 0.0, seam);
    float glue = smoothstep(0.004, 0.0, seam) * at.near;
    float3 wall = bare * float3(0.92, 0.84, 0.74) * (0.55 + 0.5 * grain.b) * lerp(0.5, 1.0, smoothstep(0.85, 0.9, loose));
    look.albedo *= lerp(0.78, 1.05, own) * (0.86 + 0.2 * rim.r + 0.16 * (grain.r - 0.5)) * (1.0 + 0.3 * lifted) * (1.0 - 0.45 * glue);
    // Brown rings where it was wet and dried again.
    float ring = smoothstep(0.08, 0.0, abs(stains.g + 0.2 * (rim.g - 0.5) - 0.6));
    look.albedo *= lerp(1.0, float3(0.62, 0.5, 0.36), 0.45 * ring);
    look.albedo = lerp(look.albedo, wall, gone);
    look.height = 0.009 * lifted - 0.004 * gone + 0.0008 * (grain.r - 0.5) + 0.0022 * (rim.r - 0.5) + gone * 0.002 * grain.b - 0.0006 * glue;
    if (abs(at.normal.y) < 0.7)
    {
        Weep(look, at, stains, -0.03);
        Wrong(look, laid, side, rim);
    }
}

// Scale above 0: the grain stands up (on flat tops it runs along z). Below 0: it lies, along x or z in walls and along x on tops.
void Timber(inout Look look, Place at, float3 dark, float scale)
{
    bool isTop = abs(at.normal.y) > 0.7, isSide = abs(at.normal.x) > abs(at.normal.z);
    bool alongX = scale < 0.0 && (isTop || !isSide), alongY = scale > 0.0 && !isTop;
    float size = abs(scale);
    float3 p = (alongX ? at.p.yzx : alongY ? at.p.zxy : at.p) * size, wide = (alongX ? at.step.yzx : alongY ? at.step.zxy : at.step) * size;
    const float3 lengthwise = float3(0.8, 0.8, 0.07), fine = float3(7.0, 7.0, 0.33);
    float4 slow = Grit(p * lengthwise, wide * lengthwise), fibre = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0) fibre = lerp(fibre, Grit(p * fine + slow.r * 0.06, wide * fine), at.near);
    // Rings of a tree that stood a little beside the plank, cut lengthwise.
    float ring = length(p.xy + float2(0.31, 0.47)) * 9.0 + slow.r * 4.0 + slow.g * 2.0 + fibre.r * 0.3, f = frac(ring), close = saturate(2.0 - 56.0 * max(wide.x, wide.y));
    float late = lerp(0.35, smoothstep(0.15, 0.8, f) * smoothstep(1.0, 0.8, f), close), split = smoothstep(0.93, 0.985, slow.a) * smoothstep(0.45, 0.6, slow.g);
    float pores = smoothstep(0.5, 0.25, fibre.b);
    look.albedo = lerp(look.albedo * lerp(0.84, 1.2, slow.r) * (0.84 + 0.36 * fibre.r), dark, saturate(late * (0.2 + 0.45 * slow.g) + 0.55 * pores));
    look.albedo *= 1.0 - 0.8 * split;
    look.height = (-0.0011 * late * close - 0.0011 * pores + 0.0009 * (fibre.r - 0.5) - 0.004 * split) / size;
    // Bare on the corners, black and a little greasy as high as a hand, damp and kicked at the floor.
    look.albedo = lerp(look.albedo, look.albedo * 1.7 + 0.012, 0.55 * at.edge * smoothstep(0.3, 0.6, slow.b + 0.3 * fibre.b));
    if (alongY)
    {
        float hand = smoothstep(0.3, 0.05, abs(at.p.y - 1.08) - 0.12 * slow.g) * smoothstep(0.45, 0.62, slow.g), foot = smoothstep(0.4, 0.0, at.p.y - 0.25 * slow.g) * step(-0.05, at.p.y);
        look.albedo *= 1.0 - 0.45 * hand;
        look.gloss += 0.16 * hand;
        look.albedo = lerp(look.albedo, DIRT * 0.8, 0.5 * foot);
    }
    look.gloss *= 1.1 - 0.7 * late * slow.g;
}

void Fabric(inout Look look, Place at, float facing, float3 dark, float scale)
{
    float3 n = abs(at.normal);
    bool isTop = n.y > max(n.x, n.z), isSide = n.x > n.z;
    float4 stains = Grit(at.p * scale * 0.31, at.step * scale * 0.31);
    float weave = 0.6, bare = smoothstep(0.66, 0.84, stains.g + 0.3 * (stains.b - 0.6) + 0.2 * at.edge);
    float2 q = (isTop ? at.p.xz : isSide ? at.p.zy : at.p.xy) * scale * 110.0, wide = (isTop ? at.step.xz : isSide ? at.step.zy : at.step.xy) * scale * 110.0;
    float close = Near(max(wide.x, wide.y));
    [branch] if (close > 0.0)
    {
        float2 thread = abs(sin(q * PI)), over = 0.7 + 0.3 * cos((q.yx + floor(q)) * PI + float2(0.0, PI));
        // Where the pile is gone only the threads one way are left.
        weave = lerp(0.6, lerp(max(thread.x * over.x, thread.y * over.y), thread.x, bare), close * close);
    }
    look.albedo = lerp(dark, look.albedo, saturate(0.36 + 0.36 * stains.r + 0.3 * stains.b + 0.35 * (weave - 0.6)));
    look.albedo = lerp(look.albedo, dot(look.albedo, 0.3333) * float3(1.35, 1.2, 1.0) * (0.5 + weave), 0.42 * bare);
    // Old spills: darker, with a hard rim.
    float spill = stains.g - 0.5 * stains.r;
    look.albedo *= 1.0 - 0.3 * smoothstep(0.02, -0.02, spill) - 0.25 * smoothstep(0.025, 0.0, abs(spill));
    // The pile catches a little light where it bends away from you.
    float rim = pow(1.0 - facing, 3.0);
    look.albedo += rim * look.albedo * 0.7;
    look.gloss *= 0.5;
    look.height = ((weave - 0.6) * 0.0007 * close * (1.0 + bare) + 0.002 * stains.b - 0.0012 * bare) / scale;
}

void Hide(inout Look look, Place at, float3 dark, float scale)
{
    float4 worn = Grit(at.p * scale * 0.4, at.step * scale * 0.4), fold = float4(0.5, 0.5, 0.65, 0.3);
    [branch] if (at.near > 0.0) fold = lerp(fold, Grit(at.p * scale * 4.6 + worn.r * 0.05, at.step * scale * 4.6), at.near);
    fold.a = smoothstep(0.62, 0.95, fold.a);
    float rubbed = saturate(smoothstep(0.55, 0.8, worn.g) + 0.8 * at.edge), crack = smoothstep(0.93, 0.98, worn.a) * smoothstep(0.4, 0.6, worn.g);
    look.albedo = lerp(look.albedo * lerp(0.7, 1.15, worn.r), dark, saturate(0.5 * fold.a + 0.3 * (1.0 - worn.g) + 0.4 * crack));
    look.albedo = lerp(look.albedo, dot(look.albedo, 0.3333) * float3(1.9, 1.5, 1.15), 0.4 * rubbed * fold.b);
    look.gloss *= 1.0 - 0.5 * fold.a - 0.3 * rubbed;
    look.height = (-0.0011 * fold.a - 0.002 * crack + 0.0006 * fold.b) / scale;
}

void Rusty(inout Look look, Place at, float3 tarnish, float scale)
{
    float4 worn = Grit(at.p * scale * 0.27, at.step * scale * 0.27), pit = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0) pit = lerp(pit, Grit(at.p * scale * 3.1, at.step * scale * 3.1), at.near);
    float eaten = smoothstep(0.42, 0.62, worn.g + 0.35 * (pit.g - 0.5) - 0.18 * at.edge), rust = smoothstep(0.55, 0.78, worn.g + 0.3 * (worn.b - 0.6) + 0.2 * (pit.g - 0.5)) * saturate(look.metal * 3.0) * saturate(1.0 - 14.0 * (look.albedo.r - look.albedo.b));
    // Only iron rusts; what is yellow goes dull.
    float3 brown = lerp(float3(0.045, 0.024, 0.015), float3(0.105, 0.05, 0.024), pit.r);
    look.albedo = lerp(look.albedo * (0.82 + 0.3 * pit.b), tarnish, eaten * 0.8);
    look.albedo = lerp(look.albedo, brown * (0.6 + 0.6 * pit.b), 0.75 * rust);
    // Old polish where hands and time rubbed.
    look.albedo *= 1.0 + 0.5 * at.edge * (1.0 - rust);
    look.metal *= 1.0 - 0.45 * eaten - 0.5 * rust;
    look.gloss = saturate(look.gloss * (1.05 - 0.5 * eaten - 0.3 * rust) + 0.12 * at.edge * (1.0 - rust));
    look.height = (0.0012 * worn.r + 0.0016 * rust * pit.r + (0.0006 + 0.0012 * eaten) * (pit.b - 0.6)) / scale;
}

// Tiles and china: a skin of glass with fine cracks, lime that ran down it, and dirt everywhere it is not touched. Second shows where it chipped off.
void Glazed(inout Look look, Place at, float3 second)
{
    float4 film = Grit(at.p * 0.5, at.step * 0.5), net = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0) net = lerp(net, Grit(at.p * 5.0 + film.r * 0.04, at.step * 5.0), at.near);
    const float3 run = float3(0.9, 0.07, 0.9);
    float lime = at.normal.y < 0.7 ? Grit(at.p * run, at.step * run).g : film.g, veil = smoothstep(0.52, 0.75, lime + 0.2 * (film.b - 0.6));
    float cracks = smoothstep(0.9, 0.98, net.a) * smoothstep(0.35, 0.6, film.g), chip = smoothstep(0.86, 0.875 + at.soft, film.g + 0.24 * (net.g - 0.5) + 0.12 * at.edge);
    look.albedo *= 0.72 + 0.36 * film.r;
    look.albedo = lerp(look.albedo, dot(look.albedo, 0.3333) * float3(1.1, 1.08, 0.9) + 0.03, 0.45 * veil);
    look.albedo = lerp(look.albedo, DIRT, saturate(0.5 * cracks + 0.45 * smoothstep(0.5, 0.25, film.g)));
    look.albedo = lerp(look.albedo, second * (0.6 + 0.6 * net.b), chip);
    look.gloss *= (1.0 - 0.75 * veil) * (1.0 - 0.8 * chip) * (0.75 + 0.4 * net.b);
    look.height = -0.0004 * cracks - 0.0022 * chip + 0.0007 * (film.r - 0.5) + 0.0004 * veil * net.b;
}

// Pores and blotches; dull, with a little grease on what stands out.
void Skin(inout Look look, Place at, float3 second)
{
    float4 blotch = Grit(at.p * 1.6, at.step * 1.6), pore = float4(0.5, 0.5, 0.65, 0.2);
    [branch] if (at.near > 0.0) pore = lerp(pore, Grit(at.p * 11.0, at.step * 11.0), at.near);
    look.albedo = lerp(look.albedo, second, 0.38 * smoothstep(0.3, 0.8, blotch.g + 0.2 * (pore.g - 0.5)));
    look.albedo *= 0.88 + 0.16 * blotch.r + 0.14 * (pore.b - 0.5);
    look.gloss *= 0.55 + 0.5 * blotch.b * pore.b;
    look.height = 0.00035 * (pore.b - 0.6) + 0.0009 * (blotch.r - 0.5) + 0.0003 * pore.a;
}

// Slates of a roof.
void Slates(inout Look look, Place at, float3 below, float scale)
{
    float3 across, up;
    float side;
    Lay(at.normal, across, up, side);
    float2 size = scale * float2(1.3, 1.0), q = float2(dot(at.p, across), dot(at.p, up)) * size, pixel = float2(dot(at.step, abs(across)), dot(at.step, up)) * size;
    float seen = saturate(1.6 - 2.5 * max(pixel.x, pixel.y)), row = floor(q.y);
    q.x += 0.5 * fmod(abs(row), 2.0);
    float2 f = frac(q);
    float own = Hash(float3(floor(q.x), row, 5.0)), hang = f.y - 0.3 * pow(abs(f.x * 2.0 - 1.0), 2.0);
    float relief = smoothstep(0.0, 0.1, hang) * (1.0 - 0.6 * f.y) * smoothstep(0.0, 0.08, min(f.x, 1.0 - f.x));
    float4 stains = Grit(at.p * 0.47, at.step * 0.47);
    look.albedo = lerp(look.albedo * 0.9, lerp(below, look.albedo * lerp(0.66, 1.2, own), saturate(relief * 1.6)), seen) * (0.6 + 0.6 * stains.g);
    look.height = relief * 0.045 * seen + 0.004 * stains.b;
}

// Everything without a pattern: only that nothing here is clean.
void Bare(inout Look look, Place at)
{
    float4 dirt = Grit(at.p * 0.6, at.step * 0.6);
    look.albedo *= 0.74 + 0.3 * dirt.r + 0.14 * (dirt.b - 0.5) - 0.2 * smoothstep(0.55, 0.8, dirt.g);
    look.gloss *= 0.8 + 0.4 * dirt.b;
    look.height = 0.0009 * (dirt.b - 0.6);
}

// What is left of a surface that is small on the screen: its stains, as bright as the whole pattern is on average.
float3 FromAfar(float3 albedo, Place at, int pattern, float3 second)
{
    float4 stains = Grit(at.p * 0.47, at.step * 0.47);
    float3 stone = lerp(albedo, second, smoothstep(0.35, 0.75, stains.g)) * (0.74 + 0.34 * stains.r), rest = albedo * (0.6 + 0.5 * stains.r);
    return pattern == 9 ? stone : rest;
}

// Curve: how sharply the surface bends, in 1 / metres.
void Draw(inout Look look, int pattern, float3 p, float3 step, float3 normal, float facing, float far, float curve, float3 second, float scale)
{
    Place at;
    float3 afar = 0.0;
    float pixel = max(step.x, max(step.y, step.z));
    at.p = p;
    at.step = step;
    at.normal = normal;
    at.soft = 3.0 * pixel;
    at.near = saturate(REACH * 0.5 * (1.0 - _Plain) - far * 0.5) * (1.0 - _Plain * 0.3);
    at.edge = saturate(curve * 0.012 - 0.25) * saturate(2.0 - 400.0 * pixel);
    // Dull, unless it was meant to be wet (0.95 and more).
    look.gloss *= lerp(lerp(0.5, 0.75, look.metal), 1.0, smoothstep(0.9, 0.95, look.gloss));

    // Joints, seams and flakes stay visible from afar, the rest does not.
    float small = pattern == 3 || pattern == 10 || pattern == 11 || pattern == 1 ? 0.0 : smoothstep(SMALL, SMALLEST, pixel);
    [branch] if (small > 0.0) afar = FromAfar(look.albedo, at, pattern, second);

    [branch] if (small >= 1.0) look.gloss *= 0.7;
    else [branch] if (pattern < 1) Bare(look, at);
    else [branch] if (pattern == 3) Masonry(look, at, second, scale);
    else [branch] if (pattern == 9) Stone(look, at, second);
    else [branch] if (pattern == 5) Timber(look, at, second, scale);
    else [branch] if (pattern == 6) Fabric(look, at, facing, second, scale);
    else [branch] if (pattern == 8) Rusty(look, at, second, scale);
    else [branch] if (pattern == 7) Hide(look, at, second, scale);
    else [branch] if (pattern == 11) Paper(look, at, second, scale);
    else [branch] if (pattern == 10) Plaster(look, at, second);
    else [branch] if (pattern == 12) Glazed(look, at, second);
    else [branch] if (pattern == 13) Skin(look, at, second);
    else [branch] if (pattern == 4) Slates(look, at, second, scale);
    else if (pattern == 1) look.albedo = lerp(look.albedo, second, Flowers(p * scale, max(step.x + step.z * 0.6, step.y) * scale));

    look.albedo = lerp(look.albedo, afar, small);
    look.height *= 1.0 - small;

    // With your nose on it everything is rough.
    float nose = saturate(1.8 - far) * at.near;
    [branch] if (nose > 0.0)
    {
        float4 rough = Grit(p * 9.0, step * 9.0);
        look.albedo *= 1.0 + nose * (0.5 * (rough.b - 0.6) + 0.2 * (rough.g - 0.5));
        look.height += nose * 0.0007 * (rough.b - 0.6);
    }
}

// Thrown back light, without the glow of a warm carpet: the less there is of it, the colder. As bright as it was.
float3 Cold(float3 light)
{
    float even = dot(light, float3(0.2126, 0.7152, 0.0722));
    return lerp(light, even * float3(0.89, 1.0, 1.26), lerp(0.65, 0.3, saturate(even * 5.0)));
}
#endif
