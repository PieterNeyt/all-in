// One flat piece of a material in a room outside Unity, in the light of one lamp and what the walls throw back. BEFORE or AFTER is put in front of this file.
#define PI 3.14159265
#define TEXTURE3D(name) Texture3D name : register(t0)
#define SAMPLER(name) SamplerState name : register(s0)
#define SAMPLE_TEXTURE3D_LOD(name, how, at, level) name.SampleLevel(how, at, level)
cbuffer Job : register(b0)
{
    float4 Size;    // width, height of the picture; the whole screen is Size.z high; kind: 0 wall, 1 floor, 2 corner of a room, 3 door
    float4 Eye;     // distance, height, moved aside, power of the lamp
    float4 Color;   // albedo, gloss
    float4 Second;  // second colour, scale
    float4 Rest;    // metal, pattern, only albedo, place along the wall
    float4 Floors;  // of a corner: colour and pattern of the floor
    float4 FloorSecond;
};
#include "PATTERNS"

float3 Aces(float3 x) { x *= 0.6 * 1.6245; return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }

float4 Pixel(float4 at : SV_Position) : SV_Target
{
    float tall = tan(radians(34.0)) * 2.0 / Size.z;
    float2 s = float2(at.x - Size.x * 0.5, Size.y * 0.5 - at.y) * tall;
    int kind = (int)Size.w;
    float3 eye = float3(Rest.w + Eye.z, Eye.y, Eye.x), way = normalize(float3(s, -1.0)), p, n, lamp;
    float3 albedo = Color.rgb, second = Second.rgb;
    float gloss = Color.a, scale = Second.a, metal = Rest.x;
    int pattern = (int)Rest.y;
    if (kind == 1)
    {
        eye = float3(Eye.z, Eye.x, Rest.w);
        way = normalize(float3(s.x, s.y * 0.7 - 0.72, s.y * 0.72 + 0.7));
        p = eye + way * (-eye.y / way.y); n = float3(0, 1, 0); lamp = float3(-1.4, 2.2, Rest.w + 2.6);
    }
    else
    {
        p = eye + way * (eye.z / -way.z); n = float3(0, 0, 1); lamp = float3(Rest.w - 1.5, 2.4, 1.0);
        if (kind == 2)
        {
            // Wall in front, wall on the left, floor.
            float far = eye.z / -way.z, left = way.x < 0.0 ? (Rest.w - 2.2 - eye.x) / way.x : 1e9, down = way.y < 0.0 ? -eye.y / way.y : 1e9;
            if (left < far) { p = eye + way * left; n = float3(1, 0, 0); }
            if (down < min(far, left)) { p = eye + way * down; n = float3(0, 1, 0); albedo = Floors.rgb; pattern = (int)Floors.a; second = FloorSecond.rgb; scale = FloorSecond.a; gloss = 0.28; }
        }
    }
    float3 dx = ddx(p), dy = ddy(p), view = -way;
    // On the edge between two walls the step is the one of both.
    if (dot(abs(dx) + abs(dy), 1.0) > 0.4 * length(p - eye)) { dx = 0.003; dy = 0.003; }
    Look look;
    look.albedo = albedo; look.gloss = gloss; look.metal = metal; look.height = 0.0;
#ifdef BEFORE
    OldDraw(look, pattern, p, dx, dy, n, saturate(dot(n, view)), second, scale);
    float3 light = float3(0.085, 0.058, 0.045);
#else
    Draw(look, pattern, p, abs(dx) + abs(dy), n, saturate(dot(n, view)), length(p - eye), 0.0, second, scale);
    float3 light = Cold(float3(0.085, 0.058, 0.045));
#endif
    if (Rest.z > 0.5) return float4(look.albedo, 1);
    float3 normal = Relief(n, p, look.height), to = lamp - p, away = normalize(to), halfway = normalize(away + view);
    float square = dot(to, to), window = saturate(1.0 - pow(square / 64.0, 2.0)), rough = 1.0 - look.gloss, r = max(rough * rough, 0.0078), nh = saturate(dot(normal, halfway)), lh = saturate(dot(away, halfway));
    float3 diffuse = look.albedo * 0.96 * (1.0 - look.metal), mirror = lerp(0.04, look.albedo, look.metal);
    float d = nh * nh * (r * r - 1.0) + 1.00001, spec = min(r * r / (d * d * max(0.1, lh * lh) * (r * 4.0 + 2.0)), 100.0);
    float3 lit = float3(1.0, 0.36, 0.07) * Eye.w * window * window / max(square, 0.01) * saturate(dot(normal, away)) * (diffuse + mirror * spec);
    float grazing = pow(1.0 - saturate(dot(normal, view)), 4.0);
    // Bounced light comes a little more from above.
    lit += light * (1.0 + 0.45 * normal.y) * diffuse + light * lerp(mirror, saturate(look.gloss + 0.04 + mirror), grazing) / (r * r + 1.0);
    return float4(Aces(lit), 1);
}
