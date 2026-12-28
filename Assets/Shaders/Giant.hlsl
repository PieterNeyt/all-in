#ifndef ALLIN_GIANT
#define ALLIN_GIANT

// Surfaces that are seen sixty times too large: every crack in the paint, every thread. Places are in metres of the thing itself, before it was made large.
// The second number of the surface, elsewhere metal, says here how worn it is. Height is still in metres of the world.
#if !defined(_INDOORS)
TEXTURE3D(_Grit);
SAMPLER(sampler_Grit);
#endif

float _Pupil; // 0: as wide as in the dark. 1: a pinprick. Giant sets it on his eyes.

float Widest(float3 step) { return max(step.x, max(step.y, step.z)); }

float4 Speck(float3 q, float pixel) { return SAMPLE_TEXTURE3D_LOD(_Grit, sampler_Grit, q, log2(pixel * 56.0 + 1e-4)); }

// What wet things mirror: the moon in a window with a cross in it, and one lamp.
float3 Mirrored(float3 view, float3 normal)
{
    float3 away = reflect(-view, normal);
    const float3 window = float3(-0.62, 0.36, 0.697), right = float3(0.747, 0.0, 0.665), up = float3(-0.239, 0.933, -0.269), lamp = float3(0.36, 0.78, 0.512);
    float2 q = float2(dot(away, right), dot(away, up)) / max(dot(away, window), 0.05);
    float2 pane = smoothstep(0.0, 0.05, float2(0.3, 0.42) - abs(q)) * smoothstep(0.018, 0.05, abs(q - float2(0.0, 0.08)));
    return float3(0.45, 0.62, 0.9) * (pane.x * pane.y * step(0.05, dot(away, window))) + float3(1.5, 0.95, 0.5) * smoothstep(0.985, 0.994, dot(away, lamp));
}

// Paint of a hundred years on wood: a net of cracks with the dirt of all those years in it, scales that curl up, and bare wood where they fell off.
void Painted(inout Look look, float3 p, float pixel, float worn, float3 wood)
{
    float4 slow = Speck(p * 8.3, pixel * 8.3);
    float4 net = Speck(p * float3(37.0, 29.0, 37.0) + (slow.rgb - 0.5) * 0.3, pixel * 37.0), fine = Speck(p * 71.0 + 0.3, pixel * 71.0);
    float loose = worn + 0.5 * (slow.g - 0.5) + 0.26 * (fine.g - 0.5) + 0.2 * (net.a - 0.45), soft = 0.015 + pixel * 60.0;
    float gone = smoothstep(0.5, 0.5 + soft, loose), rim = smoothstep(0.5 - 0.06, 0.5, loose) * (1.0 - gone);
    // Cracks crowd where the wood works: around the mouth and the eyes. Between them the paint is whole.
    float crowd = smoothstep(0.24, 0.62, 1.3 * worn + 0.5 * slow.r), crack = smoothstep(0.76, 0.92, net.a) * crowd, hair = smoothstep(0.72, 0.92, fine.a) * smoothstep(0.32, 0.75, 1.3 * worn + 0.5 * slow.g);
    // What is thinner than a pixel is only a colour, or it would crawl.
    float deep = saturate(0.00016 / pixel - 0.4), fold = saturate(0.0005 / pixel - 0.6);

    float3 paint = look.albedo * (0.9 + 0.16 * slow.r + 0.1 * (fine.r - 0.5));
    // Varnish that went yellow, and pale where it was rubbed off.
    paint = lerp(paint, paint * float3(0.97, 0.86, 0.66), 0.35 * smoothstep(0.35, 0.7, slow.g));
    paint *= 1.0 + 0.35 * rim;
    paint = lerp(paint, float3(0.022, 0.015, 0.009), saturate(0.85 * crack + 0.5 * hair + 0.14 * crowd * smoothstep(0.5, 0.86, net.a)));

    const float3 lengthwise = float3(52.0, 3.1, 52.0);
    float4 fibre = Speck(p * lengthwise + slow.r * 0.15, pixel * 52.0);
    float ring = frac(length(p.xz + float2(0.07, 0.21)) * 260.0 + slow.r * 4.0 + fibre.r), late = smoothstep(0.1, 0.75, ring) * smoothstep(1.0, 0.85, ring) * saturate(2.0 - pixel * 1400.0);
    float3 bare = wood * (0.55 + 0.7 * fibre.r) * (1.0 - 0.5 * late) * (0.6 + 0.8 * smoothstep(0.5, 0.62, loose));

    look.albedo = lerp(paint, bare, gone);
    look.gloss = lerp(look.gloss * (0.6 + 0.55 * smoothstep(0.7, 0.35, slow.g) + 0.2 * (fine.g - 0.5)) * (1.0 - 0.8 * max(crack, hair)), 0.16, gone);
    float skin = fold * (0.00008 * smoothstep(0.0, 0.9, net.a) * crowd + 0.0001 * rim + 0.00005 * slow.b) - deep * (0.00012 * crack + 0.00002 * hair);
    look.height = lerp(skin, -0.0001 + deep * (0.00006 * fibre.r - 0.00003 * late), gone);
}

// The ball is looked into: the cornea bends the look, and the iris lies deep behind it.
float3 Eyeball(inout Look look, float3 p, float pixel, float3 normal, float3 view, float3 iris, float radius)
{
    float3 n = normalize(mul((float3x3)UNITY_MATRIX_I_M, normal)), v = normalize(mul((float3x3)UNITY_MATRIX_I_M, view)), into = refract(-v, n, 0.752);
    float turn = p.z / length(p);
    float2 q = (p.xy + into.xy * ((radius * 0.875 - p.z) / min(into.z, -0.05))) / (radius * 0.44);
    float r = length(q), wide = pixel / (radius * 0.44), pupil = lerp(0.6, 0.13, _Pupil);
    float2 way = q / max(r, 1e-3);
    float ring = saturate((r - pupil) / (1.0 - pupil)), about = wide / max(r, 0.15);
    float4 fibre = Speck(float3(way * 1.15, ring * 0.12), about * 1.15), thread = Speck(float3(way * 2.6 + 0.4, ring * 0.2 + 0.2 * fibre.r), about * 2.6);
    float streak = fibre.r * 0.6 + thread.r * 0.4, pit = smoothstep(0.62, 0.8, Speck(float3(way * 0.55 + 0.2, ring * 0.3), about * 0.55).g + 0.25 * (thread.r - 0.5));
    // Straw around the pupil, then the cold colour, then a dark edge.
    float3 color = lerp(float3(0.34, 0.17, 0.035), iris, smoothstep(0.02, 0.42, ring + 0.45 * (fibre.r - 0.5)));
    color *= 0.22 + 2.1 * streak * streak;
    color *= (1.0 - 0.75 * pit) * (1.0 + 0.55 * smoothstep(0.1, 0.0, abs(ring - 0.3 - 0.2 * (fibre.r - 0.5))));
    color *= smoothstep(1.03, 0.74, r) * smoothstep(-0.03, 0.12, ring);
    color = lerp(float3(0.0015, 0.001, 0.001), color, smoothstep(pupil - 0.012 - wide, pupil + 0.012 + wide, r + 0.03 * (thread.r - 0.5)));

    // The white is not white, and has not been closed for a long time.
    float aside = saturate((0.93 - turn) * 1.7);
    float4 bend = Speck(p * 14.0, pixel * 14.0), blood = Speck(p * 23.0 + (bend.rgb - 0.5) * 0.16, pixel * 23.0), small = Speck(p * 61.0 + (bend.gbr - 0.5) * 0.3, pixel * 61.0);
    float vein = smoothstep(0.045 + pixel * 60.0, 0.006, abs(blood.r - 0.5)) * smoothstep(0.42, 0.62, bend.g + 0.45 * aside), twig = smoothstep(0.05 + pixel * 160.0, 0.0, abs(small.r - 0.5)) * smoothstep(0.45, 0.68, bend.r + 0.45 * aside);
    float3 white = look.albedo * (0.8 + 0.3 * bend.r);
    white = lerp(white, float3(0.36, 0.085, 0.05), saturate(0.06 + 0.55 * aside) * (0.45 + 0.3 * bend.g));
    white = lerp(white, float3(0.24, 0.012, 0.01), saturate(0.85 * vein + 0.55 * twig));
    float limb = smoothstep(0.93, 1.1, r + 0.05 * (bend.r - 0.5));
    white *= lerp(0.45, 1.0, smoothstep(1.0, 1.35, r));
    look.albedo = lerp(color, white, limb);
    look.gloss = 0.95;
    look.height = limb * 0.00011 * (vein + 0.4 * twig + 0.6 * bend.r);
    return Mirrored(view, normalize(normal + limb * 0.05 * (bend.rgb - 0.5))) * lerp(0.8, 0.3, limb);
}

float Threads(float2 q)
{
    float2 thread = abs(sin(q * PI)), over = 0.7 + 0.3 * cos((q.yx + floor(q)) * PI + float2(0.0, PI));
    return max(thread.x * over.x, thread.y * over.y);
}

// Cloth of which the threads can be counted. Scale 1: cotton of half a millimetre.
void Weave(inout Look look, float3 p, float pixel, float3 normal, float facing, float worn, float3 dark, float scale)
{
    float3 side = pow(abs(normal), 6.0), q = p * 1900.0 * scale;
    side /= side.x + side.y + side.z;
    float close = Near(pixel * 1900.0 * scale);
    float4 slow = Speck(p * 11.0, pixel * 11.0), fluff = Speck(p * 90.0, pixel * 90.0);
    float weave = 0.62;
    [branch] if (close > 0.0)
    {
        q += (fluff.r - 0.5) * 1.1;
        weave = lerp(weave, side.x * Threads(q.zy) + side.y * Threads(q.xz) + side.z * Threads(q.xy), close);
    }
    // Grey where it touches things; a spill dries with a rim.
    float spill = slow.g + 0.25 * (fluff.g - 0.5) + 0.35 * worn, stain = smoothstep(0.56, 0.86, spill), ring = smoothstep(0.04, 0.0, abs(spill - 0.7));
    look.albedo *= 0.72 + 0.3 * slow.r + 0.24 * (fluff.b - 0.5);
    look.albedo = lerp(look.albedo, dark, saturate(0.75 * (1.0 - weave) + 0.5 * worn * (0.5 + slow.g) + 0.28 * stain + 0.1 * ring));
    look.albedo += pow(1.0 - facing, 3.0) * look.albedo * 0.9;
    look.gloss *= 0.5 + 0.5 * weave;
    look.height = (0.00005 * (weave - 0.6) * close + 0.00002 * fluff.r) / scale + 0.0003 * slow.r;
}

// Living skin, gums, the inside of a mouth. Second is what runs under it. As glossy as it is wet.
float3 Meat(inout Look look, float3 p, float pixel, float3 normal, float3 view, float3 under)
{
    float4 slow = Speck(p * 19.0, pixel * 19.0), blood = Speck(p * 33.0 + (slow.rgb - 0.5) * 0.2, pixel * 33.0), pore = Speck(p * 118.0 + slow.r * 0.1, pixel * 118.0);
    float vein = smoothstep(0.07 + pixel * 60.0, 0.01, abs(blood.r - 0.5)) * smoothstep(0.45, 0.65, slow.g), line_ = smoothstep(0.45, 0.95, pore.a), wet = smoothstep(0.55, 0.85, look.gloss);
    look.albedo *= 0.7 + 0.45 * slow.r + 0.3 * (pore.b - 0.6);
    look.albedo = lerp(look.albedo, under, saturate(0.6 * vein + 0.4 * smoothstep(0.5, 0.75, slow.g) + 0.4 * line_ * (1.0 - wet)));
    look.gloss *= lerp(1.0 - 0.6 * line_, 0.94 + 0.06 * slow.r, wet);
    look.height = 0.00022 * vein + 0.0004 * slow.r + lerp(-0.00022 * line_ + 0.0001 * pore.b, 0.0001 * pore.r, wet);
    return Mirrored(view, normalize(normal + 0.16 * (slow.rgb - 0.5))) * 0.07 * wet;
}

// Teeth and nails: cracked lengthwise, brown where nobody ever brushed.
float3 Enamel(inout Look look, float3 p, float pixel, float3 normal, float3 view, float worn, float3 stain)
{
    float4 slow = Speck(p * 27.0, pixel * 27.0), run = Speck(p * float3(95.0, 9.0, 95.0), pixel * 95.0), crust = Speck(p * 130.0, pixel * 130.0);
    float crack = smoothstep(0.93, 0.985, run.a) * smoothstep(0.42, 0.6, slow.g), brown = smoothstep(0.35, 0.95, worn + 0.55 * (slow.g - 0.35) + 0.35 * (run.r - 0.5)), scale = smoothstep(0.62, 0.72, worn + 0.4 * (crust.g - 0.5));
    look.albedo *= 0.82 + 0.3 * run.r;
    look.albedo = lerp(look.albedo, stain, 0.62 * brown);
    look.albedo = lerp(look.albedo, stain * 1.6 * (0.5 + crust.b), 0.6 * scale);
    look.albedo *= 1.0 - 0.75 * crack;
    look.gloss *= 1.0 - 0.5 * scale - 0.3 * crack;
    look.height = 0.00006 * run.r - 0.0001 * crack + 0.00012 * scale * crust.b;
    return Mirrored(view, normalize(normal + 0.1 * (run.rgb - 0.5))) * 0.12 * (1.0 - scale);
}

// Hair that was combed back with oil, around a line through the head along z.
void Strands(inout Look look, float3 p, float pixel, float3 pale)
{
    float around = atan2(p.x, p.y - 0.17), far = pixel * 9.0;
    float4 lock = Speck(float3(around * 1.6, p.z * 2.2, 0.3), far * 1.6), hair = Speck(float3(around * 9.0, p.z * 3.0 + lock.r * 0.2, 0.7), far * 9.0);
    look.albedo = lerp(look.albedo * (0.35 + 1.1 * hair.r), pale, 0.5 * smoothstep(0.66, 0.8, hair.r + 0.2 * (lock.g - 0.5)));
    look.gloss *= 0.5 + hair.r;
    look.height = 0.0007 * hair.r + 0.0012 * lock.r;
}

// Size: how many metres of the world one metre of the thing is. Gives what it mirrors.
float3 OfGiant(inout Look look, int pattern, float3 p, float3 step, float size, float3 ownNormal, float3 normal, float3 view, float3 second, float scale)
{
    float pixel = Widest(step), worn = look.metal, dusty = 0.0;
    float3 shine = 0.0;
    look.metal = 0.0;
    [branch] if (pattern == 14) { Painted(look, p, pixel, worn, second); dusty = 1.0; }
    else [branch] if (pattern == 15) shine = Eyeball(look, p, pixel, normal, view, second, scale);
    else [branch] if (pattern == 16) { Weave(look, p, pixel, ownNormal, saturate(dot(normal, view)), worn, second, scale); dusty = 0.7; }
    else [branch] if (pattern == 17) shine = Meat(look, p, pixel, normal, view, second);
    else [branch] if (pattern == 18) shine = Enamel(look, p, pixel, normal, view, worn, second);
    else { Strands(look, p, pixel, second); dusty = 1.0; }

    // Nobody dusts what is this high.
    float lies = dusty * smoothstep(0.45, 0.95, normal.y) * (0.35 + 0.65 * Speck(p * 37.0, pixel * 37.0).g);
    look.albedo = lerp(look.albedo, float3(0.25, 0.225, 0.19), 0.55 * lies);
    look.gloss *= 1.0 - 0.8 * lies;
    look.height *= size;
    return shine;
}
#endif
